import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { PagarImpuesto } from './pagar-impuesto';

/** Pantalla para pagar un impuesto o servicio (HU09c, CU28). Datos inventados. */
const CARGO = { id: 100, taxServiceId: 10, name: 'Luz', serviceType: 'servicio', businessUnitId: 1, businessUnitName: 'Residencia demo 1', period: '2027-03-01', dueDate: '2027-03-20', amount: 120 };
const OTRO = { ...CARGO, id: 101, name: 'Tasa demo', amount: 60 };
const UNIDADES = [{ id: 1, name: 'Residencia demo 1' }, { id: 2, name: 'Residencia demo 2' }];
const OPERACIONES = [
  { id: 20, cashOperationGroupId: 2, groupName: 'Servicios', name: 'Pago de servicio en efectivo', isCash: true, isIncome: false, isActive: true },
  { id: 21, cashOperationGroupId: 2, groupName: 'Servicios', name: 'Pago de servicio por banco', isCash: false, isIncome: false, isActive: true },
  { id: 22, cashOperationGroupId: 1, groupName: 'Cuotas', name: 'Cobro de cuota', isCash: true, isIncome: true, isActive: true },
];
const MONEDAS = [{ id: 1, code: 'ARS', name: 'Peso argentino' }];
const CUENTAS = [{ id: 5, name: 'Banco demo', isActive: true }];
const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
const SOLO_VER: Sesion = { usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'impuestos', canView: true, canModify: false }] as Sesion['modulos'] };
let pedidos: { metodo: string; url: string; cuerpo?: any }[];
const ruta = { snapshot: { paramMap: convertToParamMap({ id: '100' }), queryParamMap: convertToParamMap({}) } };
const OK = { id: 9, chargeId: 100, interest: 0, mensaje: 'Se registró el pago de Luz 03/2027' };

function servidor(pago: { estado: number; cuerpo: unknown } = { estado: 201, cuerpo: OK }, cargos: unknown[] = [CARGO, OTRO]) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    pedidos.push({ metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined });
    const j = (c: unknown, s = 200) => new Response(JSON.stringify(c), { status: s });
    if (url === '/api/menu') return j({ esAdministrador: true, modulos: [] });
    if (init?.method === 'POST') return j(pago.cuerpo, pago.estado);
    if (url.startsWith('/api/charges/to-pay')) return j({ items: cargos, total: cargos.length, pagina: 1, tamano: 100 });
    if (url.startsWith('/api/business-units')) return j({ items: UNIDADES, total: 2, pagina: 1, tamano: 100 });
    if (url.startsWith('/api/cash-operations/disponibles')) return j(OPERACIONES);
    if (url.startsWith('/api/currencies')) return j(MONEDAS);
    if (url.startsWith('/api/bank-accounts/disponibles')) return j(CUENTAS);
    return j({}, 404);
  });
}
async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 4; i++) { await new Promise((r) => setTimeout(r, 0)); await f.whenStable(); f.detectChanges(); }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const texto = (f: ComponentFixture<unknown>) => el(f).textContent ?? '';
const boton = (f: ComponentFixture<unknown>, t: string) => Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === t) as HTMLButtonElement | undefined;
async function abrir(sesion: Sesion = ADMIN) {
  TestBed.inject(AuthService).sesion.set(sesion);
  const f = TestBed.createComponent(PagarImpuesto);
  await estabilizar(f);
  return f;
}
async function completar(f: ComponentFixture<PagarImpuesto>, v: Record<string, unknown>) {
  f.componentInstance.form.patchValue(v);
  f.componentInstance.form.markAllAsTouched();
  await estabilizar(f);
}

