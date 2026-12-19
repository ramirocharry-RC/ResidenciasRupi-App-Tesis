import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AppModule } from '../../app-module';
import { AuthService, Sesion } from '../../core/auth.service';
import { Informes } from './informes';

/** Inicio de Informes (nav-mapa: INF): lista los informes disponibles. */
const solo = (moduleCode: string): Sesion => ({ usuario: 'u_test', esAdministrador: false, modulos: [{ moduleCode, canView: true, canModify: false }] });

describe('Informes', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  it('ofrece el cuadro de deuda y el cuadro mensual', async () => {
    TestBed.inject(AuthService).sesion.set(solo('informes'));
    const f = TestBed.createComponent(Informes);
    f.detectChanges();
    const enlaces = Array.from((f.nativeElement as HTMLElement).querySelectorAll('a'));
    expect(enlaces.find((a) => a.textContent?.trim() === 'Cuadro de deuda')?.getAttribute('href')).toBe('/informes/deuda');
    expect(enlaces.find((a) => a.textContent?.trim() === 'Cuadro mensual')?.getAttribute('href')).toBe('/informes/mensual');
  });

  it('con el módulo informes entra a /informes y /informes/deuda; sin él, vuelve al inicio', async () => {
    const auth = TestBed.inject(AuthService);
    const router = TestBed.inject(Router);
    auth.sesion.set(solo('informes'));
    for (const ruta of ['/informes', '/informes/deuda', '/informes/mensual']) {
      await router.navigateByUrl(ruta);
      expect(router.url).toBe(ruta);
    }
    auth.sesion.set(solo('caja'));
    await router.navigateByUrl('/');
    for (const ruta of ['/informes', '/informes/deuda', '/informes/mensual']) {
      await router.navigateByUrl(ruta);
      expect(router.url, ruta).toBe('/');
    }
  });
});
