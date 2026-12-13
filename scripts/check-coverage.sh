#!/usr/bin/env bash
# Uso: check-coverage.sh 80  -> falla si la cobertura de líneas es menor al umbral.
min=${1:-80}
f=$(find TestResults -name 'coverage.cobertura.xml' 2>/dev/null | head -1)
[ -n "$f" ] || { echo "Sin reporte de cobertura (sin backend todavía)"; exit 0; }
rate=$(grep -o 'line-rate="[0-9.]*"' "$f" | head -1 | grep -o '[0-9.]*')
pct=$(awk -v r="$rate" 'BEGIN{printf "%d", r*100}')
echo "Cobertura de líneas: ${pct}% (mínimo ${min}%)"
[ "$pct" -ge "$min" ]
