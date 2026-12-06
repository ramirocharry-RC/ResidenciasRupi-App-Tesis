---
slug: acceso-usuarios-permisos
title: "HU01 · Acceso al sistema: iniciar sesión, crear usuarios y asignar permisos por módulo"
sources:
  - "CU01 Iniciar sesión — Objetivo y Alcance del mandato (tesis)"
  - "CU02 Crear usuarios, CU03 Asignar permisos por módulo — Alcance ampliado; Entrevista Nº 3, P1"
  - "RF01, RF02, RNF01, RNF02 (tesis, Requisitos)"
  - "Diccionario de datos: users, user_module_permissions (tesis)"
companions: ["spec-HU04-caja.md (usa el permiso del módulo Caja)"]
assumptions:
  - "Los módulos tienen un código (module_code) fijo definido por el sistema; la lista exacta sale de los módulos M1–M11 del diseño."
  - "El Administrador inicial se crea en una migración o semilla, porque CU02 lo exige para crear a los demás."
open_questions:
  - "¿Cuántos intentos fallidos se toleran y hay bloqueo de usuario? La tesis no lo define."
  - "¿Política de contraseñas (largo mínimo) y quién las restablece? No figura."
  - "¿Cuánto dura la sesión (vencimiento del token)? No figura."
  - "¿Se puede inactivar un usuario? El campo is_active existe, pero no hay caso de uso para inactivar."
---

# Why
El sistema actual no permite crear usuarios con permisos; hoy solo el administrador lo usa. Las Residencias Rupi necesitan que el Administrador controle quién entra y a qué módulos accede (RNF02).

# Capabilities
- **CAP-1**: Iniciar sesión con usuario y contraseña (CU01).
  - *Intent*: entrar al sistema con sus permisos.
  - *Success*: la sesión queda iniciada y se muestran solo los módulos permitidos.
- **CAP-2**: El Administrador crea usuarios (CU02), que nacen sin permisos.
  - *Intent*: dar de alta a una persona.
  - *Success*: el usuario existe, con `user_name` único y contraseña guardada como hash.
- **CAP-3**: El Administrador asigna a cada usuario ver y/o modificar por módulo (CU03).
  - *Intent*: limitar el acceso.
  - *Success*: el usuario solo accede a lo asignado; "ver" no permite modificar.

# Constraints
- Un único perfil Administrador con acceso total; solo él crea usuarios y asigna permisos.
- `user_name` es único. La contraseña se guarda solo como `password_hash`, nunca en claro.
- Permiso único por usuario y módulo (`user_id` + `module_code`).
- Los permisos se validan en el backend en cada operación, no solo ocultando el menú.
- Autenticación con JWT propios de ASP.NET Core, sin servicios externos de identidad.
- Mensaje de error de login genérico: no revela si falló el usuario o la contraseña.

# Non-goals
- Recuperación de contraseña por correo.
- Bloqueo de cuentas y política de contraseñas (hasta resolver las preguntas abiertas).
- Roles distintos de Administrador y usuario con permisos.
- Inactivar o borrar usuarios.

# Success signal
Un usuario sin permiso sobre un módulo recibe rechazo del backend al intentar operarlo, aunque llame al API directamente; el Administrador puede crear un usuario y habilitarle solo "ver" en un módulo.
