import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { guardaModulo } from '../../core/guards';
import { ActualizarCuotas } from './actualizar-cuotas';
import { AplicarCobranza } from './aplicar-cobranza';
import { CuentaCorriente } from './cuenta-corriente';
import { Cuotas } from './cuotas';
import { RegistrarCobranza } from './registrar-cobranza';

const RUTAS: Routes = [
  { path: '', component: Cuotas },
  { path: 'cuenta/:id', component: CuentaCorriente, canActivate: [guardaModulo('cuotas', 'ver')], title: 'Cuenta corriente' },
  { path: 'actualizar', component: ActualizarCuotas, canActivate: [guardaModulo('cuotas', 'modificar')], title: 'Actualizar cuotas en bloque' },
  { path: 'cobranza/:id', component: RegistrarCobranza, canActivate: [guardaModulo('cuotas', 'modificar')], title: 'Registrar cobranza' },
  { path: 'aplicar/:id', component: AplicarCobranza, canActivate: [guardaModulo('cuotas', 'modificar')], title: 'Aplicar cobranza a cuotas' },
];

/** Módulo de funcionalidad (carga diferida): Cuotas (HU07a, HU08, HU02b, HU07b1, HU07b2 y HU07c1). */
@NgModule({
  declarations: [Cuotas, CuentaCorriente, ActualizarCuotas, RegistrarCobranza, AplicarCobranza],
  imports: [SharedModule, RouterModule.forChild(RUTAS)],
})
export class CuotasModule {}
