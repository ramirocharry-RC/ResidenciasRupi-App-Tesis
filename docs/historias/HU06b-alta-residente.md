# HU06b · Alta de residente con cama

| Campo | Valor |
|---|---|
| Épica | E2 Residentes y reservas · F2.1 Ficha del residente |
| Casos de uso | CU11 (SSD 03, prototipo P-03) |
| Spec | [Spec-E2-Residentes-y-reservas.md](../specs/Spec-E2-Residentes-y-reservas.md), sección HU06b |
| Módulo / permiso | residentes · modificar |
| Prioridad / puntos | Must · 5 (Estimado) |
| Depende de | HU01 (permisos), HU12 (`business_units`), HU14 (`rooms`, `beds`). Rama apilada sobre feat/hu12 y feat/hu14 |
| Estado | Backend implementado con tests en verde (Amelia, Dev). Pantalla pendiente. Falta revisión de código, QA, Ingeniero jefe y aprobación de Ramiro |

**1. Historia.** Como Administrador (o usuario con permiso modificar en Residentes) quiero dar de alta a un residente con sus datos personales y el valor de la cuota, asignándole una habitación y una cama libres, para que quede activo y la cama ocupada sin que se pueda asignar a otro.

**2. Criterios de aceptación** (copiados de la spec)
- CA1 [normal]: Dados datos personales y valor de cuota, cuando se da de alta con habitación y cama libres, entonces queda activo y la cama ocupada.
- CA2 [error]: Dada una cama ocupada, cuando se intenta asignar, entonces se rechaza.
- CA3 [borde]: Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo.
- CA4 [normal]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.
- CA5 [borde]: Dada un alta de residente, cuando se abre el listado de camas, entonces las camas ocupadas no aparecen; si se envía igual una cama ocupada, entonces se rechaza con el cartel "Esa cama está ocupada".

**3. Tabla de tests** (`src/backend/Rupi.Api.Tests/ResidentesTests.cs`, API real contra PostgreSQL real)

