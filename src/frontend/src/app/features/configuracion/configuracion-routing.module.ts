import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { Configuracion } from './configuracion';

/** Rutas internas del módulo: la pantalla ocupa la ruta raíz del módulo (la ruta completa y su guarda las define el enrutador principal). */
const RUTAS: Routes = [{ path: '', component: Configuracion }];

@NgModule({ imports: [RouterModule.forChild(RUTAS)], exports: [RouterModule] })
export class ConfiguracionRoutingModule {}
