import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Habitaciones } from './habitaciones';
import { HabitacionesRoutingModule } from './habitaciones-routing.module';

/** Módulo de funcionalidad (carga diferida): Habitaciones y camas (HU14). */
@NgModule({
  declarations: [Habitaciones],
  imports: [SharedModule, HabitacionesRoutingModule],
})
export class HabitacionesModule {}
