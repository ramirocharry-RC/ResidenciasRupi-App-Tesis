import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { AuthService } from '../../core/auth.service';

/** Fila de GET /api/fees (HU07a): una cuota con el nombre del residente. */
export interface FilaCuota {
  id: number; residentId: number; residentName: string; concept: string; conceptType: string; amount: number;
  dueDate: string; period: string; status: string;
}
interface ErrorCampo { campo: string; mensaje: string; }
interface RespuestaApi { ok: boolean; vencida?: boolean; datos: { mensaje?: string; errores?: ErrorCampo[]; items?: unknown[] }; }

const CONCEPTO_MAXIMO = 80;
/** Mes actual en Argentina (UTC-3), como "aaaa-mm". */
const mesActual = () => new Date(Date.now() - 3 * 3600_000).toISOString().slice(0, 7);

function conTexto(c: AbstractControl): ValidationErrors | null {
  return String(c.value ?? '').trim() === '' ? { required: true } : null;
}

/** Cuotas de un mes (HU07a y HU08): lista, generar el mes y corregir el vencimiento y el concepto de una cuota pendiente. */
@Component({
  selector: 'app-cuotas',
  standalone: false,
  template: `
    <mat-card class="cuotas">
      <mat-card-header><mat-card-title>Cuotas</mat-card-title></mat-card-header>
      <mat-card-content>
        <form [formGroup]="filtro" class="barra">
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>Mes</mat-label>
            <input matInput type="month" formControlName="period" min="2000-01" max="2100-12" />
          </mat-form-field>
          <mat-form-field appearance="outline" subscriptSizing="dynamic" class="buscar">
            <mat-label>Buscar por residente</mat-label>
            <input matInput formControlName="buscar" maxlength="100" />
          </mat-form-field>
          @if (puedeModificar()) {
            <button mat-flat-button color="primary" type="button" [disabled]="generando() || !periodoValido()" (click)="generar()">Generar cuotas del mes</button>
            <a mat-button routerLink="/cuotas/actualizar">Actualizar cuotas en bloque</a>
          }
        </form>
        @if (errorMes(); as e) { <p class="error" role="alert">{{ e }}</p> }
        <table class="lista">
          <thead><tr><th>Residente</th><th>Concepto</th><th>Importe</th><th>Vencimiento</th><th>Estado</th><th>Acciones</th></tr></thead>
          <tbody>
            @for (c of cuotas(); track c.id) {
              <tr>
                <td>{{ c.residentName }}</td><td>{{ c.concept }}</td><td>$ {{ aImporte(c.amount) }}</td><td>{{ aFecha(c.dueDate) }}</td>
                <td>{{ c.status === 'pagada' ? 'Pagada' : c.status === 'pendiente' ? 'Pendiente' : c.status }}</td>
                <td><a mat-button [routerLink]="['/cuotas/cuenta', c.residentId]">Cuenta corriente</a>@if (puedeModificar()) {
                  @if (c.status === 'pendiente') { <button mat-button type="button" (click)="abrirCorreccion(c)">Corregir</button> }
                  <a mat-button [routerLink]="['/cuotas/cobranza', c.residentId]" [queryParams]="{ period: c.period.slice(0, 7) }">Registrar cobranza</a>
                }</td>
              </tr>
            }
          </tbody>
        </table>
        @if (corrigiendo(); as c) {
          <section class="correccion" aria-label="Corregir cuota">
            <h3>Corregir la cuota de {{ c.residentName }}</h3>
            <form [formGroup]="formCorreccion" (ngSubmit)="guardarCorreccion()" class="formulario">
              <rupi-fecha etiqueta="Vencimiento *" formControlName="dueDate"
                [error]="formCorreccion.controls.dueDate.hasError('servidor') ? formCorreccion.controls.dueDate.getError('servidor') : 'El vencimiento es obligatorio'" />
              <mat-form-field appearance="outline">
                <mat-label>Concepto *</mat-label>
                <input matInput formControlName="concept" maxlength="80" />
                @if (formCorreccion.controls.concept.hasError('servidor')) {
                  <mat-error>{{ formCorreccion.controls.concept.getError('servidor') }}</mat-error>
                } @else if (formCorreccion.controls.concept.invalid) {
                  <mat-error>El concepto es obligatorio (hasta 80 caracteres)</mat-error>
                }
              </mat-form-field>
              <small>* obligatorio</small>
              <div class="acciones">
                <button mat-flat-button color="primary" type="submit" [disabled]="formCorreccion.invalid || guardando()">Guardar corrección</button>
                <button mat-button type="button" (click)="cerrarCorreccion()">Cancelar</button>
              </div>
            </form>
          </section>
        }
        @if (cargando()) {
          <p>Cargando cuotas…</p>
        } @else if (cuotas().length === 0 && periodoValido()) {
          @if ((filtro.controls.buscar.value ?? '').trim() !== '') {
            <p>No hay cuotas que coincidan con la búsqueda.</p>
          } @else {
            <p>No hay cuotas generadas de ese mes.@if (puedeModificar()) { Usá «Generar cuotas del mes». }</p>
          }
        }
        @if (paginas() > 1) {
          <div class="barra paginas">
            <button mat-button type="button" [disabled]="pagina() <= 1" (click)="irA(pagina() - 1)">Anterior</button>
            <span>Página {{ pagina() }} de {{ paginas() }} ({{ total() }} en total)</span>
            <button mat-button type="button" [disabled]="pagina() >= paginas()" (click)="irA(pagina() + 1)">Siguiente</button>
          </div>
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .barra { display: flex; gap: 12px; align-items: center; flex-wrap: wrap; }
    .buscar { flex: 1; max-width: 320px; }
    .lista { width: 100%; margin-top: 12px; }
    .error { color: #b00020; }
    .correccion { border: 1px solid #ccc; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
    .formulario { display: flex; flex-direction: column; gap: 4px; max-width: 420px; }
    .acciones { display: flex; gap: 8px; flex-wrap: wrap; }
  `,
})
export class Cuotas implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly cuotas = signal<FilaCuota[]>([]);
  readonly cargando = signal(true);
  readonly generando = signal(false);
  readonly guardando = signal(false);
  readonly pagina = signal(1);
  readonly total = signal(0);
  readonly tamano = signal(20);
  readonly paginas = computed(() => Math.max(1, Math.ceil(this.total() / this.tamano())));
  readonly corrigiendo = signal<FilaCuota | null>(null);
  private pedido = 0;

  readonly filtro = this.fb.group({ period: [mesActual()], buscar: [''] });
  readonly formCorreccion = this.fb.group({
    dueDate: ['', Validators.required],
    concept: ['', [conTexto, Validators.maxLength(CONCEPTO_MAXIMO)]],
  });

  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'cuotas' && m.canModify));
  });

  aFecha(iso: string) { const [a, m, d] = iso.split('-'); return `${d}/${m}/${a}`; }
  aImporte(n: number) { return n.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }

  /** Lo escrito en el campo Mes (se actualiza con cada cambio) y su validación, sin escribir señales al dibujar la pantalla. */
  private readonly mes = signal(mesActual());
  readonly errorMes = computed(() => {
    const v = this.mes().trim();
    if (!/^\d{4}-(0[1-9]|1[0-2])$/.test(v)) return 'Elegí el mes';
    const anio = Number(v.slice(0, 4));
    return anio < 2000 || anio > 2100 ? 'El mes debe estar entre los años 2000 y 2100' : null;
  });
  readonly periodoValido = computed(() => this.errorMes() === null);
  /** "aaaa-mm" elegido, o null si falta o está fuera de 2000–2100. */
  private periodo(): string | null { return this.errorMes() === null ? this.mes().trim() : null; }

  ngOnInit() {
    void this.cargar();
    this.filtro.controls.period.valueChanges.pipe(distinctUntilChanged()).subscribe((v) => { this.mes.set(v ?? ''); this.pagina.set(1); void this.cargar(); });
    this.filtro.controls.buscar.valueChanges.pipe(debounceTime(250), distinctUntilChanged()).subscribe(() => { this.pagina.set(1); void this.cargar(); });
  }

  irA(pagina: number) {
    this.pagina.set(Math.min(Math.max(1, pagina), this.paginas()));
    void this.cargar();
  }

  /** Los pedidos más viejos que el último no pisan la pantalla. */
  async cargar(cerrarPanel = true) {
    if (cerrarPanel) this.cerrarCorreccion();
    const mes = this.periodo();
    if (mes === null) { this.cuotas.set([]); this.total.set(0); this.cargando.set(false); return; }
    const mio = ++this.pedido;
    const buscar = (this.filtro.controls.buscar.value ?? '').trim();
    const q = buscar === '' ? '' : `&buscar=${encodeURIComponent(buscar)}`;
    const r = await this.auth.llamar('GET', `/api/fees?period=${mes}-01&pagina=${this.pagina()}${q}`) as RespuestaApi;
    if (mio !== this.pedido || r.vencida) return;
    if (r.ok && Array.isArray(r.datos.items)) {
      const d = r.datos as unknown as { items: FilaCuota[]; total: number; tamano: number };
      this.cuotas.set(d.items);
      this.total.set(d.total);
      this.tamano.set(d.tamano);
    } else {
      this.auth.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudieron cargar las cuotas' });
    }
    this.cargando.set(false);
  }

  async generar() {
    const mes = this.periodo();
    if (mes === null || this.generando()) return;
    this.generando.set(true);
    try {
      const r = await this.auth.llamar('POST', '/api/fees/generate', { period: `${mes}-01` }) as RespuestaApi;
      if (r.vencida) return;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudieron generar las cuotas' });
      if (r.ok) { this.pagina.set(1); await this.cargar(); }
    } finally {
      this.generando.set(false);
    }
  }

  abrirCorreccion(c: FilaCuota) {
    this.corrigiendo.set(c);
    this.formCorreccion.reset({ dueDate: c.dueDate, concept: c.concept });
  }

  cerrarCorreccion() { this.corrigiendo.set(null); }

  async guardarCorreccion() {
    const c = this.corrigiendo();
    if (!c || this.formCorreccion.invalid || this.guardando()) return;
    this.guardando.set(true);
    try {
      const v = this.formCorreccion.getRawValue();
      const r = await this.auth.llamar('PUT', `/api/fees/${c.id}`, { dueDate: v.dueDate, concept: v.concept.trim() }) as RespuestaApi;
      if (r.vencida) return;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo corregir la cuota' });
      if (r.ok) { this.cerrarCorreccion(); await this.cargar(false); return; }
      for (const e of r.datos.errores ?? []) {
        const campo = this.formCorreccion.get(e.campo);
        if (!campo) continue;
        campo.setErrors({ ...(campo.errors ?? {}), servidor: e.mensaje });
        campo.markAsTouched();
      }
    } finally {
      this.guardando.set(false);
    }
  }
}
