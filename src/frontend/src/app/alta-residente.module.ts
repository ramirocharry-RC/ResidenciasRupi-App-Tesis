import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FechaModule } from './fecha.module';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { AltaResidente } from './alta-residente';

/** Módulo de la pantalla P-03 Alta de residente (HU06b). Solo módulos de Material que ya usa la aplicación. */
@NgModule({
  declarations: [AltaResidente],
  imports: [CommonModule, FechaModule, ReactiveFormsModule, MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  exports: [AltaResidente],
})
export class AltaResidenteModule {}
