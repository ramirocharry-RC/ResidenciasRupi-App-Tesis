import { Component, DoCheck, Injectable, Input, Optional, Self, inject } from '@angular/core';
import { NativeDateAdapter } from '@angular/material/core';
import { ControlValueAccessor, FormControl, NgControl } from '@angular/forms';

/** Rango de fechas aceptado en todo el sistema (D12, Estimado): el mismo que valida el backend. */
export const FECHA_MINIMA = new Date(2000, 0, 1);
export const FECHA_MAXIMA = new Date(2100, 11, 31);

/** "yyyy-mm-dd" (fecha local, sin corrimiento de zona horaria) a Date; null si está vacío o no es una fecha válida. */
export function deIso(s: string | null | undefined): Date | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(s ?? '');
  if (!m) return null;
  const d = new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]));
  return d.getMonth() === Number(m[2]) - 1 ? d : null;
}

/** Date a "yyyy-mm-dd" con los datos locales (no toISOString, que corre un día de noche). */
export function aIso(d: Date): string {
  const p = (n: number, largo = 2) => String(n).padStart(largo, '0');
  return `${p(d.getFullYear(), 4)}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}

const FORMATO_CORDOBA = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Argentina/Cordoba', year: 'numeric', month: '2-digit', day: '2-digit' });

/** El día de hoy en Córdoba, igual que el servidor, sin importar la zona horaria de la PC (la zona la resuelve el navegador, no un desfase fijo). */
export function hoyEnCordoba(): Date {
  const [a, m, d] = FORMATO_CORDOBA.format(new Date()).split('-').map(Number);
  return new Date(a, m - 1, d);
}

/** Adaptador de fechas del calendario: marca como «hoy» el de Córdoba y no el de la PC. */
@Injectable()
export class AdaptadorFechaCordoba extends NativeDateAdapter {
  override today(): Date { return hoyEnCordoba(); }
}

/**
 * Campo de fecha con calendario (D12): no admite texto libre (el campo es de solo lectura, se elige en el calendario) y el
 * calendario solo ofrece del 01/01/2000 al 31/12/2100. El valor del formulario sigue siendo el texto "yyyy-mm-dd" ('' si está vacío),
 * así que las pantallas validan y envían igual que antes.
 */
@Component({
  standalone: false,
  selector: 'rupi-fecha',
  template: `
    <mat-form-field appearance="outline" [subscriptSizing]="dinamico ? 'dynamic' : 'fixed'">
      <mat-label>{{ etiqueta }}</mat-label>
      <input matInput readonly [matDatepicker]="calendario" [formControl]="interno" [min]="desde" [max]="hasta"
             (dateChange)="cambio($event.value)" (click)="calendario.open()" />
      <mat-datepicker-toggle matIconSuffix [for]="calendario" />
      <mat-datepicker #calendario />
      @if (error) { <mat-error>{{ error }}</mat-error> }
    </mat-form-field>
  `,
  styles: [':host { display: block; } mat-form-field { width: 100%; }'],
})
export class Fecha implements ControlValueAccessor, DoCheck {
  @Input() etiqueta = '';
  /** El campo crece con su mensaje de error en lugar de reservar el lugar (en celulares el mensaje largo no tapa el campo siguiente). */
  @Input() dinamico = false;
  /** Mensaje que se muestra cuando el campo es inválido (lo decide la pantalla). */
  @Input() error: string | null | undefined = null;

  /** Rango del calendario: por omisión el del sistema (2000-2100); la pantalla puede estrecharlo (nunca ampliarlo). */
  @Input() set minima(d: Date | null | undefined) { this.desde = d && d > FECHA_MINIMA ? d : FECHA_MINIMA; }
  @Input() set maxima(d: Date | null | undefined) { this.hasta = d && d < FECHA_MAXIMA ? d : FECHA_MAXIMA; }
  protected desde = FECHA_MINIMA;
  protected hasta = FECHA_MAXIMA;
  protected readonly interno = new FormControl<Date | null>(null);
  private enCambio: (v: string) => void = () => undefined;
  private enToque: () => void = () => undefined;

  constructor(@Optional() @Self() private readonly control: NgControl | null) {
    if (control) control.valueAccessor = this;
  }

  /** El campo se pinta de error cuando el control de la pantalla es inválido y ya se tocó: se copia ese estado al control interno. */
  ngDoCheck(): void {
    const c = this.control;
    if (!c) return;
    const ver = !!c.invalid && !!(c.touched || c.dirty);
    if (ver && !this.interno.errors) this.interno.setErrors({ externo: true });
    else if (!ver && this.interno.errors) this.interno.setErrors(null);
    if (ver && !this.interno.touched) this.interno.markAsTouched();
  }

  writeValue(v: string | null): void { this.interno.setValue(deIso(v), { emitEvent: false }); }
  registerOnChange(fn: (v: string) => void): void { this.enCambio = fn; }
  registerOnTouched(fn: () => void): void { this.enToque = fn; }
  setDisabledState(d: boolean): void { if (d) this.interno.disable({ emitEvent: false }); else this.interno.enable({ emitEvent: false }); }

  protected cambio(d: Date | null) {
    this.enCambio(d ? aIso(d) : '');
    this.enToque();
  }
}
