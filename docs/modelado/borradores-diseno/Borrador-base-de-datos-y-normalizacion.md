# BORRADOR - Base de datos definida y normalización (Etapa 5: Diseño)

Estado: borrador, no está en el documento oficial. Es un diseño lógico (tablas, columnas, claves y relaciones), todavía no hay base de datos creada: se crea en la etapa de desarrollo. Completa el diagrama entidad-relación (18 entidades) con las columnas de cada tabla y justifica la normalización. Nomenclatura: tablas en snake_case plural, clave primaria `id`, clave foránea `<entidad>_id`. Los tipos son los de PostgreSQL; las columnas de la ficha de residentes y de empleados siguen los datos personales de la ficha actual (documento del administrador, Residentes) y se pueden ampliar.

## 1. Diccionario de datos
| Tabla | Columnas (PK, FK y datos) | Respaldo |
|---|---|---|
| users | id, user_name (único), password_hash, is_admin, is_active | CU01-CU03 |
| user_module_permissions | id, user_id (FK), module_code, can_view, can_modify (único user_id + module_code) | CU03 |
| business_units | id, name, unit_type (residencia / kiosco), is_active | CU04-CU05 |
| rooms | id, business_unit_id (FK), number, room_type, gender | CU06 |
| beds | id, room_id (FK), number, is_active | CU06-CU07 |
| residents | id, first_name, last_name, document_number, phone, email, monthly_fee_amount, is_active | CU11-CU15 |
| resident_notes | id, resident_id (FK), note_date, text, is_debt_detail | CU13 |
| bed_assignments | id, resident_id (FK), bed_id (FK), start_date, end_date (nulo = vigente) | CU11, CU14, CU10 |
| bed_reservations | id, resident_id (FK), bed_id (FK), reservation_year, reservation_date | CU08-CU09 |
| monthly_fees | id, resident_id (FK), period, due_date, concept, amount, status (pendiente / pagada) | CU16-CU17 |
| resident_account_entries | id, resident_id (FK), monthly_fee_id (FK, nulo), cash_movement_id (FK, nulo), entry_date, concept, entry_type (cargo / pago), amount | CU18-CU20, CU23, CU41 |
| payment_applications | id, cash_movement_id (FK), monthly_fee_id (FK), applied_amount | CU40 |
| cash_movements | id, business_unit_id (FK), cash_operation_id (FK), currency_id (FK), movement_date, is_income, channel (efectivo / banco), amount, receipt_number, paid_to, is_voided, observations | CU24-CU27, CU42 |
| cash_operations | id, cash_operation_group_id (FK), name, is_active, is_cash | CU38 |
| cash_operation_groups | id, name, is_header, is_active | CU38 |
| currencies | id, code, name | CU39 |
| tax_services | id, business_unit_id (FK), name, entity_name, tax_name, is_active | CU28 |
| tax_service_charges | id, tax_service_id (FK), cash_movement_id (FK, nulo), period, due_date, amount, paid_amount, paid_date | CU29-CU32 |
| employees | id, first_name, last_name, document_number, phone, position, is_active | CU37 |

## 2. Relaciones y cardinalidad
- business_units 1 - N rooms 1 - N beds; residents N - N beds a través de bed_assignments (con fechas).
- residents 1 - N monthly_fees y 1 - N resident_account_entries.
- cash_movements N - N monthly_fees a través de payment_applications.
- cash_operation_groups 1 - N cash_operations 1 - N cash_movements; currencies 1 - N cash_movements.
- tax_services 1 - N tax_service_charges; cada pago de un cargo es un cash_movement.
- users 1 - N user_module_permissions.

## 3. Normalización
Se normaliza hasta la tercera forma normal (3FN), que es el nivel habitual para una base de datos de gestión: evita datos repetidos y anomalías de alta, baja y modificación sin complicar las consultas. Las formas superiores no aportan en este modelo porque no hay dependencias multivaluadas.

### Ejemplo: de la planilla de cobranzas a tablas
Datos tal como se cargan hoy en una planilla (sin normalizar), una fila por cobro:

| Residente | Residencia | Cama | Cuota | Período | Importe cobrado | Operación | Moneda |
|---|---|---|---|---|---|---|---|
| Residente A | Residencia 1 | H2-C1 | 300 | 10/2026 | 300 | Cobranza cuota | Pesos |

- 1FN: cada celda tiene un solo valor y no hay grupos repetidos; los conceptos y observaciones de un residente pasan a filas propias (monthly_fees, resident_notes). Cada fila tiene clave `id`.
- 2FN: el nombre del residente, su cuota y su cama dependen del residente y no del cobro, así que pasan a residents y bed_assignments; el cobro queda en cash_movements y resident_account_entries enlazado por resident_id.
- 3FN: la residencia depende de la habitación y no del residente (business_units - rooms - beds); la moneda y la operación dependen de sus propios catálogos (currencies, cash_operations) y no del movimiento, y la operación depende de su grupo (cash_operation_groups).

### Resumen por forma normal
- Primera forma normal: todos los atributos son atómicos y no hay grupos repetidos. Los conceptos de una cuota y las observaciones de un residente van en filas propias (monthly_fees, resident_notes), no en columnas repetidas.
- Segunda forma normal: las tablas se identifican con clave simple `id` y todo atributo depende de la clave completa. Las relaciones N-N están en tablas intermedias (bed_assignments, payment_applications, user_module_permissions).
- Tercera forma normal: no hay atributos que dependan de otros no clave. El grupo de una operación vive en cash_operation_groups y no se repite en cada movimiento; la moneda en currencies; el tipo y género de habitación en rooms, no en cada cama; el nombre de la residencia en business_units.
- Datos derivados que no se almacenan: saldo de la cuenta corriente, deuda, % de ocupación, interés de un servicio (pagado menos importe) y resultado mensual; se obtienen en los reportes (Borrador-reporteria.md).
- Desnormalización aceptada: ninguna.
