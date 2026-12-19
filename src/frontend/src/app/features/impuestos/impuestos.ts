import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import {
  CargoParaPagar, CuentaCorriente, ErrorCampo, ImpuestoServicio, ImpuestosService, TIPOS_SERVICIO, UnidadGestion,
} from './impuestos.service';

/** El nombre no puede ser solo espacios (el backend lo exige igual). */
const noEnBlanco = (c: AbstractControl): ValidationErrors | null =>
  typeof c.value === 'string' && c.value.length > 0 && c.value.trim().length === 0 ? { required: true } : null;

/** Importe en pesos con hasta 10 enteros y 2 decimales (numeric(12,2)). */
const hastaDosDecimales = (c: AbstractControl): ValidationErrors | null =>
  c.value === null || c.value === '' || /^-?\d{1,10}(\.\d{1,2})?$/.test(String(c.value)) ? null : { decimales: true };

/** 'AAAA-MM-DD' a 'DD/MM/AAAA' sin pasar por Date (evita corrimientos por zona horaria). */
export const fecha = (iso?: string) => {
  if (!iso) return '';
  const [a, m, d] = iso.slice(0, 10).split('-');
  return `${d}/${m}/${a}`;
};
/** Período 'AAAA-MM-01' a 'MM/AAAA'. */
export const mes = (iso?: string) => {
  if (!iso) return '';
  const [a, m] = iso.slice(0, 7).split('-');
  return `${m}/${a}`;
};
/** Meses para el selector del período (valor 'MM'). */
export const MESES = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre',
  'Noviembre', 'Diciembre'].map((nombre, i) => ({ valor: String(i + 1).padStart(2, '0'), nombre }));
/** Importe con coma decimal: 1250.5 a '1.250,50'. */
export const pesos = (n?: number) => Number(n ?? 0).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

/**
 * Impuestos y servicios (P-07 sin el pago): HU09a agregar y quitar, HU09b cargar un período (con confirmación
 * ante importe cero), HU09d "Para pagar" y cuenta corriente. HU09c (registrar pago) está en la pantalla PagarImpuesto.
 * Ver: módulo impuestos con permiso "ver" (o Administrador). Agregar, quitar y cargar: permiso "modificar".
 * El backend vuelve a controlar permisos y validaciones.
 */
