import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import { hoyEnCordoba } from '../../shared/fecha';

const NOMBRES_MESES = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];
const ANIO_MIN = 2000;
const ANIO_MAX = 2100;

/** Una cuota de la ficha: hasta 2 decimales (coma o punto), 10 enteros como máximo (tope 9.999.999.999,99). Sin separador de miles. */
const IMPORTE = /^\d{1,10}([.,]\d{1,2})?$/;
const aNumero = (v: unknown) => Number(String(v ?? '').trim().replace(',', '.'));

interface FilaPrevia { id: number; residentName: string; monthlyFeeAmount: number; }
interface ErrorCampo { campo: string; mensaje: string; }
interface RespuestaApi { ok: boolean; vencida?: boolean; datos: { mensaje?: string; errores?: ErrorCampo[]; items?: unknown[] }; }
interface Previo { items: FilaPrevia[]; total: number; tamano: number; ids: number[]; cuotasPendientes?: number | null; }

/** El valor actual es la cuota de la ficha de los residentes: mayor a 0 (decidido 18/12; ya no hay residentes con cuota 0). */
const actualPositivo = (c: AbstractControl): ValidationErrors | null => (IMPORTE.test(String(c.value ?? '').trim()) && aNumero(c.value) <= 0 ? { cero: true } : null);

/** El valor nuevo debe ser mayor a 0 y distinto del valor actual (CA3). */
function nuevoValido(c: AbstractControl): ValidationErrors | null {
  const nuevo = String(c.value ?? '').trim();
  if (nuevo === '' || !IMPORTE.test(nuevo)) return null; // lo dicen required y pattern
  const n = aNumero(nuevo);
  if (n <= 0) return { cero: true };
  const actual = String(c.parent?.get('currentAmount')?.value ?? '').trim();
  return IMPORTE.test(actual) && aNumero(actual) === n ? { igual: true } : null;
}

