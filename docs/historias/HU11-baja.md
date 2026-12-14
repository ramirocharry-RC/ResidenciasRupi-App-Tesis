# HU11 · Baja de residente

| Campo | Valor |
|---|---|
| Épica | E2 Residentes y reservas |
| Casos de uso | CU14 |
| Spec | [Spec-E2-Residentes-y-reservas.md](../specs/Spec-E2-Residentes-y-reservas.md) (HU11) |
| Módulo y permiso | `residentes`, modificar |
| Estado | Backend hecho con tests (`BajaResidenteTests`); sin pantalla: todavía no hay lista ni ficha de residentes (HU06c) donde poner el botón |

## Cómo quedó
- `POST /api/residents/{id}/deactivate`. El residente pasa a inactivo y su asignación vigente se cierra con la fecha de hoy (hora de Córdoba): la cama queda libre y se puede asignar a otra persona. No se borra nada: ficha, asignaciones viejas y cuotas se conservan.
- Con cuotas pendientes responde **409** con `requiereConfirmacion: true`, el `saldo` y el mensaje con el importe; la baja se confirma repitiendo el pedido con `{ "confirmarDeuda": true }`. La baja no perdona la deuda. *Estimado:* el saldo es la suma de las cuotas pendientes de `monthly_fees`; la cuenta corriente completa es HU07c.
- Residente ya inactivo: 409 («ya está inactivo»). Inexistente: 404. Sin permiso: 403. Dos bajas simultáneas: una sola se aplica (bloqueo de la fila del residente).
- Si la asignación empieza en el futuro, termina el mismo día que empieza (la base exige fin >= inicio).
- Una fila en `audit_log` (`inactivar`, con la residencia de la cama y el detalle `{"antes":{"is_active":true},"despues":{"is_active":false},"saldo":…,"cama":…}`, la convención que lee HU19) y el cartel con el `mensaje`.

## Fuera de esta historia
Devolución de depósito. La pantalla (botón «Dar de baja» con el aviso del saldo) va cuando exista la ficha de residentes (HU06c).

## Anotado para después
- HU07c: el saldo de la baja suma las cuotas pendientes y no descuenta pagos parciales aplicados; cuando exista la cuenta corriente completa, el aviso debe usar ese saldo.
- **Pregunta abierta para Ramiro:** las reservas del año siguiente de un residente dado de baja siguen vivas (la baja no las toca). ¿Deben anularse o liberarse con la baja? No se resolvió: queda sin cambios hasta la respuesta.
