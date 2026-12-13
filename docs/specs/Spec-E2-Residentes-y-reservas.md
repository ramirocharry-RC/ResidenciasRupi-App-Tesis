# BORRADOR – Specs por historia: E2 Residentes y reservas
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador; no es parte del documento oficial ni se mergea al repo sin OK de Ramiro.
Base: backlog reestructurado (PR 2 del repo, 53 historias) y diccionario de datos del PDF vigente (20 tablas). Los criterios son los del backlog; las notas de desarrollo, endpoints y datos de prueba son PROPUESTA (Estimado). Lo no relevado figura como pregunta abierta.

### HU06b · Alta de residente con cama
Épica E2 Residentes y reservas · F2.1 Ficha del residente · 5 pts (Estimado) · Must · S2 (Estimado) · Casos de uso: CU11

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU11 en Borrador-descripciones-de-casos-de-uso.md. Módulo: residentes. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dados datos personales y valor de cuota, cuando se da de alta con habitación y cama libres, entonces queda activo y la cama ocupada.
- CA2 [error]: Dada una cama ocupada, cuando se intenta asignar, entonces se rechaza.
- CA3 [borde]: Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).
- CA5 [borde, agregado]: Dada un alta de residente, cuando se abre el listado de camas, entonces las camas ocupadas no aparecen; si se envía igual una cama ocupada, entonces se rechaza con el cartel "Esa cama está ocupada" (borde, decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU06b-1 | CA1 | normal | E2E | HU06b_DaAltaHabitacionCama_DatosPersonalesValorCuota_QuedaActivoCamaOcupada |
| T-HU06b-2 | CA2 | error | Unidad | HU06b_IntentaAsignar_CamaOcupada_Rechaza |
| T-HU06b-3 | CA3 | borde | Unidad | HU06b_Guarda_CampoObligatorioVacio_SenalaCampo |
| T-HU06b-4 | CA4 | normal | Integración | HU06b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |
| T-HU06b-5 | CA5 | borde | Unidad | HU06b_AbreListadoCamas_AltaResidente_CamasOcupadasNoAparecen |

**4. Notas de desarrollo**
- Tablas: residents, bed_assignments, beds.
- Endpoint propuesto (Estimado): POST /api/residents.
- Reglas y restricciones: Cama libre o reservada para él; cuota monthly_fee_amount obligatoria; asignación con start_date; una asignación vigente por cama y por residente. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Cobro de seña y cuota (otras HU).

**6. Datos de prueba (inventados).** Residente Demo, cuota 300,00, cama H2-C1 libre.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Obligatorios: nombre, apellido y valor de cuota; documento, teléfono y email opcionales, con formato válido si se cargan (Estimado). Fuente: PDF p. 97.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU06d · Modificar ficha y cambiar de cama
Épica E2 Residentes y reservas · F2.1 Ficha del residente · 3 pts (Estimado) · Must · S3 (Estimado) · Casos de uso: CU12

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU12 en Borrador-descripciones-de-casos-de-uso.md. Módulo: residentes. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un residente activo, cuando se modifica su ficha, entonces los cambios quedan guardados.
- CA2 [normal]: Dado un cambio de cama, cuando se confirma, entonces la cama anterior se libera y la nueva queda ocupada.
- CA3 [error]: Dada una cama nueva ocupada, cuando se intenta el cambio, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).
- CA5 [borde, agregado]: Dado un cambio de cama, cuando se abre el listado de camas, entonces las camas ocupadas no aparecen; si se envía igual una cama ocupada, entonces se rechaza con el cartel "Esa cama está ocupada" y no se crea ninguna asignación (borde, decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU06d-1 | CA1 | normal | Integración | HU06d_ModificaSuFicha_ResidenteActivo_CambiosQuedanGuardados |
| T-HU06d-2 | CA2 | normal | Integración | HU06d_Confirma_CambioCama_CamaAnteriorLiberaNueva |
| T-HU06d-3 | CA3 | error | Unidad | HU06d_IntentaCambio_CamaNuevaOcupada_Rechaza |
| T-HU06d-4 | CA4 | normal | Integración | HU06d_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |
| T-HU06d-5 | CA5 | borde | Unidad | HU06d_AbreListadoCamas_CambioCama_CamasOcupadasNoAparecen |

**4. Notas de desarrollo**
- Tablas: residents, bed_assignments.
- Endpoint propuesto (Estimado): PUT /api/residents/{id}; POST /api/residents/{id}/change-bed.
- Reglas y restricciones: Cambio de cama cierra la asignación vigente (end_date) y abre otra; conserva historial. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Cambio de residencia con traslado de deuda.

**6. Datos de prueba (inventados).** Cambio H2-C1 a H3-C2 (libre).

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU06c · Buscar residentes y registrar observaciones
Épica E2 Residentes y reservas · F2.1 Ficha del residente · 3 pts (Estimado) · Should · S6 (Estimado) · Casos de uso: CU13, CU15

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU13, CU15 en Borrador-descripciones-de-casos-de-uso.md. Módulo: residentes. Permiso requerido: V y M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un texto, cuando se busca, entonces se filtran los residentes.
- CA2 [normal]: Dadas observaciones del residente, cuando se consulta el cuadro de deuda, entonces aparecen.
- CA3 [borde]: Dada una búsqueda sin resultados, cuando se ejecuta, entonces se informa.
- CA4 [error]: Dado un usuario sin permiso 'ver' en Residentes, cuando busca, entonces se rechaza.
- CA5 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU06c-1 | CA1 | normal | Integración | HU06c_Busca_Texto_FiltranResidentes |
| T-HU06c-2 | CA2 | normal | Integración | HU06c_ConsultaCuadroDeuda_ObservacionesResidente_Aparecen |
| T-HU06c-3 | CA3 | borde | Unidad | HU06c_Ejecuta_BusquedaSinResultados_Informa |
| T-HU06c-4 | CA4 | error | Integración | HU06c_Busca_UsuarioSinPermisoVer_Rechaza |
| T-HU06c-5 | CA5 | normal | Integración | HU06c_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: residents, resident_notes.
- Endpoint propuesto (Estimado): GET /api/residents?q=; POST /api/residents/{id}/notes.
- Reglas y restricciones: Observación con fecha; detalle de deuda con importe aparece en el cuadro de deuda. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Adjuntos o fotos.

**6. Datos de prueba (inventados).** Búsqueda "Dem"; nota con is_debt_detail=true y 150,00.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU11 · Baja de residente
Épica E2 Residentes y reservas · F2.1 Ficha del residente · 3 pts (Estimado) · Must · S3 (Estimado) · Casos de uso: CU14

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU14 en Borrador-descripciones-de-casos-de-uso.md. Módulo: residentes. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un residente activo, cuando se da de baja, entonces pasa a inactivo, libera la cama y conserva el historial.
- CA2 [borde]: Dado un residente con deuda, cuando se da de baja, entonces se avisa del saldo antes de confirmar.
- CA3 [error]: Dado un residente ya inactivo, cuando se intenta dar de baja otra vez, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU11-1 | CA1 | normal | Integración | HU11_DaBaja_ResidenteActivo_PasaInactivoLiberaCama |
| T-HU11-2 | CA2 | borde | Unidad | HU11_DaBaja_ResidenteDeuda_AvisaSaldoAntesConfirmar |
| T-HU11-3 | CA3 | error | Unidad | HU11_IntentaDarBajaOtra_ResidenteYaInactivo_Rechaza |
| T-HU11-4 | CA4 | normal | Integración | HU11_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: residents, bed_assignments.
- Endpoint propuesto (Estimado): POST /api/residents/{id}/deactivate.
- Reglas y restricciones: Residente inactivo, cama libre, se conservan ocupación y montos; no se borra. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Devolución de depósito.

**6. Datos de prueba (inventados).** Residente activo con cama y 1 cuota pagada.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). La baja no borra ni perdona deuda: queda en la cuenta corriente y se avisa el saldo antes de confirmar; no se generan cuotas nuevas (HU07a CA2); se puede cargar un cobro a un inactivo con saldo (HU07c3 CA3).

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU06a1 · Registrar reserva de cama
Épica E2 Residentes y reservas · F2.2 Reservas de camas · 3 pts (Estimado) · Must · S3 (Estimado) · Casos de uso: CU08

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU08 en Borrador-descripciones-de-casos-de-uso.md. Módulo: reservas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una cama libre, cuando se registra una reserva, entonces queda en la lista de reservas.
- CA2 [error]: Dada una cama ya reservada en esas fechas, cuando se reserva otra vez, entonces se rechaza.
- CA3 [borde]: Dada una reserva con seña, cuando se carga, entonces el importe de la seña queda guardado para registrarlo como concepto en la cuenta corriente cuando exista HU07c3.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU06a1-1 | CA1 | normal | Integración | HU06a1_RegistraReserva_CamaLibre_QuedaListaReservas |
| T-HU06a1-2 | CA2 | error | Unidad | HU06a1_ReservaOtraVez_CamaYaReservadaEsas_Rechaza |
| T-HU06a1-3 | CA3 | borde | Unidad | HU06a1_Carga_ReservaSena_ImporteSenaQuedaGuardado |
| T-HU06a1-4 | CA4 | normal | Integración | HU06a1_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: bed_reservations.
- Endpoint propuesto (Estimado): POST /api/reservations.
- Reglas y restricciones: Cama libre; residente con reserva y sin cama no recibe cuota; seña se carga como concepto. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Cobro de la seña (HU07c3).

