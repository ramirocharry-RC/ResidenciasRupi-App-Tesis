# HU04 · Caja: registrar, editar, anular e imprimir movimientos

| Campo | Valor |
|---|---|
| Épica | E5 Caja |
| Casos de uso | CU24, CU25, CU26, CU42 |
| Spec | [spec-HU04-caja.md](../specs/spec-HU04-caja.md) |
| Prioridad / puntos | Must · 8 |
| Depende de | HU01 (permisos), HU17 (operaciones, grupos y monedas) |
| Estado | Piloto SDD: spec y tests definidos, sin código |

## Historia
Como administrador, quiero registrar ingresos y egresos de caja (incluidos gastos de mantenimiento), editarlos, anularlos e imprimir el comprobante, para llevar la caja al día.

## Criterios de aceptación
- **AC1** Dado un usuario con "modificar" en Caja, cuando registra un ingreso o egreso con operación, grupo, concepto, fecha e importe válidos, entonces el movimiento queda registrado.
- **AC2** Dado un movimiento no bancario, cuando se registra sin nº de planilla, entonces se rechaza pidiendo el nº de planilla. *(error)*
- **AC3** Dado un movimiento por pago bancario, cuando se registra sin nº de planilla, entonces se acepta. *(borde)*
- **AC4** Dado un movimiento sin alguno de los campos obligatorios, cuando se guarda, entonces se rechaza señalando el campo. *(error)*
- **AC5** Dado un movimiento registrado, cuando se corrige un dato y se guarda, entonces el movimiento queda corregido.
- **AC6** Dado un movimiento registrado, cuando el usuario lo anula y confirma, entonces queda en cero pesos con el registro de la anulación y no se borra.
- **AC7** Dado un movimiento anulado, cuando se intenta editarlo o anularlo de nuevo, entonces se rechaza. *(error)*
- **AC8** Dado un usuario con solo "ver" en Caja, cuando intenta registrar, editar o anular, entonces el backend lo rechaza. *(error)*
- **AC9** Dado un movimiento registrado, cuando un usuario con "ver" elige imprimir comprobante, entonces se genera el comprobante.
- **AC10** Dado un importe cero o negativo, cuando se registra, entonces se rechaza. *(borde; supuesto a confirmar)*

## Tabla de tests (se escriben primero, deben fallar)
| Criterio | Test | Tipo | Estado |
|---|---|---|---|
| AC1 | `RegistrarMovimiento_DatosValidos_QuedaRegistrado` | Unitario | Rojo (pendiente) |
| AC2 | `RegistrarMovimiento_EfectivoSinPlanilla_SeRechaza` | Unitario | Rojo (pendiente) |
| AC3 | `RegistrarMovimiento_BancarioSinPlanilla_SeAcepta` | Unitario | Rojo (pendiente) |
| AC4 | `RegistrarMovimiento_SinCampoObligatorio_SeRechazaSenalandoCampo` | Unitario | Rojo (pendiente) |
| AC5 | `EditarMovimiento_CorrigeDato_QuedaCorregido` | Unitario | Rojo (pendiente) |
| AC6 | `AnularMovimiento_DejaImporteEnCeroConRegistroYNoBorra` | Integración (BD) | Rojo (pendiente) |
| AC7 | `EditarMovimientoAnulado_SeRechaza` | Unitario | Rojo (pendiente) |
| AC8 | `Caja_Registrar_ConSoloPermisoVer_Devuelve403` | Integración (API) | Rojo (pendiente) |
| AC9 | `ImprimirComprobante_MovimientoRegistrado_GeneraComprobante` | Integración (API) | Rojo (pendiente) |
| AC10 | `RegistrarMovimiento_ImporteCeroONegativo_SeRechaza` | Unitario | Rojo (pendiente) |

## Datos de prueba (inventados)
Operación "Cobro de cuota" (ingreso, efectivo) y "Pago de servicio" (egreso, banco); moneda ARS; importes 1000,00 y 0,00; nº de planilla 1234.

## Tareas
Ver [plan-HU04.md](../plan/plan-HU04.md).

## Notas para el desarrollo
- Tablas: `cash_movements` (id, business_unit_id, cash_operation_id, currency_id, movement_date, is_income, channel, amount, receipt_number, paid_to, is_voided, observations), `cash_operations`, `cash_operation_groups`, `currencies`.
- El dinero siempre en `decimal`.
- Nada se borra: anular es marcar `is_voided` y dejar el importe en cero con registro.
- No incluye: consulta con filtros (HU05), informes (HU03), catálogos (HU17).
- ANTES de la migración hay que resolver la pregunta abierta del campo "concepto".

## Decisiones tomadas al implementar
(vacío: se completa al implementar)

## Trabajo diferido / preguntas abiertas
Las 5 de `open_questions` de la spec; en especial "concepto" y "registro adicional al editar".
