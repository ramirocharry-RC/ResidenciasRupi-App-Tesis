# ADR-011 · Búsquedas sin tildes ni mayúsculas

**Estado:** aceptado (15/12, pedido del Probador de usuario y del jefe).

**Contexto.** Quien busca escribe "pena" y espera encontrar "Peña", "nunez" y "Núñez". Los comodines `%` y `_` del buscador deben tomarse como texto.

**Decisión.** Extensión `unaccent` de PostgreSQL (`CREATE EXTENSION IF NOT EXISTS unaccent` en `src/db/schema.sql`; es una extensión de confianza y está disponible en Neon). Cada búsqueda compara `ILIKE(unaccent(columna), unaccent(patrón), '\')`, con el escape explícito. `Paginacion.Patron` escapa `\`, `%` y `_`.

**Alternativas descartadas.** Columnas normalizadas (duplican datos y rompen la 3FN) y filtrar en el cliente (no sirve con paginación).

**Control.** DoD D14, `BuscadoresTests` (residentes, empleados y residencias) y un chequeo en `scripts/check-rules.sh` que falla ante un `ILike` sin `Unaccent` o sin escape.

## Cómo llega a una base que ya existe

`schema.sql` corre solo con la base vacía (initdb del compose y los `psql` del CI). Una base de Neon o un volumen viejo de la demo no lo vuelve a correr, así que se suma un mecanismo de migraciones, el más simple:
- Archivos numerados e idempotentes en `src/db/migraciones/` (el primero, `001-unaccent.sql`), incrustados en la API (`Rupi.Api.csproj`; el Dockerfile los copia).
- `Migraciones.Aplicar` corre al arrancar, antes de atender pedidos: crea `schema_migrations (id, applied_at)`, aplica en orden las que faltan, cada una en su transacción y con un candado para que dos instancias no choquen, y la registra.
- Si el usuario de la base no puede ejecutarla (por ejemplo, no es dueño para crear `unaccent`; en Neon el dueño sí puede), el arranque falla con el mensaje "No se pudo aplicar la migración 001-unaccent… El usuario de la base necesita permiso…", no con un 500 en la búsqueda.
- Regla: todo cambio de esquema que llegue a una base existente (tabla, columna, restricción) lleva su archivo en `src/db/migraciones/` además de `schema.sql`. `002-esquema-hasta-13-12.sql` pone al día una base creada con el schema.sql inicial (tabla `revoked_tokens`, 4 índices únicos y 14 restricciones CHECK/UNIQUE que se sumaron hasta el 13/12). Antes de crear cada regla cuenta los datos que la violan: si hay, el arranque corta con la tabla, la regla y la cantidad de filas (no se usa NOT VALID: la regla vale también para los datos existentes). Una base creada con el schema.sql inicial del 13/12 que tenga datos en conflicto se corrige a mano o se recrea (en la demo y en Neon, las bases se pueden recrear).
- Pruebas (`MigracionesTests`): base sin la extensión → al arrancar la búsqueda "pena" encuentra "Peña"; aplicarlas dos veces no rompe ni duplica; base inalcanzable → mensaje claro. `MigracionEsquemaTests`: una base con el esquema inicial queda con las mismas tablas, restricciones e índices que schema.sql; correrla dos veces no cambia nada; datos en conflicto (usuarios que solo difieren en mayúsculas, una cuota negativa) cortan con tabla, regla y cantidad de filas, sin dejar nada a medias.
