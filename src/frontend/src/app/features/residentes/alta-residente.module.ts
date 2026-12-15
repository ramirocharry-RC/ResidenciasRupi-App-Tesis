import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { AltaResidente } from './alta-residente';
import { AltaResidenteRoutingModule } from './residentes-routing.module';

/** Módulo de funcionalidad (carga diferida): Residentes: alta (HU06b). */
@NgModule({
  declarations: [AltaResidente],
  imports: [SharedModule, AltaResidenteRoutingModule],
})
export class AltaResidenteModule {}
