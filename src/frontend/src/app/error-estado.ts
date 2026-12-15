import { Injectable } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { ErrorStateMatcher } from '@angular/material/core';

/**
 * Cuándo un campo se pinta de error: solo si es inválido y la persona lo tocó. La regla de Angular Material por omisión
 * suma "el formulario fue enviado", y esa marca sigue puesta después de `reset()`: tras un alta exitosa todos los campos
 * vacíos aparecían en rojo con «es obligatorio». Se aplica a todos los formularios (se provee en el módulo raíz).
 */
@Injectable()
export class SoloTocados implements ErrorStateMatcher {
  isErrorState(control: AbstractControl | null): boolean {
    return !!control && control.invalid && control.touched;
  }
}
