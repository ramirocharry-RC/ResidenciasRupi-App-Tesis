import { Injectable, inject, signal } from '@angular/core';
import { AuthService } from '../../core/auth.service';
import { ErrorCampo, ResultadoAccion, Unidad } from '../residencias/residencias.service';

/** Reserva tal como la devuelve GET /api/reservations (HU06a3). */
export interface Reserva {
  id: number; residenteId: number; residente: string; residenciaId: number; residencia: string;
  habitacion: string; camaId: number; cama: string; anio: number; fecha: string;
}
export interface ListaReservas { reservas: Reserva[]; mensaje: string; }
/** Cama libre para elegir en el formulario: etiqueta "Habitación-Cama" (por ejemplo H2-C4). */
export interface CamaLibre { id: number; etiqueta: string; }
/**
 * Lista para elegir: los datos, 'sin-permiso' (403: la pantalla pide los números a mano) o 'error'
 * (cualquier otro fallo: ya se mostró el cartel rojo y la pantalla no cambia de modo).
 */
export type ListaParaElegir<T> = T[] | 'sin-permiso' | 'error';

/** Año en curso en Córdoba (UTC-3, sin horario de verano), igual que el backend (ReservaService.Hoy). */
export const anioEnCurso = () => new Date(Date.now() - 3 * 3600_000).getUTCFullYear();

/**
 * Pedidos de la pantalla P-06 Reservas de camas (HU06a1, HU06a2, HU06a3) a `/api/reservations`, y las listas
 * para elegir: residencias (`/api/business-units`) y camas libres (`/api/beds/availability`).
 */
@Injectable({ providedIn: 'root' })
export class ReservasService {
  private readonly auth = inject(AuthService);
  /** Hay una reserva guardándose: el botón se deshabilita y un segundo clic no envía nada. */
  readonly ocupado = signal(false);

  /** Un solo punto de salida a la API: cookie HttpOnly, X-Rupi-Csrf y cierre de sesión ante un 401 (AuthService.llamar). */
  private llamar(metodo: string, url: string, cuerpo?: unknown) {
    return this.auth.llamar(metodo, url, cuerpo);
  }

  /** HU06a3: reservas filtradas por residencia y año (ambos opcionales). Si falla, cartel rojo y lista vacía. */
  async listar(unitId: number | null, year: number | null): Promise<ListaReservas> {
    const q = new URLSearchParams();
    if (unitId !== null) q.set('unitId', String(unitId));
    if (year !== null) q.set('year', String(year));
    q.set('tamano', '100'); // página más grande permitida (la paginación real con filtro en servidor va aparte)
    const r = await this.llamar('GET', `/api/reservations?${q}`);
    if (r.vencida) return { reservas: [], mensaje: '' };
    if (!r.ok || !Array.isArray(r.datos?.reservas)) {
      const mensaje = r.datos?.mensaje ?? 'No se pudieron cargar las reservas';
      this.auth.mostrar({ tipo: 'error', texto: mensaje });
      return { reservas: [], mensaje };
    }
    return { reservas: r.datos.reservas as Reserva[], mensaje: r.datos.mensaje ?? 'No hay reservas' };
  }

  /** Solo un 403 es "sin permiso" (sin cartel); cualquier otro fallo muestra el cartel rojo y devuelve 'error'. */
  private fallo(r: { estado: number; vencida?: boolean; datos: { mensaje?: string } | null }, porDefecto: string): 'sin-permiso' | 'error' {
    if (r.vencida) return 'error'; // la sesión ya se cerró: no se agrega otro cartel
    if (r.estado === 403) return 'sin-permiso';
    this.auth.mostrar({ tipo: 'error', texto: r.datos?.mensaje ?? porDefecto });
    return 'error';
  }

  /**
   * Residencias activas para el filtro y para elegir la cama. Necesita "ver" en residencias: sin ese permiso (403)
   * devuelve 'sin-permiso' y la pantalla pide los números a mano.
   */
  async residencias(): Promise<ListaParaElegir<Unidad>> {
    const r = await this.llamar('GET', '/api/business-units?tamano=100');
    if (!r.ok || !Array.isArray(r.datos?.items)) return this.fallo(r, 'No se pudieron cargar las residencias');
    return (r.datos.items as Unidad[]).filter((u) => u.unitType === 'residencia');
  }

  /** Camas libres de una residencia (HU14b). Necesita "ver" en habitaciones: sin ese permiso (403) devuelve 'sin-permiso'. */
  async camasLibres(unitId: number): Promise<ListaParaElegir<CamaLibre>> {
    const r = await this.llamar('GET', `/api/beds/availability?unitId=${unitId}`);
    if (!r.ok || !Array.isArray(r.datos?.habitaciones)) return this.fallo(r, 'No se pudieron cargar las camas libres');
    const habitaciones = r.datos.habitaciones as { numero: string; camas: { id: number; numero: string; estado: string }[] }[];
    return habitaciones.flatMap((h) => h.camas.filter((c) => c.estado === 'libre')
      .map((c) => ({ id: c.id, etiqueta: `${h.numero}-${c.numero}` })));
  }

  /** HU06a1 / HU06a2: registra la reserva (sin seña: la seña es un ingreso de caja, HU04). Cartel con el `mensaje` del backend. */
  async reservar(residentId: number, bedId: number, reservationYear: number): Promise<ResultadoAccion> {
    if (this.ocupado()) return { ok: false, estado: 0, mensaje: '', errores: [] };
    this.ocupado.set(true);
    try {
      const r = await this.llamar('POST', '/api/reservations', { residentId, bedId, reservationYear });
      if (r.vencida) return { ok: false, estado: r.estado, mensaje: '', errores: [] };
      const mensaje = r.datos?.mensaje ?? (r.ok ? 'Se registró la reserva' : 'No se pudo registrar la reserva');
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: mensaje });
      const errores: ErrorCampo[] = Array.isArray(r.datos?.errores) ? r.datos.errores : [];
      return { ok: r.ok, estado: r.estado, mensaje, errores };
    } finally {
      this.ocupado.set(false);
    }
  }
}
