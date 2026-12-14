# BORRADOR v3 – Actores y casos de uso (Diseño / Modelado)
Grupo 23 – Residencias Rupi · 28/10/2026 · NO va al documento oficial hasta que Ramiro lo apruebe.

**Regla de respaldo (Ramiro):** lo que no está en el documento no existe para el profesor. Por eso cada caso cita SOLO fuentes que figuran en el documento oficial vigente: Entrevistas Nº 1, 2 y 3 (numeración actual), documento "Sistema RUPI" del administrador de Rupi (DOC-02-SI, transcripto en la Etapa 3), Listado de procedimientos (Proc. 1-7), Tabla de problemas (Pr. 1-8) y Alcance ampliado del mandato.
Las funciones relevadas en la visita se citan como "Relevamiento del sistema actual (Entrevista Nº 2)" (tabla a incorporar al Relevamiento; ver sección 5).

## 1. Actores
| Actor | Descripción |
|---|---|
| **Administrador** | Cuenta con acceso total a todos los módulos. Crea usuarios y designa qué módulos puede ver y modificar cada uno. Hoy: el administrador de Rupi (Entrevista Nº 2, P21: solo el administrador usa el sistema). |
| **Usuario con permisos** | Creado por el Administrador; accede solo a los módulos asignados (ver / modificar). Hay un solo perfil fijo, el Administrador, que puede crear otros perfiles con los permisos que elija. Fuente: Alcance ampliado ("Gestión de usuarios"); Entrevista Nº 3, P1. |
El Administrador es una especialización de Usuario con todos los permisos. Residentes y encargadas no son actores (no usan el sistema).

## 2. Módulos y permisos
Permisos por módulo: ver / modificar (modificar incluye alta, edición y anulación).
M1 Usuarios (solo Administrador) · M2 Residencias y unidades de negocio · M3 Habitaciones y camas · M4 Reservas y ocupación · M5 Residentes · M6 Cuentas corrientes y cuotas · M7 Caja · M8 Impuestos y servicios · M9 Informes · M10 Empleados · M11 Configuración.
Se agrupa por módulo porque el permiso es por módulo.

## 3. Casos de uso (A = existe hoy · N = nuevo del Alcance ampliado)
### M1 Usuarios
- CU01 Iniciar sesión [A] — Objetivo y Alcance del mandato
- CU02 Crear usuarios [N] — Alcance ampliado; E3 P1
- CU03 Asignar permisos por módulo (ver / modificar) [N] — Alcance ampliado; E3 P1

### M2 Residencias y unidades de negocio
- CU04 Crear unidad de negocio (residencia nueva o kiosco) [N] — Objetivos específicos del mandato ampliado; E3 P9
- CU05 Inactivar residencia conservando su historial [N] — Alcance ampliado; E3 P12; Pr. 1

### M3 Habitaciones y camas
- CU06 Gestionar habitaciones y sus características (p. ej. cuádruple a triple) [A] — documento del administrador (Camas, Habitaciones)
- CU07 Consultar camas, disponibilidad (según género y tipo de habitación) y porcentaje de ocupación por residencia y período, de forma centralizada [A] — documento del administrador (Camas); E1 (administración de habitaciones); E2 P6-P7; Alcance del mandato

### M4 Reservas y ocupación
- CU08 Registrar reserva de cama, incluida la del año siguiente (la seña se registra como concepto en CU18) [A] — Proc. 1; E2 P4 y P7; documento del administrador (Residentes, Reserva de camas)
- CU09 Consultar reservas de camas [A] — documento del administrador (Reserva de camas)
- CU10 Consultar ocupación histórica y comparar un mes con el mismo mes del año anterior [N] — Alcance ampliado; E3 P20; Pr. 8

### M5 Residentes
- CU11 Registrar alta del residente (ficha con datos personales y valor de la cuota) y asignarle habitación y cama [A] — Proc. 1; documento del administrador (Residentes); Límite 1
- CU12 Modificar ficha del residente y cambiar de habitación o cama [A] — E2 P5
- CU13 Registrar observaciones y detalles del residente (aparecen en el cuadro de deuda) [A] — documento del administrador (Residentes)
- CU14 Registrar baja del residente (pasa a inactivo, libera la cama, conserva historial) [A] — Proc. 7; E2 P5
- CU15 Buscar y filtrar residentes [A] — documento del administrador (Residentes)

### M6 Cuentas corrientes y cuotas
- CU16 Generar cuota mensual con el valor de la ficha (solo con cama asignada) [A] — Proc. 2; documento del administrador (Residentes)
- CU17 Generar automáticamente el concepto de la cuota [N] — Alcance ampliado; Pr. 2
- CU18 Cargar conceptos adicionales en la cuenta corriente (depósito, inscripción, intereses) [A] — documento del administrador (Residentes)
- CU19 Registrar cobranza del residente (ingreso con operación, unidad de gestión, período, concepto, moneda, importe y nº de planilla; efectivo o transferencia) [A] — Proc. 2; E1 (pagos); E2 P9; Relevamiento del sistema actual (Entrevista Nº 2) (Cuenta corriente)
- CU20 Registrar descuentos e intereses a mano [A] — E3 P2 (no se automatizan)
- CU21 Actualizar la cuota de un residente en su ficha [A] — Proc. 3; E3 P3
- CU22 Actualizar cuotas en bloque (panel con filtro por precio y botón) [N] — Alcance ampliado; E3 P3; Pr. 6
- CU40 Aplicar la cobranza a cuotas pendientes (asignar el cobro a una o varias cuotas con saldo) [A] — Relevamiento del sistema actual (Entrevista Nº 2) (Aplicar cobranzas)
- CU41 Registrar crédito o débito manual en la cuenta corriente [A] — Relevamiento del sistema actual (Entrevista Nº 2) (Cuenta corriente)
- CU23 Consultar cuenta corriente del residente [A] — documento del administrador (Residentes); Límite 2

