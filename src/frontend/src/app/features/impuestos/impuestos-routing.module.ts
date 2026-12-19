import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { guardaModulo } from '../../core/guards';
import { Impuestos } from './impuestos';
import { PagarImpuesto } from './pagar-impuesto';

/** Rutas internas del módulo: la pantalla ocupa la ruta raíz del módulo (la ruta completa y su guarda las define el enrutador principal). */
const RUTAS: Routes = [
  { path: '', component: Impuestos },
  { path: 'pagar/:id', component: PagarImpuesto, canActivate: [guardaModulo('impuestos', 'modificar')], title: 'Pagar impuesto o servicio' },
];

@NgModule({ imports: [RouterModule.forChild(RUTAS)], exports: [RouterModule] })
export class ImpuestosRoutingModule {}
