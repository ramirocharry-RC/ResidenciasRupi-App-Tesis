# HU06b · Alta de residente con cama

| Campo | Valor |
|---|---|
| Épica | E2 Residentes y reservas · F2.1 Ficha del residente |
| Casos de uso | CU11 (SSD 03, prototipo P-03) |
| Spec | [Spec-E2-Residentes-y-reservas.md](../specs/Spec-E2-Residentes-y-reservas.md), sección HU06b |
| Módulo / permiso | residentes · modificar |
| Prioridad / puntos | Must · 5 (Estimado) |
| Depende de | HU01 (permisos), HU12 (`business_units`), HU14 (`rooms`, `beds`). Rama apilada sobre feat/hu12 y feat/hu14 |
| Estado | Backend y pantalla P-03 implementados con tests en verde (Amelia, Dev). Falta revisión de código, QA, Ingeniero jefe y aprobación de Ramiro |

**1. Historia.** Como Administrador (o usuario con permiso modificar en Residentes) quiero dar de alta a un residente con sus datos personales y el valor de la cuota, asignándole una habitación y una cama libres, para que quede activo y la cama ocupada sin que se pueda asignar a otro.

**2. Criterios de aceptación** (copiados de la spec)
- CA1 [normal]: Dados datos personales y valor de cuota, cuando se da de alta con habitación y cama libres, entonces queda activo y la cama ocupada.
- CA2 [error]: Dada una cama ocupada, cuando se intenta asignar, entonces se rechaza.
- CA3 [borde]: Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo.
- CA4 [normal]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.
- CA5 [borde]: Dada un alta de residente, cuando se abre el listado de camas, entonces las camas ocupadas no aparecen; si se envía igual una cama ocupada, entonces se rechaza con el cartel "Esa cama está ocupada".
- CA6 [error, agregado 15/12]: Dado un residente con el mismo DNI (sin puntos, guiones ni distinción de mayúsculas, incluso dado de baja), cuando se da de alta o se modifica otro, entonces se rechaza con 409 "Ya existe un residente con ese DNI" junto al campo Documento y no se crea ni cambia nada. Sin DNI no hay repetido; los nombres repetidos se permiten. Tests: `DniResidentesTests`, `alta-residente.spec.ts`, `editar-residente.spec.ts`.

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
| extra (revisión QA) | CA3 | borde | Integración | `HU06b_Guarda_EmailConCaracterDeControl_SenalaCampo` | Verde |

Los tests se vieron en rojo (404, sin endpoint) en el commit `test(residentes)` previo a la implementación. Los marcados "Unidad" en la matriz se escribieron como integración, igual que HU01, HU12 y HU14, porque la regla depende de `bed_assignments` en la base. El E2E de CA1 con navegador (Playwright) está en `src/frontend/e2e/residentes.e2e.ts` (ver sección 7, arreglos de la revisión QA): escrito y compilado, todavía no corrido en un navegador.

**Pantalla P-03** (`src/frontend/src/app/alta-residente.spec.ts`, Vitest con `fetch` simulado; se vieron en rojo con un esqueleto vacío en el commit `test(residentes): pantalla P-03 ...`)

| Criterio | Test de pantalla | Estado |
|---|---|---|
| CA1, CA5 | lista solo residencias activas (sin kioscos) y, al elegir una, sus habitaciones y camas libres encadenadas | Verde |
| CA5 | residencia sin camas libres: muestra el mensaje del backend y no hay habitaciones para elegir | Verde |
| CA3 | valida el formulario: obligatorios y formatos de cuota, documento, teléfono y email | Verde |
| CA1, CA4 | da de alta con la cama elegida, muestra el cartel verde con el mensaje del backend y la cama deja de aparecer | Verde |
| CA3 | muestra el error del backend junto al campo que señala (400 con errores por campo) | Verde |
| CA2, CA5 | cama ocupada (409): cartel rojo "Esa cama está ocupada", error junto al campo Cama y la lista se actualiza | Verde |
| doble envío | el doble clic en Guardar alta envía un solo pedido y el botón queda deshabilitado mientras guarda | Verde |
| doble envío (revisión QA) | mientras guarda, todo el formulario queda deshabilitado (no se cambian los datos a mitad del pedido) y después se habilita sin perder la elección | Verde |
| — | Cancelar limpia el formulario sin enviar nada | Verde |
| E2E del login | ninguna etiqueta contiene "usuario" ni "contraseña" | Verde |
| RNF02 (interfaz) | el Administrador la ve; con "modificar" en residentes la ve; con solo "ver" o sin el módulo, no | Verde |

