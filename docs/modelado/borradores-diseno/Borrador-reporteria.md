# BORRADOR - Reportería, vistas y ABM (Etapa 5: Diseño)

Estado: borrador, no está en el documento oficial. 23 reportes maquetados; **13 son de valor agregado** (marcados Nuevo): calculan, cruzan o comparan datos que hoy hay que armar a mano o no se obtienen del sistema actual. Los otros 10 reproducen informes que el sistema actual ya tiene, con sus filtros. Cada reporte remite a un caso de uso y a una fuente del documento. Maquetas en reportes\ (datos de ejemplo, solo para maquetar).

## 1. Catálogo de reportes

| Nº | Reporte | Módulo | CU | Tipo | Fuente |
|---|---|---|---|---|---|
| 1 | Cuadro de deuda | Informes | CU33 | Existente | documento del administrador (Cuadro de deuda); Proc. 6 |
| 2 | Cumplimiento de mensualidades | Informes | CU33 | Existente | documento del administrador (Cuadro de deuda) |
| 3 | Cuadro mensual | Informes | CU34 | Existente | documento del administrador (Cuadro mensual); E3 P4 |
| 4 | Listado de ingresos y egresos | Informes | CU35 | Existente | documento del administrador; E3 P4; Pr. 5 |
| 5 | Resumen de ingresos y egresos | Informes | CU36 | Existente | Relevamiento del sistema actual; E3 P9 |
| 6 | Listado de movimientos | Informes | CU36 | Existente | Relevamiento del sistema actual; E3 P9 |
| 7 | Flujo de dinero por cuenta bancaria y efectivo | Caja | CU27 | Valor agregado | Alcance ampliado; E3 P6 y P9; Pr. 5 |
| 8 | Intereses pagados por servicio | Impuestos y servicios | CU32 | Valor agregado | Alcance ampliado; E3 P11; Pr. 3 |
| 9 | Impuestos y servicios para pagar | Impuestos y servicios | CU31 | Existente | E3 P5; Proc. 5 |
| 10 | Ocupación de camas por residencia | Habitaciones y camas | CU07 | Existente | documento del administrador (Camas); E2 P7 |
| 11 | Ocupación histórica comparativa | Reservas y ocupación | CU10 | Valor agregado | Alcance ampliado; E3 P20; Pr. 8 |
| 12 | Reservas de camas | Reservas y ocupación | CU09 | Existente | documento del administrador (Reserva de camas); Proc. 1 |
| 13 | Residentes activos con cuota | Cuentas corrientes y cuotas | CU22 | Valor agregado | Alcance ampliado; E3 P3; Pr. 6 |
| 14 | Cuenta corriente del residente | Cuentas corrientes y cuotas | CU23 | Existente | documento del administrador (Residentes); Límite 2 |
| 15 | Gastos de mantenimiento | Caja | CU24, CU27 | Valor agregado | Alcance ampliado; E3 P7 |
| 16 | Antigüedad de la deuda por residente | Informes | CU33 | Valor agregado | Mandato ampliado (informes confiables); documento del administrador (Cuadro de deuda) |
| 17 | Ingresos y egresos contra el mismo mes del año anterior | Informes | CU34 | Valor agregado | Mandato ampliado (informes confiables); E3 P20 (comparación interanual) |
| 18 | Ingresos por concepto y unidad de gestión | Informes | CU34 | Valor agregado | documento del administrador (Cuadro mensual); Proc. 6 |
| 19 | Ocupación por tipo de habitación y género | Habitaciones y camas | CU07 | Valor agregado | Entrevista Nº 2 P7 (ubicación según disponibilidad, género y tipo); Entrevista Nº 1 |
| 20 | Distribución de residentes por valor de cuota | Cuentas corrientes y cuotas | CU22 | Valor agregado | Alcance ampliado; E3 P3 |
| 21 | Gasto por impuesto y servicio | Impuestos y servicios | CU29-CU32 | Valor agregado | Proc. 5; Alcance ampliado; E3 P11 |
| 22 | Camas disponibles para asignar | Habitaciones y camas | CU07, CU08 | Valor agregado | Entrevista Nº 2 P4 y P7; Proc. 1 |
| 23 | Movimientos anulados | Caja | CU26 | Valor agregado | documento del administrador (Caja, anulación) |

