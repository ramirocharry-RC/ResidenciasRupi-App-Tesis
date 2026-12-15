# BORRADOR - Arquitectura y tecnologías (Etapa 5: Diseño)

Estado: borrador, no está en el documento oficial. Criterio de elección : el equipo no tiene presupuesto, por eso todas las herramientas deben ser gratuitas. Esto coincide con la fortaleza "Disponibilidad de herramientas gratuitas" del FODA del documento.

## 1. Arquitectura
Aplicación web en tres capas: navegador (Angular) -> API REST (ASP.NET Core) -> base de datos (PostgreSQL). Autenticación con inicio de sesión y permisos por módulo (ver / modificar) validados en la API y reflejados en el menú. Modelo de datos: diagramas de clases y entidad-relación del modelado.

## 2. Tecnologías y verificación de costo
Se conserva el stack elegido por el equipo (Angular, C# con ASP.NET Core y PostgreSQL) y la proforma de nomenclatura; se ajustó solo lo siguiente: .NET 8 pasa a .NET 10 (LTS vigente) y se quitó SendGrid (servicio externo de correo, sin costo estable) porque ningún requisito pide enviar correos.

| Capa | Tecnología | Costo | Observación |
|---|---|---|---|
| Interfaz | Angular + TypeScript, estilos con Tailwind CSS | Gratis (código abierto, MIT / Apache 2.0) | Listados con filtros, formularios y guards por permiso |
| API | ASP.NET Core (.NET 10) + C# | Gratis (código abierto, MIT) | Versión LTS vigente |
| Validación y acceso a datos | FluentValidation y Entity Framework Core | Gratis (código abierto) | Migraciones y mapeo a tablas snake_case |
| Autenticación | Tokens JWT propios de ASP.NET Core | Gratis | Sin servicios externos de identidad |
| Base de datos | PostgreSQL | Gratis (código abierto) | Relaciones, transacciones, vistas y exportación; adecuada al volumen de las residencias |
| Entorno de desarrollo | Visual Studio Code (y Visual Studio Community para estudiantes) | Gratis | Verificar condiciones de licencia de Community |
| Control de versiones | Git y GitHub (plan gratuito) | Gratis | Se usa desde la etapa Scrum |
| Exportación a Excel | Biblioteca de código abierto (a elegir en Implementación) | Gratis | Necesaria por CU35 |
| Copias de seguridad | pg_dump programado de PostgreSQL | Gratis | RNF08 |

## 3. Despliegue sin costo
No hay presupuesto para hosting, así que el sistema se despliega sin servicios pagos:
- Desarrollo y presentación de la tesis: todo en las computadoras del equipo (Angular, API y PostgreSQL en local).
- Uso real por las Residencias Rupi: el API (Kestrel) y PostgreSQL corren en una computadora de la empresa, y la interfaz se sirve desde el mismo API. Solo el administrador usa el sistema por ahora, así que alcanza con una PC.
- Acceso desde otro lugar (opcional): un túnel gratuito (por ejemplo Cloudflare Tunnel) o una VPN gratuita, sin abrir puertos. Los servicios gratuitos de nube existen, pero suelen limitar horas y almacenamiento y cambian sus condiciones; conviene verificar sus condiciones antes de depender de uno.

## 4. Factibilidad y riesgos
- Todas las tecnologías son gratuitas y de uso extendido; no hay costo de licencias ni de hosting.
- Riesgo principal: la poca experiencia conjunta del equipo (FODA), no el costo. Mitigación: Scrum con sprints cortos.
- Riesgo operativo: si la PC de la empresa falla se pierde el servicio; se mitiga con la copia de seguridad programada guardada fuera de esa PC.
- Mantenimiento de versión: .NET 10 es LTS; actualizar a la próxima LTS queda fuera de este alcance.
