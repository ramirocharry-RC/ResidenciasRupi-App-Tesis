import { Router } from '@angular/router';
import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { Habitaciones } from './habitaciones';

/** Pantalla Habitaciones y camas (HU14a gestionar habitaciones, HU14b consultar camas y disponibilidad). Datos inventados. */

interface Pedido { metodo: string; url: string; cuerpo: unknown; }
type Responder = (p: Pedido) => Response | Promise<Response> | undefined;

const SESION: Sesion = { usuario: 'admin_test', esAdministrador: true, modulos: [] };

const json = (cuerpo: unknown, status = 200) => new Response(JSON.stringify(cuerpo), { status });

const OCUPACION = {
  desde: '2026-12-01', hasta: '2026-12-31',
  residencias: [
    { id: 1, nombre: 'Residencia demo A', camas: 8, ocupadas: 6, porcentaje: 75 },
    { id: 2, nombre: 'Residencia demo vacía', camas: 0, ocupadas: 0, porcentaje: 0 },
  ],
};

const DISPONIBLE_A = {
  unidad: { id: 1, nombre: 'Residencia demo A' }, vacio: false, mensaje: null,
  resumen: [
    { genero: 'femenino', tipoHabitacion: 'doble', camas: 2, libres: 1, ocupadas: 1 },
    { genero: 'masculino', tipoHabitacion: 'cuádruple', camas: 4, libres: 2, ocupadas: 2 },
  ],
  habitaciones: [
    { id: 10, numero: 'H1', tipoHabitacion: 'doble', genero: 'femenino',
      camas: [{ id: 101, numero: 'C1', estado: 'ocupada' }, { id: 102, numero: 'C2', estado: 'libre' }] },
    { id: 11, numero: 'H2', tipoHabitacion: 'cuádruple', genero: 'masculino',
      camas: [{ id: 111, numero: 'C1', estado: 'ocupada' }, { id: 112, numero: 'C2', estado: 'ocupada' },
        { id: 113, numero: 'C3', estado: 'libre' }, { id: 114, numero: 'C4', estado: 'libre' }] },
  ],
};

const DISPONIBLE_VACIA = {
  unidad: { id: 2, nombre: 'Residencia demo vacía' }, vacio: true,
  mensaje: 'La residencia Residencia demo vacía no tiene camas cargadas', resumen: [], habitaciones: [],
};

/**
 * Simula el backend: guarda los pedidos. Las consultas (ocupación y disponibilidad) responden con los datos de
 * arriba salvo que `responder` devuelva otra respuesta.
 */
function backend(responder: Responder = () => undefined) {
  const pedidos: Pedido[] = [];
  vi.stubGlobal('fetch', (url: string, init?: RequestInit) => {
    const p = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(init.body as string) : undefined };
    pedidos.push(p);
    const propia = responder(p);
    if (propia) return Promise.resolve(propia);
    if (url.startsWith('/api/beds/occupancy')) return Promise.resolve(json(OCUPACION));
    if (url === '/api/beds/availability?unitId=2') return Promise.resolve(json(DISPONIBLE_VACIA));
    if (url.startsWith('/api/beds/availability')) return Promise.resolve(json(DISPONIBLE_A));
    return Promise.resolve(json({ mensaje: 'No encontrado' }, 404));
  });
  return pedidos;
}

/** Espera a que terminen los fetch simulados y refresca la pantalla. */
async function listo(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 8; i++) await new Promise((r) => setTimeout(r, 0));
  f.detectChanges();
  await f.whenStable();
}

const raiz = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const texto = (f: ComponentFixture<unknown>) => raiz(f).textContent ?? '';
const botones = (f: ComponentFixture<unknown>, rotulo: string) =>
  [...raiz(f).querySelectorAll('button')].filter((b) => b.textContent?.trim() === rotulo) as HTMLButtonElement[];
const boton = (f: ComponentFixture<unknown>, rotulo: string) => botones(f, rotulo)[0];
const campo = (f: ComponentFixture<unknown>, nombre: string) =>
  raiz(f).querySelector(`[formControlName=${nombre}]`)!.closest('mat-form-field')!;

