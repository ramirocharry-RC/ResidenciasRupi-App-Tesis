# BORRADOR - Requisitos funcionales y no funcionales (Etapa 5: Diseño)

Estado: borrador, no está en el documento oficial. Cada requisito remite a casos de uso (CU) del borrador de casos de uso y a una fuente que figura en el documento. Reemplazaría al "Requisitos funcionales (borrador inicial)" que hoy trae solo el módulo de camas.

## 1. Requisitos funcionales
El sistema debe:

| Nº | Requisito | Casos de uso | Fuente |
|---|---|---|---|
| RF01 | Permitir el acceso mediante inicio de sesión. | CU01 | Objetivo ampliado |
| RF02 | Permitir al Administrador (acceso total) crear usuarios y asignar a cada uno los módulos que puede ver y modificar. | CU02, CU03 | Alcance ampliado; Entrevista Nº 3, P1 |
| RF03 | Gestionar residencias y unidades de negocio: crear nuevas e inactivarlas sin perder historial. | CU04, CU05 | Alcance ampliado; E3 P9, P12 |
| RF04 | Gestionar habitaciones y camas, y mostrar disponibilidad y porcentaje de ocupación por residencia, de forma centralizada. | CU06, CU07 | Relevamiento del sistema actual; E2 P7 |
| RF05 | Registrar y consultar reservas de camas, incluidas las del año siguiente. | CU08, CU09 | Proc. 1; E2 P4 y P7 |
| RF06 | Consultar la ocupación histórica y comparar un mes con el mismo mes del año anterior. | CU10 | Alcance ampliado; E3 P20 |
| RF07 | Gestionar residentes: alta con ficha, asignación de cama, modificación, observaciones, baja con historial y búsqueda con filtros. | CU11-CU15 | Proc. 1 y 7; E2 P5; Relevamiento |
| RF08 | Generar la cuota mensual con su valor y cargar sus conceptos automáticamente. | CU16, CU17 | Proc. 2; Alcance ampliado |
| RF09 | Registrar en la cuenta corriente del residente conceptos adicionales, cobranzas, aplicación de la cobranza, descuentos e intereses (a mano), y créditos o débitos manuales, y consultarla. | CU18-CU20, CU23, CU40, CU41 | Proc. 2; E3 P2; Relevamiento |
| RF10 | Actualizar la cuota de un residente y todas las cuotas de un mismo valor en bloque. | CU21, CU22 | Proc. 3; Alcance ampliado; E3 P3 |
| RF11 | Registrar, editar, anular, imprimir y consultar movimientos de caja, con filtro por efectivo o cuenta bancaria; incluye gastos de mantenimiento. | CU24-CU27, CU42 | Proc. 4; E3 P6, P7 |
| RF12 | Gestionar impuestos y servicios: períodos, pago con unidad de gestión por defecto editable, lista "Para pagar", cuenta corriente y reporte de intereses pagados. | CU28-CU32 | Proc. 5; E3 P5, P11 |
| RF13 | Emitir los informes cuadro de deuda, cuadro mensual y listado de ingresos y egresos (exportable a Excel), y consultar resumen y listado de movimientos. | CU33-CU36 | Proc. 6; E3 P4, P9 |
| RF14 | Mantener la ficha de empleados. | CU37 | Alcance ampliado; E3 P9 |
| RF15 | Definir operaciones y grupos de operaciones de caja, monedas y menús. | CU38, CU39 | E3 P9 |

## 2. Requisitos no funcionales
| Nº | Requisito | Fuente |
|---|---|---|
| RNF01 | Es una aplicación web accesible con inicio de sesión. | Objetivo ampliado |
| RNF02 | Control de acceso por módulo (ver / modificar); un usuario solo accede a lo que se le asignó. | Alcance ampliado; E3 P1 |
| RNF03 | Conserva el historial: residentes y residencias se inactivan, no se borran; los movimientos de caja se anulan quedando en cero con su registro. | E3 P12; Relevamiento |
| RNF04 | Información confiable y consistente: los informes surgen de los datos cargados, sin planillas paralelas. | Objetivo ampliado ("informes confiables") |
| RNF05 | Interfaz en español y de uso similar al sistema actual, para mantener el flujo del usuario. | Relevamiento del sistema actual |
| RNF06 | Todas las residencias y unidades de negocio se gestionan en un mismo sistema, y el Administrador puede crear nuevas e inactivarlas (hoy son 4 activas en el sistema y una quinta residencia fuera del sistema aparte). | Entrevista Nº 2; Alcance ampliado; E3 P9, P12 |
| RNF07 | Se desarrolla y se despliega solo con herramientas gratuitas (Angular, C# con ASP.NET Core, PostgreSQL), sin hosting pago. | FODA (Disponibilidad de herramientas gratuitas) |
| RNF08 | Los datos tienen copia de seguridad periódica, el sistema funciona en los navegadores actuales de uso común y las consultas responden en un tiempo razonable para un único usuario administrador. | Criterio de diseño |

