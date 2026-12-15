# BORRADOR – Plan para llevar el Diseño de Rupi al nivel que exige Bono
Grupo 23 – Residencias Rupi · 06/12/2026 · Solo propuesta. NO se toca el PDF ni el Diseño ya hecho. Nada se incorpora sin OK de Ramiro.

Reglas que rigen este plan: Rupi es la tesis y la app a construir; FBA es solo método (no se usan sus hechos); Villagra manda sobre Bono en lo que entra al documento; SDD, spec y GitHub rigen desde Diseño en adelante; todo sale como borrador aparte en TESIS\diseño; lo que figure en estos borradores se cita solo con fuentes del documento oficial.
Base: `control/Checklist-Modelado-materia-completa.md` (sección L), `diseno/Modelado-Bono-Matriz-de-cobertura-y-plan.md`, Paso 1 (contexto) y Paso 2 (dominio).

## Meta
Que el modelado de Rupi sea suficiente para que una IA lo programe sin inventar: análisis completo (4 vistas + Larman), diseño de clases con firmas, RNF medibles, ADR, plan de pruebas y HU piloto en 7 secciones.

## Fases (cada una termina en tu aprobación; no se avanza sin cerrar la anterior)
| Fase | Entregable (borrador) | Criterio de "listo" (pisos de Bono) | Depende de |
|---|---|---|---|
| A1 | Contexto (hecho) | ≥3 actores con rol claro; flechas verbo + sustantivo; sin actores genéricos | Tu validación de Excel e impresora |
| A2 | Dominio (hecho) | ≥6–8 conceptos, atributos del negocio, multiplicidad en ambos extremos, sin métodos | Tu validación de 3 puntos |
| A3 | Casos de uso detallados ("fully-dressed") del piloto + SSD, uno por escenario, con tabla de operaciones del sistema | Flujo numerado; ≤15–20 mensajes por SSD; parámetros tipados; un SSD por escenario | A2 |
| A4 | Revisión de los 6 diagramas de estados | ≥5 estados y una guarda cuando corresponda; sin cadenas triviales; evento en cada transición; sin guardas solapadas; estado ≠ actividad | A2 |
| A5 | Triángulo de Larman: matriz que cruza contexto, dominio, SSD y estados | Cada actor, concepto, operación y estado aparece en al menos otra vista; mismos nombres en todas | A1–A4 |
| B1 | Requisitos revisados | RF redactados en vocabulario del negocio (sin "tabla", "clase"…); atributos de gestión (ID, versión, estado, origen); chequeo de validez, consistencia, completitud, realismo y verificabilidad | A5 |
| B2 | RNF medibles | Atributo + escenario + métrica (p95, disponibilidad, tiempo de recuperación); ≥5; cada uno atado a una prueba | B1 |
| B3 | ADR-001 (stack) y ADR-002 (arquitectura) | Estado, contexto con RNF citados, ≥2 alternativas, decisión, consecuencias positivas y negativas | B2 |
| B4 | Componentes y despliegue UML | Coherentes entre sí y con la arquitectura elegida; despliegue sin costo (decisión ya tomada) | B3 |
| C1 | Diagrama de clases de diseño | ≥10 clases con estereotipos, atributos tipados, métodos con firma, interfaces y enumeraciones; nombres iguales al dominio y al diccionario | A5, B4 |
| C2 | Patrones (solo los que se justifiquen) | Por patrón: problema de Rupi, roles, por qué ese y no otro, qué pasaría sin él. Candidatos a evaluar: State, Factory, Adapter. Strategy solo si aparece una segunda variante | C1 |
| C3 | Secuencia de diseño de la HU piloto | Cada mensaje es un método que existe en C1; al menos un camino de error | C1 |
| C4 | ER y diccionario conciliados | Sin diferencias de nombres entre ER, diccionario y clases (hallazgo C-01 del plan de acción) | C1 |
| D1 | Contexto SDD: AGENTS.md, glosario, DoD verificable (15–30 ítems) | Cada regla verificable por un script | C1 |
| D2 | HU piloto en 7 secciones: acceso/permisos y caja | ≥4 criterios Dado/Cuando/Entonces con uno de error y uno de borde; "no incluye"; datos de prueba concretos; DoR | C3, D1 |
| D3 | Plan de testing y casos de prueba del piloto | Pirámide 70/20/8/2; un caso por criterio; un negativo y un valor límite por HU; una prueba ligada a un RNF; matriz criterio↔caso | D2 |
| E1 | Prototipo y evaluación heurística de las HU piloto | ≥2 pantallas con un estado de error; ≥3 heurísticas con severidad 0–4; una corrección con antes y después | D2 |
| E2 | Backlog ajustado | Must ≤ 60 %, HU ≤ 8 puntos, compromiso por debajo de la capacidad | D2 |
| F | Repo y tablero (solo con tu OK) | README que indexa todo; estructura de la guía | Todas |

## Qué entra al documento y qué no
- Al documento (Diseño) entra solo lo que pidió Villagra: base de datos y normalización, reportes con maqueta, ABM y una consulta o vista. Ya está en el PDF y no se toca.
- Todo lo demás (SSD, clases de diseño con firmas, ADR, specs, HU, testing, heurísticas) queda en estos borradores y, más adelante, en el repo. Si querés que alguna pieza pase al PDF, se decide una por una y por el hilo editor.
- Si al cruzar los borradores contra el PDF aparece una diferencia, se registra como hallazgo; no se corrige.

## Riesgos
1. Mezclar hechos de FBA: se evita citando solo fuentes de Rupi (entrevistas, documento del administrador, mandato ampliado).
2. Inventar reglas no relevadas (por ejemplo para empleados o préstamos): lo no relevado queda "pendiente", no se completa.
3. Dos niveles de nombres (inglés en el diccionario, español en el dominio): se define una tabla de equivalencias en A5.

## Para decidir
1. ¿Aprobás este orden de fases?
2. ¿La HU piloto son acceso/permisos y caja, o preferís cobranza de cuota?
3. Validar los puntos pendientes de A1 y A2.
