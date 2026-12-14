# HU04 · Caja: registrar, editar, anular e imprimir movimientos

| Campo | Valor |
|---|---|
| Épica | E5 Caja |
| Casos de uso | CU24, CU25, CU26, CU42 |
| Spec | [spec-HU04-caja.md](../specs/spec-HU04-caja.md) |
| Prioridad / puntos | Must · 8 |
| Depende de | HU01 (permisos), HU17 (operaciones, grupos y monedas) |
| Estado | Backend y pantalla hechos con tests (registrar, editar, anular, comprobante A4 y seña) |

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
- Tablas: `cash_movements` (id, business_unit_id, cash_operation_id, currency_id, movement_date, channel, amount, receipt_number, paid_to, is_voided, observations), `cash_operations`, `cash_operation_groups`, `currencies`.
- El dinero siempre en `decimal`.
- Nada se borra: anular es marcar `is_voided` y dejar el importe en cero con registro.
- No incluye: consulta con filtros (HU05), informes (HU03), catálogos (HU17).
- ANTES de la migración hay que resolver la pregunta abierta del campo "concepto".

## Decisiones tomadas al implementar
Decisiones del 13/12, implementadas en el backend (`CajaTests`):
- Editar un movimiento modifica la misma fila y deja registro en audit_log.
- El comprobante es A4 y se imprime desde el navegador.
- Se guarda `channel`; `is_income` se deriva del grupo (revisión del jefe, 13/12).
- Un movimiento anulado conserva su importe, se muestra «Anulado» y suma 0.
- El concepto usa `observations`, obligatorio en la pantalla.
- Seña: es un ingreso de caja con operación «Seña» (catálogo de HU17). Al registrarla, caja pide el residente y, en la misma transacción, escribe en `resident_account_entries` un pago de ese residente con `cash_movement_id`, sin `monthly_fee_id`, concepto «Seña reserva <año>». Se ve con permiso de caja y, en cuenta corriente, con permiso de cuotas; se aplica a mano a la primera cuota con `payment_applications`. Las entregas adelantadas funcionan igual. La devolución queda fuera de alcance. El CA3 de HU06a1 pasa a HU04/HU07c3. Fuente: PDF p. 55, CU08 p. 80/87, CU18 p. 88.

## Trabajo diferido / preguntas abiertas
Las 5 de `open_questions` de la spec; en especial "concepto" y "registro adicional al editar".

## Cómo quedó el backend (13/12)
- Endpoints: `POST /api/cash-movements`, `PUT /api/cash-movements/{id}`, `POST /api/cash-movements/{id}/void` (módulo caja, modificar) y `GET /api/cash-movements/{id}/receipt` (caja, ver). No hay DELETE (405).
- Ingreso o egreso **no se guarda**: se deriva por join del grupo de la operación (`cash_operation_groups.is_income`), para respetar la 3FN del diccionario (la columna `is_income` quedó descartada por revisión del jefe). Para que el histórico no cambie, un grupo con movimientos no puede cambiar su `is_income` y una operación con movimientos no se mueve a un grupo de otro tipo (409 en ambos casos). `channel` figura en el diccionario y se guarda: sale de `cash_operations.is_cash`; efectivo exige nº de planilla; banco exige cuenta bancaria activa y no exige planilla. *Deducido de AC2/AC3.*
- Obligatorios: unidad, operación, moneda, fecha, importe y concepto (`observations`). Importe mayor que cero, hasta 10 enteros y 2 decimales.
- Editar o anular un movimiento anulado: 409. Editar y anular dejan su registro en `audit_log` (acciones `modificar` y `anular`).
- Anulado: conserva el importe, el comprobante muestra `anulado` y `importeQueSuma` en 0.
- Seña (operación llamada «Seña», reconocida por nombre: si se renombra en Configuración, deja de pedir residente; una marca propia sería un cambio de esquema, pendiente de Ramiro; en un grupo de ingresos): pide `residentId` y, en la misma transacción, acredita un pago en `resident_account_entries` (concepto «Seña reserva <año>», sin cuota). Si se edita, el asiento sigue al movimiento; si se anula, se asienta un cargo igual («Anulación seña reserva <año>») y no se borra nada. *Estimado: la tesis no define la anulación de una seña.*
- El comprobante es un JSON con todos los datos; el A4 se imprime desde el navegador (pantalla, PR aparte).
- Sigue fuera: consulta con filtros (HU05) y listado de movimientos.

## Pantalla de Caja (13/12)
- `app-caja` (módulo `CajaModule`): se muestra con "ver" en caja o Administrador; registrar, corregir y anular piden "modificar". El formulario cambia según la operación: efectivo pide nº de planilla; banco pide cuenta bancaria y deja la planilla opcional; «Seña» pide el número del residente.
- Importe: acepta `1.000,50` o `1000.5`; rechaza cero, negativo o más de 2 decimales (AC10). El backend vuelve a validar y sus errores quedan junto al campo.
- No hay listado de movimientos viejos (es la consulta con filtros, HU05): la pantalla muestra los movimientos de la sesión, con Comprobante, Editar y Anular (con confirmación). Anulado se ve tachado y sin Editar.
- Comprobante: panel con los datos y botón Imprimir (`window.print()`); el estilo de impresión (A4) deja solo el comprobante.
- Para elegir la unidad de gestión, `GET /api/business-units` ahora también admite "ver" en caja (solo lectura; crear e inactivar siguen pidiendo residencias).
- Pendiente: elegir el residente de la seña por nombre en vez de por número (no hay listado de residentes para caja todavía), y E2E del flujo en el navegador.
