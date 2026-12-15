# HU11 · Baja de residente

| Campo | Valor |
|---|---|
| Épica | E2 Residentes y reservas |
| Casos de uso | CU14 |
| Spec | [Spec-E2-Residentes-y-reservas.md](../specs/Spec-E2-Residentes-y-reservas.md) (HU11) |
| Módulo y permiso | `residentes`, modificar |
| Estado | Backend y pantalla hechos con tests (`BajaResidenteTests`, `lista-residentes.spec.ts`, e2e `residentes.e2e.ts`) |

## Cómo quedó
- `POST /api/residents/{id}/deactivate`. El residente pasa a inactivo y su asignación vigente se cierra con la fecha de hoy (hora de Córdoba): la cama queda libre y se puede asignar a otra persona. No se borra nada: ficha, asignaciones viejas y cuotas se conservan.
- Con cuotas pendientes responde **409** con `requiereConfirmacion: true`, el `saldo` y el mensaje con el importe; la baja se confirma repitiendo el pedido con `{ "confirmarDeuda": true }`. La baja no perdona la deuda. *Estimado:* el saldo es la suma de las cuotas pendientes de `monthly_fees`; la cuenta corriente completa es HU07c.
- **Con una reserva vigente no se puede dar de baja** (decisión de Ramiro, 14/12: «si tiene reservas no se puede dar de baja»): 409 con el año y la cama de la reserva, sin pedir confirmación y sin cancelar nada. Se evalúa antes que el aviso de deuda. *Interpretación:* «vigente» es una reserva con año >= año en curso (hora de Córdoba); las de años pasados son historial y no bloquean. Para dar de baja hay que resolver antes la reserva (hoy no hay cancelación de reservas; queda fuera de esta historia).
- Residente ya inactivo: 409 («ya está inactivo»). Inexistente: 404. Sin permiso: 403. Dos bajas simultáneas: una sola se aplica (bloqueo de la fila del residente).
- Si la asignación empieza en el futuro, termina el mismo día que empieza (la base exige fin >= inicio).
- Una fila en `audit_log` (`inactivar`, con la residencia de la cama y el detalle `{"antes":{"is_active":true},"despues":{"is_active":false},"saldo":…,"cama":…}`, la convención que lee HU19) y el cartel con el `mensaje`.

## Pantalla
En `/residentes`, cada residente activo (con permiso de modificar) tiene «Dar de baja». Abre un panel que pide confirmar («Confirmar baja» / «Cancelar») antes de enviar nada. Con cuotas pendientes el backend pide confirmar la deuda: el panel muestra el aviso con el saldo y ofrece «Dar de baja igual» (repite con `confirmarDeuda`). Otros rechazos (reserva vigente, ya inactivo) salen en cartel rojo. Tras cualquier respuesta se vuelve a pedir la lista; un solo pedido a la vez (doble clic no duplica). La búsqueda o cambiar de página cierra el panel.

## Fuera de esta historia
Devolución de depósito.

## Anotado para después
- HU07c: el saldo de la baja suma las cuotas pendientes y no descuenta pagos parciales aplicados; cuando exista la cuenta corriente completa, el aviso debe usar ese saldo.
- Cerrada con la decisión del 14/12 (ver arriba): la reserva vigente bloquea la baja. Queda pendiente, sin historia, cómo se cancela una reserva para poder dar de baja a ese residente.
