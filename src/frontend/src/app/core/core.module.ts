import { NgModule, Optional, SkipSelf } from '@angular/core';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { AccesoModule } from './acceso/acceso.module';

/**
 * Módulo núcleo: lo que existe una sola vez en toda la aplicación (inicio de sesión y avisos). Los servicios
 * de sesión y menú (AuthService, MenuService) y las guardas viven en esta carpeta y se proveen en la raíz.
 * Solo lo importa AppModule.
 */
@NgModule({ imports: [MatSnackBarModule, AccesoModule], exports: [AccesoModule] })
export class CoreModule {
  constructor(@Optional() @SkipSelf() otro: CoreModule | null) {
    if (otro) throw new Error('CoreModule solo se importa una vez, en AppModule');
  }
}
