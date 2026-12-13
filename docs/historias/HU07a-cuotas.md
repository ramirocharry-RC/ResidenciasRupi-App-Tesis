# HU07a · Generar cuota mensual (con HU08, concepto automático)

| Campo | Valor |
|---|---|
| Épica | E4 Cuentas corrientes y cuotas |
| Casos de uso | CU16, CU17 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU07a y HU08) |
| Módulo y permiso | `cuotas`, modificar |
| Estado | Backend hecho con tests (`CuotasTests`); la pantalla va en otro PR |

## Cómo quedó
- `POST /api/fees/generate` con `{ "period": "2027-03-01" }` (cualquier día del mes sirve; años 2000 a 2100). Crea una cuota por residente **activo con cama vigente**: importe = `monthly_fee_amount` de la ficha, tipo `cuota`, estado `pendiente`, vence el día 10 (decisión de Ramiro, 13/12).
- Repetir el mes no duplica (CA3): se serializa por mes con un bloqueo de la transacción y el índice único `ux_fee_resident_period_cuota` respalda. Responde `creadas`, `yaExistian`, `sinCama` y el `mensaje` del cartel.
- Concepto automático (HU08): «Alquiler mensual / Septiembre» (mes en español). *Deducido del ejemplo de la spec.*
- `PUT /api/fees/{id}` corrige el vencimiento y el concepto de una cuota **pendiente** (la excepción de vencimiento de la decisión del 13/12; HU08 CA2). Una cuota pagada da 409; un vencimiento anterior al período da 400; un PUT sin cambios no escribe en el historial. *Estimado: la spec no define cómo se «edita» un concepto no configurado; se resolvió con esta edición.*
- Cada cuota creada y cada edición con cambios escriben una fila en `audit_log` (CA4).

## Fuera de esta historia
Descuentos e intereses (a mano, HU15), actualizar cuotas en bloque (HU02), cobranza (HU07b) y cuenta corriente (HU07c).
