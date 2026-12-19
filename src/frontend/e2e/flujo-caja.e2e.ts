import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU05 de punta a punta: filtrar el flujo de caja por canal y cuenta bancaria. Datos inventados y propios (una residencia, una cuenta bancaria y operaciones nuevas). Mismas reglas de login que residentes.e2e.ts.
 */
const admin = process.env['E2E_ADMIN_USER'] ?? 'admin_demo';
const clave = process.env['E2E_ADMIN_PASSWORD'] ?? 'Admin-demo-1';
const sufijo = () => `${Date.now() % 1_000_000_000}`;
const auth = { 'X-Rupi-Csrf': '1' };

async function sesionPorApi(api: APIRequestContext): Promise<void> {
  for (let intento = 0; intento < 2; intento++) {
    const r = await api.post('/api/auth/login', { data: { userName: admin, password: clave } });
    if (r.status() === 429) { await new Promise((ok) => setTimeout(ok, 62_000)); continue; }
    expect(r.status(), 'login del administrador por la API').toBe(200);
    return;
  }
  throw new Error('El login por la API siguió limitado después de esperar un minuto');
}

async function ingresar(page: Page) {
  await page.goto('/');
  await expect(page.getByText('Administrador: acceso total.').or(page.getByRole('button', { name: 'Ingresar' }))).toBeVisible();
  if (await page.getByText('Administrador: acceso total.').isVisible()) return;
  await page.getByLabel('Usuario').fill(admin);
  await page.getByLabel('Contraseña').fill(clave);
  await page.getByRole('button', { name: 'Ingresar' }).click();
  const limite = page.getByText('Demasiados intentos');
  const dentro = page.getByText('Administrador: acceso total.');
  await expect(dentro.or(limite)).toBeVisible();
  if (await limite.isVisible()) {
    await page.waitForTimeout(62_000);
    await page.getByRole('button', { name: 'Ingresar' }).click();
  }
  await expect(dentro).toBeVisible();
}

/** Abre el selector, elige la opción y espera a que el panel se cierre (si no, tapa el campo que sigue). */
async function elegir(page: Page, pantalla: ReturnType<Page['locator']>, rotulo: string, opcion: string) {
  // Se hace clic en el campo (como una persona): con el selector vacío la etiqueta flotante queda encima del combobox.
  await pantalla.locator('mat-form-field').filter({ has: page.getByRole('combobox', { name: rotulo }) }).click();
  await page.getByRole('option', { name: opcion }).click();
  await expect(page.locator('.cdk-overlay-pane')).toHaveCount(0);
}

test.describe('Flujo de caja (HU05) de punta a punta', () => {
  test.setTimeout(180_000);

  test('filtrar por rango, canal y cuenta bancaria, con totales', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    // Hoy en Córdoba (como el servidor y la pantalla): el rango que propone la pantalla es del 1.º del mes a hoy.
    const hoy = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Argentina/Cordoba' }).format(new Date());
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: `Residencia flujo E2E ${marca}`, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const gi = await page.request.post('/api/cash-operation-groups', { headers: auth, data: { name: `Ingresos flujo ${marca}`, isHeader: false, isIncome: true } });
    const ge = await page.request.post('/api/cash-operation-groups', { headers: auth, data: { name: `Egresos flujo ${marca}`, isHeader: false, isIncome: false } });
    expect(gi.status(), await gi.text()).toBe(201);
    expect(ge.status(), await ge.text()).toBe(201);
    const efectivo = await page.request.post('/api/cash-operations', { headers: auth, data: { cashOperationGroupId: (await gi.json()).id, name: `Cobro efectivo flujo ${marca}`, isCash: true } });
    const banco = await page.request.post('/api/cash-operations', { headers: auth, data: { cashOperationGroupId: (await ge.json()).id, name: `Pago banco flujo ${marca}`, isCash: false } });
    expect(efectivo.status(), await efectivo.text()).toBe(201);
    expect(banco.status(), await banco.text()).toBe(201);
    const cuenta = await page.request.post('/api/bank-accounts', { headers: auth, data: { name: `Cuenta flujo ${marca}` } });
    expect(cuenta.status(), await cuenta.text()).toBe(201);
    const monedas = await (await page.request.get('/api/currencies')).json() as { id: number; code: string }[];
    let monedaId = monedas.find((m) => m.code === 'ARS')?.id;
    if (!monedaId) {
      const m = await page.request.post('/api/currencies', { headers: auth, data: { code: 'ARS', name: 'Peso argentino' } });
      expect(m.status(), await m.text()).toBe(201);
      monedaId = (await m.json()).id as number;
    }
    const base = { businessUnitId: unidadId, currencyId: monedaId };
    const altas = [
      { ...base, cashOperationId: (await efectivo.json()).id, movementDate: hoy, amount: 100, receiptNumber: '1', observations: `Cobro efectivo ${marca}` },
      { ...base, cashOperationId: (await banco.json()).id, movementDate: hoy, amount: 50, bankAccountId: (await cuenta.json()).id, observations: `Pago banco uno ${marca}` },
      { ...base, cashOperationId: (await banco.json()).id, movementDate: hoy, amount: 25.5, bankAccountId: (await cuenta.json()).id, observations: `Pago banco dos ${marca}` },
    ];
    for (const a of altas) {
      const r = await page.request.post('/api/cash-movements', { headers: auth, data: a });
      expect(r.status(), await r.text()).toBe(201);
    }

    await ingresar(page);
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Caja', exact: true }).click();
    await page.locator('app-caja').getByRole('link', { name: 'Ver flujo de caja' }).click();
    const pantalla = page.locator('app-flujo-caja');
    await expect(pantalla.getByText('Flujo de caja').first()).toBeVisible();

    // El rango propuesto es del 1.º del mes a hoy: alcanza para los movimientos de hoy. La cuenta bancaria es propia, así que sus totales son exactos.
    await elegir(page, pantalla, 'Canal', 'Banco');
    await elegir(page, pantalla, 'Cuenta bancaria', `Cuenta flujo ${marca}`);
    await pantalla.getByRole('button', { name: 'Ver flujo' }).click();
    await expect(pantalla).toContainText(`Pago banco uno ${marca}`);
    await expect(pantalla).toContainText(`Pago banco dos ${marca}`);
    await expect(pantalla).not.toContainText(`Cobro efectivo ${marca}`);
    await expect(pantalla).toContainText('$ 75,50'); // egresos de la cuenta
    await expect(pantalla).toContainText('$ -75,50'); // neto

    // Efectivo: no ofrece cuenta bancaria y muestra el cobro con su ingreso.
    await elegir(page, pantalla, 'Canal', 'Efectivo');
    await expect(pantalla.getByRole('combobox', { name: 'Cuenta bancaria' })).toHaveCount(0);
    await pantalla.getByRole('button', { name: 'Ver flujo' }).click();
    await expect(pantalla).toContainText(`Cobro efectivo ${marca}`);
    await expect(pantalla.getByRole('row').filter({ hasText: `Cobro efectivo ${marca}` })).toContainText('ARS 100,00');
    await expect(pantalla).not.toContainText(`Pago banco uno ${marca}`);

    // Una cuenta sin movimientos en el rango no existe aquí: con otro canal y cuenta ya se vio el filtro; el rango vacío lo cubren los tests de la pantalla y del backend.
  });
});
