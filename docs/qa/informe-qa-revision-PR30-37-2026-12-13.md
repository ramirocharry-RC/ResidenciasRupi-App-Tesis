# Informe de QA (Murat) y revisión de código · PR #30 a #37 · 13/12/2026

Rol: QA y revisión de código (suplente), solo lectura. No se cambió código, no se publicó nada en GitHub.
Este informe está pensado para copiar en la sección de QA de cada historia (regla de docs/roles.md: el informe va en la historia).

## Cómo se verificó
- Por rama, en una copia local: `scripts/check-rules.sh`, `scripts/check-specs.sh`, `schema.sql` + `seed-test.sql` en una base vacía (PostgreSQL 16), `dotnet build -warnaserror`, `dotnet test` con cobertura y `scripts/check-coverage.sh 80`, frontend `npm ci`, tests y build.
- CI de GitHub en cada PR (reglas, base, backend, frontend, e2e, Schemathesis/ZAP).
- Trazabilidad: cada fila de `docs/testing/Matriz-criterio-caso-de-prueba.csv` de la historia tiene su test con el mismo nombre en el código (comprobado con un script, sin faltantes).
- D2 (rojo antes del código): en las 8 ramas el commit `test(...)` en rojo va antes del `feat(...)`.
- Revisión de código: lectura completa del backend de cada historia y el lente "Edge Case Hunter" del flujo `bmad-code-review` (un revisor independiente por PR). Los hallazgos de abajo están comprobados contra el código; lo que no se pudo comprobar se marca.

## Resultados por PR

| PR | Historia | CI | Local (tests / cobertura) | Pantalla | Veredicto |
|---|---|---|---|---|---|
| #30 | HU12 Residencias | verde | 110 ok / 98 % | sí (P-10) | Aprobado con observaciones |
| #31 | HU14 Habitaciones y camas (sobre #30) | verde | 121 ok / 85 % | no | Cambios requeridos |
| #34 | HU06b Alta de residente (sobre #31) | verde | 130 ok / 86 % | no | Cambios requeridos |
| #32 | HU16 Empleados | verde | 109 ok / 98 % | sí (P-12) | Aprobado con observaciones |
| #33 | HU17 Configuración | verde | 109 ok / 92 % | sí (P-11) | Aprobado con observaciones (1 arreglo chico) |
| #35 | HU19 Historial | verde (tras f9cb087) | 105 ok / 98 % | sí (P-09) | Aprobado con observaciones |
| #36 | HU06a Reservas (sobre #34) | verde | 142 ok + 1 omitido / 87 % | no | Cambios requeridos |
| #37 | HU09 Impuestos (sobre #30) | backend verde; pantalla nueva en curso | 124 ok / 98 % (antes de la pantalla) | recién agregada (be66e89) | Pendiente de revisar la pantalla |

Ninguno tiene todavía D8 (revisión aprobada por una persona distinta en el PR) ni la nota de prueba de humo local (D10). Las descripciones de #30, #32, #33 y #35 dicen "pantalla pendiente" y ya está hecha: hay que actualizarlas.

## Hallazgos por PR (archivo:línea → qué cambiar)

### #30 HU12
- Observación: `ResidenciaService.cs` Inactivar cuenta residentes activos sin bloquear camas/asignaciones; con READ COMMITTED, un alta (HU06b) que se confirma entre el conteo y el UPDATE deja la residencia inactiva con un residente. HU06b toma FOR SHARE sobre la residencia, así que con #34 integrado el caso queda cubierto; anotarlo en la historia.
- Observación: `residencias.ts` ~185-188: ante el 409 "ya está inactiva" la pantalla no recarga la lista y sigue mostrando la unidad activa con Inactivar. Sugerencia: recargar ante 409. La historia (sección 7) dice que en todo 409 "la unidad sigue activa", que no es cierto en ese caso.

### #31 HU14 (cambios requeridos)
- Falta la pantalla de habitaciones y tablero de camas (DoD: validación con formularios de Angular, cartel de acción).
- `HabitacionService.cs` DeshabilitarCama (~105-116) bloquea la cama y después inserta audit_log (la FK a business_units pide KEY SHARE), mientras Modificar (~47-48) bloquea la residencia FOR UPDATE y espera la cama: con dos pedidos a la vez PostgreSQL corta por deadlock y responde 500. Cambiar: en DeshabilitarCama bloquear primero la residencia (mismo orden que Modificar).
- `HabitacionService.cs` Modificar (~44): lee la habitación antes de tomar los bloqueos; recargarla después del bloqueo (`db.Entry(h).ReloadAsync()`) para no auditar un "antes" viejo.
- `HabitacionesTests.cs:79`: usa `end_date = 2026-12-31` como "residente que ya se fue", pero esa fecha es futura. Usar una fecha pasada. Pregunta para Ramiro/HU11: si la baja carga una fecha de salida futura, ¿la cama sigue ocupada hasta ese día? Hoy cuenta como libre apenas tiene end_date.
- Doc: la sección 7 dice que `UnidadDeNegocio` está en `Datos/Habitaciones.cs`; ya no (vive en `Datos/Residencias.cs`). Corregir la nota.

