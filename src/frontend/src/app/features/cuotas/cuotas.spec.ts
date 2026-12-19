import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { Cuotas } from './cuotas';

/** Pantalla de cuotas (HU07a y HU08): cuotas de un mes, generar el mes y corregir vencimiento y concepto. Datos inventados. */
interface Pedido { metodo: string; url: string; cuerpo?: unknown; csrf: string | null; }

const ANA = { id: 11, residentId: 1, residentName: 'Demo, Ana', concept: 'Alquiler mensual / Marzo', conceptType: 'cuota', amount: 1500.5,
  dueDate: '2027-03-10', period: '2027-03-01', status: 'pendiente' };
const BETO = { id: 12, residentId: 2, residentName: 'Prueba, Beto', concept: 'Alquiler mensual / Marzo', conceptType: 'cuota', amount: 1000,
  dueDate: '2027-03-10', period: '2027-03-01', status: 'pagada' };

const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
const SOLO_VER: Sesion = { usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'cuotas', canView: true, canModify: false }] as Sesion['modulos'] };
let pedidos: Pedido[];

function servidor(responder: (p: Pedido) => { estado: number; cuerpo?: unknown } | undefined = () => undefined) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const headers = (init?.headers ?? {}) as Record<string, string>;
    const p: Pedido = { metodo: init?.method ?? 'GET', url, csrf: headers['X-Rupi-Csrf'] ?? null, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined };
    pedidos.push(p);
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    const r = responder(p) ?? { estado: 200, cuerpo: { items: [ANA, BETO], total: 2, pagina: 1, tamano: 20 } };
    return new Response(JSON.stringify(r.cuerpo), { status: r.estado });
  });
}

async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) {
    await new Promise((r) => setTimeout(r, 0));
    await f.whenStable();
    f.detectChanges();
  }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const filas = (f: ComponentFixture<unknown>) => Array.from(el(f).querySelectorAll('tbody tr'));
const botones = (raiz: Element, texto: string) => Array.from(raiz.querySelectorAll('button')).filter((b) => b.textContent?.trim() === texto) as HTMLButtonElement[];
const listados = () => pedidos.filter((p) => p.metodo === 'GET' && p.url.startsWith('/api/fees?'));

function escribir(f: ComponentFixture<unknown>, campo: string, valor: string) {
  const input = el(f).querySelector(`[formControlName=${campo}]`) as HTMLInputElement;
  input.value = valor;
  input.dispatchEvent(new Event('input'));
  f.detectChanges();
}

async function abrir(sesion: Sesion = ADMIN) {
  TestBed.inject(AuthService).sesion.set(sesion);
  const f = TestBed.createComponent(Cuotas);
  await estabilizar(f);
  return f;
}

