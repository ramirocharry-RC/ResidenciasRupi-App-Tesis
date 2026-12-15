import { NgModule, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { CoreModule } from './core/core.module';
import { ErrorStateMatcher } from '@angular/material/core';
import { App } from './app';
import { SoloTocados } from './error-estado';
import { Inicio } from './inicio';
import { AppRoutingModule } from './app-routing.module';

/** Módulo raíz: arranca la aplicación (bootstrap clásico con NgModules). Las pantallas están en módulos de funcionalidad con carga diferida. */
@NgModule({
  declarations: [App, Inicio],
  imports: [BrowserModule, CoreModule, AppRoutingModule],
  providers: [provideBrowserGlobalErrorListeners(), { provide: ErrorStateMatcher, useClass: SoloTocados }],
  bootstrap: [App],
})
export class AppModule {}