## 2. Metadata y extracción por reporte

Permiso necesario: ver el módulo indicado. Se excluyen registros anulados salvo que el filtro lo pida. Exportación a Excel en los listados.

### Reporte 1: Cuadro de deuda

- Objetivo: Mostrar la deuda a la fecha elegida y quiénes deben cuánto, incluida la deuda sin residencia.
- Módulo / permiso: Informes (ver) · Caso de uso: CU33
- Parámetros: Fecha, Residencia (o todas)
- Columnas: Residencia, Residente, Cuotas adeudadas, Otros conceptos, Saldo
- Tablas de origen: resident_account_entries, monthly_fees, residents, business_units
- Regla de cálculo: Saldo = cargos - pagos a la fecha; la deuda sin residencia toma los detalles cargados en la ficha (resident_notes).
- Fuente: documento del administrador (Cuadro de deuda); Proc. 6
- Maqueta: reportes\reporte-01-*.png

### Reporte 2: Cumplimiento de mensualidades

- Objetivo: Ver por residente qué meses pagó y cuáles debe, incluyendo residentes con saldo 0.
- Módulo / permiso: Informes (ver) · Caso de uso: CU33
- Parámetros: Período desde / hasta, Residencia
- Columnas: Residente, Cama, Meses pagos, Meses adeudados, Saldo
- Tablas de origen: monthly_fees, resident_account_entries, residents, bed_assignments
- Regla de cálculo: Mes pago = cuota con estado pagada; adeudado = pendiente a la fecha.
- Fuente: documento del administrador (Cuadro de deuda)
- Maqueta: reportes\reporte-02-*.png

### Reporte 3: Cuadro mensual

- Objetivo: Resumir ingresos y egresos por unidad de gestión y período, con el detalle de cada concepto.
- Módulo / permiso: Informes (ver) · Caso de uso: CU34
- Parámetros: Unidad de gestión, Ingresos / Egresos, Período
- Columnas: Concepto, Cantidad, Importe
- Tablas de origen: cash_movements, cash_operations, cash_operation_groups, business_units
- Regla de cálculo: Suma de importes no anulados por concepto (grupo de operación) en el período.
- Fuente: documento del administrador (Cuadro mensual); E3 P4
- Maqueta: reportes\reporte-03-*.png

### Reporte 4: Listado de ingresos y egresos

- Objetivo: Búsqueda detallada de movimientos por operación y período, exportable a Excel.
- Módulo / permiso: Informes (ver) · Caso de uso: CU35
- Parámetros: Operación, Período, Unidad de gestión
- Columnas: Fecha, Operación, Detalle, Moneda, Importe, Nº planilla
- Tablas de origen: cash_movements, cash_operations, currencies
- Regla de cálculo: Excluye movimientos anulados salvo que se pida verlos.
- Fuente: documento del administrador; E3 P4; Pr. 5
- Maqueta: reportes\reporte-04-*.png

### Reporte 5: Resumen de ingresos y egresos

- Objetivo: Totales de ingresos y egresos por período y resultado neto.
- Módulo / permiso: Informes (ver) · Caso de uso: CU36
- Parámetros: Período, Unidad de gestión
- Columnas: Período, Ingresos, Egresos, Resultado
- Tablas de origen: cash_movements, business_units
- Regla de cálculo: Resultado = ingresos - egresos del período, sin anulados.
- Fuente: Relevamiento del sistema actual; E3 P9
- Maqueta: reportes\reporte-05-*.png

### Reporte 6: Listado de movimientos

- Objetivo: Consultar todos los movimientos de caja con filtros combinables.
- Módulo / permiso: Informes (ver) · Caso de uso: CU36
- Parámetros: Fecha desde / hasta, Operación, Canal, Importe mínimo
- Columnas: Fecha, Operación, Canal, Importe, Estado
- Tablas de origen: cash_movements, cash_operations
- Regla de cálculo: Estado: vigente o anulado (anulado muestra importe 0 y su registro).
- Fuente: Relevamiento del sistema actual; E3 P9
- Maqueta: reportes\reporte-06-*.png

### Reporte 7: Flujo de dinero por cuenta bancaria y efectivo

