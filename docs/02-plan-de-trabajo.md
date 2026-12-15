# Plan de trabajo completo – Residencias Rupi (Grupo 23)
Estado: PROPUESTA para aprobar por Ramiro. Fecha: 06/12/2026.
Rótulo: TODOS los puntos, capacidades y fechas de sprint de este plan son ESTIMADOS (se recalibran con la velocidad real del Sprint 1). Los hechos del dominio salen de la tesis; el PDF no se modifica desde este plan.

## 1. Alcance y metodología
- Estudio preliminar a Diagnóstico: metodología clásica de Lardent (ya hechos). Diseño: marco clásico, con SDD/spec para el diseño detallado. Implementación: Scrum, sprints de 14 días. Seguimiento y control: etapa 7.
- Stack: Angular, C# ASP.NET Core (.NET 10), PostgreSQL, sin costo de hosting.
- Equipo: 3 integrantes. Entrega de la app: fin de desarrollo en marzo de 2027, abril como colchón de pruebas, Seguimiento y control y entrega.

## 2. Decisión de calendario (aprobada por Ramiro el 15/12/2026: opción B)
El PDF fija Implementación del 05/11/2026 al 05/03/2027 con 8 sprints de 14 días, pero hoy es 06/12 y el repositorio se creó el 06/12: los sprints desde el 05/11 ya pasaron sin trabajo en el repo. Ramiro aprobó **re-fechar** desde el 07/12 con cierre de Implementación el 14/03/2027 (opción B):

| Sprint | Desde | Hasta | Foco |
|---|---|---|---|
| S0 | 07/12/2026 | 20/12/2026 | Tareas de base técnica y entregables de Diseño (sin historias) |
| S1 | 21/12/2026 | 03/01/2027 | Acceso, permisos, habitaciones y camas (capacidad reducida por feriados) |
| S2 | 04/01/2027 | 17/01/2027 | Catálogos y caja, alta de residentes |
| S3 | 18/01/2027 | 31/01/2027 | Residente completo, reserva y cuota |
| S4 | 01/02/2027 | 14/02/2027 | Cobranza, cuenta corriente, filtro de caja, alta de impuestos |
| S5 | 15/02/2027 | 28/02/2027 | Impuestos y servicios, cuotas en bloque, cuadro de deuda |
| S6 | 01/03/2027 | 14/03/2027 | Cuadro mensual, ingresos y egresos, informes de apoyo, estabilización |
| Cierre | 15/03/2027 | 30/04/2027 | Pruebas de aceptación, Seguimiento y control, documentación y entrega |

Nota sobre la cantidad de sprints: el PDF vigente (FINAL 06-12, 137 págs.) ya dice sprints de 14 días y su tabla de marco metodológico trae 8 sprints con fechas vacías. Este plan usa 7 sprints (S0 a S6) y deja abril como colchón de pruebas, Seguimiento y control y entrega, porque con la capacidad estimada un octavo sprint no agrega historias. El ajuste de esa tabla en el PDF queda atado a la decisión de re-fechar desde el 07/12 y lo aplicaría el hilo editor.

Opción A (mantener el fin del 05/03/2027 del PDF): desde el 07/12 hasta el 05/03 hay 88 días, unos 6 sprints de 14 días (S0 más cinco). La diferencia real con la opción B es un sprint menos (S6, 19 pts comprometidos que pasarían a la reserva) y 9 días. No es inviable: es una decisión de alcance contra fecha. Observación sobre el PDF vigente (FINAL 06-12): la tabla de marco metodológico trae 8 sprints de 14 días (112 días) pero sus fechas de Implementación cubren 120 (05/11/2026 a 05/03/2027), y los sprints 1 y 2 de esa tabla ya vencieron sin trabajo en el repo. Si Ramiro aprueba cualquier re-fechado, el ajuste de la tabla del PDF lo aplica el hilo editor, no este plan. Feriados (verificar): 24-25/12, 31/12-01/01, Carnaval en febrero, Semana Santa y 24/03 en marzo-abril.

## 3. Plan por sprint
Capacidad estimada: 24 pts por sprint (3 personas, unos 8 pts c/u). Criterio de Bono (clase C10): el compromiso nunca llega al 100 % de la capacidad; se compromete hasta el 80 % (19 de 24; en S1 14 de 18 por feriados). Todo ESTIMADO. Backlog: 158 pts en 53 historias, Must 89 pts (56 %, tope 60 %). Detalle en docs/01-backlog.md.

