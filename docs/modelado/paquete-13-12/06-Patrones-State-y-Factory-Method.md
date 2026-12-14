# BORRADOR – Patrones de diseño: State y Factory Method
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador. Diagrama: diagramas/patron-state-factory.png.
**Concepto (Bono):** un patrón es una solución probada a un problema repetido. Se usa solo si el problema existe en el sistema; si no, es sobreingeniería. Por patrón se explica: problema de Rupi, roles, por qué ese y no otro, y qué pasaría sin él.

## State en la cuota mensual
- **Problema de Rupi:** la cuota cambia de comportamiento según su estado: Pendiente, Con saldo, Pagada (02-Diagramas-de-estados). Aplicar una cobranza a una cuota Pagada debe rechazarse; a una Pendiente puede dejarla Con saldo o Pagada.
- **Roles:** contexto `CuotaMensual`; interfaz `IEstadoCuota`; estados `EstadoPendiente`, `EstadoConSaldo`, `EstadoPagada`. Cada estado decide qué hace `AplicarCobranza` y si `PuedeEditarse`.
- **Por qué State y no otro:** las guardas del diagrama (aplicado = importe, 0 < aplicado < importe) son reglas por estado; con un `if` por estado se repetirían en cada operación. Strategy no aplica: el comportamiento cambia por el estado del objeto, no por una política elegida desde afuera.
- **Sin el patrón:** ifs repetidos en servicios de cobranza, aplicación y reportes; riesgo de que una regla quede distinta en cada lugar.
- **Matiz honesto:** en la base solo se guarda pending/pagada; "Con saldo" se deriva. El patrón vive en el dominio (C#), no en la tabla.
- **Costo:** 3 clases chicas. Si el equipo prefiere simplicidad, alcanza una enumeración con un método `Aplicar` (registrar la decisión en ADR).

## Factory Method en la generación de cargos
- **Problema de Rupi:** `monthly_fees` recibe cuotas del mes, depósito, inscripción, interés y otros (concept_type). Cada tipo arma su concepto y reglas de forma distinta (CU16-CU18), y el generador mensual no debe conocerlas.
- **Roles:** interfaz `ICargoFactory`; `CuotaMensualFactory` (arma "Alquiler mensual / Mes", toma monthly_fee_amount); `CargoAdicionalFactory` (tipo e importe manual); cliente `GeneradorDeCuotas`.
- **Por qué Factory Method:** agregar un tipo de cargo no modifica al generador.
- **Sin el patrón:** un método largo con un switch por concept_type que crece con cada concepto nuevo.
- **No se usan:** Adapter ni Strategy: no hay hoy un sistema externo que adaptar ni dos variantes de un cálculo (descuentos e intereses son manuales, E3 P2). Si aparece la exportación a Excel con dos formatos, se evalúa Strategy.

## Dónde se prueba
State: una prueba unitaria por transición y guarda. Factory: una por tipo de cargo (ver 08-Plan-de-testing).
