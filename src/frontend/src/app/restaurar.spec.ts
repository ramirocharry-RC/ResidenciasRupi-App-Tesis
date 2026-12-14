import { ApplicationInitStatus } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { AppModule } from './app-module';
import { AuthService } from './auth.service';

/** F5 no cierra la sesión: al arrancar la app se pregunta al servidor quién es (GET /api/auth/sesion, por la cookie HttpOnly). */
describe('Restaurar la sesión al recargar', () => {
  const sesionDelServidor = { usuario: 'admin_test', esAdministrador: true, modulos: [] };
  const respuesta = (estado: number, cuerpo: unknown) => Promise.resolve(new Response(JSON.stringify(cuerpo), { status: estado }));
  afterEach(() => vi.unstubAllGlobals());

  async function arrancar(fetchSimulado: (url: string) => Promise<Response>) {
    vi.stubGlobal('fetch', (url: string) => fetchSimulado(String(url)));
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
    await TestBed.inject(ApplicationInitStatus).donePromise;
    return TestBed.inject(AuthService);
  }

  it('con la cookie vigente, al arrancar la sesión queda restaurada con usuario y permisos', async () => {
    const pedidos: string[] = [];
    const auth = await arrancar((url) => { pedidos.push(url); return url.includes('/api/auth/sesion') ? respuesta(200, sesionDelServidor) : respuesta(200, {}); });
    expect(pedidos).toContain('/api/auth/sesion');
    expect(auth.sesion()?.usuario).toBe('admin_test');
    expect(auth.sesion()?.esAdministrador).toBe(true);
  });

  it('sin sesión (401) arranca en el login y no muestra el aviso de sesión vencida', async () => {
    TestBed.configureTestingModule({});
    const auth = await arrancar(() => respuesta(401, { mensaje: 'Iniciá sesión para continuar' }));
    const abrir = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    expect(auth.sesion()).toBeNull();
    expect(abrir).not.toHaveBeenCalled();
  });

  it('sin conexión arranca en el login sin romper', async () => {
    const auth = await arrancar(() => Promise.reject(new TypeError('Failed to fetch')));
    expect(auth.sesion()).toBeNull();
  });

  it('con la sesión restaurada, la ruta pedida se conserva (la guarda ya ve la sesión)', async () => {
    await arrancar((url) => url.includes('/api/auth/sesion') ? respuesta(200, { usuario: 'u', esAdministrador: false, modulos: [{ moduleCode: 'caja', canView: true, canModify: false }] }) : respuesta(200, { esAdministrador: false, modulos: [] }));
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/caja');
    expect(router.url).toBe('/caja');
  });
});
