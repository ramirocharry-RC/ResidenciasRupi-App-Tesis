import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { Historial } from './historial';

/** Módulo del historial de acciones (HU19, solo lectura). */
@NgModule({
  declarations: [Historial],
  imports: [CommonModule, ReactiveFormsModule],
  exports: [Historial],
})
export class HistorialModule {}
