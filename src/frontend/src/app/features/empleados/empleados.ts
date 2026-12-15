import { Component, Injectable, OnInit, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { AuthService } from '../../core/auth.service';

/** Ficha de empleado como la devuelve GET /api/empleados (HU16). */
export interface Empleado {
  id: number; firstName: string; lastName: string; documentNumber: string | null; phone: string | null;
  position: string | null; isActive: boolean;
}
/** Datos que envía el formulario (los opcionales vacíos van como texto vacío y el backend los guarda como NULL). */
export interface DatosEmpleado { firstName: string; lastName: string; documentNumber: string; phone: string; position: string; }
export interface ErrorCampo { campo: string; mensaje: string; }
interface Respuesta { ok: boolean; estado: number; vencida?: boolean; datos: { mensaje?: string; errores?: ErrorCampo[]; items?: unknown[] } & Record<string, unknown>; }

/** Largos máximos de la tabla employees (src/db/schema.sql), los mismos que valida el backend. */
export const LARGOS = { firstName: 60, lastName: 60, documentNumber: 20, phone: 30, position: 60 } as const;
type Campo = keyof typeof LARGOS;
const NOMBRES: Record<Campo, string> = {
  firstName: 'El nombre', lastName: 'El apellido', documentNumber: 'El documento', phone: 'El teléfono', position: 'El cargo',
};

/** Un texto de solo espacios cuenta como vacío (igual que el backend). */
/** El DNI se guarda y se compara solo con dígitos: 4.192.420, 4-192-420 y 4192420 son el mismo documento (igual que el backend). */
export const soloDigitos = (t: string) => t.replace(/\D/g, '');

/** Un documento escrito debe tener al menos un número (vacío vale: el documento es opcional). */
function conNumeros(c: AbstractControl): ValidationErrors | null {
  const t = String(c.value ?? '');
  return t.trim() === '' || /\d/.test(t) ? null : { sinNumeros: true };
}

function cargado(c: AbstractControl): ValidationErrors | null {
  return String(c.value ?? '').trim() === '' ? { required: true } : null;
}

/** Página de empleados como la devuelve GET /api/empleados. */
export interface PaginaEmpleados { items: Empleado[]; total: number; pagina: number; tamano: number; }

/** Pedidos a /api/empleados. Los que guardan se hacen de a uno: un segundo clic mientras hay uno en curso no envía nada. */
@Injectable({ providedIn: 'root' })
export class EmpleadosService {
  private readonly auth = inject(AuthService);
  readonly ocupado = signal(false);

  /** Un solo punto de salida a la API: cookie HttpOnly, X-Rupi-Csrf y cierre de sesión ante un 401 (AuthService.llamar). */
  private llamar(metodo: string, url: string, cuerpo?: unknown): Promise<Respuesta> {
    return this.auth.llamar(metodo, url, cuerpo) as Promise<Respuesta>;
  }

  /** Guarda una sola vez a la vez y muestra el cartel con el mensaje del backend. Devuelve null si se ignoró (doble clic). */
  private async guardar(metodo: string, url: string, cuerpo: unknown, porDefecto: string): Promise<Respuesta | null> {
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

  /** Una página (20 por defecto) con la búsqueda hecha por el servidor. */
  async listar(pagina: number, buscar: string): Promise<PaginaEmpleados | null> {
    const q = buscar.trim() === '' ? '' : `&buscar=${encodeURIComponent(buscar.trim())}`;
    const r = await this.llamar('GET', `/api/empleados?pagina=${pagina}${q}`);
    if (r.vencida) return null;
    if (r.ok && Array.isArray(r.datos.items)) return r.datos as unknown as PaginaEmpleados;
    this.auth.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudo cargar la lista de empleados' });
    return null;
  }

  crear(d: DatosEmpleado) { return this.guardar('POST', '/api/empleados', d, 'No se pudo guardar la ficha'); }
  modificar(id: number, d: DatosEmpleado) { return this.guardar('PUT', `/api/empleados/${id}`, d, 'No se pudo modificar la ficha'); }
  inactivar(id: number) { return this.guardar('POST', `/api/empleados/${id}/inactivar`, undefined, 'No se pudo inactivar la ficha'); }
}

/** Pantalla P-12 Ficha de empleados (HU16, CU37): lista con buscador, alta, modificación e inactivación. */
@Component({
  selector: 'app-empleados',
  standalone: false,
  template: `
    <mat-card class="empleados">
      <mat-card-header>
        <mat-card-title>Empleados</mat-card-title>
      </mat-card-header>
      <mat-card-content>
        <div class="barra">
          @if (puedeModificar()) {
            <button mat-flat-button color="primary" type="button" (click)="nuevo()" [disabled]="servicio.ocupado()">Nuevo</button>
          }
          <form [formGroup]="filtro" class="buscar">
            <mat-form-field appearance="outline" subscriptSizing="dynamic">
              <mat-label>Buscar por nombre o documento</mat-label>
              <input matInput formControlName="buscar" maxlength="100" />
            </mat-form-field>
          </form>
        </div>

        @if (formAbierto()) {
          <form [formGroup]="form" (ngSubmit)="guardar()" class="formulario">
            <h3>{{ editandoId() === null ? 'Nueva ficha' : 'Modificar ficha' }}</h3>
            <mat-form-field appearance="outline">
              <mat-label>Nombre *</mat-label>
              <input matInput formControlName="firstName" maxlength="60" />
              @if (error('firstName'); as mensaje) { <mat-error>{{ mensaje }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Apellido *</mat-label>
              <input matInput formControlName="lastName" maxlength="60" />
              @if (error('lastName'); as mensaje) { <mat-error>{{ mensaje }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Documento</mat-label>
              <input matInput formControlName="documentNumber" maxlength="20" />
              @if (error('documentNumber'); as mensaje) { <mat-error>{{ mensaje }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Teléfono</mat-label>
              <input matInput formControlName="phone" maxlength="30" />
              @if (error('phone'); as mensaje) { <mat-error>{{ mensaje }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Cargo</mat-label>
              <input matInput formControlName="position" maxlength="60" />
              @if (error('position'); as mensaje) { <mat-error>{{ mensaje }}</mat-error> }
            </mat-form-field>
            <small>* obligatorio</small>
            <div class="acciones">
              <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || servicio.ocupado()">Guardar</button>
              <button mat-button type="button" (click)="cerrar()" [disabled]="servicio.ocupado()">Cancelar</button>
            </div>
          </form>
        }

        @if (confirmando(); as e) {
          <div role="alertdialog" aria-labelledby="confirmar-inactivar" class="confirmar">
            <p id="confirmar-inactivar">¿Inactivar la ficha de {{ e.firstName }} {{ e.lastName }}?</p>
            <p>La ficha no se borra: queda inactiva.</p>
            <button mat-flat-button color="warn" type="button" (click)="inactivar(e)" [disabled]="servicio.ocupado()">Sí, inactivar</button>
            <button mat-button type="button" (click)="confirmando.set(null)" [disabled]="servicio.ocupado()">Cancelar</button>
          </div>
        }

        <table class="lista">
          <thead>
            <tr>
              <th>Apellido</th><th>Nombre</th><th>Documento</th><th>Teléfono</th><th>Cargo</th><th>Estado</th>
              @if (puedeModificar()) { <th>Acciones</th> }
            </tr>
          </thead>
          <tbody>
            @for (e of empleados(); track e.id) {
              <tr [class.inactivo]="!e.isActive">
                <td>{{ e.lastName }}</td><td>{{ e.firstName }}</td><td>{{ e.documentNumber ?? '' }}</td>
                <td>{{ e.phone ?? '' }}</td><td>{{ e.position ?? '' }}</td><td>{{ e.isActive ? 'Activo' : 'Inactivo' }}</td>
                @if (puedeModificar()) {
                  <td>
                    <button mat-button type="button" (click)="editar(e)" [disabled]="servicio.ocupado()">Editar</button>
                    @if (e.isActive) {
                      <button mat-button color="warn" type="button" (click)="confirmando.set(e)" [disabled]="servicio.ocupado()">Inactivar</button>
                    }
                  </td>
                }
              </tr>
            }
          </tbody>
        </table>
        @if (cargando()) {
          <p>Cargando empleados…</p>
        } @else if (empleados().length === 0 && (filtro.controls.buscar.value ?? '').trim() !== '') {
          <p>No hay empleados que coincidan con la búsqueda.</p>
        } @else if (empleados().length === 0) {
          <p>No hay empleados cargados.</p>
        }
        @if (paginas() > 1) {
          <div class="barra paginas">
            <button mat-button type="button" [disabled]="pagina() <= 1" (click)="irA(pagina() - 1)">Anterior</button>
            <span>Página {{ pagina() }} de {{ paginas() }} ({{ total() }} en total)</span>
            <button mat-button type="button" [disabled]="pagina() >= paginas()" (click)="irA(pagina() + 1)">Siguiente</button>
          </div>
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .barra { display: flex; gap: 12px; align-items: center; justify-content: space-between; flex-wrap: wrap; }
    .buscar { flex: 1; max-width: 320px; }
    .buscar mat-form-field { width: 100%; }
    .acciones, .confirmar { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; }
    .confirmar { border: 1px solid #b00020; border-radius: 6px; padding: 8px 12px; margin: 8px 0; }
    .confirmar p { margin: 0; width: 100%; }
    .lista { width: 100%; margin-top: 12px; }
    .inactivo { color: #777; }
  `,
})
export class Empleados implements OnInit {
  readonly auth = inject(AuthService);
  readonly servicio = inject(EmpleadosService);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly empleados = signal<Empleado[]>([]);
  readonly cargando = signal(true);
  readonly formAbierto = signal(false);
  readonly editandoId = signal<number | null>(null);
  readonly confirmando = signal<Empleado | null>(null);

  /** Administrador o permiso "modificar" en empleados: puede dar de alta, editar e inactivar (el backend lo controla igual). */
  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'empleados' && m.canModify));
  });

  readonly filtro = this.fb.group({ buscar: [''] });
  readonly pagina = signal(1);
  readonly total = signal(0);
  readonly tamano = signal(20);
  readonly paginas = computed(() => Math.max(1, Math.ceil(this.total() / this.tamano())));
  /** Los pedidos más viejos que el último no pisan la pantalla (si llegan tarde). */
  private pedido = 0;

  readonly form = this.fb.group({
    firstName: ['', [cargado, Validators.maxLength(LARGOS.firstName)]],
    lastName: ['', [cargado, Validators.maxLength(LARGOS.lastName)]],
    documentNumber: ['', [Validators.maxLength(LARGOS.documentNumber), conNumeros]],
    phone: ['', Validators.maxLength(LARGOS.phone)],
    position: ['', Validators.maxLength(LARGOS.position)],
  });

  ngOnInit() {
    void this.cargar();
    // La búsqueda la hace el servidor: se espera un momento después de tipear y se vuelve a la página 1.
    this.filtro.controls.buscar.valueChanges.pipe(debounceTime(250), distinctUntilChanged()).subscribe(() => {
      this.pagina.set(1);
      void this.cargar();
    });
  }

  irA(pagina: number) {
    this.pagina.set(Math.min(Math.max(1, pagina), this.paginas()));
    void this.cargar();
  }

  async cargar() {
    const mio = ++this.pedido;
    const lista = await this.servicio.listar(this.pagina(), this.filtro.controls.buscar.value ?? '');
    if (mio !== this.pedido) return;
    if (lista) {
      this.empleados.set(lista.items);
      this.pagina.set(lista.pagina);
      this.total.set(lista.total);
      this.tamano.set(lista.tamano);
    }
    this.cargando.set(false);
  }

  /** Mensaje de error junto al campo: primero el que devolvió el backend, después el del formulario. */
  error(campo: Campo): string | null {
    const c = this.form.controls[campo];
    if (!c.errors || !(c.touched || c.dirty)) return null;
    if (c.errors['backend']) return c.errors['backend'];
    if (c.errors['required']) return `${NOMBRES[campo]} es obligatorio`;
    if (c.errors['sinNumeros']) return 'El documento debe tener números';
    if (c.errors['maxlength']) return `${NOMBRES[campo]} admite hasta ${LARGOS[campo]} caracteres`;
    return null;
  }

  nuevo() {
    this.confirmando.set(null);
    this.editandoId.set(null);
    this.form.reset();
    this.formAbierto.set(true);
  }

  editar(e: Empleado) {
    this.confirmando.set(null);
    this.editandoId.set(e.id);
    this.form.reset({
      firstName: e.firstName, lastName: e.lastName, documentNumber: e.documentNumber ?? '', phone: e.phone ?? '',
      position: e.position ?? '',
    });
    this.formAbierto.set(true);
  }

  cerrar() {
    this.formAbierto.set(false);
    this.editandoId.set(null);
    this.form.reset();
  }

  async guardar() {
    if (this.form.invalid || this.servicio.ocupado()) return;
    const datos = { ...this.form.getRawValue(), documentNumber: soloDigitos(this.form.getRawValue().documentNumber) };
    const id = this.editandoId();
    const r = id === null ? await this.servicio.crear(datos) : await this.servicio.modificar(id, datos);
    if (r === null) return;
    if (r.ok) {
      this.cerrar();
      await this.cargar();
      return;
    }
    for (const e of r.datos.errores ?? []) {
      const c = this.form.controls[e.campo as Campo];
      if (!c) continue;
      c.setErrors({ ...(c.errors ?? {}), backend: e.mensaje });
      c.markAsTouched();
    }
  }

  async inactivar(e: Empleado) {
    const r = await this.servicio.inactivar(e.id);
    if (r === null) return;
    this.confirmando.set(null);
    if (r.ok) await this.cargar();
  }
}
