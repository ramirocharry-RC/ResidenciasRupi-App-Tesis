import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { AltaResidente } from './alta-residente';
import { AltaResidenteModule } from './alta-residente.module';

/** Pantalla P-03 Alta de residente (HU06b): datos personales, cuota y cama libre elegida por Residencia, Habitación, Cama. */

interface Pedido { metodo: string; url: string; cuerpo: unknown; }
type Responder = (p: Pedido) => Response | Promise<Response> | undefined;

const SESION: Sesion = { usuario: 'admin_test', esAdministrador: true, modulos: [] };
const activa1 = { id: 1, name: 'Residencia demo 1', unitType: 'residencia', isActive: true };
const kiosco = { id: 2, name: 'Kiosco demo', unitType: 'kiosco', isActive: true };
const activa3 = { id: 3, name: 'Residencia demo 3', unitType: 'residencia', isActive: true };
const camaH2C1 = { id: 201, numero: 'C1', habitacionId: 20, habitacion: 'H2', tipoHabitacion: 'cuádruple', genero: 'mixto' };
const camaH2C2 = { id: 202, numero: 'C2', habitacionId: 20, habitacion: 'H2', tipoHabitacion: 'cuádruple', genero: 'mixto' };
const camaH3C1 = { id: 301, numero: 'C1', habitacionId: 30, habitacion: 'H3', tipoHabitacion: 'doble', genero: 'mujeres' };
const camasLibres = (camas: unknown[]) => ({ unidad: { id: 1, nombre: 'Residencia demo 1' }, vacio: camas.length === 0, mensaje: null, camas });

const json = (cuerpo: unknown, status = 200) => new Response(JSON.stringify(cuerpo), { status });
const lista = (items: unknown[]) => json({ items, total: items.length, pagina: 1, tamano: 20 });

/** Backend simulado: residencias y camas libres por defecto; `responder` puede atender cualquier pedido antes. */
function backend(responder: Responder = () => undefined) {
  const pedidos: Pedido[] = [];
  vi.stubGlobal('fetch', (url: string, init?: RequestInit) => {
    const p = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(init.body as string) : undefined };
    pedidos.push(p);
    const r = responder(p);
    if (r) return Promise.resolve(r);
    if (p.url.startsWith('/api/business-units')) return Promise.resolve(lista([activa1, kiosco]));
    if (p.url.startsWith('/api/residents/available-beds')) return Promise.resolve(json(camasLibres([camaH2C1, camaH2C2, camaH3C1])));
    return Promise.resolve(json({ mensaje: 'no esperado' }, 500));
  });
  return pedidos;
}

async function listo(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 5; i++) await new Promise((r) => setTimeout(r, 0));
  f.detectChanges();
  await f.whenStable();
}

const texto = (f: ComponentFixture<unknown>) => (f.nativeElement as HTMLElement).textContent ?? '';
const boton = (f: ComponentFixture<unknown>, rotulo: string) =>
  [...(f.nativeElement as HTMLElement).querySelectorAll('button')].find((b) => b.textContent?.trim() === rotulo) as HTMLButtonElement;
const campo = (f: ComponentFixture<unknown>, control: string) =>
  (f.nativeElement as HTMLElement).querySelector(`[formControlName=${control}]`)!.closest('mat-form-field')!;

const MENSAJES_CUOTA: [string, string][] = [
  ['', 'Ingresá el valor de la cuota'],
  ['0', 'mayor a 0'], ['0,00', 'mayor a 0'], ['-5', 'mayor a 0'],
  ['abc', 'solo números'], ['1.000,00', 'solo números'], ['1,2,3', 'solo números'],
  ['300,505', 'hasta 2 decimales'], ['10,123', 'hasta 2 decimales'],
  ['12345678901', 'no puede superar'],
];

