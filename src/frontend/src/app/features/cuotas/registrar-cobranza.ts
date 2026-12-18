import { Component, computed, inject, signal } from '@angular/core';
import { ErrorStateMatcher } from '@angular/material/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { hoyEnCordoba } from '../../shared/fecha';
import { AuthService } from '../../core/auth.service';

interface Unidad { id: number; name: string; }
interface Operacion { id: number; name: string; isCash: boolean; }
interface Moneda { id: number; code: string; name: string; }
interface Cuenta { id: number; name: string; }
interface Contexto {
  residentId: number; residentName: string; isActive: boolean; businessUnitId: number | null; balance: number;
  units: Unidad[]; operations: Operacion[]; currencies: Moneda[]; bankAccounts: Cuenta[];
}
interface ErrorCampo { campo: string; mensaje: string; }
interface RespuestaApi { ok: boolean; vencida?: boolean; datos: { mensaje?: string; errores?: ErrorCampo[]; id?: number }; }

/** Hoy en Córdoba (UTC-3, sin horario de verano), igual que el backend. */
const hoy = () => new Date(Date.now() - 3 * 3600_000).toISOString().slice(0, 10);
const IMPORTE = /^\d{1,10}([.,]\d{1,2})?$/;
const aNumero = (v: unknown) => Number(String(v ?? '').trim().replace(',', '.'));
const sinTexto = (c: AbstractControl): ValidationErrors | null => (String(c.value ?? '').trim() === '' ? { required: true } : null);

/** Importe de la cobranza: mayor a 0, hasta 2 decimales y 10 enteros (el mismo criterio que el servidor). */
function importeValido(c: AbstractControl): ValidationErrors | null {
  const v = String(c.value ?? '').trim();
  if (v === '') return { required: true };
  if (/^-\s*\d+([.,]\d+)?$/.test(v)) return { cero: true };
  if (!/^[\d.,]+$/.test(v) || (v.match(/[.,]/g) ?? []).length > 1) return { formato: true };
  if (/[.,]\d{3,}$/.test(v)) return { decimales: true };
  if (!IMPORTE.test(v)) return { tope: true };
  return aNumero(v) > 0 ? null : { cero: true };
}

const NOMBRES_MESES = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];
const ANIO_MIN = 2000;
const ANIO_MAX = 2100;

/**
 * Registrar cobranza (HU07b1, CU19): el ingreso en caja y el pago en la cuenta corriente de un residente. Ruta /cuotas/cobranza/:id (cuotas, modificar).
 * El servidor vuelve a validar todo. Al registrar pasa a «Aplicar cobranza» (HU07b2), donde se reparte entre cuotas o se deja sin aplicar.
 */
