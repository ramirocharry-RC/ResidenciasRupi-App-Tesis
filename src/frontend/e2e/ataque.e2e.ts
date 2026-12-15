import { expect, Page, test } from '@playwright/test';

/**
 * Lista de ataque de HU01 en el navegador, "cómo lo rompería un profesor" (QA, Murat, 13/12):
 * doble clic, botón Atrás, recarga a mitad de formulario, F12, sesión vencida, servidor caído, HTML en los campos.
 * El login admite 5 intentos por minuto por IP, así que las pruebas comparten una sola sesión de administrador.
 */
const admin = process.env['E2E_ADMIN_USER'] ?? 'admin_demo';
const clave = process.env['E2E_ADMIN_PASSWORD'] ?? 'Admin-demo-1';
const CLAVE_NUEVA = 'Clave-larga-1234';
const nombre = () => `e2e_${Date.now() % 1_000_000_000}`;

async function ingresar(page: Page) {
  await page.goto('/');
  // Con la cookie vigente la sesión se restaura sola al cargar: ya está adentro.
  // Se espera a ver cuál de las dos pantallas aparece (sesión restaurada o formulario de ingreso), sin plazos cortos.
  await expect(page.getByText('Administrador: acceso total.').or(page.getByRole('button', { name: 'Ingresar' }))).toBeVisible();
  if (await page.getByText('Administrador: acceso total.').isVisible()) return;
  await page.getByLabel('Usuario').fill(admin);
  await page.getByLabel('Contraseña').fill(clave);
  await page.getByRole('button', { name: 'Ingresar' }).click();
  const limite = page.getByText('Demasiados intentos');
  const dentro = page.getByText('Administrador: acceso total.');
  for (let intento = 0; intento < 3; intento++) { // si se gastaron los 5 intentos del minuto: esperar y repetir
    await expect(dentro.or(limite)).toBeVisible();
    if (!(await limite.isVisible())) break;
    await page.waitForTimeout(62_000);
    await page.getByLabel('Contraseña').fill(clave);
    await page.getByRole('button', { name: 'Ingresar' }).click();
  }
  await expect(dentro).toBeVisible();
}

async function conSesion(page: Page) {
  if (!(await page.getByRole('navigation', { name: 'Menú principal' }).isVisible().catch(() => false))) await ingresar(page);
}

/** Cada módulo es una pantalla propia (D11): el formulario de usuarios está en /usuarios. */
async function irAUsuarios(page: Page) {
  if (!/\/usuarios$/.test(page.url()))
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Usuarios', exact: true }).click();
  await expect(page).toHaveURL(/\/usuarios$/);
  await expect(page.locator('app-usuarios').getByLabel('Usuario (hasta 20 caracteres)')).toBeVisible();
}

/** Espera con tope el botón habilitado; si no, la falla informa qué tienen los campos (diagnóstico para CI). */
async function botonCrearHabilitado(page: Page) {
  const boton = page.getByRole('button', { name: 'Crear usuario' });
  try {
    await expect(boton).toBeEnabled({ timeout: 15_000 });
  } catch (e) {
    const u = await page.getByLabel('Usuario (hasta 20 caracteres)').inputValue().catch(() => '(sin campo)');
    const c = (await page.getByLabel('Contraseña (12 caracteres o más)').inputValue().catch(() => '')).length;
    throw new Error(`Botón deshabilitado: usuario="${u}", largo de contraseña=${c}, url=${page.url()}, carteles=${await page.locator('mat-snack-bar-container').count()}\n${e}`);
  }
}

