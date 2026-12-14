# HU01 · Acceso: iniciar sesión, crear usuarios y asignar permisos por módulo

| Campo | Valor |
|---|---|
| Épica | E1 Usuarios y permisos |
| Casos de uso | CU01, CU02, CU03 |
| Spec | [spec-HU01-acceso.md](../specs/spec-HU01-acceso.md) |
| Prioridad / puntos | Must · 8 (HU01a 3 + HU01b 5, ver backlog) |
| Estado | Piloto SDD: spec y tests definidos, sin código |

## Historia
Como administrador, quiero iniciar sesión y crear usuarios con permisos de ver y modificar por módulo, para controlar quién accede a qué.

## Criterios de aceptación
- **AC1** Dado un usuario creado, cuando ingresa usuario y contraseña correctos, entonces la sesión se inicia y se muestran solo los módulos permitidos.
- **AC2** Dadas credenciales incorrectas (usuario inexistente o contraseña errónea), cuando intenta ingresar, entonces se rechaza con un mensaje genérico que no dice cuál dato falló. *(error)*
- **AC3** Dado el Administrador, cuando crea un usuario con un `user_name` nuevo, entonces el usuario queda creado sin permisos.
- **AC4** Dado el Administrador, cuando crea un usuario con un `user_name` ya existente, entonces se rechaza con mensaje. *(error)*
- **AC5** Dado el Administrador, cuando marca "ver" y/o "modificar" para un módulo y guarda, entonces los permisos del usuario quedan actualizados.
- **AC6** Dado un usuario con permiso "ver" en Caja, cuando intenta una operación de modificación en Caja, entonces el backend la rechaza. *(error)*
- **AC7** Dado un usuario sin permiso sobre un módulo, cuando llama al API de ese módulo, entonces recibe rechazo de acceso aunque no pase por la interfaz. *(borde)*
- **AC8** Dado un usuario que no es Administrador, cuando intenta crear usuarios o asignar permisos, entonces se rechaza. *(error)*

## Tabla de tests (se escriben primero, deben fallar)
| Criterio | Test | Tipo | Estado |
|---|---|---|---|
| AC1 | `IniciarSesion_CredencialesValidas_DevuelveSesionConSusModulos` | Unitario | Rojo (pendiente) |
| AC2 | `IniciarSesion_PasswordIncorrecta_RechazaConMensajeGenerico` | Unitario | Rojo (pendiente) |
| AC2 | `IniciarSesion_UsuarioInexistente_MismoMensajeQuePasswordIncorrecta` | Unitario | Rojo (pendiente) |
| AC3 | `CrearUsuario_NombreNuevo_QuedaSinPermisosYConHash` | Unitario | Rojo (pendiente) |
| AC4 | `CrearUsuario_NombreRepetido_SeRechaza` | Unitario | Rojo (pendiente) |
| AC5 | `AsignarPermisos_VerYModificar_SePersisten` | Integración (BD) | Rojo (pendiente) |
| AC6 | `Caja_Modificar_ConSoloPermisoVer_Devuelve403` | Integración (API) | Rojo (pendiente) |
| AC7 | `Api_ModuloSinPermiso_Devuelve403AunSinInterfaz` | Integración (API) | Rojo (pendiente) |
| AC8 | `CrearUsuario_UsuarioNoAdministrador_Devuelve403` | Integración (API) | Rojo (pendiente) |

## Datos de prueba (inventados)
Administrador `admin_test`; usuario `lectura_test` con "ver" en Caja; usuario `sinpermisos_test`. Contraseñas de prueba solo en los tests.

## Tareas
Ver [plan-HU01.md](../plan/plan-HU01.md).

## Notas para el desarrollo
- Tablas: `users` (id, user_name único, password_hash, is_admin, is_active) y `user_module_permissions` (id, user_id, module_code, can_view, can_modify; único user_id + module_code).
- El hash de contraseña usa el mecanismo estándar de ASP.NET Core; nunca texto plano.
- No incluye: pantallas de recuperación de contraseña, bloqueo de cuenta, inactivar usuarios.

