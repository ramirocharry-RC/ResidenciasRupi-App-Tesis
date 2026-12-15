import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/**
 * Guardas de ruta. Cortan la navegación en el navegador, pero la defensa real está en el servidor
 * (cada endpoint vuelve a verificar el permiso): estas guardas evitan mostrar pantallas que darían 403.
 */
const alInicio = () => inject(Router).createUrlTree(['/']);

/** Sin sesión: recuerda la pantalla pedida para volver a ella al ingresar (el inicio no hace falta recordarlo). */
function recordarYAlInicio(url: string) {
  const auth = inject(AuthService);
  auth.urlPedida = !auth.sesion() && url !== '/' ? url : null;
  return alInicio();
}

/** Con sesión pero sin permiso: vuelve al inicio y lo avisa (sin sesión no hace falta: la pantalla ya muestra el inicio de sesión). */
function sinPermiso(url: string) {
  const auth = inject(AuthService);
  if (auth.sesion()) auth.mostrar({ tipo: 'error', texto: 'No tenés permiso para entrar a esa pantalla' });
  return recordarYAlInicio(url);
}

export const guardaSesion: CanActivateFn = (_r, estado) => inject(AuthService).sesion() ? true : recordarYAlInicio(estado.url);

export const guardaAdministrador: CanActivateFn = (_r, estado) => inject(AuthService).sesion()?.esAdministrador ? true : sinPermiso(estado.url);

export const guardaModulo = (modulo: string, accion: 'ver' | 'modificar'): CanActivateFn =>
  (_r, estado) => inject(AuthService).puede(modulo, accion) ? true : sinPermiso(estado.url);

/** Ruta que no existe: vuelve al inicio y lo avisa (con sesión). */
export const guardaPaginaInexistente: CanActivateFn = () => {
  const auth = inject(AuthService);
  if (auth.sesion()) auth.mostrar({ tipo: 'error', texto: 'La página no existe' });
  return alInicio();
};
