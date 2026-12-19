import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU02b de punta a punta: ver los residentes activos con una cuota, confirmar y comprobar que la ficha cambió. Datos inventados y propios:
 * una residencia nueva con dos residentes con una cuota única. Mismas reglas de login que residentes.e2e.ts.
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

test.describe('Actualizar cuotas en bloque (HU02b) de punta a punta', () => {
  test.setTimeout(180_000);

  test('ver el listado, confirmar y comprobar que las fichas tienen la cuota nueva', async ({ page }) => {
    await sesionPorApi(page.request);
    const marca = sufijo();
    const actual = 1_000_000 + (Number(marca) % 800_000) + 0.37; // valor propio: solo estos dos residentes lo tienen
    const nuevo = actual + 10;
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: `Residencia bloque E2E ${marca}`, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const h = await page.request.post('/api/rooms', { headers: auth, data: { businessUnitId: unidadId, number: 'H1', roomType: 'doble', gender: 'femenino', bedCount: 2 } });
    expect(h.status(), await h.text()).toBe(201);
    const libres = await (await page.request.get(`/api/residents/available-beds?unitId=${unidadId}`)).json();
    const ids: number[] = [];
    for (const [i, nombre] of ['Ana', 'Beto'].entries()) {
      const alta = await page.request.post('/api/residents', {
        headers: auth, data: { firstName: nombre, lastName: `Bloque${marca}`, documentNumber: `BL${marca}${i}`, monthlyFeeAmount: actual, bedId: libres.camas[i].id, startDate: '2027-01-01' },
      });
      expect(alta.status(), await alta.text()).toBe(201);
      ids.push((await alta.json()).id as number);
    }

    // Cuotas ya generadas de marzo y abril de 2027: solo las pendientes del mes elegido (marzo) tienen que cambiar.
    for (const periodo of ['2027-03-01', '2027-04-01']) {
      const g = await page.request.post('/api/fees/generate', { headers: auth, data: { period: periodo } });
      expect(g.status(), await g.text()).toBe(200);
    }

    await ingresar(page);
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Cuotas', exact: true }).click();
    await page.locator('app-cuotas').getByRole('link', { name: 'Actualizar cuotas en bloque' }).click();
    const pantalla = page.locator('app-actualizar-cuotas');
    await expect(pantalla.getByText('Actualizar cuotas en bloque').first()).toBeVisible();

    await pantalla.getByLabel('Cuota actual').fill(String(actual).replace('.', ','));
    await pantalla.getByRole('combobox', { name: 'Mes del período' }).click();
    await page.getByRole('option', { name: 'Marzo' }).click();
    await pantalla.getByRole('combobox', { name: 'Año del período' }).click();
    await page.getByRole('option', { name: '2027' }).click();
    await pantalla.getByRole('button', { name: 'Ver residentes' }).click();
    await expect(pantalla).toContainText('2 residentes activos pagan');
    await expect(pantalla).toContainText(`Bloque${marca}`);
    await pantalla.getByLabel('Cuota nueva').fill(String(actual).replace('.', ','));
    await expect(pantalla).toContainText('igual al actual');
    await expect(pantalla.getByRole('button', { name: 'Actualizar', exact: true })).toBeDisabled();
    await pantalla.getByLabel('Cuota nueva').fill(String(nuevo).replace('.', ','));
    await pantalla.getByRole('button', { name: 'Actualizar', exact: true }).click();
    await expect(pantalla).toContainText('¿Actualizar la cuota de 2 residentes');
    await expect(pantalla).toContainText('2 cuotas pendientes de Marzo de 2027');
    await pantalla.getByRole('button', { name: 'Confirmar' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se actualizó la cuota de 2 residentes' })).toBeVisible();

    for (const id of ids) {
      const r = await page.request.get(`/api/residents/${id}`);
      expect(r.status()).toBe(200);
      expect(Number((await r.json()).monthlyFeeAmount)).toBeCloseTo(nuevo, 2);
    }
    // La cuota de marzo cambió con la ficha; la de abril sigue con el valor anterior.
    for (const [periodo, esperado] of [['2027-03-01', nuevo], ['2027-04-01', actual]] as const) {
      const lista = await (await page.request.get(`/api/fees?period=${periodo}&buscar=Bloque${marca}&tamano=10`)).json();
      expect(lista.items.length).toBe(2);
      for (const c of lista.items) expect(Number(c.amount)).toBeCloseTo(esperado, 2);
    }
    // El listado con el valor viejo ya no tiene a nadie.
    await pantalla.getByLabel('Cuota actual').fill(String(actual).replace('.', ','));
    await pantalla.getByRole('button', { name: 'Ver residentes' }).click();
    await expect(pantalla).toContainText('No hay residentes activos con esa cuota');
  });
});
