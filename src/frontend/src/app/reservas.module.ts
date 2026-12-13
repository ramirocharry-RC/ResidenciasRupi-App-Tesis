import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { Reservas } from './reservas';

/** Módulo de reservas de camas: pantalla P-06 (HU06a1, HU06a2, HU06a3). */
@NgModule({
  declarations: [Reservas],
  imports: [CommonModule, ReactiveFormsModule, MatCardModule, MatButtonModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatTableModule],
  exports: [Reservas],
})
export class ReservasModule {}
