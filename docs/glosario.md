# Glosario del dominio – Residencias Rupi
Solo términos que figuran en el documento de la tesis (Grupo 23). Lo que no esté acá o en la spec se pregunta.

- **Administrador**: único perfil con acceso total; crea usuarios y asigna permisos. Hoy es el único que usa el sistema.
- **Usuario con permisos**: usuario creado por el Administrador que accede solo a los módulos asignados, con permiso "ver" o "modificar".
- **Módulo**: grupo de funciones del sistema (Residentes, Caja, Informes, etc.). El permiso es por módulo.
- **Residencia / unidad de negocio**: lugar de gestión (residencia o kiosco). Se inactiva, no se borra. Hoy: 4 activas en el sistema y una quinta residencia fuera del sistema.
- **Unidad de gestión**: la unidad de negocio a la que se imputa un movimiento de caja o un pago.
- **Residente**: persona alojada, con ficha (datos personales y valor de la cuota). Se da de baja pasando a inactivo.
- **Cuota**: importe mensual del residente; su valor histórico queda en la cuota generada.
- **Cuenta corriente**: movimientos de cargo y pago del residente.
- **Cobranza**: pago del residente, que ingresa a caja y se aplica a cuotas con saldo.
- **Caja**: registro de ingresos y egresos. Gastos de mantenimiento van en Caja.
- **Movimiento de caja**: ingreso o egreso con operación, grupo, concepto, fecha, importe, moneda, canal (efectivo o banco), nº de planilla y "pagar a".
- **Operación / grupo de operaciones**: catálogo que clasifica los movimientos de caja.
- **Nº de planilla**: número de la planilla en papel donde se anotó el movimiento; no se exige si el pago fue bancario.
- **Anular**: dejar el movimiento en cero pesos con registro de la anulación; no se borra.
- **Comprobante**: documento imprimible de un movimiento de caja.
- **Canal**: efectivo o banco (cuenta bancaria).
- **Cuadro de deuda / cuadro mensual**: informes existentes del sistema actual.
- **E1, E2, E3**: entrevistas del Relevamiento (ver tesis); **Proc.**: procedimiento relevado.
