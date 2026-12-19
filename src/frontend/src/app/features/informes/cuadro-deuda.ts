import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ValidationErrors } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import { aIso, hoyEnCordoba } from '../../shared/fecha';

interface Nota { date: string; text: string; isDebtDetail: boolean; amount: number | null; }
interface Fila {
  residentId: number; residentName: string; isActive: boolean; unitId: number | null; unitName: string | null;
  balance: number; status: 'debe' | 'al_dia' | 'a_favor'; observations: Nota[];
}
interface Informe { items: Fila[]; total: number; debtors: number; totalDebt: number; pagina: number; tamano: number; }
interface Residencia { id: number; name: string; }
interface RespuestaApi { ok: boolean; vencida?: boolean; datos: Partial<Informe> & { mensaje?: string }; }

const pesos = (n: number) => `${n < 0 ? '- ' : ''}$ ${Math.abs(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
/** La fecha es obligatoria y no puede ser futura (hoy de Córdoba): el servidor la vuelve a validar. */
const fechaValida = (hoy: Date) => (c: AbstractControl): ValidationErrors | null => {
  const v = c.value as string;
  return !v ? { requerida: 'Elegí una fecha' } : v > aIso(hoy) ? { futura: 'La fecha no puede ser futura' } : null;
};
const ESTADOS = { debe: 'Debe', al_dia: 'Al día', a_favor: 'A favor' };

/**
 * Cuadro de deuda (HU03a, CU33, prototipo P-08). Ruta /informes/deuda (informes, ver). Muestra, a una fecha no futura y con filtro
 * opcional por residencia, el saldo de cada residente con sus observaciones y el total adeudado. El saldo lo calcula el servidor (ADR-012).
 */
@Component({
  selector: 'app-cuadro-deuda',
  standalone: false,
  template: `
    <mat-card class="deuda">
      <mat-card-header><mat-card-title>Cuadro de deuda</mat-card-title></mat-card-header>
      <mat-card-content>
        <form [formGroup]="form" (ngSubmit)="consultar()" class="filtros" novalidate>
          <rupi-fecha etiqueta="Fecha" formControlName="date" [maxima]="hoy" [error]="errorFecha()" [dinamico]="true" />
          <mat-form-field appearance="outline">
            <mat-label>Residencia</mat-label>
            <mat-select formControlName="unitId">
              <mat-option [value]="null">Todas</mat-option>
              @for (u of residencias(); track u.id) { <mat-option [value]="u.id">{{ u.name }}</mat-option> }
            </mat-select>
          </mat-form-field>
          <button mat-flat-button type="submit" [disabled]="cargando()">Consultar</button>
        </form>
        @if (cargando()) {
          <p>Cargando…</p>
        } @else if (error(); as e) {
          <p class="error" role="alert">{{ e }}</p>
        } @else if (informe(); as i) {
          @if (i.items.length === 0) {
            <p>No hay residentes para mostrar</p>
          } @else {
            <table class="lista">
              <thead><tr><th>Residente</th><th>Residencia</th><th>Saldo</th><th>Observación</th></tr></thead>
              <tbody>
                @for (f of i.items; track f.residentId) {
                  <tr>
                    <td data-label="Residente">{{ f.residentName }}@if (!f.isActive) { <small class="baja"> · Dado de baja</small> }</td>
                    <td data-label="Residencia">{{ f.unitName ?? 'Sin residencia' }}</td>
                    <td data-label="Saldo">{{ pesos(f.balance) }}<small class="estado">{{ estado(f) }}</small></td>
                    <td data-label="Observación">
                      @for (n of f.observations; track $index) { <span class="nota">{{ nota(n) }}</span> }
                    </td>
                  </tr>
                }
              </tbody>
              <tfoot>
                <tr>
                  <th>Total</th><td>{{ i.debtors }} {{ i.debtors === 1 ? 'residente que debe' : 'residentes que deben' }}</td>
                  <th data-label="Total adeudado">{{ pesos(i.totalDebt) }}</th><td></td>
                </tr>
              </tfoot>
            </table>
            @if (paginas() > 1) {
              <div class="barra">
                <button mat-button type="button" [disabled]="pagina() <= 1" (click)="cargar(pagina() - 1)">Anterior</button>
                <span>Página {{ pagina() }} de {{ paginas() }} ({{ i.total }} en total)</span>
                <button mat-button type="button" [disabled]="pagina() >= paginas()" (click)="cargar(pagina() + 1)">Siguiente</button>
              </div>
            }
          }
        }
        <a mat-button routerLink="/informes">Volver a Informes</a>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .filtros { display: flex; gap: 12px; align-items: flex-start; flex-wrap: wrap; margin-top: 8px; }
    .filtros rupi-fecha { width: 220px; }
    .lista { width: 100%; margin: 12px 0; }
    .lista th, .lista td { text-align: left; padding: 4px 6px; vertical-align: top; }
    .lista td:nth-child(3), .lista th:nth-child(3) { text-align: right; white-space: nowrap; }
    .lista td { overflow-wrap: anywhere; }
    .estado, .baja { display: block; color: #666; }
    .baja { display: inline; }
    .nota { display: block; }
    .error { color: #b00020; }
    .barra { display: flex; gap: 12px; align-items: center; flex-wrap: wrap; }
    /* Hasta 640 px cada residente es una tarjeta con sus rótulos, así ninguna cifra se corta. */
    @media (max-width: 640px) {
      .lista thead { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }
      .lista, .lista tbody, .lista tfoot, .lista tr, .lista td, .lista th { display: block; width: 100%; box-sizing: border-box; }
      .lista tr { border-bottom: 1px solid #ddd; padding: 6px 0; }
      .lista td, .lista th, .lista td:nth-child(3), .lista th:nth-child(3) { text-align: left; white-space: normal; padding: 1px 6px; }
      .lista td[data-label]::before, .lista th[data-label]::before { content: attr(data-label) ': '; font-weight: 600; }
    }
  `,
})
export class CuadroDeuda implements OnInit {
  private readonly auth = inject(AuthService);

  readonly hoy = hoyEnCordoba();
  readonly form = new FormGroup({
    date: new FormControl<string>(aIso(this.hoy), { nonNullable: true, validators: fechaValida(this.hoy) }),
    unitId: new FormControl<number | null>(null),
  });
  readonly residencias = signal<Residencia[]>([]);
  readonly informe = signal<Informe | null>(null);
  readonly cargando = signal(false);
  readonly error = signal<string | null>(null);
  readonly pagina = signal(1);
  readonly paginas = computed(() => { const i = this.informe(); return i ? Math.max(1, Math.ceil(i.total / i.tamano)) : 1; });
  private pedido = 0;

  pesos = pesos;
  errorFecha(): string | null {
    const e = this.form.controls.date.errors;
    return e ? Object.values(e)[0] as string : null;
  }
  estado(f: Fila) { return ESTADOS[f.status]; }
  nota(n: Nota) { return n.isDebtDetail && n.amount !== null ? `Detalle de deuda: ${pesos(n.amount)}` : n.text; }

  async ngOnInit() {
    const r = await this.auth.llamar('GET', '/api/business-units?tamano=100') as unknown as { ok: boolean; datos: { items?: Residencia[] } };
    if (r.ok) this.residencias.set(r.datos.items ?? []);
    await this.consultar();
  }

  /** Valida la fecha en la pantalla (obligatoria y no futura) y recién ahí pide el informe; el servidor la vuelve a validar. */
  async consultar() {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    await this.cargar(1);
  }

  async cargar(pagina: number) {
    const mio = ++this.pedido;
    const { date, unitId } = this.form.getRawValue();
    const filtro = unitId !== null ? `&unitId=${unitId}` : '';
    this.cargando.set(true);
    const r = await this.auth.llamar('GET', `/api/reports/debt?date=${date}${filtro}&pagina=${pagina}`) as unknown as RespuestaApi;
    if (mio !== this.pedido) return;
    this.cargando.set(false);
    if (!r.ok) {
      if (r.vencida) return;
      const m = r.datos.mensaje ?? 'No se pudo cargar el cuadro de deuda';
      this.informe.set(null);
      this.error.set(m);
      this.auth.mostrar({ tipo: 'error', texto: m });
      return;
    }
    this.error.set(null);
    this.pagina.set(pagina);
    this.informe.set(r.datos as Informe);
  }
}
