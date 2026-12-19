# BORRADOR – Specs por historia: E5 Informes y reportes
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador; no es parte del documento oficial ni se mergea al repo sin OK de Ramiro.
Base: backlog reestructurado (PR 2 del repo, 53 historias) y diccionario de datos del PDF vigente (20 tablas). Los criterios son los del backlog; las notas de desarrollo, endpoints y datos de prueba son PROPUESTA (Estimado). Lo no relevado figura como pregunta abierta.

### HU03a · Cuadro de deuda
Épica E5 Informes y reportes · F5.1 Deuda y cuadro mensual · 5 pts (Estimado) · Must · S5 (Estimado) · Casos de uso: CU33

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU33 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una fecha elegida, cuando se consulta, entonces se ve el detalle de deudores con observaciones.
- CA2 [borde]: Dado un residente con saldo 0, cuando se consulta, entonces figura como al día.
- CA3 [error]: Dada una fecha futura, cuando se consulta, entonces se rechaza.
- CA4 [normal]: Dada una fecha, cuando se consulta el cumplimiento de mensualidades (reporte 2), entonces se ve por residente si pagó la cuota del mes.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU03a-1 | CA1 | normal | Integración | HU03a_Consulta_FechaElegida_VeDetalleDeudoresObservaciones |
| T-HU03a-2 | CA2 | borde | Unidad | HU03a_Consulta_ResidenteSaldo0_FiguraComoDia |
| T-HU03a-3 | CA3 | error | Unidad | HU03a_Consulta_FechaFutura_Rechaza |
| T-HU03a-4 | CA4 | normal | Integración | HU03a_ConsultaCumplimientoMensualidadesReporte_Fecha_VeResidenteSiPago |

**4. Notas de desarrollo**
- Tablas: monthly_fees, payment_applications, resident_notes.
- Endpoint propuesto (Estimado): GET /api/reports/debt?date=.
- Reglas y restricciones: Deuda a una fecha; detalle y observaciones; incluye cumplimiento de mensualidades.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** 3 deudores, 1 al día.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Deuda sin residencia = suma de las notas marcadas como detalle de deuda (is_debt_detail) de residentes sin cama vigente (PDF p. 52, 103).

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU03b · Cuadro mensual
Épica E5 Informes y reportes · F5.1 Deuda y cuadro mensual · 5 pts (Estimado) · Must · S6 (Estimado) · Casos de uso: CU34

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU34 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dados una residencia (o todas), un tipo (ingreso, egreso o ambos) y un mes, cuando se consulta, entonces se ve el resumen de los movimientos de caja con el detalle de cada concepto y los totales por moneda.
- CA2 [borde]: Dado un período sin movimientos, cuando se consulta, entonces vacío con mensaje.
- CA3 [error]: Dado un período inválido, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU03b-1 | CA1 | normal | Integración | HU03b_Consulta_Mes_VeResumenIngresosEgresosConDetallePorConcepto |
| T-HU03b-2 | CA2 | borde | Unidad | HU03b_Consulta_PeriodoSinMovimientos_VacioConMensaje |
| T-HU03b-3 | CA3 | error | Unidad | HU03b_Consulta_PeriodoInvalido_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): GET /api/reports/monthly?unitId=&type=&period=.
- Reglas y restricciones: Resumen con detalle por concepto.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Mes con 4 ingresos y 3 egresos.

**7. Decisiones y preguntas abiertas.** Decidido 19/12 por el ingeniero jefe, por CU34 y el catálogo de reportes (fila 3, «control mensual de ingresos y egresos»): el cuadro mensual es el resumen de movimientos de caja, no de cuotas por residente (eso ya lo cubren HU03a y la cuenta corriente). Un movimiento anulado no suma. Si aparece otra duda, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU03e · Antigüedad de la deuda por residente
Épica E5 Informes y reportes · F5.1 Deuda y cuadro mensual · 3 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU33

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU33 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un residente con deuda, cuando se consulta, entonces se agrupa por antigüedad.
- CA2 [borde]: Dado un residente sin deuda, cuando se consulta, entonces no aparece.
- CA3 [error]: Dado un usuario sin permiso, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU03e-1 | CA1 | normal | Integración | HU03e_Consulta_ResidenteDeuda_AgrupaAntiguedad |
| T-HU03e-2 | CA2 | borde | Unidad | HU03e_Consulta_ResidenteSinDeuda_NoAparece |
| T-HU03e-3 | CA3 | error | Integración | HU03e_Consulta_UsuarioSinPermiso_Rechaza |

