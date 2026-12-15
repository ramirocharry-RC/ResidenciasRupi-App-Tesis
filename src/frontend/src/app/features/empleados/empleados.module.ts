import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Empleados } from './empleados';
import { EmpleadosRoutingModule } from './empleados-routing.module';

/** Módulo de funcionalidad (carga diferida): Empleados (HU16). */
@NgModule({
  declarations: [Empleados],
  imports: [SharedModule, EmpleadosRoutingModule],
})
export class EmpleadosModule {}
