# HU07b2 · Aplicar cobranza a cuotas

| Campo | Valor |
|---|---|
| Épica | E3 Cobranzas y cuentas corrientes |
| Casos de uso | CU40 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU07b2) |
| Módulo y permiso | `cuotas`, modificar |
| Estado | Backend (`CobranzaAplicarTests`) y pantalla hechos |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dada una cobranza, cuando se aplica a cuotas con saldo, entonces el saldo baja.
- CA2 [borde]: Dado un importe mayor al saldo, cuando se aplica, entonces el excedente queda como crédito y se avisa.
- CA3 [error]: Dada una cuota ya pagada, cuando se intenta aplicar, entonces se rechaza.
- CA4 [normal, agregado]: Cuando se completa, se muestra el cartel y se guarda un registro en el historial.

## Qué hace
- `POST /api/collections/{id}/apply` con `{ applications: [{ monthlyFeeId, amount }] }` (hasta 100, sin cuotas repetidas, importes mayores a 0 con 2 decimales).
- Una transacción con bloqueo del movimiento y de las cuotas. Aplica a cada cuota como máximo su saldo; el resto queda sin aplicar, a favor del residente, y se avisa (`aplicado`, `sinAplicar`, `aviso`, `mensaje`, `detalle`).
- Una cuota que llega a saldo 0 pasa a `pagada`. No crea asientos de cuenta corriente (el pago ya se asentó en HU07b1).
- Rechaza: cobranza inexistente (404), anulada o que no es una cobranza de residente (409), cuota inexistente o de otro residente (400), cuota ya pagada o ya aplicada por esta cobranza (409), cobranza ya aplicada del todo o suma **aplicable** mayor a lo que le queda (409).
- Historial: una fila `crear` sobre `payment_applications` con las aplicaciones.
- Caja: no se puede anular una cobranza con importes aplicados (409 «La cobranza tiene importes aplicados a cuotas: no se puede anular») ni editarla a un importe menor que lo aplicado (409).

## No incluye
Aplicación automática y deshacer una aplicación (historia nueva en el backlog).

## Preguntas abiertas
Ninguna nueva.

## Pantalla (agregado 15/12)
- Ruta `/cuotas/aplicar/:id` (`:id` es el movimiento de la cobranza; módulo cuotas, permiso modificar). Al registrar una cobranza (HU07b1) se pasa directo a esta pantalla; «Dejar sin aplicar» vuelve a Cuotas y la cobranza queda a favor del residente.
- `GET /api/collections/{id}/apply` (cuotas, ver) trae la cobranza (importe, aplicado, restante) y las cuotas pendientes del residente con su **saldo** (importe menos lo aplicado de cualquier cobranza), no solo el importe. No ofrece cuotas pagadas ni sin saldo (importe 0).
- La persona escribe el importe de cada cuota que quiera; arriba se ve lo que queda por aplicar. Importes cero, negativos, con más de 2 decimales o cuya suma aplicable supere lo que queda de la cobranza deshabilitan «Aplicar» y muestran el motivo. Un importe mayor al saldo de la cuota se acepta y avisa que solo se aplicará el saldo.
- Si el servidor responde 409 (otra persona cambió algo), se muestra su mensaje y se vuelven a pedir los saldos.
- Tests: `aplicar-cobranza.spec.ts`, `CobranzaAplicarContextoTests` y `e2e/cuotas-cobranza.e2e.ts`.

## Regla única de «Aplicar» (19/12)
La pantalla y la API comparan lo **aplicable** con lo que queda de la cobranza: la suma, cuota por cuota, de min(importe pedido, saldo de la cuota). Lo tipeado de más sobre el saldo de una cuota no cuenta (se aplica solo el saldo y se avisa), así que no deshabilita «Aplicar» ni da 409 si lo aplicable cabe. El mensaje de rechazo informa lo aplicable.

## Una sola cifra de «sin aplicar» (19/12)
El aviso de recorte dice solo «se aplicó solo el saldo de la cuota», sin monto, y la pantalla avisa lo mismo antes de aplicar. «Sin aplicar» es únicamente lo que queda de la cobranza (importe menos todo lo aplicado), en el cartel y en `sinAplicar`.