### M7 Caja
- CU24 Registrar ingreso o egreso de caja, incluidos gastos de mantenimiento (operación, grupo, nº de planilla) [A] — Proc. 4; documento del administrador (Caja); E3 P7
- CU25 Editar movimiento de caja [A] — E2 P11
- CU26 Anular movimiento de caja (queda en cero con su registro) [A] — documento del administrador (Caja)
- CU42 Imprimir comprobante del movimiento de caja [A] — Relevamiento del sistema actual (Entrevista Nº 2) (Movimientos de caja)
- CU27 Consultar movimientos de caja con filtros, incluido el filtro por cuenta bancaria o efectivo [A+N] — Alcance ampliado; E3 P6; Pr. 5

### M8 Impuestos y servicios
- CU28 Gestionar impuestos y servicios (agregar nuevos ítems con su cuenta corriente, entes y tributos) [A] — documento del administrador (Impuestos y servicios)
- CU29 Cargar el impuesto o servicio de un período [A] — Proc. 5; documento del administrador
- CU30 Registrar el pago con unidad de gestión por defecto, editable (excedente = interés) [A+N] — Alcance ampliado; Pr. 4
- CU31 Consultar lista "Para pagar" y cuenta corriente del servicio [A] — E3 P5
- CU32 Consultar reporte de intereses pagados en un período [N] — Alcance ampliado; E3 P11; Pr. 3

### M9 Informes
- CU33 Consultar cuadro de deuda a la fecha elegida, con detalle de deudores (incluye cumplimiento de mensualidades y residentes con saldo 0) [A] — documento del administrador (Cuadro de deuda); E1 (listado de residentes con saldo 0); E2 P16
- CU34 Consultar cuadro mensual [A] — documento del administrador (Cuadro mensual); Proc. 6
- CU35 Consultar listado de ingresos y egresos y exportarlo a Excel [A] — documento del administrador; Pr. 5
- CU36 Consultar resumen de ingresos y egresos y listado de movimientos [A] — E3 P9

### M10 Empleados
- CU37 Gestionar ficha de empleados [N] — Alcance ampliado; E3 P9

### M11 Configuración
- CU38 Definir operaciones y grupos de operaciones de caja [A] — E3 P9
- CU39 Gestionar monedas y menús del sistema [A] — E3 P9

Cobertura de procedimientos: Proc. 1 CU08, CU11, CU18, CU19 · Proc. 2 CU16-CU19, CU40-CU41 · Proc. 3 CU21-CU22 · Proc. 4 CU24-CU27, CU42 · Proc. 5 CU28-CU31 · Proc. 6 CU33-CU36 · Proc. 7 CU14.

## 4. Cobertura de los 8 problemas
Pr. 1 CU05 · Pr. 2 CU17 · Pr. 3 CU32 · Pr. 4 CU30 · Pr. 5 CU27, CU35 · Pr. 6 CU22 · Pr. 7 requisito no funcional (mantenibilidad), se trata en requisitos · Pr. 8 CU10.

## 5. Funciones de las visita de la Entrevista Nº 2 (Relevamiento del sistema actual (Entrevista Nº 2))
Lo relevado por el equipo en la visita de la Entrevista Nº 2 se incorpora al Relevamiento como tabla del sistema actual (el profesor no tiene otros archivos). Tras revisar lo relevado: entran CU19 (cobranza), CU40 (aplicar cobranza), CU41 (crédito/débito manual) y CU42 (comprobante). Quedan fuera: depósito bancario (es el depósito de cheques de terceros; el módulo Cheques de Terceros no se usa, E3 P10), servicios vinculados a unidades de gestión (0 registros) y préstamos (solo se ve el botón, sin formulario; PENDIENTE de confirmar).

## 6. Fuera del modelo
Balance mensual como módulo propio (ya estaba resuelto: el módulo Balances no se usa y "balances" del mandato son el cuadro de deuda, el cuadro mensual y el listado).
Excel del balance (E3 P13) y el módulo Balances (no se usa, E3 P10; decisión: los módulos no usados quedan fuera), planillas/formularios de Google (E3 P14), foto de ocupación (E3 P15), reclamos de mantenimiento y planilla de asistencia, Libro Diario/Mayor y módulos contables, y los módulos no usados (E3 P10).

## 7. Próximos pasos
Diagrama de casos de uso por módulo → especificación breve de los CU principales → diagramas de estado → clases → entidad-relación.

## 8. Diagramas de estado (borrador, 28/10)
Carpeta TESIS\diseño\diagramas: 5-residente, 6-cama, 7-cuota, 8-movimiento de caja, 9-impuesto o servicio, 10-residencia. Cada uno cita su fuente en el pie. Solo incluyen estados y transiciones respaldados en el documento; lo no documentado (p. ej. vencimiento de la cuota o cancelación de una reserva) queda PENDIENTE de relevar.
