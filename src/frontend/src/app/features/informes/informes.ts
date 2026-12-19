import { Component } from '@angular/core';

/** Inicio de Informes (nav-mapa INF): lista los informes disponibles. Ruta /informes (informes, ver). */
@Component({
  selector: 'app-informes',
  standalone: false,
  template: `
    <mat-card>
      <mat-card-header><mat-card-title>Informes</mat-card-title></mat-card-header>
      <mat-card-content>
        <ul>
          <li><a routerLink="/informes/deuda">Cuadro de deuda</a></li>
          <li><a routerLink="/informes/mensual">Cuadro mensual</a></li>
        </ul>
      </mat-card-content>
    </mat-card>
  `,
})
export class Informes {}
