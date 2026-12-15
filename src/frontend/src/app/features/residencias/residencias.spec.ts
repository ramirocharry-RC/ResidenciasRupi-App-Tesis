import { Router } from '@angular/router';
import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { Residencias } from './residencias';

/** Pantalla P-10 Residencias (HU12a crear unidad de negocio, HU12b inactivar residencia). Datos inventados. */

interface Pedido { metodo: string; url: string; cuerpo: unknown; }
type Responder = (p: Pedido) => Response | Promise<Response>;

const ADMIN: Sesion = { usuario: 'admin_test', esAdministrador: false, modulos: [] };
const activa1 = { id: 1, name: 'Residencia demo 1', unitType: 'residencia', isActive: true };
const kiosco = { id: 2, name: 'Kiosco demo', unitType: 'kiosco', isActive: true };
const cerrada = { id: 3, name: 'Residencia demo cerrada', unitType: 'residencia', isActive: false };

const json = (cuerpo: unknown, status = 200) => new Response(JSON.stringify(cuerpo), { status });
const lista = (items: unknown[]) => json({ items, total: items.length, pagina: 1, tamano: 20 });

/** Simula el backend: guarda los pedidos y responde según la función dada (por defecto, la lista de activas). */
function backend(responder: Responder = () => json({ items: [activa1, kiosco], total: 2, pagina: 1, tamano: 20 })) {
  const pedidos: Pedido[] = [];
  vi.stubGlobal('fetch', (url: string, init?: RequestInit) => {
    const p = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(init.body as string) : undefined };
    pedidos.push(p);
    return Promise.resolve(responder(p));
  });
  return pedidos;
}

/** Espera a que terminen los fetch simulados y refresca la pantalla. */
async function listo(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 5; i++) await new Promise((r) => setTimeout(r, 0));
  f.detectChanges();
  await f.whenStable();
}

const texto = (f: ComponentFixture<unknown>) => (f.nativeElement as HTMLElement).textContent ?? '';
const boton = (f: ComponentFixture<unknown>, rotulo: string) =>
  [...(f.nativeElement as HTMLElement).querySelectorAll('button')].find((b) => b.textContent?.trim() === rotulo) as HTMLButtonElement;
const botones = (f: ComponentFixture<unknown>, rotulo: string) =>
  [...(f.nativeElement as HTMLElement).querySelectorAll('button')].filter((b) => b.textContent?.trim() === rotulo) as HTMLButtonElement[];

