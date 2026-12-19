import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { aIso, hoyEnCordoba } from '../../shared/fecha';
import { FlujoCaja } from './flujo-caja';

/** Pantalla del flujo de caja (HU05): rango de fechas, canal o cuenta bancaria, listado y totales. Datos inventados. */
const SOLO_VER: Sesion = { usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] as Sesion['modulos'] };
const ITEMS = [
  { id: 1, date: '2027-03-01', unit: 'Residencia demo', operation: 'Cobro en efectivo', group: 'Ingresos demo', isIncome: true, channel: 'efectivo', bankAccount: null, currency: 'ARS', amount: 100, countedAmount: 100, isVoided: false, receiptNumber: '1', paidTo: null, concept: 'Cobro de prueba' },
  { id: 2, date: '2027-03-10', unit: 'Residencia demo', operation: 'Pago por banco', group: 'Egresos demo', isIncome: false, channel: 'banco', bankAccount: 'Cuenta demo A', currency: 'ARS', amount: 50, countedAmount: 50, isVoided: false, receiptNumber: null, paidTo: 'Proveedor', concept: 'Pago de luz' },
  { id: 3, date: '2027-03-12', unit: 'Residencia demo', operation: 'Cobro en efectivo', group: 'Ingresos demo', isIncome: true, channel: 'efectivo', bankAccount: null, currency: 'ARS', amount: 999, countedAmount: 0, isVoided: true, receiptNumber: '2', paidTo: null, concept: 'Cobro anulado' },
];
const FLUJO = { items: ITEMS, total: 3, pagina: 1, tamano: 20, ingresos: 100, egresos: 50, neto: 50, totales: [{ currency: 'ARS', ingresos: 100, egresos: 50, neto: 50 }] };
let pedidos: { metodo: string; url: string }[];

function servidor(flujo: (url: string) => { estado: number; cuerpo: unknown } = () => ({ estado: 200, cuerpo: FLUJO })) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    pedidos.push({ metodo: init?.method ?? 'GET', url });
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    if (url.startsWith('/api/bank-accounts/disponibles')) return new Response(JSON.stringify([{ id: 5, name: 'Cuenta demo A', isActive: true }]), { status: 200 });
    if (url.startsWith('/api/business-units')) return new Response(JSON.stringify({ items: [{ id: 1, name: 'Residencia demo', unitType: 'residencia', isActive: true }], total: 1, pagina: 1, tamano: 100 }), { status: 200 });
    const r = flujo(url);
    return new Response(JSON.stringify(r.cuerpo), { status: r.estado });
  });
}
async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) { await new Promise((r) => setTimeout(r, 0)); await f.whenStable(); f.detectChanges(); }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const texto = (f: ComponentFixture<unknown>) => el(f).textContent ?? '';
const boton = (f: ComponentFixture<unknown>, t: string) => Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim().startsWith(t)) as HTMLButtonElement | undefined;
const consultas = () => pedidos.filter((p) => p.url.startsWith('/api/cash-movements'));
async function abrir() {
  TestBed.inject(AuthService).sesion.set(SOLO_VER);
  const f = TestBed.createComponent(FlujoCaja);
  await estabilizar(f);
  return f;
}
async function ver(f: ComponentFixture<FlujoCaja>, valores: Record<string, unknown> = {}) {
  f.componentInstance.form.patchValue({ from: '2027-03-01', to: '2027-03-31', ...valores });
  f.detectChanges();
  boton(f, 'Ver flujo')!.click();
  await estabilizar(f);
}