**4. Notas de desarrollo**
- Tablas: monthly_fees, payment_applications.
- Endpoint propuesto (Estimado): GET /api/reports/debt-aging.
- Reglas y restricciones: Tramos de antigüedad.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Deuda de 1, 2 y 3 meses.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Tramos 0-30, 31-60 y más de 60 días desde el vencimiento (día 10); las cuotas no vencidas no cuentan (PDF p. 106).

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU03c · Listado de ingresos y egresos con Excel
Épica E5 Informes y reportes · F5.2 Ingresos, egresos e intereses · 3 pts (Estimado) · Must · S6 (Estimado) · Casos de uso: CU35

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU35 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un rango, cuando se consulta, entonces se ve y se exporta a Excel.
- CA2 [borde]: Dado un rango muy grande, cuando se exporta, entonces se completa sin cortarse.
- CA3 [error]: Dado un rango invertido, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU03c-1 | CA1 | normal | Integración | HU03c_Consulta_Rango_VeExportaExcel |
| T-HU03c-2 | CA2 | borde | Unidad | HU03c_Exporta_RangoMuyGrande_CompletaSinCortarse |
| T-HU03c-3 | CA3 | error | Unidad | HU03c_Consulta_RangoInvertido_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): GET /api/reports/income-expense?from=&to=&format=xlsx.
- Reglas y restricciones: Exportable a Excel; hoy falla de forma intermitente (documento).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Rango marzo con 50 movimientos.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU18a · Resumen de ingresos y egresos
Épica E5 Informes y reportes · F5.2 Ingresos, egresos e intereses · 2 pts (Estimado) · Should · S6 (Estimado) · Casos de uso: CU36

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU36 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un período, cuando se consulta, entonces los totales coinciden con caja.
- CA2 [borde]: Dado un período sin movimientos, cuando se consulta, entonces totales en cero.
- CA3 [borde]: Dado un movimiento anulado, cuando se consulta, entonces no suma.
- CA4 [error]: Dado un período invertido, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU18a-1 | CA1 | normal | Integración | HU18a_Consulta_Periodo_TotalesCoincidenCaja |
| T-HU18a-2 | CA2 | borde | Unidad | HU18a_Consulta_PeriodoSinMovimientos_TotalesCero |
| T-HU18a-3 | CA3 | borde | Unidad | HU18a_Consulta_MovimientoAnulado_NoSuma |
| T-HU18a-4 | CA4 | error | Unidad | HU18a_Consulta_PeriodoInvertido_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): GET /api/reports/summary.
- Reglas y restricciones: Totales coinciden con caja; anulados no suman.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Un movimiento anulado de 80.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU18b · Listado de movimientos
Épica E5 Informes y reportes · F5.2 Ingresos, egresos e intereses · 2 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU36

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU36 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un período, cuando se consulta, entonces se listan los movimientos con su operación.
- CA2 [borde]: Dado un filtro sin resultados, cuando se consulta, entonces se muestra vacío.
- CA3 [error]: Dado un usuario sin permiso 'ver', cuando consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU18b-1 | CA1 | normal | Integración | HU18b_Consulta_Periodo_ListanMovimientosSuOperacion |
| T-HU18b-2 | CA2 | borde | Unidad | HU18b_Consulta_FiltroSinResultados_MuestraVacio |
| T-HU18b-3 | CA3 | error | Integración | HU18b_Consulta_UsuarioSinPermisoVer_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): GET /api/reports/movements.
- Reglas y restricciones: Listado con operación.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** —.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU10 · Intereses pagados por servicio
Épica E5 Informes y reportes · F5.2 Ingresos, egresos e intereses · 3 pts (Estimado) · Should · S6 (Estimado) · Casos de uso: CU32

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU32 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un período, cuando se consulta, entonces se listan intereses pagados por servicio con total.
- CA2 [borde]: Dado un período sin intereses, cuando se consulta, entonces total cero.
- CA3 [error]: Dado un período inválido, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU10-1 | CA1 | normal | Integración | HU10_Consulta_Periodo_ListanInteresesPagadosServicio |
| T-HU10-2 | CA2 | borde | Unidad | HU10_Consulta_PeriodoSinIntereses_TotalCero |
| T-HU10-3 | CA3 | error | Unidad | HU10_Consulta_PeriodoInvalido_Rechaza |