/** Completa el formulario de alta, una sola vez, dentro de la pantalla de Usuarios, y verifica lo escrito (sin reintentos). */
async function completarAlta(page: Page, user: string, pass: string) {
  await expect(page).toHaveURL(/\/usuarios$/);
  const pantalla = page.locator('app-usuarios');
  await expect(pantalla).toBeVisible();
  const campoUsuario = pantalla.getByLabel('Usuario (hasta 20 caracteres)');
  const campoClave = pantalla.getByLabel('Contraseña (12 caracteres o más)');
  await campoUsuario.fill(user);
  await campoClave.fill(pass);
  await expect(campoUsuario, 'el formulario de Usuarios perdió lo escrito').toHaveValue(user);
  await expect(campoClave, 'el formulario de Usuarios perdió lo escrito').toHaveValue(pass);
}

async function crear(page: Page, user: string, pass = CLAVE_NUEVA) {
  // Cada prueba empieza sin carteles de la anterior (duran 5 s): así el cartel que se mira es el propio.
  await expect(page.locator('mat-snack-bar-container')).toHaveCount(0, { timeout: 8000 });
  await irAUsuarios(page);
  await completarAlta(page, user, pass);
  await botonCrearHabilitado(page);
  await page.getByRole('button', { name: 'Crear usuario' }).click();
}