describe('Cuotas (HU07a, HU08)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });
  afterEach(() => vi.unstubAllGlobals());

  it('al abrir pide las cuotas del mes actual con la cookie y X-Rupi-Csrf, y muestra residente, concepto, importe, vencimiento y estado', async () => {
    servidor();
    const f = await abrir();
    const p = listados()[0];
    expect(p.csrf).toBe('1');
    expect(p.url).toMatch(/^\/api\/fees\?period=\d{4}-\d{2}-01&pagina=1/);
    const ana = filas(f).find((x) => x.textContent?.includes('Demo, Ana'))?.textContent ?? '';
    for (const dato of ['Alquiler mensual / Marzo', '1.500,50', '10/03/2027', 'Pendiente']) expect(ana).toContain(dato);
    expect(filas(f).find((x) => x.textContent?.includes('Prueba, Beto'))?.textContent).toContain('Pagada');
  });

  it('cambiar el mes pide ese período desde la página 1', async () => {
    servidor();
    const f = await abrir();
    escribir(f, 'period', '2027-05');
    await estabilizar(f);
    expect(listados().at(-1)?.url).toContain('period=2027-05-01');
    expect(listados().at(-1)?.url).toContain('pagina=1');
  });

  it('un mes vacío o fuera de 2000–2100 no pide nada y explica el error', async () => {
    servidor();
    const f = await abrir();
    const antes = listados().length;
    escribir(f, 'period', '');
    await estabilizar(f);
    expect(el(f).textContent).toContain('Elegí el mes');
    escribir(f, 'period', '1999-12');
    await estabilizar(f);
    expect(el(f).textContent).toContain('entre los años 2000 y 2100');
    expect(listados().length).toBe(antes);
  });

  it('el buscador pide buscar= al servidor', async () => {
    servidor();
    const f = await abrir();
    escribir(f, 'buscar', 'ana');
    await new Promise((r) => setTimeout(r, 400));
    await estabilizar(f);
    expect(listados().at(-1)?.url).toContain('buscar=ana');
  });

  it('sin cuotas en el mes dice que no hay y sugiere generarlas', async () => {
    servidor(() => ({ estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 20 } }));
    const f = await abrir();
    expect(el(f).textContent).toContain('No hay cuotas generadas de ese mes');
  });

  it('«Generar cuotas» envía POST /api/fees/generate con el mes elegido, muestra el cartel del backend y vuelve a pedir la lista', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 200, cuerpo: { creadas: 2, mensaje: 'Se generaron 2 cuotas de 03/2027' } } : undefined);
    const f = await abrir();
    escribir(f, 'period', '2027-03');
    await estabilizar(f);
    const antes = listados().length;
    botones(el(f), 'Generar cuotas del mes')[0].click();
    await estabilizar(f);
    const post = pedidos.find((p) => p.metodo === 'POST');
    expect(post?.url).toBe('/api/fees/generate');
    expect(post?.csrf).toBe('1');
    expect(post?.cuerpo).toEqual({ period: '2027-03-01' });
    expect(String(cartel.mock.calls.at(-1)?.[0])).toBe('Se generaron 2 cuotas de 03/2027');
    expect(listados().length).toBe(antes + 1);
  });

  it('el doble clic en «Generar cuotas» envía un solo pedido', async () => {
    let liberar!: () => void;
    servidor();
    const base = globalThis.fetch;
    vi.stubGlobal('fetch', (u: string, i?: RequestInit) => i?.method === 'POST'
      ? (pedidos.push({ metodo: 'POST', url: u, csrf: '1' }), new Promise<Response>((r) => { liberar = () => r(new Response(JSON.stringify({ mensaje: 'ok' }), { status: 200 })); }))
      : base(u, i));
    const f = await abrir();
    const b = botones(el(f), 'Generar cuotas del mes')[0];
    b.click(); b.click();
    await estabilizar(f);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    liberar();
    await estabilizar(f);
  });

  it('un error del backend al generar sale en cartel rojo', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 400, cuerpo: { mensaje: 'El período debe estar entre los años 2000 y 2100' } } : undefined);
    const f = await abrir();
    botones(el(f), 'Generar cuotas del mes')[0].click();
    await estabilizar(f);
    expect(String(cartel.mock.calls.at(-1)?.[0])).toBe('El período debe estar entre los años 2000 y 2100');
    expect(cartel.mock.calls.at(-1)?.[2]?.panelClass).toBe('cartel-error');
  });

  it('solo las cuotas pendientes tienen «Corregir»; «Corregir» guarda con PUT el vencimiento y el concepto', async () => {
    servidor((p) => p.metodo === 'PUT' ? { estado: 200, cuerpo: { id: 11, mensaje: 'Se corrigió la cuota de 03/2027' } } : undefined);
    const f = await abrir();
    expect(botones(filas(f).find((x) => x.textContent?.includes('Prueba, Beto'))!, 'Corregir').length).toBe(0);
    botones(filas(f).find((x) => x.textContent?.includes('Demo, Ana'))!, 'Corregir')[0].click();
    await estabilizar(f);
    const c = f.componentInstance as Cuotas;
    expect(c.formCorreccion.getRawValue()).toEqual({ dueDate: '2027-03-10', concept: 'Alquiler mensual / Marzo' });
    c.formCorreccion.patchValue({ dueDate: '2027-03-20', concept: 'Alquiler mensual / Marzo (prórroga)' });
    f.detectChanges();
    botones(el(f), 'Guardar corrección')[0].click();
    await estabilizar(f);
    const put = pedidos.find((p) => p.metodo === 'PUT');
    expect(put?.url).toBe('/api/fees/11');
    expect(put?.cuerpo).toEqual({ dueDate: '2027-03-20', concept: 'Alquiler mensual / Marzo (prórroga)' });
    expect(String(cartel.mock.calls.at(-1)?.[0])).toBe('Se corrigió la cuota de 03/2027');
    expect(el(f).querySelector('.correccion')).toBeNull();
  });

  it('el concepto vacío o de más de 80 caracteres no deja guardar, y un error por campo del backend se muestra junto al campo', async () => {
    servidor((p) => p.metodo === 'PUT' ? { estado: 400, cuerpo: { mensaje: 'El vencimiento no puede ser anterior al período (03/2027)',
      errores: [{ campo: 'dueDate', mensaje: 'El vencimiento no puede ser anterior al período (03/2027)' }] } } : undefined);
    const f = await abrir();
    botones(filas(f)[0], 'Corregir')[0].click();
    await estabilizar(f);
    const c = f.componentInstance as Cuotas;
    c.formCorreccion.patchValue({ concept: '   ' });
    f.detectChanges();
    expect(botones(el(f), 'Guardar corrección')[0].disabled).toBe(true);
    c.formCorreccion.patchValue({ concept: 'x'.repeat(81) });
    f.detectChanges();
    expect(botones(el(f), 'Guardar corrección')[0].disabled).toBe(true);
    c.formCorreccion.patchValue({ dueDate: '2027-02-01', concept: 'Alquiler' });
    f.detectChanges();
    botones(el(f), 'Guardar corrección')[0].click();
    await estabilizar(f);
    expect(c.formCorreccion.controls.dueDate.getError('servidor')).toBe('El vencimiento no puede ser anterior al período (03/2027)');
    expect(c.formCorreccion.controls.concept.value).toBe('Alquiler');
  });

  it('con permiso solo de ver no hay «Generar cuotas» ni «Corregir»', async () => {
    servidor();
    const f = await abrir(SOLO_VER);
    expect(botones(el(f), 'Generar cuotas del mes').length).toBe(0);
    expect(botones(el(f), 'Corregir').length).toBe(0);
    expect(filas(f).length).toBe(2);
  });

  it('cambiar el mes cierra el panel de corrección abierto', async () => {
    servidor();
    const f = await abrir();
    botones(filas(f)[0], 'Corregir')[0].click();
    await estabilizar(f);
    expect(el(f).querySelector('.correccion')).toBeTruthy();
    escribir(f, 'period', '2027-06');
    await estabilizar(f);
    expect(el(f).querySelector('.correccion')).toBeNull();
  });

  it('con permiso de modificar hay un enlace a «Actualizar cuotas en bloque»; con solo ver no', async () => {
    servidor();
    const f = await abrir();
    const enlace = () => Array.from(el(f).querySelectorAll('a')).find((a) => a.textContent?.trim() === 'Actualizar cuotas en bloque');
    expect(enlace()?.getAttribute('href')).toBe('/cuotas/actualizar');
    TestBed.resetTestingModule();
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    servidor();
    const g = await abrir(SOLO_VER);
    expect(Array.from(el(g).querySelectorAll('a')).some((a) => a.textContent?.trim() === 'Actualizar cuotas en bloque')).toBe(false);
  });

  it('con permiso de modificar cada cuota ofrece «Registrar cobranza» hacia la pantalla del residente con su período', async () => {
    servidor();
    const f = await abrir();
    const enlaces = Array.from(el(f).querySelectorAll('tbody a')).filter((a) => a.textContent?.trim() === 'Registrar cobranza');
    expect(enlaces.length).toBe(2);
    expect(enlaces[0].getAttribute('href')).toBe('/cuotas/cobranza/1?period=2027-03');
  });

  it('con solo ver no hay «Registrar cobranza»', async () => {
    servidor();
    const f = await abrir(SOLO_VER);
    expect(Array.from(el(f).querySelectorAll('a')).some((a) => a.textContent?.trim() === 'Registrar cobranza')).toBe(false);
  });

  it('cada cuota ofrece «Cuenta corriente» hacia la pantalla del residente, también con solo ver', async () => {
    servidor();
    const f = await abrir(SOLO_VER);
    const enlaces = Array.from(el(f).querySelectorAll('tbody a')).filter((a) => a.textContent?.trim() === 'Cuenta corriente');
    expect(enlaces.length).toBe(2);
    expect(enlaces[0].getAttribute('href')).toBe('/cuotas/cuenta/1');
  });
});
