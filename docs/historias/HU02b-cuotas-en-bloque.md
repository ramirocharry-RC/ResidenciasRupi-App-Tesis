# HU02b · Actualizar cuotas en bloque

| Campo | Valor |
|---|---|
| Épica | E4 Cuentas corrientes y cuotas |
| Casos de uso | CU22 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU02b) |
| Módulo y permiso | `cuotas`: el listado previo pide ver; actualizar, modificar |
| Estado | Backend y pantalla hechos con tests (`CuotasEnBloqueTests`, `actualizar-cuotas.spec.ts`, e2e); por período desde el 18/12 |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dado un filtro por valor (por ejemplo 300) y un mes elegido, cuando se confirma subir a 310, entonces se actualizan la ficha de esos residentes y sus cuotas pendientes de ese mes (decidido 18/12).
- CA2 [borde]: Dada una cuota ya cobrada, o de otro mes, cuando se confirma, entonces no cambia. Si una cuota del mes tiene cobranza aplicada por más que el valor nuevo, se rechaza todo y no cambia nada.
- CA3 [error]: Dado un valor inválido (menor o igual a cero), cuando se intenta, entonces se rechaza.
- CA4 [normal]: Dado un filtro por valor, cuando se pide el listado previo (reporte 13), entonces se muestran los residentes activos afectados con su cuota actual antes de confirmar.
- CA5 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.

## Cómo quedó
- `GET /api/residents/fee-bulk-update/preview?currentAmount=300&period=2027-03-01` (pagina, tamano; `period` opcional: si viene, la respuesta trae `cuotasPendientes`, cuántas cuotas pendientes de ese mes con el importe actual se actualizarían): residentes **activos** con esa cuota en la ficha (`id`, `residentName` «Apellido, Nombre», `monthlyFeeAmount`), ordenados sin tildes. `currentAmount` obligatorio, mayor a 0 (la cuota no puede ser 0, decidido 18/12), hasta 2 decimales (400 si no).
- `POST /api/residents/fee-bulk-update` con `{ currentAmount, newAmount, expectedIds, period }` (`period` obligatorio, aaaa-mm-dd de cualquier día del mes, años 2000 a 2100; 400 con el campo `period` si falta o no es válido):
  - `newAmount` mayor a 0, hasta 2 decimales y distinto del actual (CA3, 400 con el campo `newAmount`).
  - `expectedIds` es la confirmación por identidad: los ids del listado previo (el `GET .../preview` devuelve `ids` con todos los del conjunto, aunque la lista esté paginada). Falta → 400. Si, bajo el bloqueo, el conjunto de residentes activos con ese valor no es exactamente ese (aunque la cantidad coincida) → 409 «La lista cambió…» y no se actualiza nada. Sin residentes con ese valor → 409.
  - Cambia `monthly_fee_amount` de la ficha de todos los activos con el valor actual, en una transacción con un bloqueo para todo el lote (dos lotes simultáneos: uno aplica y el otro recibe 409).
  - También cambian las cuotas `cuota` **pendientes** de ese mes de esos residentes que tienen el **importe actual** (`cuotasActualizadas`). No cambian las pagadas, las de otros meses ni las que tienen otro importe (editadas, o generadas antes de un cambio de la ficha). Si el mes no tiene cuotas generadas, solo cambia la ficha.
  - Si una cuota del mes tiene cobranza aplicada (`payment_applications`) por más que el valor nuevo → 409 «No se actualizó nada…» y no cambia nada. Si lo aplicado es igual al valor nuevo, la cuota queda `pagada`.
  - Cartel: «Se actualizó la cuota de N residentes de $ 300,00 a $ 310,00 y M cuotas pendientes de 03/2027. Rige también para las cuotas que se generen desde ahora» (CA5).
  - Historial: una fila `modificar` en `audit_log` por residente (con la residencia de su cama, `antes`, `despues` y `lote: true`) y otra por cada cuota cambiada (`monthly_fees`, con monto y estado antes y después).
- Cambia el valor de la ficha y las cuotas pendientes del mes elegido (decidido 18/12). Los residentes inactivos no se tocan.

## Fuera de esta historia
Aumento por porcentaje (la spec lo excluye).

## Preguntas abiertas
Ninguna. Cerradas el 18/12: la cuota no puede ser 0 y la actualización alcanza la ficha y las cuotas pendientes del mes elegido.

## Pantalla (agregado 15/12)
- Ruta `/cuotas/actualizar` (módulo cuotas, permiso modificar), con un enlace «Actualizar cuotas en bloque» en la pantalla de Cuotas para quien puede modificar.
- Se escribe la cuota actual y «Ver residentes» muestra la cantidad y la lista (paginada). Cambiar la cuota actual descarta el listado.
- Cuota nueva: mayor a 0, hasta 2 decimales, distinta de la actual. «Actualizar» pide una confirmación explícita («¿Actualizar la cuota de N residentes de $ X a $ Y?») y recién «Confirmar» envía el POST con los ids del listado previo.
- Ante un 409 (la lista cambió) se muestra el mensaje y se vuelve a cargar el listado; no se reintenta solo.
- Tests: `actualizar-cuotas.spec.ts` y `e2e/cuotas-bloque.e2e.ts`.
- Desde el 18/12 pide el mes y el año del período (por defecto el mes actual en Córdoba); cambiarlos descarta el listado visto y la confirmación dice cuántas cuotas pendientes de ese mes se actualizan.