**6. Datos de prueba (inventados).** Reserva año 2027, cama H4-C1.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). El importe de la seña se escribe a mano (mayor que 0), sin valor fijo, y se registra como concepto (PDF p. 80, 87). Devolución o aplicación de la seña: fuera de esta versión.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU06a2 · Reservar para el año siguiente
Épica E2 Residentes y reservas · F2.2 Reservas de camas · 2 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU08

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU08 en Borrador-descripciones-de-casos-de-uso.md. Módulo: reservas. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un año siguiente, cuando se registra una reserva, entonces queda asociada a ese año.
- CA2 [error]: Dada una fecha pasada, cuando se intenta reservar, entonces se rechaza.
- CA3 [borde]: Dada una reserva de otro año, cuando se consulta la ocupación actual, entonces no la cuenta.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU06a2-1 | CA1 | normal | Integración | HU06a2_RegistraReserva_AnoSiguiente_QuedaAsociadaEseAno |
| T-HU06a2-2 | CA2 | error | Unidad | HU06a2_IntentaReservar_FechaPasada_Rechaza |
| T-HU06a2-3 | CA3 | borde | Unidad | HU06a2_ConsultaOcupacionActual_ReservaOtroAno_NoCuenta |
| T-HU06a2-4 | CA4 | normal | Integración | HU06a2_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: bed_reservations.
- Endpoint propuesto (Estimado): POST /api/reservations.
- Reglas y restricciones: reservation_year posterior al actual. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Reserva 2028 sobre cama libre.

