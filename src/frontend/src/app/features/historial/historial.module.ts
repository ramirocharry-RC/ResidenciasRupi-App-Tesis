import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Historial } from './historial';
import { HistorialRoutingModule } from './historial-routing.module';

/** Módulo de funcionalidad (carga diferida): Historial de acciones (HU19). */
@NgModule({
  declarations: [Historial],
  imports: [SharedModule, HistorialRoutingModule],
})
export class HistorialModule {}
