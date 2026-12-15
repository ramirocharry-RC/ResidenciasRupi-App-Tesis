# HU07a · Generar cuota mensual (con HU08, concepto automático)

| Campo | Valor |
|---|---|
| Épica | E4 Cuentas corrientes y cuotas |
| Casos de uso | CU16, CU17 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU07a y HU08) |
| Módulo y permiso | `cuotas`, modificar |
| Estado | Backend y pantalla hechos con tests (`CuotasTests`, `CuotasListaTests`, `cuotas.spec.ts`, e2e `cuotas.e2e.ts`) |

## Cómo quedó
- `POST /api/fees/generate` con `{ "period": "2027-03-01" }` (cualquier día del mes sirve; años 2000 a 2100). Crea una cuota por residente **activo con cama vigente**: importe = `monthly_fee_amount` de la ficha, tipo `cuota`, estado `pendiente`, vence el día 10 (decisión de Ramiro, 13/12).
- Repetir el mes no duplica (CA3): se serializa por mes con un bloqueo de la transacción y el índice único `ux_fee_resident_period_cuota` respalda. Responde `creadas`, `yaExistian`, `sinCama` y el `mensaje` del cartel.
- Concepto automático (HU08): «Alquiler mensual / Septiembre» (mes en español). *Deducido del ejemplo de la spec.*
- `PUT /api/fees/{id}` corrige el vencimiento y el concepto de una cuota **pendiente** (la excepción de vencimiento de la decisión del 13/12; HU08 CA2). Una cuota pagada da 409; un vencimiento anterior al período o fuera de 01/01/2000–31/12/2100 da 400; un PUT sin cambios no escribe en el historial. *Estimado: la spec no define cómo se «edita» un concepto no configurado; se resolvió con esta edición.*
- Cada cuota creada y cada edición con cambios escriben una fila en `audit_log` (CA4).

## Pantalla (`/cuotas`, menú «Cuotas», módulo `cuotas`)
- `GET /api/fees?period=aaaa-mm-dd&pagina=&tamano=&buscar=`: las cuotas del mes con el residente («Apellido, Nombre»), concepto, importe, vencimiento y estado. `period` es obligatorio (400 si falta o no es una fecha, o fuera de 2000–2100); cualquier día del mes sirve. Orden por apellido y nombre sin tildes; la búsqueda ignora tildes y mayúsculas y trata % y _ como texto. Permiso: ver.
- La pantalla abre en el mes actual (hora de Argentina). «Generar cuotas del mes» (permiso modificar) llama a `POST /api/fees/generate` y muestra el cartel del backend; repetirlo no duplica. «Corregir» (solo cuotas pendientes, permiso modificar) edita vencimiento y concepto (hasta 80 caracteres) con `PUT /api/fees/{id}`; los errores del backend salen junto al campo. Cambiar el mes o buscar cierra el panel.

## Fuera de esta historia
Descuentos e intereses (a mano, HU15), actualizar cuotas en bloque (HU02), cobranza (HU07b) y cuenta corriente (HU07c).
