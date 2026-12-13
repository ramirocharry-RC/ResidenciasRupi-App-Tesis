import { Injectable, inject, signal } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

export interface ModuloPermiso { moduleCode: string; canView: boolean; canModify: boolean; }
export interface Sesion { token: string; usuario: string; esAdministrador: boolean; modulos: ModuloPermiso[]; }
export interface Cartel { tipo: 'ok' | 'error'; texto: string; }

/** Módulos del sistema (Estimado: salen de los módulos del backlog; la lista final se confirma con el diseño). */
export const MODULOS = ['usuarios', 'residencias', 'habitaciones', 'residentes', 'cuotas', 'caja',
  'impuestos', 'informes', 'empleados', 'configuracion'];

@Injectable({ providedIn: 'root' })
export class AuthService {
  readonly sesion = signal<Sesion | null>(null);
  private readonly snackBar = inject(MatSnackBar);

  /**
   * Cartel con la acción realizada. Es efímero (decisión de Ramiro 13/12): el snackbar de Angular Material
   * desaparece solo a los 5 segundos, también los errores.
   */
  mostrar(cartel: Cartel) {
    this.snackBar.open(cartel.texto, 'Cerrar', {
      duration: 5000,
      panelClass: cartel.tipo === 'error' ? 'cartel-error' : 'cartel-ok',
      politeness: 'polite',
    });
  }

  private async llamar(metodo: string, url: string, cuerpo?: unknown) {
    const s = this.sesion();
    try {
      const r = await fetch(url, {
        method: metodo,
        headers: { 'Content-Type': 'application/json', ...(s ? { Authorization: `Bearer ${s.token}` } : {}) },
        body: cuerpo === undefined ? undefined : JSON.stringify(cuerpo),
      });
      const datos = await r.json().catch(() => ({}));
      return { ok: r.ok, estado: r.status, datos };
    } catch {
      // Sin conexión o servidor caído: mensaje amable, nunca un error técnico.
      return { ok: false, estado: 0, datos: { mensaje: 'No se pudo conectar con el servidor. Probá de nuevo en unos minutos' } };
    }
  }

  async iniciarSesion(userName: string, password: string): Promise<boolean> {
    const r = await this.llamar('POST', '/api/auth/login', { userName, password });
    if (!r.ok) { this.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudo iniciar sesión' }); return false; }
    this.sesion.set(r.datos as Sesion);
    this.mostrar({ tipo: 'ok', texto: `Sesión iniciada: ${r.datos.usuario}` });
    return true;
  }

  cerrarSesion() { this.sesion.set(null); this.mostrar({ tipo: 'ok', texto: 'Sesión cerrada' }); }

  async crearUsuario(userName: string, password: string): Promise<number | null> {
    const r = await this.llamar('POST', '/api/usuarios', { userName, password });
    this.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo crear el usuario' });
    return r.ok ? r.datos.id : null;
  }

  async asignarPermisos(id: number, permisos: ModuloPermiso[]) {
    const r = await this.llamar('PUT', `/api/usuarios/${id}/permisos`, permisos);
    this.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudieron guardar los permisos' });
  }
}
