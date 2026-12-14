# BORRADOR – Ingeniero jefe: preguntas abiertas resueltas por deducción
Grupo 23 · Residencias Rupi · 13/12/2026 · Solo borrador. No modifica el PDF/Word oficial, el repo ni las specs; aplicar cada fila necesita el OK de Ramiro.

**Cómo leerlo.** «PDF» = "Grupo 23 - Residencias Rupi - FINAL 12-12.pdf" (137 págs.). «Spec» = specs-y-tests/Spec-E1..E5. Estados: **Deducido** (sale del PDF/specs o de una práctica estándar citada), **Estimado** (propuesta técnica razonable, número o valor sin dato relevado), **Resuelto** (ya decidido por Ramiro), **Pendiente** (depende de Rupi/Ramiro; no se inventa).

## 1. Resumen
De las 20 preguntas del documento «Continuación del Diseño» (sus págs. 3-5, no el PDF oficial): **la mayoría quedan Deducidas y varias Estimadas (rotulado en cada fila), 1 ya Resuelta (HU14a, la lista no estaba al día) y 1 con hecho de Rupi pendiente que NO bloquea programar (día de vencimiento)** (vencimiento de cuota y su efecto en antigüedad). Además se resuelven las decisiones técnicas abiertas (contraseña, intentos, sesión, hosting, formatos, validaciones). Ninguna contradice lo pedido por el profesor Villagra (BD normalizada a 3FN, 12-15 reportes con maqueta y metadata, ABM, vista con SQL); los desvíos menores con el PDF están en la sección 4.

