# BORRADOR - Proforma de stack y nomenclatura para el desarrollo (Calidad aplicada al Diseño)

Estado: borrador, no está en el documento oficial. Es la proforma que hoy figura como "Borrador - Nomenclatura para el desarrollo" (Anexo que salió del documento), actualizada.

## Cambios respecto del borrador anterior
1. Stack: ASP.NET Core pasa de .NET 8 a **.NET 10** (LTS vigente).
2. Se quita el ejemplo "SendGrid__ApiKey" de variables de entorno: SendGrid es un servicio externo que no es gratuito de forma estable y el proyecto no tiene presupuesto. Se deja "Jwt__Key" y la cadena de conexión.
3. Se agregan filas para lo nuevo del Diseño: vistas de consulta (`vw_<nombre>` en snake_case, p. ej. vw_debt_aging), reportes y ABM en Angular (`<nombre>-report.component.ts`, `<nombre>-form.component.ts`).
4. Ejemplo de FK `residence_id` pasa a `business_unit_id`, que es el nombre de la entidad del modelo (residencias y kioscos son una sola entidad, BusinessUnit).

## Stack
Angular + TypeScript · ASP.NET Core (.NET 10) · C# · Entity Framework Core · PostgreSQL. Todo gratuito y de código abierto (ver Arquitectura y tecnologías).

## Proforma
| Elemento | Convención | Ejemplo |
|---|---|---|
| Entidades de dominio | <NombreSingular> en PascalCase, sin prefijos ni sufijos | Resident, Room, MonthlyFee |
| Tabla | <nombre_plural> en snake_case | residents, rooms, monthly_fees |
| Columnas | snake_case | first_name, due_date |
| Clave primaria | id | id |
| Clave foránea | <entidad_referenciada>_id | resident_id, business_unit_id |
| Vistas | vw_<nombre> en snake_case | vw_bed_occupancy, vw_debt_aging |
| Índices | ix_<tabla>_<columnas> | ix_residents_document_number |
| Clases / interfaces (C#) | PascalCase; interfaces con prefijo I | ResidentService, IResidentService, RupiDbContext |
| DTO | <Entidad><Propósito>Dto | CreateResidentDto |
| Validadores | <Entidad><Propósito>Validator | CreateResidentValidator |
| Controladores | <Entidad>Controller, plural | ResidentsController |
| Endpoints REST | /api/<recurso-plural> en kebab-case | /api/residents, /api/monthly-fees |
| Métodos (C#) | PascalCase, verbo + sustantivo; asincrónicos con sufijo Async | GetResidentByIdAsync, VoidMovement |
| Propiedades / campos privados / constantes | PascalCase / _camelCase / UPPER_SNAKE_CASE | FirstName / _dbContext / MAX_PAGE_SIZE |
| Enums | PascalCase singular | FeeStatus.Pending |
| Errores | <Entidad>Exception o Result<T> | ResidentNotFoundException |
| Componentes (Angular) | <nombre>-<tipo>.component.ts en kebab-case | resident-list.component.ts, debt-report.component.ts, resident-form.component.ts |
| Servicios, guards, interceptors | <nombre>.service.ts / .guard.ts / .interceptor.ts | resident.service.ts, role.guard.ts |
| Rutas y features (Angular) | kebab-case en plural | /residents, features/monthly-fees/ |
| Variables / constantes (TypeScript) | camelCase / UPPER_SNAKE_CASE | totalAmount / API_URL |
| Clases CSS | utilidades Tailwind + clases propias en kebab-case | status-badge |
| Migraciones EF Core | <Verbo><Entidad> | AddResidentsTable |
| Variables de entorno | UPPER_SNAKE_CASE | ConnectionStrings__RupiConnection, Jwt__Key |
| Configuración | appsettings.<Environment>.json | appsettings.Production.json |

## Reglas generales
1. Identificadores de código, base de datos, archivos y carpetas en inglés.
2. Texto visible al usuario final en español.
3. Comentarios en español.
4. Casing: PascalCase (clases, métodos, propiedades, componentes), camelCase (variables y parámetros), snake_case (tablas y columnas), kebab-case (archivos Angular, rutas, ramas Git), UPPER_SNAKE_CASE (constantes y variables de entorno).
5. Sin abreviaturas ambiguas (usr, res, hab) ni prefijos húngaros.
6. Singular para entidades, plural para tablas y endpoints.
7. Sufijos técnicos obligatorios: Dto, Service, Controller, Validator, Guard, Interceptor, Component, Async, Tests.
8. Nombres descriptivos (MonthlyFee, no Fee) y coherentes entre capas.

## Comportamiento (control)
- Todo nombre nuevo del Diseño (tablas, vistas, entidades, componentes) se controla contra esta proforma antes de incorporarse.
- Las tablas y vistas de los borradores de base de datos y reportería ya la cumplen.
