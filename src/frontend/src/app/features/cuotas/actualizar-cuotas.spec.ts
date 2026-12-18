import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { ActualizarCuotas } from './actualizar-cuotas';
import { aIso, hoyEnCordoba } from '../../shared/fecha';

/** Pantalla de actualizar cuotas en bloque (HU02b): listado previo, confirmación explícita y POST con los ids vistos. Datos inventados. */
interface Pedido { metodo: string; url: string; cuerpo?: Record<string, unknown>; }

const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };
const SOLO_VER: Sesion = { usuario: 'lector', esAdministrador: false, modulos: [{ moduleCode: 'cuotas', canView: true, canModify: false }] as Sesion['modulos'] };
const PREVIO = { items: [{ id: 4, residentName: 'Demo, Ana', monthlyFeeAmount: 300 }, { id: 7, residentName: 'Prueba, Beto', monthlyFeeAmount: 300 }],
  total: 5, pagina: 1, tamano: 2, ids: [4, 7, 9, 12, 15] };
let pedidos: Pedido[];
/** Primer día del mes de hoy en Córdoba: el período que la pantalla propone por defecto. */
const mesActual = () => aIso(new Date(hoyEnCordoba().getFullYear(), hoyEnCordoba().getMonth(), 1));

function servidor(responder: (p: Pedido) => { estado: number; cuerpo?: unknown } | undefined = () => undefined) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const p: Pedido = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined };
    pedidos.push(p);
    if (url === '/api/menu') return new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 });
    const r = responder(p) ?? { estado: 200, cuerpo: PREVIO };
    return new Response(JSON.stringify(r.cuerpo), { status: r.estado });
  });
}
async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) { await new Promise((r) => setTimeout(r, 0)); await f.whenStable(); f.detectChanges(); }
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const boton = (f: ComponentFixture<unknown>, texto: string) => Array.from(el(f).querySelectorAll('button')).find((b) => b.textContent?.trim().startsWith(texto)) as HTMLButtonElement | undefined;
const previos = () => pedidos.filter((p) => p.metodo === 'GET' && p.url.startsWith('/api/residents/fee-bulk-update/preview'));
const posts = () => pedidos.filter((p) => p.metodo === 'POST');
function escribir(f: ComponentFixture<unknown>, campo: string, valor: string) {
  const input = el(f).querySelector(`[formControlName=${campo}]`) as HTMLInputElement;
  input.value = valor; input.dispatchEvent(new Event('input')); f.detectChanges();
}
async function abrir(sesion: Sesion = ADMIN) {
  TestBed.inject(AuthService).sesion.set(sesion);
  const f = TestBed.createComponent(ActualizarCuotas);
  await estabilizar(f);
  return f;
}
async function verListado(f: ComponentFixture<unknown>, actual = '300') {
  escribir(f, 'currentAmount', actual);
  boton(f, 'Ver residentes')!.click();
  await estabilizar(f);
}

