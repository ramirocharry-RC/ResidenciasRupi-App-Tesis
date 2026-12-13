# HU06a · Reservas de camas: HU06a1 Registrar reserva de cama · HU06a2 Reservar para el año siguiente · HU06a3 Consultar reservas de camas

| Campo | Valor |
|---|---|
| Épica | E2 Residentes y reservas · F2.2 Reservas de camas |
| Casos de uso | CU08 (HU06a1, HU06a2), CU09 (HU06a3) |
| Spec | [Spec-E2-Residentes-y-reservas.md](../specs/Spec-E2-Residentes-y-reservas.md), secciones HU06a1, HU06a2 y HU06a3 |
| Prioridad / puntos | Must 3 · Should 2 · Should 2 (Estimado) |
| Depende de | HU01 (permisos), HU12 (residencias) y HU14 (habitaciones y camas), que todavía no están en main: esta rama está apilada sobre ellas. Lee `residents` y `bed_assignments` (alta en HU06b) |
| Estado | Backend implementado (Amelia, Dev): 10 de 11 criterios con test en verde; HU06a1 CA3 (seña) bloqueado por una pregunta de modelo de datos (ver 7). Pantalla P-06 de Angular hecha (Amelia, Dev): 14 tests de Vitest en verde (`src/frontend/src/app/reservas.spec.ts`), sin campo de seña. Falta revisión de código, QA e Ingeniero jefe |

**1. Historia.** Como Administrador (o usuario con permiso en el módulo reservas) quiero registrar la reserva de una cama libre para el año en curso o el siguiente, y consultar las reservas por residencia y año, para saber qué camas están comprometidas y para quién.

**2. Criterios de aceptación** (copiados de la spec)
- HU06a1 CA1 [normal]: Dada una cama libre, cuando se registra una reserva, entonces queda en la lista de reservas.
- HU06a1 CA2 [error]: Dada una cama ya reservada en esas fechas, cuando se reserva otra vez, entonces se rechaza.
- HU06a1 CA3 [borde]: Dada una reserva con seña, cuando se carga, entonces el importe de la seña queda guardado para registrarlo como concepto en la cuenta corriente cuando exista HU07c3.
- HU06a1 CA4 [normal]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.
- HU06a2 CA1 [normal]: Dado un año siguiente, cuando se registra una reserva, entonces queda asociada a ese año.
- HU06a2 CA2 [error]: Dada una fecha pasada, cuando se intenta reservar, entonces se rechaza.
- HU06a2 CA3 [borde]: Dada una reserva de otro año, cuando se consulta la ocupación actual, entonces no la cuenta.
- HU06a2 CA4 [normal]: igual que HU06a1 CA4.
- HU06a3 CA1 [normal]: Dado un filtro por residencia y año, cuando se consulta, entonces se listan las reservas.
- HU06a3 CA2 [borde]: Dado un filtro sin reservas, cuando se consulta, entonces se muestra vacío con mensaje.
- HU06a3 CA3 [error]: Dado un usuario sin permiso 'ver' en reservas, cuando consulta, entonces se rechaza.

**3. Tabla de tests** (`src/backend/Rupi.Api.Tests/ReservasTests.cs`, API real contra PostgreSQL real)

| Criterio | Test | Nivel (matriz → real) | Estado |
|---|---|---|---|
| HU06a1 CA1 | `HU06a1_RegistraReserva_CamaLibre_QuedaListaReservas` | Integración | Verde |
| HU06a1 CA2 | `HU06a1_ReservaOtraVez_CamaYaReservadaEsas_Rechaza` | Unidad → Integración | Verde |
| HU06a1 CA3 | `HU06a1_Carga_ReservaSena_ImporteSenaQuedaGuardado` | Unidad → Integración | **Omitido (Skip): bloqueado por la pregunta P1** |
| HU06a1 CA4 | `HU06a1_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Integración | Verde |
| HU06a2 CA1 | `HU06a2_RegistraReserva_AnoSiguiente_QuedaAsociadaEseAno` | Integración | Verde |
| HU06a2 CA2 | `HU06a2_IntentaReservar_FechaPasada_Rechaza` | Unidad → Integración | Verde |
| HU06a2 CA3 | `HU06a2_ConsultaOcupacionActual_ReservaOtroAno_NoCuenta` | Unidad → Integración | Verde |
| HU06a2 CA4 | `HU06a2_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Integración | Verde |
| HU06a3 CA1 | `HU06a3_Consulta_FiltroResidenciaAno_ListanReservas` | Integración | Verde |
| HU06a3 CA2 | `HU06a3_Consulta_FiltroSinReservas_MuestraVacioMensaje` | Unidad → Integración | Verde |
| HU06a3 CA3 | `HU06a3_Consulta_UsuarioSinPermisoVer_Rechaza` | Integración | Verde |
| (complementario) | `HU06a1_Reserva_DatosInvalidosOInactivos_Rechaza` | Integración | Verde |
| (complementario) | `HU06a1_ReservaSimultanea_MismaCamaMismoAno_SoloUna` | Integración | Verde |
| (complementario) | `HU06a1_ReservaMientrasSeInactivaLaResidencia_EsperaSinTomarLaCama_YNoReserva` | Integración | Verde |

