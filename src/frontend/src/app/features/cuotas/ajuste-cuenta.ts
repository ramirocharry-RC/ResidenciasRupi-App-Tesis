import { Component, computed, inject, signal } from '@angular/core';
import { ErrorStateMatcher } from '@angular/material/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { hoyEnCordoba } from '../../shared/fecha';

interface ErrorCampo { campo: string; mensaje: string; }
interface RespuestaApi { ok: boolean; estado?: number; vencida?: boolean; datos: { mensaje?: string; errores?: ErrorCampo[]; residentName?: string; balance?: number }; }

const CONCEPTO_MAXIMO = 80;
const IMPORTE = /^\d{1,10}([.,]\d{1,2})?$/;
const aNumero = (v: unknown) => Number(String(v ?? '').trim().replace(',', '.'));
const pesos = (n: number) => `$ ${n.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
/** Hoy en Córdoba como «aaaa-mm-dd». */
const hoy = () => { const d = hoyEnCordoba(); return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; };
const conTexto = (c: AbstractControl): ValidationErrors | null => (String(c.value ?? '').trim() === '' ? { required: true } : null);

/** Importe: mayor a 0, hasta 2 decimales y 10 enteros (el mismo criterio que el servidor). */
function importeValido(c: AbstractControl): ValidationErrors | null {
  const v = String(c.value ?? '').trim();
  if (v === '') return { required: true };
  if (/^-\s*\d+([.,]\d+)?$/.test(v)) return { cero: true };
  if (!/^[\d.,]+$/.test(v) || (v.match(/[.,]/g) ?? []).length > 1) return { formato: true };
  if (/[.,]\d{3,}$/.test(v)) return { decimales: true };
  if (!IMPORTE.test(v)) return { tope: true };
  return aNumero(v) > 0 ? null : { cero: true };
}

/**
 * Cargar a mano un descuento o un interés en la cuenta corriente de un residente (HU15, CU20). Ruta /cuotas/ajuste/:id (cuotas, modificar).
 * Un descuento no puede superar lo que debe el residente; el servidor vuelve a validar todo. No hay cálculo automático.
 */
@Component({
  selector: 'app-ajuste-cuenta',
  standalone: false,
  providers: [{ provide: ErrorStateMatcher, useValue: { isErrorState: (c: AbstractControl | null) => !!c && c.invalid && (c.dirty || c.touched) } }],
  template: `
    <mat-card class="ajuste">
      <mat-card-header><mat-card-title>Cargar descuento o interés</mat-card-title></mat-card-header>
      <mat-card-content>
        @if (cargando()) {
          <p>Cargando…</p>
        } @else if (errorCarga(); as e) {
          <p class="error" role="alert">{{ e }}</p>
          <a mat-button routerLink="/cuotas">Volver a Cuotas</a>
        } @else {
          <h3>{{ nombre() }}</h3>
          <p class="saldo">{{ textoSaldo() }}</p>
          @if (puedeModificar()) {
            <form [formGroup]="form" (ngSubmit)="cargar()" class="formulario">
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Tipo *</mat-label>
                <mat-select formControlName="kind" aria-label="Tipo">
                  <mat-option value="descuento">Descuento (baja la deuda)</mat-option>
                  <mat-option value="interes">Interés (suma a la deuda)</mat-option>
                </mat-select>
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Importe *</mat-label>
                <input matInput formControlName="amount" inputmode="decimal" maxlength="16" placeholder="30,00" />
                @if (mensaje('amount'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Concepto *</mat-label>
                <input matInput formControlName="concept" maxlength="80" />
                @if (mensaje('concept'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <rupi-fecha etiqueta="Fecha *" [dinamico]="true" formControlName="date" [maxima]="fechaMaxima" [error]="mensaje('date')" />
              <small>* obligatorio</small>
              <div class="acciones">
                <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || enviando()">Cargar</button>
                <a mat-button [routerLink]="['/cuotas/cuenta', residenteId]">Cancelar</a>
              </div>
            </form>
          } @else {
            <p>No tenés permiso para cargar descuentos o intereses.</p>
            <a mat-button [routerLink]="['/cuotas/cuenta', residenteId]">Volver a la cuenta</a>
          }
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .formulario { display: flex; flex-direction: column; gap: 4px; max-width: 420px; }
    .acciones { display: flex; gap: 8px; flex-wrap: wrap; margin-top: 8px; }
    .error { color: #b00020; }
    .saldo { font-weight: 600; }
  `,
})
export class AjusteCuenta {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly ruta = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder).nonNullable;

  private readonly idTexto = this.ruta.snapshot.paramMap.get('id') ?? '';
  readonly residenteId = Number(this.idTexto);
  readonly nombre = signal('');
  readonly deuda = signal(0);
  readonly errorCarga = signal<string | null>(null);
  readonly cargando = signal(true);
  readonly enviando = signal(false);

  /** La fecha no puede ser futura más allá de un año (el servidor lo controla igual). */
  readonly fechaMaxima = (() => { const h = hoyEnCordoba(); return new Date(h.getFullYear() + 1, h.getMonth(), h.getDate()); })();
  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'cuotas' && m.canModify));
  });
  readonly textoSaldo = computed(() => {
    const b = this.deuda();
    return b > 0 ? `Debe ${pesos(b)}` : b < 0 ? `Saldo a favor ${pesos(-b)}` : 'Sin deuda';
  });

  /** Un descuento no puede superar lo que debe el residente (no deja saldo a favor). */
  private readonly descuentoDentroDeLaDeuda = (c: AbstractControl): ValidationErrors | null => {
    const g = c.parent;
    if (!g || g.get('kind')?.value !== 'descuento' || importeValido(c) !== null) return null;
    return aNumero(c.value) > Math.max(this.deuda(), 0) ? { superaDeuda: true } : null;
  };

  readonly form = this.fb.group({
    kind: this.fb.control<'descuento' | 'interes'>('descuento'),
    amount: this.fb.control<string>('', [importeValido, (c) => this.descuentoDentroDeLaDeuda(c)]),
    concept: this.fb.control<string>('', [conTexto, Validators.maxLength(CONCEPTO_MAXIMO)]),
    date: this.fb.control<string>(hoy(), Validators.required),
  });

  constructor() {
    // El tipo cambia la regla del importe: se revisa de nuevo.
    this.form.controls.kind.valueChanges.subscribe(() => this.form.controls.amount.updateValueAndValidity());
    void this.cargarCuenta();
  }

  private async cargarCuenta() {
    // Un id que no es un entero positivo no puede ser de ningún residente: no se pide nada.
    if (!/^[1-9]\d{0,8}$/.test(this.idTexto)) { this.cargando.set(false); this.errorCarga.set('El residente no existe'); return; }
    const r = await this.auth.llamar('GET', `/api/residents/${this.residenteId}/account?pagina=1&tamano=1`) as unknown as RespuestaApi;
    if (r.vencida) return;
    this.cargando.set(false);
    if (!r.ok) { this.errorCarga.set(r.datos.mensaje ?? (r.estado === 404 ? 'El residente no existe' : 'No se pudo cargar el residente')); return; }
    this.nombre.set(r.datos.residentName ?? '');
    this.deuda.set(r.datos.balance ?? 0);
    this.form.controls.amount.updateValueAndValidity();
  }

  /** Mensaje junto al campo: primero el del servidor, después el del formulario. */
  mensaje(campo: keyof AjusteCuenta['form']['controls']): string | null {
    const c = this.form.controls[campo];
    if (!c.errors || !(c.touched || c.dirty)) return null;
    if (c.errors['servidor']) return c.errors['servidor'];
    if (c.errors['superaDeuda']) return `El descuento no puede superar lo que debe el residente (${pesos(Math.max(this.deuda(), 0))})`;
    if (c.errors['formato']) return 'Ingresá solo números, con coma o punto para los decimales (ej. 30,00)';
    if (c.errors['decimales']) return 'El importe admite hasta 2 decimales';
    if (c.errors['tope']) return 'El importe no puede superar 9.999.999.999,99';
    if (c.errors['cero']) return 'El importe debe ser mayor a 0';
    if (c.errors['required']) return { amount: 'El importe es obligatorio', concept: 'El concepto es obligatorio', date: 'La fecha es obligatoria' }[campo as string] ?? 'Dato obligatorio';
    return c.errors['maxlength'] ? `El concepto admite hasta ${CONCEPTO_MAXIMO} caracteres` : null;
  }

  async cargar() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.enviando()) return;
    this.enviando.set(true);
    try {
      const v = this.form.getRawValue();
      const r = await this.auth.llamar('POST', `/api/residents/${this.residenteId}/entries`, {
        kind: v.kind, amount: aNumero(v.amount), concept: v.concept.trim(), date: v.date,
      }) as unknown as RespuestaApi;
      if (r.vencida) return;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo cargar el ajuste' });
      if (r.ok) { await this.router.navigateByUrl(`/cuotas/cuenta/${this.residenteId}`); return; }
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
