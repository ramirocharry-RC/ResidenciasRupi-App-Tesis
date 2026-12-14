import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AppModule } from './app-module';
import { RUTAS } from './app-routing.module';
import { AuthService, Sesion } from './auth.service';

/** Rutas y guardas (nav-mapa.mmd): una pantalla por ruta, protegida, y la desconocida vuelve al inicio. */
const admin: Sesion = { usuario: 'admin_test', esAdministrador: true, modulos: [] };
const solo = (moduleCode: string, canModify = false): Sesion =>
  ({ usuario: 'u_test', esAdministrador: false, modulos: [{ moduleCode, canView: true, canModify }] });

describe('Rutas de la aplicación', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  it('hay una ruta por pantalla del mapa de navegación, cada una con su guarda', () => {
    const paths = RUTAS.filter((r) => r.path !== '**').map((r) => r.path);
    expect(paths).toEqual(['', 'usuarios', 'residencias', 'habitaciones', 'residentes/alta', 'reservas', 'caja', 'impuestos', 'empleados', 'configuracion', 'historial']);
    for (const r of RUTAS.filter((x) => x.path && x.path !== '**')) expect(r.canActivate?.length, r.path).toBe(1);
    expect(RUTAS.every((r) => !r.title || typeof r.title === 'string')).toBe(true);
  });

  it('sin sesión ninguna ruta protegida se abre: queda en el inicio', async () => {
    const router = TestBed.inject(Router);
    for (const ruta of ['/caja', '/usuarios', '/residentes/alta']) {
      await router.navigateByUrl(ruta);
      expect(router.url, ruta).toBe('/');
    }
  });

  it('el Administrador entra a todas las rutas', async () => {
    TestBed.inject(AuthService).sesion.set(admin);
    const router = TestBed.inject(Router);
    for (const r of RUTAS.filter((x) => x.path && x.path !== '**')) {
      await router.navigateByUrl('/' + r.path);
      expect(router.url).toBe('/' + r.path);
    }
  });

  it('un usuario de un solo módulo entra a su ruta y no a las demás', async () => {
    TestBed.inject(AuthService).sesion.set(solo('caja'));
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/caja');
    expect(router.url).toBe('/caja');
    for (const ruta of ['/usuarios', '/residencias', '/habitaciones', '/reservas', '/impuestos', '/empleados', '/configuracion', '/historial', '/residentes/alta']) {
      await router.navigateByUrl(ruta);
      expect(router.url, ruta).toBe('/');
    }
  });

  it('"ver" no alcanza para el alta de residente: pide "modificar" en residentes', async () => {
    const auth = TestBed.inject(AuthService);
    const router = TestBed.inject(Router);
    auth.sesion.set(solo('residentes', false));
    await router.navigateByUrl('/residentes/alta');
    expect(router.url).toBe('/');
    auth.sesion.set(solo('residentes', true));
    await router.navigateByUrl('/residentes/alta');
    expect(router.url).toBe('/residentes/alta');
  });

  it('una ruta desconocida vuelve al inicio', async () => {
    TestBed.inject(AuthService).sesion.set(admin);
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/no-existe');
    expect(router.url).toBe('/');
  });
});
