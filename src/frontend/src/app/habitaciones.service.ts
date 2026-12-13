import { Injectable, inject, signal } from '@angular/core';
import { AuthService } from './auth.service';
import { ErrorCampo, ResultadoAccion } from './residencias.service';

/** Ocupación de una residencia en un período (GET /api/beds/occupancy). */
export interface OcupacionResidencia { id: number; nombre: string; camas: number; ocupadas: number; porcentaje: number; }
/** Camas activas de una residencia agrupadas por género y tipo de habitación. */
export interface ResumenCamas { genero: string | null; tipoHabitacion: string; camas: number; libres: number; ocupadas: number; }
export interface CamaVista { id: number; numero: string; estado: 'libre' | 'ocupada'; }
export interface HabitacionVista { id: number; numero: string; tipoHabitacion: string; genero: string | null; camas: CamaVista[]; }
/** Disponibilidad de camas de una residencia (GET /api/beds/availability). */
export interface Disponibilidad {
  unidad: { id: number; nombre: string };
  vacio: boolean;
  mensaje: string | null;
  resumen: ResumenCamas[];
  habitaciones: HabitacionVista[];
}
/** Datos de la habitación que se envían al crearla o modificarla. */
export interface DatosHabitacion { number: string; roomType: string; gender: string | null; bedCount: number; }

/** Pedidos de la pantalla Habitaciones y camas (HU14a, HU14b) a `/api/rooms` y `/api/beds`. */
@Injectable({ providedIn: 'root' })
export class HabitacionesService {
  private readonly auth = inject(AuthService);
  /** Hay un alta, un cambio o una cama deshabilitándose: los botones se deshabilitan y un segundo clic no envía nada. */
  readonly ocupado = signal(false);

  private async llamar(metodo: string, url: string, cuerpo?: unknown) {
    const s = this.auth.sesion();
    try {
      const r = await fetch(url, {
        method: metodo,
        headers: { 'Content-Type': 'application/json', ...(s ? { Authorization: `Bearer ${s.token}` } : {}) },
        body: cuerpo === undefined ? undefined : JSON.stringify(cuerpo),
      });
      const datos = await r.json().catch(() => ({}));
      return { ok: r.ok, estado: r.status, datos };
    } catch {
      // Sin conexión o servidor caído: mensaje amable, nunca un error técnico.
      return { ok: false, estado: 0, datos: { mensaje: 'No se pudo conectar con el servidor. Probá de nuevo en unos minutos' } };
    }
  }

  /** Una sola acción que guarda a la vez (protege del doble clic). Si ya hay una en curso, no envía nada. */
  private async unaSola(accion: () => Promise<ResultadoAccion>): Promise<ResultadoAccion> {
    if (this.ocupado()) return { ok: false, estado: 0, mensaje: '', errores: [] };
    this.ocupado.set(true);
    try { return await accion(); } finally { this.ocupado.set(false); }
  }

  /** Acción que guarda: cartel verde o rojo con el `mensaje` del backend y los errores por campo (400). */
  private guardar(metodo: string, url: string, cuerpo: unknown, porDefecto: string): Promise<ResultadoAccion> {
    return this.unaSola(async () => {
      const r = await this.llamar(metodo, url, cuerpo);
      const mensaje: string = r.datos?.mensaje ?? (r.ok ? porDefecto : 'No se pudo guardar');
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: mensaje });
      const errores: ErrorCampo[] = Array.isArray(r.datos?.errores)
        ? r.datos.errores.filter((e: unknown): e is ErrorCampo => typeof e === 'object' && e !== null && 'campo' in e)
        : [];
      return { ok: r.ok, estado: r.estado, mensaje, errores };
    });
  }

  /** HU14b CA2: ocupación por residencia en el período. Si falla (por ejemplo 403), cartel rojo y lista vacía. */
  async ocupacion(desde: string, hasta: string): Promise<OcupacionResidencia[]> {
    const r = await this.llamar('GET', `/api/beds/occupancy?from=${desde}&to=${hasta}`);
    if (!r.ok || !Array.isArray(r.datos?.residencias)) {
      this.auth.mostrar({ tipo: 'error', texto: r.datos?.mensaje ?? 'No se pudo consultar la ocupación' });
      return [];
    }
    return r.datos.residencias as OcupacionResidencia[];
  }

  /** HU14b CA1 y CA3: camas de una residencia, libres u ocupadas, y su resumen por género y tipo. */
  async disponibilidad(unidadId: number): Promise<Disponibilidad | null> {
    const r = await this.llamar('GET', `/api/beds/availability?unitId=${unidadId}`);
    if (!r.ok || !r.datos?.unidad) {
      this.auth.mostrar({ tipo: 'error', texto: r.datos?.mensaje ?? 'No se pudieron cargar las camas' });
      return null;
    }
    return r.datos as Disponibilidad;
  }

  /** HU14a CA1: alta de una habitación con sus camas C1..Cn. */
  crear(businessUnitId: number, datos: DatosHabitacion): Promise<ResultadoAccion> {
    return this.guardar('POST', '/api/rooms', { businessUnitId, ...datos }, 'Se creó la habitación');
  }

  /** HU14a CA1, CA2, CA5, CA6: cambio de la habitación; si baja la cantidad, el backend deshabilita las últimas camas. */
  modificar(id: number, datos: DatosHabitacion): Promise<ResultadoAccion> {
    return this.guardar('PUT', `/api/rooms/${id}`, datos, 'Se modificó la habitación');
  }

  /** HU14a CA3: deshabilita una cama libre (no se borra; conserva su historial). */
  deshabilitarCama(id: number): Promise<ResultadoAccion> {
    return this.guardar('POST', `/api/beds/${id}/deactivate`, undefined, 'Se deshabilitó la cama');
  }
}
