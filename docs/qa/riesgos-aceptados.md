# Riesgos aceptados de seguridad (ASVS 5.0.0) · QA (Murat) · 13/12/2026
Estado: **propuesto por el PO, pendiente de confirmación de Ramiro** (suma o evita alcance). Se revisa al elegir el hosting.

## RA-01 · Sin segundo factor para el administrador (V6.3.3 nivel 2, V8.4.2 nivel 3)
- **Qué no tenemos:** el administrador entra solo con usuario y contraseña. ASVS nivel 2 pide un segundo factor, o factores combinados.
- **Por qué se acepta por ahora:** hay un único administrador, el sistema no tiene costo de hosting y la v1 es de uso interno.
- **Qué lo mitiga hoy:** contraseña de 12 o más caracteres fuera de claves comunes; límite de 5 intentos por minuto por IP; token que vence a los 60 minutos; registro de auditoría de altas y permisos; mensaje de error genérico.
- **Riesgo que queda:** una contraseña robada o filtrada da acceso total, y un ataque distribuido desde muchas IP no lo frena el límite por IP.
- **Cuándo se reevalúa:** al elegir hosting y antes de salir a producción. Historia futura en el backlog: TOTP para el administrador.

## RA-02 · Clave olvidada del propio administrador (V6.4.3 nivel 2)
- **Qué no tenemos:** recuperación por correo (no hay servicio de correo ni presupuesto). Sí habrá "Cambiar mi contraseña" y "Restablecer contraseña de un usuario" por el Administrador (clave temporal que obliga a cambiarla al entrar).
- **Procedimiento del operador si el administrador olvida su clave:** quien opera la base de datos genera un hash nuevo con el mismo algoritmo de la aplicación y actualiza `users.password_hash` del administrador, registra el hecho por escrito (quién, cuándo, motivo) y revoca los tokens vigentes. Acceso a la base solo con las credenciales de operación, nunca desde la aplicación.
- **Riesgo que queda:** quien tenga acceso a la base puede tomar la cuenta del administrador; depende de proteger esas credenciales.
- **Cuándo se reevalúa:** si entra un servicio de correo o más de un administrador.

## Nota de QA sobre las dos historias nuevas
"Cambiar mi contraseña" debe: pedir la clave actual (V6.2.3), aplicar la política de 12 o más (V6.2.1), no revelar si falló la actual por usuario o por clave (V6.3.8) y revocar las demás sesiones (V7.4.3); eso exige antes la revocación de tokens en el servidor (V7.4.1). "Restablecer" debe devolver la clave temporal una sola vez, no guardarla en claro ni registrarla en audit_log (V16.2.5), y forzar el cambio al primer ingreso. Cada una necesita sus tests de acceso denegado y de auditoría.
