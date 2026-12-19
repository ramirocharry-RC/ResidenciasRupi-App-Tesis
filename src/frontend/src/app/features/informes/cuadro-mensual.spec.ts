import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { hoyEnCordoba } from '../../shared/fecha';
import { CuadroMensual } from './cuadro-mensual';

/** Pantalla del cuadro mensual (HU03b, CU34): resumen de caja por residencia, tipo y período. Datos inventados. */
const HOY = hoyEnCordoba();
const PERIODO = `${HOY.getFullYear()}-${String(HOY.getMonth() + 1).padStart(2, '0')}`;
const INFORME = {
  period: PERIODO, unitId: null, type: null, voidedCount: 0, message: null,
  items: [
    { isIncome: true, group: 'Ingresos mensual', operation: 'Cobro de cuotas', currency: 'ARS', count: 2, amount: 300 },
    { isIncome: true, group: 'Ingresos mensual', operation: 'Seña', currency: 'ARS', count: 1, amount: 50 },
    { isIncome: false, group: 'Egresos mensual', operation: 'Luz', currency: 'ARS', count: 2, amount: 100 },
  ],
  totales: [{ currency: 'ARS', ingresos: 350, egresos: 100, neto: 250 }],
};
const UNIDADES = { items: [{ id: 10, name: 'Residencia demo 1', unitType: 'residencia', isActive: true }, { id: 11, name: 'Residencia demo 2', unitType: 'residencia', isActive: true }], total: 2, pagina: 1, tamano: 100 };
const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
let pedidos: string[];

function servidor(informe: (url: string) => { estado: number; cuerpo: unknown } = () => ({ estado: 200, cuerpo: INFORME })) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string) => {
    pedidos.push(url);
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    if (url.startsWith('/api/business-units')) return new Response(JSON.stringify(UNIDADES), { status: 200 });
    const r = informe(url);
    return new Response(JSON.stringify(r.cuerpo), { status: r.estado });
  });
}
async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) { await new Promise((r) => setTimeout(r, 0)); await f.whenStable(); f.detectChanges(); }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const texto = (f: ComponentFixture<unknown>) => el(f).textContent ?? '';
const boton = (f: ComponentFixture<unknown>, t: string) => Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === t) as HTMLButtonElement | undefined;
const informes = () => pedidos.filter((p) => p.startsWith('/api/reports/monthly'));
async function abrir() {
  TestBed.inject(AuthService).sesion.set(ADMIN);
  const f = TestBed.createComponent(CuadroMensual);
  await estabilizar(f);
  return f;
}
async function elegir(f: ComponentFixture<unknown>, combo: string, opcion: string) {
  const campo = Array.from(el(f).querySelectorAll('mat-form-field')).find((m) => m.textContent?.includes(combo)) as HTMLElement;
  (campo.querySelector('mat-select') as HTMLElement).click();
  await estabilizar(f);
  const op = Array.from(document.querySelectorAll('mat-option')).find((o) => o.textContent?.trim() === opcion) as HTMLElement;
  op.click();
  await estabilizar(f);
}

