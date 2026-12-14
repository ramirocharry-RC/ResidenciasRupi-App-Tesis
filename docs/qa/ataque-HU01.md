# Lista de ataque y guion de demo · HU01 Acceso · QA (Murat) · 13/12/2026
Regla fija de QA (Ramiro 13/12): los profesores Villagra, Bono y Gramajo van a intentar romper el sistema, también con IA y buenos prompts. Cada historia lleva su lista de ataque convertida en tests.

## Resultado de la primera corrida (AtaqueProfesorTests.cs, 39 casos: 33 verdes, 6 rojos)
Los 6 rojos son defectos reales de producción, no de los tests. QA no los corrige: van al Dev en un PR aparte y después estos tests deben quedar verdes.
| # | Ataque | Hoy | Debería |
|---|---|---|---|
| 1 | Doble clic en "Crear usuario" (10 pedidos a la vez) | 500 en los repetidos (carrera contra el índice único) | uno 201 y el resto 409 |
| 2 | Doble clic en "Guardar permisos" (8 a la vez) | 500 en 7 de 8 | todos 200, una fila por módulo |
| 3 | Mismo módulo dos veces en un pedido de permisos | 500 | 400 |
| 4 | Cuerpo de permisos `[null]` | 500 | 400 |
| 5 | Nombre de usuario con carácter nulo (`a\0b`) | 500 | 400 |
| 6 | Nombre `ADMIN_TEST` cuando existe `admin_test` | se crea (201) | **decisión de Ramiro**: ¿mayúsculas y minúsculas son el mismo usuario? Recomiendo que sí (se confunde con el administrador); si no, cambiar el test |

Pasan: ids inexistentes, negativos o no numéricos; espacios y vacío; Unicode, HTML y emoji en nombres; contraseña de 1 MB (< 5 s); Authorization malformado; token por URL; métodos no previstos; inyección SQL; token falso, vencido, alg=none; fuerza bruta; mass-assignment.

## Lista de ataque (qué probar y dónde)
| Ataque de un profesor | Cobertura |
|---|---|
| Datos inválidos y extremos | API: AtaqueProfesorTests, SeguridadQaTests |
| F12 para saltear el frontend (llamar al API a mano, cambiar maxlength, habilitar el botón) | API: mismas reglas validadas en el servidor |
| Ids cambiados / URL sin permiso | API: 404, 401, 403 |
| Doble clic y concurrencia | API: defectos 1 y 2 |
| Sesión vencida / token manipulado | API: SeguridadQaTests |
| Botón Atrás, recarga a mitad de formulario, URL directa | **Falta Playwright** (no hay marco E2E en el repo ni navegador en este entorno) |
| Fuzzing automático (Schemathesis) y escaneo ZAP | **Falta**: el backend no publica OpenAPI y el CI no se toca sin pedido de Ramiro (ver abajo) |

## Guion de demo-ataque para Ramiro (3 minutos, defendible)
1. Entrá con usuario o clave mal: sale el mismo mensaje genérico. Decí: "no revela cuál falló" (seguridad, OWASP).
2. Hacelo 6 veces seguidas: aparece "Demasiados intentos, esperá un minuto". Es el límite de 5 por minuto contra fuerza bruta.
3. Con un usuario que solo puede "ver" Caja, en F12 copiá la llamada de modificar y reenviala: el servidor responde 403. Decí: "el permiso se valida en el servidor, no en la pantalla".
4. Esperá o editá el token en F12: 401. Decí: "el token está firmado; si lo tocan, no vale".
5. Escribí `' OR '1'='1` en el usuario: mismo mensaje genérico (consulta parametrizada por Entity Framework).
6. Si te preguntan por doble clic: "estamos corrigiendo la carrera del alta" (hasta que el defecto 1 esté resuelto, **no hagas doble clic en la demo**).
Concepto para tu final: esto es seguridad en profundidad: la interfaz ayuda al usuario, pero el servidor es quien decide.

## Plan de automatización (pendiente de aprobación)
- Schemathesis contra `/openapi/v1.json`: requiere que el Dev exponga OpenAPI en desarrollo (`AddOpenApi`/`MapOpenApi`). Pedido vía coordinador.
- OWASP ZAP baseline contra la app levantada en el CI: agrega un job a `.github/workflows/ci.yml`. Por la regla 3 de `docs/roles.md` nadie toca el CI sin pedido explícito de Ramiro: lo dejo propuesto.

## Ruta nueva: GET /api/usuarios (lista paginada, PR 29)

Pruebas en `ListadoUsuariosAtaqueTests.cs` (25 casos, todos verdes, sin defectos nuevos):
sin token 401 y usuario común 403 (aunque tenga permiso del módulo); `pagina` 0, negativa, texto, decimal,
fuera de rango, desbordada o con inyección SQL devuelve 400 con `mensaje`; `tamano` inválido 400; `tamano` extremo
se acota a 1..100; parámetros repetidos o ajenos no dan 500; página altísima devuelve lista vacía rápido;
páginas sin duplicados y ordenadas; la respuesta no contiene contraseña ni hash.
Nota: `pagina=` vacío se toma como ausente (comportamiento estándar de ASP.NET), usa el valor por defecto.
Demo para el profesor: `GET /api/usuarios?pagina=-1` y `?tamano=999999` desde F12 o Postman.
