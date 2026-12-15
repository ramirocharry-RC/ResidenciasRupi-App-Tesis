import { Router } from '@angular/router';
import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, MODULOS, Sesion } from '../../core/auth.service';
import { Reservas } from './reservas';

/** Pantalla P-06 Reservas de camas (HU06a1 registrar, HU06a2 año siguiente, HU06a3 consultar). Datos inventados. */

interface Pedido { metodo: string; url: string; cuerpo: unknown; }
type Responder = (p: Pedido) => Response | Promise<Response> | undefined;

const BASE: Sesion = { usuario: 'reservas_test', esAdministrador: false, modulos: [] };
/** Año en curso en Córdoba (UTC-3), como lo calcula el backend. */
const ANIO = new Date(Date.now() - 3 * 3600_000).getUTCFullYear();

const residencia1 = { id: 1, name: 'Residencia demo 1', unitType: 'residencia', isActive: true };
const kiosco = { id: 2, name: 'Kiosco demo', unitType: 'kiosco', isActive: true };
const reserva1 = { id: 5, residenteId: 3, residente: 'Residente Demo Reserva', residenciaId: 1, residencia: 'Residencia demo 1',
  habitacion: 'H2', camaId: 7, cama: 'C4', anio: ANIO + 1, fecha: '2026-11-15' };
const disponibilidad = {
  unidad: { id: 1, nombre: 'Residencia demo 1' }, vacio: false, mensaje: null, resumen: [],
  habitaciones: [{ id: 2, numero: 'H2', tipoHabitacion: 'doble', genero: 'mixto', camas: [
    { id: 7, numero: 'C4', estado: 'libre' }, { id: 8, numero: 'C5', estado: 'ocupada' }] }],
};

const json = (cuerpo: unknown, status = 200) => new Response(JSON.stringify(cuerpo), { status });
const lista = (items: unknown[]) => json({ items, total: items.length, pagina: 1, tamano: 20 });

/** Respuestas por defecto del backend simulado; `responder` puede contestar antes (devolviendo algo). */
function porDefecto(p: Pedido): Response {
  if (p.url.startsWith('/api/business-units')) return lista([residencia1, kiosco]);
  if (p.url.startsWith('/api/beds/availability')) return json(disponibilidad);
  if (p.url.startsWith('/api/reservations')) return json({ vacio: false, mensaje: null, reservas: [reserva1], total: 1, pagina: 1, tamano: 20 });
  return json({}, 404);
}

function backend(responder: Responder = () => undefined) {
  const pedidos: Pedido[] = [];
  vi.stubGlobal('fetch', (url: string, init?: RequestInit) => {
    const p = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(init.body as string) : undefined };
    pedidos.push(p);
    return Promise.resolve(responder(p) ?? porDefecto(p));
  });
  return pedidos;
}

async function listo(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 5; i++) await new Promise((r) => setTimeout(r, 0));
  f.detectChanges();
  await f.whenStable();
}

const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const texto = (f: ComponentFixture<unknown>) => el(f).textContent ?? '';
const boton = (f: ComponentFixture<unknown>, rotulo: string) =>
  [...el(f).querySelectorAll('button')].find((b) => b.textContent?.trim() === rotulo) as HTMLButtonElement;
const campo = (f: ComponentFixture<unknown>, selector: string) => el(f).querySelector(selector)!.closest('mat-form-field')!;

