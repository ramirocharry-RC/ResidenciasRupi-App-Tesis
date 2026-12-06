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
(vacío: se completa al implementar)

## Trabajo diferido / preguntas abiertas
Las 4 preguntas de `open_questions` de la spec (intentos, contraseñas, duración de sesión, inactivar usuarios).
