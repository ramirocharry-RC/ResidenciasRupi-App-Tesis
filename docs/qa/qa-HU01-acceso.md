# Informe QA · HU01 Acceso (Murat, Test Architect) · 13/12/2026

**Revisado:** PR 11 (head 976449a) y PR 12 (head 325b81f, apilado sobre el 11). **Rol:** QA; no escribí código de producción.
**Veredicto: APROBADO CON OBSERVACIONES** (sin críticos; el desvío de la cookie queda como deuda aceptada por Ramiro).

## Evidencia
- `dotnet test` en PR 12 (PostgreSQL 16 real): 22 de 22 verdes. Con los 26 tests de seguridad nuevos de este PR: 48 de 48 verdes. `dotnet build -warnaserror` limpio; `check-rules.sh` sin errores (solo avisos de claves de prueba, ya existentes).
- D2 (rojo antes de verde): el commit b42486f (tests) precede al 976449a (implementación). Cumple.
- D5 (403 en el servidor): cubierto por AccesoTests y reforzado acá (permiso revocado rige de inmediato con el mismo token; no administrador no puede asignarse permisos).
- No verifiqué D7 (cobertura 80 %) ni el CI de GitHub: lo comprueba el ingeniero jefe.

## Pruebas de seguridad agregadas (SeguridadQaTests.cs, 26 casos)
Token: sin token, firmado con otra clave, vencido, alg=none, usuario inexistente, usuario inactivado con token vigente (todo 401). Permisos: revocación inmediata, autoasignación, mass-assignment de isAdmin, módulo vacío/nulo/largo. Login: mensaje y cuerpo idénticos para usuario inexistente y clave mala, inyección SQL (4 variantes), cuerpos malformados, campos de 100 000 caracteres (nunca 500). Fuerza bruta: tras 5 fallos la clave correcta también da 429; ráfaga de 50 deja pasar 5; X-Forwarded-For falso no evita el límite. Secretos: ni hash ni clave en respuestas ni en audit_log.

## Observaciones (ninguna bloquea)
1. **Cookie (conocida).** La spec pide cookie HttpOnly/Secure/SameSite=Strict; hoy es Bearer en memoria de la página (no persiste en localStorage: bien contra XSS persistente, pero se pierde al recargar). Está anotada en la historia como PR aparte (CSRF y CORS). Recomiendo registrarlo como deuda con historia propia antes de producción.
2. **Límite de intentos detrás de un proxy.** Se agrupa por `RemoteIpAddress` y no hay `UseForwardedHeaders`. En un hosting gratuito con proxy inverso todos los usuarios compartirían una IP: un atacante podría dejar sin login a todos (o el límite no discriminar). Configurar encabezados reenviados confiables al elegir el hosting (ADR-005). El test de X-Forwarded-For hoy pasa justamente porque se ignora esa cabecera; habrá que revisarlo cuando se active.
3. **Enumeración por tiempo.** `Autenticar` devuelve antes de hashear si el usuario no existe: el mensaje es genérico, pero el tiempo de respuesta distingue. Riesgo bajo con el límite de 5 por minuto; mitigación simple (hashear igual contra un hash ficticio). Sin test porque medir tiempos es inestable.
4. **Documentación.** HU01-acceso.md (PR 12) dice que inactivar usuarios sigue fuera de alcance, pero la spec E1 lo marca resuelto (Deducido). Alinear en la historia, sin tocar la spec.
5. Falta prueba E2E de navegador (CA1 de HU01a figura como E2E en la spec): pendiente hasta el arnés de Playwright; no lo agregué porque el repo no tiene el marco de pruebas de UI.

`auto_heal_failures` apagado: ningún test fue modificado ni reparado; no hubo fallos.
