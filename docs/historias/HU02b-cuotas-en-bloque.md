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
- `GET /api/residents/fee-bulk-update/preview?currentAmount=300` (pagina, tamano): residentes **activos** con esa cuota en la ficha (`id`, `residentName` «Apellido, Nombre», `monthlyFeeAmount`), ordenados sin tildes. `currentAmount` obligatorio, mayor a 0 (la cuota no puede ser 0, decidido 18/12), hasta 2 decimales (400 si no).
- `POST /api/residents/fee-bulk-update` con `{ currentAmount, newAmount, expectedIds }`:
  - `newAmount` mayor a 0, hasta 2 decimales y distinto del actual (CA3, 400 con el campo `newAmount`).
  - `expectedIds` es la confirmación por identidad: los ids del listado previo (el `GET .../preview` devuelve `ids` con todos los del conjunto, aunque la lista esté paginada). Falta → 400. Si, bajo el bloqueo, el conjunto de residentes activos con ese valor no es exactamente ese (aunque la cantidad coincida) → 409 «La lista cambió…» y no se actualiza nada. Sin residentes con ese valor → 409.
  - Cambia `monthly_fee_amount` de la ficha de todos los activos con el valor actual, en una transacción con un bloqueo para todo el lote (dos lotes simultáneos: uno aplica y el otro recibe 409).
  - Cartel: «Se actualizó la cuota de N residentes de $ 300,00 a $ 310,00. Rige para las cuotas que se generen desde ahora» (CA5).
  - Historial: una fila `modificar` en `audit_log` por residente, con la residencia de su cama, `antes` y `despues` y `lote: true`.
- Esta historia cambia el valor de la ficha (hace falta en cualquier lectura de la regla). Si además se actualizan las cuotas ya generadas y pendientes de ese valor, es una pregunta abierta (ver abajo). Los residentes inactivos no se tocan.

## Fuera de esta historia
Aumento por porcentaje (la spec lo excluye).

## Pregunta abierta
- El valor nuevo debe ser mayor a 0 (CA3), pero el alta y la edición de un residente aceptan 0 (ver HU02a). Se resuelve junto con esa pregunta.
- ¿Las cuotas ya generadas y pendientes de ese valor también suben? CA1 dice «todas las cuotas de ese valor se actualizan», CA2 excluye solo la cuota ya cobrada, y CU22 y RF10 dicen «todas las cuotas de ese valor»: sugiere que sí. Hoy el código solo actualiza la ficha. Si se decide actualizar también las pendientes, va en un PR aparte. Decide el negocio.

## Pantalla (agregado 15/12)
- Ruta `/cuotas/actualizar` (módulo cuotas, permiso modificar), con un enlace «Actualizar cuotas en bloque» en la pantalla de Cuotas para quien puede modificar.
- Se escribe la cuota actual y «Ver residentes» muestra la cantidad y la lista (paginada). Cambiar la cuota actual descarta el listado.
- Cuota nueva: mayor a 0, hasta 2 decimales, distinta de la actual. «Actualizar» pide una confirmación explícita («¿Actualizar la cuota de N residentes de $ X a $ Y?») y recién «Confirmar» envía el POST con los ids del listado previo.
- Ante un 409 (la lista cambió) se muestra el mensaje y se vuelve a cargar el listado; no se reintenta solo.
- Tests: `actualizar-cuotas.spec.ts` y `e2e/cuotas-bloque.e2e.ts`.
