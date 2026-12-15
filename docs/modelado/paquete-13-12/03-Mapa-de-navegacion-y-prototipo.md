# BORRADOR – Mapa de navegación y prototipo de interfaz
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador. Parte del Borrador-interfaz-de-usuario.md (11 módulos); no está en el documento oficial.
**Concepto:** el mapa de navegación muestra cómo se llega de una pantalla a otra; el prototipo (maqueta de baja fidelidad) muestra qué campos y botones tiene cada pantalla ANTES de programar. Evita que la IA o el equipo inventen pantallas.

## Mapa
Imagen: diagramas/nav-mapa.png (generada). Criterios: menú lateral con un ítem por módulo; los módulos sin permiso no aparecen; en modo "ver" los botones de alta, edición y baja se deshabilitan (Borrador-interfaz-de-usuario, sección 2); nombres y orden de campos del sistema actual (RNF05).

## Pantallas maquetadas (10)
| Pantalla | Imagen | CU / HU | Estado de error mostrado |
|---|---|---|---|
| P-01 Inicio de sesión | diagramas/p01-login.png | CU01 / HU01a | mensaje genérico |
| P-02 Permisos por módulo | diagramas/p02-permisos.png | CU03 / HU01c | — |
| P-03 Alta de residente | diagramas/p03-alta-residente.png | CU11 / HU06b | cama ocupada |
| P-04 Cuenta corriente y aplicar cobranza | diagramas/p04-cobranza.png | CU19, CU40 / HU07b1-b2 | lo aplicado supera la cobranza |
| P-05 Caja con anulación | diagramas/p05-caja.png | CU24-CU27 / HU04c | confirmación de anulación |
| P-06 Reservas de camas | diagramas/p06-reservas.png | CU08-CU09 / HU06a1 | cama ocupada o reservada |
| P-07 Para pagar y registrar pago | diagramas/p07-para-pagar.png | CU30-CU31 / HU09c-d | excedente como interés |
| P-08 Cuadro de deuda | diagramas/p08-cuadro-de-deuda.png | CU33 / HU03a | fecha futura |
| P-09 Historial de acciones | diagramas/p09-historial.png | HU19 | solo lectura |
| P-10 Residencias (inactivar) | diagramas/p10-residencias.png | CU04-CU05 / HU12a-b | confirmación y cartel verde de acción realizada |

## Evaluación heurística rápida (Nielsen) de los prototipos
| Heurística | Hallazgo | Severidad (0-4) | Corrección propuesta |
|---|---|---|---|
| Prevención de errores | P-05: anular es irreversible y estaba a un clic | 3 | Ventana de confirmación que explica "queda en cero con registro" (ya maquetada) |
| Visibilidad del estado | P-04: no se ve cuánto de la cobranza queda sin aplicar | 2 | Mostrar "Pendiente de aplicar: 200,00" y recalcular al tipear |
| Ayuda a reconocer errores | P-03: error general en vez de al lado del campo | 2 | Mensaje junto al campo Cama, con camas libres sugeridas |
| Consistencia | Mismo orden de campos que el sistema actual | 1 | Verificar contra capturas del Relevamiento antes de implementar |
Las severidades son estimación del equipo de modelado, no mediciones con usuarios. Con un único usuario (Administrador) no hay prueba de usabilidad posible hoy: queda pendiente para la Sprint Review.

## Pendiente
Maquetas de las pantallas restantes se hacen al especificar cada historia. No se definió paleta ni logo en la interfaz (hay propuestas de color en Rupi-colores, sin decisión).

## Regla general de la interfaz (decidida por Ramiro 13/12)
Toda acción que agrega, quita, reemplaza, edita, anula o inactiva datos muestra un cartel con lo realizado (por ejemplo "Se anuló el movimiento del 05/03"); los errores usan el mismo cartel en rojo. Antes de acciones irreversibles se mantiene la confirmación previa. El mapa agrega "Historial de acciones" (solo Administrador). Las listas de camas muestran solo las libres, con camas elegidas por lista encadenada Residencia, Habitación, Cama (propuesta). Las residencias funcionan como sucursales: cada una con sus habitaciones, caja e impuestos, y un selector de residencia o "todas".

## Pantallas agregadas el 13/12 (maquetas de texto, baja fidelidad)
Mismas reglas de interfaz: cartel tras cada acción, confirmación antes de lo irreversible, modo "ver" con botones deshabilitados. Datos de ejemplo inventados.

**P-11 Configuración (CU38-CU39 / HU17a-b)** · módulo configuracion
```
Configuración   [Operaciones de caja] [Grupos] [Monedas] [Cuentas bancarias]
Operaciones:  Grupo [Cobranzas v]  Nombre [__________]  [x] Es efectivo  [ Agregar ]
  Cobranza cuota | Cobranzas | efectivo | Activa | [Editar] [Inactivar]
  (Eliminar solo si no tiene movimientos; si no: "Está en uso: solo se puede inactivar")
Monedas:  Código [___] (3 letras)  Nombre [______]  [ Agregar ]   ARS | Peso
Cartel verde tras cada acción: "Se agregó la moneda ARS"
```
**P-12 Ficha de empleados (CU37 / HU16)** · módulo empleados
```
Empleados   [ Nuevo ]                       Buscar [________]
 Apellido | Nombre | Documento | Teléfono | Cargo | Estado | [Editar] [Inactivar]
Ficha:  Nombre* [____]  Apellido* [____]  Documento [____]  Teléfono [____]  Cargo [____]
        [ Guardar ] [ Cancelar ]     * obligatorio: el error se muestra junto al campo
Errores: "Ya existe un empleado con ese DNI" (cartel rojo)
```
Alcance: sin sueldos ni asistencia (quedan fuera, ver HU16). Pendiente: PNG de estas dos pantallas con el mismo estilo de P-01 a P-10 y evaluación heurística.
