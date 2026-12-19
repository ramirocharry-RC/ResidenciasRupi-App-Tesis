import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService } from '../../core/auth.service';
import { EditarResidente } from './editar-residente';

/** Modificar la ficha y cambiar de cama (HU06d). Datos de prueba inventados; el servidor se simula con fetch. */
interface Pedido { metodo: string; url: string; csrf: string | null; cuerpo?: unknown; }

const FICHA = { id: 1, firstName: 'Ana', lastName: 'Demo', documentNumber: '30111222', phone: '351-555-0101', email: 'ana@ejemplo.com',
  monthlyFeeAmount: 1000.5, isActive: true,
  bed: { bedId: 10, bedNumber: 'C1', roomId: 5, roomNumber: 'H2', unitId: 1, unitName: 'Residencia Norte', startDate: '2026-01-01' } };
const RESIDENCIAS = { items: [{ id: 1, name: 'Residencia Norte', unitType: 'residencia', isActive: true },
  { id: 2, name: 'Kiosco', unitType: 'kiosco', isActive: true }], total: 2, pagina: 1, tamano: 100 };
const LIBRES = { unidad: { id: 1, nombre: 'Residencia Norte' }, vacio: false, mensaje: null,
  camas: [{ id: 11, numero: 'C2', habitacionId: 5, habitacion: 'H2', tipoHabitacion: 'cuadruple', genero: 'femenino' }] };

let pedidos: Pedido[];

function servidor(responder: (p: Pedido) => { estado: number; cuerpo?: unknown } | undefined = () => undefined) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const headers = (init?.headers ?? {}) as Record<string, string>;
    const p: Pedido = { metodo: init?.method ?? 'GET', url, csrf: headers['X-Rupi-Csrf'] ?? null, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined };
    pedidos.push(p);
    let r = responder(p);
    if (!r && p.metodo === 'GET' && url === '/api/residents/1') r = { estado: 200, cuerpo: FICHA };
    if (!r && p.metodo === 'GET' && url.startsWith('/api/business-units')) r = { estado: 200, cuerpo: RESIDENCIAS };
    if (!r && p.metodo === 'GET' && url.startsWith('/api/residents/available-beds')) r = { estado: 200, cuerpo: LIBRES };
    if (!r && p.metodo === 'PUT') r = { estado: 200, cuerpo: { id: 1, mensaje: 'Se modificó la ficha de Ana Demo' } };
    if (!r && p.url.endsWith('/change-bed')) r = { estado: 200, cuerpo: { id: 1, mensaje: 'Se cambió a Ana Demo de la cama C1 de la habitación H2 a la cama C2 de la habitación H2 (Residencia Norte)' } };
    r ??= { estado: 500, cuerpo: { mensaje: 'no esperado' } };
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
const boton = (f: ComponentFixture<unknown>, texto: string) =>
  Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === texto) as HTMLButtonElement;
const hoy = () => new Date(Date.now() - 3 * 3600_000).toISOString().slice(0, 10);

async function abrir(id = 1) {
  TestBed.inject(AuthService).sesion.set({ usuario: 'admin_demo', esAdministrador: true, modulos: [] });
  const f = TestBed.createComponent(EditarResidente);
  f.componentRef.setInput('residenteId', id);
  await estabilizar(f);
  return f;
}

const MENSAJES_CUOTA: [string, string][] = [
  ['', 'Ingresá el valor de la cuota'],
  ['0', 'mayor a 0'], ['0,00', 'mayor a 0'], ['-5', 'mayor a 0'],
  ['abc', 'solo números'], ['1.000,00', 'solo números'], ['1,2,3', 'solo números'],
  ['300,505', 'hasta 2 decimales'], ['10,123', 'hasta 2 decimales'],
  ['12345678901', 'no puede superar'],
];

