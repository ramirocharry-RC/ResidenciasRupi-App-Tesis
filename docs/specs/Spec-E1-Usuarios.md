# BORRADOR – Specs por historia: E1 Usuarios, estructura y configuración
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador; no es parte del documento oficial ni se mergea al repo sin OK de Ramiro.
Base: backlog reestructurado (PR 2 del repo, 53 historias) y diccionario de datos del PDF vigente (20 tablas). Los criterios son los del backlog; las notas de desarrollo, endpoints y datos de prueba son PROPUESTA (Estimado). Lo no relevado figura como pregunta abierta.

### HU01a · Iniciar sesión
Épica E1 Usuarios, estructura y configuración · F1.1 Acceso y permisos · 3 pts (Estimado) · Must · S1 (Estimado) · Casos de uso: CU01

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU01 en Borrador-descripciones-de-casos-de-uso.md. Módulo: (sin módulo). Permiso requerido: —.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un usuario creado, cuando ingresa credenciales correctas, entonces accede a sus módulos permitidos.
- CA2 [error]: Dadas credenciales incorrectas, cuando intenta ingresar, entonces ve un error genérico que no dice cuál dato falló.
- CA3 [borde]: Dado un usuario sin permiso sobre un módulo, cuando lo abre, entonces ve 'sin acceso'.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU01a-1 | CA1 | normal | E2E | HU01a_IngresaCredencialesCorrectas_UsuarioCreado_AccedeSusModulosPermitidos |
| T-HU01a-2 | CA2 | error | Unidad | HU01a_IntentaIngresar_CredencialesIncorrectas_VeErrorGenericoNo |
| T-HU01a-3 | CA3 | borde | Integración | HU01a_Abre_UsuarioSinPermisoSobre_VeSinAcceso |

**4. Notas de desarrollo**
- Tablas: users, user_module_permissions.
- Endpoint propuesto (Estimado): POST /api/auth/login.
- Reglas y restricciones: Hash de contraseña; mensaje de error genérico; solo módulos con can_view.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: es una historia piloto: su spec detallada está en docs/specs del repo (HU01 acceso, HU04 caja); este bloque la resume. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Recuperar contraseña; bloqueo de cuenta.

**6. Datos de prueba (inventados).** admin/Admin-test-1 (activo); otro/otro-test (inactivo); usuario sin permisos.

