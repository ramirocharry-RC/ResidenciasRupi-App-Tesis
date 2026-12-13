# Residencias Rupi – Sistema de gestión

Sistema web de gestión para Residencias Rupi (Córdoba): residentes, camas y reservas, cuotas y cobranzas, caja, impuestos y servicios e informes.
Trabajo integrador de Práctica Profesional, 3.º año de Analista Universitario en Sistemas Informáticos (Grupo 23).

**Metodología:** clásica (Lardent) hasta el Diagnóstico; desde Diseño, SDD (spec primero) y GitHub; Scrum en Implementación.

**Stack (sin costo de hosting):** Angular · C# ASP.NET Core · PostgreSQL.

## Índice
| Documento | Contenido |
|---|---|
| [docs/00-plan-scrum.md](docs/00-plan-scrum.md) | Roles, sprints, DoR/DoD, ramas, CI |
| [docs/01-backlog.md](docs/01-backlog.md) | Épicas, features, historias y criterios de aceptación |
| [docs/adr/](docs/adr/) | Decisiones de arquitectura |
| [docs/historias/](docs/historias/) | Historias detalladas (pendiente) |
| [docs/testing/](docs/testing/) | Plan de pruebas (pendiente) |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Flujo de trabajo |

## Estructura
`src/backend` API · `src/frontend` Angular · `src/db` migraciones y datos de prueba.

## Reglas
- Nunca subir datos reales de residentes.
- Cambios a `main` solo por Pull Request.

Estado: Sprint 0 (preparación). Integrantes: Ramiro Charry, Pablo, Tobías.

## Cómo correr (Sprint 0)
- Base local: `docker compose up -d` (PostgreSQL 16 con schema.sql y datos de prueba).
- API: `cd src/backend && dotnet test` y `dotnet run --project Rupi.Api` (GET /api/estado).
- Web: `cd src/frontend && npm ci && npm test -- --watch=false && npm start`.

## Detrás de un proxy (hosting)

`Rupi__ConfiarEnProxy=true` se activa **solo en el hosting** (Render), donde la IP real del cliente llega en `X-Forwarded-For`. En local y en CI queda apagado: si se activara sin proxy, un cliente podría falsear su IP y esquivar el límite de intentos. Con esa opción activa, la API **solo debe ser accesible a través del proxy** (sin puerto público directo): si un cliente llegara a la API sin pasar por el proxy, podría enviar su propio `X-Forwarded-For` y falsear la IP.

## Pruebas E2E (Playwright)
Con la API en :5006 y Angular en :4200 levantados (ver arriba), `cd src/frontend && E2E_ADMIN_USER=<admin> E2E_ADMIN_PASSWORD=<clave> npm run e2e`. Usa el Chrome instalado. Corren también en el CI (job `e2e`), contra una base PostgreSQL de servicio.

## Plan B: todo en una PC con Docker
`JWT_KEY=$(openssl rand -hex 32) ADMIN_PASSWORD='<12 o más caracteres>' docker compose -f docker-compose.demo.yml up -d --build` levanta la base, la API y la web en http://localhost:8080 (usuario `admin_demo`). `bash scripts/reiniciar-demo.sh` deja los datos como nuevos. **Estado: no probado en una PC con Docker** (el entorno de desarrollo no tiene Docker); lo prueba el job `compose-plan-b` del CI y falta una corrida real en la notebook de la defensa.
