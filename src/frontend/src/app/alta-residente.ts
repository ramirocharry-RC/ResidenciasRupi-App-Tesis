import { Component, inject, signal } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { Unidad } from './residencias.service';

export interface Opcion { id: number; rotulo: string; }

/** P-03 Alta de residente (HU06b). Esqueleto vacío para ver los tests en rojo. */
@Component({ selector: 'app-alta-residente', standalone: false, template: `` })
export class AltaResidente {
  readonly residencias = signal<Unidad[]>([]);
  readonly habitaciones = signal<Opcion[]>([]);
  readonly camasDeHabitacion = signal<Opcion[]>([]);
  readonly form = inject(FormBuilder).group({
    firstName: [''], lastName: [''], documentNumber: [''], phone: [''], email: [''], monthlyFeeAmount: [''],
    unitId: [null as number | null], roomId: [null as number | null], bedId: [null as number | null], startDate: [''],
  });

  async guardar() {}
}