@Component({
  selector: 'app-impuestos',
  standalone: false,
  template: `
    @if (puedeVer()) {
      <mat-card class="impuestos">
        <mat-card-header><mat-card-title>Impuestos y servicios</mat-card-title></mat-card-header>
        <mat-card-content>
          <h3>Para pagar</h3>
          <table mat-table [dataSource]="pendientes()">
            <ng-container matColumnDef="vence">
              <th mat-header-cell *matHeaderCellDef>Vence</th>
              <td mat-cell *matCellDef="let c">{{ fecha(c.dueDate) }}</td>
            </ng-container>
            <ng-container matColumnDef="item">
              <th mat-header-cell *matHeaderCellDef>Ítem</th>
              <td mat-cell *matCellDef="let c">{{ c.name }}</td>
            </ng-container>
            <ng-container matColumnDef="residencia">
              <th mat-header-cell *matHeaderCellDef>Residencia</th>
              <td mat-cell *matCellDef="let c">{{ c.businessUnitName }}</td>
            </ng-container>
            <ng-container matColumnDef="periodo">
              <th mat-header-cell *matHeaderCellDef>Período</th>
              <td mat-cell *matCellDef="let c">{{ mes(c.period) }}</td>
            </ng-container>
            <ng-container matColumnDef="importe">
              <th mat-header-cell *matHeaderCellDef>Importe</th>
              <td mat-cell *matCellDef="let c" class="numero">{{ pesos(c.amount) }}</td>
            </ng-container>
            <ng-container matColumnDef="pagar">
              <th mat-header-cell *matHeaderCellDef>Acción</th>
              <td mat-cell *matCellDef="let c">@if (puedeModificar()) { <a mat-button [routerLink]="['/impuestos/pagar', c.id]">Pagar</a> }</td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="columnasPagar"></tr>
            <tr mat-row *matRowDef="let c; columns: columnasPagar" class="fila-pagar"></tr>
          </table>
          @if (errorPendientes()) {
            <p class="error error-pagar" role="alert">{{ errorPendientes() }}</p>
          } @else if (pendientes().length === 0) {
            <p>No hay nada para pagar.</p>
          }

          <h3>Impuestos y servicios de cada residencia</h3>
          <div class="barra">
            <button mat-flat-button color="primary" type="button" [disabled]="!puedeModificar() || mostrandoAlta()"
              (click)="abrirAlta()">Nuevo impuesto o servicio</button>
          </div>

          @if (mostrandoAlta()) {
            <form [formGroup]="formAlta" (ngSubmit)="agregar()" class="formulario">
              <mat-form-field appearance="outline">
                <mat-label>Residencia (unidad de gestión)</mat-label>
                <mat-select formControlName="businessUnitId">
                  @for (u of unidadesAlta(); track u.id) { <mat-option [value]="u.id">{{ u.name }}</mat-option> }
                </mat-select>
                @if (formAlta.controls.businessUnitId.hasError('servidor')) {
                  <mat-error>{{ formAlta.controls.businessUnitId.getError('servidor') }}</mat-error>
                } @else if (formAlta.controls.businessUnitId.invalid) {
                  <mat-error>Elegí la residencia</mat-error>
                }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Nombre</mat-label>
                <input matInput formControlName="name" maxlength="100" />
                <mat-hint align="end">{{ formAlta.controls.name.value.length }}/100</mat-hint>
                @if (formAlta.controls.name.hasError('servidor')) {
                  <mat-error>{{ formAlta.controls.name.getError('servidor') }}</mat-error>
                } @else if (formAlta.controls.name.invalid) {
                  <mat-error>El nombre es obligatorio (hasta 100 caracteres)</mat-error>
                }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Tipo</mat-label>
                <mat-select formControlName="serviceType">
                  @for (t of tipos; track t) { <mat-option [value]="t">{{ t }}</mat-option> }
                </mat-select>
                @if (formAlta.controls.serviceType.hasError('servidor')) {
                  <mat-error>{{ formAlta.controls.serviceType.getError('servidor') }}</mat-error>
                } @else if (formAlta.controls.serviceType.invalid) {
                  <mat-error>El tipo debe ser impuesto o servicio</mat-error>
                }
              </mat-form-field>
              <div class="barra">
                <button mat-flat-button color="primary" type="submit"
                  [disabled]="formAlta.invalid || servicio.ocupado() || !puedeModificar()">Agregar</button>
                <button mat-button type="button" (click)="cerrarAlta()">Cancelar</button>
              </div>
            </form>
          }

          <table mat-table [dataSource]="servicios()">
            <ng-container matColumnDef="nombre">
              <th mat-header-cell *matHeaderCellDef>Nombre</th>
              <td mat-cell *matCellDef="let s">{{ s.name }}</td>
            </ng-container>
            <ng-container matColumnDef="tipo">
              <th mat-header-cell *matHeaderCellDef>Tipo</th>
              <td mat-cell *matCellDef="let s">{{ s.serviceType }}</td>
            </ng-container>
            <ng-container matColumnDef="residencia">
              <th mat-header-cell *matHeaderCellDef>Residencia</th>
              <td mat-cell *matCellDef="let s">{{ s.businessUnitName }}</td>
            </ng-container>
            <ng-container matColumnDef="acciones">
              <th mat-header-cell *matHeaderCellDef>Acciones</th>
              <td mat-cell *matCellDef="let s">
                <button mat-button type="button" [disabled]="!puedeModificar() || servicio.ocupado()"
                  (click)="abrirCarga(s)">Cargar período</button>
                <button mat-button type="button" (click)="verCuenta(s)">Cuenta corriente</button>
                <button mat-button type="button" [disabled]="!puedeModificar() || servicio.ocupado()"
                  (click)="pedirQuitar(s)">Quitar</button>
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="columnas"></tr>
            <tr mat-row *matRowDef="let s; columns: columnas" class="fila-servicio"></tr>
          </table>
          @if (servicios().length === 0) { <p>No hay impuestos ni servicios cargados.</p> }

          @if (aQuitar(); as s) {
            <div class="confirmacion" role="alertdialog" aria-labelledby="titulo-quitar">
              <p id="titulo-quitar"><strong>¿Quitar {{ s.name }}?</strong></p>
              <p>Deja de aparecer en la lista y no se borra (queda inactivo). Si tiene movimientos no se puede quitar.</p>
              <div class="barra">
                <button mat-flat-button color="warn" type="button" [disabled]="servicio.ocupado()"
                  (click)="confirmarQuitar()">Quitar</button>
                <button mat-button type="button" [disabled]="servicio.ocupado()" (click)="aQuitar.set(null)">Cancelar</button>
              </div>
            </div>
          }

          @if (aCargar(); as s) {
            <form [formGroup]="formCarga" (ngSubmit)="cargar()" class="formulario panel">
              <p><strong>Cargar período de {{ s.name }}</strong> ({{ s.businessUnitName }})</p>
              <mat-form-field appearance="outline">
                <mat-label>Período: mes</mat-label>
                <mat-select formControlName="periodMonth">
                  @for (m of meses; track m.valor) { <mat-option [value]="m.valor">{{ m.nombre }}</mat-option> }
                </mat-select>
                @if (formCarga.controls.periodMonth.hasError('servidor')) {
                  <mat-error>{{ formCarga.controls.periodMonth.getError('servidor') }}</mat-error>
                } @else if (formCarga.controls.periodMonth.invalid) {
                  <mat-error>Elegí el mes del período</mat-error>
                }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Período: año</mat-label>
                <input matInput type="number" min="2000" max="2100" step="1" formControlName="periodYear" />
                @if (formCarga.controls.periodYear.invalid) {
                  <mat-error>Año obligatorio, entre 2000 y 2100</mat-error>
                }
              </mat-form-field>
              <rupi-fecha etiqueta="Vencimiento" formControlName="dueDate" [minima]="inicioDelPeriodo()"
                [error]="formCarga.controls.dueDate.hasError('servidor') ? formCarga.controls.dueDate.getError('servidor') : 'El vencimiento es obligatorio'" />
              <mat-form-field appearance="outline">
                <mat-label>Importe ($)</mat-label>
                <input matInput type="number" min="0" max="9999999999.99" step="0.01" formControlName="amount" />
                @if (formCarga.controls.amount.hasError('servidor')) {
                  <mat-error>{{ formCarga.controls.amount.getError('servidor') }}</mat-error>
                } @else if (formCarga.controls.amount.invalid) {
                  <mat-error>Importe obligatorio, no negativo y con hasta 2 decimales</mat-error>
                }
              </mat-form-field>
              <div class="barra">
                <button mat-flat-button color="primary" type="submit"
                  [disabled]="formCarga.invalid || servicio.ocupado() || !puedeModificar() || !!preguntaImporteCero()">Cargar</button>
                <button mat-button type="button" (click)="cerrarCarga()">Cancelar</button>
              </div>
              @if (preguntaImporteCero()) {
                <div class="confirmacion" role="alertdialog" aria-labelledby="titulo-cero">
                  <p id="titulo-cero"><strong>{{ preguntaImporteCero() }}</strong></p>
                  <div class="barra">
                    <button mat-flat-button color="primary" type="button" [disabled]="servicio.ocupado()"
                      (click)="confirmarImporteCero()">Cargar igual</button>
                    <button mat-button type="button" [disabled]="servicio.ocupado()"
                      (click)="cancelarImporteCero()">No cargar</button>
                  </div>
                </div>
              }
            </form>
          }

          @if (cuenta(); as c) {
            <div class="panel">
              <p><strong>Cuenta corriente de {{ c.name }}</strong> ({{ c.businessUnitName }})
                · <span class="saldo">Saldo: $ {{ pesos(c.saldo) }}</span></p>
              @if (c.movimientos.length === 0) {
                <p>Sin movimientos.</p>
              } @else {
                <table mat-table [dataSource]="c.movimientos">
                  <ng-container matColumnDef="fecha">
                    <th mat-header-cell *matHeaderCellDef>Fecha</th>
                    <td mat-cell *matCellDef="let m">{{ fecha(m.fecha) }}</td>
                  </ng-container>
                  <ng-container matColumnDef="tipo">
                    <th mat-header-cell *matHeaderCellDef>Tipo</th>
                    <td mat-cell *matCellDef="let m">{{ m.tipo }}</td>
                  </ng-container>
                  <ng-container matColumnDef="concepto">
                    <th mat-header-cell *matHeaderCellDef>Concepto</th>
                    <td mat-cell *matCellDef="let m">{{ m.concepto }}</td>
                  </ng-container>
                  <ng-container matColumnDef="importe">
                    <th mat-header-cell *matHeaderCellDef>Importe</th>
                    <td mat-cell *matCellDef="let m" class="numero">{{ pesos(m.importe) }}</td>
                  </ng-container>
                  <ng-container matColumnDef="saldo">
                    <th mat-header-cell *matHeaderCellDef>Saldo</th>
                    <td mat-cell *matCellDef="let m" class="numero">{{ pesos(m.saldo) }}</td>
                  </ng-container>
                  <tr mat-header-row *matHeaderRowDef="columnasCuenta"></tr>
                  <tr mat-row *matRowDef="let m; columns: columnasCuenta" class="fila-movimiento"></tr>
                </table>
              }
              <button mat-button type="button" (click)="cuenta.set(null)">Cerrar cuenta corriente</button>
            </div>
          }

          @if (aviso()) { <p class="error" role="alert">{{ aviso() }}</p> }
        </mat-card-content>
      </mat-card>
    }
  `,
  styles: `
    .impuestos { margin: 12px 0; }
    .barra { display: flex; gap: 12px; align-items: center; margin: 8px 0; flex-wrap: wrap; }
    table { width: 100%; }
    td.numero { text-align: right; }
    .panel { border: 1px solid #ccc; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
    .confirmacion { border: 2px solid #b00020; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
  `,
})
export class Impuestos {
  private readonly auth = inject(AuthService);
  readonly servicio = inject(ImpuestosService);
  readonly tipos = TIPOS_SERVICIO;
  readonly columnas = ['nombre', 'tipo', 'residencia', 'acciones'];
  readonly columnasPagar = ['vence', 'item', 'residencia', 'periodo', 'importe', 'pagar'];
  readonly columnasCuenta = ['fecha', 'tipo', 'concepto', 'importe', 'saldo'];
  readonly fecha = fecha;
  readonly mes = mes;
  readonly pesos = pesos;
  readonly meses = MESES;

