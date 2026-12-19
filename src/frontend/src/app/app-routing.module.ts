import { NgModule } from '@angular/core';
import { PreloadAllModules, RouterModule, Routes } from '@angular/router';
import { guardaAdministrador, guardaModulo, guardaPaginaInexistente } from './core/guards';
import { Inicio } from './inicio';

/**
 * Rutas de la aplicación: una pantalla por ruta, cada módulo de funcionalidad se carga recién cuando se entra
 * (loadChildren). Las guardas evitan entrar por URL a una pantalla sin permiso (la defensa real sigue en el servidor,
 * que verifica el permiso en cada pedido). El inicio es la ruta a la que vuelven las guardas, por eso no lleva guarda
 * (sin sesión la pantalla muestra el inicio de sesión).
 */
export const RUTAS: Routes = [
  { path: '', pathMatch: 'full', component: Inicio, title: 'Inicio' },
  { path: 'usuarios', canActivate: [guardaAdministrador], title: 'Usuarios',
    loadChildren: () => import('./features/usuarios/usuarios.module').then((m) => m.UsuariosModule) },
  { path: 'residencias', canActivate: [guardaModulo('residencias', 'ver')], title: 'Residencias',
    loadChildren: () => import('./features/residencias/residencias.module').then((m) => m.ResidenciasModule) },
  { path: 'habitaciones', canActivate: [guardaModulo('habitaciones', 'ver')], title: 'Habitaciones y camas',
    loadChildren: () => import('./features/habitaciones/habitaciones.module').then((m) => m.HabitacionesModule) },
  { path: 'residentes', canActivate: [guardaModulo('residentes', 'ver')], title: 'Residentes',
    loadChildren: () => import('./features/residentes/lista-residentes.module').then((m) => m.ListaResidentesModule) },
  { path: 'residentes/alta', canActivate: [guardaModulo('residentes', 'modificar')], title: 'Alta de residente',
    loadChildren: () => import('./features/residentes/alta-residente.module').then((m) => m.AltaResidenteModule) },
  { path: 'reservas', canActivate: [guardaModulo('reservas', 'ver')], title: 'Reservas',
    loadChildren: () => import('./features/reservas/reservas.module').then((m) => m.ReservasModule) },
  { path: 'cuotas', canActivate: [guardaModulo('cuotas', 'ver')], title: 'Cuotas',
    loadChildren: () => import('./features/cuotas/cuotas.module').then((m) => m.CuotasModule) },
  { path: 'caja', canActivate: [guardaModulo('caja', 'ver')], title: 'Caja',
    loadChildren: () => import('./features/caja/caja.module').then((m) => m.CajaModule) },
  { path: 'impuestos', canActivate: [guardaModulo('impuestos', 'ver')], title: 'Impuestos y servicios',
    loadChildren: () => import('./features/impuestos/impuestos.module').then((m) => m.ImpuestosModule) },
  { path: 'informes', canActivate: [guardaModulo('informes', 'ver')], title: 'Informes',
    loadChildren: () => import('./features/informes/informes.module').then((m) => m.InformesModule) },
  { path: 'empleados', canActivate: [guardaModulo('empleados', 'ver')], title: 'Empleados',
    loadChildren: () => import('./features/empleados/empleados.module').then((m) => m.EmpleadosModule) },
  { path: 'configuracion', canActivate: [guardaModulo('configuracion', 'ver')], title: 'Configuración',
    loadChildren: () => import('./features/configuracion/configuracion.module').then((m) => m.ConfiguracionModule) },
  { path: 'historial', canActivate: [guardaModulo('auditoria', 'ver')], title: 'Historial',
    loadChildren: () => import('./features/historial/historial.module').then((m) => m.HistorialModule) },
  { path: '**', canActivate: [guardaPaginaInexistente], children: [] },
];

@NgModule({ imports: [RouterModule.forRoot(RUTAS, { preloadingStrategy: PreloadAllModules })], exports: [RouterModule] })
export class AppRoutingModule {}
