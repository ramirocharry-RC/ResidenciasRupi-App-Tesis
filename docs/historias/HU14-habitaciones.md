# HU14 · Habitaciones y camas: HU14a Gestionar habitaciones · HU14b Consultar camas y disponibilidad

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios, estructura y configuración · F1.2 Residencias, habitaciones y camas |
| Casos de uso | CU06 (HU14a), CU07 (HU14b) |
| Spec | [Spec-E1-Usuarios.md](../specs/Spec-E1-Usuarios.md), secciones HU14a y HU14b |
| Prioridad / puntos | Must · 3 + 3 (Estimado) |
| Depende de | HU01 (permisos). Usa `business_units` (ABM en HU12) y `bed_assignments` (alta en HU06b) |
| Estado | Backend implementado con tests en verde (Amelia, Dev). Pantalla pendiente. Falta revisión de código, QA e Ingeniero jefe |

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

Los tests marcados "Unidad" en la matriz se escribieron como integración (API + base real), igual que los de HU01, porque la regla depende de `bed_assignments` en la base.

**4. Notas de desarrollo.**
- Tablas: `rooms`, `beds`, `bed_assignments` (solo lectura), `business_units` (solo lectura), `audit_log`. Sin cambios en `schema.sql`.
- Endpoints (módulo `habitaciones`; Administrador siempre puede):
  - `POST /api/rooms` (modificar): `businessUnitId, number, roomType, gender?, bedCount`. Crea la habitación con camas `C1..Cn`. 201 / 400 validación / 404 residencia inexistente o inactiva / 409 número repetido.
  - `PUT /api/rooms/{id}` (modificar): `number, roomType, gender?, bedCount`. Si baja la cantidad, se deshabilitan las últimas camas; si alguna está ocupada, 409 "Esa cama está ocupada (C4): no se puede quitar…" y no cambia nada. Si sube, se agregan camas nuevas con el número siguiente.
  - `POST /api/beds/{id}/deactivate` (modificar): deshabilita una cama libre; ocupada → 409 "Esa cama está ocupada (Cx): no se puede deshabilitar".
  - `GET /api/beds/availability?unitId=` (ver): `unidad, vacio, mensaje, resumen[{genero, tipoHabitacion, camas, libres, ocupadas}], habitaciones[{id, numero, tipoHabitacion, genero, camas[{id, numero, estado}]}]`.
  - `GET /api/beds/occupancy?from=AAAA-MM-DD&to=AAAA-MM-DD` (ver): `residencias[{id, nombre, camas, ocupadas, porcentaje}]`.
- Código: `Datos/Habitaciones.cs`, `Servicios/HabitacionService.cs`, `Servicios/HabitacionValidadores.cs`, `Controllers/HabitacionesController.cs`, `Controllers/CamasController.cs`. Se tocó lo mínimo de `RupiDbContext.cs` (DbSet y tablas) y `Program.cs` (registro del servicio).

**5. No incluye.** Plano o fotos de habitaciones; edición desde el tablero de disponibilidad; ABM de residencias (HU12) y asignación de camas a residentes (HU06b). Pantalla de Angular: pendiente (ver 7).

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
- Concurrencia: al quitar o deshabilitar camas se bloquean sus filas (`FOR UPDATE`). La asignación de HU06b debe bloquear la cama y verificar `is_active` para que una cama no se deshabilite mientras se asigna.
- Códigos HTTP: 400 en validación (como HU01; el documento del Ingeniero jefe sugería 422, Estimado), 404 inexistente, 409 cama ocupada o número repetido.
- audit_log: `crear` y `modificar` sobre `rooms` (con antes, después, camas deshabilitadas y agregadas) e `inactivar` sobre `beds`, con usuario, fecha y `business_unit_id`, en la misma transacción que el cambio. La respuesta trae el `mensaje` para el cartel.
- Posible conflicto con HU12: `UnidadDeNegocio` (tabla `business_units`) está mapeada en forma mínima en `Datos/Habitaciones.cs`. Si HU12 crea su propia entidad para la misma tabla, al integrar se deja una sola.
- **Pendiente:** pantalla de Angular (habitaciones y tablero de camas), con validación en reactive forms y cartel de acción; no se hizo en esta pasada.
