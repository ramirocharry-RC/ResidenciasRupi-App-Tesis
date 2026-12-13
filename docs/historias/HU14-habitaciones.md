# HU14 · Habitaciones y camas: HU14a Gestionar habitaciones · HU14b Consultar camas y disponibilidad

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios, estructura y configuración · F1.2 Residencias, habitaciones y camas |
| Casos de uso | CU06 (HU14a), CU07 (HU14b) |
| Spec | [Spec-E1-Usuarios.md](../specs/Spec-E1-Usuarios.md), secciones HU14a y HU14b |
| Prioridad / puntos | Must · 3 + 3 (Estimado) |
| Depende de | HU01 (permisos). Usa `business_units` (ABM en HU12) y `bed_assignments` (alta en HU06b) |
| Estado | Backend y pantalla de Angular implementados con tests en verde (Amelia, Dev). Falta revisión de código, QA e Ingeniero jefe |

**1. Historia.** Como Administrador (o usuario con permiso en el módulo habitaciones) quiero cargar y modificar las habitaciones de cada residencia con sus camas, y consultar qué camas están libres u ocupadas y el porcentaje de ocupación, para saber dónde ubicar a cada residente sin quitar ni asignar camas ocupadas.

**2. Criterios de aceptación** (copiados de la spec)
- HU14a CA1 [normal]: Dado el Administrador, cuando crea o modifica una habitación y sus características, entonces queda guardada.
- HU14a CA2 [normal]: Dada una habitación cuádruple que pasa a triple, cuando se guarda, entonces la cama sobrante se deshabilita sin perder historial.
- HU14a CA3 [error]: Dada una cama con residente, cuando se intenta deshabilitar, entonces se rechaza.
- HU14a CA4 [normal]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.
- HU14a CA5 [error]: Dada una habitación con una cama ocupada, cuando se intenta quitar esa cama, entonces se rechaza con el mensaje "La cama está ocupada".
- HU14a CA6 [borde]: Dada una habitación cuádruple sin camas ocupadas, cuando se la pasa a triple, entonces queda con 3 camas.
- HU14b CA1 [normal]: Dada una residencia, cuando se consultan camas, entonces se ve disponibilidad según género y tipo de habitación.
- HU14b CA2 [normal]: Dado un período, cuando se consulta, entonces se muestra el porcentaje de ocupación por residencia.
- HU14b CA3 [borde]: Dada una residencia sin camas, cuando se consulta, entonces se muestra el estado vacío.
- HU14b CA4 [error]: Dado un usuario sin permiso 'ver' en Camas, cuando consulta, entonces se rechaza.

**3. Tabla de tests** (`src/backend/Rupi.Api.Tests/HabitacionesTests.cs`, API real contra PostgreSQL real)

