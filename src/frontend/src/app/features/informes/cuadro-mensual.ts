import { Component, OnInit, inject, signal } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import { hoyEnCordoba } from '../../shared/fecha';
import { MESES } from '../impuestos/impuestos';

interface Linea { isIncome: boolean; group: string; operation: string; currency: string; count: number; amount: number; }
interface TotalMoneda { currency: string; ingresos: number; egresos: number; neto: number; }
interface Informe { period: string; items: Linea[]; totales: TotalMoneda[]; voidedCount: number; message: string | null; }
interface Residencia { id: number; name: string; }
interface RespuestaApi { ok: boolean; vencida?: boolean; datos: Partial<Informe> & { mensaje?: string }; }

const pesos = (n: number) => `${n < 0 ? '- ' : ''}$ ${Math.abs(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;

/**
 * Cuadro mensual (HU03b, CU34). Ruta /informes/mensual (informes, ver). Resume los movimientos de caja de un mes por tipo, grupo y operación (concepto),
 * con cantidad e importe, y los totales por moneda (las monedas no se suman entre sí). Un movimiento anulado no suma: se avisa cuántos quedaron afuera.
 * Los importes los calcula el servidor.
 */
@Component({
  selector: 'app-cuadro-mensual',
  standalone: false,
  template: `
    <mat-card class="mensual">
      <mat-card-header><mat-card-title>Cuadro mensual</mat-card-title></mat-card-header>
      <mat-card-content>
        <form [formGroup]="form" (ngSubmit)="consultar()" class="filtros" novalidate>
          <mat-form-field appearance="outline">
            <mat-label>Mes</mat-label>
            <mat-select formControlName="month">
              @for (m of meses; track m.valor) { <mat-option [value]="m.valor">{{ m.nombre }}</mat-option> }
            </mat-select>
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Año</mat-label>
            <input matInput type="number" min="2000" max="2100" step="1" formControlName="year" />
            @if (form.controls.year.invalid) { <mat-error>Año obligatorio, entre 2000 y 2100</mat-error> }
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Residencia</mat-label>
            <mat-select formControlName="unitId">
              <mat-option [value]="0">Todas</mat-option>
              @for (u of residencias(); track u.id) { <mat-option [value]="u.id">{{ u.name }}</mat-option> }
            </mat-select>
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Tipo</mat-label>
            <mat-select formControlName="type">
              <mat-option value="">Ingresos y egresos</mat-option>
              <mat-option value="ingreso">Ingreso</mat-option>
              <mat-option value="egreso">Egreso</mat-option>
            </mat-select>
          </mat-form-field>
          <button mat-flat-button type="submit" [disabled]="cargando() || form.invalid">Consultar</button>
        </form>
        @if (cargando()) {
          <p>Cargando…</p>
        } @else if (error(); as e) {
          <p class="error" role="alert">{{ e }}</p>
        } @else if (informe(); as i) {
          @if (i.items.length === 0) {
            <p>{{ i.message ?? 'No hay movimientos en el período' }}</p>
          } @else {
            <table class="lista">
              <thead><tr><th>Tipo</th><th>Grupo</th><th>Concepto</th><th>Moneda</th><th>Cantidad</th><th>Importe</th></tr></thead>
              <tbody>
                @for (l of i.items; track $index) {
                  <tr>
                    <td data-label="Tipo">{{ l.isIncome ? 'Ingreso' : 'Egreso' }}</td>
                    <td data-label="Grupo">{{ l.group }}</td>
                    <td data-label="Concepto">{{ l.operation }}</td>
                    <td data-label="Moneda">{{ l.currency }}</td>
                    <td data-label="Cantidad">{{ l.count }}</td>
                    <td data-label="Importe">{{ pesos(l.amount) }}</td>
                  </tr>
                }
              </tbody>
            </table>
            <h3>Totales por moneda</h3>
            <table class="lista totales">
              <thead><tr><th>Moneda</th><th>Ingresos</th><th>Egresos</th><th>Neto</th></tr></thead>
              <tbody>
                @for (t of i.totales; track t.currency) {
                  <tr>
                    <td data-label="Moneda">{{ t.currency }}</td>
                    <td data-label="Ingresos">{{ pesos(t.ingresos) }}</td>
                    <td data-label="Egresos">{{ pesos(t.egresos) }}</td>
                    <td data-label="Neto"><strong>{{ pesos(t.neto) }}</strong></td>
                  </tr>
                }
              </tbody>
            </table>
          }
          @if (i.voidedCount > 0) {
            <p class="anulados">{{ i.voidedCount }} {{ i.voidedCount === 1 ? 'movimiento anulado no se suma' : 'movimientos anulados no se suman' }}</p>
          }
        }
        <a mat-button routerLink="/informes">Volver a Informes</a>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .filtros { display: flex; gap: 12px; align-items: flex-start; flex-wrap: wrap; margin-top: 8px; }
    .lista { width: 100%; margin: 12px 0; }
    .lista th, .lista td { text-align: left; padding: 4px 6px; vertical-align: top; overflow-wrap: anywhere; }
    .lista td:nth-child(n+5), .lista th:nth-child(n+5) { text-align: right; white-space: nowrap; }
    .totales td:nth-child(n+2), .totales th:nth-child(n+2) { text-align: right; white-space: nowrap; }
    .anulados { color: #666; }
    .error { color: #b00020; }
    /* Hasta 640 px cada fila es una tarjeta con sus rótulos, así ninguna cifra se corta. */
    @media (max-width: 640px) {
      .lista thead { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }
      .lista, .lista tbody, .lista tr, .lista td { display: block; width: 100%; box-sizing: border-box; }
      .lista tr { border-bottom: 1px solid #ddd; padding: 6px 0; }
      .lista td, .lista td:nth-child(n+5), .totales td:nth-child(n+2) { text-align: left; white-space: normal; padding: 1px 6px; }
      .lista td[data-label]::before { content: attr(data-label) ': '; font-weight: 600; }
    }
  `,
})
export class CuadroMensual implements OnInit {
  private readonly auth = inject(AuthService);

  readonly meses = MESES;
  private readonly hoy = hoyEnCordoba();
  readonly form = new FormGroup({
    month: new FormControl<string>(String(this.hoy.getMonth() + 1).padStart(2, '0'), { nonNullable: true, validators: [Validators.required] }),
    year: new FormControl<number | null>(this.hoy.getFullYear(), { validators: [Validators.required, Validators.min(2000), Validators.max(2100), Validators.pattern(/^\d{4}$/)] }),
    /** 0 = todas las residencias (una opción con valor nulo no se ve elegida en el selector). */
    unitId: new FormControl<number>(0, { nonNullable: true }),
    type: new FormControl<string>('', { nonNullable: true }),
  });
  readonly residencias = signal<Residencia[]>([]);
  readonly informe = signal<Informe | null>(null);
  readonly cargando = signal(false);
  readonly error = signal<string | null>(null);
  private pedido = 0;

  pesos = pesos;

  async ngOnInit() {
    const r = await this.auth.llamar('GET', '/api/business-units?tamano=100') as unknown as { ok: boolean; datos: { items?: Residencia[] } };
    if (r.ok) this.residencias.set(r.datos.items ?? []);
    await this.consultar();
  }

  /** Valida el año en la pantalla (el servidor vuelve a validar el período) y pide el cuadro. */
  async consultar() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.cargando()) return;
    const { month, year, unitId, type } = this.form.getRawValue();
    const filtros = (unitId ? `&unitId=${unitId}` : '') + (type ? `&type=${type}` : '');
    const mio = ++this.pedido;
    this.cargando.set(true);
    const r = await this.auth.llamar('GET', `/api/reports/monthly?period=${year}-${month}${filtros}`) as unknown as RespuestaApi;
    if (mio !== this.pedido) return;
    this.cargando.set(false);
    if (!r.ok) {
      if (r.vencida) return;
      const m = r.datos.mensaje ?? 'No se pudo cargar el cuadro mensual';
      this.informe.set(null);
      this.error.set(m);
      this.auth.mostrar({ tipo: 'error', texto: m });
      return;
    }
    this.error.set(null);
    this.informe.set(r.datos as Informe);
  }
}
