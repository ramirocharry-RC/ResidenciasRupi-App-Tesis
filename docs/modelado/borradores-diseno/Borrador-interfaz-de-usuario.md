# BORRADOR - Interfaz de usuario (Etapa 5: Diseño, plan filas 44 y 45)

Estado: borrador, no está en el documento oficial. Describe pantallas y navegación a nivel conceptual (sin diseño gráfico). Cada pantalla remite a casos de uso (CU) y mantiene el flujo del sistema actual (Relevamiento del sistema actual).

## 1. Usuarios de la interfaz
- Administrador / gerente (acceso total): ve todos los módulos y además Usuarios y permisos. Es quien usa el sistema hoy (Entrevista Nº 2 y Nº 3).
- Usuario con permisos: ve solo los módulos que el Administrador le asignó; en cada uno puede solo ver o también modificar.

## 2. Estructura general
1. Pantalla de inicio de sesión (CU01).
2. Menú principal lateral con un ítem por módulo; los módulos sin permiso no aparecen. Los módulos en modo "ver" muestran los botones de alta, edición y baja deshabilitados.
3. Barra superior: residencia o "todas", usuario conectado y cerrar sesión.
4. Cada módulo: listado con filtros -> ficha o formulario -> confirmación.

## 3. Pantallas por módulo
| Módulo | Pantallas | CU |
|---|---|---|
| Usuarios | Lista de usuarios; formulario de usuario; matriz de permisos (módulo x ver / modificar) | CU02, CU03 |
| Residencias | Lista de residencias y unidades de negocio; alta; botón Inactivar (conserva historial) | CU04, CU05 |
| Habitaciones y camas | Tablero de camas por residencia (ocupadas, libres, % de ocupación) con detalle por habitación y residente; ficha de habitación | CU06, CU07 |
| Reservas y ocupación | Lista y alta de reservas (incluye año siguiente); consulta de ocupación histórica con comparación mes contra mismo mes del año anterior | CU08-CU10 |
| Residentes | Búsqueda con filtros; ficha (datos, cuota, observaciones y detalles); asignar o cambiar cama; baja | CU11-CU15 |
| Cuentas corrientes y cuotas | Cuenta corriente del residente con botones Cobranza, Aplicar cobranza, Crédito/Débito; panel "Actualización de cuotas" (filtro por precio y botón) | CU16-CU23, CU40, CU41 |
| Caja | Lista de movimientos con filtros (efectivo / cuenta bancaria); alta de ingreso o egreso; editar; anular; imprimir comprobante | CU24-CU27, CU42 |
| Impuestos y servicios | Lista "Para pagar"; cuenta corriente por ítem; carga de período; registro de pago con unidad de gestión por defecto; reporte de intereses pagados | CU28-CU32 |
| Informes | Cuadro de deuda; cuadro mensual; listado de ingresos y egresos (exportar a Excel); resumen y listado de movimientos | CU33-CU36 |
| Empleados | Lista y ficha de empleado | CU37 |
| Configuración | Operaciones y grupos de caja; monedas; menús | CU38, CU39 |

## 4. Criterios de la interfaz
- Mismo orden de campos y nombres que el sistema actual, para no cambiar el flujo del usuario (RNF05).
- Campos obligatorios marcados; el nº de planilla no se exige si el pago fue bancario (Relevamiento, Caja).
- Mensaje de confirmación antes de anular, inactivar o actualizar cuotas en bloque.
- Aplicar a nivel de maqueta: las pantallas se detallarán en Scrum (Implementación).

## 5. Plan filas 44 y 45
Propuesta: fila 44 "interfaz de usuario para el gerente/Administrador" y fila 45 "interfaz para usuarios con permisos" (reformulada).
