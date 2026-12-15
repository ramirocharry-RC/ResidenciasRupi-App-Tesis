import { NgModule, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { CoreModule } from './core/core.module';
import { ErrorStateMatcher } from '@angular/material/core';
import { App } from './app';
import { AuthService } from './core/auth.service';
import { SoloTocados } from './error-estado';
import { Inicio } from './inicio';
import { AppRoutingModule } from './app-routing.module';

/** Módulo raíz: arranca la aplicación (bootstrap clásico con NgModules). Las pantallas están en módulos de funcionalidad con carga diferida. */
@NgModule({
  declarations: [App, Inicio],
  imports: [BrowserModule, CoreModule, AppRoutingModule],
  providers: [
    provideBrowserGlobalErrorListeners(),
    { provide: ErrorStateMatcher, useClass: SoloTocados },
    // Antes de la primera navegación: así F5 conserva la sesión y la URL pedida (las guardas ya ven la sesión).
    provideAppInitializer(() => inject(AuthService).restaurarSesion()),
  ],
  bootstrap: [App],
})
export class AppModule {}
