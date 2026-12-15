import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Reservas } from './reservas';
import { ReservasRoutingModule } from './reservas-routing.module';

/** Módulo de funcionalidad (carga diferida): Reservas de camas (HU06a). */
@NgModule({
  declarations: [Reservas],
  imports: [SharedModule, ReservasRoutingModule],
})
export class ReservasModule {}
