import { Router } from '@angular/router';
import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { Impuestos } from './impuestos';

/**
 * Pantalla Impuestos y servicios (HU09a alta y quitar, HU09b carga de período, HU09d "Para pagar" y cuenta corriente).
 * HU09c (registrar pago) no está incluida. Datos inventados.
 */

interface Pedido { metodo: string; url: string; cuerpo: unknown; }
type Responder = (p: Pedido) => Response | Promise<Response> | undefined;

const SIN_PERMISOS: Sesion = { usuario: 'admin_test', esAdministrador: false, modulos: [] };
const unidad1 = { id: 1, name: 'Residencia demo 1', unitType: 'residencia', isActive: true };
const luz = { id: 10, businessUnitId: 1, businessUnitName: 'Residencia demo 1', name: 'Luz', serviceType: 'servicio', isActive: true };
const tasa = { id: 11, businessUnitId: 1, businessUnitName: 'Residencia demo 1', name: 'Tasa municipal demo', serviceType: 'impuesto', isActive: true };
const cargoLuz = { id: 100, taxServiceId: 10, name: 'Luz', serviceType: 'servicio', businessUnitId: 1,
  businessUnitName: 'Residencia demo 1', period: '2027-03-01', dueDate: '2027-03-20', amount: 120 };
const cargoTasa = { id: 101, taxServiceId: 11, name: 'Tasa municipal demo', serviceType: 'impuesto', businessUnitId: 1,
  businessUnitName: 'Residencia demo 1', period: '2027-04-01', dueDate: '2027-04-10', amount: 60 };

const json = (cuerpo: unknown, status = 200) => new Response(JSON.stringify(cuerpo), { status });
const lista = (items: unknown[]) => json({ items, total: items.length, pagina: 1, tamano: 100 });

/** Respuestas por defecto de las consultas (lista, Para pagar, unidades). */
function consultas(p: Pedido): Response {
  if (p.url.startsWith('/api/charges/to-pay')) return lista([cargoLuz, cargoTasa]);
  if (p.url.startsWith('/api/business-units')) return lista([unidad1]);
  return lista([luz, tasa]);
}

/** Simula el backend: guarda los pedidos y responde con la función dada o, si no responde, con las consultas. */
function backend(responder: Responder = () => undefined) {
  const pedidos: Pedido[] = [];
  vi.stubGlobal('fetch', (url: string, init?: RequestInit) => {
    const p = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(init.body as string) : undefined };
    pedidos.push(p);
    return Promise.resolve(responder(p) ?? consultas(p));
  });
  return pedidos;
}

async function listo(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 6; i++) await new Promise((r) => setTimeout(r, 0));
  f.detectChanges();
  await f.whenStable();
}

const raiz = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const texto = (f: ComponentFixture<unknown>) => raiz(f).textContent ?? '';
const botones = (f: ComponentFixture<unknown>, rotulo: string) =>
  [...raiz(f).querySelectorAll('button')].filter((b) => b.textContent?.trim() === rotulo) as HTMLButtonElement[];
const boton = (f: ComponentFixture<unknown>, rotulo: string) => botones(f, rotulo)[0];
const campo = (f: ComponentFixture<unknown>, selector: string) => raiz(f).querySelector(selector)!.closest('mat-form-field')!;

