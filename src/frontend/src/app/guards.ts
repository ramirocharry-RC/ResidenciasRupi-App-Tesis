import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/**
 * Guardas de ruta. Cortan la navegación en el navegador, pero la defensa real está en el servidor
 * (cada endpoint vuelve a verificar el permiso): estas guardas evitan mostrar pantallas que darían 403.
 */
const alInicio = () => inject(Router).createUrlTree(['/']);

export const guardaSesion: CanActivateFn = () => inject(AuthService).sesion() ? true : alInicio();

export const guardaAdministrador: CanActivateFn = () => inject(AuthService).sesion()?.esAdministrador ? true : alInicio();

export const guardaModulo = (modulo: string, accion: 'ver' | 'modificar'): CanActivateFn =>
  () => inject(AuthService).puede(modulo, accion) ? true : alInicio();
