import { Injectable, inject, signal } from '@angular/core';
import { AuthService } from './auth.service';

/** Residencia o kiosco tal como lo devuelve GET /api/business-units. */
export interface Unidad { id: number; name: string; unitType: string; isActive: boolean; }
/** Error de un campo devuelto por el backend (400): `campo` es el nombre del JSON del pedido. */
export interface ErrorCampo { campo: string; mensaje: string; }
export interface ResultadoAccion { ok: boolean; estado: number; mensaje: string; errores: ErrorCampo[]; }

/** Tipos válidos de unidad de negocio (restricción ck_unit_type de schema.sql). */
export const TIPOS_UNIDAD = ['residencia', 'kiosco'];

/** Pedidos de la pantalla P-10 Residencias (HU12a, HU12b) a `/api/business-units`. */
@Injectable({ providedIn: 'root' })
export class ResidenciasService {
  private readonly auth = inject(AuthService);
  /** Hay un alta o una inactivación en curso: los botones se deshabilitan y un segundo clic no envía nada. */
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

  /** Lista para la pantalla: solo activas, o también las inactivas. Si falla, cartel rojo y lista vacía. */
  async listar(incluirInactivas: boolean): Promise<Unidad[]> {
    const r = await this.llamar('GET', incluirInactivas ? '/api/business-units?incluirInactivas=true' : '/api/business-units');
    if (!r.ok || !Array.isArray(r.datos)) {
      this.auth.mostrar({ tipo: 'error', texto: r.datos?.mensaje ?? 'No se pudieron cargar las residencias' });
      return [];
    }
    return r.datos as Unidad[];
  }

  /** HU12a: alta. Muestra el cartel con el `mensaje` del backend (verde si se creó, rojo si no). */
  crear(name: string, unitType: string): Promise<ResultadoAccion> {
    return this.unaSola(async () => {
      const r = await this.llamar('POST', '/api/business-units', { name, unitType });
      const mensaje = r.datos?.mensaje ?? (r.ok ? 'Se creó la unidad' : 'No se pudo crear la residencia o kiosco');
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: mensaje });
      return { ok: r.ok, estado: r.estado, mensaje, errores: Array.isArray(r.datos?.errores) ? r.datos.errores : [] };
    });
  }

  /** HU12b: inactivar. Con residentes activos el backend responde 409 y su mensaje dice cuántos. */
  inactivar(id: number): Promise<ResultadoAccion> {
    return this.unaSola(async () => {
      const r = await this.llamar('POST', `/api/business-units/${id}/deactivate`);
      const mensaje = r.datos?.mensaje ?? (r.ok ? 'Se inactivó la unidad' : 'No se pudo inactivar');
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: mensaje });
      return { ok: r.ok, estado: r.estado, mensaje, errores: [] };
    });
  }
}
