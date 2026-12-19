import { Component, NgModule } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDatepickerInput } from '@angular/material/datepicker';
import { By } from '@angular/platform-browser';
import { DateAdapter } from '@angular/material/core';
import { FECHA_MAXIMA, FECHA_MINIMA, Fecha, aIso, deIso, hoyEnCordoba } from './fecha';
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

/** «Hoy» es el de Córdoba (UTC-3), igual que el servidor, aunque la PC tenga otra zona horaria: entre las 21 y las 24 hs de Córdoba el calendario
 *  marcaba como hoy el día siguiente cuando la PC estaba en UTC o más al este (el alta quedaba con una fecha que el servidor ve como futura). */
describe('«Hoy» en hora de Córdoba, sin depender de la zona de la PC', () => {
  // Las pruebas corren en Node: allí cambiar TZ en caliente cambia la zona de las fechas.
  const env = (globalThis as unknown as { process: { env: Record<string, string | undefined> } }).process.env;
  const zonaOriginal = env['TZ'];
  afterEach(() => {
    vi.useRealTimers();
    if (zonaOriginal === undefined) delete env['TZ']; else env['TZ'] = zonaOriginal;
  });

  for (const zona of ['UTC', 'Asia/Tokyo', 'Pacific/Auckland', 'America/Los_Angeles', 'America/Argentina/Cordoba']) {
    it(`con la PC en ${zona}: a las 23:30 de Córdoba del 16/12 «hoy» es el 16/12 y a las 00:30 del 17/12 es el 17/12`, async () => {
      env['TZ'] = zona;
      vi.useFakeTimers();
      vi.setSystemTime(new Date('2026-12-17T02:30:00Z')); // 23:30 del 16/12 en Córdoba
      expect(aIso(hoyEnCordoba())).toBe('2026-12-16');
      vi.setSystemTime(new Date('2026-12-17T03:30:00Z')); // 00:30 del 17/12 en Córdoba
      expect(aIso(hoyEnCordoba())).toBe('2026-12-17');
    });
  }

  it('el adaptador del calendario usa ese mismo «hoy» (lo que marca el calendario como día de hoy)', async () => {
    env['TZ'] = 'UTC';
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-12-17T02:30:00Z'));
    await TestBed.configureTestingModule({ imports: [AnfitrionModule] }).compileComponents();
    expect(aIso(TestBed.inject(DateAdapter).today())).toBe('2026-12-16');
  });
});