**7. Decisiones y preguntas abiertas.** RESUELTO. Solo el año en curso o el siguiente (PDF p. 80, CU08); el tope exacto es Estimado.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU06a3 · Consultar reservas de camas
Épica E2 Residentes y reservas · F2.2 Reservas de camas · 2 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU09

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU09 en Borrador-descripciones-de-casos-de-uso.md. Módulo: reservas. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un filtro por residencia y año, cuando se consulta, entonces se listan las reservas.
- CA2 [borde]: Dado un filtro sin reservas, cuando se consulta, entonces se muestra vacío con mensaje.
- CA3 [error]: Dado un usuario sin permiso 'ver' en reservas, cuando consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU06a3-1 | CA1 | normal | Integración | HU06a3_Consulta_FiltroResidenciaAno_ListanReservas |
| T-HU06a3-2 | CA2 | borde | Unidad | HU06a3_Consulta_FiltroSinReservas_MuestraVacioMensaje |
| T-HU06a3-3 | CA3 | error | Integración | HU06a3_Consulta_UsuarioSinPermisoVer_Rechaza |

**4. Notas de desarrollo**
- Tablas: bed_reservations.
- Endpoint propuesto (Estimado): GET /api/reservations?year=.
- Reglas y restricciones: Lista quienes tienen cama asignada para el año siguiente.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Edición.

