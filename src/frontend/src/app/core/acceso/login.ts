import { Component, inject } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { AuthService } from '../auth.service';

@Component({
  selector: 'app-login',
  standalone: false,
  template: `
    <mat-card>
      <mat-card-header><mat-card-title>Iniciar sesión</mat-card-title></mat-card-header>
      <mat-card-content>
        <form [formGroup]="form" (ngSubmit)="entrar()" class="formulario">
          <mat-form-field appearance="outline">
            <mat-label>Usuario</mat-label>
            <input matInput formControlName="userName" maxlength="20" autocomplete="username" />
            <mat-hint align="end">{{ form.controls.userName.value.length }}/20</mat-hint>
            @if (form.controls.userName.touched && form.controls.userName.invalid) {
              <mat-error>El usuario es obligatorio (hasta 20 caracteres)</mat-error>
            }
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Contraseña</mat-label>
            <input matInput type="password" maxlength="128" formControlName="password" autocomplete="current-password" />
            @if (form.controls.password.touched && form.controls.password.invalid) {
              <mat-error>La contraseña es obligatoria</mat-error>
            }
          </mat-form-field>
          <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || auth.ocupado()">Ingresar</button>
        </form>
      </mat-card-content>
    </mat-card>
  `,
})
export class Login {
  readonly auth = inject(AuthService);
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
