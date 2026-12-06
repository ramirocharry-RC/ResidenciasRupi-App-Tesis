Alcance: SDD, spec, historias y esta Definition of Done rigen desde la etapa de Diseño en adelante (Diseño e Implementación). Los sprints de Scrum se aplican en Implementación. Las etapas anteriores (Estudio preliminar a Diagnóstico) siguen la metodología clásica de Lardent y no usan estas listas.

# Definition of Ready y Definition of Done

## Ready (para entrar a un sprint)
Historia en formato Como/quiero/para; cumple INVEST; ≥3 criterios Dado/Cuando/Entonces con uno de error o borde; spec con `open_questions` resueltas o aceptadas; estimada; sin dependencia bloqueante; con caso de uso y fuente.

## Done (para cerrar una historia)
- Cada criterio de aceptación tiene al menos un test y todos pasan; los tests se escribieron antes que el código.
- Código revisado por otra persona vía Pull Request, con CI en verde.
- Sin warnings de build; migración de BD incluida si cambia el modelo.
- Reglas de AGENTS.md respetadas (dinero en `decimal`, nada se borra, permisos en backend).
- Decisiones tomadas al implementar anotadas en la historia (sección "Decisiones tomadas al implementar") y pendientes en "Trabajo diferido".
- Probado localmente con datos de prueba inventados.
- Demo en la Sprint Review.
