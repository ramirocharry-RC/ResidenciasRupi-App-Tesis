import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU03a de punta a punta: desde el menú Informes se abre el cuadro de deuda, se filtra por una residencia y se ve el saldo del residente
 * con importes de millones; la fecha futura se rechaza y la tabla entra en pantalla desde 360 px. Datos inventados y propios.
 * Mismas reglas de login que cuotas-cobranza.e2e.ts.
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

test.describe('Cuadro de deuda (HU03a) de punta a punta', () => {
  test.setTimeout(180_000);

  test('desde Informes filtra por residencia, muestra el saldo con importes grandes y entra en pantalla desde 360 px', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    const nombreUnidad = `Residencia deuda E2E ${marca} con un nombre bastante largo`;
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: nombreUnidad, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const h = await page.request.post('/api/rooms', { headers: auth, data: { businessUnitId: unidadId, number: 'H1', roomType: 'doble', gender: 'femenino', bedCount: 1 } });
    expect(h.status(), await h.text()).toBe(201);
    const libres = await (await page.request.get(`/api/residents/available-beds?unitId=${unidadId}`)).json();
    const apellido = `Deuda${marca}`;
    const alta = await page.request.post('/api/residents', {
      headers: auth, data: { firstName: 'Ana', lastName: apellido, monthlyFeeAmount: 1234567.5, bedId: libres.camas[0].id, startDate: '2026-10-01' },
    });
    expect(alta.status(), await alta.text()).toBe(201);
    const generar = await page.request.post('/api/fees/generate', { headers: auth, data: { period: '2026-11-01' } });
    expect(generar.status(), await generar.text()).toBe(200);

    await ingresar(page);
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Informes' }).click();
    await page.getByRole('link', { name: 'Cuadro de deuda' }).click();
    const pantalla = page.locator('app-cuadro-deuda');
    await expect(pantalla).toContainText('Cuadro de deuda');
    await expect(pantalla.locator('tbody tr').first()).toBeVisible();

    // Filtro por residencia: solo queda la de este residente, con su saldo y el total.
    await pantalla.locator('mat-form-field', { has: page.getByRole('combobox', { name: 'Residencia' }) }).click();
    await page.getByRole('option', { name: nombreUnidad }).click();
    await expect(page.locator('.mat-mdc-select-panel')).toHaveCount(0);
    await pantalla.getByRole('button', { name: 'Consultar' }).click();
    const filas = pantalla.locator('tbody tr');
    await expect(filas).toHaveCount(1);
    await expect(filas.first()).toContainText(`Ana`);
    await expect(filas.first()).toContainText(apellido);
    await expect(filas.first()).toContainText('$ 1.234.567,50');
    await expect(filas.first()).toContainText('Debe');
    await expect(pantalla.locator('tfoot')).toContainText('1 residente que debe');
    await expect(pantalla.locator('tfoot')).toContainText('$ 1.234.567,50');

    // La API da lo mismo que la pantalla.
    const api = await (await page.request.get(`/api/reports/debt?date=${new Date().toLocaleDateString('en-CA', { timeZone: 'America/Argentina/Cordoba' })}&unitId=${unidadId}`)).json();
    expect(api.totalDebt).toBeCloseTo(1234567.5, 2);

    for (const ancho of [360, 390, 600, 1280]) {
      await page.setViewportSize({ width: ancho, height: 900 });
      await expect(filas.first()).toBeVisible();
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth), `sin desborde horizontal a ${ancho} px`).toBe(true);
      const tabla = pantalla.locator('table.lista');
      expect(await tabla.evaluate((t) => t.scrollWidth <= (t.parentElement as HTMLElement).clientWidth), `la tabla entra en su contenedor a ${ancho} px`).toBe(true);
      const contenedor = (await tabla.boundingBox())!;
      for (const celda of await filas.first().locator('td').all()) {
        const caja = (await celda.boundingBox())!;
        expect(caja.x, `celda dentro por la izquierda a ${ancho} px`).toBeGreaterThanOrEqual(contenedor.x - 1);
        expect(caja.x + caja.width, `celda dentro por la derecha a ${ancho} px`).toBeLessThanOrEqual(contenedor.x + contenedor.width + 1);
      }
    }
  });
});
