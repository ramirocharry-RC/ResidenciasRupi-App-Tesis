import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import { Unidad } from '../residencias/residencias.service';
import { CamaLibre, Reserva, ReservasService, anioEnCurso } from './reservas.service';

/** Fecha del backend (aaaa-mm-dd) como dd/mm/aaaa, sin depender del huso del navegador. */
const fechaCorta = (iso: string) => {
  const [a, m, d] = iso.slice(0, 10).split('-');
  return d && m && a ? `${d}/${m}/${a}` : iso;
};

/**
 * P-06 Reservas de camas (HU06a1 registrar, HU06a2 año siguiente, HU06a3 consultar por residencia y año).
 * Ver: módulo reservas con permiso "ver" (o Administrador). Reservar: permiso "modificar".
 * La reserva no lleva plata: la seña es un ingreso de caja (HU04) vinculado al residente. El backend vuelve a validar todo.
 */
@Component({
  selector: 'app-reservas',
  standalone: false,
  template: `
    @if (puedeVer()) {
      <mat-card class="reservas">
        <mat-card-header><mat-card-title>Reservas de camas</mat-card-title></mat-card-header>
        <mat-card-content>
          <form [formGroup]="filtro" (ngSubmit)="consultar()" class="barra">
            <mat-form-field appearance="outline">
              <mat-label>Residencia</mat-label>
              <mat-select formControlName="unitId">
                <mat-option [value]="null">Todas</mat-option>
                @for (r of residencias(); track r.id) { <mat-option [value]="r.id">{{ r.name }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Año</mat-label>
              <input matInput type="number" formControlName="year" min="1" max="9999" />
              @if (filtro.controls.year.invalid) { <mat-error>Ingresá un año válido o dejalo vacío</mat-error> }
            </mat-form-field>
            <button mat-button type="submit" [disabled]="filtro.invalid">Consultar</button>
            <button mat-flat-button color="primary" type="button" [disabled]="!puedeModificar() || mostrandoAlta()"
              (click)="abrirAlta()">Nueva reserva</button>
          </form>

          <table mat-table [dataSource]="reservas()">
            <ng-container matColumnDef="residente">
              <th mat-header-cell *matHeaderCellDef>Residente</th>
              <td mat-cell *matCellDef="let r">{{ r.residente }}</td>
            </ng-container>
            <ng-container matColumnDef="residencia">
              <th mat-header-cell *matHeaderCellDef>Residencia</th>
              <td mat-cell *matCellDef="let r">{{ r.residencia }}</td>
            </ng-container>
            <ng-container matColumnDef="cama">
              <th mat-header-cell *matHeaderCellDef>Cama</th>
              <td mat-cell *matCellDef="let r">{{ r.habitacion }}-{{ r.cama }}</td>
            </ng-container>
            <ng-container matColumnDef="anio">
              <th mat-header-cell *matHeaderCellDef>Año</th>
              <td mat-cell *matCellDef="let r">{{ r.anio }}</td>
            </ng-container>
            <ng-container matColumnDef="fecha">
              <th mat-header-cell *matHeaderCellDef>Fecha</th>
              <td mat-cell *matCellDef="let r">{{ fecha(r.fecha) }}</td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="columnas"></tr>
            <tr mat-row *matRowDef="let r; columns: columnas" class="fila-reserva"></tr>
          </table>
          @if (reservas().length === 0) { <p class="vacio">{{ mensajeVacio() }}</p> }

          @if (mostrandoAlta()) {
            <form [formGroup]="form" (ngSubmit)="guardar()" class="formulario">
              <h3>Nueva reserva</h3>
              <mat-form-field appearance="outline">
                <mat-label>N.º de residente</mat-label>
                <input matInput type="number" formControlName="residentId" min="1" max="999999999" />
                <mat-hint>Todavía no hay lista de residentes: ingresá su número</mat-hint>
                @if (form.controls.residentId.hasError('servidor')) {
                  <mat-error>{{ form.controls.residentId.getError('servidor') }}</mat-error>
                } @else if (form.controls.residentId.invalid) {
                  <mat-error>El residente es obligatorio (un número mayor que 0)</mat-error>
                }
              </mat-form-field>

              @if (camasALaMano()) {
                <mat-form-field appearance="outline">
                  <mat-label>N.º de cama</mat-label>
                  <input matInput type="number" formControlName="bedId" min="1" max="999999999" />
                  @if (form.controls.bedId.hasError('servidor')) {
                    <mat-error>{{ form.controls.bedId.getError('servidor') }}</mat-error>
                  } @else if (form.controls.bedId.invalid) {
                    <mat-error>La cama es obligatoria</mat-error>
                  }
                </mat-form-field>
              } @else {
                <mat-form-field appearance="outline">
                  <mat-label>Residencia</mat-label>
                  <mat-select formControlName="unitId">
                    @for (r of residencias(); track r.id) { <mat-option [value]="r.id">{{ r.name }}</mat-option> }
                  </mat-select>
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Cama</mat-label>
                  <mat-select formControlName="bedId">
                    @for (c of camas(); track c.id) { <mat-option [value]="c.id">{{ c.etiqueta }}</mat-option> }
                  </mat-select>
                  @if (form.controls.unitId.value !== null && camas().length === 0) {
                    <mat-hint>No hay camas libres en esa residencia</mat-hint>
                  }
                  @if (form.controls.bedId.hasError('servidor')) {
                    <mat-error>{{ form.controls.bedId.getError('servidor') }}</mat-error>
                  } @else if (form.controls.bedId.invalid) {
                    <mat-error>Elegí la residencia y una cama libre</mat-error>
                  }
                </mat-form-field>
              }

              <mat-form-field appearance="outline">
                <mat-label>Año</mat-label>
                <mat-select formControlName="reservationYear">
                  @for (a of anios; track a) { <mat-option [value]="a">{{ a }}</mat-option> }
                </mat-select>
                @if (form.controls.reservationYear.hasError('servidor')) {
                  <mat-error>{{ form.controls.reservationYear.getError('servidor') }}</mat-error>
                } @else if (form.controls.reservationYear.invalid) {
                  <mat-error>El año debe ser el año en curso o el siguiente</mat-error>
                }
              </mat-form-field>

              <div class="barra">
                <button mat-flat-button color="primary" type="submit"
                  [disabled]="form.invalid || servicio.ocupado() || !puedeModificar()">Reservar</button>
                <button mat-button type="button" [disabled]="servicio.ocupado()" (click)="cerrarAlta()">Cancelar</button>
              </div>
            </form>
          }
        </mat-card-content>
      </mat-card>
    }
  `,
  styles: `
    .reservas { margin: 12px 0; }
    .barra { display: flex; flex-wrap: wrap; gap: 12px; align-items: center; margin: 8px 0; }
    .formulario { display: flex; flex-direction: column; max-width: 420px; border: 1px solid #ccc; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
    table { width: 100%; }
  `,
})
export class Reservas {
  private readonly auth = inject(AuthService);
  readonly servicio = inject(ReservasService);
  readonly columnas = ['residente', 'residencia', 'cama', 'anio', 'fecha'];
  readonly fecha = fechaCorta;
  /** Años que se pueden reservar: el año en curso o el siguiente (spec HU06a2, decisión resuelta). */
  readonly anios = [anioEnCurso(), anioEnCurso() + 1];

