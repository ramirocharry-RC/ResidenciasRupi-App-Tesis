# CLAUDE.md
Las instrucciones para agentes viven en AGENTS.md (una sola fuente de verdad). Leelo primero.

Flujo SDD para cada historia: 1) leer docs/glosario.md, docs/definition-of-done.md y la spec de la historia; 2) escribir los tests del plan (docs/testing) y verlos fallar (rojo); 3) implementar lo mínimo; 4) correr `bash scripts/check-rules.sh` y los tests; 5) NO dar por terminado sin la evidencia de la sección "Antes de decir terminado" de AGENTS.md; 6) cambios por rama y Pull Request, nunca directo a main, y solo con permiso de Ramiro.
