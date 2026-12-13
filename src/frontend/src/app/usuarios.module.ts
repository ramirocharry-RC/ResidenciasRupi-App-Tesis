import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { Usuarios } from './usuarios';

/** Módulo de usuarios y permisos (HU01b, HU01c). */
@NgModule({
  declarations: [Usuarios],
  imports: [CommonModule, ReactiveFormsModule],
  exports: [Usuarios],
})
export class UsuariosModule {}