  readonly reservas = signal<Reserva[]>([]);
  readonly mensajeVacio = signal('No hay reservas');
  readonly residencias = signal<Unidad[]>([]);
  readonly camas = signal<CamaLibre[]>([]);
  /** Sin permiso (403) para ver residencias o camas: la cama se ingresa por número (pendiente: lista propia de reservas). */
  readonly camasALaMano = signal(false);
  readonly mostrandoAlta = signal(false);
  private pedidoCamas = 0;

  private permiso(m: 'canView' | 'canModify') {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((x) => x.moduleCode === 'reservas' && x[m]));
  }
  readonly puedeVer = computed(() => this.permiso('canView') || this.permiso('canModify'));
  readonly puedeModificar = computed(() => this.permiso('canModify'));

  private readonly fb = inject(FormBuilder);
  readonly filtro = this.fb.group({
    unitId: this.fb.control<number | null>(null),
    year: this.fb.control<number | null>(null, [Validators.min(1), Validators.max(9999), Validators.pattern(/^\d+$/)]),
  });
  readonly form = this.fb.group({
    residentId: this.fb.control<number | null>(null, [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)]),
    /** Solo sirve para elegir la cama; no se envía. */
    unitId: this.fb.control<number | null>(null),
    bedId: this.fb.control<number | null>(null, [Validators.required, Validators.min(1)]),
    reservationYear: this.fb.control<number | null>(null,
      [Validators.required, Validators.min(anioEnCurso()), Validators.max(anioEnCurso() + 1)]),
  });

  constructor() {
    this.form.controls.unitId.valueChanges.subscribe((id) => void this.cargarCamas(id));
    if (this.puedeVer()) {
      void this.cargarResidencias();
      void this.consultar();
    }
  }

  private async cargarResidencias() {
    const lista = await this.servicio.residencias();
    this.residencias.set(Array.isArray(lista) ? lista : []);
    if (lista === 'sin-permiso') this.camasALaMano.set(true);
  }

  /**
   * Camas libres de la residencia elegida. Antes de pedirlas se limpian la lista y la cama elegida, para que no
   * se pueda reservar una cama de la residencia anterior mientras llega la respuesta. Solo un 403 pasa al modo
   * "número de cama a mano"; otro error ya mostró su cartel y deja la lista vacía.
   */
  private async cargarCamas(unitId: number | null) {
    const pedido = ++this.pedidoCamas;
    this.camas.set([]);
    if (!this.camasALaMano()) this.form.controls.bedId.setValue(null);
    if (unitId === null) return;
    const lista = await this.servicio.camasLibres(unitId);
    if (pedido !== this.pedidoCamas) return; // llegó la respuesta de una residencia elegida antes
    if (lista === 'sin-permiso') { this.camasALaMano.set(true); return; }
    if (lista === 'error') return;
    this.camas.set(lista);
  }

  async consultar() {
    if (this.filtro.invalid) return;
    const { unitId, year } = this.filtro.getRawValue();
    const r = await this.servicio.listar(unitId ?? null, year ?? null);
    this.reservas.set(r.reservas);
    this.mensajeVacio.set(r.mensaje);
  }

  abrirAlta() {
    this.form.reset();
    this.mostrandoAlta.set(true);
  }

  cerrarAlta() {
    this.form.reset();
    this.mostrandoAlta.set(false);
  }

  async guardar() {
    if (this.form.invalid || this.servicio.ocupado()) return;
    const { residentId, bedId, reservationYear } = this.form.getRawValue();
    const r = await this.servicio.reservar(residentId!, bedId!, reservationYear!);
    if (r.ok) {
      this.cerrarAlta();
      await this.consultar();
      return;
    }
    // Errores junto a su campo: 400 trae errores[{campo, mensaje}]; 404 residente o cama; 409 cama ocupada o reservada.
    let errores = r.errores;
    if (r.estado === 409) errores = [{ campo: 'bedId', mensaje: r.mensaje }];
    if (r.estado === 404) errores = [{ campo: /residente/i.test(r.mensaje) ? 'residentId' : 'bedId', mensaje: r.mensaje }];
    for (const e of errores) {
      const control = this.form.get(e.campo);
      if (!control) continue;
      control.setErrors({ ...control.errors, servidor: e.mensaje });
      control.markAsTouched();
    }
  }
}
