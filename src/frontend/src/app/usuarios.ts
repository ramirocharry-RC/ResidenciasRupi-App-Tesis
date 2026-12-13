import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService, MODULOS } from './auth.service';

@Component({
  selector: 'app-usuarios',
  imports: [ReactiveFormsModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="crear()" class="tarjeta">
      <h2>Crear usuario</h2>
      <label>Usuario (hasta 20 caracteres)
        <input formControlName="userName" maxlength="20" />
      </label>
      <label>Contraseña (8 o más, con letra y número)
        <input type="password" formControlName="password" />
      </label>
      @if (form.controls.password.touched && form.controls.password.invalid) {
        <small class="error">La contraseña debe tener 8 o más caracteres, con una letra y un número</small>
      }
      <button type="submit" [disabled]="form.invalid">Crear usuario</button>
    </form>

    @if (creadoId() !== null) {
      <form [formGroup]="permisos" (ngSubmit)="guardarPermisos()" class="tarjeta">
        <h2>Permisos por módulo</h2>
        <table>
          <tr><th>Módulo</th><th>Ver</th><th>Modificar</th></tr>
          @for (m of modulos; track m) {
            <tr [formGroupName]="m">
              <td>{{ m }}</td>
              <td><input type="checkbox" formControlName="ver" /></td>
              <td><input type="checkbox" formControlName="modificar" /></td>
            </tr>
          }
        </table>
        <button type="submit">Guardar permisos</button>
      </form>
    }
  `,
})
export class Usuarios {
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder).nonNullable;
  readonly modulos = MODULOS;
  readonly creadoId = signal<number | null>(null);

  readonly form = this.fb.group({
    userName: ['', [Validators.required, Validators.maxLength(20)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.pattern(/^(?=.*[A-Za-z])(?=.*\d).+$/)]],
  });
  readonly permisos = this.fb.group(Object.fromEntries(
    MODULOS.map((m) => [m, this.fb.group({ ver: [false], modificar: [false] })])));

  async crear() {
    const { userName, password } = this.form.getRawValue();
    this.creadoId.set(await this.auth.crearUsuario(userName, password));
    if (this.creadoId() !== null) this.form.reset();
  }

  async guardarPermisos() {
    const id = this.creadoId();
    if (id === null) return;
    const v = this.permisos.getRawValue() as Record<string, { ver: boolean; modificar: boolean }>;
    const lista = this.modulos
      .filter((m) => v[m].ver || v[m].modificar)
      .map((m) => ({ moduleCode: m, canView: v[m].ver || v[m].modificar, canModify: v[m].modificar }));
    await this.auth.asignarPermisos(id, lista);
  }
}
