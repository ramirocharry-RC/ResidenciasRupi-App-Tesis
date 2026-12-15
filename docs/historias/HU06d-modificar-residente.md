### HU06d · Modificar la ficha y cambiar de cama

| Campo | Valor |
|---|---|
| Épica | E2 Residentes y reservas · F2.1 Ficha del residente |
| Casos de uso | CU12 |
| Spec | [Spec-E2-Residentes-y-reservas.md, sección HU06d](../specs/Spec-E2-Residentes-y-reservas.md) |
| Módulo / permiso | `residentes` · ver para consultar la ficha, modificar para guardarla y cambiar de cama |
| Estado | Backend y pantalla implementados con tests en verde. Falta revisión del jefe y OK del Probador (D13). |

**1. Historia.** Como Administrador (o usuario con permiso de modificar Residentes) quiero corregir la ficha de un residente y cambiarlo de cama para mantener sus datos al día sin perder su historial.

**2. Criterios de aceptación** (de la spec, sin cambios)
- CA1 [normal]: Dado un residente activo, cuando se modifica su ficha, entonces los cambios quedan guardados.
- CA2 [normal]: Dado un cambio de cama, cuando se confirma, entonces la cama anterior se libera y la nueva queda ocupada.
- CA3 [error]: Dada una cama nueva ocupada, cuando se intenta el cambio, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.
- CA5 [borde, agregado]: Dado un cambio de cama, cuando se abre el listado de camas, entonces las camas ocupadas no aparecen; si se envía igual una cama ocupada, entonces se rechaza con "Esa cama está ocupada" y no se crea ninguna asignación.
- CA6 [error, agregado 15/12, decisión de Ramiro]: Dado un residente con el mismo DNI (sin puntos, guiones ni distinción de mayúsculas, incluso dado de baja), cuando se da de alta o se modifica otro, entonces se rechaza con 409 "Ya existe un residente con ese DNI" junto al campo Documento y no se crea ni cambia nada. Sin DNI no hay repetido; los nombres repetidos se permiten. Tests: `DniResidentesTests`, `alta-residente.spec.ts`, `editar-residente.spec.ts`.

**3. Alcance.**
- `GET /api/residents/{id}` (ver): ficha y cama vigente (`bed`, nulo si no tiene).
- `PUT /api/residents/{id}` (modificar): mismos datos y reglas que el alta, sin cama ni fecha. Solo un residente activo (si está dado de baja, 409). Sin cambios no escribe `audit_log`. Guarda `modificar` con `antes` y `despues`.
- `POST /api/residents/{id}/change-bed` (modificar) con `bedId` y `startDate`: cierra la asignación vigente con `end_date` igual a la fecha del cambio y abre otra desde esa fecha; conserva el historial. Rechaza con 409: misma cama, cama ocupada ("Esa cama está ocupada"), cama deshabilitada, residencia inactiva, residente dado de baja; 400 si la fecha es anterior al ingreso a la cama actual o está fuera de 2000 a 2100; 404 si no existe el residente o la cama. Mismo orden de bloqueos que el alta (residente, residencia, cama) y garantía final del índice único `ux_bed_current_assignment`: dos cambios a la misma cama libre dejan una sola asignación. Un residente sin cama puede recibir una con el mismo pedido. Guarda `cambiar_cama` con `antes` y `despues`.
- Pantalla: botón «Editar» en cada residente activo de `/residentes` (con permiso de modificar) abre la ficha: datos, cama actual, y el cambio con residencia (solo residencias activas), cama libre y fecha (hoy por defecto). Cambiar la lista (búsqueda o página) cierra la ficha.

**4. Tests**
- `ModificarResidenteTests.cs` (19, vistos en rojo antes del código): ficha con cama, modificación (trim, opcionales vacíos a nulo, sin cambios sin audit), campos obligatorios e inválidos, residente dado de baja o inexistente, cambio de cama (historial, la anterior queda libre), cama ocupada sin crear asignación, casos no permitidos, residente sin cama, dos cambios simultáneos a la misma cama, permisos (ver solo lee, 403 sin modificar, 401 sin sesión) y `audit_log` con antes y después.
- `editar-residente.spec.ts` (9) y 3 tests en `lista-residentes.spec.ts` (vistos en rojo antes): carga de la ficha y cama actual, guardar con cuota numérica y opcionales nulos, datos inválidos, error de campo del backend sin perder lo escrito, cambio de cama con residencia y camas libres, cama ocupada, residente dado de baja, sin cama, «Editar» solo con permiso y cierre de paneles.
- E2E (`residentes.e2e.ts`): se modifica la ficha y se cambia de la C1 a la C2; la C1 queda libre.

**5. Navegación (D11).** Sin ruta nueva: se abre desde `/residentes` (módulo `ListaResidentesModule`).

**6. Límites (D12).** Los de `residents`: nombre y apellido 60, documento 20, teléfono 30, email 120; cuota hasta 2 decimales y sin separador de miles.

**7. No incluye.** Cambio de residencia con traslado de deuda; dar de baja (HU11, pantalla en otro PR).
