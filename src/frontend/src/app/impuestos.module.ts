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
import { Impuestos } from './impuestos';

/** Módulo de impuestos y servicios (HU09a, HU09b, HU09d; HU09c pago no incluida). */
@NgModule({
  declarations: [Impuestos],
  imports: [CommonModule, FechaModule, ReactiveFormsModule, MatCardModule, MatButtonModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatTableModule],
  exports: [Impuestos],
})
export class ImpuestosModule {}
