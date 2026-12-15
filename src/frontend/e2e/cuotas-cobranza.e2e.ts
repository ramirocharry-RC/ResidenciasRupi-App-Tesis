import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU07b1 de punta a punta: registrar la cobranza de un residente desde la lista de cuotas y comprobar su saldo en la cuenta corriente. Datos inventados y propios
 * (una residencia nueva con un residente con cama y una operación de ingreso en efectivo). Mismas reglas de login que residentes.e2e.ts.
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

test.describe('Registrar cobranza (HU07b1) de punta a punta', () => {
  test.setTimeout(180_000);

  test('desde la cuota, registra la cobranza en efectivo y queda en la cuenta del residente', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: `Residencia cobranza E2E ${marca}`, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const h = await page.request.post('/api/rooms', { headers: auth, data: { businessUnitId: unidadId, number: 'H1', roomType: 'doble', gender: 'femenino', bedCount: 1 } });
    expect(h.status(), await h.text()).toBe(201);
    const libres = await (await page.request.get(`/api/residents/available-beds?unitId=${unidadId}`)).json();
    const apellido = `Cobranza${marca}`;
    const alta = await page.request.post('/api/residents', {
      headers: auth, data: { firstName: 'Ana', lastName: apellido, monthlyFeeAmount: 1500.5, bedId: libres.camas[0].id, startDate: '2027-01-01' },
    });
    expect(alta.status(), await alta.text()).toBe(201);
    const residenteId = (await alta.json()).id as number;
    // Catálogos propios: un grupo de ingresos con una operación en efectivo y el peso (si ya existe, se usa el que está).
    const g = await page.request.post('/api/cash-operation-groups', { headers: auth, data: { name: `Ingresos E2E ${marca}`, isHeader: false, isIncome: true } });
    expect(g.status(), await g.text()).toBe(201);
    const o = await page.request.post('/api/cash-operations', { headers: auth, data: { cashOperationGroupId: (await g.json()).id, name: `Cobro efectivo E2E ${marca}`, isCash: true } });
    expect(o.status(), await o.text()).toBe(201);
    const monedas = await (await page.request.get('/api/currencies')).json() as { code: string }[];
    if (!monedas.some((m) => m.code === 'ARS')) {
      const m = await page.request.post('/api/currencies', { headers: auth, data: { code: 'ARS', name: 'Peso argentino' } });
      expect(m.status(), await m.text()).toBe(201);
    }
    const generar = await page.request.post('/api/fees/generate', { headers: auth, data: { period: '2027-03-01' } });
    expect(generar.status(), await generar.text()).toBe(200);

    await ingresar(page);
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Cuotas', exact: true }).click();
    const lista = page.locator('app-cuotas');
    await lista.getByLabel('Mes').fill('2027-03');
    await lista.getByLabel('Buscar por residente').fill(apellido);
    const fila = lista.getByRole('row').filter({ hasText: apellido });
    await expect(fila).toContainText('1.500,50');
    await fila.getByRole('link', { name: 'Registrar cobranza' }).click();

    const pantalla = page.locator('app-registrar-cobranza');
    await expect(pantalla).toContainText(`Ana ${apellido}`);
    await expect(pantalla.getByLabel('Unidad de gestión')).toContainText(`Residencia cobranza E2E ${marca}`);
    await expect(pantalla.getByLabel('Moneda')).toContainText('ARS');
    await expect(pantalla.getByLabel('Período que se cobra')).toHaveValue('2027-03');
    await pantalla.getByLabel('Operación').click();
    await page.getByRole('option', { name: `Cobro efectivo E2E ${marca}` }).click();
    // Efectivo sin planilla: no se puede registrar.
    await pantalla.getByLabel('Importe').fill('200,50');
    await pantalla.getByLabel('Nº de planilla').focus();
    await pantalla.getByLabel('Importe').focus();
    await expect(pantalla.getByRole('button', { name: 'Registrar cobranza' })).toBeDisabled();
    await pantalla.getByLabel('Nº de planilla').fill('15');
    await pantalla.getByRole('button', { name: 'Registrar cobranza' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se registró la cobranza de $ 200,50' })).toBeVisible();
    await expect(page).toHaveURL(/\/cuotas$/);

    const ctx = await (await page.request.get(`/api/residents/${residenteId}/collections/context`)).json();
    expect(ctx.balance).toBeCloseTo(-200.5, 2); // sin cargos cargados en la cuenta: queda a favor lo cobrado
  });
});
