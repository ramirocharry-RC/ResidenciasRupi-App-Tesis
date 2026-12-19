# BORRADOR – Descripciones de casos de uso
Grupo 23 – Residencias Rupi · 28/10/2026 · NO va al documento oficial hasta que Ramiro lo apruebe.
Plan: fila 40 "realizar las descripciones de caso de uso". Cada descripción usa solo hechos del documento; los pasos son una redacción del flujo documentado, sin diseño de pantallas. Actor: Administrador o Usuario con permiso "modificar" (M) o "ver" (V) sobre el módulo del caso; el Administrador tiene todos. Precondición común: el usuario inició sesión (CU01) y tiene el permiso indicado.
Identificación y fuentes: ver Borrador-actores-y-casos-de-uso.md.

| CU | Nombre | Actor / permiso | Precondición | Flujo principal | Postcondición |
|---|---|---|---|---|---|
| CU01 | Iniciar sesión | Cualquier usuario | Usuario creado | 1. Ingresa usuario y contraseña. 2. El sistema valida y muestra los módulos permitidos. | Sesión iniciada con sus permisos |
| CU02 | Crear usuarios | Administrador | — | 1. Ingresa los datos del usuario. 2. El sistema lo crea sin permisos. | Usuario creado |
| CU03 | Asignar permisos por módulo | Administrador | Usuario existente | 1. Elige el usuario. 2. Marca por módulo ver y/o modificar. 3. Guarda. | Permisos del usuario actualizados |
| CU04 | Crear unidad de negocio | M en Residencias y unidades de negocio | — | 1. Indica nombre y tipo (residencia o kiosco). 2. Guarda. | Unidad activa disponible para camas, caja e impuestos |
| CU05 | Inactivar residencia | M en Residencias y unidades de negocio | Residencia activa | 1. Elige la residencia. 2. Confirma la inactivación. | Residencia inactiva; deja de mostrarse en Camas y conserva su historial |
| CU06 | Gestionar habitaciones | M en Habitaciones y camas | Residencia activa | 1. Elige la habitación. 2. Modifica sus características (p. ej. cuádruple a triple, cantidad de camas). 3. Guarda. | Habitación actualizada |
| CU07 | Consultar camas, disponibilidad y ocupación | V en Habitaciones y camas | — | 1. Elige una residencia, todas o un período. 2. El sistema muestra camas ocupadas y libres, porcentaje y quién ocupa cada cama (según género y tipo de habitación). | Información mostrada |
| CU08 | Registrar reserva de cama | M en Reservas y ocupación | Cama libre; residente identificado | 1. Elige residente y cama. 2. Registra la reserva (con seña, que se carga como concepto, CU18), incluida la del año siguiente. | Cama reservada; el residente con reserva sin cama actual no recibe cuota |
| CU09 | Consultar reservas de camas | V en Reservas y ocupación | — | 1. Abre Reserva de camas. 2. El sistema lista quienes tienen cama asignada para el año siguiente. | Listado mostrado |
| CU10 | Consultar ocupación histórica | V en Reservas y ocupación | — | 1. Elige un mes (o fecha). 2. El sistema muestra la cantidad de residentes y las camas ocupadas. 3. Permite comparar con el mismo mes del año anterior. | Comparación mostrada |
| CU11 | Registrar alta y asignar cama | M en Residentes | Cama libre o reservada | 1. Carga la ficha (datos personales y valor de la cuota). 2. Asigna residencia, habitación y cama. | Residente activo con cama ocupada |
| CU12 | Modificar ficha / cambiar cama | M en Residentes | Residente activo | 1. Abre la ficha. 2. Modifica datos o asigna otra habitación/cama. 3. Guarda. | Ficha actualizada; se conserva el historial de ocupación |
| CU13 | Registrar observaciones y detalles | M en Residentes | Residente existente | 1. Abre la ficha. 2. Carga observación o detalle con fecha. | Observación guardada; el detalle aparece en el cuadro de deuda si hay deuda |
| CU14 | Registrar baja | M en Residentes | Residente activo con cama | 1. Selecciona sacar al residente de la cama. 2. Confirma. | Residente inactivo; cama libre; se conservan estados de ocupación y montos abonados |
| CU15 | Buscar y filtrar residentes | V en Residentes | — | 1. Ingresa texto o filtros. 2. El sistema lista coincidencias y permite abrir ficha o cuenta corriente. | Residente localizado |
| CU16 | Generar cuota mensual | M en Cuentas corrientes y cuotas | Residentes con cama asignada | 1. Elige "generar cuota". 2. El sistema toma el valor de la cuota de cada ficha. | Cuota pendiente en la cuenta corriente de cada residente con cama (no se genera a quien solo tiene reserva) |
| CU17 | Generar concepto de la cuota | Sistema (dentro de CU16) | CU16 en curso | 1. El sistema arma el concepto (p. ej. "Alquiler mensual / Septiembre"). | Cuota con concepto completo, sin carga manual |
| CU18 | Cargar conceptos adicionales | M en Cuentas corrientes y cuotas | Residente existente | 1. Abre la cuenta corriente. 2. Carga un concepto (depósito, inscripción, intereses, seña) con fecha e importe. | Movimiento agregado a la cuenta corriente |
| CU19 | Registrar cobranza del residente | M en Cuentas corrientes y cuotas | Residente existente | 1. Abre la cuenta corriente y elige Cobranza. 2. Completa operación, unidad de gestión, fecha, período, concepto, moneda, importe y nº de planilla. 3. Graba. | Cobranza registrada (ingreso en caja) y disponible para aplicar a cuotas |
| CU20 | Registrar descuentos e intereses | M en Cuentas corrientes y cuotas | Cuota existente | 1. El administrador calcula descuento o interés a mano. 2. Lo carga como concepto. | Descuento o interés en la cuenta corriente (no se calculan automáticamente) |
| CU21 | Actualizar cuota individual | M en Cuentas corrientes y cuotas | Residente activo | 1. Abre la ficha. 2. Cambia el valor de la cuota. | Valor actualizado para las próximas cuotas |
| CU22 | Actualizar cuotas en bloque | M en Cuentas corrientes y cuotas | Residentes activos con cuota | 1. Abre el panel "Actualización de cuotas". 2. Filtra por precio (p. ej. 300) y elige el mes. 3. Indica el nuevo valor (p. ej. 310). 4. Aprieta el botón. | La ficha de esos residentes y sus cuotas pendientes del mes elegido quedan actualizadas (decidido 18/12) |
| CU40 | Aplicar la cobranza a cuotas pendientes | M en Cuentas corrientes y cuotas | Cobranza registrada; cuotas con saldo | 1. Elige Aplicar Cobranzas y el residente. 2. El sistema lista sus cargos con importe y saldo. 3. Asigna la cobranza a cada cuota y aplica. | Saldos de las cuotas actualizados |
| CU41 | Registrar crédito o débito manual | M en Cuentas corrientes y cuotas | Residente existente | 1. Abre la cuenta corriente. 2. Elige Crédito o Débito. 3. Carga referencia, fecha, ejercicio e importe. 4. Graba. | Movimiento agregado a la cuenta corriente |
| CU23 | Consultar cuenta corriente | V en Cuentas corrientes y cuotas | Residente existente | 1. Abre la cuenta corriente desde la carpeta. | Movimientos y saldo mostrados |
| CU24 | Registrar ingreso o egreso | M en Caja | — | 1. Elige ingreso o egreso. 2. Completa operación, grupo, concepto, fecha e importe (obligatorios) y opcionalmente "pagar a" y planilla. 3. Guarda. | Movimiento registrado (el nº de planilla es necesario si no fue pago bancario) |
| CU25 | Editar movimiento | M en Caja | Movimiento registrado | 1. Abre el movimiento. 2. Corrige datos. 3. Guarda; si hace falta se crea un registro adicional. | Movimiento corregido |
| CU26 | Anular movimiento | M en Caja | Movimiento registrado | 1. Elige anular. 2. Confirma. | Movimiento en cero pesos con registro de la anulación; no se borra |
| CU42 | Imprimir comprobante del movimiento | V en Caja | Movimiento registrado | 1. En la tabla de movimientos elige Imprimir comprobante. | Comprobante generado |
| CU27 | Consultar movimientos de caja | V en Caja | — | 1. Aplica filtros (operación, concepto, fechas y cuenta bancaria o efectivo, combinables). 2. El sistema lista los movimientos. | Listado filtrado mostrado |
| CU28 | Gestionar impuestos y servicios | M en Impuestos y servicios | — | 1. Agrega un nuevo impuesto o servicio. 2. El sistema crea su cuenta corriente. | Ítem disponible para cargar períodos |
| CU29 | Cargar impuesto o servicio del período | M en Impuestos y servicios | Ítem existente | 1. Abre la cuenta corriente del ítem. 2. Carga el período con su importe. | Período impago ("pesos activo") |
| CU30 | Registrar pago del servicio | M en Impuestos y servicios | Período impago | 1. Aprieta el botón de pesos. 2. El sistema propone el monto de la factura y la unidad de gestión por defecto (editable). 3. Si se paga más, el excedente figura como interés. | Período pagado y no modificable; movimiento en caja |
| CU31 | Consultar lista "Para pagar" | V en Impuestos y servicios | — | 1. Abre "Para pagar". | Pendientes mostrados |
| CU32 | Consultar intereses pagados | V en Impuestos y servicios | — | 1. Elige un período. 2. El sistema suma lo pagado por intereses. | Reporte mostrado |
| CU33 | Consultar cuadro de deuda | V en Informes | — | 1. Elige una fecha. 2. El sistema muestra la deuda por saldo; al abrir el saldo detalla quiénes deben y cuánto, y la "deuda sin residencia". | Cuadro mostrado |
| CU34 | Consultar cuadro mensual | V en Informes | — | 1. Elige unidad de gestión, ingreso o egreso y período. 2. El sistema muestra el resumen con el detalle de cada concepto. | Resumen mostrado |
| CU35 | Consultar y exportar listado ing/egr | V en Informes | — | 1. Define operación y período. 2. El sistema lista y permite exportar. | Listado mostrado y exportado. Hoy falla de forma intermitente |
| CU36 | Consultar resumen y movimientos | V en Informes | — | 1. Elige el informe. 2. El sistema lo muestra. | Informe mostrado |
| CU37 | Gestionar ficha de empleados | M en Empleados | — | 1. Crea o abre la ficha. 2. Carga o modifica sus datos. | Ficha guardada |
| CU38 | Definir operaciones de caja | M en Configuración | — | 1. Crea o edita una operación o grupo (activo, cabecera, es efectivo). | Operación o grupo disponible en caja |
| CU39 | Gestionar monedas y menús | M en Configuración | — | 1. Crea o edita una moneda o menú. | Moneda o menú disponible |

## Pendiente
Excepciones y flujos alternativos (p. ej. errores del listado, validaciones de campos) no están relevados; se definen en el diseño detallado. No se redactaron pantallas ni validaciones.