/** HU02b: actualizar la cuota de la ficha de todos los residentes activos que hoy pagan un mismo valor. Listado previo, confirmación explícita y envío de los ids vistos. */
@Component({
  selector: 'app-actualizar-cuotas',
  standalone: false,
  template: `
    <mat-card class="bloque">
      <mat-card-header><mat-card-title>Actualizar cuotas en bloque</mat-card-title></mat-card-header>
      <mat-card-content>
        <p>Elegí el valor de cuota actual y el mes a actualizar para ver qué residentes activos lo pagan; después indicá el valor nuevo. Cambia la cuota de la ficha de cada residente y sus cuotas pendientes de ese mes. Los otros meses y las cuotas pagadas no cambian.</p>
        <form [formGroup]="form" class="barra" (ngSubmit)="verResidentes()">
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>Cuota actual *</mat-label>
            <input matInput formControlName="currentAmount" inputmode="decimal" maxlength="16" placeholder="300,00" />
            @if (form.controls.currentAmount.invalid && form.controls.currentAmount.touched) { <mat-error>Ingresá un importe mayor a 0 (hasta 2 decimales)</mat-error> }
          </mat-form-field>
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>Mes del período *</mat-label>
            <mat-select formControlName="periodMonth" aria-label="Mes del período">
              @for (m of meses; track m.numero) { <mat-option [value]="m.numero">{{ m.nombre }}</mat-option> }
            </mat-select>
          </mat-form-field>
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>Año del período *</mat-label>
            <mat-select formControlName="periodYear" aria-label="Año del período">
              @for (a of anios; track a) { <mat-option [value]="a">{{ a }}</mat-option> }
            </mat-select>
          </mat-form-field>
          <button mat-flat-button color="primary" type="submit" [disabled]="form.controls.currentAmount.invalid || cargando()">Ver residentes</button>
        </form>

        @if (previo(); as p) {
          @if (p.total === 0) {
            <p>No hay residentes activos con esa cuota. Probá con otro valor.</p>
          } @else {
            <h3>{{ p.total }} {{ p.total === 1 ? 'residente activo paga' : 'residentes activos pagan' }} $ {{ pesos(valorVisto()) }}</h3>
            <table class="lista">
              <thead><tr><th>Residente</th><th>Cuota actual</th></tr></thead>
              <tbody>
                @for (r of p.items; track r.id) { <tr><td>{{ r.residentName }}</td><td>$ {{ pesos(r.monthlyFeeAmount) }}</td></tr> }
              </tbody>
            </table>
            @if (paginas() > 1) {
              <div class="barra paginas">
                <button mat-button type="button" [disabled]="pagina() <= 1" (click)="irA(pagina() - 1)">Anterior</button>
                <span>Página {{ pagina() }} de {{ paginas() }}</span>
                <button mat-button type="button" [disabled]="pagina() >= paginas()" (click)="irA(pagina() + 1)">Siguiente</button>
              </div>
            }
            @if (puedeModificar()) {
              <form [formGroup]="form" class="barra" (ngSubmit)="pedirConfirmacion()">
                <mat-form-field appearance="outline" subscriptSizing="dynamic">
                  <mat-label>Cuota nueva *</mat-label>
                  <input matInput formControlName="newAmount" inputmode="decimal" maxlength="16" placeholder="310,00" [errorStateMatcher]="mostrarError" />
                  @if (errorNuevo(); as e) { <mat-error>{{ e }}</mat-error> } @else if (form.controls.newAmount.pristine) { <mat-hint>Ingresá la cuota nueva</mat-hint> }
                </mat-form-field>
                <button mat-flat-button color="primary" type="submit" [disabled]="form.controls.newAmount.invalid || enviando()">Actualizar</button>
              </form>
              @if (confirmando()) {
                <section class="confirmar" aria-label="Confirmar actualización">
                  <p>¿Actualizar la cuota de {{ p.total }} {{ p.total === 1 ? 'residente' : 'residentes' }} de $ {{ pesos(valorVisto()) }} a $ {{ pesos(nuevoNumero()) }}? Cambia también la ficha y {{ p.cuotasPendientes ?? 0 }} {{ p.cuotasPendientes === 1 ? 'cuota pendiente' : 'cuotas pendientes' }} de {{ nombreDelPeriodo() }}.</p>
                  <div class="acciones">
                    <button mat-flat-button color="primary" type="button" [disabled]="enviando()" (click)="confirmar()">Confirmar</button>
                    <button mat-button type="button" (click)="confirmando.set(false)">Cancelar</button>
                  </div>
                </section>
              }
            }
          }
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .barra { display: flex; gap: 12px; align-items: center; flex-wrap: wrap; margin: 8px 0; }
    .error { color: #b00020; }
    .lista { width: 100%; margin-top: 8px; }
    .confirmar { border: 1px solid #ccc; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
    .acciones { display: flex; gap: 8px; flex-wrap: wrap; }
  `,
})
export class ActualizarCuotas {
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly form = this.fb.group({
    currentAmount: ['', [Validators.required, Validators.pattern(IMPORTE), actualPositivo]],
    newAmount: ['', [Validators.required, Validators.pattern(IMPORTE), nuevoValido]],
    periodMonth: this.fb.control<number>(hoyEnCordoba().getMonth() + 1, Validators.required),
    periodYear: this.fb.control<number>(hoyEnCordoba().getFullYear(), Validators.required),
  });
  readonly meses = NOMBRES_MESES.map((nombre, i) => ({ numero: i + 1, nombre }));
  readonly anios = Array.from({ length: ANIO_MAX - ANIO_MIN + 1 }, (_, i) => ANIO_MIN + i);
  /** "aaaa-mm-01" elegido con los dos selects. */
  periodo() { const v = this.form.getRawValue(); return `${v.periodYear}-${String(v.periodMonth).padStart(2, '0')}-01`; }
  nombreDelPeriodo() { const v = this.form.getRawValue(); return `${NOMBRES_MESES[v.periodMonth - 1]} de ${v.periodYear}`; }
  readonly previo = signal<Previo | null>(null);
  /** Valor actual con el que se pidió el listado que se está mostrando. */
  readonly valorVisto = signal(0);
  /** Período con el que se pidió el listado que se está mostrando. */
  private readonly periodoVisto = signal('');
  readonly pagina = signal(1);
  readonly cargando = signal(false);
  readonly enviando = signal(false);
  readonly confirmando = signal(false);
  readonly paginas = computed(() => { const p = this.previo(); return p ? Math.max(1, Math.ceil(p.total / p.tamano)) : 1; });
  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'cuotas' && m.canModify));
  });
  private pedido = 0;

  constructor() {
    // Si cambia el valor actual, el listado visto ya no corresponde: hay que volver a verlo.
    this.form.controls.currentAmount.valueChanges.subscribe(() => {
      this.previo.set(null); this.confirmando.set(false); this.pagina.set(1);
      this.form.controls.newAmount.updateValueAndValidity({ emitEvent: false });
    });
    this.form.controls.newAmount.valueChanges.subscribe(() => this.confirmando.set(false));
    // Si cambia el mes, el listado visto (y su cantidad de cuotas) ya no corresponde.
    for (const c of [this.form.controls.periodMonth, this.form.controls.periodYear])
      c.valueChanges.subscribe(() => { this.previo.set(null); this.confirmando.set(false); this.pagina.set(1); });
  }

  pesos(n: number) { return n.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
  /** Mensaje del valor nuevo una vez que se escribió algo. */
  /** El campo muestra su error en cuanto se escribe algo (no espera a que se salga del campo). */
  readonly mostrarError = { isErrorState: (c: AbstractControl | null) => !!c && c.invalid && (c.dirty || c.touched) };

  errorNuevo() {
    const c = this.form.controls.newAmount;
    if (!c.dirty && !c.touched) return null;
    const v = String(c.value ?? '').trim();
    if (v === '') return 'Ingresá la cuota nueva';
    if (/^-\s*\d+([.,]\d+)?$/.test(v)) return 'La cuota nueva debe ser mayor a 0';
    if (c.hasError('pattern')) {
      if (!/^[\d.,]+$/.test(v) || (v.match(/[.,]/g) ?? []).length > 1) return 'Ingresá solo números, con coma o punto para los decimales (ej. 310,50)';
      if (/[.,]\d{3,}$/.test(v)) return 'La cuota nueva admite hasta 2 decimales';
      return 'La cuota nueva no puede superar 9.999.999.999,99';
    }
    if (c.hasError('cero')) return 'La cuota nueva debe ser mayor a 0';
    if (c.hasError('igual')) return 'La cuota nueva es igual al actual: no hay nada que actualizar';
    return null;
  }
  nuevoNumero() { return aNumero(this.form.controls.newAmount.value); }

  async verResidentes() {
    if (this.form.controls.currentAmount.invalid) return;
    this.pagina.set(1);
    await this.cargar();
  }

  irA(pagina: number) { this.pagina.set(Math.min(Math.max(1, pagina), this.paginas())); void this.cargar(); }

  /** Los pedidos más viejos que el último no pisan la pantalla. */
  private async cargar() {
    const actual = aNumero(this.form.controls.currentAmount.value);
    const mio = ++this.pedido;
    this.cargando.set(true);
    try {
      const r = await this.auth.llamar('GET', `/api/residents/fee-bulk-update/preview?currentAmount=${actual}&period=${this.periodo()}&pagina=${this.pagina()}`) as RespuestaApi;
      if (mio !== this.pedido || r.vencida) return;
      if (r.ok && Array.isArray(r.datos.items)) {
        this.valorVisto.set(actual);
        this.periodoVisto.set(this.periodo());
        this.previo.set(r.datos as unknown as Previo);
      } else {
        this.previo.set(null);
        this.auth.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudo cargar el listado' });
      }
    } finally {
      this.cargando.set(false);
    }
  }

  pedirConfirmacion() {
    if (this.form.controls.newAmount.invalid || !this.previo()?.total) { this.form.controls.newAmount.markAsTouched(); return; }
    this.confirmando.set(true);
  }

  async confirmar() {
    const p = this.previo();
    if (!p || this.enviando() || this.form.controls.newAmount.invalid) return;
    this.enviando.set(true);
    try {
      const r = await this.auth.llamar('POST', '/api/residents/fee-bulk-update',
        { currentAmount: this.valorVisto(), newAmount: this.nuevoNumero(), expectedIds: p.ids, period: this.periodoVisto() }) as RespuestaApi;
      if (r.vencida) return;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo actualizar las cuotas' });
      this.confirmando.set(false);
      if (r.ok) { this.previo.set(null); this.form.controls.newAmount.reset(''); return; }
      // Rechazo (p. ej. 409 porque la lista cambió): se vuelve a cargar el listado para que se vea el conjunto actual.
      this.pagina.set(1);
      await this.cargar();
    } finally {
      this.enviando.set(false);
    }
  }
}