describe('Pantalla Impuestos y servicios (HU09a, HU09b, HU09d)', () => {
  let abrir: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    TestBed.inject(AuthService).sesion.set({ ...SIN_PERMISOS, esAdministrador: true });
    abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });

  afterEach(() => vi.unstubAllGlobals());

  async function pantalla() {
    const f = TestBed.createComponent(Impuestos);
    await listo(f);
    return f;
  }

  const cartel = () => abrir.mock.calls.at(-1)!;

  it('un 401 del servidor cierra la sesión y no deja un cartel técnico', async () => {
    backend(() => json({ mensaje: 'Iniciá sesión para continuar' }, 401));
    await pantalla();
    expect(TestBed.inject(AuthService).sesion()).toBeNull();
  });

  it('HU09d CA1: muestra "Para pagar" en el orden del backend (por vencimiento) con vence, ítem, residencia, período e importe', async () => {
    const pedidos = backend();
    const f = await pantalla();
    expect(pedidos.some((p) => p.metodo === 'GET' && p.url.startsWith('/api/charges/to-pay?'))).toBe(true);
    const filas = raiz(f).querySelectorAll('tr.fila-pagar');
    expect(filas.length).toBe(2);
    expect(filas[0].textContent).toContain('20/03/2027');
    expect(filas[0].textContent).toContain('Luz');
    expect(filas[0].textContent).toContain('Residencia demo 1');
    expect(filas[0].textContent).toContain('03/2027');
    expect(filas[0].textContent).toContain('120,00');
    expect(filas[1].textContent).toContain('10/04/2027');
    expect(filas[1].textContent).toContain('Tasa municipal demo');
  });

  it('HU09c: cada fila de "Para pagar" tiene un enlace «Pagar» a la pantalla de pago de su cargo', async () => {
    backend();
    const f = await pantalla();
    const enlaces = [...raiz(f).querySelectorAll('tr.fila-pagar a')].filter((a) => a.textContent?.trim() === 'Pagar');
    expect(enlaces.map((a) => a.getAttribute('href'))).toEqual(['/impuestos/pagar/100', '/impuestos/pagar/101']);
  });

  it('HU09c: quien solo puede ver impuestos no ve el enlace «Pagar»', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'lector', esAdministrador: false,
      modulos: [{ moduleCode: 'impuestos', canView: true, canModify: false }] as Sesion['modulos'] });
    backend();
    const f = await pantalla();
    expect(raiz(f).querySelectorAll('tr.fila-pagar').length).toBe(2);
    expect([...raiz(f).querySelectorAll('tr.fila-pagar a')].some((a) => a.textContent?.trim() === 'Pagar')).toBe(false);
  });

  it('HU09d: si falla la carga de "Para pagar" muestra el error y no "No hay nada para pagar"', async () => {
    backend((p) => p.url.startsWith('/api/charges/to-pay?') ? json({ mensaje: 'Error del servidor demo' }, 500) : undefined);
    const f = await pantalla();
    expect(texto(f)).not.toContain('No hay nada para pagar');
    expect(raiz(f).querySelector('.error-pagar')?.textContent).toContain('Error del servidor demo');
    expect(raiz(f).querySelectorAll('tr.fila-servicio').length).toBe(2);
  });

  it('HU09d: sin conexión al pedir "Para pagar" muestra el aviso de conexión en lugar de la lista vacía', async () => {
    backend((p) => p.url.startsWith('/api/charges/to-pay?') ? Promise.reject(new TypeError('Failed to fetch')) : undefined);
    const f = await pantalla();
    expect(texto(f)).not.toContain('No hay nada para pagar');
    expect(raiz(f).querySelector('.error-pagar')?.textContent).toContain('No se pudo conectar con el servidor');
  });

  it('HU09d: con "Para pagar" vacío (sin error) muestra "No hay nada para pagar"', async () => {
    backend((p) => p.url.startsWith('/api/charges/to-pay?') ? lista([]) : undefined);
    const f = await pantalla();
    expect(texto(f)).toContain('No hay nada para pagar');
    expect(raiz(f).querySelector('.error-pagar')).toBeNull();
  });

  it('HU09a: muestra la lista de impuestos y servicios con nombre, tipo y residencia', async () => {
    const pedidos = backend();
    const f = await pantalla();
    expect(pedidos.some((p) => p.metodo === 'GET' && p.url.startsWith('/api/tax-services?'))).toBe(true);
    const filas = raiz(f).querySelectorAll('tr.fila-servicio');
    expect(filas.length).toBe(2);
    expect(filas[0].textContent).toContain('Luz');
    expect(filas[0].textContent).toContain('servicio');
    expect(filas[0].textContent).toContain('Residencia demo 1');
    expect(filas[1].textContent).toContain('impuesto');
  });

  it('HU09a: valida el formulario de alta (residencia, nombre no vacío hasta 100, tipo impuesto o servicio)', async () => {
    backend();
    const f = await pantalla();
    boton(f, 'Nuevo impuesto o servicio').click();
    await listo(f);
    const form = f.componentInstance.formAlta;
    expect(form.invalid).toBe(true);
    expect(boton(f, 'Agregar').disabled).toBe(true);
    form.setValue({ businessUnitId: 1, name: '   ', serviceType: 'servicio' });
    expect(form.controls.name.invalid).toBe(true);
    form.setValue({ businessUnitId: 1, name: 'a'.repeat(101), serviceType: 'servicio' });
    expect(form.controls.name.invalid).toBe(true);
    form.setValue({ businessUnitId: null, name: 'Gas', serviceType: 'servicio' });
    expect(form.controls.businessUnitId.invalid).toBe(true);
    form.setValue({ businessUnitId: 1, name: 'Gas', serviceType: 'otro' });
    expect(form.controls.serviceType.invalid).toBe(true);
    form.setValue({ businessUnitId: 1, name: 'Gas', serviceType: 'servicio' });
    expect(form.valid).toBe(true);
    await listo(f);
    expect(boton(f, 'Agregar').disabled).toBe(false);
  });

  it('HU09a CA1 y CA4: agrega, muestra el cartel verde con el mensaje del backend y recarga la lista', async () => {
    let agregado = false;
    const gas = { ...luz, id: 12, name: 'Gas' };
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { agregado = true; return json({ id: 12, mensaje: 'Se agregó el servicio Gas en Residencia demo 1' }, 201); }
      if (p.url.startsWith('/api/tax-services')) return lista(agregado ? [luz, tasa, gas] : [luz, tasa]);
      return undefined;
    });
    const f = await pantalla();
    boton(f, 'Nuevo impuesto o servicio').click();
    await listo(f);
    f.componentInstance.formAlta.setValue({ businessUnitId: 1, name: 'Gas', serviceType: 'servicio' });
    await f.componentInstance.agregar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')).toMatchObject({
      url: '/api/tax-services', cuerpo: { businessUnitId: 1, name: 'Gas', serviceType: 'servicio' } });
    expect(cartel()[0]).toBe('Se agregó el servicio Gas en Residencia demo 1');
    expect(cartel()[2]?.panelClass).toBe('cartel-ok');
    expect(raiz(f).querySelectorAll('tr.fila-servicio').length).toBe(3);
  });

  it('HU09a CA2: ítem repetido (409) muestra el cartel rojo y el error junto al campo Nombre', async () => {
    backend((p) => p.metodo === 'POST' ? json({ mensaje: 'Luz ya existe en Residencia demo 1' }, 409) : undefined);
    const f = await pantalla();
    boton(f, 'Nuevo impuesto o servicio').click();
    await listo(f);
    f.componentInstance.formAlta.setValue({ businessUnitId: 1, name: 'luz', serviceType: 'servicio' });
    await f.componentInstance.agregar();
    await listo(f);
    expect(cartel()[0]).toBe('Luz ya existe en Residencia demo 1');
    expect(cartel()[2]?.panelClass).toBe('cartel-error');
    expect(campo(f, 'input[formControlName=name]').textContent).toContain('ya existe');
  });

  it('muestra el error del backend junto al campo que señala (400 con errores por campo)', async () => {
    backend((p) => p.metodo === 'POST'
      ? json({ mensaje: 'La unidad de gestión no existe o está inactiva',
          errores: [{ campo: 'businessUnitId', mensaje: 'La unidad de gestión no existe o está inactiva' }] }, 400)
      : undefined);
    const f = await pantalla();
    boton(f, 'Nuevo impuesto o servicio').click();
    await listo(f);
    f.componentInstance.formAlta.setValue({ businessUnitId: 1, name: 'Gas', serviceType: 'servicio' });
    await f.componentInstance.agregar();
    await listo(f);
    expect(campo(f, 'mat-select[formControlName=businessUnitId]').textContent).toContain('no existe o está inactiva');
    expect(cartel()[2]?.panelClass).toBe('cartel-error');
  });

  it('el doble clic en Agregar envía un solo pedido y el botón queda deshabilitado mientras guarda', async () => {
    let liberar!: () => void;
    const pedidos = backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ id: 12, mensaje: 'Se agregó el servicio Gas en Residencia demo 1' }, 201)); })
      : undefined);
    const f = await pantalla();
    boton(f, 'Nuevo impuesto o servicio').click();
    await listo(f);
    f.componentInstance.formAlta.setValue({ businessUnitId: 1, name: 'Gas', serviceType: 'servicio' });
    const a = f.componentInstance.agregar();
    const b = f.componentInstance.agregar();
    f.detectChanges();
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    expect(boton(f, 'Agregar').disabled).toBe(true);
    liberar();
    await Promise.all([a, b]);
    await listo(f);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('Quitar pide confirmación; Cancelar no envía nada', async () => {
    const pedidos = backend();
    const f = await pantalla();
    boton(f, 'Quitar').click();
    await listo(f);
    expect(texto(f)).toContain('¿Quitar Luz?');
    expect(texto(f)).toContain('no se borra');
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
    boton(f, 'Cancelar').click();
    await listo(f);
    expect(texto(f)).not.toContain('¿Quitar Luz?');
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
  });

  it('al confirmar Quitar muestra el cartel verde con el mensaje del backend y lo saca de la lista', async () => {
    let quitado = false;
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { quitado = true; return json({ mensaje: 'Se quitó el servicio Luz (queda inactivo, no se borra)' }); }
      if (p.url.startsWith('/api/tax-services')) return lista(quitado ? [tasa] : [luz, tasa]);
      return undefined;
    });
    const f = await pantalla();
    boton(f, 'Quitar').click();
    await listo(f);
    await f.componentInstance.confirmarQuitar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')?.url).toBe('/api/tax-services/10/deactivate');
    expect(cartel()[0]).toBe('Se quitó el servicio Luz (queda inactivo, no se borra)');
    expect(cartel()[2]?.panelClass).toBe('cartel-ok');
    expect(raiz(f).querySelectorAll('tr.fila-servicio').length).toBe(1);
  });

  it('HU09a CA3: con movimientos (409) muestra el mensaje del backend, que queda en pantalla, y el ítem sigue', async () => {
    const aviso = 'El servicio Luz tiene movimientos en su cuenta corriente: no se puede quitar';
    backend((p) => p.metodo === 'POST' ? json({ mensaje: aviso, movimientos: 2 }, 409) : undefined);
    const f = await pantalla();
    boton(f, 'Quitar').click();
    await listo(f);
    await f.componentInstance.confirmarQuitar();
    await listo(f);
    expect(cartel()[0]).toBe(aviso);
    expect(cartel()[2]?.panelClass).toBe('cartel-error');
    expect(texto(f)).toContain(aviso);
    expect(raiz(f).querySelectorAll('tr.fila-servicio').length).toBe(2);
  });

  it('HU09b: valida la carga (período, vencimiento e importe obligatorios; importe no negativo con hasta 2 decimales)', async () => {
    backend();
    const f = await pantalla();
    boton(f, 'Cargar período').click();
    await listo(f);
    expect(texto(f)).toContain('Cargar período de Luz');
    const form = f.componentInstance.formCarga;
    expect(form.invalid).toBe(true);
    expect(boton(f, 'Cargar').disabled).toBe(true);
    form.setValue({ periodMonth: '03', periodYear: 2027, dueDate: '2027-03-20', amount: -1 });
    expect(form.controls.amount.invalid).toBe(true);
    form.setValue({ periodMonth: '03', periodYear: 2027, dueDate: '2027-03-20', amount: 1.234 });
    expect(form.controls.amount.invalid).toBe(true);
    form.setValue({ periodMonth: '', periodYear: 2027, dueDate: '2027-03-20', amount: 120 });
    expect(form.controls.periodMonth.invalid).toBe(true);
    form.setValue({ periodMonth: '03', periodYear: 2027, dueDate: '', amount: 120 });
    expect(form.controls.dueDate.invalid).toBe(true);
    form.setValue({ periodMonth: '03', periodYear: 2027, dueDate: '2027-03-20', amount: 120 });
    expect(form.valid).toBe(true);
    await listo(f);
    expect(boton(f, 'Cargar').disabled).toBe(false);
  });

  it('HU09b: el período se elige con un selector de mes (los 12) y un año, sin input type="month" (Firefox y Safari no lo tienen)', async () => {
    const pedidos = backend((p) => p.metodo === 'POST' ? json({ id: 102, mensaje: 'Se cargó Luz 12/2027 por $ 125,00 (vence 20/12/2027)' }, 201) : undefined);
    const f = await pantalla();
    boton(f, 'Cargar período').click();
    await listo(f);
    expect(raiz(f).querySelector('input[type=month]')).toBeNull();
    expect(raiz(f).querySelector('mat-select[formControlName=periodMonth]')).not.toBeNull();
    expect(raiz(f).querySelector('input[formControlName=periodYear]')).not.toBeNull();
    const meses = f.componentInstance.meses;
    expect(meses.length).toBe(12);
    expect(meses[0]).toEqual({ valor: '01', nombre: 'Enero' });
    expect(meses[11]).toEqual({ valor: '12', nombre: 'Diciembre' });
    const form = f.componentInstance.formCarga;
    form.setValue({ periodMonth: '12', periodYear: 1999, dueDate: '2027-12-20', amount: 125 });
    expect(form.controls.periodYear.invalid).toBe(true);
    form.setValue({ periodMonth: '12', periodYear: 2027.5, dueDate: '2027-12-20', amount: 125 });
    expect(form.controls.periodYear.invalid).toBe(true);
    form.setValue({ periodMonth: '12', periodYear: null, dueDate: '2027-12-20', amount: 125 });
    expect(form.controls.periodYear.invalid).toBe(true);
    form.setValue({ periodMonth: '12', periodYear: 2027, dueDate: '2027-12-20', amount: 125 });
    expect(form.valid).toBe(true);
    await f.componentInstance.cargar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')?.cuerpo).toMatchObject({ period: '2027-12-01' });
  });

  it('HU09b CA1 y CA4: carga el período, muestra el cartel con el mensaje y recarga "Para pagar"', async () => {
    let cargado = false;
    const cargoLuz4 = { ...cargoLuz, id: 102, period: '2027-04-01', dueDate: '2027-04-20', amount: 125 };
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { cargado = true; return json({ id: 102, mensaje: 'Se cargó Luz 04/2027 por $ 125,00 (vence 20/04/2027)' }, 201); }
      if (p.url.startsWith('/api/charges/to-pay?')) return lista(cargado ? [cargoLuz, cargoTasa, cargoLuz4] : [cargoLuz, cargoTasa]);
      return undefined;
    });
    const f = await pantalla();
    boton(f, 'Cargar período').click();
    await listo(f);
    f.componentInstance.formCarga.setValue({ periodMonth: '04', periodYear: 2027, dueDate: '2027-04-20', amount: 125 });
    await f.componentInstance.cargar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')).toMatchObject({
      url: '/api/tax-services/10/charges',
      cuerpo: { period: '2027-04-01', dueDate: '2027-04-20', amount: 125, confirmarImporteCero: false } });
    expect(cartel()[0]).toBe('Se cargó Luz 04/2027 por $ 125,00 (vence 20/04/2027)');
    expect(cartel()[2]?.panelClass).toBe('cartel-ok');
    expect(raiz(f).querySelectorAll('tr.fila-pagar').length).toBe(3);
    expect(texto(f)).not.toContain('Cargar período de Luz');
  });

  it('HU09b CA2: período repetido (409) muestra el cartel rojo y el error junto al campo Período', async () => {
    backend((p) => p.metodo === 'POST' ? json({ mensaje: 'El período 03/2027 de Luz ya está cargado' }, 409) : undefined);
    const f = await pantalla();
    boton(f, 'Cargar período').click();
    await listo(f);
    f.componentInstance.formCarga.setValue({ periodMonth: '03', periodYear: 2027, dueDate: '2027-03-20', amount: 120 });
    await f.componentInstance.cargar();
    await listo(f);
    expect(cartel()[0]).toBe('El período 03/2027 de Luz ya está cargado');
    expect(cartel()[2]?.panelClass).toBe('cartel-error');
    expect(campo(f, 'mat-select[formControlName=periodMonth]').textContent).toContain('ya está cargado');
  });

  it('HU09b CA3: importe cero pide confirmación; al confirmar reenvía con confirmarImporteCero', async () => {
    const pregunta = 'El importe de Luz 04/2027 es cero. Confirmá si querés cargarlo igual';
    const pedidos = backend((p) => {
      if (p.metodo !== 'POST') return undefined;
      return (p.cuerpo as { confirmarImporteCero: boolean }).confirmarImporteCero
        ? json({ id: 103, mensaje: 'Se cargó Luz 04/2027 por $ 0,00 (vence 20/04/2027)' }, 201)
        : json({ mensaje: pregunta, requiereConfirmacion: true }, 409);
    });
    const f = await pantalla();
    boton(f, 'Cargar período').click();
    await listo(f);
    f.componentInstance.formCarga.setValue({ periodMonth: '04', periodYear: 2027, dueDate: '2027-04-20', amount: 0 });
    await f.componentInstance.cargar();
    await listo(f);
    expect(texto(f)).toContain(pregunta);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    // La pregunta no es un error: no se muestra cartel rojo.
    expect(abrir.mock.calls.some((c: unknown[]) => c[0] === pregunta)).toBe(false);
    boton(f, 'Cargar igual').click();
    await listo(f);
    const posts = pedidos.filter((p) => p.metodo === 'POST');
    expect(posts.length).toBe(2);
    expect(posts[1].cuerpo).toMatchObject({ period: '2027-04-01', amount: 0, confirmarImporteCero: true });
    expect(cartel()[0]).toBe('Se cargó Luz 04/2027 por $ 0,00 (vence 20/04/2027)');
    expect(texto(f)).not.toContain(pregunta);
  });

  it('HU09b CA3: importe cero y Cancelar no carga nada', async () => {
    const pedidos = backend((p) => p.metodo === 'POST'
      ? json({ mensaje: 'El importe de Luz 04/2027 es cero. Confirmá si querés cargarlo igual', requiereConfirmacion: true }, 409)
      : undefined);
    const f = await pantalla();
    boton(f, 'Cargar período').click();
    await listo(f);
    f.componentInstance.formCarga.setValue({ periodMonth: '04', periodYear: 2027, dueDate: '2027-04-20', amount: 0 });
    await f.componentInstance.cargar();
    await listo(f);
    f.componentInstance.cancelarImporteCero();
    await listo(f);
    expect(texto(f)).not.toContain('es cero');
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('el doble clic en Cargar envía un solo pedido', async () => {
    let liberar!: () => void;
    const pedidos = backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ id: 102, mensaje: 'Se cargó Luz 04/2027 por $ 125,00 (vence 20/04/2027)' }, 201)); })
      : undefined);
    const f = await pantalla();
    boton(f, 'Cargar período').click();
    await listo(f);
    f.componentInstance.formCarga.setValue({ periodMonth: '04', periodYear: 2027, dueDate: '2027-04-20', amount: 125 });
    const a = f.componentInstance.cargar();
    const b = f.componentInstance.cargar();
    f.detectChanges();
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    expect(boton(f, 'Cargar').disabled).toBe(true);
    liberar();
    await Promise.all([a, b]);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('HU09d CA2: la cuenta corriente muestra cargas y pagos con su saldo', async () => {
    const pedidos = backend((p) => p.url === '/api/tax-services/10/account'
      ? json({ ...luz, saldo: 125, movimientos: [
          { chargeId: 100, fecha: '2027-03-01', tipo: 'carga', concepto: 'Luz 03/2027', importe: 120, saldo: 120 },
          { chargeId: 100, fecha: '2027-03-18', tipo: 'pago', concepto: 'Pago Luz 03/2027', importe: 120, saldo: 0 },
          { chargeId: 102, fecha: '2027-04-01', tipo: 'carga', concepto: 'Luz 04/2027', importe: 125, saldo: 125 }] })
      : undefined);
    const f = await pantalla();
    boton(f, 'Cuenta corriente').click();
    await listo(f);
    expect(pedidos.some((p) => p.url === '/api/tax-services/10/account')).toBe(true);
    expect(texto(f)).toContain('Cuenta corriente de Luz');
    const filas = raiz(f).querySelectorAll('tr.fila-movimiento');
    expect(filas.length).toBe(3);
    expect(filas[0].textContent).toContain('01/03/2027');
    expect(filas[0].textContent).toContain('carga');
    expect(filas[1].textContent).toContain('pago');
    expect(filas[1].textContent).toContain('18/03/2027');
    expect(raiz(f).querySelector('.saldo')!.textContent).toContain('125,00');
  });

  it('HU09d CA3: un servicio sin movimientos muestra saldo cero', async () => {
    backend((p) => p.url === '/api/tax-services/10/account' ? json({ ...luz, saldo: 0, movimientos: [] }) : undefined);
    const f = await pantalla();
    boton(f, 'Cuenta corriente').click();
    await listo(f);
    expect(raiz(f).querySelectorAll('tr.fila-movimiento').length).toBe(0);
    expect(texto(f)).toContain('Sin movimientos');
    expect(raiz(f).querySelector('.saldo')!.textContent).toContain('0,00');
  });

  it('con permiso solo "ver" muestra las listas pero los botones que modifican quedan deshabilitados', async () => {
    TestBed.inject(AuthService).sesion.set({ ...SIN_PERMISOS, modulos: [{ moduleCode: 'impuestos', canView: true, canModify: false }] });
    const pedidos = backend();
    const f = await pantalla();
    expect(raiz(f).querySelectorAll('tr.fila-servicio').length).toBe(2);
    expect(raiz(f).querySelectorAll('tr.fila-pagar').length).toBe(2);
    expect(boton(f, 'Nuevo impuesto o servicio').disabled).toBe(true);
    expect(botones(f, 'Quitar').every((b) => b.disabled)).toBe(true);
    expect(botones(f, 'Cargar período').every((b) => b.disabled)).toBe(true);
    expect(botones(f, 'Cuenta corriente').every((b) => !b.disabled)).toBe(true);
    // Sin "modificar" no hace falta pedir las unidades para el alta.
    expect(pedidos.some((p) => p.url.startsWith('/api/business-units'))).toBe(false);
  });
});

