import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { Cuotas } from './cuotas';

const RUTAS: Routes = [{ path: '', component: Cuotas }];

/** Módulo de funcionalidad (carga diferida): Cuotas (HU07a y HU08). */
@NgModule({
  declarations: [Cuotas],
  imports: [SharedModule, RouterModule.forChild(RUTAS)],
})
export class CuotasModule {}
