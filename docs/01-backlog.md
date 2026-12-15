# Backlog inicial (BORRADOR) – Grupo 23 · Residencias Rupi
Estado: borrador de trabajo reestructurado el 06/12/2026 según los pisos del profesor Bono (clases C08, C09, C10). No se incorpora a la tesis ni se carga en ninguna herramienta hasta que Ramiro apruebe.
Base: casos de uso CU01–CU42, los 23 reportes y los ABM del diseño (PDF vigente FINAL 06-12) y las historias HU01–HU18 del borrador de modelado. Todos los puntos, la capacidad y la asignación a sprints son ESTIMADOS; se recalibran con la velocidad real del Sprint 1.
Convención: HU = historia funcional; HR = historia de reporte. "Admin" = administrador con acceso total. Criterios Dado / Cuando / Entonces; cada historia trae al menos un caso de error o de borde. Historias de hasta 8 puntos (las de más se parten). Los datos de prueba y los detalles de cada historia se completan al especificarla con SDD (spec antes que código).

## Visión del producto
Sistema único para administrar las residencias de Rupi (residentes, camas y reservas, cuotas y cobranzas, caja, impuestos y servicios e informes), que reemplace las planillas manuales y entregue informes confiables al administrador y a usuarios con permisos por módulo.

## Pisos de Bono y cómo se cumplen
| Criterio (Bono) | Cumple | Dato |
|---|---|---|
| 2–5 épicas | Sí | 5 épicas |
| 2–5 features por épica | Sí | 14 features |
| 3–10 historias por feature | Sí | cada feature tiene entre 3 y 7 historias (53 en total) |
| Historia de hasta 8 puntos | Sí | máximo 5 |
| Must de hasta 60 % de los puntos | Sí | 89 de 158 pts = 56 % (ESTIMADO) |
| Sprint al 80 % de la capacidad | Sí | capacidad 24 pts, comprometido hasta 19 (S1: 14 de 18) |
| Cada historia con al menos 3 criterios y al menos uno de error | Sí | 3 por historia |
No son historias las tareas técnicas (repositorio, CI, esqueleto, base de datos): son tareas del Sprint 0 (ver docs/02-plan-de-trabajo.md).

## Jerarquía Épica → Feature → Historia

