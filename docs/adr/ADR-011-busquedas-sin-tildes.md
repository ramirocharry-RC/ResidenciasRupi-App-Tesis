# ADR-011 · Búsquedas sin tildes ni mayúsculas

**Estado:** aceptado (15/12, pedido del Probador de usuario y del jefe).

**Contexto.** Quien busca escribe "pena" y espera encontrar "Peña", "nunez" y "Núñez". Los comodines `%` y `_` del buscador deben tomarse como texto.

**Decisión.** Extensión `unaccent` de PostgreSQL (`CREATE EXTENSION IF NOT EXISTS unaccent` en `src/db/schema.sql`; es una extensión de confianza y está disponible en Neon). Cada búsqueda compara `ILIKE(unaccent(columna), unaccent(patrón), '\')`, con el escape explícito. `Paginacion.Patron` escapa `\`, `%` y `_`.

**Alternativas descartadas.** Columnas normalizadas (duplican datos y rompen la 3FN) y filtrar en el cliente (no sirve con paginación).

**Control.** DoD D14, `BuscadoresTests` (residentes, empleados y residencias) y un chequeo en `scripts/check-rules.sh` que falla ante un `ILike` sin `Unaccent` o sin escape.
