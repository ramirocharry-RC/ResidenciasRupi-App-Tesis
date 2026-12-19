import { Component, computed, inject, signal } from '@angular/core';
import { ErrorStateMatcher } from '@angular/material/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';

interface CuotaConSaldo { id: number; concept: string; period: string; dueDate: string; amount: number; applied: number; balance: number; }
interface Contexto { cashMovementId: number; residentId: number; residentName: string; amount: number; applied: number; remaining: number; fees: CuotaConSaldo[]; }
interface RespuestaApi { ok: boolean; estado?: number; vencida?: boolean; datos: { mensaje?: string }; }

const pesos = (n: number) => `$ ${n.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
const IMPORTE = /^\d{1,10}([.,]\d{1,2})?$/;
const aNumero = (v: string) => Number(v.trim().replace(',', '.'));
/** «aaaa-mm-dd» a «dd/mm/aaaa». */
const aFecha = (iso: string) => iso.split('-').reverse().join('/');

/** Motivo por el que un importe escrito no sirve, o null si sirve (mayor a 0, hasta 2 decimales y 10 enteros, como el servidor). */
function motivoImporte(v: string): string | null {
  const t = v.trim();
  if (/^-\s*\d+([.,]\d+)?$/.test(t)) return 'El importe debe ser mayor a 0';
  if (!/^[\d.,]+$/.test(t) || (t.match(/[.,]/g) ?? []).length > 1) return 'Ingresá solo números, con coma o punto para los decimales (ej. 200,50)';
  if (/[.,]\d{3,}$/.test(t)) return 'El importe admite hasta 2 decimales';
  if (!IMPORTE.test(t)) return 'El importe no puede superar 9.999.999.999,99';
  return aNumero(t) > 0 ? null : 'El importe debe ser mayor a 0';
}

/**
 * Aplicar una cobranza a cuotas (HU07b2, CU40). Ruta /cuotas/aplicar/:id (id = movimiento de la cobranza; cuotas, modificar).
 * Muestra el SALDO de cada cuota (importe menos lo aplicado) y lo que queda por aplicar de la cobranza; la persona elige cuotas e importes (no aplica sola).
 * El servidor vuelve a validar todo y aplica como mucho el saldo de cada cuota.
 */
@Component({
  selector: 'app-aplicar-cobranza',
  standalone: false,
  providers: [{ provide: ErrorStateMatcher, useValue: { isErrorState: () => false } }],
  template: `
    <mat-card class="aplicar">
      <mat-card-header><mat-card-title>Aplicar cobranza a cuotas</mat-card-title></mat-card-header>
      <mat-card-content>
        @if (cargando()) {
          <p>Cargando…</p>
        } @else if (errorCarga(); as e) {
          <p class="error" role="alert">{{ e }}</p>
          <a mat-button routerLink="/cuotas">Volver a Cuotas</a>
        } @else if (contexto(); as c) {
          <h3>{{ c.residentName }}</h3>
          <p>Cobranza {{ pesos(c.amount) }}@if (c.applied > 0) { · ya aplicado {{ pesos(c.applied) }} }</p>
          @if (!puedeModificar()) {
            <p>No tenés permiso para aplicar cobranzas.</p>
          } @else if (c.remaining <= 0) {
            <p>La cobranza ya está aplicada por completo.</p>
            <a mat-button routerLink="/cuotas">Volver a Cuotas</a>
          } @else if (c.fees.length === 0) {
            <p>El residente no tiene cuotas pendientes con saldo: la cobranza queda a su favor.</p>
            <a mat-button routerLink="/cuotas">Volver a Cuotas</a>
          } @else {
            <p class="restante">Por aplicar {{ pesos(porAplicar()) }}</p>
            @if (excedido(); as m) { <p class="error" role="alert">{{ m }}</p> }
            <ul class="cuotas">
              @for (f of c.fees; track f.id) {
                <li [attr.data-fila]="f.id">
                  <div><strong>{{ f.concept }}</strong> · vence {{ aFecha(f.dueDate) }}</div>
                  <div class="importes">Importe {{ pesos(f.amount) }} · Saldo {{ pesos(f.balance) }}</div>
                  <mat-form-field appearance="outline" subscriptSizing="dynamic">
                    <mat-label>Importe a aplicar</mat-label>
                    <input matInput [attr.data-cuota]="f.id" inputmode="decimal" maxlength="16" [value]="valores()[f.id] ?? ''" (input)="escribir(f.id, $any($event.target).value)" />
                    @if (motivo(f.id); as m) { <mat-error>{{ m }}</mat-error> }
                  </mat-form-field>
                  @if (motivo(f.id); as m) { <p class="error" role="alert">{{ m }}</p> }
                  @else if (supera(f)) { <p class="aviso">Se aplicará solo el saldo de la cuota ({{ pesos(f.balance) }})</p> }
                </li>
              }
            </ul>
            <div class="acciones">
              <button mat-flat-button color="primary" type="button" (click)="aplicar()" [disabled]="!puedeAplicar() || enviando()">Aplicar</button>
              <a mat-button routerLink="/cuotas">Dejar sin aplicar</a>
            </div>
          }
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .cuotas { list-style: none; padding: 0; display: flex; flex-direction: column; gap: 12px; max-width: 420px; }
    .importes { color: #555; margin-bottom: 12px; }
    .acciones { display: flex; gap: 8px; flex-wrap: wrap; margin-top: 8px; }
    .error { color: #b00020; }
    .aviso { color: #8a6d00; }
    .restante { font-weight: 600; }
  `,
})
export class AplicarCobranza {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly ruta = inject(ActivatedRoute);
  private readonly movimientoId = Number(this.ruta.snapshot.paramMap.get('id'));

  readonly pesos = pesos;
  readonly aFecha = aFecha;
  readonly contexto = signal<Contexto | null>(null);
  readonly errorCarga = signal<string | null>(null);
  readonly cargando = signal(true);
  readonly enviando = signal(false);
  /** Lo escrito en cada cuota (por id). */
  readonly valores = signal<Record<number, string>>({});

  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'cuotas' && m.canModify));
  });
  private readonly escritos = computed(() => Object.entries(this.valores()).filter(([, v]) => v.trim() !== '').map(([id, v]) => ({ id: Number(id), texto: v })));
  /** Lo que se aplicará de verdad: de cada cuota, como mucho su saldo (el servidor hace lo mismo). */
  private readonly suma = computed(() => {
    const saldos = new Map((this.contexto()?.fees ?? []).map((f) => [f.id, f.balance]));
    return this.escritos().reduce((s, e) => s + (motivoImporte(e.texto) ? 0 : Math.min(aNumero(e.texto), saldos.get(e.id) ?? 0)), 0);
  });
  readonly porAplicar = computed(() => Math.max(0, Math.round(((this.contexto()?.remaining ?? 0) - this.suma()) * 100) / 100));
  /** El servidor compara lo PEDIDO (la suma de lo escrito) con lo que le queda a la cobranza, antes de acotar cada cuota a su saldo. */
  readonly excedido = computed(() => {
    const restante = this.contexto()?.remaining ?? 0;
    const s = Math.round(this.escritos().reduce((t, e) => t + (motivoImporte(e.texto) ? 0 : aNumero(e.texto)), 0) * 100) / 100;
    return s > restante ? `Los importes suman ${pesos(s)} y a la cobranza le quedan ${pesos(restante)} por aplicar` : null;
  });
  readonly puedeAplicar = computed(() => this.escritos().length > 0 && this.escritos().every((e) => !motivoImporte(e.texto)) && !this.excedido());

  constructor() { void this.cargar(); }

  motivo(id: number): string | null {
    const v = this.valores()[id];
    return v === undefined || v.trim() === '' ? null : motivoImporte(v);
  }

  supera(f: CuotaConSaldo): boolean {
    const v = this.valores()[f.id];
    return v !== undefined && v.trim() !== '' && !motivoImporte(v) && aNumero(v) > f.balance;
  }

  escribir(id: number, valor: string) { this.valores.update((v) => ({ ...v, [id]: valor })); }

  private async cargar() {
    if (!/^[1-9]\d{0,8}$/.test(this.ruta.snapshot.paramMap.get('id') ?? '')) { this.cargando.set(false); this.errorCarga.set('La cobranza no existe'); return; }
    const r = await this.auth.llamar('GET', `/api/collections/${this.movimientoId}/apply`) as unknown as RespuestaApi & { datos: Contexto & { mensaje?: string } };
    if (r.vencida) return;
    this.cargando.set(false);
    if (!r.ok) { this.errorCarga.set(r.datos.mensaje ?? 'No se pudo cargar la cobranza'); return; }
    this.errorCarga.set(null);
    this.contexto.set(r.datos);
  }

  async aplicar() {
    if (!this.puedeAplicar() || this.enviando()) return;
    this.enviando.set(true);
    try {
      const applications = this.escritos().map((e) => ({ monthlyFeeId: e.id, amount: aNumero(e.texto) }));
      const r = await this.auth.llamar('POST', `/api/collections/${this.movimientoId}/apply`, { applications }) as RespuestaApi;
      if (r.vencida) return;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo aplicar la cobranza' });
      if (r.ok) { await this.router.navigateByUrl('/cuotas'); return; }
      // Otra persona pudo haber cambiado las cuotas o la cobranza: se vuelve a pedir para mostrar los saldos vigentes.
      if (r.estado === 409) await this.cargar();
    } finally {
      this.enviando.set(false);
    }
  }
}
