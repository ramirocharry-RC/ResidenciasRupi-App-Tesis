# Resumen de PRs del 13/12/2026: qué se mergeó, qué quedó abierto y por qué

## Mergeados en `main`
| PR | Qué | Nota |
|---|---|---|
| #30, #32, #33, #35 | HU12 Residencias, HU16 Empleados, HU17 Configuración, HU19 Historial | con QA aprobado (informe en `docs/qa/informe-qa-revision-PR30-37-2026-12-13.md`) |
| #39 | Errores de formato en JSON plano `{mensaje, errores}` | decisión 2 |
| #48 | Un 401 cierra la sesión y vuelve al login (sobre la cookie HttpOnly #43) | reemplaza al #38 |
| #49, #50, #51, #52 | HU14, HU09 (a, b, d), HU06b y HU06a rehechos sobre `main`, con `AuthService.llamar` y tests ante 401 | reemplazan a #31, #37, #34 y #36; HU06a sin seña (decisión 1) |
| #53 | Decisiones de HU17 (solo inactivar, nombres únicos sin mayúsculas, código de moneda en uso, cuentas se inactivan) | cabecera sin tocar: pendiente de Rupi |
| #54 | `check-rules.sh` detecta secretos de verdad, con prueba propia en CI | decisión 7. Revisión QA y prueba de humo (6 casos) en el PR |
| #55 | Documentación: JSON plano en el doc del Ingeniero jefe, HU04 con las decisiones, informe de QA | |

## Cerrados por reemplazo
#31, #34, #36, #37 (apilados, no compilaban con la cookie), #38 (rehecho como #48) y #40 (reemplazado por #55).

## Abiertos
- **#2 (fechas de sprints):** lo decide Ramiro. No se toca ni se mergea.
- **#3 (borradores de modelado y diseño):** no estaba en el pedido; queda para Ramiro.
- **Ajuste de CI para ahorrar minutos** (solo `pull_request` con `opened, synchronize, reopened` y `concurrency` con `cancel-in-progress`): **no se hizo**. Al editar `.github/workflows/ci.yml` y `seguridad.yml` el entorno bloqueó la acción (sin autorización para tocar CI desde esta sesión), así que no se reintentó por otra vía. Cambio pendiente: en ambos archivos reemplazar `on: pull_request + push a main` por `pull_request: types: [opened, synchronize, reopened]` y agregar `concurrency: {group: ${{ github.workflow }}-${{ github.event.pull_request.number }}, cancel-in-progress: true}`. Hasta entonces, evitar pushes innecesarios. Al sacar `push` a `main`, el estado de `main` pasa a depender solo de la corrida del PR.

## Decisiones volcadas en las historias
Seña y HU04 (HU04 sección 7), `reservas` en `MODULOS` y nota de permisos (HU06a), HU17 (sección 7). El formato de errores quedó corregido en `docs/modelado/Ingeniero-jefe-respuestas-deducibles-13-12.md`.

## Observaciones
- **D8/D10 en los merges del día:** #49 a #52 se mergearon sin comentario de revisión ni nota de humo en el PR; #53 y #55 los mergeó otra sesión. De mi parte, #54 tiene revisión QA, prueba de humo y D8 en nombre de Ramiro.
- En local (Windows) fallan 2 tests de `sesion.spec.ts` ("un 401 al crear usuario…" y "…al guardar permisos…"), también en `main`; el CI está verde. Hay que investigarlo.
- Las preguntas que siguen abiertas para Rupi están en la sección 3 de `docs/traspaso-2026-12-13.md`.
