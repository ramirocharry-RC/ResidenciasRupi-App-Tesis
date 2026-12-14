# BORRADOR - Solución conceptual y factibilidad (Etapa 5: Diseño)

Estado: borrador, no está en el documento oficial. Fuentes: solo lo que figura en el documento (Mandato ampliado, tabla de problemas, Entrevistas Nº 2 y Nº 3, Relevamiento del sistema actual, Tabla de planificación). Metodología: Lardent, Cap. IV pp. 84-85 y Cap. XIII-XV.

## 1. Solución conceptual
Sistema de gestión web con inicio de sesión para las Residencias Rupi que reemplaza al sistema actual (adaptado de otro rubro) y reduce el trabajo en planillas y Excel. Integra en un solo sistema:
- Usuarios y permisos por módulo (ver / modificar). Un único perfil Administrador, con acceso total, crea los demás usuarios y asigna sus permisos (Entrevista Nº 3, P1).
- Residencias, unidades de negocio, habitaciones y camas, con baja de residencias sin perder historial (E3 P12).
- Reservas, ocupación e historial de ocupación mensual (E3 P20).
- Residentes y cuenta corriente: cuota con conceptos cargados automáticamente, actualización de cuotas en bloque (E3 P3), cobranza, aplicación de la cobranza, crédito/débito manual y comprobante.
- Caja con filtro por efectivo y cuenta bancaria (E3 P6, P9), gastos de mantenimiento como movimiento (E3 P7).
- Impuestos y servicios con unidad de gestión por defecto y reporte de intereses pagados (E3 P11).
- Informes: cuadro de deuda, cuadro mensual y listado de ingresos y egresos.
- Ficha de empleados (E3 P9).

Cada problema de la tabla de problemas se resuelve con una de estas funciones (matriz problema -> caso de uso en Auditoria-del-modelado y en Borrador-actores-y-casos-de-uso, columna Pr.1-8).

Queda fuera, por decisión del Diagnóstico: descuentos e intereses (a mano, E3 P2), Excel del balance (E3 P15), módulos contables que no se usan, planilla de asistencia, mantenimiento y formularios (por fuera del sistema).

## 2. Factibilidad
- Operativa: solo el administrador usa el sistema por ahora; los procedimientos y funciones ya están relevados (Relevamiento, Entrevistas Nº 2 y Nº 3) y la solución mantiene el flujo actual del usuario.
- Técnica: se usan tecnologías gratuitas y de uso extendido (Angular, ASP.NET Core con .NET 10 y PostgreSQL), sin costo de licencias ni de hosting (el sistema corre en una computadora de la empresa); el detalle está en Arquitectura y tecnologías. El principal riesgo es la poca experiencia conjunta del equipo (FODA), mitigado con Scrum.
- Temporal: Diseño 21/10-28/10/2026; desarrollo hasta 05/03/2027 según la Tabla de planificación (v1).
- Económica: al ser un trabajo académico realizado por el equipo, el desarrollo no tiene costo para las Residencias Rupi ni se cobra por él.

## 3. Puntos a decidir
Sin puntos pendientes.
