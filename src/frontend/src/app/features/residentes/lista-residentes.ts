import { Component, Injectable, OnInit, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { AuthService } from '../../core/auth.service';

/** Fila de GET /api/residents (HU06c): datos del residente y su cama vigente (nulos si no tiene). */
export interface FilaResidente {
  id: number; firstName: string; lastName: string; documentNumber: string | null; phone: string | null; isActive: boolean;
  unitName: string | null; roomNumber: string | null; bedNumber: string | null;
}
/** Observación del residente como la devuelve GET /api/residents/{id}/notes. */
export interface NotaResidente { id: number; noteDate: string; text: string; isDebtDetail: boolean; amount: number | null; }
export interface PaginaNotas { items: NotaResidente[]; total: number; pagina: number; tamano: number; }
export interface ErrorCampo { campo: string; mensaje: string; }
interface RespuestaApi { ok: boolean; estado?: number; vencida?: boolean; datos: { mensaje?: string; errores?: ErrorCampo[]; items?: unknown[]; requiereConfirmacion?: boolean }; }

/** Importe: mayor a 0, hasta 2 decimales (coma o punto), dentro de numeric(12,2). Sin separador de miles. */
const IMPORTE = /^\d{1,10}([.,]\d{1,2})?$/;
const TEXTO_MAXIMO = 500;
/** Hoy en Argentina (UTC-3), como en Caja: la fecha de la observación viene con el día de hoy. */
const hoy = () => new Date(Date.now() - 3 * 3600_000).toISOString().slice(0, 10);

function cargado(c: AbstractControl): ValidationErrors | null {
  return String(c.value ?? '').trim() === '' ? { required: true } : null;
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

  async notas(id: number): Promise<PaginaNotas | null> {
    const r = await this.auth.llamar('GET', `/api/residents/${id}/notes`) as RespuestaApi;
    if (r.vencida) return null;
    if (r.ok && Array.isArray(r.datos.items)) return r.datos as unknown as PaginaNotas;
    this.auth.mostrar({ tipo: 'error', texto: r.datos.mensaje ?? 'No se pudieron cargar las observaciones' });
    return null;
  }

  /** HU11: baja del residente. Con deuda el backend responde 409 `requiereConfirmacion` (no hay cartel: lo muestra el panel); lo demás muestra su cartel. */
  readonly dandoDeBaja = signal(false);
  async darDeBaja(id: number, confirmarDeuda: boolean): Promise<RespuestaApi | null> {
    if (this.dandoDeBaja()) return null;
    this.dandoDeBaja.set(true);
    try {
      const r = await this.auth.llamar('POST', `/api/residents/${id}/deactivate`, confirmarDeuda ? { confirmarDeuda: true } : {}) as RespuestaApi;
      if (r.vencida || r.datos.requiereConfirmacion) return r;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo dar de baja al residente' });
      return r;
    } finally {
      this.dandoDeBaja.set(false);
    }
  }

  /** Guarda de a una a la vez (un segundo clic mientras hay una en curso no envía nada) y muestra el cartel del backend. */
  readonly guardando = signal(false);
  async agregarNota(id: number, datos: unknown): Promise<RespuestaApi | null> {
    if (this.guardando()) return null;
    this.guardando.set(true);
    try {
      const r = await this.auth.llamar('POST', `/api/residents/${id}/notes`, datos) as RespuestaApi;
      if (r.vencida) return r;
      this.auth.mostrar({ tipo: r.ok ? 'ok' : 'error', texto: r.datos.mensaje ?? 'No se pudo guardar la observación' });
      return r;
    } finally {
      this.guardando.set(false);
    }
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
        <div class="tabla">
        <table class="lista">
          <thead>
            <tr><th>Apellido</th><th>Nombre</th><th>Documento</th><th>Teléfono</th><th>Residencia</th><th>Habitación</th><th>Cama</th><th>Estado</th><th>Acciones</th></tr>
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
                <td class="estado">{{ r.isActive ? 'Activo' : 'Inactivo' }}</td>
                <td>
                  <div class="acciones-fila">
                  @if (puedeModificar() && r.isActive) { <button mat-button type="button" (click)="abrirEdicion(r)">Editar</button> }
                  @if (puedeModificar() && r.isActive) { <button mat-button type="button" (click)="abrirBaja(r)">Dar de baja</button> }
                  <button mat-button type="button" (click)="abrirNotas(r)">Observaciones</button>
                  </div>
                </td>
              </tr>
            }
          </tbody>
        </table>
        </div>
        @if (bajaDe(); as b) {
          <section class="baja" aria-label="Dar de baja">
            @if (b.aviso) {
              <p>{{ b.aviso }}</p>
              <div class="acciones">
                <button mat-flat-button color="warn" type="button" [disabled]="servicio.dandoDeBaja()" (click)="confirmarBaja(true)">Dar de baja igual</button>
                <button mat-button type="button" (click)="cerrarBaja()">Cancelar</button>
              </div>
            } @else {
              <p>¿Dar de baja a {{ b.fila.firstName }} {{ b.fila.lastName }}? Su cama queda libre y no se borra nada de su ficha.</p>
              <div class="acciones">
                <button mat-flat-button color="warn" type="button" [disabled]="servicio.dandoDeBaja()" (click)="confirmarBaja(false)">Confirmar baja</button>
                <button mat-button type="button" (click)="cerrarBaja()">Cancelar</button>
              </div>
            }
          </section>
        }
        @if (editandoId(); as id) {
          <app-editar-residente [residenteId]="id" (guardado)="recargar()" (cerrado)="editandoId.set(null)" />
        }
        @if (notasDe(); as r) {
          <section class="observaciones" aria-label="Observaciones del residente">
            <h3>Observaciones de {{ r.firstName }} {{ r.lastName }}</h3>
            @if (puedeModificar()) {
              <form [formGroup]="formNota" (ngSubmit)="guardarNota()" class="formulario">
                <rupi-fecha etiqueta="Fecha *" formControlName="noteDate"
                  [error]="formNota.controls.noteDate.hasError('servidor') ? formNota.controls.noteDate.getError('servidor') : 'La fecha es obligatoria'" />
                <mat-form-field appearance="outline">
                  <mat-label>Observación *</mat-label>
                  <textarea matInput formControlName="text" maxlength="500" rows="3"></textarea>
                  @if (formNota.controls.text.hasError('servidor')) {
                    <mat-error>{{ formNota.controls.text.getError('servidor') }}</mat-error>
                  } @else if (formNota.controls.text.invalid) {
                    <mat-error>La observación es obligatoria (hasta 500 caracteres)</mat-error>
                  }
                </mat-form-field>
                <mat-checkbox formControlName="isDebtDetail">Es un detalle de deuda</mat-checkbox>
                @if (formNota.controls.isDebtDetail.value) {
                  <mat-form-field appearance="outline">
                    <mat-label>Importe *</mat-label>
                    <input matInput formControlName="amount" inputmode="decimal" maxlength="14" placeholder="150,00" />
                    @if (formNota.controls.amount.hasError('servidor')) {
                      <mat-error>{{ formNota.controls.amount.getError('servidor') }}</mat-error>
                    } @else if (formNota.controls.amount.invalid) {
                      <mat-error>Obligatorio: mayor a 0, hasta 2 decimales y sin separador de miles (por ejemplo 1500,00)</mat-error>
                    }
                  </mat-form-field>
                }
                <small>* obligatorio</small>
                <div class="acciones">
                  <button mat-flat-button color="primary" type="submit" [disabled]="formNota.invalid || servicio.guardando()">Guardar observación</button>
                  <button mat-button type="button" (click)="cerrarNotas()">Cerrar</button>
                </div>
              </form>
            } @else {
              <button mat-button type="button" (click)="cerrarNotas()">Cerrar</button>
            }
            @for (n of notas(); track n.id) {
              <p class="nota">
                <strong>{{ aFecha(n.noteDate) }}</strong> {{ n.text }}
                @if (n.isDebtDetail) { <span class="deuda"> · Deuda $ {{ aImporte(n.amount) }}</span> }
              </p>
            } @empty {
              @if (!cargandoNotas()) { <p>Sin observaciones.</p> }
            }
          </section>
        }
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
    /* La columna de contenido es angosta: los textos largos se parten, las acciones se apilan y, si aun así no entra, la tabla se desplaza sola. */
    .tabla { overflow-x: auto; }
    .lista { width: 100%; margin-top: 12px; }
    .lista td, .lista th { padding: 2px 6px; font-size: 13px; }
    .lista td { overflow-wrap: anywhere; }
    /* Los encabezados no se parten en medio de una palabra: fijan el ancho mínimo de cada columna. */
    .lista th { white-space: nowrap; overflow-wrap: normal; }
    .acciones-fila { display: flex; flex-flow: row wrap; align-items: center; gap: 4px; max-width: 160px; }
    .lista td.estado { white-space: nowrap; }
    .acciones-fila button { white-space: nowrap; min-width: 0; padding: 0 6px; height: 28px; line-height: 28px; font-size: 13px; }
    /* Celular: botones para tocar sin errar (36 a 40 px); la tabla se desplaza, así que la fila más alta no molesta. */
    @media (max-width: 600px) { .acciones-fila button { height: 36px; line-height: 36px; padding: 0 8px; } }
    .inactivo { color: #777; }
    .observaciones { border: 1px solid #ccc; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
    .formulario { display: flex; flex-direction: column; gap: 4px; max-width: 420px; }
    .acciones { display: flex; gap: 8px; flex-wrap: wrap; }
    .baja { border: 1px solid #b00020; border-radius: 6px; padding: 8px 12px; margin: 12px 0; }
    .nota { margin: 4px 0; }
    .deuda { color: #b00020; }
  `,
})
export class ListaResidentes implements OnInit {
  private readonly auth = inject(AuthService);
  readonly servicio = inject(ListaResidentesService);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly residentes = signal<FilaResidente[]>([]);
  readonly cargando = signal(true);
  readonly filtro = this.fb.group({ buscar: [''] });
  readonly pagina = signal(1);
  readonly total = signal(0);
  readonly tamano = signal(20);
  readonly paginas = computed(() => Math.max(1, Math.ceil(this.total() / this.tamano())));
  private pedido = 0;

  readonly editandoId = signal<number | null>(null);
  /** Panel de baja: `aviso` se llena cuando el backend pide confirmar la deuda. */
  readonly bajaDe = signal<{ fila: FilaResidente; aviso: string | null } | null>(null);
  readonly notasDe = signal<FilaResidente | null>(null);
  readonly notas = signal<NotaResidente[]>([]);
  readonly cargandoNotas = signal(false);
  /** Mismos obligatorios y límites que NotaResidenteValidator del backend; el backend vuelve a validar todo. */
  readonly formNota = this.fb.group({
    noteDate: [hoy(), Validators.required],
    text: ['', [cargado, Validators.maxLength(TEXTO_MAXIMO)]],
    isDebtDetail: [false],
    amount: [''],
  });

  aFecha(iso: string) { const [a, m, d] = iso.split('-'); return `${d}/${m}/${a}`; }
  aImporte(n: number | null) { return (n ?? 0).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }

  readonly puedeModificar = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador || s.modulos.some((m) => m.moduleCode === 'residentes' && m.canModify));
  });

  constructor() {
    // El importe solo existe (y es obligatorio) en un detalle de deuda.
    this.formNota.controls.isDebtDetail.valueChanges.subscribe((deuda) => {
      const c = this.formNota.controls.amount;
      c.setValidators(deuda ? [Validators.required, Validators.pattern(IMPORTE), (x: AbstractControl) => Number(String(x.value ?? '').replace(',', '.')) > 0 ? null : { cero: true }] : []);
      c.setValue('');
    });
  }

  abrirBaja(r: FilaResidente) {
    this.notasDe.set(null);
    this.editandoId.set(null);
    this.bajaDe.set({ fila: r, aviso: null });
  }

  cerrarBaja() { this.bajaDe.set(null); }

  async confirmarBaja(confirmarDeuda: boolean) {
    const b = this.bajaDe();
    if (!b) return;
    const r = await this.servicio.darDeBaja(b.fila.id, confirmarDeuda);
    if (r === null) return;
    if (!r.vencida && r.datos.requiereConfirmacion) {
      this.bajaDe.set({ fila: b.fila, aviso: r.datos.mensaje ?? 'Tiene cuotas pendientes: la baja no perdona la deuda' });
      return;
    }
    this.cerrarBaja();
    if (!r.vencida) await this.cargar(false); // también tras un rechazo: otro usuario pudo cambiar el estado
  }

  abrirEdicion(r: FilaResidente) {
    this.notasDe.set(null);
    this.bajaDe.set(null);
    this.editandoId.set(r.id);
  }

  /** Después de guardar la ficha o cambiar de cama: la lista se vuelve a pedir sin cerrar la ficha. */
  recargar() { void this.cargar(false); }

  async abrirNotas(r: FilaResidente) {
    this.editandoId.set(null);
    this.bajaDe.set(null);
    this.notasDe.set(r);
    this.notas.set([]);
    this.formNota.reset({ noteDate: hoy(), text: '', isDebtDetail: false, amount: '' });
    await this.cargarNotas(r.id);
  }

  cerrarNotas() { this.notasDe.set(null); }

  private async cargarNotas(id: number) {
    this.cargandoNotas.set(true);
    const p = await this.servicio.notas(id);
    this.cargandoNotas.set(false);
    if (p && this.notasDe()?.id === id) this.notas.set(p.items);
  }

  async guardarNota() {
    const r = this.notasDe();
    if (!r || this.formNota.invalid || this.servicio.guardando()) return;
    const v = this.formNota.getRawValue();
    const respuesta = await this.servicio.agregarNota(r.id, {
      noteDate: v.noteDate, text: v.text.trim(), isDebtDetail: v.isDebtDetail,
      // Texto ya validado (hasta 10 dígitos y 2 decimales): el número se serializa exacto y el backend lo lee como decimal.
      amount: v.isDebtDetail ? Number(v.amount.replace(',', '.')) : null,
    });
    if (respuesta === null) return;
    if (respuesta.ok) {
      this.formNota.reset({ noteDate: hoy(), text: '', isDebtDetail: false, amount: '' });
      await this.cargarNotas(r.id);
      return;
    }
    // Un error por campo se marca junto al campo; la nota escrita no se pierde.
    for (const e of respuesta.datos.errores ?? []) {
      const c = this.formNota.get(e.campo);
      if (!c) continue;
      c.setErrors({ ...(c.errors ?? {}), servidor: e.mensaje });
      c.markAsTouched();
    }
  }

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
  async cargar(cerrarPaneles = true) {
    const mio = ++this.pedido;
    // Al cambiar la lista (búsqueda o página) se cierran los paneles: no se puede guardar algo de quien ya no se ve.
    if (cerrarPaneles) { this.cerrarNotas(); this.editandoId.set(null); this.cerrarBaja(); }
    const lista = await this.servicio.listar(this.pagina(), this.filtro.controls.buscar.value ?? '');
    if (mio !== this.pedido) return;
    if (lista) {
      this.residentes.set(lista.items);
      this.total.set(lista.total);
      this.tamano.set(lista.tamano);
    }
    this.cargando.set(false);
  }
}
