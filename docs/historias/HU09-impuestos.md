### HU09 · Impuestos y servicios: HU09a Gestionar impuestos y servicios · HU09b Cargar impuesto o servicio de un período · HU09d Lista "Para pagar" y cuenta corriente del servicio

| Campo | Valor |
|---|---|
| Épica | E4 Caja, impuestos y servicios · F4.2 Impuestos y servicios |
| Casos de uso | CU28 (HU09a), CU29 (HU09b), CU31 (HU09d) |
| Spec | [Spec-E4-Caja.md](../specs/Spec-E4-Caja.md), secciones HU09a, HU09b y HU09d |
| Módulo / permiso | impuestos · ver para consultar ("Para pagar", cuenta corriente, lista), modificar para agregar, quitar y cargar |
| Estado | Backend y pantalla implementados con tests en verde (rama feat/hu09-impuestos, apilada sobre feat/hu12-residencias). HU09c (registrar pago): backend (`PagarImpuestoTests`) y pantalla de pago hechos. Falta revisión (QA y código) y aprobación de Ramiro |

**1. Historia.** Como Administrador (o usuario con permiso modificar en Impuestos y servicios) quiero dar de alta los impuestos y servicios de cada residencia, cargar el importe de cada período y ver qué hay para pagar y la cuenta corriente de cada uno, para no olvidar vencimientos y saber cuánto se debe.

**2. Criterios de aceptación** (copiados de la spec)
- HU09a CA1 [normal]: Dado el Administrador, cuando agrega un impuesto o servicio con su cuenta corriente, entonces queda disponible.
- HU09a CA2 [error]: Dado un ítem repetido, cuando se agrega, entonces se rechaza.
- HU09a CA3 [borde]: Dado un ítem con movimientos, cuando se intenta borrar, entonces se rechaza.
- HU09a CA4 [normal]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle.
- HU09b CA1 [normal]: Dado un impuesto y un período, cuando se carga, entonces aparece en 'Para pagar'.
- HU09b CA2 [error]: Dado un período ya cargado, cuando se repite, entonces se rechaza.
- HU09b CA3 [borde]: Dado un importe cero, cuando se carga, entonces se pide confirmación.
- HU09b CA4 [normal]: igual a HU09a CA4, para la carga.
- HU09d CA1 [normal]: Dados impuestos pendientes, cuando se abre 'Para pagar', entonces se listan por vencimiento.
- HU09d CA2 [normal]: Dado un servicio, cuando se abre su cuenta corriente, entonces se ven cargas y pagos.
- HU09d CA3 [borde]: Dado un servicio sin movimientos, cuando se abre, entonces muestra saldo cero.
- HU09d CA4 [error]: Dado un usuario sin permiso 'ver' en Impuestos y servicios, cuando abre 'Para pagar', entonces se rechaza.

**3. Tabla de tests** (`src/backend/Rupi.Api.Tests/ImpuestosTests.cs`, contra PostgreSQL real)