**4. Notas de desarrollo.**
- Tablas: `residents` (alta), `bed_assignments` (alta), `beds`, `rooms` y `business_units` (lectura y bloqueo), `audit_log`. Sin cambios en `schema.sql`.
- Endpoints (módulo `residentes`; el Administrador siempre puede):
  - `POST /api/residents` (modificar): `firstName, lastName, documentNumber?, phone?, email?, monthlyFeeAmount, bedId, startDate` (como el SSD 03). 201 `{ id, mensaje }`; 400 `{ mensaje, errores: [{ campo, mensaje }] }`; 404 cama inexistente; 409 cama ocupada ("Esa cama está ocupada (C1 de la habitación H2): elegí otra"), cama deshabilitada o residencia inactiva.
  - `GET /api/residents/available-beds?unitId=` (modificar): `unidad, vacio, mensaje, camas[{id, numero, habitacionId, habitacion, tipoHabitacion, genero}]`. Solo camas activas, sin asignación vigente, de una residencia activa (404 si no existe o está inactiva).
- Concurrencia (pedido de HU14): la asignación toma `FOR SHARE` sobre la residencia (no se inactiva en el medio, HU12b) y `FOR UPDATE` sobre la cama (no se asigna dos veces ni se deshabilita en el medio, HU14), en el mismo orden que `HabitacionService.Modificar` para no trabarse; después verifica que la cama y la residencia estén activas y que no haya asignación vigente. El índice `ux_bed_current_assignment` es la garantía final: si salta, se responde 409 y la transacción se deshace (no queda el residente).
- El residente, su asignación y la fila de `audit_log` van en una sola transacción.
- Código: `Datos/Residentes.cs` (entidad `Residente`), `Servicios/ResidenteService.cs`, `Servicios/ResidenteValidadores.cs`, `Controllers/ResidentesController.cs`. Se reutilizan `UnidadDeNegocio`, `Habitacion`, `Cama` y `AsignacionDeCama` de HU12/HU14. Compartidos tocados: `RupiDbContext.cs` (DbSet y tabla `residents`), `Program.cs` (registro del servicio) y un comentario de `Datos/Habitaciones.cs` (`AsignacionDeCama` ahora también la crea HU06b).

**5. No incluye.** Cobro de seña y cuota; baja (HU11); búsqueda y observaciones (HU06c); modificar ficha y cambiar de cama (HU06d); pasar a activo a un residente que ya tiene reserva (HU06a); listado de residentes en la pantalla (P-03 es solo el formulario de alta).

