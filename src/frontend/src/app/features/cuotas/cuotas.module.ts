import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { guardaModulo } from '../../core/guards';
import { ActualizarCuotas } from './actualizar-cuotas';
import { Cuotas } from './cuotas';

const RUTAS: Routes = [
  { path: '', component: Cuotas },
  { path: 'actualizar', component: ActualizarCuotas, canActivate: [guardaModulo('cuotas', 'modificar')], title: 'Actualizar cuotas en bloque' },
];

/** Módulo de funcionalidad (carga diferida): Cuotas (HU07a, HU08 y HU02b). */
@NgModule({
  declarations: [Cuotas, ActualizarCuotas],
  imports: [SharedModule, RouterModule.forChild(RUTAS)],
})
export class CuotasModule {}