| Épica | Feature | Historia | Pts | MoSCoW | Sprint | CU |
|---|---|---|---|---|---|---|
| E1 Usuarios, estructura y configuración | F1.1 Acceso y permisos | HU01a Iniciar sesión | 3 | Must | S1 | CU01 |
| E1 Usuarios, estructura y configuración | F1.1 Acceso y permisos | HU01b Crear usuarios | 2 | Must | S1 | CU02 |
| E1 Usuarios, estructura y configuración | F1.1 Acceso y permisos | HU01c Asignar permisos por módulo | 3 | Must | S1 | CU03 |
| E1 Usuarios, estructura y configuración | F1.2 Residencias, habitaciones y camas | HU12a Crear unidad de negocio | 2 | Should | S2 | CU04 |
| E1 Usuarios, estructura y configuración | F1.2 Residencias, habitaciones y camas | HU12b Inactivar residencia conservando historial | 2 | Should | S3 | CU05 |
| E1 Usuarios, estructura y configuración | F1.2 Residencias, habitaciones y camas | HU14a Gestionar habitaciones | 3 | Must | S1 | CU06 |
| E1 Usuarios, estructura y configuración | F1.2 Residencias, habitaciones y camas | HU14b Consultar camas y disponibilidad | 3 | Must | S1 | CU07 |
| E1 Usuarios, estructura y configuración | F1.3 Configuración y empleados | HU17a Operaciones y grupos de caja | 3 | Must | S2 | CU38 |
| E1 Usuarios, estructura y configuración | F1.3 Configuración y empleados | HU17b Monedas y menús | 2 | Must | S2 | CU39 |
| E1 Usuarios, estructura y configuración | F1.3 Configuración y empleados | HU16 Ficha de empleados | 3 | Could | Reserva | CU37 |
| E2 Residentes y reservas | F2.1 Ficha del residente | HU06b Alta de residente con cama | 5 | Must | S2 | CU11 |
| E2 Residentes y reservas | F2.1 Ficha del residente | HU06d Modificar ficha y cambiar de cama | 3 | Must | S3 | CU12 |
| E2 Residentes y reservas | F2.1 Ficha del residente | HU06c Buscar residentes y registrar observaciones | 3 | Should | S6 | CU13, CU15 |
| E2 Residentes y reservas | F2.1 Ficha del residente | HU11 Baja de residente | 3 | Must | S3 | CU14 |
| E2 Residentes y reservas | F2.2 Reservas de camas | HU06a1 Registrar reserva de cama | 3 | Must | S3 | CU08 |
| E2 Residentes y reservas | F2.2 Reservas de camas | HU06a2 Reservar para el año siguiente | 2 | Should | Reserva | CU08 |
| E2 Residentes y reservas | F2.2 Reservas de camas | HU06a3 Consultar reservas de camas | 2 | Should | Reserva | CU09 |
| E2 Residentes y reservas | F2.3 Ocupación | HU13a Ocupación histórica por mes | 3 | Should | Reserva | CU10 |
| E2 Residentes y reservas | F2.3 Ocupación | HU13b Comparar con el mismo mes del año anterior | 3 | Should | Reserva | CU10 |
| E2 Residentes y reservas | F2.3 Ocupación | HU13c Camas disponibles para asignar | 2 | Could | Reserva | CU07, CU08 |
| E3 Cobranzas y cuentas corrientes | F3.1 Cuotas | HU07a Generar cuota mensual | 5 | Must | S3 | CU16 |
| E3 Cobranzas y cuentas corrientes | F3.1 Cuotas | HU08 Concepto de cuota automático | 3 | Should | Reserva | CU17 |
| E3 Cobranzas y cuentas corrientes | F3.1 Cuotas | HU02a Actualizar la cuota de un residente | 2 | Must | S3 | CU21 |
| E3 Cobranzas y cuentas corrientes | F3.1 Cuotas | HU02b Actualizar cuotas en bloque | 5 | Must | S5 | CU22 |
| E3 Cobranzas y cuentas corrientes | F3.2 Cobranza | HU07b1 Registrar cobranza | 5 | Must | S4 | CU19 |
| E3 Cobranzas y cuentas corrientes | F3.2 Cobranza | HU07b2 Aplicar cobranza a cuotas | 5 | Must | S4 | CU40 |
| E3 Cobranzas y cuentas corrientes | F3.2 Cobranza | HU07b3 Deshacer aplicación de cobranza | 3 | Should | Reserva | CU40 |
| E3 Cobranzas y cuentas corrientes | F3.2 Cobranza | HU15 Descuentos e intereses a mano | 3 | Should | Reserva | CU20 |
| E3 Cobranzas y cuentas corrientes | F3.3 Cuenta corriente | HU07c1 Consultar cuenta corriente | 3 | Must | S4 | CU23 |
| E3 Cobranzas y cuentas corrientes | F3.3 Cuenta corriente | HU07c2 Crédito o débito manual | 3 | Should | Reserva | CU41 |
| E3 Cobranzas y cuentas corrientes | F3.3 Cuenta corriente | HU07c3 Conceptos adicionales (depósito, inscripción, intereses) | 3 | Should | Reserva | CU18 |
| E4 Caja, impuestos y servicios | F4.1 Caja | HU04a Registrar ingreso o egreso | 3 | Must | S2 | CU24 |
| E4 Caja, impuestos y servicios | F4.1 Caja | HU04b Editar movimiento | 2 | Must | S2 | CU25 |
| E4 Caja, impuestos y servicios | F4.1 Caja | HU04c Anular movimiento | 2 | Must | S2 | CU26 |
| E4 Caja, impuestos y servicios | F4.1 Caja | HU04d Imprimir comprobante | 1 | Should | S3 | CU42 |
| E4 Caja, impuestos y servicios | F4.1 Caja | HU05 Filtrar flujo por cuenta bancaria o efectivo | 3 | Should | S4 | CU27 |
| E4 Caja, impuestos y servicios | F4.2 Impuestos y servicios | HU09a Gestionar impuestos y servicios | 3 | Must | S4 | CU28 |
| E4 Caja, impuestos y servicios | F4.2 Impuestos y servicios | HU09b Cargar impuesto o servicio de un período | 3 | Must | S5 | CU29 |
| E4 Caja, impuestos y servicios | F4.2 Impuestos y servicios | HU09c Registrar pago con unidad de gestión por defecto | 5 | Must | S5 | CU30 |
| E4 Caja, impuestos y servicios | F4.2 Impuestos y servicios | HU09d Lista 'Para pagar' y cuenta corriente del servicio | 3 | Should | S6 | CU31 |
| E5 Informes y reportes | F5.1 Deuda y cuadro mensual | HU03a Cuadro de deuda | 5 | Must | S5 | CU33 |
| E5 Informes y reportes | F5.1 Deuda y cuadro mensual | HU03b Cuadro mensual | 5 | Must | S6 | CU34 |
| E5 Informes y reportes | F5.1 Deuda y cuadro mensual | HU03e Antigüedad de la deuda por residente | 3 | Could | Reserva | CU33 |
| E5 Informes y reportes | F5.2 Ingresos, egresos e intereses | HU03c Listado de ingresos y egresos con Excel | 3 | Must | S6 | CU35 |
| E5 Informes y reportes | F5.2 Ingresos, egresos e intereses | HU18a Resumen de ingresos y egresos | 2 | Should | S6 | CU36 |
| E5 Informes y reportes | F5.2 Ingresos, egresos e intereses | HU18b Listado de movimientos | 2 | Should | Reserva | CU36 |
| E5 Informes y reportes | F5.2 Ingresos, egresos e intereses | HU10 Intereses pagados por servicio | 3 | Should | S6 | CU32 |
| E5 Informes y reportes | F5.3 Reportes de valor agregado | HR01a Ingresos y egresos contra el mismo mes del año anterior | 3 | Could | Reserva | CU34 |
| E5 Informes y reportes | F5.3 Reportes de valor agregado | HR01b Ingresos por concepto y unidad de gestión | 3 | Could | Reserva | CU34 |
| E5 Informes y reportes | F5.3 Reportes de valor agregado | HR01c Gasto por impuesto y servicio | 3 | Could | Reserva | CU29-CU32 |
| E5 Informes y reportes | F5.3 Reportes de valor agregado | HR01d Distribución de residentes por valor de cuota | 2 | Could | Reserva | CU22 |
| E5 Informes y reportes | F5.3 Reportes de valor agregado | HR01e Ocupación por tipo de habitación y género | 3 | Could | Reserva | CU07 |
| E5 Informes y reportes | F5.3 Reportes de valor agregado | HR01f Movimientos anulados | 2 | Could | Reserva | CU26 |
| E5 Informes y reportes | F5.3 Reportes de valor agregado | HR01g Gastos de mantenimiento | 2 | Could | Reserva | CU24, CU27 |

