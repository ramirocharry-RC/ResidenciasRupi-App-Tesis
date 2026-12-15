import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormControl, ValidationErrors, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import {
  CamaVista, DatosHabitacion, Disponibilidad, HabitacionVista, HabitacionesService, OcupacionResidencia,
} from './habitaciones.service';

/** Un texto no puede ser solo espacios (el backend lo recorta y lo exige igual). */
const noEnBlanco = (c: AbstractControl): ValidationErrors | null =>
  typeof c.value === 'string' && c.value.length > 0 && c.value.trim().length === 0 ? { required: true } : null;

/** La fecha desde no puede ser posterior a la fecha hasta (el backend lo controla igual). */
const desdeAntesDeHasta = (g: AbstractControl): ValidationErrors | null => {
  const { desde, hasta } = g.value as { desde: string; hasta: string };
  return desde && hasta && desde > hasta ? { orden: true } : null;
};

/** Fecha local en formato AAAA-MM-DD (el que esperan el backend y el campo de fecha). */
const iso = (d: Date) =>
  `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

/** Máximo de camas por habitación: el mismo que valida el backend (Estimado, la spec no lo fija). */
export const CAMAS_MAXIMO = 20;

/**
 * Habitaciones y camas (HU14a gestionar habitaciones, HU14b consultar camas y disponibilidad).
 * Mapa de navegación: "Tablero de camas" y "Ficha de habitación"; sin maqueta P-xx propia (sigue el estilo de P-10).
 * Ver: módulo habitaciones con permiso "ver" (o Administrador). Crear, editar y deshabilitar camas: "modificar".
 * El backend vuelve a controlar permisos y validaciones.
 */
@Component({
  selector: 'app-habitaciones',
  standalone: false,
  template: `
    @if (puedeVer()) {
      <mat-card class="habitaciones">
        <mat-card-header><mat-card-title>Habitaciones y camas</mat-card-title></mat-card-header>
        <mat-card-content>
          <h3>Ocupación por residencia</h3>
          <form [formGroup]="periodo" (ngSubmit)="consultarOcupacion()" class="barra">
            <mat-form-field appearance="outline">
              <mat-label>Desde</mat-label>
              <input matInput type="date" formControlName="desde" />
              @if (periodo.controls.desde.invalid) { <mat-error>Indicá la fecha desde</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Hasta</mat-label>
              <input matInput type="date" formControlName="hasta" />
              @if (periodo.controls.hasta.invalid) { <mat-error>Indicá la fecha hasta</mat-error> }
            </mat-form-field>
            <button mat-stroked-button type="submit" [disabled]="periodo.invalid || consultando()">Consultar</button>
          </form>
          @if (periodo.hasError('orden')) {
            <p class="error" role="alert">La fecha desde no puede ser posterior a la fecha hasta</p>
          }
          <table mat-table [dataSource]="ocupacion()">
            <ng-container matColumnDef="residencia">
              <th mat-header-cell *matHeaderCellDef>Residencia</th>
              <td mat-cell *matCellDef="let o">{{ o.nombre }}</td>
            </ng-container>
            <ng-container matColumnDef="camas">
              <th mat-header-cell *matHeaderCellDef>Camas</th>
              <td mat-cell *matCellDef="let o">{{ o.camas }}</td>
            </ng-container>
            <ng-container matColumnDef="ocupadas">
              <th mat-header-cell *matHeaderCellDef>Ocupadas</th>
              <td mat-cell *matCellDef="let o">{{ o.ocupadas }}</td>
            </ng-container>
            <ng-container matColumnDef="porcentaje">
              <th mat-header-cell *matHeaderCellDef>Ocupación</th>
              <td mat-cell *matCellDef="let o">{{ porcentaje(o.porcentaje) }}</td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="columnasOcupacion"></tr>
            <tr mat-row *matRowDef="let o; columns: columnasOcupacion" class="fila-ocupacion"></tr>
          </table>
          @if (ocupacion().length === 0) { <p>No hay residencias activas para mostrar.</p> }

          <h3>Camas de la residencia</h3>
          <div class="barra">
            <mat-form-field appearance="outline">
              <mat-label>Residencia</mat-label>
              <mat-select [formControl]="residencia">
                @for (o of ocupacion(); track o.id) { <mat-option [value]="o.id">{{ o.nombre }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <button mat-flat-button color="primary" type="button"
              [disabled]="!puedeModificar() || mostrandoForm() || !disponibilidad()"
              (click)="abrirAlta()">Nueva habitación</button>
          </div>

          @if (mostrandoForm()) {
            <form [formGroup]="form" (ngSubmit)="guardar()" class="formulario">
              <strong>{{ editando() ? 'Editar la habitación ' + editando()!.numero : 'Nueva habitación' }}</strong>
              <mat-form-field appearance="outline">
                <mat-label>Número</mat-label>
                <input matInput formControlName="number" maxlength="10" />
                @if (form.controls.number.hasError('servidor')) {
                  <mat-error>{{ form.controls.number.getError('servidor') }}</mat-error>
                } @else if (form.controls.number.invalid) {
                  <mat-error>El número de habitación es obligatorio (hasta 10 caracteres)</mat-error>
                }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Tipo de habitación</mat-label>
                <input matInput formControlName="roomType" maxlength="30" />
                <mat-hint>Por ejemplo: individual, doble, triple</mat-hint>
                @if (form.controls.roomType.hasError('servidor')) {
                  <mat-error>{{ form.controls.roomType.getError('servidor') }}</mat-error>
                } @else if (form.controls.roomType.invalid) {
                  <mat-error>El tipo de habitación es obligatorio (hasta 30 caracteres)</mat-error>
                }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Género (opcional)</mat-label>
                <input matInput formControlName="gender" maxlength="15" />
                @if (form.controls.gender.hasError('servidor')) {
                  <mat-error>{{ form.controls.gender.getError('servidor') }}</mat-error>
                } @else if (form.controls.gender.invalid) {
                  <mat-error>El género admite hasta 15 caracteres</mat-error>
                }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Cantidad de camas</mat-label>
                <input matInput type="number" formControlName="bedCount" min="1" [max]="camasMaximo" step="1" />
                @if (form.controls.bedCount.hasError('servidor')) {
                  <mat-error>{{ form.controls.bedCount.getError('servidor') }}</mat-error>
                } @else if (form.controls.bedCount.invalid) {
                  <mat-error>La cantidad de camas va de 1 a {{ camasMaximo }}</mat-error>
                }
              </mat-form-field>
              @if (avisoCamas(); as a) { <p class="aviso">{{ a }}</p> }
              <div class="barra">
                <button mat-flat-button color="primary" type="submit"
                  [disabled]="form.invalid || servicio.ocupado() || !puedeModificar()">Guardar</button>
                <button mat-button type="button" [disabled]="servicio.ocupado()" (click)="cerrarForm()">Cancelar</button>
              </div>
            </form>
          }

          @if (disponibilidad(); as d) {
            @if (d.vacio) {
              <p class="vacio">{{ d.mensaje ?? 'La residencia no tiene camas cargadas' }}</p>
            } @else {
              <table mat-table [dataSource]="d.resumen" class="resumen">
                <ng-container matColumnDef="genero">
                  <th mat-header-cell *matHeaderCellDef>Género</th>
                  <td mat-cell *matCellDef="let r">{{ r.genero ?? 'sin indicar' }}</td>
                </ng-container>
                <ng-container matColumnDef="tipo">
                  <th mat-header-cell *matHeaderCellDef>Tipo de habitación</th>
                  <td mat-cell *matCellDef="let r">{{ r.tipoHabitacion }}</td>
                </ng-container>
                <ng-container matColumnDef="camas">
                  <th mat-header-cell *matHeaderCellDef>Camas</th>
                  <td mat-cell *matCellDef="let r">{{ r.camas }}</td>
                </ng-container>
                <ng-container matColumnDef="libres">
                  <th mat-header-cell *matHeaderCellDef>Libres</th>
                  <td mat-cell *matCellDef="let r">{{ r.libres }}</td>
                </ng-container>
                <ng-container matColumnDef="ocupadas">
                  <th mat-header-cell *matHeaderCellDef>Ocupadas</th>
                  <td mat-cell *matCellDef="let r">{{ r.ocupadas }}</td>
                </ng-container>
                <tr mat-header-row *matHeaderRowDef="columnasResumen"></tr>
                <tr mat-row *matRowDef="let r; columns: columnasResumen" class="fila-resumen"></tr>
              </table>
            }

            <!-- Las habitaciones se ven siempre, aunque no tengan camas habilitadas, para poder editarlas. -->
            @if (d.habitaciones.length > 0) {
              <table mat-table [dataSource]="d.habitaciones">
                <ng-container matColumnDef="numero">
                  <th mat-header-cell *matHeaderCellDef>Habitación</th>
                  <td mat-cell *matCellDef="let h">{{ h.numero }}</td>
                </ng-container>
                <ng-container matColumnDef="tipo">
                  <th mat-header-cell *matHeaderCellDef>Tipo</th>
                  <td mat-cell *matCellDef="let h">{{ h.tipoHabitacion }}</td>
                </ng-container>
                <ng-container matColumnDef="genero">
                  <th mat-header-cell *matHeaderCellDef>Género</th>
                  <td mat-cell *matCellDef="let h">{{ h.genero ?? 'sin indicar' }}</td>
                </ng-container>
                <ng-container matColumnDef="camas">
                  <th mat-header-cell *matHeaderCellDef>Camas</th>
                  <td mat-cell *matCellDef="let h">
                    @if (h.camas.length === 0) { <span class="sin-camas">sin camas habilitadas</span> }
                    @for (c of h.camas; track c.id) {
                      <span class="cama" [class.libre]="c.estado === 'libre'" [class.ocupada]="c.estado === 'ocupada'">
                        {{ c.numero }} {{ c.estado }}
                        @if (c.estado === 'libre') {
                          <button mat-button type="button" [disabled]="!puedeModificar() || servicio.ocupado()"
                            (click)="pedirDeshabilitar(h, c)">Deshabilitar</button>
                        }
                      </span>
                    }
                  </td>
                </ng-container>
                <ng-container matColumnDef="acciones">
                  <th mat-header-cell *matHeaderCellDef>Acciones</th>
                  <td mat-cell *matCellDef="let h">
                    <button mat-button type="button" [disabled]="!puedeModificar() || mostrandoForm() || servicio.ocupado()"
                      (click)="editar(h)">Editar</button>
                  </td>
                </ng-container>
                <tr mat-header-row *matHeaderRowDef="columnasHabitaciones"></tr>
                <tr mat-row *matRowDef="let h; columns: columnasHabitaciones" class="fila-habitacion"></tr>
              </table>
            }
          }

          @if (aConfirmar(); as x) {
            <div class="confirmacion" role="alertdialog" aria-labelledby="titulo-deshabilitar">
              <p id="titulo-deshabilitar"><strong>¿Deshabilitar la cama {{ x.cama.numero }} de la habitación {{ x.habitacion.numero }}?</strong></p>
              <p>No se borra: deja de ofrecerse y conserva su historial.</p>
              <div class="barra">
                <button mat-flat-button color="warn" type="button" [disabled]="servicio.ocupado()"
                  (click)="confirmarDeshabilitar()">Deshabilitar</button>
                <button mat-button type="button" [disabled]="servicio.ocupado()" (click)="aConfirmar.set(null)">Cancelar</button>
              </div>
            </div>
          }

          @if (aviso()) { <p class="error" role="alert">{{ aviso() }}</p> }
        </mat-card-content>
      </mat-card>
    }
  `,
  styles: `
    .habitaciones { margin: 12px 0; }
    .barra { display: flex; gap: 12px; align-items: center; flex-wrap: wrap; margin: 8px 0; }
    table { width: 100%; margin: 8px 0; }
    .cama { display: inline-flex; align-items: center; gap: 4px; margin: 2px 8px 2px 0; }
    .cama.ocupada { color: #888; }
    .aviso { color: #8a5a00; }
    .confirmacion { border: 2px solid #b00020; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
  `,
})
export class Habitaciones {
  private readonly auth = inject(AuthService);
  readonly servicio = inject(HabitacionesService);
  readonly camasMaximo = CAMAS_MAXIMO;
  readonly columnasOcupacion = ['residencia', 'camas', 'ocupadas', 'porcentaje'];
  readonly columnasResumen = ['genero', 'tipo', 'camas', 'libres', 'ocupadas'];
  readonly columnasHabitaciones = ['numero', 'tipo', 'genero', 'camas', 'acciones'];

  readonly ocupacion = signal<OcupacionResidencia[]>([]);
  readonly consultando = signal(false);
  readonly disponibilidad = signal<Disponibilidad | null>(null);
  readonly mostrandoForm = signal(false);
  /** Habitación que se está editando; null si el formulario es de alta. */
  readonly editando = signal<HabitacionVista | null>(null);
  /** Cama cuya deshabilitación espera confirmación (no se puede volver a habilitar desde la pantalla). */
  readonly aConfirmar = signal<{ habitacion: HabitacionVista; cama: CamaVista } | null>(null);
  /** Último aviso de error: el cartel es efímero, el aviso queda en pantalla. */
  readonly aviso = signal('');

  private permiso(m: 'canView' | 'canModify') {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((x) => x.moduleCode === 'habitaciones' && x[m]));
  }
  readonly puedeVer = computed(() => this.permiso('canView') || this.permiso('canModify'));
  readonly puedeModificar = computed(() => this.permiso('canModify'));

  private readonly fb = inject(FormBuilder);
  /** Período de la ocupación: por defecto, el mes en curso. */
  readonly periodo = this.fb.nonNullable.group({
    desde: [iso(new Date(new Date().getFullYear(), new Date().getMonth(), 1)), Validators.required],
    hasta: [iso(new Date(new Date().getFullYear(), new Date().getMonth() + 1, 0)), Validators.required],
  }, { validators: desdeAntesDeHasta });
  readonly residencia = new FormControl<number | null>(null);
  readonly form = this.fb.group({
    number: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(10), noEnBlanco]),
    roomType: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(30), noEnBlanco]),
    gender: this.fb.nonNullable.control('', [Validators.maxLength(15)]),
    bedCount: this.fb.control<number | null>(null,
      [Validators.required, Validators.min(1), Validators.max(CAMAS_MAXIMO), Validators.pattern(/^\d+$/)]),
  });

  constructor() {
    this.residencia.valueChanges.subscribe(() => {
      this.cerrarForm();
      this.aConfirmar.set(null);
      this.aviso.set('');
      void this.cargarCamas();
    });
    if (this.puedeVer()) void this.consultarOcupacion();
  }

  porcentaje(p: number) {
    return `${String(p).replace('.', ',')} %`;
  }

  /** HU14b CA2. La lista de residencias activas sale de la misma consulta (no depende del módulo residencias). */
  async consultarOcupacion() {
    if (this.periodo.invalid || this.consultando()) return;
    const { desde, hasta } = this.periodo.getRawValue();
    this.consultando.set(true);
    try {
      const lista = await this.servicio.ocupacion(desde, hasta);
      this.ocupacion.set(lista);
      const elegida = this.residencia.value;
      if (lista.length > 0 && !lista.some((o) => o.id === elegida)) this.residencia.setValue(lista[0].id);
      else if (lista.length === 0) this.disponibilidad.set(null);
    } finally {
      this.consultando.set(false);
    }
  }

  /** Número del último pedido de camas: una respuesta de un pedido anterior (otra residencia) se descarta. */
  private pedidoCamas = 0;

  /** HU14b CA1 y CA3: camas de la residencia elegida. */
  async cargarCamas() {
    const pedido = ++this.pedidoCamas;
    const id = this.residencia.value;
    // Al cambiar de residencia no se siguen mostrando las camas de la anterior mientras llega la respuesta.
    if (this.disponibilidad()?.unidad.id !== id) this.disponibilidad.set(null);
    const d = id == null ? null : await this.servicio.disponibilidad(id);
    if (pedido !== this.pedidoCamas || this.residencia.value !== id) return; // respuesta vieja: llegó tarde
    this.disponibilidad.set(d);
  }

  abrirAlta() {
    this.editando.set(null);
    this.form.reset();
    this.aviso.set('');
    this.mostrandoForm.set(true);
  }

  editar(h: HabitacionVista) {
    this.editando.set(h);
    this.form.reset({ number: h.numero, roomType: h.tipoHabitacion, gender: h.genero ?? '', bedCount: h.camas.length });
    this.aviso.set('');
    this.mostrandoForm.set(true);
  }

  cerrarForm() {
    this.form.reset();
    this.editando.set(null);
    this.mostrandoForm.set(false);
  }

  /** HU14a CA2: antes de guardar, avisa qué camas se van a deshabilitar al bajar la cantidad (las últimas, como el backend). */
  avisoCamas(): string {
    const h = this.editando();
    const pedidas = this.form.controls.bedCount.value;
    if (!h || pedidas == null || this.form.controls.bedCount.invalid || pedidas >= h.camas.length) return '';
    const sobrantes = h.camas.slice(pedidas);
    const ocupadas = sobrantes.filter((c) => c.estado === 'ocupada').map((c) => c.numero);
    if (ocupadas.length > 0) return `Esa cama está ocupada (${ocupadas.join(', ')}): no se puede quitar de la habitación`;
    const nombres = sobrantes.map((c) => c.numero).join(', ');
    return sobrantes.length === 1
      ? `Se deshabilita la última cama (${nombres}); conserva su historial.`
      : `Se deshabilitan las últimas ${sobrantes.length} camas (${nombres}); conservan su historial.`;
  }

  async guardar() {
    const unidad = this.residencia.value;
    if (this.form.invalid || this.servicio.ocupado() || unidad == null) return;
    const v = this.form.getRawValue();
    const datos: DatosHabitacion = {
      number: v.number.trim(), roomType: v.roomType.trim(), gender: v.gender.trim() || null, bedCount: v.bedCount!,
    };
    const h = this.editando();
    const r = h ? await this.servicio.modificar(h.id, datos) : await this.servicio.crear(unidad, datos);
    if (r.ok) {
      this.cerrarForm();
      await this.recargar();
      return;
    }
    if (r.estado === 0 && !r.mensaje) return; // pedido ignorado por doble clic
    // Errores del backend junto a su campo: 400 con errores[{campo, mensaje}]; 409 cama ocupada o número repetido.
    const errores = r.estado === 409
      ? [{ campo: /ocupada/i.test(r.mensaje) ? 'bedCount' : 'number', mensaje: r.mensaje }]
      : r.errores;
    let junto = false;
    for (const e of errores) {
      const control = this.form.get(e.campo);
      if (!control) continue;
      control.setErrors({ ...control.errors, servidor: e.mensaje });
      control.markAsTouched();
      junto = true;
    }
    // Sin campo al que señalar (residencia o habitación inexistente, sin conexión): el aviso queda en pantalla.
    if (!junto) this.aviso.set(r.mensaje);
  }

  pedirDeshabilitar(habitacion: HabitacionVista, cama: CamaVista) {
    this.aviso.set('');
    this.aConfirmar.set({ habitacion, cama });
  }

  async confirmarDeshabilitar() {
    const x = this.aConfirmar();
    if (!x || this.servicio.ocupado()) return;
    const r = await this.servicio.deshabilitarCama(x.cama.id);
    this.aConfirmar.set(null);
    if (r.ok) await this.recargar();
    // 409 (la cama quedó ocupada o ya estaba deshabilitada): el mensaje del backend queda visible.
    else this.aviso.set(r.mensaje);
  }

  /** Tras un cambio, vuelve a leer las camas y la ocupación (las dos cambian). */
  private async recargar() {
    await this.cargarCamas();
    await this.consultarOcupacion();
  }
}
