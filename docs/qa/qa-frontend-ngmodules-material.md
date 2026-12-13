# Informe QA · Frontend NgModules (PR 13) y Angular Material (PR 15) · 13/12/2026
QA: Murat (Test Architect). Revisé PR 13 (cfc3478) y PR 15 (dbc3288, apilado sobre el 13). No escribí código de producción.
**Veredicto: APROBADO CON OBSERVACIONES** (sin críticos).

## Evidencia (en el head del PR 15)
`npm ci`, `npm run lint`, `npm test` (3 de 3 verdes) y `npm run build` (bundle inicial 441,66 kB) sin errores. Con los 5 tests de QA de este PR: 8 de 8 verdes.
- PR 13: coincide con ADR-007 (bootstrap con `platformBrowser().bootstrapModule(AppModule)`, un módulo por funcionalidad, `standalone: false`). Se borraron `app.config.ts` y `app.routes.ts` (vacío) sin pérdida de funcionalidad.
- PR 15: coincide con ADR-008 (Material/CDK 22.3.3; sin Bootstrap).

## Observaciones (ninguna bloquea)
1. **Carteles de error a 8 s.** Ramiro decidió carteles de 5 s; ADR-008 pone 8 s a los errores. Decisión no pedida: confirmar o llevarla a 5 s.
2. **Menos cobertura del cartel.** El test que avanzaba el reloj 5 s se reemplazó por un spy que solo verifica `duration`, y se eliminó el test del cartel de error en pantalla. Aceptable (lo implementa Material), pero un E2E de navegador debería cubrir "desaparece a los 5 s".
3. **Usuarios y permisos siguen sin Material** (pantalla mixta hasta migrarla, según ADR-008); sin choques de CSS en el build.
4. CI no mide cobertura del frontend (el 80 % de la DoD es del dominio backend).
5. Falta revisar a ojo el aspecto en celular (no hay navegador en este entorno).

## Tests agregados (src/frontend/src/app/qa.spec.ts, 5)
Botón Ingresar deshabilitado y contraseña oculta; usuario limitado a 20 en el campo; 21 caracteres invalida el formulario; sin sesión no se ve el módulo de usuarios; el token no se guarda en localStorage/sessionStorage.
