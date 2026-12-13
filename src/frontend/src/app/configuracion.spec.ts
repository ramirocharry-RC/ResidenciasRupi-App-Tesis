import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from './app';
import { AppModule } from './app-module';
import { AuthService, Sesion } from './auth.service';
import { Configuracion } from './configuracion';

/** Pantalla P-11 Configuración (HU17a, HU17b) y menú armado con GET /api/menu (HU17b CA3). Datos inventados. */

interface Pedido { metodo: string; url: string; cuerpo: unknown; autorizacion: string | null; }
type Respuesta = { estado: number; datos?: unknown };
type Ruta = Respuesta | ((cuerpo: unknown) => Respuesta | Promise<Respuesta>);

const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };

const DATOS: Record<string, Ruta> = {
  'GET /api/menu': { estado: 200, datos: { esAdministrador: true, modulos: [] } },
  'GET /api/cash-operation-groups?tamano=100': { estado: 200, datos: { total: 3, pagina: 1, tamano: 100, items: [
    { id: 1, name: 'Cobranzas', isHeader: false, isIncome: true, isActive: true },
    { id: 2, name: 'Mantenimiento', isHeader: false, isIncome: false, isActive: true },
    { id: 3, name: 'Grupo viejo', isHeader: false, isIncome: false, isActive: false },
  ] } },
  'GET /api/cash-operations?tamano=100': { estado: 200, datos: { total: 1, pagina: 1, tamano: 100, items: [
    { id: 1, cashOperationGroupId: 1, groupName: 'Cobranzas', name: 'Cobranza cuota', isCash: true, isIncome: true, isActive: true },
  ] } },
  'GET /api/currencies': { estado: 200, datos: [{ id: 1, code: 'ARS', name: 'Peso' }, { id: 2, code: 'USD', name: 'Dólar' }] },
  'GET /api/bank-accounts?tamano=100': { estado: 200, datos: { total: 1, pagina: 1, tamano: 100, items: [{ id: 1, name: 'Cuenta Banco A', isActive: true }] } },
};

/** Reemplaza fetch por una API simulada; devuelve la lista de pedidos que recibió. */
function simularApi(rutas: Record<string, Ruta> = {}): Pedido[] {
  const pedidos: Pedido[] = [];
  const todas = { ...DATOS, ...rutas };
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const metodo = init?.method ?? 'GET';
    const cuerpo = init?.body ? JSON.parse(init.body as string) : undefined;
    const headers = (init?.headers ?? {}) as Record<string, string>;
    pedidos.push({ metodo, url, cuerpo, autorizacion: headers['X-Rupi-Csrf'] ?? null });
    const ruta = todas[`${metodo} ${url}`] ?? { estado: 404, datos: { mensaje: 'No encontrado' } };
    const r = typeof ruta === 'function' ? await ruta(cuerpo) : ruta;
    return new Response(r.datos === undefined ? null : JSON.stringify(r.datos), { status: r.estado });
  });
  return pedidos;
}

/** Deja correr los pedidos simulados y actualiza la vista. */
async function asentar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 6; i++) {
    await new Promise((r) => setTimeout(r, 0));
    await f.whenStable();
  }
}

function texto(el: Element | null) { return el?.textContent ?? ''; }

function boton(raiz: Element, rotulo: string): HTMLButtonElement {
  const b = Array.from(raiz.querySelectorAll('button')).find((x) => x.textContent?.trim() === rotulo);
  if (!b) throw new Error(`No está el botón "${rotulo}"`);
  return b as HTMLButtonElement;
}

function fila(raiz: Element, contiene: string): HTMLTableRowElement {
  const tr = Array.from(raiz.querySelectorAll('tr')).find((x) => x.textContent?.includes(contiene));
  if (!tr) throw new Error(`No está la fila con "${contiene}"`);
  return tr as HTMLTableRowElement;
}