Total 158 pts (ESTIMADO). Must 89 pts (56 %); Should 43; Could 26.
Comprometido en sprints S1–S6: 108 pts. El tope del 60 % de Must se aplica al backlog total; sobre lo comprometido, el Must es 82 % porque todo lo imprescindible está comprometido y la reserva solo tiene Should y Could. **Reserva (no comprometida): 50 pts**, sin ninguna historia Must; se aborda si la velocidad real lo permite o se corta. La reserva y abril son el colchón del plan; el desarrollo termina en marzo.
Relación con el piloto SDD: HU01 (docs/historias/HU01-acceso.md) = HU01a + HU01b + HU01c (8 pts); HU04 (docs/historias/HU04-caja.md) = HU04a + HU04b + HU04c + HU04d (8 pts).
Dependencias clave: HU14 (camas) → HU06b (alta); HU17a/b (catálogos) y HU04a (caja) → HU07b1 (cobranza ingresa a caja); HU06b → HU07a (cuota) → HU07b2 (aplicar); HU09a → HU09b → HU09c; todas las historias de informes dependen de caja y cuotas.

## Sprints

**S1** (comprometido 14 de 18 pts, 78 %, ESTIMADO) – El administrador entra, crea usuarios, asigna permisos y administra habitaciones y camas: HU01a (3), HU01b (2), HU01c (3), HU14a (3), HU14b (3).
**S2** (comprometido 19 de 24 pts, 79 %, ESTIMADO) – La caja registra, edita y anula movimientos con sus catálogos, y se da de alta un residente con cama: HU17a (3), HU17b (2), HU04a (3), HU04b (2), HU04c (2), HU06b (5), HU12a (2).
**S3** (comprometido 19 de 24 pts, 79 %, ESTIMADO) – El residente se gestiona completo (cambio de cama, baja, reserva) y se genera la cuota del mes: HU06d (3), HU11 (3), HU07a (5), HU02a (2), HU04d (1), HU06a1 (3), HU12b (2).
**S4** (comprometido 19 de 24 pts, 79 %, ESTIMADO) – Se cobra y se aplica la cobranza, se ve la cuenta corriente, se filtra el flujo de caja y se gestionan impuestos y servicios: HU07b1 (5), HU07b2 (5), HU07c1 (3), HU09a (3), HU05 (3).
**S5** (comprometido 18 de 24 pts, 75 %, ESTIMADO) – Se cargan y pagan impuestos y servicios, se actualizan cuotas en bloque y se obtiene el cuadro de deuda: HU09b (3), HU09c (5), HU02b (5), HU03a (5).
**S6** (comprometido 19 de 24 pts, 79 %, ESTIMADO) – Cuadro mensual y listado de ingresos y egresos con Excel, lista 'Para pagar' y informes de apoyo: HU03b (5), HU03c (3), HU09d (3), HU10 (3), HU18a (2), HU06c (3).

