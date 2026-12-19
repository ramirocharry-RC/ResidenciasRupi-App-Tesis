import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU09c de punta a punta: desde «Para pagar» se paga un servicio con un importe mayor (la diferencia es interés), sale de la lista y queda el egreso en caja. Datos inventados y propios
 * (una residencia nueva, un servicio con un cargo de marzo de 2027 y un egreso en efectivo). Mismas reglas de login que cuotas-cobranza.e2e.ts.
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

test.describe('Pago de un impuesto o servicio (HU09c) de punta a punta', () => {
  test.setTimeout(180_000);

  test('desde «Para pagar» paga con interés, el cargo sale de la lista y queda el egreso en caja', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: `Residencia pago E2E ${marca}`, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const ge = await page.request.post('/api/cash-operation-groups', { headers: auth, data: { name: `Egresos pago ${marca}`, isHeader: false, isIncome: false } });
    expect(ge.status(), await ge.text()).toBe(201);
    const operacion = `Pago servicio efectivo ${marca}`;
    const op = await page.request.post('/api/cash-operations', { headers: auth, data: { cashOperationGroupId: (await ge.json()).id, name: operacion, isCash: true } });
    expect(op.status(), await op.text()).toBe(201);
    const monedas = await (await page.request.get('/api/currencies')).json() as { id: number; code: string }[];
    if (!monedas.some((m) => m.code === 'ARS')) {
      const m = await page.request.post('/api/currencies', { headers: auth, data: { code: 'ARS', name: 'Peso argentino' } });
      expect(m.status(), await m.text()).toBe(201);
    }
    const nombre = `Luz pago ${marca}`;
    const s = await page.request.post('/api/tax-services', { headers: auth, data: { businessUnitId: unidadId, name: nombre, serviceType: 'servicio' } });
    expect(s.status(), await s.text()).toBe(201);
    const servicioId = (await s.json()).id as number;
    const c = await page.request.post(`/api/tax-services/${servicioId}/charges`, { headers: auth, data: { period: '2027-03-01', dueDate: '2027-03-20', amount: 120 } });
    expect(c.status(), await c.text()).toBe(201);

    await ingresar(page);
    await page.goto('/impuestos');
    const fila = page.locator('tr.fila-pagar').filter({ hasText: nombre });
    await expect(fila).toContainText('120,00');
    await fila.getByRole('link', { name: 'Pagar' }).click();

    const pantalla = page.locator('app-pagar-impuesto');
    await expect(pantalla).toContainText(nombre);
    await expect(pantalla).toContainText('Importe del cargo: $ 120,00');
    // Sin pago parcial: menos que el cargo no se puede pagar.
    await pantalla.getByLabel('Importe pagado (pesos)').fill('100');
    await pantalla.getByLabel('Importe pagado (pesos)').blur();
    await expect(pantalla).toContainText('El importe no puede ser menor al del cargo ($ 120,00)');
    await expect(pantalla.getByRole('button', { name: 'Pagar' })).toBeDisabled();

    await pantalla.locator('mat-form-field', { has: page.getByRole('combobox', { name: 'Operación' }) }).click();
    await page.getByRole('option', { name: new RegExp(operacion) }).click();
    await expect(page.locator('.mat-mdc-select-panel')).toHaveCount(0);
    await pantalla.getByLabel('Nº de planilla').fill('P-900');
    await pantalla.getByLabel('Importe pagado (pesos)').fill('130,50');
    await expect(pantalla).toContainText('La diferencia de $ 10,50 se registra como interés de este cargo');
    await pantalla.getByRole('button', { name: 'Pagar' }).click();

    await expect(page.locator('mat-snack-bar-container').filter({ hasText: '130,50' })).toBeVisible();
    await expect(page).toHaveURL(/\/impuestos$/);
    await expect(page.locator('tr.fila-pagar').filter({ hasText: nombre })).toHaveCount(0);

    const hoy = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Argentina/Cordoba' }).format(new Date());
    const flujo = await (await page.request.get(`/api/cash-movements?from=${hoy}&to=${hoy}&tamano=100`)).json();
    const propios = (flujo.items as { businessUnitId: number }[]).filter((m) => m.businessUnitId === unidadId);
    expect(propios).toHaveLength(1);
    expect(propios[0]).toMatchObject({ isIncome: false, amount: 130.5, receiptNumber: 'P-900' });
    const cuenta = await (await page.request.get(`/api/tax-services/${servicioId}/account`)).json();
    expect(cuenta.saldo).toBeCloseTo(0, 2);
  });
});