**7. Decisiones y preguntas abiertas.** RESUELTO (ingeniero jefe 13/12, Estimado). Sin bloqueo de cuenta: límite de frecuencia del login (5 intentos por minuto por IP, luego 429) y mensaje genérico. Contraseña: mínimo 12 caracteres y sin claves comunes, validada en Angular y en el backend. Sesión: token de 60 minutos en cookie HttpOnly, Secure, SameSite=Strict, sin renovación en la v1. Fuente: OWASP ASVS 6.2.1, NIST SP 800-63B rev. 4; PDF p. 137.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU01b · Crear usuarios
Épica E1 Usuarios, estructura y configuración · F1.1 Acceso y permisos · 2 pts (Estimado) · Must · S1 (Estimado) · Casos de uso: CU02

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU02 en Borrador-descripciones-de-casos-de-uso.md. Módulo: usuarios. Permiso requerido: Administrador.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado el Administrador, cuando crea un usuario con nombre nuevo, entonces queda creado sin permisos.
- CA2 [error]: Dado un nombre de usuario existente, cuando se crea, entonces se rechaza con mensaje.
- CA3 [error]: Dado un usuario que no es Administrador, cuando intenta crear usuarios, entonces el backend lo rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).
- CA5 [borde, agregado]: Dado un user_name de 20 caracteres, cuando se crea, entonces se acepta; con 21 se rechaza (borde, decidido por Ramiro 13/12).
- CA6 [error, agregado]: Dada una contraseña que no cumple las reglas de validación, cuando se crea el usuario, entonces el formulario la rechaza y el backend también (error; regla: mínimo 12 caracteres y no figurar entre las claves comunes; Estimado, ingeniero jefe 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU01b-1 | CA1 | normal | Integración | HU01b_CreaUsuarioNombreNuevo_Administrador_QuedaCreadoSinPermisos |
| T-HU01b-2 | CA2 | error | Unidad | HU01b_Crea_NombreUsuarioExistente_RechazaMensaje |
| T-HU01b-3 | CA3 | error | Unidad | HU01b_IntentaCrearUsuarios_UsuarioNoAdministrador_BackendRechaza |
| T-HU01b-4 | CA4 | normal | Integración | HU01b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |
| T-HU01b-5 | CA5 | borde | Unidad | HU01b_Crea_UserName20Caracteres_Acepta21Rechaza |
| T-HU01b-6 | CA6 | error | Unidad | HU01b_CreaUsuario_ContrasenaNoCumpleReglas_FormularioRechazaBackendTambien |

**4. Notas de desarrollo**
- Tablas: users.
- Endpoint propuesto (Estimado): POST /api/users.
- Reglas y restricciones: Solo Administrador; user_name único; nace sin permisos. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: es una historia piloto: su spec detallada está en docs/specs del repo (HU01 acceso, HU04 caja); este bloque la resume. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Inactivar o borrar usuarios.

**6. Datos de prueba (inventados).** user_name "caja1" libre; "admin" repetido.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Sí se puede inactivar un usuario (nunca borrar), solo el Administrador; el inactivo no inicia sesión y no se puede inactivar al último administrador activo. Fuente: PDF p. 95-96 (users.is_active), ADR-003. Agrega alcance menor respecto del PDF: pendiente de revisión de Ramiro.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU01c · Asignar permisos por módulo
Épica E1 Usuarios, estructura y configuración · F1.1 Acceso y permisos · 3 pts (Estimado) · Must · S1 (Estimado) · Casos de uso: CU03

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU03 en Borrador-descripciones-de-casos-de-uso.md. Módulo: usuarios. Permiso requerido: Administrador.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado el Administrador, cuando marca ver y/o modificar por módulo y guarda, entonces los permisos quedan actualizados.
- CA2 [error]: Dado un usuario con solo 'ver', cuando intenta modificar, entonces el backend lo rechaza.
- CA3 [borde]: Dado un usuario sin permiso, cuando llama al API del módulo, entonces recibe rechazo aunque no pase por la interfaz.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU01c-1 | CA1 | normal | Integración | HU01c_MarcaVerModificarModulo_Administrador_PermisosQuedanActualizados |
| T-HU01c-2 | CA2 | error | Unidad | HU01c_IntentaModificar_UsuarioSoloVer_BackendRechaza |
| T-HU01c-3 | CA3 | borde | Integración | HU01c_LlamaApiModulo_UsuarioSinPermiso_RecibeRechazoAunqueNo |
| T-HU01c-4 | CA4 | normal | Integración | HU01c_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: user_module_permissions.
- Endpoint propuesto (Estimado): PUT /api/users/{id}/permissions.
- Reglas y restricciones: Único (user_id, module_code); modificar implica ver (Deducido). Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: es una historia piloto: su spec detallada está en docs/specs del repo (HU01 acceso, HU04 caja); este bloque la resume. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Roles distintos de Administrador y usuario con permisos.

**6. Datos de prueba (inventados).** caja1 con Caja ver+modificar; Informes solo ver.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Modificar implica ver: en pantalla se tilda ver al tildar modificar y la base tiene la restricción can_modify implica can_view.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU12a · Crear unidad de negocio
Épica E1 Usuarios, estructura y configuración · F1.2 Residencias, habitaciones y camas · 2 pts (Estimado) · Should · S2 (Estimado) · Casos de uso: CU04

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU04 en Borrador-descripciones-de-casos-de-uso.md. Módulo: residencias. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado el Administrador, cuando crea una residencia o kiosco con nombre y tipo, entonces queda activa en los selectores.
- CA2 [error]: Dado un nombre repetido, cuando se guarda, entonces se rechaza.
- CA3 [borde]: Dado un tipo no válido, cuando se guarda, entonces se señala el campo.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU12a-1 | CA1 | normal | Integración | HU12a_CreaResidenciaKioscoNombre_Administrador_QuedaActivaSelectores |
| T-HU12a-2 | CA2 | error | Unidad | HU12a_Guarda_NombreRepetido_Rechaza |
| T-HU12a-3 | CA3 | borde | Unidad | HU12a_Guarda_TipoNoValido_SenalaCampo |
| T-HU12a-4 | CA4 | normal | Integración | HU12a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: business_units.
- Endpoint propuesto (Estimado): POST /api/business-units.
- Reglas y restricciones: unit_type residencia o kiosco; el personal las carga (no vienen precargadas). Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Alta masiva.

**6. Datos de prueba (inventados).** "Residencia demo 1" tipo residencia; nombre vacío.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU12b · Inactivar residencia conservando historial
Épica E1 Usuarios, estructura y configuración · F1.2 Residencias, habitaciones y camas · 2 pts (Estimado) · Should · S3 (Estimado) · Casos de uso: CU05

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU05 en Borrador-descripciones-de-casos-de-uso.md. Módulo: residencias. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una residencia sin residentes activos, cuando se inactiva, entonces deja de aparecer en Camas y conserva su historial.
- CA2 [error]: Dada una residencia con residentes activos, cuando se intenta inactivar, entonces se avisa y no se inactiva.
- CA3 [borde]: Dada una residencia inactiva, cuando se consultan informes históricos, entonces sus datos siguen visibles.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU12b-1 | CA1 | normal | Integración | HU12b_Inactiva_ResidenciaSinResidentesActivos_DejaAparecerCamasConserva |
| T-HU12b-2 | CA2 | error | Unidad | HU12b_IntentaInactivar_ResidenciaResidentesActivos_AvisaNoInactiva |
| T-HU12b-3 | CA3 | borde | Unidad | HU12b_ConsultanInformesHistoricos_ResidenciaInactiva_SusDatosSiguenVisibles |
| T-HU12b-4 | CA4 | normal | Integración | HU12b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: business_units, beds.
- Endpoint propuesto (Estimado): POST /api/business-units/{id}/deactivate.
- Reglas y restricciones: Se inactiva, no se borra; conserva historial; deja de mostrarse en camas. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Borrado físico; reactivar.

**6. Datos de prueba (inventados).** Residencia demo con 2 residentes históricos.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Con residentes activos no se inactiva (CA2); el cartel indica cuántos tiene (Estimado).

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU14a · Gestionar habitaciones
Épica E1 Usuarios, estructura y configuración · F1.2 Residencias, habitaciones y camas · 3 pts (Estimado) · Must · S1 (Estimado) · Casos de uso: CU06

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU06 en Borrador-descripciones-de-casos-de-uso.md. Módulo: habitaciones. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado el Administrador, cuando crea o modifica una habitación y sus características, entonces queda guardada.
- CA2 [normal]: Dada una habitación cuádruple que pasa a triple, cuando se guarda, entonces la cama sobrante se deshabilita sin perder historial.
- CA3 [error]: Dada una cama con residente, cuando se intenta deshabilitar, entonces se rechaza.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).
- CA5 [error, agregado]: Dada una habitación con una cama ocupada, cuando se intenta quitar esa cama, entonces se rechaza con el mensaje "La cama está ocupada" (error, decidido por Ramiro 13/12).
- CA6 [borde, agregado]: Dada una habitación cuádruple sin camas ocupadas, cuando se la pasa a triple, entonces queda con 3 camas (borde, caso del documento CU06).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU14a-1 | CA1 | normal | Integración | HU14a_CreaModificaHabitacionSus_Administrador_QuedaGuardada |
| T-HU14a-2 | CA2 | normal | Integración | HU14a_Guarda_HabitacionCuadruplePasaTriple_CamaSobranteDeshabilitaSin |
| T-HU14a-3 | CA3 | error | Unidad | HU14a_IntentaDeshabilitar_CamaResidente_Rechaza |
| T-HU14a-4 | CA4 | normal | Integración | HU14a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |
| T-HU14a-5 | CA5 | error | Unidad | HU14a_IntentaQuitarEsaCama_HabitacionCamaOcupada_RechazaMensajeCamaEsta |
| T-HU14a-6 | CA6 | borde | Unidad | HU14a_PasaTriple_HabitacionCuadrupleSinCamas_Queda3Camas |