## Decisiones tomadas al implementar
- Estado: implementada (backend, tests y pantallas de inicio de sesión y de usuarios y permisos). Los 14 tests usan los nombres del plan (`docs/testing`) y corren contra PostgreSQL real.
- Contraseña: 12 o más caracteres y fuera de la lista de claves comunes (spec E1, ingeniero jefe 13/12, **Estimado**; OWASP ASVS 6.2.1, NIST SP 800-63B). Se valida en Angular y en el backend (FluentValidation).
- `user_name` hasta 20 caracteres (decisión de Ramiro 13/12), validado en formulario y backend.
- Sesión: JWT propio HS256 de 60 minutos, sin renovación en la v1 (spec E1, **Estimado**, configurable con `Jwt:Minutos`). Límite de 5 intentos de login por minuto por IP, luego 429; sin bloqueo de cuenta. La clave sale de la variable de entorno `Jwt__Key`; nunca del repositorio.
- Permisos: se consultan en la base en cada llamada, no del token, para que un cambio rija de inmediato. Marcar "modificar" implica "ver". El Administrador tiene acceso total.
- Administrador inicial: se crea al arrancar si no hay usuarios, con `Rupi__AdminUser` y `Rupi__AdminPassword` (variables de entorno).
- Lista de módulos de la pantalla de permisos: **Estimado** (usuarios, residencias, habitaciones, residentes, cuotas, caja, impuestos, informes, empleados, configuracion); se confirma con el diseño.
- audit_log: cada alta de usuario y cada cambio de permisos escribe una fila. El cartel de acción realizada se muestra en la interfaz.
- El alta de usuario (o el cambio de permisos) y su fila de audit_log se guardan en una sola transacción.
- Los carteles de acción son efímeros: desaparecen solos a los 5 segundos (Ramiro 13/12).
- Pendiente: la spec pide el token en cookie HttpOnly, Secure, SameSite=Strict; hoy se envía como Bearer desde la memoria de la página. Se cambia en un PR aparte (toca CSRF y CORS). Inactivar usuarios sigue fuera de alcance.

## Trabajo diferido / preguntas abiertas
Las 4 preguntas de `open_questions` de la spec (intentos, contraseñas, duración de sesión, inactivar usuarios).

## Seguridad (matriz ASVS del QA)
- **Salir invalida el token en el servidor** (`POST /api/auth/logout`): el `jti` queda en `revoked_tokens` hasta que vence el token y se rechaza en cada pedido (OWASP ASVS 3.3.1). La tabla es de soporte de seguridad, no una entidad del negocio. Otras sesiones del mismo usuario siguen valiendo.
- **PBKDF2-HMAC-SHA512 con 210 000 iteraciones** (mínimo OWASP). Los hashes viejos de 100 000 se actualizan solos al ingresar.
- **Eventos de seguridad** en el registro (categoría `Rupi.Seguridad`): `login_fallido` (usuario recortado y sin caracteres de control, nunca la clave) y los 401, 403 y 429 con método, ruta e IP.

## Token en cookie HttpOnly
El token ya no viaja en el cuerpo ni lo guarda el JavaScript: el login lo entrega en la cookie `rupi_token` (HttpOnly, SameSite=Strict, Path=/api, Secure cuando la conexión es HTTPS). Los pedidos que modifican datos con cookie exigen además el encabezado `X-Rupi-Csrf: 1` (defensa anti-CSRF en profundidad). El encabezado `Authorization: Bearer` sigue aceptándose para clientes de API y pruebas. Salir revoca el token y borra la cookie.

## Prueba de carga (k6)
`tests/carga/acceso.js` mide el login, la lista paginada y el estado con hasta 30 usuarios virtuales. Umbral **Estimado** (a confirmar con la medición): p95 < 800 ms y menos de 1 % de errores; los 429 del límite de intentos son la defensa funcionando y se cuentan aparte. Se lanza a mano desde Actions > Carga (`carga.yml`). **Estado: escrita pero todavía NO ejecutada** (este entorno no tiene k6): el valor medido se anota acá después de la primera corrida, y mientras no esté, el requisito no figura como cumplido.
