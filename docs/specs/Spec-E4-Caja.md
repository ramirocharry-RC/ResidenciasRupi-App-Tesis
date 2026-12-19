# BORRADOR – Specs por historia: E4 Caja, impuestos y servicios
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador; no es parte del documento oficial ni se mergea al repo sin OK de Ramiro.
Base: backlog reestructurado (PR 2 del repo, 53 historias) y diccionario de datos del PDF vigente (20 tablas). Los criterios son los del backlog; las notas de desarrollo, endpoints y datos de prueba son PROPUESTA (Estimado). Lo no relevado figura como pregunta abierta.

### HU04a · Registrar ingreso o egreso
Épica E4 Caja, impuestos y servicios · F4.1 Caja · 3 pts (Estimado) · Must · S2 (Estimado) · Casos de uso: CU24

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU24 en Borrador-descripciones-de-casos-de-uso.md. Módulo: caja. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dados operación, grupo, concepto, fecha e importe válidos, cuando se registra, entonces el movimiento queda registrado.
- CA2 [error]: Dado un movimiento no bancario sin nº de planilla, cuando se registra, entonces se rechaza.
- CA3 [borde]: Dado un movimiento por pago bancario sin nº de planilla, cuando se registra, entonces se acepta.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU04a-1 | CA1 | normal | E2E | HU04a_Registra_OperacionGrupoConceptoFecha_MovimientoQuedaRegistrado |
| T-HU04a-2 | CA2 | error | Unidad | HU04a_Registra_MovimientoNoBancarioSin_Rechaza |
| T-HU04a-3 | CA3 | borde | Unidad | HU04a_Registra_MovimientoPagoBancarioSin_Acepta |
| T-HU04a-4 | CA4 | normal | Integración | HU04a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): POST /api/cash-movements.
- Reglas y restricciones: Obligatorios: operación, grupo, concepto, fecha, importe; planilla si no es pago bancario. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: es una historia piloto: su spec detallada está en docs/specs del repo (HU01 acceso, HU04 caja); este bloque la resume. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Egreso 80,00 "Compra insumos" planilla 16.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). channel e is_income se guardan, no se derivan (PDF p. 99). El movimiento anulado conserva su importe y la marca is_voided; en listados figura como Anulado y en los totales cuenta cero.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU04b · Editar movimiento
Épica E4 Caja, impuestos y servicios · F4.1 Caja · 2 pts (Estimado) · Must · S2 (Estimado) · Casos de uso: CU25

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU25 en Borrador-descripciones-de-casos-de-uso.md. Módulo: caja. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un movimiento registrado, cuando se corrige un dato y se guarda, entonces queda corregido.
- CA2 [error]: Dado un movimiento anulado, cuando se intenta editar, entonces se rechaza.
- CA3 [error]: Dado un usuario con solo 'ver', cuando intenta editar, entonces el backend lo rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).
- CA5 [borde, agregado]: Dado un movimiento anulado, cuando se intenta editar, entonces se rechaza (borde, PROPUESTO; coincide con el estado Anulado final).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU04b-1 | CA1 | normal | Integración | HU04b_CorrigeDatoGuarda_MovimientoRegistrado_QuedaCorregido |
| T-HU04b-2 | CA2 | error | Unidad | HU04b_IntentaEditar_MovimientoAnulado_Rechaza |
| T-HU04b-3 | CA3 | error | Unidad | HU04b_IntentaEditar_UsuarioSoloVer_BackendRechaza |
| T-HU04b-4 | CA4 | normal | Integración | HU04b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |
| T-HU04b-5 | CA5 | borde | Unidad | HU04b_IntentaEditar_MovimientoAnulado_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): PUT /api/cash-movements/{id}.
- Reglas y restricciones: No editable si está anulado. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: es una historia piloto: su spec detallada está en docs/specs del repo (HU01 acceso, HU04 caja); este bloque la resume. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Corregir importe 80 a 85.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Editar modifica la misma fila; el registro adicional lo cubre audit_log con valores anterior y nuevo, usuario y fecha (PDF p. 56, ADR-006).

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU04c · Anular movimiento
Épica E4 Caja, impuestos y servicios · F4.1 Caja · 2 pts (Estimado) · Must · S2 (Estimado) · Casos de uso: CU26

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU26 en Borrador-descripciones-de-casos-de-uso.md. Módulo: caja. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un movimiento, cuando se anula y confirma, entonces queda en cero con el registro y no se borra.
- CA2 [error]: Dado un movimiento ya anulado, cuando se anula otra vez, entonces se rechaza.
- CA3 [borde]: Dado un movimiento anulado, cuando se consultan los totales, entonces no suma.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU04c-1 | CA1 | normal | Integración | HU04c_AnulaConfirma_Movimiento_QuedaCeroRegistroNo |
| T-HU04c-2 | CA2 | error | Unidad | HU04c_AnulaOtraVez_MovimientoYaAnulado_Rechaza |
| T-HU04c-3 | CA3 | borde | Unidad | HU04c_ConsultanTotales_MovimientoAnulado_NoSuma |
| T-HU04c-4 | CA4 | normal | Integración | HU04c_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): POST /api/cash-movements/{id}/void.
- Reglas y restricciones: Importe en cero con voided_at y voided_by; no se borra. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: es una historia piloto: su spec detallada está en docs/specs del repo (HU01 acceso, HU04 caja); este bloque la resume. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Borrado físico.

