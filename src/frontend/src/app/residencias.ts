import { Component, inject } from '@angular/core';
import { FormBuilder, FormControl } from '@angular/forms';

/** P-10 Residencias (HU12a, HU12b). Esqueleto para ver los tests en rojo: falta la implementación. */
@Component({
  selector: 'app-residencias',
  standalone: false,
  template: '',
})
export class Residencias {
  readonly verInactivas = new FormControl(false, { nonNullable: true });
  readonly form = inject(FormBuilder).nonNullable.group({ name: [''], unitType: [''] });
  async guardar() {}
  async confirmarInactivar() {}
}
