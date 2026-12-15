import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { Usuarios } from './usuarios';
import { UsuariosRoutingModule } from './usuarios-routing.module';

/** Módulo de funcionalidad (carga diferida): Usuarios y permisos (HU01b, HU01c). */
@NgModule({
  declarations: [Usuarios],
  imports: [SharedModule, UsuariosRoutingModule],
})
export class UsuariosModule {}