**6. Datos de prueba** (inventados). Residente Demo, cuota 300,00 (y 300,50 para verificar el decimal), cama H2-C1 libre en "Residencia demo 1"; otra cama ocupada por "Residente Ocupante"; cama deshabilitada; "Residencia demo cerrada" inactiva. Los tests insertan residencia, habitación y camas directo en la base.

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- Obligatorios: nombre, apellido y valor de cuota (spec, sección 7, Deducido). Además cama y fecha de ingreso, porque el SSD 03 las pide sin "?" (**Deducido**). La fecha de ingreso no tiene límite (pasada o futura). **Pregunta:** ¿se limita la fecha de ingreso?
- Formatos de los opcionales (**Estimado**, la spec dice "formato válido" sin definirlo): documento hasta 20 caracteres con letras, números, puntos y guiones; teléfono hasta 30 con números, espacios, +, guiones y paréntesis y al menos 6 números; email `algo@dominio.ext` hasta 120. Un opcional vacío se guarda como nulo. **Pregunta:** confirmar los formatos.
- Cuota: decimal mayor a 0, hasta 2 decimales y dentro de `numeric(12,2)`. El 0 no vale (decidido 18/12; vale también para la edición, HU06d).
- "Cama libre o reservada para él" (spec, sección 4): el alta crea siempre un residente nuevo, así que no hay "reserva para él". Las reservas (`bed_reservations`) no se tienen en cuenta: una cama con reserva de otra persona aparece libre y se puede asignar (igual que en HU14b). **Pregunta:** ¿una reserva de otra persona impide el alta? ¿la de qué año (`reservation_year`)? El paso "ConReserva → Activo" del diagrama de estados queda para HU06a.
- Documento repetido: no se controla (no hay índice único en `residents.document_number` ni regla en la spec). **Pregunta:** ¿se rechaza un documento ya cargado, también de un residente inactivo?
- Género y tipo de habitación: no se controla que el residente "corresponda" a la habitación (no hay género del residente en el esquema). **Pregunta.**
- Kiosco: no se restringe por `unit_type`, igual que HU14 (pregunta abierta allá).
- Listado de camas para el alta: pide "modificar" en Residentes (**Estimado**: lo usa el formulario de alta). HU13c propone `GET /api/beds/available` en el módulo reservas con "ver"; cuando se haga, ver si se unifica.
- Mensaje de cama ocupada: "Esa cama está ocupada" (DoD, decisión de Ramiro 13/12). El SSD 03 dice "La cama ya está ocupada".
- Códigos HTTP: 400 validación (como HU01/HU12/HU14), 404 cama inexistente, 409 cama ocupada, deshabilitada o residencia inactiva.
- audit_log: una fila `crear` sobre `residents` con usuario, fecha, `business_unit_id` de la cama y el detalle (ficha completa, cuota y la asignación: id, cama, habitación, fecha de ingreso). **Pregunta:** ¿el detalle debe incluir documento, teléfono y email, o alcanza con nombre, cuota y cama?
- **Pantalla P-03 (hecha).** `alta-residente.ts`, `alta-residente.service.ts`, `alta-residente.module.ts` (NgModule propio, solo módulos de Material que ya usaba la aplicación). Visible para el Administrador o con "modificar" en residentes (los dos endpoints lo piden). Formulario reactivo con los mismos obligatorios, largos y formatos que `AltaResidenteValidator`; lista encadenada Residencia, Habitación, Cama con `available-beds` (solo camas libres; cambiar la residencia o la habitación borra lo elegido debajo); cartel efímero con el `mensaje` del backend; errores 400 junto a su campo; 404/409 de la cama junto al campo Cama, recargando las camas libres sin perder los datos personales; todo el formulario y los botones deshabilitados mientras guarda. Tras un alta el formulario queda limpio con la misma residencia elegida. Compartidos tocados: `app-module.ts` (importa `AltaResidenteModule`) y `app.html` (un bloque `<app-alta-residente />`). Para listar residencias reutiliza `ResidenciasService.listar` de HU12 sin modificarlo.
- Pantalla: el selector de residencias filtra `unitType = residencia` (**Estimado**: el campo se llama "Residencia" en P-03; el backend no restringe kioscos, ver la pregunta de Kiosco más arriba).
- Pantalla: se agregó el campo Email, que la maqueta P-03 no muestra pero el SSD 03 y el backend sí aceptan (opcional).
- Pantalla: la cuota se escribe con coma o punto decimal, sin separador de miles ("300,50" o "300.50"); se envía como número JSON con hasta 2 decimales, que el backend lee como `decimal` exacto (verificado con 300,50 y 9.999.999.999,99 en la prueba de humo).
- Pantalla: la fecha de inicio usa el selector de fecha del navegador (`input type="date"`) para no sumar el datepicker de Material al bundle.
- **Pregunta:** el selector de residencias usa `GET /api/business-units`, que pide "ver" en el módulo residencias. Alguien con "modificar" en residentes pero sin "ver" en residencias ve el formulario con la lista de residencias vacía (y un cartel rojo de permiso). ¿Se le da "ver" en residencias a quien da altas, o `available-beds`/otro endpoint de residentes devuelve también las residencias?
- Prueba de humo local (13/12, base vacía con schema.sql y las residencias, habitaciones y camas de seed-test.sql, API en :5016): con el mismo cuerpo que arma la pantalla, alta 201 con cuota 300,50 guardada como 300.50, segunda alta en la misma cama 409 "Esa cama está ocupada (C1 de la habitación H2): elegí otra", 400 con `errores` de `firstName` y `email`, y la cama asignada deja de aparecer en `available-beds`. La pantalla en el navegador no se probó a mano (el E2E de CA1 se escribió después, ver arreglos de la revisión QA).
- Open questions de la spec: la sección 7 figura como RESUELTO (Deducido); las preguntas de arriba son nuevas, surgidas al implementar.
- **Arreglos de la revisión QA (13/12, PR #34).**
  - Email con caracteres de control: `AltaResidenteValidator` no le aplicaba `SinControl` al email (sí al nombre y al apellido), y la expresión del email (`[^@\s]`) deja pasar caracteres de control que no son espacios. Un email con NUL llegaba a PostgreSQL y daba 500; uno con BEL se guardaba (201). Se agregó `.Must(SinControl)` con el mensaje "El email tiene caracteres no permitidos": ahora es 400 con el campo `email` señalado. Test `HU06b_Guarda_EmailConCaracterDeControl_SenalaCampo` (NUL y BEL), visto en rojo antes del arreglo (500 y 201). Documento y teléfono no lo necesitan: sus expresiones solo admiten caracteres visibles.
  - "Falta la pantalla P-03": desactualizado, la pantalla está hecha (ver arriba).
  - Formulario editable mientras guarda (addendum, `alta-residente.ts` ~135): solo el botón se deshabilitaba; los campos se podían cambiar a mitad del pedido. Ahora `guardar()` hace `form.disable({ emitEvent: false })` antes del POST y `form.enable({ emitEvent: false })` al volver (en un `finally`), antes de marcar errores o limpiar. Sin emitir eventos para que la lista encadenada no borre Residencia y Habitación. Test de pantalla "mientras guarda, todo el formulario queda deshabilitado ...", visto en rojo antes del arreglo (`form.disabled` era false).
  - E2E de CA1 (T-HU06b-1 en el navegador): `src/frontend/e2e/residentes.e2e.ts`, mismo estilo y configuración que `acceso.e2e.ts` y `ataque.e2e.ts` (sin tocar `playwright.config.ts` ni el CI). El job e2e del CI carga solo `schema.sql`, sin `seed-test.sql`, así que la prueba crea por la API una residencia inventada ("Residencia demo E2E" + número), la habitación H1 doble con camas C1 y C2, y después, en el navegador: ingresa como administrador, completa la ficha (Residente Demo E2E, documento DOC-E2E-1, cuota 300,50, fecha 2027-03-01), elige Residencia, H1 y H1-C1, guarda, espera 201 y el cartel "Se dio de alta a Residente Demo E2E en la cama C1 ...", comprueba que C1 ya no se ofrece (C2 sí) y que `GET /api/beds/availability` marca C1 ocupada y C2 libre. Por el límite de 5 logins por minuto espera 62 s si aparece "Demasiados intentos" (como `ataque.e2e.ts`) y se llama `residentes.e2e.ts` para correr después de `ataque.e2e.ts`, cuyo primer test necesita un login sin espera. **No se corrió**: en este entorno no hay navegador; se verificó con `npx playwright test --list` (aparece, 15 tests en 3 archivos) y con `tsc` (sin errores propios; el único error, `process` sin `@types/node`, es igual en los E2E existentes). Correrlo en el CI o a mano antes de dar CA1 por cerrado.
  - Sigue abierto (addendum, no se tocó en esta ronda): fecha de inicio sin límites; un año de 5 dígitos daba 400 ProblemDetails sin `mensaje` (resuelto: el formato de errores es JSON plano `{mensaje, errores}` desde el PR 39). Va con la pregunta de la fecha de ingreso de más arriba.
- **Pregunta abierta para Ramiro (compartida con HU06a, señalada por QA):** hoy se puede asignar en el alta una cama reservada por otra persona, porque el alta no mira `bed_reservations` (ver el punto "Cama libre o reservada para él"). El diagrama de estados de la cama (est-06, `docs/modelado/paquete-13-12/02-Diagramas-de-estados-con-guardas.md`) pone como guarda de Reservada → Ocupada "residente = el de la reserva", es decir, solo el residente de la reserva podría ocuparla. ¿El alta debe rechazar (o no listar) una cama con reserva vigente de otra persona? No se resolvió: queda sin cambios hasta la respuesta.

## Adaptación a main (13/12)
- Pedidos por `AuthService.llamar` (cookie HttpOnly + `X-Rupi-Csrf`; un 401 cierra la sesión); sin Bearer.
- `GET /api/residents/available-beds` no se pagina a propósito: es el selector de camas libres de UNA residencia (acotado por sus camas). Las residencias salen de `ResidenciasService.listar`, que hoy lee la primera página; se corrige en el PR de paginación real con filtro en el servidor.

- Mensaje de la cuota (19/12): específico según lo escrito (obligatorio, solo números, hasta 2 decimales, tope 9.999.999.999,99 o mayor a 0), igual que «Cuota nueva» de las cuotas en bloque, en el alta y en la edición (`shared/mensaje-cuota.ts`).
