import { Component, computed, inject, signal } from '@angular/core';
import { ErrorStateMatcher } from '@angular/material/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { hoyEnCordoba } from '../../shared/fecha';
import { aImporte, importeValido } from '../caja/caja';
import { fecha, mes, pesos } from './impuestos';
import { CargoParaPagar, UnidadGestion } from './impuestos.service';

interface Operacion { id: number; groupName: string; name: string; isCash: boolean; isIncome: boolean; }
interface Moneda { id: number; code: string; name: string; }
interface CuentaBancaria { id: number; name: string; }
interface ErrorCampo { campo: string; mensaje: string; }
interface RespuestaApi { ok: boolean; estado?: number; vencida?: boolean; datos: any; }

const hoy = () => { const d = hoyEnCordoba(); return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; };
const conTexto = (c: AbstractControl): ValidationErrors | null => (String(c.value ?? '').trim() === '' ? { required: true } : null);
/** Los errores del servidor que vienen con otro nombre de campo se muestran en el campo de esta pantalla. */
const CAMPO: Record<string, string> = { movementDate: 'paymentDate' };

/**
 * Pagar un impuesto o servicio (HU09c, CU28). Ruta /impuestos/pagar/:id (impuestos, modificar). El pago sale por caja como un egreso
 * por el total pagado; no hay pago parcial, así que el importe no puede ser menor al del cargo. Si es mayor, la diferencia queda
 * como interés del cargo. El servidor vuelve a validar todo.
 */
