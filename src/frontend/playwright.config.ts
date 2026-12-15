import { defineConfig } from '@playwright/test';

/**
 * Pruebas E2E (de punta a punta) contra la app levantada: API en :5006 y Angular en :4200 (ver README).
 * Usan el Chrome instalado (channel 'chrome'), así no hace falta descargar navegadores.
 * Usuario y clave del administrador por variables E2E_ADMIN_USER y E2E_ADMIN_PASSWORD (datos de prueba).
 */
export default defineConfig({
  testDir: './e2e',
  testMatch: '**/*.e2e.ts',
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [['list']],
  use: {
    baseURL: process.env['E2E_URL'] ?? 'http://localhost:4200',
    channel: 'chrome',
    screenshot: 'only-on-failure',
    // Traza (pasos, red, DOM) solo del intento que falla: en CI se sube como artefacto para investigar fallas intermitentes.
    trace: 'retain-on-failure',
    viewport: { width: 420, height: 800 },
  },
});
