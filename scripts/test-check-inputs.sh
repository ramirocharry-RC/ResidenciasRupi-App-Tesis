#!/usr/bin/env bash
# Prueba el control: planta un campo sin límite y verifica que check-inputs.sh falla; con límite pasa.
set -euo pipefail
tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
echo '<input matInput formControlName="x" />' > "$tmp/malo.ts"
if bash scripts/check-inputs.sh "$tmp" >/dev/null 2>&1; then echo "FALLO: no detectó el campo sin límite"; exit 1; fi
echo '<input matInput formControlName="x" maxlength="10" /> <input type="checkbox" /> <input type="number" [max]="5" /> <input matDatepicker />' > "$tmp/malo.ts"
bash scripts/check-inputs.sh "$tmp" >/dev/null || { echo "FALLO: rechazó campos con límite"; exit 1; }
printf '<textarea\n  formControlName="t"></textarea>' > "$tmp/malo.ts"
if bash scripts/check-inputs.sh "$tmp" >/dev/null 2>&1; then echo "FALLO: no detectó el textarea sin límite"; exit 1; fi
echo "test-check-inputs: ok"
