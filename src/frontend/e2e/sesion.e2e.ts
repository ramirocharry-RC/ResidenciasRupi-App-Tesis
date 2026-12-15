import { expect, test } from '@playwright/test';

/**
 * Recargar el navegador (F5) no cierra la sesión mientras la cookie siga vigente; Salir sí la cierra y la cookie vieja ya no sirve.
 * Datos de prueba inventados. El login admite 5 intentos por minuto por IP: si aparece "Demasiados intentos" se espera y se repite.
 */
const admin = process.env['E2E_ADMIN_USER'] ?? 'admin_demo';
const clave = process.env['E2E_ADMIN_PASSWORD'] ?? 'Admin-demo-1';

test.describe('Sesión al recargar', () => {
  test.setTimeout(180_000);

  test('login, recargar y seguir dentro; Salir cierra la sesión y recargar vuelve al login', async ({ page }) => {
    await page.goto('/');
    await page.getByLabel('Usuario').fill(admin);
    await page.getByLabel('Contraseña').fill(clave);
    await page.getByRole('button', { name: 'Ingresar' }).click();
    const limite = page.getByText('Demasiados intentos');
    const dentro = page.getByText('Administrador: acceso total.');
    await expect(dentro.or(limite)).toBeVisible();
    if (await limite.isVisible()) { await page.waitForTimeout(62_000); await page.getByRole('button', { name: 'Ingresar' }).click(); }
    await expect(dentro).toBeVisible();

    await page.reload();
    await expect(page.getByText('Administrador: acceso total.')).toBeVisible();
    await expect(page.getByLabel('Contraseña', { exact: true })).toHaveCount(0);

    // La URL pedida se conserva: recargar estando en Usuarios vuelve a Usuarios, no al inicio.
    await page.getByRole('navigation', { name: 'Menú principal' }).getByRole('link', { name: 'Usuarios', exact: true }).click();
    await expect(page).toHaveURL(/\/usuarios$/);
    await page.reload();
    await expect(page).toHaveURL(/\/usuarios$/);
    await expect(page.locator('app-usuarios')).toBeVisible();

    await page.getByRole('button', { name: 'Salir' }).click();
    await expect(page.getByLabel('Usuario', { exact: true })).toBeVisible();
    await page.reload();
    await expect(page.getByLabel('Usuario', { exact: true })).toBeVisible();
    await expect(page.getByText('Administrador: acceso total.')).toHaveCount(0);

    // Se pidió /caja sin sesión: al ingresar se vuelve a /caja, no al inicio.
    await page.goto('/caja');
    await expect(page.getByLabel('Usuario', { exact: true })).toBeVisible();
    await page.getByLabel('Usuario', { exact: true }).fill(admin);
    await page.getByLabel('Contraseña', { exact: true }).fill(clave);
    await page.getByRole('button', { name: 'Ingresar' }).click();
    const menu = page.getByRole('navigation', { name: 'Menú principal' });
    const limiteLogin = page.getByText('Demasiados intentos');
    await expect(menu.or(limiteLogin)).toBeVisible();
    if (await limiteLogin.isVisible()) {
      await page.waitForTimeout(62_000);
      await page.getByRole('button', { name: 'Ingresar' }).click();
    }
    await expect(page).toHaveURL(/\/caja$/);
    await expect(page.getByRole('navigation', { name: 'Menú principal' })).toBeVisible();
  });
});
