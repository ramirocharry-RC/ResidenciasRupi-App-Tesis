### HU16 · Ficha de empleados

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios, estructura y configuración · F1.3 Configuración y empleados |
| Casos de uso | CU37 |
| Spec | [Spec-E1-Usuarios.md, sección HU16](../specs/Spec-E1-Usuarios.md) |
| Prioridad / puntos | Could · 3 (Estimado) |
| Módulo / permiso | `empleados` · ver para consultar, modificar para guardar e inactivar |
| Estado | Backend y pantalla P-12 implementados con tests en verde (rama `feat/hu16-empleados`). Falta revisión (QA y código) y aprobación de Ramiro. |

**1. Historia.** Como Administrador (o usuario con permiso en Empleados) quiero cargar, consultar, modificar e inactivar la ficha de cada empleado para tener sus datos personales y su cargo en el sistema.

**2. Criterios de aceptación** (de la spec, sin cambios)
- CA1 [normal]: Dados los datos de un empleado, cuando se guarda la ficha, entonces se puede consultar y modificar.
- CA2 [error]: Dado un empleado con un DNI que ya existe, cuando se guarda, entonces se rechaza con 409 "Ya existe un empleado con ese DNI". Los nombres repetidos se permiten.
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
| extra | CA2 | borde | `HU16_Guarda_DniConPuntosOGuiones_SeNormalizaYDetectaRepetido`, `HU16_Guarda_DniSinNingunNumero_SenalaElCampo` | Verde (15/12, antes rojo) |
| extra | CA2 | normal | `HU16_Guarda_MismoNombreSinDocumento_Permite`, `HU16_Guarda_MismoNombreConDocumentosDistintos_SonPersonasDistintas`, `HU16_Modifica_PonerleElNombreDeOtraFicha_Permite` | Verde (15/12: nombres repetidos permitidos; los dos primeros estaban en rojo) |
| extra | CA2 | error | `HU16_GuardaSimultaneo_MismoDocumento_QuedaUnaSolaFicha` | Verde; escrito después del código, comprobado en rojo quitando el candado (quedaban 3 a 8 fichas) |

Pantalla P-12 (`src/frontend/src/app/empleados.spec.ts`, Vitest con fetch simulado; 11 tests, vistos en rojo con un componente vacío y en verde después):

| Criterio | Test de la pantalla |
|---|---|
| CA1 | muestra la lista (con el token de la sesión); el buscador filtra en el cliente; Editar carga la ficha y guarda con PUT |
| CA2 | un empleado con un DNI repetido se rechaza con el cartel rojo "Ya existe un empleado con ese DNI"; dos personas con el mismo nombre se aceptan |
| CA3 | valida el formulario (nombre y apellido obligatorios, solo espacios = vacío, largos del esquema); muestra el error del backend junto al campo |
| CA4 | al guardar muestra el cartel con el `mensaje` del backend; Inactivar pide confirmación y muestra el cartel |
| D5 / doble envío | solo ver: sin Nuevo, Editar ni Inactivar; visible para Administrador o permiso en empleados; doble clic = un solo pedido |

**4. Notas de desarrollo.**
- Tabla `employees` (sin cambios en `src/db/schema.sql`). Entidad `Empleado` en `Datos/Empleados.cs`; reglas en `Servicios/EmpleadoService.cs`; entrada validada con FluentValidation en `Servicios/EmpleadoValidador.cs`; controlador fino `Controllers/EmpleadosController.cs`.
- Endpoints: `GET /api/empleados` (lista), `GET /api/empleados/{id}` (ficha), `POST /api/empleados` (alta), `PUT /api/empleados/{id}` (modificación), `POST /api/empleados/{id}/inactivar` (baja lógica).
- Control de acceso en el backend con `RequiereModulo("empleados", Ver | Modificar)`; el Administrador tiene acceso total.
- Cada alta, modificación e inactivación escribe una fila en `audit_log` (`table_name = 'employees'`, acciones `crear`, `modificar`, `inactivar`) en la misma transacción; la respuesta trae `mensaje` para el cartel ("Se guardó la ficha de Ana Demo", "Se modificó la ficha de…", "Se inactivó la ficha de…"). El `detail` de `crear` trae los campos de la ficha; el de `modificar` e `inactivar` sigue la convención `{"antes": …, "despues": …}` (la de `seed-test.sql`, HU12 e HU17, que lee HU19 para mostrar "valor anterior → nuevo"): en `modificar`, solo los campos que cambiaron con el nombre de su columna (por ejemplo `{"antes":{"position":"Mantenimiento"},"despues":{"position":"Limpieza"}}`); en `inactivar`, `{"antes":{"is_active":true},"despues":{"is_active":false}}`.
- Un error de validación responde 400 con `errores: [{ campo, mensaje }]` (campo con el nombre que envía la interfaz: `firstName`, `lastName`, `documentNumber`, `phone`, `position`) para mostrarlo junto al campo, como pide P-12.

