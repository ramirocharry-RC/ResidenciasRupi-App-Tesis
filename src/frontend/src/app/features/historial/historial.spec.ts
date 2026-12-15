import { Router } from '@angular/router';
import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, MODULOS } from '../../core/auth.service';
import { Historial } from './historial';
import { HistorialModule } from './historial.module';
import { Usuarios } from '../usuarios/usuarios';

/**
 * Pantalla del historial de acciones (HU19, solo lectura). Datos inventados, los mismos del test del backend
 * (HistorialTests.cs): 3 acciones de 2 usuarios en 2 residencias. El fetch se reemplaza como en app.spec.ts.
 */
const MENSAJE_VACIO = 'No hay acciones registradas con esos filtros';

const pagina1 = {
  items: [
    { id: 2, actionAt: '2027-03-06T23:30:00-03:00', userId: 7, userName: 'operador_test', action: 'modificar',
      tableName: 'residents', recordId: 1, businessUnitId: 2,
      valorAnterior: { monthly_fee_amount: 300.0 }, valorNuevo: { monthly_fee_amount: 350.0 },
      detalle: '{"antes":{"monthly_fee_amount":300.00},"despues":{"monthly_fee_amount":350.00}}' },
    { id: 1, actionAt: '2027-03-05T10:00:00-03:00', userId: 1, userName: 'admin_test', action: 'anular',
      tableName: 'cash_movements', recordId: 2, businessUnitId: 1,
      valorAnterior: { is_voided: false }, valorNuevo: { is_voided: true },
      detalle: '{"antes":{"is_voided":false},"despues":{"is_voided":true}}' },
    { id: 9, actionAt: '2027-03-04T08:05:00-03:00', userId: 1, userName: 'admin_test', action: 'crear',
      tableName: 'users', recordId: 7, businessUnitId: null,
      valorAnterior: null, valorNuevo: null, detalle: 'Alta de usuario operador_test' },
  ],
  total: 25, pagina: 1, tamano: 20, mensaje: null,
};

function respuesta(cuerpo: unknown, estado = 200) {
  return Promise.resolve(new Response(JSON.stringify(cuerpo), { status: estado }));
}

