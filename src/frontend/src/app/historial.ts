import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ValidationErrors } from '@angular/forms';
import { AuthService } from './auth.service';

/** Un registro del historial tal como lo devuelve GET /api/audit-log (HU19). */
export interface RegistroHistorial {
  id: number;
  /** Hora de Córdoba con su desplazamiento (por ejemplo 2027-03-06T23:30:00-03:00). */
  actionAt: string;
  userId: number;
  userName: string;
  action: string;
  tableName: string;
  recordId: number | null;
  businessUnitId: number | null;
  valorAnterior: unknown;
  valorNuevo: unknown;
  detalle: string | null;
}

interface Pagina { items: RegistroHistorial[]; total: number; pagina: number; tamano: number; mensaje: string | null; }
interface Filtros { from: string; to: string; userId: number | null; unitId: number | null; }
type Campo = 'desde' | 'hasta' | 'usuario' | 'residencia';

const SIN_CONEXION = 'No se pudo conectar con el servidor. Probá de nuevo en unos minutos';

/** Vacío o un número entero mayor que 0 (como valida el backend: usuario y residencia > 0). */
function enteroPositivo(c: AbstractControl): ValidationErrors | null {
  if (c.value === null || c.value === '') return null;
  const n = Number(c.value);
  return Number.isInteger(n) && n > 0 ? null : { positivo: true };
}

/** "Hasta" no puede ser anterior a "desde" (las fechas ISO yyyy-mm-dd se comparan como texto). */
function hastaNoAnterior(c: AbstractControl): ValidationErrors | null {
  const desde = c.parent?.get('desde')?.value as string | undefined;
  return desde && c.value && c.value < desde ? { anterior: true } : null;
}

/** Campo de la pantalla al que corresponde un error del backend: por nombre (`{campo, mensaje}`) o por su texto. */
function campoDelError(campo: string | undefined, mensaje: string): Campo | null {
  const c = (campo ?? '').toLowerCase();
  if (c === 'from' || c === 'desde') return 'desde';
  if (c === 'to' || c === 'hasta') return 'hasta';
  if (c === 'userid' || c === 'usuario') return 'usuario';
  if (c === 'unitid' || c === 'residencia') return 'residencia';
  if (c) return null;
  const m = mensaje.toLowerCase();
  if (m.includes('fecha hasta')) return 'hasta';
  if (m.includes('fecha desde')) return 'desde';
  if (m.includes('usuario')) return 'usuario';
  if (m.includes('residencia')) return 'residencia';
  return null;
}

/** Fecha y hora como las manda el backend (hora de Córdoba), sin convertir a la zona del navegador. */
export function fechaHora(iso: string): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/.exec(iso);
  return m ? `${m[3]}/${m[2]}/${m[1]} ${m[4]}:${m[5]}` : iso;
}

function valorLegible(v: unknown): string {
  if (v === undefined) return '—';
  if (v === null) return 'vacío';
  if (v === true) return 'sí';
  if (v === false) return 'no';
  if (typeof v === 'number') return String(v).replace('.', ',');
  if (typeof v === 'string') return v;
  return JSON.stringify(v);
}

const esObjeto = (v: unknown): v is Record<string, unknown> =>
  typeof v === 'object' && v !== null && !Array.isArray(v);

/** Valor anterior → nuevo (por campo, como en la maqueta P-09); si el registro no los trae, el detalle tal cual. */
export function detalleLegible(r: RegistroHistorial): string {
  const antes = r.valorAnterior ?? undefined;
  const despues = r.valorNuevo ?? undefined;
  if (antes === undefined && despues === undefined) return r.detalle ?? '';
  if ((antes === undefined || esObjeto(antes)) && (despues === undefined || esObjeto(despues))) {
    const a = antes ?? {};
    const d = despues ?? {};
    const claves = [...new Set([...Object.keys(a), ...Object.keys(d)])];
    return claves.map((k) => `${k}: ${valorLegible(a[k])} → ${valorLegible(d[k])}`).join('; ');
  }
  return `${valorLegible(antes)} → ${valorLegible(despues)}`;
}

/**
 * Historial de acciones (HU19, maqueta P-09): solo lectura. Filtra por fecha (días de Córdoba), usuario y residencia
 * (por id), pagina de a 20 y muestra quién hizo qué y cuándo, con el valor anterior y el nuevo o el detalle.
 * Se ve si la sesión es de Administrador o tiene "ver" en el módulo auditoria; el backend igual controla el permiso (RNF02).
 */
