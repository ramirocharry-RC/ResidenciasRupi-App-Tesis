import { Component, effect, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from './core/auth.service';
import { MenuService } from './core/menu.service';

@Component({
  standalone: false,
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly auth = inject(AuthService);
  /** Módulos habilitados leídos con GET /api/menu (HU17b CA3); hasta que responde, los del login. */
  protected readonly menu = inject(MenuService);
  private readonly router = inject(Router);
  private habiaSesion = false;

  constructor() {
    // Si la sesión se cierra (Salir o sesión vencida), la próxima persona empieza siempre en el inicio.
    // Al ingresar, si antes se había pedido una pantalla, se vuelve a ella (returnUrl) y no al inicio.
    effect(() => {
      if (!this.auth.sesion()) {
        // Solo al cerrarse una sesión que existía: al abrir una URL sin sesión no se pisa la navegación en curso,
        // porque la guarda necesita recordar la pantalla pedida.
        if (this.habiaSesion) { this.habiaSesion = false; void this.router.navigateByUrl('/'); }
        return;
      }
      this.habiaSesion = true;
      const pedida = this.auth.urlPedida;
      this.auth.urlPedida = null;
      if (pedida) void this.router.navigateByUrl(pedida);
    });
  }

  /** Salir: cierra la sesión (el efecto del constructor vuelve al inicio). */
  protected async salir() {
    await this.auth.cerrarSesion();
  }
}
