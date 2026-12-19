import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import { mensajeDeCuota } from '../../shared/mensaje-cuota';
import { AltaResidentePedido, AltaResidenteService, CamaLibre } from './alta-residente.service';
import { ResidenciasService, Unidad } from '../residencias/residencias.service';

/** Opción de un selector encadenado (Habitación o Cama). */
export interface Opcion { id: number; rotulo: string; }

/** Un obligatorio no puede ser solo espacios (el backend lo recorta y lo exige igual). */
const noEnBlanco = (c: AbstractControl): ValidationErrors | null =>
  typeof c.value === 'string' && c.value.length > 0 && c.value.trim().length === 0 ? { required: true } : null;

/** Teléfono: si se carga, al menos 6 números (como el backend). */
const seisNumeros = (c: AbstractControl): ValidationErrors | null =>
  typeof c.value === 'string' && c.value.trim().length > 0 && (c.value.match(/\d/g)?.length ?? 0) < 6 ? { pocosNumeros: true } : null;

/** Cuota: mayor a 0, hasta 2 decimales (coma o punto) y dentro de numeric(12,2). Sin separador de miles. */
const CUOTA = /^\d{1,10}([.,]\d{1,2})?$/;
/** La cuota mensual es mayor a 0 (decidido 18/12): "0", "0,00" y similares no valen. El formato lo controla CUOTA. */
const mayorACero = (c: AbstractControl): ValidationErrors | null => {
  const v = String(c.value ?? '').trim();
  return CUOTA.test(v) && Number(v.replace(',', '.')) <= 0 ? { cero: true } : null;
};

/**
 * P-03 Alta de residente (HU06b, CU11). Visible para el Administrador o con permiso "modificar" en residentes
 * (los dos endpoints lo piden). Cama elegida por lista encadenada Residencia, Habitación, Cama: solo camas libres.
 * El backend vuelve a validar todo y rechaza una cama ocupada con "Esa cama está ocupada".
 */
