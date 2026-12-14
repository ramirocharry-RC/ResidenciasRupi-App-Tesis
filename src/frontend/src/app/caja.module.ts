import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FechaModule } from './fecha.module';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Caja } from './caja';

/** Módulo de caja: registrar, corregir, anular e imprimir el comprobante de movimientos (HU04). */
@NgModule({
  declarations: [Caja],
  imports: [CommonModule, FechaModule, ReactiveFormsModule, MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  exports: [Caja],
})
export class CajaModule {}
