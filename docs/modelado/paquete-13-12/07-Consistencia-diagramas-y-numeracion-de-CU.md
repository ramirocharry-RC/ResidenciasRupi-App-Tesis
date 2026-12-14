# BORRADOR – Consistencia de diagramas 11 y 12 con el diccionario y numeración de casos de uso
Grupo 23 · Residencias Rupi · 12/12/2026 · Hallazgos y propuesta. NO se modifica el PDF; el hilo editor decide.

## 1. Hallazgo de consistencia (comprobado)
Fuente de verdad: diccionario de datos del PDF vigente oficial-h13.pdf (p. 95-96), 20 tablas con bank_accounts. Se comparó con diseno/diagramas/11-diagrama-de-clases.svg y 12-diagrama-entidad-relacion.svg (texto extraído de los SVG).

| # | Diferencia | Diagramas 11/12 (en diseno/) | Diccionario (PDF) |
|---|---|---|---|
| 1 | Cantidad de entidades | 19, sin BankAccount | 20, con bank_accounts |
| 2 | users | username | user_name |
| 3 | user_module_permissions | module, can_edit | module_code, can_modify |
| 4 | residents | fee_amount; sin phone ni email | monthly_fee_amount; phone, email |
| 5 | resident_notes | note_kind; sin is_debt_detail ni amount | is_debt_detail, amount |
| 6 | monthly_fees | sin due_date ni concept_type | due_date, concept_type |
| 7 | cash_movements | payment_channel, payee; sin bank_account_id, voided_at, voided_by, observations | channel, paid_to; con esas columnas |
| 8 | payment_applications | resident_account_entry_id | cash_movement_id |
| 9 | cash_operation_groups | sin is_income | is_income |
| 10 | tax_services | kind; sin business_unit_id ni is_active | service_type, business_unit_id, is_active |
| 11 | tax_service_charges | business_unit_id, status, interest_amount | due_date, paid_date, sin interés almacenado (derivado) |
| 12 | rooms | clase con BedCount | sin cantidad de camas (se cuenta en beds) |
| 13 | bed_reservations | sin reservation_date | reservation_date |

**Conclusión:** los diagramas guardados en diseno/diagramas están desactualizados respecto del diccionario vigente. No pude verificar las imágenes que están dentro del PDF (son imágenes; no se puede extraer texto): pedir al verificador que compare las p. 92-95 del PDF con la tabla de arriba. Si el PDF ya tiene los diagramas actualizados, el problema son solo las copias de diseno/.

**Corrección entregada (borrador):** diagramas regenerados DESDE el diccionario por script, con 21 entidades (20 del diccionario + audit_log propuesta), tipos y cardinalidad por clave foránea: diagramas/er-12-diagrama-entidad-relacion.png y diagramas/clases-11-diagrama-de-clases.png (versión 2). También el DDL borrador `ddl-borrador.sql` (20 tablas, claves foráneas, restricciones CHECK, índices únicos parciales) generado de la misma fuente, para que ER, clases, diccionario y base nunca difieran.

## 2. Numeración de casos de uso
Hallazgo: CU40, CU41 y CU42 se agregaron después y quedaron fuera de orden (CU40 aparece entre CU22 y CU23; CU41 después de CU40; CU42 entre CU26 y CU27 en el listado). Los números ya están citados en el PDF, el backlog (PR 2) y los tests propuestos, por eso **no se renumera**: se propone solo ordenar el listado visualmente por módulo y mantener los números como identificadores estables.

| Módulo | CU en orden de lectura |
|---|---|
| Acceso y usuarios | CU01, CU02, CU03 |
| Residencias y camas | CU04, CU05, CU06, CU07 |
| Reservas y ocupación | CU08, CU09, CU10 |
| Residentes | CU11, CU12, CU13, CU14, CU15 |
| Cuentas corrientes y cuotas | CU16, CU17, CU18, CU19, CU40, CU20, CU41, CU21, CU22, CU23 |
| Caja | CU24, CU25, CU26, CU42, CU27 |
| Impuestos y servicios | CU28, CU29, CU30, CU31, CU32 |
| Informes | CU33, CU34, CU35, CU36 |
| Empleados y configuración | CU37, CU38, CU39 |

Total 42 casos de uso, sin huecos ni duplicados (comprobado contra Borrador-descripciones-de-casos-de-uso.md).

> 13/12: el diagrama ER y de clases v2 y el DDL incluyen audit_log (21 tablas). Para comparar con el PDF, ignorar esa tabla: es propuesta aprobada por Ramiro y todavía no está en el documento.
