# BORRADOR – Specs por historia: E3 Cobranzas y cuentas corrientes
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador; no es parte del documento oficial ni se mergea al repo sin OK de Ramiro.
Base: backlog reestructurado (PR 2 del repo, 53 historias) y diccionario de datos del PDF vigente (20 tablas). Los criterios son los del backlog; las notas de desarrollo, endpoints y datos de prueba son PROPUESTA (Estimado). Lo no relevado figura como pregunta abierta.

### HU07a · Generar cuota mensual
Épica E3 Cobranzas y cuentas corrientes · F3.1 Cuotas · 5 pts (Estimado) · Must · S3 (Estimado) · Casos de uso: CU16

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU16 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un residente con cama, cuando se genera la cuota del mes, entonces se crea con el valor de su ficha.
- CA2 [error]: Dado un residente sin cama, cuando se genera, entonces no se crea cuota.
- CA3 [borde]: Dada una cuota ya generada del mes, cuando se repite, entonces no se duplica.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU07a-1 | CA1 | normal | Integración | HU07a_GeneraCuotaMes_ResidenteCama_CreaValorSuFicha |
| T-HU07a-2 | CA2 | error | Unidad | HU07a_Genera_ResidenteSinCama_NoCreaCuota |
| T-HU07a-3 | CA3 | borde | Unidad | HU07a_Repite_CuotaYaGeneradaMes_NoDuplica |
| T-HU07a-4 | CA4 | normal | Integración | HU07a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: monthly_fees, bed_assignments, residents.
- Endpoint propuesto (Estimado): POST /api/fees/generate.
- Reglas y restricciones: Solo residentes con cama asignada; valor = monthly_fee_amount; una cuota por residente y período. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Descuentos e intereses automáticos (a mano, E3 P2).

**6. Datos de prueba (inventados).** 3 residentes con cama, 1 solo con reserva; período 03/2027.

**7. Decisiones y preguntas abiertas.** RESUELTO (Ramiro 13/12). Vence el día 10 para todas las cuotas, valor por defecto en la configuración (appsettings); la excepción se hace editando due_date de esa cuota.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU08 · Concepto de cuota automático
Épica E3 Cobranzas y cuentas corrientes · F3.1 Cuotas · 3 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU17

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU17 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: Sistema.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una cuota generada, cuando se crea, entonces el concepto se completa solo.
- CA2 [error]: Dado un concepto no configurado, cuando se genera, entonces se avisa y se permite editar.
- CA3 [borde]: Dado un período, cuando se genera, entonces el concepto incluye el período.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU08-1 | CA1 | normal | Integración | HU08_Crea_CuotaGenerada_ConceptoCompletaSolo |
| T-HU08-2 | CA2 | error | Unidad | HU08_Genera_ConceptoNoConfigurado_AvisaPermiteEditar |
| T-HU08-3 | CA3 | borde | Unidad | HU08_Genera_Periodo_ConceptoIncluyePeriodo |

**4. Notas de desarrollo**
- Tablas: monthly_fees.
- Endpoint propuesto (Estimado): (interno de POST /api/fees/generate).
- Reglas y restricciones: Concepto con formato "Alquiler mensual / Mes".
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Conceptos manuales (HU07c3).

**6. Datos de prueba (inventados).** Período 09/2027 da "Alquiler mensual / Septiembre".

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU02a · Actualizar la cuota de un residente
Épica E3 Cobranzas y cuentas corrientes · F3.1 Cuotas · 2 pts (Estimado) · Must · S3 (Estimado) · Casos de uso: CU21

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU21 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un residente, cuando se cambia el valor de su cuota, entonces rige para las cuotas futuras.
- CA2 [borde]: Dada una cuota ya cobrada, cuando se cambia el valor, entonces no se modifica.
- CA3 [error]: Dado un valor menor o igual a cero, cuando se guarda, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU02a-1 | CA1 | normal | Integración | HU02a_CambiaValorSuCuota_Residente_RigeCuotasFuturas |
| T-HU02a-2 | CA2 | borde | Unidad | HU02a_CambiaValor_CuotaYaCobrada_NoModifica |
| T-HU02a-3 | CA3 | error | Unidad | HU02a_Guarda_ValorMenorIgualCero_Rechaza |
| T-HU02a-4 | CA4 | normal | Integración | HU02a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: residents.
- Endpoint propuesto (Estimado): PUT /api/residents/{id}/fee.
- Reglas y restricciones: Rige para las próximas cuotas; las generadas conservan su valor. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Recalcular cuotas ya generadas.