@Component({
  selector: 'app-historial',
  standalone: false,
  template: `
    @if (puedeVer()) {
      <mat-card class="historial">
        <mat-card-header><mat-card-title>Historial de acciones</mat-card-title></mat-card-header>
        <mat-card-content>
          <form [formGroup]="form" (ngSubmit)="buscar()" class="filtros">
            <mat-form-field appearance="outline" data-campo="desde">
              <mat-label>Desde</mat-label>
              <input matInput type="date" formControlName="desde" />
              @if (form.controls.desde.errors?.['backend']; as e) { <mat-error>{{ e }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline" data-campo="hasta">
              <mat-label>Hasta</mat-label>
              <input matInput type="date" formControlName="hasta" />
              @if (form.controls.hasta.errors?.['anterior']) {
                <mat-error>La fecha hasta no puede ser anterior a la fecha desde</mat-error>
              } @else if (form.controls.hasta.errors?.['backend']; as e) { <mat-error>{{ e }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline" data-campo="usuario">
              <mat-label>Quién lo hizo (id)</mat-label>
              <input matInput type="number" min="1" step="1" formControlName="usuario" placeholder="Todos" />
              @if (form.controls.usuario.errors?.['positivo']) {
                <mat-error>El id de quién lo hizo debe ser un número mayor que 0</mat-error>
              } @else if (form.controls.usuario.errors?.['backend']; as e) { <mat-error>{{ e }}</mat-error> }
            </mat-form-field>
            <mat-form-field appearance="outline" data-campo="residencia">
              <mat-label>Residencia (id)</mat-label>
              <input matInput type="number" min="1" step="1" formControlName="residencia" placeholder="Todas" />
              @if (form.controls.residencia.errors?.['positivo']) {
                <mat-error>La residencia debe ser un número mayor que 0</mat-error>
              } @else if (form.controls.residencia.errors?.['backend']; as e) { <mat-error>{{ e }}</mat-error> }
            </mat-form-field>
            <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || ocupado()">Buscar</button>
          </form>

          @if (resultado(); as r) {
            @if (r.items.length === 0) {
              <p class="vacio">{{ r.mensaje ?? 'No hay acciones en esta página' }}</p>
            } @else {
              <table class="tabla-historial">
                <thead>
                  <tr>
                    <th>Fecha y hora</th><th>Usuario</th><th>Acción</th><th>Tabla</th><th>Residencia</th>
                    <th>Detalle (anterior → nuevo)</th>
                  </tr>
                </thead>
                <tbody>
                  @for (x of r.items; track x.id) {
                    <tr>
                      <td>{{ fecha(x.actionAt) }}</td>
                      <td>{{ x.userName }}</td>
                      <td>{{ x.action }}</td>
                      <td>{{ x.tableName }}{{ x.recordId !== null ? ' #' + x.recordId : '' }}</td>
                      <td>{{ x.businessUnitId !== null ? '#' + x.businessUnitId : '—' }}</td>
                      <td>{{ detalle(x) }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            }
            @if (r.total > 0) {
              <div class="paginas">
                <button mat-stroked-button type="button" (click)="anterior()" [disabled]="ocupado() || r.pagina <= 1">Anterior</button>
                <span>Página {{ r.pagina }} de {{ totalPaginas() }} ({{ r.total }} acciones)</span>
                <button mat-stroked-button type="button" (click)="siguiente()"
                  [disabled]="ocupado() || r.pagina >= totalPaginas()">Siguiente</button>
              </div>
            }
          } @else {
            <p class="vacio">Elegí los filtros (todos son opcionales) y tocá Buscar.</p>
          }
          <small>Solo lectura: nada se edita ni se borra.</small>
        </mat-card-content>
      </mat-card>
    }
  `,
  styles: `
    .historial { margin: 12px 0; }
    .filtros { display: flex; flex-wrap: wrap; gap: 8px; align-items: baseline; padding-top: 8px; }
    .filtros mat-form-field { width: 160px; }
    .tabla-historial { width: 100%; margin: 8px 0; font-size: 14px; }
    .paginas { display: flex; gap: 12px; align-items: center; margin: 8px 0; }
    .vacio { color: #555; }
  `,
})
export class Historial {
  readonly auth = inject(AuthService);
  /** Hay una consulta en curso: los botones se deshabilitan y un segundo clic no envía nada. */
  readonly ocupado = signal(false);
  readonly resultado = signal<Pagina | null>(null);
  readonly puedeVer = computed(() => {
    const s = this.auth.sesion();
    return !!s && (s.esAdministrador
      || s.modulos.some((m) => m.moduleCode === 'auditoria' && (m.canView || m.canModify)));
  });
  readonly totalPaginas = computed(() => {
    const r = this.resultado();
    return r ? Math.max(1, Math.ceil(r.total / r.tamano)) : 1;
  });
  readonly fecha = fechaHora;
  readonly detalle = detalleLegible;

