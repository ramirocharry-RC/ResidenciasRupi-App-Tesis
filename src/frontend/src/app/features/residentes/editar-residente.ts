import { Component, EventEmitter, Injectable, Input, OnChanges, Output, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import { mensajeDeCuota } from '../../shared/mensaje-cuota';
import { ResidenciasService, Unidad } from '../residencias/residencias.service';

/** Ficha como la devuelve GET /api/residents/{id}: con la cama vigente (nula si no tiene). */
export interface FichaResidente {
  id: number; firstName: string; lastName: string; documentNumber: string | null; phone: string | null; email: string | null;
  monthlyFeeAmount: number; isActive: boolean;
  bed: { bedId: number; bedNumber: string; roomId: number; roomNumber: string; unitId: number; unitName: string; startDate: string } | null;
}
interface CamaLibre { id: number; numero: string; habitacion: string; tipoHabitacion: string; }
interface ErrorCampo { campo: string; mensaje: string; }
interface RespuestaApi { ok: boolean; estado: number; vencida?: boolean; datos: { mensaje?: string; errores?: ErrorCampo[]; camas?: CamaLibre[]; vacio?: boolean } & Record<string, unknown>; }

/** Cuota: mayor a 0, hasta 2 decimales (coma o punto) y dentro de numeric(12,2). Sin separador de miles. */
const CUOTA = /^\d{1,10}([.,]\d{1,2})?$/;
/** La cuota mensual es mayor a 0 (decidido 18/12): "0", "0,00" y similares no valen. El formato lo controla CUOTA. */
const mayorACero = (c: AbstractControl): ValidationErrors | null => {
  const v = String(c.value ?? '').trim();
  return CUOTA.test(v) && Number(v.replace(',', '.')) <= 0 ? { cero: true } : null;
};
const noEnBlanco = (c: AbstractControl): ValidationErrors | null => String(c.value ?? '').trim() === '' ? { required: true } : null;
const seisNumeros = (c: AbstractControl): ValidationErrors | null =>
  typeof c.value === 'string' && c.value.trim().length > 0 && (c.value.match(/\d/g)?.length ?? 0) < 6 ? { pocosNumeros: true } : null;
/** Hoy en Argentina (UTC-3), como Caja. */
const hoy = () => new Date(Date.now() - 3 * 3600_000).toISOString().slice(0, 10);

@Injectable({ providedIn: 'root' })
export class EditarResidenteService {
  private readonly auth = inject(AuthService);
  /** Una acción que guarda a la vez: un segundo clic mientras hay una en curso no envía nada. */
  readonly ocupado = signal(false);

  private llamar(metodo: string, url: string, cuerpo?: unknown) { return this.auth.llamar(metodo, url, cuerpo) as Promise<RespuestaApi>; }

  async ficha(id: number): Promise<FichaResidente | null> {
    const r = await this.llamar('GET', `/api/residents/${id}`);
    if (r.vencida) return null;
    if (r.ok) return r.datos as unknown as FichaResidente;
    this.auth.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudo cargar la ficha' });
    return null;
  }

  async camasLibres(unidadId: number): Promise<CamaLibre[]> {
    const r = await this.llamar('GET', `/api/residents/available-beds?unitId=${unidadId}`);
    if (r.vencida) return [];
    if (r.ok && Array.isArray(r.datos.camas)) return r.datos.camas;
    this.auth.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudieron cargar las camas libres' });
    return [];
  }

  /** Guarda de a una a la vez y muestra el cartel con el mensaje del backend. Devuelve null si se ignoró (doble clic). */
  async guardar(metodo: string, url: string, cuerpo: unknown, porDefecto: string): Promise<RespuestaApi | null> {
    if (this.ocupado()) return null;
    this.ocupado.set(true);
    try {
      const r = await this.llamar(metodo, url, cuerpo);
      if (r.vencida) return r;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? porDefecto });
      return r;
    } finally {
      this.ocupado.set(false);
    }
  }
}

/**
 * Modificar la ficha y cambiar de cama (HU06d, CU12). Se abre desde la lista de residentes (permiso modificar).
 * Los mismos obligatorios, largos y formatos que el backend (ModificarResidenteValidator); el backend vuelve a validar todo.
 */