@Component({
  selector: 'app-registrar-cobranza',
  standalone: false,
  // El error de un campo se ve en cuanto se escribe algo, sin esperar a salir del campo.
  providers: [{ provide: ErrorStateMatcher, useValue: { isErrorState: (c: AbstractControl | null) => !!c && c.invalid && (c.dirty || c.touched) } }],
  template: `
    <mat-card class="cobranza">
      <mat-card-header><mat-card-title>Registrar cobranza</mat-card-title></mat-card-header>
      <mat-card-content>
        @if (cargando()) {
          <p>Cargando…</p>
        } @else if (errorCarga(); as e) {
          <p class="error" role="alert">{{ e }}</p>
          <a mat-button routerLink="/cuotas">Volver a Cuotas</a>
        } @else if (contexto(); as c) {
          <h3>{{ c.residentName }}@if (!c.isActive) { <span class="inactivo"> (dado de baja)</span> }</h3>
          <p class="saldo">{{ textoSaldo() }}</p>
          @if (puedeModificar()) {
            <form [formGroup]="form" (ngSubmit)="registrar()" class="formulario">
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Unidad de gestión *</mat-label>
                <mat-select formControlName="businessUnitId">
                  @for (u of c.units; track u.id) { <mat-option [value]="u.id">{{ u.name }}</mat-option> }
                </mat-select>
                @if (mensaje('businessUnitId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Operación *</mat-label>
                <mat-select formControlName="cashOperationId">
                  @for (o of c.operations; track o.id) { <mat-option [value]="o.id">{{ o.name }}</mat-option> }
                </mat-select>
                @if (mensaje('cashOperationId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Moneda *</mat-label>
                <mat-select formControlName="currencyId">
                  @for (m of c.currencies; track m.id) { <mat-option [value]="m.id">{{ m.code }} · {{ m.name }}</mat-option> }
                </mat-select>
                @if (mensaje('currencyId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <rupi-fecha etiqueta="Fecha *" [dinamico]="true" formControlName="movementDate" [maxima]="fechaMaxima" [error]="mensaje('movementDate')" />
              <div class="periodo">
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
              </div>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Importe *</mat-label>
                <input matInput formControlName="amount" inputmode="decimal" maxlength="16" placeholder="200,00" />
                @if (mensaje('amount'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              @if (operacion(); as o) {
                @if (o.isCash) {
                  <mat-form-field appearance="outline" subscriptSizing="dynamic">
                    <mat-label>Nº de planilla *</mat-label>
                    <input matInput formControlName="receiptNumber" maxlength="20" />
                    @if (mensaje('receiptNumber'); as m) { <mat-error>{{ m }}</mat-error> }
                  </mat-form-field>
                } @else {
                  <mat-form-field appearance="outline" subscriptSizing="dynamic">
                    <mat-label>Cuenta bancaria *</mat-label>
                    <mat-select formControlName="bankAccountId">
                      @for (b of c.bankAccounts; track b.id) { <mat-option [value]="b.id">{{ b.name }}</mat-option> }
                    </mat-select>
                    @if (mensaje('bankAccountId'); as m) { <mat-error>{{ m }}</mat-error> }
                  </mat-form-field>
                  <mat-form-field appearance="outline" subscriptSizing="dynamic">
                    <mat-label>Nº de planilla (opcional)</mat-label>
                    <input matInput formControlName="receiptNumber" maxlength="20" />
                  </mat-form-field>
                }
              }
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Observaciones (opcional)</mat-label>
                <textarea matInput formControlName="observations" maxlength="500" rows="2"></textarea>
                @if (mensaje('observations'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <small>* obligatorio</small>
              <div class="acciones">
                <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || enviando()">Registrar cobranza</button>
                <a mat-button routerLink="/cuotas">Cancelar</a>
              </div>
            </form>
          } @else {
            <p>No tenés permiso para registrar cobranzas.</p>
          }
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .formulario { display: flex; flex-direction: column; gap: 4px; max-width: 420px; }
    .periodo { display: flex; gap: 8px; flex-wrap: wrap; }
    .periodo mat-form-field { flex: 1 1 140px; }
    .acciones { display: flex; gap: 8px; flex-wrap: wrap; margin-top: 8px; }
    .error { color: #b00020; }
    .inactivo { color: #777; font-weight: normal; }
    .saldo { font-weight: 600; }
  `,
})
export class RegistrarCobranza {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly ruta = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly meses = NOMBRES_MESES.map((nombre, i) => ({ numero: i + 1, nombre }));
  readonly anios = Array.from({ length: ANIO_MAX - ANIO_MIN + 1 }, (_, i) => ANIO_MIN + i);
  readonly contexto = signal<Contexto | null>(null);
  readonly errorCarga = signal<string | null>(null);
  readonly cargando = signal(true);
  readonly enviando = signal(false);
  private readonly operacionElegida = signal<number | null>(null);
  private readonly residenteId = Number(this.ruta.snapshot.paramMap.get('id'));

  /** "aaaa-mm" elegido con los dos selects. */
  periodo() {
    const v = this.form.getRawValue();
    return `${v.periodYear}-${String(v.periodMonth).padStart(2, '0')}`;
  }

