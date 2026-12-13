# BORRADOR – Arnés (harness) para programar y verificar con IA
Grupo 23 · Residencias Rupi · 12/12/2026 · PROPUESTA. No se modificó ni se mergeó nada del repositorio (solo lectura, clon superficial de main). Estos archivos son los de este PR.
**Qué es el arnés (en simple):** es todo lo que rodea al código para que una IA (o una persona) pueda programar y comprobar sola si lo que hizo está bien: instrucciones (AGENTS.md / CLAUDE.md), reglas que un script verifica, tests que corren automáticamente en cada Pull Request (CI), una base de datos de prueba con datos inventados, y plantillas para especificar y revisar. Sin arnés, la IA "dice" que terminó; con arnés, hay evidencia.

## 1. Estado del repo hoy (verificado en main)
Existen: AGENTS.md, CONTRIBUTING.md, glosario, DoD de 8 ítems, ADR-001 sin alternativas, specs y planes de HU01 y HU04, plantilla de spec, plantilla de PR, plantilla de issue, CI mínimo (backend y frontend "si existen"). Carpetas src/backend, src/frontend, src/db y docs/testing vacías (.gitkeep). PR 2 (plan y backlog) y PR 3 (borradores de modelado) abiertos, sin mergear. PR 1 está mergeado (06/12), no pendiente como decía una nota anterior.

## 2. Qué agrega la propuesta
| Archivo propuesto | Para qué | Verificado |
|---|---|---|
| AGENTS.md (ampliado) | reglas nuevas: nombres según el esquema, capas, un test por criterio, "antes de decir terminado" con evidencia real, límites de permisos del agente | revisión |
| CLAUDE.md | apunta a AGENTS.md y fija el flujo SDD | revisión |
| .github/workflows/ci.yml | 4 trabajos: reglas y specs, base de datos (carga schema y semilla en PostgreSQL 16), backend con cobertura mínima, frontend con lint, test y build | sintaxis revisada; NO ejecutado en GitHub |
| scripts/check-rules.sh | verifica decimal en dinero, ausencia de borrados físicos, ausencia de secretos | probado con un caso malo y uno bueno |
| scripts/check-specs.sh | cada historia con un criterio de error y uno de borde | probado con un caso malo y uno bueno |
| scripts/check-coverage.sh | cobertura mínima de líneas | probado sin backend (sale en verde con aviso) |
| src/db/schema.sql | esquema de 21 tablas (20 del diccionario del PDF + audit_log), con claves, CHECK e índices únicos parciales | cargado en PostgreSQL 16 sin errores |
| src/db/seed-test.sql | datos de prueba inventados (4 unidades, 8 camas, 5 residentes, 3 movimientos, etc.) | cargado sin errores; el índice rechazó una cama con dos asignaciones vigentes |
| docker-compose.yml | base local gratuita con esquema y semilla | no ejecutado (no hay Docker acá) |
| .github/pull_request_template.md | DoD de 8 ítems con evidencia | revisión |
| docs/historias/_plantilla-historia.md | las 7 secciones de la historia | revisión |
| .editorconfig | estilo común | revisión |
| docs/specs/Spec-E1..E5 y docs/testing/Matriz-criterio-caso-de-prueba.csv | specs y tests de las 54 historias | check-specs.sh en verde sobre las 5 specs |
| docs/definition-of-done.md (ampliado) | ver 09-Definition-of-Done.md | revisión |

## 3. Cómo se aplicaría (cuando Ramiro autorice)
1. Una rama `docs/arnes` desde main y un PR con los archivos de `arnes/` y de las carpetas docs; una historia por PR no aplica porque es infraestructura.
2. Activar protección de main (revisión obligatoria y CI en verde) solo con OK explícito de Ramiro.
3. Crear issues por historia desde el backlog solo con su OK.
4. Primer uso: correr la historia piloto HU01 siguiendo AGENTS.md y comprobar que el CI atrapa una violación a propósito (por ejemplo un `double`).

## 4. Límites y pendientes
- El CI no se ejecutó en GitHub: se valida al abrir el PR. Las versiones de las acciones (checkout v4, setup-node v4, setup-dotnet v4) y de las imágenes se verifican entonces.
- Faltan decisiones: servicio de hosting gratuito (ADR-005), herramientas de test del frontend (Jasmine por defecto de Angular; Playwright para E2E), umbral de cobertura (80 % Estimado).
- Mutation testing (recomendado por la cátedra para verificar tests) no se incluye: se evalúa tras el Sprint 1.
