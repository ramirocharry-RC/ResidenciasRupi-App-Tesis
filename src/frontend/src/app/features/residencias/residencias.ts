import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormControl, ValidationErrors, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { AuthService } from '../../core/auth.service';
import { ResidenciasService, TIPOS_UNIDAD, Unidad } from './residencias.service';

/** El nombre no puede ser solo espacios (el backend lo recorta y lo exige igual). */
const noEnBlanco = (c: AbstractControl): ValidationErrors | null =>
  typeof c.value === 'string' && c.value.length > 0 && c.value.trim().length === 0 ? { required: true } : null;

/**
 * P-10 Residencias (HU12a crear unidad de negocio, HU12b inactivar residencia).
 * Ver: módulo residencias con permiso "ver" (o Administrador). Crear e inactivar: permiso "modificar".
 * El backend vuelve a controlar permisos y validaciones.
 */
@Component({
  selector: 'app-residencias',
  standalone: false,
  template: `
    @if (puedeVer()) {
      <mat-card class="residencias">
        <mat-card-header><mat-card-title>Residencias y unidades de negocio</mat-card-title></mat-card-header>
        <mat-card-content>
          <div class="barra">
            <button mat-flat-button color="primary" type="button" [disabled]="!puedeModificar() || mostrandoAlta()"
              (click)="abrirAlta()">Nueva residencia</button>
            <mat-checkbox [formControl]="verInactivas">Ver inactivas</mat-checkbox>
            <mat-form-field appearance="outline" class="buscar">
              <mat-label>Buscar por nombre</mat-label>
              <input matInput [formControl]="buscar" maxlength="100" />
            </mat-form-field>
          </div>

          @if (mostrandoAlta()) {
            <form [formGroup]="form" (ngSubmit)="guardar()" class="formulario">
              <mat-form-field appearance="outline">
                <mat-label>Nombre</mat-label>
                <input matInput formControlName="name" maxlength="100" />
                <mat-hint align="end">{{ form.controls.name.value.length }}/100</mat-hint>
                @if (form.controls.name.hasError('servidor')) {
                  <mat-error>{{ form.controls.name.getError('servidor') }}</mat-error>
                } @else if (form.controls.name.invalid) {
                  <mat-error>El nombre es obligatorio (hasta 100 caracteres)</mat-error>
                }
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Tipo</mat-label>
                <mat-select formControlName="unitType">
                  @for (t of tipos; track t) { <mat-option [value]="t">{{ t }}</mat-option> }
                </mat-select>
                @if (form.controls.unitType.hasError('servidor')) {
                  <mat-error>{{ form.controls.unitType.getError('servidor') }}</mat-error>
                } @else if (form.controls.unitType.invalid) {
                  <mat-error>El tipo debe ser residencia o kiosco</mat-error>
                }
              </mat-form-field>
              <div class="barra">
                <button mat-flat-button color="primary" type="submit"
                  [disabled]="form.invalid || servicio.ocupado() || !puedeModificar()">Guardar</button>
                <button mat-button type="button" (click)="cerrarAlta()">Cancelar</button>
              </div>
            </form>
          }

          <table mat-table [dataSource]="unidades()">
            <ng-container matColumnDef="nombre">
              <th mat-header-cell *matHeaderCellDef>Nombre</th>
              <td mat-cell *matCellDef="let u">{{ u.name }}</td>
            </ng-container>
            <ng-container matColumnDef="tipo">
              <th mat-header-cell *matHeaderCellDef>Tipo</th>
              <td mat-cell *matCellDef="let u">{{ u.unitType }}</td>
            </ng-container>
            <ng-container matColumnDef="estado">
              <th mat-header-cell *matHeaderCellDef>Estado</th>
              <td mat-cell *matCellDef="let u">{{ u.isActive ? 'activa' : 'inactiva' }}</td>
            </ng-container>
            <ng-container matColumnDef="acciones">
              <th mat-header-cell *matHeaderCellDef>Acciones</th>
              <td mat-cell *matCellDef="let u">
                @if (u.isActive) {
                  <button mat-button type="button" [disabled]="!puedeModificar() || servicio.ocupado()"
                    (click)="pedirInactivar(u)">Inactivar</button>
                } @else { — }
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="columnas"></tr>
            <tr mat-row *matRowDef="let u; columns: columnas" class="fila-unidad" [class.inactiva]="!u.isActive"></tr>
          </table>
          @if (unidades().length === 0) { <p>No hay residencias ni kioscos para mostrar.</p> }
          @if (paginas() > 1) {
            <div class="barra paginas">
              <button mat-button type="button" [disabled]="pagina() <= 1" (click)="irA(pagina() - 1)">Anterior</button>
              <span>Página {{ pagina() }} de {{ paginas() }} ({{ total() }} en total)</span>
              <button mat-button type="button" [disabled]="pagina() >= paginas()" (click)="irA(pagina() + 1)">Siguiente</button>
            </div>
          }

          @if (aConfirmar(); as u) {
            <div class="confirmacion" role="alertdialog" aria-labelledby="titulo-confirmacion">
              <p id="titulo-confirmacion"><strong>¿Inactivar {{ u.name }}?</strong></p>
              <p>No se borra nada: deja de mostrarse y conserva su historial.</p>
              <div class="barra">
                <button mat-flat-button color="warn" type="button" [disabled]="servicio.ocupado()"
                  (click)="confirmarInactivar()">Inactivar</button>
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
    .residencias { margin: 12px 0; }
    .buscar { flex: 1; max-width: 320px; }
    .barra { display: flex; gap: 12px; align-items: center; margin: 8px 0; }
    table { width: 100%; }
    tr.inactiva td { color: #888; }
    .confirmacion { border: 2px solid #b00020; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
  `,
})
export class Residencias {
  private readonly auth = inject(AuthService);
  readonly servicio = inject(ResidenciasService);
  readonly tipos = TIPOS_UNIDAD;
  readonly columnas = ['nombre', 'tipo', 'estado', 'acciones'];

