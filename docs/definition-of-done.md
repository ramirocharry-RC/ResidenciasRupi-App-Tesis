Alcance: SDD, spec, historias y esta Definition of Done rigen desde la etapa de Diseño en adelante (Diseño e Implementación). Los sprints de Scrum se aplican en Implementación. Las etapas anteriores (Estudio preliminar a Diagnóstico) siguen la metodología clásica de Lardent y no usan estas listas.

# Definition of Ready y Definition of Done
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador. Amplía docs/definition-of-done.md del repo (hoy 8 ítems de Done).
**Concepto:** el DoD es la lista que debe cumplirse para dar algo por terminado. Es útil solo si cada ítem se puede comprobar (por un script, una salida de test o una revisión). "Ready" es lo contrario: lo que debe tener una historia para poder empezar.

## A. Definition of Ready de una historia (6 ítems)
| # | Ítem | Cómo se comprueba |
|---|---|---|
| R1 | Spec con 7 secciones y sin `open_questions` bloqueantes | revisión + scripts/check-specs.sh |
| R2 | Entre 3 y 7 criterios Dado/Cuando/Entonces, con al menos un [error] y un [borde] | scripts/check-specs.sh |
| R3 | Tabla de tests: un caso por criterio | matriz criterio-test |
| R4 | Datos de prueba definidos | sección 6 de la spec |
| R5 | Estimada (≤ 8 puntos) y con dependencias resueltas | tablero |
| R6 | Aprobada por Ramiro (compuerta humana) | comentario en la historia |

## B. Definition of Done de una historia (10 ítems)
| # | Ítem | Evidencia |
|---|---|---|
| D1 | Cada criterio tiene su test y todos pasan | salida de `dotnet test` / `npm test` |
| D2 | Los tests se vieron en rojo antes del código | commits: tests antes que implementación |
| D3 | CI en verde (reglas, base, backend, frontend) | checks del PR |
| D4 | `scripts/check-rules.sh` sin errores (decimal, sin borrados, sin secretos) | salida del job |
| D5 | Permisos validados en el backend con prueba de acceso denegado | test 403 |
| D6 | Migración y schema.sql actualizados si cambia el modelo | diff del PR |
| D7 | Cobertura del dominio ≥ 80 % (Estimado) | reporte de cobertura |
| D8 | Revisión por una persona distinta de quien escribió | aprobación en el PR |
| D9 | Decisiones y trabajo diferido anotados en la historia | sección 7 completa |
| D10 | Prueba de humo local con datos de prueba inventados | nota en el PR |
| D11 | Toda pantalla nueva está en su ruta del mapa de navegación (`nav-mapa.mmd`), protegida con su guarda y con su ítem en el menú solo para quien tiene permiso | `app-routing.module.ts`, `rutas.spec.ts`, `navegacion.e2e.ts` |
| D12 | Todo campo tiene tipo y límites (largo, rango o calendario) en Angular y el mismo límite en el backend; las fechas valen de 2000 a 2100 | `scripts/check-inputs.sh` en el CI, tests de 400 en el backend |
| D13 | Todo PR que toque una pantalla tiene el OK del hilo «Probar la app como usuario»: prueba exploratoria en el navegador sobre el head del PR, con la evidencia (capturas o informe) enlazada en el PR | enlace en el PR |
| D14 | Toda búsqueda de texto ignora tildes y mayúsculas (unaccent, ADR-011) y trata % y _ como literales, con un test por buscador | `BuscadoresTests`, `check-rules.sh` |

## C. Definition of Done del proyecto / de cada sprint (12 ítems)
| # | Ítem | Evidencia |
|---|---|---|
| P1 | Todas las historias comprometidas cumplen B | tablero |
| P2 | main compila y su CI está en verde | check de main |
| P3 | La aplicación arranca desde cero con schema.sql y seed-test.sql | docker compose up + prueba de humo |
| P4 | Matriz criterio-test sin filas sin caso | CSV |
| P5 | RNF de seguridad verificados (RNF02a, RNF02b, RNF03) | pruebas de la sección 5 del plan |
| P6 | Copia de seguridad restaurada al menos una vez en un ensayo (antes de producción) | acta |
| P7 | Documentación al día: glosario, spec, ADR de las decisiones tomadas | revisión |
| P8 | Sin datos reales ni secretos en el repo | check-rules.sh |
| P9 | Los 12-15 reportes del PDF producen los mismos totales que caja (RNF04) | prueba de integración |
| P10 | Sprint Review con demo y retrospectiva escrita | acta |
| P11 | Backlog actualizado: lo no hecho vuelve a Reserva con motivo | tablero |
| P12 | Compuerta humana: Ramiro aprueba el cierre; el merge lo hace él | aprobación |
Total 28 ítems (dentro del rango de 15-30 de la cátedra).

## Decisiones de Ramiro (13/12/2026) que afectan a la DoD
- Cobertura mínima de líneas del dominio: 80 %.
- Toda entrada del usuario se valida con formularios de Angular (reactive forms) y, además, en el backend con FluentValidation (el navegador no es confiable: el API valida igual).
- Nombre de usuario: máximo 20 caracteres. Contraseña: con reglas de validación (reglas exactas pendientes).
- Una cama ocupada no puede quitarse de su habitación ni asignarse a otro residente: no aparece en los listados de camas para asignar y, si llega igual, se rechaza con el cartel "Esa cama está ocupada".

- Toda acción que modifica datos muestra un cartel con lo realizado y escribe una fila en audit_log.
