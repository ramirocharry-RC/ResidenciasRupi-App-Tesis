#!/usr/bin/env bash
# Control del fuzzing con sesión (jefe 19/12): la corrida de Schemathesis que va con el token tiene que probar la lógica autenticada. Si Schemathesis avisa
# «Authentication failed: N operations returned only 401/403 responses» con N mayor que el máximo permitido, la sesión se perdió (por ejemplo, el fuzzer llamó a
# /api/auth/logout y el token quedó revocado) y el job falla en vez de dar por buena una corrida que casi no probó nada.
# Uso: bash scripts/check-fuzz-auth.sh <log de la corrida con token> [máximo de operaciones solo con 401/403; por defecto 2]
set -euo pipefail
log="${1:?falta el log de la corrida con token}"
maximo="${2:-2}"
[ -s "$log" ] || { echo "check-fuzz-auth: el log '$log' no existe o está vacío: no se puede dar por buena la corrida"; exit 1; }
limpio="$(sed 's/\x1b\[[0-9;]*m//g' "$log")"
# Una corrida que no llegó a generar casos tampoco vale.
echo "$limpio" | grep -Eq '[0-9]+ generated' || { echo "check-fuzz-auth: el log no muestra casos generados por Schemathesis"; exit 1; }
n="$(echo "$limpio" | sed -n 's/.*Authentication failed: \([0-9]\+\) operations\? returned only 401\/403.*/\1/p' | sort -n | tail -n1)"
n="${n:-0}"
if [ "$n" -gt "$maximo" ]; then
  echo "check-fuzz-auth: $n operaciones respondieron solo 401/403 con el token (máximo permitido: $maximo): el fuzzing con sesión no está probando la lógica autenticada."
  exit 1
fi
echo "check-fuzz-auth: ok ($n operaciones solo con 401/403, máximo $maximo)"
