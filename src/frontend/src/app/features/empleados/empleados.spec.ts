import { Router } from '@angular/router';
import { TestBed, ComponentFixture } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../../app';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { Empleados } from './empleados';

/**
 * Pantalla P-12 Ficha de empleados (HU16). Datos de prueba inventados.
 * El servidor se simula reemplazando fetch (como en app.spec.ts): cada pedido queda anotado en `pedidos`.
 */
interface Pedido { metodo: string; url: string; cuerpo: unknown; csrf: string | null; }
type Respuesta = { estado: number; cuerpo?: unknown } | Promise<{ estado: number; cuerpo?: unknown }>;

const ANA = { id: 1, firstName: 'Ana', lastName: 'Demo', documentNumber: '30111222', phone: '351-555-0101',
  position: 'Recepción', isActive: true };
const MANT = { id: 2, firstName: 'Equipo', lastName: 'Mantenimiento', documentNumber: null, phone: null,
  position: 'Mantenimiento', isActive: true };
const BETO = { id: 3, firstName: 'Beto', lastName: 'Prueba', documentNumber: '28999000', phone: null,
  position: null, isActive: false };

const ADMIN: Sesion = { usuario: 'admin_demo', esAdministrador: true, modulos: [] };

let pedidos: Pedido[];

/** Simula el backend: `responder` decide la respuesta de cada pedido; la lista responde con los tres empleados. */
function servidor(responder: (p: Pedido) => Respuesta | undefined = () => undefined) {
  pedidos = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const headers = (init?.headers ?? {}) as Record<string, string>;
    const p: Pedido = { metodo: init?.method ?? 'GET', url, cuerpo: init?.body ? JSON.parse(String(init.body)) : undefined,
      csrf: headers['X-Rupi-Csrf'] ?? null };
    pedidos.push(p);
    const r = await (responder(p) ?? (p.metodo === 'GET' && url.startsWith('/api/empleados?')
      ? { estado: 200, cuerpo: { items: [BETO, ANA, MANT], total: 3, pagina: 1, tamano: 100 } } : { estado: 500, cuerpo: { mensaje: 'no esperado' } }));
    return new Response(r.cuerpo === undefined ? null : JSON.stringify(r.cuerpo), { status: r.estado });
  });
}

async function estabilizar(f: ComponentFixture<unknown>) {
  for (let i = 0; i < 3; i++) {
    await new Promise((r) => setTimeout(r, 0));
    await f.whenStable();
    f.detectChanges();
  }
}

function el(f: ComponentFixture<unknown>) { return f.nativeElement as HTMLElement; }

function boton(raiz: Element, texto: string): HTMLButtonElement {
  const b = Array.from(raiz.querySelectorAll('button')).find((x) => x.textContent?.trim() === texto);
  if (!b) throw new Error(`No hay botón "${texto}"`);
  return b as HTMLButtonElement;
}

function fila(f: ComponentFixture<unknown>, texto: string): HTMLTableRowElement {
  const tr = Array.from(el(f).querySelectorAll('tbody tr')).find((x) => x.textContent?.includes(texto));
  if (!tr) throw new Error(`No hay fila con "${texto}"`);
  return tr as HTMLTableRowElement;
}

function escribir(f: ComponentFixture<unknown>, campo: string, valor: string) {
  const input = el(f).querySelector(`[formControlName=${campo}]`) as HTMLInputElement;
  input.value = valor;
  input.dispatchEvent(new Event('input'));
  input.dispatchEvent(new Event('blur'));
  f.detectChanges();
}

function junto(f: ComponentFixture<unknown>, campo: string): string {
  const input = el(f).querySelector(`[formControlName=${campo}]`) as HTMLElement;
  return input.closest('mat-form-field')?.textContent ?? '';
}

async function abrir(sesion: Sesion = ADMIN) {
  TestBed.inject(AuthService).sesion.set(sesion);
  const f = TestBed.createComponent(Empleados);
  await estabilizar(f);
  return f;
}

