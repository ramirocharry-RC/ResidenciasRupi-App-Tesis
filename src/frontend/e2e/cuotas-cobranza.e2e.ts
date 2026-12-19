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
    // Período: mes y año en dos selects acotados a 2000-2100 (no un campo de texto que cambia según el navegador).
    await expect(pantalla.getByLabel('Mes del período')).toContainText('Marzo');
    await expect(pantalla.getByLabel('Año del período')).toContainText('2027');
    await expect(pantalla.locator('input[type=month]')).toHaveCount(0);
    await pantalla.getByLabel('Operación').click();
    await page.getByRole('option', { name: `Cobro efectivo E2E ${marca}` }).click();
    // Efectivo sin planilla: no se puede registrar.
    await pantalla.getByLabel('Importe').fill('200,50');
    await pantalla.getByLabel('Nº de planilla').focus();
    await pantalla.getByLabel('Importe').focus();
    await expect(pantalla.getByRole('button', { name: 'Registrar cobranza' })).toBeDisabled();
    await expect(pantalla).toContainText('Falta el nº de planilla');
    // Celular (390 px): el mensaje largo del importe no tapa el campo que sigue.
    await page.setViewportSize({ width: 390, height: 900 });
    // El rótulo del mes no se corta a 390 px.
    const rotuloMes = pantalla.locator('mat-form-field', { has: page.getByLabel('Mes del período') }).locator('mat-label');
    expect(await rotuloMes.evaluate((e) => e.scrollWidth <= e.clientWidth), 'el rótulo «Mes» entra entero').toBe(true);
    await pantalla.getByLabel('Importe').fill('abc');
    await pantalla.getByLabel('Nº de planilla').focus();
    const error = pantalla.locator('mat-form-field', { has: page.getByLabel('Importe') }).locator('mat-error');
    await expect(error).toBeVisible();
    const siguiente = pantalla.locator('mat-form-field', { has: page.getByLabel('Nº de planilla') });
    const eBox = (await error.boundingBox())!;
    const sBox = (await siguiente.boundingBox())!;
    expect(eBox.y + eBox.height, 'el mensaje del importe termina antes de que empiece el campo siguiente').toBeLessThanOrEqual(sBox.y + 1);
    await page.setViewportSize({ width: 1280, height: 800 });
    await pantalla.getByLabel('Importe').fill('200,50');
    await pantalla.getByLabel('Nº de planilla').fill('15');
    await pantalla.getByRole('button', { name: 'Registrar cobranza' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se registró la cobranza de $ 200,50' })).toBeVisible();
    // Al registrar se pasa a «Aplicar cobranza»: la cuota se ve con su SALDO y se le aplican 100,00 de los 200,50.
    await expect(page).toHaveURL(/\/cuotas\/aplicar\/\d+$/);
    const movimientoId = Number(/\/aplicar\/(\d+)$/.exec(page.url())![1]);
    const aplicar = page.locator('app-aplicar-cobranza');
    await expect(aplicar).toContainText(`Ana ${apellido}`);
    await expect(aplicar).toContainText('Por aplicar $ 200,50');
    await expect(aplicar.locator('li').filter({ hasText: 'Saldo $ 1.500,50' })).toHaveCount(1);
    // Celular (390 px): la pantalla no se desborda hacia los costados.
    // La línea de saldo y el campo «Importe a aplicar» no se pisan.
    const lineaSaldo = aplicar.locator('li .importes').first();
    const campoImporte = aplicar.locator('li mat-form-field').first();
    expect((await lineaSaldo.boundingBox())!.y + (await lineaSaldo.boundingBox())!.height).toBeLessThanOrEqual((await campoImporte.boundingBox())!.y);
    await expect(aplicar.locator('li')).toContainText('vence ');
    await expect(aplicar.locator('li')).toContainText(/vence \d{2}\/\d{2}\/\d{4}/);
    await page.setViewportSize({ width: 390, height: 900 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth), 'sin desborde horizontal a 390 px').toBe(true);
    await page.setViewportSize({ width: 1280, height: 800 });
    await aplicar.locator('input[data-cuota]').first().fill('100');
    await expect(aplicar).toContainText('Por aplicar $ 100,50');
    await aplicar.getByRole('button', { name: 'Aplicar' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se aplicaron $ 100,00 de la cobranza a 1 cuota' })).toBeVisible();
    await expect(page).toHaveURL(/\/cuotas$/);
    const despues = await (await page.request.get(`/api/collections/${movimientoId}/apply`)).json();
    expect(despues.remaining).toBeCloseTo(100.5, 2);
    expect(despues.fees, 'la cuota a la que esta cobranza ya se aplicó no se ofrece de nuevo').toHaveLength(0);

    const ctx = await (await page.request.get(`/api/residents/${residenteId}/collections/context`)).json();
    // El saldo cuenta la cuota generada (1.500,50) menos lo cobrado (200,50). Antes ignoraba las cuotas y mostraba «a favor» a quien debía (HU07c1, ADR-012).
    expect(ctx.balance).toBeCloseTo(1300, 2);
    const cuenta = await (await page.request.get(`/api/residents/${residenteId}/account`)).json();
    expect(cuenta.balance).toBeCloseTo(1300, 2);
    expect(cuenta.items.map((i: { kind: string }) => i.kind)).toEqual(['pago', 'cargo']); // por fecha: el pago es de hoy y la cuota de marzo de 2027
    // Pantalla de la cuenta corriente (HU07c1): se abre desde la lista de cuotas y muestra lo mismo que la API.
    const lista2 = page.locator('app-cuotas');
    await lista2.getByLabel('Mes').fill('2027-03');
    await lista2.getByLabel('Buscar por residente').fill(apellido);
    await lista2.getByRole('row').filter({ hasText: apellido }).getByRole('link', { name: 'Cuenta corriente' }).click();
    await expect(page).toHaveURL(new RegExp(`/cuotas/cuenta/${residenteId}$`));
    const pantallaCuenta = page.locator('app-cuenta-corriente');
    await expect(pantallaCuenta).toContainText(`Ana ${apellido}`);
    await expect(pantallaCuenta).toContainText('Cuotas y cargos $ 1.500,50');
    await expect(pantallaCuenta).toContainText('Pagos $ 200,50');
    await expect(pantallaCuenta).toContainText('Debe $ 1.300,00');
    await expect(pantallaCuenta.locator('tbody tr')).toHaveCount(2);
    // Celular (390 px): la columna «Saldo» se ve entera, sin desborde horizontal (tester 19/12).
    await page.setViewportSize({ width: 390, height: 900 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth), 'sin desborde horizontal a 390 px').toBe(true);
    for (const celda of await pantallaCuenta.locator('tbody tr td').all()) {
      const caja = (await celda.boundingBox())!;
      expect(caja.x + caja.width, 'cada celda de la cuenta entra en la pantalla').toBeLessThanOrEqual(390);
    }
    expect(await pantallaCuenta.locator('tbody tr').first().locator('td[data-label=Saldo]').evaluate((c) => getComputedStyle(c, '::before').content), 'a 390 px el saldo lleva su rótulo').toContain('Saldo');
    await page.setViewportSize({ width: 1280, height: 800 });
    await pantallaCuenta.getByRole('link', { name: 'Volver a Cuotas' }).click();
    await expect(page).toHaveURL(/\/cuotas$/);
  });

  test('un id de residente inválido o inexistente muestra el aviso en vez de una pantalla vacía', async ({ page }) => {
    await sesionPorApi(page.request);
    await ingresar(page);
    for (const id of ['abc', '0', '99999999']) {
      await page.goto(`/cuotas/cobranza/${id}`);
      await expect(page.locator('app-registrar-cobranza')).toContainText('El residente no existe');
      await expect(page.locator('app-registrar-cobranza form')).toHaveCount(0);
    }
    for (const id of ['abc', '0', '99999999']) {
      await page.goto(`/cuotas/cuenta/${id}`);
      await expect(page.locator('app-cuenta-corriente')).toContainText('El residente no existe');
      await expect(page.locator('app-cuenta-corriente table')).toHaveCount(0);
    }
  });
});