describe('Pantalla P-10 Residencias (HU12)', () => {
  let abrir: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    TestBed.inject(AuthService).sesion.set({ ...ADMIN, esAdministrador: true });
    abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });

  afterEach(() => vi.unstubAllGlobals());

  async function pantalla() {
    const f = TestBed.createComponent(Residencias);
    await listo(f);
    return f;
  }

  it('muestra la lista de residencias y kioscos activos con nombre, tipo y estado', async () => {
    const pedidos = backend();
    const f = await pantalla();
    expect(pedidos[0]).toMatchObject({ metodo: 'GET' });
    expect(pedidos[0].url).toContain('pagina=1');
    const filas = (f.nativeElement as HTMLElement).querySelectorAll('tr.fila-unidad');
    expect(filas.length).toBe(2);
    expect(filas[0].textContent).toContain('Residencia demo 1');
    expect(filas[0].textContent).toContain('residencia');
    expect(filas[0].textContent).toContain('activa');
    expect(filas[1].textContent).toContain('Kiosco demo');
    expect(filas[1].textContent).toContain('kiosco');
  });

  it('con más de 20 unidades muestra la página y "Siguiente" pide la página 2 al servidor', async () => {
    const pedidos = backend((p) => json({ items: [activa1], total: 45, pagina: p.url.includes('pagina=2') ? 2 : 1, tamano: 20 }));
    const f = await pantalla();
    expect(texto(f)).toContain('Página 1 de 3');
    expect(boton(f, 'Anterior').disabled).toBe(true);
    boton(f, 'Siguiente').click();
    await listo(f);
    expect(pedidos.at(-1)?.url).toContain('pagina=2');
    expect(texto(f)).toContain('Página 2 de 3');
  });

  it('el buscador pide buscar= al servidor desde la página 1', async () => {
    const pedidos = backend();
    const f = await pantalla();
    f.componentInstance.buscar.setValue('demo');
    await new Promise((r) => setTimeout(r, 400));
    await listo(f);
    expect(pedidos.at(-1)?.url).toContain('buscar=demo');
    expect(pedidos.at(-1)?.url).toContain('pagina=1');
  });

  it('con "Ver inactivas" pide también las inactivas y las muestra sin botón Inactivar', async () => {
    const pedidos = backend((p) => lista(p.url.includes('incluirInactivas=true') ? [activa1, cerrada] : [activa1]));
    const f = await pantalla();
    expect(texto(f)).not.toContain('Residencia demo cerrada');
    f.componentInstance.verInactivas.setValue(true);
    await listo(f);
    expect(pedidos.at(-1)?.url).toContain('incluirInactivas=true');
    const filas = (f.nativeElement as HTMLElement).querySelectorAll('tr.fila-unidad');
    expect(filas.length).toBe(2);
    expect(filas[1].textContent).toContain('Residencia demo cerrada');
    expect(filas[1].textContent).toContain('inactiva');
    expect(filas[1].querySelector('button')).toBeNull();
    expect(botones(f, 'Inactivar').length).toBe(1);
  });

  it('valida el formulario de alta: nombre obligatorio (no solo espacios, hasta 100) y tipo residencia o kiosco', async () => {
    backend();
    const f = await pantalla();
    boton(f, 'Nueva residencia').click();
    await listo(f);
    const form = f.componentInstance.form;
    expect(form.invalid).toBe(true);
    expect(boton(f, 'Guardar').disabled).toBe(true);
    form.setValue({ name: '   ', unitType: 'residencia' });
    expect(form.controls.name.invalid).toBe(true);
    form.setValue({ name: 'a'.repeat(101), unitType: 'residencia' });
    expect(form.controls.name.invalid).toBe(true);
    form.setValue({ name: 'Residencia demo 1', unitType: 'hotel' });
    expect(form.controls.unitType.invalid).toBe(true);
    form.setValue({ name: 'Residencia demo 1', unitType: 'kiosco' });
    expect(form.valid).toBe(true);
    await listo(f);
    expect(boton(f, 'Guardar').disabled).toBe(false);
  });

  it('crea la unidad, muestra el cartel con el mensaje del backend y recarga la lista', async () => {
    let creada = false;
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { creada = true; return json({ id: 9, mensaje: 'Se creó la residencia Residencia demo 2' }, 201); }
      return lista(creada ? [activa1, kiosco, { id: 9, name: 'Residencia demo 2', unitType: 'residencia', isActive: true }] : [activa1, kiosco]);
    });
    const f = await pantalla();
    boton(f, 'Nueva residencia').click();
    await listo(f);
    f.componentInstance.form.setValue({ name: 'Residencia demo 2', unitType: 'residencia' });
    await f.componentInstance.guardar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')).toMatchObject({
      url: '/api/business-units', cuerpo: { name: 'Residencia demo 2', unitType: 'residencia' } });
    const cartel = abrir.mock.calls.at(-1)!;
    expect(cartel[0]).toBe('Se creó la residencia Residencia demo 2');
    expect(cartel[2]?.panelClass).toBe('cartel-ok');
    expect(texto(f)).toContain('Residencia demo 2');
  });

  it('muestra el error del backend junto al campo que señala (400 con errores por campo)', async () => {
    backend((p) => p.metodo === 'POST'
      ? json({ mensaje: 'El tipo debe ser residencia o kiosco',
          errores: [{ campo: 'unitType', mensaje: 'El tipo debe ser residencia o kiosco' }] }, 400)
      : lista([activa1]));
    const f = await pantalla();
    boton(f, 'Nueva residencia').click();
    await listo(f);
    f.componentInstance.form.setValue({ name: 'Residencia demo 2', unitType: 'kiosco' });
    await f.componentInstance.guardar();
    await listo(f);
    const campoTipo = (f.nativeElement as HTMLElement).querySelector('mat-select[formControlName=unitType]')!.closest('mat-form-field')!;
    expect(campoTipo.textContent).toContain('El tipo debe ser residencia o kiosco');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
  });

  it('nombre repetido (409): cartel rojo con el mensaje y el error junto al campo Nombre', async () => {
    backend((p) => p.metodo === 'POST' ? json({ mensaje: 'La residencia o kiosco Residencia demo 1 ya existe' }, 409) : lista([activa1]));
    const f = await pantalla();
    boton(f, 'Nueva residencia').click();
    await listo(f);
    f.componentInstance.form.setValue({ name: 'residencia demo 1', unitType: 'residencia' });
    await f.componentInstance.guardar();
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe('La residencia o kiosco Residencia demo 1 ya existe');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    const campoNombre = (f.nativeElement as HTMLElement).querySelector('input[formControlName=name]')!.closest('mat-form-field')!;
    expect(campoNombre.textContent).toContain('ya existe');
  });

  it('el doble clic en Guardar envía un solo pedido y el botón queda deshabilitado mientras guarda', async () => {
    let liberar!: () => void;
    const pedidos = backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ id: 9, mensaje: 'Se creó el kiosco Kiosco 2' }, 201)); })
      : lista([activa1]));
    const f = await pantalla();
    boton(f, 'Nueva residencia').click();
    await listo(f);
    f.componentInstance.form.setValue({ name: 'Kiosco 2', unitType: 'kiosco' });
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

  it('Inactivar pide confirmación; Cancelar no envía nada', async () => {
    const pedidos = backend();
    const f = await pantalla();
    boton(f, 'Inactivar').click();
    await listo(f);
    expect(texto(f)).toContain('¿Inactivar Residencia demo 1?');
    expect(texto(f)).toContain('No se borra nada');
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
    boton(f, 'Cancelar').click();
    await listo(f);
    expect(texto(f)).not.toContain('¿Inactivar Residencia demo 1?');
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
  });

  it('al confirmar inactiva, muestra el cartel verde con el mensaje del backend y la quita de la lista de activas', async () => {
    let inactivada = false;
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { inactivada = true; return json({ mensaje: 'Se inactivó la residencia Residencia demo 1' }); }
      return lista(inactivada ? [kiosco] : [activa1, kiosco]);
    });
    const f = await pantalla();
    boton(f, 'Inactivar').click();
    await listo(f);
    await f.componentInstance.confirmarInactivar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')?.url).toBe('/api/business-units/1/deactivate');
    expect(abrir.mock.calls.at(-1)![0]).toBe('Se inactivó la residencia Residencia demo 1');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-ok');
    expect(texto(f)).not.toContain('Residencia demo 1');
    expect(texto(f)).not.toContain('¿Inactivar');
  });

  it('con residentes activos (409) muestra el mensaje del backend y la residencia sigue activa', async () => {
    const aviso = 'La residencia Residencia demo 1 tiene 2 residentes activos: no se puede inactivar';
    backend((p) => p.metodo === 'POST' ? json({ mensaje: aviso, residentesActivos: 2 }, 409) : lista([activa1, kiosco]));
    const f = await pantalla();
    boton(f, 'Inactivar').click();
    await listo(f);
    await f.componentInstance.confirmarInactivar();
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe(aviso);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    // El cartel es efímero: el aviso queda además en la pantalla.
    expect(texto(f)).toContain(aviso);
    const fila = (f.nativeElement as HTMLElement).querySelector('tr.fila-unidad')!;
    expect(fila.textContent).toContain('Residencia demo 1');
    expect(fila.textContent).toContain('activa');
  });

  it('si otra sesión ya la inactivó (409 "ya está inactiva") muestra el mensaje y recarga la lista', async () => {
    const aviso = 'La residencia Residencia demo 1 ya está inactiva';
    let posts = 0;
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { posts++; return json({ mensaje: aviso }, 409); }
      // Antes del POST la pantalla tenía la lista vieja; después, el backend ya no la cuenta entre las activas.
      return lista(posts > 0 ? [kiosco] : [activa1, kiosco]);
    });
    const f = await pantalla();
    boton(f, 'Inactivar').click();
    await listo(f);
    await f.componentInstance.confirmarInactivar();
    await listo(f);
    const post = pedidos.findIndex((p) => p.metodo === 'POST');
    expect(pedidos.slice(post + 1).some((p) => p.metodo === 'GET')).toBe(true);
    expect(abrir.mock.calls.at(-1)![0]).toBe(aviso);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    expect(texto(f)).toContain(aviso);
    const filas = [...(f.nativeElement as HTMLElement).querySelectorAll('tr.fila-unidad')];
    expect(filas.some((fila) => fila.textContent?.includes('Residencia demo 1'))).toBe(false);
  });

  it('el doble clic en confirmar Inactivar envía un solo pedido', async () => {
    let liberar!: () => void;
    const pedidos = backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ mensaje: 'Se inactivó la residencia Residencia demo 1' })); })
      : lista([activa1]));
    const f = await pantalla();
    boton(f, 'Inactivar').click();
    await listo(f);
    const a = f.componentInstance.confirmarInactivar();
    const b = f.componentInstance.confirmarInactivar();
    f.detectChanges();
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    liberar();
    await Promise.all([a, b]);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('con permiso solo "ver" muestra la lista pero los botones de modificar quedan deshabilitados', async () => {
    TestBed.inject(AuthService).sesion.set({ ...ADMIN, modulos: [{ moduleCode: 'residencias', canView: true, canModify: false }] });
    backend();
    const f = await pantalla();
    expect(texto(f)).toContain('Residencia demo 1');
    expect(boton(f, 'Nueva residencia').disabled).toBe(true);
    expect(botones(f, 'Inactivar').every((b) => b.disabled)).toBe(true);
  });
});

describe('P-10 Residencias dentro de la aplicación', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  afterEach(() => vi.unstubAllGlobals());

  it('el Administrador ve la pantalla de residencias', async () => {
    backend();
    TestBed.inject(AuthService).sesion.set({ ...ADMIN, esAdministrador: true });
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/residencias');
    await listo(f);
    expect(texto(f)).toContain('Residencias y unidades de negocio');
  });

  it('quien tiene "ver" en residencias ve la pantalla; quien no, no la ve ni la pide al backend', async () => {
    const pedidos = backend();
    const auth = TestBed.inject(AuthService);
    auth.sesion.set({ ...ADMIN, modulos: [{ moduleCode: 'empleados', canView: true, canModify: true }] });
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/residencias');
    await listo(f);
    expect(texto(f)).not.toContain('Residencias y unidades de negocio');
    expect(pedidos.some((p) => p.url.startsWith('/api/business-units'))).toBe(false);

    auth.sesion.set({ ...ADMIN, modulos: [{ moduleCode: 'residencias', canView: true, canModify: false }] });
    const g = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/residencias');
    await listo(g);
    expect(texto(g)).toContain('Residencias y unidades de negocio');
  });
});
