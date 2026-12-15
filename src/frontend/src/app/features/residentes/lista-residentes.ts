import { Component, Injectable, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { AuthService } from '../../core/auth.service';

/** Fila de GET /api/residents (HU06c): datos del residente y su cama vigente (nulos si no tiene). */
export interface FilaResidente {
  id: number; firstName: string; lastName: string; documentNumber: string | null; phone: string | null; isActive: boolean;
  unitName: string | null; roomNumber: string | null; bedNumber: string | null;
}
export interface PaginaResidentes { items: FilaResidente[]; total: number; pagina: number; tamano: number; }

@Injectable({ providedIn: 'root' })
export class ListaResidentesService {
  private readonly auth = inject(AuthService);

  /** Una página (20 por defecto) con la búsqueda hecha por el servidor. */
  async listar(pagina: number, buscar: string): Promise<PaginaResidentes | null> {
    const q = buscar.trim() === '' ? '' : `&buscar=${encodeURIComponent(buscar.trim())}`;
    const r = await this.auth.llamar('GET', `/api/residents?pagina=${pagina}${q}`) as
      { ok: boolean; vencida?: boolean; datos: { mensaje?: string; items?: unknown[] } };
    if (r.vencida) return null;
    if (r.ok && Array.isArray(r.datos.items)) return r.datos as unknown as PaginaResidentes;
    this.auth.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudo cargar la lista de residentes' });
    return null;
  }
}

/** Lista y búsqueda de residentes (HU06c): por nombre, apellido o documento, con la cama actual y el estado. */
@Component({
  selector: 'app-lista-residentes',
  standalone: false,
  template: `
    <mat-card class="residentes">
      <mat-card-header><mat-card-title>Residentes</mat-card-title></mat-card-header>
      <mat-card-content>
        <div class="barra">
          @if (puedeModificar()) {
            <a mat-flat-button color="primary" routerLink="/residentes/alta">Alta de residente</a>
          }
          <form [formGroup]="filtro" class="buscar">
            <mat-form-field appearance="outline" subscriptSizing="dynamic">
              <mat-label>Buscar por nombre o documento</mat-label>
              <input matInput formControlName="buscar" maxlength="100" />
            </mat-form-field>
          </form>
        </div>
        <table class="lista">
          <thead>
            <tr><th>Apellido</th><th>Nombre</th><th>Documento</th><th>Teléfono</th><th>Residencia</th><th>Habitación</th><th>Cama</th><th>Estado</th></tr>
          </thead>
          <tbody>
            @for (r of residentes(); track r.id) {
              <tr [class.inactivo]="!r.isActive">
                <td>{{ r.lastName }}</td><td>{{ r.firstName }}</td><td>{{ r.documentNumber ?? '' }}</td><td>{{ r.phone ?? '' }}</td>
                @if (r.unitName) {
                  <td>{{ r.unitName }}</td><td>{{ r.roomNumber }}</td><td>{{ r.bedNumber }}</td>
                } @else {
                  <td colspan="3">Sin cama</td>
                }
                <td>{{ r.isActive ? 'Activo' : 'Inactivo' }}</td>
              </tr>
            }
          </tbody>
        </table>
        @if (cargando()) {
          <p>Cargando residentes…</p>
        } @else if (residentes().length === 0 && (filtro.controls.buscar.value ?? '').trim() !== '') {
          <p>No hay residentes que coincidan con la búsqueda.</p>
        } @else if (residentes().length === 0) {
          <p>No hay residentes cargados.</p>
        }
        @if (paginas() > 1) {
          <div class="barra paginas">
            <button mat-button type="button" [disabled]="pagina() <= 1" (click)="irA(pagina() - 1)">Anterior</button>
            <span>Página {{ pagina() }} de {{ paginas() }} ({{ total() }} en total)</span>
            <button mat-button type="button" [disabled]="pagina() >= paginas()" (click)="irA(pagina() + 1)">Siguiente</button>
          </div>
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .barra { display: flex; gap: 12px; align-items: center; justify-content: space-between; flex-wrap: wrap; }
    .buscar { flex: 1; max-width: 320px; }
    .buscar mat-form-field { width: 100%; }
    .lista { width: 100%; margin-top: 12px; }
    .inactivo { color: #777; }
  `,
})
export class ListaResidentes implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly servicio = inject(ListaResidentesService);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly residentes = signal<FilaResidente[]>([]);
  readonly cargando = signal(true);
  readonly filtro = this.fb.group({ buscar: [''] });
  readonly pagina = signal(1);
  readonly total = signal(0);
  readonly tamano = signal(20);
  readonly paginas = computed(() => Math.max(1, Math.ceil(this.total() / this.tamano())));
  private pedido = 0;

  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'residentes' && m.canModify));
  });

  ngOnInit() {
    void this.cargar();
    this.filtro.controls.buscar.valueChanges.pipe(debounceTime(250), distinctUntilChanged()).subscribe(() => {
      this.pagina.set(1);
      void this.cargar();
    });
  }

  irA(pagina: number) {
    this.pagina.set(Math.min(Math.max(1, pagina), this.paginas()));
    void this.cargar();
  }

  /** Los pedidos más viejos que el último no pisan la pantalla. */
  async cargar() {
    const mio = ++this.pedido;
    const lista = await this.servicio.listar(this.pagina(), this.filtro.controls.buscar.value ?? '');
    if (mio !== this.pedido) return;
    if (lista) {
      this.residentes.set(lista.items);
      this.pagina.set(lista.pagina);
      this.total.set(lista.total);
      this.tamano.set(lista.tamano);
    }
    this.cargando.set(false);
  }
}