@Component({
  selector: 'app-alta-residente',
  standalone: false,
  template: `
    @if (puedeModificar()) {
      <mat-card class="alta-residente">
        <mat-card-header><mat-card-title>Alta de residente</mat-card-title></mat-card-header>
        <mat-card-content>
          <form [formGroup]="form" (ngSubmit)="guardar()">
            <div class="columnas">
              <div class="columna">
                <mat-form-field appearance="outline">
                  <mat-label>Nombre</mat-label>
                  <input matInput formControlName="firstName" maxlength="60" />
                  @if (form.controls.firstName.hasError('servidor')) {
                    <mat-error>{{ form.controls.firstName.getError('servidor') }}</mat-error>
                  } @else if (form.controls.firstName.invalid) {
                    <mat-error>El nombre es obligatorio (hasta 60 caracteres)</mat-error>
                  }
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Apellido</mat-label>
                  <input matInput formControlName="lastName" maxlength="60" />
                  @if (form.controls.lastName.hasError('servidor')) {
                    <mat-error>{{ form.controls.lastName.getError('servidor') }}</mat-error>
                  } @else if (form.controls.lastName.invalid) {
                    <mat-error>El apellido es obligatorio (hasta 60 caracteres)</mat-error>
                  }
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Documento</mat-label>
                  <input matInput formControlName="documentNumber" maxlength="20" />
                  @if (form.controls.documentNumber.hasError('servidor')) {
                    <mat-error>{{ form.controls.documentNumber.getError('servidor') }}</mat-error>
                  } @else if (form.controls.documentNumber.invalid) {
                    <mat-error>Hasta 20 caracteres: letras, números, puntos y guiones</mat-error>
                  }
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Teléfono</mat-label>
                  <input matInput type="tel" formControlName="phone" maxlength="30" />
                  @if (form.controls.phone.hasError('servidor')) {
                    <mat-error>{{ form.controls.phone.getError('servidor') }}</mat-error>
                  } @else if (form.controls.phone.invalid) {
                    <mat-error>Números, espacios, +, guiones y paréntesis (al menos 6 números)</mat-error>
                  }
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Email</mat-label>
                  <input matInput type="email" formControlName="email" maxlength="120" />
                  @if (form.controls.email.hasError('servidor')) {
                    <mat-error>{{ form.controls.email.getError('servidor') }}</mat-error>
                  } @else if (form.controls.email.invalid) {
                    <mat-error>El email no tiene un formato válido</mat-error>
                  }
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Valor de la cuota</mat-label>
                  <input matInput formControlName="monthlyFeeAmount" inputmode="decimal" maxlength="16" placeholder="300,00" />
                  @if (form.controls.monthlyFeeAmount.hasError('servidor')) {
                    <mat-error>{{ form.controls.monthlyFeeAmount.getError('servidor') }}</mat-error>
                  } @else if (form.controls.monthlyFeeAmount.invalid) {
                    <mat-error>{{ mensajeCuota() }}</mat-error>
                  }
                </mat-form-field>
              </div>

              <div class="columna">
                <mat-form-field appearance="outline">
                  <mat-label>Residencia</mat-label>
                  <mat-select formControlName="unitId">
                    @for (u of residencias(); track u.id) { <mat-option [value]="u.id">{{ u.name }}</mat-option> }
                  </mat-select>
                  @if (form.controls.unitId.invalid) { <mat-error>Elegí una residencia</mat-error> }
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Habitación</mat-label>
                  <mat-select formControlName="roomId">
                    @for (h of habitaciones(); track h.id) { <mat-option [value]="h.id">{{ h.rotulo }}</mat-option> }
                  </mat-select>
                  @if (form.controls.roomId.invalid) { <mat-error>Elegí una habitación</mat-error> }
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Cama</mat-label>
                  <mat-select formControlName="bedId">
                    @for (c of camasDeHabitacion(); track c.id) { <mat-option [value]="c.id">{{ c.rotulo }}</mat-option> }
                  </mat-select>
                  @if (form.controls.bedId.hasError('servidor')) {
                    <mat-error>{{ form.controls.bedId.getError('servidor') }}</mat-error>
                  } @else if (form.controls.bedId.invalid) {
                    <mat-error>Elegí una cama libre</mat-error>
                  }
                </mat-form-field>
                <rupi-fecha etiqueta="Fecha de inicio" formControlName="startDate"
                  [error]="form.controls.startDate.hasError('servidor') ? form.controls.startDate.getError('servidor') : 'La fecha de ingreso es obligatoria'" />
                @if (avisoCamas()) { <p class="aviso" role="status">{{ avisoCamas() }}</p> }
                @if (cargoResidencias() && residencias().length === 0) {
                  <p class="aviso" role="status">No hay residencias activas para elegir.</p>
                }
              </div>
            </div>
            <div class="barra">
              <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || servicio.ocupado()">Guardar alta</button>
              <button mat-button type="button" [disabled]="servicio.ocupado()" (click)="cancelar()">Cancelar</button>
            </div>
          </form>
        </mat-card-content>
      </mat-card>
    }
  `,
  styles: `
    .alta-residente { margin: 12px 0; }
    .columnas { display: flex; flex-wrap: wrap; gap: 24px; }
    .columna { display: flex; flex-direction: column; flex: 1 1 260px; max-width: 360px; }
    .barra { display: flex; gap: 12px; align-items: center; margin: 8px 0; }
    .aviso { color: #b00020; margin: 0 0 8px; }
  `,
})
export class AltaResidente {
  /** Mensaje específico de la cuota según lo escrito (formato, decimales, tope o mayor a 0). */
  mensajeCuota(): string { return mensajeDeCuota(this.form.controls.monthlyFeeAmount.value) ?? 'El valor de la cuota no es válido'; }

