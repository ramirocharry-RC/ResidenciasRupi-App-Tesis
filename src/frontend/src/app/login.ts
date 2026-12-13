import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from './auth.service';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="entrar()" class="tarjeta">
      <h2>Iniciar sesión</h2>
      <label>Usuario
        <input formControlName="userName" maxlength="20" autocomplete="username" />
      </label>
      @if (form.controls.userName.touched && form.controls.userName.invalid) {
        <small class="error">El usuario es obligatorio (hasta 20 caracteres)</small>
      }
      <label>Contraseña
        <input type="password" formControlName="password" autocomplete="current-password" />
      </label>
      @if (form.controls.password.touched && form.controls.password.invalid) {
        <small class="error">La contraseña es obligatoria</small>
      }
      <button type="submit" [disabled]="form.invalid">Ingresar</button>
    </form>
  `,
})
export class Login {
  private readonly auth = inject(AuthService);
  readonly form = inject(FormBuilder).nonNullable.group({
    userName: ['', [Validators.required, Validators.maxLength(20)]],
    password: ['', Validators.required],
  });

  async entrar() {
    if (this.form.invalid) return;
    const { userName, password } = this.form.getRawValue();
    await this.auth.iniciarSesion(userName, password);
  }
}