**5. No incluye.** Liquidación de sueldos; planilla de asistencia; reactivar una ficha inactiva; borrado físico.

**6. Datos de prueba** (inventados): empleado demo "Mantenimiento" en `src/db/seed-test.sql`; en los tests, "Ana Demo" (documento 30111222) y otros nombres de prueba.

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- Obligatorios: nombre y apellido; documento, teléfono y cargo opcionales (spec, sección 7, Deducido del PDF p. 97). Un texto con solo espacios cuenta como vacío. Se guardan sin espacios en los bordes; un opcional vacío se guarda como NULL.
- "Empleado repetido" = mismo número de documento (DNI), cuando se carga. **Decisión de Ramiro 15/12:** se bloquea por DNI y se permiten nombres repetidos (reemplaza la regla del 14/12, que también rechazaba mismo nombre y apellido cuando faltaba el documento). Sin DNI cargado no hay comparación. Se compara contra todas las fichas, activas e inactivas, y ya recortado. **El DNI se normaliza a solo dígitos** (Ramiro 15/12, hallazgo del Probador): 4.192.420, 4-192-420 y 4192420 son el mismo documento; se guarda y se compara así, en el backend y en la pantalla. Un documento escrito sin ningún número se señala en el campo ("El documento debe tener números"). Las fichas guardadas antes de este cambio no se reescriben (solo hay datos de prueba).
- La tabla no tiene índice único de documento y no se cambió el esquema: el doble guardado simultáneo se ordena con un candado de PostgreSQL por documento dentro de la transacción (`pg_advisory_xact_lock`). **Pregunta (Winston/Ramiro):** ¿agregar un índice único parcial `employees(document_number) WHERE document_number IS NOT NULL`? Sería una decisión registrada de cambio de modelo.
- Rutas en español (`/api/empleados`) como el resto del repo (`/api/usuarios`); la spec proponía `/api/employees` como Estimado.
- Inactivar una ficha ya inactiva responde 200 con "La ficha de … ya estaba inactiva" y no escribe audit_log, porque no cambia ningún dato (Estimado). Modificar una ficha inactiva está permitido (la spec no lo prohíbe). **Pregunta:** ¿se puede editar una ficha inactiva?
- Modificar sin cambios (los mismos datos, ya recortados; un opcional vacío que ya era NULL no es un cambio) responde 200 con "La ficha de … no tuvo cambios" y no escribe audit_log, igual que Inactivar sobre una ficha ya inactiva (Estimado).
- Arreglos de la revisión QA del PR #32 (13/12): 1) el detalle de audit_log de `modificar` e `inactivar` pasó a `{"antes": …, "despues": …}` (antes guardaba solo el estado nuevo de la ficha y `{"nombre": …}` al inactivar, y HU19 no podía mostrar el valor anterior); el estado anterior se toma antes de copiar los cambios. 2) Un PUT sin cambios ya no escribe una fila `modificar`. Tests `HU16_ModificaEInactiva_Auditoria_DetalleConAntesYDespues` y `HU16_Modifica_SinCambios_NoAuditaModificar`, vistos en rojo antes del arreglo.
- Largos máximos tomados del esquema (60, 60, 20, 30, 60).
- Pantalla P-12 hecha (`empleados.ts`, `empleados.module.ts`, NgModule propio con Angular Material, ADR-007/008): lista con buscador simple en el cliente (nombre, apellido o documento, sin distinguir mayúsculas ni acentos), alta y modificación en un formulario reactivo con el error junto al campo (el del formulario y el que devuelve el backend en `errores`), Inactivar con confirmación en la misma tarjeta ("¿Inactivar la ficha de …?"), cartel efímero con el `mensaje` del backend y botones deshabilitados mientras hay un pedido en curso. Se muestra al Administrador o a quien tenga permiso ver en `empleados`; Nuevo, Editar e Inactivar solo con permiso modificar (el backend lo controla igual). Las fichas inactivas se listan con estado "Inactivo" y sin botón Inactivar.
- Pantalla, Estimado: la confirmación de inactivar es un recuadro dentro de la tarjeta y no un `MatDialog` (más simple de probar y defender); si se prefiere diálogo de Material es un cambio chico. Editar una ficha inactiva queda habilitado porque el backend lo permite (ver pregunta de arriba).