describe('CuadroMensual (HU03b)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });
  afterEach(() => vi.unstubAllGlobals());

  it('al abrir consulta el mes actual (Córdoba) y muestra cada concepto con su cantidad e importe y los totales', async () => {
    servidor();
    const f = await abrir();
    expect(informes()).toHaveLength(1);
    expect(informes()[0]).toContain(`period=${PERIODO}`);
    expect(informes()[0]).not.toContain('unitId');
    expect(informes()[0]).not.toContain('type=');
    const filas = Array.from(el(f).querySelectorAll('table.lista:not(.totales) tbody tr')).map((r) => r.textContent ?? '');
    expect(filas).toHaveLength(3);
    expect(filas[0]).toContain('Ingreso');
    expect(filas[0]).toContain('Ingresos mensual');
    expect(filas[0]).toContain('Cobro de cuotas');
    expect(filas[0]).toContain('ARS');
    expect(filas[0]).toContain('2');
    expect(filas[0]).toContain('$ 300,00');
    expect(filas[2]).toContain('Egreso');
    expect(filas[2]).toContain('Luz');
    const total = Array.from(el(f).querySelectorAll('table.totales tbody tr')).map((r) => r.textContent ?? '');
    expect(total).toHaveLength(1);
    expect(total[0]).toContain('ARS');
    expect(total[0]).toContain('$ 350,00');
    expect(total[0]).toContain('$ 100,00');
    expect(total[0]).toContain('$ 250,00');
  });

  it('con dos monedas muestra un total por moneda y un neto negativo con signo', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...INFORME, totales: [{ currency: 'ARS', ingresos: 350, egresos: 600, neto: -250 }, { currency: 'USD', ingresos: 10, egresos: 0, neto: 10 }] } }));
    const f = await abrir();
    const total = Array.from(el(f).querySelectorAll('table.totales tbody tr')).map((r) => r.textContent ?? '');
    expect(total).toHaveLength(2);
    expect(total[0]).toContain('- $ 250,00');
    expect(total[1]).toContain('USD');
  });

  it('ofrece residencia y tipo y «Consultar» pide con unitId, type y el período elegido', async () => {
    servidor();
    const f = await abrir();
    await elegir(f, 'Residencia', 'Residencia demo 1');
    await elegir(f, 'Tipo', 'Egreso');
    await elegir(f, 'Mes', 'Marzo');
    const anio = el(f).querySelector('input[formcontrolname="year"]') as HTMLInputElement;
    anio.value = '2026'; anio.dispatchEvent(new Event('input'));
    boton(f, 'Consultar')!.click();
    await estabilizar(f);
    const u = informes().at(-1)!;
    expect(u).toContain('period=2026-03');
    expect(u).toContain('unitId=10');
    expect(u).toContain('type=egreso');
  });

  it('un período sin movimientos dice «No hay movimientos en el período» y no deja tablas', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...INFORME, items: [], totales: [], message: 'No hay movimientos en el período' } }));
    const f = await abrir();
    expect(texto(f)).toContain('No hay movimientos en el período');
    expect(el(f).querySelector('table.lista')).toBeNull();
  });

  it('avisa cuántos movimientos anulados no se suman', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...INFORME, voidedCount: 2 } }));
    const f = await abrir();
    expect(texto(f)).toContain('2 movimientos anulados no se suman');
    servidor(() => ({ estado: 200, cuerpo: { ...INFORME, voidedCount: 1 } }));
    const g = await abrir();
    expect(texto(g)).toContain('1 movimiento anulado no se suma');
  });

  it('un año fuera de 2000 a 2100 o vacío se rechaza en la pantalla, deja «Consultar» deshabilitado y no consulta', async () => {
    servidor();
    const f = await abrir();
    const antes = informes().length;
    const anio = el(f).querySelector('input[formcontrolname="year"]') as HTMLInputElement;
    expect(boton(f, 'Consultar')!.disabled).toBe(false);
    for (const malo of ['1999', '2101', '']) {
      anio.value = malo; anio.dispatchEvent(new Event('input')); anio.dispatchEvent(new Event('blur'));
      await estabilizar(f);
      expect(texto(f), malo).toContain('Año obligatorio, entre 2000 y 2100');
      expect(boton(f, 'Consultar')!.disabled, malo).toBe(true);
      boton(f, 'Consultar')!.click();
      await estabilizar(f);
    }
    expect(informes()).toHaveLength(antes);
    anio.value = '2026'; anio.dispatchEvent(new Event('input'));
    await estabilizar(f);
    expect(boton(f, 'Consultar')!.disabled).toBe(false);
  });

  it('la residencia arranca con «Todas» elegida y visible, y sin unitId en el pedido', async () => {
    servidor();
    const f = await abrir();
    const valor = el(f).querySelector('mat-select[formcontrolname="unitId"] .mat-mdc-select-value-text')?.textContent ?? '';
    expect(valor).toContain('Todas');
    expect(informes()[0]).not.toContain('unitId');
    await elegir(f, 'Residencia', 'Residencia demo 1');
    await elegir(f, 'Residencia', 'Todas');
    boton(f, 'Consultar')!.click();
    await estabilizar(f);
    expect(informes().at(-1)!).not.toContain('unitId');
  });

  it('si el servidor rechaza el pedido muestra su mensaje, un cartel y no deja datos viejos', async () => {
    let n = 0;
    servidor(() => (++n === 1 ? { estado: 200, cuerpo: INFORME } : { estado: 400, cuerpo: { mensaje: 'El período no es válido (aaaa-mm)' } }));
    const f = await abrir();
    boton(f, 'Consultar')!.click();
    await estabilizar(f);
    expect(texto(f)).toContain('El período no es válido (aaaa-mm)');
    expect(texto(f)).not.toContain('Cobro de cuotas');
    expect(cartel).toHaveBeenCalled();
  });

  it('si no se pudo cargar la lista de residencias igual se puede consultar todas', async () => {
    pedidos = [];
    vi.stubGlobal('fetch', async (url: string) => {
      pedidos.push(url);
      if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
      if (url.startsWith('/api/business-units')) return new Response(JSON.stringify({ mensaje: 'x' }), { status: 403 });
      return new Response(JSON.stringify(INFORME), { status: 200 });
    });
    const f = await abrir();
    expect(texto(f)).toContain('Cobro de cuotas');
  });

  it('un segundo «Consultar» con el primero en curso no pide dos veces', async () => {
    servidor();
    const f = await abrir();
    const antes = informes().length;
    const b = boton(f, 'Consultar')!;
    b.click(); b.click();
    await estabilizar(f);
    expect(informes().length - antes).toBeLessThanOrEqual(1);
  });
});
