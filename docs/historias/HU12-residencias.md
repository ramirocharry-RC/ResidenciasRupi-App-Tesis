### HU12 · Residencias / unidades de negocio: HU12a Crear unidad de negocio · HU12b Inactivar residencia conservando historial

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios, estructura y configuración · F1.2 Residencias, habitaciones y camas |
| Casos de uso | CU04 (HU12a), CU05 (HU12b) |
| Spec | [Spec-E1-Usuarios.md](../specs/Spec-E1-Usuarios.md), secciones HU12a y HU12b |
| Módulo / permiso | residencias · ver para consultar, modificar para crear e inactivar |
| Estado | Backend y pantalla P-10 implementados con tests en verde (rama feat/hu12-residencias). Falta revisión (QA y código) y aprobación de Ramiro |

**1. Historia.** Como Administrador (o usuario con permiso modificar en Residencias) quiero dar de alta residencias y kioscos e inactivarlos sin borrarlos, para que aparezcan en los selectores mientras están en uso y su historial siga disponible cuando cierran.

**2. Criterios de aceptación** (copiados de la spec)
- HU12a CA1 [normal]: Dado el Administrador, cuando crea una residencia o kiosco con nombre y tipo, entonces queda activa en los selectores.
- HU12a CA2 [error]: Dado un nombre repetido, cuando se guarda, entonces se rechaza.
- HU12a CA3 [borde]: Dado un tipo no válido, cuando se guarda, entonces se señala el campo.
- HU12a CA4 [normal]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.
- HU12b CA1 [normal]: Dada una residencia sin residentes activos, cuando se inactiva, entonces deja de aparecer en Camas y conserva su historial.
- HU12b CA2 [error]: Dada una residencia con residentes activos, cuando se intenta inactivar, entonces se avisa y no se inactiva.
- HU12b CA3 [borde]: Dada una residencia inactiva, cuando se consultan informes históricos, entonces sus datos siguen visibles.
- HU12b CA4 [normal]: igual a HU12a CA4, para la inactivación.

**3. Tabla de tests** (`src/backend/Rupi.Api.Tests/ResidenciasTests.cs`, contra PostgreSQL real)

| Test | Criterio | Tipo | Nombre | Estado |
|---|---|---|---|---|
| T-HU12a-1 | HU12a CA1 | normal | `HU12a_CreaResidenciaKioscoNombre_Administrador_QuedaActivaSelectores` | Verde |
| T-HU12a-2 | HU12a CA2 | error | `HU12a_Guarda_NombreRepetido_Rechaza` | Verde |
| T-HU12a-3 | HU12a CA3 | borde | `HU12a_Guarda_TipoNoValido_SenalaCampo` | Verde |
| T-HU12a-4 | HU12a CA4 | normal | `HU12a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Verde |
| T-HU12b-1 | HU12b CA1 | normal | `HU12b_Inactiva_ResidenciaSinResidentesActivos_DejaAparecerCamasConserva` | Verde |
| T-HU12b-2 | HU12b CA2 | error | `HU12b_IntentaInactivar_ResidenciaResidentesActivos_AvisaNoInactiva` | Verde |
| T-HU12b-3 | HU12b CA3 | borde | `HU12b_ConsultanInformesHistoricos_ResidenciaInactiva_SusDatosSiguenVisibles` | Verde (con límite, ver 7) |
| T-HU12b-4 | HU12b CA4 | normal | `HU12b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Verde |
| extra (D5) | RNF02 | error | `HU12_ModificaResidencias_UsuarioSinPermisoModificar_BackendRechaza` | Verde |

Los tests se vieron en rojo (404, sin endpoint) en un commit previo al de la implementación.

