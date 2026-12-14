# HU17 · Configuración: operaciones y grupos de caja (HU17a), monedas y menús (HU17b)

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios, estructura y configuración · F1.3 Configuración y empleados |
| Casos de uso | CU38 (HU17a), CU39 (HU17b) |
| Spec | [Spec-E1-Usuarios.md](../specs/Spec-E1-Usuarios.md), secciones HU17a y HU17b |
| Prioridad / puntos | Must · 5 (HU17a 3 + HU17b 2, Estimado) |
| Módulo / permiso | configuracion · modificar (M) |
| Estado | Backend y pantalla P-11 implementados con tests en verde (rama `feat/hu17-catalogos`, sin PR todavía). Definition of Ready "pendiente de aprobar por Ramiro" según la spec |

## 1. Historia
Como Administrador quiero mantener los catálogos de caja (grupos y operaciones, monedas y cuentas bancarias) para que estén disponibles al registrar movimientos de caja; y quiero que el menú muestre a cada usuario solo los módulos que tiene permitidos.

## 2. Criterios de aceptación
**HU17a**
- CA1 [normal]: Dado el Administrador, cuando define una operación y su grupo, entonces queda disponible al registrar caja.
- CA2 [error]: Dada una operación en uso, cuando se intenta borrar, entonces se rechaza.
- CA3 [borde]: Dado un grupo sin operaciones, cuando se inactiva, entonces deja de ofrecerse.
- CA4 [normal]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.

**HU17b**
- CA1 [normal]: Dado el Administrador, cuando agrega una moneda, entonces queda disponible en caja.
- CA2 [error]: Dada una moneda en uso, cuando se intenta borrar, entonces se rechaza.
- CA3 [borde]: Dado un menú, cuando se configura, entonces solo muestra los módulos con permiso.
- CA4 [normal]: igual que HU17a CA4.

## 3. Tabla de tests
Todos en `src/backend/Rupi.Api.Tests/ConfiguracionTests.cs`, contra PostgreSQL real (API completa con `RupiFactory`). La matriz propone nivel "Unidad" para algunos; se escribieron como integración, igual que HU01.

| Test | Criterio | Tipo | Nombre | Estado |
|---|---|---|---|---|
| T-HU17a-1 | HU17a CA1 | normal | `HU17a_DefineOperacionSuGrupo_Administrador_QuedaDisponibleRegistrarCaja` | Verde (incluye 403 sin permiso modificar) |
| T-HU17a-2 | HU17a CA2 | error | `HU17a_IntentaBorrar_OperacionUso_Rechaza` | Verde |
| T-HU17a-3 | HU17a CA3 | borde | `HU17a_Inactiva_GrupoSinOperaciones_DejaOfrecerse` | Verde |
| T-HU17a-4 | HU17a CA4 | normal | `HU17a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Verde |
| T-HU17b-1 | HU17b CA1 | normal | `HU17b_AgregaMoneda_Administrador_QuedaDisponibleCaja` | Verde (incluye 403, 3 letras y repetida) |
| T-HU17b-2 | HU17b CA2 | error | `HU17b_IntentaBorrar_MonedaUso_Rechaza` | Verde |
| T-HU17b-3 | HU17b CA3 | borde | `HU17b_Configura_Menu_SoloMuestraModulosPermiso` | Verde |
| T-HU17b-4 | HU17b CA4 | normal | `HU17b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Verde |

Los 8 tests se vieron en rojo (404, sin endpoints) en el commit de tests, antes del código.

**Pantalla P-11 y menú (frontend).** En `src/frontend/src/app/configuracion.spec.ts` (Vitest, `fetch` simulado como en `app.spec.ts`); se vieron en rojo (no existía la pantalla) en el commit de tests, antes del código:

| Test (nombre en el spec) | Criterio | Estado |
|---|---|---|
| muestra las listas: operaciones con su grupo, grupos, monedas y cuentas bancarias | HU17a CA1, HU17b CA1 | Verde |
| valida los formularios: moneda de 3 letras, nombre obligatorio y operación con grupo | validación en Angular (DoD) | Verde |
| el grupo de una operación se elige solo entre los grupos activos | HU17a CA3 | Verde |
| muestra junto al campo el error que devuelve el backend | validación en el backend (DoD) | Verde |
| muestra el cartel con el mensaje del backend y vuelve a pedir la lista | HU17a CA4, HU17b CA4 | Verde |
| al eliminar una operación en uso muestra el rechazo (409) en el cartel | HU17a CA2 | Verde |
| al eliminar una moneda muestra lo que responde el backend (409) | HU17b CA2 | Verde |
| inactivar un grupo envía PUT con isActive en false y muestra el cartel | HU17a CA3, CA4 | Verde |
| editar una operación carga el formulario y guarda con PUT | HU17a CA1 | Verde |
| el doble clic en Agregar envía un solo pedido y el botón queda deshabilitado mientras guarda | defecto de doble envío | Verde |
| con solo "ver" en configuracion muestra las listas sin formularios ni acciones | RNF02 (la interfaz; el backend ya da 403) | Verde |
| la lista de módulos habilitados sale de GET /api/menu (con el token), no solo del login | HU17b CA3 | Verde |
| un permiso quitado en el servidor deja de mostrarse aunque el login lo traía | HU17b CA3 | Verde |
| si GET /api/menu falla, usa los módulos que trajo el login | HU17b CA3 (sin romper lo existente) | Verde |

