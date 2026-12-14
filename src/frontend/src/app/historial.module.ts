import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FechaModule } from './fecha.module';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Historial } from './historial';

/** Módulo del historial de acciones (HU19, solo lectura). */
@NgModule({
  declarations: [Historial],
  imports: [CommonModule, FechaModule, ReactiveFormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  exports: [Historial],
})
export class HistorialModule {}
