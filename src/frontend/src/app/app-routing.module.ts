import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { guardaAdministrador, guardaModulo } from './guards';
import { Inicio } from './inicio';
import { Usuarios } from './usuarios';
import { Residencias } from './residencias';
import { Empleados } from './empleados';
import { Configuracion } from './configuracion';
import { Historial } from './historial';
import { Impuestos } from './impuestos';
import { Habitaciones } from './habitaciones';
import { Reservas } from './reservas';
import { Caja } from './caja';
import { AltaResidente } from './alta-residente';

/**
 * Rutas de la aplicación: una pantalla por ruta. Las guardas evitan entrar por URL a una pantalla sin permiso
 * (la defensa real sigue en el servidor, que verifica el permiso en cada pedido). El inicio es la ruta a la que
 * vuelven las guardas, por eso no lleva guarda (sin sesión la pantalla muestra el inicio de sesión).
 */
export const RUTAS: Routes = [
  { path: '', pathMatch: 'full', component: Inicio, title: 'Inicio' },
  { path: 'usuarios', component: Usuarios, canActivate: [guardaAdministrador], title: 'Usuarios' },
  { path: 'residencias', component: Residencias, canActivate: [guardaModulo('residencias', 'ver')], title: 'Residencias' },
  { path: 'habitaciones', component: Habitaciones, canActivate: [guardaModulo('habitaciones', 'ver')], title: 'Habitaciones y camas' },
  { path: 'residentes/alta', component: AltaResidente, canActivate: [guardaModulo('residentes', 'modificar')], title: 'Alta de residente' },
  { path: 'reservas', component: Reservas, canActivate: [guardaModulo('reservas', 'ver')], title: 'Reservas' },
  { path: 'caja', component: Caja, canActivate: [guardaModulo('caja', 'ver')], title: 'Caja' },
  { path: 'impuestos', component: Impuestos, canActivate: [guardaModulo('impuestos', 'ver')], title: 'Impuestos y servicios' },
  { path: 'empleados', component: Empleados, canActivate: [guardaModulo('empleados', 'ver')], title: 'Empleados' },
  { path: 'configuracion', component: Configuracion, canActivate: [guardaModulo('configuracion', 'ver')], title: 'Configuración' },
  { path: 'historial', component: Historial, canActivate: [guardaModulo('auditoria', 'ver')], title: 'Historial' },
  { path: '**', redirectTo: '' },
];

@NgModule({ imports: [RouterModule.forRoot(RUTAS)], exports: [RouterModule] })
export class AppRoutingModule {}
