import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, UrlTree, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { AuthService } from './auth.service';
import { MatSnackBar } from '@angular/material/snack-bar';
import { guardaAdministrador, guardaModulo, guardaPaginaInexistente, guardaSesion } from './guards';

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
    auth.sesion.set({ usuario: 'u', esAdministrador, modulos });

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

  describe('avisos', () => {
    const textos = () => {
      const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
      return () => abrir.mock.calls.map((c) => c[0]);
    };

    it('con sesión pero sin permiso, vuelve al inicio con el aviso «No tenés permiso…»', () => {
      sesion(false, [{ moduleCode: 'caja', canView: true, canModify: false }]);
      const avisos = textos();
      expect(ejecutar(guardaModulo('residencias', 'ver'))).toBeInstanceOf(UrlTree);
      expect(ejecutar(guardaAdministrador)).toBeInstanceOf(UrlTree);
      expect(avisos()).toEqual(['No tenés permiso para entrar a esa pantalla', 'No tenés permiso para entrar a esa pantalla']);
    });

    it('sin sesión no avisa (la pantalla ya muestra el inicio de sesión)', () => {
      const avisos = textos();
      ejecutar(guardaModulo('caja', 'ver'));
      ejecutar(guardaAdministrador);
      expect(avisos()).toEqual([]);
    });

    it('una ruta inexistente vuelve al inicio con el aviso «La página no existe» (con sesión)', () => {
      sesion(true);
      const avisos = textos();
      const r = ejecutar(guardaPaginaInexistente);
      expect(TestBed.inject(Router).serializeUrl(r as UrlTree)).toBe('/');
      expect(avisos()).toEqual(['La página no existe']);
    });

    it('una ruta inexistente sin sesión vuelve al inicio sin avisos', () => {
      const avisos = textos();
      expect(ejecutar(guardaPaginaInexistente)).toBeInstanceOf(UrlTree);
      expect(avisos()).toEqual([]);
    });
  });

  describe('volver a la URL pedida después de ingresar', () => {
    const pedir = (g: ReturnType<typeof guardaModulo>, url: string) =>
      TestBed.runInInjectionContext(() => g(ruta, { url } as RouterStateSnapshot));

    it('sin sesión, las guardas recuerdan la pantalla que se pidió', () => {
      pedir(guardaModulo('caja', 'ver'), '/caja');
      expect(auth.urlPedida).toBe('/caja');
      pedir(guardaAdministrador, '/usuarios');
      expect(auth.urlPedida).toBe('/usuarios');
    });

    it('no recuerda el inicio ni una página que no existe', () => {
      pedir(guardaSesion, '/');
      expect(auth.urlPedida).toBeNull();
      pedir(guardaPaginaInexistente, '/inventada');
      expect(auth.urlPedida).toBeNull();
    });

    it('con sesión pero sin permiso no recuerda nada', () => {
      sesion(false);
      pedir(guardaModulo('caja', 'ver'), '/caja');
      expect(auth.urlPedida).toBeNull();
    });
  });
});
