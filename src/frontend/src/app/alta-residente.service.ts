import { Injectable, inject, signal } from '@angular/core';
import { AuthService } from './auth.service';
import { ResultadoAccion } from './residencias.service';

/** Cama libre tal como la devuelve GET /api/residents/available-beds (las ocupadas no vienen). */
export interface CamaLibre {
  id: number; numero: string; habitacionId: number; habitacion: string; tipoHabitacion: string; genero: string;
}
export interface CamasLibres { camas: CamaLibre[]; mensaje: string; }

/** Cuerpo de POST /api/residents (SSD 03). La cuota viaja como número con hasta 2 decimales; el backend la lee como decimal. */
export interface AltaResidentePedido {
  firstName: string; lastName: string; documentNumber: string | null; phone: string | null; email: string | null;
  monthlyFeeAmount: number; bedId: number; startDate: string;
}

/** Pedidos de la pantalla P-03 Alta de residente (HU06b) a `/api/residents`. */
@Injectable({ providedIn: 'root' })
export class AltaResidenteService {
  private readonly auth = inject(AuthService);
  /** Hay un alta en curso: el botón se deshabilita y un segundo clic no envía nada. */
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

  /** Camas libres de una residencia activa. Si falla, cartel rojo y lista vacía con el mensaje. */
  async camasLibres(unidadId: number): Promise<CamasLibres> {
    const r = await this.llamar('GET', `/api/residents/available-beds?unitId=${unidadId}`);
    if (!r.ok || !Array.isArray(r.datos?.camas)) {
      const mensaje = r.datos?.mensaje ?? 'No se pudieron cargar las camas libres';
      this.auth.mostrar({ tipo: 'error', texto: mensaje });
      return { camas: [], mensaje };
    }
    return { camas: r.datos.camas as CamaLibre[], mensaje: r.datos.mensaje ?? '' };
  }

  /** HU06b: alta. Una sola a la vez (doble clic) y cartel con el `mensaje` del backend (verde si se dio de alta, rojo si no). */
  async darDeAlta(pedido: AltaResidentePedido): Promise<ResultadoAccion> {
    if (this.ocupado()) return { ok: false, estado: 0, mensaje: '', errores: [] };
    this.ocupado.set(true);
    try {
      const r = await this.llamar('POST', '/api/residents', pedido);
      const mensaje = r.datos?.mensaje ?? (r.ok ? 'Se dio de alta al residente' : 'No se pudo dar de alta al residente');
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: mensaje });
      return { ok: r.ok, estado: r.estado, mensaje, errores: Array.isArray(r.datos?.errores) ? r.datos.errores : [] };
    } finally {
      this.ocupado.set(false);
    }
  }
}
