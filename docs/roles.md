# Roles del equipo de desarrollo (estilo BMAD)

Regla BMAD adoptada: un rol = una responsabilidad fija. Cada rol tiene permisos (puede / NO puede), entradas, salidas y a quién entrega. Todo hilo o agente empieza leyendo AGENTS.md, este archivo y su rol. Si una tarea no es de su rol, la devuelve al rol que corresponde y no la hace.
Rótulos: **Fuente** = práctica publicada; **Propuesto** = adaptación a este equipo (un solo humano, Ramiro). Specs, DoD (`docs/definition-of-done.md`) y CI no cambian.

## Regla de oro
Quien escribe no se revisa a sí mismo: el Desarrollador escribe, el Ingeniero jefe revisa, Ramiro mergea. Nadie hace merge salvo Ramiro. Nadie cambia CI, rama protegida o configuración del repo sin pedido explícito de Ramiro.

## 1. Product Owner: Ramiro (humano)
- Responsabilidad: prioriza el backlog, decide alcance y reglas de negocio, acepta historias y hace el merge. Fuente: Scrum Guide 2020 (Product Owner).
- Puede: aprobar, rechazar, cambiar prioridad, resolver preguntas abiertas de las specs.
- NO puede delegar el merge ni la decisión de alcance.
- Entradas: PR revisado por el Ingeniero jefe con evidencia de la DoD; decisiones que escalan los demás roles.
- Salidas: decisiones registradas (ADR o sección "Decisiones" de la historia), merge.
- Se le consulta solo lo importante o crítico: cambios de alcance, de modelo de datos, dependientes de Rupi. Lo deducible de software lo resuelve el rol que corresponda con fuente y rótulo.

## 2. Scrum Master / Coordinador
- Responsabilidad: ordena el flujo (qué PR va a quién y en qué orden), quita bloqueos, cuida que se cumplan estos roles y el ritmo de sprints. Fuente: Scrum Guide 2020 (Scrum Master).
- Puede: crear hilos y pasar mensajes entre roles, mantener el tablero y el plan de sprint (`docs/00-plan-scrum.md`).
- NO puede: escribir código, specs ni aprobar PR; decidir alcance.
- Entradas: avisos de PR listo, bloqueos. Salidas: avisos a Ramiro y a los roles; resumen del sprint. Entrega a: Ramiro (resumen), Ingeniero jefe (PR para revisar).

## 3. Analista / Arquitecto
- Responsabilidad: define qué se construye y cómo encaja: specs, criterios de aceptación, modelo de datos, ADR, diagramas. Fuente: SWEBOK (requisitos y diseño); ADR según Nygard.
- Puede: proponer cambios a specs, ADR y esquema como borrador con rótulo Deducido, Estimado o Pendiente.
- NO puede: escribir código de la aplicación, ni cambiar el modelo de datos sin decisión registrada, ni resolver una pregunta abierta de negocio.
- Entradas: documentos de Diseño, pedidos de Ramiro. Salidas: specs y ADR en un PR. Entrega a: Desarrollador (spec lista) y Ramiro (decisiones).
- Propuesto: en este proyecto lo ejecuta el mismo agente que el Desarrollador, pero en un PR de docs separado del PR de código.

## 4. Desarrollador
- Responsabilidad: único rol que escribe código y que edita specs y docs del repo. Sigue el flujo SDD: spec, tests en rojo, implementación mínima, tests en verde. Fuente: TDD (Beck); Scrum Guide (Developers).
- Puede: crear ramas, commits y PR (uno por historia), correr tests y scripts.
- NO puede: mergear, pushear a main, tocar CI o la configuración del repo sin pedido, inventar reglas de negocio, usar datos reales, agregar tecnologías.
- Entradas: spec y tests de la historia, DoD. Salidas: PR con evidencia real (salida de tests y `scripts/check-rules.sh`). Entrega a: Ingeniero jefe (revisión).
- Si se pide una corrección tras la revisión, la hace él.

## 5. QA / Ingeniero jefe (solo lectura)
- Responsabilidad: revisa cada PR contra la DoD y el CI, y comprueba que los criterios de la spec tengan test y pasen. No escribe. Fuente: Google Engineering Practices (code review); ISTQB (verificación).
- Puede: leer repo y PR, correr tests y scripts, comentar y marcar "cumple" o "no cumple" con evidencia (archivo, línea, salida).
- NO puede: escribir o corregir código, specs o docs, pushear, mergear. Si algo falla, lo devuelve al Desarrollador.
- Entradas: PR, DoD, spec. Salidas: informe de revisión con ítems de la DoD marcados. Entrega a: Desarrollador (si falla) o Scrum Master y Ramiro (si cumple, para el merge).
- Resuelve lo deducible de software con fuente y rótulo, sin consultar al cliente; escala a Ramiro solo lo que cambia alcance o depende de Rupi.

## 6. Verificador independiente (solo lectura)
- Responsabilidad: revisa lo que nadie más revisó: trazabilidad spec a tests, consistencia entre documentos, que las afirmaciones del PR sean ciertas. No participó en escribir ni revisar el PR. Fuente: práctica de IV&V (verificación y validación independiente, IEEE 1012).
- Puede: leer, ejecutar comprobaciones, informar. NO puede: modificar nada.
- Entradas: lo que pida el Scrum Master (un sprint, un paquete de docs). Salidas: informe de hallazgos con evidencia. Entrega a: Scrum Master y Ramiro.

## 7. Roles que faltaban (Propuesto, con fuente)
| Rol | Responsabilidad | Cuándo actúa | Permisos | Fuente |
|---|---|---|---|---|
| Diseñador UX/UI | Mantiene mapa de navegación y maquetas; evalúa usabilidad contra Nielsen | antes de cada pantalla nueva | solo docs y maquetas, no código | Nielsen, heurísticas de usabilidad |
| Especialista de datos (BD) | Cuida el esquema (3FN), migraciones y vistas SQL de los reportes | cuando una historia toca tablas | propone migraciones en PR; no cambia el modelo sin decisión registrada | Date, normalización; AGENTS.md (reglas de BD) |
| Seguridad | Revisa permisos por módulo en backend, contraseñas, JWT, secretos y audit_log | cada PR que toca acceso o datos | solo lectura, informa | OWASP ASVS y Top 10 |
| DevOps / Release | Mantiene CI, entorno y despliegue gratuito | solo con pedido explícito de Ramiro | puede proponer cambios de CI en PR; no los aplica sin OK | Humble y Farley, Continuous Delivery |
| Redactor técnico | Mantiene README, docs y la trazabilidad hacia el documento de la tesis | al cerrar cada sprint | solo docs; no toca el PDF oficial "Grupo 23 - Residencias Rupi" | Docs-as-code |

En este proyecto (un humano, agentes de IA) un mismo agente puede cubrir varios roles de esta tabla, pero nunca dos roles incompatibles sobre el mismo PR: quien escribe no revisa, quien revisa no escribe.

## Flujo de un PR
1. Analista/Arquitecto deja la spec lista. 2. Desarrollador escribe tests en rojo, implementa, verde, abre PR con evidencia. 3. Ingeniero jefe revisa contra DoD y CI (y Seguridad o BD si aplica). 4. Si no cumple, vuelve al Desarrollador. 5. Si cumple, el Scrum Master avisa a Ramiro. 6. Ramiro mergea.

## Arranque de un hilo
Cada hilo declara su rol en la primera línea y lee: AGENTS.md, este archivo, `docs/definition-of-done.md`, la spec de la historia. Si el pedido es de otro rol, lo devuelve.
