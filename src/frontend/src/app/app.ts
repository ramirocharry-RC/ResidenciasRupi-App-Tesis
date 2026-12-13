import { Component, inject } from '@angular/core';
import { AuthService } from './auth.service';
import { Login } from './login';
import { Usuarios } from './usuarios';

@Component({
  imports: [Login, Usuarios],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly auth = inject(AuthService);
}
