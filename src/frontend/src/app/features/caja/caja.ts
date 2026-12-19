import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { hoyEnCordoba } from '../../shared/fecha';
import { AuthService } from '../../core/auth.service';
import { CajaService, Comprobante, DatosMovimiento, Moneda, Operacion, CuentaBancaria } from './caja.service';
import { Unidad } from '../residencias/residencias.service';

/** Importe en pesos: hasta 10 enteros y 2 decimales, con coma o punto decimal y puntos de miles opcionales; mayor que cero. */
export function importeValido(c: AbstractControl): ValidationErrors | null {
  const t = String(c.value ?? '').trim();
  if (t === '') return { required: true };
  if (!/^\d{1,3}(\.\d{3})*(,\d{1,2})?$|^\d{1,10}([.,]\d{1,2})?$/.test(t)) return { importe: true };
  return aImporte(t) > 0 ? null : { importe: true };
}

/** "1.000,50" o "1000.5" → 1000.5. */
export function aImporte(t: string): number {
  const s = t.trim();
  const normal = /^\d{1,3}(\.\d{3})+(,\d+)?$/.test(s) || s.includes(',') ? s.replace(/\./g, '').replace(',', '.') : s;
  return Number(normal);
}

/** Hoy en Córdoba (UTC-3, sin horario de verano), igual que el backend. */
const hoy = () => new Date(Date.now() - 3 * 3600_000).toISOString().slice(0, 10);

/** Un movimiento registrado o corregido en esta sesión, con lo que hace falta para mostrarlo y corregirlo. */
export interface Registrado { id: number; datos: DatosMovimiento; operacion: string; esIngreso: boolean; anulado: boolean; }

const ESTADOS_CAMPO = ['businessUnitId', 'cashOperationId', 'currencyId', 'movementDate', 'amount', 'bankAccountId', 'receiptNumber', 'paidTo', 'observations', 'residentId'];

/**
 * Caja (HU04, CU24 a CU26 y CU42): registrar un ingreso o egreso, corregirlo, anularlo e imprimir el comprobante.
 * Ver: módulo caja con "ver" (o Administrador). Registrar, corregir y anular: "modificar". El backend vuelve a validar todo.
 * No lista movimientos viejos: muestra los de esta sesión; la consulta por rango y filtros es el flujo de caja (HU05, /caja/flujo).
 */
