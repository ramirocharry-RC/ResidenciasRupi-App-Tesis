### HU06c · Lista y búsqueda de residentes

| Campo | Valor |
|---|---|
| Épica | E2 Residentes y reservas |
| Spec | [Spec-E2-Residentes-y-reservas.md, sección HU06c](../specs/Spec-E2-Residentes-y-reservas.md) |
| Módulo / permiso | `residentes` · ver |
| Estado | Parte A (CA1, CA3, CA4: lista y búsqueda) en main (PR 74). Parte B (observaciones: CA2 en lo que depende de esta historia y CA5) implementada con tests en verde. Pendiente: que las observaciones con importe aparezcan en el cuadro de deuda (CA2, depende de HU03). |

**1. Historia.** Como Administrador (o usuario con permiso de ver Residentes) quiero buscar residentes por nombre, apellido o documento y ver su cama actual y su estado para encontrar a cada persona sin recorrer toda la lista.

**Criterios de aceptación** (de la spec, sin cambios)
- CA1 [normal]: Dado un texto, cuando se busca, entonces se filtran los residentes.
- CA2 [normal]: Dadas observaciones del residente, cuando se consulta el cuadro de deuda, entonces aparecen (pendiente: depende de HU03).
- CA3 [borde]: Dada una búsqueda sin resultados, cuando se ejecuta, entonces se informa.
- CA4 [error]: Dado un usuario sin permiso 'ver' en Residentes, cuando busca, entonces se rechaza.
- CA5 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel y se guarda un registro en el historial (pendiente: observaciones).

**2. Alcance de esta parte.** `GET /api/residents?buscar=&pagina=&tamano=`: 20 por página (máximo 100), orden apellido, nombre, id. Cada fila trae `id, firstName, lastName, documentNumber, phone, isActive, unitName, roomNumber, bedNumber`; la cama es la asignación vigente (sin fecha de fin), nula si no la tiene. La búsqueda ignora mayúsculas, toma "nombre apellido" o "apellido nombre" y el documento con o sin puntos y guiones. Los comodines `%` y `_` se toman como texto.

**2 bis. Parte B: observaciones.** `POST /api/residents/{id}/notes` (permiso modificar) con `noteDate`, `text`, `isDebtDetail` y `amount`, y `GET /api/residents/{id}/notes` (permiso ver, paginado, la más reciente primero). Reglas (Estimado donde no figura en el PDF): fecha obligatoria entre 01/01/2000 y 31/12/2100; texto obligatorio de hasta 500 caracteres; un detalle de deuda exige importe mayor a 0 con hasta 2 decimales (máximo numeric(12,2)); una observación común no lleva importe. Guarda la nota y su fila de `audit_log` (`{"antes":null,"despues":{...}}`) en una transacción y responde "Se registró la observación de Nombre Apellido". Pantalla: botón «Observaciones» en cada fila de `/residentes` abre un panel con las observaciones y, con permiso de modificar, el formulario. El residente nunca se borra y las observaciones tampoco (RNF03).

**3. Tests** (`ListaResidentesTests.cs`, 5, vistos en rojo antes del código)
- CA1: `HU06c_Busca_Texto_FiltranResidentes`, `HU06c_Lista_MuestraEstadoYCamaActual`
- CA3: `HU06c_Ejecuta_BusquedaSinResultados_DevuelveListaVaciaConTotalCero`
- CA4: `HU06c_Busca_UsuarioSinPermisoVer_Rechaza` (403 sin permiso, 401 sin sesión)
- Borde: `HU06c_Lista_PaginaYTamanoInvalidos_Dan400YElTamanoSeAcota`

Observaciones (`ObservacionesResidenteTests.cs`, 17, vistos en rojo antes): se guarda y se lista (más reciente primero, sin espacios de los bordes), detalle de deuda con importe, 11 campos inválidos con 400 por campo, texto de 500 y 501, residente inexistente 404, permisos (ver solo lee, sin permiso 403, sin sesión 401) y `audit_log` con usuario, fecha y detalle.

Pantalla `/residentes` (`lista-residentes.spec.ts`, 7 tests, vistos en rojo antes del componente): columnas, buscador contra el servidor desde la página 1, mensajes "No hay residentes que coincidan con la búsqueda" y "No hay residentes cargados", paginación, botón «Alta de residente» solo con permiso de modificar, ruta y menú «Residentes»; y 6 tests del panel de observaciones (lista, vacía, guardar con cartel y recarga, importe solo en deuda y con 2 decimales, error del backend sin perder lo escrito, solo ver sin formulario).

**4. Navegación (D11).** Ruta `/residentes` con `guardaModulo('residentes', 'ver')`, módulo de carga diferida `ListaResidentesModule`, entrada «Residentes» en el menú con permiso de ver. Desde la lista se llega al alta (`/residentes/alta`).

**5. Límites (D12).** Buscador: máximo 100 caracteres (el backend corta en 100).

## Búsqueda por documento (corrección 15/12)
La coincidencia por dígitos (documento con o sin puntos y guiones) solo se aplica si el texto buscado es numérico (dígitos, puntos, guiones o espacios). Un texto con letras, como «UiSin2», busca solo por nombre y apellido y no trae residentes por los dígitos que contiene. Tests: `Busca_TextoConLetrasYDigitos_NoTraeResidentesPorLosDigitos`, `Busca_TextoSoloNumerico_SigueEncontrandoPorDocumentoConOSinPuntos`.
