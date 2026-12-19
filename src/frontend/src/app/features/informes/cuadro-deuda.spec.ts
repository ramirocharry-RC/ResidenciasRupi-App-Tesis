import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { aIso, hoyEnCordoba } from '../../shared/fecha';
import { CuadroDeuda } from './cuadro-deuda';

/** Pantalla del cuadro de deuda (HU03a, CU33, prototipo P-08). Datos inventados. */
const HOY = aIso(hoyEnCordoba());
const INFORME = {
  items: [
    { residentId: 1, residentName: 'Demo Uno, Ana', isActive: true, unitId: 10, unitName: 'Residencia demo 1', balance: 300, status: 'debe',
      observations: [{ date: '2026-12-01', text: 'Detalle de deuda', isDebtDetail: true, amount: 150 }, { date: '2026-12-02', text: 'Avisó que paga el lunes', isDebtDetail: false, amount: null }] },
    { residentId: 2, residentName: 'Demo Dos, Beto', isActive: true, unitId: 10, unitName: 'Residencia demo 1', balance: 0, status: 'al_dia', observations: [] },
    { residentId: 3, residentName: 'Demo Tres, Cora', isActive: false, unitId: null, unitName: null, balance: -50, status: 'a_favor', observations: [] },
  ],
  total: 3, debtors: 1, totalDebt: 300, pagina: 1, tamano: 20,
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
const informes = () => pedidos.filter((p) => p.startsWith('/api/reports/debt'));
async function abrir() {
  TestBed.inject(AuthService).sesion.set(ADMIN);
  const f = TestBed.createComponent(CuadroDeuda);
  await estabilizar(f);
  return f;
}

describe('CuadroDeuda (HU03a)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });
  afterEach(() => vi.unstubAllGlobals());

  it('al abrir consulta la deuda a hoy (Córdoba) y muestra residente, residencia, saldo y observación, con el total', async () => {
    servidor();
    const f = await abrir();
    expect(informes()).toHaveLength(1);
    expect(informes()[0]).toContain(`date=${HOY}`);
    expect(informes()[0]).toContain('pagina=1');
    expect(informes()[0]).not.toContain('unitId');
    const filas = Array.from(el(f).querySelectorAll('tbody tr')).map((r) => r.textContent ?? '');
    expect(filas).toHaveLength(3);
    expect(filas[0]).toContain('Demo Uno, Ana');
    expect(filas[0]).toContain('Residencia demo 1');
    expect(filas[0]).toContain('$ 300,00');
    expect(filas[0]).toContain('Detalle de deuda: $ 150,00');
    expect(filas[0]).toContain('Avisó que paga el lunes');
    expect(texto(f)).toContain('Total');
    expect(texto(f)).toContain('1 residente que debe');
    expect(texto(f)).toContain('$ 300,00');
  });

  it('un residente con saldo 0 figura al día y uno con saldo negativo, a favor; el de baja se marca y sin cama vigente no tiene residencia', async () => {
    servidor();
    const f = await abrir();
    const filas = Array.from(el(f).querySelectorAll('tbody tr')).map((r) => r.textContent ?? '');
    expect(filas[1]).toContain('Al día');
    expect(filas[1]).toContain('$ 0,00');
    expect(filas[2]).toContain('A favor');
    expect(filas[2]).toContain('- $ 50,00');
    expect(filas[2]).toContain('Dado de baja');
    expect(filas[2]).toContain('Sin residencia');
  });

  it('ofrece las residencias y al elegir una, «Consultar» pide con unitId', async () => {
    servidor();
    const f = await abrir();
    const select = el(f).querySelector('mat-select') as HTMLElement;
    select.click();
    await estabilizar(f);
    const opciones = Array.from(document.querySelectorAll('mat-option')).map((o) => o.textContent?.trim());
    expect(opciones).toEqual(['Todas', 'Residencia demo 1', 'Residencia demo 2']);
    (document.querySelectorAll('mat-option')[1] as HTMLElement).click();
    await estabilizar(f);
    boton(f, 'Consultar')!.click();
    await estabilizar(f);
    expect(informes().at(-1)).toContain('unitId=10');
  });

  it('una fecha futura se rechaza en la pantalla con «La fecha no puede ser futura» y no se pide nada', async () => {
    servidor();
    const f = await abrir();
    const antes = informes().length;
    const c = f.componentInstance as CuadroDeuda;
    c.form.controls.date.setValue(aIso(new Date(hoyEnCordoba().getFullYear() + 1, 0, 1)));
    boton(f, 'Consultar')!.click();
    await estabilizar(f);
    expect(informes()).toHaveLength(antes);
    expect(texto(f)).toContain('La fecha no puede ser futura');
  });

  it('sin fecha pide elegirla y no consulta', async () => {
    servidor();
    const f = await abrir();
    const antes = informes().length;
    (f.componentInstance as CuadroDeuda).form.controls.date.setValue('');
    boton(f, 'Consultar')!.click();
    await estabilizar(f);
    expect(informes()).toHaveLength(antes);
    expect(texto(f)).toContain('Elegí una fecha');
  });

  it('si el servidor rechaza la fecha muestra su mensaje y no deja datos viejos', async () => {
    let n = 0;
    servidor(() => (++n === 1 ? { estado: 200, cuerpo: INFORME } : { estado: 400, cuerpo: { mensaje: 'La fecha no puede ser futura' } }));
    const f = await abrir();
    boton(f, 'Consultar')!.click();
    await estabilizar(f);
    expect(texto(f)).toContain('La fecha no puede ser futura');
    expect(texto(f)).not.toContain('Demo Uno, Ana');
    expect(cartel).toHaveBeenCalled();
  });

  it('sin deudores ni residentes dice que no hay nada para mostrar', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...INFORME, items: [], total: 0, debtors: 0, totalDebt: 0 } }));
    const f = await abrir();
    expect(texto(f)).toContain('No hay residentes para mostrar');
  });

  it('con la lista paginada, «Siguiente» pide la página 2 y el total sigue siendo el de todo el informe', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...INFORME, total: 45, tamano: 20 } }));
    const f = await abrir();
    expect(texto(f)).toContain('Página 1 de 3');
    boton(f, 'Siguiente')!.click();
    await estabilizar(f);
    expect(informes().at(-1)).toContain('pagina=2');
    expect(texto(f)).toContain('$ 300,00');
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
    expect(texto(f)).toContain('Demo Uno, Ana');
  });
});