### #34 HU06b (cambios requeridos)
- Falta la pantalla P-03 y el E2E de CA1.
- `ResidenteValidadores.cs:42-44`: el email no pasa por `SinControl`; un email con carácter NUL llega a PostgreSQL y da 500 en vez de 400. Agregar `.Must(SinControl)` al email.
- Pregunta abierta compartida con HU06a: hoy se puede asignar a otra persona una cama reservada (est-06 dice que solo al residente de la reserva).

### #32 HU16
- `EmpleadoService.cs` Modificar e Inactivar: el detalle de audit_log no usa `{"antes":…, "despues":…}`, así que HU19 no puede mostrar "valor anterior → nuevo" para empleados (HU19 CA1). Guardar el estado anterior antes de `Copiar` y serializar antes/después (como HU12 e HU17).
- `EmpleadoService.cs` Modificar: un PUT sin cambios escribe igual una fila "modificar"; Inactivar ya evita eso. Opcional: no auditar si `!db.ChangeTracker.HasChanges()`.

### #33 HU17
- `ConfiguracionService.cs:44`: en la edición de un grupo, si el pedido no trae `isHeader`, se pisa con `false` y queda auditado como cambio. Cambiar: `RuleFor(x => x.IsHeader).NotNull()` en el validador de edición, o conservar el valor actual si viene nulo.
- `configuracion.ts` ~310: si se toca Editar en una fila, después Inactivar/Activar en la misma fila y luego Guardar, el PUT manda el `isActive` viejo y deshace el cambio. Cancelar la edición o actualizar el estado al cambiarlo.
- `menu.service.ts:24`: el comentario dice que un cambio de permisos se ve sin volver a ingresar, pero el menú solo se pide al iniciar sesión. Corregir el comentario o recargar el menú ante un 403.
- 7 preguntas abiertas en la historia para Ramiro (borrado físico de operaciones y monedas, cabecera, nombres únicos, etc.).

### #35 HU19
- E2E corregido en f9cb087 (el filtro ya no se llama "Usuario"). CI verde.
- `HistorialService.cs:58` + validador: `to=9999-12-31` pasa la validación y `AddDays(1)` lanza excepción → 500. Agregar tope a `To` en `HistorialFiltroValidator`.

### #36 HU06a (cambios requeridos)
- D1: el test de HU06a1 CA3 (seña) está omitido (Skip) hasta que Ramiro y Winston decidan dónde se guarda la seña (pregunta P1). Sin esa decisión la historia no cumple la DoD.
- Falta la pantalla P-06.
- `ReservaService.cs` ~33-41: no toma FOR SHARE sobre la residencia (HU06b sí); una inactivación simultánea deja una reserva en una residencia inactiva. Tomar el mismo bloqueo que `ResidenteService.DarDeAlta`.
- Doc (sección 4): dice que `Residente` está mapeado en `Datos/Reservas.cs` y que `RupiDbContext` suma "2 DbSet y 2 tablas"; en el código hay uno solo (`Reservas`) y `Residente` vive en `Datos/Residentes.cs`. Corregir la nota.

### #37 HU09
- Backend: verde y sin hallazgos que bloqueen. Observación: `ParaPagar` toma como pendiente solo `paid_date` nulo; un pago parcial (cuando exista HU09c) desaparece de "Para pagar". Anotarlo para HU09c.
- La pantalla se agregó en be66e89 (después de esta revisión): falta revisarla.

