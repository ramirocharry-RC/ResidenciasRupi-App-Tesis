import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Caja } from './caja';
import { FlujoCaja } from './flujo-caja';
import { CajaRoutingModule } from './caja-routing.module';

/** Módulo de funcionalidad (carga diferida): Caja (HU04) y flujo de caja (HU05). */
@NgModule({
  declarations: [Caja, FlujoCaja],
  imports: [SharedModule, CajaRoutingModule],
})
export class CajaModule {}