| Test | Criterio | Tipo | Nivel (matriz → real) | Nombre | Estado |
|---|---|---|---|---|---|
| T-HU06b-1 | CA1 | normal | E2E → Integración | `HU06b_DaAltaHabitacionCama_DatosPersonalesValorCuota_QuedaActivoCamaOcupada` | Verde |
| T-HU06b-2 | CA2 | error | Unidad → Integración | `HU06b_IntentaAsignar_CamaOcupada_Rechaza` | Verde |
| T-HU06b-3 | CA3 | borde | Unidad → Integración | `HU06b_Guarda_CampoObligatorioVacio_SenalaCampo` | Verde |
| T-HU06b-4 | CA4 | normal | Integración | `HU06b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Verde |
| T-HU06b-5 | CA5 | borde | Unidad → Integración | `HU06b_AbreListadoCamas_AltaResidente_CamasOcupadasNoAparecen` | Verde |
| extra | HU14 (concurrencia) | error | Integración | `HU06b_IntentaAsignar_CamaDeshabilitadaOResidenciaInactiva_Rechaza` | Verde |
| extra | regla de AGENTS.md | error | Integración | `HU06b_DaAlta_DosPedidosSimultaneosMismaCama_UnaSolaAlta` | Verde |
| extra (D5) | RNF02 | error | Integración | `HU06b_DaAlta_UsuarioSinPermisoModificar_BackendRechaza` | Verde |
| extra | dinero en decimal | borde | Integración | `HU06b_Guarda_CuotaInvalida_SenalaCampo` | Verde |

Los tests se vieron en rojo (404, sin endpoint) en el commit `test(residentes)` previo a la implementación. Los marcados "Unidad" en la matriz se escribieron como integración, igual que HU01, HU12 y HU14, porque la regla depende de `bed_assignments` en la base. El E2E de CA1 (navegador) queda para cuando exista la pantalla P-03.

**4. Notas de desarrollo.**
- Tablas: `residents` (alta), `bed_assignments` (alta), `beds`, `rooms` y `business_units` (lectura y bloqueo), `audit_log`. Sin cambios en `schema.sql`.
- Endpoints (módulo `residentes`; el Administrador siempre puede):
  - `POST /api/residents` (modificar): `firstName, lastName, documentNumber?, phone?, email?, monthlyFeeAmount, bedId, startDate` (como el SSD 03). 201 `{ id, mensaje }`; 400 `{ mensaje, errores: [{ campo, mensaje }] }`; 404 cama inexistente; 409 cama ocupada ("Esa cama está ocupada (C1 de la habitación H2): elegí otra"), cama deshabilitada o residencia inactiva.
  - `GET /api/residents/available-beds?unitId=` (modificar): `unidad, vacio, mensaje, camas[{id, numero, habitacionId, habitacion, tipoHabitacion, genero}]`. Solo camas activas, sin asignación vigente, de una residencia activa (404 si no existe o está inactiva).
- Concurrencia (pedido de HU14): la asignación toma `FOR SHARE` sobre la residencia (no se inactiva en el medio, HU12b) y `FOR UPDATE` sobre la cama (no se asigna dos veces ni se deshabilita en el medio, HU14), en el mismo orden que `HabitacionService.Modificar` para no trabarse; después verifica que la cama y la residencia estén activas y que no haya asignación vigente. El índice `ux_bed_current_assignment` es la garantía final: si salta, se responde 409 y la transacción se deshace (no queda el residente).
- El residente, su asignación y la fila de `audit_log` van en una sola transacción.
- Código: `Datos/Residentes.cs` (entidad `Residente`), `Servicios/ResidenteService.cs`, `Servicios/ResidenteValidadores.cs`, `Controllers/ResidentesController.cs`. Se reutilizan `UnidadDeNegocio`, `Habitacion`, `Cama` y `AsignacionDeCama` de HU12/HU14. Compartidos tocados: `RupiDbContext.cs` (DbSet y tabla `residents`), `Program.cs` (registro del servicio) y un comentario de `Datos/Habitaciones.cs` (`AsignacionDeCama` ahora también la crea HU06b).

**5. No incluye.** Cobro de seña y cuota; baja (HU11); búsqueda y observaciones (HU06c); modificar ficha y cambiar de cama (HU06d); pasar a activo a un residente que ya tiene reserva (HU06a); pantalla de Angular (pendiente, ver 7).

**6. Datos de prueba** (inventados). Residente Demo, cuota 300,00 (y 300,50 para verificar el decimal), cama H2-C1 libre en "Residencia demo 1"; otra cama ocupada por "Residente Ocupante"; cama deshabilitada; "Residencia demo cerrada" inactiva. Los tests insertan residencia, habitación y camas directo en la base.

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- Obligatorios: nombre, apellido y valor de cuota (spec, sección 7, Deducido). Además cama y fecha de ingreso, porque el SSD 03 las pide sin "?" (**Deducido**). La fecha de ingreso no tiene límite (pasada o futura). **Pregunta:** ¿se limita la fecha de ingreso?
- Formatos de los opcionales (**Estimado**, la spec dice "formato válido" sin definirlo): documento hasta 20 caracteres con letras, números, puntos y guiones; teléfono hasta 30 con números, espacios, +, guiones y paréntesis y al menos 6 números; email `algo@dominio.ext` hasta 120. Un opcional vacío se guarda como nulo. **Pregunta:** confirmar los formatos.
- Cuota: decimal, 0 o más, hasta 2 decimales y dentro de `numeric(12,2)`. Se acepta 0 porque la spec no lo prohíbe. **Pregunta:** ¿una cuota de 0 es válida (por ejemplo, becados) o tiene que ser mayor que 0?
- "Cama libre o reservada para él" (spec, sección 4): el alta crea siempre un residente nuevo, así que no hay "reserva para él". Las reservas (`bed_reservations`) no se tienen en cuenta: una cama con reserva de otra persona aparece libre y se puede asignar (igual que en HU14b). **Pregunta:** ¿una reserva de otra persona impide el alta? ¿la de qué año (`reservation_year`)? El paso "ConReserva → Activo" del diagrama de estados queda para HU06a.
- Documento repetido: no se controla (no hay índice único en `residents.document_number` ni regla en la spec). **Pregunta:** ¿se rechaza un documento ya cargado, también de un residente inactivo?
- Género y tipo de habitación: no se controla que el residente "corresponda" a la habitación (no hay género del residente en el esquema). **Pregunta.**
- Kiosco: no se restringe por `unit_type`, igual que HU14 (pregunta abierta allá).
- Listado de camas para el alta: pide "modificar" en Residentes (**Estimado**: lo usa el formulario de alta). HU13c propone `GET /api/beds/available` en el módulo reservas con "ver"; cuando se haga, ver si se unifica.
- Mensaje de cama ocupada: "Esa cama está ocupada" (DoD, decisión de Ramiro 13/12). El SSD 03 dice "La cama ya está ocupada".
- Códigos HTTP: 400 validación (como HU01/HU12/HU14), 404 cama inexistente, 409 cama ocupada, deshabilitada o residencia inactiva.
- audit_log: una fila `crear` sobre `residents` con usuario, fecha, `business_unit_id` de la cama y el detalle (ficha completa, cuota y la asignación: id, cama, habitación, fecha de ingreso). **Pregunta:** ¿el detalle debe incluir documento, teléfono y email, o alcanza con nombre, cuota y cama?
- **Pendiente:** pantalla P-03 de Angular (formulario reactivo con los mismos obligatorios y formatos, selector de residencia y de cama con `available-beds`, cartel verde con el `mensaje` del backend y el de "Esa cama está ocupada"). No se hizo en esta pasada.
- Open questions de la spec: la sección 7 figura como RESUELTO (Deducido); las preguntas de arriba son nuevas, surgidas al implementar.