  readonly form = inject(FormBuilder).group({
    desde: [''],
    hasta: ['', hastaNoAnterior],
    usuario: [null as number | null, enteroPositivo],
    residencia: [null as number | null, enteroPositivo],
  });

  /** Filtros de la última búsqueda: "anterior" y "siguiente" paginan sobre ellos aunque se editen los campos. */
  private filtrosUsados: Filtros = { from: '', to: '', userId: null, unitId: null };

  constructor() {
    this.form.controls.desde.valueChanges.pipe(takeUntilDestroyed())
      .subscribe(() => this.form.controls.hasta.updateValueAndValidity({ emitEvent: false }));
  }

  async buscar(): Promise<void> {
    if (this.form.invalid || this.ocupado()) return;
    const v = this.form.getRawValue();
    const filtros: Filtros = { from: v.desde ?? '', to: v.hasta ?? '', userId: v.usuario, unitId: v.residencia };
    if (await this.consultar(filtros, 1)) this.filtrosUsados = filtros;
  }

  async siguiente(): Promise<void> {
    const r = this.resultado();
    if (r && r.pagina < this.totalPaginas()) await this.consultar(this.filtrosUsados, r.pagina + 1);
  }

  async anterior(): Promise<void> {
    const r = this.resultado();
    if (r && r.pagina > 1) await this.consultar(this.filtrosUsados, r.pagina - 1);
  }

  /** Una sola consulta a la vez (protege del doble clic). Devuelve si salió bien. */
  private async consultar(f: Filtros, pagina: number): Promise<boolean> {
    if (this.ocupado()) return false;
    this.ocupado.set(true);
    try {
      const q = new URLSearchParams();
      if (f.from) q.set('from', f.from);
      if (f.to) q.set('to', f.to);
      if (f.userId !== null) q.set('userId', String(f.userId));
      if (f.unitId !== null) q.set('unitId', String(f.unitId));
      q.set('pagina', String(pagina));
      const r = await this.pedir(`/api/audit-log?${q}`);
      if (r.ok) {
        this.resultado.set(r.datos as unknown as Pagina);
        return true;
      }
      this.resultado.set(null);
      this.mostrarErrores(r.datos);
      return false;
    } finally {
      this.ocupado.set(false);
    }
  }

  private async pedir(url: string): Promise<{ ok: boolean; datos: Record<string, unknown> }> {
    const s = this.auth.sesion();
    try {
      const r = await fetch(url, {
        method: 'GET',
        headers: { ...(s ? { Authorization: `Bearer ${s.token}` } : {}) },
      });
      const datos = await r.json().catch(() => ({}));
      return { ok: r.ok, datos };
    } catch {
      // Sin conexión o servidor caído: mensaje amable, nunca un error técnico.
      return { ok: false, datos: { mensaje: SIN_CONEXION } };
    }
  }

  /** Cartel (efímero, en rojo) con el mensaje del backend y cada error junto a su campo. */
  private mostrarErrores(datos: Record<string, unknown>) {
    const mensaje = typeof datos['mensaje'] === 'string' ? datos['mensaje'] : 'No se pudo consultar el historial';
    this.auth.mostrar({ tipo: 'error', texto: mensaje });
    const errores: unknown[] = Array.isArray(datos['errores']) ? datos['errores'] : [];
    for (const e of errores) {
      const obj = esObjeto(e) ? e : null;
      const texto = typeof e === 'string' ? e : String(obj?.['mensaje'] ?? '');
      const campo = campoDelError(typeof obj?.['campo'] === 'string' ? obj['campo'] : undefined, texto);
      if (!campo || !texto) continue;
      const control = this.form.controls[campo];
      control.setErrors({ ...(control.errors ?? {}), backend: texto });
      control.markAsTouched();
    }
  }
}