describe('Pantalla P-06 Reservas de camas (HU06a)', () => {
  let abrir: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    TestBed.inject(AuthService).sesion.set({ ...BASE, esAdministrador: true });
    abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });

  afterEach(() => vi.unstubAllGlobals());

  async function pantalla() {
    const f = TestBed.createComponent(Reservas);
    await listo(f);
    return f;
  }

  it("'reservas' es un módulo de permisos (el Administrador puede dárselo a otro usuario)", () => {
    expect(MODULOS).toContain('reservas');
  });

  it('un 401 del servidor cierra la sesión y no deja un cartel técnico', async () => {
    backend(() => json({ mensaje: 'Iniciá sesión para continuar' }, 401));
    await pantalla();
    expect(TestBed.inject(AuthService).sesion()).toBeNull();
  });

  it('los pedidos llevan X-Rupi-Csrf y no llevan Authorization', async () => {
    const encabezados: Record<string, string>[] = [];
    vi.stubGlobal('fetch', (_u: string, init?: RequestInit) => { encabezados.push((init?.headers ?? {}) as Record<string, string>); return Promise.resolve(lista([residencia1])); });
    await pantalla();
    expect(encabezados[0]['X-Rupi-Csrf']).toBe('1');
    expect(encabezados[0]['Authorization']).toBeUndefined();
  });

  async function abrirAlta(f: ComponentFixture<Reservas>) {
    boton(f, 'Nueva reserva').click();
    await listo(f);
  }

  it('HU06a3: muestra la lista de reservas con residente, residencia, cama, año y fecha', async () => {
    const pedidos = backend();
    const f = await pantalla();
    expect(pedidos.some((p) => p.metodo === 'GET' && p.url === '/api/reservations?tamano=100')).toBe(true);
    const filas = el(f).querySelectorAll('tr.fila-reserva');
    expect(filas.length).toBe(1);
    for (const t of ['Residente Demo Reserva', 'Residencia demo 1', 'H2-C4', String(ANIO + 1), '15/11/2026'])
      expect(filas[0].textContent).toContain(t);
  });

  it('HU06a3: el filtro por residencia y año pide las reservas con esos parámetros', async () => {
    const pedidos = backend();
    const f = await pantalla();
    // En el filtro solo aparecen residencias (no kioscos).
    expect(f.componentInstance.residencias().map((r) => r.name)).toEqual(['Residencia demo 1']);
    f.componentInstance.filtro.setValue({ unitId: 1, year: ANIO + 1 });
    await f.componentInstance.consultar();
    await listo(f);
    expect(pedidos.at(-1)).toMatchObject({ metodo: 'GET', url: `/api/reservations?unitId=1&year=${ANIO + 1}&tamano=100` });
  });

  it('HU06a3: un filtro sin reservas muestra la lista vacía con el mensaje del backend', async () => {
    backend((p) => p.url.startsWith('/api/reservations?')
      ? json({ vacio: true, mensaje: `No hay reservas en Residencia demo 1 para ${ANIO}`, reservas: [] }) : undefined);
    const f = await pantalla();
    f.componentInstance.filtro.setValue({ unitId: 1, year: ANIO });
    await f.componentInstance.consultar();
    await listo(f);
    expect(el(f).querySelectorAll('tr.fila-reserva').length).toBe(0);
    expect(texto(f)).toContain(`No hay reservas en Residencia demo 1 para ${ANIO}`);
  });

  it('valida el formulario: residente, cama y año obligatorios; año en curso o el siguiente', async () => {
    backend();
    const f = await pantalla();
    await abrirAlta(f);
    const form = f.componentInstance.form;
    expect(form.invalid).toBe(true);
    expect(boton(f, 'Reservar').disabled).toBe(true);
    form.setValue({ residentId: 3, unitId: 1, bedId: 7, reservationYear: ANIO - 1 });
    expect(form.controls.reservationYear.invalid).toBe(true);
    form.setValue({ residentId: 3, unitId: 1, bedId: 7, reservationYear: ANIO + 2 });
    expect(form.controls.reservationYear.invalid).toBe(true);
    form.setValue({ residentId: 0, unitId: 1, bedId: 7, reservationYear: ANIO });
    expect(form.controls.residentId.invalid).toBe(true);
    form.setValue({ residentId: 3, unitId: 1, bedId: null, reservationYear: ANIO });
    expect(form.controls.bedId.invalid).toBe(true);
    form.setValue({ residentId: 3, unitId: 1, bedId: 7, reservationYear: ANIO + 1 });
    expect(form.valid).toBe(true);
    await listo(f);
    expect(boton(f, 'Reservar').disabled).toBe(false);
  });

  it('al elegir la residencia ofrece solo las camas libres (Habitación-Cama)', async () => {
    const pedidos = backend();
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.controls.unitId.setValue(1);
    await listo(f);
    expect(pedidos.at(-1)?.url).toBe('/api/beds/availability?unitId=1');
    expect(f.componentInstance.camas()).toEqual([{ id: 7, etiqueta: 'H2-C4' }]);
  });

  it('al cambiar de residencia limpia las camas y la cama elegida antes de que lleguen las camas nuevas', async () => {
    const residencia3 = { ...residencia1, id: 3, name: 'Residencia demo 3' };
    let liberar!: () => void;
    backend((p) => {
      if (p.url.startsWith('/api/business-units')) return lista([residencia1, residencia3]);
      if (p.url === '/api/beds/availability?unitId=3')
        return new Promise<Response>((r) => { liberar = () => r(json({ ...disponibilidad, habitaciones: [] })); });
      return undefined;
    });
    const f = await pantalla();
    await abrirAlta(f);
    const form = f.componentInstance.form;
    form.controls.unitId.setValue(1);
    await listo(f);
    form.patchValue({ residentId: 3, bedId: 7, reservationYear: ANIO });
    expect(form.valid).toBe(true);
    // Elige otra residencia: mientras se piden sus camas, no puede quedar la cama 7 de la residencia 1.
    form.controls.unitId.setValue(3);
    expect(f.componentInstance.camas()).toEqual([]);
    expect(form.controls.bedId.value).toBeNull();
    expect(form.invalid).toBe(true);
    liberar();
    await listo(f);
    expect(f.componentInstance.camas()).toEqual([]);
  });

  it('si se cambia rápido de residencia, ignora la respuesta vieja de camas', async () => {
    const residencia3 = { ...residencia1, id: 3, name: 'Residencia demo 3' };
    let liberarVieja!: () => void;
    backend((p) => {
      if (p.url.startsWith('/api/business-units')) return lista([residencia1, residencia3]);
      if (p.url === '/api/beds/availability?unitId=1')
        return new Promise<Response>((r) => { liberarVieja = () => r(json(disponibilidad)); });
      if (p.url === '/api/beds/availability?unitId=3')
        return json({ ...disponibilidad, habitaciones: [{ id: 4, numero: 'H9', tipoHabitacion: 'doble', genero: 'mixto',
          camas: [{ id: 30, numero: 'C1', estado: 'libre' }] }] });
      return undefined;
    });
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.controls.unitId.setValue(1);
    f.componentInstance.form.controls.unitId.setValue(3);
    await listo(f);
    liberarVieja();
    await listo(f);
    expect(f.componentInstance.camas()).toEqual([{ id: 30, etiqueta: 'H9-C1' }]);
  });

  it('sin permiso para ver las camas (403) pasa a pedir el número de cama a mano', async () => {
    backend((p) => p.url.startsWith('/api/beds/availability') ? json({ mensaje: 'No tenés permiso' }, 403) : undefined);
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.controls.unitId.setValue(1);
    await listo(f);
    expect(f.componentInstance.camasALaMano()).toBe(true);
    expect(el(f).querySelector('input[formControlName=bedId]')).not.toBeNull();
  });

  it('otro error al pedir las camas (500 o sin conexión) se muestra como error y no pasa al modo a mano', async () => {
    let estado = 500;
    backend((p) => {
      if (!p.url.startsWith('/api/beds/availability')) return undefined;
      if (estado === 0) throw new TypeError('sin red');
      return json({ mensaje: 'No se pudieron cargar las camas' }, estado);
    });
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.controls.unitId.setValue(1);
    await listo(f);
    expect(f.componentInstance.camasALaMano()).toBe(false);
    expect(f.componentInstance.camas()).toEqual([]);
    expect(abrir.mock.calls.at(-1)![0]).toBe('No se pudieron cargar las camas');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    expect(el(f).querySelector('input[formControlName=bedId]')).toBeNull();

    estado = 0;
    abrir.mockClear();
    f.componentInstance.form.controls.unitId.setValue(null);
    f.componentInstance.form.controls.unitId.setValue(1);
    await listo(f);
    expect(f.componentInstance.camasALaMano()).toBe(false);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
  });

  it('un error al pedir las residencias que no es 403 se muestra como error y no pasa al modo a mano', async () => {
    backend((p) => p.url.startsWith('/api/business-units') ? json({ mensaje: 'No se pudieron cargar las residencias' }, 500) : undefined);
    const f = await pantalla();
    expect(f.componentInstance.camasALaMano()).toBe(false);
    expect(abrir.mock.calls.some((c: unknown[]) => c[0] === 'No se pudieron cargar las residencias' && (c[2] as { panelClass?: string } | undefined)?.panelClass === 'cartel-error')).toBe(true);
  });

  it('sin permiso para ver las residencias (403) pasa a pedir el número de cama a mano', async () => {
    backend((p) => p.url.startsWith('/api/business-units') ? json({ mensaje: 'No tenés permiso' }, 403) : undefined);
    const f = await pantalla();
    expect(f.componentInstance.camasALaMano()).toBe(true);
  });

  it('HU06a1/HU06a2: reserva, envía residente, cama y año (sin seña), muestra el cartel y recarga la lista', async () => {
    let creada = false;
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { creada = true; return json({ id: 9, mensaje: `Se reservó la cama H2-C4 para Residente Demo (${ANIO + 1})` }, 201); }
      if (p.url.startsWith('/api/reservations'))
        return json({ vacio: false, mensaje: null, reservas: creada ? [reserva1, { ...reserva1, id: 9, residente: 'Residente Demo' }] : [reserva1] });
      return undefined;
    });
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.setValue({ residentId: 3, unitId: 1, bedId: 7, reservationYear: ANIO + 1 });
    await f.componentInstance.guardar();
    await listo(f);
    const post = pedidos.find((p) => p.metodo === 'POST')!;
    expect(post.url).toBe('/api/reservations');
    expect(post.cuerpo).toEqual({ residentId: 3, bedId: 7, reservationYear: ANIO + 1 });
    expect(abrir.mock.calls.at(-1)![0]).toBe(`Se reservó la cama H2-C4 para Residente Demo (${ANIO + 1})`);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-ok');
    expect(el(f).querySelectorAll('tr.fila-reserva').length).toBe(2);
    expect(f.componentInstance.mostrandoAlta()).toBe(false);
  });

  it('muestra el error del backend junto al campo que señala (400 con errores por campo)', async () => {
    backend((p) => p.metodo === 'POST'
      ? json({ mensaje: 'No se puede reservar para un año pasado',
          errores: [{ campo: 'reservationYear', mensaje: 'No se puede reservar para un año pasado' }] }, 400)
      : undefined);
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.setValue({ residentId: 3, unitId: 1, bedId: 7, reservationYear: ANIO });
    await f.componentInstance.guardar();
    await listo(f);
    expect(campo(f, '[formControlName=reservationYear]').textContent).toContain('No se puede reservar para un año pasado');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
  });

  it('HU06a1 CA2: cama ya reservada (409): cartel rojo y el mensaje junto al campo Cama', async () => {
    const aviso = `Esa cama ya está reservada para ${ANIO + 1} (H2-C4)`;
    backend((p) => p.metodo === 'POST' ? json({ mensaje: aviso }, 409) : undefined);
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.setValue({ residentId: 3, unitId: 1, bedId: 7, reservationYear: ANIO + 1 });
    await f.componentInstance.guardar();
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe(aviso);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    expect(campo(f, '[formControlName=bedId]').textContent).toContain(aviso);
  });

  it('residente inexistente o inactivo (404): el mensaje queda junto al campo del residente', async () => {
    backend((p) => p.metodo === 'POST' ? json({ mensaje: 'El residente no existe o está inactivo' }, 404) : undefined);
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.setValue({ residentId: 99, unitId: 1, bedId: 7, reservationYear: ANIO });
    await f.componentInstance.guardar();
    await listo(f);
    expect(campo(f, '[formControlName=residentId]').textContent).toContain('El residente no existe o está inactivo');
  });

  it('el doble clic en Reservar envía un solo pedido y el botón queda deshabilitado mientras guarda', async () => {
    let liberar!: () => void;
    const pedidos = backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ id: 9, mensaje: 'Se reservó la cama H2-C4' }, 201)); })
      : undefined);
    const f = await pantalla();
    await abrirAlta(f);
    f.componentInstance.form.setValue({ residentId: 3, unitId: 1, bedId: 7, reservationYear: ANIO });
    const a = f.componentInstance.guardar();
    const b = f.componentInstance.guardar();
    f.detectChanges();
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    expect(boton(f, 'Reservar').disabled).toBe(true);
    liberar();
    await Promise.all([a, b]);
    await listo(f);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('no tiene campo de seña (bloqueada por la pregunta P1) y ninguna etiqueta dice "usuario" ni "contraseña"', async () => {
    backend();
    const f = await pantalla();
    await abrirAlta(f);
    const etiquetas = [...el(f).querySelectorAll('mat-label, [aria-label]')]
      .map((e) => (e.getAttribute('aria-label') ?? e.textContent ?? '').toLowerCase());
    expect(etiquetas.length).toBeGreaterThan(0);
    expect(etiquetas.some((t) => t.includes('seña'))).toBe(false);
    expect(etiquetas.some((t) => t.includes('usuario') || t.includes('contraseña'))).toBe(false);
  });

  it('con permiso solo "ver" en reservas muestra la lista pero "Nueva reserva" queda deshabilitado', async () => {
    TestBed.inject(AuthService).sesion.set({ ...BASE, modulos: [{ moduleCode: 'reservas', canView: true, canModify: false }] });
    backend();
    const f = await pantalla();
    expect(texto(f)).toContain('Residente Demo Reserva');
    expect(boton(f, 'Nueva reserva').disabled).toBe(true);
  });
});

describe('P-06 Reservas dentro de la aplicación', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  afterEach(() => vi.unstubAllGlobals());

  it('el Administrador ve la pantalla de reservas', async () => {
    backend();
    TestBed.inject(AuthService).sesion.set({ ...BASE, esAdministrador: true });
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/reservas');
    await listo(f);
    expect(texto(f)).toContain('Reservas de camas');
  });

  it('quien tiene "ver" en reservas ve la pantalla; quien no, no la ve ni pide reservas al backend', async () => {
    const pedidos = backend();
    const auth = TestBed.inject(AuthService);
    auth.sesion.set({ ...BASE, modulos: [{ moduleCode: 'caja', canView: true, canModify: true }] });
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/reservas');
    await listo(f);
    expect(texto(f)).not.toContain('Reservas de camas');
    expect(pedidos.some((p) => p.url.startsWith('/api/reservations'))).toBe(false);

    auth.sesion.set({ ...BASE, modulos: [{ moduleCode: 'reservas', canView: true, canModify: false }] });
    const g = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/reservas');
    await listo(g);
    expect(texto(g)).toContain('Reservas de camas');
  });
});
