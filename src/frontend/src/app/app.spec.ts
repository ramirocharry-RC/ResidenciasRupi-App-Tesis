import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { AppModule } from './app-module';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AuthService } from './core/auth.service';
import { Router } from '@angular/router';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  it('muestra el formulario de inicio de sesión sin sesión', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).querySelector('app-login')).toBeTruthy();
  });

  it('muestra solo los módulos permitidos tras iniciar sesión', async () => {
    const auth = TestBed.inject(AuthService);
    auth.sesion.set({ usuario: 'lectura_test', esAdministrador: false,
      modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] });
    const fixture = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/');
    await fixture.whenStable();
    const texto = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(texto).toContain('caja: solo ver');
    expect(texto).not.toContain('informes');
  });

  it('tras iniciar sesión cada módulo es una pantalla (ruta) propia y no todas juntas', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'lectura_test', esAdministrador: false,
      modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] });
    const fixture = TestBed.createComponent(App);
    const raiz = fixture.nativeElement as HTMLElement;
    await TestBed.inject(Router).navigateByUrl('/');
    await fixture.whenStable();
    expect(raiz.querySelector('app-caja')).toBeNull();
    const enlaces = Array.from(raiz.querySelectorAll('nav a')).map((a) => a.textContent?.trim());
    expect(enlaces).toEqual(['Inicio', 'Caja']);
    await TestBed.inject(Router).navigateByUrl('/caja');
    await fixture.whenStable();
    expect(raiz.querySelector('app-caja')).toBeTruthy();
    expect(raiz.querySelector('app-residencias')).toBeNull();
  });

  it('por la URL no se entra a una pantalla sin permiso: vuelve al inicio', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'lectura_test', esAdministrador: false,
      modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] });
    const fixture = TestBed.createComponent(App);
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/usuarios');
    await fixture.whenStable();
    expect(router.url).toBe('/');
    await router.navigateByUrl('/no-existe');
    expect(router.url).toBe('/');
  });

  it('el Administrador ve todas las entradas del menú', async () => {
    TestBed.inject(AuthService).sesion.set({ usuario: 'admin_test', esAdministrador: true, modulos: [] });
    const fixture = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/');
    await fixture.whenStable();
    const enlaces = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('nav a')).map((a) => a.textContent?.trim());
    expect(enlaces).toEqual(['Inicio', 'Usuarios', 'Residencias', 'Habitaciones', 'Residentes', 'Alta de residente', 'Reservas', 'Cuotas', 'Caja', 'Impuestos', 'Informes', 'Empleados', 'Configuración', 'Historial']);
  });

  it('el cartel es efímero: usa un snackbar con duración (5 s, también los errores)', () => {
    const snack = TestBed.inject(MatSnackBar);
    const abrir = vi.spyOn(snack, 'open');
    const auth = TestBed.inject(AuthService);
    auth.mostrar({ tipo: 'ok', texto: 'Se creó el usuario' });
    auth.mostrar({ tipo: 'error', texto: 'Usuario o contraseña incorrectos' });
    expect(abrir.mock.calls[0][2]?.duration).toBe(5000);
    expect(abrir.mock.calls[1][0]).toContain('incorrectos');
    expect(abrir.mock.calls[1][2]?.duration).toBe(5000);
  });

  it('el cartel aparece arriba: no tapa los campos de los formularios (sobre todo en el celular)', () => {
    const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    TestBed.inject(AuthService).mostrar({ tipo: 'ok', texto: 'Sesión iniciada: admin' });
    expect(abrir.mock.calls[0][2]?.verticalPosition).toBe('top');
  });

  it('sin conexión muestra un mensaje amable y no un error técnico', async () => {
    vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')));
    try {
      const auth = TestBed.inject(AuthService);
      const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
      expect(await auth.iniciarSesion('admin_demo', 'x')).toBe(false);
      expect(abrir.mock.calls[0][0]).toContain('No se pudo conectar');
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('el doble clic envía un solo pedido y el botón queda deshabilitado mientras guarda', async () => {
    let pedidos = 0;
    let liberar!: () => void;
    vi.stubGlobal('fetch', (url: string) => {
      if (String(url).includes('/api/auth/sesion')) return Promise.resolve(new Response('{}', { status: 401 })); // restauración al arrancar
      pedidos++;
      return new Promise((resolver) => {
        liberar = () => resolver(new Response(JSON.stringify({ mensaje: 'x' }), { status: 401 }));
      });
    });
    try {
      const auth = TestBed.inject(AuthService);
      const a = auth.iniciarSesion('admin_demo', 'x');
      const b = auth.iniciarSesion('admin_demo', 'x');
      expect(pedidos).toBe(1);
      expect(auth.ocupado()).toBe(true);
      liberar();
      await Promise.all([a, b]);
      expect(auth.ocupado()).toBe(false);
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('al salir avisa al servidor para que invalide el token', async () => {
    const llamadas: string[] = [];
    vi.stubGlobal('fetch', (url: string) => { llamadas.push(url); return Promise.resolve(new Response(null, { status: 204 })); });
    try {
      const auth = TestBed.inject(AuthService);
      auth.sesion.set({ usuario: 'u', esAdministrador: false, modulos: [] });
      await auth.cerrarSesion();
      expect(llamadas).toContain('/api/auth/logout');
      expect(auth.sesion()).toBeNull();
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('los pedidos viajan con la cookie de sesión y el encabezado anti-CSRF, sin Authorization', async () => {
    let init: RequestInit | undefined;
    vi.stubGlobal('fetch', (_url: string, i: RequestInit) => { init = i; return Promise.resolve(new Response('{}', { status: 401 })); });
    try {
      await TestBed.inject(AuthService).iniciarSesion('admin_demo', 'x');
      expect(init?.credentials).toBe('same-origin');
      const h = init?.headers as Record<string, string>;
      expect(h['X-Rupi-Csrf']).toBe('1');
      expect(h['Authorization']).toBeUndefined();
    } finally {
      vi.unstubAllGlobals();
    }
  });
});