Los tests "Unidad" de la matriz se escribieron como integración (API + base real), igual que en HU01 y HU14, porque las reglas dependen de `beds`, `bed_assignments` y `bed_reservations` en la base. Los años son relativos al año en curso (hora de Córdoba) para que los tests no venzan con el calendario; la matriz habla de 2027 y 2028 como datos de ejemplo.

**4. Notas de desarrollo.**
- Tablas: `bed_reservations` (alta y lectura), `residents`, `beds`, `rooms`, `business_units` y `bed_assignments` (solo lectura), `audit_log`. Sin cambios en `schema.sql` ni en `seed-test.sql`.
- Endpoints (módulo `reservas`; Administrador siempre puede):
  - `POST /api/reservations` (modificar): `residentId, bedId, reservationYear, sena?`. 201 `{ id, mensaje }` / 400 validación con `errores[{campo, mensaje}]` / 404 residente inexistente o inactivo, cama inexistente o deshabilitada, o de una residencia inactiva / 409 cama ocupada ("Esa cama está ocupada (H4-C1): no se puede reservar") o ya reservada ese año ("Esa cama ya está reservada para 2027 (H4-C1)") / 422 si viene una seña (ver P1).
  - `GET /api/reservations?unitId=&year=` (ver; ambos filtros opcionales): `{ vacio, mensaje, reservas[{id, residenteId, residente, residenciaId, residencia, habitacion, camaId, cama, anio, fecha}] }`. 404 si la residencia no existe; 400 si el año no es válido.
- `reservation_date` = el día en que se registra la reserva (hora de Córdoba), lo pone el servidor.
- Concurrencia: al reservar se toman los bloqueos en el mismo orden que HU06b (`ResidenteService.DarDeAlta`) y HU14 (`HabitacionService.Modificar`): primero la residencia de la cama con `FOR SHARE` (no se inactiva ni se modifica mientras se reserva) y después la cama con `FOR UPDATE` (dos reservas, o una reserva y una asignación o deshabilitación, no pasan las dos). Tests: 6 pedidos simultáneos sobre la misma cama y año dejan una sola reserva; una reserva pedida mientras otra transacción tiene la residencia bloqueada espera sin tomar la cama y, si la residencia se inactiva, no se registra (404).
- audit_log: `crear` sobre `bed_reservations`, con usuario, fecha, `business_unit_id` de la cama y detalle (residente, cama "H4-C1", año y fecha), en la misma transacción. La respuesta trae el `mensaje` para el cartel: "Se reservó la cama H4-C1 para Residente Demo (2027)" (SSD 10).
- Código: `Datos/Reservas.cs`, `Servicios/ReservaService.cs`, `Servicios/ReservaValidadores.cs`, `Controllers/ReservasController.cs`. Se tocó lo mínimo de `RupiDbContext.cs` (un DbSet, `Reservas`, mapeado a `bed_reservations`) y `Program.cs` (registro del servicio).
- `Residente` (tabla `residents`) y su DbSet `Residentes` vienen de HU06b (`Datos/Residentes.cs`), sobre la que está apilada esta rama; HU06a solo los lee. `Datos/Reservas.cs` tiene únicamente `ReservaDeCama`.

**5. No incluye.** Cobro de la seña (HU07c3); edición y cancelación de reservas (no están en la spec; est-06 la marca "pendiente de decidir"); asignar la cama reservada (HU06b). Campo de seña en la pantalla P-06 (pendiente de P1).