## 2. Las 20 preguntas de la sección B
| Historia | Pregunta | Respuesta propuesta | Fuente | Estado |
|---|---|---|---|---|
| HU01a | Intentos fallidos, contraseña y sesión | **Intentos:** no bloquear la cuenta (la spec ya excluye «bloqueo de cuentas»; con un solo administrador un bloqueo lo dejaría afuera). Se limita la frecuencia del login: 5 intentos por minuto por IP, luego 429; mensaje genérico. **Contraseña:** mínimo 12 caracteres, sin exigir mayúsculas/números, rechazando claves comunes; guardada con hash (PasswordHasher de ASP.NET Core Identity). **Sesión:** token que vence a los 60 min, sin renovación automática en la v1 (se vuelve a ingresar); el token va en cookie HttpOnly, Secure, SameSite=Strict, porque la interfaz se sirve desde el mismo API. | Spec HU01a «No incluye»; PDF p. 137 (interfaz servida desde el API); OWASP ASVS 6.2.1 y NIST SP 800-63B rev. 4 (largo antes que composición); OWASP Authentication/Session Cheat Sheets | Estimado (valores) / Deducido (criterio) |
| HU01b | ¿Se puede inactivar un usuario? | Sí, nunca borrar. Solo el Administrador; el usuario inactivo no inicia sesión; no se puede inactivar al último administrador activo. | PDF p. 95-96 (users.is_active); ADR-003 «nada se borra»; RNF03; audit_log (ADR-006) | Deducido (nota 4.1) |
| HU01c | ¿Modificar implica ver? | Sí. En pantalla, tildar «modificar» tilda «ver»; en la base, restricción can_modify ⇒ can_view. | PDF p. 86 (permiso M o V); práctica: no se edita lo que no se ve | Deducido |
| HU12b | ¿Inactivar residencia con residentes activos? | No: se rechaza con aviso (CA2); se propone que el cartel indique cuántos residentes activos tiene. | Spec HU12b CA2; RNF03 | Deducido (rechazo) / Estimado (cartel con cantidad) |
| HU14a | ¿Quitar una cama ocupada? | No se puede; no aparece para asignar; si llega igual: «Esa cama está ocupada». | Decisión de Ramiro 13/12 (00-Lista, sección 4) | Resuelto (la lista de la pág. 3 está desactualizada) |
| HU17b | Alcance de «menús» | Sin entidad propia (el PDF lo dice en p. 94). El menú lateral se arma solo con los módulos que el usuario tiene permitidos (HU01c); el «alta de menús» del sistema viejo no se reproduce. Monedas: código único de 3 letras, no se borra una moneda en uso. | PDF p. 94 y 135 (menú lateral por módulo); CU39 | Deducido |
| HU16 | Datos obligatorios de la ficha de empleado | Obligatorios: nombre y apellido; opcionales: documento, teléfono, cargo (si se carga el documento, único). | PDF p. 97 (employees: first_name, last_name NN; el resto N; el PDF deja la obligatoriedad «abierta», p. 95/97). Unicidad del documento y formatos: propuesta | Deducido (lo NN del PDF) / Estimado (unicidad) |
| HU06b | Obligatoriedad documento/teléfono/email | Obligatorios: nombre, apellido y valor de cuota; documento, teléfono y email opcionales, pero con formato válido si se cargan (email con @, teléfono solo dígitos y símbolos). | PDF p. 97 (residents NN/N; obligatoriedad «abierta»); formatos: propuesta | Deducido (lo NN del PDF) / Estimado (formatos) |
| HU11 | Cuotas pendientes al dar de baja | La baja no borra ni perdona nada: la deuda queda en la cuenta corriente y se avisa antes de confirmar (CA2); no se generan cuotas nuevas porque ya no tiene cama; se pueden cargar cobros a un residente inactivo con saldo. | Spec HU11 CA2, HU07a CA2, HU07c3 CA3; ADR-003 | Deducido |
| HU06a1 | Importe y política de seña | El importe se escribe a mano al registrar la reserva (mayor que 0), sin valor fijo ni cálculo; se registra como concepto en la cuenta corriente. Devolución o aplicación de la seña: fuera de esta versión. | PDF p. 80 y 87 (la seña se carga como concepto, CU18) | Deducido |
| HU06a2 | Límite de anticipación | Solo el año en curso o el siguiente; más lejos se rechaza; fecha pasada se rechaza (CA2). | PDF CU08 (p. 80, «la del año siguiente») | Deducido (año siguiente) / Estimado (tope exacto) |
| HU07a | Día de vencimiento (due_date) | Parámetro de configuración (appsettings), no fijo en el código; valor inicial **día 10** del mes de la cuota. Cambiarlo no toca el código. | PDF p. 30/46 (hay descuento por pago en término); p. 91 («vencimiento de la cuota: pendiente de relevar»); due_date NN (p. 96) | Estimado (valor) / Pendiente (dato real de Rupi, no bloquea) |
| HU07c2 | Alcance de «ejercicio» | Ejercicio = año contable de la fecha del movimiento. No se guarda: se calcula del año de entry_date, porque el diccionario no tiene esa columna. «Referencia» = el campo concepto. Motivo obligatorio (propuesta). | PDF p. 58 (referencia, fecha, ejercicio e importe) vs. p. 96-97 (resident_account_entries sin «ejercicio»); ADR-004 (lo derivado no se almacena) | Estimado (nota 4.3) |
| HU07c3 | Importes de depósito e inscripción | Sin importe fijo: se ingresa a mano en cada alta (>0), tipo deposito / inscripcion / interes / otro. | PDF p. 58 («el concepto se carga a mano») | Deducido |
| HU04a | «Ver spec HU04»: ¿is_income y channel? ¿anulados en listados? | channel e is_income se guardan, no se derivan: una misma operación puede pagarse en efectivo o banco. El movimiento anulado conserva su importe y marca is_voided; en listados se muestra «Anulado» y en totales cuenta 0. | PDF p. 99 (justificación del canal), p. 58 y CU26 (p. 81/89), RNF04; reporte 18 («no anulados») | Deducido (nota 4.2) |
| HU04b | ¿Editar modifica o crea registro adicional? | Edita la misma fila; el «registro adicional» lo cubre audit_log con valores anterior y nuevo, usuario y fecha. No se crea un movimiento nuevo. | PDF p. 56 (E2 P11: «se edita… se crea un registro adicional si fuese necesario»); ADR-006 | Deducido |
| HU04d | Formato del comprobante | Una hoja A4 imprimible desde el navegador (CSS de impresión), con residencia, fecha, operación y grupo, concepto, importe en pesos, canal, nº de planilla, «pagar a», usuario que lo registró, nº de movimiento y sello «ANULADO» si corresponde. No es comprobante fiscal ni lleva numeración legal (ya está en «No incluye»). | PDF p. 58 y 89 (CU42); Spec HU04d «No incluye» | Estimado |
| HU09c | ¿Pago parcial de servicios? | No en esta versión: el pago menor al importe se rechaza con mensaje (propuesta); el mayor registra el excedente como interés (solo en pantalla, PDF). «Pago parcial» ya figura en «No incluye». | PDF p. 58 (excedente = interés); Spec HU09c | Deducido (excedente, no parcial) / Estimado (rechazo del menor) |
| HU03a | Definición de «deuda sin residencia» | Suma de las notas marcadas como detalle de deuda (is_debt_detail = true) de residentes sin cama vigente, con su importe; el cuadro de deuda las muestra en su propio renglón. | PDF p. 52 y 103; diccionario p. 96 (resident_notes) | Deducido (la pregunta estaba ya respondida en el PDF) |
| HU03e | Tramos de antigüedad | 0-30, 31-60 y más de 60 días desde el vencimiento; las cuotas no vencidas no cuentan. | PDF p. 106 (reporte 16) | Deducido (la pregunta estaba ya respondida; depende del día de vencimiento de HU07a) |

