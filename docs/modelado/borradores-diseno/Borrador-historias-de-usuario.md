# BORRADOR - Historias de usuario con orden de prioridad

Estado: borrador, no está en el documento oficial. Criterio de prioridad: el del propio documento (procedimientos y problemas con prioridad Alta, Media o Baja según la tabla de priorización). Dentro de una misma prioridad, se ordena por dependencia técnica y por valor para el administrador. Cada historia remite a casos de uso (CU) y fuente. "Administrador" es el usuario con acceso total; el "usuario con permisos" usa solo los módulos asignados.

| Orden | HU | Historia | Prioridad | CU | Fuente |
|---|---|---|---|---|---|
| 0 | HU01 | Como administrador, quiero iniciar sesión y crear usuarios con permisos de ver y modificar por módulo, para controlar quién accede a qué. | Habilitadora (se hace primero) | CU01-CU03 | Alcance ampliado; E3 P1 |
| 1 | HU02 | Como administrador, quiero filtrar los residentes por valor de cuota y actualizar de una vez todas las cuotas de ese valor (por ejemplo de 300 a 310), para no cargarlas una por una. | Alta | CU21-CU22 | Problema 6; Proc. 3; E3 P3 |
| 2 | HU03 | Como administrador, quiero obtener el cuadro de deuda, el cuadro mensual y el listado de ingresos y egresos sin trabajar en planillas aparte, para tener informes confiables. | Alta | CU33-CU36 | Problema 5; Proc. 6; E3 P4 |
| 3 | HU04 | Como administrador, quiero registrar ingresos y egresos de caja (incluidos gastos de mantenimiento), editarlos, anularlos e imprimir el comprobante, para llevar la caja al día. | Alta | CU24-CU26, CU42 | Proc. 4; E2 P1-P3 y P10; E3 P7 |
| 4 | HU05 | Como administrador, quiero filtrar el flujo de dinero por cuenta bancaria o efectivo, para saber dónde está el dinero. | Alta | CU27 | Alcance ampliado; E3 P6 y P9 |
| 5 | HU06 | Como administrador, quiero registrar la reserva de una cama y el alta del residente con su ficha, habitación y cama, para ordenar el ingreso. | Alta | CU08-CU09, CU11-CU13, CU15 | Proc. 1; E1; E3 P14 |
| 6 | HU07 | Como administrador, quiero generar la cuota mensual y registrar la cobranza, aplicarla a las cuotas y ver la cuenta corriente del residente, para saber qué debe cada uno. | Alta | CU16, CU18-CU20, CU23, CU40-CU41 | Proc. 2; documento del administrador (Residentes) |
| 7 | HU08 | Como administrador, quiero que los conceptos de la cuota se carguen automáticamente además del importe, para evitar cargas a mano. | Media | CU17 | Problema 2 |
| 8 | HU09 | Como administrador, quiero cargar el impuesto o servicio de un período, registrar su pago con la unidad de gestión por defecto y ver la lista "Para pagar", para no olvidar pagos. | Media | CU28-CU31 | Proc. 5; E3 P5; Problema 4 |
| 9 | HU10 | Como administrador, quiero ver el reporte de intereses pagados por servicio en un período, para conocer el costo de los atrasos. | Media | CU32 | Problema 3; E3 P11 |
| 10 | HU11 | Como administrador, quiero dar de baja a un residente liberando la cama y conservando su historial, para que la ocupación sea correcta. | Media | CU14 | Proc. 7; E2 P5 |
| 11 | HU12 | Como administrador, quiero inactivar una residencia sin perder su historial y crear unidades de negocio nuevas, para que las cerradas no aparezcan en Camas. | Media | CU04-CU05 | Problema 1; E3 P9 y P12 |
| 12 | HU13 | Como administrador, quiero consultar la ocupación histórica y compararla con el mismo mes del año anterior, para decidir con datos. | Media | CU10 | Alcance ampliado; E3 P20; Problema 8 |
| 13 | HU14 | Como administrador, quiero consultar camas, disponibilidad y porcentaje de ocupación por residencia, y gestionar habitaciones, para ubicar a los residentes. | Media | CU06-CU07 | documento del administrador (Camas, Habitaciones); E2 P7 |
| 14 | HU15 | Como administrador, quiero registrar descuentos e intereses a mano en la cuenta corriente, para ajustar casos especiales. | Media | CU20 | E3 P2 |
| 15 | HU16 | Como administrador, quiero mantener la ficha de empleados, para tener sus datos en el sistema. | Baja | CU37 | Alcance ampliado; E3 P9 |
| 16 | HU17 | Como administrador, quiero configurar operaciones y grupos de caja, monedas y menús, para adaptar el sistema sin ayuda técnica. | Baja | CU38-CU39 | E3 P9 |
| 17 | HU18 | Como administrador, quiero consultar reservas de camas y resúmenes de ingresos y egresos, para tener vistas rápidas. | Baja | CU09, CU36 | documento del administrador; E3 P9 |

## Observaciones
- La HU01 no entra en la comparación de prioridad porque todo lo demás depende de ella.
- Las historias de prioridad Alta (HU02 a HU07) corresponden a los procedimientos 1, 2, 3, 4 y 6 y a los problemas 5 y 6, los únicos con prioridad Alta en la tabla de priorización.
- Cada historia se parte en tareas en el Product Backlog al empezar Scrum; el orden de arriba es la propuesta para el Product Owner.
