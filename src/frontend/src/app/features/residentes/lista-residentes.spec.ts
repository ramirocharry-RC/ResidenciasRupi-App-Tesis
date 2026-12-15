import { TestBed, ComponentFixture } from '@angular/core/testing';
import { Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { ListaResidentes } from './lista-residentes';

/** Pantalla de lista y búsqueda de residentes (HU06c). Datos de prueba inventados; el servidor se simula con fetch. */
interface Pedido { metodo: string; url: string; csrf: string | null; cuerpo?: unknown; }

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
    const p: Pedido = { metodo: init?.method ?? 'GET', url, csrf: headers['X-Rupi-Csrf'] ?? null, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined };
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

  describe('Observaciones (HU06c CA2 y CA5)', () => {
    const NOTA = { id: 7, noteDate: '2026-12-10', text: 'Pidió cambio de habitación', isDebtDetail: false, amount: null };
    const DEUDA = { id: 8, noteDate: '2026-12-11', text: 'Debe la luz', isDebtDetail: true, amount: 150.5 };
    const PAGINA = { items: [DEUDA, NOTA], total: 2, pagina: 1, tamano: 20 };
    const boton = (f: ComponentFixture<unknown>, texto: string) =>
      Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === texto) as HTMLButtonElement;
    /** Abre las observaciones de Ana Demo (id 1): el botón de su fila. */
    const observaciones = (f: ComponentFixture<unknown>) => {
      const tr = filas(f).find((x) => x.textContent?.includes('Demo'))!;
      (Array.from(tr.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Observaciones') as HTMLButtonElement).click();
    };
    const conNotas = (extra?: (p: Pedido) => { estado: number; cuerpo?: unknown } | undefined) =>
      servidor((p) => extra?.(p) ?? (p.url.startsWith('/api/residents/1/notes')
        ? (p.metodo === 'GET' ? { estado: 200, cuerpo: PAGINA } : { estado: 201, cuerpo: { id: 9, mensaje: 'Se registró la observación de Ana Demo' } })
        : undefined));

    it('"Observaciones" pide las del residente y las muestra con fecha, texto y la deuda con su importe', async () => {
      conNotas();
      const f = await abrir();
      observaciones(f);
      await estabilizar(f);
      expect(pedidos.some((p) => p.metodo === 'GET' && p.url.startsWith('/api/residents/1/notes'))).toBe(true);
      const texto = el(f).querySelector('.observaciones')?.textContent ?? '';
      expect(texto).toContain('Observaciones de Ana Demo');
      expect(texto).toContain('10/12/2026');
      expect(texto).toContain('Pidió cambio de habitación');
      expect(texto).toContain('Debe la luz');
      expect(texto).toContain('Deuda');
      expect(texto).toContain('150,50');
    });

    const hoy = () => new Date(Date.now() - 3 * 3600_000).toISOString().slice(0, 10);

    it('la fecha viene con la de hoy al abrir y vuelve a hoy después de guardar', async () => {
      conNotas();
      const f = await abrir();
      observaciones(f);
      await estabilizar(f);
      const pantalla = f.componentInstance as ListaResidentes;
      expect(pantalla.formNota.controls.noteDate.value).toBe(hoy());
      pantalla.formNota.patchValue({ noteDate: '2026-12-01', text: 'Algo' });
      f.detectChanges();
      boton(f, 'Guardar observación').click();
      await estabilizar(f);
      expect(pantalla.formNota.controls.noteDate.value).toBe(hoy());
    });

    it('cambiar la búsqueda o la página cierra el panel de observaciones', async () => {
      servidor((p) => p.url.startsWith('/api/residents/1/notes') ? { estado: 200, cuerpo: PAGINA }
        : p.url.startsWith('/api/residents?') ? { estado: 200, cuerpo: { items: [BETO, ANA], total: 45, pagina: p.url.includes('pagina=2') ? 2 : 1, tamano: 20 } } : undefined);
      const f = await abrir();
      observaciones(f);
      await estabilizar(f);
      expect(el(f).querySelector('.observaciones')).toBeTruthy();
      boton(f, 'Siguiente').click();
      await estabilizar(f);
      expect(el(f).querySelector('.observaciones')).toBeNull();

      observaciones(f);
      await estabilizar(f);
      expect(el(f).querySelector('.observaciones')).toBeTruthy();
      escribir(f, 'dem');
      await new Promise((r) => setTimeout(r, 400));
      await estabilizar(f);
      expect(el(f).querySelector('.observaciones')).toBeNull();
    });

    it('un importe con punto de miles (1.500,00) se rechaza explicando "sin separador de miles"', async () => {
      conNotas();
      const f = await abrir();
      observaciones(f);
      await estabilizar(f);
      const pantalla = f.componentInstance as ListaResidentes;
      pantalla.formNota.patchValue({ text: 'Debe', isDebtDetail: true });
      f.detectChanges();
      pantalla.formNota.controls.amount.setValue('1.500,00');
      pantalla.formNota.controls.amount.markAsTouched();
      f.detectChanges();
      expect(boton(f, 'Guardar observación').disabled).toBe(true);
      expect(el(f).textContent).toContain('sin separador de miles');
    });

    it('sin observaciones dice "Sin observaciones"', async () => {
      conNotas((p) => p.url.startsWith('/api/residents/1/notes') ? { estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 20 } } : undefined);
      const f = await abrir();
      observaciones(f);
      await estabilizar(f);
      expect(el(f).querySelector('.observaciones')?.textContent).toContain('Sin observaciones');
    });

    it('guardar envía la fecha, el texto y que no es deuda; muestra el cartel del backend y recarga la lista', async () => {
      conNotas();
      const f = await abrir();
      const cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
      observaciones(f);
      await estabilizar(f);
      const pantalla = f.componentInstance as ListaResidentes;
      pantalla.formNota.patchValue({ noteDate: '2026-12-12', text: '  Llamó la familia  ' });
      f.detectChanges();
      boton(f, 'Guardar observación').click();
      await estabilizar(f);
      const post = pedidos.find((p) => p.metodo === 'POST');
      expect(post?.url).toBe('/api/residents/1/notes');
      expect(post?.csrf).toBe('1');
      expect(post?.cuerpo).toEqual({ noteDate: '2026-12-12', text: 'Llamó la familia', isDebtDetail: false, amount: null });
      expect(cartel).toHaveBeenCalled();
      expect(String(cartel.mock.calls.at(-1)?.[0])).toContain('Se registró la observación de Ana Demo');
      expect(pedidos.filter((p) => p.metodo === 'GET' && p.url.startsWith('/api/residents/1/notes')).length).toBe(2);
      expect(pantalla.formNota.controls.text.value).toBe('');
    });

    it('el importe aparece solo si es detalle de deuda, se envía como número (coma o punto) y rechaza más de 2 decimales', async () => {
      conNotas();
      const f = await abrir();
      observaciones(f);
      await estabilizar(f);
      const pantalla = f.componentInstance as ListaResidentes;
      expect(el(f).querySelector('[formControlName=amount]')).toBeNull();
      pantalla.formNota.patchValue({ noteDate: '2026-12-12', text: 'Debe agua', isDebtDetail: true });
      f.detectChanges();
      expect(el(f).querySelector('[formControlName=amount]')).toBeTruthy();
      expect(boton(f, 'Guardar observación').disabled).toBe(true); // el importe es obligatorio
      pantalla.formNota.patchValue({ amount: '150,123' });
      f.detectChanges();
      expect(boton(f, 'Guardar observación').disabled).toBe(true);
      pantalla.formNota.patchValue({ amount: '150,50' });
      f.detectChanges();
      boton(f, 'Guardar observación').click();
      await estabilizar(f);
      expect(pedidos.find((p) => p.metodo === 'POST')?.cuerpo).toEqual({ noteDate: '2026-12-12', text: 'Debe agua', isDebtDetail: true, amount: 150.5 });
    });

    it('un error del backend se muestra en el cartel y la observación escrita no se pierde', async () => {
      conNotas((p) => p.metodo === 'POST' ? { estado: 400, cuerpo: { mensaje: 'La fecha de la observación es obligatoria',
        errores: [{ campo: 'noteDate', mensaje: 'La fecha de la observación es obligatoria' }] } } : undefined);
      const f = await abrir();
      const cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
      observaciones(f);
      await estabilizar(f);
      const pantalla = f.componentInstance as ListaResidentes;
      pantalla.formNota.patchValue({ noteDate: '2026-12-12', text: 'No se pierde' });
      f.detectChanges();
      boton(f, 'Guardar observación').click();
      await estabilizar(f);
      expect(String(cartel.mock.calls.at(-1)?.[0])).toContain('La fecha de la observación es obligatoria');
      expect(pantalla.formNota.controls.text.value).toBe('No se pierde');
    });

    it('con permiso solo de ver se leen las observaciones pero no hay formulario para agregar', async () => {
      conNotas();
      const solo: Sesion = { usuario: 'lector', esAdministrador: false,
        modulos: [{ moduleCode: 'residentes', canView: true, canModify: false }] as Sesion['modulos'] };
      const f = await abrir(solo);
      observaciones(f);
      await estabilizar(f);
      expect(el(f).querySelector('.observaciones')?.textContent).toContain('Debe la luz');
      expect(el(f).querySelector('[formControlName=text]')).toBeNull();
    });
  });

  describe('Editar la ficha y cambiar de cama (HU06d)', () => {
    const editar = (f: ComponentFixture<unknown>) => {
      const tr = filas(f).find((x) => x.textContent?.includes('Demo'))!;
      (Array.from(tr.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Editar') as HTMLButtonElement).click();
    };
    const FICHA = { id: 1, firstName: 'Ana', lastName: 'Demo', documentNumber: '30111222', phone: null, email: null, monthlyFeeAmount: 1000, isActive: true, bed: null };
    const conFicha = () => servidor((p) => p.url === '/api/residents/1' ? { estado: 200, cuerpo: FICHA }
      : p.url.startsWith('/api/residents/1/notes') ? { estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 20 } }
      : p.url.startsWith('/api/business-units') ? { estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 100 } } : undefined);

    it('"Editar" abre la ficha del residente elegido (app-editar-residente) y "Cerrar" la cierra', async () => {
      conFicha();
      const f = await abrir();
      editar(f);
      await estabilizar(f);
      expect(el(f).querySelector('app-editar-residente')).toBeTruthy();
      expect(pedidos.some((p) => p.url === '/api/residents/1')).toBe(true);
      const cerrar = Array.from(el(f).querySelectorAll('app-editar-residente button')).find((b) => b.textContent?.trim() === 'Cerrar') as HTMLButtonElement;
      cerrar.click();
      await estabilizar(f);
      expect(el(f).querySelector('app-editar-residente')).toBeNull();
    });

    it('con permiso solo de ver no hay botón "Editar"', async () => {
      servidor();
      const solo: Sesion = { usuario: 'lector', esAdministrador: false,
        modulos: [{ moduleCode: 'residentes', canView: true, canModify: false }] as Sesion['modulos'] };
      const f = await abrir(solo);
      expect(Array.from(el(f).querySelectorAll('button')).some((b) => b.textContent?.trim() === 'Editar')).toBe(false);
    });

    it('cambiar la búsqueda cierra la ficha abierta y abrir las observaciones también', async () => {
      conFicha();
      const f = await abrir();
      editar(f);
      await estabilizar(f);
      escribir(f, 'dem');
      await new Promise((r) => setTimeout(r, 400));
      await estabilizar(f);
      expect(el(f).querySelector('app-editar-residente')).toBeNull();
      editar(f);
      await estabilizar(f);
      const tr = filas(f).find((x) => x.textContent?.includes('Demo'))!;
      (Array.from(tr.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Observaciones') as HTMLButtonElement).click();
      await estabilizar(f);
      expect(el(f).querySelector('app-editar-residente')).toBeNull();
      expect(el(f).querySelector('.observaciones')).toBeTruthy();
    });
  });
  describe('Dar de baja (HU11)', () => {
    const boton = (f: ComponentFixture<unknown>, texto: string) =>
      Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === texto) as HTMLButtonElement;
    const abrirPanel = async (f: ComponentFixture<unknown>) => { boton(f, 'Dar de baja').click(); await estabilizar(f); };

    it('solo los residentes activos y con permiso de modificar tienen «Dar de baja»; el inactivo y el lector no', async () => {
      servidor();
      const f = await abrir();
      const beto = filas(f).find((x) => x.textContent?.includes('Prueba'))!;
      const ana = filas(f).find((x) => x.textContent?.includes('Demo'))!;
      expect(Array.from(beto.querySelectorAll('button')).some((b) => b.textContent?.trim() === 'Dar de baja')).toBe(false);
      expect(Array.from(ana.querySelectorAll('button')).some((b) => b.textContent?.trim() === 'Dar de baja')).toBe(true);
      const solo: Sesion = { usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'residentes', canView: true, canModify: false }] as Sesion['modulos'] };
      TestBed.resetTestingModule();
      await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
      servidor();
      const g = await abrir(solo);
      expect(Array.from(el(g).querySelectorAll('button')).some((b) => b.textContent?.trim() === 'Dar de baja')).toBe(false);
    });

    it('pide confirmar antes de enviar nada, y «Cancelar» cierra el panel sin enviar', async () => {
      servidor();
      const f = await abrir();
      await abrirPanel(f);
      expect(el(f).querySelector('.baja')?.textContent).toContain('Ana Demo');
      expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
      boton(f, 'Cancelar').click();
      await estabilizar(f);
      expect(el(f).querySelector('.baja')).toBeNull();
      expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
    });

    it('confirmar envía POST /deactivate sin confirmarDeuda, muestra el cartel del backend y recarga la lista', async () => {
      servidor((p) => p.metodo === 'POST' ? { estado: 200, cuerpo: { mensaje: 'Se dio de baja a Ana Demo y quedó libre su cama' } } : undefined);
      const f = await abrir();
      const cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
      await abrirPanel(f);
      boton(f, 'Confirmar baja').click();
      await estabilizar(f);
      const post = pedidos.find((p) => p.metodo === 'POST');
      expect(post?.url).toBe('/api/residents/1/deactivate');
      expect(post?.csrf).toBe('1');
      expect(post?.cuerpo).toEqual({});
      expect(String(cartel.mock.calls.at(-1)?.[0])).toContain('Se dio de baja a Ana Demo');
      expect(pedidos.filter((p) => p.metodo === 'GET' && p.url.startsWith('/api/residents?')).length).toBe(2);
      expect(el(f).querySelector('.baja')).toBeNull();
    });

    it('con deuda el backend pide confirmar: se muestra el saldo y «Dar de baja igual» repite con confirmarDeuda', async () => {
      const aviso = 'Ana Demo tiene $ 3.000,00 de cuotas pendientes. La baja no perdona la deuda';
      let n = 0;
      servidor((p) => p.metodo !== 'POST' ? undefined : ++n === 1
        ? { estado: 409, cuerpo: { mensaje: aviso, requiereConfirmacion: true, saldo: 3000 } }
        : { estado: 200, cuerpo: { mensaje: 'Se dio de baja a Ana Demo' } });
      const f = await abrir();
      await abrirPanel(f);
      boton(f, 'Confirmar baja').click();
      await estabilizar(f);
      expect(el(f).querySelector('.baja')?.textContent).toContain('3.000,00');
      expect(boton(f, 'Confirmar baja')).toBeUndefined();
      boton(f, 'Dar de baja igual').click();
      await estabilizar(f);
      const posts = pedidos.filter((p) => p.metodo === 'POST');
      expect(posts.map((x) => x.cuerpo)).toEqual([{}, { confirmarDeuda: true }]);
      expect(el(f).querySelector('.baja')).toBeNull();
    });

    it('otro rechazo (por ejemplo reserva vigente) se muestra en cartel rojo, no pide confirmar y se vuelve a pedir la lista', async () => {
      const msg = 'Ana Demo tiene una reserva vigente (2027, cama C1): no se puede dar de baja';
      servidor((p) => p.metodo === 'POST' ? { estado: 409, cuerpo: { mensaje: msg } } : undefined);
      const f = await abrir();
      const cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
      await abrirPanel(f);
      boton(f, 'Confirmar baja').click();
      await estabilizar(f);
      expect(String(cartel.mock.calls.at(-1)?.[0])).toBe(msg);
      expect(cartel.mock.calls.at(-1)?.[2]?.panelClass).toBe('cartel-error');
      expect(el(f).querySelector('.baja')).toBeNull();
      expect(boton(f, 'Dar de baja igual')).toBeUndefined();
      expect(pedidos.filter((p) => p.metodo === 'GET' && p.url.startsWith('/api/residents?')).length).toBe(2);
    });

    it('el doble clic en «Confirmar baja» envía un solo pedido', async () => {
      let liberar!: () => void;
      servidor();
      const base = globalThis.fetch;
      vi.stubGlobal('fetch', (u: string, i?: RequestInit) => (i?.method === 'POST'
        ? (pedidos.push({ metodo: 'POST', url: u, csrf: '1' }), new Promise<Response>((r) => { liberar = () => r(new Response(JSON.stringify({ mensaje: 'ok' }), { status: 200 })); }))
        : base(u, i)));
      const f = await abrir();
      await abrirPanel(f);
      const b = boton(f, 'Confirmar baja');
      b.click(); b.click();
      await estabilizar(f);
      expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
      liberar();
      await estabilizar(f);
    });

    it('cambiar la búsqueda cierra el panel de baja', async () => {
      servidor();
      const f = await abrir();
      await abrirPanel(f);
      escribir(f, 'dem');
      await new Promise((r) => setTimeout(r, 400));
      await estabilizar(f);
      expect(el(f).querySelector('.baja')).toBeNull();
    });
  });
});
