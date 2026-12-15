import { APIRequestContext, expect, Page, test } from '@playwright/test';

/**
 * HU06b CA1 de punta a punta en el navegador (T-HU06b-1, pantalla P-03 Alta de residente):
 * "Dados datos personales y valor de cuota, cuando se da de alta con habitación y cama libres,
 * entonces queda activo y la cama ocupada".
 *
 * El job e2e del CI carga solo schema.sql (sin seed-test.sql), así que la prueba arma su propia residencia y habitación
 * por la API, con datos inventados al estilo de seed-test.sql ("Residencia demo", H1, C1, "Residente Demo"). Nunca datos reales.
 * El login admite 5 intentos por minuto por IP y los otros E2E ya gastan varios: si aparece "Demasiados intentos"
 * se espera 62 s y se repite (como ataque.e2e.ts). El archivo se llama residentes.e2e.ts para correr después de ataque.e2e.ts,
 * cuyo primer test necesita un login sin espera.
 */
const admin = process.env['E2E_ADMIN_USER'] ?? 'admin_demo';
const clave = process.env['E2E_ADMIN_PASSWORD'] ?? 'Admin-demo-1';
const sufijo = () => `${Date.now() % 1_000_000_000}`;

/** Inicia sesión por la API para preparar los datos: la sesión queda en la cookie HttpOnly del contexto (el token ya no viaja en el cuerpo). */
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
  // La sesión por API dejó la cookie vigente: la app la restaura sola al cargar.
  // Se espera a ver cuál de las dos pantallas aparece (sesión restaurada o formulario de ingreso), sin plazos cortos.
  await expect(page.getByText('Administrador: acceso total.').or(page.getByRole('button', { name: 'Ingresar' }))).toBeVisible();
  if (await page.getByText('Administrador: acceso total.').isVisible()) return;
  await page.getByLabel('Usuario').fill(admin);
  await page.getByLabel('Contraseña').fill(clave);
  await page.getByRole('button', { name: 'Ingresar' }).click();
  const limite = page.getByText('Demasiados intentos');
  const dentro = page.getByText('Administrador: acceso total.');
  await expect(dentro.or(limite)).toBeVisible();
  if (await limite.isVisible()) { // ya se gastaron los 5 intentos del minuto: esperar y repetir
    await page.waitForTimeout(62_000);
    await page.getByRole('button', { name: 'Ingresar' }).click();
  }
  await expect(dentro).toBeVisible();
}

/** Elige una opción de un mat-select de la pantalla de alta (las opciones se abren en una capa fuera de la tarjeta). */
async function elegir(page: Page, rotulo: string, opcion: string) {
  // Sin exact: el nombre accesible del mat-select suma el valor elegido al rótulo.
  await page.locator('app-alta-residente').getByRole('combobox', { name: rotulo }).click();
  await page.getByRole('option', { name: opcion }).click();
}

