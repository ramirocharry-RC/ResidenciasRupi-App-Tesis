# BORRADOR – Diagrama de clases y entidad-relación
Grupo 23 – Residencias Rupi · 28/10/2026 · NO va al documento oficial hasta que Ramiro lo apruebe.
Diagramas: TESIS\diseño\diagramas\11-diagrama-de-clases y 12-diagrama-entidad-relacion (PNG y SVG). Nomenclatura según el Borrador de desarrollo: entidades en PascalCase singular, tablas en snake_case plural, PK `id`, FK `<entidad>_id`, identificadores en inglés.

## Entidades (18) y su respaldo en el documento
| Entidad / tabla | Para qué (caso de uso) | Respaldo |
|---|---|---|
| User / users; UserModulePermission / user_module_permissions | CU01-CU03: el Administrador (is_admin) crea usuarios y asigna ver/modificar por módulo | Alcance ampliado; E3 P1 |
| BusinessUnit / business_units | Residencia o kiosco (unit_type), con is_active para inactivar sin perder historial: CU04-CU05; unidad de gestión de caja e impuestos | E3 P9, P12; documento del administrador |
| Room / rooms; Bed / beds | CU06-CU07: habitación con tipo, género y cantidad de camas | documento del administrador (Habitaciones); E1 (género y tipo) |
| Resident / residents; ResidentNote / resident_notes | CU11-CU15: ficha con datos personales y valor de cuota; observaciones y detalles con fecha | documento del administrador (Residentes); inventario FIC-01-RE |
| BedAssignment / bed_assignments | Residente en una cama con fecha de inicio y fin: CU11, CU14 y la ocupación histórica (CU10) | Proc. 7; Alcance ampliado (ocupación histórica) |
| BedReservation / bed_reservations | CU08: reserva de cama para el año siguiente | documento del administrador (bandera de reserva) |
| PaymentApplication / payment_applications | CU40: asignación de una cobranza a una o varias cuotas con su importe aplicado | Relevamiento del sistema actual (Entrevista Nº 2) (Aplicar cobranzas) |
| MonthlyFee / monthly_fees | CU16-CU17: cuota por período con concepto, importe y estado (pendiente/pagada) | Proc. 2; documento del administrador |
| ResidentAccountEntry / resident_account_entries | Cuenta corriente: cargos (depósito, inscripción, intereses) y pagos, enlazados a la cuota y al movimiento de caja: CU18-CU20, CU23 | documento del administrador (Residentes) |
| CashMovement / cash_movements | CU24-CU27: ingreso o egreso con operación, moneda, canal (efectivo/banco), nº de planilla, "pagar a" y anulación | documento del administrador (Caja); Alcance ampliado (filtro efectivo/banco) |
| CashOperation / cash_operations; CashOperationGroup / cash_operation_groups; Currency / currencies | CU38-CU39: operaciones, grupos (activo, cabecera, es efectivo) y monedas | E3 P9; documento del administrador (Caja) |
| TaxService / tax_services; TaxServiceCharge / tax_service_charges | CU28-CU32: impuesto o servicio y su carga por período, con importe, pagado e interés | Proc. 5; documento del administrador (Impuestos y servicios) |
| Employee / employees | CU37: ficha de empleados | Alcance ampliado; E3 P9 |

## Criterios de modelado 
1. Residencias y kioscos son una sola entidad (BusinessUnit), porque el documento las trata como "unidades de negocio" y la caja y los servicios se filtran por unidad de gestión.
2. La ocupación histórica se resuelve con BedAssignment (fechas de inicio y fin), no con "fotos" de ocupación (descartadas, E3 P15).
3. Anular un movimiento no lo borra: is_voided y monto en cero (documento del administrador).
4. Descuentos e intereses se cargan a mano como entradas de cuenta corriente (E3 P2).
5. Lo que el Diagnóstico declara fuera (Excel del balance, planillas de Google, módulos contables) no genera entidades.

## Pendiente
- Atributos concretos (tipos, obligatoriedad) y los de la ficha de residentes y empleados: se completan en el diseño detallado; hoy son una propuesta mínima.
- Préstamos (solo se ve el botón en la Relevamiento del sistema actual (Entrevista Nº 2)): sin entidad hasta confirmar. Depósito bancario y servicios vinculados: fuera del modelo (ver casos de uso, sección 5).
