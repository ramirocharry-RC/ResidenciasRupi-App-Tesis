import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { DateAdapter, MAT_DATE_FORMATS, MAT_DATE_LOCALE, MatNativeDateModule } from '@angular/material/core';
import { AdaptadorFechaCordoba, Fecha } from './fecha';

/** Campo de fecha con calendario (D12), compartido por las pantallas con fechas. */
@NgModule({
  declarations: [Fecha],
  imports: [CommonModule, ReactiveFormsModule, MatDatepickerModule, MatNativeDateModule, MatFormFieldModule, MatInputModule],
  exports: [Fecha],
  providers: [
    // «Hoy» del calendario = hoy en Córdoba (como el servidor), no el de la PC.
    { provide: DateAdapter, useClass: AdaptadorFechaCordoba },
    // dd/mm/aaaa (es-AR): el calendario muestra y el campo escribe el día antes que el mes.
    { provide: MAT_DATE_LOCALE, useValue: 'es-AR' },
    { provide: MAT_DATE_FORMATS, useValue: {
      parse: { dateInput: null },
      display: { dateInput: { year: 'numeric', month: '2-digit', day: '2-digit' }, monthYearLabel: { year: 'numeric', month: 'short' },
        dateA11yLabel: { year: 'numeric', month: 'long', day: 'numeric' }, monthYearA11yLabel: { year: 'numeric', month: 'long' } },
    } },
  ],
})
export class FechaModule {}
