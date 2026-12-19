import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU15 de punta a punta: desde la cuenta corriente de un residente se carga un descuento y un interés a mano y el saldo cambia. Datos inventados y propios
 * (una residencia nueva con un residente con cama y una cuota de marzo de 2027). Mismas reglas de login que cuotas-cobranza.e2e.ts.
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

test.describe('Descuentos e intereses a mano (HU15) de punta a punta', () => {
  test.setTimeout(180_000);

  test('desde la cuenta del residente carga un descuento y un interés y el saldo cambia', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: `Residencia ajuste E2E ${marca}`, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const h = await page.request.post('/api/rooms', { headers: auth, data: { businessUnitId: unidadId, number: 'H1', roomType: 'doble', gender: 'femenino', bedCount: 1 } });
    expect(h.status(), await h.text()).toBe(201);
    const libres = await (await page.request.get(`/api/residents/available-beds?unitId=${unidadId}`)).json();
    const apellido = `Ajuste${marca}`;
    const alta = await page.request.post('/api/residents', {
      headers: auth, data: { firstName: 'Ana', lastName: apellido, monthlyFeeAmount: 1500.5, bedId: libres.camas[0].id, startDate: '2027-01-01' },
    });
    expect(alta.status(), await alta.text()).toBe(201);
    const residenteId = (await alta.json()).id as number;
    const generar = await page.request.post('/api/fees/generate', { headers: auth, data: { period: '2027-03-01' } });
    expect(generar.status(), await generar.text()).toBe(200);

    await ingresar(page);
    await page.goto(`/cuotas/cuenta/${residenteId}`);
    const cuenta = page.locator('app-cuenta-corriente');
    await expect(cuenta).toContainText('Debe $ 1.500,50');
    await cuenta.getByRole('link', { name: 'Cargar descuento o interés' }).click();

    const pantalla = page.locator('app-ajuste-cuenta');
    await expect(pantalla).toContainText(`Ana ${apellido}`);
    await expect(pantalla).toContainText('Debe $ 1.500,50');
    // Un descuento no puede superar la deuda: el botón queda deshabilitado y dice por qué.
    await pantalla.getByLabel('Importe').fill('1600');
    await pantalla.getByLabel('Concepto').fill('Descuento de más');
    await pantalla.getByLabel('Concepto').blur();
    await expect(pantalla).toContainText('El descuento no puede superar lo que debe el residente ($ 1.500,50)');
    await expect(pantalla.getByRole('button', { name: 'Cargar' })).toBeDisabled();
    await pantalla.getByLabel('Importe').fill('30,00');
    await pantalla.getByLabel('Concepto').fill('Descuento pronto pago');
    await pantalla.getByRole('button', { name: 'Cargar' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se registró el descuento de $ 30,00' })).toBeVisible();
    await expect(page).toHaveURL(new RegExp(`/cuotas/cuenta/${residenteId}$`));
    await expect(cuenta).toContainText('Debe $ 1.470,50');
    await expect(cuenta.locator('tbody tr').filter({ hasText: 'Descuento pronto pago' })).toContainText('Descuento');

    // Un interés: se elige el tipo en la lista y suma a la deuda.
    await cuenta.getByRole('link', { name: 'Cargar descuento o interés' }).click();
    await pantalla.locator('mat-form-field', { has: page.getByRole('combobox', { name: 'Tipo' }) }).click();
    await page.getByRole('option', { name: /Interés/ }).click();
    await expect(page.locator('.mat-mdc-select-panel')).toHaveCount(0);
    await pantalla.getByLabel('Importe').fill('12,50');
    await pantalla.getByLabel('Concepto').fill('Interés por mora');
    await pantalla.getByRole('button', { name: 'Cargar' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se registró el interés de $ 12,50' })).toBeVisible();
    await expect(cuenta).toContainText('Debe $ 1.483,00');
    await expect(cuenta.locator('tbody tr').filter({ hasText: 'Interés por mora' })).toContainText('Interés');
    const api = await (await page.request.get(`/api/residents/${residenteId}/account`)).json();
    expect(api.balance).toBeCloseTo(1483, 2);
  });
});
