import { Component, inject } from '@angular/core';
import { AuthService } from './auth.service';
import { MenuService } from './menu.service';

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
}
