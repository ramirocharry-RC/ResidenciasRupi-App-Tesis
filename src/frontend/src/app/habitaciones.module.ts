import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FechaModule } from './fecha.module';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { Habitaciones } from './habitaciones';

/** Módulo de habitaciones y camas (HU14a, HU14b). Solo módulos de Material que ya usa la aplicación. */
@NgModule({
  declarations: [Habitaciones],
  imports: [CommonModule, FechaModule, ReactiveFormsModule, MatCardModule, MatButtonModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatTableModule],
  exports: [Habitaciones],
})
export class HabitacionesModule {}
