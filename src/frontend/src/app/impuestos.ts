import { Component, inject } from '@angular/core';
import { FormBuilder } from '@angular/forms';

/** Impuestos y servicios (HU09a, HU09b, HU09d). Esqueleto para ver los tests en rojo: falta la implementación. */
@Component({
  selector: 'app-impuestos',
  standalone: false,
  template: '',
})
export class Impuestos {
  private readonly fb = inject(FormBuilder);
  readonly formAlta = this.fb.group({ businessUnitId: [null as number | null], name: [''], serviceType: [''] });
  readonly formCarga = this.fb.group({ period: [''], dueDate: [''], amount: [null as number | null] });
  async agregar() {}
  async confirmarQuitar() {}
  async cargar() {}
  cancelarImporteCero() {}
}
