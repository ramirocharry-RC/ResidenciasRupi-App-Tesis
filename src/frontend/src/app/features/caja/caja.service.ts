import { Injectable, inject, signal } from '@angular/core';
import { AuthService } from '../../core/auth.service';
import { ErrorCampo, Unidad } from '../residencias/residencias.service';

/** Operación de caja que se ofrece al registrar (GET /api/cash-operations/disponibles): trae el tipo de su grupo. */
export interface Operacion { id: number; cashOperationGroupId: number; groupName: string; name: string; isCash: boolean; isIncome: boolean; isActive: boolean; }
export interface Moneda { id: number; code: string; name: string; }
export interface CuentaBancaria { id: number; name: string; isActive: boolean; }
/** Cuerpo de POST y PUT /api/cash-movements. */
export interface DatosMovimiento {
  businessUnitId: number; cashOperationId: number; currencyId: number; movementDate: string; amount: number;
  bankAccountId: number | null; receiptNumber: string | null; paidTo: string | null; observations: string; residentId: number | null;
}
/** Comprobante de GET /api/cash-movements/{id}/receipt. */
export interface Comprobante {
  id: number; unidad: string; fecha: string; operacion: string; grupo: string; esIngreso: boolean; canal: string;
  cuentaBancaria: string | null; moneda: string; importe: number; importeQueSuma: number; anulado: boolean; anuladoEl: string | null;
  planilla: string | null; pagarA: string | null; concepto: string; residente: string | null;
}
/** Fila de GET /api/cash-movements (HU05). */
export interface FilaFlujo {
  id: number; date: string; unit: string; operation: string; group: string; isIncome: boolean; channel: string; bankAccount: string | null;
  currency: string; amount: number; countedAmount: number; isVoided: boolean; receiptNumber: string | null; paidTo: string | null; concept: string | null;
}
export interface TotalMoneda { currency: string; ingresos: number; egresos: number; neto: number; }
export interface FlujoRespuesta {
  items: FilaFlujo[]; total: number; pagina: number; tamano: number;
  ingresos: number | null; egresos: number | null; neto: number | null; totales: TotalMoneda[];
}
export interface Catalogos { unidades: Unidad[]; operaciones: Operacion[]; monedas: Moneda[]; cuentas: CuentaBancaria[]; }
export interface ResultadoCaja { ok: boolean; estado: number; id: number | null; mensaje: string; errores: ErrorCampo[]; }

/** Pedidos de la pantalla de Caja (HU04) a `/api/cash-movements` y los catálogos que usa (HU17). */
@Injectable({ providedIn: 'root' })
export class CajaService {
  private readonly auth = inject(AuthService);
  /** Hay un registro, una corrección o una anulación en curso: los botones se deshabilitan y un segundo clic no envía nada. */
  readonly ocupado = signal(false);

  private llamar(metodo: string, url: string, cuerpo?: unknown) {
    return this.auth.llamar(metodo, url, cuerpo);
  }

  /** Catálogos para elegir. Lo que falla muestra su cartel rojo y queda vacío. */
  async catalogos(): Promise<Catalogos> {
    const [u, o, m, c] = await Promise.all([
      this.llamar('GET', '/api/business-units?tamano=100'),
      this.llamar('GET', '/api/cash-operations/disponibles'),
      this.llamar('GET', '/api/currencies'),
      this.llamar('GET', '/api/bank-accounts/disponibles'),
    ]);
    const lista = <T>(r: typeof u, clave: string | null, error: string): T[] => {
      if (r.vencida) return [];
      const datos = clave === null ? r.datos : r.datos?.[clave];
      if (!r.ok || !Array.isArray(datos)) { this.auth.mostrar({ tipo: 'error', texto: r.datos?.mensaje ?? error }); return []; }
      return datos as T[];
    };
    return {
      unidades: lista<Unidad>(u, 'items', 'No se pudieron cargar las residencias'),
      operaciones: lista<Operacion>(o, null, 'No se pudieron cargar las operaciones'),
      monedas: lista<Moneda>(m, null, 'No se pudieron cargar las monedas'),
      cuentas: lista<CuentaBancaria>(c, null, 'No se pudieron cargar las cuentas bancarias'),
    };
  }

  /** Una sola acción que guarda a la vez (protege del doble clic). Muestra el cartel con el `mensaje` del backend. */
  private async unaSola(metodo: string, url: string, cuerpo: unknown, porDefecto: string): Promise<ResultadoCaja> {
    if (this.ocupado()) return { ok: false, estado: 0, id: null, mensaje: '', errores: [] };
    this.ocupado.set(true);
    try {
      const r = await this.llamar(metodo, url, cuerpo);
      if (r.vencida) return { ok: false, estado: r.estado, id: null, mensaje: '', errores: [] };
      const mensaje = r.datos?.mensaje ?? (r.ok ? 'Listo' : porDefecto);
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: mensaje });
      return { ok: r.ok, estado: r.estado, id: r.datos?.id ?? null, mensaje, errores: Array.isArray(r.datos?.errores) ? r.datos.errores : [] };
    } finally {
      this.ocupado.set(false);
    }
  }

  registrar(d: DatosMovimiento) { return this.unaSola('POST', '/api/cash-movements', d, 'No se pudo registrar el movimiento'); }
  corregir(id: number, d: DatosMovimiento) { return this.unaSola('PUT', `/api/cash-movements/${id}`, d, 'No se pudo corregir el movimiento'); }
  anular(id: number) { return this.unaSola('POST', `/api/cash-movements/${id}/void`, undefined, 'No se pudo anular el movimiento'); }

  async comprobante(id: number): Promise<Comprobante | null> {
    const r = await this.llamar('GET', `/api/cash-movements/${id}/receipt`);
    if (r.vencida) return null;
    if (!r.ok) { this.auth.mostrar({ tipo: 'error', texto: r.datos?.mensaje ?? 'No se pudo cargar el comprobante' }); return null; }
    return r.datos as Comprobante;
  }

  /** HU05: flujo de caja de un rango. Si falla, muestra el cartel rojo con el mensaje del backend y devuelve null. */
  async flujo(consulta: string): Promise<FlujoRespuesta | null> {
    const r = await this.llamar('GET', `/api/cash-movements?${consulta}`);
    if (r.vencida) return null;
    if (!r.ok || !Array.isArray(r.datos?.items)) { this.auth.mostrar({ tipo: 'error', texto: r.datos?.mensaje ?? 'No se pudo cargar el flujo de caja' }); return null; }
    return r.datos as FlujoRespuesta;
  }
}
