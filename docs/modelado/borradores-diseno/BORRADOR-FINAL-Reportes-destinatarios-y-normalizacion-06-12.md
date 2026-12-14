# BORRADOR FINAL: reportes, destinatarios y normalización (Diseño)

Estado: borrador verificado, para que lo aplique el hilo editor con OK de Ramiro. No se editó el documento oficial.
Base: `Grupo 23 - Residencias Rupi.pdf` (29/10, 121 págs.). Las páginas citadas son las del PDF actual.
Reemplaza al borrador anterior (agregados A1-A7 + puntos B1-B12): todos los puntos B quedan resueltos abajo, sin cambiar los nombres de los 23 reportes ni de los capítulos, para no tocar el índice ni los títulos de las maquetas.

Corrección a mi auditoría anterior: dije que el Relevamiento nombra ARS como moneda de Rupi. Es falso: el "(10000) ARS" de la p. 33 es el capital del grupo en la tabla de recursos. El PDF no dice qué moneda usa Rupi; solo habla de "pesos" (p. 49, Entrevista Nº 2). Por eso los ejemplos pasan a "Pesos" y el código de moneda queda pendiente.

## 1. Cómo se aplica (orden para el hilo editor)

1. Hacer backup del DOCX y del PDF.
2. Aplicar las secciones 2 a 7 en este orden: diccionario, tipos, reglas, normalización, reportes, vistas.
3. Aplicar la sección 8 (imágenes y diagramas a regenerar a mano) y la 9 (pendientes).
4. Revisar el índice completo, regenerar el PDF y confirmar que las páginas del índice coinciden.

Agregados puros: 2.2 (tipos), 3, 4.1, 4.2, 4.3, 5.2, 6.1, 6.2 y 9. El resto son cambios de texto ya escrito, con la decisión tomada y su razón en la sección 1.

## 1. Decisiones tomadas (antes B1-B12)

| Punto | Decisión | Razón |
|---|---|---|
| B1 deuda sin residencia | Se agrega `amount` a `resident_notes`; la deuda sin residencia es la suma de las notas marcadas como detalle de deuda de residentes sin cama vigente. | Es el dato que pide CU33 ("deuda sin residencia") y hoy no existe en ninguna tabla. |
| B2 cuenta bancaria | Se mantiene el título del reporte 7. Se aclara que "cuenta bancaria" es el canal `banco` (se muestra "Cuenta bancaria") y que el sistema no distingue entre varias cuentas. | La fuente (E3 P6 y P9) pide filtro efectivo/cuenta bancaria, no varias cuentas. Si Rupi tiene varias cuentas, queda pendiente. No cambia ninguna imagen. |
| B3a canal vs is_cash | `cash_movements.channel` es el canal real del movimiento (lo usan los reportes). `cash_operations.is_cash` solo propone el canal por defecto al cargar. | Un mismo concepto (ej. cobranza) puede pagarse en efectivo o por transferencia (Entrevista Nº 2), así que el canal no se deriva de la operación. |
| B3b is_income | Se mueve a `cash_operation_groups.is_income`. Se quita de `cash_movements`. | El sistema actual muestra grupos distintos bajo el botón "ingreso" y bajo "egreso": el grupo determina el sentido. Evita dependencia transitiva. |
| B3c entity_name / tax_name | Se quitan; se agrega `service_type` (impuesto / servicio). | "Entes y tributos" quedaron fuera del modelo; el documento distingue impuesto o servicio (CU28). |
| B4 pagos duplicados | Se conservan las 19 tablas con roles distintos: `resident_account_entries` es el libro de la cuenta corriente (cargos y pagos, de ahí sale el saldo); `payment_applications` reparte cada cobro entre cuotas (CU40). Regla: la suma aplicada de un cobro no supera el importe del pago. | Evita rehacer el diagrama de 19 tablas. CU40 ya dice "cuotas con saldo", o sea que admite pago parcial. |
| B4 pago parcial | La cuota queda "pendiente" hasta cubrir su importe; el pendiente es importe menos lo aplicado. | No hace falta un estado nuevo. |
| B5 moneda | Los importes se agrupan por moneda; con una sola moneda cargada no cambia lo que se ve. Ejemplos con "Pesos". Código real de moneda: pendiente. | No cambia filtros ni imágenes. |
| B6 anulados | El anulado conserva su importe original, se marca "Anulado" y no suma en los totales. Se agregan `voided_at` y `voided_by`. | La maqueta del reporte 6 ya muestra el importe original; el texto decía 0. RNF03 pide conservar historial; el reporte 23 es de auditoría. |
| B7 fecha | Los reportes 10, 16 y 19 conservan el parámetro Fecha: las vistas con fecha pasan a funciones con parámetro. | Así la fecha del filtro es real y las imágenes no cambian. |
| B8 tablas de origen | Se completan para todos los reportes (sección 6.3). | Cada columna debe poder derivarse de la base. |
| B9 "Resultado" | Se mantiene; se aclara que es la diferencia de caja del período (no incluye sueldos ni retiros de socios) y solo la ve quien tiene permiso Informes (ver). | Es el resumen que ya tiene el sistema actual (E3 P9); la información confidencial de socios no entra. |
| B10 valor agregado | Los 13 se mantienen con la definición del propio documento: calculan, cruzan o comparan datos, o entregan lo que el sistema actual no da (15 y 23 por esa vía). 8 y 21, y 4 y 6, se mantienen y se diferencian en el texto. | No se pierden reportes pedidos por el profesor (12-15). |
| B11 tipos | Se agrega la tabla de tipos (2.2). | Cierra el pendiente declarado. |
| B12 metadata | La tabla de metadata pasa a cubrir los 23 reportes. | Hoy cubre solo los 10 existentes. |
| Reporte 13 | Actualizar la cuota cambia el valor de cada residente y se aplica a las cuotas que se generen desde ese momento. | Regla ya escrita en el ABM (p. 117): "el valor de la cuota se usa al generar la cuota mensual (CU16)". |

