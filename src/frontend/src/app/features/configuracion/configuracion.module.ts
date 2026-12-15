import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Configuracion } from './configuracion';
import { ConfiguracionRoutingModule } from './configuracion-routing.module';

/** Módulo de funcionalidad (carga diferida): Configuración de caja (HU17). */
@NgModule({
  declarations: [Configuracion],
  imports: [SharedModule, ConfiguracionRoutingModule],
})
export class ConfiguracionModule {}