**4. Notas de desarrollo**
- Tablas: tax_service_charges.
- Endpoint propuesto (Estimado): GET /api/reports/interest-paid.
- Reglas y restricciones: Interés = pagado menos importe (derivado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Interés 10,00 en Luz.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HR01a · Ingresos y egresos contra el mismo mes del año anterior
Épica E5 Informes y reportes · F5.3 Reportes de valor agregado · 3 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU34

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU34 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un mes, cuando se consulta, entonces se comparan ambos años.
- CA2 [borde]: Dado un mes sin año anterior, cuando se consulta, entonces solo el actual con aviso.
- CA3 [error]: Dado un mes inválido, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HR01a-1 | CA1 | normal | Integración | HR01a_Consulta_Mes_ComparanAmbosAnos |
| T-HR01a-2 | CA2 | borde | Unidad | HR01a_Consulta_MesSinAnoAnterior_SoloActualAviso |
| T-HR01a-3 | CA3 | error | Unidad | HR01a_Consulta_MesInvalido_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): GET /api/reports/yoy.
- Reglas y restricciones: Compara el mes con el del año anterior.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Mar 2027 vs Mar 2026.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HR01b · Ingresos por concepto y unidad de gestión
Épica E5 Informes y reportes · F5.3 Reportes de valor agregado · 3 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU34

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU34 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un período, cuando se consulta, entonces se agrupa por concepto y unidad.
- CA2 [borde]: Dado un período sin ingresos, cuando se consulta, entonces vacío con mensaje.
- CA3 [error]: Dado un usuario sin permiso, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HR01b-1 | CA1 | normal | Integración | HR01b_Consulta_Periodo_AgrupaConceptoUnidad |
| T-HR01b-2 | CA2 | borde | Unidad | HR01b_Consulta_PeriodoSinIngresos_VacioMensaje |
| T-HR01b-3 | CA3 | error | Integración | HR01b_Consulta_UsuarioSinPermiso_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements, cash_operation_groups.
- Endpoint propuesto (Estimado): GET /api/reports/income-by-group.
- Reglas y restricciones: Agrupa por concepto y unidad de gestión.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** 2 unidades.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HR01c · Gasto por impuesto y servicio
Épica E5 Informes y reportes · F5.3 Reportes de valor agregado · 3 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU29-CU32

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU29-CU32 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un período, cuando se consulta, entonces se ve el gasto por ítem.
- CA2 [borde]: Dado un ítem sin gasto, cuando se consulta, entonces no aparece.
- CA3 [error]: Dado un período inválido, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HR01c-1 | CA1 | normal | Integración | HR01c_Consulta_Periodo_VeGastoItem |
| T-HR01c-2 | CA2 | borde | Unidad | HR01c_Consulta_ItemSinGasto_NoAparece |
| T-HR01c-3 | CA3 | error | Unidad | HR01c_Consulta_PeriodoInvalido_Rechaza |