- Objetivo: Ver el flujo de dinero por cuenta bancaria o efectivo, combinable con otros filtros.
- Módulo / permiso: Caja (ver) · Caso de uso: CU27
- Parámetros: Canal (efectivo / cuenta), Período, Operación
- Columnas: Canal, Ingresos, Egresos, Saldo del período
- Tablas de origen: cash_movements (channel), cash_operations
- Regla de cálculo: Agrupa por canal; saldo = ingresos - egresos.
- Fuente: Alcance ampliado; E3 P6 y P9; Pr. 5
- Maqueta: reportes\reporte-07-*.png

### Reporte 8: Intereses pagados por servicio

- Objetivo: Mostrar cuánto interés se pagó por cada servicio en un período.
- Módulo / permiso: Impuestos y servicios (ver) · Caso de uso: CU32
- Parámetros: Período, Servicio
- Columnas: Servicio, Pagos con interés, Interés total
- Tablas de origen: tax_service_charges, tax_services
- Regla de cálculo: Interés = importe pagado - importe del período, cuando es mayor.
- Fuente: Alcance ampliado; E3 P11; Pr. 3
- Maqueta: reportes\reporte-08-*.png

### Reporte 9: Impuestos y servicios para pagar

- Objetivo: Listar lo que está pendiente de pago, con su vencimiento.
- Módulo / permiso: Impuestos y servicios (ver) · Caso de uso: CU31
- Parámetros: Unidad de gestión, Estado
- Columnas: Servicio, Período, Importe, Vencimiento
- Tablas de origen: tax_service_charges, tax_services, business_units
- Regla de cálculo: Pendiente = carga sin pago registrado.
- Fuente: E3 P5; Proc. 5
- Maqueta: reportes\reporte-09-*.png

### Reporte 10: Ocupación de camas por residencia

- Objetivo: Mostrar camas ocupadas, libres y porcentaje de ocupación, por residencia o todas juntas.
- Módulo / permiso: Habitaciones y camas (ver) · Caso de uso: CU07
- Parámetros: Residencia (o todas), Fecha
- Columnas: Residencia, Camas, Ocupadas, Libres, % ocupación
- Tablas de origen: beds, rooms, bed_assignments, business_units
- Regla de cálculo: % = ocupadas / camas totales de la residencia.
- Fuente: documento del administrador (Camas); E2 P7
- Maqueta: reportes\reporte-10-*.png

### Reporte 11: Ocupación histórica comparativa

- Objetivo: Comparar la cantidad de residentes de un mes con el mismo mes del año anterior.
- Módulo / permiso: Reservas y ocupación (ver) · Caso de uso: CU10
- Parámetros: Mes, Residencia
- Columnas: Residencia, Mes actual, Mismo mes año anterior, Diferencia
- Tablas de origen: bed_assignments, business_units
- Regla de cálculo: Cuenta residentes con asignación vigente en el mes (fecha inicio <= fin de mes y fecha fin vacía o >= inicio de mes).
- Fuente: Alcance ampliado; E3 P20; Pr. 8
- Maqueta: reportes\reporte-11-*.png

### Reporte 12: Reservas de camas

- Objetivo: Mostrar quiénes tienen cama reservada para el año siguiente.
- Módulo / permiso: Reservas y ocupación (ver) · Caso de uso: CU09
- Parámetros: Año, Residencia
- Columnas: Residente, Residencia, Habitación / cama, Fecha de reserva
- Tablas de origen: bed_reservations, residents, beds
- Regla de cálculo: Reserva vigente para el año consultado.
- Fuente: documento del administrador (Reserva de camas); Proc. 1
- Maqueta: reportes\reporte-12-*.png

### Reporte 13: Residentes activos con cuota

- Objetivo: Listar residentes activos con su cuota para actualizarlas en bloque por valor.
- Módulo / permiso: Cuentas corrientes y cuotas (ver) · Caso de uso: CU22
- Parámetros: Precio de cuota, Residencia
- Columnas: Residente, Residencia, Cuota actual, Cuota nueva
- Tablas de origen: residents, bed_assignments
- Regla de cálculo: Solo residentes activos; el botón actualiza todas las cuotas del valor filtrado (ej. 300 a 310).
- Fuente: Alcance ampliado; E3 P3; Pr. 6
- Maqueta: reportes\reporte-13-*.png

