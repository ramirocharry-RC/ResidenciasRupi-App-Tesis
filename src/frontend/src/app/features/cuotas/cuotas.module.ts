import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { guardaModulo } from '../../core/guards';
import { ActualizarCuotas } from './actualizar-cuotas';
import { Cuotas } from './cuotas';
import { RegistrarCobranza } from './registrar-cobranza';

const RUTAS: Routes = [
  { path: '', component: Cuotas },
  { path: 'actualizar', component: ActualizarCuotas, canActivate: [guardaModulo('cuotas', 'modificar')], title: 'Actualizar cuotas en bloque' },
  { path: 'cobranza/:id', component: RegistrarCobranza, canActivate: [guardaModulo('cuotas', 'modificar')], title: 'Registrar cobranza' },
];

/** Módulo de funcionalidad (carga diferida): Cuotas (HU07a, HU08, HU02b y HU07b1). */
@NgModule({
  declarations: [Cuotas, ActualizarCuotas, RegistrarCobranza],
  imports: [SharedModule, RouterModule.forChild(RUTAS)],
})
export class CuotasModule {}
