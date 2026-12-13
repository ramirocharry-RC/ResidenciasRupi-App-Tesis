import { NgModule, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { AccesoModule } from './acceso.module';
import { UsuariosModule } from './usuarios.module';
import { HistorialModule } from './historial.module';
import { App } from './app';

/** Módulo raíz: arranca la aplicación (bootstrap clásico con NgModules). */
@NgModule({
  declarations: [App],
  imports: [BrowserModule, MatSnackBarModule, AccesoModule, UsuariosModule, HistorialModule],
  providers: [provideBrowserGlobalErrorListeners()],
  bootstrap: [App],
})
export class AppModule {}
