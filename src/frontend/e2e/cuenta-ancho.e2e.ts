import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * La cuenta corriente en pantallas angostas (tester 19/12): con importes de miles y saldos negativos, cada celda de «Saldo» (y de «Importe») queda completa y
 * dentro de la pantalla, sin desborde horizontal, desde 360 hasta 600 px de ancho. Datos inventados y propios. Mismas reglas de login que cuotas-cobranza.e2e.ts.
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

test.describe('Cuenta corriente en pantallas angostas', () => {
  test.setTimeout(180_000);

  test('con importes de miles y saldo negativo, el saldo se ve completo de 360 a 600 px', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: `Residencia ancho E2E ${marca}`, unitType: 'residencia' } });
    const unidadId = (await u.json()).id as number;
    await page.request.post('/api/rooms', { headers: auth, data: { businessUnitId: unidadId, number: 'H1', roomType: 'doble', gender: 'femenino', bedCount: 1 } });
    const libres = await (await page.request.get(`/api/residents/available-beds?unitId=${unidadId}`)).json();
    const alta = await page.request.post('/api/residents', {
      headers: auth, data: { firstName: 'Ana', lastName: `Ancho${marca}`, monthlyFeeAmount: 1234567.89, bedId: libres.camas[0].id, startDate: '2027-01-01' },
    });
    expect(alta.status(), await alta.text()).toBe(201);
    const residenteId = (await alta.json()).id as number;
    expect((await page.request.post('/api/fees/generate', { headers: auth, data: { period: '2027-03-01' } })).status()).toBe(200);
    // Un descuento y un interés de miles, y un pago mayor que la deuda: el saldo queda negativo.
    const g = await page.request.post('/api/cash-operation-groups', { headers: auth, data: { name: `Ingresos ancho ${marca}`, isHeader: false, isIncome: true } });
    const o = await page.request.post('/api/cash-operations', { headers: auth, data: { cashOperationGroupId: (await g.json()).id, name: `Cobro ancho ${marca}`, isCash: true } });
    const monedas = await (await page.request.get('/api/currencies')).json() as { id: number; code: string }[];
    const ars = monedas.find((m) => m.code === 'ARS') ?? await (await page.request.post('/api/currencies', { headers: auth, data: { code: 'ARS', name: 'Peso argentino' } })).json();
    const cobro = await page.request.post(`/api/residents/${residenteId}/collections`, {
      headers: auth, data: { businessUnitId: unidadId, cashOperationId: (await o.json()).id, currencyId: ars.id, movementDate: '2027-03-05', period: '2027-03-01', amount: 2000000, receiptNumber: '15' },
    });
    expect(cobro.status(), await cobro.text()).toBe(201);
    expect((await page.request.post(`/api/residents/${residenteId}/entries`, { headers: auth, data: { kind: 'interes', amount: 1234567.89, concept: 'Interés por mora de importe grande', date: '2027-03-06' } })).status()).toBe(201);

    await ingresar(page);
    for (const ancho of [360, 390, 480, 600]) {
      await page.setViewportSize({ width: ancho, height: 900 });
      await page.goto(`/cuotas/cuenta/${residenteId}`);
      const cuenta = page.locator('app-cuenta-corriente');
      await expect(cuenta.locator('tbody tr')).toHaveCount(3);
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth), `sin desborde horizontal a ${ancho} px`).toBe(true);
      const contenedor = (await cuenta.locator('mat-card-content').boundingBox())!;
      const tabla = cuenta.locator('table');
      expect(await tabla.evaluate((t) => t.scrollWidth <= (t.parentElement as HTMLElement).clientWidth), `la tabla entra en su contenedor a ${ancho} px`).toBe(true);
      // Cada celda de importe y de saldo se ve completa: dentro del contenedor y sin texto recortado.
      for (const columna of [3, 4]) {
        const celdas = cuenta.locator(`tbody tr td:nth-child(${columna})`);
        for (let i = 0; i < 3; i++) {
          const celda = celdas.nth(i);
          const caja = (await celda.boundingBox())!;
          expect(caja.x, `celda ${columna}/${i} dentro por la izquierda a ${ancho} px`).toBeGreaterThanOrEqual(contenedor.x - 1);
          expect(caja.x + caja.width, `celda ${columna}/${i} dentro por la derecha a ${ancho} px`).toBeLessThanOrEqual(contenedor.x + contenedor.width + 1);
          expect(await celda.evaluate((c) => c.scrollWidth <= c.clientWidth), `celda ${columna}/${i} sin texto recortado a ${ancho} px`).toBe(true);
        }
      }
      // Por fecha: la cuota (+1.234.567,89), el pago de 2.000.000,00 (saldo negativo) y el interés.
      await expect(cuenta.locator('tbody tr td:nth-child(4)').nth(1)).toContainText('- $ 765.432,11');
    }
  });
});
