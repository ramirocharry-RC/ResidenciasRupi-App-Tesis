import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { AjusteCuenta } from './ajuste-cuenta';

/** Pantalla para cargar a mano un descuento o un interés en la cuenta corriente (HU15, CU20). Datos inventados. */
const CUENTA = { residentId: 7, residentName: 'Demo, Ana', isActive: true, charges: 1500, payments: 200, balance: 1300, items: [], total: 0, pagina: 1, tamano: 1 };
const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
const SOLO_VER: Sesion = { usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'cuotas', canView: true, canModify: false }] as Sesion['modulos'] };
let pedidos: { metodo: string; url: string; cuerpo?: any }[];
const ruta = { snapshot: { paramMap: convertToParamMap({ id: '7' }), queryParamMap: convertToParamMap({}) } };

function servidor(alta: { estado: number; cuerpo: unknown } = { estado: 201, cuerpo: { id: 1, mensaje: 'Se registró el interés de $ 12,50 en la cuenta de Ana Demo' } }) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    pedidos.push({ metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined });
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    if (init?.method === 'POST') return new Response(JSON.stringify(alta.cuerpo), { status: alta.estado });
    return new Response(JSON.stringify(CUENTA), { status: 200 });
  });
}
async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) { await new Promise((r) => setTimeout(r, 0)); await f.whenStable(); f.detectChanges(); }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const texto = (f: ComponentFixture<unknown>) => el(f).textContent ?? '';
const boton = (f: ComponentFixture<unknown>, t: string) => Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === t) as HTMLButtonElement | undefined;
async function abrir(sesion: Sesion = ADMIN) {
  TestBed.inject(AuthService).sesion.set(sesion);
  const f = TestBed.createComponent(AjusteCuenta);
  await estabilizar(f);
  return f;
}
async function completar(f: ComponentFixture<AjusteCuenta>, v: Record<string, unknown>) {
  f.componentInstance.form.patchValue(v);
  f.componentInstance.form.markAllAsTouched();
  await estabilizar(f);
}

describe('AjusteCuenta (HU15)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  let navegar: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule], providers: [{ provide: ActivatedRoute, useValue: ruta }] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });
  afterEach(() => vi.unstubAllGlobals());

  it('muestra al residente y lo que debe, y pide su cuenta con una sola fila', async () => {
    servidor();
    const f = await abrir();
    expect(pedidos.find((p) => p.url.startsWith('/api/residents/7/account'))?.url).toContain('tamano=1');
    expect(texto(f)).toContain('Demo, Ana');
    expect(texto(f)).toContain('Debe $ 1.300,00');
    expect(texto(f)).toContain('Cargar descuento o interés');
  });

  it('carga un interés: envía tipo, importe, concepto y fecha, avisa y vuelve a la cuenta', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { kind: 'interes', amount: '12,50', concept: '  Interés por mora  ', date: '2027-03-05' });
    boton(f, 'Cargar')!.click();
    await estabilizar(f);
    const post = pedidos.find((p) => p.metodo === 'POST')!;
    expect(post.url).toBe('/api/residents/7/entries');
    expect(post.cuerpo).toEqual({ kind: 'interes', amount: 12.5, concept: 'Interés por mora', date: '2027-03-05' });
    expect(cartel).toHaveBeenCalled();
    expect(navegar).toHaveBeenCalledWith('/cuotas/cuenta/7');
  });

  it('no deja cargar con el importe vacío, en cero o con más de dos decimales, y lo dice', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { kind: 'interes', amount: '', concept: 'Interés' });
    expect(texto(f)).toContain('El importe es obligatorio');
    expect(boton(f, 'Cargar')!.disabled).toBe(true);
    await completar(f, { amount: '0' });
    expect(texto(f)).toContain('El importe debe ser mayor a 0');
    await completar(f, { amount: '1,234' });
    expect(texto(f)).toContain('El importe admite hasta 2 decimales');
    expect(boton(f, 'Cargar')!.disabled).toBe(true);
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
  });

  it('exige el concepto (hasta 80 caracteres)', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { kind: 'interes', amount: '10', concept: '   ' });
    expect(texto(f)).toContain('El concepto es obligatorio');
    expect(boton(f, 'Cargar')!.disabled).toBe(true);
    expect(el(f).querySelector('input[formcontrolname=concept]')!.getAttribute('maxlength')).toBe('80');
  });

  it('un descuento no puede superar lo que debe; un interés sí puede ser de cualquier importe', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { kind: 'descuento', amount: '1300,01', concept: 'Descuento' });
    expect(texto(f)).toContain('El descuento no puede superar lo que debe el residente ($ 1.300,00)');
    expect(boton(f, 'Cargar')!.disabled).toBe(true);
    await completar(f, { amount: '1300' });
    expect(boton(f, 'Cargar')!.disabled).toBe(false);
    await completar(f, { kind: 'interes', amount: '99999' });
    expect(boton(f, 'Cargar')!.disabled).toBe(false);
  });

  it('si el servidor rechaza, muestra su mensaje junto al campo y no sale de la pantalla', async () => {
    servidor({ estado: 400, cuerpo: { mensaje: 'El importe debe ser mayor que cero', errores: [{ campo: 'amount', mensaje: 'El importe debe ser mayor que cero' }] } });
    const f = await abrir();
    await completar(f, { kind: 'interes', amount: '5', concept: 'Interés' });
    boton(f, 'Cargar')!.click();
    await estabilizar(f);
    expect(texto(f)).toContain('El importe debe ser mayor que cero');
    expect(navegar).not.toHaveBeenCalled();
  });

  it('sin permiso de modificar no muestra el formulario', async () => {
    servidor();
    const f = await abrir(SOLO_VER);
    expect(texto(f)).toContain('No tenés permiso para cargar descuentos o intereses');
    expect(el(f).querySelector('form')).toBeNull();
  });

  it('un id inválido dice «El residente no existe» sin pedir nada', async () => {
    servidor();
    const original = ruta.snapshot.paramMap;
    ruta.snapshot.paramMap = convertToParamMap({ id: 'abc' });
    try {
      const f = await abrir();
      expect(texto(f)).toContain('El residente no existe');
      expect(el(f).querySelector('form')).toBeNull();
      expect(pedidos.filter((p) => p.url.startsWith('/api/residents/'))).toHaveLength(0);
    } finally { ruta.snapshot.paramMap = original; }
  });

  it('si el residente no existe, muestra el mensaje del servidor', async () => {
    pedidos = [];
    vi.stubGlobal('fetch', async (url: string) => (url === '/api/menu'
      ? new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 })
      : new Response(JSON.stringify({ mensaje: 'El residente no existe' }), { status: 404 })));
    const f = await abrir();
    expect(texto(f)).toContain('El residente no existe');
    expect(el(f).querySelector('form')).toBeNull();
  });
});