## 2. Diccionario de datos (p. 93-94)

### 2.1 Filas que cambian del diccionario
| Tabla | Texto nuevo de "Columnas (PK, FK y datos)" |
|---|---|
| resident_notes | id, resident_id (FK), note_date, text, is_debt_detail, amount (nulo; importe cuando es detalle de deuda) |
| monthly_fees | id, resident_id (FK), period, due_date, concept, concept_type (cuota / deposito / inscripcion / interes / otro), amount, status (pendiente / pagada) |
| cash_movements | id, business_unit_id (FK), cash_operation_id (FK), currency_id (FK), movement_date, channel (efectivo / banco), amount, receipt_number (nº de planilla), paid_to, is_voided, voided_at (nulo), voided_by (FK a users, nulo), observations |
| cash_operations | id, cash_operation_group_id (FK), name, is_active, is_cash (propone el canal al cargar) |
| cash_operation_groups | id, name, is_header, is_active, is_income (ingreso o egreso) |
| tax_services | id, business_unit_id (FK), name, service_type (impuesto / servicio), is_active |

El resto de las filas no cambia. Texto de ayuda al pie de la tabla: "receipt_number es el número de planilla; el comprobante (CU42) se imprime desde el movimiento."

### 2.2 Tipos y obligatoriedad (tabla nueva, a continuación del diccionario)
Los tipos son los de PostgreSQL. NN = obligatorio; N = admite nulo. Toda tabla tiene `id integer` generado, clave primaria. Los tipos son propuesta de diseño.

| Tabla | Campos |
|---|---|
| users | user_name varchar(50) NN único · password_hash varchar(255) NN · is_admin boolean NN · is_active boolean NN |
| user_module_permissions | user_id integer NN FK · module_code varchar(30) NN · can_view boolean NN · can_modify boolean NN · único (user_id, module_code) |
| business_units | name varchar(100) NN · unit_type varchar(20) NN · is_active boolean NN |
| rooms | business_unit_id integer NN FK · number varchar(10) NN · room_type varchar(30) NN · gender varchar(15) N |
| beds | room_id integer NN FK · number varchar(10) NN · is_active boolean NN |
| residents | first_name varchar(60) NN · last_name varchar(60) NN · document_number varchar(20) N · phone varchar(30) N · email varchar(120) N · monthly_fee_amount numeric(12,2) NN · is_active boolean NN |
| resident_notes | resident_id integer NN FK · note_date date NN · text text NN · is_debt_detail boolean NN · amount numeric(12,2) N |
| bed_assignments | resident_id integer NN FK · bed_id integer NN FK · start_date date NN · end_date date N |
| bed_reservations | resident_id integer NN FK · bed_id integer NN FK · reservation_year smallint NN · reservation_date date NN |
| monthly_fees | resident_id integer NN FK · period date NN · due_date date NN · concept varchar(80) NN · concept_type varchar(15) NN · amount numeric(12,2) NN · status varchar(10) NN |
| resident_account_entries | resident_id integer NN FK · monthly_fee_id integer N FK · cash_movement_id integer N FK · entry_date date NN · concept varchar(80) NN · entry_type varchar(10) NN · amount numeric(12,2) NN |
| payment_applications | cash_movement_id integer NN FK · monthly_fee_id integer NN FK · applied_amount numeric(12,2) NN |
| cash_movements | business_unit_id integer NN FK · cash_operation_id integer NN FK · currency_id integer NN FK · movement_date date NN · channel varchar(10) NN · amount numeric(12,2) NN · receipt_number varchar(20) N · paid_to varchar(100) N · is_voided boolean NN · voided_at timestamp N · voided_by integer N FK · observations text N |
| cash_operations | cash_operation_group_id integer NN FK · name varchar(100) NN · is_active boolean NN · is_cash boolean NN |
| cash_operation_groups | name varchar(100) NN · is_header boolean NN · is_active boolean NN · is_income boolean NN |
| currencies | code varchar(3) NN único · name varchar(40) NN |
| tax_services | business_unit_id integer NN FK · name varchar(100) NN · service_type varchar(10) NN · is_active boolean NN |
| tax_service_charges | tax_service_id integer NN FK · cash_movement_id integer N FK · period date NN · due_date date NN · amount numeric(12,2) NN · paid_amount numeric(12,2) N · paid_date date N |
| employees | first_name varchar(60) NN · last_name varchar(60) NN · document_number varchar(20) N · phone varchar(30) N · position varchar(60) N · is_active boolean NN |

Pendiente: la obligatoriedad de document_number, phone y email de residentes y empleados depende de la ficha (documento del administrador), todavía abierta (p. 93).

## 3. Reglas de integridad (lista nueva, a continuación de "Relaciones y cardinalidad", p. 94)

- Una cama tiene como máximo una asignación vigente (end_date nulo), y un residente tiene como máximo una.
- Una cama tiene como máximo una reserva por año.
- Un residente tiene un solo registro de cuota por período y concepto.
- Un movimiento anulado no se borra: queda con is_voided verdadero, su importe original, la fecha y el usuario que lo anuló. Al anularlo se quitan sus aplicaciones de cobro y las cuotas afectadas vuelven a quedar pendientes si corresponde.
- La suma aplicada de un cobro (payment_applications) no supera el importe de su movimiento.
- Todo importe de un reporte se suma por moneda.