describe('ActualizarCuotas (HU02b)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });
  afterEach(() => vi.unstubAllGlobals());

  it('«Ver residentes» queda deshabilitado hasta que el valor actual sea válido y no pide nada al abrir', async () => {
    servidor();
    const f = await abrir();
    expect(previos().length).toBe(0);
    expect(boton(f, 'Ver residentes')!.disabled).toBe(true);
    escribir(f, 'currentAmount', '300,5');
    expect(boton(f, 'Ver residentes')!.disabled).toBe(false);
    escribir(f, 'currentAmount', '10000000000');
    expect(boton(f, 'Ver residentes')!.disabled).toBe(true);
    escribir(f, 'currentAmount', '0'); // ya no hay residentes con cuota 0 (decidido 18/12)
    expect(boton(f, 'Ver residentes')!.disabled).toBe(true);
    escribir(f, 'currentAmount', '0,00');
    expect(boton(f, 'Ver residentes')!.disabled).toBe(true);
    escribir(f, 'currentAmount', '1,555');
    expect(boton(f, 'Ver residentes')!.disabled).toBe(true);
  });

  it('el listado previo pide el valor actual, muestra la cantidad total y los residentes', async () => {
    servidor();
    const f = await abrir();
    await verListado(f);
    expect(previos().at(-1)?.url).toContain('currentAmount=300');
    expect(el(f).textContent).toContain('5 residentes');
    expect(el(f).textContent).toContain('Demo, Ana');
    expect(el(f).textContent).toContain('Prueba, Beto');
  });

  it('sin residentes con ese valor lo dice y no ofrece actualizar', async () => {
    servidor(() => ({ estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 20, ids: [] } }));
    const f = await abrir();
    await verListado(f, '999');
    expect(el(f).textContent).toContain('No hay residentes activos con esa cuota');
    expect(boton(f, 'Actualizar')).toBeUndefined();
  });

  it('el valor nuevo vacío, igual al actual, cero o fuera del tope no permite actualizar y explica por qué', async () => {
    servidor();
    const f = await abrir();
    await verListado(f);
    expect(boton(f, 'Actualizar')!.disabled).toBe(true);
    escribir(f, 'newAmount', '300');
    expect(boton(f, 'Actualizar')!.disabled).toBe(true);
    expect(el(f).textContent).toContain('igual al actual');
    escribir(f, 'newAmount', '0');
    expect(boton(f, 'Actualizar')!.disabled).toBe(true);
    escribir(f, 'newAmount', '10000000000');
    expect(boton(f, 'Actualizar')!.disabled).toBe(true);
    escribir(f, 'newAmount', '310');
    expect(boton(f, 'Actualizar')!.disabled).toBe(false);
  });

  it('pide confirmación explícita antes del POST y cancelar no envía nada', async () => {
    servidor();
    const f = await abrir();
    await verListado(f);
    escribir(f, 'newAmount', '310');
    boton(f, 'Actualizar')!.click();
    await estabilizar(f);
    expect(posts().length).toBe(0);
    expect(el(f).textContent).toContain('¿Actualizar la cuota de 5 residentes de $ 300,00 a $ 310,00?');
    boton(f, 'Cancelar')!.click();
    await estabilizar(f);
    expect(posts().length).toBe(0);
    expect(boton(f, 'Confirmar')).toBeUndefined();
  });

  it('al confirmar manda el valor actual, el nuevo y TODOS los ids del listado (no solo la página), muestra el cartel y vuelve a cargar', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 200, cuerpo: { actualizados: 5, mensaje: 'Se actualizó la cuota de 5 residentes de $ 300,00 a $ 310,00. Rige para las cuotas que se generen desde ahora' } } : undefined);
    const f = await abrir();
    await verListado(f);
    escribir(f, 'newAmount', '310,50');
    boton(f, 'Actualizar')!.click();
    await estabilizar(f);
    boton(f, 'Confirmar')!.click();
    await estabilizar(f);
    expect(posts().length).toBe(1);
    expect(posts()[0].url).toBe('/api/residents/fee-bulk-update');
    expect(posts()[0].cuerpo).toEqual({ currentAmount: 300, newAmount: 310.5, expectedIds: [4, 7, 9, 12, 15], period: mesActual() });
    expect(cartel.mock.calls.at(-1)?.[0]).toContain('Se actualizó la cuota de 5 residentes');
    expect(boton(f, 'Confirmar')).toBeUndefined();
  });

  it('pide el mes del período (por defecto el actual) y lo manda en el listado y en el POST; cambiarlo descarta el listado visto', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 200, cuerpo: { actualizados: 5, cuotasActualizadas: 4, mensaje: 'ok' } } : undefined);
    const f = await abrir();
    expect(el(f).textContent).toContain('Mes del período');
    expect(el(f).textContent).toContain('Año del período');
    await verListado(f);
    expect(previos().at(-1)?.url).toContain(`period=${mesActual()}`);
    f.componentInstance.form.patchValue({ periodMonth: 3, periodYear: 2027 });
    await estabilizar(f);
    expect(boton(f, 'Actualizar')).toBeUndefined(); // el listado visto era de otro mes: hay que volver a verlo
    boton(f, 'Ver residentes')!.click();
    await estabilizar(f);
    expect(previos().at(-1)?.url).toContain('period=2027-03-01');
    escribir(f, 'newAmount', '310');
    boton(f, 'Actualizar')!.click();
    await estabilizar(f);
    boton(f, 'Confirmar')!.click();
    await estabilizar(f);
    expect(posts()[0].cuerpo).toMatchObject({ period: '2027-03-01' });
  });

  it('la confirmación dice cuántas cuotas pendientes del mes se actualizarán', async () => {
    servidor((p) => p.metodo === 'GET' ? { estado: 200, cuerpo: { ...PREVIO, cuotasPendientes: 4 } } : undefined);
    const f = await abrir();
    await verListado(f);
    escribir(f, 'newAmount', '310');
    boton(f, 'Actualizar')!.click();
    await estabilizar(f);
    const texto = el(f).textContent ?? '';
    expect(texto).toContain('4 cuotas pendientes');
    expect(texto).toContain('también la ficha');
  });

  it('ante un 409 muestra el mensaje, no reintenta y vuelve a cargar el listado', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 409, cuerpo: { mensaje: 'La lista cambió: no son los mismos residentes que viste en el listado. Volvé a pedir el listado' } } : undefined);
    const f = await abrir();
    await verListado(f);
    const antes = previos().length;
    escribir(f, 'newAmount', '310');
    boton(f, 'Actualizar')!.click();
    await estabilizar(f);
    boton(f, 'Confirmar')!.click();
    await estabilizar(f);
    expect(posts().length).toBe(1);
    expect(cartel.mock.calls.at(-1)?.[0]).toContain('La lista cambió');
    expect(previos().length).toBe(antes + 1);
    expect(boton(f, 'Confirmar')).toBeUndefined();
  });

  it('cambiar el valor actual después de ver el listado lo descarta: hay que volver a verlo antes de actualizar', async () => {
    servidor();
    const f = await abrir();
    await verListado(f);
    escribir(f, 'currentAmount', '350');
    expect(el(f).textContent).not.toContain('Demo, Ana');
    expect(boton(f, 'Actualizar')).toBeUndefined();
  });

  it('con la lista paginada, «Siguiente» pide la página 2 del mismo valor', async () => {
    servidor();
    const f = await abrir();
    await verListado(f);
    boton(f, 'Siguiente')!.click();
    await estabilizar(f);
    expect(previos().at(-1)?.url).toContain('pagina=2');
    expect(previos().at(-1)?.url).toContain('currentAmount=300');
  });

  it('con permiso solo de ver se ve el listado pero no el valor nuevo ni «Actualizar»', async () => {
    servidor();
    const f = await abrir(SOLO_VER);
    await verListado(f);
    expect(el(f).textContent).toContain('Demo, Ana');
    expect(el(f).querySelector('[formControlName=newAmount]')).toBeNull();
    expect(boton(f, 'Actualizar')).toBeUndefined();
  });

  it('con una cuota nueva inválida el campo muestra por qué «Actualizar» está deshabilitado (mat-error del campo)', async () => {
    servidor();
    const f = await abrir();
    await verListado(f);
    const mensaje = () => el(f).querySelector('app-actualizar-cuotas mat-form-field:has([formControlName=newAmount]) mat-error, mat-form-field:has([formControlName=newAmount]) mat-error')?.textContent?.trim() ?? '';
    // Vacío y sin tocar: una ayuda dice qué falta.
    expect(el(f).textContent).toContain('Ingresá la cuota nueva');
    const casos: [string, string][] = [
      ['abc', 'solo números'], ['1,555', 'hasta 2 decimales'], ['10000000000', '9.999.999.999,99'],
      ['0', 'mayor a 0'], ['-5', 'mayor a 0'], ['-0,5', 'mayor a 0'], ['300', 'igual al actual'],
    ];
    for (const [valor, texto] of casos) {
      escribir(f, 'newAmount', valor);
      await estabilizar(f);
      expect(boton(f, 'Actualizar')!.disabled, valor).toBe(true);
      expect(mensaje(), `mensaje para "${valor}"`).toContain(texto);
    }
    escribir(f, 'newAmount', '310');
    await estabilizar(f);
    expect(mensaje()).toBe('');
  });
});