  private readonly auth = inject(AuthService);
  private readonly residenciasService = inject(ResidenciasService);
  readonly servicio = inject(AltaResidenteService);

  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'residentes' && m.canModify));
  });

  /** Residencias activas (los kioscos no se ofrecen: el selector es de residencias). */
  readonly residencias = signal<Unidad[]>([]);
  readonly cargoResidencias = signal(false);
  /** Camas libres de la residencia elegida, tal como las devuelve el backend. */
  private readonly camas = signal<CamaLibre[]>([]);
  private readonly habitacionElegida = signal<number | null>(null);
  /** Mensaje del backend cuando la residencia no tiene camas libres (o no se pudieron cargar). */
  readonly avisoCamas = signal('');

  /** Habitaciones con al menos una cama libre, en el orden del backend. */
  readonly habitaciones = computed<Opcion[]>(() => {
    const vistas = new Map<number, Opcion>();
    for (const c of this.camas())
      if (!vistas.has(c.habitacionId)) vistas.set(c.habitacionId, { id: c.habitacionId, rotulo: `${c.habitacion} (${c.tipoHabitacion})` });
    return [...vistas.values()];
  });
  readonly camasDeHabitacion = computed<Opcion[]>(() => this.camas()
    .filter((c) => c.habitacionId === this.habitacionElegida())
    .map((c) => ({ id: c.id, rotulo: `${c.habitacion}-${c.numero} (libre)` })));

  private readonly fb = inject(FormBuilder).nonNullable;
  /** Mismos obligatorios, largos y formatos que AltaResidenteValidator del backend. Un opcional vacío o en blanco se envía como nulo. */
  readonly form = this.fb.group({
    firstName: ['', [Validators.required, Validators.maxLength(60), noEnBlanco]],
    lastName: ['', [Validators.required, Validators.maxLength(60), noEnBlanco]],
    documentNumber: ['', [Validators.maxLength(20), Validators.pattern(/^\s*[A-Za-z0-9.-]*\s*$/)]],
    phone: ['', [Validators.maxLength(30), Validators.pattern(/^[0-9+()\- ]+$/), seisNumeros]],
    email: ['', [Validators.maxLength(120), Validators.pattern(/^\s*([^@\s]+@[^@\s]+\.[^@\s]+)?\s*$/)]],
    monthlyFeeAmount: ['', [Validators.required, Validators.pattern(CUOTA), mayorACero]],
    unitId: [null as number | null, Validators.required],
    roomId: [null as number | null, Validators.required],
    bedId: [null as number | null, Validators.required],
    startDate: ['', Validators.required],
  });

  constructor() {
    const c = this.form.controls;
    // Lista encadenada: cambiar la residencia borra habitación y cama y pide sus camas libres; cambiar la habitación borra la cama.
    c.unitId.valueChanges.subscribe((id) => {
      c.roomId.setValue(null);
      this.camas.set([]);
      this.avisoCamas.set('');
      if (id !== null) void this.cargarCamas(id);
    });
    c.roomId.valueChanges.subscribe((id) => {
      this.habitacionElegida.set(id);
      c.bedId.setValue(null);
    });
    if (this.puedeModificar()) void this.cargarResidencias();
  }

  async cargarResidencias() {
    const unidades = await this.residenciasService.listar(false);
    this.residencias.set(unidades.filter((u) => u.isActive && u.unitType === 'residencia'));
    this.cargoResidencias.set(true);
  }

  /** Pide las camas libres; si mientras tanto se eligió otra residencia, descarta la respuesta vieja. */
  async cargarCamas(unidadId: number) {
    const r = await this.servicio.camasLibres(unidadId);
    if (this.form.controls.unitId.value !== unidadId) return;
    this.camas.set(r.camas);
    this.avisoCamas.set(r.camas.length === 0 ? r.mensaje : '');
  }

  cancelar() {
    this.form.reset();
  }

  async guardar() {
    if (this.form.invalid || this.form.disabled || this.servicio.ocupado()) return;
    const v = this.form.getRawValue();
    const opcional = (s: string) => (s.trim() === '' ? null : s.trim());
    const pedido: AltaResidentePedido = {
      firstName: v.firstName.trim(),
      lastName: v.lastName.trim(),
      documentNumber: opcional(v.documentNumber),
      phone: opcional(v.phone),
      email: opcional(v.email),
      // Texto ya validado (hasta 12 dígitos y 2 decimales): el número se serializa exacto y el backend lo lee como decimal.
      monthlyFeeAmount: Number(v.monthlyFeeAmount.replace(',', '.')),
      bedId: v.bedId!,
      startDate: v.startDate,
    };
    const unidadId = v.unitId!;
    // Todo el formulario queda deshabilitado mientras guarda: no se pueden cambiar los datos a mitad del pedido.
    // Sin emitir eventos, para que la lista encadenada (Residencia, Habitación, Cama) no se borre.
    this.form.disable({ emitEvent: false });
    let r;
    try {
      r = await this.servicio.darDeAlta(pedido);
    } finally {
      this.form.enable({ emitEvent: false });
    }

    if (r.ok) {
      // Formulario limpio para otra alta en la misma residencia; la cama asignada ya no vuelve en la lista.
      this.form.reset();
      this.form.controls.unitId.setValue(unidadId);
      return;
    }

    if (r.estado === 409 && r.errores.some((e) => e.campo === 'documentNumber')) {
      // DNI repetido: el error va junto al documento y no se toca la cama elegida.
      for (const e of r.errores) this.marcar(e.campo, e.mensaje);
      return;
    }

    if (r.estado === 404 || r.estado === 409) {
      // Cama ocupada, deshabilitada o inexistente, o residencia inactiva: el error va junto al campo Cama
      // y la lista se actualiza con las camas que siguen libres, sin perder los datos personales.
      await this.cargarCamas(unidadId);
      const habitacion = this.form.controls.roomId;
      if (!this.habitaciones().some((h) => h.id === habitacion.value)) habitacion.setValue(null);
      this.marcar('bedId', r.mensaje);
      return;
    }

    // 400: cada error del backend junto a su campo (`campo` es el nombre del JSON del pedido).
    for (const e of r.errores) this.marcar(e.campo, e.mensaje);
  }

  private marcar(campo: string, mensaje: string) {
    const control = this.form.get(campo);
    if (!control) return;
    if (campo === 'bedId') control.setValue(null, { emitEvent: false });
    control.setErrors({ ...control.errors, servidor: mensaje });
    control.markAsTouched();
  }
}
