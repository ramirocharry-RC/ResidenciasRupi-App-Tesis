#!/usr/bin/env bash
# Reglas duras de AGENTS.md que se pueden verificar con un script. Sale con error si alguna se rompe.
set -u; fail=0
B=src/backend; [ -d "$B" ] || { echo "Sin backend todavía: nada que revisar"; B=""; }
if [ -n "$B" ]; then
  if grep -rnE '\b(double|float)\b[^;]*(amount|importe|monto|fee|saldo|price)' --include=*.cs "$B" | grep -v '/obj/\|/bin/'; then echo "ERROR: dinero con double/float (debe ser decimal)"; fail=1; fi
  if grep -rnE 'DELETE FROM (residents|business_units|cash_movements)|Remove(Range)?\((resident|businessUnit|cashMovement)' --include=*.cs --include=*.sql src | grep -v '/obj/\|/bin/'; then echo "ERROR: borrado físico de residentes, residencias o movimientos (RNF03)"; fail=1; fi
fi
if git ls-files | xargs -r grep -InE '(password|secret|apikey|token)\s*[:=]\s*["'\''][^"'\'' ]{8,}' -- ':!*.md' ':!src/db/seed-test.sql' ':!scripts/*' ':!.github/*' 2>/dev/null; then echo "ERROR: posible secreto en el repositorio"; fail=1; fi
exit $fail
