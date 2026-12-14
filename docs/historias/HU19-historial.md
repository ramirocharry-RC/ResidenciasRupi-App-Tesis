### HU19 · Consultar el historial de acciones

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios, estructura y configuración · F1.1 Acceso y permisos |
| Caso de uso | CU43 (propuesto) |
| Spec | [Spec-E1-Usuarios.md, sección HU19](../specs/Spec-E1-Usuarios.md) |
| Puntos | 3 (Estimado) · Must (propuesto) |
| Módulo / permiso | `auditoria` · ver (por defecto solo el Administrador) |
| Estado | Backend y pantalla Angular implementados con tests en verde. Pendiente de revisión (QA, revisión de código, Ingeniero jefe) y de aprobación de Ramiro |

**1. Historia.** Como Administrador quiero consultar el historial de acciones (quién hizo qué y cuándo, con el valor anterior y el nuevo) para saber quién fue ante un error (ADR-006).

**2. Criterios de aceptación**
- CA1 [normal]: Dado un Administrador, cuando abre el historial y filtra por fecha, usuario o residencia, entonces ve quién hizo qué y cuándo, con el valor anterior y el nuevo.
- CA2 [error]: Dado un usuario sin permiso 'ver' en Auditoría, cuando abre el historial, entonces se rechaza.
- CA3 [borde]: Dado un filtro sin resultados, cuando se consulta, entonces se muestra vacío con un mensaje.
- CA4 [error]: Dado un registro del historial, cuando alguien intenta modificarlo o borrarlo, entonces se rechaza.

**3. Tabla de tests** (`src/backend/Rupi.Api.Tests/HistorialTests.cs`, contra PostgreSQL real)

| Test | Criterio | Tipo | Nivel | Nombre | Estado |
|---|---|---|---|---|---|
| T-HU19-1 | CA1 | normal | Integración | `HU19_AbreHistorialFiltraFecha_Administrador_VeQuienHizoCuando` | Verde |
| T-HU19-2 | CA2 | error | Integración | `HU19_AbreHistorial_UsuarioSinPermisoVer_Rechaza` | Verde |
| T-HU19-3 | CA3 | borde | Unidad (se prueba por el API) | `HU19_Consulta_FiltroSinResultados_MuestraVacioMensaje` | Verde |
| T-HU19-4 | CA4 | error | Unidad (se prueba por el API y la base) | `HU19_AlguienIntentaModificarloBorrarlo_RegistroHistorial_Rechaza` | Verde |

Los cuatro se vieron en rojo antes del código (commit de tests separado).

**4. Notas de desarrollo.**
- Tabla: `audit_log` (solo lectura en esta historia). Entidad reutilizada: `RegistroAuditoria` (`Datos/Entidades.cs`). Sin cambios en `schema.sql` ni en `RupiDbContext.cs`.
- Endpoint: `GET /api/audit-log?from=&to=&userId=&unitId=&pagina=&tamano=` (`Controllers/HistorialController.cs`, `Servicios/HistorialService.cs`). Respuesta: `{ items, total, pagina, tamano, mensaje }`; cada ítem trae `id`, `actionAt` (hora de Córdoba, con desplazamiento), `userId`, `userName`, `action`, `tableName`, `recordId`, `businessUnitId`, `valorAnterior`, `valorNuevo` y `detalle` (texto original).
- Control de acceso en el backend: `[RequiereModulo("auditoria", Permiso.Ver)]`. El Administrador entra siempre; otro usuario solo si el Administrador le da "ver" en `auditoria`.
- Validación con FluentValidation (`HistorialFiltroValidator`): hasta ≥ desde, usuario y residencia > 0, página ≥ 1. Mensajes en español.
- No hay ninguna ruta para modificar ni borrar registros: PUT/PATCH/DELETE/POST sobre `/api/audit-log` dan 405 y sobre `/api/audit-log/{id}` dan 404, sin efecto. Además la base ya lo rechaza con el trigger `trg_audit_log_inmutable` (ADR-006, ya estaba en main); el test CA4 lo comprueba.
- Esta historia no modifica datos, así que no escribe filas en audit_log ni muestra cartel de acción; el mensaje de CA3 se muestra cuando no hay resultados.

**5. No incluye.** Revertir acciones desde el historial. Purga o retención del historial (pregunta abierta, ver 7).

