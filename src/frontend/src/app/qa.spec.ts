import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { AppModule } from './app-module';
import { Login } from './login';
import { AuthService } from './auth.service';

/** Pruebas de QA (Murat, 13/12) sobre el frontend de HU01 con NgModules y Angular Material. */
describe('QA frontend HU01', () => {
  beforeEach(async () => {
    localStorage.clear();
    sessionStorage.clear();
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  it('el login (Material) arranca con el botón Ingresar deshabilitado y la contraseña oculta', async () => {
    const f = TestBed.createComponent(Login);
    await f.whenStable();
    const el = f.nativeElement as HTMLElement;
    expect((el.querySelector('button[type=submit]') as HTMLButtonElement).disabled).toBe(true);
    expect((el.querySelector('input[type=password]') as HTMLInputElement)).not.toBeNull();
  });

  it('el campo usuario limita a 20 caracteres en el formulario', async () => {
    const f = TestBed.createComponent(Login);
    await f.whenStable();
    const usuario = (f.nativeElement as HTMLElement).querySelector('input[formControlName=userName]') as HTMLInputElement;
    expect(usuario.maxLength).toBe(20);
  });

  it('con 21 caracteres el formulario de login es inválido', async () => {
    const f = TestBed.createComponent(Login);
    await f.whenStable();
    f.componentInstance.form.setValue({ userName: 'a'.repeat(21), password: 'x' });
    expect(f.componentInstance.form.invalid).toBe(true);
  });

  it('sin sesión no se muestra el módulo de usuarios ni ningún módulo', async () => {
    const f = TestBed.createComponent(App);
    await f.whenStable();
    expect((f.nativeElement as HTMLElement).querySelector('app-usuarios')).toBeNull();
  });

  it('la sesión no se guarda en localStorage ni sessionStorage (el token vive solo en memoria)', async () => {
    const auth = TestBed.inject(AuthService);
    auth.sesion.set({ token: 'token-de-prueba', usuario: 'x_test', esAdministrador: false, modulos: [] });
    expect(JSON.stringify({ ...localStorage })).not.toContain('token-de-prueba');
    expect(JSON.stringify({ ...sessionStorage })).not.toContain('token-de-prueba');
  });
});
