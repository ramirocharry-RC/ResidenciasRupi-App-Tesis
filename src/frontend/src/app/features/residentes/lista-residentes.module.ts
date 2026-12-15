import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { EditarResidente } from './editar-residente';
import { ListaResidentes } from './lista-residentes';

const RUTAS: Routes = [{ path: '', component: ListaResidentes }];

/** Módulo de funcionalidad (carga diferida): Residentes: lista y búsqueda (HU06c). */
@NgModule({
  declarations: [ListaResidentes, EditarResidente],
  imports: [SharedModule, RouterModule.forChild(RUTAS)],
})
export class ListaResidentesModule {}