Texto a agregar en "Relaciones y cardinalidad": "cash_movements N - 1 users (voided_by, solo si está anulado)" y "cash_operation_groups define si sus operaciones son de ingreso o egreso."

## 4. Normalización (p. 94-95)

### 4.1 Texto que cambia
En "Tercera forma normal": agregar "si una operación es de ingreso o de egreso lo define su grupo (cash_operation_groups.is_income) y no se repite en cada movimiento".
En "Datos operativos que se guardan aunque podrían calcularse": **quitar** la frase "y si el movimiento es ingreso o egreso, que se fija al registrarlo" (ya no se guarda). Agregar: "el canal del movimiento (efectivo o banco), que no se deduce de la operación porque una misma operación puede pagarse de las dos formas; is_cash de la operación solo propone el canal al cargar".
Agregar a "Datos derivados que no se almacenan": "importe pendiente de una cuota (importe menos lo aplicado)".
Corregir la frase "el nombre de la residencia en business_units" (queda igual) y no mencionar entidad ni ente en tax_services.

### 4.2 Tabla nueva "Dependencias por tabla" (al final de la sección)
| Tabla | Clave | Dependencia | Forma normal |
|---|---|---|---|
| users, business_units, currencies, employees | id | todos los atributos describen a la entidad | 3FN |
| user_module_permissions | id (único user_id + module_code) | permisos del usuario en el módulo | 3FN |
| rooms, beds | id | tipo y género son de la habitación, no de la cama | 3FN |
| residents, resident_notes | id | datos y cuota del residente; importe de la nota | 3FN |
| bed_assignments, bed_reservations | id | fechas de la asignación o de la reserva | 3FN |
| monthly_fees | id | período, vencimiento, concepto, tipo, importe y estado | 3FN |
| resident_account_entries | id | fecha, concepto, tipo e importe del asiento | 3FN |
| payment_applications | id | importe aplicado de un cobro a una cuota | 3FN |
| cash_operation_groups, cash_operations | id | el grupo define ingreso/egreso; la operación define su grupo | 3FN |
| cash_movements | id | operación, moneda, canal, importe y anulación del movimiento | 3FN |
| tax_services, tax_service_charges | id | servicio y su carga por período | 3FN |

Redundancias controladas declaradas (no son violaciones, se justifican): el estado de la cuota; el importe y la fecha pagados de una carga de servicio, que repiten los del movimiento vinculado; el importe del pago en el libro de la cuenta corriente, que repite la suma de sus aplicaciones. Todas se actualizan en la misma operación que el pago.

## 5. Reportería: texto general (p. 95-98)

### 5.1 Proforma de reporte: dos filas nuevas, después de "Módulo y permiso"
| Campo | Contenido |
|---|---|
| Usuario | [Perfil y permiso con que se consulta] |
| Uso y frecuencia | [Decisión que apoya] · [Frecuencia de consulta] |

También reemplazar la fila "Tablas de origen" por "Tablas de origen [Tablas o vistas, con los campos principales]". Agregar la nota: "Los importes se agrupan por moneda. Los reportes con importes excluyen los movimientos anulados salvo el 6 y el 23."

### 5.2 Texto previo a la tabla de usuarios (sección nueva entre "Catálogo de reportes" y "Metadata y extracción por reporte")
"Todos los reportes los consulta el Administrador o un usuario con permiso de ver el módulo indicado (Entrevista Nº 2, P21). La información de rentabilidad, ganancias netas, sueldos y retiros de los socios es confidencial (Entrevista Nº 1, P18) y no se incluye en ningún reporte; el 'resultado' de los reportes 5 y 17 es la diferencia entre ingresos y egresos de caja del período."

| Nº | Reporte | Permiso (módulo) | Decisión que apoya (fuente de la ficha) | Frecuencia (propuesta, a validar) |
|---|---|---|---|---|
| 1 | Cuadro de deuda | Informes | Cobranza (documento del administrador; Proc. 6) | A demanda y a fin de mes |
| 2 | Cumplimiento de mensualidades | Informes | Residentes con saldo 0 y meses adeudados (E1 P14) | A demanda |
| 3 | Cuadro mensual | Informes | Control mensual de ingresos y egresos (E3 P4) | Mensual |
| 4 | Listado de ingresos y egresos | Informes | Verificar movimientos exportados a Excel (E2) | A demanda |
| 5 | Resumen de ingresos y egresos | Informes | Totales por período (E3 P9) | Mensual |
| 6 | Listado de movimientos | Informes | Consulta de caja con filtros (E3 P9) | A demanda |
| 7 | Flujo de dinero por cuenta bancaria y efectivo | Caja | Control de efectivo y banco (E3 P6, P9) | Mensual |
| 8 | Intereses pagados por servicio | Impuestos y servicios | Control de intereses (E3 P11) | Mensual |
| 9 | Impuestos y servicios para pagar | Impuestos y servicios | Pagos pendientes y vencimientos (E3 P5) | Semanal |
| 10 | Ocupación de camas por residencia | Habitaciones y camas | Disponibilidad (E2 P7) | A demanda |
| 11 | Ocupación histórica comparativa | Reservas y ocupación | Comparar con el año anterior (E3 P20) | Mensual |
| 12 | Reservas de camas | Reservas y ocupación | Reservas del año siguiente (Proc. 1) | Anual |
| 13 | Residentes activos con cuota | Cuentas corrientes y cuotas | Actualizar cuotas en bloque (E3 P3) | Cuando cambia la cuota |
| 14 | Cuenta corriente del residente | Cuentas corrientes y cuotas | Consultar saldo (documento del administrador) | A demanda |
| 15 | Gastos de mantenimiento | Caja | Mantenimiento como movimiento (E3 P7) | Mensual |
| 16 | Antigüedad de la deuda por residente | Informes | Priorizar cobranza (Mandato ampliado) | Mensual |
| 17 | Ingresos y egresos contra el mismo mes del año anterior | Informes | Comparación interanual (E3 P20) | Mensual |
| 18 | Ingresos por concepto y unidad de gestión | Informes | Aporte de cada concepto (documento del administrador) | Mensual |
| 19 | Ocupación por tipo de habitación y género | Habitaciones y camas | Ubicar residentes (E2 P7) | A demanda |
| 20 | Distribución de residentes por valor de cuota | Cuentas corrientes y cuotas | Antes de actualizar cuotas (E3 P3) | Cuando cambia la cuota |
| 21 | Gasto por impuesto y servicio | Impuestos y servicios | Gasto por servicio (E3 P11) | Mensual |
| 22 | Camas disponibles para asignar | Habitaciones y camas | Asignar cama a un nuevo residente (E2 P4, P7) | Por cada ingreso |
| 23 | Movimientos anulados | Caja | Control de anulaciones (documento del administrador, Caja) | A demanda |

