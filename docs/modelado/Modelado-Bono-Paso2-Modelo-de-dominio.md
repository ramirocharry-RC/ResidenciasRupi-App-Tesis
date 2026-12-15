# BORRADOR – Modelado con la técnica de Bono · Paso 2: Modelo de objetos de dominio
Grupo 23 – Residencias Rupi · 06/12/2026 · NO va al documento oficial hasta que Ramiro lo apruebe.

Técnica (Ej. 01 y clase C13 de Bono): conceptos del negocio con atributos esenciales; **sin métodos, sin tipos técnicos, sin pantallas ni base de datos**; sinónimos consolidados; multiplicidad en TODAS las asociaciones; generalización si hay variantes. Mínimo 6–8 conceptos, cada uno con ≥1 atributo del negocio. Es el nivel *conceptual*: el ER y el diccionario (Borrador de BD) son el nivel de datos y salen de este.
Fuente: Borrador v3 de actores y casos de uso, Borrador de clases y ER (18 entidades) y Borrador de BD. No se agregan hechos nuevos.

## 1. Conceptos (sustantivos del negocio, ya filtrados)
| Concepto | Atributos del negocio | Sale de (entidad del ER) |
|---|---|---|
| Usuario | nombre de usuario, es administrador, activo | users |
| Permiso de módulo | módulo, puede ver, puede modificar | user_module_permissions |
| Unidad de negocio (Residencia o Kiosco) | nombre, tipo, activa | business_units |
| Habitación | número, tipo, género | rooms |
| Cama | número, activa | beds |
| Residente | nombre y apellido, documento, teléfono, mail, valor de cuota, activo | residents |
| Observación del residente | fecha, texto, detalle de deuda | resident_notes |
| Asignación de cama | fecha de inicio, fecha de fin | bed_assignments |
| Reserva de cama | año de reserva, fecha | bed_reservations |
| Cuota mensual | período, vencimiento, concepto, importe, estado | monthly_fees |
| Asiento de cuenta corriente | fecha, concepto, tipo (cargo o pago), importe | resident_account_entries |
| Movimiento de caja | fecha, ingreso o egreso, canal (efectivo o banco), importe, nº de planilla, pagar a, anulado, observaciones | cash_movements |
| Aplicación de cobranza | importe aplicado | payment_applications |
| Operación de caja | nombre, activa, es efectivo | cash_operations |
| Grupo de operaciones | nombre, cabecera, activo | cash_operation_groups |
| Moneda | código, nombre | currencies |
| Impuesto o servicio | nombre, ente, tributo, activo | tax_services |
| Cargo de impuesto o servicio | período, vencimiento, importe, importe pagado, fecha de pago | tax_service_charges |
| Empleado | nombre y apellido, documento, teléfono, cargo, activo | employees |

Descartados por no ser del dominio: pantallas, menús, "planilla" como archivo, Excel (es salida), balance mensual (fuera del modelo), bancos como sistema (no hay integración documentada), foto de ocupación (descartada en E3 P15).
Consolidados: "cobranza" y "ingreso de caja" son el mismo concepto (Movimiento de caja con tipo ingreso); "residencia" y "kiosco" son una sola entidad con tipo (decisión ya documentada).

## 2. Asociaciones con multiplicidad (ambos extremos)
| Desde | Hacia | Multiplicidad | Significado |
|---|---|---|---|
| Usuario | Permiso de módulo | 1 — 0..* | un usuario tiene permisos por módulo (el administrador tiene todos) |
| Unidad de negocio | Habitación | 1 — 1..* | una residencia tiene habitaciones |
| Habitación | Cama | 1 — 1..* | |
| Residente | Asignación de cama | 1 — 0..* | historial de camas |
| Cama | Asignación de cama | 1 — 0..* | a lo sumo una vigente (fin vacío) |
| Residente | Reserva de cama | 1 — 0..* | |
| Cama | Reserva de cama | 1 — 0..* | |
| Residente | Observación | 1 — 0..* | |
| Residente | Cuota mensual | 1 — 0..* | |
| Residente | Asiento de cuenta corriente | 1 — 0..* | |
| Cuota mensual | Asiento de cuenta corriente | 0..1 — 0..* | un asiento puede referir a una cuota |
| Movimiento de caja | Asiento de cuenta corriente | 0..1 — 0..* | un asiento de pago refiere al movimiento de caja |
| Movimiento de caja | Aplicación de cobranza | 1 — 0..* | una cobranza se aplica a una o varias cuotas |
| Cuota mensual | Aplicación de cobranza | 1 — 0..* | |
| Unidad de negocio | Movimiento de caja | 1 — 0..* | unidad de gestión |
| Operación de caja | Movimiento de caja | 1 — 0..* | |
| Grupo de operaciones | Operación de caja | 1 — 1..* | |
| Moneda | Movimiento de caja | 1 — 0..* | |
| Unidad de negocio | Impuesto o servicio | 1 — 0..* | |
| Impuesto o servicio | Cargo de impuesto o servicio | 1 — 0..* | |
| Cargo de impuesto o servicio | Movimiento de caja | 0..1 — 0..1 | el pago del cargo es un egreso de caja |

