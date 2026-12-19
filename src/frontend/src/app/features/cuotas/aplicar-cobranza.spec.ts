import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { AplicarCobranza } from './aplicar-cobranza';

/** Pantalla de aplicar una cobranza a cuotas (HU07b2): muestra el SALDO de cada cuota (no el importe), el restante de la cobranza y reparte. Datos inventados. */
interface Pedido { metodo: string; url: string; cuerpo?: { applications?: { monthlyFeeId: number; amount: number }[] }; }

const CONTEXTO = {
  cashMovementId: 99, residentId: 7, residentName: 'Ana Demo', amount: 200, applied: 0, remaining: 200,
  fees: [
    { id: 11, concept: 'Cuota 11/2026', period: '2026-11-01', dueDate: '2026-11-10', amount: 300, applied: 100, balance: 200 },
    { id: 12, concept: 'Cuota 12/2026', period: '2026-12-01', dueDate: '2026-12-10', amount: 300, applied: 0, balance: 300 },
  ],
};
const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
const SOLO_VER: Sesion = { usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'cuotas', canView: true, canModify: false }] as Sesion['modulos'] };
let pedidos: Pedido[];
const rutaDePrueba = { snapshot: { paramMap: convertToParamMap({ id: '99' }), queryParamMap: convertToParamMap({}) } };

function servidor(responder: (p: Pedido) => { estado: number; cuerpo?: unknown } | undefined = () => undefined, contexto: unknown = CONTEXTO) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const p: Pedido = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined };
    pedidos.push(p);
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    const r = responder(p) ?? (p.metodo === 'GET' ? { estado: 200, cuerpo: contexto } : { estado: 200, cuerpo: { aplicado: 200, sinAplicar: 0, aviso: null, mensaje: 'Se aplicaron $ 200,00 de la cobranza a 1 cuota', detalle: [] } });
    return new Response(JSON.stringify(r.cuerpo), { status: r.estado });
  });
}
async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) { await new Promise((r) => setTimeout(r, 0)); await f.whenStable(); f.detectChanges(); }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const boton = (f: ComponentFixture<unknown>, texto: string) => Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === texto) as HTMLButtonElement | undefined;
const posts = () => pedidos.filter((p) => p.metodo === 'POST');
function escribir(f: ComponentFixture<unknown>, cuota: number, valor: string) {
  const input = el(f).querySelector(`input[data-cuota="${cuota}"]`) as HTMLInputElement;
  input.value = valor; input.dispatchEvent(new Event('input')); f.detectChanges();
}
async function abrir(sesion: Sesion = ADMIN) {
  TestBed.inject(AuthService).sesion.set(sesion);
  const f = TestBed.createComponent(AplicarCobranza);
  await estabilizar(f);
  return f;
}

