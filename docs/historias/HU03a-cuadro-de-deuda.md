# HU03a · Cuadro de deuda

| Campo | Valor |
|---|---|
| Épica | E5 Informes y reportes |
| Casos de uso | CU33 |
| Spec | [Spec-E5-Informes-y-reportes.md](../specs/Spec-E5-Informes-y-reportes.md) (HU03a) |
| Módulo y permiso | `informes`, ver |
| Estado | Backend (`CuadroDeudaTests`) y pantalla hechos con tests; falta el OK del tester y la exportación |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dada una fecha elegida, cuando se consulta, entonces se ve el detalle de deudores con observaciones.
- CA2 [borde]: Dado un residente con saldo 0, cuando se consulta, entonces figura como al día.
- CA3 [error]: Dada una fecha futura, cuando se consulta, entonces se rechaza.
- CA4 [normal]: Dada una fecha, cuando se consulta el cumplimiento de mensualidades (reporte 2), entonces se ve por residente si pagó la cuota del mes.

## Qué hace
- `GET /api/reports/debt?date=aaaa-mm-dd&unitId&pagina&tamano`: por residente, su residencia a esa fecha (`unitId`, `unitName`: la de su cama vigente ese día; sin cama vigente, nulas), `balance`, `status` (`debe`, `al_dia` o `a_favor`) y `observations` (notas del residente hasta esa fecha). Con `unitId` solo se listan los residentes de esa residencia y los totales son los del filtro (id inválido: 400; inexistente: 404), como en el prototipo P-08. Lista a los residentes activos y a los dados de baja que todavía tienen saldo; primero el que más debe. `totalDebt` (suma de los saldos positivos), `debtors` y `total` son de todo el informe, no de la página.
- El saldo es el de la cuenta corriente **cortado en la fecha** ([ADR-012](../adr/ADR-012-saldo-derivado-de-cuotas.md)): cuotas con período hasta esa fecha más cargos menos pagos con fecha hasta esa fecha. Es la misma fórmula (`CuentaCorrienteService.TotalesPorResidente`), no una copia; un test compara el cuadro con la cuenta de cada residente.
- `GET /api/reports/fee-compliance?date=`: por residente con cuota del mes de la fecha, el importe, lo aplicado y `paid`. Paga la cuota quien a esa fecha tiene aplicado todo su importe con cobros no anulados hechos hasta ella. `paidCount` y `total` son de todo el informe. Un descuento u otro asiento de la cuenta baja el saldo pero no cuenta como pago de la cuota: solo cuenta lo aplicado a la cuota con cobros (HU07b2).
- Fecha: obligatoria, «aaaa-mm-dd», entre 2000 y 2100 y no futura (400 con «La fecha no puede ser futura»). Página inválida: 400, como el resto de las listas.

## Pantalla
- Ruta `/informes/deuda` (módulo `informes`, ver), desde el menú «Informes» (`/informes` lista los informes disponibles). Sigue el prototipo P-08: fecha (por omisión hoy en Córdoba), residencia («Todas» o una) y «Consultar»; tabla Residente, Residencia, Saldo y Observación; fila Total con la cantidad de deudores y el total adeudado (los del informe completo, no los de la página).
- La fecha es obligatoria y no puede ser futura: se rechaza en la pantalla («La fecha no puede ser futura») y el servidor la vuelve a validar. El saldo se rotula Debe, Al día o A favor; el residente dado de baja se marca; sin cama vigente la residencia dice «Sin residencia».
- Hasta 640 px la tabla pasa a tarjetas con sus rótulos para que ninguna cifra se corte (e2e `cuadro-deuda.e2e.ts`, de 360 a 1280 px).

## No incluye
- La exportación. 
- «Deuda sin residencia» (suma de las notas marcadas como detalle de deuda de residentes sin cama vigente, spec 7): todavía no hay alta de notas, así que queda para cuando exista; hoy ese caso no suma al cuadro.

## Preguntas abiertas
Qué hace el cuadro con la deuda sin residencia cuando haya alta de notas (se anota acá y no se resuelve en el código).