## 3. Diagrama (Mermaid, para el repo)
```mermaid
classDiagram
  Usuario "1" -- "0..*" PermisoDeModulo
  UnidadDeNegocio "1" -- "1..*" Habitacion
  Habitacion "1" -- "1..*" Cama
  Residente "1" -- "0..*" AsignacionDeCama
  Cama "1" -- "0..*" AsignacionDeCama
  Residente "1" -- "0..*" ReservaDeCama
  Cama "1" -- "0..*" ReservaDeCama
  Residente "1" -- "0..*" Observacion
  Residente "1" -- "0..*" CuotaMensual
  Residente "1" -- "0..*" AsientoCuentaCorriente
  CuotaMensual "0..1" -- "0..*" AsientoCuentaCorriente
  MovimientoDeCaja "0..1" -- "0..*" AsientoCuentaCorriente
  MovimientoDeCaja "1" -- "0..*" AplicacionDeCobranza
  CuotaMensual "1" -- "0..*" AplicacionDeCobranza
  UnidadDeNegocio "1" -- "0..*" MovimientoDeCaja
  OperacionDeCaja "1" -- "0..*" MovimientoDeCaja
  GrupoDeOperaciones "1" -- "1..*" OperacionDeCaja
  Moneda "1" -- "0..*" MovimientoDeCaja
  UnidadDeNegocio "1" -- "0..*" ImpuestoOServicio
  ImpuestoOServicio "1" -- "0..*" CargoDeImpuesto
  CargoDeImpuesto "0..1" -- "0..1" MovimientoDeCaja
```
(Empleado queda sin asociaciones: ver pendiente 2.)

## 4. Chequeo "Listo cuando" de Bono
- [x] 6–8 conceptos mínimo (hay 19).
- [x] Todos con ≥1 atributo del negocio.
- [x] Multiplicidad en todas las asociaciones.
- [ ] Generalización: no se encontró una variante documentada que la pida (Residencia/Kiosco se resolvió como tipo). Ver pendiente 3.

## 5. Pendientes y puntos a validar
1. **Cobranza = Movimiento de caja (ingreso)**: lo dejé como un solo concepto porque el documento describe la cobranza como un ingreso con operación, unidad de gestión, período, concepto, moneda e importe (CU19). Confirmar.
2. **Empleado sin vínculos**: el documento solo pide la ficha (CU37); no relevé relación con residencia ni con la caja. No lo inventé; queda aislado y pendiente de decisión (¿se vincula a una unidad de negocio?).
3. **Generalización**: Bono pide usarla si hay variantes. Residencia/Kiosco podría ser generalización de Unidad de negocio, pero el diseño actual usa un atributo de tipo. Decidir si se mantiene.
4. **Préstamos y depósito bancario**: fuera del modelo (decisión 28/10); no aparecen.
5. **Inconsistencias ER vs diccionario (C-01 del Plan de acción)**: este dominio usa los nombres del Borrador de BD; si el ER difiere, se corrige en el paso de diseño.

## 6. Lo que sigue (Paso 3: SSD)
Diagrama de secuencia del sistema del proceso crítico. Propongo **"Registrar cobranza de cuota"** (CU19 + CU40): Administrador → Sistema, operaciones del sistema y fragmentos alt (importe mayor a la deuda, cuota ya pagada). Es el caso con dinero, el de mayor riesgo para SDD.