| Criterio | Test | Nivel (matriz → real) | Estado |
|---|---|---|---|
| HU14a CA1 | `HU14a_CreaModificaHabitacionSus_Administrador_QuedaGuardada` | Integración | Verde |
| HU14a CA2 | `HU14a_Guarda_HabitacionCuadruplePasaTriple_CamaSobranteDeshabilitaSin` | Integración | Verde |
| HU14a CA3 | `HU14a_IntentaDeshabilitar_CamaResidente_Rechaza` | Unidad → Integración | Verde |
| HU14a CA4 | `HU14a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Integración | Verde |
| HU14a CA5 | `HU14a_IntentaQuitarEsaCama_HabitacionCamaOcupada_RechazaMensajeCamaEsta` | Unidad → Integración | Verde |
| HU14a CA6 | `HU14a_PasaTriple_HabitacionCuadrupleSinCamas_Queda3Camas` | Unidad → Integración | Verde |
| HU14b CA1 | `HU14b_ConsultanCamas_Residencia_VeDisponibilidadSegunGenero` | Integración | Verde |
| HU14b CA2 | `HU14b_Consulta_Periodo_MuestraPorcentajeOcupacionResidencia` | Integración | Verde |
| HU14b CA3 | `HU14b_Consulta_ResidenciaSinCamas_MuestraEstadoVacio` | Unidad → Integración | Verde |
| HU14b CA4 | `HU14b_Consulta_UsuarioSinPermisoVer_Rechaza` | Integración | Verde |
| (complementario) | `HU14a_Guarda_DatosInvalidosONumeroRepetido_Rechaza` | Integración | Verde |
| (complementario, QA #31) | `HU14a_DeshabilitarCamaYModificarHabitacionALaVez_AmbosTerminanSin500` | Integración | Verde |
| (complementario, QA #31) | `HU14a_ModificaMientrasOtroCambioSeConfirma_AuditaElAntesVigente` | Integración | Verde |
| (complementario, QA #31, 2.ª revisión) | `HU14b_Consulta_TodasLasCamasDeshabilitadas_EstadoVacioConHabitaciones` | Integración | Verde |

Los tests marcados "Unidad" en la matriz se escribieron como integración (API + base real), igual que los de HU01, porque la regla depende de `bed_assignments` en la base.

**3b. Tests de la pantalla** (`src/frontend/src/app/habitaciones.spec.ts`, Vitest con `fetch` simulado, datos inventados): 21 tests en verde. Cubren HU14a CA1-CA6 y HU14b CA1-CA4 desde la interfaz (ocupación del período, camas por género y tipo, estado vacío, cartel rojo con 403), validación del formulario y del período, error del backend junto al campo (400 por campo, 409 número repetido, 409 cama ocupada junto a "Cantidad de camas"), cartel con el `mensaje` del backend, confirmación antes de deshabilitar una cama, doble clic que envía un solo pedido, modo "ver" con botones deshabilitados y visibilidad según permiso dentro de la aplicación; además (QA #31, 2.ª revisión) residencia con todas las camas deshabilitadas que sigue mostrando sus habitaciones para editarlas, y cambio rápido de residencia que descarta la respuesta vieja.

**4. Notas de desarrollo.**
- Tablas: `rooms`, `beds`, `bed_assignments` (solo lectura), `business_units` (solo lectura), `audit_log`. Sin cambios en `schema.sql`.
- Endpoints (módulo `habitaciones`; Administrador siempre puede):
  - `POST /api/rooms` (modificar): `businessUnitId, number, roomType, gender?, bedCount`. Crea la habitación con camas `C1..Cn`. 201 / 400 validación / 404 residencia inexistente o inactiva / 409 número repetido.
  - `PUT /api/rooms/{id}` (modificar): `number, roomType, gender?, bedCount`. Si baja la cantidad, se deshabilitan las últimas camas; si alguna está ocupada, 409 "Esa cama está ocupada (C4): no se puede quitar…" y no cambia nada. Si sube, se agregan camas nuevas con el número siguiente.
  - `POST /api/beds/{id}/deactivate` (modificar): deshabilita una cama libre; ocupada → 409 "Esa cama está ocupada (Cx): no se puede deshabilitar".
  - `GET /api/beds/availability?unitId=` (ver): `unidad, vacio, mensaje, resumen[{genero, tipoHabitacion, camas, libres, ocupadas}], habitaciones[{id, numero, tipoHabitacion, genero, camas[{id, numero, estado}]}]`. `vacio` = la residencia no tiene camas activas; `habitaciones` trae siempre todas las habitaciones, también las que no tienen camas activas (`camas: []`).
  - `GET /api/beds/occupancy?from=AAAA-MM-DD&to=AAAA-MM-DD` (ver): `residencias[{id, nombre, camas, ocupadas, porcentaje}]`.
- Código: `Datos/Habitaciones.cs`, `Servicios/HabitacionService.cs`, `Servicios/HabitacionValidadores.cs`, `Controllers/HabitacionesController.cs`, `Controllers/CamasController.cs`. Se tocó lo mínimo de `RupiDbContext.cs` (DbSet y tablas) y `Program.cs` (registro del servicio).

- Errores de validación (400) de `POST /api/rooms` y `PUT /api/rooms/{id}`: ahora `errores[{campo, mensaje}]` con el nombre del JSON (`number`, `roomType`, `gender`, `bedCount`, `businessUnitId`), igual que HU12a, para mostrarlos junto al campo. Antes era una lista de textos. Ajuste mínimo en `HabitacionesController.cs`; el test `HU14a_Guarda_DatosInvalidosONumeroRepetido_Rechaza` lo verifica.
- Pantalla "Habitaciones y camas" (`habitaciones.ts`, `habitaciones.service.ts`, `habitaciones.module.ts`; en `app.html` debajo de Residencias): ocupación por residencia del período (por defecto el mes en curso), selector de residencia, resumen de camas por género y tipo de habitación, habitaciones con cada cama libre u ocupada, alta y edición de habitación (número, tipo, género opcional, cantidad de camas) y "Deshabilitar" en las camas libres con confirmación previa. Se ve con permiso "ver" en `habitaciones` (o Administrador); con solo "ver" los botones de modificar quedan deshabilitados.

**5. No incluye.** Plano o fotos de habitaciones; edición desde el tablero de disponibilidad; ABM de residencias (HU12) y asignación de camas a residentes (HU06b); ver o reactivar camas deshabilitadas.

**6. Datos de prueba** (inventados). Los tests crean su propia residencia ("Residencia demo 1", "Residencia demo A/B", "Residencia demo vacía") e insertan residentes y asignaciones directo en la base. Caso de la spec: residencia con 8 camas y 6 ocupadas = 75 %.

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- Cama ocupada = asignación vigente (`end_date` nulo), como dice la spec HU14b. No se borra ninguna cama: se deshabilita (`is_active = false`) y conserva sus asignaciones (RNF03).
- Mensaje de cama ocupada: "Esa cama está ocupada" (DoD, decisión de Ramiro 13/12). La spec HU14a CA5 dice "La cama está ocupada"; el test verifica "cama está ocupada", que cumple las dos. **Pregunta:** confirmar el texto exacto.
- Cama sobrante al bajar la cantidad: la última cama activa de la habitación (**Deducido** del SSD 15: "La cama 4 se deshabilitó"). Si esa está ocupada se rechaza todo el cambio, aunque haya otra libre; para quitar una cama libre puntual está `POST /api/beds/{id}/deactivate`. **Pregunta:** ¿se prefiere que el sistema elija sola una cama libre?
- Al subir la cantidad se crean camas nuevas con el número siguiente (C5…); no se reactivan las deshabilitadas (reactivar no está en la spec).
- Número de habitación único dentro de la residencia, sin distinguir mayúsculas (H1 = h1) (**Deducido** del SSD 15 "número repetido" y del criterio de `users`). No hay índice único en la base: se garantiza bloqueando la fila de la residencia durante el alta o el cambio. **Pregunta (cambio de modelo):** ¿agregar `UNIQUE (business_unit_id, lower(number))` en `rooms`? No se agregó.
- Cantidad de camas por habitación de 1 a 20 (**Estimado**, la spec no la fija).
- `room_type` y `gender` son texto libre (hasta 30 y 15 caracteres, como `schema.sql`); `gender` es opcional. **Pregunta:** ¿hay una lista cerrada de tipos (individual, doble, triple, cuádruple…) y de géneros (femenino, masculino, mixta)? ¿El tipo debe coincidir con la cantidad de camas?
- Las altas solo se permiten en residencias activas; la disponibilidad de una residencia inactiva responde 404 (coherente con HU12b CA1, "deja de aparecer en Camas"). **Pregunta:** ¿se pueden cargar habitaciones en un kiosco? Hoy no se restringe por `unit_type`.
- Ocupación del período (**Estimado**): camas activas con una asignación que se superpone con el período, sobre las camas activas de la residencia; solo residencias activas de tipo residencia; con 0 camas el porcentaje es 0. Limitación: `beds.is_active` no tiene fecha, así que se usan las camas activas hoy. **Pregunta:** ¿la ocupación es "camas ocupadas en algún momento del período" o un promedio de días-cama?
- Reservas: la disponibilidad muestra solo libre/ocupada (como pide la spec); una cama reservada (`bed_reservations`) aparece libre y se puede deshabilitar. **Pregunta:** ¿una cama con reserva vigente se puede quitar? ¿debe mostrarse "reservada"?
- Concurrencia: al quitar o deshabilitar camas se bloquean sus filas (`FOR UPDATE`), siempre en el mismo orden: primero la residencia (`business_units`) y después las camas. La asignación de HU06b debe bloquear la cama y verificar `is_active` para que una cama no se deshabilite mientras se asigna.
- Códigos HTTP: 400 en validación (como HU01; el documento del Ingeniero jefe sugería 422, Estimado), 404 inexistente, 409 cama ocupada o número repetido.
- audit_log: `crear` y `modificar` sobre `rooms` (con antes, después, camas deshabilitadas y agregadas) e `inactivar` sobre `beds`, con usuario, fecha y `business_unit_id`, en la misma transacción que el cambio. La respuesta trae el `mensaje` para el cartel.
- `UnidadDeNegocio` (tabla `business_units`) vive en `Datos/Residencias.cs` (HU12); HU14 la usa y no tiene una entidad propia para esa tabla. (Corregido 13/12: la nota anterior decía `Datos/Habitaciones.cs`, de antes de integrar HU12.)
- Pantalla (13/12): no hay maqueta P-xx de habitaciones en `docs/modelado` (P-01 a P-12 no la incluyen). Se siguió el mapa de navegación ("Tablero de camas" y "Ficha de habitación"), el SSD 15 y el estilo de P-10 Residencias. **Pendiente:** maqueta de baja fidelidad y evaluación heurística.
- El selector de residencia sale de `GET /api/beds/occupancy` (módulo habitaciones), no de `/api/business-units` (módulo residencias): así quien tiene permiso solo en habitaciones puede usar la pantalla. Consecuencia: solo aparecen residencias activas de tipo residencia, no kioscos (coherente con la pregunta abierta sobre habitaciones en kioscos).
- Período por defecto de la ocupación: el mes en curso (**Estimado**). El porcentaje se muestra con coma decimal.
- Al bajar la cantidad de camas, el formulario avisa antes de guardar qué camas se deshabilitan (las últimas, como el backend) o que una de ellas está ocupada; igual decide el backend.
- El 409 de cama ocupada se muestra junto a "Cantidad de camas"; el 409 de número repetido, junto a "Número".
- Tipo de habitación y género son campos de texto libre (sin lista cerrada) hasta que se responda la pregunta de arriba.
- Arreglos de la revisión de QA (Murat, 13/12, PR #31):
  - Deadlock entre `DeshabilitarCama` y `Modificar`: `DeshabilitarCama` bloqueaba la cama y después, al insertar en `audit_log` (la FK a `business_units` pide un bloqueo de la residencia), esperaba la residencia; `Modificar` bloqueaba la residencia y esperaba la cama. Con los dos pedidos a la vez PostgreSQL cortaba uno (40P01, deadlock detected) y la API respondía 500. Ahora `DeshabilitarCama` bloquea primero la residencia (`FOR UPDATE`, igual que `Modificar`) y después la cama. Test `HU14a_DeshabilitarCamaYModificarHabitacionALaVez_AmbosTerminanSin500`: fija el orden de los dos pedidos con una traba del test sobre `audit_log` (no depende del azar); se vio en rojo con 500 por deadlock en 3 de 3 corridas y en verde 5 de 5 después del arreglo.
  - `Modificar` leía la habitación antes de esperar los bloqueos y podía auditar un "antes" viejo. Ahora la recarga después de bloquear (`db.Entry(h).ReloadAsync()`). Test `HU14a_ModificaMientrasOtroCambioSeConfirma_AuditaElAntesVigente` (rojo antes, verde después).
  - Tests: la asignación terminada de "residente que ya se fue" usaba `end_date = 2026-12-31`, que es futura (hoy 13/12/2026); ahora usa `2026-11-30` (en el test de HU14a CA2 y en el de HU14b CA1). En el de ocupación del período (HU14b CA2) queda `2026-12-31`, porque ahí solo importa que termine antes del período consultado (marzo 2027).
  - **Pregunta para Ramiro / HU11 (del revisor):** si la baja de un residente carga una fecha de salida futura, ¿la cama sigue ocupada hasta ese día? Hoy cuenta como libre apenas la asignación tiene `end_date`, aunque sea futura. No se cambió.
- Arreglos de la segunda revisión de QA (Murat, addendum 08:45, PR #31):
  - Habitaciones que desaparecían: si se deshabilitaban todas las camas de una residencia, `GET /api/beds/availability` devolvía `vacio = true` y `habitaciones = []`, así que la pantalla ya no mostraba las habitaciones para editarlas (y crear otra con el mismo número daba 409). Ahora `habitaciones` se devuelve siempre, aunque no tengan camas activas. **Decisión (Deducido):** la historia y la spec (HU14b CA3) dicen "residencia sin camas → estado vacío"; el revisor sugería calcular `vacio` por habitaciones. Se mantuvo `vacio` = sin camas activas (la disponibilidad de camas está vacía, que es lo que pide CA3) y se muestran igual las habitaciones debajo del aviso: así se cumplen las dos cosas. El mensaje distingue "no tiene camas cargadas" (sin habitaciones) de "no tiene camas habilitadas" (con habitaciones pero todas las camas deshabilitadas). En la pantalla, la habitación sin camas activas dice "sin camas habilitadas" y se puede editar para volver a darle camas (se crean camas nuevas; las deshabilitadas no se reactivan). Test `HU14b_Consulta_TodasLasCamasDeshabilitadas_EstadoVacioConHabitaciones` (rojo: la lista volvía vacía; verde después) y test de pantalla "con todas las camas deshabilitadas…" (rojo antes, verde después).
  - Carrera al cambiar rápido de residencia (`habitaciones.ts`, `cargarCamas`): una respuesta vieja que llegaba tarde pisaba la de la residencia elegida, y "Nueva habitación" creaba en la elegida mostrando las camas de otra. Ahora cada pedido lleva un número y solo se usa la respuesta del último y de la residencia elegida; al cambiar de residencia se deja de mostrar la anterior mientras llega la nueva. Test de pantalla "al cambiar rápido de residencia ignora la respuesta vieja…" (rojo antes, verde después).
  - No se tocaron en esta tanda (quedan abiertos, son del mismo addendum y no estaban en el pedido): el 409 de `habitaciones.ts` que se ubica buscando "ocupada" en el texto (pedir un `campo` al backend), no recargar ante 409/404 al deshabilitar, y fijar la fecha en el test del período por defecto (`vi.setSystemTime`).

## Adaptación a main (13/12)
- Los pedidos salen por `AuthService.llamar` (cookie HttpOnly + `X-Rupi-Csrf`; un 401 cierra la sesión): se quitó el `fetch` propio con Bearer.
- Paginación: esta historia no tiene un listado abierto. `GET /api/beds/occupancy` devuelve una fila por residencia y `GET /api/beds/availability` las habitaciones de UNA residencia (acotadas por la cantidad de camas de esa residencia), así que no se pagina. Si una residencia llegara a cientos de habitaciones, habría que paginar `availability`.
