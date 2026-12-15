#!/usr/bin/env bash
# Reglas duras de AGENTS.md que se pueden verificar con un script. Sale con error si alguna se rompe.
set -u; fail=0
B=src/backend; [ -d "$B" ] || { echo "Sin backend todavía: nada que revisar"; B=""; }
if [ -n "$B" ]; then
  if grep -rnE '\b(double|float)\b[^;]*(amount|importe|monto|fee|saldo|price)' --include=*.cs "$B" | grep -v '/obj/\|/bin/'; then echo "ERROR: dinero con double/float (debe ser decimal)"; fail=1; fi
  if grep -rnE 'DELETE FROM (residents|business_units|cash_movements)|Remove(Range)?\((resident|businessUnit|cashMovement)' --include=*.cs --include=*.sql src | grep -v '/obj/\|/bin/'; then echo "ERROR: borrado físico de residentes, residencias o movimientos (RNF03)"; fail=1; fi
  # D14: toda búsqueda de texto con ILike ignora tildes (Unaccent) y fija el escape (\\) para tomar % y _ como texto.
  if grep -rnE 'ILike\(' --include=*.cs "$B/Rupi.Api" | grep -v '/obj/\|/bin/' | grep -vE 'ILike\(EF\.Functions\.Unaccent\([^;]*"\\\\"'; then echo "ERROR: ILike sin Unaccent o sin escape explícito (D14: tildes y % _ literales)"; fail=1; fi
  # Los rótulos de documentación (Estimado, Deducido, Pendiente) no pueden verse en pantalla: ni en mensajes del backend ni en la web.
  if grep -rnE 'WithMessage\("[^"]*\((Estimado|Deducido|Pendiente)\)' --include=*.cs "$B" | grep -v '/obj/\|/bin/'; then echo "ERROR: un mensaje al usuario lleva un rótulo de documentación (Estimado/Deducido/Pendiente)"; fail=1; fi
fi
# Secretos: git grep con exclusiones de pathspec (los tests, docs, seed y scripts usan claves inventadas). git grep sale
# con 0 solo si encontró algo, a diferencia de "git ls-files | xargs grep", que devolvia 123 y dejaba pasar todo.
PATRON='(password|passwd|secret|api[_-]?key|token|jwt.{0,40}key)[^=:[:space:]]{0,20}["'"'"']?[[:space:]]*[:=][[:space:]]*["'"'"'][^"'"'"' ]{8,}'
# Una referencia a variable de entorno (${VAR}) no es un secreto.
if git grep -InEi -e "$PATRON" --and --not -e '[$][{]' -- . ':!*.md' ':!src/db/seed-test.sql' ':!scripts/' ':!.github/' ':!src/backend/Rupi.Api.Tests/' ':!tests/' ':!*.spec.ts' ':!src/frontend/e2e/' ':!docs/'; then
  echo "ERROR: posible secreto en el repositorio (usar variables de entorno; las claves inventadas van solo en tests, docs o seed)"; fail=1
fi
exit $fail
