import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { Login } from './login';

/** Módulo de acceso: inicio de sesión (HU01a). */
@NgModule({
  declarations: [Login],
  imports: [CommonModule, ReactiveFormsModule],
  exports: [Login],
})
export class AccesoModule {}