@Component({
  selector: 'app-pagar-impuesto',
  standalone: false,
  providers: [{ provide: ErrorStateMatcher, useValue: { isErrorState: (c: AbstractControl | null) => !!c && c.invalid && (c.dirty || c.touched) } }],
  template: `
    <mat-card class="pago">
      <mat-card-header><mat-card-title>Pagar impuesto o servicio</mat-card-title></mat-card-header>
      <mat-card-content>
        @if (cargando()) {
          <p>Cargando…</p>
        } @else if (errorCarga(); as e) {
          <p class="error" role="alert">{{ e }}</p>
          <a mat-button routerLink="/impuestos">Volver a Impuestos y servicios</a>
        } @else if (cargo(); as c) {
          <h3>{{ c.name }}</h3>
          <p>{{ c.businessUnitName }} · {{ mes(c.period) }} · vence el {{ fecha(c.dueDate) }}</p>
          <p class="importe">Importe del cargo: $ {{ pesos(c.amount) }}</p>
          @if (puedeModificar()) {
            <form [formGroup]="form" (ngSubmit)="pagar()" class="formulario" novalidate>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Unidad de gestión *</mat-label>
                <mat-select formControlName="businessUnitId" aria-label="Unidad de gestión">
                  @for (u of unidades(); track u.id) { <mat-option [value]="u.id">{{ u.name }}</mat-option> }
                </mat-select>
                @if (mensaje('businessUnitId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Operación *</mat-label>
                <mat-select formControlName="cashOperationId" aria-label="Operación">
                  @for (o of operaciones(); track o.id) { <mat-option [value]="o.id">{{ o.groupName }} · {{ o.name }}</mat-option> }
                </mat-select>
                @if (mensaje('cashOperationId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Moneda *</mat-label>
                <mat-select formControlName="currencyId" aria-label="Moneda">
                  @for (m of monedas(); track m.id) { <mat-option [value]="m.id">{{ m.code }} · {{ m.name }}</mat-option> }
                </mat-select>
                @if (mensaje('currencyId'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <rupi-fecha etiqueta="Fecha de pago *" [dinamico]="true" formControlName="paymentDate" [maxima]="fechaMaxima" [error]="mensaje('paymentDate')" />
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Importe pagado (pesos) *</mat-label>
                <input matInput formControlName="amount" inputmode="decimal" maxlength="16" />
                @if (mensaje('amount'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              @if (diferencia() > 0) {
                <p class="aviso">La diferencia de $ {{ pesos(diferencia()) }} se registra como interés de este cargo</p>
              }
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
                    <mat-select formControlName="bankAccountId" aria-label="Cuenta bancaria">
                      @for (b of cuentas(); track b.id) { <mat-option [value]="b.id">{{ b.name }}</mat-option> }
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
                <mat-label>Pagar a (opcional)</mat-label>
                <input matInput formControlName="paidTo" maxlength="100" />
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic">
                <mat-label>Concepto (opcional)</mat-label>
                <textarea matInput formControlName="observations" maxlength="500" rows="2"></textarea>
                @if (mensaje('observations'); as m) { <mat-error>{{ m }}</mat-error> }
              </mat-form-field>
              <small>* obligatorio</small>
              <div class="acciones">
                <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || enviando()">Pagar</button>
                <a mat-button routerLink="/impuestos">Cancelar</a>
              </div>
            </form>
          } @else {
            <p>No tenés permiso para registrar pagos.</p>
            <a mat-button routerLink="/impuestos">Volver a Impuestos y servicios</a>
          }
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .formulario { display: flex; flex-direction: column; gap: 4px; max-width: 420px; }
    .acciones { display: flex; gap: 8px; flex-wrap: wrap; margin-top: 8px; }
    .error { color: #b00020; }
    .importe { font-weight: 600; }
    .aviso { color: #555; margin: 0; }
  `,
})
export class PagarImpuesto {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly ruta = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder).nonNullable;

  private readonly idTexto = this.ruta.snapshot.paramMap.get('id') ?? '';
  readonly cargo = signal<CargoParaPagar | null>(null);
  readonly unidades = signal<UnidadGestion[]>([]);
  readonly operaciones = signal<Operacion[]>([]);
  readonly monedas = signal<Moneda[]>([]);
  readonly cuentas = signal<CuentaBancaria[]>([]);
  readonly errorCarga = signal<string | null>(null);
  readonly cargando = signal(true);
  readonly enviando = signal(false);
  private readonly operacionElegida = signal<number | null>(null);
  private readonly importeEscrito = signal('');

  readonly mes = mes;
  readonly fecha = fecha;
  readonly pesos = pesos;
  /** La fecha de pago no puede pasar de un año adelante (el servidor lo controla igual). */
  readonly fechaMaxima = (() => { const h = hoyEnCordoba(); return new Date(h.getFullYear() + 1, h.getMonth(), h.getDate()); })();
  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'impuestos' && m.canModify));
  });
  readonly operacion = computed(() => this.operaciones().find((o) => o.id === this.operacionElegida()) ?? null);
  /** Lo que se paga de más que el cargo: queda como interés. */
  readonly diferencia = computed(() => {
    const c = this.cargo();
    const texto = this.importeEscrito();
    if (!c || importeValido({ value: texto } as AbstractControl) !== null) return 0;
    return Math.max(Math.round((aImporte(texto) - c.amount) * 100) / 100, 0);
  });

  private readonly noMenorAlCargo = (c: AbstractControl): ValidationErrors | null => {
    const cargo = this.cargo();
    if (!cargo || importeValido(c) !== null) return null;
    return aImporte(String(c.value)) < cargo.amount ? { menorAlCargo: true } : null;
  };

  readonly form = this.fb.group({
    businessUnitId: this.fb.control<number | null>(null, Validators.required),
    cashOperationId: this.fb.control<number | null>(null, Validators.required),
    currencyId: this.fb.control<number | null>(null, Validators.required),
    paymentDate: this.fb.control<string>(hoy(), Validators.required),
    amount: this.fb.control<string>('', [importeValido, (c) => this.noMenorAlCargo(c)]),
    bankAccountId: this.fb.control<number | null>(null),
    receiptNumber: this.fb.control<string>('', Validators.maxLength(20)),
    paidTo: this.fb.control<string>('', Validators.maxLength(100)),
    observations: this.fb.control<string>('', Validators.maxLength(500)),
  });

  constructor() {
    this.form.controls.cashOperationId.valueChanges.subscribe((id) => { this.operacionElegida.set(id); this.ajustarReglas(); });
    this.form.controls.amount.valueChanges.subscribe((v) => this.importeEscrito.set(String(v ?? '')));
    void this.cargar();
  }

  private async pedir(url: string) {
    return await this.auth.llamar('GET', url) as unknown as RespuestaApi;
  }

  /** Busca el cargo en «Para pagar» página por página (de 100 en 100) hasta encontrarlo o agotar la lista. */
  private async buscarCargo(): Promise<{ ok: boolean; vencida?: boolean; mensaje?: string; cargo?: CargoParaPagar }> {
    for (let pagina = 1; pagina <= 1000; pagina++) {
      const r = await this.pedir(`/api/charges/to-pay?tamano=100&pagina=${pagina}`);
      if (r.vencida) return { ok: true, vencida: true };
      if (!r.ok || !Array.isArray(r.datos?.items)) return { ok: false, mensaje: r.datos?.mensaje };
      const cargo = (r.datos.items as CargoParaPagar[]).find((c) => c.id === Number(this.idTexto));
      if (cargo) return { ok: true, cargo };
      if (pagina * 100 >= (r.datos.total ?? 0)) break;
    }
    return { ok: true };
  }

  private async cargar() {
    // Un id que no es un entero positivo no puede ser de ningún cargo: no se pide nada.
    if (!/^[1-9]\d{0,8}$/.test(this.idTexto)) { this.cargando.set(false); this.errorCarga.set('El cargo no está pendiente de pago'); return; }
    const [pend, u, o, m, b] = await Promise.all([
      this.buscarCargo(), this.pedir('/api/business-units?tamano=100'), this.pedir('/api/cash-operations/disponibles'),
      this.pedir('/api/currencies'), this.pedir('/api/bank-accounts/disponibles'),
    ]);
    if ([pend, u, o, m, b].some((r) => r.vencida)) return;
    this.cargando.set(false);
    if (!pend.ok) { this.errorCarga.set(pend.mensaje ?? 'No se pudo cargar el cargo'); return; }
    const cargo = pend.cargo;
    if (!cargo) { this.errorCarga.set('El cargo no está pendiente de pago'); return; }
    const falla = [u, o, m].find((r) => !r.ok);
    if (falla) { this.errorCarga.set(falla.datos?.mensaje ?? 'No se pudieron cargar los datos del pago'); return; }
    this.cargo.set(cargo);
    this.unidades.set(u.datos.items ?? []);
    this.operaciones.set(((o.datos as Operacion[]) ?? []).filter((x) => !x.isIncome));
    this.monedas.set((m.datos as Moneda[]) ?? []);
    this.cuentas.set(b.ok ? (b.datos as CuentaBancaria[]) ?? [] : []);
    const ars = this.monedas().find((x) => x.code === 'ARS') ?? (this.monedas().length === 1 ? this.monedas()[0] : null);
    this.form.patchValue({ businessUnitId: cargo.businessUnitId, currencyId: ars?.id ?? null, amount: pesos(cargo.amount).replace(/\./g, '') });
    this.form.controls.amount.updateValueAndValidity();
    this.ajustarReglas();
  }

  /** Efectivo pide la planilla; banco pide la cuenta y deja la planilla opcional. */
  private ajustarReglas() {
    const f = this.form.controls;
    const o = this.operacion();
    f.receiptNumber.setValidators(o?.isCash ? [conTexto, Validators.maxLength(20)] : [Validators.maxLength(20)]);
    f.bankAccountId.setValidators(o && !o.isCash ? [Validators.required] : []);
    f.receiptNumber.updateValueAndValidity({ emitEvent: false });
    f.bankAccountId.updateValueAndValidity({ emitEvent: false });
  }

  /** Mensaje junto al campo: primero el del servidor, después el del formulario. */
  mensaje(campo: keyof PagarImpuesto['form']['controls']): string | null {
    const c = this.form.controls[campo];
    if (!c.errors || !(c.touched || c.dirty)) return null;
    if (c.errors['servidor']) return c.errors['servidor'];
    if (c.errors['menorAlCargo']) return `El importe no puede ser menor al del cargo ($ ${pesos(this.cargo()?.amount)})`;
    if (c.errors['importe']) return 'El importe debe ser mayor que cero, con hasta 2 decimales';
    if (c.errors['required']) {
      const nombres: Record<string, string> = {
        businessUnitId: 'La unidad de gestión es obligatoria', cashOperationId: 'La operación es obligatoria', currencyId: 'La moneda es obligatoria',
        paymentDate: 'La fecha de pago es obligatoria', amount: 'El importe es obligatorio', bankAccountId: 'Elegí la cuenta bancaria del pago',
        receiptNumber: 'Falta el nº de planilla (solo el pago bancario puede ir sin planilla)',
      };
      return nombres[campo] ?? 'Dato obligatorio';
    }
    return c.errors['maxlength'] ? 'Es demasiado largo' : null;
  }

  async pagar() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.enviando()) return;
    this.enviando.set(true);
    try {
      const v = this.form.getRawValue();
      const o = this.operacion();
      const texto = (t: string) => (t.trim() === '' ? null : t.trim());
      const r = await this.auth.llamar('POST', `/api/charges/${this.idTexto}/pay`, {
        businessUnitId: v.businessUnitId, cashOperationId: v.cashOperationId, currencyId: v.currencyId, paymentDate: v.paymentDate,
        amount: aImporte(v.amount), bankAccountId: o && !o.isCash ? v.bankAccountId : null, receiptNumber: texto(v.receiptNumber),
        paidTo: texto(v.paidTo), observations: texto(v.observations),
      }) as unknown as RespuestaApi;
      if (r.vencida) return;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos?.mensaje ?? (r.ok ? 'Se registró el pago' : 'No se pudo registrar el pago') });
      if (r.ok) { await this.router.navigateByUrl('/impuestos'); return; }
      for (const e of (r.datos?.errores ?? []) as ErrorCampo[]) {
        const campo = this.form.get(CAMPO[e.campo] ?? e.campo);
        if (!campo) continue;
        campo.setErrors({ ...(campo.errors ?? {}), servidor: e.mensaje });
        campo.markAsTouched();
      }
    } finally {
      this.enviando.set(false);
    }
  }
}