  readonly unidades = signal<Unidad[]>([]);
  readonly mostrandoAlta = signal(false);
  /** Unidad cuya inactivación espera confirmación (acción que saca la unidad de los selectores). */
  readonly aConfirmar = signal<Unidad | null>(null);
  /** Último aviso de error al inactivar: el cartel es efímero, el aviso queda en pantalla. */
  readonly aviso = signal('');

  private permiso(m: 'canView' | 'canModify') {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((x) => x.moduleCode === 'residencias' && x[m]));
  }
  readonly puedeVer = computed(() => this.permiso('canView') || this.permiso('canModify'));
  readonly puedeModificar = computed(() => this.permiso('canModify'));

  readonly verInactivas = new FormControl(false, { nonNullable: true });
  readonly buscar = new FormControl('', { nonNullable: true });
  readonly pagina = signal(1);
  readonly total = signal(0);
  readonly tamano = signal(20);
  readonly paginas = computed(() => Math.max(1, Math.ceil(this.total() / this.tamano())));
  /** Los pedidos más viejos que el último no pisan la pantalla (si llegan tarde). */
  private pedido = 0;
  readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100), noEnBlanco]],
    unitType: ['', [Validators.required, Validators.pattern(/^(residencia|kiosco)$/)]],
  });

  constructor() {
    this.verInactivas.valueChanges.subscribe(() => { this.pagina.set(1); void this.cargar(); });
    // La búsqueda la hace el servidor: se espera un momento después de tipear y se vuelve a la página 1.
    this.buscar.valueChanges.pipe(debounceTime(250), distinctUntilChanged()).subscribe(() => { this.pagina.set(1); void this.cargar(); });
    if (this.puedeVer()) void this.cargar();
  }

  async cargar() {
    const mio = ++this.pedido;
    const lista = await this.servicio.listarPagina(this.verInactivas.value, this.pagina(), this.buscar.value);
    if (mio !== this.pedido) return;
    this.unidades.set(lista?.items ?? []);
    if (lista) { this.pagina.set(lista.pagina); this.total.set(lista.total); this.tamano.set(lista.tamano); }
  }

  irA(pagina: number) {
    this.pagina.set(Math.min(Math.max(1, pagina), this.paginas()));
    void this.cargar();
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
    const { name, unitType } = this.form.getRawValue();
    const r = await this.servicio.crear(name, unitType);
    if (r.ok) {
      this.cerrarAlta();
      await this.cargar();
      return;
    }
    // Errores del backend junto a su campo: 400 con errores[{campo, mensaje}]; 409 = nombre repetido.
    const errores = r.estado === 409 ? [{ campo: 'name', mensaje: r.mensaje }] : r.errores;
    for (const e of errores) {
      const control = this.form.get(e.campo);
      if (!control) continue;
      control.setErrors({ ...control.errors, servidor: e.mensaje });
      control.markAsTouched();
    }
  }

  pedirInactivar(u: Unidad) {
    this.aviso.set('');
    this.aConfirmar.set(u);
  }

  async confirmarInactivar() {
    const u = this.aConfirmar();
    if (!u || this.servicio.ocupado()) return;
    const r = await this.servicio.inactivar(u.id);
    this.aConfirmar.set(null);
    if (r.ok) {
      await this.cargar();
      return;
    }
    // Error: el mensaje del backend queda visible. Ante un 409 se recarga la lista: con residentes activos
    // la unidad sigue activa; si otra sesión ya la inactivó ("ya está inactiva"), deja de mostrarse como activa.
    this.aviso.set(r.mensaje);
    if (r.estado === 409) await this.cargar();
  }
}
