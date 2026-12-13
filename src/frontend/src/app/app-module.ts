import { NgModule, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { AccesoModule } from './acceso.module';
import { UsuariosModule } from './usuarios.module';
import { ResidenciasModule } from './residencias.module';
import { EmpleadosModule } from './empleados.module';
import { ConfiguracionModule } from './configuracion.module';
import { HistorialModule } from './historial.module';
import { HabitacionesModule } from './habitaciones.module';
import { ReservasModule } from './reservas.module';
import { App } from './app';

/** Módulo raíz: arranca la aplicación (bootstrap clásico con NgModules). */
@NgModule({
  declarations: [App],
  imports: [BrowserModule, MatSnackBarModule, AccesoModule, UsuariosModule, ResidenciasModule, EmpleadosModule, ConfiguracionModule, HistorialModule, HabitacionesModule],
  imports: [BrowserModule, MatSnackBarModule, AccesoModule, UsuariosModule, ResidenciasModule, ReservasModule],
  providers: [provideBrowserGlobalErrorListeners()],
  bootstrap: [App],
})
export class AppModule {}