**6. Datos de prueba (inventados).** Anular movimiento 05/03.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU04d · Imprimir comprobante
Épica E4 Caja, impuestos y servicios · F4.1 Caja · 1 pts (Estimado) · Should · S3 (Estimado) · Casos de uso: CU42

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU42 en Borrador-descripciones-de-casos-de-uso.md. Módulo: caja. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un movimiento registrado, cuando un usuario con 'ver' elige imprimir, entonces se genera el comprobante.
- CA2 [borde]: Dado un movimiento anulado, cuando se imprime, entonces el comprobante lo indica.
- CA3 [error]: Dado un usuario sin permiso, cuando intenta imprimir, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU04d-1 | CA1 | normal | Integración | HU04d_UsuarioVerEligeImprimir_MovimientoRegistrado_GeneraComprobante |
| T-HU04d-2 | CA2 | borde | Unidad | HU04d_Imprime_MovimientoAnulado_ComprobanteIndica |
| T-HU04d-3 | CA3 | error | Integración | HU04d_IntentaImprimir_UsuarioSinPermiso_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): GET /api/cash-movements/{id}/receipt.
- Reglas y restricciones: Comprobante imprimible del movimiento.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Numeración legal de comprobantes.

**6. Datos de prueba (inventados).** Movimiento 200,00.

**7. Decisiones y preguntas abiertas.** RESUELTO (Estimado). Hoja A4 imprimible desde el navegador con residencia, fecha, operación y grupo, concepto, importe en pesos, canal, nº de planilla, pagar a, usuario, nº de movimiento y sello ANULADO si corresponde. No es comprobante fiscal.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU05 · Filtrar flujo por cuenta bancaria o efectivo
Épica E4 Caja, impuestos y servicios · F4.1 Caja · 3 pts (Estimado) · Should · S4 (Estimado) · Casos de uso: CU27

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU27 en Borrador-descripciones-de-casos-de-uso.md. Módulo: caja. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un rango de fechas, cuando se filtra por cuenta bancaria o efectivo, entonces se ven solo esos movimientos y el total.
- CA2 [borde]: Dado un rango sin movimientos, cuando se filtra, entonces los totales son cero.
- CA3 [error]: Dado un rango invertido, cuando se filtra, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU05-1 | CA1 | normal | Integración | HU05_FiltraEfectivo_RangoDeFechas_VenSoloEsosMovimientosYSuTotal |
| T-HU05-2 | CA2 | borde | Unidad | HU05_Filtra_RangoSinMovimientos_TotalesSonCero |
| T-HU05-3 | CA3 | error | Unidad | HU05_Filtra_RangoInvertidoOParametroInvalido_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements, bank_accounts.
- Endpoint propuesto (Estimado): GET /api/cash-movements?channel=&bankAccountId=.
- Reglas y restricciones: Filtros combinables: operación, concepto, fechas, canal.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** 3 efectivo y 2 banco en marzo.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU09a · Gestionar impuestos y servicios
Épica E4 Caja, impuestos y servicios · F4.2 Impuestos y servicios · 3 pts (Estimado) · Must · S4 (Estimado) · Casos de uso: CU28

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU28 en Borrador-descripciones-de-casos-de-uso.md. Módulo: impuestos. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado el Administrador, cuando agrega un impuesto o servicio con su cuenta corriente, entonces queda disponible.
- CA2 [error]: Dado un ítem repetido, cuando se agrega, entonces se rechaza.
- CA3 [borde]: Dado un ítem con movimientos, cuando se intenta borrar, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU09a-1 | CA1 | normal | Integración | HU09a_AgregaImpuestoServicioSu_Administrador_QuedaDisponible |
| T-HU09a-2 | CA2 | error | Unidad | HU09a_Agrega_ItemRepetido_Rechaza |
| T-HU09a-3 | CA3 | borde | Unidad | HU09a_IntentaBorrar_ItemMovimientos_Rechaza |
| T-HU09a-4 | CA4 | normal | Integración | HU09a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: tax_services.
- Endpoint propuesto (Estimado): POST /api/tax-services.
- Reglas y restricciones: service_type impuesto o servicio; unidad de gestión por defecto. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Ente y tributo vinculados (fuera).

