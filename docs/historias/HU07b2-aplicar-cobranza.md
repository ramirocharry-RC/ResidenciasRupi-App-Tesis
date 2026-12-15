# HU07b2 · Aplicar cobranza a cuotas

| Campo | Valor |
|---|---|
| Épica | E3 Cobranzas y cuentas corrientes |
| Casos de uso | CU40 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU07b2) |
| Módulo y permiso | `cuotas`, modificar |
| Estado | Backend hecho con tests (`CobranzaAplicarTests`); la pantalla va en otro PR |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dada una cobranza, cuando se aplica a cuotas con saldo, entonces el saldo baja.
- CA2 [borde]: Dado un importe mayor al saldo, cuando se aplica, entonces el excedente queda como crédito y se avisa.
- CA3 [error]: Dada una cuota ya pagada, cuando se intenta aplicar, entonces se rechaza.
- CA4 [normal, agregado]: Cuando se completa, se muestra el cartel y se guarda un registro en el historial.

## Qué hace
- `POST /api/collections/{id}/apply` con `{ applications: [{ monthlyFeeId, amount }] }` (hasta 100, sin cuotas repetidas, importes mayores a 0 con 2 decimales).
- Una transacción con bloqueo del movimiento y de las cuotas. Aplica a cada cuota como máximo su saldo; el resto queda sin aplicar, a favor del residente, y se avisa (`aplicado`, `sinAplicar`, `aviso`, `mensaje`, `detalle`).
- Una cuota que llega a saldo 0 pasa a `pagada`. No crea asientos de cuenta corriente (el pago ya se asentó en HU07b1).
- Rechaza: cobranza inexistente (404), anulada o que no es una cobranza de residente (409), cuota inexistente o de otro residente (400), cuota ya pagada o ya aplicada por esta cobranza (409), cobranza ya aplicada del todo o suma pedida mayor a lo que le queda (409).
- Historial: una fila `crear` sobre `payment_applications` con las aplicaciones.
- Caja: no se puede anular una cobranza con importes aplicados (409 «La cobranza tiene importes aplicados a cuotas: no se puede anular») ni editarla a un importe menor que lo aplicado (409).

## No incluye
Aplicación automática, pantalla y deshacer una aplicación (historia nueva en el backlog).

## Preguntas abiertas
Ninguna nueva.
