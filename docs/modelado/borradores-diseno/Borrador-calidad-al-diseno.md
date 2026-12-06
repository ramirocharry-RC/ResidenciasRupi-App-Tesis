# BORRADOR - Calidad aplicada al Diseño: proformas de lo nuevo

Estado: borrador, no está en el documento oficial. Se suma a "Calidad aplicada al Diseño" (hoy solo tiene la Proforma de Tablero Kanban para Implementación). Mismo formato que las proformas de las otras etapas: tabla con campos entre corchetes y tabla de comportamiento (regla y cómo se controla). Todas heredan la "Calidad aplicada a tablas". Referencia: Lardent, Cap. IV pp. 84-85 y Cap. XIII-XV; estructura de las tesis guía.

Flujo de trabajo de la etapa de diseño: diagramas\flujo-de-trabajo-diseno.png

## 1. Proforma de solución conceptual y factibilidad

| Campo | Contenido |
|---|---|
| Solución | [Qué integra el sistema y qué queda fuera, con la fuente de cada función] |
| Factibilidad | [Operativa, técnica, temporal y económica, con datos del documento] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Cada función remite a un problema o funcionalidad del mandato ampliado | Revisar la columna fuente |
| Lo fuera de alcance coincide con el Diagnóstico | Comparar con límite y alcance ampliado |
| La factibilidad usa datos del documento | Planificación, FODA y tecnologías |

## 2. Proforma de requisitos funcionales y no funcionales

| Campo | Contenido |
|---|---|
| Nº | [RF01 / RNF01] |
| Requisito | [El sistema debe... (verificable)] |
| Casos de uso | [CU relacionados] |
| Fuente | [Entrevista, procedimiento, problema o alcance ampliado] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Todo caso de uso tiene algún requisito funcional | Cruzar tabla de requisitos con casos de uso |
| Todo requisito cita una fuente del documento | Revisar la columna fuente |
| Redacción verificable | Se puede comprobar si se cumple |

## 3. Proforma de casos de uso (lista, diagrama y descripción)

| Campo | Contenido |
|---|---|
| Nº / nombre | [CU01 Verbo + objeto] |
| Módulo | [Módulo al que pertenece] |
| Actor y permiso | [Administrador / usuario con permisos: ver o modificar] |
| Precondición | [Qué debe cumplirse antes] |
| Flujo | [Pasos numerados] |
| Postcondición | [Estado del sistema al terminar] |
| Fuente | [Entrevista, procedimiento, problema o alcance ampliado] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Numeración única y consecutiva | Revisar la lista |
| Un actor principal por caso | Revisar el diagrama |
| Todo caso cita su fuente | Revisar la columna fuente |
| Lo no usado o no pedido figura como fuera del modelo | Comparar con Diagnóstico |

## 4. Proforma de diagrama de estados

| Campo | Contenido |
|---|---|
| Entidad | [Entidad con ciclo de vida] |
| Estados | [Estado inicial, intermedios y finales] |
| Transiciones | [Evento que cambia el estado y caso de uso] |
| Fuente | [Procedimiento o entrevista] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Se hace para entidades con ciclo de vida | Residente, cama, cuota, movimiento de caja, impuesto o servicio y residencia |
| Toda transición corresponde a un caso de uso | Cruzar con la lista de casos |
| No hay estados sin salida salvo los finales | Revisar el diagrama |

## 5. Proforma de diagrama de clases y entidad-relación

| Campo | Contenido |
|---|---|
| Entidad / tabla | [Resident / residents] |
| Para qué | [Caso de uso que la usa] |
| Relaciones y cardinalidad | [1-N, N-N con tabla intermedia] |
| Respaldo | [Fuente del documento] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Cada entidad se respalda en un caso de uso y una fuente | Revisar tabla de entidades |
| Nombres según la proforma de nomenclatura | Entidad en singular, tabla en plural |
| Las relaciones N-N se resuelven con tabla intermedia | Revisar el diagrama |

## 6. Proforma de base de datos y normalización

| Campo | Contenido |
|---|---|
| Tabla | [Nombre en snake_case plural] |
| Columnas | [id, claves foráneas y datos] |
| Caso de uso | [CU que la usa] |
| Normalización | [Forma normal alcanzada y justificación] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Toda tabla tiene clave primaria id | Revisar el diccionario |
| No se guardan datos derivables | Saldos, deuda y porcentajes se calculan |
| Las tablas del diccionario coinciden con el diagrama ER | Comparar en ambos sentidos |
| Se llega a 3FN | Ejemplo paso a paso de 1FN a 3FN |

## 7. Proforma de reporte (maqueta y metadata)

| Campo | Contenido |
|---|---|
| Nº / nombre | [Nombre del reporte] |
| Objetivo | [Para qué sirve] |
| Módulo y permiso | [Módulo (ver)] · [CU] |
| Parámetros | [Filtros] |
| Columnas | [Datos que muestra] |
| Tablas de origen | [Tablas o vistas] |
| Regla de cálculo | [Cómo se obtiene cada total] |
| Fuente y maqueta | [Fuente del documento] · [Imagen de la maqueta] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Se distinguen existentes y de valor agregado | Columna tipo del catálogo |
| Entre 12 y 15 de valor agregado | Contar el catálogo |
| Datos de ejemplo identificados como tales | Revisar el pie de la maqueta |
| Los listados se exportan a Excel | Botón en la maqueta |

## 8. Proforma de vistas de consulta

| Campo | Contenido |
|---|---|
| Vista | [vw_nombre] |
| Reporte que alimenta | [Nº de reporte] |
| Consulta | [SQL de extracción] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Solo leen datos | No modifican tablas |
| Excluyen anulados | Condición en la consulta |
| Sus columnas existen en el diccionario | Cruzar con el diccionario |

## 9. Proforma de aBM

| Campo | Contenido |
|---|---|
| Proceso | [Residentes, usuarios, caja...] |
| Listado | [Búsqueda y filtros] |
| Formulario | [Alta y modificación] |
| Baja | [Confirmación y efecto] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| La baja no borra: pasa a inactivo o anulado | Se conserva el historial |
| Campos obligatorios marcados | Revisar el formulario |
| Acciones según el permiso ver o modificar | Revisar con el usuario con permisos |

## 10. Proforma de interfaz de usuario

| Campo | Contenido |
|---|---|
| Módulo | [Módulo del menú] |
| Pantallas | [Listado, ficha, formulario] |
| Caso de uso | [CU que cubre] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| El menú muestra solo los módulos con permiso | Probar con un usuario con permisos |
| Nombres y orden de campos acordes al sistema actual | Comparar con el relevamiento |
| Cada pantalla remite a un caso de uso | Revisar la columna caso de uso |

## 11. Proforma de arquitectura, stack y nomenclatura

| Campo | Contenido |
|---|---|
| Capa | [Interfaz, API, base de datos...] |
| Tecnología | [Nombre y versión] |
| Costo | [Gratis / pago] |
| Observación | [Por qué se eligió] |

Comportamiento

| Regla | Cómo se controla |
|---|---|
| Todas las tecnologías son gratuitas | Columna costo |
| Stack: Angular, C# con ASP.NET Core (.NET 10) y PostgreSQL | Revisar la tabla |
| Todo nombre nuevo se controla contra la nomenclatura | Convención de la proforma de nomenclatura |
