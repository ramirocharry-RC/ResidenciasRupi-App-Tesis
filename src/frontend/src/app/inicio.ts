import { Component, inject } from '@angular/core';
import { AuthService } from './core/auth.service';
import { MenuService } from './core/menu.service';

/** Pantalla de inicio (ruta «/»): resume los módulos habilitados de la sesión (HU17b CA3). */
@Component({
  standalone: false,
  selector: 'app-inicio',
  template: `
    @if (auth.sesion(); as s) {
      <section class="tarjeta">
        <h2>Módulos habilitados</h2>
        @let habilitados = menu.menu() ?? s;
        @if (habilitados.esAdministrador) {
          <p>Administrador: acceso total.</p>
        } @else if (habilitados.modulos.length === 0) {
          <p>Sin acceso a ningún módulo.</p>
        } @else {
          <ul>
            @for (m of habilitados.modulos; track m.moduleCode) {
              <li>{{ m.moduleCode }}: {{ m.canModify ? 'ver y modificar' : 'solo ver' }}</li>
            }
          </ul>
        }
      </section>
    }
  `,
})
export class Inicio {
  protected readonly auth = inject(AuthService);
  protected readonly menu = inject(MenuService);
}
