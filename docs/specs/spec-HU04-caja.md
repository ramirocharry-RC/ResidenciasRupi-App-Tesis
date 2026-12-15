---
slug: caja-movimientos
title: "HU04 · Caja: registrar, editar, anular e imprimir movimientos"
sources:
  - "CU24, CU25, CU26, CU42 — Proc. 4; documento del administrador (Caja); E2 P1-P3 y P10; E3 P7 (tesis)"
  - "RF11, RNF03 (tesis, Requisitos)"
  - "Diccionario de datos: cash_movements, cash_operations, cash_operation_groups, currencies (tesis)"
companions: ["spec-HU01-acceso.md (permiso Caja ver/modificar)"]
assumptions:
  - "La planilla en papel que anotan las encargadas es el origen del nº de planilla; el administrador carga los movimientos en el sistema."
  - "El catálogo de operaciones, grupos y monedas ya existe (lo gestiona HU17); esta historia solo los usa."
open_questions:
  - "CU24 pide 'concepto' obligatorio, pero cash_movements del diccionario de datos no tiene esa columna: ¿es observations, un campo nuevo o parte de la operación? Hay que resolverlo antes de la migración."
  - "CU25: 'si hace falta se crea un registro adicional' al editar: ¿cuándo hace falta y qué contiene ese registro? No figura."
  - "Formato y contenido del comprobante imprimible (CU42): no figura."
  - "is_income y channel pueden deducirse de la operación (cash_operations.is_cash): decidir si se guardan o se derivan. La revisión de normalización lo marcó como punto a decidir."
  - "¿Cómo se identifica el movimiento anulado en listados y totales (cero pesos con marca is_voided)?"
---

# Why
Hoy las encargadas anotan ingresos y egresos en planillas y el administrador los carga a mano. La caja debe llevarse al día en un solo lugar, con historial confiable: lo registrado no se borra.

# Capabilities
- **CAP-1**: Registrar un ingreso o egreso (CU24).
  - *Intent*: dejar asentado un movimiento de dinero.
  - *Success*: el movimiento queda registrado con operación, grupo, concepto, fecha e importe obligatorios, y opcionalmente "pagar a" y nº de planilla.
- **CAP-2**: Editar un movimiento registrado (CU25).
  - *Intent*: corregir datos cargados mal.
  - *Success*: el movimiento queda corregido.
- **CAP-3**: Anular un movimiento (CU26).
  - *Intent*: revertir un movimiento sin perder rastro.
  - *Success*: queda en cero pesos con el registro de la anulación; no se borra.
- **CAP-4**: Imprimir el comprobante de un movimiento (CU42).
  - *Intent*: tener el comprobante en papel.
  - *Success*: se genera el comprobante.

# Constraints
- Obligatorios: operación, grupo, concepto, fecha e importe. Opcionales: "pagar a" y nº de planilla.
- El nº de planilla es necesario si el pago no fue bancario; no se exige si fue bancario.
- Un movimiento anulado no se borra ni se vuelve a editar.
- El importe en `decimal`; la moneda sale del catálogo de monedas.
- Registrar, editar y anular requieren permiso "modificar" en Caja; imprimir requiere "ver" (CU24–CU26, CU42), validado en el backend.
- Los gastos de mantenimiento se registran como movimientos de caja.
- Toda anulación o edición queda con quién y cuándo (auditoría mínima). *Supuesto: la tesis dice "registro de la anulación"; el detalle queda como pregunta abierta.*

# Non-goals
- Filtros y consulta de movimientos (CU27, HU05).
- Informes que usan caja (HU03).
- Gestión de operaciones, grupos y monedas (HU17).
- Depósito bancario de cheques de terceros y préstamos (fuera del alcance relevado).

# Success signal
Un movimiento anulado deja de sumar en los totales pero sigue visible con su registro, y ningún movimiento puede borrarse.