test.describe('Ataque de profesores a HU01 (navegador)', () => {
  // El login admite 5 intentos por minuto y el resto de los E2E ya gastaron algunos: si hace falta se espera 62 s.
  test.setTimeout(240_000);
  let page: Page;

  test.beforeAll(async ({ browser }) => {
    page = await (await browser.newContext({ viewport: { width: 420, height: 800 } })).newPage();
    await page.goto('/');
  });
  test.afterAll(async () => { await page.context().close(); });

  test('doble clic en Ingresar: un solo pedido de login y se entra sin error', async () => {
    const logins: string[] = [];
    page.on('request', (r) => { if (r.url().includes('/api/auth/login')) logins.push(r.method()); });
    await page.getByLabel('Usuario').fill(admin);
    await page.getByLabel('Contraseña').fill(clave);
    await page.getByRole('button', { name: 'Ingresar' }).dblclick();
    await expect(page.getByText('Administrador: acceso total.')).toBeVisible();
    expect.soft(logins.length, 'el doble clic mandó más de un login (gasta los 5 intentos por minuto)').toBe(1);
  });

  test('doble clic en Crear usuario: un solo pedido y ningún cartel de "ya existe"', async () => {
    await conSesion(page);
    const altas: string[] = [];
    page.on('request', (r) => { if (r.method() === 'POST' && r.url().endsWith('/api/usuarios')) altas.push(r.url()); });
    const user = nombre();
    await irAUsuarios(page);
    await completarAlta(page, user, CLAVE_NUEVA);
    await botonCrearHabilitado(page);
    await page.getByRole('button', { name: 'Crear usuario' }).dblclick();
    await expect(page.locator('mat-snack-bar-container').first()).toBeVisible();
    await expect(page.locator('mat-snack-bar-container')).not.toContainText('ya existe');
    expect.soft(altas.length, 'el doble clic mandó más de un alta').toBe(1);
  });

  test('el cartel de acción realizada desaparece solo a los 5 segundos (entre 4 y 6,5 s)', async () => {
    await conSesion(page);
    await crear(page, nombre());
    const cartel = page.locator('mat-snack-bar-container');
    const t0 = Date.now();
    await expect(cartel).toContainText('Se creó el usuario');
    await page.waitForTimeout(3500);
    await expect(cartel).toBeVisible(); // a los 3,5 s todavía está
    await expect(cartel).toBeHidden({ timeout: 4000 });
    const segundos = (Date.now() - t0) / 1000;
    expect(segundos).toBeGreaterThan(4);
    expect(segundos).toBeLessThan(6.5);
  });

  test('F12: sacar maxlength y habilitar el botón no permite crear un usuario inválido', async () => {
    await conSesion(page);
    const user = 'x'.repeat(30);
    await page.evaluate(() => {
      document.querySelectorAll('input').forEach((i) => i.removeAttribute('maxlength'));
      document.querySelectorAll('button').forEach((b) => b.removeAttribute('disabled'));
    });
    const respuestas: number[] = [];
    page.on('response', (r) => { if (r.request().method() === 'POST' && r.url().endsWith('/api/usuarios')) respuestas.push(r.status()); });
    await irAUsuarios(page);
    await page.getByLabel('Usuario (hasta 20 caracteres)').fill(user);
    await page.getByLabel('Contraseña (12 caracteres o más)').fill('corta');
    await page.getByRole('button', { name: 'Crear usuario' }).click({ force: true });
    await page.waitForTimeout(1500);
    for (const s of respuestas) expect(s).toBeLessThan(500);
    await expect(page.getByText('Se creó el usuario ' + user)).toHaveCount(0);
  });

  test('HTML en el nombre se muestra como texto (no se interpreta) y no ejecuta nada', async () => {
    await conSesion(page);
    let dialogo = false;
    page.on('dialog', async (d) => { dialogo = true; await d.dismiss(); });
    const user = '<b onmouseover=x>' + (Date.now() % 100);
    await crear(page, user.slice(0, 20));
    await expect(page.locator('mat-snack-bar-container').first()).toBeVisible();
    await expect(page.locator('mat-snack-bar-container b')).toHaveCount(0);
    expect(dialogo).toBe(false);
  });

  test('sesión vencida (401 del servidor): mensaje claro y vuelve a pedir ingreso', async () => {
    await page.route('**/api/usuarios', (r) => r.fulfill({ status: 401, contentType: 'application/json', body: '{"mensaje":"Iniciá sesión para continuar"}' }));
    await crear(page, nombre());
    await expect(page.locator('mat-snack-bar-container').first()).toBeVisible();
    // Esperado por la spec de sesión (token de 60 min, sin renovación): al vencer, volver al inicio de sesión.
    await expect.soft(page.getByLabel('Usuario', { exact: true }), 'tras un 401 la app debería volver al login').toBeVisible({ timeout: 3000 });
    await page.unroute('**/api/usuarios');
  });

  test('servidor caído: mensaje amable, sin pantalla rota', async () => {
    await conSesion(page); // la prueba anterior cierra la sesión (401): volver a ingresar
    await page.route('**/api/usuarios', (r) => r.abort());
    await crear(page, nombre());
    await expect(page.locator('mat-snack-bar-container').first()).toContainText('No se pudo conectar');
    await page.unroute('**/api/usuarios');
  });

  test('botón Atrás después de Salir no vuelve a mostrar la pantalla del administrador', async () => {
    if (!(await page.getByRole('button', { name: 'Salir' }).isVisible())) await ingresar(page);
    await page.getByRole('button', { name: 'Salir' }).click();
    await expect(page.getByLabel('Usuario', { exact: true })).toBeVisible();
    await page.goBack().catch(() => undefined);
    await page.goForward().catch(() => undefined);
    await expect(page.getByText('Administrador: acceso total.')).toHaveCount(0);
    await expect(page.getByText('Crear usuario')).toHaveCount(0);
  });

  test('recarga a mitad de formulario: conserva la sesión pero no deja lo escrito ni la contraseña en pantalla', async () => {
    await ingresar(page);
    await irAUsuarios(page);
    await page.getByLabel('Usuario (hasta 20 caracteres)').fill('a_medias');
    await page.getByLabel('Contraseña (12 caracteres o más)').fill(CLAVE_NUEVA);
    await page.reload();
    await expect(page.getByRole('navigation', { name: 'Menú principal' })).toBeVisible();
    await expect(page.getByLabel('Usuario (hasta 20 caracteres)')).toHaveValue('');
    await expect(page.getByLabel('Contraseña (12 caracteres o más)')).toHaveValue('');
    expect(await page.content()).not.toContain(CLAVE_NUEVA);
    expect(await page.evaluate(() => JSON.stringify({ ...localStorage, ...sessionStorage }))).not.toContain('token');
  });
});
