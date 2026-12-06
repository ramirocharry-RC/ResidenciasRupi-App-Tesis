# Plan de implementación – HU01 Acceso
Estado: propuesto, sin aprobar. Orden: tests primero (rojo), después código (verde).

## Tareas
1. Crear los 9 tests de la tabla de la historia en `src/backend` (proyecto de tests unitarios e integración) y verificar que fallan.
2. Migración: tablas `users` y `user_module_permissions` (restricción única user_id + module_code) y semilla del Administrador inicial.
3. Servicio de autenticación: valida credenciales, emite JWT con los módulos permitidos, mensaje de error genérico.
4. Servicio de usuarios: crear usuario (hash, nombre único), asignar permisos por módulo; solo Administrador.
5. Política de autorización por módulo (ver / modificar) aplicada en el backend.
6. Frontend Angular: pantalla de login, guard por permiso y ABM de usuarios y permisos (maqueta `abm-usuarios` del diseño).
7. Verificar: los 9 tests en verde, CI en verde, revisión por PR.

## Fuera de este plan
Recuperación de contraseña, bloqueo de cuenta, inactivar usuarios (preguntas abiertas).

## Riesgos
Falta definir política de contraseñas y duración de sesión; se implementa lo mínimo y se anota la decisión.