**4. Notas de desarrollo**
- Tablas: tax_service_charges.
- Endpoint propuesto (Estimado): GET /api/reports/tax-service-spend.
- Reglas y restricciones: Gasto por ítem.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Luz y Agua.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HR01d · Distribución de residentes por valor de cuota
Épica E5 Informes y reportes · F5.3 Reportes de valor agregado · 2 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU22

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU22 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un momento, cuando se consulta, entonces se cuenta cuántos residentes hay por valor de cuota.
- CA2 [borde]: Dado un valor sin residentes, cuando se consulta, entonces no aparece.
- CA3 [error]: Dado un usuario sin permiso, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HR01d-1 | CA1 | normal | Integración | HR01d_Consulta_Momento_CuentaCuantosResidentesHay |
| T-HR01d-2 | CA2 | borde | Unidad | HR01d_Consulta_ValorSinResidentes_NoAparece |
| T-HR01d-3 | CA3 | error | Integración | HR01d_Consulta_UsuarioSinPermiso_Rechaza |

**4. Notas de desarrollo**
- Tablas: residents.
- Endpoint propuesto (Estimado): GET /api/reports/fee-distribution.
- Reglas y restricciones: Cuenta residentes por valor de cuota.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** 5 en 300, 2 en 350.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HR01e · Ocupación por tipo de habitación y género
Épica E5 Informes y reportes · F5.3 Reportes de valor agregado · 3 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU07

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU07 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una residencia, cuando se consulta, entonces se ve la ocupación por tipo y género.
- CA2 [borde]: Dada una residencia sin camas, cuando se consulta, entonces vacío.
- CA3 [error]: Dado un usuario sin permiso, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HR01e-1 | CA1 | normal | Integración | HR01e_Consulta_Residencia_VeOcupacionTipoGenero |
| T-HR01e-2 | CA2 | borde | Unidad | HR01e_Consulta_ResidenciaSinCamas_Vacio |
| T-HR01e-3 | CA3 | error | Integración | HR01e_Consulta_UsuarioSinPermiso_Rechaza |

**4. Notas de desarrollo**
- Tablas: rooms, beds, bed_assignments.
- Endpoint propuesto (Estimado): GET /api/reports/occupancy-by-room-type.
- Reglas y restricciones: Por tipo de habitación y género.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Cuádruple femenina 3/4.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HR01f · Movimientos anulados
Épica E5 Informes y reportes · F5.3 Reportes de valor agregado · 2 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU26

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU26 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un período, cuando se consulta, entonces se listan los movimientos anulados con su registro.
- CA2 [borde]: Dado un período sin anulaciones, cuando se consulta, entonces vacío.
- CA3 [error]: Dado un usuario sin permiso, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HR01f-1 | CA1 | normal | Integración | HR01f_Consulta_Periodo_ListanMovimientosAnuladosSu |
| T-HR01f-2 | CA2 | borde | Unidad | HR01f_Consulta_PeriodoSinAnulaciones_Vacio |
| T-HR01f-3 | CA3 | error | Integración | HR01f_Consulta_UsuarioSinPermiso_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): GET /api/reports/voided.
- Reglas y restricciones: Lista anulados con quién y cuándo.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** 1 anulado.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HR01g · Gastos de mantenimiento
Épica E5 Informes y reportes · F5.3 Reportes de valor agregado · 2 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU24, CU27

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU24, CU27 en Borrador-descripciones-de-casos-de-uso.md. Módulo: informes. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un período, cuando se consulta, entonces se listan los gastos de mantenimiento.
- CA2 [borde]: Dado un período sin gastos, cuando se consulta, entonces vacío.
- CA3 [error]: Dado un usuario sin permiso, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HR01g-1 | CA1 | normal | Integración | HR01g_Consulta_Periodo_ListanGastosMantenimiento |
| T-HR01g-2 | CA2 | borde | Unidad | HR01g_Consulta_PeriodoSinGastos_Vacio |
| T-HR01g-3 | CA3 | error | Integración | HR01g_Consulta_UsuarioSinPermiso_Rechaza |

**4. Notas de desarrollo**
- Tablas: cash_movements.
- Endpoint propuesto (Estimado): GET /api/reports/maintenance-expenses.
- Reglas y restricciones: Gastos de mantenimiento van en Caja.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Planilla de mantenimiento externa (queda fuera).

**6. Datos de prueba (inventados).** Egresos grupo Mantenimiento.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.