**6. Datos de prueba (inventados).** 2 reservas 2027, 1 reserva 2026.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU13a · Ocupación histórica por mes
Épica E2 Residentes y reservas · F2.3 Ocupación · 3 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU10

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU10 en Borrador-descripciones-de-casos-de-uso.md. Módulo: reservas. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un mes, cuando se consulta, entonces se muestra la ocupación de ese mes.
- CA2 [borde]: Dado un mes sin datos, cuando se consulta, entonces muestra 'sin datos' y no cero.
- CA3 [error]: Dado un mes futuro, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU13a-1 | CA1 | normal | Integración | HU13a_Consulta_Mes_MuestraOcupacionEseMes |
| T-HU13a-2 | CA2 | borde | Unidad | HU13a_Consulta_MesSinDatos_MuestraSinDatosNo |
| T-HU13a-3 | CA3 | error | Unidad | HU13a_Consulta_MesFuturo_Rechaza |

**4. Notas de desarrollo**
- Tablas: bed_assignments.
- Endpoint propuesto (Estimado): GET /api/occupancy/history?month=.
- Reglas y restricciones: Se calcula con fechas de bed_assignments, sin "fotos" (E3 P15).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Exportación.

**6. Datos de prueba (inventados).** Mes con 6 de 8 camas ocupadas.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU13b · Comparar con el mismo mes del año anterior
Épica E2 Residentes y reservas · F2.3 Ocupación · 3 pts (Estimado) · Should · Reserva (Estimado) · Casos de uso: CU10

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU10 en Borrador-descripciones-de-casos-de-uso.md. Módulo: reservas. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un mes, cuando se compara, entonces se ven ambos años lado a lado.
- CA2 [borde]: Dado un mes sin año anterior, cuando se compara, entonces solo muestra el actual con aviso.
- CA3 [error]: Dado un mes inválido, cuando se compara, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU13b-1 | CA1 | normal | Integración | HU13b_Compara_Mes_VenAmbosAnosLado |
| T-HU13b-2 | CA2 | borde | Unidad | HU13b_Compara_MesSinAnoAnterior_SoloMuestraActualAviso |
| T-HU13b-3 | CA3 | error | Unidad | HU13b_Compara_MesInvalido_Rechaza |

**4. Notas de desarrollo**
- Tablas: bed_assignments.
- Endpoint propuesto (Estimado): GET /api/occupancy/compare?month=.
- Reglas y restricciones: Mismo mes del año anterior.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** —.

**6. Datos de prueba (inventados).** Mar 2027 vs Mar 2026.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU13c · Camas disponibles para asignar
Épica E2 Residentes y reservas · F2.3 Ocupación · 2 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU07, CU08

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU07, CU08 en Borrador-descripciones-de-casos-de-uso.md. Módulo: reservas. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una residencia, cuando se consulta, entonces se listan las camas libres.
- CA2 [borde]: Dada una residencia sin camas libres, cuando se consulta, entonces se muestra vacío.
- CA3 [normal]: Dado un filtro por género y tipo, cuando se aplica, entonces solo muestra las compatibles.
- CA4 [error]: Dada una residencia inexistente o inactiva, cuando se consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU13c-1 | CA1 | normal | Integración | HU13c_Consulta_Residencia_ListanCamasLibres |
| T-HU13c-2 | CA2 | borde | Unidad | HU13c_Consulta_ResidenciaSinCamasLibres_MuestraVacio |
| T-HU13c-3 | CA3 | normal | Integración | HU13c_Aplica_FiltroGeneroTipo_SoloMuestraCompatibles |
| T-HU13c-4 | CA4 | error | Unidad | HU13c_Consulta_ResidenciaInexistenteInactiva_Rechaza |

**4. Notas de desarrollo**
- Tablas: beds, bed_assignments, bed_reservations.
- Endpoint propuesto (Estimado): GET /api/beds/available.
- Reglas y restricciones: Solo camas libres y no reservadas (Estimado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Asignación desde el listado.

**6. Datos de prueba (inventados).** 8 camas: 2 libres, 1 reservada.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.