  /** La fecha de la cobranza no puede ser futura más allá de un año (el servidor lo controla igual). */
  readonly fechaMaxima = (() => { const h = hoyEnCordoba(); return new Date(h.getFullYear() + 1, h.getMonth(), h.getDate()); })();
  readonly operacion = computed(() => this.contexto()?.operations.find((o) => o.id === this.operacionElegida()) ?? null);
  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'cuotas' && m.canModify));
  });
  readonly textoSaldo = computed(() => {
    const b = this.contexto()?.balance ?? 0;
    const pesos = (n: number) => n.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    return b > 0 ? `Debe $ ${pesos(b)}` : b < 0 ? `Saldo a favor $ ${pesos(-b)}` : 'Sin deuda';
  });

  readonly form = this.fb.group({
    businessUnitId: this.fb.control<number | null>(null, Validators.required),
    cashOperationId: this.fb.control<number | null>(null, Validators.required),
    currencyId: this.fb.control<number | null>(null, Validators.required),
    movementDate: this.fb.control<string>(hoy(), Validators.required),
    periodMonth: this.fb.control<number | null>(Number(hoy().slice(5, 7)), Validators.required),
    periodYear: this.fb.control<number | null>(Number(hoy().slice(0, 4)), Validators.required),
    amount: this.fb.control<string>('', importeValido),
    bankAccountId: this.fb.control<number | null>(null),
    receiptNumber: this.fb.control<string>(''),
    observations: this.fb.control<string>('', Validators.maxLength(500)),
  });

  constructor() {
    // El período llega por la dirección ("aaaa-mm"); si no es válido o está fuera de 2000-2100 se queda el mes actual.
    const m = /^(\d{4})-(0[1-9]|1[0-2])/.exec(this.ruta.snapshot.queryParamMap.get('period') ?? '');
    if (m && Number(m[1]) >= ANIO_MIN && Number(m[1]) <= ANIO_MAX) this.form.patchValue({ periodYear: Number(m[1]), periodMonth: Number(m[2]) });
    this.form.controls.cashOperationId.valueChanges.subscribe((id) => { this.operacionElegida.set(id); this.ajustarReglas(); });
    void this.cargar();
  }

  private async cargar() {
    // Un id que no es un entero positivo no puede ser de ningún residente: no se pide nada.
    if (!/^[1-9]\d{0,8}$/.test(this.ruta.snapshot.paramMap.get('id') ?? '')) { this.cargando.set(false); this.errorCarga.set('El residente no existe'); return; }
    const r = await this.auth.llamar('GET', `/api/residents/${this.residenteId}/collections/context`) as unknown as { ok: boolean; estado?: number; vencida?: boolean; datos: Contexto & { mensaje?: string } };
    if (r.vencida) return;
    this.cargando.set(false);
    if (!r.ok) { this.errorCarga.set(r.datos.mensaje ?? (r.estado === 404 ? 'El residente no existe' : 'No se pudo cargar el residente')); return; }
    const c = r.datos;
    this.contexto.set(c);
    const pesos = c.currencies.find((m) => m.code === 'ARS') ?? (c.currencies.length === 1 ? c.currencies[0] : null);
    this.form.patchValue({ businessUnitId: c.businessUnitId, currencyId: pesos?.id ?? null });
    this.ajustarReglas();
  }

  /** Efectivo: planilla obligatoria. Banco: cuenta obligatoria y planilla opcional (CA3). */
  private ajustarReglas() {
    const f = this.form.controls;
    const o = this.operacion();
    f.receiptNumber.setValidators(o?.isCash ? [sinTexto, Validators.maxLength(20)] : [Validators.maxLength(20)]);
    f.bankAccountId.setValidators(o && !o.isCash ? [Validators.required] : []);
    f.receiptNumber.updateValueAndValidity({ emitEvent: false });
    f.bankAccountId.updateValueAndValidity({ emitEvent: false });
    // Si el botón queda deshabilitado por la planilla (efectivo) o la cuenta (banco), el motivo se ve apenas se elige la operación.
    if (o) { f.receiptNumber.markAsTouched(); if (!o.isCash) f.bankAccountId.markAsTouched(); }
  }

  /** Mensaje junto al campo: primero el del servidor, después el del formulario. */
  mensaje(campo: keyof RegistrarCobranza['form']['controls']): string | null {
    const c = this.form.controls[campo];
    if (!c.errors || !(c.touched || c.dirty)) return null;
    if (c.errors['servidor']) return c.errors['servidor'];
    if (c.errors['formato']) return 'Ingresá solo números, con coma o punto para los decimales (ej. 200,50)';
    if (c.errors['decimales']) return 'El importe admite hasta 2 decimales';
    if (c.errors['tope']) return 'El importe no puede superar 9.999.999.999,99';
    if (c.errors['cero']) return 'El importe debe ser mayor a 0';
    if (c.errors['required']) {
      const nombres: Record<string, string> = {
        businessUnitId: 'La unidad de gestión es obligatoria', cashOperationId: 'La operación es obligatoria', currencyId: 'La moneda es obligatoria',
        movementDate: 'La fecha es obligatoria', amount: 'El importe es obligatorio',
        bankAccountId: 'Elegí la cuenta bancaria del cobro', receiptNumber: 'Falta el nº de planilla (solo el cobro bancario puede ir sin planilla)',
      };
      return nombres[campo] ?? 'Dato obligatorio';
    }
    return c.errors['maxlength'] ? 'Es demasiado largo' : null;
  }

  async registrar() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.enviando()) return;
    this.enviando.set(true);
    try {
      const v = this.form.getRawValue();
      const o = this.operacion();
      const texto = (t: string | null) => ((t ?? '').trim() === '' ? null : (t ?? '').trim());
      const r = await this.auth.llamar('POST', `/api/residents/${this.residenteId}/collections`, {
        businessUnitId: v.businessUnitId, cashOperationId: v.cashOperationId, currencyId: v.currencyId, movementDate: v.movementDate,
        period: `${this.periodo()}-01`, amount: aNumero(v.amount), bankAccountId: o && !o.isCash ? v.bankAccountId : null,
        receiptNumber: texto(v.receiptNumber), observations: texto(v.observations),
      }) as RespuestaApi;
      if (r.vencida) return;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo registrar la cobranza' });
      if (r.ok) { await this.router.navigateByUrl(r.datos.id ? `/cuotas/aplicar/${r.datos.id}` : '/cuotas'); return; }
      for (const e of r.datos.errores ?? []) {
        const campo = this.form.get(e.campo);
        if (!campo) continue;
        campo.setErrors({ ...(campo.errors ?? {}), servidor: e.mensaje });
        campo.markAsTouched();
      }
    } finally {
      this.enviando.set(false);
    }
  }
}
