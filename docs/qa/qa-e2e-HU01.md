# QA · E2E de navegador de HU01 (PR 21 y tests de ataque) · Murat · 13/12/2026
**PR 21 (Playwright, 5 E2E): aprobado con observaciones.** Corrí los 5 contra la app levantada (API :5006 y Angular :4200, Chrome instalado): 5 de 5 verdes.
Observaciones: (1) `src/frontend/test-results/.last-run.json` está versionado y es un artefacto: agregar `test-results/` y `playwright-report/` al `.gitignore`; (2) el E2E "desaparece solo" usa un margen de 8 s: el test de QA lo ajusta a entre 4 y 6,5 s; (3) los E2E no corren en el CI todavía (README); sumar el job necesita el pedido de Ramiro.

## Tests de ataque en el navegador (e2e/ataque.e2e.ts, 9 casos: 7 verdes, 2 rojos)
Rojos (defectos reales del frontend, a corregir por el Dev: deshabilitar el botón mientras el pedido está en curso):
1. **Doble clic en "Ingresar"** manda 2 pedidos de login (gasta 2 de los 5 intentos por minuto).
2. **Doble clic en "Crear usuario"** manda 2 pedidos de alta (el segundo da 409 en el servidor, pero el usuario ve un cartel confuso).
Verdes: cartel de acción desaparece entre 4 y 6,5 s; F12 (sacar maxlength y habilitar el botón) no crea usuarios inválidos y no da 500; HTML en el nombre se muestra como texto y no ejecuta nada; 401 del servidor devuelve al login con mensaje; servidor caído muestra mensaje amable; Atrás/Adelante tras Salir no muestra la pantalla del administrador; recarga a mitad de formulario cierra la sesión, no deja la clave en pantalla y no guarda el token en storage.

Nota: el login admite 5 intentos por minuto por IP, así que los tests comparten una sesión y esperan 62 s si se gastan; un E2E completo tarda más de lo normal.
Cómo correrlos: ver README (sección Pruebas E2E): `E2E_ADMIN_USER=... E2E_ADMIN_PASSWORD=... npx playwright test e2e/ataque.e2e.ts`.
