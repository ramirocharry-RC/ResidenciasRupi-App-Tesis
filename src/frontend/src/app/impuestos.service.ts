import { Injectable, inject, signal } from '@angular/core';
import { AuthService } from './auth.service';

/** Impuesto o servicio tal como lo devuelve GET /api/tax-services. */
export interface ImpuestoServicio {
  id: number; businessUnitId: number; businessUnitName: string; name: string; serviceType: string; isActive: boolean;
}
/** Cargo pendiente de GET /api/charges/to-pay (fechas como 'AAAA-MM-DD'). */
export interface CargoParaPagar {
  id: number; taxServiceId: number; name: string; serviceType: string; businessUnitId: number; businessUnitName: string;
  period: string; dueDate: string; amount: number;
}
export interface MovimientoCuenta { chargeId: number; fecha: string; tipo: string; concepto: string; importe: number; saldo: number; }
/** Cuenta corriente de GET /api/tax-services/{id}/account: cargas, intereses y pagos con saldo acumulado. */
export interface CuentaCorriente {
  id: number; name: string; serviceType: string; businessUnitId: number; businessUnitName: string; isActive: boolean;
  saldo: number; movimientos: MovimientoCuenta[];
}
/** Unidad de gestión para el alta (GET /api/business-units). */
export interface UnidadGestion { id: number; name: string; }
export interface ErrorCampo { campo: string; mensaje: string; }
export interface ResultadoAccion {
  ok: boolean; estado: number; mensaje: string; errores: ErrorCampo[];
  /** HU09b CA3: importe cero sin confirmar (409): no se guardó nada y hay que preguntar. */
  requiereConfirmacion?: boolean;
}

/** Tipos válidos (restricción ck_service_type de schema.sql). */
export const TIPOS_SERVICIO = ['impuesto', 'servicio'];

/** Pedidos de la pantalla Impuestos y servicios (HU09a, HU09b, HU09d). HU09c (pago) no está incluida. */
@Injectable({ providedIn: 'root' })
export class ImpuestosService {
  private readonly auth = inject(AuthService);
  /** Hay un alta, una baja o una carga en curso: los botones se deshabilitan y un segundo clic no envía nada. */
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

  /** Consulta una lista; si falla muestra el cartel y devuelve el mensaje en `error` (con `datos` vacío). */
  private async consulta<T>(url: string, siFalla: string): Promise<{ datos: T[]; error: string }> {
    const r = await this.llamar('GET', url);
    if (!r.ok || !Array.isArray(r.datos)) {
      const error = r.datos?.mensaje ?? siFalla;
      this.auth.mostrar({ tipo: 'error', texto: error });
      return { datos: [], error };
    }
    return { datos: r.datos as T[], error: '' };
  }

  private async lista<T>(url: string, siFalla: string): Promise<T[]> {
    return (await this.consulta<T>(url, siFalla)).datos;
  }

  /** HU09a: impuestos y servicios activos. */
  listar(): Promise<ImpuestoServicio[]> {
    return this.lista('/api/tax-services', 'No se pudieron cargar los impuestos y servicios');
  }

  /**
   * HU09d CA1: cargos pendientes, ya ordenados por vencimiento por el backend. Si falla, `error` trae el mensaje
   * para mostrarlo en lugar de "No hay nada para pagar" (una lista vacía no es lo mismo que una que no cargó).
   */
  paraPagar(): Promise<{ datos: CargoParaPagar[]; error: string }> {
    return this.consulta('/api/charges/to-pay', 'No se pudo cargar la lista Para pagar');
  }

  /**
   * Unidades de gestión para el alta. Piden permiso "ver" en residencias: si no lo tiene, devuelve null
   * sin cartel y la pantalla usa las residencias de los impuestos ya cargados.
   */
  async unidades(): Promise<UnidadGestion[] | null> {
    const r = await this.llamar('GET', '/api/business-units');
    return r.ok && Array.isArray(r.datos) ? (r.datos as UnidadGestion[]) : null;
  }

  /** HU09d CA2 y CA3: cuenta corriente (sin movimientos, saldo cero). */
  async cuenta(id: number): Promise<CuentaCorriente | null> {
    const r = await this.llamar('GET', `/api/tax-services/${id}/account`);
    if (!r.ok) {
      this.auth.mostrar({ tipo: 'error', texto: r.datos?.mensaje ?? 'No se pudo abrir la cuenta corriente' });
      return null;
    }
    return r.datos as CuentaCorriente;
  }

  private resultado(r: { ok: boolean; estado: number; datos: any }, siOk: string, siFalla: string): ResultadoAccion {
    const mensaje = r.datos?.mensaje ?? (r.ok ? siOk : siFalla);
    this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: mensaje });
    return { ok: r.ok, estado: r.estado, mensaje, errores: Array.isArray(r.datos?.errores) ? r.datos.errores : [] };
  }

  /** HU09a: alta. Muestra el cartel con el `mensaje` del backend (verde si se agregó, rojo si no). */
  crear(businessUnitId: number, name: string, serviceType: string): Promise<ResultadoAccion> {
    return this.unaSola(async () => this.resultado(
      await this.llamar('POST', '/api/tax-services', { businessUnitId, name, serviceType }),
      'Se agregó el impuesto o servicio', 'No se pudo agregar el impuesto o servicio'));
  }

  /** HU09a: quitar (inactiva, no borra). Con movimientos el backend responde 409. */
  quitar(id: number): Promise<ResultadoAccion> {
    return this.unaSola(async () => this.resultado(
      await this.llamar('POST', `/api/tax-services/${id}/deactivate`), 'Se quitó el impuesto o servicio', 'No se pudo quitar'));
  }

  /**
   * HU09b: carga de un período. `period` es el primer día del mes ('AAAA-MM-01').
   * Importe cero sin confirmar: 409 con `requiereConfirmacion`; no es un error, así que no hay cartel rojo.
   */
  cargar(id: number, period: string, dueDate: string, amount: number, confirmarImporteCero: boolean): Promise<ResultadoAccion> {
    return this.unaSola(async () => {
      const r = await this.llamar('POST', `/api/tax-services/${id}/charges`, { period, dueDate, amount, confirmarImporteCero });
      if (r.estado === 409 && r.datos?.requiereConfirmacion) {
        return { ok: false, estado: 409, mensaje: r.datos.mensaje ?? 'El importe es cero. ¿Cargarlo igual?', errores: [],
          requiereConfirmacion: true };
      }
      return this.resultado(r, 'Se cargó el período', 'No se pudo cargar el período');
    });
  }
}