**6. Datos de prueba** (inventados, cargados por el test): 3 acciones de 2 usuarios (`admin_test`, `operador_test`) en 2 residencias ("Residencia historial 1" y "2"): una anulación de caja, una modificación de cuota de residente (300,00 → 350,00) a las 23:30 de Córdoba (ya es el día siguiente en UTC) y un alta de habitación.

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- **Pregunta abierta de la spec, sin resolver:** cuánto tiempo se conserva el historial (no figura). No se implementó purga ni retención. ADR-006 también la deja pendiente ("crece con el uso").
- Filtro por fecha: `from` y `to` son días de Córdoba, ambos inclusive; se convierten a UTC para comparar con `action_at`, que se guarda en UTC. Base: Ingeniero jefe 13/12 ("hora de Córdoba en pantalla y UTC en la base", Deducido/Estimado).
- Orden: más reciente primero (y por id, para que sea estable). **Deducido.**
- Valor anterior y nuevo: se leen del `detail` con la convención `{"antes": ..., "despues": ...}` de `seed-test.sql`. Las filas que no la siguen (hoy las de HU01: alta de usuario y permisos) traen `valorAnterior`/`valorNuevo` en null y se muestra el `detalle` tal cual. **Pregunta:** ¿se adopta esa convención para todos los servicios (y se ajusta HU01)?
- Paginación simple dentro de la historia: 20 por página, tope 100, el tamaño fuera de rango se acota, página < 1 da 400, página más allá del final devuelve lista vacía con el total. Mismos nombres y valores que el helper común del PR de paginación (aún no en main): **se puede unificar** cuando se mergee. **Estimado.**
- Residencia: se devuelve `businessUnitId`, no el nombre, porque la entidad de residencias la agregan otras ramas; mostrar el nombre queda para cuando esté en main.
- Valores no convertibles en la consulta (por ejemplo `from=abc`) dan el 400 automático de ASP.NET Core, con texto en inglés, igual que el resto del API hoy.
- **Pregunta (CA4):** la protección en la base ya existe (trigger de ADR-006); no se agregó nada al esquema. Confirmar si alcanza o se quiere algo más (por ejemplo, revocar UPDATE/DELETE al usuario de la aplicación).
- **Pantalla (hecha).** `src/frontend/src/app/historial.ts` y `historial.module.ts` (NgModule propio, Angular Material, maqueta P-09), pruebas en `historial.spec.ts` (Vitest, vistas en rojo antes del código). Filtros desde, hasta (fechas), usuario y residencia por id (no hay todavía un endpoint para listar usuarios ni residencias); validados en el formulario (hasta ≥ desde, ids enteros > 0) y en el backend. Lista paginada (Anterior/Siguiente, "Página n de m") con fecha y hora de Córdoba tal como la manda el backend, usuario, acción, tabla #registro, residencia #id y "campo: anterior → nuevo" (sí/no para booleanos) o el `detalle` tal cual. Sin resultados muestra el `mensaje` del backend. Los errores (400, 403, sin conexión) van en el cartel efímero con el `mensaje` y, si corresponden a un campo, junto al campo. Botón deshabilitado y un solo pedido mientras consulta. Se ve si la sesión es de Administrador o tiene "ver" en `auditoria`; no consulta sola al abrir: se toca Buscar (**Deducido**).
- `auditoria` agregado a `MODULOS` (`auth.service.ts`), la lista fija que usa la pantalla de permisos (`usuarios.ts`), para que el Administrador pueda darle "ver" a otro usuario.
- **Tope de fechas en los filtros (arreglo de la revisión QA del PR #35).** `to=9999-12-31` pasaba la validación y `AddDays(1)` en `HistorialService` lanzaba una excepción (500). Ahora `HistorialFiltroValidator` rechaza `from` y `to` posteriores al **31/12/2100** con 400 en español ("La fecha desde/hasta no puede ser posterior al 31/12/2100"). Para `from` no había 500 (respondía 200 vacío), pero se aplica el mismo tope por coherencia. No hay tope inferior: `from=0001-01-01` responde 200 (probado). Tope elegido: fecha fija 31/12/2100, no "hoy + N años", para que la regla no cambie con el reloj y los tests sean deterministas. **Estimado.** Tests: `HU19_Consulta_FechaPosteriorAlTope_Rechaza400ConCampo` (vistos en rojo: 500 para `to`, 200 para `from`) y `HU19_Consulta_FechasEnLosTopes_Responde200`.
- El 400 del historial devuelve `errores` como `[{campo, mensaje}]` (campo en camelCase: `from`, `to`, `userId`, `unitId`, `pagina`), el mismo formato que usan las otras ramas; la pantalla ubica el error junto al campo por su nombre (y, si no viene, por el texto del mensaje).