describe('HU19 pantalla del historial de acciones', () => {
  let pedidos: { url: string; init?: RequestInit }[];
  /** Pedidos de las opciones de los selectores (GET /api/audit-log/filters), aparte de las consultas del historial. */
  let pedidosOpciones: string[];

  beforeEach(async () => {
    pedidos = [];
    pedidosOpciones = [];
    await TestBed.configureTestingModule({ imports: [AppModule, HistorialModule] }).compileComponents();
    TestBed.inject(AuthService).sesion.set({ usuario: 'admin_test', esAdministrador: true, modulos: [] });
  });

  afterEach(() => vi.unstubAllGlobals());

  function servidor(responder: (url: string) => Promise<Response>) {
    vi.stubGlobal('fetch', (url: string, init?: RequestInit) => {
      if (url === '/api/audit-log/filters') pedidosOpciones.push(url); else pedidos.push({ url, init });
      return responder(url);
    });
  }

  async function pantalla(): Promise<ComponentFixture<Historial>> {
    const f = TestBed.createComponent(Historial);
    await f.whenStable();
    return f;
  }

  async function refrescar(f: ComponentFixture<Historial>) {
    f.detectChanges();
    await f.whenStable();
  }

  const texto = (f: ComponentFixture<Historial>) => (f.nativeElement as HTMLElement).textContent ?? '';
  const boton = (f: ComponentFixture<Historial>, nombre: string) =>
    [...(f.nativeElement as HTMLElement).querySelectorAll('button')].find((b) => b.textContent?.includes(nombre)) as HTMLButtonElement;

  it('CA1: muestra la lista con quién, qué, cuándo y el valor anterior y el nuevo', async () => {
    servidor(() => respuesta(pagina1));
    const f = await pantalla();
    await f.componentInstance.buscar();
    await refrescar(f);
    const t = texto(f);
    expect(t).toContain('operador_test');
    expect(t).toContain('modificar');
    expect(t).toContain('06/03/2027 23:30'); // hora de Córdoba tal como la manda el backend, sin convertir
    expect(t).toContain('residents #1');
    expect(t).toContain('monthly_fee_amount: 300 → 350');
    expect(t).toContain('is_voided: no → sí');
    expect(t).toContain('Alta de usuario operador_test'); // sin la convención antes/después: el detalle tal cual
    expect((f.nativeElement as HTMLElement).querySelectorAll('tbody tr').length).toBe(3);
  });

  it('quién lo hizo y la residencia se eligen por nombre (selectores), sin escribir ids', async () => {
    servidor((url) => respuesta(url === '/api/audit-log/filters'
      ? { usuarios: [{ id: 7, nombre: 'operador_test' }], residencias: [{ id: 2, nombre: 'Residencia historial 2' }] }
      : pagina1));
    const f = await pantalla();
    f.detectChanges();
    await f.whenStable();
    const el = f.nativeElement as HTMLElement;
    expect(pedidosOpciones).toEqual(['/api/audit-log/filters']);
    expect(el.querySelectorAll('input[type=number]').length).toBe(0);
    expect(el.querySelectorAll('mat-select').length).toBe(2);
    expect(f.componentInstance.usuarios().map((u) => u.nombre)).toEqual(['operador_test']);
    expect(f.componentInstance.residencias().map((u) => u.nombre)).toEqual(['Residencia historial 2']);
    expect(el.textContent).not.toContain('(id)');
  });

  it('CA1: envía los filtros desde, hasta, usuario y residencia con la sesión', async () => {
    servidor(() => respuesta(pagina1));
    const f = await pantalla();
    f.componentInstance.form.setValue({ desde: '2027-03-05', hasta: '2027-03-06', usuario: 7, residencia: 2 });
    await f.componentInstance.buscar();
    expect(pedidos.length).toBe(1);
    const url = new URL(pedidos[0].url, 'http://localhost');
    expect(url.pathname).toBe('/api/audit-log');
    expect(url.searchParams.get('from')).toBe('2027-03-05');
    expect(url.searchParams.get('to')).toBe('2027-03-06');
    expect(url.searchParams.get('userId')).toBe('7');
    expect(url.searchParams.get('unitId')).toBe('2');
    expect(url.searchParams.get('pagina')).toBe('1');
    expect((pedidos[0].init?.headers as Record<string, string>)['X-Rupi-Csrf']).toBe('1');
    expect(pedidos[0].init?.method ?? 'GET').toBe('GET');
  });

  it('valida el formulario: hasta anterior a desde, usuario o residencia no válidos, y no consulta', async () => {
    servidor(() => respuesta(pagina1));
    const f = await pantalla();
    const form = f.componentInstance.form;
    form.setValue({ desde: '2027-03-06', hasta: '2027-03-05', usuario: null, residencia: null });
    expect(form.controls.hasta.invalid).toBe(true);
    form.setValue({ desde: '', hasta: '', usuario: 0, residencia: null });
    expect(form.controls.usuario.invalid).toBe(true);
    form.setValue({ desde: '', hasta: '', usuario: null, residencia: -1 });
    expect(form.controls.residencia.invalid).toBe(true);
    form.markAllAsTouched();
    await refrescar(f);
    expect(boton(f, 'Buscar').disabled).toBe(true);
    await f.componentInstance.buscar();
    expect(pedidos.filter((p) => p.url.startsWith('/api/audit-log?')).length).toBe(0);
  });

  it('muestra el error del backend junto al campo y el cartel con el mensaje', async () => {
    const mensaje = 'La fecha hasta no puede ser anterior a la fecha desde';
    servidor(() => respuesta({ mensaje, errores: [mensaje] }, 400));
    const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    const f = await pantalla();
    await f.componentInstance.buscar();
    await refrescar(f);
    const campoHasta = (f.nativeElement as HTMLElement).querySelector('[data-campo=hasta]') as HTMLElement;
    expect(campoHasta.textContent).toContain(mensaje);
    expect(abrir.mock.calls[0][0]).toBe(mensaje);
  });

  it('muestra el error del backend con formato {campo, mensaje} junto a ese campo', async () => {
    servidor(() => respuesta({ mensaje: 'La residencia del filtro no es válida',
      errores: [{ campo: 'UnitId', mensaje: 'La residencia del filtro no es válida' }] }, 400));
    const f = await pantalla();
    await f.componentInstance.buscar();
    await refrescar(f);
    const campo = (f.nativeElement as HTMLElement).querySelector('[data-campo=residencia]') as HTMLElement;
    expect(campo.textContent).toContain('La residencia del filtro no es válida');
  });

  it('CA2: sin permiso muestra el cartel con el mensaje del backend y no muestra lista', async () => {
    servidor(() => respuesta({ mensaje: 'No tenés acceso a esta operación' }, 403));
    const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    const f = await pantalla();
    await f.componentInstance.buscar();
    await refrescar(f);
    expect(abrir.mock.calls[0][0]).toBe('No tenés acceso a esta operación');
    expect(abrir.mock.calls[0][2]?.panelClass).toBe('cartel-error');
    expect((f.nativeElement as HTMLElement).querySelector('table')).toBeNull();
  });

  it('CA3: con un filtro sin resultados muestra el mensaje de vacío que devuelve el backend', async () => {
    servidor(() => respuesta({ items: [], total: 0, pagina: 1, tamano: 20, mensaje: MENSAJE_VACIO }));
    const f = await pantalla();
    await f.componentInstance.buscar();
    await refrescar(f);
    expect(texto(f)).toContain(MENSAJE_VACIO);
    expect((f.nativeElement as HTMLElement).querySelector('table')).toBeNull();
  });

  it('pagina con anterior y siguiente', async () => {
    servidor((url) => respuesta(url.includes('pagina=2')
      ? { ...pagina1, items: pagina1.items.slice(0, 1), pagina: 2 } : pagina1));
    const f = await pantalla();
    f.componentInstance.form.setValue({ desde: '2027-03-01', hasta: '', usuario: null, residencia: null });
    await f.componentInstance.buscar();
    await refrescar(f);
    expect(texto(f)).toContain('Página 1 de 2');
    expect(boton(f, 'Anterior').disabled).toBe(true);
    expect(boton(f, 'Siguiente').disabled).toBe(false);

    await f.componentInstance.siguiente();
    await refrescar(f);
    const url = new URL(pedidos[1].url, 'http://localhost');
    expect(url.searchParams.get('pagina')).toBe('2');
    expect(url.searchParams.get('from')).toBe('2027-03-01'); // mantiene los filtros de la búsqueda
    expect(texto(f)).toContain('Página 2 de 2');
    expect(boton(f, 'Siguiente').disabled).toBe(true);
    expect(boton(f, 'Anterior').disabled).toBe(false);

    await f.componentInstance.anterior();
    expect(new URL(pedidos[2].url, 'http://localhost').searchParams.get('pagina')).toBe('1');
  });

  it('el doble clic envía un solo pedido y el botón queda deshabilitado mientras consulta', async () => {
    let liberar!: () => void;
    vi.stubGlobal('fetch', (url: string) => {
      if (url === '/api/audit-log/filters') return Promise.resolve(new Response('{}', { status: 200 }));
      pedidos.push({ url });
      return new Promise<Response>((resolver) => {
        liberar = () => resolver(new Response(JSON.stringify(pagina1), { status: 200 }));
      });
    });
    const f = await pantalla();
    const a = f.componentInstance.buscar();
    const b = f.componentInstance.buscar();
    expect(pedidos.length).toBe(1);
    expect(f.componentInstance.ocupado()).toBe(true);
    await refrescar(f);
    expect(boton(f, 'Buscar').disabled).toBe(true);
    liberar();
    await Promise.all([a, b]);
    expect(f.componentInstance.ocupado()).toBe(false);
  });

  it('es de solo lectura: no hay botones para modificar ni borrar registros', async () => {
    servidor(() => respuesta(pagina1));
    const f = await pantalla();
    await f.componentInstance.buscar();
    await refrescar(f);
    const t = texto(f);
    expect(t).toContain('Solo lectura');
    expect(boton(f, 'Borrar')).toBeUndefined();
    expect(boton(f, 'Editar')).toBeUndefined();
    expect(pedidos.every((p) => (p.init?.method ?? 'GET') === 'GET')).toBe(true);
  });
});

describe('HU19 acceso a la pantalla y permisos', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  async function app() {
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/historial');
    await f.whenStable();
    return f.nativeElement as HTMLElement;
  }

  it('el Administrador ve el historial', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'admin_test', esAdministrador: true, modulos: [] });
    expect((await app()).textContent).toContain('Historial de acciones');
  });

  it('quien tiene "ver" en auditoria ve el historial', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'auditor_test', esAdministrador: false,
      modulos: [{ moduleCode: 'auditoria', canView: true, canModify: false }] });
    expect((await app()).textContent).toContain('Historial de acciones');
  });

  it('sin permiso en auditoria no se muestra el historial', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'lectura_test', esAdministrador: false,
      modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] });
    expect((await app()).textContent).not.toContain('Historial de acciones');
  });

  it('la pantalla de permisos ofrece el módulo auditoria para darle "ver"', async () => {
    expect(MODULOS).toContain('auditoria');
    const f = TestBed.createComponent(Usuarios);
    f.componentInstance.creadoId.set(5);
    await f.whenStable();
    const fila = [...(f.nativeElement as HTMLElement).querySelectorAll('tr')].find((tr) => tr.textContent?.includes('auditoria'));
    expect(fila).toBeTruthy();
  });
});
