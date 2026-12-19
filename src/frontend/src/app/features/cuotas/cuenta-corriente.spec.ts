import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { CuentaCorriente } from './cuenta-corriente';

/** Pantalla de la cuenta corriente de un residente (HU07c1, CU23): cuotas, pagos y saldo. Datos inventados. */
const CUENTA = {
  residentId: 7, residentName: 'Demo, Ana', isActive: true, charges: 1500.5, payments: 200.5, balance: 1300,
  items: [
    { date: '2026-12-10', kind: 'pago', concept: 'Cobranza Diciembre', amount: 200.5, balance: -200.5, monthlyFeeId: null, entryId: 5, cashMovementId: 9, dueDate: null, status: null, conceptType: null },
    { date: '2027-03-01', kind: 'cargo', concept: 'Alquiler mensual / Marzo', amount: 1500.5, balance: 1300, monthlyFeeId: 3, entryId: null, cashMovementId: null, dueDate: '2027-03-10', status: 'pendiente', conceptType: 'cuota' },
  ],
  total: 2, pagina: 1, tamano: 20,
};
const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
let pedidos: { metodo: string; url: string }[];
const ruta = { snapshot: { paramMap: convertToParamMap({ id: '7' }), queryParamMap: convertToParamMap({}) } };

function servidor(responder: (url: string) => { estado: number; cuerpo: unknown } = () => ({ estado: 200, cuerpo: CUENTA })) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    pedidos.push({ metodo: init?.method ?? 'GET', url });
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    const r = responder(url);
    return new Response(JSON.stringify(r.cuerpo), { status: r.estado });
  });
}
async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) { await new Promise((r) => setTimeout(r, 0)); await f.whenStable(); f.detectChanges(); }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const texto = (f: ComponentFixture<unknown>) => el(f).textContent ?? '';
const boton = (f: ComponentFixture<unknown>, t: string) => Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === t) as HTMLButtonElement | undefined;
async function abrir() {
  TestBed.inject(AuthService).sesion.set(ADMIN);
  const f = TestBed.createComponent(CuentaCorriente);
  await estabilizar(f);
  return f;
}

describe('CuentaCorriente (HU07c1)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule], providers: [{ provide: ActivatedRoute, useValue: ruta }] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });
  afterEach(() => vi.unstubAllGlobals());

  it('pide la cuenta del residente y muestra cuotas, pagos, saldo y los movimientos con su saldo', async () => {
    servidor();
    const f = await abrir();
    expect(pedidos.find((p) => p.url.startsWith('/api/residents/7/account'))?.url).toContain('pagina=1');
    const t = texto(f);
    expect(t).toContain('Demo, Ana');
    expect(t).toContain('Cuotas y cargos $ 1.500,50');
    expect(t).toContain('Pagos $ 200,50');
    expect(t).toContain('Debe $ 1.300,00');
    const filas = Array.from(el(f).querySelectorAll('tbody tr')).map((r) => r.textContent ?? '');
    expect(filas).toHaveLength(2);
    expect(filas[0]).toContain('10/12/2026');
    expect(filas[0]).toContain('Pago');
    expect(filas[0]).toContain('Cobranza Diciembre');
    expect(filas[1]).toContain('01/03/2027');
    expect(filas[1]).toContain('Cuota');
    expect(filas[1]).toContain('Alquiler mensual / Marzo');
    expect(filas[1]).toContain('$ 1.300,00');
  });

  it('un residente sin movimientos muestra saldo cero y lo dice', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...CUENTA, charges: 0, payments: 0, balance: 0, items: [], total: 0 } }));
    const f = await abrir();
    expect(texto(f)).toContain('Saldo $ 0,00');
    expect(texto(f)).toContain('al día');
    expect(texto(f)).toContain('No hay movimientos');
  });

  it('con saldo negativo dice «a favor» y no «debe»', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...CUENTA, charges: 0, payments: 100, balance: -100, items: [] , total: 0 } }));
    const f = await abrir();
    expect(texto(f)).toContain('A favor $ 100,00');
    expect(texto(f)).not.toContain('Debe');
  });

  it('un residente dado de baja se marca como tal', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...CUENTA, isActive: false } }));
    const f = await abrir();
    expect(texto(f)).toContain('Dado de baja');
  });

  it('con la lista paginada, «Siguiente» pide la página 2', async () => {
    servidor(() => ({ estado: 200, cuerpo: { ...CUENTA, total: 45, tamano: 20 } }));
    const f = await abrir();
    expect(texto(f)).toContain('Página 1 de 3');
    boton(f, 'Siguiente')!.click();
    await estabilizar(f);
    expect(pedidos.at(-1)!.url).toContain('pagina=2');
  });

  it('si el residente no existe o no hay permiso muestra el mensaje del servidor y no deja datos', async () => {
    servidor(() => ({ estado: 404, cuerpo: { mensaje: 'El residente no existe' } }));
    const f = await abrir();
    expect(texto(f)).toContain('El residente no existe');
    expect(texto(f)).not.toContain('Cuotas y cargos');
    expect(cartel).toHaveBeenCalled();
  });

  it('ofrece volver a Cuotas', async () => {
    servidor();
    const f = await abrir();
    expect(Array.from(el(f).querySelectorAll('a')).some((a) => a.getAttribute('href') === '/cuotas')).toBe(true);
  });

  // HU15: desde la cuenta se carga un descuento o un interés (solo con permiso de modificar).
  it('con permiso de modificar ofrece «Cargar descuento o interés»; con solo ver, no', async () => {
    servidor();
    const f = await abrir();
    const enlace = Array.from(el(f).querySelectorAll('a')).find((a) => a.textContent?.trim() === 'Cargar descuento o interés');
    expect(enlace?.getAttribute('href')).toBe('/cuotas/ajuste/7');
    TestBed.resetTestingModule();
    await TestBed.configureTestingModule({ imports: [AppModule], providers: [{ provide: ActivatedRoute, useValue: ruta }] }).compileComponents();
    servidor();
    TestBed.inject(AuthService).sesion.set({ usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'cuotas', canView: true, canModify: false }] as Sesion['modulos'] });
    const g = TestBed.createComponent(CuentaCorriente);
    await estabilizar(g);
    expect(Array.from(el(g).querySelectorAll('a')).some((a) => a.textContent?.includes('Cargar descuento'))).toBe(false);
  });
});