  readonly servicios = signal<ImpuestoServicio[]>([]);
  readonly pendientes = signal<CargoParaPagar[]>([]);
  /** Mensaje si no se pudo cargar "Para pagar": se muestra en lugar de "No hay nada para pagar". */
  readonly errorPendientes = signal('');
  private readonly unidades = signal<UnidadGestion[] | null>(null);
  /** Residencias para el alta: las del backend o, sin permiso en residencias, las de los ítems ya cargados. */
  readonly unidadesAlta = computed<UnidadGestion[]>(() => this.unidades() ??
    [...new Map(this.servicios().map((s) => [s.businessUnitId, { id: s.businessUnitId, name: s.businessUnitName }])).values()]);

  readonly mostrandoAlta = signal(false);
  /** Ítem cuya baja espera confirmación. */
  readonly aQuitar = signal<ImpuestoServicio | null>(null);
  /** Ítem al que se le está cargando un período. */
  readonly aCargar = signal<ImpuestoServicio | null>(null);
  /** HU09b CA3: pregunta del backend ante importe cero; mientras está, no se guardó nada. */
  readonly preguntaImporteCero = signal('');
  readonly cuenta = signal<CuentaCorriente | null>(null);
  /** Último aviso de error al quitar: el cartel es efímero, el aviso queda en pantalla. */
  readonly aviso = signal('');