## Transversales
- **401 sin manejo en el frontend:** ninguna pantalla vuelve al login cuando el token vence o se revoca; queda la sesión abierta y cada pedido falla con un cartel. El e2e "sesión vencida" de ataque.e2e.ts pasaba en main de casualidad (encontraba otro campo "Usuario"). Conviene una historia o PR aparte (por ejemplo, en `AuthService`: ante 401, `sesion.set(null)`).
- **400 automático en inglés:** cuando el cuerpo no se puede leer (JSON roto, texto en un número, fecha inválida), ASP.NET Core responde su ProblemDetails en inglés, sin `mensaje` ni `errores[{campo, mensaje}]`. Afecta a todas las historias; HU19 ya lo anota. Se arregla una vez en `Program.cs` con `InvalidModelStateResponseFactory`.
- **Conflictos de merge:** #30, #32, #33 y #35 tocan las mismas líneas de `Program.cs`, `RupiDbContext.cs`, `app-module.ts` y `app.html`. Al mergear uno, los otros quedan en conflicto (son líneas que se suman, fáciles de resolver) y el CI tiene que volver a correr. Orden sugerido: #30 primero (la base de #31, #34, #36 y #37), después #35, #32 y #33, actualizando cada uno con main antes del siguiente.

---

## Addendum (08:45 UTC): pantallas nuevas de #31, #34, #36 y #37

Commits revisados: #31 e66deec, #34 08fcfc6, #36 e3774b4, #37 be66e89. Los hallazgos de backend del informe principal en #31, #34 y #36 siguen abiertos (no hubo cambios en esos servicios).

### #37 HU09 (pantalla Impuestos y servicios)
Local: check-rules, check-specs, schema+seed 0; 124 tests backend, cobertura 98 %; frontend lint, 4 archivos de test y build en verde. Contrato con el backend correcto (rutas, campos, `errores[{campo,mensaje}]`, 409 con `requiereConfirmacion`).
- impuestos.ts:165 y :302: `input type="month"` no existe en Firefox ni Safari de escritorio; ahí es texto libre, "03/2027" queda inválido con el mensaje "El período es obligatorio". Usar selector de mes y año o al menos hint "AAAA-MM" y mensaje de formato. Observación importante.
- impuestos.ts:70 e impuestos.service.ts:61-66: si falla la carga, la lista queda `[]` y se ve "No hay nada para pagar" cuando en realidad hubo error. Distinguir error de vacío.
- impuestos.ts:195-205 y :388-391: la pregunta de importe cero no se borra si el usuario cambia importe o período; "Cargar igual" manda los valores nuevos con `confirmarImporteCero: true`. Limpiar la pregunta en `valueChanges`.
- impuestos.ts:401: todo 409 va al campo Período, también el de servicio inactivo (ImpuestoService.cs:101).
- impuestos.spec.ts:403-404: la aserción de "sin modificar no pide unidades" pasa con cualquier permiso.
Veredicto: aprobado con observaciones.

### #31 HU14 (pantalla Habitaciones y camas)
Local: todo en 0; 121 tests, cobertura 85 %; frontend verde.
- HabitacionService.cs:148-155 + habitaciones.ts:141-142: `vacio` cuenta solo camas activas; si se deshabilitan todas las camas de una residencia, `habitaciones` vuelve `[]` y la pantalla ya no muestra las habitaciones para editarlas, y crear otra con el mismo número da 409. Devolver siempre `habitaciones` y calcular `vacio` por habitaciones.
- habitaciones.ts:278-283: `cargarCamas` no descarta respuestas viejas; cambiando rápido de residencia se ven camas de otra y "Nueva habitación" crea en la elegida.
- habitaciones.ts:363-365: el 409 se ubica buscando "ocupada" en el texto; pedir un `campo` al backend.
- habitaciones.ts:387-390: ante 409/404 al deshabilitar no se recarga; la cama sigue "libre".
- habitaciones.spec.ts:99: el test del período por defecto no fija la fecha (usar `vi.setSystemTime`).
Veredicto: sigue en cambios requeridos (deadlock en DeshabilitarCama, test con 2026-12-31 y doc del informe principal, más el punto de `vacio`).

### #34 HU06b (pantalla P-03 Alta de residente)
Formulario alineado con el validador (largos, formatos, cuota hasta 9.999.999.999,99, fecha sin `new Date`, descarte de respuestas viejas, doble clic).
- alta-residente.ts:209/213: las residencias salen de `GET /api/business-units` ("ver" en residencias); quien tiene solo "modificar" en residentes no puede dar altas. La historia ya lo deja como pregunta para Ramiro.
- alta-residente.ts:121/193 y ResidenteValidadores.cs:33: fecha de inicio sin límites; un año de 5 dígitos da 400 ProblemDetails sin `mensaje`.
- alta-residente.ts:135-136: los campos quedan editables mientras guarda; usar `form.disable()`.
- Sigue abierto: ResidenteValidadores.cs:42-44, email sin `SinControl`. Sigue sin E2E de CA1.
Veredicto: cambios requeridos (email y E2E), pantalla aprobada con observaciones.

