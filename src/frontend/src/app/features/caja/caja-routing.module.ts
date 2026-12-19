import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { guardaModulo } from '../../core/guards';
import { Caja } from './caja';
import { FlujoCaja } from './flujo-caja';

/** Rutas internas del módulo: la pantalla ocupa la ruta raíz del módulo (la ruta completa y su guarda las define el enrutador principal). */
const RUTAS: Routes = [
  { path: '', component: Caja },
  { path: 'flujo', component: FlujoCaja, canActivate: [guardaModulo('caja', 'ver')], title: 'Flujo de caja' },
];

@NgModule({ imports: [RouterModule.forChild(RUTAS)], exports: [RouterModule] })
export class CajaRoutingModule {}
