# Plan de trabajo completo – Residencias Rupi (Grupo 23)
Estado: PROPUESTA para aprobar por Ramiro. Fecha: 06/12/2026.
Rótulo: TODOS los puntos, capacidades y fechas de sprint de este plan son ESTIMADOS (se recalibran con la velocidad real del Sprint 1). Los hechos del dominio salen de la tesis; el PDF no se modifica desde este plan.

## 1. Alcance y metodología
- Estudio preliminar a Diagnóstico: metodología clásica de Lardent (ya hechos). Diseño: marco clásico, con SDD/spec para el diseño detallado. Implementación: Scrum, sprints de 14 días. Seguimiento y control: etapa 7.
- Stack: Angular, C# ASP.NET Core (.NET 10), PostgreSQL, sin costo de hosting.
- Equipo: Ramiro, Pablo, Tobías. Entrega de la app: fin de desarrollo en marzo de 2027, abril como colchón de pruebas, Seguimiento y control y entrega.

## 2. Decisión de calendario (para Ramiro)
El PDF fija Implementación del 05/11/2026 al 05/03/2027 con 8 sprints de 14 días, pero hoy es 06/12 y el repositorio se creó el 06/12: los sprints desde el 05/11 ya pasaron sin trabajo en el repo. Propongo **re-fechar** desde el 07/12 (opción B, recomendada):

| Sprint | Desde | Hasta | Foco |
|---|---|---|---|
| S0 | 07/12/2026 | 20/12/2026 | Base técnica y cierre del Diseño detallado |
| S1 | 21/12/2026 | 03/01/2027 | Usuarios, habitaciones y camas (capacidad reducida por feriados) |
| S2 | 04/01/2027 | 17/01/2027 | Reservas, residentes y configuración |
| S3 | 18/01/2027 | 31/01/2027 | Cuotas, cobranza y cuenta corriente |
| S4 | 01/02/2027 | 14/02/2027 | Caja, impuestos y servicios, cuotas en bloque |
| S5 | 15/02/2027 | 28/02/2027 | Informes principales y ocupación histórica |
| S6 | 01/03/2027 | 14/03/2027 | Reportes restantes, estabilización |
| Cierre | 15/03/2027 | 30/04/2027 | Pruebas de aceptación, Seguimiento y control, documentación y entrega |

Nota sobre la cantidad de sprints: el PDF vigente (FINAL 06-12, 137 págs.) ya dice sprints de 14 días y su tabla de marco metodológico trae 8 sprints con fechas vacías. Este plan usa 7 sprints (S0 a S6) y deja abril como colchón de pruebas, Seguimiento y control y entrega, porque con la capacidad estimada un octavo sprint no agrega historias. El ajuste de esa tabla en el PDF queda atado a la decisión de re-fechar desde el 07/12 y lo aplicaría el hilo editor.

Opción A (calendario del PDF, desde 05/11): no es viable, porque S0 a S2 ya vencieron sin trabajo y quedarían solo 4 sprints para ~123 pts. Opción B termina el desarrollo el 14/03, nueve días después de lo que dice el PDF (05/03); si Ramiro lo aprueba, el cambio del PDF lo aplica el hilo editor, no este plan. Feriados (verificar): 24-25/12, 31/12-01/01, Carnaval en febrero, Semana Santa y 24/03 en marzo-abril.

## 3. Plan por sprint
Capacidad estimada: 24 pts por sprint (3 personas, ~8 pts c/u); S1 estimada en 18 por feriados. Total backlog ≈ 136 pts (ver docs/01-backlog.md).

