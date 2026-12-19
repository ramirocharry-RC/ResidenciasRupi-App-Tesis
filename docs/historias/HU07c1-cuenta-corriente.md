# HU07c1 · Consultar cuenta corriente

| Campo | Valor |
|---|---|
| Épica | E3 Cobranzas y cuentas corrientes |
| Casos de uso | CU23 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU07c1) |
| Módulo y permiso | `cuotas`, ver. La spec dice «cuentas»: en el sistema es el mismo módulo |
| Estado | Backend y pantalla hechos con tests (`CuentaCorrienteTests`, `cuenta-corriente.spec.ts`) |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dado un residente, cuando se abre su cuenta corriente, entonces se ven cuotas, pagos y saldo.
- CA2 [borde]: Dado un residente sin movimientos, cuando se abre, entonces muestra saldo cero.
- CA3 [error]: Dado un usuario sin permiso 'ver', cuando intenta abrirla, entonces se rechaza.

## Qué hace
- `GET /api/residents/{id}/account?pagina&tamano`: residente, `charges`, `payments`, `balance` (cargos − pagos; positivo = debe) y los movimientos en orden cronológico, cada uno con su saldo acumulado (el de toda la cuenta, también entre páginas).
- Movimiento: `date`, `kind` (cargo o pago), `origin`, `concept`, `amount`, `balance`; las cuotas traen además `monthlyFeeId`, `dueDate` y `status`; los pagos, `cashMovementId`.
- `origin` se deriva, sin columna nueva: `cuota` (monthly_fees), `cobranza` (pago con movimiento de caja), `anulacion` (cargo con movimiento de caja), `descuento` (pago sin movimiento) e `interes` (cargo sin cuota ni movimiento). Así un descuento o un interés (HU15) no se confunde con plata cobrada ni con una anulación en la pantalla ni en los informes de cobrado y de deuda.
- Saldo derivado, una sola definición (`CuentaCorrienteService`, [ADR-012](../adr/ADR-012-saldo-derivado-de-cuotas.md)): cuotas y anulaciones suman, pagos restan. El contexto de la cobranza (HU07b1) usa la misma, así que ya no muestra «a favor» a quien debe.
- Residente inexistente: 404. Paginación como el resto de las listas.

## Pantalla
Ruta `/cuotas/cuenta/:id` (módulo cuotas, ver; con guardia y enlace «Cuenta corriente» en cada fila de la lista de cuotas). Muestra residente (con «Dado de baja» si corresponde), «Cuotas y cargos», «Pagos» y «Debe» / «A favor» / «Saldo $ 0,00 (al día)»; la tabla lleva fecha, concepto (con su origen debajo: Cuota, Cobranza, Anulación, Descuento o Interés), importe y saldo acumulado, con paginación; son cuatro columnas y, hasta 640 px de ancho, cada movimiento pasa a ser una tarjeta (fecha y concepto arriba, importe y saldo abajo con su rótulo) para que ninguna cifra se corte; el e2e `cuenta-ancho` lo comprueba de 360 a 600 px con importes de miles y saldo negativo. Un id que no es un entero positivo dice «El residente no existe» sin pedir nada al servidor. Si el residente no existe o no hay permiso, muestra el mensaje del servidor y ningún dato. Solo lectura.

## No incluye
Impresión. Crédito o débito manual (HU07c2) y conceptos adicionales (HU07c3).

## Preguntas abiertas
Ninguna nueva.
