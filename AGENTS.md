# AGENTS.md – Contexto para agentes de IA (Residencias Rupi)

Sistema de gestión de Residencias Rupi (Córdoba). Trabajo integrador de Práctica Profesional, Grupo 23. Metodología: Estudio preliminar, Planificación, Relevamiento y Diagnóstico siguen la metodología clásica de Lardent. Desde Diseño en adelante se trabaja con SDD (Spec-Driven Development) y el repositorio en GitHub; el marco de Diseño sigue siendo el clásico y Scrum (sprints) se aplica en Implementación. Con SDD: primero la spec y los criterios, después los tests en rojo, después el código.

## Antes de tocar nada
0. Leé `docs/roles.md` (BMAD Method instalado) y declará tu rol: quien escribe no revisa lo suyo; Murat (QA) escribe tests, el Ingeniero jefe solo lee; solo Ramiro mergea.
1. Leé `docs/glosario.md` (vocabulario del dominio) y `docs/definition-of-done.md`.
2. Leé la spec de la historia en `docs/specs/` y la historia en `docs/historias/`.
3. Si hay algo en `open_questions` de la spec, NO lo resuelvas por tu cuenta: dejalo anotado en "Decisiones" de la historia y preguntá.

## Stack (sin costo de hosting)
Angular (frontend) · C# con ASP.NET Core .NET 10 (API) · PostgreSQL (BD, tablas en snake_case, 3FN) · Entity Framework Core + FluentValidation · autenticación con JWT propios de ASP.NET Core.

## Estructura
`src/backend` API · `src/frontend` Angular · `src/db` migraciones y datos de prueba · `docs/` documentación.

## Reglas
- Tests primero: deben fallar antes del código (rojo), y pasar después (verde).
- El dinero siempre en `decimal`, nunca `double`.
- Nunca borrar residentes, residencias ni movimientos de caja: se inactivan o se anulan (RNF03).
- Control de acceso por módulo (ver / modificar) en el backend, no solo en la interfaz (RNF02).
- Interfaz en español.
- Sin datos reales de residentes ni secretos en el repositorio; datos de prueba inventados.
- No agregar tecnologías ni cambiar el modelo de datos sin una decisión registrada.
- No inventar reglas de negocio: si no está en la spec, es una pregunta, no una decisión.
- Cambios por rama y Pull Request; una historia por PR.
- Nombres: tablas y columnas como en src/db/schema.sql (generado del diccionario del PDF, más audit_log); clases en PascalCase singular. Una columna nueva es una decisión registrada, no un cambio silencioso.
- Capas: controlador fino, servicio de aplicación (las reglas), repositorio EF Core. Los informes leen vistas SQL.
- Cada criterio de aceptación tiene un test con el nombre del plan (docs/testing/Matriz-criterio-caso-de-prueba.csv).
- Toda acción que modifica datos escribe una fila en audit_log (solo agregado) y la interfaz muestra un cartel con lo realizado.
- Las entradas se validan con formularios de Angular y también en el backend (FluentValidation).
- Una cama ocupada no se quita de su habitación ni se asigna a otro residente.

## Antes de decir "terminado"
Mostrá salida real, no afirmaciones: 1) los tests de la historia pasan; 2) `bash scripts/check-rules.sh` en verde; 3) schema.sql y seed-test.sql cargan en una base vacía; 4) ninguna prueba previa se rompió; 5) lista de criterios con su test. Si algo no se pudo verificar, decilo.

## Límites del agente
No hacer merge, push a main ni cambios a la configuración del repositorio, tablero o CI sin pedido explícito de Ramiro. No usar servicios pagos.

