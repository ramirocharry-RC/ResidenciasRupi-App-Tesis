import { Injectable, inject, signal } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

export interface ModuloPermiso { moduleCode: string; canView: boolean; canModify: boolean; }
export interface Sesion { usuario: string; esAdministrador: boolean; modulos: ModuloPermiso[]; }
export interface Cartel { tipo: 'ok' | 'error'; texto: string; }

/** Cartel cuando el servidor responde 401 a un pedido con sesión. */
export const SESION_VENCIDA = 'Tu sesión venció. Ingresá de nuevo.';

/** Módulos del sistema (Estimado: salen de los módulos del backlog; la lista final se confirma con el diseño).
 * `auditoria` (HU19): el Administrador puede darle "ver" del historial de acciones a otro usuario.
 * `reservas` (HU06a): permiso para reservar camas y consultar reservas. */
export const MODULOS = ['usuarios', 'residencias', 'habitaciones', 'residentes', 'cuotas', 'caja',
  'impuestos', 'informes', 'empleados', 'configuracion', 'auditoria', 'reservas'];

@Injectable({ providedIn: 'root' })
export class AuthService {
  readonly sesion = signal<Sesion | null>(null);
  /** Pantalla que se pidió sin tener sesión: al ingresar se vuelve a ella en lugar de ir al inicio. */
  urlPedida: string | null = null;
  private readonly snackBar = inject(MatSnackBar);
  /** Hay un pedido que guarda en curso: los botones de guardar se deshabilitan y un segundo clic no envía nada. */
  readonly ocupado = signal(false);

  /** Ejecuta una acción que guarda, una sola vez a la vez (protege del doble clic). Si ya hay una en curso, no hace nada. */
  private async unaSola<T>(accion: () => Promise<T>, alIgnorar: T): Promise<T> {
    if (this.ocupado()) return alIgnorar;
    this.ocupado.set(true);
    try { return await accion(); } finally { this.ocupado.set(false); }
  }

  /**
   * Cartel con la acción realizada. Es efímero (decisión de Ramiro 13/12): el snackbar de Angular Material
   * desaparece solo a los 5 segundos, también los errores.
   */
  mostrar(cartel: Cartel) {
    this.snackBar.open(cartel.texto, 'Cerrar', {
      duration: 5000,
      verticalPosition: 'top', // abajo tapaba los campos del formulario unos 5 s, sobre todo en el celular
      panelClass: cartel.tipo === 'error' ? 'cartel-error' : 'cartel-ok',
      politeness: 'polite',
    });
  }

  /**
   * Único punto de salida de los pedidos a la API (cookie HttpOnly + X-Rupi-Csrf). Si el servidor responde 401 a un
   * pedido hecho con sesión (token vencido o revocado), cierra la sesión y vuelve al login (`sesionVencida`).
   * El 401 del propio login (clave incorrecta) no cuenta: ahí todavía no hay sesión.
   */
  async llamar(metodo: string, url: string, cuerpo?: unknown) {
    const s = this.sesion();
    try {
      // El token vive en una cookie HttpOnly que el navegador envía solo: el JavaScript nunca lo ve ni lo guarda.
      // X-Rupi-Csrf es la defensa anti-CSRF: un formulario de otro sitio no puede mandar encabezados propios.
      const r = await fetch(url, {
        method: metodo,
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json', 'X-Rupi-Csrf': '1' },
        body: cuerpo === undefined ? undefined : JSON.stringify(cuerpo),
      });
      const datos = await r.json().catch(() => ({}));
      // Solo si la sesión sigue siendo la del pedido: una respuesta vieja no cierra una sesión nueva.
      const vencida = r.status === 401 && s !== null;
      if (vencida && this.sesion() === s) this.sesionVencida();
      return { ok: r.ok, estado: r.status, datos, vencida };
    } catch {
      // Sin conexión o servidor caído: mensaje amable, nunca un error técnico.
      return { ok: false, estado: 0, datos: { mensaje: 'No se pudo conectar con el servidor. Probá de nuevo en unos minutos' }, vencida: false };
    }
  }

  /** El servidor rechazó el token (venció o se revocó): se limpia la sesión local, la app muestra el login y se avisa. */
  sesionVencida() {
    this.sesion.set(null);
    this.mostrar({ tipo: 'error', texto: SESION_VENCIDA });
  }

  /**
   * Al arrancar la app (también al recargar con F5): si la cookie HttpOnly sigue vigente el servidor devuelve usuario y
   * permisos y la sesión queda restaurada; si no (401, sin conexión), se queda en el login sin avisos.
   */
  async restaurarSesion(): Promise<void> {
    const r = await this.llamar('GET', '/api/auth/sesion');
    if (r.ok && r.datos?.usuario) this.sesion.set(r.datos as Sesion);
  }

  iniciarSesion(userName: string, password: string): Promise<boolean> {
    return this.unaSola(() => this.iniciarSesionSinGuarda(userName, password), false);
  }

  private async iniciarSesionSinGuarda(userName: string, password: string): Promise<boolean> {
    const r = await this.llamar('POST', '/api/auth/login', { userName, password });
    if (!r.ok) { this.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudo iniciar sesión' }); return false; }
    this.sesion.set(r.datos as Sesion);
    this.mostrar({ tipo: 'ok', texto: `Sesión iniciada: ${r.datos.usuario}` });
    return true;
  }

  /** ¿Puede la persona de la sesión ver o modificar el módulo? El administrador puede todo; modificar implica ver. */
  puede(modulo: string, accion: 'ver' | 'modificar'): boolean {
    const s = this.sesion();
    if (!s) return false;
    if (s.esAdministrador) return true;
    const m = s.modulos.find((x) => x.moduleCode === modulo);
    return !!m && (accion === 'ver' ? m.canView || m.canModify : m.canModify);
  }

  /** Salir: el servidor invalida el token (ya no sirve aunque no haya vencido) y luego se limpia la sesión local. */
  async cerrarSesion() {
    await this.llamar('POST', '/api/auth/logout');
    this.sesion.set(null);
    this.mostrar({ tipo: 'ok', texto: 'Sesión cerrada' });
  }

  crearUsuario(userName: string, password: string): Promise<number | null> {
    return this.unaSola(() => this.crearUsuarioSinGuarda(userName, password), null);
  }

  private async crearUsuarioSinGuarda(userName: string, password: string): Promise<number | null> {
    const r = await this.llamar('POST', '/api/usuarios', { userName, password });
    if (r.vencida) return null;
    this.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo crear el usuario' });
    return r.ok ? r.datos.id : null;
  }

  asignarPermisos(id: number, permisos: ModuloPermiso[]): Promise<void> {
    return this.unaSola(() => this.asignarPermisosSinGuarda(id, permisos), undefined);
  }

  private async asignarPermisosSinGuarda(id: number, permisos: ModuloPermiso[]): Promise<void> {
    const r = await this.llamar('PUT', `/api/usuarios/${id}/permisos`, permisos);
    if (r.vencida) return;
    this.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudieron guardar los permisos' });
  }
}
