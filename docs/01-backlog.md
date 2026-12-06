# Backlog inicial (BORRADOR) – Grupo 23 · Residencias Rupi
Estado: borrador de trabajo. No se incorpora a la tesis ni se carga en ninguna herramienta hasta que Ramiro apruebe.
Base: Borrador-historias-de-usuario (HU01–HU18, se conservan los números), casos de uso CU01–CU42 y los 23 reportes de diseno/. Puntos y MoSCoW son PROPUESTA, se confirman en el Planning Poker del Sprint 0. Capacidad supuesta: 24 pts por sprint de 2 semanas (a verificar).
Convención: HU = historia funcional; HT = historia técnica habilitadora. "Admin" = administrador con acceso total. Criterios en formato Dado / Cuando / Entonces; el último de cada historia es de error o límite.

## Visión del producto
Sistema único para administrar las residencias de Rupi (residentes, camas, cuotas, caja, impuestos y servicios e informes), que reemplace las planillas manuales y entregue informes confiables, usado por el administrador y por usuarios con permisos por módulo.

## Jerarquía Epic → Feature → Historia
| Épica | Feature | HU | Pts | MoSCoW | Sprint | CU |
|---|---|---|---|---|---|---|
| E9 Base técnica | Repositorio y CI | HT01 | 3 | Must | 0 | — |
| | Esqueleto Angular + API C# + PostgreSQL | HT02 | 5 | Must | 0 | — |
| | Modelo de BD y migraciones iniciales | HT03 | 5 | Must | 0 | — |
| E1 Usuarios y permisos | Acceso | HU01a Iniciar sesión | 3 | Must | 1 | CU01 |
| | Gestión de usuarios | HU01b Crear usuarios y permisos por módulo | 5 | Must | 1 | CU02–03 |
| E2 Residencias, camas y reservas | Unidades de negocio | HU12 Crear/inactivar residencia | 3 | Should | 1 | CU04–05 |
| | Habitaciones y camas | HU14 Gestionar habitaciones y ver disponibilidad | 5 | Must | 1 | CU06–07 |
| | Reservas | HU06a Registrar y consultar reservas | 5 | Must | 2 | CU08–09 |
| | Ocupación histórica | HU13 Comparar ocupación con año anterior | 5 | Should | 5 | CU10 |
| E3 Residentes | Alta y ficha | HU06b Alta de residente con cama | 8 | Must | 2 | CU11–12 |
| | Búsqueda y observaciones | HU06c Buscar y registrar observaciones | 3 | Should | 2 | CU13, CU15 |
| | Baja | HU11 Baja que libera la cama | 3 | Must | 2 | CU14 |
| E4 Cuentas corrientes y cuotas | Cuotas | HU07a Generar cuota mensual | 5 | Must | 2 | CU16 |
| | | HU08 Concepto de cuota automático | 3 | Should | 3 | CU17 |
| | | HU02 Actualizar cuotas en bloque | 5 | Must | 4 | CU21–22 |
| | Cobranza | HU07b Registrar cobranza y aplicarla a cuotas | 8 | Must | 3 | CU19, CU40 |
| | Cuenta corriente | HU07c Ver cuenta corriente y crédito/débito manual | 5 | Must | 3 | CU18, CU23, CU41 |
| | | HU15 Descuentos e intereses a mano | 3 | Should | 3 | CU20 |
| E5 Caja | Movimientos | HU04 Registrar, editar, anular e imprimir | 8 | Must | 4 | CU24–26, CU42 |
| | Consulta | HU05 Filtrar flujo por cuenta bancaria o efectivo | 3 | Must | 4 | CU27 |
| E6 Impuestos y servicios | Gestión y pago | HU09 Cargar, pagar y ver "Para pagar" | 8 | Must | 4 | CU28–31 |
| | Intereses | HU10 Reporte de intereses pagados | 3 | Should | 5 | CU32 |
| E7 Informes | Deuda y mensual | HU03a Cuadro de deuda | 5 | Must | 5 | CU33 |
| | | HU03b Cuadro mensual | 5 | Must | 5 | CU34 |
| | Ingresos y egresos | HU03c Listado de ingresos y egresos con Excel | 3 | Must | 5 | CU35 |
| | Vistas rápidas | HU18 Resumen, listado de movimientos y reservas | 3 | Could | 5 | CU09, CU36 |
| | Valor agregado | HR01 Reportes de valor agregado restantes (16, 17, 18, 20, 21) | 8 | Could | 6 | CU33–34 |
| E8 Empleados y configuración | Empleados | HU16 Ficha de empleados | 3 | Could | 5 | CU37 |
| | Configuración | HU17 Operaciones, grupos de caja, monedas y menús | 5 | Should | 2 | CU38–39 |
Total ≈ 136 pts; sprints 1–6 con capacidad estimada 18+24×5 = 138. Si la velocidad real es menor, se corta primero lo Could (HR01, HU18, HU16).
Dependencias clave: HT03 → todo; HU01 → permisos de todo; HU14 → HU06b; HU06b → HU07a; HU07a → HU07b; HU17 → HU04; HU04/HU07b → informes de E7.
Carga prevista (ESTIMADA, ver docs/02-plan-de-trabajo.md): S1 16 · S2 24 · S3 24 · S4 24 · S5 24 · S6 11 + estabilización.

