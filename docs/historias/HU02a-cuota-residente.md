# HU02a · Actualizar la cuota de un residente

| Campo | Valor |
|---|---|
| Épica | E4 Cuentas corrientes y cuotas |
| Casos de uso | CU21 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU02a) |
| Módulo y permiso | `residentes`, modificar |
| Estado | Cubierta por la ficha (HU06d): sin endpoint propio. Tests en `CuotaDelResidenteTests` |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dado un residente, cuando se cambia el valor de su cuota, entonces rige para las cuotas futuras.
- CA2 [borde]: Dada una cuota ya cobrada, cuando se cambia el valor, entonces no se modifica.
- CA3 [error]: Dado un valor menor o igual a cero, cuando se guarda, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que edita datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.

## Cómo quedó
- El valor de la cuota se cambia en la ficha del residente: `PUT /api/residents/{id}` (campo `monthlyFeeAmount`), pantalla «Editar» de `/residentes`. No se agregó el endpoint `PUT /api/residents/{id}/fee` que proponía la spec: sería una segunda puerta al mismo dato.
- CA1 y CA2: el importe de una cuota se copia de la ficha al generarla (HU07a) y después no se toca; cambiar la ficha no recalcula cuotas ya generadas, pendientes ni cobradas. La generación siguiente usa el valor nuevo.
- CA3: un valor menor o igual a cero se rechaza (400, campo `monthlyFeeAmount`, sin cambios).
- CA4: cartel «Se modificó la ficha de …» y fila en `audit_log` con el antes y el después.

## Cuota igual a cero (cerrada, decidido 18/12)
La cuota mensual del residente no puede valer 0: tiene que ser mayor a 0 en el alta, la edición, el listado previo de HU02b, la generación de cuotas y el esquema (`ck_resident_fee_pos`, migración `003-cuota-del-residente-mayor-a-cero.sql`). Una base con residentes de cuota 0 no arranca hasta cargarles su valor: la migración corta con un mensaje claro y no los corrige en silencio.

## Fuera de esta historia
Actualizar cuotas en bloque (HU02b) y recalcular cuotas ya generadas.