  private permiso(m: 'canView' | 'canModify') {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((x) => x.moduleCode === 'impuestos' && x[m]));
  }
  /** El vencimiento no puede ser anterior al período (el backend lo controla igual). */
  inicioDelPeriodo(): Date {
    const { periodMonth, periodYear } = this.formCarga.getRawValue();
    const clave = `${periodYear}-${periodMonth}`;
    // Mismo objeto mientras no cambie el período: un Date nuevo en cada revisión haría saltar el chequeo de Angular.
    if (clave !== this.claveInicio) { this.claveInicio = clave; this.inicioPeriodo = new Date(Number(periodYear), Number(periodMonth) - 1, 1); }
    return this.inicioPeriodo;
  }
  private claveInicio = '';
  private inicioPeriodo = new Date(2000, 0, 1);
  readonly puedeVer = computed(() => this.permiso('canView') || this.permiso('canModify'));
  readonly puedeModificar = computed(() => this.permiso('canModify'));

  private readonly fb = inject(FormBuilder);
  readonly formAlta = this.fb.group({
    businessUnitId: this.fb.control<number | null>(null, Validators.required),
    name: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(100), noEnBlanco]),
    serviceType: this.fb.nonNullable.control('', [Validators.required, Validators.pattern(/^(impuesto|servicio)$/)]),
  });
  readonly formCarga = this.fb.group({
    // Mes y año por separado: el campo de mes del navegador no existe en Firefox ni en Safari de escritorio.
    periodMonth: this.fb.nonNullable.control('', [Validators.required, Validators.pattern(/^(0[1-9]|1[0-2])$/)]),
    // nonNullable: al abrir otra carga (reset) vuelve al año actual, no queda vacío.
    periodYear: this.fb.control<number | null>(new Date().getFullYear(), { nonNullable: true,
      validators: [Validators.required, Validators.min(2000), Validators.max(2100), Validators.pattern(/^\d{4}$/)] }),
    dueDate: this.fb.nonNullable.control('', [Validators.required, Validators.pattern(/^\d{4}-\d{2}-\d{2}$/)]),
    amount: this.fb.control<number | null>(null, [Validators.required, Validators.min(0), hastaDosDecimales]),
  });

  constructor() {
    if (this.puedeVer()) void this.recargar();
  }

  async recargar() {
    const [servicios, pendientes] = await Promise.all([this.servicio.listar(), this.servicio.paraPagar()]);
    this.servicios.set(servicios);
    this.pendientes.set(pendientes.datos);
    this.errorPendientes.set(pendientes.error);
  }

  async abrirAlta() {
    this.formAlta.reset();
    this.mostrandoAlta.set(true);
    if (this.unidades() === null) this.unidades.set(await this.servicio.unidades());
  }

  cerrarAlta() {
    this.formAlta.reset();
    this.mostrandoAlta.set(false);
  }

  /** Muestra los errores del backend junto a su campo. */
  private marcar(form: FormGroup, errores: ErrorCampo[]) {
    for (const e of errores) {
      const control = form.get(e.campo);
      if (!control) continue;
      control.setErrors({ ...control.errors, servidor: e.mensaje });
      control.markAsTouched();
    }
  }

  async agregar() {
    if (this.formAlta.invalid || this.servicio.ocupado()) return;
    const { businessUnitId, name, serviceType } = this.formAlta.getRawValue();
    const r = await this.servicio.crear(businessUnitId!, name, serviceType);
    if (r.ok) {
      this.cerrarAlta();
      await this.recargar();
      return;
    }
    // 400 con errores[{campo, mensaje}]; 409 = ya existe en esa residencia (va junto al nombre).
    this.marcar(this.formAlta, r.estado === 409 ? [{ campo: 'name', mensaje: r.mensaje }] : r.errores);
  }

  pedirQuitar(s: ImpuestoServicio) {
    this.aviso.set('');
    this.aQuitar.set(s);
  }

  async confirmarQuitar() {
    const s = this.aQuitar();
    if (!s || this.servicio.ocupado()) return;
    const r = await this.servicio.quitar(s.id);
    this.aQuitar.set(null);
    if (r.ok) {
      if (this.aCargar()?.id === s.id) this.cerrarCarga();
      if (this.cuenta()?.id === s.id) this.cuenta.set(null);
      await this.recargar();
    }
    // 409 (tiene movimientos o ya estaba inactivo): el mensaje queda visible y el ítem sigue en la lista.
    else this.aviso.set(r.mensaje);
  }

  abrirCarga(s: ImpuestoServicio) {
    this.formCarga.reset();
    this.preguntaImporteCero.set('');
    this.aCargar.set(s);
  }

  cerrarCarga() {
    this.formCarga.reset();
    this.preguntaImporteCero.set('');
    this.aCargar.set(null);
  }

  async cargar(confirmarImporteCero = false) {
    const s = this.aCargar();
    if (!s || this.formCarga.invalid || this.servicio.ocupado()) return;
    const { periodMonth, periodYear, dueDate, amount } = this.formCarga.getRawValue();
    // El período es un mes: se envía como su primer día ('AAAA-MM-01').
    const r = await this.servicio.cargar(s.id, `${periodYear}-${periodMonth}-01`, dueDate, Number(amount), confirmarImporteCero);
    if (r.requiereConfirmacion) {
      this.preguntaImporteCero.set(r.mensaje);
      return;
    }
    if (r.estado === 0 && !r.mensaje) return; // segundo clic ignorado mientras guardaba
    this.preguntaImporteCero.set('');
    if (r.ok) {
      this.cerrarCarga();
      await this.recargar();
      if (this.cuenta()?.id === s.id) await this.verCuenta(s);
      return;
    }
    // 409 = período ya cargado; 400 con errores por campo. Los del período van junto al mes.
    const errores = r.estado === 409 ? [{ campo: 'period', mensaje: r.mensaje }] : r.errores;
    this.marcar(this.formCarga, errores.map((e) => e.campo === 'period' ? { ...e, campo: 'periodMonth' } : e));
  }

  /** HU09b CA3: el usuario confirma el importe cero y se reenvía con `confirmarImporteCero: true`. */
  confirmarImporteCero() {
    return this.cargar(true);
  }

  cancelarImporteCero() {
    this.preguntaImporteCero.set('');
  }

  async verCuenta(s: ImpuestoServicio) {
    this.cuenta.set(await this.servicio.cuenta(s.id));
  }
}