**6. Datos de prueba (inventados).** "Luz" servicio, residencia demo.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU09b · Cargar impuesto o servicio de un período
Épica E4 Caja, impuestos y servicios · F4.2 Impuestos y servicios · 3 pts (Estimado) · Must · S5 (Estimado) · Casos de uso: CU29

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU29 en Borrador-descripciones-de-casos-de-uso.md. Módulo: impuestos. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un impuesto y un período, cuando se carga, entonces aparece en 'Para pagar'.
- CA2 [error]: Dado un período ya cargado, cuando se repite, entonces se rechaza.
- CA3 [borde]: Dado un importe cero, cuando se carga, entonces se pide confirmación.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU09b-1 | CA1 | normal | Integración | HU09b_Carga_ImpuestoPeriodo_AparecePagar |
| T-HU09b-2 | CA2 | error | Unidad | HU09b_Repite_PeriodoYaCargado_Rechaza |
| T-HU09b-3 | CA3 | borde | Unidad | HU09b_Carga_ImporteCero_PideConfirmacion |
| T-HU09b-4 | CA4 | normal | Integración | HU09b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: tax_service_charges.
- Endpoint propuesto (Estimado): POST /api/tax-services/{id}/charges.
- Reglas y restricciones: Un cargo por período; importe cero pide confirmación. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Luz 03/2027 importe 120,00.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU09c · Registrar pago con unidad de gestión por defecto
Épica E4 Caja, impuestos y servicios · F4.2 Impuestos y servicios · 5 pts (Estimado) · Must · S5 (Estimado) · Casos de uso: CU30

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU30 en Borrador-descripciones-de-casos-de-uso.md. Módulo: impuestos. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un pago con la unidad por defecto (editable), cuando se registra, entonces sale de 'Para pagar'.
- CA2 [borde]: Dado un pago mayor al monto, cuando se registra, entonces el excedente se registra como interés.
- CA3 [error]: Dado un pago sin unidad de gestión, cuando se registra, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU09c-1 | CA1 | normal | E2E | HU09c_Registra_PagoUnidadDefectoEditable_SalePagar |
| T-HU09c-2 | CA2 | borde | Unidad | HU09c_Registra_PagoMayorMonto_ExcedenteRegistraComoInteres |
| T-HU09c-3 | CA3 | error | Unidad | HU09c_Registra_PagoSinUnidadGestion_Rechaza |
| T-HU09c-4 | CA4 | normal | Integración | HU09c_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: tax_service_charges, cash_movements.
- Endpoint propuesto (Estimado): POST /api/charges/{id}/pay.
- Reglas y restricciones: Unidad de gestión por defecto editable; excedente = interés; pagado no modificable. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Pago parcial.

**6. Datos de prueba (inventados).** Pago 130,00 sobre 120,00 (interés 10,00).

**7. Decisiones y preguntas abiertas.** RESUELTO. Sin pago parcial en esta versión: el pago menor al importe se rechaza con mensaje (Estimado); el excedente se registra como interés (PDF p. 58).

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU09d · Lista 'Para pagar' y cuenta corriente del servicio
Épica E4 Caja, impuestos y servicios · F4.2 Impuestos y servicios · 3 pts (Estimado) · Should · S6 (Estimado) · Casos de uso: CU31

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU31 en Borrador-descripciones-de-casos-de-uso.md. Módulo: impuestos. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dados impuestos pendientes, cuando se abre 'Para pagar', entonces se listan por vencimiento.
- CA2 [normal]: Dado un servicio, cuando se abre su cuenta corriente, entonces se ven cargas y pagos.
- CA3 [borde]: Dado un servicio sin movimientos, cuando se abre, entonces muestra saldo cero.
- CA4 [error]: Dado un usuario sin permiso 'ver' en Impuestos y servicios, cuando abre 'Para pagar', entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU09d-1 | CA1 | normal | Integración | HU09d_AbrePagar_ImpuestosPendientes_ListanVencimiento |
| T-HU09d-2 | CA2 | normal | Integración | HU09d_AbreSuCuentaCorriente_Servicio_VenCargasPagos |
| T-HU09d-3 | CA3 | borde | Unidad | HU09d_Abre_ServicioSinMovimientos_MuestraSaldoCero |
| T-HU09d-4 | CA4 | error | Integración | HU09d_AbrePagar_UsuarioSinPermisoVer_Rechaza |

**4. Notas de desarrollo**
- Tablas: tax_service_charges.
- Endpoint propuesto (Estimado): GET /api/charges/to-pay; GET /api/tax-services/{id}/account.
- Reglas y restricciones: Ordenados por vencimiento.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** 2 pendientes, 1 pagado.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.

