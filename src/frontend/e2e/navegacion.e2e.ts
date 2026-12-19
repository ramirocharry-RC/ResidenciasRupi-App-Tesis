import { expect, Page, test } from '@playwright/test';

/**
 * Navegación (nav-mapa.mmd, criterio D11): cada módulo es una pantalla en su propia ruta, protegida y presente
 * en el menú solo con permiso. Datos de prueba inventados. El archivo se llama navegacion.e2e.ts para correr después de
 * ataque.e2e.ts y residentes.e2e.ts (el login admite 5 intentos por minuto por IP: si aparece "Demasiados intentos" se espera y se repite).
 */
const admin = process.env['E2E_ADMIN_USER'] ?? 'admin_demo';
const clave = process.env['E2E_ADMIN_PASSWORD'] ?? 'Admin-demo-1';
const sufijo = () => `${Date.now() % 1_000_000_000}`;

/** Todas las pantallas del Administrador: [texto del menú, ruta, título de la pestaña]. */
const PANTALLAS: [string, string, string][] = [
  ['Inicio', '/', 'Inicio'],
  ['Usuarios', '/usuarios', 'Usuarios'],
  ['Residencias', '/residencias', 'Residencias'],
  ['Habitaciones', '/habitaciones', 'Habitaciones y camas'],
  ['Residentes', '/residentes', 'Residentes'],
  ['Alta de residente', '/residentes/alta', 'Alta de residente'],
  ['Reservas', '/reservas', 'Reservas'],
  ['Cuotas', '/cuotas', 'Cuotas'],
  ['Caja', '/caja', 'Caja'],
  ['Impuestos', '/impuestos', 'Impuestos y servicios'],
  ['Informes', '/informes', 'Informes'],
  ['Empleados', '/empleados', 'Empleados'],
  ['Configuración', '/configuracion', 'Configuración'],
  ['Historial', '/historial', 'Historial'],
];

async function ingresar(page: Page, usuario: string, contrasena: string, visible: string) {
  await page.goto('/');
  await page.getByLabel('Usuario').fill(usuario);
  await page.getByLabel('Contraseña').fill(contrasena);
  await page.getByRole('button', { name: 'Ingresar' }).click();
  const limite = page.getByText('Demasiados intentos');
  const dentro = page.getByRole('navigation', { name: 'Menú principal' });
  await expect(dentro.or(limite)).toBeVisible();
  if (await limite.isVisible()) {
    await page.waitForTimeout(62_000);
    await page.getByRole('button', { name: 'Ingresar' }).click();
  }
  await expect(dentro).toBeVisible();
  await expect(page.getByText(visible)).toBeVisible();
}

test.describe('Navegación por rutas (D11)', () => {
  test.setTimeout(240_000);

  test('el Administrador recorre cada ítem del menú: cambia la URL y el título, y se ve solo esa pantalla', async ({ page }) => {
    await ingresar(page, admin, clave, 'Administrador: acceso total.');
    const menu = page.getByRole('navigation', { name: 'Menú principal' });
    await expect(menu.getByRole('link')).toHaveCount(PANTALLAS.length);
    for (const [texto, ruta, titulo] of PANTALLAS) {
      await menu.getByRole('link', { name: texto, exact: true }).click();
      await expect(page).toHaveURL(new RegExp(`${ruta === '/' ? '/$' : ruta + '$'}`));
      await expect(page).toHaveTitle(titulo);
    }
    // La pantalla activa se resalta en el menú.
    await expect(menu.getByRole('link', { name: 'Historial', exact: true })).toHaveClass(/activo/);
    await expect(menu.getByRole('link', { name: 'Caja', exact: true })).not.toHaveClass(/activo/);
    // Una sola pantalla a la vez: en Historial no se ve la de Caja ni la de Usuarios.
    await expect(page.locator('app-historial')).toBeVisible();
    await expect(page.locator('app-caja')).toHaveCount(0);
    await expect(page.locator('app-usuarios')).toHaveCount(0);
    // Ruta desconocida (el navegador recarga la app): termina en el inicio.
    await page.goto('/no-existe');
    await expect(page).toHaveURL(/\/$/);
  });

  test('ninguna pantalla se desborda horizontalmente en un celular de 390 px', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 800 });
    await ingresar(page, admin, clave, 'Administrador: acceso total.');
    const menu = page.getByRole('navigation', { name: 'Menú principal' });
    for (const [texto, ruta] of PANTALLAS) {
      await menu.getByRole('link', { name: texto, exact: true }).click();
      await expect(page).toHaveURL(new RegExp(`${ruta === '/' ? '/$' : ruta + '$'}`));
      await page.waitForTimeout(400);
      const ancho = await page.evaluate(() => ({ contenido: document.documentElement.scrollWidth, ventana: document.documentElement.clientWidth }));
      expect(ancho.contenido, `${ruta} se desborda (${ancho.contenido} px en una ventana de ${ancho.ventana})`).toBeLessThanOrEqual(ancho.ventana);
    }
  });

  test('un usuario de un solo módulo ve solo ese ítem y, por URL directa a otra pantalla, vuelve al inicio', async ({ page }) => {
    const auth = { 'X-Rupi-Csrf': '1' };
    const nombre = `solo_caja_${sufijo()}`.slice(0, 20);
    const contrasena = 'Caja-solo-12345';
    await page.goto('/');
    let r = await page.request.post('/api/auth/login', { data: { userName: admin, password: clave } });
    if (r.status() === 429) { await page.waitForTimeout(62_000); r = await page.request.post('/api/auth/login', { data: { userName: admin, password: clave } }); }
    expect(r.status()).toBe(200);
    const alta = await page.request.post('/api/usuarios', { headers: auth, data: { userName: nombre, password: contrasena } });
    expect(alta.status(), await alta.text()).toBe(201);
    const { id } = await alta.json();
    const perm = await page.request.put(`/api/usuarios/${id}/permisos`, { headers: auth, data: [{ moduleCode: 'caja', canView: true, canModify: false }] });
    expect(perm.status(), await perm.text()).toBe(200);
    await page.context().clearCookies();

    await ingresar(page, nombre, contrasena, 'caja: solo ver');
    const menu = page.getByRole('navigation', { name: 'Menú principal' });
    await expect(menu.getByRole('link').allTextContents()).resolves.toEqual(['Inicio', 'Caja']);
    for (const ruta of ['/usuarios', '/residencias', '/impuestos', '/historial', '/residentes/alta']) {
      await page.goto(ruta);
      await expect(page).toHaveURL(/\/$/); // la sesión vive en memoria: recargar vuelve al inicio, nunca queda en la ruta ajena
      await expect(page.locator('app-usuarios, app-residencias, app-impuestos, app-historial, app-alta-residente')).toHaveCount(0);
    }
  });
});