**Reserva** (50 pts): HU16 (3), HU06a2 (2), HU06a3 (2), HU13a (3), HU13b (3), HU13c (2), HU08 (3), HU15 (3), HU07c2 (3), HU07c3 (3), HU03e (3), HU18b (2), HR01a (3), HR01b (3), HR01c (3), HR01d (2), HR01e (3), HR01f (2), HR01g (2).

## Trazabilidad de los 23 reportes
1 y 2 → HU03a · 3 → HU03b · 4 → HU03c · 5 → HU18a · 6 → HU18b · 7 → HU05 · 8 → HU10 · 9 → HU09d · 10 → HU14b · 11 → HU13a y HU13b · 12 → HU06a3 · 13 → HU02b · 14 → HU07c1 · 15 → HR01g · 16 → HU03e · 17 → HR01a · 18 → HR01b · 19 → HR01e · 20 → HR01d · 21 → HR01c · 22 → HU13c · 23 → HR01f.
ABM: residentes HU06b/HU06d/HU11, usuarios HU01b/HU01c, caja HU04a–c, empleados HU16, unidades de negocio HU12a/b, habitaciones HU14a.

## Criterios de aceptación

### E1 Usuarios, estructura y configuración
**F1.1 Acceso y permisos**
- **HU01a Iniciar sesión** (CU01)
  - Dado un usuario creado, cuando ingresa credenciales correctas, entonces accede a sus módulos permitidos.
  - Dadas credenciales incorrectas, cuando intenta ingresar, entonces ve un error genérico que no dice cuál dato falló (error).
  - Dado un usuario sin permiso sobre un módulo, cuando lo abre, entonces ve 'sin acceso' (borde).
- **HU01b Crear usuarios** (CU02)
  - Dado el Administrador, cuando crea un usuario con nombre nuevo, entonces queda creado sin permisos.
  - Dado un nombre de usuario existente, cuando se crea, entonces se rechaza con mensaje (error).
  - Dado un usuario que no es Administrador, cuando intenta crear usuarios, entonces el backend lo rechaza (error).
- **HU01c Asignar permisos por módulo** (CU03)
  - Dado el Administrador, cuando marca ver y/o modificar por módulo y guarda, entonces los permisos quedan actualizados.
  - Dado un usuario con solo 'ver', cuando intenta modificar, entonces el backend lo rechaza (error).
  - Dado un usuario sin permiso, cuando llama al API del módulo, entonces recibe rechazo aunque no pase por la interfaz (borde).
**F1.2 Residencias, habitaciones y camas**
- **HU12a Crear unidad de negocio** (CU04)
  - Dado el Administrador, cuando crea una residencia o kiosco con nombre y tipo, entonces queda activa en los selectores.
  - Dado un nombre repetido, cuando se guarda, entonces se rechaza (error).
  - Dado un tipo no válido, cuando se guarda, entonces se señala el campo (borde).
- **HU12b Inactivar residencia conservando historial** (CU05)
  - Dada una residencia sin residentes activos, cuando se inactiva, entonces deja de aparecer en Camas y conserva su historial.
  - Dada una residencia con residentes activos, cuando se intenta inactivar, entonces se avisa y no se inactiva (error).
  - Dada una residencia inactiva, cuando se consultan informes históricos, entonces sus datos siguen visibles (borde).
- **HU14a Gestionar habitaciones** (CU06)
  - Dado el Administrador, cuando crea o modifica una habitación y sus características, entonces queda guardada.
  - Dada una habitación cuádruple que pasa a triple, cuando se guarda, entonces la cama sobrante se deshabilita sin perder historial.
  - Dada una cama con residente, cuando se intenta deshabilitar, entonces se rechaza (error).
- **HU14b Consultar camas y disponibilidad** (CU07)
  - Dada una residencia, cuando se consultan camas, entonces se ve disponibilidad según género y tipo de habitación.
  - Dado un período, cuando se consulta, entonces se muestra el porcentaje de ocupación por residencia.
  - Dada una residencia sin camas, cuando se consulta, entonces se muestra el estado vacío (borde).
  - Dado un usuario sin permiso 'ver' en Camas, cuando consulta, entonces se rechaza (error).
