import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors } from '@angular/forms';
import { aIso, hoyEnCordoba } from '../../shared/fecha';
import { CajaService, CuentaBancaria, FlujoRespuesta } from './caja.service';

/** Rango de fechas: las dos obligatorias y desde no posterior a hasta (el backend vuelve a controlar). */
function rangoValido(g: AbstractControl): ValidationErrors | null {
  const desde = String(g.get('from')?.value ?? '');
  const hasta = String(g.get('to')?.value ?? '');
  if (!desde || !hasta) return { faltan: true };
  return desde > hasta ? { invertido: true } : null;
}

/**
 * Flujo de caja (HU05, CU27): movimientos de un rango de fechas, filtrables por canal (efectivo o banco) y cuenta bancaria, con ingresos,
 * egresos y neto de todo el filtro. Un movimiento anulado se muestra y suma 0. Módulo caja con "ver".
 */
@Component({
  selector: 'app-flujo-caja',
  standalone: false,
  template: `
    <mat-card class="flujo">
      <mat-card-header><mat-card-title>Flujo de caja</mat-card-title></mat-card-header>
      <mat-card-content>
        <form [formGroup]="form" class="barra" (ngSubmit)="verFlujo()">
          <rupi-fecha etiqueta="Desde *" formControlName="from" [error]="errorRango('from')" />
          <rupi-fecha etiqueta="Hasta *" formControlName="to" [error]="errorRango('to')" />
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>Canal</mat-label>
            <mat-select formControlName="channel" aria-label="Canal">
              <mat-option value="">Todos</mat-option>
              <mat-option value="efectivo">Efectivo</mat-option>
              <mat-option value="banco">Banco</mat-option>
            </mat-select>
          </mat-form-field>
          @if (form.controls.channel.value !== 'efectivo') {
            <mat-form-field appearance="outline" subscriptSizing="dynamic">
              <mat-label>Cuenta bancaria</mat-label>
              <mat-select formControlName="bankAccountId" aria-label="Cuenta bancaria">
                <mat-option [value]="null">Todas</mat-option>
                @for (c of cuentas(); track c.id) { <mat-option [value]="c.id">{{ c.name }}</mat-option> }
              </mat-select>
            </mat-form-field>
          }
          <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || cargando()">Ver flujo</button>
        </form>
        @if (errorRango('from'); as e) { <p class="error" role="alert">{{ e }}</p> }

        @if (datos(); as d) {
          <section class="totales" aria-label="Totales">
            @if (d.neto !== null) {
              <p><strong>Ingresos</strong> $ {{ pesos(d.ingresos ?? 0) }} · <strong>Egresos</strong> $ {{ pesos(d.egresos ?? 0) }} · <strong>Neto</strong> $ {{ pesos(d.neto) }}</p>
            } @else {
              @for (t of d.totales; track t.currency) {
                <p><strong>{{ t.currency }}</strong>: Ingresos {{ pesos(t.ingresos) }} · Egresos {{ pesos(t.egresos) }} · Neto {{ pesos(t.neto) }}</p>
              }
            }
          </section>
          @if (d.total === 0) {
            <p>No hay movimientos en ese rango con esos filtros.</p>
          } @else {
            <div class="tabla">
              <table class="lista">
                <thead><tr><th>Fecha</th><th>Unidad</th><th>Operación</th><th>Concepto</th><th>Canal</th><th>Importe</th></tr></thead>
                <tbody>
                  @for (m of d.items; track m.id) {
                    <tr>
                      <td>{{ fecha(m.date) }}</td>
                      <td>{{ m.unit }}</td>
                      <td>{{ m.operation }} ({{ m.isIncome ? 'ingreso' : 'egreso' }})</td>
                      <td>{{ m.concept }}</td>
                      <td>{{ m.channel === 'banco' ? 'Banco · ' + m.bankAccount : 'Efectivo' }}</td>
                      <td>{{ m.currency }} {{ pesos(m.amount) }} @if (m.isVoided) { <strong>(Anulado)</strong> }</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            @if (paginas() > 1) {
              <div class="barra paginas">
                <button mat-button type="button" [disabled]="pagina() <= 1 || cargando()" (click)="irA(pagina() - 1)">Anterior</button>
                <span>Página {{ pagina() }} de {{ paginas() }}</span>
                <button mat-button type="button" [disabled]="pagina() >= paginas() || cargando()" (click)="irA(pagina() + 1)">Siguiente</button>
              </div>
            }
          }
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .barra { display: flex; gap: 12px; align-items: center; flex-wrap: wrap; margin: 8px 0; }
    .error { color: #b00020; }
    .tabla { overflow-x: auto; }
    .lista { width: 100%; margin-top: 8px; }
  `,
})
export class FlujoCaja {
  private readonly caja = inject(CajaService);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly form = this.fb.group({
    from: this.fb.control(aIso(new Date(hoyEnCordoba().getFullYear(), hoyEnCordoba().getMonth(), 1))),
    to: this.fb.control(aIso(hoyEnCordoba())),
    channel: this.fb.control<'' | 'efectivo' | 'banco'>(''),
    bankAccountId: this.fb.control<number | null>(null),
  }, { validators: rangoValido });
  readonly cuentas = signal<CuentaBancaria[]>([]);
  readonly datos = signal<FlujoRespuesta | null>(null);
  readonly pagina = signal(1);
  readonly cargando = signal(false);
  readonly paginas = computed(() => { const d = this.datos(); return d ? Math.max(1, Math.ceil(d.total / d.tamano)) : 1; });
  private pedido = 0;
  /** Filtros con los que se pidió lo que se está mostrando (la página siguiente usa estos, no lo que se tecleó después). */
  private consultaVista = '';