@Component({
  selector: 'app-editar-residente',
  standalone: false,
  template: `
    <section class="editar" aria-label="Ficha del residente">
      @if (ficha(); as r) {
        <h3>Ficha de {{ r.firstName }} {{ r.lastName }}</h3>
        @if (!r.isActive) {
          <p role="status">{{ r.firstName }} {{ r.lastName }} está dado de baja: no se puede modificar.</p>
        } @else {
          <form [formGroup]="form" (ngSubmit)="guardarFicha()" class="formulario">
            <mat-form-field appearance="outline">
              <mat-label>Nombre *</mat-label>
              <input matInput formControlName="firstName" maxlength="60" />
              @if (mensaje('firstName', 'El nombre es obligatorio'); as m) { <mat-error>{{ m }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Apellido *</mat-label>
              <input matInput formControlName="lastName" maxlength="60" />
              @if (mensaje('lastName', 'El apellido es obligatorio'); as m) { <mat-error>{{ m }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Documento</mat-label>
              <input matInput formControlName="documentNumber" maxlength="20" />
              @if (mensaje('documentNumber', 'Hasta 20 caracteres: letras, números, puntos y guiones'); as m) { <mat-error>{{ m }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Teléfono</mat-label>
              <input matInput type="tel" formControlName="phone" maxlength="30" />
              @if (mensaje('phone', 'Números, espacios, +, guiones y paréntesis (al menos 6 números)'); as m) { <mat-error>{{ m }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Email</mat-label>
              <input matInput type="email" formControlName="email" maxlength="120" />
              @if (mensaje('email', 'El email no tiene un formato válido'); as m) { <mat-error>{{ m }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Valor de la cuota *</mat-label>
              <input matInput formControlName="monthlyFeeAmount" inputmode="decimal" maxlength="16" placeholder="300,00" />
              @if (mensaje('monthlyFeeAmount', mensajeCuota()); as m) { <mat-error>{{ m }}</mat-error> }
            </mat-form-field>
            <small>* obligatorio</small>
            <div class="acciones">
              <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || servicio.ocupado()">Guardar ficha</button>
            </div>
          </form>

          <h4>Cama</h4>
          <p>Cama actual: {{ camaActual() }}</p>
          <form [formGroup]="formCama" (ngSubmit)="cambiarCama()" class="formulario">
            <mat-form-field appearance="outline">
              <mat-label>Residencia</mat-label>
              <mat-select formControlName="unitId">
                @for (u of residencias(); track u.id) { <mat-option [value]="u.id">{{ u.name }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Cama libre</mat-label>
              <mat-select formControlName="bedId">
                @for (c of camasLibres(); track c.id) { <mat-option [value]="c.id">{{ c.rotulo }}</mat-option> }
              </mat-select>
              @if (formCama.controls.bedId.hasError('servidor')) { <mat-error>{{ formCama.controls.bedId.getError('servidor') }}</mat-error> }
            </mat-form-field>
            @if (avisoCamas()) { <p role="status">{{ avisoCamas() }}</p> }
            <rupi-fecha etiqueta="Fecha del cambio *" formControlName="startDate"
              [error]="formCama.controls.startDate.hasError('servidor') ? formCama.controls.startDate.getError('servidor') : 'La fecha del cambio es obligatoria'" />
            <div class="acciones">
              <button mat-flat-button color="primary" type="submit" [disabled]="formCama.invalid || servicio.ocupado()">Cambiar de cama</button>
            </div>
          </form>
        }
      } @else if (cargando()) {
        <p>Cargando la ficha…</p>
      }
      <div class="acciones"><button mat-button type="button" (click)="cerrado.emit()">Cerrar</button></div>
    </section>
  `,
  styles: `
    .editar { border: 1px solid #ccc; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
    .formulario { display: flex; flex-direction: column; gap: 4px; max-width: 420px; }
    .acciones { display: flex; gap: 8px; flex-wrap: wrap; margin: 4px 0; }
  `,
})
export class EditarResidente implements OnChanges {
  /** Mensaje específico de la cuota según lo escrito (formato, decimales, tope o mayor a 0). */
  mensajeCuota(): string { return mensajeDeCuota(this.form.controls.monthlyFeeAmount.value) ?? 'El valor de la cuota no es válido'; }

  readonly servicio = inject(EditarResidenteService);
  private readonly residenciasService = inject(ResidenciasService);
  private readonly fb = inject(FormBuilder).nonNullable;

  @Input({ required: true }) residenteId!: number;
  /** Se guardó la ficha o se cambió de cama: la lista se vuelve a pedir. */
  @Output() readonly guardado = new EventEmitter<void>();
  @Output() readonly cerrado = new EventEmitter<void>();

  readonly ficha = signal<FichaResidente | null>(null);
  readonly cargando = signal(true);
  readonly residencias = signal<Unidad[]>([]);
  private readonly camas = signal<CamaLibre[]>([]);
  readonly camasLibres = computed(() => this.camas().map((c) => ({ id: c.id, rotulo: `${c.habitacion}-${c.numero} (${c.tipoHabitacion})` })));
  readonly avisoCamas = signal('');

  readonly form = this.fb.group({
    firstName: ['', [noEnBlanco, Validators.maxLength(60)]],
    lastName: ['', [noEnBlanco, Validators.maxLength(60)]],
    documentNumber: ['', [Validators.maxLength(20), Validators.pattern(/^\s*[A-Za-z0-9.-]*\s*$/)]],
    phone: ['', [Validators.maxLength(30), Validators.pattern(/^[0-9+()\- ]*$/), seisNumeros]],
    email: ['', [Validators.maxLength(120), Validators.pattern(/^\s*([^@\s]+@[^@\s]+\.[^@\s]+)?\s*$/)]],
    monthlyFeeAmount: ['', [Validators.required, Validators.pattern(CUOTA), mayorACero]],
  });
  readonly formCama = this.fb.group({
    unitId: [null as number | null, Validators.required],
    bedId: [null as number | null, Validators.required],
    startDate: [hoy(), Validators.required],
  });

