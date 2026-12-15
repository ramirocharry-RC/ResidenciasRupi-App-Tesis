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

  constructor() {
    // Si la sesión se cierra (Salir o sesión vencida), la próxima persona empieza siempre en el inicio.
    effect(() => { if (!this.auth.sesion()) void this.router.navigateByUrl('/'); });
  }

  /** Salir: cierra la sesión (el efecto del constructor vuelve al inicio). */
  protected async salir() {
    await this.auth.cerrarSesion();
  }
}
