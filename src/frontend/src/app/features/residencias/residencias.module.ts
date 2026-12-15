import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Residencias } from './residencias';
import { ResidenciasRoutingModule } from './residencias-routing.module';

/** Módulo de funcionalidad (carga diferida): Residencias y kioscos (HU12). */
@NgModule({
  declarations: [Residencias],
  imports: [SharedModule, ResidenciasRoutingModule],
})
export class ResidenciasModule {}