**4. Notas de desarrollo**
- Tablas: rooms, beds.
- Endpoint propuesto (Estimado): POST/PUT /api/rooms.
- Reglas y restricciones: room_type y gender; cantidad de camas modificable (p. ej. cuádruple a triple). Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Plano o fotos de habitaciones.

**6. Datos de prueba (inventados).** H2 cuádruple a triple con 1 cama ocupada.

**7. Decisiones y preguntas abiertas.** RESUELTO (Ramiro 13/12). Una cama ocupada no puede quitarse de la habitación.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU14b · Consultar camas y disponibilidad
Épica E1 Usuarios, estructura y configuración · F1.2 Residencias, habitaciones y camas · 3 pts (Estimado) · Must · S1 (Estimado) · Casos de uso: CU07

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU07 en Borrador-descripciones-de-casos-de-uso.md. Módulo: habitaciones. Permiso requerido: V.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dada una residencia, cuando se consultan camas, entonces se ve disponibilidad según género y tipo de habitación.
- CA2 [normal]: Dado un período, cuando se consulta, entonces se muestra el porcentaje de ocupación por residencia.
- CA3 [borde]: Dada una residencia sin camas, cuando se consulta, entonces se muestra el estado vacío.
- CA4 [error]: Dado un usuario sin permiso 'ver' en Camas, cuando consulta, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU14b-1 | CA1 | normal | Integración | HU14b_ConsultanCamas_Residencia_VeDisponibilidadSegunGenero |
| T-HU14b-2 | CA2 | normal | Integración | HU14b_Consulta_Periodo_MuestraPorcentajeOcupacionResidencia |
| T-HU14b-3 | CA3 | borde | Unidad | HU14b_Consulta_ResidenciaSinCamas_MuestraEstadoVacio |
| T-HU14b-4 | CA4 | error | Integración | HU14b_Consulta_UsuarioSinPermisoVer_Rechaza |

