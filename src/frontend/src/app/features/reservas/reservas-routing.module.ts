import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { Reservas } from './reservas';

/** Rutas internas del módulo: la pantalla ocupa la ruta raíz del módulo (la ruta completa y su guarda las define el enrutador principal). */
const RUTAS: Routes = [{ path: '', component: Reservas }];

@NgModule({ imports: [RouterModule.forChild(RUTAS)], exports: [RouterModule] })
export class ReservasRoutingModule {}