**4. Notas de desarrollo.**
- Tabla: `business_units` (sin cambios en `schema.sql`). Para contar residentes activos se leen `residents`, `bed_assignments`, `beds` y `rooms` con SQL de solo lectura (no se mapean como entidades para no pisar HU14).
- Endpoints:
  - `GET /api/business-units` (ver): selector, solo unidades activas, ordenadas por nombre. Con `?incluirInactivas=true` incluye las inactivas.
  - `GET /api/business-units/{id}` (ver): una unidad, activa o inactiva.
  - `POST /api/business-units` (modificar): `{ name, unitType }`. 201 con `{ id, mensaje }`; 409 si el nombre ya existe; 400 con `{ mensaje, errores: [{ campo, mensaje }] }`.
  - `POST /api/business-units/{id}/deactivate` (modificar): 200 con `{ mensaje }`; 409 si tiene residentes activos (el mensaje dice cuántos y viene `residentesActivos`) o si ya estaba inactiva; 404 si no existe.
- Archivos: `Datos/Residencias.cs` (entidad `UnidadDeNegocio`), `Servicios/ResidenciaService.cs`, `Servicios/ResidenciaValidadores.cs`, `Controllers/ResidenciasController.cs`. Compartidos tocados: `RupiDbContext.cs` (un DbSet y su tabla) y `Program.cs` (registro del servicio).
- audit_log: `crear` con nombre, tipo y estado; `inactivar` con `{"antes":{"is_active":true},"despues":{"is_active":false}}`. En ambos `business_unit_id` = la unidad. El alta o la inactivación y su fila de auditoría van en la misma transacción.

**5. No incluye.** Alta masiva; borrado físico; reactivar; editar nombre o tipo (la maqueta P-10 muestra "Editar", pero no está en HU12).

