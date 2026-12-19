import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { CuadroDeuda } from './cuadro-deuda';
import { CuadroMensual } from './cuadro-mensual';
import { Informes } from './informes';

const RUTAS: Routes = [
  { path: '', component: Informes },
  { path: 'deuda', component: CuadroDeuda, title: 'Cuadro de deuda' },
  { path: 'mensual', component: CuadroMensual, title: 'Cuadro mensual' },
];

/** Módulo de funcionalidad (carga diferida): Informes (HU03a cuadro de deuda y HU03b cuadro mensual). El módulo `informes` pide permiso de ver en la ruta raíz. */
@NgModule({
  declarations: [Informes, CuadroDeuda, CuadroMensual],
  imports: [SharedModule, RouterModule.forChild(RUTAS)],
})
export class InformesModule {}
