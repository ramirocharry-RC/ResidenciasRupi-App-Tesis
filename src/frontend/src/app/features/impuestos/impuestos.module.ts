import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Impuestos } from './impuestos';
import { PagarImpuesto } from './pagar-impuesto';
import { ImpuestosRoutingModule } from './impuestos-routing.module';

/** Módulo de funcionalidad (carga diferida): Impuestos y servicios (HU09). */
@NgModule({
  declarations: [Impuestos, PagarImpuesto],
  imports: [SharedModule, ImpuestosRoutingModule],
})
export class ImpuestosModule {}
