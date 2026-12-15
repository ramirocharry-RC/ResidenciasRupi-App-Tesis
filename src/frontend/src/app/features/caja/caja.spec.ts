import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { Caja } from './caja';

/** Pantalla de Caja (HU04: registrar, editar, anular e imprimir comprobante). Datos inventados. */
interface Pedido { metodo: string; url: string; cuerpo: any; csrf: string | null; }
type Responder = (p: Pedido) => Response | undefined;

const json = (cuerpo: unknown, status = 200) => new Response(JSON.stringify(cuerpo), { status });
const COBRO = { id: 1, cashOperationGroupId: 1, groupName: 'Ingresos demo', name: 'Cobro de cuota', isCash: true, isIncome: true, isActive: true };
const SENA = { id: 2, cashOperationGroupId: 1, groupName: 'Ingresos demo', name: 'Seña', isCash: true, isIncome: true, isActive: true };
const SERVICIO = { id: 3, cashOperationGroupId: 2, groupName: 'Egresos demo', name: 'Pago de servicio', isCash: false, isIncome: false, isActive: true };
const COMPROBANTE = { id: 7, unidad: 'Residencia demo caja', fecha: '2026-12-10', operacion: 'Cobro de cuota', grupo: 'Ingresos demo',
  esIngreso: true, canal: 'efectivo', cuentaBancaria: null, moneda: 'ARS', importe: 1000, importeQueSuma: 1000, anulado: false,
  anuladoEl: null, planilla: '1234', pagarA: null, concepto: 'Cobro de prueba', residente: null };

let pedidos: Pedido[];