## 6. Reportes: cambios por ficha (p. 99-113), metadata y origen

### 6.1 Cambios de cada ficha (se agregan las dos filas Usuario y Uso y frecuencia a las 23 con el texto de 5.2)
| Nº | Campo | Texto nuevo |
|---|---|---|
| 1 | Columnas | Residencia, Residente, Cuotas adeudadas, Otros conceptos, Saldo |
| 1 | Tablas de origen | resident_account_entries, monthly_fees, payment_applications, cash_movements, resident_notes, residents, bed_assignments, beds, rooms, business_units |
| 1 | Regla de cálculo | Saldo = suma de cargos menos suma de pagos con fecha hasta la fecha elegida. Cuotas adeudadas = cuotas de tipo cuota vencidas a la fecha con importe pendiente (importe menos lo aplicado a esa fecha). Otros conceptos = conceptos distintos de la cuota con importe pendiente. La deuda sin residencia suma las notas marcadas como detalle de deuda (resident_notes.amount) de residentes sin cama vigente. |
| 2 | Tablas de origen | monthly_fees, resident_account_entries, residents, bed_assignments, beds |
| 2 | Regla de cálculo | Mes pago = cuota con estado pagada; mes adeudado = cuota pendiente vencida; Saldo = cargos menos pagos del residente; Cama = cama con asignación vigente. |
| 3 | Regla de cálculo | Suma de importes no anulados por concepto (grupo de operación) en el período, solo de grupos de ingreso o de egreso según el filtro (cash_operation_groups.is_income). |
| 3 | Tablas de origen | cash_movements, cash_operations, cash_operation_groups, business_units |
| 4 | Columnas | Fecha, Operación, Detalle, Moneda, Importe, Nº planilla |
| 4 | Tablas de origen | cash_movements, cash_operations, currencies, resident_account_entries, residents |
| 4 | Regla de cálculo | Excluye anulados salvo que se pida verlos. Detalle = nombre del residente en las cobranzas; en los demás movimientos, "pagar a" y, si falta, observaciones. Nº planilla = receipt_number. Exporta a Excel. |
| 5 | Tablas de origen | cash_movements, cash_operations, cash_operation_groups, business_units |
| 5 | Regla de cálculo | Resultado = ingresos menos egresos de caja del período, sin anulados (no es rentabilidad: no incluye sueldos ni retiros de socios). |
| 6 | Tablas de origen | cash_movements, cash_operations |
| 6 | Regla de cálculo | Muestra vigentes y anulados. El anulado se muestra con su importe original y el estado Anulado, y no suma en ningún total. |
| 7 | Objetivo | Ver el flujo de dinero por efectivo y por cuenta bancaria (canal banco), combinable con otros filtros. El sistema no distingue entre varias cuentas bancarias. |
| 7 | Parámetros | Canal (Efectivo / Cuenta bancaria), Período, Operación |
| 7 | Tablas de origen | cash_movements (channel), cash_operations, cash_operation_groups |
| 7 | Regla de cálculo | Agrupa por canal y moneda; saldo del período = ingresos menos egresos; ingreso o egreso según el grupo de la operación. |
| 8 | Regla de cálculo | Pagos con interés = cargas con importe pagado mayor al importe; Interés = importe pagado menos importe del período, solo cuando es positivo. Muestra solo servicios que pagaron interés. |
| 9 | Regla de cálculo | Pendiente = carga sin fecha de pago (paid_date nulo). |
| 10 | Tablas de origen | beds, rooms, bed_assignments, business_units |
| 10 | Regla de cálculo | A la fecha elegida: ocupadas = camas activas con asignación vigente en esa fecha; libres = camas activas menos ocupadas; % = ocupadas / camas activas de la residencia. Solo unidades de tipo residencia. |
| 11 | Regla de cálculo | Cuenta residentes distintos con asignación vigente en el mes (inicio antes del fin de mes y fin vacío o posterior al inicio de mes). Solo unidades de tipo residencia. |
| 12 | Tablas de origen | bed_reservations, residents, beds, rooms, business_units |
| 13 | Tablas de origen | residents, bed_assignments, beds, rooms, business_units |
| 13 | Regla de cálculo | Solo residentes activos. El botón cambia monthly_fee_amount de todos los residentes del valor filtrado (ej. 300 a 310); se aplica a las cuotas que se generen desde ese momento (CU16), no a las ya generadas. |
| 14 | Tablas de origen | resident_account_entries |
| 14 | Regla de cálculo | Saldo acumulado = suma de cargos menos suma de pagos hasta cada fila. |
| 15 | Tablas de origen | cash_movements, cash_operations, cash_operation_groups, business_units |
| 15 | Regla de cálculo | Movimientos no anulados del grupo de operaciones de mantenimiento, de unidades de tipo residencia; reclamos y solicitudes quedan fuera. Detalle = observaciones. |
| 16 | Objetivo | Clasificar la deuda de cada residente según los días de atraso, para priorizar la cobranza. |
| 16 | Tablas de origen | monthly_fees, payment_applications, cash_movements, residents, bed_assignments, beds, rooms |
| 16 | Regla de cálculo | A la fecha elegida, cada cuota vencida con importe pendiente (importe menos lo aplicado a esa fecha) se ubica en el tramo 0-30, 31-60 o más de 60 días según su vencimiento. No cuenta cuotas aún no vencidas. |
| 17 | Regla de cálculo | Diferencia = ingreso o egreso del mes menos el del mismo mes del año anterior; variación % = diferencia / año anterior (sin dato si el año anterior es 0). Misma moneda. |
| 17 | Tablas de origen | cash_movements, cash_operations, cash_operation_groups, business_units |
| 18 | Tablas de origen | cash_movements, cash_operations, cash_operation_groups, business_units |
| 18 | Regla de cálculo | Suma de ingresos no anulados por grupo de operación de ingreso; Total = suma de todos los grupos de ingreso del período (si hay otros grupos además de los mostrados, se agrega una columna por grupo). |
| 19 | Parámetros | Residencia, Fecha |
| 19 | Tablas de origen | rooms, beds, bed_assignments, business_units |
| 19 | Regla de cálculo | Camas libres = camas activas sin asignación vigente a la fecha, agrupadas por tipo y género de la habitación; ocupadas = camas activas con asignación vigente. |
| 20 | Tablas de origen | residents, bed_assignments, beds, rooms, business_units |
| 20 | Regla de cálculo | Agrupa residentes activos por monto de cuota (monthly_fee_amount); Total mensual = valor de cuota por cantidad de residentes. |
| 21 | Tablas de origen | tax_service_charges, tax_services |
| 21 | Regla de cálculo | Por servicio y período de cargas pagadas: Importe = suma de amount; Interés = suma de lo pagado por encima del importe; Total pagado = suma de paid_amount. Muestra todos los servicios pagados, con o sin interés. |
| 22 | Regla de cálculo | Cama libre = activa, sin asignación vigente y sin reserva para el año siguiente. Solo residencias. |
| 23 | Columnas | Fecha, Operación, Importe original, Observación, Anulado por, Fecha de anulación |
| 23 | Tablas de origen | cash_movements, cash_operations, users |
| 23 | Regla de cálculo | Movimientos con is_voided verdadero. El importe original se conserva en el registro; la fecha y el usuario que anuló salen de voided_at y voided_by. |

