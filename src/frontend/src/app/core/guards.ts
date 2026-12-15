import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/**
 * Guardas de ruta. Cortan la navegación en el navegador, pero la defensa real está en el servidor
 * (cada endpoint vuelve a verificar el permiso): estas guardas evitan mostrar pantallas que darían 403.
 */
const alInicio = () => inject(Router).createUrlTree(['/']);

/** Con sesión pero sin permiso: vuelve al inicio y lo avisa (sin sesión no hace falta: la pantalla ya muestra el inicio de sesión). */
function sinPermiso() {
  const auth = inject(AuthService);
  if (auth.sesion()) auth.mostrar({ tipo: 'error', texto: 'No tenés permiso para entrar a esa pantalla' });
  return alInicio();
}

export const guardaSesion: CanActivateFn = () => inject(AuthService).sesion() ? true : alInicio();

export const guardaAdministrador: CanActivateFn = () => inject(AuthService).sesion()?.esAdministrador ? true : sinPermiso();

export const guardaModulo = (modulo: string, accion: 'ver' | 'modificar'): CanActivateFn =>
  () => inject(AuthService).puede(modulo, accion) ? true : sinPermiso();

/** Ruta que no existe: vuelve al inicio y lo avisa (con sesión). */
export const guardaPaginaInexistente: CanActivateFn = () => {
  const auth = inject(AuthService);
  if (auth.sesion()) auth.mostrar({ tipo: 'error', texto: 'La página no existe' });
  return alInicio();
};