**F1.3 Configuración y empleados**
- **HU17a Operaciones y grupos de caja** (CU38)
  - Dado el Administrador, cuando define una operación y su grupo, entonces queda disponible al registrar caja.
  - Dada una operación en uso, cuando se intenta borrar, entonces se rechaza (error).
  - Dado un grupo sin operaciones, cuando se inactiva, entonces deja de ofrecerse (borde).
- **HU17b Monedas y menús** (CU39)
  - Dado el Administrador, cuando agrega una moneda, entonces queda disponible en caja.
  - Dada una moneda en uso, cuando se intenta borrar, entonces se rechaza (error).
  - Dado un menú, cuando se configura, entonces solo muestra los módulos con permiso (borde).
- **HU16 Ficha de empleados** (CU37)
  - Dados los datos de un empleado, cuando se guarda la ficha, entonces se puede consultar y modificar.
  - Dado un empleado repetido, cuando se guarda, entonces se rechaza (error).
  - Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo (borde).
### E2 Residentes y reservas
**F2.1 Ficha del residente**
- **HU06b Alta de residente con cama** (CU11)
  - Dados datos personales y valor de cuota, cuando se da de alta con habitación y cama libres, entonces queda activo y la cama ocupada.
  - Dada una cama ocupada, cuando se intenta asignar, entonces se rechaza (error).
  - Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo (borde).
- **HU06d Modificar ficha y cambiar de cama** (CU12)
  - Dado un residente activo, cuando se modifica su ficha, entonces los cambios quedan guardados.
  - Dado un cambio de cama, cuando se confirma, entonces la cama anterior se libera y la nueva queda ocupada.
  - Dada una cama nueva ocupada, cuando se intenta el cambio, entonces se rechaza (error).
- **HU06c Buscar residentes y registrar observaciones** (CU13, CU15)
  - Dado un texto, cuando se busca, entonces se filtran los residentes.
  - Dadas observaciones del residente, cuando se consulta el cuadro de deuda, entonces aparecen.
  - Dada una búsqueda sin resultados, cuando se ejecuta, entonces se informa (borde).
  - Dado un usuario sin permiso 'ver' en Residentes, cuando busca, entonces se rechaza (error).
- **HU11 Baja de residente** (CU14)
  - Dado un residente activo, cuando se da de baja, entonces pasa a inactivo, libera la cama y conserva el historial.
  - Dado un residente con deuda, cuando se da de baja, entonces se avisa del saldo antes de confirmar (borde).
  - Dado un residente ya inactivo, cuando se intenta dar de baja otra vez, entonces se rechaza (error).
**F2.2 Reservas de camas**
- **HU06a1 Registrar reserva de cama** (CU08)
  - Dada una cama libre, cuando se registra una reserva, entonces queda en la lista de reservas.
  - Dada una cama ya reservada en esas fechas, cuando se reserva otra vez, entonces se rechaza (error).
  - Dada una reserva con seña, cuando se carga, entonces el importe de la seña queda guardado para registrarlo como concepto en la cuenta corriente cuando exista HU07c3 (borde).
- **HU06a2 Reservar para el año siguiente** (CU08)
  - Dado un año siguiente, cuando se registra una reserva, entonces queda asociada a ese año.
  - Dada una fecha pasada, cuando se intenta reservar, entonces se rechaza (error).
  - Dada una reserva de otro año, cuando se consulta la ocupación actual, entonces no la cuenta (borde).
- **HU06a3 Consultar reservas de camas** (CU09)
  - Dado un filtro por residencia y año, cuando se consulta, entonces se listan las reservas.
  - Dado un filtro sin reservas, cuando se consulta, entonces se muestra vacío con mensaje (borde).
  - Dado un usuario sin permiso 'ver' en reservas, cuando consulta, entonces se rechaza (error).
**F2.3 Ocupación**
- **HU13a Ocupación histórica por mes** (CU10)
  - Dado un mes, cuando se consulta, entonces se muestra la ocupación de ese mes.
  - Dado un mes sin datos, cuando se consulta, entonces muestra 'sin datos' y no cero (borde).
  - Dado un mes futuro, cuando se consulta, entonces se rechaza (error).
- **HU13b Comparar con el mismo mes del año anterior** (CU10)
  - Dado un mes, cuando se compara, entonces se ven ambos años lado a lado.
  - Dado un mes sin año anterior, cuando se compara, entonces solo muestra el actual con aviso (borde).
  - Dado un mes inválido, cuando se compara, entonces se rechaza (error).
