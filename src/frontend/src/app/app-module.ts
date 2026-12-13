import { NgModule, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { AccesoModule } from './acceso.module';
import { UsuariosModule } from './usuarios.module';
import { ResidenciasModule } from './residencias.module';
import { EmpleadosModule } from './empleados.module';
import { App } from './app';

/** Módulo raíz: arranca la aplicación (bootstrap clásico con NgModules). */
@NgModule({
  declarations: [App],
  imports: [BrowserModule, MatSnackBarModule, AccesoModule, UsuariosModule, ResidenciasModule],
  imports: [BrowserModule, MatSnackBarModule, AccesoModule, UsuariosModule, EmpleadosModule],
  providers: [provideBrowserGlobalErrorListeners()],
  bootstrap: [App],
})
export class AppModule {}