| Sprint | Sprint goal | Historias (pts estimados) | Pts |
|---|---|---|---|
| S0 | El esqueleto compila, testea y corre en CI; modelo de BD aplicado | HT01 repo/CI (3), HT02 esqueleto (5), HT03 modelo BD y migraciones (5) | 13 |
| S1 | El administrador entra, crea usuarios con permisos y administra habitaciones y camas | HU01a (3), HU01b (5), HU14 (5), HU12 (3) | 16 |
| S2 | Se da de alta un residente con cama y se registra una reserva | HU06a (5), HU06c (3), HU06b (8), HU11 (3), HU17 (5) | 24 |
| S3 | Se genera la cuota, se cobra y se ve la cuenta corriente | HU07a (5), HU08 (3), HU07b (8), HU07c (5), HU15 (3) | 24 |
| S4 | Caja e impuestos y servicios operativos; cuotas en bloque | HU02 (5), HU04 (8), HU05 (3), HU09 (8) | 24 |
| S5 | Cuadro de deuda, cuadro mensual e informes principales | HU10 (3), HU03a (5), HU03b (5), HU03c (3), HU13 (5), HU16 (3) | 24 |
| S6 | Reportes restantes y app estable | HU18 (3), HR01 (8) + estabilización y buffer | 11 + buffer |
Dependencias respetadas: HU14 (S1) antes de HU06b (S2); HU06b antes de HU07a (S3); HU17 (S2) antes de HU04 (S4). Si la velocidad real es menor, se corta primero lo "Could" (HR01, HU18, HU16).
Las historias HU01 y HU04 ya tienen spec, criterios y tests definidos (docs/specs, docs/historias); el resto se especifica con SDD en el sprint anterior a implementarlas (spec antes que código).

## 4. Hitos y entregables
| Hito | Fecha estimada | Entregable |
|---|---|---|
| H0 Repo, CI y esqueleto | 20/12/2026 | Repo con CI verde, BD migrada, README |
| H1 Acceso y estructura | 03/01/2027 | Login, usuarios con permisos, habitaciones y camas |
| H2 Ingreso de residentes | 17/01/2027 | Reservas, altas y bajas de residentes |
| H3 Cuenta corriente | 31/01/2027 | Cuotas, cobranza y cuenta corriente |
| H4 Caja y servicios | 14/02/2027 | Caja, impuestos y servicios |
| H5 Informes | 28/02/2027 | Cuadro de deuda, cuadro mensual, ingresos y egresos |
| H6 Desarrollo terminado | 14/03/2027 | Reportes restantes y estabilización |
| H7 Entrega | 30/04/2027 | App probada, documentación de cierre, Seguimiento y control |
Entregable de cada sprint: incremento funcionando con los criterios verificados en la Sprint Review, issues cerrados, specs actualizadas y notas de la retro con 1-3 acciones.

## 5. Pruebas
- Pirámide: muchos unitarios (reglas de negocio), integración con PostgreSQL (permisos, caja, cuotas) y pocos E2E; en cada Pull Request corre CI.
- Cada criterio de aceptación tiene un test escrito antes del código (rojo, después verde).
- Pruebas ligadas a los RNF de la tesis: RNF02 (permisos en backend), RNF03 (nada se borra), RNF04 (informes coinciden con caja), RNF08 (copia de seguridad restaurable y consultas en tiempo razonable para un usuario).
- Datos de prueba inventados; nunca datos reales de residentes.
- Aceptación (abril): recorrer los procedimientos 1 a 7 relevados con datos de prueba. Pregunta abierta: quién valida por parte de Rupi, ya que Julián no confirma más.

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
| Capacidad sobreestimada (24 pts) | Alta | Alto | Recalibrar tras S1; cortar lo "Could" |
| Feriados y exámenes reducen horas | Media | Medio | Capacidad reducida en S1; buffer en S6 y abril |
| Preguntas abiertas de las specs (concepto de caja, edición de movimientos, comprobante, sesión) | Alta | Medio | Resolverlas en el repo antes del sprint que las usa |
| Sin hosting pago | Cierta | Medio | PC de la empresa con túnel gratuito; demo local |
| Julián no confirma más: nadie valida por Rupi | Media | Alto | Definir validador y recorrer los procedimientos relevados |
| Inconsistencias entre ER y diccionario (C-01) | Alta | Medio | Resolver en S0 antes de las migraciones |
| Cambio de calendario respecto del PDF | Media | Bajo | Decisión de Ramiro (sección 2) |

## 9. Decisiones que necesito de Ramiro
1. ¿Aprobás la opción B (re-fechar desde 07/12, fin de desarrollo el 14/03)? 2. ¿Quién valida por parte de Rupi? 3. OK para crear issues y proteger `main` (siguen pendientes).