Reportes no mencionados: sin cambios, salvo las dos filas nuevas.

### 6.2 Metadata y extracción por reporte (p. 98)
La tabla pasa a cubrir los 23 reportes con las mismas columnas (Objetivo, Parámetros, Columnas, Tablas de origen, Regla de cálculo), tomando el texto final de las fichas. El hilo editor debe copiar el texto final de cada ficha (original más los cambios de 6.1) y no duplicar con otra versión.
Texto previo: "Permiso necesario: ver el módulo indicado. Se excluyen los registros anulados salvo que el filtro lo pida. Los listados se pueden exportar a Excel. Los importes se agrupan por moneda."

### 6.3 Origen de cada columna (tabla nueva dentro de "Metadata y extracción por reporte")
Cada dato sale de un campo del diccionario final (sección 2). "→" indica un cruce de tablas.

| Nº | Columna | Origen (tabla.campo) |
|---|---|---|
| 1 | Residencia | business_units.name (→ rooms.business_unit_id → beds.room_id → bed_assignments.bed_id) |
| 1 | Residente | residents.last_name, residents.first_name |
| 1 | Cuotas adeudadas | monthly_fees.period, monthly_fees.amount, payment_applications.applied_amount |
| 1 | Otros conceptos | monthly_fees.concept, monthly_fees.concept_type |
| 1 | Saldo | resident_account_entries.amount, resident_account_entries.entry_type, resident_account_entries.entry_date |
| 1 | Deuda sin residencia | resident_notes.amount, resident_notes.is_debt_detail, bed_assignments.end_date |
| 2 | Residente | residents.last_name, residents.first_name |
| 2 | Cama | beds.number (→ bed_assignments.bed_id con end_date nulo) |
| 2 | Meses pagos / adeudados | monthly_fees.period, monthly_fees.status, monthly_fees.due_date |
| 2 | Saldo | resident_account_entries.amount, resident_account_entries.entry_type |
| 3 | Concepto | cash_operation_groups.name (→ cash_operations.cash_operation_group_id) |
| 3 | Cantidad | cantidad de cash_movements.id |
| 3 | Importe | cash_movements.amount |
| 4 | Fecha | cash_movements.movement_date |
| 4 | Operación | cash_operations.name |
| 4 | Detalle | residents.last_name (→ resident_account_entries.cash_movement_id); cash_movements.paid_to; cash_movements.observations |
| 4 | Moneda | currencies.code |
| 4 | Importe | cash_movements.amount |
| 4 | Nº planilla | cash_movements.receipt_number |
| 5 | Período | cash_movements.movement_date (por mes) |
| 5 | Ingresos / Egresos | cash_movements.amount, cash_operation_groups.is_income |
| 5 | Resultado | ingresos menos egresos (derivado) |
| 6 | Fecha | cash_movements.movement_date |
| 6 | Operación | cash_operations.name |
| 6 | Canal | cash_movements.channel |
| 6 | Importe | cash_movements.amount |
| 6 | Estado | cash_movements.is_voided |
| 7 | Canal | cash_movements.channel |
| 7 | Ingresos / Egresos | cash_movements.amount, cash_operation_groups.is_income |
| 7 | Saldo del período | ingresos menos egresos (derivado) |
| 8 | Servicio | tax_services.name |
| 8 | Pagos con interés | cantidad de tax_service_charges.id con paid_amount mayor a amount |
| 8 | Interés total | tax_service_charges.paid_amount, tax_service_charges.amount |
| 9 | Servicio | tax_services.name |
| 9 | Período | tax_service_charges.period |
| 9 | Importe | tax_service_charges.amount |
| 9 | Vencimiento | tax_service_charges.due_date |
| 10 | Residencia | business_units.name |
| 10 | Camas / Ocupadas / Libres / % | beds.id, bed_assignments.start_date, bed_assignments.end_date (derivado) |
| 11 | Residencia | business_units.name |
| 11 | Mes actual / Mismo mes año anterior / Diferencia | bed_assignments.resident_id, bed_assignments.start_date, bed_assignments.end_date |
| 12 | Residente | residents.last_name, residents.first_name |
| 12 | Residencia | business_units.name |
| 12 | Habitación / cama | rooms.number, beds.number |
| 12 | Fecha de reserva | bed_reservations.reservation_date |
| 13 | Residente | residents.last_name, residents.first_name |
| 13 | Residencia | business_units.name |
| 13 | Cuota actual | residents.monthly_fee_amount |
| 13 | Cuota nueva | valor ingresado por el usuario; se guarda en residents.monthly_fee_amount |
| 14 | Fecha | resident_account_entries.entry_date |
| 14 | Concepto | resident_account_entries.concept |
| 14 | Cargo / Pago | resident_account_entries.amount, resident_account_entries.entry_type |
| 14 | Saldo | acumulado de cargos menos pagos (derivado) |
| 15 | Fecha | cash_movements.movement_date |
| 15 | Residencia | business_units.name |
| 15 | Detalle | cash_movements.observations |
| 15 | Importe | cash_movements.amount |
| 16 | Residente | residents.last_name, residents.first_name |
| 16 | Tramos de días | monthly_fees.due_date, monthly_fees.amount, payment_applications.applied_amount |
| 17 | Concepto | cash_operation_groups.is_income (Ingresos / Egresos) |
| 17 | Mes actual / Año anterior | cash_movements.amount, cash_movements.movement_date |
| 18 | Unidad de gestión | business_units.name |
| 18 | Cuotas / Inscripciones / Depósitos | cash_movements.amount agrupado por cash_operation_groups.name |
| 19 | Tipo de habitación / Género | rooms.room_type, rooms.gender |
| 19 | Camas / Ocupadas / Libres | beds.id, bed_assignments.end_date (derivado) |
| 20 | Valor de cuota | residents.monthly_fee_amount |
| 20 | Residentes / Total mensual | cantidad de residents.id (derivado) |
| 21 | Servicio | tax_services.name |
| 21 | Importe / Interés / Total pagado | tax_service_charges.amount, tax_service_charges.paid_amount |
| 22 | Residencia / Habitación / Cama | business_units.name, rooms.number, beds.number |
| 22 | Tipo / Género | rooms.room_type, rooms.gender |
| 23 | Fecha | cash_movements.movement_date |
| 23 | Operación | cash_operations.name |
| 23 | Importe original | cash_movements.amount |
| 23 | Observación | cash_movements.observations |
| 23 | Anulado por / Fecha de anulación | users.user_name (→ cash_movements.voided_by), cash_movements.voided_at |

