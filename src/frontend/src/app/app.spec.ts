import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { AppModule } from './app-module';
import { AuthService } from './auth.service';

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
    auth.sesion.set({ token: 't', usuario: 'lectura_test', esAdministrador: false,
      modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const texto = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(texto).toContain('caja: solo ver');
    expect(texto).not.toContain('informes');
  });

  it('muestra el cartel de error con mensaje genérico', async () => {
    const auth = TestBed.inject(AuthService);
    auth.cartel.set({ tipo: 'error', texto: 'Usuario o contraseña incorrectos' });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).querySelector('.cartel-error')?.textContent).toContain('incorrectos');
  });

  it('el cartel desaparece solo a los 5 segundos', () => {
    vi.useFakeTimers();
    try {
      const auth = TestBed.inject(AuthService);
      auth.mostrar({ tipo: 'ok', texto: 'Se creó el usuario' });
      expect(auth.cartel()).not.toBeNull();
      vi.advanceTimersByTime(4999);
      expect(auth.cartel()).not.toBeNull();
      vi.advanceTimersByTime(2);
      expect(auth.cartel()).toBeNull();
    } finally {
      vi.useRealTimers();
    }
  });
});
