# BORRADOR – Matriz de cobertura (consigna de Bono ↔ Rupi) y plan para que una IA pueda programar
Grupo 23 – Residencias Rupi · 06/12/2026 · NO va al documento oficial. Nada se aplica sin OK de Ramiro.

Base: consigna del integrador de Bono (11 puntos), borradores en `diseno/`, `scrum/` y `sdd/` (hechos por otros hilos hoy) y el Plan de acción 06/12. Estados según lo que dicen esos borradores; no re-auditado contra el PDF de 121 págs.

| # | Punto de Bono | Qué hay de Rupi | Estado | Qué falta para que una IA pueda programarlo |
|---|---|---|---|---|
| 1 | Backlog (visión, ≥3 épicas con ≥2 features, ≥15 HU INVEST, MoSCoW, puntos, trazabilidad) | `scrum/Backlog-epicas-features-historias.md`: visión, 9 épicas, 30 historias con puntos, MoSCoW y sprint propuesto, trazadas a CU | Borrador hecho | Revisar INVEST (HU grandes), dependencias y que las épicas citen su origen (mandato, TO-BE, diagnóstico) |
| 2 | Plan de sprints (capacidad, ≥3 sprints con objetivo, dependencias) | Propuesta S0–S6, sprint de 2 semanas, capacidad supuesta 24 pts | Parcial | Sprint goal por sprint, chequeo suma ≤ capacidad y orden de dependencias |
| 3 | Contexto + casos de uso (≥6, include/extend sin forzar) + tabla CU↔HU | 42 CU, 4 diagramas de CU; **Paso 1 contexto** (esta sesión) | Parcial | Aprobar contexto; revisar include/extend; tabla CU↔HU ya está como columna del backlog |
| 4 | RNF cuantificados (≥5) + arquitectura + componentes + despliegue UML | RNF01–08 (RNF08 no medible), 3 capas, tecnologías gratuitas | Parcial | RNF con atributo, escenario y métrica; diagrama de componentes y de despliegue |
| 5 | ≥1 ADR (≥2 alternativas, consecuencias negativas) | No hay | **Falta** | ADR-001 stack (Angular + C# + PostgreSQL, descartar microservicios), ADR-002 arquitectura en capas |
| 6 | Clases de diseño (≥10, tipadas, ≥2 patrones GoF) | Borrador de clases y ER (19 entidades); ER y diccionario con inconsistencias (C-01) | Parcial | Clases con atributos tipados y métodos; **State** (cuota/cama/residente) y **Strategy** (cálculo) con rol, alternativa descartada y qué pasaría sin ellos |
| 7 | Estados + secuencia (con camino de error) | 6 diagramas de estados | Parcial | Secuencia de una HU crítica (cobranza o caja) con mensajes que existan en las clases |
| 8 | HU completas (7 secciones, ≥4 criterios G/W/T, datos de prueba, DoR) | Criterios G/W/T ya redactados en el backlog | Parcial | Piloto: HU01 (acceso y permisos) y HU04 (caja) en 7 secciones con datos de prueba y "no incluye" |
| 9 | Plan de testing + casos de prueba + matriz criterio↔caso | No hay | **Falta** | Plan (pirámide 70/20/8/2), un caso por criterio, negativo y límite, una prueba ligada a un RNF |
| 10 | Prototipo + evaluación heurística (21 reglas) | 23 maquetas de reportes y 6 de ABM; interfaz solo conceptual (I-10) | Parcial | Mapa de navegación, estados de error y heurística por HU piloto con una corrección antes/después |
| 11 | Repo ordenado, README índice, tablero | Propuesto en `scrum/Paso-a-paso...`; **nada creado** | Propuesto | Crear repo y tablero (**necesita tu OK**) |
| + | Contexto SDD (AGENTS.md, glosario, DoD) | `sdd/Revision-spec-y-pasos-SDD.md` los lista como faltantes | **Falta** | AGENTS.md, glosario ubicuo y DoD verificable |

## Orden propuesto (paso a paso, cada paso termina en tu aprobación)
1. **Modelado de análisis con la técnica de Bono**: Paso 1 contexto (hecho, a validar) → 2 dominio → 3 SSD de los procesos críticos → 4 estados (revisar los 6) → 5 Triángulo de Larman (cruce de las 4 vistas).
2. **Diseño**: clases + patrones, ER corregido contra diccionario, RNF medibles, ADR, componentes y despliegue.
3. **Contexto SDD**: AGENTS.md, glosario, DoD.
4. **Piloto**: specs de 5 campos y HU completas de HU01 y HU04, con tests por criterio.
5. **Plan de testing** y casos de prueba del piloto.
6. **Repo y tablero** (solo con tu OK).

Cada paso sale como borrador en TESIS\diseño; al documento oficial solo entra lo que pidió Villagra para Diseño (BD, reportes, ABM, consulta).
