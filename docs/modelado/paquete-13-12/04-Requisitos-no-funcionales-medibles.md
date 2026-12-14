# BORRADOR – Requisitos no funcionales medibles
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador. Reformula RNF01-RNF08 del Borrador-requisitos.md en la forma que pide la cátedra: atributo + escenario + métrica + prueba.
**Regla de rótulos:** el documento NO da volúmenes ni tiempos. Toda métrica numérica es **Estimado** y queda **pendiente de confirmar** con Ramiro; la fuente indicada es del hecho cualitativo, no del número.
**Contexto relevado:** un único usuario (Administrador) hoy; 5 residencias (4 en el sistema + una quinta residencia fuera del sistema); sin hosting pago.

| Nº | Atributo | Escenario | Métrica (Estimado) | Prueba | Fuente del hecho |
|---|---|---|---|---|---|
| RNF02a | Seguridad: acceso | Un usuario sin permiso llama al API directo | 100 % de las operaciones protegidas responden 403; 0 excepciones | Prueba de integración por módulo y operación (matriz de permisos) | Alcance ampliado; E3 P1 |
| RNF02b | Seguridad: credenciales | Se inspecciona la BD | 0 contraseñas en claro; hash en password_hash | Prueba de integración + revisión de migración | Diccionario (password_hash) |
| RNF03 | Integridad: historial | Se intenta borrar residente, residencia o movimiento | 0 borrados físicos; 100 % por inactivar o anular | Prueba de integración + búsqueda de DELETE en el código | E3 P12; Relevamiento |
| RNF04 | Exactitud | Total del resumen vs. suma de movimientos no anulados | Diferencia exacta de 0,00 | Prueba de integración con datos de prueba | Objetivo ampliado |
| RNF05 | Usabilidad | Un administrador operativo carga un cobro | ≤ 6 pasos desde el menú hasta guardar (Estimado) | Prueba manual cronometrada en Sprint Review | Relevamiento del sistema actual |
| RNF06 | Rendimiento | Listado de movimientos de un mes con 500 movimientos (Estimado) | p95 ≤ 2 s en el hosting gratuito | Prueba de carga simple con script | Criterio de diseño (RNF08 del borrador) |
| RNF07a | Rendimiento: informes | Cuadro de deuda con 5 residencias y 200 residentes (Estimado) | p95 ≤ 5 s | Prueba con datos sembrados | Criterio de diseño |
| RNF07b | Disponibilidad | Uso en horario de oficina | ≥ 99 % mensual (Estimado; el hosting gratuito puede dormir la app) | Monitoreo simple de /health | Criterio de diseño |
| RNF08a | Recuperación | Falla de la base | Copia diaria; pérdida máxima 24 h; restauración ≤ 4 h (Estimado) | Ensayo de restauración antes de producción | Criterio de diseño |
| RNF08b | Portabilidad | Navegadores actuales | Última versión de Chrome, Edge y Firefox | Prueba E2E en Chromium y revisión manual | Criterio de diseño |
| RNF09 | Costo | Despliegue | 0 USD mensuales de hosting y licencias | Revisión de la lista de servicios usados | FODA; ADR-001 |
| RNF10 | Mantenibilidad | Cambio en una regla | Cobertura de líneas ≥ 80 % en el dominio (Estimado, objetivo de la cátedra) | Reporte de cobertura en CI | Revisión SDD |

## Pendiente de decisión de Ramiro
Confirmar o corregir cada número "Estimado". Hosting gratuito concreto (ADR-001 lo deja sin definir): condiciona RNF07b y RNF08a.

| RNF11 | Trazabilidad | Se consulta quién hizo una acción | 100 % de las altas, bajas, cambios, anulaciones e inactivaciones tienen fila en audit_log con usuario, fecha y detalle; 0 filas editables | Prueba de integración por acción + prueba del trigger | Decisión de Ramiro 13/12 |