- **HU13c Camas disponibles para asignar** (CU07, CU08)
  - Dada una residencia, cuando se consulta, entonces se listan las camas libres.
  - Dada una residencia sin camas libres, cuando se consulta, entonces se muestra vacío (borde).
  - Dado un filtro por género y tipo, cuando se aplica, entonces solo muestra las compatibles.
  - Dada una residencia inexistente o inactiva, cuando se consulta, entonces se rechaza (error).
### E3 Cobranzas y cuentas corrientes
**F3.1 Cuotas**
- **HU07a Generar cuota mensual** (CU16)
  - Dado un residente con cama, cuando se genera la cuota del mes, entonces se crea con el valor de su ficha.
  - Dado un residente sin cama, cuando se genera, entonces no se crea cuota (error).
  - Dada una cuota ya generada del mes, cuando se repite, entonces no se duplica (borde).
- **HU08 Concepto de cuota automático** (CU17)
  - Dada una cuota generada, cuando se crea, entonces el concepto se completa solo.
  - Dado un concepto no configurado, cuando se genera, entonces se avisa y se permite editar (error).
  - Dado un período, cuando se genera, entonces el concepto incluye el período (borde).
- **HU02a Actualizar la cuota de un residente** (CU21)
  - Dado un residente, cuando se cambia el valor de su cuota, entonces rige para las cuotas futuras.
  - Dada una cuota ya cobrada, cuando se cambia el valor, entonces no se modifica (borde).
  - Dado un valor menor o igual a cero, cuando se guarda, entonces se rechaza (error).
- **HU02b Actualizar cuotas en bloque** (CU22)
  - Dado un filtro por valor (por ejemplo 300), cuando se confirma subir a 310, entonces todas las cuotas de ese valor se actualizan.
  - Dada una cuota ya cobrada, cuando se confirma, entonces no cambia (borde).
  - Dado un valor inválido (menor o igual a cero), cuando se intenta, entonces se rechaza (error).
  - Dado un filtro por valor, cuando se pide el listado previo (reporte 13), entonces se muestran los residentes activos afectados con su cuota actual antes de confirmar.
**F3.2 Cobranza**
- **HU07b1 Registrar cobranza** (CU19)
  - Dada una cobranza con unidad de gestión, período, concepto, moneda e importe, cuando se registra, entonces ingresa a caja.
  - Dado un importe cero o negativo, cuando se registra, entonces se rechaza (error).
  - Dada una transferencia sin nº de planilla, cuando se registra, entonces se acepta (borde).
- **HU07b2 Aplicar cobranza a cuotas** (CU40)
  - Dada una cobranza, cuando se aplica a cuotas con saldo, entonces el saldo baja.
  - Dado un importe mayor al saldo, cuando se aplica, entonces el excedente queda como crédito y se avisa (borde).
  - Dada una cuota ya pagada, cuando se intenta aplicar, entonces se rechaza (error).
- **HU15 Descuentos e intereses a mano** (CU20)
  - Dado un descuento o interés, cuando se carga a mano, entonces ajusta la cuenta corriente y queda registrado quién y cuándo.
  - Dado un importe vacío, cuando se guarda, entonces se rechaza (error).
  - Dado un interés sobre una cuota pagada, cuando se carga, entonces se acepta como cargo aparte (borde).
**F3.3 Cuenta corriente**
- **HU07c1 Consultar cuenta corriente** (CU23)
  - Dado un residente, cuando se abre su cuenta corriente, entonces se ven cuotas, pagos y saldo.
  - Dado un residente sin movimientos, cuando se abre, entonces muestra saldo cero (borde).
  - Dado un usuario sin permiso 'ver', cuando intenta abrirla, entonces se rechaza (error).
- **HU07c2 Crédito o débito manual** (CU41)
  - Dado un crédito o débito manual, cuando se registra, entonces el saldo cambia.
  - Dado un movimiento sin motivo, cuando se guarda, entonces se rechaza (error).
  - Dado un importe muy grande, cuando se guarda, entonces se acepta con confirmación (borde).
- **HU07c3 Conceptos adicionales (depósito, inscripción, intereses)** (CU18)
  - Dado un concepto adicional, cuando se carga, entonces aparece en la cuenta corriente.
  - Dado un concepto no configurado, cuando se carga, entonces se rechaza (error).
  - Dado un residente inactivo, cuando se carga, entonces se acepta solo si tiene saldo (borde).
