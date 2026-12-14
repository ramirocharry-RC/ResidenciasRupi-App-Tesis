# ADR-007 – Frontend con NgModules (bootstrap clásico)
Estado: aceptado (Ramiro, 13/12/2026).
Contexto: Angular 22 genera componentes standalone por defecto. Ramiro conoce y debe poder defender la estructura con NgModules (AppModule en main.ts, componentes sin `standalone: true`), que es la que usó en su proyecto anterior.
Decisión: la aplicación arranca con `platformBrowser().bootstrapModule(AppModule)`. Hay un módulo por funcionalidad (`AccesoModule`, `UsuariosModule`; los próximos se agregan igual) y el módulo raíz `AppModule` los importa. Los componentes se declaran con `standalone: false`.
Alternativas: componentes standalone (lo que genera Angular hoy; menos código, pero Ramiro no lo domina); mezclar ambos (más confuso).
Consecuencias: un poco más de código repetido (un módulo por funcionalidad). NgModules sigue soportado por Angular 22. La UI será Angular Material (ADR aparte); no se usa Bootstrap CSS. Fuente: documentación de Angular sobre NgModules y bootstrap con `platformBrowser().bootstrapModule`.
