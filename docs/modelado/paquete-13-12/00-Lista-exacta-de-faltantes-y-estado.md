# BORRADOR – Qué faltaba, qué se comprobó y qué quedó
Grupo 23 · Residencias Rupi · 12/12/2026. Cada ítem fue comprobado contra el archivo o el PDF indicado; lo que no pude verificar se dice.

## 1. Lo que ya existía (comprobado)
| Pieza | Dónde | Estado |
|---|---|---|
| Casos de uso CU01-CU42 con flujo principal | diseno/Borrador-descripciones-de-casos-de-uso.md | 42 sin huecos; sin flujos alternativos |
| Diagramas de casos de uso (4), estados (6), clases (11) y ER (12) | diseno/diagramas | los 11 y 12 NO coinciden con el diccionario (ver 07) |
| Requisitos RF01-RF15, RNF01-RNF08 | Borrador-requisitos.md | RNF no medibles |
| BD, normalización y reportes | Borrador-base..., Borrador-reporteria.md, PDF p. 95+ | en el PDF; no se toca |
| Contexto y dominio (Bono pasos 1 y 2) | Modelado-Bono-Paso1/Paso2 | hechos, con validaciones pendientes de Ramiro |
| Backlog de 53 historias con 3+ criterios (uno de error) | PR 2 del repo | 166 criterios; sin spec completa |
| Specs, historias y planes de HU01 y HU04 | repo, main (PR 1 mergeado) | pilotos hechos |
| ADR-001 | repo | sin alternativas |
| CI mínimo, plantillas de PR e issue | repo | sin base de datos, sin cobertura, sin reglas |

## 2. Faltantes conocidos: resultado
| Faltante | ¿Realmente faltaba? | Resultado |
|---|---|---|
| Diagramas de secuencia del sistema | Sí | 9 SSD + tabla de operaciones (01) |
| Estados con guardas | Sí (los del PDF no tienen) | 7 diagramas v2 (02). No llegan a 5 estados: se dice y no se inventa |
| Mapa de navegación y prototipo | Sí | mapa + 5 pantallas + evaluación heurística (03). Faltan las pantallas restantes |
| Spec por historia con criterios (53) | Parcial: criterios sí, spec solo 2 de 53 | 54 specs de 7 secciones (53 del backlog + HU19 historial); criterios agregados el 13/12 |
| Registro de decisiones del stack con alternativas | Sí | ADR-001 completo, ADR-002 a 005 (05) |
| RNF medibles | Sí | 12 RNF con métrica Estimado (04) |
| Patrones State y Factory Method | Sí | justificados con diagrama (06) |
| Plan de testing y casos de prueba | Sí | plan (08) + 205 casos en la matriz CSV |
| Consistencia diagramas 11 y 12 con el diccionario | Sí, confirmado: 13 diferencias | v2 regenerados con 20 entidades + DDL (07) |
| Numeración de CU | No era un error | 42 sin huecos; se propone orden de lectura, sin renumerar (07) |
| DoD | Parcial (8 ítems) | Ready 6, Done 10, proyecto 12 (09) |
| Arnés | Parcial (CI mínimo) | propuesta completa en arnes/ (11) |
| Diseño detallado (clases de diseño, secuencia, Larman) | Sí (pasos C1, C3, A5, B4 del plan) | hecho (10) |

## 3. Lo que sigue pendiente (no inventado)
1. Respuestas de Rupi/Ramiro: contraseñas e intentos, vencimiento de cuota, pago parcial de servicios, reactivar residencia, cancelar reserva, "ejercicio" del crédito/débito, tramos de antigüedad de deuda, datos obligatorios de ficha.
2. Números "Estimado" (RNF, puntos, sprints, cobertura).
3. SSD de habitaciones, catálogos y empleados; pantallas restantes (ficha de empleados, configuración, informes de valor agregado); firmas de servicios de reservas y configuración.
4. Verificar que los diagramas dentro del PDF (p. 92-95) coincidan con el diccionario (no pude leerlos: son imágenes).
5. Ejecutar el CI en GitHub y definir el hosting gratuito.
6. Las vistas SQL existentes (diseno/sql) no se probaron sobre el nuevo schema.sql.

## 4. Decisiones de Ramiro del 13/12/2026 (aplicadas a las specs)
Cobertura 80 %. user_name hasta 20 caracteres en la aplicación (el diccionario del PDF dice varchar(50): es un límite de validación más estricto, no cambia la tabla). Contraseña con validaciones (reglas exactas pendientes). Validación con formularios de Angular y también en el backend. Cama ocupada: no se puede quitar de la habitación; no aparece en el listado de camas para asignar o cambiar; si llega igual se rechaza con el cartel "Esa cama está ocupada". Specs actualizadas: 205 criterios y casos de prueba en 54 historias (se agregó HU19).

Agregado el 13/12 (Ramiro aprobó): **audit_log** (tabla 21, solo agregado; trigger comprobado en PostgreSQL 16), historia HU19 para consultarlo, y cartel de la acción realizada en toda acción que modifica datos. El PDF oficial sigue diciendo 20 tablas: pasarlo al documento es una decisión aparte del hilo editor. Decidido por Ramiro 13/12: los permisos siguen solo por módulo, no por residencia. Cada persona debe tener su propio usuario: el registro identifica al usuario, no a la persona.

Actualización 13/12 (2): 14 SSD (se sumaron reservas, carga de período, inactivar residencia, cuadro de deuda e historial) y 10 pantallas maquetadas.