### E4 Caja, impuestos y servicios
**F4.1 Caja**
- **HU04a Registrar ingreso o egreso** (CU24)
  - Dados operación, grupo, concepto, fecha e importe válidos, cuando se registra, entonces el movimiento queda registrado.
  - Dado un movimiento no bancario sin nº de planilla, cuando se registra, entonces se rechaza (error).
  - Dado un movimiento por pago bancario sin nº de planilla, cuando se registra, entonces se acepta (borde).
- **HU04b Editar movimiento** (CU25)
  - Dado un movimiento registrado, cuando se corrige un dato y se guarda, entonces queda corregido.
  - Dado un movimiento anulado, cuando se intenta editar, entonces se rechaza (error).
  - Dado un usuario con solo 'ver', cuando intenta editar, entonces el backend lo rechaza (error).
- **HU04c Anular movimiento** (CU26)
  - Dado un movimiento, cuando se anula y confirma, entonces queda en cero con el registro y no se borra.
  - Dado un movimiento ya anulado, cuando se anula otra vez, entonces se rechaza (error).
  - Dado un movimiento anulado, cuando se consultan los totales, entonces no suma (borde).
- **HU04d Imprimir comprobante** (CU42)
  - Dado un movimiento registrado, cuando un usuario con 'ver' elige imprimir, entonces se genera el comprobante.
  - Dado un movimiento anulado, cuando se imprime, entonces el comprobante lo indica (borde).
  - Dado un usuario sin permiso, cuando intenta imprimir, entonces se rechaza (error).
- **HU05 Filtrar flujo por cuenta bancaria o efectivo** (CU27)
  - Dado un rango de fechas, cuando se filtra por cuenta bancaria o efectivo, entonces se ven solo esos movimientos y el total.
  - Dado un rango sin movimientos, cuando se filtra, entonces los totales son cero (borde).
  - Dado un rango invertido, cuando se filtra, entonces se rechaza (error).
**F4.2 Impuestos y servicios**
- **HU09a Gestionar impuestos y servicios** (CU28)
  - Dado el Administrador, cuando agrega un impuesto o servicio con su cuenta corriente, entonces queda disponible.
  - Dado un ítem repetido, cuando se agrega, entonces se rechaza (error).
  - Dado un ítem con movimientos, cuando se intenta borrar, entonces se rechaza (borde).
- **HU09b Cargar impuesto o servicio de un período** (CU29)
  - Dado un impuesto y un período, cuando se carga, entonces aparece en 'Para pagar'.
  - Dado un período ya cargado, cuando se repite, entonces se rechaza (error).
  - Dado un importe cero, cuando se carga, entonces se pide confirmación (borde).
- **HU09c Registrar pago con unidad de gestión por defecto** (CU30)
  - Dado un pago con la unidad por defecto (editable), cuando se registra, entonces sale de 'Para pagar'.
  - Dado un pago mayor al monto, cuando se registra, entonces el excedente se registra como interés (borde).
  - Dado un pago sin unidad de gestión, cuando se registra, entonces se rechaza (error).
- **HU09d Lista 'Para pagar' y cuenta corriente del servicio** (CU31)
  - Dados impuestos pendientes, cuando se abre 'Para pagar', entonces se listan por vencimiento.
  - Dado un servicio, cuando se abre su cuenta corriente, entonces se ven cargas y pagos.
  - Dado un servicio sin movimientos, cuando se abre, entonces muestra saldo cero (borde).
  - Dado un usuario sin permiso 'ver' en Impuestos y servicios, cuando abre 'Para pagar', entonces se rechaza (error).
### E5 Informes y reportes
**F5.1 Deuda y cuadro mensual**
- **HU03a Cuadro de deuda** (CU33)
  - Dada una fecha elegida, cuando se consulta, entonces se ve el detalle de deudores con observaciones.
  - Dado un residente con saldo 0, cuando se consulta, entonces figura como al día (borde).
  - Dada una fecha futura, cuando se consulta, entonces se rechaza (error).
  - Dada una fecha, cuando se consulta el cumplimiento de mensualidades (reporte 2), entonces se ve por residente si pagó la cuota del mes.
- **HU03b Cuadro mensual** (CU34)
  - Dado un mes, cuando se consulta, entonces se ven cuotas, cobros y saldos por residente.
  - Dado un mes sin cuotas, cuando se consulta, entonces vacío con mensaje (borde).
  - Dado un mes inválido, cuando se consulta, entonces se rechaza (error).
