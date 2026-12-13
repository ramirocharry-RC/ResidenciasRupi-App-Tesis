import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { AppModule } from './app-module';
import { MatSnackBar } from '@angular/material/snack-bar';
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

  it('el cartel es efímero: usa un snackbar con duración (5 s las acciones, 8 s los errores)', () => {
    const snack = TestBed.inject(MatSnackBar);
    const abrir = vi.spyOn(snack, 'open');
    const auth = TestBed.inject(AuthService);
    auth.mostrar({ tipo: 'ok', texto: 'Se creó el usuario' });
    auth.mostrar({ tipo: 'error', texto: 'Usuario o contraseña incorrectos' });
    expect(abrir.mock.calls[0][2]?.duration).toBe(5000);
    expect(abrir.mock.calls[1][0]).toContain('incorrectos');
    expect(abrir.mock.calls[1][2]?.duration).toBe(8000);
  });
});
