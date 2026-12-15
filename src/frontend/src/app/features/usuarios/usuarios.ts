import { Component, inject, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { AuthService, MODULOS } from '../../core/auth.service';

@Component({
  selector: 'app-usuarios',
  standalone: false,
  template: `
    <form [formGroup]="form" (ngSubmit)="crear()" class="tarjeta">
      <h2>Crear usuario</h2>
      <label>Usuario (hasta 20 caracteres)
        <input formControlName="userName" maxlength="20" />
      </label>
      <label>Contraseña (12 caracteres o más)
        <input type="password" maxlength="128" formControlName="password" />
      </label>
      @if (form.controls.password.touched && form.controls.password.invalid) {
        <small class="error">La contraseña debe tener 12 caracteres o más</small>
      }
      <button type="submit" [disabled]="form.invalid || auth.ocupado()">Crear usuario</button>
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
        <button type="submit" [disabled]="auth.ocupado()">Guardar permisos</button>
      </form>
    }
  `,
})
export class Usuarios {
  readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder).nonNullable;
  readonly modulos = MODULOS;
  readonly creadoId = signal<number | null>(null);

  readonly form = this.fb.group({
    userName: ['', [Validators.required, Validators.maxLength(20)]],
    password: ['', [Validators.required, Validators.minLength(12)]],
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