describe('Impuestos y servicios dentro de la aplicación', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  afterEach(() => vi.unstubAllGlobals());

  it('el Administrador ve la pantalla de impuestos y servicios', async () => {
    backend();
    TestBed.inject(AuthService).sesion.set({ ...SIN_PERMISOS, esAdministrador: true });
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/impuestos');
    await listo(f);
    expect(texto(f)).toContain('Impuestos y servicios');
    expect(texto(f)).toContain('Para pagar');
  });

  it('HU09d CA4: sin permiso "ver" en impuestos no ve la pantalla ni pide "Para pagar" al backend', async () => {
    const pedidos = backend();
    const auth = TestBed.inject(AuthService);
    auth.sesion.set({ ...SIN_PERMISOS, modulos: [{ moduleCode: 'caja', canView: true, canModify: true }] });
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/impuestos');
    await listo(f);
    expect(texto(f)).not.toContain('Para pagar');
    expect(pedidos.some((p) => p.url.startsWith('/api/charges') || p.url.startsWith('/api/tax-services'))).toBe(false);

    auth.sesion.set({ ...SIN_PERMISOS, modulos: [{ moduleCode: 'impuestos', canView: true, canModify: false }] });
    const g = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/impuestos');
    await listo(g);
    expect(texto(g)).toContain('Para pagar');
  });
});