### Reporte 14: Cuenta corriente del residente

- Objetivo: Mostrar cargos, pagos y saldo de un residente.
- Módulo / permiso: Cuentas corrientes y cuotas (ver) · Caso de uso: CU23
- Parámetros: Residente, Período
- Columnas: Fecha, Concepto, Cargo, Pago, Saldo
- Tablas de origen: resident_account_entries, monthly_fees, payment_applications
- Regla de cálculo: Saldo acumulado = suma de cargos - suma de pagos.
- Fuente: documento del administrador (Residentes); Límite 2
- Maqueta: reportes\reporte-14-*.png

### Reporte 15: Gastos de mantenimiento

- Objetivo: Mostrar los gastos de mantenimiento como movimientos de caja por período y residencia.
- Módulo / permiso: Caja (ver) · Caso de uso: CU24, CU27
- Parámetros: Período, Residencia
- Columnas: Fecha, Residencia, Detalle, Importe
- Tablas de origen: cash_movements, cash_operation_groups, business_units
- Regla de cálculo: Movimientos del grupo de operaciones de mantenimiento; reclamos y solicitudes quedan fuera.
- Fuente: Alcance ampliado; E3 P7
- Maqueta: reportes\reporte-15-*.png

### Reporte 16: Antigüedad de la deuda por residente

- Objetivo: Clasificar la deuda de cada residente según los meses que lleva impaga, para priorizar la cobranza.
- Módulo / permiso: Informes (ver) · Caso de uso: CU33
- Parámetros: Fecha, Residencia
- Columnas: Residente, 0-30 días, 31-60 días, Más de 60 días, Total
- Tablas de origen: monthly_fees, resident_account_entries, residents
- Regla de cálculo: Cada cuota pendiente se ubica en el tramo según la fecha de vencimiento contra la fecha elegida.
- Fuente: Mandato ampliado (informes confiables); documento del administrador (Cuadro de deuda)
- Maqueta: reportes\reporte-16-*.png

### Reporte 17: Ingresos y egresos contra el mismo mes del año anterior

- Objetivo: Comparar el resultado de un mes con el del mismo mes del año anterior.
- Módulo / permiso: Informes (ver) · Caso de uso: CU34
- Parámetros: Mes, Unidad de gestión
- Columnas: Concepto, Mes actual, Año anterior, Diferencia, Variación %
- Tablas de origen: cash_movements, cash_operation_groups, business_units
- Regla de cálculo: Diferencia = actual - año anterior; variación = diferencia / año anterior.
- Fuente: Mandato ampliado (informes confiables); E3 P20 (comparación interanual)
- Maqueta: reportes\reporte-17-*.png

### Reporte 18: Ingresos por concepto y unidad de gestión

- Objetivo: Ver cuánto aporta cada concepto (cuotas, inscripciones, depósitos) a cada unidad de gestión.
- Módulo / permiso: Informes (ver) · Caso de uso: CU34
- Parámetros: Período, Unidad de gestión
- Columnas: Unidad de gestión, Cuotas, Inscripciones, Depósitos, Total
- Tablas de origen: cash_movements, cash_operations, cash_operation_groups, business_units
- Regla de cálculo: Suma de ingresos vigentes agrupados por grupo de operación.
- Fuente: documento del administrador (Cuadro mensual); Proc. 6
- Maqueta: reportes\reporte-18-*.png

### Reporte 19: Ocupación por tipo de habitación y género

- Objetivo: Mostrar la ocupación según tipo de habitación y género, para ubicar mejor a los residentes.
- Módulo / permiso: Habitaciones y camas (ver) · Caso de uso: CU07
- Parámetros: Residencia, Fecha
- Columnas: Tipo de habitación, Género, Camas, Ocupadas, Libres
- Tablas de origen: rooms, beds, bed_assignments, residents
- Regla de cálculo: Camas libres = camas activas sin asignación vigente, agrupadas por tipo y género de la habitación.
- Fuente: Entrevista Nº 2 P7 (ubicación según disponibilidad, género y tipo); Entrevista Nº 1
- Maqueta: reportes\reporte-19-*.png

