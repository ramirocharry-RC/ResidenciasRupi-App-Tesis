# ADR-008 – Biblioteca de interfaz: Angular Material
Estado: aceptado (Ramiro, 13/12/2026: "la UI es Angular Material").
Contexto: hace falta una biblioteca de componentes para formularios, tablas, diálogos de confirmación y el cartel de cada acción. Debe ser gratuita y compatible con Angular 22.
Decisión: Angular Material y CDK 22.3 con el tema prearmado `azure-blue` (se pasa al tema propio con el verde #D4E9D3 de la tesis cuando haya identidad visual). El cartel de acción realizada usa `MatSnackBar` (efímero: 5 segundos, también los errores). Se empieza por el inicio de sesión; usuarios y permisos y las pantallas siguientes se migran historia por historia.
Alternativas: Bootstrap CSS (no: Ramiro pidió Material y no se instala); PrimeNG y otras (más dependencias sin necesidad).
Consecuencias: componentes accesibles y consistentes, sin costo. Hay que mantener las versiones de Material y CDK iguales a la de Angular. El CSS global de formularios quedó acotado a `.tarjeta` para no chocar con Material.
Fuente: documentación de Angular Material (material.angular.dev).
