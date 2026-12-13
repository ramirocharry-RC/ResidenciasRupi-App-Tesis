# Roles del equipo: BMAD Method instalado

## Qué se instaló (verificado el 13/12/2026)
BMAD Method **7.2.1**, instalado con `npx bmad-method install -m method -t claude-code -y` (fuente oficial: https://github.com/bmad-code-org/BMAD-METHOD, guía: https://docs.bmad-method.org/start/install-bmad/). Quedó en `.claude/skills/` (agentes y flujos), `_bmad/` (configuración y scripts; `config.toml` con proyecto `residenciasrupi-app-tesis`, repo único `monorepo`, sin sistema de diseño) y `_bmad-output/` (tickets y planificación). Requiere Node 22+, uv y un agente compatible (Claude Code). Para ver el estado: decir `bmad status` al agente.

## Agentes de BMAD 7.2.1 y a quién corresponden acá
| Agente BMAD | Skill | Rol en este proyecto |
|---|---|---|
| Mary, Analyst | `bmad-agent-analyst` | aclara la necesidad con lo relevado |
| John, PM | `bmad-agent-pm` | requisitos y backlog |
| Sally, UX Designer | `bmad-agent-ux-designer` | pantallas y navegación |
| Winston, Architect | `bmad-agent-architect` | modelo de datos, ADR, arquitectura |
| Sofia, Product Owner (agente) | `bmad-agent-po` | prepara y divide el trabajo en tickets desde la spec (hace de "Scrum Master" de versiones anteriores) |
| Amelia, Developer | `bmad-agent-dev` + `bmad-build` | implementa con tests primero y abre el PR |
| QA | `bmad-qa-generate-e2e-tests` | **escribe**: diseño de pruebas y tests de aceptación/E2E, e informe de revisión en la historia |
| Revisión de código | `bmad-code-review`, `bmad-review` | revisión adversarial; la hace un hilo distinto del que escribió |
| (propio) Ingeniero jefe | solo lectura | comprueba DoD y CI antes del merge; no escribe |
| Product Owner humano | Ramiro | decide alcance y reglas de negocio, mergea |

Nota de fidelidad: en BMAD 7 el mismo agente (Amelia) construye y verifica, y el rol de Scrum Master y el de QA de la versión 6 se reparten entre Sofia y las skills de QA y revisión. El rol de Ingeniero jefe es una regla de este proyecto (pedido de Ramiro, 13/12), no de BMAD.

## Reglas del proyecto sobre BMAD (mandan sobre los valores por defecto)
1. **Quien escribe no revisa lo suyo.** Dev escribe; QA y la revisión de código las hace otro hilo; el Ingeniero jefe, que no escribió nada, da el visto bueno final.
2. **El QA escribe** (tests y su informe en la historia). **El Ingeniero jefe NO escribe**: solo lee, corre los comandos y marca cada ítem de la DoD con evidencia.
3. Solo Ramiro mergea. Nadie toca CI, rama protegida ni configuración del repo sin su pedido explícito.
4. No se cambian las specs, la DoD (`docs/definition-of-done.md`) ni el CI: BMAD se apoya en ellos.
5. Lo deducible de software lo resuelve el rol correspondiente con fuente y rótulo (Deducido, Estimado, Pendiente). A Ramiro solo lo importante, lo que cambia alcance o depende de Rupi.
6. Cada hilo declara su rol en la primera línea y lee AGENTS.md, este archivo, la DoD y la spec de su historia antes de actuar. Si el pedido es de otro rol, lo devuelve.
7. Qué reutiliza BMAD de lo existente: specs e historias (`docs/specs`, `docs/historias`) como tickets; ADR y `src/db/schema.sql` como arquitectura; `docs/definition-of-done.md` como lista de control; AGENTS.md como contexto del proyecto.

## Flujo de una historia
1. Sofia (PO agente) deja la historia lista desde la spec. 2. Amelia (Dev) escribe tests en rojo, implementa, pone verde y abre el PR con evidencia real. 3. QA escribe y corre los tests de aceptación y deja su informe en la historia; la revisión de código la hace otro hilo. 4. El Ingeniero jefe comprueba DoD y CI (solo lectura). 5. Si algo no cumple, vuelve a Dev. 6. Si cumple, se avisa a Ramiro y él mergea.