### Reporte 20: Distribución de residentes por valor de cuota

- Objetivo: Ver cuántos residentes pagan cada valor de cuota, antes de actualizar en bloque.
- Módulo / permiso: Cuentas corrientes y cuotas (ver) · Caso de uso: CU22
- Parámetros: Residencia
- Columnas: Valor de cuota, Residentes, Total mensual
- Tablas de origen: residents
- Regla de cálculo: Agrupa residentes activos por monto de cuota.
- Fuente: Alcance ampliado; E3 P3
- Maqueta: reportes\reporte-20-*.png

### Reporte 21: Gasto por impuesto y servicio

- Objetivo: Mostrar cuánto se gasta en cada servicio por período, con su interés.
- Módulo / permiso: Impuestos y servicios (ver) · Caso de uso: CU29-CU32
- Parámetros: Período, Unidad de gestión
- Columnas: Servicio, Importe, Interés, Total pagado
- Tablas de origen: tax_service_charges, tax_services
- Regla de cálculo: Total pagado = importe + interés.
- Fuente: Proc. 5; Alcance ampliado; E3 P11
- Maqueta: reportes\reporte-21-*.png

### Reporte 22: Camas disponibles para asignar

- Objetivo: Listar las camas libres y no reservadas, con su tipo y género, para asignar a un nuevo residente.
- Módulo / permiso: Habitaciones y camas (ver) · Caso de uso: CU07, CU08
- Parámetros: Residencia, Tipo, Género
- Columnas: Residencia, Habitación, Cama, Tipo, Género
- Tablas de origen: beds, rooms, bed_assignments, bed_reservations
- Regla de cálculo: Cama libre = sin asignación vigente y sin reserva para el año.
- Fuente: Entrevista Nº 2 P4 y P7; Proc. 1
- Maqueta: reportes\reporte-22-*.png

### Reporte 23: Movimientos anulados

- Objetivo: Controlar los movimientos anulados con su registro, para auditoría.
- Módulo / permiso: Caja (ver) · Caso de uso: CU26
- Parámetros: Período, Operación
- Columnas: Fecha, Operación, Importe original, Observación
- Tablas de origen: cash_movements
- Regla de cálculo: Movimientos con is_voided verdadero; el importe original se conserva en el registro.
- Fuente: documento del administrador (Caja, anulación)
- Maqueta: reportes\reporte-23-*.png

## 3. Vistas de consulta (PostgreSQL)

Las vistas encapsulan la extracción de los reportes de valor agregado; la aplicación solo agrega filtros por parámetro.

