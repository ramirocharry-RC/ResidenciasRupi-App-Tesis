import { Router } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { App } from '../app';
import { AppModule } from '../app-module';
import { AuthService } from './auth.service';

/**
 * Defecto transversal de QA (informe de revisión 13/12, "Transversales"): ante un 401 del servidor
 * (token vencido o revocado) la app tiene que cerrar la sesión y volver al login con un mensaje claro.
 * Un 401 del propio login (clave incorrecta) no es una sesión vencida.
 */
describe('Sesión vencida (401 del servidor)', () => {
  const VENCIDA = 'Tu sesión venció. Ingresá de nuevo.';
  // El menú (GET /api/menu) responde bien: lo que vence en estos casos es la sesión al guardar, no al cargar la pantalla.
  const respuesta401 = (url?: unknown) => Promise.resolve(String(url).includes('/api/menu')
    ? new Response(JSON.stringify({ esAdministrador: true, modulos: [] }), { status: 200 })
    : new Response(JSON.stringify({ mensaje: 'Iniciá sesión para continuar' }), { status: 401 }));

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });
  afterEach(() => vi.unstubAllGlobals());

  const conSesion = () => {
    const auth = TestBed.inject(AuthService);
    auth.sesion.set({ usuario: 'admin_test', esAdministrador: true, modulos: [] });
    return auth;
  };

  it.each([
    ['crear usuario', (a: AuthService) => a.crearUsuario('nuevo_test', 'Clave-larga-1234')],
    ['guardar permisos', (a: AuthService) => a.asignarPermisos(7, [])],
  ])('un 401 al %s cierra la sesión, vuelve al login y avisa en español', async (_, accion) => {
    vi.stubGlobal('fetch', respuesta401);
    const auth = conSesion();
    const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    const f = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/usuarios');
    f.detectChanges();
    await f.whenStable();
    expect((f.nativeElement as HTMLElement).querySelector('app-usuarios')).not.toBeNull();

    await accion(auth);
    await f.whenStable();

    expect(auth.sesion()).toBeNull();
    expect((f.nativeElement as HTMLElement).querySelector('app-login')).not.toBeNull();
    expect((f.nativeElement as HTMLElement).querySelector('app-usuarios')).toBeNull();
    // El último cartel es el de sesión vencida (no lo pisa el mensaje de la pantalla).
    expect(abrir.mock.calls.at(-1)?.[0]).toBe(VENCIDA);
  });

  it('un 401 del propio login (clave incorrecta) no se trata como sesión vencida', async () => {
    vi.stubGlobal('fetch', () => Promise.resolve(new Response(
      JSON.stringify({ mensaje: 'Usuario o contraseña incorrectos' }), { status: 401 })));
    const auth = TestBed.inject(AuthService);
    const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');

    expect(await auth.iniciarSesion('admin_test', 'mala')).toBe(false);

    expect(abrir.mock.calls.map((c) => c[0])).toEqual(['Usuario o contraseña incorrectos']);
    expect(auth.sesion()).toBeNull();
  });

  it('un 403 (sin permiso) no cierra la sesión: solo muestra el cartel', async () => {
    vi.stubGlobal('fetch', () => Promise.resolve(new Response(
      JSON.stringify({ mensaje: 'No tenés permiso para esta acción' }), { status: 403 })));
    const auth = conSesion();
    const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');

    await auth.crearUsuario('nuevo_test', 'Clave-larga-1234');

    expect(auth.sesion()).not.toBeNull();
    expect(abrir.mock.calls.at(-1)?.[0]).toBe('No tenés permiso para esta acción');
  });
});
