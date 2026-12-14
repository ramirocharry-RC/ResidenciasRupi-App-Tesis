# ADR-009: OpenAPI con Swashbuckle.AspNetCore 10.3.1

- **Estado:** Aceptado (Deducido)
- **Contexto:** La API publica su contrato en `/openapi/v1.json` (solo fuera de Producción) para pruebas de contrato y fuzzing. `Microsoft.AspNetCore.OpenApi` generaba código que contaba como cobertura y la hacía caer al 1 %.
- **Decisión:** Usar `Swashbuckle.AspNetCore` 10.3.1, versión fija.
- **Consecuencias:** La cobertura se mantiene (97 %, mínimo 80). El contrato queda cubierto por un test. Actualizar la versión exige correr toda la suite.
