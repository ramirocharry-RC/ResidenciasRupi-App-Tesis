# BORRADOR – Plan de testing y casos de prueba
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador. Los casos de prueba por historia están dentro de cada Spec-E* (sección 3 "Tabla de tests") y en Matriz-criterio-caso-de-prueba.csv (173 filas).
**Conceptos:** *caso de prueba* = una verificación concreta (datos de entrada + resultado esperado) ligada a UN criterio de aceptación. *Pirámide de tests* = muchas pruebas rápidas de lógica (unitarias), menos de integración (API + base) y muy pocas de punta a punta (E2E), porque las lentas son caras y frágiles. *Test en rojo* = antes de programar el test debe fallar; así se sabe que prueba algo.

## 1. Estrategia
| Nivel | Qué prueba | Herramienta propuesta | Base de datos |
|---|---|---|---|
| Unidad | reglas del dominio y validaciones (estados de la cuota, guardas, suma aplicada, formato de concepto) | xUnit + FluentAssertions (C#); Jasmine/Karma del Angular CLI | ninguna |
| Integración | endpoint + permisos + base real | xUnit + WebApplicationFactory + PostgreSQL de prueba (servicio de CI / docker-compose) | schema.sql + seed-test.sql, recargada por prueba |
| E2E | flujo completo en el navegador (login, alta de residente, cobranza, caja, pago de servicio) | Playwright | base de prueba |
| No funcional | cada RNF con métrica (04-RNF) | script de carga simple, revisión manual | base sembrada |
Herramientas = propuesta, sin costo; confirmar al implementar (ADR).

## 2. Distribución real de los 205 casos (comprobada sobre la matriz)
| Nivel | Casos | % | Meta de la cátedra | Lectura |
|---|---|---|---|---|
| Unidad | 98 | 48 % | 70 % | por debajo: faltan pruebas unitarias de las reglas internas (State, Factory, cálculos) que NO salen de los criterios; se agregan al implementar |
| Integración | 102 | 50 % | 20 % | por encima: muchos criterios son CRUD con permisos y se prueban contra la API |
| E2E | 5 | 2 % | 2 % (y 8 % de componentes/contrato) | cinco flujos críticos |
La distribución es la que surge de clasificar criterios; no se ajustó para parecerse a la meta. Estimado: al sumar las pruebas unitarias de patrones y cálculos, la unidad sube a ~65-70 %.

## 3. Cobertura de criterios
- 54 historias, 205 criterios (166 del backlog + 39 agregados por decisiones del 13/12 y propuestas), 100 % con un caso de prueba (matriz criterio-test).
- Cada historia tiene al menos un criterio de error y uno de borde (verificado por scripts/check-specs.sh). Seis criterios se agregaron por decisión de Ramiro del 13/12 (HU01b, HU14a, HU06b, HU06d) y uno sigue PROPUESTO (HU04b: no editar un movimiento anulado).
- Criterios de error incluidos: 59; de borde: 56; normales: 90 (incluye los agregados).

## 4. Casos E2E (flujos críticos)
| Flujo | Historia | Resultado esperado |
|---|---|---|
| E2E-1 Entrar y ver solo lo permitido | HU01a | menú muestra solo módulos con permiso |
| E2E-2 Alta de residente con cama | HU06b | residente activo y cama ocupada |
| E2E-3 Cobranza | HU07b1 | movimiento en caja y pago en cuenta corriente |
| E2E-4 Registrar ingreso en caja | HU04a | aparece en el listado |
| E2E-5 Pago de servicio con unidad por defecto | HU09c | período pasa a pagado |

## 5. Pruebas ligadas a requisitos no funcionales
RNF02a: una prueba de integración por módulo que llama al API sin permiso y espera 403 (matriz de 11 módulos × ver/modificar). RNF03: búsqueda automática de borrados (scripts/check-rules.sh). RNF04: total del resumen = suma de no anulados. RNF06/07: script de carga con la semilla ampliada.

## 6. Datos de prueba
src/db/seed-test.sql (propuesto en el arnés): 21 tablas con datos; 4 unidades (una inactiva), 8 camas, 5 residentes (activo, con reserva, de baja), 3 cuotas, 3 movimientos de caja, 1 aplicación de cobranza, 2 usuarios (admin y solo-ver), 1 servicio con período impago. Todo inventado; cargó sin errores en PostgreSQL 16.

## 7. Verificación hecha
El esquema (ddl-borrador.sql) y la semilla se cargaron en PostgreSQL 16 sin errores y el índice parcial rechazó una segunda asignación vigente de una misma cama (comprobado). No se ejecutaron pruebas de aplicación: todavía no hay código.

## Pendiente
Aprobar la distribución y las herramientas; definir cuándo se corre E2E (Estimado: en cada PR a main, no en cada commit).

## Cambio del 13/12
Se agregó la historia HU19 (historial de acciones) y, en cada historia que modifica datos, un criterio: "cartel con la acción realizada + registro en audit_log". Por eso suben los casos de integración (comprueban el registro escrito en la base). Las pruebas del audit_log incluyen: el trigger rechaza UPDATE y DELETE (comprobado en PostgreSQL 16).