### #36 HU06a (pantalla P-06 Reservas)
- reservas.ts:186 y 200-209: al cambiar de residencia no se limpian `camas` ni `bedId` hasta que vuelve la respuesta; el formulario queda válido con una cama de la residencia anterior y se puede enviar. Hacer `camas.set([])` y `bedId.setValue(null)` antes de pedir.
- reservas.ts:205: cualquier fallo de availability pasa para siempre al modo "cama a mano", no solo el 403.
- reservas.service.ts:71: la lista de camas viene de availability, que ignora `bed_reservations`; ofrece camas ya reservadas que dan 409.
- reservas.ts:177/180: en modo manual `bedId` acepta decimales y valores mayores a int32 (400 ProblemDetails sin `errores`).
- reservas.ts:211-217: `consultar()` no descarta respuestas viejas.
- Sigue abierto: CA3 seña (P1 de Ramiro), FOR SHARE en ReservaService.cs ~33, código de módulo `reservas` fuera de `MODULOS` en auth.service.ts.
Veredicto: cambios requeridos.

---

## Addendum 2 (08:55 UTC): arreglos del dev

CI en verde en las 8 cabezas: #30 da64002, #31 79539f5, #32 1aec5eb, #33 3344fd8, #34 8a77610, #35 b33d4a0, #36 cb40eae, #37 5ca6c18. Revisé cada commit de arreglo:

- #30 da64002: la pantalla recarga la lista ante un 409 al inactivar, con test. Resuelto.
- #31 c67d409: DeshabilitarCama bloquea primero la residencia (mismo orden que Modificar), Modificar recarga la habitación después de los bloqueos, el test usa 2026-11-30 y la doc está corregida. Tests deterministas nuevos de deadlock y del "antes" vigente. Resuelto. Sigue abierto: `vacio` por camas activas (habitaciones que desaparecen al deshabilitar todas las camas) y observaciones de pantalla.
- #32 1aec5eb: audit_log con `{antes, despues}` solo de los campos cambiados, Inactivar con `is_active true→false`, y sin fila `modificar` cuando no hay cambios. Resuelto.
- #33 be57149 + 5c38e13 + 3344fd8: `isHeader` obligatorio al editar (400 con campo), estado de la fila en edición no se pisa al guardar, comentario de menu.service.ts corregido. Resuelto.
- #34 87f213f: `SinControl` en el email con test (NUL y BEL). Resuelto. Sigue abierto: E2E de CA1 y observaciones de pantalla.
- #35 b33d4a0: tope 31/12/2100 en from y to, 400 con `errores[{campo,mensaje}]`. Resuelto.
- #36 262d867: FOR SHARE sobre la residencia antes del FOR UPDATE de la cama, con test determinista. Resuelto. Sigue abierto: CA3 seña (P1), lista de camas con valor viejo al cambiar de residencia (reservas.ts:186-209) y el resto de observaciones de pantalla.

Orden de bloqueos ahora coherente en todo el backend: residencia, después cama.

Nota sobre D2: en los arreglos el test y el código van en el mismo commit; el mensaje dice que se vio en rojo antes. Para la DoD alcanza como test complementario, pero no queda demostrado en el historial.

### Veredictos actualizados
| PR | Veredicto | Para merge según DoD falta |
|---|---|---|
| #30 HU12 | Aprobado | D8 (aprobación en el PR) y D10 (nota de humo) |
| #32 HU16 | Aprobado | D8, D10 |
| #33 HU17 | Aprobado | D8, D10; 7 preguntas abiertas de Ramiro |
| #35 HU19 | Aprobado | D8, D10 |
| #37 HU09 | Aprobado con observaciones (pantalla) | D8, D10 |
| #31 HU14 | Aprobado con observaciones (`vacio`, pantalla) | D8, D10 |
| #34 HU06b | Aprobado con observaciones; falta E2E de CA1 | E2E, D8, D10, pregunta de permisos |
| #36 HU06a | Cambios requeridos: CA3 omitido (P1) y cama vieja en el formulario | P1 de Ramiro, arreglo de reservas.ts, D8, D10 |

---

## Addendum 3 (09:00 UTC): segunda tanda de arreglos

