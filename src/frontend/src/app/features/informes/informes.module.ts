import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { CuadroDeuda } from './cuadro-deuda';
import { Informes } from './informes';

const RUTAS: Routes = [
  { path: '', component: Informes },
  { path: 'deuda', component: CuadroDeuda, title: 'Cuadro de deuda' },
];

/** Módulo de funcionalidad (carga diferida): Informes (HU03a, cuadro de deuda). El módulo `informes` pide permiso de ver en la ruta raíz. */
@NgModule({
  declarations: [Informes, CuadroDeuda],
  imports: [SharedModule, RouterModule.forChild(RUTAS)],
})
export class InformesModule {}
