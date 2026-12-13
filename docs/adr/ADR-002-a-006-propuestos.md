# BORRADOR – ADR (registro de decisiones de arquitectura)
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador. Completa el ADR-001 del repo (que dice "alternativas no documentadas").
**Concepto (Bono):** un ADR registra UNA decisión técnica: estado, contexto con requisitos que la motivan, alternativas, decisión y consecuencias buenas y malas. Sirve para que nadie (ni la IA) vuelva a discutir o cambie el stack sin dejar registro. Pisos: ≥2 alternativas y consecuencias positivas y negativas.
Aclaración: las decisiones ya las tomó Ramiro (stack: 29/10; sin hosting pago). Las alternativas son análisis del equipo de modelado, rotulado como tal; no cambian la decisión.

## ADR-001 – Stack tecnológico
- **Estado:** aceptado (Ramiro, 29/10/2026).
- **Contexto:** sin presupuesto (RNF09); un solo usuario hoy; equipo con poca experiencia conjunta (FODA); permisos por módulo en el servidor (RNF02); exportar a Excel (CU35).
- **Alternativas consideradas (análisis del equipo, no relevadas con Rupi):**
  | Capa | Elegida | Alternativas | Por qué no |
  |---|---|---|---|
  | Interfaz | Angular + TypeScript | React; Blazor | Angular trae formularios, rutas y guards por permiso integrados; el equipo ya lo definió |
  | API | C# ASP.NET Core .NET 10 (LTS) | Node.js con NestJS | Tipado fuerte y `decimal` nativo para dinero (AGENTS.md); mismo lenguaje que el dominio |
  | Base | PostgreSQL | SQLite; MySQL | Transacciones, vistas (ya hay 8 vistas SQL) y planes gratuitos en la nube; SQLite no sirve para uso concurrente |
- **Decisión:** Angular + ASP.NET Core + PostgreSQL con EF Core, FluentValidation y JWT propios.
- **Consecuencias positivas:** costo cero; herramientas maduras; `decimal` para dinero.
- **Consecuencias negativas:** dos lenguajes (TypeScript y C#); el hosting gratuito puede suspender el API por inactividad y la base gratuita de Render vence a los 30 días (PDF, Despliegue sin costo); el servicio se define al implementar (pendiente).

## ADR-002 – Arquitectura en capas
- **Estado:** propuesto (borrador).
- **Contexto:** RNF02 (permisos en el servidor), RNF03 (nada se borra), RNF04 (informes exactos), RNF10 (mantenibilidad).
- **Alternativas:** (a) tres capas con servicios de aplicación (propuesta); (b) monolito con controladores que acceden a EF directo; (c) microservicios.
- **Decisión propuesta:** (a). Capas: Angular → API REST (controladores finos) → servicios de aplicación (reglas) → repositorios EF Core → PostgreSQL. Las reglas del negocio viven solo en servicios; los informes leen vistas SQL.
- **Positivas:** las reglas se prueban sin base ni HTTP (pirámide de tests); un solo lugar donde validar permisos.
- **Negativas:** más archivos que (b) para un CRUD simple; (c) se descarta por costo y por un único usuario.

## ADR-003 – Nada se borra
- **Estado:** aceptado por el documento (RNF03; E3 P12). **Decisión:** residentes y residencias se inactivan; movimientos se anulan con voided_at y voided_by. **Consecuencia:** toda consulta filtra por is_active / is_voided; no hay DELETE en el código.

## ADR-004 – Saldos y estados derivados no se almacenan
- **Estado:** aceptado por el documento (diccionario, Normalización). **Consecuencia:** saldo, deuda, % de ocupación e interés se calculan en vistas o consultas; más lógica en reportes, cero inconsistencias.

## ADR-005 – Despliegue gratuito
- **Estado:** pendiente (el PDF lo deja para la implementación). **Opciones a verificar:** API en contenedor y PostgreSQL en planes gratuitos (el PDF menciona Render y Neon "a verificar"). Criterio de elección: base que no venza, copias con pg_dump, sin tarjeta. **Necesita decisión de Ramiro antes del Sprint 1** si se quiere probar en la nube.

## ADR-006 – Registro de auditoría (audit_log)
- **Estado:** aceptado por Ramiro (13/12/2026). **Contexto:** puede haber cambio de administrador o dos turnos; ante un error hay que saber quién fue. **Alternativas:** (a) tabla audit_log escrita por la aplicación (elegida); (b) triggers en cada tabla; (c) solo voided_by y voided_at. **Decisión:** (a), solo agregado, con un trigger que rechaza UPDATE y DELETE. **Consecuencias +:** trazabilidad total, historial no alterable. **Consecuencias −:** 21 tablas y no 20 (el PDF dice 20); cada servicio debe escribir el registro; crece con el uso (retención pendiente). Cada persona necesita su propio usuario; compartir uno anula el beneficio.