describe('P-11 Configuración (HU17a, HU17b)', () => {
  let abrir: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });
  afterEach(() => vi.unstubAllGlobals());

  async function abrirPantalla(sesion: Sesion = ADMIN) {
    TestBed.inject(AuthService).sesion.set(sesion);
    const f = TestBed.createComponent(Configuracion);
    await asentar(f);
    return { f, el: f.nativeElement as HTMLElement, c: f.componentInstance };
  }

  async function irA(f: ComponentFixture<Configuracion>, seccion: string) {
    boton(f.nativeElement as HTMLElement, seccion).click();
    await asentar(f);
  }

  it('muestra las listas: operaciones con su grupo, grupos, monedas y cuentas bancarias', async () => {
    const pedidos = simularApi();
    const { f, el } = await abrirPantalla();
    expect(pedidos.find((p) => p.url.startsWith('/api/cash-operations?'))?.autorizacion).toBe('1');
    const op = fila(el, 'Cobranza cuota');
    expect(texto(op)).toContain('Cobranzas');
    expect(texto(op)).toContain('efectivo');
    expect(texto(op)).toContain('Activa');

    await irA(f, 'Grupos');
    expect(texto(fila(el, 'Mantenimiento'))).toContain('egreso');
    expect(texto(fila(el, 'Grupo viejo'))).toContain('Inactivo');
    await irA(f, 'Monedas');
    expect(texto(fila(el, 'ARS'))).toContain('Peso');
    await irA(f, 'Cuentas bancarias');
    expect(texto(fila(el, 'Cuenta Banco A'))).toContain('Activa');
  });

  it('valida los formularios: moneda de 3 letras, nombre obligatorio y operación con grupo', async () => {
    simularApi();
    const { f, el, c } = await abrirPantalla();
    c.formOperacion.setValue({ cashOperationGroupId: null, name: 'Pago luz', isCash: false });
    await asentar(f);
    expect(boton(el, 'Agregar').disabled).toBe(true);

    await irA(f, 'Monedas');
    c.formMoneda.setValue({ code: 'US', name: 'Dólar' });
    await asentar(f);
    expect(c.formMoneda.invalid).toBe(true);
    expect(boton(el, 'Agregar').disabled).toBe(true);
    c.formMoneda.setValue({ code: 'EUR', name: '   ' });
    expect(c.formMoneda.invalid).toBe(true);
    c.formMoneda.setValue({ code: 'EUR', name: 'Euro' });
    await asentar(f);
    expect(boton(el, 'Agregar').disabled).toBe(false);
  });

  it('el grupo de una operación se elige solo entre los grupos activos', async () => {
    simularApi();
    const { el } = await abrirPantalla();
    const opciones = texto(el.querySelector('select[formControlName=cashOperationGroupId]'));
    expect(opciones).toContain('Cobranzas');
    expect(opciones).toContain('Mantenimiento');
    expect(opciones).not.toContain('Grupo viejo');
  });

  it('muestra junto al campo el error que devuelve el backend', async () => {
    simularApi({ 'POST /api/currencies': { estado: 400, datos: {
      mensaje: 'El código de la moneda debe tener 3 letras',
      errores: [{ campo: 'code', mensaje: 'El código de la moneda debe tener 3 letras' }] } } });
    const { f, el, c } = await abrirPantalla();
    await irA(f, 'Monedas');
    c.formMoneda.setValue({ code: 'XYZ', name: 'Rara' });
    await asentar(f);
    boton(el, 'Agregar').click();
    await asentar(f);
    const campo = el.querySelector('input[formControlName=code]')!.closest('mat-form-field');
    expect(texto(campo)).toContain('El código de la moneda debe tener 3 letras');
  });

  it('muestra el cartel con el mensaje del backend y vuelve a pedir la lista', async () => {
    const pedidos = simularApi({ 'POST /api/currencies': { estado: 201, datos: { id: 3, mensaje: 'Se agregó la moneda EUR' } } });
    const { f, el, c } = await abrirPantalla();
    await irA(f, 'Monedas');
    c.formMoneda.setValue({ code: 'eur', name: 'Euro' });
    await asentar(f);
    boton(el, 'Agregar').click();
    await asentar(f);
    const alta = pedidos.findIndex((p) => p.metodo === 'POST');
    expect(pedidos[alta].cuerpo).toEqual({ code: 'eur', name: 'Euro' });
    expect(abrir.mock.calls.at(-1)?.[0]).toBe('Se agregó la moneda EUR');
    expect(pedidos.slice(alta + 1).some((p) => p.metodo === 'GET' && p.url === '/api/currencies')).toBe(true);
  });

  it('al eliminar una operación en uso muestra el rechazo (409) en el cartel', async () => {
    const pedidos = simularApi({ 'DELETE /api/cash-operations/1': { estado: 409, datos: {
      mensaje: 'La operación Cobranza cuota está en uso (tiene movimientos de caja): no se puede borrar, solo inactivar' } } });
    const { f, el } = await abrirPantalla();
    boton(fila(el, 'Cobranza cuota'), 'Eliminar').click();
    await asentar(f);
    expect(pedidos.some((p) => p.metodo === 'DELETE' && p.url === '/api/cash-operations/1')).toBe(true);
    const ultimo = abrir.mock.calls.at(-1)!;
    expect(ultimo[0]).toContain('está en uso');
    expect(ultimo[2]?.panelClass).toBe('cartel-error');
  });

  it('al eliminar una moneda muestra lo que responde el backend (409)', async () => {
    simularApi({ 'DELETE /api/currencies/2': { estado: 409, datos: { mensaje: 'La moneda USD está en uso (tiene movimientos de caja): no se puede borrar' } } });
    const { f, el } = await abrirPantalla();
    await irA(f, 'Monedas');
    boton(fila(el, 'USD'), 'Eliminar').click();
    await asentar(f);
    expect(abrir.mock.calls.at(-1)?.[0]).toContain('USD está en uso');
  });

  it('inactivar un grupo envía PUT con isActive en false y muestra el cartel', async () => {
    const pedidos = simularApi({ 'PUT /api/cash-operation-groups/2': { estado: 200, datos: { mensaje: 'Se inactivó el grupo Mantenimiento' } } });
    const { f, el } = await abrirPantalla();
    await irA(f, 'Grupos');
    boton(fila(el, 'Mantenimiento'), 'Inactivar').click();
    await asentar(f);
    expect(pedidos.find((p) => p.metodo === 'PUT')?.cuerpo).toEqual({ name: 'Mantenimiento', isHeader: false, isIncome: false, isActive: false });
    expect(abrir.mock.calls.at(-1)?.[0]).toBe('Se inactivó el grupo Mantenimiento');
  });

  it('editar una operación carga el formulario y guarda con PUT', async () => {
    const pedidos = simularApi({ 'PUT /api/cash-operations/1': { estado: 200, datos: { mensaje: 'Se modificó la operación Cobranza de cuota' } } });
    const { f, el, c } = await abrirPantalla();
    boton(fila(el, 'Cobranza cuota'), 'Editar').click();
    await asentar(f);
    expect(c.formOperacion.getRawValue()).toEqual({ cashOperationGroupId: 1, name: 'Cobranza cuota', isCash: true });
    c.formOperacion.controls.name.setValue('Cobranza de cuota');
    await asentar(f);
    boton(el, 'Guardar cambios').click();
    await asentar(f);
    expect(pedidos.find((p) => p.metodo === 'PUT')).toMatchObject({
      url: '/api/cash-operations/1', cuerpo: { cashOperationGroupId: 1, name: 'Cobranza de cuota', isCash: true, isActive: true } });
    expect(abrir.mock.calls.at(-1)?.[0]).toBe('Se modificó la operación Cobranza de cuota');
  });

  it('editar una fila, inactivarla y después guardar no deshace el cambio de estado (revisión QA del PR #33)', async () => {
    const pedidos = simularApi({
      'PUT /api/cash-operation-groups/2': { estado: 200, datos: { mensaje: 'Listo' } },
      'PUT /api/bank-accounts/1': { estado: 200, datos: { mensaje: 'Listo' } },
    });
    const { f, el, c } = await abrirPantalla();
    await irA(f, 'Grupos');
    boton(fila(el, 'Mantenimiento'), 'Editar').click();
    await asentar(f);
    c.formGrupo.controls.name.setValue('Mantenimiento edilicio');
    boton(fila(el, 'Mantenimiento'), 'Inactivar').click();
    await asentar(f);
    boton(el, 'Guardar cambios').click();
    await asentar(f);
    const grupos = pedidos.filter((p) => p.metodo === 'PUT' && p.url === '/api/cash-operation-groups/2');
    expect(grupos).toHaveLength(2);
    expect(grupos[1].cuerpo).toEqual({ name: 'Mantenimiento edilicio', isIncome: false, isHeader: false, isActive: false });

    await irA(f, 'Cuentas bancarias');
    boton(fila(el, 'Cuenta Banco A'), 'Editar').click();
    await asentar(f);
    boton(fila(el, 'Cuenta Banco A'), 'Inactivar').click();
    await asentar(f);
    boton(el, 'Guardar cambios').click();
    await asentar(f);
    expect(pedidos.filter((p) => p.metodo === 'PUT' && p.url === '/api/bank-accounts/1').at(-1)?.cuerpo)
      .toEqual({ name: 'Cuenta Banco A', isActive: false });
  });

  it('editar una operación, eliminarla (sin movimientos el backend la inactiva) y guardar no la reactiva', async () => {
    const pedidos = simularApi({
      'DELETE /api/cash-operations/1': { estado: 200, datos: { mensaje: 'La operación Cobranza cuota no tenía movimientos: se inactivó' } },
      'PUT /api/cash-operations/1': { estado: 200, datos: { mensaje: 'Listo' } },
    });
    const { f, el } = await abrirPantalla();
    boton(fila(el, 'Cobranza cuota'), 'Editar').click();
    await asentar(f);
    boton(fila(el, 'Cobranza cuota'), 'Eliminar').click();
    await asentar(f);
    boton(el, 'Guardar cambios').click();
    await asentar(f);
    expect(pedidos.find((p) => p.metodo === 'PUT')?.cuerpo).toEqual({ cashOperationGroupId: 1, name: 'Cobranza cuota', isCash: true, isActive: false });
  });

  it('el doble clic en Agregar envía un solo pedido y el botón queda deshabilitado mientras guarda', async () => {
    let liberar!: () => void;
    const pedidos = simularApi({ 'POST /api/bank-accounts': () => new Promise<Respuesta>((r) => {
      liberar = () => r({ estado: 201, datos: { id: 2, mensaje: 'Se agregó la cuenta bancaria Cuenta Banco B' } });
    }) });
    const { f, el, c } = await abrirPantalla();
    await irA(f, 'Cuentas bancarias');
    c.formCuenta.setValue({ name: 'Cuenta Banco B' });
    await asentar(f);
    const agregar = boton(el, 'Agregar');
    agregar.click();
    agregar.click();
    await asentar(f);
    expect(pedidos.filter((p) => p.metodo === 'POST')).toHaveLength(1);
    expect(agregar.disabled).toBe(true);
    liberar();
    await asentar(f);
    expect(c.ocupado()).toBe(false);
    expect(abrir.mock.calls.at(-1)?.[0]).toBe('Se agregó la cuenta bancaria Cuenta Banco B');
  });

  it('con solo "ver" en configuracion muestra las listas sin formularios ni acciones', async () => {
    const lectura: Sesion = { usuario: 'lectura_test', esAdministrador: false,
      modulos: [{ moduleCode: 'configuracion', canView: true, canModify: false }] };
    simularApi({ 'GET /api/menu': { estado: 200, datos: { esAdministrador: false, modulos: lectura.modulos } } });
    const { el } = await abrirPantalla(lectura);
    expect(texto(el)).toContain('Cobranza cuota');
    expect(el.querySelector('form')).toBeNull();
    expect(Array.from(el.querySelectorAll('button')).some((b) => ['Editar', 'Eliminar', 'Inactivar'].includes(b.textContent!.trim()))).toBe(false);
  });
});