**Sprint 0 (07/12 a 20/12): tareas, no historias.** Se completa el Diseño con SDD en el repo; el PDF no se modifica (su Diseño figura cerrado el 28/10). No puntúan; horas ESTIMADAS a definir en el Planning:
| Tarea | Entregable |
|---|---|
| T01 Repositorio, ramas y CI | Repo con CI verde (hecho en parte: estructura y workflow ya están) |
| T02 Esqueleto Angular + API C# + PostgreSQL | La app corre en local con una pantalla y un endpoint de salud |
| T03 Modelo de BD y migraciones iniciales | Tablas del diccionario de datos aplicadas; resolver antes C-01 y C-02 del plan de acción |
| T04 ADR-001 con alternativas | Decisión del stack con al menos 2 alternativas y consecuencias positivas y negativas (docs/adr/); estilo en capas frente a microservicios |
| T05 Cinco RNF medibles | Atributo, escenario y métrica (ver propuesta abajo) |
| T06 Plan de testing | Alcance, pirámide con proporciones, una prueba ligada a un RNF, entornos, criterios de entrada y salida |
| T07 Mapa de navegación (borrador) | Diagrama de pantallas del Administrador y del usuario con permisos; borrador en el repo, no en el PDF |
| T08 Patrones de diseño (propuesta) | Al menos 2 patrones con problema, roles, alternativa y qué pasaría sin ellos |
| T09 Matriz de cobertura | Los 11 puntos de la consigna de Bono contra lo que ya hay de Rupi, con faltantes |

| Sprint | Sprint goal | Historias (pts estimados) | Comprometido de capacidad |
|---|---|---|---|
| S1 | El administrador entra, crea usuarios, asigna permisos y administra habitaciones y camas | HU01a (3), HU01b (2), HU01c (3), HU14a (3), HU14b (3) | 14 de 18 (78 %) |
| S2 | La caja registra, edita y anula movimientos con sus catálogos, y se da de alta un residente con cama | HU17a (3), HU17b (2), HU04a (3), HU04b (2), HU04c (2), HU06b (5), HU12a (2) | 19 de 24 (79 %) |
| S3 | El residente se gestiona completo (cambio de cama, baja, reserva) y se genera la cuota del mes | HU06d (3), HU11 (3), HU07a (5), HU02a (2), HU04d (1), HU06a1 (3), HU12b (2) | 19 de 24 (79 %) |
| S4 | Se cobra y se aplica la cobranza, se ve la cuenta corriente, se filtra el flujo de caja y se gestionan impuestos y servicios | HU07b1 (5), HU07b2 (5), HU07c1 (3), HU09a (3), HU05 (3) | 19 de 24 (79 %) |
| S5 | Se cargan y pagan impuestos y servicios, se actualizan cuotas en bloque y se obtiene el cuadro de deuda | HU09b (3), HU09c (5), HU02b (5), HU03a (5) | 18 de 24 (75 %) |
| S6 | Cuadro mensual y listado de ingresos y egresos con Excel, lista 'Para pagar' y informes de apoyo | HU03b (5), HU03c (3), HU09d (3), HU10 (3), HU18a (2), HU06c (3) | 19 de 24 (79 %) |
**Reserva (no comprometida): 50 pts**, sin historias Must. Entra si la velocidad real sobra; si no, se corta o se atiende en abril.
Dependencias respetadas: camas (S1) antes del alta de residentes (S2); catálogos y caja (S2) antes de la cobranza (S4); cuota (S3) antes de aplicar cobranza (S4); alta de impuestos (S4) antes de cargarlos y pagarlos (S5).
Las historias HU01 y HU04 ya tienen spec, criterios y tests definidos (docs/specs, docs/historias); el resto se especifica con SDD en el sprint anterior a implementarlas.

### Propuestas de los entregables de Diseño e Implementación (ESTIMADAS, a validar)
- **RNF medibles (T05):** (1) Rendimiento: 95 % de las consultas e informes responden en 3 s o menos con 250 residentes y 5 años de datos y un usuario. (2) Seguridad: el 100 % de las operaciones exige el permiso de su módulo en el backend, verificado por pruebas automáticas. (3) Recuperación: restaurar la copia de seguridad diaria (pg_dump) en 2 h o menos con pérdida máxima de 24 h. (4) Integridad: ningún residente, residencia ni movimiento de caja puede borrarse; 0 borrados en las pruebas. (5) Usabilidad: el administrador da de alta un residente con cama en 3 minutos o menos sin ayuda, en una prueba con usuario. Base: RNF02, RNF03, RNF04 y RNF08 de la tesis y los volúmenes de la Entrevista Nº 3 (170 a 250 residentes por mes, unos 40 movimientos de caja).
- **Patrones (T08):** State para los ciclos de vida con estados (cuota, cama, residente, movimiento de caja, impuesto o servicio), y Factory Method para los conceptos de cuota automáticos. Se usan solo si aparece la segunda variante (regla de Bono). Strategy queda descartado porque los descuentos e intereses son a mano.
- **Plan de testing (T06):** pirámide aproximada 70 % unitarias, 20 % integración contra PostgreSQL real, 8 % E2E y 2 % aceptación (clase T01); una prueba ligada a cada RNF; en cada Pull Request corre CI.

