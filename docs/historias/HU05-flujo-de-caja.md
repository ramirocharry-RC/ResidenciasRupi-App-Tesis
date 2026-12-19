# HU05 · Flujo de caja: filtrar por cuenta bancaria o efectivo

| Campo | Valor |
|---|---|
| Épica | E4 Caja, impuestos y servicios |
| Casos de uso | CU27 |
| Spec | [Spec-E4-Caja.md](../specs/Spec-E4-Caja.md) (HU05) |
| Módulo y permiso | `caja`, ver |
| Estado | Backend y pantalla hechos con tests (`FlujoCajaTests`, `flujo-caja.spec.ts`, e2e `flujo-caja.e2e.ts`) |

## Criterios de aceptación (de la spec)
- CA1 [normal]: Dado un rango de fechas, cuando se filtra por cuenta bancaria o efectivo, entonces se ven solo esos movimientos y el total.
- CA2 [borde]: Dado un rango sin movimientos, cuando se filtra, entonces los totales son cero.
- CA3 [error]: Dado un rango invertido, cuando se filtra, entonces se rechaza.

## Cómo quedó
- `GET /api/cash-movements?from=aaaa-mm-dd&to=aaaa-mm-dd` más filtros opcionales combinables: `channel` (`efectivo` o `banco`), `bankAccountId`, `businessUnitId`, `cashOperationId`, `currencyId`, y `pagina`/`tamano` (por defecto 20, tope 100).
- `from` y `to` son obligatorios, años 2000 a 2100, ambos extremos incluidos. Desde posterior a hasta, fecha faltante o inválida, canal desconocido, ids no numéricos o menores a 1, o una cuenta bancaria con el canal efectivo → 400 con el campo (`errores[].campo`).
- Respuesta: `items` (fecha, unidad, operación, grupo, `isIncome`, canal, cuenta, moneda, `amount`, `countedAmount`, `isVoided`, planilla, pagar a, concepto), ordenados por fecha e id; `total`, `pagina`, `tamano`; y los totales de **todo el filtro** (no de la página): `ingresos`, `egresos` y `neto` (ingresos menos egresos).
- Un movimiento anulado se muestra (con `isVoided`) y suma 0 (`countedAmount`), igual que en el comprobante.
- Con más de una moneda en el filtro no se suman entre sí: `ingresos`, `egresos` y `neto` vienen en `null` y `totales` trae una fila por moneda (`currency`, `ingresos`, `egresos`, `neto`). Con una sola moneda, `totales` trae esa fila; sin movimientos, los totales generales son 0 y `totales` queda vacío.
- Ingreso o egreso se deriva del grupo de la operación (3FN), igual que en HU04.

## Pantalla
- Ruta `/caja/flujo` (módulo caja, ver), con el enlace «Ver flujo de caja» en la pantalla de Caja.
- Rango con calendario (por defecto del 1.º del mes a hoy, en Córdoba), canal (Todos, Efectivo, Banco) y cuenta bancaria (no se ofrece con Efectivo). «Ver flujo» queda deshabilitado con el rango incompleto o invertido y explica por qué. Cambiar un filtro descarta lo que se veía.
- Muestra ingresos, egresos y neto (o uno por moneda), la tabla con «Anulado» donde corresponde y paginación.

## Fuera de esta historia
Informes de caja agrupados o con maqueta (HU03) y exportar a archivo.

## Preguntas abiertas
Ninguna. El tope de página y el orden por fecha son decisiones de implementación; si el negocio prefiere otro orden, se cambia en un PR aparte.
