# BORRADOR – Diagramas de secuencia del sistema (SSD)
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador; no está en el documento oficial.
**Qué es un SSD (concepto de Bono):** muestra, para UN escenario de un caso de uso, los mensajes entre el actor y el sistema tratado como caja negra. Cada mensaje es una "operación del sistema" con parámetros tipados. Sirve para pasar del caso de uso (qué hace el usuario) a las firmas que después se programan. Pisos de Bono: un SSD por escenario, hasta 15-20 mensajes, parámetros tipados.
Fuentes: Borrador-descripciones-de-casos-de-uso.md (flujos CU01-CU42), diccionario de datos del PDF vigente (tipos). Las ramas "else" son los errores que el borrador de casos de uso dejó pendientes; sus mensajes son PROPUESTA y quedan sujetos a la spec de cada historia.

| SSD | Caso de uso | Historia | Imagen |
|---|---|---|---|
| 1 Iniciar sesión | CU01 | HU01a | diagramas/ssd-01-iniciar-sesion.png |
| 2 Crear usuario y asignar permisos | CU02, CU03 | HU01b, HU01c | diagramas/ssd-02-crear-usuario-y-permisos.png |
| 3 Alta de residente con cama | CU11 | HU06b | diagramas/ssd-03-alta-residente-con-cama.png |
| 4 Generar cuota mensual | CU16, CU17 | HU07a, HU08 | diagramas/ssd-04-generar-cuota-mensual.png |
| 5 Cobranza y aplicación | CU19, CU40 | HU07b1, HU07b2 | diagramas/ssd-05-cobranza-y-aplicacion.png |
| 6 Anular movimiento de caja | CU26 | HU04c | diagramas/ssd-06-anular-movimiento.png |
| 7 Pago de impuesto o servicio | CU30, CU31 | HU09c, HU09d | diagramas/ssd-07-pago-impuesto-servicio.png |
| 8 Baja de residente | CU14 | HU11 | diagramas/ssd-08-baja-residente.png |
| 9 Actualizar cuotas en bloque | CU22 | HU02b | diagramas/ssd-09-actualizar-cuotas-en-bloque.png |
| 10 Registrar reserva de cama | CU08 | HU06a1 | diagramas/ssd-10-registrar-reserva.png |
| 11 Cargar período de impuesto o servicio | CU29 | HU09b | diagramas/ssd-11-cargar-periodo-servicio.png |
| 12 Inactivar residencia | CU05 | HU12b | diagramas/ssd-12-inactivar-residencia.png |
| 13 Consultar cuadro de deuda | CU33 | HU03a | diagramas/ssd-13-consultar-cuadro-de-deuda.png |
| 14 Consultar historial de acciones | HU19 (CU43 propuesto) | HU19 | diagramas/ssd-14-consultar-historial.png |
| 15 Gestionar habitaciones y camas | CU06 | HU14a | diagramas/ssd-15-gestionar-habitaciones.mmd |
| 16 Gestionar catálogos (operaciones, monedas) | CU38, CU39 | HU17a, HU17b | diagramas/ssd-16-gestionar-catalogos.mmd |
| 17 Ficha de empleado | CU37 | HU16 | diagramas/ssd-17-ficha-de-empleado.mmd |

## Tabla de operaciones del sistema
| Operación | Parámetros (tipo) | Devuelve | Error principal |
|---|---|---|---|
| iniciarSesion | userName string, password string | token, módulos con ver/modificar | credenciales inválidas (mensaje genérico) |
| crearUsuario | userName string, password string | userId int | user_name repetido |
| asignarPermisos | userId int, lista (moduleCode string, canView bool, canModify bool) | confirmación | usuario inexistente |
| consultarCamasLibres | businessUnitId int | lista de camas | — |
| registrarResidente | ficha, bedId int, startDate date | residentId int | cama ocupada; datos obligatorios |
| generarCuotas | period date | resumen generadas/omitidas | período ya generado |
| registrarCobranza | residentId, cashOperationId, businessUnitId, movementDate, period, currencyId, amount decimal, channel, bankAccountId?, receiptNumber? | cashMovementId int | planilla o cuenta faltante |
| consultarCuotasConSaldo | residentId int | cuotas con importe y saldo | — |
| aplicarCobranza | cashMovementId int, lista (monthlyFeeId int, appliedAmount decimal) | saldos actualizados | suma aplicada mayor al importe |
| anularMovimiento | cashMovementId int | confirmación | ya anulado |
| registrarPagoServicio | chargeId int, businessUnitId int?, paidAmount decimal, paidDate date | período pagado | período ya pagado |
| darDeBajaResidente | residentId int, endDate date | confirmación | residente no activo |
| previsualizarActualizacion / actualizarCuotasEnBloque | valorActual decimal, valorNuevo decimal | cantidad de fichas | valorNuevo no positivo; sin coincidencias |
| guardarHabitacion / cambiarCantidadDeCamas | businessUnitId int, number string, roomType string, gender string?, bedCount int / roomId int, bedCount int | roomId; confirmación | número repetido; cama ocupada |
| guardarOperacionDeCaja / guardarMoneda / eliminar | cashOperationGroupId int, name string, isCash bool / code string(3), name string / catalogo string, id int | id; confirmación | code repetido; registro en uso |
| guardarEmpleado / inactivarEmpleado | firstName, lastName string, documentNumber string?, phone string?, position string? / employeeId int | employeeId int | empleado repetido; campo vacío |

## Pendiente
Desde el 13/12 los SSD de la respuesta incluyen el cartel de la acción realizada y el registro en audit_log. Los SSD 15 a 17 (habitaciones, catálogos, empleados) se agregaron el 13/12 como fuente .mmd; la imagen PNG se genera con el mismo procedimiento que los demás. Los nombres de operaciones son Estimado hasta la spec de cada historia.
