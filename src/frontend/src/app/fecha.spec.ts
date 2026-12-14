import { Component, NgModule } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDatepickerInput } from '@angular/material/datepicker';
import { By } from '@angular/platform-browser';
import { FECHA_MAXIMA, FECHA_MINIMA, Fecha, aIso, deIso } from './fecha';
import { FechaModule } from './fecha.module';

@Component({
  standalone: false,
  template: `<rupi-fecha etiqueta="Fecha de prueba" [formControl]="control" [error]="'Elegí una fecha'" [minima]="minima" [maxima]="maxima" />`,
})
class Anfitrion {
  control = new FormControl('2027-03-10', Validators.required);
  minima: Date | undefined = undefined;
  maxima: Date | undefined = undefined;
}

@NgModule({ declarations: [Anfitrion], imports: [FechaModule, ReactiveFormsModule] })
class AnfitrionModule {}

describe('Campo de fecha con calendario (D12)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AnfitrionModule] }).compileComponents();
  });

  function montar() {
    const f = TestBed.createComponent(Anfitrion);
    f.detectChanges();
    return f;
  }

  it('el campo es de solo lectura: no admite texto libre', () => {
    const input = montar().nativeElement.querySelector('input') as HTMLInputElement;
    expect(input.readOnly).toBe(true);
    expect(input.type).not.toBe('date');
  });

  it('el calendario ofrece solo del 01/01/2000 al 31/12/2100', () => {
    const f = montar();
    const d = f.debugElement.query(By.directive(MatDatepickerInput)).injector.get(MatDatepickerInput);
    expect(d.min).toEqual(FECHA_MINIMA);
    expect(d.max).toEqual(FECHA_MAXIMA);
    expect(FECHA_MINIMA.getFullYear()).toBe(2000);
    expect(FECHA_MAXIMA.getFullYear()).toBe(2100);
  });

  it('la pantalla puede estrechar el rango (por ejemplo, caja: hasta un año hacia adelante)', () => {
    const f = TestBed.createComponent(Anfitrion);
    f.componentInstance.minima = new Date(2026, 5, 1);
    f.componentInstance.maxima = new Date(2027, 11, 31);
    f.detectChanges();
    const d = f.debugElement.query(By.directive(MatDatepickerInput)).injector.get(MatDatepickerInput);
    expect(d.min).toEqual(new Date(2026, 5, 1));
    expect(d.max).toEqual(new Date(2027, 11, 31));
  });

  it('el valor del formulario sigue siendo el texto yyyy-mm-dd, en los dos sentidos', () => {
    const f = montar();
    const campo = f.debugElement.query(By.directive(Fecha)).componentInstance as unknown as { cambio(d: Date | null): void };
    campo.cambio(new Date(2027, 11, 5));
    expect(f.componentInstance.control.value).toBe('2027-12-05');
    campo.cambio(null);
    expect(f.componentInstance.control.value).toBe('');
    f.componentInstance.control.setValue('2030-01-31');
    f.detectChanges();
    expect(f.debugElement.query(By.directive(MatDatepickerInput)).injector.get(MatDatepickerInput).value).toEqual(new Date(2030, 0, 31));
  });

  it('muestra el mensaje de error solo si el control es inválido y ya se tocó', () => {
    const f = montar();
    const texto = () => (f.nativeElement as HTMLElement).textContent;
    f.componentInstance.control.setValue('');
    f.detectChanges();
    expect(texto()).not.toContain('Elegí una fecha');
    f.componentInstance.control.markAsTouched();
    f.detectChanges();
    f.detectChanges();
    expect(texto()).toContain('Elegí una fecha');
  });

  it('la fecha se ve como dd/mm/aaaa (es-AR), no como mm/dd/yyyy', () => {
    const f = montar();
    f.componentInstance.control.setValue('2027-03-05');
    f.detectChanges();
    expect((f.nativeElement.querySelector('input') as HTMLInputElement).value).toBe('05/03/2027');
  });

  it('deIso y aIso son inversas y rechazan fechas inexistentes', () => {
    expect(aIso(deIso('2027-03-10')!)).toBe('2027-03-10');
    expect(deIso('2027-02-31')).toBeNull();
    expect(deIso('275760-01-01')).toBeNull();
    expect(deIso('')).toBeNull();
    expect(aIso(new Date(2027, 0, 1, 23, 59))).toBe('2027-01-01');
  });
});