## 7. Vistas y funciones de consulta (p. 114-115)

Cambios en la tabla de vistas: `vw_bed_occupancy` pasa a `fn_bed_occupancy(fecha)` (alimenta 10 y 19); `vw_debt_aging` pasa a `fn_debt_aging(fecha)` (alimenta 16); `vw_service_interest` alimenta 8 y 21 (ahora incluye la unidad de gestión). Texto previo: "Las vistas y funciones encapsulan la extracción de los reportes de valor agregado; la aplicación solo agrega filtros por parámetro. Las funciones reciben la fecha del reporte."

```sql
CREATE FUNCTION fn_bed_occupancy(p_date date)
RETURNS TABLE (business_unit_id integer, residence varchar, room_type varchar,
               gender varchar, beds bigint, occupied bigint, free bigint) AS $$
  SELECT bu.id, bu.name, r.room_type, r.gender,
         COUNT(b.id), COUNT(ba.id), COUNT(b.id) - COUNT(ba.id)
  FROM business_units bu
  JOIN rooms r ON r.business_unit_id = bu.id
  JOIN beds b ON b.room_id = r.id AND b.is_active
  LEFT JOIN bed_assignments ba ON ba.bed_id = b.id
        AND ba.start_date <= p_date AND (ba.end_date IS NULL OR ba.end_date > p_date)
  WHERE bu.unit_type = 'residencia'
  GROUP BY bu.id, bu.name, r.room_type, r.gender;
$$ LANGUAGE sql STABLE;

CREATE VIEW vw_available_beds AS
SELECT bu.name AS residence, r.number AS room, b.number AS bed, r.room_type, r.gender
FROM beds b JOIN rooms r ON r.id = b.room_id
JOIN business_units bu ON bu.id = r.business_unit_id
WHERE b.is_active AND bu.unit_type = 'residencia'
  AND NOT EXISTS (SELECT 1 FROM bed_assignments ba
                  WHERE ba.bed_id = b.id AND ba.end_date IS NULL)
  AND NOT EXISTS (SELECT 1 FROM bed_reservations br
                  WHERE br.bed_id = b.id
                    AND br.reservation_year = EXTRACT(YEAR FROM CURRENT_DATE) + 1);

CREATE VIEW vw_cash_flow_by_month AS
SELECT m.business_unit_id, m.currency_id,
       date_trunc('month', m.movement_date) AS month,
       SUM(m.amount) FILTER (WHERE g.is_income) AS income,
       SUM(m.amount) FILTER (WHERE NOT g.is_income) AS expense
FROM cash_movements m
JOIN cash_operations o ON o.id = m.cash_operation_id
JOIN cash_operation_groups g ON g.id = o.cash_operation_group_id
WHERE NOT m.is_voided
GROUP BY m.business_unit_id, m.currency_id, date_trunc('month', m.movement_date);

CREATE VIEW vw_cash_flow_by_channel AS
SELECT m.business_unit_id, m.currency_id, m.channel,
       date_trunc('month', m.movement_date) AS month,
       SUM(m.amount) FILTER (WHERE g.is_income) AS income,
       SUM(m.amount) FILTER (WHERE NOT g.is_income) AS expense
FROM cash_movements m
JOIN cash_operations o ON o.id = m.cash_operation_id
JOIN cash_operation_groups g ON g.id = o.cash_operation_group_id
WHERE NOT m.is_voided
GROUP BY m.business_unit_id, m.currency_id, m.channel,
         date_trunc('month', m.movement_date);

CREATE VIEW vw_monthly_year_over_year AS
SELECT cur.business_unit_id, cur.currency_id, cur.month,
       cur.income, prev.income AS income_prev_year,
       cur.expense, prev.expense AS expense_prev_year
FROM vw_cash_flow_by_month cur
LEFT JOIN vw_cash_flow_by_month prev
  ON prev.business_unit_id = cur.business_unit_id
 AND prev.currency_id = cur.currency_id
 AND prev.month = cur.month - INTERVAL '1 year';

CREATE VIEW vw_service_interest AS
SELECT ts.business_unit_id, ts.id AS tax_service_id, ts.name, c.period,
       c.amount, c.paid_amount, GREATEST(c.paid_amount - c.amount, 0) AS interest
FROM tax_service_charges c
JOIN tax_services ts ON ts.id = c.tax_service_id
WHERE c.paid_amount IS NOT NULL;

CREATE FUNCTION fn_debt_aging(p_date date)
RETURNS TABLE (resident_id integer, days_0_30 numeric, days_31_60 numeric, over_60 numeric) AS $$
  SELECT x.resident_id,
         SUM(x.pending) FILTER (WHERE p_date - x.due_date BETWEEN 0 AND 30),
         SUM(x.pending) FILTER (WHERE p_date - x.due_date BETWEEN 31 AND 60),
         SUM(x.pending) FILTER (WHERE p_date - x.due_date > 60)
  FROM (SELECT f.resident_id, f.due_date,
               f.amount - COALESCE(SUM(pa.applied_amount)
                          FILTER (WHERE cm.id IS NOT NULL), 0) AS pending
        FROM monthly_fees f
        LEFT JOIN payment_applications pa ON pa.monthly_fee_id = f.id
        LEFT JOIN cash_movements cm ON cm.id = pa.cash_movement_id
             AND cm.movement_date <= p_date AND NOT cm.is_voided
        WHERE f.due_date <= p_date
        GROUP BY f.id, f.resident_id, f.due_date, f.amount) x
  WHERE x.pending > 0
  GROUP BY x.resident_id;
$$ LANGUAGE sql STABLE;

CREATE VIEW vw_monthly_occupancy AS
SELECT bu.id AS business_unit_id, m.month, COUNT(DISTINCT ba.resident_id) AS residents
FROM business_units bu
CROSS JOIN LATERAL generate_series(date_trunc('month', CURRENT_DATE - INTERVAL '5 years'),
          date_trunc('month', CURRENT_DATE), INTERVAL '1 month') AS m(month)
JOIN rooms r ON r.business_unit_id = bu.id
JOIN beds b ON b.room_id = r.id
JOIN bed_assignments ba ON ba.bed_id = b.id
 AND ba.start_date < m.month + INTERVAL '1 month'
 AND (ba.end_date IS NULL OR ba.end_date >= m.month)
WHERE bu.unit_type = 'residencia'
GROUP BY bu.id, m.month;
```

