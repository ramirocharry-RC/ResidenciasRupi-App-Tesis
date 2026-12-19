import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { RegistrarCobranza } from './registrar-cobranza';

/** Pantalla de registrar cobranza (HU07b1): contexto del residente, formulario con las reglas de caja y envío. Datos inventados. */
interface Pedido { metodo: string; url: string; cuerpo?: Record<string, unknown>; }

const CONTEXTO = {
  residentId: 7, residentName: 'Ana Demo', isActive: true, businessUnitId: 3, balance: 300,
  units: [{ id: 3, name: 'Residencia Uno' }, { id: 4, name: 'Residencia Dos' }],
  operations: [{ id: 10, name: 'Cobro en efectivo', isCash: true }, { id: 11, name: 'Cobro por transferencia', isCash: false }],
  currencies: [{ id: 1, code: 'ARS', name: 'Peso argentino' }, { id: 2, code: 'USD', name: 'Dólar' }],
  bankAccounts: [{ id: 5, name: 'Cuenta Banco A' }],
};
const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
const SOLO_VER: Sesion = { usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'cuotas', canView: true, canModify: false }] as Sesion['modulos'] };
let pedidos: Pedido[];
/** Ruta de prueba: el id del residente y el período que llegan por la dirección. */
const rutaDePrueba = { snapshot: { paramMap: convertToParamMap({ id: '7' }), queryParamMap: convertToParamMap({ period: '2026-12' }) } };

function servidor(responder: (p: Pedido) => { estado: number; cuerpo?: unknown } | undefined = () => undefined, contexto: unknown = CONTEXTO) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const p: Pedido = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined };
    pedidos.push(p);
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    const r = responder(p) ?? (p.metodo === 'GET' ? { estado: 200, cuerpo: contexto } : { estado: 201, cuerpo: { id: 99, asientoId: 5, mensaje: 'Se registró la cobranza de $ 200,00 de Ana Demo' } });
    return new Response(JSON.stringify(r.cuerpo), { status: r.estado });
  });
}
async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) { await new Promise((r) => setTimeout(r, 0)); await f.whenStable(); f.detectChanges(); }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const boton = (f: ComponentFixture<unknown>, texto: string) => Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === texto) as HTMLButtonElement | undefined;
const posts = () => pedidos.filter((p) => p.metodo === 'POST');
function escribir(f: ComponentFixture<unknown>, campo: string, valor: string) {
  const input = el(f).querySelector(`[formControlName=${campo}]`) as HTMLInputElement;
  input.value = valor; input.dispatchEvent(new Event('input')); f.detectChanges();
}
async function abrir(sesion: Sesion = ADMIN, contexto: unknown = CONTEXTO, query: Record<string, string> = { period: '2026-12' }) {
  rutaDePrueba.snapshot.queryParamMap = convertToParamMap(query);
  TestBed.inject(AuthService).sesion.set(sesion);
  const f = TestBed.createComponent(RegistrarCobranza);
  await estabilizar(f);
  return f;
}
/** Elige una opción de un mat-select por el texto. */
async function elegir(f: ComponentFixture<unknown>, campo: string, texto: string) {
  const sel = el(f).querySelector(`[formControlName=${campo}]`) as HTMLElement;
  sel.click(); f.detectChanges(); await estabilizar(f);
  const op = Array.from(document.querySelectorAll('mat-option')).find((o) => o.textContent?.includes(texto)) as HTMLElement;
  op.click(); f.detectChanges(); await estabilizar(f);
}