**6. Datos de prueba (inventados).** Cuota 300 a 320.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU02b · Actualizar cuotas en bloque
Épica E3 Cobranzas y cuentas corrientes · F3.1 Cuotas · 5 pts (Estimado) · Must · S5 (Estimado) · Casos de uso: CU22

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU22 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un filtro por valor (por ejemplo 300) y un mes elegido, cuando se confirma subir a 310, entonces se actualizan la ficha de esos residentes y sus cuotas pendientes de ese mes que tienen el importe actual (decidido 18/12).
- CA2 [borde]: Dada una cuota ya cobrada, o de otro mes, cuando se confirma, entonces no cambia. Si una cuota del mes tiene cobranza aplicada por más que el valor nuevo, se rechaza todo y no cambia nada.
- CA3 [error]: Dado un valor inválido (menor o igual a cero), cuando se intenta, entonces se rechaza.
- CA4 [normal]: Dado un filtro por valor, cuando se pide el listado previo (reporte 13), entonces se muestran los residentes activos afectados con su cuota actual antes de confirmar.
- CA5 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU02b-1 | CA1 | normal | Integración | HU02b_ConfirmaSubir310_FiltroValorEjemplo300_TodasCuotasEseValor |
| T-HU02b-2 | CA2 | borde | Unidad | HU02b_Confirma_CuotaPendienteDelMesSube_PagadaYOtroMesNoCambian |
| T-HU02b-3 | CA3 | error | Unidad | HU02b_Intenta_ValorInvalidoMenorIgual_Rechaza |
| T-HU02b-4 | CA4 | normal | Integración | HU02b_PideListadoPrevioReporte_FiltroValor_MuestranResidentesActivosAfectados |
| T-HU02b-5 | CA5 | normal | Integración | HU02b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: residents.
- Endpoint propuesto (Estimado): POST /api/residents/fee-bulk-update.
- Reglas y restricciones: Filtra por valor actual; confirmación previa; solo activos. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Aumento por porcentaje.

**6. Datos de prueba (inventados).** 5 residentes en 300 y 2 en 350: actualizar 300 a 310.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU07b1 · Registrar cobranza
Épica E3 Cobranzas y cuentas corrientes · F3.2 Cobranza · 5 pts (Estimado) · Must · S4 (Estimado) · Casos de uso: CU19

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU19 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una cobranza con unidad de gestión, período, concepto, moneda e importe, cuando se registra, entonces ingresa a caja.
- CA2 [error]: Dado un importe cero o negativo, cuando se registra, entonces se rechaza.
- CA3 [borde]: Dada una transferencia sin nº de planilla, cuando se registra, entonces se acepta.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU07b1-1 | CA1 | normal | E2E | HU07b1_Registra_CobranzaUnidadGestionPeriodo_IngresaCaja |
| T-HU07b1-2 | CA2 | error | Unidad | HU07b1_Registra_ImporteCeroNegativo_Rechaza |
| T-HU07b1-3 | CA3 | borde | Unidad | HU07b1_Registra_TransferenciaSinNPlanilla_Acepta |
| T-HU07b1-4 | CA4 | normal | Integración | HU07b1_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: cash_movements, resident_account_entries.
- Endpoint propuesto (Estimado): POST /api/residents/{id}/collections.
- Reglas y restricciones: Ingreso en caja + pago en cuenta corriente; planilla obligatoria si es efectivo; cuenta bancaria si es banco. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Cobranza a otro residente (fuera).

**6. Datos de prueba (inventados).** Cobranza 200,00 efectivo planilla 15; transferencia a Cuenta Banco A.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU07b2 · Aplicar cobranza a cuotas
Épica E3 Cobranzas y cuentas corrientes · F3.2 Cobranza · 5 pts (Estimado) · Must · S4 (Estimado) · Casos de uso: CU40

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU40 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una cobranza, cuando se aplica a cuotas con saldo, entonces el saldo baja.
- CA2 [borde]: Dado un importe mayor al saldo, cuando se aplica, entonces el excedente queda como crédito y se avisa.
- CA3 [error]: Dada una cuota ya pagada, cuando se intenta aplicar, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU07b2-1 | CA1 | normal | Integración | HU07b2_AplicaCuotasSaldo_Cobranza_SaldoBaja |
| T-HU07b2-2 | CA2 | borde | Unidad | HU07b2_Aplica_ImporteMayorSaldo_ExcedenteQuedaComoCredito |
| T-HU07b2-3 | CA3 | error | Unidad | HU07b2_IntentaAplicar_CuotaYaPagada_Rechaza |
| T-HU07b2-4 | CA4 | normal | Integración | HU07b2_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: payment_applications, monthly_fees.
- Endpoint propuesto (Estimado): POST /api/collections/{id}/apply.
- Reglas y restricciones: Suma aplicada no supera el importe del movimiento; no se aplica a más que el saldo de la cuota. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Aplicación automática.

