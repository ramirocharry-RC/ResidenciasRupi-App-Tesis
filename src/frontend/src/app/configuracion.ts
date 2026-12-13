import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { AuthService } from './auth.service';
import { MenuService } from './menu.service';

export interface Grupo { id: number; name: string; isHeader: boolean; isIncome: boolean; isActive: boolean; }
export interface Operacion {
  id: number; cashOperationGroupId: number; groupName: string; name: string; isCash: boolean; isIncome: boolean; isActive: boolean;
}
export interface Moneda { id: number; code: string; name: string; }
export interface Cuenta { id: number; name: string; isActive: boolean; }

type Seccion = 'operaciones' | 'grupos' | 'monedas' | 'cuentas';

/** Un nombre hecho solo de espacios no cuenta (el backend también lo rechaza). */
function noVacio(c: AbstractControl): ValidationErrors | null {
  return typeof c.value === 'string' && c.value.trim() === '' ? { required: true } : null;
}

const nombre = (largo: number) => ['', [Validators.required, noVacio, Validators.maxLength(largo)]];

/**
 * P-11 Configuración (HU17a, HU17b): catálogos de caja. Grupos y operaciones (con su grupo), monedas y cuentas
 * bancarias, cada uno con lista, alta, edición e inactivación; operaciones y monedas además con "Eliminar", que el
 * backend rechaza (409) si están en uso. Sin permiso de modificar en configuracion solo se ven las listas.
 */