@Component({
  selector: 'app-caja',
  standalone: false,
  template: `
    @if (puedeVer()) {
      <mat-card class="caja">
        <mat-card-header><mat-card-title>Caja</mat-card-title></mat-card-header>
        <mat-card-content class="no-imprimir">
          <p><a mat-button routerLink="/caja/flujo">Ver flujo de caja</a></p>
          @if (puedeModificar()) {
            <form [formGroup]="form" (ngSubmit)="guardar()" class="formulario">
              <h3>{{ editando() ? 'Corregir movimiento Nº ' + editando()!.id : 'Nuevo movimiento' }}</h3>
              <mat-form-field appearance="outline">
                <mat-label>Unidad de gestión</mat-label>
                <mat-select formControlName="businessUnitId">
                  @for (u of unidades(); track u.id) { <mat-option [value]="u.id">{{ u.name }}</mat-option> }
                </mat-select>
                @if (mensaje('businessUnitId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Operación</mat-label>
                <mat-select formControlName="cashOperationId">
                  @for (o of operaciones(); track o.id) {
                    <mat-option [value]="o.id">{{ o.groupName }} · {{ o.name }} ({{ o.isIncome ? 'ingreso' : 'egreso' }})</mat-option>
                  }
                </mat-select>
                @if (mensaje('cashOperationId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Moneda</mat-label>
                <mat-select formControlName="currencyId">
                  @for (m of monedas(); track m.id) { <mat-option [value]="m.id">{{ m.code }} · {{ m.name }}</mat-option> }
                </mat-select>
                @if (mensaje('currencyId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <rupi-fecha etiqueta="Fecha" formControlName="movementDate" [maxima]="fechaMaxima" [error]="mensaje('movementDate')" />
              <mat-form-field appearance="outline">
                <mat-label>Importe (pesos)</mat-label>
                <input matInput formControlName="amount" inputmode="decimal" maxlength="16" />
                @if (mensaje('amount'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              @if (operacion(); as o) {
                @if (o.isCash) {
                  <mat-form-field appearance="outline">
                    <mat-label>Nº de planilla</mat-label>
                    <input matInput formControlName="receiptNumber" maxlength="20" />
                    @if (mensaje('receiptNumber'); as m) { <mat-error>{{ m }}</mat-error> }
                  </mat-form-field>
                } @else {
                  <mat-form-field appearance="outline">
                    <mat-label>Cuenta bancaria</mat-label>
                    <mat-select formControlName="bankAccountId">
                      @for (c of cuentas(); track c.id) { <mat-option [value]="c.id">{{ c.name }}</mat-option> }
                    </mat-select>
                    @if (mensaje('bankAccountId'); as m) { <mat-error>{{ m }}</mat-error> }
                  </mat-form-field>
                  <mat-form-field appearance="outline">
                    <mat-label>Nº de planilla (opcional)</mat-label>
                    <input matInput formControlName="receiptNumber" maxlength="20" />
                  </mat-form-field>
                }
              }
              <mat-form-field appearance="outline">
                <mat-label>Pagar a (opcional)</mat-label>
                <input matInput formControlName="paidTo" maxlength="100" />
              </mat-form-field>
              @if (esSena()) {
                <mat-form-field appearance="outline">
                  <mat-label>Residente que entrega la seña (Nº)</mat-label>
                  <input matInput formControlName="residentId" inputmode="numeric" maxlength="9" />
                  @if (mensaje('residentId'); as m) { <mat-error>{{ m }}</mat-error> }
                </mat-form-field>
              }
              <mat-form-field appearance="outline">
                <mat-label>Concepto</mat-label>
                <textarea matInput formControlName="observations" maxlength="500" rows="2"></textarea>
                @if (mensaje('observations'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <div class="barra">
                <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || servicio.ocupado()">
                  {{ editando() ? 'Guardar corrección' : 'Registrar' }}
                </button>
                @if (editando()) { <button mat-button type="button" (click)="cancelarEdicion()">Cancelar</button> }
              </div>
            </form>
          }

          <h3>Movimientos de esta sesión</h3>
          @if (registrados().length === 0) { <p>Todavía no registraste movimientos en esta sesión. La consulta con filtros está en otra pantalla.</p> }
          <table>
            <tbody>
              @for (r of registrados(); track r.id) {
                <tr [class.anulado]="r.anulado">
                  <td>Nº {{ r.id }}</td>
                  <td>{{ r.operacion }} ({{ r.esIngreso ? 'ingreso' : 'egreso' }})</td>
                  <td>{{ pesos(r.datos.amount) }}</td>
                  <td>{{ r.anulado ? 'Anulado' : 'Vigente' }}</td>
                  <td>
                    <button mat-button type="button" (click)="verComprobante(r)">Comprobante</button>
                    @if (puedeModificar() && !r.anulado) {
                      <button mat-button type="button" [disabled]="servicio.ocupado()" (click)="editar(r)">Editar</button>
                      <button mat-button color="warn" type="button" [disabled]="servicio.ocupado()" (click)="aConfirmar.set(r)">Anular</button>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>

          @if (aConfirmar(); as r) {
            <div class="confirmacion" role="alertdialog" aria-labelledby="titulo-anular">
              <p id="titulo-anular"><strong>¿Anular el movimiento Nº {{ r.id }} de {{ pesos(r.datos.amount) }}?</strong></p>
              <p>No se borra: queda marcado como anulado, con su importe, y deja de sumar.</p>
              <div class="barra">
                <button mat-flat-button color="warn" type="button" [disabled]="servicio.ocupado()" (click)="confirmarAnular()">Sí, anular</button>
                <button mat-button type="button" (click)="aConfirmar.set(null)">No</button>
              </div>
            </div>
          }
        </mat-card-content>

        @if (comprobante(); as c) {
          <mat-card-content class="comprobante" aria-label="Comprobante">
            <h3>Comprobante de caja Nº {{ c.id }} @if (c.anulado) { <strong>· ANULADO</strong> }</h3>
            <table>
              <tbody>
                <tr><th>Unidad</th><td>{{ c.unidad }}</td></tr>
                <tr><th>Fecha</th><td>{{ fecha(c.fecha) }}</td></tr>
                <tr><th>Tipo</th><td>{{ c.esIngreso ? 'Ingreso' : 'Egreso' }} · {{ c.grupo }} · {{ c.operacion }}</td></tr>
                <tr><th>Medio</th><td>{{ c.canal }}@if (c.cuentaBancaria) { · {{ c.cuentaBancaria }} }</td></tr>
                <tr><th>Importe</th><td>{{ c.moneda }} {{ pesos(c.importe) }}@if (c.anulado) { (anulado: suma 0) }</td></tr>
                <tr><th>Nº de planilla</th><td>{{ c.planilla ?? '' }}</td></tr>
                <tr><th>Pagar a</th><td>{{ c.pagarA ?? '' }}</td></tr>
                @if (c.residente) { <tr><th>Residente</th><td>{{ c.residente }}</td></tr> }
                <tr><th>Concepto</th><td>{{ c.concepto }}</td></tr>
              </tbody>
            </table>
            <div class="barra no-imprimir">
              <button mat-flat-button color="primary" type="button" (click)="imprimir()">Imprimir</button>
              <button mat-button type="button" (click)="comprobante.set(null)">Cerrar</button>
            </div>
          </mat-card-content>
        }
      </mat-card>
    }
  `,
  styles: `
    .caja { margin: 12px 0; }
    .barra { display: flex; gap: 12px; align-items: center; margin: 8px 0; }
    .formulario { display: flex; flex-direction: column; max-width: 460px; }
    table { width: 100%; }
    tr.anulado td { color: #888; text-decoration: line-through; }
    th { text-align: left; width: 140px; }
    .confirmacion { border: 2px solid #b00020; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
    .comprobante { border-top: 2px solid #D4E9D3; margin-top: 12px; }
  `,
})
export class Caja {
  private readonly auth = inject(AuthService);
  readonly servicio = inject(CajaService);
  private readonly fb = inject(FormBuilder);