describe('Pantalla P-03 Alta de residente (HU06b)', () => {
  let abrir: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule, AltaResidenteModule] }).compileComponents();
    TestBed.inject(AuthService).sesion.set(SESION);
    abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });

  afterEach(() => vi.unstubAllGlobals());

  async function pantalla() {
    const f = TestBed.createComponent(AltaResidente);
    await listo(f);
    return f;
  }

  /** Completa la ficha válida de la maqueta: Residente Demo, cuota 300,50, H2-C1, ingreso 01/03/2027. */
  async function completar(f: ComponentFixture<AltaResidente>) {
    const form = f.componentInstance.form;
    form.patchValue({ firstName: 'Residente', lastName: 'Demo', monthlyFeeAmount: '300,50', startDate: '2027-03-01' });
    form.controls.unitId.setValue(1);
    await listo(f);
    form.controls.roomId.setValue(20);
    await listo(f);
    form.controls.bedId.setValue(201);
    await listo(f);
  }

  it('un 401 del servidor cierra la sesión y no deja un cartel técnico', async () => {
    backend(() => json({ mensaje: 'Iniciá sesión para continuar' }, 401));
    await pantalla();
    expect(TestBed.inject(AuthService).sesion()).toBeNull();
  });

  it('los pedidos llevan X-Rupi-Csrf y no llevan Authorization', async () => {
    const encabezados: Record<string, string>[] = [];
    vi.stubGlobal('fetch', (_u: string, init?: RequestInit) => { encabezados.push((init?.headers ?? {}) as Record<string, string>); return Promise.resolve(lista([activa1])); });
    await pantalla();
    expect(encabezados[0]['X-Rupi-Csrf']).toBe('1');
    expect(encabezados[0]['Authorization']).toBeUndefined();
  });

  it('lista solo residencias activas (sin kioscos) y, al elegir una, sus habitaciones y camas libres encadenadas', async () => {
    const pedidos = backend((p) => p.url.startsWith('/api/business-units') ? lista([activa1, kiosco, activa3]) : undefined);
    const f = await pantalla();
    expect(texto(f)).toContain('Alta de residente');
    expect(pedidos[0]).toMatchObject({ metodo: 'GET', url: '/api/business-units?tamano=100' });
    const c = f.componentInstance;
    expect(c.residencias().map((u) => u.name)).toEqual(['Residencia demo 1', 'Residencia demo 3']);
    expect(c.habitaciones()).toEqual([]);

    c.form.controls.unitId.setValue(1);
    await listo(f);
    expect(pedidos.at(-1)).toMatchObject({ metodo: 'GET', url: '/api/residents/available-beds?unitId=1' });
    expect(c.habitaciones()).toEqual([{ id: 20, rotulo: 'H2 (cuádruple)' }, { id: 30, rotulo: 'H3 (doble)' }]);
    expect(c.camasDeHabitacion()).toEqual([]);

    c.form.controls.roomId.setValue(20);
    await listo(f);
    expect(c.camasDeHabitacion().map((x) => x.rotulo)).toEqual(['H2-C1 (libre)', 'H2-C2 (libre)']);

    // Cambiar de habitación o de residencia borra la cama elegida (no queda una cama de otra habitación).
    c.form.controls.bedId.setValue(201);
    c.form.controls.roomId.setValue(30);
    await listo(f);
    expect(c.form.controls.bedId.value).toBeNull();
    expect(c.camasDeHabitacion().map((x) => x.rotulo)).toEqual(['H3-C1 (libre)']);
    c.form.controls.unitId.setValue(3);
    await listo(f);
    expect(c.form.controls.roomId.value).toBeNull();
    expect(pedidos.at(-1)?.url).toBe('/api/residents/available-beds?unitId=3');
  });

  it('residencia sin camas libres: muestra el mensaje del backend y no hay habitaciones para elegir', async () => {
    backend((p) => p.url.startsWith('/api/residents/available-beds')
      ? json({ unidad: { id: 1, nombre: 'Residencia demo 1' }, vacio: true, mensaje: 'La residencia Residencia demo 1 no tiene camas libres', camas: [] })
      : undefined);
    const f = await pantalla();
    f.componentInstance.form.controls.unitId.setValue(1);
    await listo(f);
    expect(texto(f)).toContain('La residencia Residencia demo 1 no tiene camas libres');
    expect(f.componentInstance.habitaciones()).toEqual([]);
  });

  it('la cuota mensual no puede ser 0: el mensaje dice que tiene que ser mayor a 0 (decidido 18/12)', async () => {
    const f = await pantalla();
    const c = f.componentInstance.form.controls;
    c.monthlyFeeAmount.setValue('0');
    c.monthlyFeeAmount.markAsTouched();
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('mayor a 0');
    expect(f.nativeElement.textContent).not.toContain('0 o más');
  });

  it('el mensaje de la cuota es específico: formato, decimales, tope y mayor a 0 (como «Cuota nueva»)', async () => {
    const f = await pantalla();
    const c = f.componentInstance.form.controls;
    for (const [valor, fragmento] of MENSAJES_CUOTA) {
      c.monthlyFeeAmount.setValue(valor);
      c.monthlyFeeAmount.markAsTouched();
      f.detectChanges();
      const texto = campo(f, 'monthlyFeeAmount').textContent ?? '';
      expect(texto, `«${valor}»`).toContain(fragmento);
      expect(texto, `«${valor}» no debe usar el mensaje genérico`).not.toContain('Obligatorio: mayor a 0, hasta 2 decimales');
    }
  });

  it('valida el formulario: obligatorios y formatos de cuota, documento, teléfono y email', async () => {
    backend();
    const f = await pantalla();
    const form = f.componentInstance.form;
    const c = form.controls;
    expect(form.invalid).toBe(true);
    expect(boton(f, 'Guardar alta').disabled).toBe(true);
    for (const n of ['firstName', 'lastName', 'monthlyFeeAmount', 'unitId', 'roomId', 'bedId', 'startDate'] as const)
      expect(c[n].hasError('required'), n).toBe(true);
    for (const n of ['documentNumber', 'phone', 'email'] as const) expect(c[n].valid, n).toBe(true);

    c.firstName.setValue('   ');
    expect(c.firstName.invalid).toBe(true);
    c.firstName.setValue('a'.repeat(61));
    expect(c.firstName.invalid).toBe(true);
    c.lastName.setValue('a'.repeat(61));
    expect(c.lastName.invalid).toBe(true);
    for (const malo of ['0', '0,00', '-1', 'abc', '300,505', '12345678901', '1.000,00'])
      { c.monthlyFeeAmount.setValue(malo); expect(c.monthlyFeeAmount.invalid, malo).toBe(true); }
    for (const bueno of ['0,01', '300', '300,5', '300,50', '300.50', '9999999999,99'])
      { c.monthlyFeeAmount.setValue(bueno); expect(c.monthlyFeeAmount.valid, bueno).toBe(true); }
    c.documentNumber.setValue('12#34');
    expect(c.documentNumber.invalid).toBe(true);
    c.documentNumber.setValue('a'.repeat(21));
    expect(c.documentNumber.invalid).toBe(true);
    c.documentNumber.setValue('12.345.678');
    expect(c.documentNumber.valid).toBe(true);
    c.phone.setValue('abc');
    expect(c.phone.invalid).toBe(true);
    c.phone.setValue('12-345');
    expect(c.phone.invalid).toBe(true);
    c.phone.setValue('+54 (351) 555-1234');
    expect(c.phone.valid).toBe(true);
    c.email.setValue('residente@demo');
    expect(c.email.invalid).toBe(true);
    c.email.setValue('residente.demo@ejemplo.com');
    expect(c.email.valid).toBe(true);

    await completar(f);
    expect(form.valid).toBe(true);
    expect(boton(f, 'Guardar alta').disabled).toBe(false);
  });

  it('después de un alta exitosa el formulario queda limpio: sin campos en rojo ni errores (el formulario se envió de verdad)', async () => {
    const mensaje = 'Se dio de alta a Residente Demo en la cama C1';
    backend((p) => p.metodo === 'POST' ? json({ id: 7, mensaje }, 201) : undefined);
    const f = await pantalla();
    await completar(f);
    const el = f.nativeElement as HTMLElement;
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit')); // ngSubmit: el formulario queda "enviado"
    await listo(f);
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe(mensaje);
    expect(f.componentInstance.form.controls.firstName.value).toBe('');
    expect(el.querySelectorAll('.mat-form-field-invalid').length).toBe(0);
    expect(el.querySelectorAll('mat-error').length).toBe(0);
  });

  it('da de alta con la cama elegida, muestra el cartel verde con el mensaje del backend y la cama deja de aparecer', async () => {
    let alta = false;
    const mensaje = 'Se dio de alta a Residente Demo en la cama C1 de la habitación H2 (Residencia demo 1)';
    const pedidos = backend((p) => {
      if (p.metodo === 'POST') { alta = true; return json({ id: 7, mensaje }, 201); }
      if (p.url.startsWith('/api/residents/available-beds') && alta) return json(camasLibres([camaH2C2, camaH3C1]));
      return undefined;
    });
    const f = await pantalla();
    await completar(f);
    f.componentInstance.form.controls.phone.setValue('+54 351 555-1234');
    await f.componentInstance.guardar();
    await listo(f);
    expect(pedidos.find((p) => p.metodo === 'POST')).toMatchObject({
      url: '/api/residents',
      cuerpo: { firstName: 'Residente', lastName: 'Demo', documentNumber: null, phone: '+54 351 555-1234', email: null,
        monthlyFeeAmount: 300.5, bedId: 201, startDate: '2027-03-01' },
    });
    expect(abrir.mock.calls.at(-1)![0]).toBe(mensaje);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-ok');
    // El formulario queda limpio para otra alta en la misma residencia; la cama asignada ya no se ofrece.
    const c = f.componentInstance;
    expect(c.form.controls.firstName.value).toBe('');
    expect(c.form.controls.bedId.value).toBeNull();
    expect(c.form.controls.unitId.value).toBe(1);
    c.form.controls.roomId.setValue(20);
    await listo(f);
    expect(c.camasDeHabitacion().map((x) => x.id)).toEqual([202]);
  });

  it('muestra el error del backend junto al campo que señala (400 con errores por campo)', async () => {
    backend((p) => p.metodo === 'POST'
      ? json({ mensaje: 'El valor de la cuota admite hasta 2 decimales',
          errores: [{ campo: 'monthlyFeeAmount', mensaje: 'El valor de la cuota admite hasta 2 decimales' },
            { campo: 'email', mensaje: 'El email no tiene un formato válido' }] }, 400)
      : undefined);
    const f = await pantalla();
    await completar(f);
    await f.componentInstance.guardar();
    await listo(f);
    expect(campo(f, 'monthlyFeeAmount').textContent).toContain('El valor de la cuota admite hasta 2 decimales');
    expect(campo(f, 'email').textContent).toContain('El email no tiene un formato válido');
    expect(abrir.mock.calls.at(-1)![0]).toBe('El valor de la cuota admite hasta 2 decimales');
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
  });

  it('cama ocupada (409): cartel rojo "Esa cama está ocupada", error junto al campo Cama y la lista se actualiza', async () => {
    const ocupada = 'Esa cama está ocupada (C1 de la habitación H2): elegí otra';
    let rechazada = false;
    backend((p) => {
      if (p.metodo === 'POST') { rechazada = true; return json({ mensaje: ocupada }, 409); }
      if (p.url.startsWith('/api/residents/available-beds') && rechazada) return json(camasLibres([camaH2C2, camaH3C1]));
      return undefined;
    });
    const f = await pantalla();
    await completar(f);
    await f.componentInstance.guardar();
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe(ocupada);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    expect(campo(f, 'bedId').textContent).toContain('Esa cama está ocupada');
    const c = f.componentInstance;
    expect(c.camasDeHabitacion().map((x) => x.id)).toEqual([202]);
    // Los datos personales no se pierden: solo hay que elegir otra cama.
    expect(c.form.controls.firstName.value).toBe('Residente');
    expect(c.form.controls.roomId.value).toBe(20);
  });

  it('DNI repetido (409): el error va junto al campo Documento, la cama elegida no se pierde y el cartel es rojo', async () => {
    const msg = 'Ya existe un residente con ese DNI (Ana Previa)';
    backend((p) => p.metodo === 'POST'
      ? json({ mensaje: msg, errores: [{ campo: 'documentNumber', mensaje: msg }] }, 409) : undefined);
    const f = await pantalla();
    await completar(f);
    await f.componentInstance.guardar();
    await listo(f);
    expect(abrir.mock.calls.at(-1)![0]).toBe(msg);
    expect(abrir.mock.calls.at(-1)![2]?.panelClass).toBe('cartel-error');
    expect(campo(f, 'documentNumber').textContent).toContain('Ya existe un residente con ese DNI');
    expect(f.componentInstance.form.controls.bedId.value).not.toBeNull();
    expect(f.componentInstance.form.controls.firstName.value).toBe('Residente');
  });

  it('el doble clic en Guardar alta envía un solo pedido y el botón queda deshabilitado mientras guarda', async () => {
    let liberar!: () => void;
    const pedidos = backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ id: 7, mensaje: 'Se dio de alta a Residente Demo' }, 201)); })
      : undefined);
    const f = await pantalla();
    await completar(f);
    const a = f.componentInstance.guardar();
    const b = f.componentInstance.guardar();
    f.detectChanges();
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    expect(boton(f, 'Guardar alta').disabled).toBe(true);
    liberar();
    await Promise.all([a, b]);
    await listo(f);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('mientras guarda, todo el formulario queda deshabilitado (no se cambian los datos a mitad del pedido) y después se habilita sin perder la elección', async () => {
    let liberar!: () => void;
    backend((p) => p.metodo === 'POST'
      ? new Promise<Response>((r) => { liberar = () => r(json({ mensaje: 'Esa cama está ocupada' }, 409)); })
      : undefined);
    const f = await pantalla();
    await completar(f);
    const c = f.componentInstance;
    const guardando = c.guardar();
    f.detectChanges();
    expect(c.form.disabled).toBe(true);
    const el = f.nativeElement as HTMLElement;
    expect((el.querySelector('[formControlName=firstName]') as HTMLInputElement).disabled).toBe(true);
    expect((el.querySelector('[formControlName=startDate] input') as HTMLInputElement).disabled).toBe(true);
    expect(boton(f, 'Cancelar').disabled).toBe(true);
    liberar();
    await guardando;
    await listo(f);
    expect(c.form.enabled).toBe(true);
    expect((el.querySelector('[formControlName=firstName]') as HTMLInputElement).disabled).toBe(false);
    // Deshabilitar y habilitar no dispara la lista encadenada: la residencia y la habitación siguen elegidas.
    expect(c.form.controls.unitId.value).toBe(1);
    expect(c.form.controls.roomId.value).toBe(20);
    expect(c.form.controls.firstName.value).toBe('Residente');
    expect(campo(f, 'bedId').textContent).toContain('Esa cama está ocupada');
  });

  it('Cancelar limpia el formulario sin enviar nada', async () => {
    const pedidos = backend();
    const f = await pantalla();
    await completar(f);
    boton(f, 'Cancelar').click();
    await listo(f);
    expect(f.componentInstance.form.controls.firstName.value).toBe('');
    expect(f.componentInstance.form.controls.unitId.value).toBeNull();
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
  });

  it('ninguna etiqueta contiene "usuario" ni "contraseña" (los E2E del login las buscan por subcadena)', async () => {
    backend();
    const f = await pantalla();
    const el = f.nativeElement as HTMLElement;
    const etiquetas = [...el.querySelectorAll('mat-label, [aria-label]')]
      .map((e) => `${e.textContent ?? ''} ${e.getAttribute('aria-label') ?? ''}`);
    expect(etiquetas.length).toBeGreaterThan(0);
    for (const e of etiquetas) expect(e).not.toMatch(/usuario|contraseña/i);
  });
});

