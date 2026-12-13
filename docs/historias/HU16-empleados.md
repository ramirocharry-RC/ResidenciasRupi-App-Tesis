### HU16 · Ficha de empleados

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios, estructura y configuración · F1.3 Configuración y empleados |
| Casos de uso | CU37 |
| Spec | [Spec-E1-Usuarios.md, sección HU16](../specs/Spec-E1-Usuarios.md) |
| Prioridad / puntos | Could · 3 (Estimado) |
| Módulo / permiso | `empleados` · ver para consultar, modificar para guardar e inactivar |
| Estado | Backend implementado con tests en verde (rama `feat/hu16-empleados`). Pantalla P-12 pendiente. Falta revisión (QA y código) y aprobación de Ramiro. |

**1. Historia.** Como Administrador (o usuario con permiso en Empleados) quiero cargar, consultar, modificar e inactivar la ficha de cada empleado para tener sus datos personales y su cargo en el sistema.

**2. Criterios de aceptación** (de la spec, sin cambios)
- CA1 [normal]: Dados los datos de un empleado, cuando se guarda la ficha, entonces se puede consultar y modificar.
- CA2 [error]: Dado un empleado repetido, cuando se guarda, entonces se rechaza.
- CA3 [borde]: Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (Ramiro 13/12).

**3. Tabla de tests** (`src/backend/Rupi.Api.Tests/EmpleadosTests.cs`, contra PostgreSQL real)

| Test | Criterio | Tipo | Nombre | Estado |
|---|---|---|---|---|
| T-HU16-1 | CA1 | normal | `HU16_GuardaFicha_DatosEmpleado_PuedeConsultarModificar` | Verde (antes rojo) |
| T-HU16-2 | CA2 | error | `HU16_Guarda_EmpleadoRepetido_Rechaza` | Verde (antes rojo) |
| T-HU16-3 | CA3 | borde | `HU16_Guarda_CampoObligatorioVacio_SenalaCampo` | Verde (antes rojo) |
| T-HU16-4 | CA4 | normal | `HU16_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Verde (antes rojo) |
| extra (DoD D5) | permisos | error | `HU16_IntentaGuardar_UsuarioSoloVerOSinPermiso_BackendRechaza` | Verde (antes rojo) |
| extra | — | error | `HU16_ModificaOInactiva_EmpleadoInexistente_Devuelve404` | Verde (en rojo pasaba de casualidad: la ruta no existía y daba 404) |
| extra | CA3 | borde | `HU16_Guarda_CampoMasLargoQueLaBase_SenalaCampo` | Verde (antes rojo) |
| extra | CA2 | error | `HU16_GuardaSimultaneo_MismoDocumento_QuedaUnaSolaFicha` | Verde; escrito después del código, comprobado en rojo quitando el candado (quedaban 3 a 8 fichas) |

**4. Notas de desarrollo.**
- Tabla `employees` (sin cambios en `src/db/schema.sql`). Entidad `Empleado` en `Datos/Empleados.cs`; reglas en `Servicios/EmpleadoService.cs`; entrada validada con FluentValidation en `Servicios/EmpleadoValidador.cs`; controlador fino `Controllers/EmpleadosController.cs`.
- Endpoints: `GET /api/empleados` (lista), `GET /api/empleados/{id}` (ficha), `POST /api/empleados` (alta), `PUT /api/empleados/{id}` (modificación), `POST /api/empleados/{id}/inactivar` (baja lógica).
- Control de acceso en el backend con `RequiereModulo("empleados", Ver | Modificar)`; el Administrador tiene acceso total.
- Cada alta, modificación e inactivación escribe una fila en `audit_log` (`table_name = 'employees'`, acciones `crear`, `modificar`, `inactivar`) en la misma transacción; la respuesta trae `mensaje` para el cartel ("Se guardó la ficha de Ana Demo", "Se modificó la ficha de…", "Se inactivó la ficha de…").
- Un error de validación responde 400 con `errores: [{ campo, mensaje }]` (campo con el nombre que envía la interfaz: `firstName`, `lastName`, `documentNumber`, `phone`, `position`) para mostrarlo junto al campo, como pide P-12.

**5. No incluye.** Liquidación de sueldos; planilla de asistencia; reactivar una ficha inactiva; borrado físico.

**6. Datos de prueba** (inventados): empleado demo "Mantenimiento" en `src/db/seed-test.sql`; en los tests, "Ana Demo" (documento 30111222) y otros nombres de prueba.

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- Obligatorios: nombre y apellido; documento, teléfono y cargo opcionales (spec, sección 7, Deducido del PDF p. 97). Un texto con solo espacios cuenta como vacío. Se guardan sin espacios en los bordes; un opcional vacío se guarda como NULL.
- "Empleado repetido" = mismo número de documento, cuando se carga (spec, sección 7, Estimado). Se compara contra todas las fichas, activas e inactivas, y ya recortado. Sin documento no se controla repetición (dos fichas "Sin Documento" se aceptan). **Pregunta para Ramiro:** ¿se compara también contra fichas inactivas? ¿Hay que normalizar puntos o guiones del documento (30.111.222 = 30111222)? Hoy no se normalizan.
- La tabla no tiene índice único de documento y no se cambió el esquema: el doble guardado simultáneo se ordena con un candado de PostgreSQL por documento dentro de la transacción (`pg_advisory_xact_lock`). **Pregunta (Winston/Ramiro):** ¿agregar un índice único parcial `employees(document_number) WHERE document_number IS NOT NULL`? Sería una decisión registrada de cambio de modelo.
- Rutas en español (`/api/empleados`) como el resto del repo (`/api/usuarios`); la spec proponía `/api/employees` como Estimado.
- Inactivar una ficha ya inactiva responde 200 con "La ficha de … ya estaba inactiva" y no escribe audit_log, porque no cambia ningún dato (Estimado). Modificar una ficha inactiva está permitido (la spec no lo prohíbe). **Pregunta:** ¿se puede editar una ficha inactiva?
- Largos máximos tomados del esquema (60, 60, 20, 30, 60).
- Pendiente: pantalla P-12 en Angular (lista con buscar, formulario con errores junto al campo, carteles). No se hizo en esta pasada.