describe('FlujoCaja (HU05)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });
  afterEach(() => vi.unstubAllGlobals());

  it('propone el mes de hoy en Córdoba y no consulta hasta que se aprieta «Ver flujo»', async () => {
    servidor();
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    const h = hoyEnCordoba();
    expect(f.componentInstance.form.getRawValue().from).toBe(aIso(new Date(h.getFullYear(), h.getMonth(), 1)));
    expect(f.componentInstance.form.getRawValue().to).toBe(aIso(h));
    expect(consultas().length).toBe(0);
  });

  it('pide el rango y los filtros, y muestra los movimientos y los totales', async () => {
    servidor();
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    await ver(f, { channel: 'efectivo' });
    const url = consultas().at(-1)!.url;
    expect(url).toContain('from=2027-03-01');
    expect(url).toContain('to=2027-03-31');
    expect(url).toContain('channel=efectivo');
    const t = texto(f);
    expect(t).toContain('Cobro de prueba');
    expect(t).toContain('Cuenta demo A');
    expect(t).toContain('Ingresos');
    expect(t).toContain('$ 100,00');
    expect(t).toContain('Egresos');
    expect(t).toContain('$ 50,00');
    expect(t).toContain('Neto');
  });

  it('un movimiento anulado se ve como «Anulado» y no suma', async () => {
    servidor();
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    await ver(f);
    expect(texto(f)).toContain('Anulado');
  });

  it('elegir una cuenta bancaria manda bankAccountId; con canal efectivo no se manda cuenta', async () => {
    servidor();
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    await ver(f, { channel: 'banco', bankAccountId: 5 });
    expect(consultas().at(-1)!.url).toContain('bankAccountId=5');
    f.componentInstance.form.patchValue({ channel: 'efectivo' });
    await estabilizar(f);
    expect(f.componentInstance.form.getRawValue().bankAccountId).toBeNull();
    await ver(f, { channel: 'efectivo' });
    expect(consultas().at(-1)!.url).not.toContain('bankAccountId');
  });

  it('un rango invertido o vacío deshabilita «Ver flujo» y explica por qué', async () => {
    servidor();
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    f.componentInstance.form.patchValue({ from: '2027-03-31', to: '2027-03-01' });
    await estabilizar(f);
    expect(boton(f, 'Ver flujo')!.disabled).toBe(true);
    expect(texto(f)).toContain('La fecha desde no puede ser posterior a la fecha hasta');
    f.componentInstance.form.patchValue({ from: '' });
    await estabilizar(f);
    expect(boton(f, 'Ver flujo')!.disabled).toBe(true);
    expect(consultas().length).toBe(0);
  });

  it('un rango sin movimientos lo dice y muestra los totales en cero', async () => {
    servidor(() => ({ estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 20, ingresos: 0, egresos: 0, neto: 0, totales: [] } }));
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    await ver(f);
    expect(texto(f)).toContain('No hay movimientos en ese rango');
    expect(texto(f)).toContain('$ 0,00');
  });

  it('con más de una moneda muestra los totales de cada una', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...FLUJO, ingresos: null, egresos: null, neto: null,
      totales: [{ currency: 'ARS', ingresos: 100, egresos: 50, neto: 50 }, { currency: 'USD', ingresos: 10, egresos: 0, neto: 10 }] } }));
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    await ver(f);
    expect(texto(f)).toContain('ARS');
    expect(texto(f)).toContain('USD');
  });

  it('con la lista paginada, «Siguiente» pide la página 2 con el mismo rango', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...FLUJO, total: 45, tamano: 20 } }));
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    await ver(f);
    expect(texto(f)).toContain('Página 1 de 3');
    boton(f, 'Siguiente')!.click();
    await estabilizar(f);
    expect(consultas().at(-1)!.url).toContain('pagina=2');
    expect(consultas().at(-1)!.url).toContain('from=2027-03-01');
  });

  it('si el backend rechaza muestra su mensaje en el cartel y no deja datos viejos', async () => {
    servidor(() => ({ estado: 400, cuerpo: { mensaje: 'La fecha desde no puede ser posterior a la fecha hasta' } }));
    const f = await abrir() as ComponentFixture<FlujoCaja>;
    await ver(f);
    expect(cartel.mock.calls.at(-1)?.[0]).toContain('La fecha desde');
    expect(texto(f)).not.toContain('Cobro de prueba');
  });
});