describe('Modificar la ficha y cambiar de cama (HU06d)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });
  afterEach(() => vi.unstubAllGlobals());

  it('carga la ficha del residente y muestra su cama actual', async () => {
    servidor();
    const f = await abrir();
    expect(pedidos.find((p) => p.url === '/api/residents/1')).toMatchObject({ metodo: 'GET', url: '/api/residents/1', csrf: '1' });
    const c = f.componentInstance as EditarResidente;
    expect(c.form.getRawValue()).toEqual({ firstName: 'Ana', lastName: 'Demo', documentNumber: '30111222', phone: '351-555-0101',
      email: 'ana@ejemplo.com', monthlyFeeAmount: '1000,50' });
    const texto = el(f).textContent ?? '';
    expect(texto).toContain('Ficha de Ana Demo');
    expect(texto).toContain('Cama actual: H2-C1 (Residencia Norte)');
    expect(texto).toContain('01/01/2026');
  });

  it('guardar la ficha envía PUT con la cuota como número y los opcionales vacíos como nulo; muestra el cartel y avisa', async () => {
    servidor();
    const f = await abrir();
    const cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    const c = f.componentInstance as EditarResidente;
    let guardado = 0;
    c.guardado.subscribe(() => guardado++);
    c.form.patchValue({ lastName: 'Pérez', phone: '', monthlyFeeAmount: '1500,25' });
    f.detectChanges();
    boton(f, 'Guardar ficha').click();
    await estabilizar(f);
    const put = pedidos.find((p) => p.metodo === 'PUT');
    expect(put?.url).toBe('/api/residents/1');
    expect(put?.csrf).toBe('1');
    expect(put?.cuerpo).toEqual({ firstName: 'Ana', lastName: 'Pérez', documentNumber: '30111222', phone: null, email: 'ana@ejemplo.com', monthlyFeeAmount: 1500.25 });
    expect(String(cartel.mock.calls.at(-1)?.[0])).toContain('Se modificó la ficha de Ana Demo');
    expect(guardado).toBe(1);
  });

  it('con datos inválidos no deja guardar (nombre vacío, cuota con 3 decimales, en 0 o negativa)', async () => {
    servidor();
    const f = await abrir();
    const c = f.componentInstance as EditarResidente;
    for (const cambio of [{ firstName: '  ' }, { monthlyFeeAmount: '10,123' }, { monthlyFeeAmount: '-5' }, { monthlyFeeAmount: '0' }, { monthlyFeeAmount: '0,00' }, { email: 'sin-arroba' }, { phone: '123' }]) {
      c.form.patchValue({ firstName: 'Ana', monthlyFeeAmount: '1000,50', email: 'ana@ejemplo.com', phone: '351-555-0101' });
      c.form.patchValue(cambio);
      f.detectChanges();
      expect(boton(f, 'Guardar ficha').disabled, JSON.stringify(cambio)).toBe(true);
    }
    expect(pedidos.some((p) => p.metodo === 'PUT')).toBe(false);
  });

  it('el mensaje de la cuota es específico: formato, decimales, tope y mayor a 0 (como «Cuota nueva»)', async () => {
    servidor();
    const f = await abrir();
    const c = f.componentInstance as EditarResidente;
    for (const [valor, fragmento] of MENSAJES_CUOTA) {
      c.form.controls.monthlyFeeAmount.setValue(valor);
      c.form.controls.monthlyFeeAmount.markAsTouched();
      f.detectChanges();
      const texto = (f.nativeElement as HTMLElement).querySelector('mat-error')?.textContent ?? '';
      expect(texto, `«${valor}»`).toContain(fragmento);
      expect(texto, `«${valor}» no debe usar el mensaje genérico`).not.toContain('Obligatorio: mayor a 0, hasta 2 decimales');
    }
  });

  it('un error de un campo del backend se muestra junto al campo y lo escrito no se pierde', async () => {
    servidor((p) => p.metodo === 'PUT' ? { estado: 400, cuerpo: { mensaje: 'El email no tiene un formato válido',
      errores: [{ campo: 'email', mensaje: 'El email no tiene un formato válido' }] } } : undefined);
    const f = await abrir();
    const c = f.componentInstance as EditarResidente;
    c.form.patchValue({ lastName: 'Pérez' });
    f.detectChanges();
    boton(f, 'Guardar ficha').click();
    await estabilizar(f);
    expect(c.form.controls.email.getError('servidor')).toBe('El email no tiene un formato válido');
    expect(c.form.controls.lastName.value).toBe('Pérez');
  });

  it('un DNI repetido (409) se muestra junto al campo Documento y lo escrito no se pierde', async () => {
    const msg = 'Ya existe un residente con ese DNI (Beto Previo)';
    servidor((p) => p.metodo === 'PUT' ? { estado: 409, cuerpo: { mensaje: msg, errores: [{ campo: 'documentNumber', mensaje: msg }] } } : undefined);
    const f = await abrir();
    const c = f.componentInstance as EditarResidente;
    c.form.patchValue({ documentNumber: '30111222', lastName: 'Pérez' });
    f.detectChanges();
    boton(f, 'Guardar ficha').click();
    await estabilizar(f);
    expect(c.form.controls.documentNumber.getError('servidor')).toBe(msg);
    expect(c.form.controls.lastName.value).toBe('Pérez');
  });

  it('cambiar de cama: elige residencia (solo residencias), ve las camas libres, y envía POST con la cama y la fecha de hoy', async () => {
    servidor();
    const f = await abrir();
    const cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    const c = f.componentInstance as EditarResidente;
    let guardado = 0;
    c.guardado.subscribe(() => guardado++);
    expect(c.residencias().map((u) => u.name)).toEqual(['Residencia Norte']); // el kiosco no se ofrece
    expect(boton(f, 'Cambiar de cama').disabled).toBe(true);
    expect(c.formCama.controls.startDate.value).toBe(hoy());
    c.formCama.controls.unitId.setValue(1);
    await estabilizar(f);
    expect(pedidos.at(-1)?.url).toBe('/api/residents/available-beds?unitId=1');
    expect(c.camasLibres().map((x) => x.rotulo)).toEqual(['H2-C2 (cuadruple)']);
    c.formCama.controls.bedId.setValue(11);
    f.detectChanges();
    boton(f, 'Cambiar de cama').click();
    await estabilizar(f);
    const post = pedidos.find((p) => p.url === '/api/residents/1/change-bed');
    expect(post?.metodo).toBe('POST');
    expect(post?.cuerpo).toEqual({ bedId: 11, startDate: hoy() });
    expect(String(cartel.mock.calls.at(-1)?.[0])).toContain('Se cambió a Ana Demo');
    expect(guardado).toBe(1);
    // Vuelve a pedir la ficha para mostrar la cama nueva.
    expect(pedidos.filter((p) => p.metodo === 'GET' && p.url === '/api/residents/1').length).toBe(2);
  });

  it('si la cama ya está ocupada muestra el mensaje del backend y vuelve a pedir las camas libres', async () => {
    servidor((p) => p.url.endsWith('/change-bed') ? { estado: 409, cuerpo: { mensaje: 'Esa cama está ocupada (C2 de la habitación H2): elegí otra' } } : undefined);
    const f = await abrir();
    const cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    const c = f.componentInstance as EditarResidente;
    c.formCama.controls.unitId.setValue(1);
    await estabilizar(f);
    c.formCama.controls.bedId.setValue(11);
    f.detectChanges();
    boton(f, 'Cambiar de cama').click();
    await estabilizar(f);
    expect(String(cartel.mock.calls.at(-1)?.[0])).toContain('Esa cama está ocupada');
    expect(pedidos.filter((p) => p.url.startsWith('/api/residents/available-beds')).length).toBe(2);
    expect(c.formCama.controls.bedId.value).toBeNull();
  });

  it('un residente dado de baja no se edita: solo se informa', async () => {
    servidor((p) => p.url === '/api/residents/1' ? { estado: 200, cuerpo: { ...FICHA, isActive: false, bed: null } } : undefined);
    const f = await abrir();
    expect(el(f).textContent).toContain('está dado de baja');
    expect(boton(f, 'Guardar ficha')).toBeUndefined();
    expect(boton(f, 'Cambiar de cama')).toBeUndefined();
  });

  it('un residente sin cama dice "sin cama" y puede asignarse una con el mismo botón', async () => {
    servidor((p) => p.url === '/api/residents/1' ? { estado: 200, cuerpo: { ...FICHA, bed: null } } : undefined);
    const f = await abrir();
    expect(el(f).textContent).toContain('Cama actual: sin cama');
    expect(boton(f, 'Cambiar de cama')).toBeTruthy();
  });

  it('"Cerrar" avisa con el evento cerrado', async () => {
    servidor();
    const f = await abrir();
    let cerrado = 0;
    (f.componentInstance as EditarResidente).cerrado.subscribe(() => cerrado++);
    boton(f, 'Cerrar').click();
    expect(cerrado).toBe(1);
  });
});
