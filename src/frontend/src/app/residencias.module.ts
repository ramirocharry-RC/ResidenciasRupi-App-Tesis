import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { Residencias } from './residencias';

/** Módulo de residencias y kioscos (HU12a, HU12b). */
@NgModule({
  declarations: [Residencias],
  imports: [CommonModule, ReactiveFormsModule],
  exports: [Residencias],
})
export class ResidenciasModule {}
