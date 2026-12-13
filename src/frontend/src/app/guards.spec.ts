import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, UrlTree, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { AuthService } from './auth.service';
import { guardaAdministrador, guardaModulo, guardaSesion } from './guards';

describe('guardas de ruta', () => {
  const ruta = {} as ActivatedRouteSnapshot;
  const estado = {} as RouterStateSnapshot;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    auth = TestBed.inject(AuthService);
  });

  const ejecutar = (g: ReturnType<typeof guardaModulo>) => TestBed.runInInjectionContext(() => g(ruta, estado));
  const sesion = (esAdministrador: boolean, modulos: { moduleCode: string; canView: boolean; canModify: boolean }[] = []) =>
    auth.sesion.set({ token: 't', usuario: 'u', esAdministrador, modulos });

  it('sin sesión, toda ruta protegida redirige al inicio', () => {
    for (const g of [guardaSesion, guardaAdministrador, guardaModulo('caja', 'ver')]) {
      const r = ejecutar(g);
      expect(r).toBeInstanceOf(UrlTree);
      expect(TestBed.inject(Router).serializeUrl(r as UrlTree)).toBe('/');
    }
  });

  it('con sesión, guardaSesion deja pasar', () => {
    sesion(false);
    expect(ejecutar(guardaSesion)).toBe(true);
  });

  it('guardaAdministrador solo deja pasar al administrador', () => {
    sesion(false);
    expect(ejecutar(guardaAdministrador)).toBeInstanceOf(UrlTree);
    sesion(true);
    expect(ejecutar(guardaAdministrador)).toBe(true);
  });

  it('guardaModulo: ver y modificar son permisos distintos', () => {
    sesion(false, [{ moduleCode: 'caja', canView: true, canModify: false }]);
    expect(ejecutar(guardaModulo('caja', 'ver'))).toBe(true);
    expect(ejecutar(guardaModulo('caja', 'modificar'))).toBeInstanceOf(UrlTree);
    expect(ejecutar(guardaModulo('informes', 'ver'))).toBeInstanceOf(UrlTree);
  });

  it('el administrador accede a cualquier módulo', () => {
    sesion(true);
    expect(ejecutar(guardaModulo('informes', 'modificar'))).toBe(true);
  });

  it('puede() es la misma regla para ocultar botones y opciones del menú', () => {
    sesion(false, [{ moduleCode: 'caja', canView: true, canModify: false }]);
    expect(auth.puede('caja', 'ver')).toBe(true);
    expect(auth.puede('caja', 'modificar')).toBe(false);
    expect(auth.puede('residentes', 'ver')).toBe(false);
  });
});