## Trazabilidad de los 23 reportes
Reportes 1–2 → HU03a · 3, 17, 18 → HU03b / HR01 · 4 → HU03c · 5–6 → HU18 · 7 → HU05 · 8 → HU10 · 9 → HU09 · 10, 19, 22 → HU14 (22 también HU06b) · 11 → HU13 · 12 → HU06a · 13, 20 → HU02 / HR01 · 14 → HU07c · 15 → HU04 · 16 → HR01 · 21 → HR01 · 23 → HU04. ABM: residentes HU06b/HU11, usuarios HU01b, caja HU04, empleados HU16, unidades HU12, habitaciones HU14.

## Criterios de aceptación
**HT01** Dado un push a una rama, cuando corre CI, entonces compila y ejecuta tests. Dado un PR con tests rotos, cuando termina CI, entonces no se puede mergear a main. Dado un secreto en el código, cuando se detecta, entonces el PR se bloquea.
**HT02** Dado el repo clonado, cuando se siguen los pasos del README, entonces API, Angular y PostgreSQL corren localmente. Dado que la BD no responde, cuando se llama al endpoint de salud, entonces responde error claro y no cae la API.
**HT03** Dadas las migraciones, cuando se aplican a una BD vacía, entonces se crean las tablas en 3FN del diseño. Dada una migración que falla, cuando se aplica, entonces se revierte completa.
**HU01a** Dado un usuario válido, cuando ingresa credenciales correctas, entonces accede a sus módulos. Dado un usuario sin permiso de un módulo, cuando intenta abrirlo, entonces ve "sin acceso". Dadas credenciales incorrectas, cuando intenta ingresar, entonces ve error genérico y no se revela cuál dato falló.
**HU01b** Dado el Admin, cuando crea un usuario y asigna ver/modificar por módulo, entonces el usuario solo opera según eso. Dado un usuario con "ver", cuando intenta modificar, entonces se rechaza. Dado un usuario repetido, cuando se crea, entonces se rechaza con mensaje.
**HU12** Dado el Admin, cuando crea una unidad de negocio, entonces aparece en selectores. Dada una residencia inactivada, cuando se consulta Camas, entonces no aparece pero su historial se conserva. Dada una residencia con residentes activos, cuando se intenta inactivar, entonces se avisa y no se inactiva.
**HU14** Dada una residencia, cuando se consultan camas, entonces se ve disponibilidad según género y tipo de habitación y el % de ocupación. Dada una habitación cuádruple, cuando se pasa a triple, entonces la cuarta cama se deshabilita sin perder historial. Dada una cama con residente, cuando se intenta deshabilitar, entonces se rechaza.
**HU06a** Dada una cama libre, cuando se registra una reserva (incluida del año siguiente), entonces queda en la lista de reservas. Dada una reserva con seña, cuando se carga, entonces la seña se registra como concepto en la cuenta corriente. Dada una cama ya reservada en esas fechas, cuando se reserva otra vez, entonces se rechaza.
**HU13** Dado un mes, cuando se consulta ocupación histórica, entonces se compara con el mismo mes del año anterior. Dado un mes sin datos previos, cuando se consulta, entonces muestra "sin datos" y no cero.
**HU06b** Dados datos personales y valor de cuota, cuando se da de alta con habitación y cama libres, entonces el residente queda activo y la cama ocupada. Dada una cama ocupada, cuando se intenta asignar, entonces se rechaza. Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo.
**HU06c** Dado un texto, cuando se busca, entonces se filtran residentes. Dadas observaciones del residente, cuando se consulta el cuadro de deuda, entonces aparecen. Dada una búsqueda sin resultados, cuando se ejecuta, entonces se informa.
**HU11** Dado un residente activo, cuando se da de baja, entonces pasa a inactivo, la cama se libera y el historial se conserva. Dado un residente con deuda, cuando se da de baja, entonces se avisa del saldo antes de confirmar.
**HU07a** Dado un residente con cama, cuando se genera la cuota del mes, entonces se crea con el valor de su ficha. Dado un residente sin cama, cuando se genera, entonces no se crea cuota. Dada una cuota ya generada del mes, cuando se repite, entonces no se duplica.
**HU08** Dada una cuota generada, cuando se crea, entonces el concepto se completa solo. Dado un concepto no configurado, cuando se genera, entonces se avisa y se permite editar.
**HU02** Dado un filtro por valor (p. ej. 300), cuando se confirma subir a 310, entonces todas las cuotas de ese valor se actualizan. Dado que se confirmó, cuando se consulta una cuota ya cobrada, entonces no cambia. Dado un valor inválido (≤0), cuando se intenta, entonces se rechaza.
**HU07b** Dada una cobranza (efectivo o transferencia, unidad de gestión, período, concepto, importe), cuando se registra, entonces ingresa a caja. Dada una cobranza, cuando se aplica a cuotas con saldo, entonces el saldo baja. Dado un importe mayor al saldo, cuando se aplica, entonces el excedente queda como crédito y se avisa.
**HU07c** Dado un residente, cuando se abre su cuenta corriente, entonces se ven cuotas, pagos y saldo. Dado un crédito o débito manual, cuando se registra, entonces el saldo cambia. Dado un movimiento sin motivo, cuando se guarda, entonces se rechaza.
**HU15** Dado un descuento o interés, cuando se carga a mano, entonces ajusta la cuenta corriente y queda registrado quién y cuándo. Dado un importe vacío, cuando se guarda, entonces se rechaza.
**HU04** Dado un ingreso o egreso con operación, grupo y nº de planilla, cuando se registra, entonces aparece en caja. Dado un movimiento, cuando se anula, entonces queda en cero con su registro. Dado un movimiento anulado, cuando se intenta editar, entonces se rechaza. Dado un movimiento, cuando se imprime, entonces se genera el comprobante.
**HU05** Dado un rango de fechas, cuando se filtra por cuenta bancaria o efectivo, entonces se ven solo esos movimientos y el total. Dado un rango sin movimientos, cuando se filtra, entonces totales en cero.
**HU09** Dado un impuesto o servicio y un período, cuando se carga, entonces aparece en "Para pagar". Dado un pago, cuando se registra con unidad de gestión por defecto (editable), entonces sale de la lista. Dado un pago mayor al monto, cuando se registra, entonces el excedente se registra como interés.
**HU10** Dado un período, cuando se consulta, entonces se listan intereses pagados por servicio con total. Dado un período sin intereses, cuando se consulta, entonces total cero.
**HU03a** Dada una fecha elegida, cuando se consulta el cuadro de deuda, entonces se ve el detalle de deudores con observaciones. Dado un residente con saldo 0, cuando se consulta, entonces se identifica como al día. Dada una fecha futura, cuando se consulta, entonces se rechaza.
**HU03b** Dado un mes, cuando se consulta el cuadro mensual, entonces se ven cuotas, cobros y saldos por residente. Dado un mes sin cuotas, cuando se consulta, entonces vacío con mensaje.
**HU03c** Dado un rango, cuando se consulta el listado de ingresos y egresos, entonces se ve y se exporta a Excel. Dado un rango muy grande, cuando se exporta, entonces se completa sin cortarse.
**HU18** Dado un período, cuando se consultan resumen y listado de movimientos, entonces los totales coinciden con caja. Dada una reserva, cuando se consulta el listado de reservas, entonces aparece.
**HR01** Dado cada reporte (16, 17, 18, 20, 21), cuando se consulta con sus filtros, entonces muestra lo definido en su metadata. Dado un filtro sin datos, cuando se consulta, entonces mensaje vacío. (Se divide en historias separadas al refinar.)
**HU16** Dados los datos de un empleado, cuando se guarda la ficha, entonces se puede consultar y modificar. Dado un empleado repetido, cuando se guarda, entonces se rechaza.
**HU17** Dado el Admin, cuando define operaciones, grupos de caja, monedas y menús, entonces quedan disponibles al instante. Dada una operación en uso, cuando se intenta borrar, entonces se rechaza.

## Pendientes de confirmar (no inventado)
- Puntos y capacidad: estimar en Planning Poker.
- Préstamos (solo se ve el botón en el sistema actual) quedó pendiente en diseño: no hay HU.
- Las HU definitivas salen de la revisión de spec/SDD del otro hilo; este backlog se ajusta a lo que cierre.