Además, `HU17b_AgregaMoneda_Administrador_QuedaDisponibleCaja` comprueba ahora que el 400 señala el campo (`errores[0].campo = "code"`).

**Tests agregados por la revisión QA del PR #33** (cada uno se vio en rojo antes del arreglo; ver sección 7):

| Test | Dónde | Qué cubre | Estado |
|---|---|---|---|
| `HU17a_EditarGrupo_SinIsHeader_Rechaza400SinTocarLaCabecera` | `ConfiguracionTests.cs` | editar un grupo sin `isHeader` da 400 con `errores[{campo: "isHeader"}]` y no pisa la cabecera ni audita | Verde |
| editar una fila, inactivarla y después guardar no deshace el cambio de estado (revisión QA del PR #33) | `configuracion.spec.ts` | Editar, Inactivar la misma fila y Guardar manda `isActive` nuevo (grupos y cuentas) | Verde |
| editar una operación, eliminarla (sin movimientos el backend la inactiva) y guardar no la reactiva | `configuracion.spec.ts` | mismo caso con "Eliminar" de operaciones | Verde |

## 4. Notas de desarrollo
- Tablas: `cash_operation_groups`, `cash_operations`, `currencies`, `bank_accounts` (sin cambios en `schema.sql`). `cash_movements` solo se consulta (SQL directo) para saber si algo está en uso; no se le agregó entidad, porque es de HU04.
- Endpoints:
  - `GET /api/cash-operation-groups` (configuracion ver), `GET /api/cash-operation-groups/disponibles` (caja o configuracion ver), `POST`, `PUT /{id}` (configuracion modificar).
  - `GET /api/cash-operations` (configuracion ver), `GET /api/cash-operations/disponibles` (caja o configuracion ver; trae grupo, `isCash` e `isIncome` del grupo), `POST`, `PUT /{id}`, `DELETE /{id}` (configuracion modificar).
  - `GET /api/currencies` (caja o configuracion ver), `POST`, `PUT /{id}`, `DELETE /{id}` (configuracion modificar).
  - `GET /api/bank-accounts` (configuracion ver), `GET /api/bank-accounts/disponibles` (caja o configuracion ver), `POST`, `PUT /{id}` (configuracion modificar).
  - `GET /api/menu` (cualquier usuario activo con sesión): `{ esAdministrador, modulos: [{ moduleCode, canView, canModify }] }`.
- Código: `Datos/Configuracion.cs`, `Servicios/ConfiguracionService.cs`, `Servicios/ConfiguracionValidadores.cs`, `Seguridad/AccesoConfiguracion.cs`, `Controllers/ConfiguracionController.cs`. Archivos compartidos tocados: `Datos/RupiDbContext.cs` (4 DbSet y sus tablas) y `Program.cs` (registro del servicio).
- Cada alta o cambio escribe una fila en `audit_log` en la misma transacción (acción `crear`, `modificar`, `inactivar` o `activar`; en los cambios, el detalle lleva `antes` y `despues` de los campos que cambiaron). Cada respuesta trae `mensaje` con la acción realizada para el cartel.

## 5. No incluye
Cotizaciones y conversión de monedas. Registro de movimientos de caja (HU04).

## 6. Datos de prueba (inventados)
Grupo "Cobranzas" (ingreso) con operación "Cobranza cuota" (efectivo); grupo "Mantenimiento"; monedas ARS, USD, EUR; "Cuenta Banco A". Los movimientos que dejan "en uso" una operación o moneda se cargan por SQL en el test (HU04 todavía no tiene API).

## 7. Decisiones tomadas al implementar / Trabajo diferido
Decisiones (rótulo entre paréntesis; todas revisables por Ramiro):
- **Borrar sin uso no borra físicamente.** El SSD 16 y el prototipo P-11 dicen "Eliminar solo si no tiene movimientos"; la regla del equipo para esta pasada es no borrar físicamente. Entonces `DELETE` de una operación en uso devuelve 409 "está en uso: no se puede borrar, solo inactivar" (CA2), y sin movimientos la **inactiva** (audit `inactivar`). (Deducido; **pregunta abierta** abajo.)
- **Moneda sin uso tampoco se borra.** `currencies` no tiene `is_active`, así que no se puede inactivar sin una columna nueva; `DELETE` de una moneda sin movimientos devuelve 409 "las monedas no se borran del catálogo". (**Pregunta abierta**; no se agregó columna.)
- Las listas para registrar caja (`/disponibles`) ofrecen solo operaciones activas **de grupos activos**: si el grupo deja de ofrecerse, sus operaciones tampoco. Tampoco se puede crear una operación (ni mover una) a un grupo inactivo: 409. (Deducido de CA3.)
- Quien tiene permiso en Caja puede **leer** los catálogos disponibles (los necesita para registrar movimientos); mantenerlos exige modificar en configuracion. (Deducido.)
- Código de moneda: 3 letras ASCII, se guarda en mayúsculas (ISO 4217) y es único sin distinguir mayúsculas; repetido → 409. (Estimado en lo de mayúsculas.)
- `isIncome` (grupo) e `isCash` (operación) son obligatorios en el alta; `isHeader` (cabecera) es opcional en el alta y vale `false` si no se envía. En la **edición** de un grupo `isHeader` es obligatorio (400 "Indicá si el grupo es cabecera"), igual que `isIncome` e `isActive`, para no pisar la cabecera con `false` (revisión QA del PR #33). Se guardan tal cual: esta historia **no decide** cómo HU04 usa `is_cash`, `channel` ni `is_income` (preguntas abiertas de `spec-HU04-caja.md`). (Deducido.)
- Menú: sin entidad propia (spec HU17b, resuelto); `GET /api/menu` lee los permisos de la base en cada llamada. La pantalla lo pide **una vez, al iniciar sesión**: si a un usuario le cambian los permisos con la sesión abierta, su menú se actualiza recién al volver a ingresar; mientras tanto el backend ya aplica el permiso nuevo en cada pedido (403 si se lo quitaron). (Corregido por la revisión QA del PR #33: antes decía que se veía sin volver a ingresar.) Para el Administrador devuelve `esAdministrador: true` (acceso total), igual que el login.

Preguntas abiertas para Ramiro (no se resolvieron en el código; la revisión QA del PR #33 las volvió a marcar y siguen abiertas):
1. ¿Una operación sin movimientos se puede borrar físicamente (como dicen el SSD 16 y el prototipo) o solo se inactiva (como está hoy)?
2. ¿Una moneda sin movimientos se puede borrar físicamente, o se agrega `currencies.is_active` para poder inactivarla? Hoy no se puede ni borrar ni inactivar.
3. ¿Qué significa "cabecera" (`is_header`) en un grupo y cambia algo al registrar caja (por ejemplo, que no se ofrezca para imputar)? Hoy solo se guarda.
4. ¿Se puede inactivar un grupo que todavía tiene operaciones activas? Hoy se permite y sus operaciones dejan de ofrecerse.
5. ¿Los nombres de grupos, operaciones y cuentas bancarias deben ser únicos? Hoy no se exige.
6. ¿Se puede cambiar el código de una moneda que ya está en uso? Hoy se permite (queda en audit_log).
7. ¿Las cuentas bancarias en uso tienen alguna restricción al inactivarse? La spec solo dice "con estado".

Decisiones de la pantalla P-11 (frontend):
- **Pantalla:** `configuracion.ts` y `configuracion.module.ts` (NgModule propio, Angular Material). Cuatro secciones como en el prototipo: Operaciones de caja, Grupos, Monedas y Cuentas bancarias, cada una con su lista y un formulario de alta que pasa a edición con "Editar" (y "Cancelar"). Grupos, operaciones y cuentas tienen "Inactivar"/"Activar" (PUT con `isActive`); operaciones y monedas tienen además "Eliminar" (DELETE), que muestra en el cartel lo que responde el backend (409 "está en uso" o, en operaciones sin movimientos, que se inactivó). Se ve si el menú da "ver" en configuracion (o es Administrador); formularios y acciones solo con "modificar". (Deducido del prototipo P-11.)
- **Menú (HU17b CA3):** `menu.service.ts` pide `GET /api/menu` al iniciar sesión y la lista "Módulos habilitados" y la visibilidad de P-11 usan esa respuesta; mientras no llega, o si falla, usa los módulos del login (no rompe lo existente). Las demás pantallas siguen usando `auth.sesion()`.
- **Ajuste mínimo del backend:** el 400 de validación de Configuración devolvía `errores` como lista de textos; ahora es `[{ campo, mensaje }]` (nombre del campo del JSON), igual que residencias/residentes en sus ramas, para poder mostrar el error junto al campo. `mensaje` no cambió.
- En "Eliminar" no se pide confirmación: hoy el backend nunca borra físicamente (rechaza o inactiva, y se puede volver a activar). Si se decide el borrado físico (pregunta 1), hay que agregar un diálogo de confirmación.
- El grupo de una operación se elige solo entre los grupos activos (más el que ya tenía, al editar), porque el backend rechaza uno inactivo.

Arreglos de la revisión QA del PR #33 (informe de QA del 2026-12-13, PRs 30 a 37):
- **Editar un grupo sin `isHeader`** (`ConfiguracionService.EditarGrupo`): se pisaba con `false` y quedaba auditado como cambio. Ahora `EditarGrupoValidator` exige `IsHeader` (NotNull) y responde 400 con `errores[{ campo: "isHeader", mensaje: "Indicá si el grupo es cabecera" }]`; el servicio ya no usa `?? false`. La pantalla siempre lo envía, así que no cambia nada para ella.
- **Editar, después Activar/Inactivar la misma fila y Guardar** (`configuracion.ts`): el PUT mandaba el `isActive` viejo y deshacía el cambio. Ahora, si el cambio de estado sale bien y esa fila está abierta en el formulario, la edición toma el estado nuevo y conserva lo que se escribió. Lo mismo con "Eliminar" de una operación sin movimientos (el backend la inactiva): la edición abierta queda con `isActive` en `false`. Este segundo caso no estaba en el informe; es el mismo defecto por otro botón.
- **Comentario de `menu.service.ts`**: decía que un cambio de permisos se ve sin volver a ingresar, pero el menú se pide solo al iniciar sesión. Se corrigió el comentario (y la nota de Menú de arriba); no se agregó recarga del menú.

Trabajo diferido:
- Recargar el menú con la sesión abierta (por ejemplo, ante un 403) para que un cambio de permisos se vea sin volver a ingresar. La revisión QA lo ofreció como alternativa; no se hizo.
- El botón "Eliminar" de monedas hoy siempre recibe 409 (pregunta 2); se dejó para que la pantalla muestre el motivo. Si se decide que las monedas no se borran nunca, conviene quitarlo.
- Prueba de humo en el navegador (e2e con Playwright) de P-11: no se corrió (en este entorno no hay Chrome).

## Paginación y sesión (adaptación a main, 13/12)
- `GET /api/cash-operation-groups`, `/api/cash-operations` y `/api/bank-accounts` devuelven `{items,total,pagina,tamano}` (20 por defecto, tope 100; página inválida = 400). La pantalla pide `tamano=100`.
- Siguen sin paginar, a propósito, los selectores `/disponibles` y `/api/currencies` (los usa Caja para armar listas y son catálogos chicos). Pendiente: paginación real con filtro del lado del servidor.
- Los pedidos salen por `AuthService.llamar` (cookie HttpOnly + `X-Rupi-Csrf`; un 401 cierra la sesión). `pedirApi` con Bearer se eliminó.

## Respuestas de Ramiro a las preguntas abiertas (13/12) y su aplicación
1. **Operación sin movimientos: solo inactivar.** No se borra nunca (con o sin movimientos). Se sacó `DELETE /api/cash-operations/{id}` (responde 405) y el botón "Eliminar"; se inactiva con `PUT` (`isActive: false`).
2. **Moneda: no se borra.** Se sacó `DELETE /api/currencies/{id}` (405) y el botón "Eliminar".
3. **Cabecera (`isHeader`): pendiente de confirmar con Rupi.** No se implementó nada nuevo; sigue como está.
4. **Inactivar un grupo con operaciones activas: permitido.** Sus operaciones dejan de ofrecerse (test `HU17a_InactivaGrupo_ConOperacionesActivas_Permitido`).
5. **Nombres únicos sin distinguir mayúsculas** para grupos, operaciones y cuentas bancarias (409 "Ya existe … con el nombre …"). La base lo garantiza con índices únicos sobre `lower(btrim(name))` (`uq_cash_group_name`, `uq_cash_operation_name`, `uq_bank_account_name` en `schema.sql`).
6. **Código de moneda en uso: no se puede cambiar** (409); el nombre sí.
7. **Cuentas bancarias en uso: se inactivan, no se borran** (no existe el borrado).