**4. Notas de desarrollo**
- Tablas: rooms, beds, bed_assignments.
- Endpoint propuesto (Estimado): GET /api/beds/availability?unitId=.
- Reglas y restricciones: Libre/ocupada según asignación vigente (end_date nulo); % de ocupación derivado.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Edición desde este tablero.

**6. Datos de prueba (inventados).** Residencia demo: 8 camas, 6 ocupadas = 75 %.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU17a · Operaciones y grupos de caja
Épica E1 Usuarios, estructura y configuración · F1.3 Configuración y empleados · 3 pts (Estimado) · Must · S2 (Estimado) · Casos de uso: CU38

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU38 en Borrador-descripciones-de-casos-de-uso.md. Módulo: configuracion. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado el Administrador, cuando define una operación y su grupo, entonces queda disponible al registrar caja.
- CA2 [error]: Dada una operación en uso, cuando se intenta borrar, entonces se rechaza.
- CA3 [borde]: Dado un grupo sin operaciones, cuando se inactiva, entonces deja de ofrecerse.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU17a-1 | CA1 | normal | Integración | HU17a_DefineOperacionSuGrupo_Administrador_QuedaDisponibleRegistrarCaja |
| T-HU17a-2 | CA2 | error | Unidad | HU17a_IntentaBorrar_OperacionUso_Rechaza |
| T-HU17a-3 | CA3 | borde | Unidad | HU17a_Inactiva_GrupoSinOperaciones_DejaOfrecerse |
| T-HU17a-4 | CA4 | normal | Integración | HU17a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: cash_operations, cash_operation_groups.
- Endpoint propuesto (Estimado): POST/PUT /api/cash-operations, /api/cash-operation-groups.
- Reglas y restricciones: Atributos activo, cabecera, es efectivo, es ingreso; no se borra si tiene movimientos. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Cuentas bancarias (ver HU17b).

**6. Datos de prueba (inventados).** Grupo "Cobranzas" ingreso; operación "Cobranza cuota" es_efectivo=true.

**7. Decisiones y preguntas abiertas.** Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU17b · Monedas y menús
Épica E1 Usuarios, estructura y configuración · F1.3 Configuración y empleados · 2 pts (Estimado) · Must · S2 (Estimado) · Casos de uso: CU39

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU39 en Borrador-descripciones-de-casos-de-uso.md. Módulo: configuracion. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado el Administrador, cuando agrega una moneda, entonces queda disponible en caja.
- CA2 [error]: Dada una moneda en uso, cuando se intenta borrar, entonces se rechaza.
- CA3 [borde]: Dado un menú, cuando se configura, entonces solo muestra los módulos con permiso.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU17b-1 | CA1 | normal | Integración | HU17b_AgregaMoneda_Administrador_QuedaDisponibleCaja |
| T-HU17b-2 | CA2 | error | Unidad | HU17b_IntentaBorrar_MonedaUso_Rechaza |
| T-HU17b-3 | CA3 | borde | Integración | HU17b_Configura_Menu_SoloMuestraModulosPermiso |
| T-HU17b-4 | CA4 | normal | Integración | HU17b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: currencies, bank_accounts.
- Endpoint propuesto (Estimado): POST/PUT /api/currencies, /api/bank-accounts.
- Reglas y restricciones: code único de 3 letras; cuentas bancarias con estado. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Cotizaciones y conversión.