```sql
-- Reporte 10 y 19: ocupación de camas
CREATE VIEW vw_bed_occupancy AS
SELECT bu.id AS business_unit_id, bu.name AS residence, r.room_type, r.gender,
       COUNT(b.id) AS beds,
       COUNT(ba.id) AS occupied,
       COUNT(b.id) - COUNT(ba.id) AS free
FROM business_units bu
JOIN rooms r ON r.business_unit_id = bu.id
JOIN beds b ON b.room_id = r.id AND b.is_active
LEFT JOIN bed_assignments ba ON ba.bed_id = b.id AND ba.end_date IS NULL
GROUP BY bu.id, bu.name, r.room_type, r.gender;

-- Reporte 22: camas disponibles para asignar
CREATE VIEW vw_available_beds AS
SELECT bu.name AS residence, r.number AS room, b.number AS bed, r.room_type, r.gender
FROM beds b JOIN rooms r ON r.id = b.room_id JOIN business_units bu ON bu.id = r.business_unit_id
WHERE b.is_active
  AND NOT EXISTS (SELECT 1 FROM bed_assignments ba WHERE ba.bed_id = b.id AND ba.end_date IS NULL)
  AND NOT EXISTS (SELECT 1 FROM bed_reservations br WHERE br.bed_id = b.id
                  AND br.reservation_year = EXTRACT(YEAR FROM CURRENT_DATE) + 1);

-- Reporte 7: flujo por canal
CREATE VIEW vw_cash_flow_by_channel AS
SELECT business_unit_id, channel, date_trunc('month', movement_date) AS month,
       SUM(amount) FILTER (WHERE is_income) AS income,
       SUM(amount) FILTER (WHERE NOT is_income) AS expense
FROM cash_movements WHERE NOT is_voided
GROUP BY business_unit_id, channel, date_trunc('month', movement_date);

-- Reporte 17: comparación con el mismo mes del año anterior
CREATE VIEW vw_monthly_year_over_year AS
SELECT cur.business_unit_id, cur.month, cur.income, prev.income AS income_prev_year,
       cur.expense, prev.expense AS expense_prev_year
FROM vw_cash_flow_by_month cur
LEFT JOIN vw_cash_flow_by_month prev
  ON prev.business_unit_id = cur.business_unit_id AND prev.month = cur.month - INTERVAL '1 year';
-- vw_cash_flow_by_month: igual que vw_cash_flow_by_channel sin agrupar por canal.

-- Reporte 8 y 21: gasto e interés por servicio
CREATE VIEW vw_service_interest AS
SELECT ts.id AS tax_service_id, ts.name, c.period, c.amount,
       GREATEST(c.paid_amount - c.amount, 0) AS interest, c.paid_amount
FROM tax_service_charges c JOIN tax_services ts ON ts.id = c.tax_service_id
WHERE c.paid_amount IS NOT NULL;

-- Reporte 16: antigüedad de la deuda
CREATE VIEW vw_debt_aging AS
SELECT f.resident_id,
       SUM(f.amount) FILTER (WHERE CURRENT_DATE - f.due_date <= 30) AS days_0_30,
       SUM(f.amount) FILTER (WHERE CURRENT_DATE - f.due_date BETWEEN 31 AND 60) AS days_31_60,
       SUM(f.amount) FILTER (WHERE CURRENT_DATE - f.due_date > 60) AS over_60
FROM monthly_fees f WHERE f.status = 'pendiente' GROUP BY f.resident_id;
-- Requiere la columna due_date en monthly_fees (se suma al diccionario de datos).

-- Reporte 11: ocupación histórica
CREATE VIEW vw_monthly_occupancy AS
SELECT bu.id AS business_unit_id, m.month, COUNT(DISTINCT ba.resident_id) AS residents
FROM business_units bu
CROSS JOIN LATERAL generate_series(date_trunc('month', CURRENT_DATE - INTERVAL '5 years'), date_trunc('month', CURRENT_DATE), INTERVAL '1 month') AS m(month)
JOIN rooms r ON r.business_unit_id = bu.id JOIN beds b ON b.room_id = r.id
JOIN bed_assignments ba ON ba.bed_id = b.id
 AND ba.start_date < m.month + INTERVAL '1 month' AND (ba.end_date IS NULL OR ba.end_date >= m.month)
GROUP BY bu.id, m.month;
```

## 4. ABM de procesos

El ABM (alta, baja y modificación) se maqueta para seis procesos, los que tienen altas, cambios y bajas en los casos de uso. La baja no borra: pasa a inactivo o anulado y conserva el historial (RNF03). Datos de ejemplo.

| Proceso | CU | Maqueta |
|---|---|---|
| Residentes (alta, modificación, baja que libera la cama) | CU11-CU15 | reportes\abm-residentes.png |
| Usuarios y permisos por módulo | CU01-CU03 | reportes\abm-usuarios.png |
| Caja: movimientos (alta, edición, anulación, comprobante) | CU24-CU27, CU42 | reportes\abm-caja.png |
| Empleados | CU37 | reportes\abm-empleados.png |
| Residencias y unidades de negocio | CU04-CU05 | reportes\abm-unidades-de-negocio.png |
| Habitaciones y camas | CU06 | reportes\abm-habitaciones.png |

Quedan sin maqueta propia, por ser de configuración o estar cubiertos por los anteriores: reservas (CU08, se registran desde la ficha del residente), impuestos y servicios (CU28-CU30), operaciones, grupos y monedas (CU38-CU39). Fuente: Proc. 1, 4 y 7; Entrevista Nº 2 P5; Entrevista Nº 3 P1, P9 y P12; documento del administrador.

Reglas: solo se asigna una cama libre; el valor de la cuota se usa al generar la cuota mensual (CU16); el número de planilla no se exige si el pago fue bancario.
