# ADR-012 · El saldo de la cuenta corriente se deriva de las cuotas

**Estado:** aceptado (18/12, HU07c1, criterio del jefe de ingeniería).

**Contexto.** Generar una cuota (HU07a) crea una fila en `monthly_fees` pero no un asiento en `resident_account_entries`. El saldo del contexto de la cobranza (HU07b1) sumaba solo asientos y por eso ignoraba las cuotas: a quien debía una cuota de 300 y había pagado 200 le mostraba «saldo a favor 200» en lugar de «debe 100». La columna `resident_account_entries.monthly_fee_id` sugiere que el diseño original pensaba asentar un cargo por cuota.

**Decisión.** Una sola definición del saldo, en `CuentaCorrienteService`:
- cargos = importe de las cuotas (`monthly_fees`, cualquier estado, fechadas el primer día de su período) + asientos `cargo` (las anulaciones de cobranza);
- pagos = asientos `pago`;
- saldo = cargos − pagos (positivo = debe, negativo = saldo a favor). No se guarda: se deriva.
- **Los cargos de cuotas se derivan de `monthly_fees`; un asiento `cargo` con `monthly_fee_id` no se crea**, porque la cuota se contaría dos veces.

La consulta de la cuenta (`GET /api/residents/{id}/account`), el contexto de la cobranza y, más adelante, el cuadro de deuda usan ese servicio. No se repite la fórmula en otro lugar.

**Por qué.** Si se corrige una cuota o se aplica una actualización en bloque, el saldo se ajusta solo: no hay asientos que queden desincronizados ni migración de las cuotas ya generadas.

**Alternativa descartada.** Asentar un cargo al generar cada cuota: cambia HU07a, obliga a migrar las cuotas existentes y a ajustar el asiento ante cada cambio de importe.

**Orden de la cuenta.** Por fecha (la cuota, el primer día de su período); con la misma fecha, primero los cargos y después los pagos; luego por id. El saldo acumulado de cada fila es el de toda la cuenta, también entre páginas.

**Control.** `CuentaCorrienteTests`, incluido un test que falla si algún flujo (generar, editar, cobrar, aplicar, anular) crea un asiento con `monthly_fee_id`.
