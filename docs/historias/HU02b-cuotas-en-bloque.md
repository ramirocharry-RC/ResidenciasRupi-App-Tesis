# HU02b · Actualizar cuotas en bloque

| Campo | Valor |
|---|---|
| Épica | E4 Cuentas corrientes y cuotas |
| Casos de uso | CU22 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU02b) |
| Módulo y permiso | `cuotas`: el listado previo pide ver; actualizar, modificar |
| Estado | Backend hecho con tests (`CuotasEnBloqueTests`); la pantalla va en otro PR |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dado un filtro por valor (por ejemplo 300), cuando se confirma subir a 310, entonces todas las cuotas de ese valor se actualizan.
- CA2 [borde]: Dada una cuota ya cobrada, cuando se confirma, entonces no cambia.
- CA3 [error]: Dado un valor inválido (menor o igual a cero), cuando se intenta, entonces se rechaza.
- CA4 [normal]: Dado un filtro por valor, cuando se pide el listado previo (reporte 13), entonces se muestran los residentes activos afectados con su cuota actual antes de confirmar.
- CA5 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.

## Cómo quedó
- `GET /api/residents/fee-bulk-update/preview?currentAmount=300` (pagina, tamano): residentes **activos** con esa cuota en la ficha (`id`, `residentName` «Apellido, Nombre», `monthlyFeeAmount`), ordenados sin tildes. `currentAmount` obligatorio, 0 o más, hasta 2 decimales (400 si no).
- `POST /api/residents/fee-bulk-update` con `{ currentAmount, newAmount, expectedCount }`:
  - `newAmount` mayor a 0, hasta 2 decimales y distinto del actual (CA3, 400 con el campo `newAmount`).
  - `expectedCount` es la confirmación: la cantidad que se vio en el listado previo. Falta → 400. Si la lista cambió (otra cantidad) → 409 «La lista cambió…» y no se actualiza nada. Sin residentes con ese valor → 409.
  - Cambia `monthly_fee_amount` de la ficha de todos los activos con el valor actual, en una transacción con un bloqueo para todo el lote (dos lotes simultáneos: uno aplica y el otro recibe 409).
  - Cartel: «Se actualizó la cuota de N residentes de $ 300,00 a $ 310,00. Rige para las cuotas que se generen desde ahora» (CA5).
  - Historial: una fila `modificar` en `audit_log` por residente, con la residencia de su cama, `antes` y `despues` y `lote: true`.
- **Interpretación (Deducido de HU02a):** como en HU02a, solo cambia el valor de la ficha; las cuotas ya generadas, pendientes o cobradas, conservan su importe (CA2) y el valor nuevo rige para las que se generen después (HU07a). Los residentes inactivos no se tocan.

## Fuera de esta historia
Aumento por porcentaje (la spec lo excluye) y recalcular cuotas ya generadas.

## Pregunta abierta
- El valor nuevo debe ser mayor a 0 (CA3), pero el alta y la edición de un residente aceptan 0 (ver HU02a). Se resuelve junto con esa pregunta.
