import { NgModule, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { AccesoModule } from './acceso.module';
import { UsuariosModule } from './usuarios.module';
import { ResidenciasModule } from './residencias.module';
import { HabitacionesModule } from './habitaciones.module';
import { AltaResidenteModule } from './alta-residente.module';
import { ReservasModule } from './reservas.module';
import { App } from './app';

/** Módulo raíz: arranca la aplicación (bootstrap clásico con NgModules). */
@NgModule({
  declarations: [App],
  imports: [BrowserModule, MatSnackBarModule, AccesoModule, UsuariosModule, ResidenciasModule, HabitacionesModule, AltaResidenteModule, ReservasModule],
  providers: [provideBrowserGlobalErrorListeners()],
  bootstrap: [App],
})
export class AppModule {}
