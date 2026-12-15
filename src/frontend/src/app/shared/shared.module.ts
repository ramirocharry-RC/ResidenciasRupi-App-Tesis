import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { FechaModule } from './fecha.module';

const COMUN = [CommonModule, FechaModule, ReactiveFormsModule, MatCardModule, MatButtonModule, MatCheckboxModule,
  MatFormFieldModule, MatInputModule, MatSelectModule, MatTableModule];

/** Módulo compartido: lo que usan todas las pantallas (formularios reactivos y Angular Material). Lo importa cada módulo de funcionalidad. */
@NgModule({ imports: COMUN, exports: COMUN })
export class SharedModule {}