**6. Datos de prueba (inventados).** ARS "Peso"; "Cuenta Banco A" activa.

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Los menús no tienen entidad propia (PDF p. 94): el menú lateral se arma con los módulos permitidos del usuario (HU01c). Moneda: código único de 3 letras; una moneda en uso no se borra.

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU16 · Ficha de empleados
Épica E1 Usuarios, estructura y configuración · F1.3 Configuración y empleados · 3 pts (Estimado) · Could · Reserva (Estimado) · Casos de uso: CU37

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU37 en Borrador-descripciones-de-casos-de-uso.md. Módulo: empleados. Permiso requerido: M.

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dados los datos de un empleado, cuando se guarda la ficha, entonces se puede consultar y modificar.
- CA2 [error]: Dado un empleado repetido, cuando se guarda, entonces se rechaza.
- CA3 [borde]: Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo.
- CA4 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU16-1 | CA1 | normal | Integración | HU16_GuardaFicha_DatosEmpleado_PuedeConsultarModificar |
| T-HU16-2 | CA2 | error | Unidad | HU16_Guarda_EmpleadoRepetido_Rechaza |
| T-HU16-3 | CA3 | borde | Unidad | HU16_Guarda_CampoObligatorioVacio_SenalaCampo |
| T-HU16-4 | CA4 | normal | Integración | HU16_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada |

**4. Notas de desarrollo**
- Tablas: employees.
- Endpoint propuesto (Estimado): POST/PUT /api/employees.
- Reglas y restricciones: Ficha con datos personales y cargo; se inactiva. Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Liquidación de sueldos; planilla de asistencia (queda fuera).

**6. Datos de prueba (inventados).** Empleado demo "Mantenimiento".

**7. Decisiones y preguntas abiertas.** RESUELTO (Deducido). Obligatorios: nombre y apellido; documento, teléfono y cargo opcionales (PDF p. 97). Documento único si se carga (Estimado).

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.


### HU19 · Consultar el historial de acciones
Épica E1 Usuarios, estructura y configuración · F1.1 Acceso y permisos · 3 pts (Estimado) · Must (propuesto) · a definir (Estimado) · Casos de uso: CU43 (propuesto)

**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de CU43 (propuesto) en Borrador-descripciones-de-casos-de-uso.md. Módulo: auditoria. Permiso requerido: V (solo Administrador por defecto).

**2. Criterios de aceptación (Dado / Cuando / Entonces)**
- CA1 [normal]: Dado un Administrador, cuando abre el historial y filtra por fecha, usuario o residencia, entonces ve quién hizo qué y cuándo, con el valor anterior y el nuevo.
- CA2 [error]: Dado un usuario sin permiso 'ver' en Auditoría, cuando abre el historial, entonces se rechaza.
- CA3 [borde]: Dado un filtro sin resultados, cuando se consulta, entonces se muestra vacío con un mensaje.
- CA4 [error]: Dado un registro del historial, cuando alguien intenta modificarlo o borrarlo, entonces se rechaza.

**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)

| Test | Criterio | Tipo | Nivel | Nombre sugerido |
|---|---|---|---|---|
| T-HU19-1 | CA1 | normal | Integración | HU19_AbreHistorialFiltraFecha_Administrador_VeQuienHizoCuando |
| T-HU19-2 | CA2 | error | Integración | HU19_AbreHistorial_UsuarioSinPermisoVer_Rechaza |
| T-HU19-3 | CA3 | borde | Unidad | HU19_Consulta_FiltroSinResultados_MuestraVacioMensaje |
| T-HU19-4 | CA4 | error | Unidad | HU19_AlguienIntentaModificarloBorrarlo_RegistroHistorial_Rechaza |

**4. Notas de desarrollo**
- Tablas: audit_log.
- Endpoint propuesto (Estimado): GET /api/audit-log?from=&to=&userId=&unitId=.
- Reglas y restricciones: audit_log es de solo agregado; muestra valor anterior y nuevo.
- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.
- Patrón a copiar: el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos. No tocar tablas ajenas a esta historia sin decisión registrada.

**5. No incluye.** Revertir acciones desde el historial.

**6. Datos de prueba (inventados).** 3 acciones de 2 usuarios en 2 residencias.

**7. Decisiones y preguntas abiertas.** Cuánto tiempo se conserva el historial (no figura)

**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.

