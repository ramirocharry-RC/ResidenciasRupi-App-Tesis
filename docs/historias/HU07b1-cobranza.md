# HU07b1 · Registrar cobranza

| Campo | Valor |
|---|---|
| Épica | E3 Cobranzas y cuentas corrientes |
| Casos de uso | CU19 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU07b1) |
| Módulo y permiso | `cuotas`, modificar. La spec dice «cuentas»: en el sistema es el mismo módulo (Cuentas corrientes y cuotas). No pide además permiso de caja |
| Estado | Backend hecho con tests (`CobranzaTests`); la pantalla va en otro PR |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dada una cobranza con unidad de gestión, período, concepto, moneda e importe, cuando se registra, entonces ingresa a caja.
- CA2 [error]: Dado un importe cero o negativo, cuando se registra, entonces se rechaza.
- CA3 [borde]: Dada una transferencia sin nº de planilla, cuando se registra, entonces se acepta.
- CA4 [normal, agregado]: Dada una acción que agrega, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.

## Qué hace
- `POST /api/residents/{id}/collections` con `{ businessUnitId, cashOperationId, currencyId, movementDate, period, amount, bankAccountId?, receiptNumber?, observations? }`.
- Una sola transacción: ingreso en `cash_movements`, asiento `pago` en `resident_account_entries` (importe siempre positivo; el tipo da el sentido: saldo = cargos menos pagos) y una fila `crear` en el historial que referencia el movimiento y el asiento.
- Moneda y unidad de gestión obligatorias y válidas (la pantalla propone pesos y la unidad de la cama actual). Operación: un ingreso activo elegido de caja; el canal sale de la operación.
- Efectivo: nº de planilla obligatorio. Banco: cuenta bancaria activa obligatoria y planilla opcional (CA3).
- Período obligatorio (cualquier día del mes, años 2000 a 2100): `period` va en el concepto del asiento, «Cobranza cuota 12/2026», porque la tabla no tiene columna de período. Fecha del movimiento: 2000 a 2100 y hasta hoy más un año.
- Importe mayor a 0, hasta 2 decimales y 10 enteros. La base también rechaza un asiento con importe menor o igual a 0 (`ck_entry_amount_pos`).
- Un residente dado de baja puede pagar deuda vieja. Pago parcial o mayor que la deuda: se acepta (queda saldo a favor); no cambia el estado de ninguna cuota (eso es HU07b2).
- El movimiento se ve y se anula desde caja como cualquier otro (la anulación asienta un cargo igual). Editarlo desde caja actualiza el importe y la fecha del asiento, conserva su concepto y no puede pasar a egreso.

## No incluye
Repartir la cobranza entre cuotas (HU07b2) y la pantalla.

## Preguntas abiertas
Ninguna nueva. Sigue abierto, de otras historias, si la cuota del residente puede ser 0.

## Pantalla (agregado 15/12)
- Ruta `/cuotas/cobranza/:id` (módulo cuotas, permiso modificar). Se llega con «Registrar cobranza» en cada fila de la lista de Cuotas, con el período de esa cuota ya elegido.
- `GET /api/residents/{id}/collections/context` (cuotas, ver) trae lo mínimo para el formulario: nombre del residente, unidad de su cama actual, saldo (cargos menos pagos: positivo debe, negativo a favor) y solo listas de lectura (unidades activas, operaciones de ingreso activas, monedas y cuentas bancarias activas). No abre configuración ni caja.
- El formulario propone la unidad de la cama (si no hay cama la elige la persona), el peso y la fecha de hoy. Efectivo pide planilla; banco pide cuenta y deja la planilla opcional. El servidor vuelve a validar todo.
- Al registrar: cartel con la acción y vuelta a Cuotas. Tests: `registrar-cobranza.spec.ts`, `CobranzaContextoTests` y `e2e/cuotas-cobranza.e2e.ts`.