function backend(responder: Responder = () => undefined) {
  pedidos = [];
  vi.stubGlobal('fetch', (url: string, init?: RequestInit) => {
    const headers = (init?.headers ?? {}) as Record<string, string>;
    const p: Pedido = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined, csrf: headers['X-Rupi-Csrf'] ?? null };
    pedidos.push(p);
    const r = responder(p);
    if (r) return Promise.resolve(r);
    if (url.startsWith('/api/business-units')) return Promise.resolve(json({ items: [{ id: 1, name: 'Residencia demo caja', unitType: 'residencia', isActive: true }], total: 1, pagina: 1, tamano: 100 }));
    if (url.startsWith('/api/cash-operations/disponibles')) return Promise.resolve(json([COBRO, SENA, SERVICIO]));
    if (url.startsWith('/api/currencies')) return Promise.resolve(json([{ id: 1, code: 'ARS', name: 'Peso argentino' }]));
    if (url.startsWith('/api/bank-accounts/disponibles')) return Promise.resolve(json([{ id: 1, name: 'Cuenta demo', isActive: true }]));
    if (p.metodo === 'POST' && url === '/api/cash-movements') return Promise.resolve(json({ id: 7, mensaje: 'Se registró el movimiento de $ 1.000,00' }, 201));
    if (url === '/api/cash-movements/7/receipt') return Promise.resolve(json(COMPROBANTE));
    if (url === '/api/cash-movements/7/void') return Promise.resolve(json({ id: 7, mensaje: 'Se anuló el movimiento' }));
    if (p.metodo === 'PUT') return Promise.resolve(json({ id: 7, mensaje: 'Se corrigió el movimiento' }));
    return Promise.resolve(json({ mensaje: 'no esperado' }, 500));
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
  [...el(f).querySelectorAll('button')].find((b) => b.textContent?.trim() === rotulo) as HTMLButtonElement | undefined;

const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };

describe('Pantalla de Caja (HU04)', () => {
  let abrir: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    TestBed.inject(AuthService).sesion.set({ ...ADMIN });
    abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });
  afterEach(() => vi.unstubAllGlobals());

  async function pantalla() {
    const f = TestBed.createComponent(Caja);
    await listo(f);
    return f;
  }

  const llenar = (f: ComponentFixture<Caja>, extra: Record<string, unknown> = {}) => {
    f.componentInstance.form.patchValue({ businessUnitId: 1, cashOperationId: 1, currencyId: 1, movementDate: '2026-12-10',
      amount: '1000,50', receiptNumber: '1234', observations: 'Cobro de prueba', ...extra });
    f.detectChanges();
  };

  it('carga los catálogos con la cookie y X-Rupi-Csrf, y ofrece operaciones con su tipo', async () => {
    backend();
    const f = await pantalla();
    for (const u of ['/api/business-units', '/api/cash-operations/disponibles', '/api/currencies', '/api/bank-accounts/disponibles'])
      expect(pedidos.some((p) => p.url.startsWith(u) && p.csrf === '1')).toBe(true);
    expect(f.componentInstance.operaciones().map((o) => o.name)).toEqual(['Cobro de cuota', 'Seña', 'Pago de servicio']);
  });

  it('en efectivo la planilla es obligatoria y el formulario no deja guardar sin ella (AC2)', async () => {
    backend();
    const f = await pantalla();
    llenar(f, { receiptNumber: '' });
    expect(f.componentInstance.form.invalid).toBe(true);
    expect(boton(f, 'Registrar')!.disabled).toBe(true);
    f.componentInstance.form.controls.receiptNumber.markAsTouched();
    f.detectChanges();
    expect(texto(f)).toContain('nº de planilla');
  });

  it('en una operación bancaria pide la cuenta y no exige planilla (AC3)', async () => {
    backend();
    const f = await pantalla();
    llenar(f, { cashOperationId: 3, receiptNumber: '', bankAccountId: null });
    expect(f.componentInstance.form.invalid).toBe(true);
    f.componentInstance.form.patchValue({ bankAccountId: 1 });
    f.detectChanges();
    expect(f.componentInstance.form.valid).toBe(true);
  });

  it('rechaza importe cero, negativo o con más de 2 decimales (AC10)', async () => {
    backend();
    const f = await pantalla();
    for (const malo of ['0', '-5', '10,123', '', 'abc']) {
      llenar(f, { amount: malo });
      expect(f.componentInstance.form.controls.amount.invalid, malo).toBe(true);
    }
    llenar(f, { amount: '1.000,50' });
    expect(f.componentInstance.form.controls.amount.valid).toBe(true);
  });

  it('registra el movimiento (POST) con el importe numérico, muestra el cartel del backend y lo lista', async () => {
    backend();
    const f = await pantalla();
    llenar(f);
    await f.componentInstance.guardar();
    await listo(f);
    const post = pedidos.find((p) => p.metodo === 'POST' && p.url === '/api/cash-movements');
    expect(post?.csrf).toBe('1');
    expect(post?.cuerpo).toMatchObject({ businessUnitId: 1, cashOperationId: 1, currencyId: 1, movementDate: '2026-12-10', amount: 1000.5, receiptNumber: '1234', observations: 'Cobro de prueba' });
    expect(abrir).toHaveBeenCalledWith('Se registró el movimiento de $ 1.000,00', expect.anything(), expect.anything());
    expect(texto(f)).toContain('Cobro de cuota');
    expect(f.componentInstance.registrados().length).toBe(1);
  });

  it('la seña pide el residente y lo envía (residentId)', async () => {
    backend();
    const f = await pantalla();
    llenar(f, { cashOperationId: 2, residentId: null });
    expect(f.componentInstance.form.invalid).toBe(true);
    f.componentInstance.form.patchValue({ residentId: 5 });
    f.detectChanges();
    await f.componentInstance.guardar();
    expect(pedidos.find((p) => p.metodo === 'POST')?.cuerpo.residentId).toBe(5);
  });

  it('un error 400 del backend queda junto al campo y no agrega el movimiento', async () => {
    backend((p) => p.metodo === 'POST' ? json({ mensaje: 'Falta el nº de planilla', errores: [{ campo: 'receiptNumber', mensaje: 'Falta el nº de planilla' }] }, 400) : undefined);
    const f = await pantalla();
    llenar(f);
    await f.componentInstance.guardar();
    await listo(f);
    expect(f.componentInstance.form.controls.receiptNumber.errors?.['servidor']).toBe('Falta el nº de planilla');
    expect(f.componentInstance.registrados().length).toBe(0);
  });

  it('el comprobante se pide con GET y se imprime desde el navegador', async () => {
    backend();
    const imprimir = vi.spyOn(window, 'print').mockImplementation(() => undefined);
    const f = await pantalla();
    llenar(f);
    await f.componentInstance.guardar();
    await f.componentInstance.verComprobante(f.componentInstance.registrados()[0]);
    await listo(f);
    expect(pedidos.some((p) => p.metodo === 'GET' && p.url === '/api/cash-movements/7/receipt')).toBe(true);
    for (const dato of ['Residencia demo caja', 'Cobro de cuota', 'Ingresos demo', 'ARS', '1234']) expect(texto(f)).toContain(dato);
    boton(f, 'Imprimir')!.click();
    expect(imprimir).toHaveBeenCalled();
  });

  it('anular pide confirmación y recién entonces hace POST .../void; el movimiento queda "Anulado" y sin Editar', async () => {
    backend();
    const f = await pantalla();
    llenar(f);
    await f.componentInstance.guardar();
    await listo(f);
    boton(f, 'Anular')!.click();
    f.detectChanges();
    expect(pedidos.some((p) => p.url.endsWith('/void'))).toBe(false);
    expect(texto(f)).toContain('¿Anular');
    boton(f, 'Sí, anular')!.click();
    await listo(f);
    expect(pedidos.find((p) => p.url === '/api/cash-movements/7/void')?.metodo).toBe('POST');
    expect(texto(f)).toContain('Anulado');
    expect(boton(f, 'Editar')).toBeUndefined();
  });

  it('editar carga el movimiento en el formulario y guarda con PUT', async () => {
    backend();
    const f = await pantalla();
    llenar(f);
    await f.componentInstance.guardar();
    await listo(f);
    boton(f, 'Editar')!.click();
    f.detectChanges();
    expect(f.componentInstance.form.controls.observations.value).toBe('Cobro de prueba');
    f.componentInstance.form.patchValue({ amount: '1250,75' });
    await f.componentInstance.guardar();
    const put = pedidos.find((p) => p.metodo === 'PUT');
    expect(put?.url).toBe('/api/cash-movements/7');
    expect(put?.cuerpo.amount).toBe(1250.75);
  });

  it('con solo "ver" en caja no se puede registrar (sin formulario), pero sí se consulta', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'solo_ver', esAdministrador: false, modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] });
    backend();
    const f = await pantalla();
    expect(boton(f, 'Registrar')).toBeUndefined();
    expect(texto(f)).toContain('Caja');
  });

  it('sin permiso de caja no muestra nada ni pide nada', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'otro', esAdministrador: false, modulos: [] });
    backend();
    const f = await pantalla();
    expect(texto(f).trim()).toBe('');
    expect(pedidos.length).toBe(0);
  });
});