**6. Datos de prueba (inventados).** Cobranza 200,00 sobre cuota 300,00.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU15 · Descuentos e intereses a mano
Épica E3 Cobranzas y cuentas corrientes · F3.2 Cobranza · 3 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU20

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU20 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un descuento o interés, cuando se carga a mano, entonces ajusta la cuenta corriente y queda registrado quién y cuándo.
- CA2 [error]: Dado un importe vacío, cuando se guarda, entonces se rechaza.
- CA3 [borde]: Dado un interés sobre una cuota pagada, cuando se carga, entonces se acepta como cargo aparte.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU15-1 | CA1 | normal | Integración | HU15_CargaMano_DescuentoInteres_AjustaCuentaCorrienteQueda |
| T-HU15-2 | CA2 | error | Unidad | HU15_Guarda_ImporteVacio_Rechaza |
| T-HU15-3 | CA3 | borde | Unidad | HU15_Carga_InteresSobreCuotaPagada_AceptaComoCargoAparte |
| T-HU15-4 | CA4 | normal | Integración | HU15_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: resident_account_entries.
- Endpoint propuesto (Estimado): POST /api/residents/{id}/entries.
- Reglas y restricciones: Descuentos e intereses a mano (E3 P2). Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Cálculo automático.

**6. Datos de prueba (inventados).** Descuento 30,00 sobre cuota marzo.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU07c1 · Consultar cuenta corriente
Épica E3 Cobranzas y cuentas corrientes · F3.3 Cuenta corriente · 3 pts (Estimado) · Must · S4 (Estimado) · Casos de uso: CU23

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU23 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un residente, cuando se abre su cuenta corriente, entonces se ven cuotas, pagos y saldo.
- CA2 [borde]: Dado un residente sin movimientos, cuando se abre, entonces muestra saldo cero.
- CA3 [error]: Dado un usuario sin permiso 'ver', cuando intenta abrirla, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU07c1-1 | CA1 | normal | Integración | HU07c1_AbreSuCuentaCorriente_Residente_VenCuotasPagosSaldo |
| T-HU07c1-2 | CA2 | borde | Unidad | HU07c1_Abre_ResidenteSinMovimientos_MuestraSaldoCero |
| T-HU07c1-3 | CA3 | error | Integración | HU07c1_IntentaAbrirla_UsuarioSinPermisoVer_Rechaza |

**4. Notas de desarrollo**
- Tablas: resident_account_entries, monthly_fees.
- Endpoint propuesto (Estimado): GET /api/residents/{id}/account.
- Reglas y restricciones: Saldo derivado (no se almacena).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Impresión.

**6. Datos de prueba (inventados).** Cargo 300 y pago 200 = saldo 100.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU07c2 · Crédito o débito manual
Épica E3 Cobranzas y cuentas corrientes · F3.3 Cuenta corriente · 3 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU41

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU41 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un crédito o débito manual, cuando se registra, entonces el saldo cambia.
- CA2 [error]: Dado un movimiento sin motivo, cuando se guarda, entonces se rechaza.
- CA3 [borde]: Dado un importe muy grande, cuando se guarda, entonces se acepta con confirmación.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU07c2-1 | CA1 | normal | Integración | HU07c2_Registra_CreditoDebitoManual_SaldoCambia |
| T-HU07c2-2 | CA2 | error | Unidad | HU07c2_Guarda_MovimientoSinMotivo_Rechaza |
| T-HU07c2-3 | CA3 | borde | Unidad | HU07c2_Guarda_ImporteMuyGrande_AceptaConfirmacion |
| T-HU07c2-4 | CA4 | normal | Integración | HU07c2_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: resident_account_entries.
- Endpoint propuesto (Estimado): POST /api/residents/{id}/entries.
- Reglas y restricciones: Crédito o débito con referencia, fecha, ejercicio e importe. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Crédito 50,00 referencia "ajuste".

**7. Decisiones y preguntas abiertas.** RESUELTO (Estimado). Ejercicio = año contable de entry_date; no se guarda (el diccionario no tiene esa columna, PDF p. 96-97). Referencia = concept. Motivo obligatorio.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU07c3 · Conceptos adicionales (depósito, inscripción, intereses)
Épica E3 Cobranzas y cuentas corrientes · F3.3 Cuenta corriente · 3 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU18

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU18 en Borrador-descripciones-de-casos-de-uso.md. Módulo: cuentas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un concepto adicional, cuando se carga, entonces aparece en la cuenta corriente.
- CA2 [error]: Dado un concepto no configurado, cuando se carga, entonces se rechaza.
- CA3 [borde]: Dado un residente inactivo, cuando se carga, entonces se acepta solo si tiene saldo.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU07c3-1 | CA1 | normal | Integración | HU07c3_Carga_ConceptoAdicional_ApareceCuentaCorriente |
| T-HU07c3-2 | CA2 | error | Unidad | HU07c3_Carga_ConceptoNoConfigurado_Rechaza |
| T-HU07c3-3 | CA3 | borde | Unidad | HU07c3_Carga_ResidenteInactivo_AceptaSoloSiTiene |
| T-HU07c3-4 | CA4 | normal | Integración | HU07c3_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: monthly_fees.
- Endpoint propuesto (Estimado): POST /api/residents/{id}/charges.
- Reglas y restricciones: concept_type: deposito, inscripcion, interes, otro. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Depósito 300,00.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Sin importes fijos: depósito e inscripción se ingresan a mano en cada alta, importe mayor que 0 (PDF p. 58).

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.