Cambios respecto del texto actual (para que el editor los reconozca): se agregan `currency_id` y el join a grupos en las dos vistas de flujo y en la interanual; `vw_service_interest` agrega `business_unit_id`; `fn_debt_aging` usa lo aplicado y la fecha del parámetro; `vw_bed_occupancy` usa la fecha del parámetro; `vw_available_beds` y `vw_monthly_occupancy` quedan limitadas a residencias.

## 8. Imágenes y diagramas a revisar a mano

Imágenes de maqueta: ningún texto de este borrador obliga a regenerar una imagen, salvo dos cambios menores a mano (Tobías): en la maqueta 4 reemplazar la moneda de ejemplo "UYU" por "Pesos". Las columnas nuevas del reporte 23 ("Anulado por", "Fecha de anulación") quedan solo en la ficha; la maqueta 23 puede dejarse como está.
Comparadas con las fichas finales las maquetas 1, 3, 4, 5, 6, 7, 10, 13, 14, 16, 17, 18, 20, 21, 22 y 23: filtros y encabezados coinciden. No se revisaron las imágenes de 2, 8, 9, 11, 12, 15 y 19: el editor debe compararlas con la ficha final (en 10, 16 y 19 el filtro Fecha se mantiene).

Diagramas 11 (clases) y 12 (entidad-relación): ya están regenerados, no hay que hacerlos a mano. Archivos: `control/diagramas_borrador/11-diagrama-de-clases (borrador final).png/.svg` y `12-diagrama-entidad-relacion (borrador final).png/.svg` (también en el proyecto, carpeta control/diagramas). Salen del mismo diccionario final (sección 2.2): los 19 elementos, todos sus campos y 22 relaciones, comprobado por script.
Los diagramas actuales del PDF (p. 92-93) NO coinciden con el diccionario: tienen nombres como username, module, note_kind, fee_amount, payment_channel, payee, interest_amount, kind y status en las cargas de servicio, BedCount en Room, y en payment_applications relacionan con la cuenta corriente en lugar del movimiento de caja. Los nuevos corrigen eso y agregan lo de este borrador (voided_at, voided_by, is_income en el grupo, amount en notas, concept_type, service_type). Para aplicarlos: reemplazar las dos imágenes, mantener los títulos "Diagrama 11" y "Diagrama 12" y revisar que la pagina siga cerrando en el índice.
Texto de Diseño que cambia (p. 92, "Criterios de modelado"): "Anular un movimiento no lo borra: is_voided y monto en cero (documento del administrador)" pasa a "Anular un movimiento no lo borra: queda marcado como anulado, con su importe original, la fecha y el usuario que lo anuló (documento del administrador; RNF03)". También la nota "Borrador: atributos propuestos..." del pie de los diagramas desaparece.
También en el texto de Diseño: el ejemplo de la planilla (p. 94) usa Moneda "UYU": cambiarlo por "Pesos".

