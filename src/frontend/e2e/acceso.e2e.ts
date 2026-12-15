import { expect, test } from '@playwright/test';

const admin = process.env['E2E_ADMIN_USER'] ?? 'admin_demo';
const clave = process.env['E2E_ADMIN_PASSWORD'] ?? 'Admin-demo-1';

test.describe('Acceso (HU01) de punta a punta', () => {
  test('login con clave incorrecta: mensaje genérico que desaparece solo', async ({ page }) => {
    await page.goto('/');
    await page.getByLabel('Usuario').fill(admin);
    await page.getByLabel('Contraseña').fill('clave-incorrecta');
    await page.getByRole('button', { name: 'Ingresar' }).click();
    const cartel = page.locator('mat-snack-bar-container');
    await expect(cartel).toContainText('Usuario o contraseña incorrectos');
    await expect(cartel).toBeHidden({ timeout: 8000 }); // efímero: 5 segundos
  });

  test('el usuario no puede escribir más de 20 caracteres', async ({ page }) => {
    await page.goto('/');
    await page.getByLabel('Usuario').fill('x'.repeat(30));
    await expect(page.getByLabel('Usuario')).toHaveValue('x'.repeat(20));
  });

  test('login del administrador y salida', async ({ page }) => {
    await page.goto('/');
    await page.getByLabel('Usuario').fill(admin);
    await page.getByLabel('Contraseña').fill(clave);
    await page.getByRole('button', { name: 'Ingresar' }).click();
    await expect(page.getByText('Administrador: acceso total.')).toBeVisible();
    await page.getByRole('button', { name: 'Salir' }).click();
    await expect(page.getByRole('heading', { name: 'Iniciar sesión' }).or(page.getByText('Iniciar sesión'))).toBeVisible();
  });

  test('recargar la página conserva la sesión (la cookie sigue vigente) y no muestra el login (sin pantalla rota)', async ({ page }) => {
    await page.goto('/');
    await page.getByLabel('Usuario').fill(admin);
    await page.getByLabel('Contraseña').fill(clave);
    await page.getByRole('button', { name: 'Ingresar' }).click();
    await expect(page.getByText('Administrador: acceso total.')).toBeVisible();
    await page.reload();
    await expect(page.getByText('Administrador: acceso total.')).toBeVisible();
    await expect(page.getByLabel('Contraseña', { exact: true })).toHaveCount(0);
  });

  test('una URL inventada no rompe la aplicación', async ({ page }) => {
    const r = await page.goto('/usuarios/1/permisos');
    expect(r?.status()).toBeLessThan(500);
    await expect(page.getByLabel('Usuario')).toBeVisible();
  });
});