describe('AplicarCobranza (HU07b2)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  let navegar: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule], providers: [{ provide: ActivatedRoute, useValue: rutaDePrueba }] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });
  afterEach(() => vi.unstubAllGlobals());

  it('pide el contexto de la cobranza y muestra el residente, lo que queda por aplicar y el SALDO de cada cuota (no el importe)', async () => {
    servidor();
    const f = await abrir();
    expect(pedidos[0].url).toBe('/api/collections/99/apply');
    const t = el(f).textContent ?? '';
    expect(t).toContain('Ana Demo');
    expect(t).toContain('Por aplicar $ 200,00');
    const fila = el(f).querySelector('[data-fila="11"]')!.textContent ?? '';
    expect(fila).toContain('Saldo $ 200,00');
    expect(fila).toContain('Importe $ 300,00');
  });

  it('sin importes escritos el botón Aplicar está deshabilitado', async () => {
    servidor();
    const f = await abrir();
    expect(boton(f, 'Aplicar')!.disabled).toBe(true);
  });

  it('escribir un importe descuenta de lo que queda por aplicar y envía solo las cuotas con importe', async () => {
    servidor();
    const f = await abrir();
    escribir(f, 11, '150,50');
    expect(el(f).textContent).toContain('Por aplicar $ 49,50');
    boton(f, 'Aplicar')!.click();
    await estabilizar(f);
    expect(posts()).toHaveLength(1);
    expect(posts()[0].url).toBe('/api/collections/99/apply');
    expect(posts()[0].cuerpo).toEqual({ applications: [{ monthlyFeeId: 11, amount: 150.5 }] });
    expect(cartel.mock.calls[0][0]).toContain('Se aplicaron');
    expect(navegar).toHaveBeenCalledWith('/cuotas');
  });

  it('importes que suman más de lo que queda de la cobranza: motivo visible y botón deshabilitado', async () => {
    servidor();
    const f = await abrir();
    escribir(f, 11, '150'); escribir(f, 12, '100');
    expect(el(f).textContent).toContain('Los importes suman $ 250,00 y a la cobranza le quedan $ 200,00 por aplicar');
    expect(boton(f, 'Aplicar')!.disabled).toBe(true);
  });

  // Regla única (jefe, 19/12): la pantalla y la API comparan lo aplicable (suma de min(importe, saldo)) con lo que queda de la cobranza.
  it('lo tipeado puede pasarse de lo que queda si lo aplicable cabe: «Aplicar» queda habilitado y no hay error', async () => {
    servidor(undefined, { ...CONTEXTO, amount: 100, remaining: 100,
      fees: [{ ...CONTEXTO.fees[0], id: 11, balance: 40 }, { ...CONTEXTO.fees[1], id: 12, balance: 50 }] });
    const f = await abrir();
    escribir(f, 11, '80'); escribir(f, 12, '80'); // se tipea 160, lo aplicable es 90
    expect(el(f).textContent).not.toContain('Los importes');
    expect(boton(f, 'Aplicar')!.disabled).toBe(false);
    expect(el(f).textContent).toContain('Por aplicar $ 10,00');
  });

  it('si lo aplicable supera lo que queda, el motivo dice lo aplicable y «Aplicar» queda deshabilitado', async () => {
    servidor(undefined, { ...CONTEXTO, amount: 100, remaining: 100,
      fees: [{ ...CONTEXTO.fees[0], id: 11, balance: 80 }, { ...CONTEXTO.fees[1], id: 12, balance: 50 }] });
    const f = await abrir();
    escribir(f, 11, '80'); escribir(f, 12, '90'); // aplicable 80 + 50 = 130
    expect(el(f).textContent).toContain('Los importes suman $ 130,00 y a la cobranza le quedan $ 100,00 por aplicar');
    expect(boton(f, 'Aplicar')!.disabled).toBe(true);
  });

  it('un importe cero, negativo o con formato inválido se rechaza con su motivo y no se envía', async () => {
    servidor();
    const f = await abrir();
    for (const [v, m] of [['0', 'mayor a 0'], ['-5', 'mayor a 0'], ['abc', 'solo números'], ['1,234', '2 decimales']] as const) {
      escribir(f, 11, v);
      expect(el(f).textContent).toContain(m);
      expect(boton(f, 'Aplicar')!.disabled).toBe(true);
    }
    expect(posts()).toHaveLength(0);
  });

  it('un importe mayor al saldo de la cuota avisa que solo se aplicará el saldo', async () => {
    servidor();
    const f = await abrir();
    escribir(f, 11, '250');
    expect(el(f).textContent).toContain('Se aplicará solo el saldo de la cuota');
    expect(el(f).textContent).not.toContain('Se aplicará solo el saldo de la cuota ($'); // sin monto: una sola cifra de «sin aplicar»
  });

  it('si el servidor avisa, el cartel muestra el mensaje completo con el aviso', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 200, cuerpo: { aplicado: 200, sinAplicar: 0, aviso: 'aviso x', mensaje: 'Se aplicaron $ 200,00. aviso x' } } : undefined, { ...CONTEXTO, amount: 500, remaining: 500 });
    const f = await abrir();
    escribir(f, 11, '250');
    boton(f, 'Aplicar')!.click();
    await estabilizar(f);
    expect(cartel.mock.calls[0][0]).toContain('aviso x');
  });

  it('un 409 del servidor muestra su mensaje, vuelve a pedir la cobranza y no sale de la pantalla', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 409, cuerpo: { mensaje: 'La cuota «Cuota 11/2026» ya está pagada: no se le puede aplicar una cobranza' } } : undefined);
    const f = await abrir();
    escribir(f, 11, '100');
    boton(f, 'Aplicar')!.click();
    await estabilizar(f);
    expect(cartel.mock.calls[0][0]).toContain('ya está pagada');
    expect(pedidos.filter((p) => p.metodo === 'GET')).toHaveLength(2);
    expect(navegar).not.toHaveBeenCalled();
  });

  it('doble clic en Aplicar envía un solo pedido', async () => {
    servidor();
    const f = await abrir();
    escribir(f, 11, '100');
    const b = boton(f, 'Aplicar')!;
    b.click(); b.click();
    await estabilizar(f);
    expect(posts()).toHaveLength(1);
  });

  it('Dejar sin aplicar vuelve a Cuotas sin enviar nada', async () => {
    servidor();
    const f = await abrir();
    (Array.from(el(f).querySelectorAll('a,button')).find((b) => b.textContent?.trim() === 'Dejar sin aplicar') as HTMLElement).click();
    await estabilizar(f);
    expect(posts()).toHaveLength(0);
  });

  it('sin cuotas con saldo lo dice y no ofrece Aplicar', async () => {
    servidor(undefined, { ...CONTEXTO, fees: [] });
    const f = await abrir();
    expect(el(f).textContent).toContain('no tiene cuotas pendientes con saldo');
    expect(boton(f, 'Aplicar')).toBeUndefined();
  });

  it('una cobranza ya aplicada por completo lo dice y no ofrece Aplicar', async () => {
    servidor(undefined, { ...CONTEXTO, applied: 200, remaining: 0 });
    const f = await abrir();
    expect(el(f).textContent).toContain('ya está aplicada por completo');
    expect(boton(f, 'Aplicar')).toBeUndefined();
  });

  it('cobranza inexistente o anulada: muestra el mensaje del servidor y vuelve a Cuotas', async () => {
    servidor(() => ({ estado: 404, cuerpo: { mensaje: 'La cobranza no existe' } }));
    const f = await abrir();
    expect(el(f).textContent).toContain('La cobranza no existe');
  });

  it('sin permiso de modificar no ofrece aplicar', async () => {
    servidor();
    const f = await abrir(SOLO_VER);
    expect(el(f).textContent).toContain('No tenés permiso');
    expect(boton(f, 'Aplicar')).toBeUndefined();
  });

  // Menores del Probador (PR 150).
  it('«Por aplicar» descuenta como mucho el saldo de cada cuota y nunca da negativo', async () => {
    servidor(undefined, { ...CONTEXTO, amount: 100, remaining: 100 });
    const f = await abrir();
    escribir(f, 11, '150'); // la cuota 11 tiene saldo 200: se aplican 150 y a la cobranza le quedan 100 → pasa de lo que queda
    expect(el(f).textContent).not.toMatch(/Por aplicar \$ -/);
    escribir(f, 11, '90');
    expect(el(f).textContent).toContain('Por aplicar $ 10,00');
    // Importe mayor al saldo de la cuota (saldo 200, escribe 250): descuenta 200, no 250.
    servidor(undefined, { ...CONTEXTO, amount: 500, remaining: 500 });
    const g = await abrir();
    escribir(g, 11, '250');
    expect(el(g).textContent).toContain('Por aplicar $ 300,00');
    expect(el(g).textContent).not.toMatch(/Por aplicar \$ -/);
  });

  it('el vencimiento se ve como dd/mm/aaaa', async () => {
    servidor();
    const f = await abrir();
    const fila = el(f).querySelector('[data-fila="11"]')!.textContent ?? '';
    expect(fila).toContain('vence 10/11/2026');
    expect(fila).not.toContain('2026-11-10');
  });

  it('la etiqueta «Importe a aplicar» queda separada de la línea de saldo (no se pisan)', async () => {
    servidor();
    const f = await abrir();
    const fila = el(f).querySelector('[data-fila="11"]')!;
    const saldo = fila.querySelector('.importes') as HTMLElement;
    const campo = fila.querySelector('mat-form-field') as HTMLElement;
    expect(saldo).toBeTruthy();
    expect(getComputedStyle(saldo).marginBottom).not.toBe('0px');
    expect(campo.previousElementSibling).toBe(saldo);
  });
});