  constructor() {
    void this.caja.catalogos().then((c) => this.cuentas.set(c.cuentas));
    // Una cuenta bancaria no se combina con el canal efectivo.
    this.form.controls.channel.valueChanges.subscribe((c) => { if (c === 'efectivo') this.form.controls.bankAccountId.setValue(null); });
    // Si cambia un filtro, lo que se ve ya no corresponde.
    this.form.valueChanges.subscribe(() => { this.datos.set(null); this.pagina.set(1); });
  }

  pesos(n: number) { return n.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
  fecha(iso: string) { const [a, m, d] = iso.split('-'); return `${d}/${m}/${a}`; }
  errorRango(campo: 'from' | 'to') {
    const g = this.form;
    if (g.hasError('invertido')) return campo === 'from' ? 'La fecha desde no puede ser posterior a la fecha hasta' : null;
    if (g.hasError('faltan') && !g.controls[campo].value) return campo === 'from' ? 'La fecha desde es obligatoria' : 'La fecha hasta es obligatoria';
    return null;
  }

  private consulta() {
    const v = this.form.getRawValue();
    const q = new URLSearchParams({ from: v.from, to: v.to });
    if (v.channel) q.set('channel', v.channel);
    if (v.bankAccountId !== null) q.set('bankAccountId', String(v.bankAccountId));
    return q.toString();
  }

  async verFlujo() {
    if (this.form.invalid) return;
    this.pagina.set(1);
    this.consultaVista = this.consulta();
    await this.cargar();
  }

  irA(pagina: number) { this.pagina.set(Math.min(Math.max(1, pagina), this.paginas())); void this.cargar(); }

  /** Los pedidos más viejos que el último no pisan la pantalla. */
  private async cargar() {
    const mio = ++this.pedido;
    this.cargando.set(true);
    const pagina = this.pagina();
    try {
      const r = await this.caja.flujo(`${this.consultaVista}&pagina=${pagina}`);
      if (mio !== this.pedido) return;
      this.datos.set(r);
      this.pagina.set(pagina);
    } finally {
      this.cargando.set(false);
    }
  }
}
