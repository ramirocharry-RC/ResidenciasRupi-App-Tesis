# BORRADOR – Diagramas de estados con guardas (versión 2)
Grupo 23 · Residencias Rupi · 12/12/2026 · Borrador. Los 6 diagramas de estados del PDF vigente NO se tocan; estos son versiones nuevas que agregan guardas y eventos.
**Concepto (Bono):** un diagrama de estados muestra el ciclo de vida de UN objeto. Cada flecha es un evento; la **guarda** entre corchetes es la condición que debe cumplirse para que la transición ocurra. Pisos de Bono: evento en cada transición, sin guardas que se solapen, estado distinto de actividad, y al menos 5 estados cuando el objeto los tiene.
**Hallazgo (honesto):** ningún objeto de Rupi llega a 5 estados con lo relevado (el máximo es 4: cama). Para no inventar, se agregan solo estados derivados del diccionario (por ejemplo "Con saldo" de la cuota, que sale de payment_applications) y se rotulan como derivados. Lo que no figura en el documento queda "pendiente de decidir".

| Objeto | Imagen | Estados | Guardas clave | Pendiente |
|---|---|---|---|---|
| Residente | diagramas/est-05-residente.png | Con reserva, Activo, Inactivo | cama libre; cama reservada para el mismo residente; baja confirmada | — |
| Cama | diagramas/est-06-cama.png | Libre, Reservada, Ocupada, Inactiva | sin asignación vigente; residente = el de la reserva | cancelar reserva (no figura) |
| Cuota | diagramas/est-07-cuota.png | Pendiente, Con saldo (derivado), Pagada | aplicado = importe; 0 < aplicado < importe | el diccionario guarda solo pendiente/pagada |
| Movimiento de caja | diagramas/est-08-movimiento-de-caja.png | Registrado, Editado, Anulado | no anulado para editar; confirmación para anular | — |
| Impuesto o servicio (período) | diagramas/est-09-impuesto-servicio.png | Cargado, Pagado | período no repetido; unidad de gestión definida | pago parcial (no figura) |
| Residencia | diagramas/est-10-residencia.png | Activa, Inactiva | confirmación | reactivar (no figura) |
| Usuario (nuevo) | diagramas/est-11-usuario.png | Sin permisos, Con permisos | user_name único | inactivar usuario (sin CU) |

Los estados se guardan en el diccionario así: residents.is_active, beds.is_active, monthly_fees.status, cash_movements.is_voided, business_units.is_active. Los demás (Con reserva, Reservada, Ocupada, Con saldo, Editado) son derivados de otras tablas y no se almacenan.
