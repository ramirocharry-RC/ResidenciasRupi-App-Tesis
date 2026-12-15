### HU06c · Lista y búsqueda de residentes

| Campo | Valor |
|---|---|
| Épica | E2 Residentes y reservas |
| Spec | [Spec-E2-Residentes-y-reservas.md, sección HU06c](../specs/Spec-E2-Residentes-y-reservas.md) |
| Módulo / permiso | `residentes` · ver |
| Estado | Parte A (CA1, CA3, CA4: lista y búsqueda) implementada con tests en verde. Pendiente: observaciones (CA5) y su aparición en el cuadro de deuda (CA2, depende de HU03). |

**1. Historia.** Como Administrador (o usuario con permiso de ver Residentes) quiero buscar residentes por nombre, apellido o documento y ver su cama actual y su estado para encontrar a cada persona sin recorrer toda la lista.

**Criterios de aceptación** (de la spec, sin cambios)
- CA1 [normal]: Dado un texto, cuando se busca, entonces se filtran los residentes.
- CA2 [normal]: Dadas observaciones del residente, cuando se consulta el cuadro de deuda, entonces aparecen (pendiente: depende de HU03).
- CA3 [borde]: Dada una búsqueda sin resultados, cuando se ejecuta, entonces se informa.
- CA4 [error]: Dado un usuario sin permiso 'ver' en Residentes, cuando busca, entonces se rechaza.
- CA5 [normal, agregado]: Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel y se guarda un registro en el historial (pendiente: observaciones).

**2. Alcance de esta parte.** `GET /api/residents?buscar=&pagina=&tamano=`: 20 por página (máximo 100), orden apellido, nombre, id. Cada fila trae `id, firstName, lastName, documentNumber, phone, isActive, unitName, roomNumber, bedNumber`; la cama es la asignación vigente (sin fecha de fin), nula si no la tiene. La búsqueda ignora mayúsculas, toma "nombre apellido" o "apellido nombre" y el documento con o sin puntos y guiones. Los comodines `%` y `_` se toman como texto.

**3. Tests** (`ListaResidentesTests.cs`, 5, vistos en rojo antes del código)
- CA1: `HU06c_Busca_Texto_FiltranResidentes`, `HU06c_Lista_MuestraEstadoYCamaActual`
- CA3: `HU06c_Ejecuta_BusquedaSinResultados_DevuelveListaVaciaConTotalCero`
- CA4: `HU06c_Busca_UsuarioSinPermisoVer_Rechaza` (403 sin permiso, 401 sin sesión)
- Borde: `HU06c_Lista_PaginaYTamanoInvalidos_Dan400YElTamanoSeAcota`

Pantalla `/residentes` (`lista-residentes.spec.ts`, 7 tests, vistos en rojo antes del componente): columnas, buscador contra el servidor desde la página 1, mensajes "No hay residentes que coincidan con la búsqueda" y "No hay residentes cargados", paginación, botón «Alta de residente» solo con permiso de modificar, ruta y menú «Residentes».

**4. Navegación (D11).** Ruta `/residentes` con `guardaModulo('residentes', 'ver')`, módulo de carga diferida `ListaResidentesModule`, entrada «Residentes» en el menú con permiso de ver. Desde la lista se llega al alta (`/residentes/alta`).

**5. Límites (D12).** Buscador: máximo 100 caracteres (el backend corta en 100).