describe('Menú con GET /api/menu (HU17b CA3)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });
  afterEach(() => vi.unstubAllGlobals());

  const delLogin: Sesion = { usuario: 'caja_test', esAdministrador: false,
    modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] };

  async function abrirApp(sesion: Sesion) {
    TestBed.inject(AuthService).sesion.set(sesion);
    const f = TestBed.createComponent(App);
    await asentar(f);
    return f.nativeElement as HTMLElement;
  }

  it('la lista de módulos habilitados sale de GET /api/menu (por la cookie, con X-Rupi-Csrf), no solo del login', async () => {
    const pedidos = simularApi({ 'GET /api/menu': { estado: 200, datos: { esAdministrador: false, modulos: [
      { moduleCode: 'caja', canView: true, canModify: false },
      { moduleCode: 'configuracion', canView: true, canModify: true }] } } });
    const el = await abrirApp(delLogin);
    expect(pedidos.find((p) => p.url === '/api/menu')?.autorizacion).toBe('1');
    expect(texto(el)).toContain('configuracion: ver y modificar');
    expect(el.querySelector('app-configuracion')).toBeTruthy();
  });

  it('un permiso quitado en el servidor deja de mostrarse aunque el login lo traía', async () => {
    simularApi({ 'GET /api/menu': { estado: 200, datos: { esAdministrador: false, modulos: [] } } });
    const el = await abrirApp({ ...delLogin, modulos: [{ moduleCode: 'configuracion', canView: true, canModify: true }] });
    expect(texto(el)).toContain('Sin acceso a ningún módulo');
    expect(el.querySelector('app-configuracion')).toBeNull();
  });

  it('si GET /api/menu falla, usa los módulos que trajo el login', async () => {
    simularApi({ 'GET /api/menu': { estado: 500, datos: { mensaje: 'Error' } } });
    const el = await abrirApp(delLogin);
    expect(texto(el)).toContain('caja: solo ver');
    expect(texto(el)).not.toContain('configuracion');
  });
});