CI verde: #31 8f60a24, #34 fa9165d, #36 34c53ca, #37 83ff751.
- #31 8f60a24: availability devuelve siempre las habitaciones (también sin camas activas), mensaje "no tiene camas habilitadas" vs "cargadas"; pantalla muestra habitaciones aparte del estado vacío y `cargarCamas` descarta respuestas viejas. Tests nuevos. Resuelto.
- #34 cdbf214 + df6b1b4: formulario deshabilitado mientras guarda; E2E de CA1 (`e2e/residentes.e2e.ts`) corrido y en verde en el job e2e de CI. Tarda 1,2 min (probablemente espera el límite de intentos del login); observación menor.
- #36 30e3fb5: al cambiar de residencia se vacían camas y cama elegida antes de pedir; solo un 403 pasa a "cama a mano", otros errores muestran cartel. Tests nuevos. Resuelto.
- #37 83ff751: período con selector de mes y año (2000-2100), error visible si falla "Para pagar". Resuelto.

### Veredictos actualizados
| PR | Veredicto | Para merge según DoD falta |
|---|---|---|
| #30 HU12 | Aprobado | D8, D10 |
| #31 HU14 | Aprobado | D8, D10 |
| #32 HU16 | Aprobado | D8, D10 |
| #33 HU17 | Aprobado | D8, D10; 7 preguntas abiertas |
| #34 HU06b | Aprobado | D8, D10; pregunta de permisos (residencias para el alta) |
| #35 HU19 | Aprobado | D8, D10 |
| #36 HU06a | Cambios requeridos solo por CA3 (seña, test omitido) | P1 de Ramiro; D8, D10 |
| #37 HU09 | Aprobado | D8, D10 |

Quedan como observaciones no bloqueantes las de pantalla del addendum 1 que no se tocaron (por ejemplo, 409 de servicio inactivo en Período en HU09, fecha de inicio sin límites en HU06b, camas ya reservadas ofrecidas en P-06).

---

## Addendum 4 (09:10 UTC): PR nuevos #38 y #39 (arreglos transversales)

### #38 fix/sesion-vencida-401 (f329c71)
Local: check-rules, check-specs, schema+seed 0; 101 tests backend, 98 %; frontend lint, 3 archivos de test y build en verde. D2: test en rojo en commit previo (2f2fc7c).
- auth.service.ts: `llamar()` público; ante 401 con sesión llama a `sesionVencida()`, que limpia la sesión y muestra "Tu sesión venció. Ingresá de nuevo."; un 401 tardío no cierra una sesión nueva. Correcto.
- ataque.e2e.ts:121 y :135: solo se hace exacto `getByLabel('Usuario', { exact: true })`. Revisado como QA: no cambia lo que prueba y deja de pasar por casualidad. Aceptado.
- Observación menor: Salir con el token ya vencido da 401 en `/api/auth/logout`; se ve un instante "Tu sesión venció" y enseguida "Sesión cerrada". Inofensivo.
- Dependencia: las pantallas de #30 a #37 tienen su propio `fetch`; al actualizarlas con main tienen que pasar por `auth.llamar` o llamar a `auth.sesionVencida()` ante un 401. Conviene mergear #38 antes.
- **CI rojo en e2e** (ataque.e2e.ts:125, "servidor caído", timeout de 120 s esperando "Usuario (hasta 20 caracteres)"). Causa: ahora el test 11 (sesión vencida) sí vuelve al login, y el test 12 comparte la misma página y llama a `crear` sin volver a ingresar. Arreglo: en ataque.e2e.ts:126, al empezar el test "servidor caído", agregar `await conSesion(page);` antes de `page.route(...)`. No cambia lo que prueba.
Actualización 09:12 UTC: arreglado en 154249f exactamente así; CI completo en verde.
Veredicto: aprobado.

### #39 fix/errores-formato-espanol (dedb7e3)
Local: todo en 0; 109 tests, 98 %. D2: test en rojo en commit previo (4ecd0c0).
- Program.cs: `InvalidModelStateResponseFactory = ErroresDeFormato.Respuesta`. 400 en español con `mensaje` y `errores[{campo,mensaje}]`, sin texto original ni `$.`. Campos limpiados de caracteres de control y cortados a 100.
- Pregunta del dev para Ramiro: JSON plano (como el resto) vs ProblemDetails RFC 9457 que pide el documento del Ingeniero jefe.
- No afecta los 400 de FluentValidation.
Veredicto: aprobado.

Orden de merge sugerido: #38 y #39 primero (tocan main en lugares que no chocan con #30-#37 salvo Program.cs en #39, adición de una línea), después #30, #35, #32, #33 y la pila #31 → #34 → #36, y #37 (que ya trae #30).
