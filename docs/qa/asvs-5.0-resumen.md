# Matriz OWASP ASVS 5.0.0, nivel 2 (meta) y nivel 3 · QA (Murat) · 13/12/2026

**Qué es:** ASVS (Application Security Verification Standard, OWASP, versión 5.0.0 del 30/05/2025, https://asvs.owasp.org/). Nivel 1 = lo básico, nivel 2 = la mayoría de las aplicaciones de negocio (**nuestra meta**), nivel 3 = alto riesgo. Los requisitos salen del JSON oficial del repositorio de OWASP (versión 5.0.0). Cada requisito de nivel 2 incluye los de nivel 1.
**Estado evaluado sobre:** el código de la pila de PR 11 a 25 (todavía no mergeada del todo). Las evidencias citan el PR donde está el test. Lo no verificable queda rotulado *Estimado*. Revisión pendiente del ingeniero jefe.

## Resultado nivel 2 (253 requisitos)
- **Cumple: 84** · **Pendiente: 62** · **No aplica: 107** (con justificación en cada fila).
- De los 146 requisitos que aplican hoy, cumplimos 84 (58 %). De los 62 pendientes, 25 son de código, 18 de documentación, 15 de hosting y 4 decisiones de Ramiro.
- Pendientes por tipo: Código 25, Documento 18, Hosting 15, Decisión 4.

## Pendientes de código (para el desarrollo, vía coordinador), por prioridad
| Prioridad | Requisito | Qué hacer |
|---|---|---|
| Alta | V7.4.1 | Revocar tokens en el servidor al salir (hoy "Salir" no invalida el token por 60 min); habilita también V7.4.5 y V7.5.2. |
| Alta | V11.4.2 | Subir las iteraciones de PBKDF2 (Estimado: 210 000 o más) y medir el costo. |
| Alta | V16.2.1 / V16.3.1 / V16.3.2 / V16.3.3 | Registrar intentos de login (OK y fallidos), 401, 403 y 429 como eventos de seguridad. |
| Media | V6.2.4 / V6.2.12 | Cargar una lista pública de las 3 000 claves más comunes (sin servicio externo). |
| Media | V9.1.2 / V9.2.3 | Fijar HS256, issuer y audience en la validación del JWT. |
| Media | V12.3.1 / V12.3.2 | `SslMode=VerifyFull` en la cadena de conexión de producción. |
| Media | V13.2.2 / V13.3.2 | Rol de base de datos de la aplicación con privilegios mínimos. |
| Media | V15.1.2 / V15.2.1 | SBOM y escaneo de dependencias en el CI (lo agrego yo al job de seguridad, con la autorización permanente de Ramiro). |
| Baja | V15.2.2 | Tope de tamaño del cuerpo y de largo de contraseña (128). |
| Baja | V16.2.4 / V16.4.1 | Log en JSON estructurado. |
| Baja | V16.5.2 | Test de comportamiento con la base caída. |
| Baja | V11.2.2 | Manejar `SuccessRehashNeeded` al iniciar sesión. |
| Baja | V7.3.1 | Decidir si hace falta vencimiento por inactividad. |
| Baja | V2.3.4 | Test del índice único de camas cuando se construya esa historia. |

## Decisiones que necesitan a Ramiro
- **V6.3.3 y V8.4.2 (nivel 3):** segundo factor (por ejemplo TOTP) para el administrador, o aceptar el riesgo por escrito. Es la única brecha grande de nivel 2.
- **V6.2.2, V6.2.3 y V6.4.3:** cambiar contraseña y restablecer una clave olvidada: hoy no existe ninguna de las dos. Nueva historia o aceptar el riesgo.

## Pendientes de hosting y documentación
TLS, HSTS, encabezados de la app Angular, proxy conocido y logs se resuelven al elegir el hosting. La documentación pendiente (límites de negocio, clasificación de datos, política de claves, inventario criptográfico, inventario de logs) la puedo redactar yo en `docs/qa`; son 18 requisitos de documento.

## Nivel 3 (92 requisitos, no exigidos)
- **Cumple: 25** · **No cumple: 30** · **No aplica: 37**.
- Nivel 3 es para sistemas de muy alto riesgo (banca, salud). Para Rupi no es una meta realista; lo listo para saber qué faltaría. Lo más barato: V13.4.6 (quitar el encabezado Server), V3.4.7 (reporte de CSP) y V2.4.2 (demoras anti-automatización). Lo más caro: V13.3.3 (bóveda o HSM) y V11.7.1 (cifrado de memoria), que dependen del proveedor.

| Requisito | Estado | Qué haría falta o por qué cumple |
|---|---|---|
| V1.5.3 | Cumple | Un solo analizador de JSON (System.Text.Json). |
| V2.3.5 | No cumple | Aprobación de dos usuarios para operaciones de alto valor (ej. anular un movimiento de caja). Requiere decisión de Ramiro. |
| V2.4.2 | No cumple | Controles de tiempo humano (demora mínima o CAPTCHA) en el login y en altas. Estimado: esfuerzo bajo. |
| V3.1.1 | No cumple | Documentar los navegadores soportados y qué pasa si no cumplen. |
| V3.2.3 | Cumple | Angular no accede a elementos por id global (Estimado). |
| V3.4.7 | No cumple | Agregar report-to o report-uri a la CSP y un receptor de reportes. |
| V3.4.8 | No cumple | Cross-Origin-Opener-Policy en las respuestas de la app Angular (hosting estático). Estimado. |
| V3.5.6 | Cumple | Sin JSONP ni datos autorizados en archivos JavaScript. |
| V3.5.7 | Cumple | Sin JSONP ni datos autorizados en archivos JavaScript. |
| V3.6.1 | Cumple | Los recursos del front son propios; sin CDN. |
| V3.7.4 | No cumple | Dominio propio y precarga en la lista HSTS preload. Estimado: un subdominio gratuito del hosting no se puede precargar. |
| V3.7.5 | No cumple | Aviso si el navegador no soporta las funciones requeridas (Estimado). |
| V4.1.4 | Cumple | Métodos no previstos devuelven 405 (tests de PR 18). |
| V4.2.2 | Cumple | Los cumple Kestrel por diseño (Estimado: verificar el proxy del hosting). |
| V4.2.3 | Cumple | Los cumple Kestrel por diseño (Estimado: verificar el proxy del hosting). |
| V4.2.4 | Cumple | Los cumple Kestrel por diseño (Estimado: verificar el proxy del hosting). |
| V6.3.5 | No cumple | Notificar intentos sospechosos y cambios de credenciales al usuario: hoy no hay correo ni canal de aviso. |
| V6.3.6 | Cumple | No se usa el correo como factor. |
| V6.3.7 | No cumple | Notificar intentos sospechosos y cambios de credenciales al usuario: hoy no hay correo ni canal de aviso. |
| V6.3.8 | Cumple | Mensaje, código 401 y tiempo igualados (PR 17); tiempo Estimado. |
| V6.4.6 | No cumple | Restablecimiento de clave iniciado por el administrador sin que vea la nueva clave (ligado a V6.4.3). |
| V7.5.3 | No cumple | Pedir la clave otra vez antes de crear usuarios o cambiar permisos. |
| V8.2.4 | No cumple | Controles adaptativos por contexto (horario, ubicación): no requerido por el negocio. |
| V8.3.2 | Cumple | Los permisos se leen de la base en cada llamada. Test: revocación inmediata (PR 14). |
| V8.3.3 | Cumple | El acceso se decide con los permisos del usuario autenticado, sin delegación. |
| V8.4.2 | No cumple | Capas extra para el administrador: segundo factor y restricción de red. Ligado a V6.3.3. |
| V11.1.3 | No cumple | Descubrimiento e inventario criptográfico con plan de migración poscuántica. Documento. |
| V11.1.4 | No cumple | Descubrimiento e inventario criptográfico con plan de migración poscuántica. Documento. |
| V11.2.4 | Cumple | Las comparaciones de hash y firma las hacen las bibliotecas en tiempo constante (Estimado). |
| V11.2.5 | Cumple | Los fallos criptográficos devuelven 401 genérico (Estimado). |
| V11.5.2 | Cumple | Aleatorios del sistema operativo (Estimado). |
| V11.6.2 | No cumple | Intercambio de claves, OCSP stapling y ECH dependen del hosting: verificar al elegirlo (Estimado). |
| V11.7.1 | No cumple | Cifrado de memoria completa: lo da el hardware del proveedor; no se controla desde la aplicación. |
| V11.7.2 | Cumple | Se devuelve el mínimo de datos (Estimado). |
| V12.1.4 | No cumple | Intercambio de claves, OCSP stapling y ECH dependen del hosting: verificar al elegirlo (Estimado). |
| V12.1.5 | No cumple | Intercambio de claves, OCSP stapling y ECH dependen del hosting: verificar al elegirlo (Estimado). |
| V13.1.2 | No cumple | Documentar conexiones máximas, gestión de recursos y secretos críticos. |
| V13.1.3 | No cumple | Documentar conexiones máximas, gestión de recursos y secretos críticos. |
| V13.1.4 | No cumple | Documentar conexiones máximas, gestión de recursos y secretos críticos. |
| V13.3.3 | No cumple | Operaciones criptográficas en un módulo aislado (bóveda o HSM): no viable sin costo. |
| V13.3.4 | No cumple | Rotación y vencimiento de secretos: definir plan para Jwt__Key y la clave de la base. |
| V13.4.6 | No cumple | Quitar el encabezado "Server: Kestrel" (`AddServerHeader = false`); verificado que hoy se envía. Menor. |
| V13.4.7 | Cumple | La API no sirve archivos; la app Angular, Estimado. |
| V14.2.5 | Cumple | Todo no-store (Estimado). |
| V14.2.6 | Cumple | Respuestas con lo mínimo (login). |
| V14.2.7 | No cumple | Política de retención y borrado de datos personales de residentes. |
| V15.1.4 | No cumple | Documentar componentes riesgosos y funcionalidad peligrosa. |
| V15.1.5 | No cumple | Documentar componentes riesgosos y funcionalidad peligrosa. |
| V15.2.4 | No cumple | Fijar versiones con archivo de bloqueo en NuGet y verificar procedencia (npm ya tiene package-lock). Estimado. |
| V15.2.5 | No cumple | Protecciones extra para los componentes riesgosos documentados. |
| V15.4.1 | Cumple | Sin estado compartido mutable ni bloqueos propios; async/await (Estimado). |
| V15.4.2 | Cumple | Comprobación y acción atómicas: índice único y ON CONFLICT. Tests de doble clic (PR 18 y 19). |
| V15.4.3 | Cumple | Sin estado compartido mutable ni bloqueos propios; async/await (Estimado). |
| V15.4.4 | Cumple | Sin estado compartido mutable ni bloqueos propios; async/await (Estimado). |
| V16.5.4 | Cumple | Manejador global de excepciones (PR 17). |
| Otros 37 requisitos de nivel 3 | No aplica | Sin OAuth, WebRTC, archivos, cookies, segundos factores ni cifrado propio (detalle en el CSV). |

## Archivos
`asvs-5.0-matriz.csv`: los 345 requisitos de los 17 capítulos (nivel, estado, tipo de pendiente, evidencia y texto oficial). Se abre con Excel o Google Sheets.

Cómo se actualiza: cada historia nueva revisa los requisitos de su capítulo (ej. V8 en caja y residentes, V5 si se agrega exportación) y actualiza esta matriz en su PR.