describe('PagarImpuesto (HU09c)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  let navegar: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    ruta.snapshot.paramMap = convertToParamMap({ id: '100' });
    await TestBed.configureTestingModule({ imports: [AppModule], providers: [{ provide: ActivatedRoute, useValue: ruta }] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });
  afterEach(() => vi.unstubAllGlobals());

  it('muestra el cargo (ítem, residencia, período, vencimiento e importe) y trae sus datos del servidor', async () => {
    servidor();
    const f = await abrir();
    expect(texto(f)).toContain('Pagar impuesto o servicio');
    expect(texto(f)).toContain('Luz');
    expect(texto(f)).toContain('Residencia demo 1');
    expect(texto(f)).toContain('03/2027');
    expect(texto(f)).toContain('20/03/2027');
    expect(texto(f)).toContain('$ 120,00');
    expect(pedidos.some((p) => p.url.startsWith('/api/charges/to-pay'))).toBe(true);
    expect(pedidos.some((p) => p.url.startsWith('/api/cash-operations/disponibles'))).toBe(true);
  });

  it('arranca con la unidad del servicio, la fecha de hoy y el importe del cargo', async () => {
    servidor();
    const f = await abrir();
    const v = f.componentInstance.form.getRawValue();
    expect(v.businessUnitId).toBe(1);
    expect(v.amount).toBe('120,00');
    expect(v.currencyId).toBe(1);
    expect(v.paymentDate).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  });

  it('ofrece solo operaciones de egreso', async () => {
    servidor();
    const f = await abrir();
    expect(f.componentInstance.operaciones().map((o) => o.id)).toEqual([20, 21]);
  });

  it('paga en efectivo: pide la planilla, envía el pago, avisa y vuelve a Impuestos', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { cashOperationId: 20 });
    expect(texto(f)).toContain('Nº de planilla');
    expect(boton(f, 'Pagar')!.disabled).toBe(true);
    await completar(f, { receiptNumber: ' P-77 ', paidTo: 'Empresa demo', paymentDate: '2027-03-18' });
    boton(f, 'Pagar')!.click();
    await estabilizar(f);
    const post = pedidos.find((p) => p.metodo === 'POST')!;
    expect(post.url).toBe('/api/charges/100/pay');
    expect(post.cuerpo).toEqual({ businessUnitId: 1, cashOperationId: 20, currencyId: 1, paymentDate: '2027-03-18', amount: 120, bankAccountId: null, receiptNumber: 'P-77', paidTo: 'Empresa demo', observations: null });
    expect(cartel).toHaveBeenCalled();
    expect(navegar).toHaveBeenCalledWith('/impuestos');
  });

  it('paga por banco: pide la cuenta bancaria y deja la planilla opcional', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { cashOperationId: 21 });
    expect(texto(f)).toContain('Cuenta bancaria');
    expect(boton(f, 'Pagar')!.disabled).toBe(true);
    await completar(f, { bankAccountId: 5, observations: ' Pago de luz ' });
    expect(boton(f, 'Pagar')!.disabled).toBe(false);
    boton(f, 'Pagar')!.click();
    await estabilizar(f);
    const cuerpo = pedidos.find((p) => p.metodo === 'POST')!.cuerpo;
    expect(cuerpo).toMatchObject({ cashOperationId: 21, bankAccountId: 5, receiptNumber: null, observations: 'Pago de luz' });
  });

  it('no admite pagar menos que el cargo (no hay pago parcial) y lo dice', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { cashOperationId: 20, receiptNumber: 'P-1', amount: '119,99' });
    expect(texto(f)).toContain('El importe no puede ser menor al del cargo ($ 120,00)');
    expect(boton(f, 'Pagar')!.disabled).toBe(true);
    await completar(f, { amount: '120,00' });
    expect(boton(f, 'Pagar')!.disabled).toBe(false);
  });

  it('un importe mayor se admite y avisa que la diferencia queda como interés del cargo', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { cashOperationId: 20, receiptNumber: 'P-1', amount: '130,50' });
    expect(boton(f, 'Pagar')!.disabled).toBe(false);
    expect(texto(f)).toContain('La diferencia de $ 10,50 se registra como interés de este cargo');
  });

  it('rechaza importe vacío, en cero o con más de dos decimales', async () => {
    servidor();
    const f = await abrir();
    for (const malo of ['', '0', '12,345', 'abc']) {
      await completar(f, { cashOperationId: 20, receiptNumber: 'P-1', amount: malo });
      expect(boton(f, 'Pagar')!.disabled, malo).toBe(true);
    }
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
  });

  it('exige la fecha de pago y limita el concepto y el «pagar a»', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { cashOperationId: 20, receiptNumber: 'P-1', paymentDate: '' });
    expect(boton(f, 'Pagar')!.disabled).toBe(true);
    expect(el(f).querySelector('input[formcontrolname=paidTo]')!.getAttribute('maxlength')).toBe('100');
    expect(el(f).querySelector('textarea[formcontrolname=observations]')!.getAttribute('maxlength')).toBe('500');
    expect(el(f).querySelector('input[formcontrolname=receiptNumber]')!.getAttribute('maxlength')).toBe('20');
  });

  it('un segundo clic mientras se envía no manda otro pago', async () => {
    servidor();
    const f = await abrir();
    await completar(f, { cashOperationId: 20, receiptNumber: 'P-1' });
    const b = boton(f, 'Pagar')!;
    b.click(); b.click();
    await estabilizar(f);
    expect(pedidos.filter((p) => p.metodo === 'POST')).toHaveLength(1);
  });

  it('si el servidor rechaza, muestra su mensaje (junto al campo si lo trae) y no sale de la pantalla', async () => {
    servidor({ estado: 400, cuerpo: { mensaje: 'La fecha no puede ser posterior a un año', errores: [{ campo: 'paymentDate', mensaje: 'La fecha no puede ser posterior a un año' }] } });
    const f = await abrir();
    await completar(f, { cashOperationId: 20, receiptNumber: 'P-1' });
    boton(f, 'Pagar')!.click();
    await estabilizar(f);
    expect(texto(f)).toContain('La fecha no puede ser posterior a un año');
    expect(cartel).toHaveBeenCalled();
    expect(navegar).not.toHaveBeenCalled();
  });

  it('un 409 (ya pagado) muestra el cartel del servidor y no sale de la pantalla', async () => {
    servidor({ estado: 409, cuerpo: { mensaje: 'El cargo ya está pagado' } });
    const f = await abrir();
    await completar(f, { cashOperationId: 20, receiptNumber: 'P-1' });
    boton(f, 'Pagar')!.click();
    await estabilizar(f);
    expect(cartel.mock.calls.at(-1)![0]).toContain('El cargo ya está pagado');
    expect(navegar).not.toHaveBeenCalled();
  });

  it('si el cargo ya no está pendiente lo dice, no muestra el formulario y ofrece volver', async () => {
    servidor(undefined, [OTRO]);
    const f = await abrir();
    expect(texto(f)).toContain('El cargo no está pendiente de pago');
    expect(el(f).querySelector('form')).toBeNull();
    expect(texto(f)).toContain('Volver a Impuestos y servicios');
  });

  it('si el cargo no está en la primera página de «Para pagar», lo busca en las siguientes', async () => {
    servidor();
    const base = globalThis.fetch;
    vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
      if (url.startsWith('/api/charges/to-pay')) {
        pedidos.push({ metodo: 'GET', url });
        const pagina = Number(new URL(url, 'http://x').searchParams.get('pagina') ?? '1');
        const items = pagina === 1 ? Array.from({ length: 100 }, (_, i) => ({ ...OTRO, id: 500 + i })) : [CARGO];
        return new Response(JSON.stringify({ items, total: 101, pagina, tamano: 100 }), { status: 200 });
      }
      return base(url, init);
    });
    const f = await abrir();
    expect(texto(f)).not.toContain('El cargo no está pendiente de pago');
    expect(f.componentInstance.cargo()?.id).toBe(100);
    expect(pedidos.filter((p) => p.url.startsWith('/api/charges/to-pay')).map((p) => p.url)).toEqual(
      expect.arrayContaining([expect.stringContaining('pagina=2')]));
  });

  it('un id inválido no pide nada y dice que el cargo no está pendiente', async () => {
    servidor();
    ruta.snapshot.paramMap = convertToParamMap({ id: 'abc' });
    const f = await abrir();
    expect(texto(f)).toContain('El cargo no está pendiente de pago');
    expect(pedidos.filter((p) => p.url.startsWith('/api/charges'))).toHaveLength(0);
  });

  it('sin permiso de modificar no muestra el formulario', async () => {
    servidor();
    const f = await abrir(SOLO_VER);
    expect(texto(f)).toContain('No tenés permiso para registrar pagos');
    expect(el(f).querySelector('form')).toBeNull();
  });
});
