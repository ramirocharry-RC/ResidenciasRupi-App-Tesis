# BORRADOR – Modelado con la técnica de Bono · Paso 1: Diagrama de contexto
Grupo 23 – Residencias Rupi · 06/12/2026 · NO va al documento oficial hasta que Ramiro lo apruebe.

Técnica (Ej. 01 y clase C11 del profesor Bono): el sistema como caja negra en el centro; alrededor los actores primarios (inician la acción) y secundarios (se consultan o notifican: sistemas o dispositivos externos); una flecha por flujo, rotulada «verbo + sustantivo»; sin actores genéricos como «Usuario». Listo cuando: ≥3 actores, cada uno con rol claro, flechas con tipo de interacción.
Orden de los 5 pasos de Bono: 1 Contexto → 2 Dominio → 3 SSD → 4 Estados → 5 Triángulo de Larman (validación cruzada). Hoy estamos en el 1.

## 1. Sistema
**Sistema de gestión de Residencias Rupi** (caja negra).

## 2. Actores (tomados del Borrador v3 de actores y casos de uso, que ya cita solo fuentes del documento)
| Actor | Tipo | Rol |
|---|---|---|
| Administrador | Primario | Acceso total; crea usuarios y asigna permisos por módulo. Hoy lo ejerce el administrador de Rupi (E2 P21: solo el administrador usa el sistema). |
| Usuario con permisos | Primario | Creado por el Administrador; accede solo a los módulos que se le asignen (ver / modificar). Hoy no existe en la práctica; viene del alcance ampliado. |
| Excel (archivo exportado) | Secundario | Recibe el listado de ingresos y egresos exportado (CU35). |
| Impresora de comprobantes | Secundario | Recibe el comprobante del movimiento de caja (CU42). |

Residentes y encargadas **no** son actores (no usan el sistema).

## 3. Flujos (una flecha por flujo, verbo + sustantivo)
**Administrador / Usuario con permisos → Sistema** (el Usuario solo en los módulos asignados)
1. inicia sesión (CU01)
2. crea usuario y asigna permisos por módulo (CU02-03, solo Administrador)
3. gestiona unidad de negocio y residencia (CU04-05)
4. gestiona habitación y cama (CU06)
5. registra reserva de cama (CU08)
6. registra alta, modificación y baja del residente (CU11-14)
7. genera cuota y carga conceptos (CU16-18)
8. registra cobranza, descuento e interés manual y crédito o débito (CU19-20, 40-41)
9. actualiza cuota individual o en bloque (CU21-22)
10. registra, edita y anula movimiento de caja (CU24-26)
11. carga impuesto o servicio y registra su pago (CU28-30)
12. gestiona ficha de empleado (CU37)
13. define operaciones, grupos, monedas y menús (CU38-39)
14. solicita consulta o informe (CU07, 09-10, 15, 23, 27, 31-36)

**Sistema → Administrador / Usuario con permisos**
15. muestra camas, ocupación y reservas
16. muestra cuenta corriente del residente
17. muestra cuadro de deuda, cuadro mensual, listados y resúmenes
18. muestra lista de impuestos y servicios para pagar e intereses pagados
19. informa error de validación o falta de permiso

**Sistema ↔ secundarios**
20. Sistema → Excel: exporta listado de ingresos y egresos (CU35)
21. Sistema → Impresora: imprime comprobante de caja (CU42)

## 4. Diagrama (Mermaid; se renderiza en GitHub/Azure)
```mermaid
flowchart LR
  ADM([Administrador]) -->|"inicia sesión · gestiona usuarios y permisos · registra residentes, cobranzas, caja, impuestos y servicios · consulta"| SIS[["Sistema de gestión\nResidencias Rupi"]]
  USR([Usuario con permisos]) -->|"opera solo los módulos asignados (ver / modificar)"| SIS
  SIS -->|"muestra camas, ocupación, cuenta corriente, cuadros e informes"| ADM
  SIS -->|"muestra la información de los módulos asignados"| USR
  SIS -->|"exporta listado de ingresos y egresos"| XLS[/Excel/]
  SIS -->|"imprime comprobante de caja"| IMP[/Impresora/]
```

## 5. Pendientes y puntos a validar (no los resuelvo en silencio)
1. **Excel e impresora**: figuran en el documento solo como funciones (exportar a Excel; imprimir comprobante), no como «sistemas externos». ¿Los dibujamos como actores secundarios o los dejamos como funciones del sistema y el contexto queda solo con los dos actores primarios? (Bono pide ≥3 actores; con dos primarios + estos dos se cumple.)
2. **Bancos / cuentas bancarias**: hoy las transferencias se cargan a mano; no hay interfaz con el banco documentada. No se dibuja. Pendiente de confirmar si el alcance ampliado prevé alguna integración (no se inventa).
3. **el administrador de Rupi / encargadas / mantenimiento**: no son actores del sistema (decisión del 28/10); se mantiene.
4. Nombres: «Administrador» y «Usuario con permisos» son los del Borrador v3; mantener estos nombres en todos los pasos (Bono penaliza nombres distintos entre artefactos).

## 6. Lo que sigue (Paso 2: Modelo de dominio)
Subrayar sustantivos del documento, filtrar (sin UI ni técnicos, consolidar sinónimos), 6–8 conceptos mínimo con atributos del negocio y multiplicidad en todas las asociaciones. Ya hay un borrador de clases y entidad-relación para contrastar.