  readonly unidades = signal<Unidad[]>([]);
  readonly operaciones = signal<Operacion[]>([]);
  readonly monedas = signal<Moneda[]>([]);
  readonly cuentas = signal<CuentaBancaria[]>([]);
  readonly registrados = signal<Registrado[]>([]);
  readonly editando = signal<Registrado | null>(null);
  readonly aConfirmar = signal<Registrado | null>(null);
  readonly comprobante = signal<Comprobante | null>(null);
  private readonly operacionElegida = signal<number | null>(null);

  private permiso(m: 'canView' | 'canModify') {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((x) => x.moduleCode === 'caja' && x[m]));
  }
  /** La fecha de un movimiento no puede ser futura más allá de un año (el backend lo controla igual). */
  readonly fechaMaxima = (() => { const h = hoyEnCordoba(); return new Date(h.getFullYear() + 1, h.getMonth(), h.getDate()); })();
  readonly puedeVer = computed(() => this.permiso('canView') || this.permiso('canModify'));
  readonly puedeModificar = computed(() => this.permiso('canModify'));

  readonly operacion = computed(() => this.operaciones().find((o) => o.id === this.operacionElegida()) ?? null);
  readonly esSena = computed(() => !!this.operacion() && this.operacion()!.isIncome && this.operacion()!.name.trim().toLowerCase() === 'seña');

  readonly form = this.fb.group({
    businessUnitId: this.fb.control<number | null>(null, Validators.required),
    cashOperationId: this.fb.control<number | null>(null, Validators.required),
    currencyId: this.fb.control<number | null>(null, Validators.required),
    movementDate: this.fb.control<string>(hoy(), Validators.required),
    amount: this.fb.control<string>('', importeValido),
    bankAccountId: this.fb.control<number | null>(null),
    receiptNumber: this.fb.control<string>(''),
    paidTo: this.fb.control<string>(''),
    observations: this.fb.control<string>('', [(c) => (String(c.value ?? '').trim() === '' ? { required: true } : null), Validators.maxLength(500)]),
    residentId: this.fb.control<number | null>(null),
  });

  constructor() {
    this.form.controls.cashOperationId.valueChanges.subscribe((id) => { this.operacionElegida.set(id); this.ajustarReglas(); });
    if (this.puedeVer()) void this.cargar();
  }

  private async cargar() {
    const c = await this.servicio.catalogos();
    this.unidades.set(c.unidades);
    this.operaciones.set(c.operaciones);
    this.monedas.set(c.monedas);
    this.cuentas.set(c.cuentas);
    this.ajustarReglas();
  }

  /** Según la operación: efectivo pide planilla (AC2), banco pide cuenta y deja la planilla opcional (AC3), la seña pide residente. */
  private ajustarReglas() {
    const f = this.form.controls;
    const o = this.operacion();
    const poner = (c: AbstractControl, validadores: ValidationErrors | null | ((x: AbstractControl) => ValidationErrors | null)[]) => {
      c.setValidators(Array.isArray(validadores) ? validadores : []); c.updateValueAndValidity({ emitEvent: false });
    };
    poner(f.receiptNumber, o?.isCash ? [(c) => (String(c.value ?? '').trim() === '' ? { required: true } : null), Validators.maxLength(20)] : [Validators.maxLength(20)]);
    poner(f.bankAccountId, o && !o.isCash ? [Validators.required] : []);
    poner(f.residentId, this.esSena() ? [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)] : []);
  }

  /** Mensaje junto al campo: primero el del backend, después el del formulario. */
  mensaje(campo: keyof Caja['form']['controls']): string | null {
    const c = this.form.controls[campo];
    if (!c.errors || !(c.touched || c.dirty)) return null;
    if (c.errors['servidor']) return c.errors['servidor'];
    if (c.errors['importe']) return 'El importe debe ser mayor que cero, con hasta 2 decimales';
    if (c.errors['required'] || c.errors['min'] || c.errors['pattern']) {
      const nombres: Record<string, string> = {
        businessUnitId: 'La unidad de gestión es obligatoria', cashOperationId: 'La operación es obligatoria', currencyId: 'La moneda es obligatoria',
        movementDate: 'La fecha es obligatoria', amount: 'El importe es obligatorio', bankAccountId: 'Elegí la cuenta bancaria del pago',
        receiptNumber: 'Falta el nº de planilla (solo el pago bancario puede ir sin planilla)', observations: 'El concepto es obligatorio',
        residentId: 'La seña necesita el número del residente',
      };
      return nombres[campo] ?? 'Dato obligatorio';
    }
    return c.errors['maxlength'] ? 'Es demasiado largo' : null;
  }

  private datos(): DatosMovimiento {
    const v = this.form.getRawValue();
    const o = this.operacion();
    const texto = (t: string | null) => (t ?? '').trim() === '' ? null : (t ?? '').trim();
    return {
      businessUnitId: v.businessUnitId!, cashOperationId: v.cashOperationId!, currencyId: v.currencyId!, movementDate: v.movementDate!,
      amount: aImporte(v.amount!), bankAccountId: o && !o.isCash ? v.bankAccountId : null, receiptNumber: texto(v.receiptNumber),
      paidTo: texto(v.paidTo), observations: (v.observations ?? '').trim(), residentId: this.esSena() ? Number(v.residentId) : null,
    };
  }

  async guardar() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.servicio.ocupado()) return;
    const datos = this.datos();
    const editando = this.editando();
    const r = editando ? await this.servicio.corregir(editando.id, datos) : await this.servicio.registrar(datos);
    if (r.ok) {
      const o = this.operacion()!;
      const registrado: Registrado = { id: editando?.id ?? r.id!, datos, operacion: o.name, esIngreso: o.isIncome, anulado: false };
      this.registrados.update((l) => editando ? l.map((x) => (x.id === editando.id ? registrado : x)) : [registrado, ...l]);
      this.editando.set(null);
      this.limpiar();
      return;
    }
    for (const e of r.errores) {
      const control = this.form.get(e.campo);
      if (!control || !ESTADOS_CAMPO.includes(e.campo)) continue;
      control.setErrors({ ...control.errors, servidor: e.mensaje });
      control.markAsTouched();
    }
  }

  private limpiar() {
    this.form.reset({ movementDate: hoy(), amount: '', receiptNumber: '', paidTo: '', observations: '' });
    this.operacionElegida.set(null);
    this.ajustarReglas();
  }

  editar(r: Registrado) {
    this.editando.set(r);
    const d = r.datos;
    this.form.patchValue({
      businessUnitId: d.businessUnitId, cashOperationId: d.cashOperationId, currencyId: d.currencyId, movementDate: d.movementDate,
      amount: String(d.amount).replace('.', ','), bankAccountId: d.bankAccountId, receiptNumber: d.receiptNumber ?? '', paidTo: d.paidTo ?? '',
      observations: d.observations, residentId: d.residentId,
    });
    this.operacionElegida.set(d.cashOperationId);
    this.ajustarReglas();
  }

  cancelarEdicion() {
    this.editando.set(null);
    this.limpiar();
  }

  async confirmarAnular() {
    const r = this.aConfirmar();
    if (!r || this.servicio.ocupado()) return;
    const res = await this.servicio.anular(r.id);
    this.aConfirmar.set(null);
    if (res.ok) {
      this.registrados.update((l) => l.map((x) => (x.id === r.id ? { ...x, anulado: true } : x)));
      if (this.editando()?.id === r.id) this.cancelarEdicion();
    }
  }

  async verComprobante(r: Registrado) {
    this.comprobante.set(await this.servicio.comprobante(r.id));
  }

  /** CU42: el comprobante se imprime desde el navegador (A4); el estilo de impresión deja solo el comprobante. */
  imprimir() {
    document.body.classList.add('imprimiendo-comprobante');
    try { window.print(); } finally { document.body.classList.remove('imprimiendo-comprobante'); }
  }

  pesos = (n: number) => '$ ' + n.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  fecha = (iso: string) => iso.split('-').reverse().join('/');
}