describe('RegistrarCobranza (HU07b1)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  let navegar: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule], providers: [{ provide: ActivatedRoute, useValue: rutaDePrueba }] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });
  afterEach(() => vi.unstubAllGlobals());

  it('al abrir pide el contexto del residente y muestra su nombre y su saldo', async () => {
    servidor();
    const f = await abrir();
    expect(pedidos[0].url).toBe('/api/residents/7/collections/context');
    expect(el(f).textContent).toContain('Ana Demo');
    expect(el(f).textContent).toContain('Debe $ 300,00');
  });

  it('el saldo negativo se lee como saldo a favor y el cero como sin deuda', async () => {
    servidor(undefined, { ...CONTEXTO, balance: -150 });
    expect(el(await abrir()).textContent).toContain('Saldo a favor $ 150,00');
    servidor(undefined, { ...CONTEXTO, balance: 0 });
    expect(el(await abrir()).textContent).toContain('Sin deuda');
  });

  it('propone la unidad de la cama, el peso y el período que llegó por la dirección; la fecha es hoy', async () => {
    servidor();
    const f = await abrir();
    const c = f.componentInstance as RegistrarCobranza;
    const v = c.form.getRawValue();
    expect(v.businessUnitId).toBe(3);
    expect(v.currencyId).toBe(1);
    expect(c.periodo()).toBe('2026-12');
    expect(v.movementDate).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  });

  it('sin cama no propone unidad y obliga a elegirla', async () => {
    servidor(undefined, { ...CONTEXTO, businessUnitId: null });
    const f = await abrir();
    const c = f.componentInstance as RegistrarCobranza;
    expect(c.form.getRawValue().businessUnitId).toBeNull();
    expect(c.form.controls.businessUnitId.invalid).toBe(true);
  });

  it('con una operación en efectivo exige la planilla; con banco exige la cuenta y la planilla es opcional', async () => {
    servidor();
    const f = await abrir();
    const c = f.componentInstance as RegistrarCobranza;
    await elegir(f, 'cashOperationId', 'Cobro en efectivo');
    expect(c.form.controls.receiptNumber.hasError('required')).toBe(true);
    expect(el(f).querySelector('[formControlName=bankAccountId]')).toBeNull();
    await elegir(f, 'cashOperationId', 'Cobro por transferencia');
    expect(c.form.controls.receiptNumber.hasError('required')).toBe(false);
    expect(c.form.controls.bankAccountId.hasError('required')).toBe(true);
  });

  it('el importe cero, negativo, con más de 2 decimales o fuera del tope se rechaza con su mensaje y no envía', async () => {
    servidor();
    const f = await abrir();
    await elegir(f, 'cashOperationId', 'Cobro en efectivo');
    escribir(f, 'receiptNumber', '15');
    for (const [valor, texto] of [['0', 'mayor a 0'], ['-5', 'mayor a 0'], ['10,555', 'hasta 2 decimales'], ['10000000000', '9.999.999.999,99'], ['abc', 'solo números']] as const) {
      escribir(f, 'amount', valor);
      (f.componentInstance as RegistrarCobranza).form.controls.amount.markAsTouched();
      f.detectChanges();
      expect(el(f).textContent, valor).toContain(texto);
      expect(boton(f, 'Registrar cobranza')!.disabled, valor).toBe(true);
    }
    expect(posts().length).toBe(0);
  });

  it('el período se elige con un select de mes y otro de año acotado a 2000-2100 (no depende del navegador)', async () => {
    servidor();
    const f = await abrir();
    expect(el(f).querySelector('input[type=month]')).toBeNull();
    expect(el(f).querySelector('[formControlName=period]')).toBeNull();
    const c = f.componentInstance as RegistrarCobranza;
    expect(c.meses.length).toBe(12);
    expect(c.anios[0]).toBe(2000);
    expect(c.anios.at(-1)).toBe(2100);
    expect(c.anios.length).toBe(101);
    // Llega elegido el período de la dirección (2026-12).
    expect(c.form.getRawValue().periodMonth).toBe(12);
    expect(c.form.getRawValue().periodYear).toBe(2026);
    await elegir(f, 'periodMonth', 'Marzo');
    await elegir(f, 'periodYear', '2027');
    expect(c.periodo()).toBe('2027-03');
  });

  it('un período de la dirección fuera de 2000 a 2100 se descarta y propone el mes actual', async () => {
    servidor();
    const f = await abrir(ADMIN, CONTEXTO, { period: '1999-05' });
    const v = (f.componentInstance as RegistrarCobranza).form.getRawValue();
    expect(v.periodYear).toBeGreaterThanOrEqual(2000);
    expect(v.periodYear).toBeLessThanOrEqual(2100);
    expect(v.periodYear).not.toBe(1999);
  });

  it('con el botón deshabilitado dice por qué: planilla en efectivo y cuenta en banco, apenas se elige la operación', async () => {
    servidor();
    const f = await abrir();
    await elegir(f, 'cashOperationId', 'Cobro en efectivo');
    expect(boton(f, 'Registrar cobranza')!.disabled).toBe(true);
    expect(el(f).textContent).toContain('Falta el nº de planilla');
    await elegir(f, 'cashOperationId', 'Cobro por transferencia');
    expect(el(f).textContent).toContain('Elegí la cuenta bancaria');
    expect(el(f).textContent).not.toContain('Falta el nº de planilla');
  });

  it('los campos crecen con su mensaje (subscriptSizing dinámico) para no tapar el campo siguiente', async () => {
    servidor();
    const f = await abrir();
    const campos = Array.from(el(f).querySelectorAll('mat-form-field'));
    expect(campos.length).toBeGreaterThan(4);
    for (const c of campos) expect(c.querySelector('.mat-mdc-form-field-subscript-dynamic-size'), c.textContent ?? '').not.toBeNull();
  });

  it('un id que no es un número positivo dice que el residente no existe, sin pedir nada al servidor', async () => {
    for (const id of ['abc', '0', '-3', '1.5', '99999999999999999999']) {
      servidor();
      rutaDePrueba.snapshot.paramMap = convertToParamMap({ id });
      const f = await abrir();
      expect(el(f).textContent, id).toContain('El residente no existe');
      expect(el(f).querySelector('form'), id).toBeNull();
      expect(pedidos.filter((p) => p.url.includes('collections')).length, id).toBe(0);
    }
    rutaDePrueba.snapshot.paramMap = convertToParamMap({ id: '7' });
  });

  it('un 404 sin mensaje también dice que el residente no existe', async () => {
    servidor((p) => p.metodo === 'GET' ? { estado: 404, cuerpo: {} } : undefined);
    const f = await abrir();
    expect(el(f).textContent).toContain('El residente no existe');
  });

  it('registra la cobranza con el cuerpo esperado, muestra el cartel y vuelve a Cuotas', async () => {
    servidor();
    const f = await abrir();
    await elegir(f, 'cashOperationId', 'Cobro en efectivo');
    escribir(f, 'receiptNumber', '15');
    escribir(f, 'amount', '200,50');
    escribir(f, 'observations', 'Pago de prueba');
    boton(f, 'Registrar cobranza')!.click();
    await estabilizar(f);
    expect(posts().length).toBe(1);
    expect(posts()[0].url).toBe('/api/residents/7/collections');
    expect(posts()[0].cuerpo).toMatchObject({ businessUnitId: 3, cashOperationId: 10, currencyId: 1, period: '2026-12-01', amount: 200.5, receiptNumber: '15', observations: 'Pago de prueba' });
    expect(posts()[0].cuerpo!['bankAccountId']).toBeNull();
    expect(cartel.mock.calls.at(-1)?.[0]).toContain('Se registró la cobranza');
    expect(navegar).toHaveBeenCalledWith('/cuotas/aplicar/99');
  });

  it('una transferencia sin planilla se envía con la cuenta bancaria', async () => {
    servidor();
    const f = await abrir();
    await elegir(f, 'cashOperationId', 'Cobro por transferencia');
    await elegir(f, 'bankAccountId', 'Cuenta Banco A');
    escribir(f, 'amount', '200');
    boton(f, 'Registrar cobranza')!.click();
    await estabilizar(f);
    expect(posts()[0].cuerpo).toMatchObject({ cashOperationId: 11, bankAccountId: 5, amount: 200 });
    expect(posts()[0].cuerpo!['receiptNumber']).toBeNull();
  });

  it('no se envía dos veces con un doble clic', async () => {
    servidor();
    const f = await abrir();
    await elegir(f, 'cashOperationId', 'Cobro en efectivo');
    escribir(f, 'receiptNumber', '15');
    escribir(f, 'amount', '200');
    const b = boton(f, 'Registrar cobranza')!;
    b.click(); b.click();
    await estabilizar(f);
    expect(posts().length).toBe(1);
  });

  it('un rechazo del servidor marca el campo, muestra el cartel y no vuelve a Cuotas', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 400, cuerpo: { mensaje: 'Elegí una cuenta bancaria activa para el cobro bancario', errores: [{ campo: 'bankAccountId', mensaje: 'Elegí una cuenta bancaria activa para el cobro bancario' }] } } : undefined);
    const f = await abrir();
    await elegir(f, 'cashOperationId', 'Cobro por transferencia');
    await elegir(f, 'bankAccountId', 'Cuenta Banco A');
    escribir(f, 'amount', '200');
    boton(f, 'Registrar cobranza')!.click();
    await estabilizar(f);
    expect(cartel.mock.calls.at(-1)?.[0]).toContain('Elegí una cuenta bancaria activa');
    expect((f.componentInstance as RegistrarCobranza).form.controls.bankAccountId.getError('servidor')).toContain('cuenta bancaria');
    expect(navegar).not.toHaveBeenCalled();
  });

  it('si el residente no existe lo dice y no muestra el formulario', async () => {
    servidor((p) => p.metodo === 'GET' ? { estado: 404, cuerpo: { mensaje: 'El residente no existe' } } : undefined);
    const f = await abrir();
    expect(el(f).textContent).toContain('El residente no existe');
    expect(el(f).querySelector('form')).toBeNull();
  });

  it('sin permiso de modificar no muestra el formulario', async () => {
    servidor();
    const f = await abrir(SOLO_VER);
    expect(el(f).querySelector('form')).toBeNull();
  });

  it('el rótulo del mes es corto («Mes») para que no se corte a 390 px; el nombre accesible sigue diciendo «Mes del período»', async () => {
    servidor();
    const f = await abrir();
    const rotulos = Array.from(el(f).querySelectorAll('.periodo mat-label')).map((l) => l.textContent?.trim());
    expect(rotulos[0]).toBe('Mes *');
    expect(el(f).querySelector('.periodo [aria-label="Mes del período"]')).toBeTruthy();
  });
});
