# BORRADOR – Diseño detallado: clases de diseño, secuencia de diseño y triángulo de Larman
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador. Cierra los pasos C1, C3, A5 y B4 del Plan-llevar-el-Diseno-al-nivel-de-Bono.md. Nada va al documento oficial.

## 1. Arquitectura de componentes (B4)
Imagen: diagramas/arquitectura-componentes.png. Tres capas más vistas SQL para informes y copia con pg_dump (coincide con el PDF: Arquitectura y tecnologías). Despliegue sin costo: servicio gratuito por definir (ADR-005).

## 2. Diagrama de clases de diseño (C1)
Imagen: diagramas/clases-diseno-servicios.png. 12 clases/interfaces: 8 servicios de aplicación con firmas tipadas, PermissionChecker, IRepository<T>, 2 entidades con comportamiento (CuotaMensual, CashMovement) y la enumeración Accion. Las entidades de datos (20) son las del diagrama de clases 11 v2 (clases-11-diagrama-de-clases.png). Nombres iguales al dominio y al diccionario.
**Concepto:** el diagrama de clases de *dominio* (11) describe el negocio; el de *diseño* agrega servicios, métodos con firma y dependencias: es lo que la IA necesita para programar sin inventar nombres.
Pendiente: firmas de los servicios de reservas, ocupación y configuración (siguen el patrón de CashService).

## 3. Secuencia de diseño del piloto (C3)
Imagen: diagramas/sec-diseno-anular.png (HU04c). Cada mensaje es un método de la sección 2 (AnularMovimiento, Puede, Anular) y tiene dos caminos de error: sin permiso (403) y ya anulado (409). Los códigos HTTP son propuesta.

## 4. Triángulo de Larman: coherencia entre vistas (A5)
**Concepto:** Larman propone que contexto (actores), dominio (conceptos), operaciones del sistema (SSD) y estados se corroboren entre sí: todo lo que aparece en una vista debe aparecer en otra y con el mismo nombre.
| Concepto de dominio | Operación del sistema (SSD) | Estado (diagrama) | Tabla |
|---|---|---|---|
| Usuario / permisos | iniciarSesion, crearUsuario, asignarPermisos | Usuario (Sin / Con permisos) | users, user_module_permissions |
| Residente | registrarResidente, darDeBajaResidente | Residente | residents, bed_assignments |
| Cama / habitación | consultarCamasLibres | Cama | beds, rooms |
| Reserva | (SSD pendiente) | Residente "Con reserva", Cama "Reservada" | bed_reservations |
| Cuota mensual | generarCuotas, actualizarCuotasEnBloque | Cuota | monthly_fees |
| Cobranza / aplicación | registrarCobranza, aplicarCobranza | Cuota, Movimiento | cash_movements, payment_applications |
| Movimiento de caja | anularMovimiento | Movimiento de caja | cash_movements |
| Impuesto o servicio | registrarPagoServicio | Impuesto o servicio | tax_services, tax_service_charges |
| Residencia / unidad | (CU04-CU05, sin SSD) | Residencia | business_units |
**Huecos encontrados:** Reserva y Residencia tienen estado y tabla pero no SSD (operaciones simples de alta/inactivar); Empleado, Moneda y Cuenta bancaria son catálogos sin estado ni SSD (esperable). Los actores del contexto (Administrador, Usuario con permisos) coinciden con los de los SSD. Ninguna diferencia de nombres entre vistas, salvo las ya listadas en 07-Consistencia.
