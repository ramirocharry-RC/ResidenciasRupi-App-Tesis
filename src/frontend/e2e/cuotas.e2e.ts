import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU07a y HU08 de punta a punta: generar las cuotas de un mes, verlas en la pantalla y corregir el vencimiento y el concepto
 * de una pendiente. Datos inventados y propios (una residencia nueva con un residente con cama). Mismas reglas de login que residentes.e2e.ts.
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

test.describe('Cuotas (HU07a y HU08) de punta a punta', () => {
  test.setTimeout(180_000);

  test('generar el mes, ver la cuota con su concepto y corregir el vencimiento', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: `Residencia cuotas E2E ${marca}`, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const h = await page.request.post('/api/rooms', { headers: auth, data: { businessUnitId: unidadId, number: 'H1', roomType: 'doble', gender: 'femenino', bedCount: 1 } });
    expect(h.status(), await h.text()).toBe(201);
    const libres = await (await page.request.get(`/api/residents/available-beds?unitId=${unidadId}`)).json();
    const apellido = `Cuotas${marca}`;
    const alta = await page.request.post('/api/residents', {
      headers: auth, data: { firstName: 'Ana', lastName: apellido, monthlyFeeAmount: 1500.5, bedId: libres.camas[0].id, startDate: '2027-01-01' },
    });
    expect(alta.status(), await alta.text()).toBe(201);

    await ingresar(page);
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Cuotas', exact: true }).click();
    const pantalla = page.locator('app-cuotas');
    await expect(pantalla.getByText('Cuotas', { exact: true }).first()).toBeVisible();
    await pantalla.getByLabel('Mes').fill('2027-03');
    await pantalla.getByLabel('Buscar por residente').fill(apellido);
    await expect(pantalla.getByText('No hay cuotas que coincidan con la búsqueda')).toBeVisible();

    await pantalla.getByRole('button', { name: 'Generar cuotas del mes' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se generaron' })).toBeVisible();
    const fila = pantalla.getByRole('row').filter({ hasText: apellido });
    await expect(fila).toContainText('Alquiler mensual / Marzo');
    await expect(fila).toContainText('1.500,50');
    await expect(fila).toContainText('10/03/2027');
    await expect(fila).toContainText('Pendiente');

    // Repetir el mes no duplica (HU07a CA3).
    await pantalla.getByRole('button', { name: 'Generar cuotas del mes' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'ya estaban generadas' })).toBeVisible();
    await expect(pantalla.getByRole('row').filter({ hasText: apellido })).toHaveCount(1);

    // HU08 CA2: se corrige el concepto de la cuota pendiente.
    await fila.getByRole('button', { name: 'Corregir' }).click();
    const panel = pantalla.getByRole('region', { name: 'Corregir cuota' });
    await panel.getByLabel('Concepto').fill('Alquiler mensual / Marzo (prórroga)');
    await panel.getByRole('button', { name: 'Guardar corrección' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se corrigió la cuota de 03/2027' })).toBeVisible();
    await expect(fila).toContainText('Alquiler mensual / Marzo (prórroga)');
  });
});
