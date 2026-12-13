import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { AuthService, ModuloPermiso, Sesion } from './auth.service';

export interface Menu { esAdministrador: boolean; modulos: ModuloPermiso[]; }
/**
 * Menú de módulos habilitados (HU17b CA3). Al iniciar sesión pide GET /api/menu, que lee los permisos de la base;
 * mientras no llega (o si falla) usa lo que trajo el login. El menú se pide una sola vez por sesión: si cambian los
 * permisos de un usuario con la sesión abierta, su menú se actualiza recién al volver a ingresar. Mientras tanto el
 * backend ya aplica el permiso nuevo en cada pedido (responde 403 si se lo quitaron).
 */
@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly auth = inject(AuthService);
  private readonly delServidor = signal<{ sesion: Sesion; menu: Menu } | null>(null);

  readonly menu = computed<Menu | null>(() => {
    const s = this.auth.sesion();
    if (!s) return null;
    const d = this.delServidor();
    return d && d.sesion === s ? d.menu : { esAdministrador: s.esAdministrador, modulos: s.modulos };
  });

  constructor() {
    effect(() => {
      const s = this.auth.sesion();
      if (s) void this.recargar(s);
      else this.delServidor.set(null);
    });
  }

  /** Vuelve a pedir el menú al servidor. Una respuesta de una sesión anterior se descarta. */
  async recargar(sesion = this.auth.sesion()) {
    if (!sesion) return;
    const r = await this.auth.llamar('GET', '/api/menu');
    if (!r.ok || this.auth.sesion() !== sesion) return;
    this.delServidor.set({ sesion, menu: { esAdministrador: !!r.datos.esAdministrador, modulos: r.datos.modulos ?? [] } });
  }

  /** El Administrador puede todo; el resto, según el permiso del módulo (modificar incluye ver). */
  puede(modulo: string, permiso: 'ver' | 'modificar'): boolean {
    const m = this.menu();
    if (!m) return false;
    if (m.esAdministrador) return true;
    const p = m.modulos.find((x) => x.moduleCode === modulo);
    return !!p && (permiso === 'ver' ? p.canView || p.canModify : p.canModify);
  }
}