- **HU03e Antigüedad de la deuda por residente** (CU33)
  - Dado un residente con deuda, cuando se consulta, entonces se agrupa por antigüedad.
  - Dado un residente sin deuda, cuando se consulta, entonces no aparece (borde).
  - Dado un usuario sin permiso, cuando se consulta, entonces se rechaza (error).
**F5.2 Ingresos, egresos e intereses**
- **HU03c Listado de ingresos y egresos con Excel** (CU35)
  - Dado un rango, cuando se consulta, entonces se ve y se exporta a Excel.
  - Dado un rango muy grande, cuando se exporta, entonces se completa sin cortarse (borde).
  - Dado un rango invertido, cuando se consulta, entonces se rechaza (error).
- **HU18a Resumen de ingresos y egresos** (CU36)
  - Dado un período, cuando se consulta, entonces los totales coinciden con caja.
  - Dado un período sin movimientos, cuando se consulta, entonces totales en cero (borde).
  - Dado un movimiento anulado, cuando se consulta, entonces no suma (borde).
  - Dado un período invertido, cuando se consulta, entonces se rechaza (error).
- **HU18b Listado de movimientos** (CU36)
  - Dado un período, cuando se consulta, entonces se listan los movimientos con su operación.
  - Dado un filtro sin resultados, cuando se consulta, entonces se muestra vacío (borde).
  - Dado un usuario sin permiso 'ver', cuando consulta, entonces se rechaza (error).
- **HU10 Intereses pagados por servicio** (CU32)
  - Dado un período, cuando se consulta, entonces se listan intereses pagados por servicio con total.
  - Dado un período sin intereses, cuando se consulta, entonces total cero (borde).
  - Dado un período inválido, cuando se consulta, entonces se rechaza (error).
**F5.3 Reportes de valor agregado**
- **HR01a Ingresos y egresos contra el mismo mes del año anterior** (CU34)
  - Dado un mes, cuando se consulta, entonces se comparan ambos años.
  - Dado un mes sin año anterior, cuando se consulta, entonces solo el actual con aviso (borde).
  - Dado un mes inválido, cuando se consulta, entonces se rechaza (error).
- **HR01b Ingresos por concepto y unidad de gestión** (CU34)
  - Dado un período, cuando se consulta, entonces se agrupa por concepto y unidad.
  - Dado un período sin ingresos, cuando se consulta, entonces vacío con mensaje (borde).
  - Dado un usuario sin permiso, cuando se consulta, entonces se rechaza (error).
- **HR01c Gasto por impuesto y servicio** (CU29-CU32)
  - Dado un período, cuando se consulta, entonces se ve el gasto por ítem.
  - Dado un ítem sin gasto, cuando se consulta, entonces no aparece (borde).
  - Dado un período inválido, cuando se consulta, entonces se rechaza (error).
- **HR01d Distribución de residentes por valor de cuota** (CU22)
  - Dado un momento, cuando se consulta, entonces se cuenta cuántos residentes hay por valor de cuota.
  - Dado un valor sin residentes, cuando se consulta, entonces no aparece (borde).
  - Dado un usuario sin permiso, cuando se consulta, entonces se rechaza (error).
- **HR01e Ocupación por tipo de habitación y género** (CU07)
  - Dada una residencia, cuando se consulta, entonces se ve la ocupación por tipo y género.
  - Dada una residencia sin camas, cuando se consulta, entonces vacío (borde).
  - Dado un usuario sin permiso, cuando se consulta, entonces se rechaza (error).
- **HR01f Movimientos anulados** (CU26)
  - Dado un período, cuando se consulta, entonces se listan los movimientos anulados con su registro.
  - Dado un período sin anulaciones, cuando se consulta, entonces vacío (borde).
  - Dado un usuario sin permiso, cuando se consulta, entonces se rechaza (error).
- **HR01g Gastos de mantenimiento** (CU24, CU27)
  - Dado un período, cuando se consulta, entonces se listan los gastos de mantenimiento.
  - Dado un período sin gastos, cuando se consulta, entonces vacío (borde).
  - Dado un usuario sin permiso, cuando se consulta, entonces se rechaza (error).

## Pendientes de confirmar (no inventado)
- Puntos, capacidad y asignación a sprints: ESTIMADOS; confirmar con Planning Poker en el Sprint 0.
- Préstamos (solo se ve el botón en el sistema actual) quedó pendiente en el diseño: no hay historia.
- Las historias definitivas salen de la revisión de spec/SDD; este backlog se ajusta a lo que cierre.
- Preguntas abiertas de las specs HU01 y HU04 (concepto de caja, edición de movimientos, comprobante, sesión).