describe('P-03 Alta de residente dentro de la aplicación', () => {
  const BASE: Sesion = { ...SESION, esAdministrador: false };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  afterEach(() => vi.unstubAllGlobals());

  it('el Administrador ve la pantalla de alta de residente', async () => {
    backend();
    TestBed.inject(AuthService).sesion.set(SESION);
    const f = TestBed.createComponent(App);
    await listo(f);
    expect(texto(f)).toContain('Alta de residente');
  });

  it('con "modificar" en residentes la ve; con solo "ver" o sin el módulo, no la ve', async () => {
    backend();
    const auth = TestBed.inject(AuthService);
    auth.sesion.set({ ...BASE, modulos: [{ moduleCode: 'residentes', canView: true, canModify: true }] });
    const f = TestBed.createComponent(App);
    await listo(f);
    expect(texto(f)).toContain('Alta de residente');

    auth.sesion.set({ ...BASE, modulos: [{ moduleCode: 'residentes', canView: true, canModify: false }] });
    const g = TestBed.createComponent(App);
    await listo(g);
    expect(texto(g)).not.toContain('Alta de residente');

    auth.sesion.set({ ...BASE, modulos: [{ moduleCode: 'caja', canView: true, canModify: true }] });
    const h = TestBed.createComponent(App);
    await listo(h);
    expect(texto(h)).not.toContain('Alta de residente');
  });
});
