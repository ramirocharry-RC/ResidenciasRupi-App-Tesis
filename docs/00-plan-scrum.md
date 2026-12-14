> Alcance metodológico: SDD/spec y el trabajo en GitHub rigen desde la etapa de Diseño en adelante; Diseño mantiene el marco clásico y los sprints de Scrum se aplican en Implementación. Estudio preliminar, Planificación, Relevamiento y Diagnóstico siguen la metodología clásica de Lardent y no se gestionan en este repositorio.

# Paso a paso: Scrum y repositorio – Grupo 23 · Residencias Rupi

Estado: PROPUESTA. Nada de esto está creado ni configurado. Cada acción de la sección 9 espera tu aprobación.
Fuentes: guía de GitHub del profesor (Bono), clases C08/C09/C10 (backlog, INVEST, sprints, DoR/DoD), T06 (CI/CD), consigna del Trabajo integrador (estructura de repo), borradores de diseño (CU01–CU42, 23 reportes + 6 ABM).
Nota: el repo/tablero de "Grupo 12 – FBA Viviendas" (link-repositorio.txt) es OTRO trabajo (Modelado). Este plan es para Rupi; no se mezclan.

## 1. Roles (equipo de 3 integrantes)
- Product Owner: Ramiro (decide prioridad y acepta historias). El administrador de Rupi no confirma más: la validación es contra lo relevado.
- Scrum Master / facilitador: rota por sprint entre los 3 integrantes para que todos lo vivan.
- Equipo de desarrollo: los 3. Sugerencia de foco: uno backend/BD, otro frontend Angular y otro testing/reportes. A confirmar.

## 2. Reglas de Scrum que adoptamos (según C10)
- Sprint de 2 semanas, cadencia fija.
- Ceremonias (versión equipo de 3): Planning día 1 (1–2 h), Daily de 15 min (puede ser por chat asincrónico), Review + Retro último día (1 h c/u). Retro cierra con 1–3 acciones con dueño y fecha.
- Capacidad inicial supuesta: 3 personas × ~8 pts por persona por sprint = 24 pts; se recalibra tras el sprint 1 (velocidad real).
- Estimación: story points Fibonacci (1,2,3,5,8). Una HU de más de 8 se divide.
- Prioridad: MoSCoW + valor/esfuerzo (C09).

## 3. Definition of Ready (HU lista para entrar a un sprint)
Formato "Como / quiero / para"; cumple INVEST; ≥3 criterios de aceptación Dado/Cuando/Entonces con uno de error; estimada; sin dependencia bloqueante; referencia al CU y a la fuente relevada.

## 4. Definition of Done
Criterios de aceptación verificados; código revisado por otra persona vía Pull Request; pruebas unitarias/integración pasando en CI; sin warnings de build; migración de BD incluida; probado en entorno local con datos de prueba; documentación breve actualizada; demo en la Review.

## 5. Backlog inicial
El backlog completo (visión, 9 épicas, features, 30 historias con puntos, MoSCoW, sprint propuesto y criterios de aceptación Dado/Cuando/Entonces, y trazabilidad con CU y los 23 reportes) está en `Backlog-epicas-features-historias.md`.
Plan por sprint (propuesta): S0 base técnica (repo, CI, esqueleto, BD) · S1 usuarios, residencias, camas y reservas · S2 alta/baja de residentes, cuotas, configuración · S3 cobranza, cuenta corriente, cuotas en bloque · S4 caja, impuestos y servicios · S5 informes principales y ocupación histórica · S6 reportes restantes, estabilización y entrega (hasta 05/03/2027 según tabla v1).

## 6. Repositorio: nombre y estructura sugeridos
Nombre: `residencias-rupi` (privado; es un caso real con datos de una empresa). Organización personal de Ramiro o cuenta compartida: a decidir.
```
README.md                 índice: integrantes, objetivo, cómo correr, links
docs/                     spec/SDD, requisitos, CU, ADR (decisiones, p.ej. stack), diagramas
  adr/ADR-001-stack.md
  historias/HU-XXX-*.md
  testing/
src/
  backend/                API ASP.NET Core (C#) + tests
  frontend/               Angular + tests
  db/                     migraciones y datos de prueba (sin datos reales)
.github/
  workflows/ci.yml
  ISSUE_TEMPLATE/         historia.yml, bug.yml
  pull_request_template.md
CONTRIBUTING.md           convenciones y flujo de ramas
```
Convenciones del documento "Nomenclatura para el desarrollo" (borrador, junto al documento oficial) aplican a nombres de código. Datos reales de residentes NUNCA al repo.

## 7. Ramas, commits y PR
- Rama `main` protegida (siempre verde), integración vía Pull Request con 1 revisión y CI en verde.
- Ramas cortas: `feature/HU-012-alta-residente`, `fix/...`. Rama `develop` no hace falta con 3 personas (trunk-based, como pide T06).
- Commits: `feat(residentes): alta con cama (HU-012)`; PR con "Closes #12".

## 8. Tablero y CI gratuito (GitHub, según la guía del profesor)
Equivalencias de la guía: Epic/Feature/Story = Issues con etiquetas; jerarquía = sub-issues; Iterations = campo "Sprint" tipo Iteration; Story Points/Prioridad = campos numérico y de selección en un GitHub Project.
- Project (Board) con columnas: Backlog · Ready · En curso · En revisión · Hecho; vistas: Backlog, Sprint actual, Roadmap.
- CI con GitHub Actions (gratis en repos privados dentro de la cuota; ilimitado si fuera público): build + tests de .NET y Angular, lint, y servicio PostgreSQL para tests de integración. Etapas según T06: build → lint → unitarios → integración. Despliegue (Continuous Delivery manual) queda para el final, solo si hay opción gratuita.
- Dependabot y escaneo de secretos activados (gratuitos).

## 9. Acciones concretas para que apruebes (ninguna hecha)
Marcá cuáles aprobás:
1. Decidir dónde vive el repo: cuenta personal de Ramiro (`ramirocharry-RC`) o una organización nueva. Recomiendo cuenta personal con los otros 2 integrantes como colaboradores.
2. Crear el repositorio privado `residencias-rupi` con README y .gitignore (.NET + Node).
3. Invitar a los otros 2 integrantes (necesito sus usuarios de GitHub; los tenés que pasar vos).
4. Proteger `main` (PR obligatorio, CI obligatoria).
5. Crear el GitHub Project con campos Sprint, Puntos, Prioridad y las 9 épicas como issues.
6. Cargar las historias de las épicas (borrador de HU ya existe en TESIS\diseño) como issues con sub-issues.
7. Agregar plantillas de issue/PR, CONTRIBUTING.md y el workflow de CI.
8. Subir `docs/` con la spec, CU, diagramas y el ADR del stack.
9. Armar el Sprint 0 (fechas, Planning Poker).
Todo se puede hacer desde el celular (web/app de GitHub) salvo el esqueleto de código, que lo hago yo cuando me autorices; no requiere que vayas a la PC.

## 10. Pendientes / dudas (no inventado)
- Fechas exactas de sprints: la tabla v1 dice desarrollo hasta 05/03/2027; falta fijar el inicio del Sprint 0 (propuesta: lunes 14/12/2026) y feriados de fin de año.
- Capacidad real de cada integrante (horas/semana): confirmar.
- Etapa actual del documento: la tesis aún figura en Diseño; este plan es para la etapa de Implementación y no cambia el documento oficial.
- Hosting gratuito para demo: sin definir (sin presupuesto).
- Otro hilo revisa la spec/SDD; las HU definitivas salen de ahí, este backlog se ajusta a lo que cierre.