test.describe('Alta de residente (HU06b, P-03) de punta a punta', () => {
  test.setTimeout(180_000);

  test('CA1: con datos personales, cuota y una cama libre, el residente queda dado de alta y la cama ocupada', async ({ page }) => {
    // Datos de prueba propios: una residencia nueva con la habitación H1 y dos camas (C1 y C2), ambas libres.
    await sesionPorApi(page.request);
    const auth = { 'X-Rupi-Csrf': '1' }; // defensa anti-CSRF: los pedidos que escriben con cookie la exigen
    const residencia = `Residencia demo E2E ${sufijo()}`;
    const u = await page.request.post('/api/business-units', { headers: auth, data: { name: residencia, unitType: 'residencia' } });
    expect(u.status(), await u.text()).toBe(201);
    const unidadId = (await u.json()).id as number;
    const h = await page.request.post('/api/rooms', {
      headers: auth, data: { businessUnitId: unidadId, number: 'H1', roomType: 'doble', gender: 'femenino', bedCount: 2 },
    });
    expect(h.status(), await h.text()).toBe(201);

    // La pantalla carga las residencias al ingresar: se ingresa después de crear los datos.
    await ingresar(page);
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Alta de residente', exact: true }).click();
    const alta = page.locator('app-alta-residente');
    await expect(alta.getByText('Alta de residente')).toBeVisible();
    // Sin carteles de pasos anteriores (duran 5 s): el cartel que se mira es el del alta.
    await expect(page.locator('mat-snack-bar-container')).toHaveCount(0, { timeout: 8000 });

    await alta.getByLabel('Nombre', { exact: true }).fill('Residente');
    await alta.getByLabel('Apellido', { exact: true }).fill('Demo E2E');
    await alta.getByLabel('Documento', { exact: true }).fill('DOC-E2E-1');
    await alta.getByLabel('Valor de la cuota', { exact: true }).fill('300,50');
    await elegir(page, 'Residencia', residencia);
    await elegir(page, 'Habitación', 'H1 (doble)');
    await elegir(page, 'Cama', 'H1-C1 (libre)');
    // La fecha se elige en el calendario (el campo es de solo lectura, sin texto libre): el día de hoy.
    await expect(alta.getByLabel('Fecha de inicio', { exact: true })).not.toBeEditable();
    await alta.getByLabel('Fecha de inicio', { exact: true }).click();
    await page.locator('.mat-calendar-body-today').click();

    const guardar = alta.getByRole('button', { name: 'Guardar alta' });
    await expect(guardar).toBeEnabled();
    const respuesta = page.waitForResponse((r) => r.request().method() === 'POST' && r.url().endsWith('/api/residents'));
    await guardar.click();
    expect((await respuesta).status()).toBe(201);

    // Cartel verde con la acción realizada (CA4) y formulario limpio para otra alta en la misma residencia.
    const cartel = page.locator('mat-snack-bar-container');
    await expect(cartel).toContainText(`Se dio de alta a Residente Demo E2E en la cama C1 de la habitación H1 (${residencia})`);
    await expect(alta.getByLabel('Nombre', { exact: true })).toHaveValue('');

    // La cama quedó ocupada: ya no se ofrece en el alta (CA5) y la disponibilidad de HU14 la marca ocupada.
    await elegir(page, 'Habitación', 'H1 (doble)');
    await alta.getByRole('combobox', { name: 'Cama' }).click();
    await expect(page.getByRole('option', { name: 'H1-C2 (libre)' })).toBeVisible();
    await expect(page.getByRole('option', { name: 'H1-C1 (libre)' })).toHaveCount(0);
    await page.keyboard.press('Escape');

    const d = await page.request.get(`/api/beds/availability?unitId=${unidadId}`, { headers: auth });
    expect(d.status()).toBe(200);
    const camas = ((await d.json()).habitaciones as { numero: string; camas: { numero: string; estado: string }[] }[])
      .find((x) => x.numero === 'H1')!.camas;
    expect(camas).toEqual([
      expect.objectContaining({ numero: 'C1', estado: 'ocupada' }),
      expect.objectContaining({ numero: 'C2', estado: 'libre' }),
    ]);

    // HU06c: el residente recién dado de alta se encuentra en la lista por apellido y por documento, con su cama.
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Residentes', exact: true }).click();
    const lista = page.locator('app-lista-residentes');
    await lista.getByLabel('Buscar por nombre o documento').fill('demo e2e');
    const fila = lista.getByRole('row').filter({ hasText: residencia });
    await expect(fila).toContainText(residencia);
    await expect(fila).toContainText('Activo');
    await lista.getByLabel('Buscar por nombre o documento').fill('zzz-nadie-zzz');
    await expect(lista.getByText('No hay residentes que coincidan con la búsqueda')).toBeVisible();

    // HU06c CA2 y CA5: una observación con detalle de deuda se guarda, se muestra el cartel y aparece en la lista.
    await lista.getByLabel('Buscar por nombre o documento').fill('DOC-E2E-1');
    await expect(fila).toContainText(residencia);
    await fila.getByRole('button', { name: 'Observaciones' }).click();
    const panel = lista.getByRole('region', { name: 'Observaciones del residente' });
    await expect(panel).toContainText('Observaciones de Residente Demo E2E');
    await expect(panel).toContainText('Sin observaciones');
    // La fecha viene con la de hoy: no hace falta elegirla.
    await expect(panel.getByLabel('Fecha', { exact: false })).not.toHaveValue('');
    await panel.getByLabel('Observación', { exact: false }).fill('Debe la luz de noviembre');
    await panel.getByLabel('Es un detalle de deuda').check();
    await panel.getByLabel('Importe', { exact: false }).fill('150,50');
    await panel.getByRole('button', { name: 'Guardar observación' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se registró la observación de Residente Demo E2E' })).toBeVisible();
    await expect(panel).toContainText('Debe la luz de noviembre');
    await expect(panel).toContainText('Deuda $ 150,50');

    // HU06d: modificar la ficha y cambiar de cama (C1 a la C2 libre de la misma habitación).
    await fila.getByRole('button', { name: 'Editar' }).click();
    const ficha = lista.locator('app-editar-residente');
    await expect(ficha).toContainText('Ficha de Residente Demo E2E');
    await expect(ficha).toContainText('Cama actual: H1-C1');
    await ficha.getByLabel('Teléfono').fill('351-555-0101');
    await ficha.getByRole('button', { name: 'Guardar ficha' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se modificó la ficha de Residente Demo E2E' })).toBeVisible();
    await ficha.getByRole('combobox', { name: 'Residencia' }).click();
    await page.getByRole('option', { name: residencia }).click();
    await ficha.getByRole('combobox', { name: 'Cama libre' }).click();
    await page.getByRole('option', { name: 'H1-C2 (doble)' }).click();
    await ficha.getByRole('button', { name: 'Cambiar de cama' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se cambió a Residente Demo E2E de la cama C1' })).toBeVisible();
    await expect(ficha).toContainText('Cama actual: H1-C2');
    // La C1 quedó libre: la disponibilidad de HU14 la marca libre y la C2 ocupada.
    const d2 = await page.request.get(`/api/beds/availability?unitId=${unidadId}`, { headers: auth });
    const camas2 = ((await d2.json()).habitaciones as { numero: string; camas: { numero: string; estado: string }[] }[]).find((x) => x.numero === 'H1')!.camas;
    expect(camas2).toEqual([expect.objectContaining({ numero: 'C1', estado: 'libre' }), expect.objectContaining({ numero: 'C2', estado: 'ocupada' })]);

    // Un residente con textos largos (hasta los límites de la ficha) en la misma lista, para forzar el ancho.
    const libresB1 = await (await page.request.get(`/api/residents/available-beds?unitId=${unidadId}`)).json();
    const largo = await page.request.post('/api/residents', { headers: auth, data: {
      firstName: 'Maximiliano Alejandro Sebastián', lastName: 'Villalobosibarrademontenegroquirogafernandezdelatorre', documentNumber: 'DOC-E2E-LARGO-9999',
      phone: '+54 9 351 555-0101 (123456)', monthlyFeeAmount: 1000, bedId: libresB1.camas[0].id, startDate: '2027-03-01' } });
    expect(largo.status(), await largo.text()).toBe(201);
    await lista.getByLabel('Buscar por nombre o documento').fill('');
    await expect(lista.getByRole('row').filter({ hasText: 'Villalobos' })).toBeVisible();
    // Hallazgo B1 del Probador: a 1280 px la tabla no desborda la tarjeta ni corta botones ni columnas.
    await page.setViewportSize({ width: 1280, height: 800 });
    const sobra = await lista.evaluate((n) => { const c = n.querySelector('mat-card') as HTMLElement; return c.scrollWidth - c.clientWidth; });
    expect(sobra, 'la tarjeta de Residentes no debe tener scroll horizontal a 1280 px').toBeLessThanOrEqual(1);
    const anchoPagina = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(anchoPagina, 'la página no debe tener scroll horizontal a 1280 px').toBeLessThanOrEqual(1);
    const tarjeta = await lista.locator('mat-card').boundingBox();
    for (const nombre of ['Alta de residente', 'Observaciones', 'Dar de baja']) {
      const caja = await (nombre === 'Alta de residente' ? lista.getByRole('link', { name: nombre }) : lista.getByRole('row').filter({ hasText: 'Villalobos' }).getByRole('button', { name: nombre })).boundingBox();
      expect(caja, nombre).not.toBeNull();
      expect(caja!.x, nombre).toBeGreaterThanOrEqual(0);
      expect(caja!.x + caja!.width, `${nombre} dentro de la ventana`).toBeLessThanOrEqual(1280);
      // Y dentro de la tarjeta: lo que sobresale queda cortado por ella y el botón no se puede usar.
      expect(caja!.x + caja!.width, `${nombre} dentro de la tarjeta`).toBeLessThanOrEqual(tarjeta!.x + tarjeta!.width + 1);
    }

    // Menor del Probador: los encabezados no se parten en medio de una palabra ("Apelli-do").
    for (const th of await lista.locator('table.lista th').all()) {
      const ok = await th.evaluate((n) => n.scrollWidth <= n.clientWidth + 1 && (n as HTMLElement).getBoundingClientRect().height < 50);
      expect(ok, `encabezado "${await th.innerText()}" en una sola línea y sin cortarse`).toBe(true);
    }

    // Menores del tester: las filas no se estiran (acciones en 3 líneas) y "Inactivo" no se parte en la columna Estado.
    for (const tr of await lista.locator('tbody tr').all()) {
      const alto = (await tr.boundingBox())!.height;
      expect(alto, `fila "${(await tr.innerText()).slice(0, 30)}" de menos de 100 px`).toBeLessThan(100);
      const estado = tr.locator('td.estado');
      expect(await estado.evaluate((n) => { const r = document.createRange(); r.selectNodeContents(n); return r.getClientRects().length; }), `Estado "${await estado.innerText()}" en una línea`).toBe(1);
    }
    // Tester (celular, hasta 600 px): los botones de acción se pueden tocar sin errar: 36 a 40 px de alto y separados al menos 4 px.
    await page.setViewportSize({ width: 390, height: 800 });
    const botonesFila = lista.locator('tbody tr').filter({ hasText: 'Villalobos' }).locator('.acciones-fila button');
    const cajas = await botonesFila.evaluateAll((bs) => bs.map((b) => { const r = b.getBoundingClientRect(); return { x: r.x, y: r.y, w: r.width, h: r.height }; }));
    expect(cajas.length).toBeGreaterThanOrEqual(3);
    for (const c of cajas) expect(c.h, 'alto del botón').toBeGreaterThanOrEqual(36);
    for (const c of cajas) expect(c.h, 'alto del botón').toBeLessThanOrEqual(40);
    for (let i = 0; i < cajas.length; i++) for (let j = i + 1; j < cajas.length; j++) {
      const a = cajas[i], b = cajas[j];
      const sepX = Math.max(b.x - (a.x + a.w), a.x - (b.x + b.w)); const sepY = Math.max(b.y - (a.y + a.h), a.y - (b.y + b.h));
      expect(Math.max(sepX, sepY), 'separación entre botones vecinos').toBeGreaterThanOrEqual(4);
    }
    await page.setViewportSize({ width: 1280, height: 800 });
    await lista.getByLabel('Buscar por nombre o documento').fill('DOC-E2E-1');
    await expect(fila).toHaveCount(1);
    await expect(fila).toContainText(residencia);

    // HU11: dar de baja desde la lista (con confirmación); la cama queda libre y el residente figura inactivo.
    await fila.getByRole('button', { name: 'Dar de baja' }).click();
    const baja = lista.getByRole('region', { name: 'Dar de baja' });
    await expect(baja).toContainText('¿Dar de baja a Residente Demo E2E?');
    await baja.getByRole('button', { name: 'Confirmar baja' }).click();
    await expect(page.locator('mat-snack-bar-container').filter({ hasText: 'Se dio de baja a Residente Demo E2E' })).toBeVisible();
    // Sin cama ya no figura la residencia: la fila se busca por el documento.
    const filaBaja = lista.getByRole('row').filter({ hasText: 'DOC-E2E-1' });
    await expect(filaBaja).toContainText('Inactivo');
    await expect(filaBaja.getByRole('button', { name: 'Dar de baja' })).toHaveCount(0);
    // Tester (celular): "Inactivo" tampoco se parte en dos líneas a 390 px.
    await page.setViewportSize({ width: 390, height: 800 });
    const estadoCel = filaBaja.locator('td.estado');
    expect(await estadoCel.evaluate((n) => { const r = document.createRange(); r.selectNodeContents(n); return r.getClientRects().length; }), `Estado "${await estadoCel.innerText()}" en una línea a 390 px`).toBe(1);
    await page.setViewportSize({ width: 1280, height: 800 });
    const d3 = await page.request.get(`/api/beds/availability?unitId=${unidadId}`, { headers: auth });
    const camas3 = ((await d3.json()).habitaciones as { numero: string; camas: { numero: string; estado: string }[] }[]).find((x) => x.numero === 'H1')!.camas;
    // La C2 quedó libre; la C1 la ocupa el residente de textos largos.
    expect(camas3).toEqual([expect.objectContaining({ numero: 'C1', estado: 'ocupada' }), expect.objectContaining({ numero: 'C2', estado: 'libre' })]);
  });
});
