import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { AuthService } from '../../core/auth.service';

interface Movimiento {
  date: string; kind: 'cargo' | 'pago'; origin?: string; concept: string; amount: number; balance: number;
  monthlyFeeId: number | null; entryId: number | null; cashMovementId: number | null;
  dueDate: string | null; status: string | null; conceptType: string | null;
}
interface Cuenta {
  residentId: number; residentName: string; isActive: boolean; charges: number; payments: number; balance: number;
  items: Movimiento[]; total: number; pagina: number; tamano: number;
}
interface RespuestaApi { ok: boolean; vencida?: boolean; datos: Partial<Cuenta> & { mensaje?: string }; }

const pesos = (n: number) => `$ ${Math.abs(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
const ORIGENES: Record<string, string> = { cuota: 'Cuota', cobranza: 'Cobranza', anulacion: 'Anulación', descuento: 'Descuento', interes: 'Interés' };
/** «aaaa-mm-dd» a «dd/mm/aaaa». */
const aFecha = (iso: string) => iso.split('-').reverse().join('/');

/**
 * Cuenta corriente de un residente (HU07c1, CU23). Ruta /cuotas/cuenta/:id (cuotas, ver).
 * Muestra cuotas y cargos, pagos y saldo, y cada movimiento con el saldo acumulado. Solo lectura: el saldo lo calcula el servidor (ADR-012).
 */
@Component({
  selector: 'app-cuenta-corriente',
  standalone: false,
  template: `
    <mat-card class="cuenta">
      <mat-card-header><mat-card-title>Cuenta corriente</mat-card-title></mat-card-header>
      <mat-card-content>
        @if (cargando()) {
          <p>Cargando…</p>
        } @else if (error(); as e) {
          <p class="error" role="alert">{{ e }}</p>
        } @else if (cuenta(); as c) {
          <h3>{{ c.residentName }}@if (!c.isActive) { <span class="baja"> · Dado de baja</span> }</h3>
          <p class="totales">
            <span>Cuotas y cargos {{ pesos(c.charges) }}</span> ·
            <span>Pagos {{ pesos(c.payments) }}</span> ·
            <strong>{{ saldo() }}</strong>
          </p>
          <table class="lista">
            <thead><tr><th>Fecha</th><th>Concepto</th><th>Importe</th><th>Saldo</th></tr></thead>
            <tbody>
              @for (m of c.items; track $index) {
                <tr>
                  <td data-label="Fecha">{{ aFecha(m.date) }}</td><td>{{ m.concept }}<small class="tipo">{{ tipo(m) }}</small></td>
                  <td data-label="Importe">{{ m.kind === 'pago' ? '- ' : '' }}{{ pesos(m.amount) }}</td><td data-label="Saldo">{{ m.balance < 0 ? '- ' : '' }}{{ pesos(m.balance) }}</td>
                </tr>
              }
            </tbody>
          </table>
          @if (c.items.length === 0) { <p>No hay movimientos.</p> }
          @if (paginas() > 1) {
            <div class="barra">
              <button mat-button type="button" [disabled]="pagina() <= 1" (click)="cargar(pagina() - 1)">Anterior</button>
              <span>Página {{ pagina() }} de {{ paginas() }} ({{ c.total }} en total)</span>
              <button mat-button type="button" [disabled]="pagina() >= paginas()" (click)="cargar(pagina() + 1)">Siguiente</button>
            </div>
          }
        }
        @if (puedeModificar()) { <a mat-button [routerLink]="['/cuotas/ajuste', idResidente]">Cargar descuento o interés</a> }
        <a mat-button routerLink="/cuotas">Volver a Cuotas</a>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .lista { width: 100%; margin: 12px 0; }
    .lista th, .lista td { text-align: left; padding: 4px 6px; vertical-align: top; }
    .lista td:nth-child(3), .lista td:nth-child(4), .lista th:nth-child(3), .lista th:nth-child(4) { text-align: right; white-space: nowrap; }
    .lista td:nth-child(2) { overflow-wrap: anywhere; }
    .tipo { display: block; color: #666; }
    /* Hasta 640 px cada movimiento es una tarjeta: fecha y concepto arriba, importe y saldo abajo con su rótulo, así ninguna cifra se corta (tester 19/12). */
    @media (max-width: 640px) {
      .lista thead { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }
      .lista, .lista tbody, .lista tr, .lista td { display: block; width: 100%; box-sizing: border-box; }
      .lista tr { border-bottom: 1px solid #ddd; padding: 6px 0; }
      .lista td, .lista td:nth-child(3), .lista td:nth-child(4) { text-align: left; white-space: normal; overflow-wrap: anywhere; padding: 1px 6px; }
      .lista td[data-label]::before { content: attr(data-label) ': '; font-weight: 600; }
    }
    .error { color: #b00020; }
    .baja { color: #666; font-weight: normal; }
    .barra { display: flex; gap: 12px; align-items: center; flex-wrap: wrap; }
  `,
})
export class CuentaCorriente implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly idTexto = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';
  private readonly id = Number(this.idTexto);

  readonly cuenta = signal<Cuenta | null>(null);
  readonly idResidente = this.id;
  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'cuotas' && m.canModify));
  });
  readonly cargando = signal(true);
  readonly error = signal<string | null>(null);
  readonly pagina = signal(1);
  readonly paginas = computed(() => { const c = this.cuenta(); return c ? Math.max(1, Math.ceil(c.total / c.tamano)) : 1; });
  readonly saldo = computed(() => {
    const b = this.cuenta()?.balance ?? 0;
    return b > 0 ? `Debe ${pesos(b)}` : b < 0 ? `A favor ${pesos(b)}` : 'Saldo $ 0,00 (al día)';
  });
  private pedido = 0;

  pesos = pesos;
  aFecha = aFecha;
  /** Rótulo del origen de la fila (cuota, cobranza, anulación, descuento o interés); sin origen, el del tipo. */
  tipo(m: Movimiento) {
    return ORIGENES[m.origin ?? ''] ?? (m.kind === 'pago' ? 'Pago' : m.monthlyFeeId !== null ? 'Cuota' : 'Cargo');
  }

  ngOnInit() {
    // Un id que no es un entero positivo no existe: se dice igual que en cobranza y no se pide nada al servidor.
    if (!/^[1-9]\d{0,8}$/.test(this.idTexto)) { this.cargando.set(false); this.error.set('El residente no existe'); return; }
    void this.cargar(1);
  }

  async cargar(pagina: number) {
    const mio = ++this.pedido;
    this.cargando.set(true);
    const r = await this.auth.llamar('GET', `/api/residents/${this.id}/account?pagina=${pagina}`) as unknown as RespuestaApi;
    if (mio !== this.pedido) return;
    this.cargando.set(false);
    if (!r.ok) {
      if (r.vencida) return;
      const m = r.datos.mensaje ?? 'No se pudo cargar la cuenta corriente';
      this.cuenta.set(null);
      this.error.set(m);
      this.auth.mostrar({ tipo: 'error', texto: m });
      return;
    }
    this.error.set(null);
    this.pagina.set(pagina);
    this.cuenta.set(r.datos as Cuenta);
  }
}