## 3. Otras decisiones técnicas abiertas
| Tema | Respuesta propuesta | Fuente | Estado |
|---|---|---|---|
| Reglas de contraseña (CA6 de HU01b) | Reemplazar «8 con mayúscula, minúscula y número» por «mínimo 12 caracteres, sin lista de claves comunes». Se valida en Angular y también en el backend (decisión de Ramiro 13/12, se mantiene). | NIST SP 800-63B rev. 4 (no imponer composición); OWASP ASVS 6.2.1 | Estimado |
| user_name | Hasta 20 caracteres en la aplicación; la columna sigue en varchar(50). Ya decidido. | 00-Lista, sección 4; PDF p. 97 | Resuelto |
| Hosting gratuito (ADR-005) | Base de datos: Neon (plan gratuito: 100 horas de cómputo y 1 GB por proyecto, se duerme a los 5 min de inactividad; no usar la base gratuita de Render, que vence a los 30 días según el PDF). API: se elige al empezar el Sprint 1 entre planes gratuitos con contenedor, verificando condiciones ese día. Copia con pg_dump guardada fuera del servicio. Desarrollo y la defensa de la tesis: todo local. | PDF p. 137; [Neon, límites del plan gratuito](https://neon.com/faqs/free-plan-limits-and-quotas) | Estimado (Render/API sin verificar) |
| Cobertura de pruebas | 80 % de líneas en el dominio. | Decisión de Ramiro 13/12 | Resuelto |
| Validaciones | Doble: formularios reactivos de Angular y validación en el backend (FluentValidation, ya decidido el 13/12); el backend es la que manda. Errores del API en JSON plano `{mensaje, errores[{campo, mensaje}]}` con mensajes en español (decisión del 13/12, PR 39). | Decisión de Ramiro 13/12; práctica estándar ASP.NET Core / OWASP Input Validation | Deducido |
| Formatos | Importes en numeric(12,2), en pesos, mostrados como 1.234,56; fechas dd/MM/aaaa; hora de Córdoba (America/Argentina/Cordoba) en pantalla y UTC en la base; textos en español. | PDF p. 97 (numeric(12,2)); Instrucciones del proyecto (moneda: pesos) | Deducido / Estimado (hora) |
| Borrado | Nunca borrado físico; se inactiva o se anula. | ADR-003; RNF03 | Deducido |
| Errores de permisos | 401 sin sesión, 403 sin permiso, 409 en conflictos (cama ocupada, cuota duplicada), 422 en validación. | Práctica HTTP estándar | Estimado |
| Números «Estimado» de RNF, puntos y sprints | Se mantienen como Estimado hasta medirlos en el Sprint 1; no hace falta confirmarlos antes de programar. | 04-Requisitos-no-funcionales | Estimado |
| Vistas SQL sin probar sobre schema.sql | Se prueban en PostgreSQL 16 antes del Sprint 1 (tarea técnica, no decisión). | 00-Lista, sección 3.6 | Pendiente (tarea) |
| CI sin ejecutar en GitHub | Ejecutarlo al aplicar el arnés (requiere OK de Ramiro sobre el repo). | 00-Lista, sección 3.5 | Pendiente (OK de Ramiro) |

## 4. Avisos de contradicciones y diferencias (revisados contra el PDF)
1. **Inactivar usuario (HU01b)**: el PDF no tiene un caso de uso de baja de usuarios y la spec lo excluye. Se propone permitirlo dentro de la edición de usuario (is_active ya existe). Es un agregado menor de alcance: queda en la lista de revisión.
2. **Anulación**: el relevamiento (PDF p. 58) dice que el movimiento «queda en cero», CU26 (p. 81/89) dice que «conserva su importe original». Se concilian así: se guarda el original y se muestra y suma como cero.
3. **«Ejercicio»**: aparece en el relevamiento (p. 58) pero no en el diccionario (p. 96); se deriva de la fecha.
4. **Tablas**: 21 con audit_log; el PDF dice 20 (ya anotado en 00-Lista).
5. **Lista de la pág. 3 de «Continuación del Diseño»**: tiene preguntas ya respondidas dentro del PDF (HU03a, HU03e) o decididas (HU14a). Conviene actualizarla cuando Ramiro apruebe.
6. **Profesor Villagra**: nada de lo anterior contradice lo pedido. Aviso: el stack, la BD a 3FN y los reportes no se tocan.
7. **No verificado**: no pude leer los diagramas del PDF (imágenes); la versión actual de los planes gratuitos de Render y de otros servicios para el API; el texto de las specs piloto del repo se leyó (spec-HU01 y spec-HU04) y sus preguntas coinciden con las de esta tabla.

## 5. Lo que SÍ necesita a Ramiro (tres cosas, en simple)
1. **¿Qué día vence la cuota en Rupi?** Hasta que lo sepas va el día 10 y se cambia sin tocar código. Importa porque define quién aparece como moroso y el reporte de antigüedad de la deuda.
2. **OK para aplicar estas respuestas** a las specs del paquete y a la «Continuación del Diseño» (todo borrador; el PDF oficial y el repo no se tocan).
3. **Hosting:** confirmar que la base va en Neon (gratis, sin tarjeta) y que el API se elige al empezar el Sprint 1. No hace falta cuenta hasta entonces.

Opcional para revisar: permitir inactivar usuarios (4.1).

## 6. Proceso de revisión de cada paso (regla de Ramiro 13/12)
Regla: cada paso lo revisa el ingeniero jefe, comprueba que cumpla la Definition of Done y recién entonces se le avisa a Ramiro para que haga el merge. Ramiro es el único que hace el merge (ítem P12 de la DoD). *Concepto de OAS/Scrum: la Definition of Done es la lista comprobable que define cuándo un incremento está terminado; sin ella «terminado» es opinión.*

| Momento | Quién | Qué hace |
|---|---|---|
| 1. Antes de empezar | Ingeniero jefe y Ramiro | El jefe verifica R1-R5 de la Definition of Ready (spec de 7 secciones, 3 a 7 criterios con error y borde, datos de prueba, estimación). R6 sigue siendo de Ramiro (aprueba la historia). Las preguntas abiertas se resuelven con la tabla de este documento una vez que Ramiro dé el OK de la sección 5; lo que cambia alcance, documento o repo, o depende de Rupi, siempre se consulta. |
| 2. Desarrollo | Hilo de desarrollo | Trabaja en una rama, tests antes que código, un PR por historia. |
| 3. Revisión | Ingeniero jefe, de solo lectura (persona o hilo distinto de quien escribió: ítem D8) | Revisa el PR contra los 10 ítems D1-D10: tests de cada criterio en verde, tests vistos en rojo antes (historial de commits), CI en verde, check-rules.sh, prueba 403 de permisos, schema.sql y migración, cobertura ≥ 80 %, sección 7 de la spec completa, prueba de humo con datos inventados; D8 es esta misma revisión. Además: cartel y fila en audit_log si modifica datos; nada fuera de la spec. |
| 4. Resultado | Ingeniero jefe | Escribe en el PR una lista de los 10 ítems con evidencia (enlace al check, salida del test). Si falla uno, se devuelve al desarrollo con el motivo; no se avisa a Ramiro. |
| 5. Aviso | Ingeniero jefe | Solo con los 10 ítems cumplidos, avisa a Ramiro en una línea: qué historia, que cumple la DoD y el enlace del PR. |
| 6. Merge | Ramiro | Hace el merge. Al cierre de cada sprint, el jefe repasa los 12 ítems del proyecto (P1-P12) antes de pedir la aprobación del cierre. |

Límites: el jefe no hace el merge, no cambia reglas de protección ni configura el repo sin la aprobación de Ramiro. Si un ítem de la DoD no se puede comprobar (por ejemplo CI sin ejecutar), se informa como «no verificado», no como cumplido.

**Aclaración de Ramiro (13/12):** el ingeniero jefe no hace todo sin consultarle: solo evita las preguntas que un jefe de sistemas resuelve sin consultar al cliente. Todo lo que cambie el alcance, el documento, el repo o dependa de Rupi o de Ramiro necesita su OK.

## 7. Respuestas de Ramiro (13/12, 04:40)
- **Vencimiento:** día 10 para todas las cuotas; admite excepción. Se resuelve sin cambiar el diccionario: el día 10 es el valor por defecto (appsettings) y la excepción se hace editando due_date de esa cuota (monthly_fees.due_date ya es propio de cada cuota). Estado: Resuelto (Ramiro); queda abierto solo si la excepción debe ser por residente para todos los meses (se propone: no, solo por cuota).
- **Hosting:** Base de datos: Neon (Deducido). El API se elige al empezar el Sprint 1.
- **Aplicar las respuestas a las specs:** sin respuesta todavía; nada se aplicó.
