# Auditoría del modelado (28/10/2026) – qué falta, qué decidir, qué modelar
Base: documento oficial vigente (18:13) y los borradores en TESIS\diseño.

## 1. Corregido en esta auditoría
- Descripciones de casos de uso: los permisos usaban nombres de módulo distintos de los de los diagramas (p. ej. "Reservas", "Impuestos", "Camas"); se unificaron con M1-M11. CU21 (actualizar cuota individual) pasó a M6 como en el diagrama; CU10 quedó en M4.
- Resto de la verificación sin hallazgos: 39 casos coinciden entre lista, diagramas y descripciones; cada entidad del ER tiene respaldo; cada estado tiene su atributo (monthly_fees.status, cash_movements.is_voided, business_units.is_active). Aclaración: los estados de residente (con reserva / activo / inactivo) y de cama (libre / reservada / ocupada) se derivan de asignaciones y reservas, no se guardan; "Editado" del movimiento de caja es una transición, no un estado persistido.

## 2. Decisiones de Ramiro pendientes
1. RESUELTO (Ramiro): el documento del administrador ya está en el Relevamiento; las funciones solo de visita de la Entrevista Nº 2 quedan fuera. ~~Sección "Relevamiento del sistema actual (Entrevista Nº 2)" en el Relevamiento.** Sin ella, no se modelan: aplicar cobranza a otro residente, préstamos y débitos, depósito bancario, comprobante, entes y tributos, servicios vinculados. (Borrador: Borrador-seccion-Relevamiento-sistema-actual.md.)
2. ~~Balance mensual~~ RESUELTO (Ramiro 28/10): ya estaba decidido; módulos no usados fuera. Se quitó CU37 y el modelo quedó con 39 casos.
3. RESUELTO (Ramiro): se reformula como interfaz para usuarios con permisos. ~~Interfaz para "los administradores de las distintas residencias" (fila 45 del plan).** Contradice el documento: solo el administrador usa el sistema (E2 P21; E3 P1) y las encargadas no lo usan. Opciones: reformular la fila como "interfaz para usuarios con permisos" o quitarla.
4. RESUELTO (Ramiro): un solo perfil Administrador que crea otros perfiles. ~~Perfiles concretos de usuarios** (dueño, encargadas): sin definir; el modelo los admite.
5. **Aprobar el paquete** (casos de uso, descripciones, estados, clases, ER) y quién lo incorpora al documento (hilo de edición, con índice).

## 3. Falta modelar (según el plan y Lardent; Diseño, Etapa 5)
- **Fila 44: interfaz de usuario del gerente** (prototipo/bocetos). Falta; depende de la decisión 3 para la fila 45.
- **Solución conceptual y factibilidad** (D48: van en Diseño). No hecha. Incluye factibilidad técnica, económica y operativa y la validación de la propuesta (fila 36).
- **Requisitos funcionales y no funcionales** formales. Hoy el documento tiene un "borrador inicial" con solo el módulo de camas. Los funcionales salen de los 40 casos; los no funcionales (mantenibilidad, Pr. 7; volúmenes de E3 P17; permisos por módulo) hay que redactarlos.
- **Arquitectura y tecnologías justificadas** (el Anexo de nomenclatura quedó como borrador aparte, D63).
- **Excepciones y flujos alternativos** de las descripciones de casos de uso, y atributos detallados (tipos, obligatoriedad) del ER: diseño detallado.
- Opcional, a decidir: diagramas de secuencia de los casos críticos (cuota, pago, anulación).

## 4. Cobertura confirmada
Plan filas 38-43 (casos de uso, diagrama, descripciones, estado, clases, ER): hechas en borrador. Los 8 problemas del Diagnóstico y los 7 procedimientos tienen casos asociados (Pr. 7 es requisito no funcional).

## 5. Actualización 28/10 19:30
Por decisión de Ramiro, lo relevado por el equipo en la visita de la Entrevista Nº 2 se incorpora al Relevamiento. Revisado ese material, entran 3 casos nuevos (CU40 aplicar cobranza, CU41 crédito/débito manual, CU42 comprobante) y CU19 pasa a ser la cobranza; hay 42 casos y 18 entidades (nueva payment_applications). Quedan fuera depósito bancario (es el depósito de cheques de terceros; módulo no usado), servicios vinculados (0 registros) y préstamos (sin formulario visible, pendiente). Se debe aplicar al documento oficial la sección "Relevamiento del sistema actual (Entrevista Nº 2)" (Borrador-seccion-Relevamiento-sistema-actual.md, ahora activo); cada caso cita esa fuente.