  readonly camaActual = computed(() => {
    const b = this.ficha()?.bed;
    if (!b) return 'sin cama';
    const [a, m, d] = b.startDate.split('-');
    return `${b.roomNumber}-${b.bedNumber} (${b.unitName}) desde ${d}/${m}/${a}`;
  });

  constructor() {
    this.formCama.controls.unitId.valueChanges.subscribe((id) => {
      this.formCama.controls.bedId.setValue(null);
      this.camas.set([]);
      this.avisoCamas.set('');
      if (id !== null) void this.cargarCamas(id);
    });
    void this.cargarResidencias();
  }

  ngOnChanges() { void this.cargar(); }

  private async cargarResidencias() {
    const unidades = await this.residenciasService.listar(false);
    this.residencias.set(unidades.filter((u) => u.isActive && u.unitType === 'residencia'));
  }

  private async cargar() {
    this.cargando.set(true);
    const f = await this.servicio.ficha(this.residenteId);
    this.cargando.set(false);
    this.ficha.set(f);
    if (!f) return;
    this.form.reset({
      firstName: f.firstName, lastName: f.lastName, documentNumber: f.documentNumber ?? '', phone: f.phone ?? '', email: f.email ?? '',
      monthlyFeeAmount: String(f.monthlyFeeAmount).replace('.', ','),
    });
    // 1000,5 se muestra como 1000,50: siempre 2 decimales.
    this.form.controls.monthlyFeeAmount.setValue(f.monthlyFeeAmount.toFixed(2).replace('.', ','));
  }

  private async cargarCamas(unidadId: number) {
    const camas = await this.servicio.camasLibres(unidadId);
    if (this.formCama.controls.unitId.value !== unidadId) return; // eligió otra residencia mientras tanto
    this.camas.set(camas);
    this.avisoCamas.set(camas.length === 0 ? 'La residencia no tiene camas libres' : '');
  }

  /** Mensaje junto al campo: primero el del backend, después el del formulario. */
  mensaje(campo: keyof typeof this.form.controls, delFormulario: string): string | null {
    const c = this.form.controls[campo];
    if (!c.errors || !(c.touched || c.dirty)) return null;
    return c.errors['servidor'] ?? delFormulario;
  }

  async guardarFicha() {
    if (this.form.invalid || this.servicio.ocupado()) return;
    const v = this.form.getRawValue();
    const opcional = (s: string) => (s.trim() === '' ? null : s.trim());
    const r = await this.servicio.guardar('PUT', `/api/residents/${this.residenteId}`, {
      firstName: v.firstName.trim(), lastName: v.lastName.trim(), documentNumber: opcional(v.documentNumber), phone: opcional(v.phone),
      email: opcional(v.email),
      // Texto ya validado (hasta 10 dígitos y 2 decimales): el número se serializa exacto y el backend lo lee como decimal.
      monthlyFeeAmount: Number(v.monthlyFeeAmount.replace(',', '.')),
    }, 'No se pudo modificar la ficha');
    if (r === null) return;
    if (r.ok) {
      await this.cargar();
      this.guardado.emit();
      return;
    }
    for (const e of r.datos.errores ?? []) {
      const c = this.form.get(e.campo);
      if (!c) continue;
      c.setErrors({ ...(c.errors ?? {}), servidor: e.mensaje });
      c.markAsTouched();
    }
  }

  async cambiarCama() {
    if (this.formCama.invalid || this.servicio.ocupado()) return;
    const v = this.formCama.getRawValue();
    const r = await this.servicio.guardar('POST', `/api/residents/${this.residenteId}/change-bed`, { bedId: v.bedId, startDate: v.startDate },
      'No se pudo cambiar de cama');
    if (r === null) return;
    if (r.ok) {
      this.formCama.reset({ unitId: null, bedId: null, startDate: hoy() });
      this.camas.set([]);
      await this.cargar();
      this.guardado.emit();
      return;
    }
    if (r.estado === 400) {
      for (const e of r.datos.errores ?? []) {
        const c = this.formCama.get(e.campo);
        if (!c) continue;
        c.setErrors({ ...(c.errors ?? {}), servidor: e.mensaje });
        c.markAsTouched();
      }
      return;
    }
    // Cama ocupada, deshabilitada o residencia inactiva: se vuelve a pedir lo que sigue libre y se pide elegir otra.
    const unidad = v.unitId;
    this.formCama.controls.bedId.setValue(null, { emitEvent: false });
    if (unidad !== null) await this.cargarCamas(unidad);
  }
}