## 8b. ¿El código SQL de las vistas lo pide la etapa 5?

Sí. El propio documento define para el Diseño una "Proforma de vistas de consulta" (p. 20, Calidad aplicada al Diseño) con el campo "Consulta [SQL de extracción]" y la regla "Sus columnas existen en el diccionario". Además el profesor pidió como entregable de Diseño un "reporte de consulta o vista". Por eso el SQL de las 8 vistas y funciones queda en Diseño; no hay código de aplicación ni de creación de la base (eso es Implementación).

## 9. Pendientes que el documento debe registrar

- Código real de la moneda de Rupi y si se usa más de una: pendiente de confirmar con Rupi (el documento solo habla de "pesos").
- Cantidad de cuentas bancarias: el sistema distingue solo efectivo y banco; si Rupi necesita varias cuentas, queda para una mejora posterior.
- Significado exacto de "es efectivo" de las operaciones en el sistema actual (se usa como valor por defecto del canal): pendiente de confirmar con Rupi.
- Si los socios o las encargadas reciben algún reporte impreso o exportado: no hay evidencia en el PDF (hoy solo usa el sistema el administrador, E2 P21).
- Frecuencia de consulta de cada reporte (columna propuesta de 5.2): validar.
- Carga inicial del historial de asignaciones necesaria para los reportes 11 y 17 (etapa de Implementación).
- Obligatoriedad de document_number, phone y email: depende de la ficha de residentes y empleados.
- Montos de ejemplo de las maquetas: todos son de ejemplo, no son datos de Rupi.

## 10. Verificación cruzada realizada

- Los 19 nombres de tabla del diccionario final coinciden con los de la sección 2.2 y con las tablas de origen de los 23 reportes (6.1 y 6.3).
- Cada `tabla.campo` de 6.3 existe en 2.2; cada vista y función de 7 usa solo campos de 2.2 (comprobado con un script sobre este mismo archivo: 0 campos inexistentes).
- Totales de las maquetas recalculados: reporte 5 (790-640=150; 801-655=146; 816-662=154), reporte 7 (520-410=110; 296-252=44), reporte 10 (36/40=90%; 25/32=78%; 28/28=100%), reporte 18 (380+15+18=413; 355+30+18=403), reporte 21 (9.800+1.150=10.950; 4.200+640=4.840) y reporte 20 (28×300=8.400; 10×310=3.100; total 11.500). Todos cierran.
- Cantidad de reportes: 10 existentes + 13 de valor agregado = 23; las vistas y funciones son 8 como antes.
- Anulados: reporte 6 (importe original y estado), reporte 23 (importe original, quién y cuándo), vistas (excluyen `is_voided`), regla de integridad 4 y ABM de caja: coherentes.
- Monedas: ningún total suma monedas distintas (agrupación por currency_id en vistas y regla general).
- Fecha: los parámetros Fecha de 1, 10, 16 y 19 los usan la regla de cálculo y la vista o función correspondiente.
