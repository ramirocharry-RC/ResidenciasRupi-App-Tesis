# HU17 · Configuración: operaciones y grupos de caja (HU17a), monedas y menús (HU17b)

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios, estructura y configuración · F1.3 Configuración y empleados |
| Casos de uso | CU38 (HU17a), CU39 (HU17b) |
| Spec | [Spec-E1-Usuarios.md](../specs/Spec-E1-Usuarios.md), secciones HU17a y HU17b |
| Prioridad / puntos | Must · 5 (HU17a 3 + HU17b 2, Estimado) |
| Módulo / permiso | configuracion · modificar (M) |
| Estado | Backend implementado con tests en verde; pantalla P-11 pendiente. Definition of Ready "pendiente de aprobar por Ramiro" según la spec |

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
Cotizaciones y conversión de monedas. Registro de movimientos de caja (HU04). Pantalla P-11 (pendiente, ver abajo).

## 6. Datos de prueba (inventados)
Grupo "Cobranzas" (ingreso) con operación "Cobranza cuota" (efectivo); grupo "Mantenimiento"; monedas ARS, USD, EUR; "Cuenta Banco A". Los movimientos que dejan "en uso" una operación o moneda se cargan por SQL en el test (HU04 todavía no tiene API).

## 7. Decisiones tomadas al implementar / Trabajo diferido
Decisiones (rótulo entre paréntesis; todas revisables por Ramiro):
- **Borrar sin uso no borra físicamente.** El SSD 16 y el prototipo P-11 dicen "Eliminar solo si no tiene movimientos"; la regla del equipo para esta pasada es no borrar físicamente. Entonces `DELETE` de una operación en uso devuelve 409 "está en uso: no se puede borrar, solo inactivar" (CA2), y sin movimientos la **inactiva** (audit `inactivar`). (Deducido; **pregunta abierta** abajo.)
- **Moneda sin uso tampoco se borra.** `currencies` no tiene `is_active`, así que no se puede inactivar sin una columna nueva; `DELETE` de una moneda sin movimientos devuelve 409 "las monedas no se borran del catálogo". (**Pregunta abierta**; no se agregó columna.)
- Las listas para registrar caja (`/disponibles`) ofrecen solo operaciones activas **de grupos activos**: si el grupo deja de ofrecerse, sus operaciones tampoco. Tampoco se puede crear una operación (ni mover una) a un grupo inactivo: 409. (Deducido de CA3.)
- Quien tiene permiso en Caja puede **leer** los catálogos disponibles (los necesita para registrar movimientos); mantenerlos exige modificar en configuracion. (Deducido.)
- Código de moneda: 3 letras ASCII, se guarda en mayúsculas (ISO 4217) y es único sin distinguir mayúsculas; repetido → 409. (Estimado en lo de mayúsculas.)
- `isIncome` (grupo) e `isCash` (operación) son obligatorios en el alta; `isHeader` (cabecera) es opcional y vale `false` si no se envía. Se guardan tal cual: esta historia **no decide** cómo HU04 usa `is_cash`, `channel` ni `is_income` (preguntas abiertas de `spec-HU04-caja.md`). (Deducido.)
- Menú: sin entidad propia (spec HU17b, resuelto); `GET /api/menu` lee los permisos de la base en cada llamada, así un cambio de permisos se refleja sin volver a iniciar sesión. Para el Administrador devuelve `esAdministrador: true` (acceso total), igual que el login.

Preguntas abiertas (no se resolvieron en el código):
1. ¿Una operación sin movimientos se puede borrar físicamente (como dicen el SSD 16 y el prototipo) o solo se inactiva (como está hoy)?
2. ¿Una moneda sin movimientos se puede borrar físicamente, o se agrega `currencies.is_active` para poder inactivarla? Hoy no se puede ni borrar ni inactivar.
3. ¿Qué significa "cabecera" (`is_header`) en un grupo y cambia algo al registrar caja (por ejemplo, que no se ofrezca para imputar)? Hoy solo se guarda.
4. ¿Se puede inactivar un grupo que todavía tiene operaciones activas? Hoy se permite y sus operaciones dejan de ofrecerse.
5. ¿Los nombres de grupos, operaciones y cuentas bancarias deben ser únicos? Hoy no se exige.
6. ¿Se puede cambiar el código de una moneda que ya está en uso? Hoy se permite (queda en audit_log).
7. ¿Las cuentas bancarias en uso tienen alguna restricción al inactivarse? La spec solo dice "con estado".

Trabajo diferido:
- **Pantalla P-11 Configuración** (Angular): pendiente; no se hizo en esta pasada.
- El frontend debería pedir `GET /api/menu` para armar el menú lateral (hoy lo arma con la respuesta del login).
