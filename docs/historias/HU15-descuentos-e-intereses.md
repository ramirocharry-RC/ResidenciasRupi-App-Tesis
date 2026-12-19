# HU15 · Descuentos e intereses a mano

| Campo | Valor |
|---|---|
| Épica | E3 Cobranzas y cuentas corrientes |
| Casos de uso | CU20 |
| Spec | [Spec-E3-Cobranzas-y-cuentas-corrientes.md](../specs/Spec-E3-Cobranzas-y-cuentas-corrientes.md) (HU15) |
| Módulo y permiso | `cuotas`, modificar. La spec dice «cuentas»: en el sistema es el mismo módulo |
| Estado | Backend y pantalla hechos con tests (`AjustesCuentaTests`, `ajuste-cuenta.spec.ts`, e2e `ajuste-cuenta`) |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dado un descuento o interés, cuando se carga a mano, entonces ajusta la cuenta corriente y queda registrado quién y cuándo.
- CA2 [error]: Dado un importe vacío, cuando se guarda, entonces se rechaza.
- CA3 [borde]: Dado un interés sobre una cuota pagada, cuando se carga, entonces se acepta como cargo aparte.
- CA4 [normal]: Dada una acción que agrega, quita o reemplaza datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial.

## Qué hace
- `POST /api/residents/{id}/entries` con `{kind: 'descuento'|'interes', amount, concept, date?}`. Sin `date` vale hoy (hora de Córdoba).
- Un **interés** es un asiento `cargo` y un **descuento** un asiento `pago` en `resident_account_entries`, los dos sin cuota: el saldo se deriva ([ADR-012](../adr/ADR-012-saldo-derivado-de-cuotas.md)) y nunca se asienta un cargo ligado a una cuota. Por eso un interés sobre una cuota pagada es un cargo aparte y la cuota no cambia.
- Quién y cuándo: una fila `crear` en el historial (`audit_log`, tabla `resident_account_entries`) con usuario, fecha y detalle.
- Cartel: «Se registró el interés de $ 1.234,50 en la cuenta de Ana Ajuste» (o «el descuento»).
- Validaciones: importe mayor que 0 con hasta 10 enteros y 2 decimales; concepto obligatorio de hasta 80 caracteres; fecha entre 2000 y 2100 y hasta un año adelante; residente inexistente: 404.
- Un residente dado de baja también puede tener ajustes (su deuda vieja sigue siendo suya).
- Un **descuento no puede superar lo que debe el residente** (400): no deja saldo a favor. Se calcula con el saldo de `CuentaCorrienteService` dentro de una transacción con el residente bloqueado, así dos descuentos simultáneos no pasan juntos la deuda. Decidido 19/12 para que no se pueda inventar crédito; si se quiere permitir, se cambia acá.

## Pantalla
Ruta `/cuotas/ajuste/:id` (módulo cuotas, modificar, con guardia; se llega con «Cargar descuento o interés» desde la cuenta corriente, solo con permiso de modificar). Muestra el residente y lo que debe; el formulario pide Tipo (descuento o interés), Importe, Concepto (hasta 80) y Fecha (hoy por defecto). Avisa antes de enviar si el importe es inválido o si un descuento supera la deuda, muestra los errores del servidor junto al campo y, al cargar, avisa con el cartel del servidor y vuelve a la cuenta. Un id que no es un entero positivo dice «El residente no existe».

## No incluye
Cálculo automático de intereses ni de descuentos. Anular o corregir un ajuste ya cargado (queda para una historia aparte).

## Preguntas abiertas
Ninguna nueva.