**6. Datos de prueba** (inventados): "Residencia demo 1" (residencia), "Kiosco demo" (kiosco), tipo "hotel" y nombre vacío (rechazados); residencia con 2 residentes históricos (asignación terminada) que se inactiva; residencia con 2 residentes activos que no se inactiva. Residentes, habitaciones, camas y movimientos de caja se insertan directo en la base en los tests (sus ABM son otras historias).

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- **Nombre repetido** (Deducido, por analogía con `user_name` de HU01): se compara sin distinguir mayúsculas y sin espacios de los bordes, y también contra las unidades inactivas (si no, un informe histórico mostraría dos unidades con el mismo nombre). Pregunta para Ramiro: ¿se puede reutilizar el nombre de una residencia inactiva?
- **Sin índice único en la base**: `schema.sql` no tiene UNIQUE en `business_units.name` y no se agregó (sería un cambio de modelo sin decisión registrada). Las altas se serializan con `pg_advisory_xact_lock` para que dos "Guardar" simultáneos no dupliquen. Propuesta: índice único `lower(trim(name))`, a decidir. La concurrencia no tiene test propio.
- **Tipo**: solo `residencia` o `kiosco` exactos (en minúscula), como `ck_unit_type`. El error señala el campo `unitType`.
- **Residente activo de una residencia** (Deducido; los residentes no tienen columna de residencia en el esquema): residente con `is_active` y asignación de cama vigente (`end_date` nulo) en una cama de una habitación de esa unidad. Pregunta: ¿una reserva de cama para el año siguiente (`bed_reservations`) también impide inactivar? Hoy no la impide.
- **Cartel de CA2**: "La residencia X tiene N residentes activos: no se puede inactivar" (la spec dice que el cartel indica cuántos, Estimado).
- **Inactivar una unidad ya inactiva**: 409 "… ya está inactiva", sin nueva fila de auditoría (Deducido).
- **Inactivar no bloquea camas ni asignaciones** (observación de la revisión QA del PR #30): `Inactivar` toma `FOR UPDATE` sobre la unidad y cuenta los residentes activos, pero no bloquea camas ni asignaciones. Con READ COMMITTED, un alta de residente (HU06b) que se confirmara entre el conteo y el UPDATE dejaría la unidad inactiva con un residente. HU06b toma `FOR SHARE` sobre la residencia al asignar la cama, que choca con el `FOR UPDATE` de Inactivar, así que una vez integrado HU06b (#34) el caso queda cubierto. No tiene test de concurrencia propio.
- **Permisos** (Estimado): consultar pide "ver" en `residencias`; crear e inactivar, "modificar". Pregunta: los selectores de otros módulos (Caja, Camas) van a necesitar la lista de unidades activas; ¿alcanza con "ver" en el módulo propio o se exige "ver" en Residencias? Hoy se exige "ver" en Residencias.
- **Límite de HU12b CA1 ("deja de aparecer en Camas")**: la consulta de camas es HU14b y todavía no existe. Se prueba que la unidad inactiva desaparece del selector de unidades activas (`GET /api/business-units`), que es el que alimentará Camas, y que sus habitaciones, camas y asignaciones siguen en la base. Cuando exista HU14b, su consulta debe filtrar unidades inactivas.
- **Límite de HU12b CA3 ("informes históricos")**: todavía no hay informes ni vistas SQL. Se prueba que la unidad inactiva sigue consultable por id y en la lista con inactivas, y que sus movimientos de caja siguen en la base. Cuando existan los informes, agregar el test contra la vista.
- **Pantalla P-10 Residencias** (hecha, `src/frontend/src/app/residencias.ts`, `residencias.module.ts`, `residencias.service.ts`; tests en `residencias.spec.ts`, 15 pruebas con Vitest y `fetch` simulado, vistas en rojo en un commit previo). Sigue la maqueta `docs/modelado/paquete-13-12/diagramas/p10-residencias.png`:
  - Lista (Nombre, Tipo, Estado, Acciones) con Angular Material; por defecto solo activas, con la casilla "Ver inactivas" (`?incluirInactivas=true`) las inactivas aparecen en gris y sin acción.
  - "Nueva residencia" abre el formulario reactivo: nombre obligatorio, no solo espacios, hasta 100; tipo residencia o kiosco (lista desplegable). Los errores del backend (400 `errores[{campo,mensaje}]`) se muestran junto a su campo; el 409 de nombre repetido, junto a Nombre y en el cartel rojo.
  - "Inactivar" pide confirmación ("¿Inactivar X? No se borra nada: deja de mostrarse y conserva su historial."). Con 409 se muestra el `mensaje` del backend en el cartel rojo, además queda escrito en la pantalla (el cartel es efímero) y la lista se recarga. Con residentes activos la unidad sigue activa; con "ya está inactiva" (otra sesión la inactivó mientras la pantalla mostraba la lista vieja) la unidad ya no aparece como activa después de recargar.
  - Cartel (MatSnackBar, 5 s) con el `mensaje` del backend en cada acción. Botones deshabilitados mientras hay un pedido en curso: el doble clic envía un solo pedido.
  - Visible para el Administrador o con permiso "ver" en `residencias`; con solo "ver", "Nueva residencia" e "Inactivar" quedan deshabilitados (el backend responde 403 igual). Sin permiso, la pantalla no se muestra ni pide datos. La pantalla decide su visibilidad por sí misma, así `app.html` solo suma `<app-residencias />`.
  - No incluye "Editar" de la maqueta (fuera de HU12).
  - `npm run build` avisa que el paquete inicial (598 kB) supera el presupuesto de advertencia de 500 kB de `angular.json` (antes 442 kB; el error es a 1 MB). Lo suman los módulos de Material de tabla, lista desplegable y casilla. No se cambió el presupuesto (es configuración): a decidir si se sube o se cargan las pantallas de forma diferida.
- **Arreglos de la revisión QA del PR #30** (13-12): la pantalla recarga la lista ante un 409 al inactivar (antes, con "ya está inactiva" seguía mostrando la unidad activa con el botón Inactivar). Test nuevo en `residencias.spec.ts`, visto en rojo antes del arreglo. Se corrigió la nota de la pantalla que decía que en todo 409 la unidad sigue activa.
- Preguntas abiertas de la spec: ninguna en HU12a; HU12b figura como resuelta (Deducido).
