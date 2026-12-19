# HU03b · Cuadro mensual

| Campo | Valor |
|---|---|
| Épica | E5 Informes y reportes |
| Casos de uso | CU34 |
| Spec | [Spec-E5-Informes-y-reportes.md](../specs/Spec-E5-Informes-y-reportes.md) (HU03b) |
| Módulo y permiso | `informes`, ver |
| Estado | Backend (`CuadroMensualTests`) y pantalla hechos con tests; falta el OK del tester y la exportación |

## Criterios de aceptación
- CA1 [normal]: Dados una residencia (o todas), un tipo (ingreso, egreso o ambos) y un mes, cuando se consulta, entonces se ve el resumen de los movimientos de caja con el detalle de cada concepto y los totales por moneda.
- CA2 [borde]: Dado un período sin movimientos, cuando se consulta, entonces vacío con mensaje («No hay movimientos en el período»).
- CA3 [error]: Dado un período inválido (vacío, mal escrito, fuera de 2000 a 2100), un tipo que no es ingreso ni egreso o una residencia inválida, cuando se consulta, entonces se rechaza (400); una residencia que no existe da 404.

## Qué hace
- `GET /api/reports/monthly?period=aaaa-mm&unitId=&type=ingreso|egreso`. `unitId` y `type` son opcionales (sin ellos, todas las residencias y ambos tipos).
- `items`: una línea por tipo, grupo, operación y moneda, con `count` (cantidad de movimientos) y `amount` (suma). Primero los ingresos y después los egresos. «Concepto» es la operación de caja dentro de su grupo (configuración).
- `totales`: por moneda, `ingresos`, `egresos` y `neto`. Las monedas no se suman entre sí. Con `type` solo se suma ese tipo.
- Un movimiento **anulado no suma ni cuenta**; `voidedCount` dice cuántos quedaron afuera. Un mes con solo anulados también sale vacío con mensaje.
- Cuenta el movimiento por su fecha (`movement_date`), del primer al último día del mes; no se pide que el mes sea pasado porque caja admite movimientos con fecha futura.

## Pantalla
- Ruta `/informes/mensual` (módulo `informes`, ver), desde la lista de Informes. No hay prototipo P-xx para CU34: sigue el estilo del cuadro de deuda (P-08).
- Filtros: mes, año (2000 a 2100, se valida en la pantalla), residencia («Todas» o una) y tipo («Ingresos y egresos», «Ingreso» o «Egreso»); al abrir consulta el mes actual (Córdoba). Tabla con tipo, grupo, concepto, moneda, cantidad e importe; debajo, totales por moneda (ingresos, egresos y neto, con signo si es negativo) y el aviso de los movimientos anulados que no se suman. Período vacío: «No hay movimientos en el período».
- Hasta 640 px las tablas pasan a tarjetas con rótulos (e2e `cuadro-mensual.e2e.ts`, de 360 a 1280 px, con importes de millones).

## Decisiones
- Decidido 19/12 por el ingeniero jefe, por CU34 y el catálogo de reportes: el cuadro mensual es el resumen de caja por residencia, tipo y período; la lectura «cuotas, cobros y saldos por residente» del CA1 original queda cubierta por el cuadro de deuda (HU03a) y la cuenta corriente.

## No incluye
- La exportación y el detalle movimiento por movimiento (ese es el listado de ingresos y egresos, HU05).
