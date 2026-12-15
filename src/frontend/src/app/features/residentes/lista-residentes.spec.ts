import { TestBed, ComponentFixture } from '@angular/core/testing';
import { Router } from '@angular/router';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { ListaResidentes } from './lista-residentes';

/** Pantalla de lista y búsqueda de residentes (HU06c). Datos de prueba inventados; el servidor se simula con fetch. */
interface Pedido { metodo: string; url: string; csrf: string | null; }

const ANA = { id: 1, firstName: 'Ana', lastName: 'Demo', documentNumber: '30111222', phone: '351-555-0101', isActive: true,
  unitName: 'Residencia Norte', roomNumber: '101', bedNumber: '2' };
const BETO = { id: 2, firstName: 'Beto', lastName: 'Prueba', documentNumber: null, phone: null, isActive: false,
  unitName: null, roomNumber: null, bedNumber: null };

const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
let pedidos: Pedido[];

function servidor(responder: (p: Pedido) => { estado: number; cuerpo?: unknown } | undefined = () => undefined) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const headers = (init?.headers ?? {}) as Record<string, string>;
    const p: Pedido = { metodo: init?.method ?? 'GET', url, csrf: headers['X-Rupi-Csrf'] ?? null };
    pedidos.push(p);
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    const r = responder(p) ?? { estado: 200, cuerpo: { items: [BETO, ANA], total: 2, pagina: 1, tamano: 20 } };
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

async function abrir(sesion: Sesion = ADMIN) {
  TestBed.inject(AuthService).sesion.set(sesion);
  const f = TestBed.createComponent(ListaResidentes);
  await estabilizar(f);
  return f;
}

function escribir(f: ComponentFixture<unknown>, valor: string) {
  const input = el(f).querySelector('[formControlName=buscar]') as HTMLInputElement;
  input.value = valor;
  input.dispatchEvent(new Event('input'));
  f.detectChanges();
}

describe('Lista y búsqueda de residentes (HU06c)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });
  afterEach(() => vi.unstubAllGlobals());

  it('lista Apellido, Nombre, Documento, Teléfono, Residencia, Habitación, Cama y Estado con la cookie y X-Rupi-Csrf', async () => {
    servidor();
    const f = await abrir();
    const lista = pedidos.find((p) => p.url.startsWith('/api/residents?'));
    expect(lista?.csrf).toBe('1');
    expect(lista?.url).toContain('pagina=1');
    const texto = filas(f).find((x) => x.textContent?.includes('Demo'))?.textContent ?? '';
    for (const dato of ['Demo', 'Ana', '30111222', '351-555-0101', 'Residencia Norte', '101', '2', 'Activo']) expect(texto).toContain(dato);
    const beto = filas(f).find((x) => x.textContent?.includes('Prueba'))?.textContent ?? '';
    expect(beto).toContain('Inactivo');
    expect(beto).toContain('Sin cama');
  });

  it('el buscador pide la búsqueda al servidor (buscar=) desde la página 1', async () => {
    servidor((p) => p.url.includes('buscar=ana') ? { estado: 200, cuerpo: { items: [ANA], total: 1, pagina: 1, tamano: 20 } } : undefined);
    const f = await abrir();
    escribir(f, 'ana');
    await new Promise((r) => setTimeout(r, 400));
    await estabilizar(f);
    const ultimo = pedidos.at(-1);
    expect(ultimo?.url).toContain('buscar=ana');
    expect(ultimo?.url).toContain('pagina=1');
    expect(filas(f).length).toBe(1);
  });

  it('sin resultados informa "No hay residentes que coincidan con la búsqueda"', async () => {
    servidor((p) => p.url.includes('buscar=') ? { estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 20 } } : undefined);
    const f = await abrir();
    escribir(f, 'nadie así');
    await new Promise((r) => setTimeout(r, 400));
    await estabilizar(f);
    expect(el(f).textContent).toContain('No hay residentes que coincidan con la búsqueda');
  });

  it('sin residentes cargados informa "No hay residentes cargados"', async () => {
    servidor(() => ({ estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 20 } }));
    const f = await abrir();
    expect(el(f).textContent).toContain('No hay residentes cargados');
  });

  it('con más de 20 residentes muestra la página y "Siguiente" pide la página 2', async () => {
    servidor((p) => ({ estado: 200, cuerpo: { items: [ANA], total: 45, pagina: p.url.includes('pagina=2') ? 2 : 1, tamano: 20 } }));
    const f = await abrir();
    expect(el(f).textContent).toContain('Página 1 de 3');
    const sig = Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Siguiente') as HTMLButtonElement;
    sig.click();
    await estabilizar(f);
    expect(pedidos.at(-1)?.url).toContain('pagina=2');
    expect(el(f).textContent).toContain('Página 2 de 3');
  });

  it('el botón "Alta de residente" aparece solo con permiso de modificar', async () => {
    servidor();
    const solo: Sesion = { usuario: 'lector', esAdministrador: false,
      modulos: [{ moduleCode: 'residentes', canView: true, canModify: false }] as Sesion['modulos'] };
    const f = await abrir(solo);
    expect(el(f).textContent).not.toContain('Alta de residente');
    const g = await abrir(ADMIN);
    expect(el(g).textContent).toContain('Alta de residente');
  });

  it('la ruta /residentes carga la pantalla y el menú muestra "Residentes" con permiso de ver', async () => {
    servidor();
    TestBed.inject(AuthService).sesion.set(ADMIN);
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/residentes');
    await estabilizar(f);
    expect(el(f).querySelector('app-lista-residentes')).toBeTruthy();
    const menu = Array.from(el(f).querySelectorAll('nav a')).map((a) => a.textContent?.trim());
    expect(menu).toContain('Residentes');
  });
});