## 4. Hitos y entregables
| Hito | Fecha estimada | Entregable |
|---|---|---|
| H0 Repo, CI y esqueleto | 20/12/2026 | Repo con CI verde, BD migrada, README |
| H1 Acceso y estructura | 03/01/2027 | Login, usuarios con permisos, habitaciones y camas |
| H2 Caja y alta | 17/01/2027 | Caja con catálogos y alta de residentes |
| H3 Residente y cuota | 31/01/2027 | Gestión completa del residente, reservas y generación de cuotas |
| H4 Cobranza | 14/02/2027 | Cobranza, aplicación, cuenta corriente y alta de impuestos |
| H5 Servicios y deuda | 28/02/2027 | Impuestos y servicios, cuotas en bloque y cuadro de deuda |
| H6 Desarrollo terminado | 14/03/2027 | Cuadro mensual, listado de ingresos y egresos, informes de apoyo y estabilización |
| H7 Entrega | 30/04/2027 | App probada, documentación de cierre, Seguimiento y control |
Aclaración sobre reportes: el entregable de Diseño (PDF) cubre los 23 reportes con metadata y maqueta; en la implementación se priorizan los de uso diario (1 a 10 y 14) y los de valor agregado quedan en la reserva. Aclaración sobre los RNF: las métricas de T05 refinan RNF02, RNF03, RNF04 y RNF08 de la tesis sin cambiar el PDF; los volúmenes salen de la Entrevista Nº 3 y están rotulados como estimados. Deuda declarada: la seña de HU06a1 queda guardada y se registra como concepto cuando exista HU07c3 (reserva); anotarlo en la Review del S3.
Entregable de cada sprint: incremento funcionando con los criterios verificados en la Sprint Review, issues cerrados, specs actualizadas y notas de la retro con 1-3 acciones.

## 5. Pruebas
- Pirámide: muchos unitarios (reglas de negocio), integración con PostgreSQL (permisos, caja, cuotas) y pocos E2E; en cada Pull Request corre CI.
- Cada criterio de aceptación tiene un test escrito antes del código (rojo, después verde).
- Pruebas ligadas a los RNF de la tesis: RNF02 (permisos en backend), RNF03 (nada se borra), RNF04 (informes coinciden con caja), RNF08 (copia de seguridad restaurable y consultas en tiempo razonable para un usuario).
- Datos de prueba inventados; nunca datos reales de residentes.
- Aceptación (abril): recorrer los procedimientos 1 a 7 relevados con datos de prueba. Pregunta abierta: quién valida por parte de Rupi, ya que el administrador de Rupi no confirma más.

## 6. Seguimiento y control (etapa 7)
Medir por sprint: velocidad (pts hechos contra estimados), historias terminadas, defectos abiertos y cumplimiento del sprint goal. Registro en las retros y en este repo. Las proformas de la etapa 7 se definen con la tesis guía y están pendientes.

## 7. Frente documental de la tesis (pendiente de etapas anteriores)
Fuente: control\Plan-de-accion-completo-06-12.md. Lo aplica el hilo editor con aprobación de Ramiro; no depende de los sprints pero conviene cerrarlo antes del S1.
| Cuándo | Pendiente |
|---|---|
| Antes del S0 (decide Ramiro) | Confirmar documento vigente; I-02 cronología de etapas; C-03 puntos de 3FN; I-08 criterio de reportes de valor agregado; I-10 mapa de navegación; M-07 kit de equipo |
| S0 | C-01 y C-02 (ER contra diccionario de datos, tipos y obligatoriedad); I-11 diseño detallado como pendiente explícito resuelto con las specs |
| S0 a S1 | C-04 transcribir el plan de mitigación; M-03 tapar la contraseña de la captura 85; M-01 renumeración de CU (opcional) |
| Abril | Etapa 7 Seguimiento y control y cierre del documento |
Ya hechos el 06/12 (h5): I-01, I-03 a I-07, I-09, I-12, M-02, M-04 a M-06.

## 8. Riesgos
| Riesgo | Prob. | Impacto | Respuesta |
|---|---|---|---|
| Poca experiencia conjunta del equipo (FODA) | Alta | Alto | Pull Requests con revisión, specs antes del código, rotar Scrum Master |
| Capacidad sobreestimada (24 pts) | Alta | Alto | Se compromete solo el 80 %; recalibrar tras S1; la reserva de 50 pts no se compromete |
| Feriados y exámenes reducen horas | Media | Medio | Capacidad reducida en S1; buffer en S6 y abril |
| Preguntas abiertas de las specs (concepto de caja, edición de movimientos, comprobante, sesión) | Alta | Medio | Resolverlas en el repo antes del sprint que las usa |
| Sin hosting pago | Cierta | Medio | PC de la empresa con túnel gratuito; demo local |
| El administrador de Rupi no confirma más: nadie valida por Rupi | Media | Alto | Definir validador y recorrer los procedimientos relevados |
| Inconsistencias entre ER y diccionario (C-01) | Alta | Medio | Resolver en S0 antes de las migraciones |
| Cambio de calendario respecto del PDF | Media | Bajo | Decisión de Ramiro (sección 2) |

## 9. Decisiones que necesito de Ramiro
1. Resuelta (15/12/2026): opción B, Implementación del 07/12/2026 al 14/03/2027. 2. ¿Quién valida por parte de Rupi? 3. OK para crear issues y proteger `main` (siguen pendientes).