describe('P-12 Ficha de empleados (HU16)', () => {
  let cartel: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    cartel = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
  });

  afterEach(() => vi.unstubAllGlobals());

  it('muestra la lista de empleados (Apellido, Nombre, Documento, Teléfono, Cargo, Estado) por la cookie de la sesión con X-Rupi-Csrf', async () => {
    servidor();
    const f = await abrir();
    const lista = pedidos.find((p) => p.metodo === 'GET' && p.url.startsWith('/api/empleados?'));
    expect(lista?.csrf).toBe('1');
    expect(lista?.url).toContain('pagina=1');
    const texto = fila(f, 'Demo').textContent ?? '';
    for (const dato of ['Demo', 'Ana', '30111222', '351-555-0101', 'Recepción', 'Activo']) expect(texto).toContain(dato);
    expect(fila(f, 'Prueba').textContent).toContain('Inactivo');
    expect(el(f).querySelectorAll('tbody tr').length).toBe(3);
  });

  it('el buscador pide la búsqueda al servidor (buscar=) desde la página 1, sin filtrar en el cliente', async () => {
    servidor((p) => p.url.includes('buscar=ana')
      ? { estado: 200, cuerpo: { items: [ANA], total: 1, pagina: 1, tamano: 20 } } : undefined);
    const f = await abrir();
    escribir(f, 'buscar', 'ana');
    await new Promise((r) => setTimeout(r, 400));
    await estabilizar(f);
    const ultimo = pedidos.filter((p) => p.metodo === 'GET').at(-1);
    expect(ultimo?.url).toContain('buscar=ana');
    expect(ultimo?.url).toContain('pagina=1');
    expect(el(f).querySelectorAll('tbody tr').length).toBe(1);
    expect(fila(f, 'Demo')).toBeTruthy();
  });

  it('sin resultados en el servidor muestra "No hay empleados que coincidan"', async () => {
    servidor((p) => p.url.includes('buscar=')
      ? { estado: 200, cuerpo: { items: [], total: 0, pagina: 1, tamano: 20 } } : undefined);
    const f = await abrir();
    escribir(f, 'buscar', 'nadie así');
    await new Promise((r) => setTimeout(r, 400));
    await estabilizar(f);
    expect(el(f).textContent).toContain('No hay empleados que coincidan');
  });

  it('con más de 20 empleados muestra la página y "Siguiente" pide la página 2 al servidor', async () => {
    servidor((p) => p.metodo === 'GET' && p.url.startsWith('/api/empleados?')
      ? { estado: 200, cuerpo: { items: [ANA], total: 45, pagina: p.url.includes('pagina=2') ? 2 : 1, tamano: 20 } } : undefined);
    const f = await abrir();
    expect(el(f).textContent).toContain('Página 1 de 3');
    expect(boton(el(f), 'Anterior').disabled).toBe(true);
    boton(el(f), 'Siguiente').click();
    await estabilizar(f);
    expect(pedidos.filter((p) => p.metodo === 'GET').at(-1)?.url).toContain('pagina=2');
    expect(el(f).textContent).toContain('Página 2 de 3');
  });

  it('valida el formulario: nombre y apellido obligatorios (solo espacios cuenta como vacío) y largos del esquema', async () => {
    servidor();
    const f = await abrir();
    boton(el(f), 'Nuevo').click();
    f.detectChanges();
    const guardar = boton(el(f), 'Guardar');
    expect(guardar.disabled).toBe(true);
    escribir(f, 'firstName', '   ');
    expect(junto(f, 'firstName')).toContain('El nombre es obligatorio');
    escribir(f, 'lastName', '');
    expect(junto(f, 'lastName')).toContain('El apellido es obligatorio');
    escribir(f, 'firstName', 'Ana');
    escribir(f, 'lastName', 'Demo');
    expect(guardar.disabled).toBe(false);
    escribir(f, 'documentNumber', '1'.repeat(21));
    expect(guardar.disabled).toBe(true);
    const largos: Record<string, number> = { firstName: 60, lastName: 60, documentNumber: 20, phone: 30, position: 60 };
    for (const [campo, largo] of Object.entries(largos)) {
      expect((el(f).querySelector(`input[formControlName=${campo}]`) as HTMLInputElement).maxLength).toBe(largo);
    }
    expect(pedidos.some((p) => p.metodo !== 'GET')).toBe(false);
  });

  it('muestra el error del backend junto al campo que lo causó (errores[{campo, mensaje}])', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 400, cuerpo: { mensaje: 'El teléfono admite hasta 30 caracteres',
      errores: [{ campo: 'phone', mensaje: 'El teléfono admite hasta 30 caracteres' }] } } : undefined);
    const f = await abrir();
    boton(el(f), 'Nuevo').click();
    f.detectChanges();
    escribir(f, 'firstName', 'Ana');
    escribir(f, 'lastName', 'Demo');
    escribir(f, 'phone', '351');
    boton(el(f), 'Guardar').click();
    await estabilizar(f);
    expect(junto(f, 'phone')).toContain('El teléfono admite hasta 30 caracteres');
    expect(junto(f, 'firstName')).not.toContain('teléfono');
    expect(el(f).querySelector('[formControlName=firstName]')).not.toBeNull(); // el formulario sigue abierto
  });

  it('al guardar muestra el cartel con el mensaje del backend, envía los datos y vuelve a cargar la lista', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 201, cuerpo: { id: 9, mensaje: 'Se guardó la ficha de Ana Demo' } } : undefined);
    const f = await abrir();
    boton(el(f), 'Nuevo').click();
    f.detectChanges();
    escribir(f, 'firstName', 'Ana');
    escribir(f, 'lastName', 'Demo');
    escribir(f, 'documentNumber', '30111222');
    boton(el(f), 'Guardar').click();
    await estabilizar(f);
    const alta = pedidos.find((p) => p.metodo === 'POST');
    expect(alta?.url).toBe('/api/empleados');
    expect(alta?.cuerpo).toEqual({ firstName: 'Ana', lastName: 'Demo', documentNumber: '30111222', phone: '', position: '' });
    const ultimo = cartel.mock.calls.at(-1)!;
    expect(ultimo[0]).toBe('Se guardó la ficha de Ana Demo');
    expect(ultimo[2]?.panelClass).toBe('cartel-ok');
    expect(pedidos.filter((p) => p.metodo === 'GET').length).toBe(2);
    expect(el(f).querySelector('[formControlName=firstName]')).toBeNull(); // el formulario se cierra
  });

  it('un empleado repetido se rechaza con el cartel rojo "Ya existe un empleado con ese DNI"', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 409, cuerpo: { mensaje: 'Ya existe un empleado con ese DNI' } } : undefined);
    const f = await abrir();
    boton(el(f), 'Nuevo').click();
    f.detectChanges();
    escribir(f, 'firstName', 'Otra');
    escribir(f, 'lastName', 'Persona');
    escribir(f, 'documentNumber', '30111222');
    boton(el(f), 'Guardar').click();
    await estabilizar(f);
    const ultimo = cartel.mock.calls.at(-1)!;
    expect(ultimo[0]).toBe('Ya existe un empleado con ese DNI');
    expect(ultimo[2]?.panelClass).toBe('cartel-error');
    expect(el(f).querySelector('[formControlName=firstName]')).not.toBeNull();
  });

  it('el DNI se envía solo con dígitos: 4.192.420 viaja como 4192420', async () => {
    servidor((p) => p.metodo === 'POST' ? { estado: 201, cuerpo: { id: 9, mensaje: 'Se guardó la ficha de Ana Demo' } } : undefined);
    const f = await abrir();
    boton(el(f), 'Nuevo').click();
    f.detectChanges();
    escribir(f, 'firstName', 'Ana');
    escribir(f, 'lastName', 'Demo');
    escribir(f, 'documentNumber', ' 4.192.420 ');
    boton(el(f), 'Guardar').click();
    await estabilizar(f);
    expect((pedidos.find((p) => p.metodo === 'POST')?.cuerpo as { documentNumber: string }).documentNumber).toBe('4192420');
  });

  it('un documento sin ningún número se señala en el campo y no se envía', async () => {
    servidor();
    const f = await abrir();
    boton(el(f), 'Nuevo').click();
    f.detectChanges();
    escribir(f, 'firstName', 'Ana');
    escribir(f, 'lastName', 'Demo');
    escribir(f, 'documentNumber', 'abc.-');
    expect(junto(f, 'documentNumber')).toContain('El documento debe tener números');
    expect(boton(el(f), 'Guardar').disabled).toBe(true);
    expect(pedidos.some((p) => p.metodo !== 'GET')).toBe(false);
  });

  it('el doble clic en Guardar envía un solo pedido y el botón queda deshabilitado mientras guarda', async () => {
    let liberar!: () => void;
    servidor((p) => p.metodo === 'POST'
      ? new Promise((r) => { liberar = () => r({ estado: 201, cuerpo: { id: 9, mensaje: 'Se guardó la ficha de Ana Demo' } }); })
      : undefined);
    const f = await abrir();
    boton(el(f), 'Nuevo').click();
    f.detectChanges();
    escribir(f, 'firstName', 'Ana');
    escribir(f, 'lastName', 'Demo');
    const guardar = boton(el(f), 'Guardar');
    guardar.click();
    await estabilizar(f);
    guardar.click();
    const segundo = f.componentInstance.guardar(); // aunque llegue el evento, no se envía de nuevo
    await estabilizar(f);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
    expect(guardar.disabled).toBe(true);
    liberar();
    await segundo;
    await estabilizar(f);
    expect(pedidos.filter((p) => p.metodo === 'POST').length).toBe(1);
  });

  it('Editar carga la ficha en el formulario y guarda con PUT /api/empleados/{id}', async () => {
    servidor((p) => p.metodo === 'PUT' ? { estado: 200, cuerpo: { id: 1, mensaje: 'Se modificó la ficha de Ana Demo' } } : undefined);
    const f = await abrir();
    boton(fila(f, 'Demo'), 'Editar').click();
    f.detectChanges();
    expect((el(f).querySelector('[formControlName=documentNumber]') as HTMLInputElement).value).toBe('30111222');
    escribir(f, 'phone', '351-555-0199');
    boton(el(f), 'Guardar').click();
    await estabilizar(f);
    const cambio = pedidos.find((p) => p.metodo === 'PUT');
    expect(cambio?.url).toBe('/api/empleados/1');
    expect(cambio?.cuerpo).toEqual({ firstName: 'Ana', lastName: 'Demo', documentNumber: '30111222',
      phone: '351-555-0199', position: 'Recepción' });
    expect(cartel.mock.calls.at(-1)![0]).toBe('Se modificó la ficha de Ana Demo');
  });

  it('Inactivar pide confirmación; Cancelar no envía nada y confirmar envía y muestra el cartel', async () => {
    servidor((p) => p.metodo === 'POST' && p.url === '/api/empleados/1/inactivar'
      ? { estado: 200, cuerpo: { id: 1, mensaje: 'Se inactivó la ficha de Ana Demo' } } : undefined);
    const f = await abrir();
    expect(() => boton(fila(f, 'Prueba'), 'Inactivar')).toThrow(); // una ficha inactiva no se vuelve a inactivar
    boton(fila(f, 'Demo'), 'Inactivar').click();
    f.detectChanges();
    expect(el(f).textContent).toContain('¿Inactivar la ficha de Ana Demo?');
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);
    boton(el(f), 'Cancelar').click();
    f.detectChanges();
    expect(el(f).textContent).not.toContain('¿Inactivar la ficha de Ana Demo?');
    expect(pedidos.some((p) => p.metodo === 'POST')).toBe(false);

    boton(fila(f, 'Demo'), 'Inactivar').click();
    f.detectChanges();
    boton(el(f).querySelector('[role=alertdialog]')!, 'Sí, inactivar').click();
    await estabilizar(f);
    expect(pedidos.filter((p) => p.metodo === 'POST').map((p) => p.url)).toEqual(['/api/empleados/1/inactivar']);
    expect(cartel.mock.calls.at(-1)![0]).toBe('Se inactivó la ficha de Ana Demo');
    expect(pedidos.filter((p) => p.metodo === 'GET').length).toBe(2);
  });

  it('con solo permiso de ver: ve la lista pero no Nuevo, Editar ni Inactivar', async () => {
    servidor();
    const f = await abrir({ usuario: 'lectura_test', esAdministrador: false,
      modulos: [{ moduleCode: 'empleados', canView: true, canModify: false }] });
    expect(el(f).querySelectorAll('tbody tr').length).toBe(3);
    const botones = Array.from(el(f).querySelectorAll('button')).map((b) => b.textContent?.trim());
    expect(botones).not.toContain('Nuevo');
    expect(botones).not.toContain('Editar');
    expect(botones).not.toContain('Inactivar');
  });

  it('la pantalla aparece para el Administrador o con permiso en empleados, y no para otros módulos', async () => {
    servidor();
    const auth = TestBed.inject(AuthService);
    const casos: [Sesion, boolean][] = [
      [ADMIN, true],
      [{ usuario: 'u', esAdministrador: false, modulos: [{ moduleCode: 'empleados', canView: true, canModify: false }] }, true],
      [{ usuario: 'u', esAdministrador: false, modulos: [{ moduleCode: 'caja', canView: true, canModify: true }] }, false],
    ];
    for (const [sesion, visible] of casos) {
      auth.sesion.set(null);
      await TestBed.inject(Router).navigateByUrl('/');
      auth.sesion.set(sesion);
      const f = TestBed.createComponent(App);
      await TestBed.inject(Router).navigateByUrl('/empleados');
      await estabilizar(f);
      expect(el(f).querySelector('app-empleados') !== null).toBe(visible);
      f.destroy();
    }
  });
});
