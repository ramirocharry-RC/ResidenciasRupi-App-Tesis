import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Caja } from './caja';
import { CajaRoutingModule } from './caja-routing.module';

/** Módulo de funcionalidad (carga diferida): Caja (HU04). */
@NgModule({
  declarations: [Caja],
  imports: [SharedModule, CajaRoutingModule],
})
export class CajaModule {}
