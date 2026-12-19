import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU03b de punta a punta: desde el menú Informes se abre el cuadro mensual, se filtra por una residencia y un tipo y se ven los conceptos y los totales
 * con importes de millones; las tablas entran en pantalla desde 360 px. Datos inventados y propios (movimientos de marzo de 2026).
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

test.describe('Cuadro mensual (HU03b) de punta a punta', () => {
  test.setTimeout(180_000);

  test('desde Informes filtra por residencia y tipo, muestra conceptos y totales con importes grandes y entra en pantalla desde 360 px', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    const nombreUnidad = `Residencia mensual E2E ${marca} con un nombre bastante largo`;
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: nombreUnidad, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const monedas = await (await page.request.get('/api/currencies')).json() as { id: number; code: string }[];
    const ars = monedas.find((m) => m.code === 'ARS') ?? await (await page.request.post('/api/currencies', { headers: auth, data: { code: 'ARS', name: 'Peso argentino' } })).json();
    const gi = await page.request.post('/api/cash-operation-groups', { headers: auth, data: { name: `Ingresos mensual ${marca}`, isHeader: false, isIncome: true } });
    const ge = await page.request.post('/api/cash-operation-groups', { headers: auth, data: { name: `Egresos mensual ${marca}`, isHeader: false, isIncome: false } });
    const oi = await page.request.post('/api/cash-operations', { headers: auth, data: { cashOperationGroupId: (await gi.json()).id, name: `Cobro mensual ${marca}`, isCash: true } });
    const oe = await page.request.post('/api/cash-operations', { headers: auth, data: { cashOperationGroupId: (await ge.json()).id, name: `Luz mensual ${marca}`, isCash: true } });
    const ingreso = (await oi.json()).id as number;
    const egreso = (await oe.json()).id as number;
    const mov = async (operacion: number, importe: number, fecha: string) => {
      const r = await page.request.post('/api/cash-movements', {
        headers: auth, data: { businessUnitId: unidadId, cashOperationId: operacion, currencyId: ars.id, movementDate: fecha, amount: importe, receiptNumber: '7', paidTo: null, observations: 'Movimiento de prueba' },
      });
      expect(r.status(), await r.text()).toBe(201);
      return (await r.json()).id as number;
    };
    await mov(ingreso, 1234567.5, '2026-03-02');
    await mov(ingreso, 2000000, '2026-03-20');
    await mov(egreso, 987654.25, '2026-03-10');
    const anulado = await mov(ingreso, 555, '2026-03-12');
    expect((await page.request.post(`/api/cash-movements/${anulado}/void`, { headers: auth })).status()).toBe(200);
    await mov(ingreso, 999, '2026-02-28');   // otro mes: no entra

    await ingresar(page);
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Informes' }).click();
    await page.getByRole('link', { name: 'Cuadro mensual' }).click();
    const pantalla = page.locator('app-cuadro-mensual');
    await expect(pantalla).toContainText('Cuadro mensual');

    const campo = (nombre: string) => pantalla.locator('mat-form-field', { has: page.getByRole('combobox', { name: nombre }) });
    await campo('Mes').click();
    await page.getByRole('option', { name: 'Marzo' }).click();
    await expect(page.locator('.mat-mdc-select-panel')).toHaveCount(0);
    await pantalla.getByLabel('Año').fill('2026');
    await campo('Residencia').click();
    await page.getByRole('option', { name: nombreUnidad }).click();
    await expect(page.locator('.mat-mdc-select-panel')).toHaveCount(0);
    await pantalla.getByRole('button', { name: 'Consultar' }).click();

    const filas = pantalla.locator('table.lista:not(.totales) tbody tr');
    await expect(filas).toHaveCount(2);
    await expect(filas.filter({ hasText: `Cobro mensual ${marca}` })).toContainText('$ 3.234.567,50');
    await expect(filas.filter({ hasText: `Cobro mensual ${marca}` })).toContainText('Ingreso');
    await expect(filas.filter({ hasText: `Luz mensual ${marca}` })).toContainText('$ 987.654,25');
    const total = pantalla.locator('table.totales tbody tr');
    await expect(total).toHaveCount(1);
    await expect(total).toContainText('$ 3.234.567,50');
    await expect(total).toContainText('$ 987.654,25');
    await expect(total).toContainText('$ 2.246.913,25');
    await expect(pantalla).toContainText('1 movimiento anulado no se suma');

    // La API da lo mismo que la pantalla.
    const api = await (await page.request.get(`/api/reports/monthly?period=2026-03&unitId=${unidadId}`)).json();
    expect(api.totales[0].neto).toBeCloseTo(2246913.25, 2);

    // Solo egresos.
    await campo('Tipo').click();
    await page.getByRole('option', { name: 'Egreso', exact: true }).click();
    await expect(page.locator('.mat-mdc-select-panel')).toHaveCount(0);
    await pantalla.getByRole('button', { name: 'Consultar' }).click();
    await expect(filas).toHaveCount(1);
    await expect(filas.first()).toContainText(`Luz mensual ${marca}`);

    await campo('Tipo').click();
    await page.getByRole('option', { name: 'Ingresos y egresos' }).click();
    await expect(page.locator('.mat-mdc-select-panel')).toHaveCount(0);
    await pantalla.getByRole('button', { name: 'Consultar' }).click();
    await expect(filas).toHaveCount(2);
    for (const ancho of [360, 390, 600, 1280]) {
      await page.setViewportSize({ width: ancho, height: 900 });
      await expect(filas.first()).toBeVisible();
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth), `sin desborde horizontal a ${ancho} px`).toBe(true);
      for (const tabla of await pantalla.locator('table.lista').all()) {
        expect(await tabla.evaluate((t) => t.scrollWidth <= (t.parentElement as HTMLElement).clientWidth), `la tabla entra en su contenedor a ${ancho} px`).toBe(true);
        const contenedor = (await tabla.boundingBox())!;
        for (const celda of await tabla.locator('tbody tr').first().locator('td').all()) {
          const caja = (await celda.boundingBox())!;
          expect(caja.x, `celda dentro por la izquierda a ${ancho} px`).toBeGreaterThanOrEqual(contenedor.x - 1);
          expect(caja.x + caja.width, `celda dentro por la derecha a ${ancho} px`).toBeLessThanOrEqual(contenedor.x + contenedor.width + 1);
        }
      }
    }
  });
});
