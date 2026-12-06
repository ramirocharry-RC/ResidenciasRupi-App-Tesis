# Plan de implementación – HU04 Caja
Estado: propuesto, sin aprobar. Bloqueado en parte por las preguntas abiertas de la spec.

## Antes de empezar
Resolver con Ramiro: dónde se guarda el "concepto", qué es el "registro adicional" al editar y el formato del comprobante. HU01 y HU17 deben estar hechas (permisos y catálogos).

## Tareas
1. Escribir los 10 tests de la tabla y verificar que fallan.
2. Migración de `cash_movements`, `cash_operations`, `cash_operation_groups` y `currencies` (según diccionario de datos, con la resolución del concepto).
3. Dominio: regla del nº de planilla, importe `decimal` positivo, estado anulado inmutable.
4. Servicio de caja: registrar, editar y anular (marca `is_voided`, importe en cero, registro de la anulación).
5. Endpoint de comprobante imprimible (CU42).
6. Autorización: "modificar" para registrar/editar/anular, "ver" para imprimir, en el backend.
7. Frontend Angular: ABM de caja (maqueta `abm-caja` del diseño) con validaciones.
8. Verificar: 10 tests en verde, CI en verde, revisión por PR.

## Fuera de este plan
Consultas con filtros (HU05), informes (HU03), catálogos (HU17).