@Component({
  selector: 'app-configuracion',
  standalone: false,
  template: `
    <mat-card class="configuracion">
      <mat-card-header><mat-card-title>Configuración</mat-card-title></mat-card-header>
      <mat-card-content>
        <nav class="secciones" aria-label="Catálogos de configuración">
          @for (s of secciones; track s.id) {
            <button type="button" [attr.aria-pressed]="seccion() === s.id"
              [class.activa]="seccion() === s.id" mat-stroked-button (click)="ir(s.id)">{{ s.rotulo }}</button>
          }
        </nav>

        @switch (seccion()) {
          @case ('operaciones') {
            @if (puedeModificar()) {
              <form [formGroup]="formOperacion" (ngSubmit)="guardarOperacion()" class="formulario" data-seccion="operaciones">
                <mat-form-field appearance="outline">
                  <mat-label>Grupo</mat-label>
                  <select matNativeControl formControlName="cashOperationGroupId">
                    <option [ngValue]="null" disabled>Elegí el grupo</option>
                    @for (g of gruposParaOperacion(); track g.id) { <option [ngValue]="g.id">{{ g.name }}</option> }
                  </select>
                  <mat-error>{{ error(formOperacion.controls.cashOperationGroupId, 'Elegí el grupo de la operación') }}</mat-error>
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Nombre de la operación</mat-label>
                  <input matInput formControlName="name" maxlength="100" />
                  <mat-error>{{ error(formOperacion.controls.name, 'El nombre es obligatorio (hasta 100 caracteres)') }}</mat-error>
                </mat-form-field>
                <mat-checkbox formControlName="isCash">Es efectivo</mat-checkbox>
                <div class="acciones">
                  <button mat-flat-button type="submit" [disabled]="formOperacion.invalid || ocupado()">{{ editandoEn('operaciones') ? 'Guardar cambios' : 'Agregar' }}</button>
                  @if (editandoEn('operaciones')) { <button mat-button type="button" (click)="cancelar()">Cancelar</button> }
                </div>
              </form>
            }
            <table>
              <tr><th>Operación</th><th>Grupo</th><th>Medio</th><th>Estado</th>@if (puedeModificar()) { <th></th> }</tr>
              @for (o of operaciones(); track o.id) {
                <tr>
                  <td>{{ o.name }}</td><td>{{ o.groupName }}</td><td>{{ o.isCash ? 'efectivo' : 'no efectivo' }}</td>
                  <td>{{ o.isActive ? 'Activa' : 'Inactiva' }}</td>
                  @if (puedeModificar()) {
                    <td class="acciones">
                      <button mat-button type="button" [disabled]="ocupado()" (click)="editarOperacion(o)">Editar</button>
                      <button mat-button type="button" [disabled]="ocupado()" (click)="cambiarEstadoOperacion(o)">{{ o.isActive ? 'Inactivar' : 'Activar' }}</button>
                      <button mat-button type="button" [disabled]="ocupado()" (click)="eliminarOperacion(o)">Eliminar</button>
                    </td>
                  }
                </tr>
              } @empty { <tr><td colspan="5">No hay operaciones cargadas.</td></tr> }
            </table>
          }

          @case ('grupos') {
            @if (puedeModificar()) {
              <form [formGroup]="formGrupo" (ngSubmit)="guardarGrupo()" class="formulario" data-seccion="grupos">
                <mat-form-field appearance="outline">
                  <mat-label>Nombre del grupo</mat-label>
                  <input matInput formControlName="name" maxlength="100" />
                  <mat-error>{{ error(formGrupo.controls.name, 'El nombre es obligatorio (hasta 100 caracteres)') }}</mat-error>
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Tipo</mat-label>
                  <select matNativeControl formControlName="isIncome">
                    <option [ngValue]="null" disabled>Elegí ingreso o egreso</option>
                    <option [ngValue]="true">Ingreso</option>
                    <option [ngValue]="false">Egreso</option>
                  </select>
                  <mat-error>{{ error(formGrupo.controls.isIncome, 'Indicá si el grupo es de ingreso o de egreso') }}</mat-error>
                </mat-form-field>
                <mat-checkbox formControlName="isHeader">Es cabecera</mat-checkbox>
                <div class="acciones">
                  <button mat-flat-button type="submit" [disabled]="formGrupo.invalid || ocupado()">{{ editandoEn('grupos') ? 'Guardar cambios' : 'Agregar' }}</button>
                  @if (editandoEn('grupos')) { <button mat-button type="button" (click)="cancelar()">Cancelar</button> }
                </div>
              </form>
            }
            <table>
              <tr><th>Grupo</th><th>Tipo</th><th>Cabecera</th><th>Estado</th>@if (puedeModificar()) { <th></th> }</tr>
              @for (g of grupos(); track g.id) {
                <tr>
                  <td>{{ g.name }}</td><td>{{ g.isIncome ? 'ingreso' : 'egreso' }}</td><td>{{ g.isHeader ? 'sí' : 'no' }}</td>
                  <td>{{ g.isActive ? 'Activo' : 'Inactivo' }}</td>
                  @if (puedeModificar()) {
                    <td class="acciones">
                      <button mat-button type="button" [disabled]="ocupado()" (click)="editarGrupo(g)">Editar</button>
                      <button mat-button type="button" [disabled]="ocupado()" (click)="cambiarEstadoGrupo(g)">{{ g.isActive ? 'Inactivar' : 'Activar' }}</button>
                    </td>
                  }
                </tr>
              } @empty { <tr><td colspan="5">No hay grupos cargados.</td></tr> }
            </table>
          }

          @case ('monedas') {
            @if (puedeModificar()) {
              <form [formGroup]="formMoneda" (ngSubmit)="guardarMoneda()" class="formulario" data-seccion="monedas">
                <mat-form-field appearance="outline">
                  <mat-label>Código (3 letras)</mat-label>
                  <input matInput formControlName="code" maxlength="3" />
                  <mat-error>{{ error(formMoneda.controls.code, 'El código de la moneda debe tener 3 letras') }}</mat-error>
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Nombre de la moneda</mat-label>
                  <input matInput formControlName="name" maxlength="40" />
                  <mat-error>{{ error(formMoneda.controls.name, 'El nombre es obligatorio (hasta 40 caracteres)') }}</mat-error>
                </mat-form-field>
                <div class="acciones">
                  <button mat-flat-button type="submit" [disabled]="formMoneda.invalid || ocupado()">{{ editandoEn('monedas') ? 'Guardar cambios' : 'Agregar' }}</button>
                  @if (editandoEn('monedas')) { <button mat-button type="button" (click)="cancelar()">Cancelar</button> }
                </div>
              </form>
            }
            <table>
              <tr><th>Código</th><th>Nombre</th>@if (puedeModificar()) { <th></th> }</tr>
              @for (m of monedas(); track m.id) {
                <tr>
                  <td>{{ m.code }}</td><td>{{ m.name }}</td>
                  @if (puedeModificar()) {
                    <td class="acciones">
                      <button mat-button type="button" [disabled]="ocupado()" (click)="editarMoneda(m)">Editar</button>
                      <button mat-button type="button" [disabled]="ocupado()" (click)="eliminarMoneda(m)">Eliminar</button>
                    </td>
                  }
                </tr>
              } @empty { <tr><td colspan="3">No hay monedas cargadas.</td></tr> }
            </table>
          }

          @case ('cuentas') {
            @if (puedeModificar()) {
              <form [formGroup]="formCuenta" (ngSubmit)="guardarCuenta()" class="formulario" data-seccion="cuentas">
                <mat-form-field appearance="outline">
                  <mat-label>Nombre de la cuenta bancaria</mat-label>
                  <input matInput formControlName="name" maxlength="60" />
                  <mat-error>{{ error(formCuenta.controls.name, 'El nombre es obligatorio (hasta 60 caracteres)') }}</mat-error>
                </mat-form-field>
                <div class="acciones">
                  <button mat-flat-button type="submit" [disabled]="formCuenta.invalid || ocupado()">{{ editandoEn('cuentas') ? 'Guardar cambios' : 'Agregar' }}</button>
                  @if (editandoEn('cuentas')) { <button mat-button type="button" (click)="cancelar()">Cancelar</button> }
                </div>
              </form>
            }
            <table>
              <tr><th>Cuenta bancaria</th><th>Estado</th>@if (puedeModificar()) { <th></th> }</tr>
              @for (c of cuentas(); track c.id) {
                <tr>
                  <td>{{ c.name }}</td><td>{{ c.isActive ? 'Activa' : 'Inactiva' }}</td>
                  @if (puedeModificar()) {
                    <td class="acciones">
                      <button mat-button type="button" [disabled]="ocupado()" (click)="editarCuenta(c)">Editar</button>
                      <button mat-button type="button" [disabled]="ocupado()" (click)="cambiarEstadoCuenta(c)">{{ c.isActive ? 'Inactivar' : 'Activar' }}</button>
                    </td>
                  }
                </tr>
              } @empty { <tr><td colspan="3">No hay cuentas bancarias cargadas.</td></tr> }
            </table>
          }
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .configuracion { margin: 12px 0; }
    .secciones { display: flex; flex-wrap: wrap; gap: 8px; margin: 8px 0 12px; }
    .secciones .activa { background: #D4E9D3; }
    .acciones { display: flex; flex-wrap: wrap; gap: 4px; }
    table { width: 100%; margin-top: 8px; }
  `,
})
export class Configuracion implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly menu = inject(MenuService);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly secciones: { id: Seccion; rotulo: string }[] = [
    { id: 'operaciones', rotulo: 'Operaciones de caja' },
    { id: 'grupos', rotulo: 'Grupos' },
    { id: 'monedas', rotulo: 'Monedas' },
    { id: 'cuentas', rotulo: 'Cuentas bancarias' },
  ];
  readonly seccion = signal<Seccion>('operaciones');
  readonly puedeModificar = computed(() => this.menu.puede('configuracion', 'modificar'));

  readonly grupos = signal<Grupo[]>([]);
  readonly operaciones = signal<Operacion[]>([]);
  readonly monedas = signal<Moneda[]>([]);
  readonly cuentas = signal<Cuenta[]>([]);

  /** Registro que se está editando (null: el formulario da de alta). */
  readonly editando = signal<{ seccion: Seccion; id: number; isActive: boolean; grupoId?: number } | null>(null);
  /** Hay un pedido que guarda en curso: los botones se deshabilitan y un segundo clic no envía nada. */
  readonly ocupado = signal(false);

  /** Para una operación se ofrecen los grupos activos (el backend rechaza uno inactivo) y el que ya tenía. */
  readonly gruposParaOperacion = computed(() => {
    const actual = this.editando()?.seccion === 'operaciones' ? this.editando()?.grupoId : undefined;
    return this.grupos().filter((g) => g.isActive || g.id === actual);
  });

  readonly formGrupo = this.fb.group({
    name: nombre(100),
    isIncome: this.fb.control<boolean | null>(null, Validators.required),
    isHeader: [false],
  });
  readonly formOperacion = this.fb.group({
    cashOperationGroupId: this.fb.control<number | null>(null, Validators.required),
    name: nombre(100),
    isCash: [false],
  });
  readonly formMoneda = this.fb.group({
    code: ['', [Validators.required, Validators.pattern(/^\s*[A-Za-z]{3}\s*$/)]],
    name: nombre(40),
  });
  readonly formCuenta = this.fb.group({ name: nombre(60) });

  ngOnInit() { void this.cargarTodo(); }

  ir(s: Seccion) { this.cancelar(); this.seccion.set(s); }

  editandoEn(s: Seccion) { return this.editando()?.seccion === s; }

  cancelar() {
    this.editando.set(null);
    [this.formGrupo, this.formOperacion, this.formMoneda, this.formCuenta].forEach((f) => f.reset());
  }

  /** Mensaje junto al campo: el del backend si lo señaló, si no el de la validación del formulario. */
  error(c: AbstractControl, porDefecto: string): string {
    return (c.getError('servidor') as string | null) ?? porDefecto;
  }

  // ---------------- Listas

  private async cargarTodo() {
    const fallas = (await Promise.all([this.cargarGrupos(), this.cargarOperaciones(), this.cargarMonedas(), this.cargarCuentas()]))
      .filter((m): m is string => m !== null);
    if (fallas.length) this.auth.mostrar({ tipo: 'error', texto: fallas[0] });
  }

  private async cargar<T>(url: string, destino: (datos: T[]) => void): Promise<string | null> {
    const r = await this.auth.llamar('GET', url);
    if (r.vencida) return null;
    if (!r.ok) return r.datos?.mensaje ?? 'No se pudo cargar la configuración';
    // Listas de administración paginadas ({items,...}); la de monedas sigue siendo un arreglo (es un selector de caja).
    destino(Array.isArray(r.datos) ? r.datos : Array.isArray(r.datos?.items) ? r.datos.items : []);
    return null;
  }

  private cargarGrupos() { return this.cargar<Grupo>('/api/cash-operation-groups?tamano=100', (d) => this.grupos.set(d)); }
  private cargarOperaciones() { return this.cargar<Operacion>('/api/cash-operations?tamano=100', (d) => this.operaciones.set(d)); }
  private cargarMonedas() { return this.cargar<Moneda>('/api/currencies', (d) => this.monedas.set(d)); }
  private cargarCuentas() { return this.cargar<Cuenta>('/api/bank-accounts?tamano=100', (d) => this.cuentas.set(d)); }

  // ---------------- Guardar (una acción a la vez, cartel con el mensaje del backend)

  private async unaSola(accion: () => Promise<void>) {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    try { await accion(); } finally { this.ocupado.set(false); }
  }

  /** Envía el pedido, muestra el cartel y, si el backend señaló campos (400), marca el error junto a cada uno. */
  private async enviar(metodo: string, url: string, cuerpo: unknown, porDefecto: string, form?: FormGroup): Promise<boolean> {
    const r = await this.auth.llamar(metodo, url, cuerpo);
    if (r.vencida) return false;
    this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos?.mensaje ?? porDefecto });
    if (!r.ok && form && Array.isArray(r.datos?.errores)) {
      for (const e of r.datos.errores as { campo?: string; mensaje?: string }[]) {
        const c = e.campo ? form.get(e.campo) : null;
        if (c) { c.setErrors({ servidor: e.mensaje ?? porDefecto }); c.markAsTouched(); }
      }
    }
    return r.ok;
  }

  /** Alta (POST) o edición (PUT) desde el formulario de la sección; si sale bien, limpia y recarga. */
  private guardarFormulario(s: Seccion, url: string, form: FormGroup, cuerpo: Record<string, unknown>, recargar: () => Promise<unknown>) {
    return this.unaSola(async () => {
      if (form.invalid) return;
      const e = this.editando();
      const editar = e?.seccion === s;
      const ok = editar
        ? await this.enviar('PUT', `${url}/${e.id}`, s === 'monedas' ? cuerpo : { ...cuerpo, isActive: e.isActive }, 'No se pudieron guardar los cambios', form)
        : await this.enviar('POST', url, cuerpo, 'No se pudo agregar', form);
      if (!ok) return;
      this.editando.set(null);
      form.reset();
      await recargar();
    });
  }

  private accion(metodo: string, url: string, cuerpo: unknown, recargar: () => Promise<unknown>) {
    return this.unaSola(async () => {
      if (await this.enviar(metodo, url, cuerpo, 'No se pudo completar la acción')) await recargar();
    });
  }

  /**
   * Activar/Inactivar una fila. Si esa misma fila está abierta en el formulario, la edición toma el estado nuevo
   * (y conserva lo que se escribió), así "Guardar cambios" no manda el isActive viejo y deshace el cambio.
   */
  private cambiarEstado(s: Seccion, id: number, isActive: boolean, url: string, cuerpo: Record<string, unknown>, recargar: () => Promise<unknown>) {
    return this.unaSola(async () => {
      if (!(await this.enviar('PUT', url, { ...cuerpo, isActive }, 'No se pudo completar la acción'))) return;
      const e = this.editando();
      if (e?.seccion === s && e.id === id) this.editando.set({ ...e, isActive });
      await recargar();
    });
  }

  // ---------------- Grupos (HU17a)

  guardarGrupo() {
    const v = this.formGrupo.getRawValue();
    return this.guardarFormulario('grupos', '/api/cash-operation-groups', this.formGrupo,
      { name: v.name, isIncome: v.isIncome, isHeader: v.isHeader }, () => Promise.all([this.cargarGrupos(), this.cargarOperaciones()]));
  }

  editarGrupo(g: Grupo) {
    this.editando.set({ seccion: 'grupos', id: g.id, isActive: g.isActive });
    this.formGrupo.setValue({ name: g.name, isIncome: g.isIncome, isHeader: g.isHeader });
  }

  cambiarEstadoGrupo(g: Grupo) {
    return this.cambiarEstado('grupos', g.id, !g.isActive, `/api/cash-operation-groups/${g.id}`,
      { name: g.name, isHeader: g.isHeader, isIncome: g.isIncome },
      () => Promise.all([this.cargarGrupos(), this.cargarOperaciones()]));
  }

  // ---------------- Operaciones (HU17a)

  guardarOperacion() {
    const v = this.formOperacion.getRawValue();
    return this.guardarFormulario('operaciones', '/api/cash-operations', this.formOperacion,
      { cashOperationGroupId: v.cashOperationGroupId, name: v.name, isCash: v.isCash }, () => this.cargarOperaciones());
  }

  editarOperacion(o: Operacion) {
    this.editando.set({ seccion: 'operaciones', id: o.id, isActive: o.isActive, grupoId: o.cashOperationGroupId });
    this.formOperacion.setValue({ cashOperationGroupId: o.cashOperationGroupId, name: o.name, isCash: o.isCash });
  }

  cambiarEstadoOperacion(o: Operacion) {
    return this.cambiarEstado('operaciones', o.id, !o.isActive, `/api/cash-operations/${o.id}`,
      { cashOperationGroupId: o.cashOperationGroupId, name: o.name, isCash: o.isCash },
      () => this.cargarOperaciones());
  }

  /**
   * Con movimientos de caja el backend la rechaza (409, "está en uso"); sin movimientos la inactiva (no la borra),
   * así que si estaba abierta en el formulario la edición queda con isActive en false.
   */
  eliminarOperacion(o: Operacion) {
    return this.unaSola(async () => {
      if (!(await this.enviar('DELETE', `/api/cash-operations/${o.id}`, undefined, 'No se pudo completar la acción'))) return;
      const e = this.editando();
      if (e?.seccion === 'operaciones' && e.id === o.id) this.editando.set({ ...e, isActive: false });
      await this.cargarOperaciones();
    });
  }

  // ---------------- Monedas (HU17b)

  guardarMoneda() {
    const v = this.formMoneda.getRawValue();
    return this.guardarFormulario('monedas', '/api/currencies', this.formMoneda, { code: v.code, name: v.name }, () => this.cargarMonedas());
  }

  editarMoneda(m: Moneda) {
    this.editando.set({ seccion: 'monedas', id: m.id, isActive: true });
    this.formMoneda.setValue({ code: m.code, name: m.name });
  }

  /** Hoy el backend no borra monedas (409 en uso o "no se borran del catálogo"); se muestra su mensaje. */
  eliminarMoneda(m: Moneda) {
    return this.accion('DELETE', `/api/currencies/${m.id}`, undefined, () => this.cargarMonedas());
  }

  // ---------------- Cuentas bancarias (HU17b)

  guardarCuenta() {
    const v = this.formCuenta.getRawValue();
    return this.guardarFormulario('cuentas', '/api/bank-accounts', this.formCuenta, { name: v.name }, () => this.cargarCuentas());
  }

  editarCuenta(c: Cuenta) {
    this.editando.set({ seccion: 'cuentas', id: c.id, isActive: c.isActive });
    this.formCuenta.setValue({ name: c.name });
  }

  cambiarEstadoCuenta(c: Cuenta) {
    return this.cambiarEstado('cuentas', c.id, !c.isActive, `/api/bank-accounts/${c.id}`, { name: c.name }, () => this.cargarCuentas());
  }
}