describe('Pantalla Habitaciones y camas (HU14)', () => {
  let abrir: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    TestBed.inject(AuthService).sesion.set(SESION);
    abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });

  afterEach(() => vi.unstubAllGlobals());

  async function pantalla() {
    const f = TestBed.createComponent(Habitaciones);
    await listo(f);
    return f;
  }

  it('HU14b CA2: muestra el porcentaje de ocupación por residencia del período consultado', async () => {
    const pedidos = backend();
    const f = await pantalla();
    expect(pedidos[0].url).toMatch(/^\/api\/beds\/occupancy\?from=\d{4}-\d{2}-\d{2}&to=\d{4}-\d{2}-\d{2}$/);
    const filas = raiz(f).querySelectorAll('tr.fila-ocupacion');
    expect(filas.length).toBe(2);
    expect(filas[0].textContent).toContain('Residencia demo A');
    expect(filas[0].textContent).toContain('8');
    expect(filas[0].textContent).toContain('6');
    expect(filas[0].textContent).toContain('75');

    f.componentInstance.periodo.setValue({ desde: '2026-03-01', hasta: '2026-03-31' });
    await f.componentInstance.consultarOcupacion();
    expect(pedidos.at(-1)?.url).toBe('/api/beds/occupancy?from=2026-03-01&to=2026-03-31');
  });

  it('un 401 del servidor cierra la sesión y no muestra un cartel técnico', async () => {
    backend(() => json({ mensaje: 'Iniciá sesión para continuar' }, 401));
    await pantalla();
    expect(TestBed.inject(AuthService).sesion()).toBeNull();
    expect(abrir.mock.calls.at(-1)?.[0]).toBe('Tu sesión venció. Ingresá de nuevo.');
  });

  it('los pedidos llevan X-Rupi-Csrf y la cookie (sin Authorization)', async () => {
    const encabezados: Record<string, string>[] = [];
    vi.stubGlobal('fetch', (_u: string, init?: RequestInit) => { encabezados.push((init?.headers ?? {}) as Record<string, string>); return Promise.resolve(json(OCUPACION)); });
    await pantalla();
    expect(encabezados[0]['X-Rupi-Csrf']).toBe('1');
    expect(encabezados[0]['Authorization']).toBeUndefined();
  });

  it('valida el período: las dos fechas son obligatorias y desde no puede ser posterior a hasta', async () => {
    const pedidos = backend();
    const f = await pantalla();
    const antes = pedidos.length;
    f.componentInstance.periodo.setValue({ desde: '2026-04-01', hasta: '2026-03-01' });
    await listo(f);
    expect(f.componentInstance.periodo.invalid).toBe(true);
    expect(texto(f)).toContain('La fecha desde no puede ser posterior a la fecha hasta');
    expect(boton(f, 'Consultar').disabled).toBe(true);
    await f.componentInstance.consultarOcupacion();
    f.componentInstance.periodo.setValue({ desde: '', hasta: '2026-03-01' });
    expect(f.componentInstance.periodo.invalid).toBe(true);
    await f.componentInstance.consultarOcupacion();
    expect(pedidos.length).toBe(antes);
  });

  it('HU14b CA1: al elegir la residencia muestra camas por género y tipo de habitación, y cada cama libre u ocupada', async () => {
    const pedidos = backend();
    const f = await pantalla();
    // Elige sola la primera residencia de la lista.
    expect(pedidos.some((p) => p.url === '/api/beds/availability?unitId=1')).toBe(true);
    const resumen = raiz(f).querySelectorAll('tr.fila-resumen');
    expect(resumen.length).toBe(2);
    expect(resumen[0].textContent).toContain('femenino');
    expect(resumen[0].textContent).toContain('doble');
    expect(resumen[1].textContent).toContain('masculino');
    expect(resumen[1].textContent).toContain('cuádruple');
    const habitaciones = raiz(f).querySelectorAll('tr.fila-habitacion');
    expect(habitaciones.length).toBe(2);
    expect(habitaciones[0].textContent).toContain('H1');
    expect(habitaciones[0].querySelectorAll('.cama.ocupada').length).toBe(1);
    expect(habitaciones[0].querySelectorAll('.cama.libre').length).toBe(1);
    expect(habitaciones[1].querySelectorAll('.cama.ocupada').length).toBe(2);
    // Una cama ocupada no se ofrece para deshabilitar.
    expect(habitaciones[0].querySelector('.cama.ocupada button')).toBeNull();
    expect(habitaciones[0].querySelector('.cama.libre button')?.textContent?.trim()).toBe('Deshabilitar');
  });

  it('HU14b CA3: una residencia sin camas muestra el estado vacío', async () => {
    const pedidos = backend();
    const f = await pantalla();
    f.componentInstance.residencia.setValue(2);
    await listo(f);
    expect(pedidos.at(-1)?.url).toBe('/api/beds/availability?unitId=2');
    expect(texto(f)).toContain('La residencia Residencia demo vacía no tiene camas cargadas');
    expect(raiz(f).querySelectorAll('tr.fila-habitacion').length).toBe(0);
  });

  it('con todas las camas deshabilitadas muestra el estado vacío y las habitaciones, que se pueden editar (QA #31)', async () => {
    backend((p) => p.url === '/api/beds/availability?unitId=2' ? json({
      unidad: { id: 2, nombre: 'Residencia demo vacía' }, vacio: true,
      mensaje: 'La residencia Residencia demo vacía no tiene camas habilitadas', resumen: [],
      habitaciones: [{ id: 20, numero: 'H9', tipoHabitacion: 'individual', genero: null, camas: [] }],
    }) : undefined);
    const f = await pantalla();
    f.componentInstance.residencia.setValue(2);
    await listo(f);
    expect(texto(f)).toContain('no tiene camas habilitadas');
    expect(raiz(f).querySelectorAll('tr.fila-resumen').length).toBe(0);
    const filas = raiz(f).querySelectorAll('tr.fila-habitacion');
    expect(filas.length).toBe(1);
    expect(filas[0].textContent).toContain('H9');
    expect(filas[0].textContent).toContain('sin camas habilitadas');
    const editar = [...filas[0].querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Editar') as HTMLButtonElement;
    expect(editar.disabled).toBe(false);
    editar.click();
    await listo(f);
    expect(f.componentInstance.editando()?.id).toBe(20);
  });

  it('al cambiar rápido de residencia ignora la respuesta vieja que llega tarde (QA #31)', async () => {
    let soltar: (r: Response) => void = () => undefined;
    let demorar = false;
    backend((p) => {
      if (demorar && p.url === '/api/beds/availability?unitId=1') {
        demorar = false;
        return new Promise<Response>((r) => { soltar = r; });
      }
      return undefined;
    });
    const f = await pantalla();
    f.componentInstance.residencia.setValue(2);
    await listo(f);
    demorar = true;
    f.componentInstance.residencia.setValue(1); // la respuesta de la residencia 1 queda demorada
    await listo(f);
    f.componentInstance.residencia.setValue(2); // se elige otra antes de que llegue
    await listo(f);
    soltar(json(DISPONIBLE_A)); // llega tarde la de la residencia 1
    await listo(f);
    expect(f.componentInstance.disponibilidad()?.unidad.id).toBe(2);
    expect(texto(f)).toContain('no tiene camas cargadas');
    expect(raiz(f).querySelectorAll('tr.fila-habitacion').length).toBe(0);
  });

  it('HU14b CA4: sin permiso para ver (403) muestra el cartel rojo con el mensaje del backend', async () => {
    backend((p) => p.url.startsWith('/api/beds/occupancy') ? json({ mensaje: 'No tenés permiso para ver habitaciones' }, 403) : undefined);
    await pantalla();
    expect(abrir.mock.calls.at(-1)![0]).toBe('No tenés permiso para ver habitaciones');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
  });

  it('valida el formulario de habitación: número, tipo y cantidad de camas de 1 a 20', async () => {
    backend();
    const f = await pantalla();
    boton(f, 'Nueva habitación').click();
    await listo(f);
    const form = f.componentInstance.form;
    expect(form.invalid).toBe(true);
    expect(boton(f, 'Guardar').disabled).toBe(true);
    form.setValue({ number: '   ', roomType: 'doble', gender: '', bedCount: 2 });
    expect(form.controls.number.invalid).toBe(true);
    form.setValue({ number: 'H12345678901', roomType: 'doble', gender: '', bedCount: 2 });
    expect(form.controls.number.invalid).toBe(true);
    form.setValue({ number: 'H3', roomType: '', gender: '', bedCount: 2 });
    expect(form.controls.roomType.invalid).toBe(true);
    form.setValue({ number: 'H3', roomType: 'doble', gender: 'g'.repeat(16), bedCount: 2 });
    expect(form.controls.gender.invalid).toBe(true);
    form.setValue({ number: 'H3', roomType: 'doble', gender: '', bedCount: 0 });
    expect(form.controls.bedCount.invalid).toBe(true);
    form.setValue({ number: 'H3', roomType: 'doble', gender: '', bedCount: 21 });
    expect(form.controls.bedCount.invalid).toBe(true);
    form.setValue({ number: 'H3', roomType: 'doble', gender: '', bedCount: 1.5 });
    expect(form.controls.bedCount.invalid).toBe(true);
    form.setValue({ number: 'H3', roomType: 'doble', gender: '', bedCount: 2 });
    expect(form.valid).toBe(true);
    await listo(f);
    expect(boton(f, 'Guardar').disabled).toBe(false);
  });

  it('HU14a CA1 y CA4: crea la habitación, muestra el cartel con el mensaje del backend y recarga las camas', async () => {
    let creada = false;
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { creada = true; return json({ id: 12, mensaje: 'Se creó la habitación H3 con 2 camas' }, 201); }
      if (p.url === '/api/beds/availability?unitId=1' && creada) {
        return json({ ...DISPONIBLE_A, habitaciones: [...DISPONIBLE_A.habitaciones,
          { id: 12, numero: 'H3', tipoHabitacion: 'doble', genero: null,
            camas: [{ id: 121, numero: 'C1', estado: 'libre' }, { id: 122, numero: 'C2', estado: 'libre' }] }] });
      }
      return undefined;
    });
    const f = await pantalla();
    boton(f, 'Nueva habitación').click();
    await listo(f);
    f.componentInstance.form.setValue({ number: 'H3', roomType: 'doble', gender: '', bedCount: 2 });
    await f.componentInstance.guardar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')).toMatchObject({
      url: '/api/rooms', cuerpo: { businessUnitId: 1, number: 'H3', roomType: 'doble', gender: null, bedCount: 2 } });
    expect(abrir.mock.calls.at(-1)![0]).toBe('Se creó la habitación H3 con 2 camas');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-ok');
    expect(raiz(f).querySelectorAll('tr.fila-habitacion').length).toBe(3);
    expect(f.componentInstance.mostrandoForm()).toBe(false);
  });

  it('muestra el error del backend junto al campo que señala (400 con errores por campo)', async () => {
    backend((p) => p.metodo === 'POST'
      ? json({ mensaje: 'La cantidad de camas va de 1 a 20',
          errores: [{ campo: 'bedCount', mensaje: 'La cantidad de camas va de 1 a 20' }] }, 400)
      : undefined);
    const f = await pantalla();
    boton(f, 'Nueva habitación').click();
    await listo(f);
    f.componentInstance.form.setValue({ number: 'H3', roomType: 'doble', gender: '', bedCount: 2 });
    await f.componentInstance.guardar();
    await listo(f);
    expect(campo(f, 'bedCount').textContent).toContain('La cantidad de camas va de 1 a 20');
    expect(abrir.mock.calls.at(-1)![0]).toBe('La cantidad de camas va de 1 a 20');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
  });

  it('número repetido (409): cartel rojo y el error junto al campo Número', async () => {
    backend((p) => p.metodo === 'POST' ? json({ mensaje: 'Ya existe la habitación h1 en esa residencia' }, 409) : undefined);
    const f = await pantalla();
    boton(f, 'Nueva habitación').click();
    await listo(f);
    f.componentInstance.form.setValue({ number: 'h1', roomType: 'doble', gender: '', bedCount: 2 });
    await f.componentInstance.guardar();
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe('Ya existe la habitación h1 en esa residencia');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    expect(campo(f, 'number').textContent).toContain('Ya existe la habitación h1');
  });

  it('HU14a CA2 y CA6: Editar carga la habitación, avisa qué camas se deshabilitan y envía la nueva cantidad', async () => {
    const pedidos = backend((p) => p.metodo === 'PUT'
      ? json({ id: 11, mensaje: 'Se modificó la habitación H2; se deshabilitó la cama C4 (conserva su historial)' })
      : undefined);
    const f = await pantalla();
    botones(f, 'Editar')[1].click();
    await listo(f);
    const form = f.componentInstance.form;
    expect(form.getRawValue()).toEqual({ number: 'H2', roomType: 'cuádruple', gender: 'masculino', bedCount: 4 });
    form.patchValue({ roomType: 'triple', bedCount: 3 });
    await listo(f);
    expect(texto(f)).toContain('Se deshabilita la última cama (C4)');
    await f.componentInstance.guardar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'PUT')).toMatchObject({
      url: '/api/rooms/11', cuerpo: { number: 'H2', roomType: 'triple', gender: 'masculino', bedCount: 3 } });
    expect(abrir.mock.calls.at(-1)![0]).toBe('Se modificó la habitación H2; se deshabilitó la cama C4 (conserva su historial)');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-ok');
  });

  it('HU14a CA5: quitar una cama ocupada se rechaza con el mensaje del backend junto a la cantidad de camas', async () => {
    const aviso = 'Esa cama está ocupada (C2): no se puede quitar de la habitación H1';
    backend((p) => p.metodo === 'PUT' ? json({ mensaje: aviso }, 409) : undefined);
    const f = await pantalla();
    botones(f, 'Editar')[0].click();
    await listo(f);
    f.componentInstance.form.patchValue({ bedCount: 1 });
    await f.componentInstance.guardar();
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe(aviso);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    expect(campo(f, 'bedCount').textContent).toContain('Esa cama está ocupada');
    expect(f.componentInstance.mostrandoForm()).toBe(true);
  });

  it('el doble clic en Guardar envía un solo pedido y el botón queda deshabilitado mientras guarda', async () => {
    let liberar!: () => void;
    const pedidos = backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ id: 12, mensaje: 'Se creó la habitación H3 con 2 camas' }, 201)); })
      : undefined);
    const f = await pantalla();
    boton(f, 'Nueva habitación').click();
    await listo(f);
    f.componentInstance.form.setValue({ number: 'H3', roomType: 'doble', gender: '', bedCount: 2 });
    const a = f.componentInstance.guardar();
    const b = f.componentInstance.guardar();
    f.detectChanges();
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    expect(boton(f, 'Guardar').disabled).toBe(true);
    liberar();
    await Promise.all([a, b]);
    await listo(f);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('Deshabilitar una cama pide confirmación; Cancelar no envía nada', async () => {
    const pedidos = backend();
    const f = await pantalla();
    boton(f, 'Deshabilitar').click();
    await listo(f);
    expect(texto(f)).toContain('¿Deshabilitar la cama C2 de la habitación H1?');
    expect(texto(f)).toContain('No se borra');
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
    boton(f, 'Cancelar').click();
    await listo(f);
    expect(texto(f)).not.toContain('¿Deshabilitar la cama');
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
  });

  it('al confirmar deshabilita la cama, muestra el cartel verde y recarga las camas', async () => {
    const pedidos = backend((p) => p.metodo === 'POST'
      ? json({ id: 102, mensaje: 'Se deshabilitó la cama C2 de la habitación H1 (conserva su historial)' })
      : undefined);
    const f = await pantalla();
    boton(f, 'Deshabilitar').click();
    await listo(f);
    const consultas = pedidos.filter((p) => p.url.startsWith('/api/beds/availability')).length;
    await f.componentInstance.confirmarDeshabilitar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')?.url).toBe('/api/beds/102/deactivate');
    expect(abrir.mock.calls.at(-1)![0]).toBe('Se deshabilitó la cama C2 de la habitación H1 (conserva su historial)');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-ok');
    expect(pedidos.filter((p) => p.url.startsWith('/api/beds/availability')).length).toBe(consultas + 1);
    expect(texto(f)).not.toContain('¿Deshabilitar la cama');
  });

  it('HU14a CA3: si la cama quedó ocupada (409) muestra el mensaje del backend y lo deja en pantalla', async () => {
    const aviso = 'Esa cama está ocupada (C2): no se puede deshabilitar';
    backend((p) => p.metodo === 'POST' ? json({ mensaje: aviso }, 409) : undefined);
    const f = await pantalla();
    boton(f, 'Deshabilitar').click();
    await listo(f);
    await f.componentInstance.confirmarDeshabilitar();
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe(aviso);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    expect(texto(f)).toContain(aviso);
  });

  it('el doble clic en confirmar Deshabilitar envía un solo pedido', async () => {
    let liberar!: () => void;
    const pedidos = backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ mensaje: 'Se deshabilitó la cama C2 de la habitación H1' })); })
      : undefined);
    const f = await pantalla();
    boton(f, 'Deshabilitar').click();
    await listo(f);
    const a = f.componentInstance.confirmarDeshabilitar();
    const b = f.componentInstance.confirmarDeshabilitar();
    f.detectChanges();
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    liberar();
    await Promise.all([a, b]);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('con permiso solo "ver" muestra las camas pero los botones de modificar quedan deshabilitados', async () => {
    TestBed.inject(AuthService).sesion.set({ ...SESION, esAdministrador: false,
      modulos: [{ moduleCode: 'habitaciones', canView: true, canModify: false }] });
    backend();
    const f = await pantalla();
    expect(raiz(f).querySelectorAll('tr.fila-habitacion').length).toBe(2);
    expect(boton(f, 'Nueva habitación').disabled).toBe(true);
    expect(botones(f, 'Editar').every((b) => b.disabled)).toBe(true);
    expect(botones(f, 'Deshabilitar').every((b) => b.disabled)).toBe(true);
  });
});

describe('Habitaciones y camas dentro de la aplicación', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  afterEach(() => vi.unstubAllGlobals());

  it('el Administrador ve la pantalla de habitaciones y camas', async () => {
    backend();
    TestBed.inject(AuthService).sesion.set(SESION);
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/habitaciones');
    await listo(f);
    expect(texto(f)).toContain('Habitaciones y camas');
  });

  it('quien tiene "ver" en habitaciones ve la pantalla; quien no, no la ve ni la pide al backend', async () => {
    const pedidos = backend((p) => p.url.startsWith('/api/business-units') ? json([]) : undefined);
    const auth = TestBed.inject(AuthService);
    auth.sesion.set({ ...SESION, esAdministrador: false, modulos: [{ moduleCode: 'caja', canView: true, canModify: true }] });
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/habitaciones');
    await listo(f);
    expect(texto(f)).not.toContain('Habitaciones y camas');
    expect(pedidos.some((p) => p.url.startsWith('/api/beds'))).toBe(false);

    auth.sesion.set({ ...SESION, esAdministrador: false, modulos: [{ moduleCode: 'habitaciones', canView: true, canModify: false }] });
    const g = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/habitaciones');
    await listo(g);
    expect(texto(g)).toContain('Habitaciones y camas');
  });
});
