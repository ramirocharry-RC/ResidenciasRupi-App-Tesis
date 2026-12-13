import { Component, inject, signal } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { AuthService } from './auth.service';

/** Esqueleto de la pantalla del historial (HU19): los tests de historial.spec.ts están en rojo. */
@Component({
  selector: 'app-historial',
  standalone: false,
  template: ``,
})
export class Historial {
  readonly auth = inject(AuthService);
  readonly ocupado = signal(false);
  readonly form = inject(FormBuilder).group({
    desde: [''],
    hasta: [''],
    usuario: [null as number | null],
    residencia: [null as number | null],
  });

  async buscar(): Promise<void> {}
  async siguiente(): Promise<void> {}
  async anterior(): Promise<void> {}
}
