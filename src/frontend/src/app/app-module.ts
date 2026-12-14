import { NgModule, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { AccesoModule } from './acceso.module';
import { UsuariosModule } from './usuarios.module';
import { ResidenciasModule } from './residencias.module';
import { EmpleadosModule } from './empleados.module';
import { ConfiguracionModule } from './configuracion.module';
import { HistorialModule } from './historial.module';
import { ImpuestosModule } from './impuestos.module';
import { CajaModule } from './caja.module';
import { HabitacionesModule } from './habitaciones.module';
import { ReservasModule } from './reservas.module';
import { AltaResidenteModule } from './alta-residente.module';
import { App } from './app';
import { AuthService } from './auth.service';

/** Módulo raíz: arranca la aplicación (bootstrap clásico con NgModules). */
@NgModule({
  declarations: [App],
  imports: [BrowserModule, MatSnackBarModule, AccesoModule, UsuariosModule, ResidenciasModule, EmpleadosModule, ConfiguracionModule, HistorialModule, HabitacionesModule, ImpuestosModule, AltaResidenteModule, ReservasModule, CajaModule],
  providers: [
    provideBrowserGlobalErrorListeners(),
    // Antes de la primera navegación: así F5 conserva la sesión y la URL pedida (las guardas ya ven la sesión).
    provideAppInitializer(() => inject(AuthService).restaurarSesion()),
  ],
  bootstrap: [App],
})
export class AppModule {}