**6. Datos de prueba** (inventados). Los tests crean su propia residencia ("Residencia demo 1", "Residencia demo A/B", "Residencia demo cerrada" inactiva), habitaciones, camas, residentes ("Residente Demo", "Residente Siguiente", …) y asignaciones directo en la base. Caso de la spec: reserva del año siguiente sobre la cama H4-C1.

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- **P1 (pregunta, bloquea HU06a1 CA3): dónde se guarda la seña.** `bed_reservations` no tiene columna para el importe, y la spec dice que la seña se registra en la cuenta corriente recién "cuando exista HU07c3". No se cambió el modelo. Opciones para decidir (Winston y Ramiro): (a) agregar `bed_reservations.sena_amount numeric(12,2) NULL` (columna nueva, decisión registrada); (b) registrarla ya como concepto en `monthly_fees`, pero eso es HU07c3 y `ck_fee_concept` no tiene un tipo "seña" (¿`otro`?). Además falta saber si la seña es un **cargo** al residente que después se cobra, o un **pago** que entra a caja al reservar (eso toca preguntas abiertas de HU04): no se decidió. Mientras tanto la API valida la seña (mayor que 0, hasta 2 decimales) y, si viene, responde 422 "Todavía no se puede registrar la seña…" sin crear la reserva, para no perder el importe en silencio. Cuando se decida, se quita ese 422 y se saca el Skip del test.
- "Fecha pasada" (HU06a2 CA2) = un año anterior al año en curso: la reserva se pide por año (`reservation_year`), como en el SSD 10 y el prototipo P-06 (**Deducido**). Tope: año en curso o el siguiente (spec HU06a2, RESUELTO; el tope exacto es Estimado). La spec HU06a2 dice también "reservation_year posterior al actual"; se siguió la decisión resuelta (año en curso o siguiente), que es la que permite HU06a1 con el año en curso. **Pregunta:** confirmar.
- `reservation_date` la pone el servidor con la fecha de hoy (**Deducido** del seed: reserva 2027 registrada el 15/11/2026). El SSD 10 la recibe como parámetro. **Pregunta:** ¿se debe poder cargar una fecha anterior (reserva tomada en papel días antes)?
- Hora de Córdoba: UTC−3 fijo (Argentina no usa horario de verano desde 2009) (**Estimado**).
- Cama reservable: activa, de una residencia activa, sin asignación vigente (est-06: Libre → Reservada [sin asignación vigente]) y sin otra reserva del mismo año (SSD 10). **Pregunta:** una cama ocupada hoy, ¿se puede reservar para el año siguiente (por ejemplo, el mismo residente que renueva su cama, o una cama que se libera en diciembre)? Hoy se rechaza con "Esa cama está ocupada".
- Mensajes: el prototipo P-06 dice "Esa cama está ocupada o reservada"; se usan dos mensajes distintos que dicen cuál de las dos pasa, y el de ocupada empieza con el texto de la DoD ("Esa cama está ocupada"). **Pregunta:** confirmar el texto.
- Residente: debe existir y estar activo (**Deducido** de est-05, donde Inactivo no tiene salida). No se limita cuántas reservas tiene un residente por año (no está en la spec). **Pregunta:** ¿un residente puede tener dos reservas el mismo año? **Pregunta:** est-05 muestra que un residente nace "Con reserva" (sin cama); ¿qué historia da de alta a ese residente, si HU06b pide habitación y cama? Hoy los tests lo insertan directo en la base.
- Consulta (HU06a3): ambos filtros son opcionales; sin año no se asume el año siguiente (la nota "Lista quienes tienen cama asignada para el año siguiente" se cumple filtrando por ese año). Una residencia inactiva se puede consultar (historial); una inexistente responde 404 (**Estimado**). Orden: año, residencia, habitación, cama.
- Ocupación actual (HU06a2 CA3): la disponibilidad y la ocupación de HU14b solo cuentan asignaciones (`bed_assignments`), así que una reserva nunca cuenta como ocupación. No se cambió HU14.
- **Pregunta abierta heredada de HU14 (pregunta 7):** HU14 permite deshabilitar una cama con reserva y la muestra "libre"; no se tocó. Si se decide que una cama reservada no se deshabilita o se muestra "reservada", es un cambio en HU14 (y HU13c, "camas libres y no reservadas", Estimado).
- **Para HU06b:** al asignar una cama debe bloquear la fila con `FOR UPDATE` (igual que acá) y, según est-06, una cama reservada solo se asigna al residente de la reserva. **Pregunta:** ¿de qué año es la reserva que cuenta para eso?
- Códigos HTTP: 400 validación (como HU01/HU12), 404 inexistente o inactivo, 409 cama ocupada o reservada, 422 seña sin lugar.
- **Pantalla P-06 (hecha):** `src/frontend/src/app/reservas.ts`, `reservas.service.ts`, `reservas.module.ts` (NgModule propio, Angular Material, sin módulos de Material nuevos). Se muestra al Administrador o a quien tenga "ver" en `reservas`; "Nueva reserva" y "Reservar" quedan deshabilitados sin "modificar". Listado (Residente, Residencia, Cama H2-C4, Año, Fecha dd/mm/aaaa) con filtro por residencia (o "Todas") y año opcional, y el mensaje de vacío que manda el backend. Formulario reactivo: residente, residencia → cama (lista encadenada con las camas libres de `GET /api/beds/availability`, como pide el mapa de navegación), año (año en curso o siguiente). Errores del backend junto al campo: 400 por `campo`, 404 al residente o a la cama según el mensaje, 409 a la cama (como en la maqueta). Cartel efímero con el `mensaje` del backend. Un solo envío con doble clic.
- **Pendiente (pantalla):** (1) **seña**: no hay campo hasta que se resuelva P1 (el backend la rechaza con 422). (2) **residente**: no hay endpoint que liste residentes en esta rama, así que se ingresa su número (campo numérico "N.º de residente"); cuando exista un listado (HU06b u otra), cambiarlo por una lista. (3) La lista de residencias y la de camas libres usan `GET /api/business-units` (permiso "ver" en residencias) y `GET /api/beds/availability` ("ver" en habitaciones): si la sesión no tiene esos permisos, la pantalla no muestra cartel y pide el número de cama a mano. **Pregunta:** ¿quien tiene permiso en reservas debe poder ver esas listas sin permiso en residencias y habitaciones (por ejemplo, un endpoint de camas reservables dentro del módulo reservas, que además excluya las ya reservadas ese año)? (4) `reservas` no está en la lista `MODULOS` de `auth.service.ts`, así que la pantalla de usuarios todavía no permite dar ese permiso (solo el Administrador ve la pantalla); no se tocó porque es un archivo compartido. **Pregunta:** confirmar el código de módulo `reservas` y agregarlo a la lista.
- **Arreglos de la revisión del PR #36 (QA, 13/12):** (1) `ReservaService.Registrar` no tomaba ningún bloqueo sobre la residencia: una inactivación (HU12b) que se confirmaba mientras se reservaba dejaba la reserva en una residencia inactiva, y con HU14 `Modificar` (residencia `FOR UPDATE` y después cama) el orden inverso (cama y después la clave foránea de `audit_log` hacia `business_units`) podía terminar en deadlock. Ahora toma `FOR SHARE` sobre la residencia antes de `FOR UPDATE` sobre la cama, como HU06b. Test nuevo `HU06a1_ReservaMientrasSeInactivaLaResidencia_EsperaSinTomarLaCama_YNoReserva` (determinista: espera con `pg_blocking_pids` a que el pedido quede bloqueado); se vio en rojo antes del arreglo (la reserva tenía la cama tomada mientras esperaba). (2) Se corrigió la nota de la sección 4 sobre `Residente` y los DbSet. El test de la seña (HU06a1 CA3) sigue omitido hasta que se resuelva P1.
- **Pregunta abierta (revisión del PR #36, compartida con HU06b):** hoy HU06b puede asignar a otra persona una cama reservada; est-06 dice que una cama reservada solo se asigna al residente de la reserva. Para Ramiro: ¿se aplica esa regla en HU06b y de qué año es la reserva que cuenta?
- Prueba de humo contra la API real: no se completó (se levantó la API sobre una base de humo, pero el seed trae usuarios con hash de prueba y no se pudo iniciar sesión); los endpoints los cubren los tests de integración del backend.