| Test | Criterio | Tipo | Nombre | Estado |
|---|---|---|---|---|
| T-HU09a-1 | HU09a CA1 | normal | `HU09a_AgregaImpuestoServicioSu_Administrador_QuedaDisponible` | Verde |
| T-HU09a-2 | HU09a CA2 | error | `HU09a_Agrega_ItemRepetido_Rechaza` | Verde |
| T-HU09a-3 | HU09a CA3 | borde | `HU09a_IntentaBorrar_ItemMovimientos_Rechaza` | Verde |
| T-HU09a-4 | HU09a CA4 | normal | `HU09a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Verde |
| T-HU09b-1 | HU09b CA1 | normal | `HU09b_Carga_ImpuestoPeriodo_AparecePagar` | Verde |
| T-HU09b-2 | HU09b CA2 | error | `HU09b_Repite_PeriodoYaCargado_Rechaza` | Verde |
| T-HU09b-3 | HU09b CA3 | borde | `HU09b_Carga_ImporteCero_PideConfirmacion` | Verde |
| T-HU09b-4 | HU09b CA4 | normal | `HU09b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada` | Verde |
| T-HU09d-1 | HU09d CA1 | normal | `HU09d_AbrePagar_ImpuestosPendientes_ListanVencimiento` | Verde |
| T-HU09d-2 | HU09d CA2 | normal | `HU09d_AbreSuCuentaCorriente_Servicio_VenCargasPagos` | Verde |
| T-HU09d-3 | HU09d CA3 | borde | `HU09d_Abre_ServicioSinMovimientos_MuestraSaldoCero` | Verde |
| T-HU09d-4 | HU09d CA4 | error | `HU09d_AbrePagar_UsuarioSinPermisoVer_Rechaza` | Verde |
| extra (D5) | RNF02 | error | `HU09_ModificaImpuestos_UsuarioSoloVer_BackendRechaza` | Verde |
| extra | validación | error | `HU09_Guarda_DatosNoValidos_SenalaCampo` | Verde |

Los tests se vieron en rojo (404, sin endpoint) en un commit previo al de la implementación. Las filas de HU09c de la matriz siguen sin test (historia no hecha).

**4. Notas de desarrollo.**
- Tablas: `tax_services` y `tax_service_charges` (sin cambios en `schema.sql`). `business_units` se lee con la entidad `UnidadDeNegocio` de HU12.
- Endpoints:
  - `GET /api/tax-services` (ver): activos, ordenados por unidad y nombre, con `businessUnitName`. `?incluirInactivos=true` incluye los inactivos.
  - `POST /api/tax-services` (modificar): `{ businessUnitId, name, serviceType }`. 201 `{ id, mensaje }`; 409 si ya existe en esa unidad; 400 `{ mensaje, errores: [{ campo, mensaje }] }` (también si la unidad no existe o está inactiva, campo `businessUnitId`).
  - `POST /api/tax-services/{id}/deactivate` (modificar): "quitar". 200 `{ mensaje }`; 409 si tiene movimientos (viene `movimientos` con la cantidad) o si ya estaba inactivo; 404 si no existe.
  - `POST /api/tax-services/{id}/charges` (modificar): `{ period, dueDate, amount, confirmarImporteCero }`. 201 `{ id, mensaje }`; 409 si el período ya está cargado; 409 `{ mensaje, requiereConfirmacion: true }` si el importe es cero sin confirmar (no se guarda nada; se reenvía con `confirmarImporteCero: true`); 409 si el servicio está inactivo; 404 si no existe; 400 por validación.
  - `GET /api/charges/to-pay` (ver): cargos pendientes (`paid_date` nulo) ordenados por vencimiento y luego por id.
  - `GET /api/tax-services/{id}/account` (ver): `{ id, name, serviceType, businessUnitId, businessUnitName, isActive, saldo, movimientos: [{ chargeId, fecha, tipo, concepto, importe, saldo }] }`, con `tipo` carga, interes o pago y saldo acumulado.
- Archivos: `Datos/Impuestos.cs`, `Servicios/ImpuestoService.cs`, `Servicios/ImpuestoValidadores.cs`, `Controllers/ImpuestosController.cs`. Compartidos tocados: `RupiDbContext.cs` (dos DbSet y sus tablas) y `Program.cs` (registro del servicio).
- audit_log (misma transacción que el cambio, `business_unit_id` = unidad de gestión del servicio): `crear`/`tax_services` con nombre, tipo, unidad y estado; `inactivar`/`tax_services` con antes y después de `is_active`; `crear`/`tax_service_charges` con servicio, período, vencimiento e importe.
- Carteles: "Se agregó el servicio Luz en Residencia demo 1", "Se quitó el servicio Luz (queda inactivo, no se borra)", "Se cargó Luz 03/2027 por $ 120,00 (vence 20/03/2027)".

**5. No incluye.** HU09c (registrar pago, genera movimiento de caja: depende de las preguntas abiertas de HU04); editar o reactivar un impuesto o servicio; editar o anular una carga; ente y tributo vinculados (fuera, según la spec); en la pantalla, el botón Pagar de la maqueta P-07 (es HU09c) y la opción de ver los inactivos.

**6. Datos de prueba** (inventados): "Luz" (servicio) y "Tasa municipal demo" (impuesto) en "Residencia demo 1"; Luz 03/2027 vence 20/03/2027 por 120,00; Luz 04/2027 por 125,00; tasa 04/2027 vence 10/04/2027 por 60,00. Los pagos (HU09c) y las unidades de negocio se insertan directo en la base en los tests.

**7. Decisiones tomadas al implementar / Trabajo diferido.**
- **"Con su cuenta corriente" (HU09a CA1)** (Deducido): el esquema no tiene tabla ni columna de cuenta corriente del servicio; la cuenta corriente se arma con las cargas y pagos de `tax_service_charges`. Al dar de alta el servicio, su cuenta corriente queda disponible vacía y con saldo cero. Pregunta: ¿el alta debía aceptar un saldo inicial (deuda previa)? Hoy no, porque no hay dónde guardarlo.
- **Ítem repetido (HU09a CA2)** (Deducido): mismo nombre en la misma unidad de gestión, sin distinguir mayúsculas ni espacios de los bordes, comparado contra los activos. El mismo nombre en otra residencia se acepta (cada una paga su luz). Preguntas para Ramiro: ¿"repetido" es por nombre y residencia, o por nombre solo? ¿Se puede volver a agregar un nombre que se quitó? Hoy sí (el quitado no tenía movimientos). Sin índice único en la base (no se agregó: sería cambio de modelo); las altas se serializan con `pg_advisory_xact_lock`.
- **"Borrar" (HU09a CA3)**: no hay borrado físico; "quitar" inactiva el ítem (`is_active = false`) y deja de aparecer en la lista. Con movimientos (cualquier carga, pagada o no) se rechaza con 409. Pregunta: un servicio que se deja de usar pero tiene historia, ¿no debería poder inactivarse igual (sin borrarse) para que no aparezca al cargar? La spec dice que se rechaza, y así quedó.
- **Unidad de gestión por defecto**: es `tax_services.business_unit_id`; se exige que exista y esté activa al dar de alta. Su uso como valor por defecto editable del pago es de HU09c.
- **Período** (Deducido, como `monthly_fees.period`): es un mes y se guarda como su primer día; si llega otro día del mes se toma ese mes (por eso 15/03/2027 repite a 03/2027). Repetido = mismo servicio y mismo mes; se serializa con `FOR UPDATE` sobre el servicio.
- **Importe cero (HU09b CA3)**: responde 409 con `requiereConfirmacion: true` y no guarda; con `confirmarImporteCero: true` se carga. Importe negativo rechazado (Deducido). Vencimiento obligatorio (columna NOT NULL); no se exige relación entre vencimiento y período (no está en la spec).
- **Cargar en un servicio inactivo**: se rechaza con 409 (Deducido).
- **Pendiente / "Para pagar"** (Deducido): cargo con `paid_date` nulo. Pregunta para HU09c/HU04: si se anula el movimiento de caja de un pago, ¿el cargo vuelve a "Para pagar"? Hoy no se mira `cash_movements.is_voided`.
- **Cuenta corriente (HU09d CA2)** (Deducido): carga con fecha = período; pago con fecha = `paid_date` e importe = `paid_amount`; si el pago supera la carga, el excedente aparece como línea "interes" (HU09c, PDF p. 58), así el saldo no queda negativo. Saldo = cargas + intereses − pagos. Cómo registre HU09c el interés puede cambiar esto.
- **Permisos** (Estimado): todo con el módulo `impuestos` (código ya usado por la pantalla de usuarios); consultar con "ver", agregar, quitar y cargar con "modificar".
- **Pantalla** (hecha): `src/frontend/src/app/impuestos.ts`, `impuestos.service.ts`, `impuestos.module.ts`; compartidos tocados: `app-module.ts` (importa `ImpuestosModule`) y `app.html` (bloque `<app-impuestos />`). Sigue la maqueta P-07 sin el pago. Muestra "Para pagar" (vence, ítem, residencia, período, importe, en el orden del backend), la lista de impuestos y servicios con Cargar período, Cuenta corriente y Quitar, el alta (residencia, nombre, tipo) y la cuenta corriente (fecha, tipo, concepto, importe, saldo y saldo total; "Sin movimientos" y saldo 0,00 si no tiene). Formularios reactivos con validación; errores del backend junto al campo (409 repetido junto a Nombre o Período); cartel con el `mensaje` del backend; botones deshabilitados mientras hay un pedido en curso; confirmación en línea antes de quitar (sin MatDialog, como P-10) y ante importe cero: el 409 con `requiereConfirmacion` no muestra cartel rojo sino la pregunta del backend con "Cargar igual" (reenvía con `confirmarImporteCero: true`) o "No cargar". Con solo "ver" los botones que modifican quedan deshabilitados; sin "ver" no se muestra ni se pide nada.
- **Período en la pantalla** (Deducido): se elige con un selector de mes (los 12, por nombre) y un campo de año (entero entre 2000 y 2100, arranca en el año actual), y se envía su primer día (`AAAA-MM-01`). No se usa `<input type="month">` porque Firefox y Safari de escritorio no lo tienen (escribir "03/2027" daba "El período es obligatorio"); arreglado en la segunda revisión de la pantalla. Los errores del backend sobre `period` (409 repetido o 400) se muestran junto al mes.
- **"Para pagar" que no cargó** (segunda revisión de la pantalla): si falla `GET /api/charges/to-pay` (error del backend o sin conexión) se muestra el mensaje de error en lugar de "No hay nada para pagar", además del cartel rojo. "No hay nada para pagar" queda solo para una lista vacía que sí cargó. La lista de impuestos y servicios mantiene el comportamiento anterior (si falla muestra el cartel y "No hay impuestos ni servicios cargados"); no estaba en los hallazgos.
- **Residencias del alta** (Deducido): se piden a `GET /api/business-units`, que exige "ver" en residencias. Si el usuario no lo tiene, el selector ofrece las residencias de los ítems ya cargados (sin cartel de error). Pregunta para Ramiro: ¿quien tiene "modificar" en impuestos debería poder ver la lista de residencias sin permiso en residencias?
- **Tests de la pantalla**: `src/frontend/src/app/impuestos.spec.ts` (Vitest, 25 pruebas: listas, validaciones, error junto al campo, carteles, 409 por movimientos, confirmación al quitar y ante importe cero, cuenta corriente con y sin movimientos, doble clic y permisos; más selector de mes y año, y error de "Para pagar" en lugar de la lista vacía). Vistas en rojo en el commit test previo; las 4 de la segunda revisión, vistas en rojo antes del arreglo.
- Preguntas abiertas de la spec: ninguna en HU09a, HU09b ni HU09d.

## Adaptación a main (13/12)
- Pedidos por `AuthService.llamar` (cookie HttpOnly + `X-Rupi-Csrf`; un 401 cierra la sesión). Sin Bearer.
- `GET /api/tax-services` y `GET /api/charges/to-pay` paginados (20 por defecto, tope 100; página inválida = 400); la pantalla pide `tamano=100`. La cuenta corriente de un servicio (`/account`) no se pagina: tiene una carga por mes.
- `ck_charge_amounts` pasa a `amount >= 0`: HU09b permite cargar un importe cero con confirmación, y la restricción `> 0` agregada en el PR 28 lo impedía (el test HU09b_Carga_ImporteCero_PideConfirmacion lo detectó).

## HU09c · Registrar el pago de un impuesto o servicio (backend)
- `POST /api/charges/{id}/pay` (impuestos, modificar). Cuerpo: `businessUnitId` (obligatorio: la pantalla ofrece la del servicio, editable), `cashOperationId` (tiene que ser un egreso), `currencyId`, `paymentDate`, `amount`, `bankAccountId` o `receiptNumber` según el canal de la operación (efectivo pide planilla, banco pide cuenta), `paidTo` y `observations` opcionales (concepto por omisión «Pago Luz 03/2027»).
- En una sola transacción crea el egreso en `cash_movements` por el total pagado y cierra el cargo (`cash_movement_id`, `paid_amount`, `paid_date`); si algo falla no queda nada a medias. Sale de «Para pagar».
- Sin pago parcial: un pago menor al importe da 409. Cargo ya pagado: 409 (con `FOR UPDATE`, dos pagos simultáneos crean un solo egreso). Cargo inexistente: 404. Sin unidad, unidad inexistente o inactiva: 400 en `businessUnitId`.
- El excedente es **interés** y queda en el propio cargo (`paid_amount − amount`; la respuesta trae `interest`). Es un gasto de la empresa: no toca `resident_account_entries`. En la cuenta corriente del servicio figura como línea «interés» y el saldo queda en cero. Caja cuadra: el egreso es el total pagado.
- Decidido 19/12 por el ingeniero jefe: (1) el interés se guarda en el cargo, no en la cuenta de un residente; (2) un movimiento de caja que pagó un cargo no se anula (409 «El movimiento pagó un impuesto o servicio: no se puede anular»), no cambia de importe (409) y sigue siendo un egreso (400); si se corrige su fecha, el cargo toma la misma fecha de pago. Deshacer un pago queda como historia aparte en el backlog (como HU07b3).
- Auditoría: `pagar` en `tax_service_charges` (cargo, movimiento, importe, interés, fecha) y `crear` en `cash_movements`, con la unidad del pago. Cartel: «Se pagó Luz 03/2027 por $ 130,00 (incluye $ 10,00 de interés)».
- Un cargo de importe cero se puede pagar solo con un importe mayor que cero (el egreso de caja no admite cero); todo el pago es interés. Se anota acá y no se resuelve en el código.
- Catálogos del pago (decidido 19/12 por el ingeniero jefe): quien tiene «ver» en Impuestos también lee las operaciones disponibles, las monedas, las cuentas bancarias disponibles y la lista de residencias (solo lectura de catálogos no sensibles, como ya pasa con Caja), para poder armar el formulario de pago sin tener Configuración, Caja ni Residencias. No puede modificar ningún catálogo; sin ninguno de esos módulos sigue el 403. La cobranza del módulo Cuotas no tiene este problema: trae sus catálogos por `GET /api/residents/{id}/collections/context`.

## HU09c · Pantalla de pago
- Ruta `/impuestos/pagar/:id` (guarda impuestos, modificar), componente `PagarImpuesto` (`features/impuestos/pagar-impuesto.ts`). En «Para pagar» cada fila tiene el enlace «Pagar» (solo con permiso de modificar).
- Muestra el cargo (ítem, residencia, período, vencimiento, importe) y el formulario: unidad de gestión (la del servicio, editable), operación (solo egresos), moneda (ARS por omisión), fecha de pago (hoy en Córdoba, hasta un año adelante), importe (el del cargo por omisión), planilla si la operación es en efectivo o cuenta bancaria (y planilla opcional) si es por banco, «pagar a» y concepto opcionales. Datos de `GET /api/charges/to-pay` (el cargo se busca página por página), `business-units`, `cash-operations/disponibles`, `currencies` y `bank-accounts/disponibles`.
- Validación en la pantalla: el importe no puede ser menor al del cargo (no hay pago parcial) y avisa «La diferencia de $ X se registra como interés de este cargo» si es mayor; «Pagar» queda deshabilitado con el formulario inválido y mientras hay un envío en curso. El servidor vuelve a validar y sus errores se muestran junto al campo.
- Cartel con el `mensaje` del servidor; si salió bien vuelve a Impuestos y el cargo ya no está en «Para pagar». Cargo que no está pendiente (ya pagado, inexistente o id inválido): «El cargo no está pendiente de pago» sin formulario.
- Pruebas: `pagar-impuesto.spec.ts` (16), dos casos nuevos en `impuestos.spec.ts` y el e2e `pagar-impuesto.e2e.ts` (pago con interés, sale de la lista, un egreso en caja y la cuenta del servicio en cero).
