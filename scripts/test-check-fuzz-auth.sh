#!/usr/bin/env bash
# Prueba el control check-fuzz-auth.sh con el texto real que imprime Schemathesis: el aviso de la corrida que quedó sin sesión (68 operaciones solo con 401/403)
# debe hacer fallar; una corrida sin aviso o con pocas operaciones pasa; un log sin la corrida (vacío o sin Schemathesis) también falla.
set -euo pipefail
tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
cat > "$tmp/sin-sesion.log" <<'LOG'
 ✅  Fuzzing (in 7.79s)
=================================== WARNINGS ===================================

Authentication failed: 68 operations returned only 401/403 responses

401 Unauthorized (68 operations):
  - GET /api/audit-log
=================================== SUMMARY ====================================
LOG
if bash scripts/check-fuzz-auth.sh "$tmp/sin-sesion.log" 2 >/dev/null 2>&1; then echo "FALLO: no detectó la corrida sin sesión (68 operaciones con 401/403)"; exit 1; fi
cat > "$tmp/con-sesion.log" <<'LOG'
 ✅  Fuzzing (in 2.18s)
=================================== SUMMARY ====================================
 5818 generated, 5818 passed
LOG
bash scripts/check-fuzz-auth.sh "$tmp/con-sesion.log" 2 >/dev/null || { echo "FALLO: rechazó una corrida con sesión vigente"; exit 1; }
printf 'Authentication failed: 2 operations returned only 401/403 responses\n 5818 generated, 5818 passed\n' > "$tmp/pocas.log"
bash scripts/check-fuzz-auth.sh "$tmp/pocas.log" 2 >/dev/null || { echo "FALLO: rechazó 2 operaciones con 401/403 con límite 2"; exit 1; }
printf 'Authentication failed: 3 operations returned only 401/403 responses\n 5818 generated, 5818 passed\n' > "$tmp/muchas.log"
if bash scripts/check-fuzz-auth.sh "$tmp/muchas.log" 2 >/dev/null 2>&1; then echo "FALLO: no detectó 3 operaciones con límite 2"; exit 1; fi
# Con colores del terminal el aviso se reconoce igual.
printf '\033[1mAuthentication failed: 68 operations returned only 401/403 responses\033[0m\n 5818 generated\n' > "$tmp/color.log"
if bash scripts/check-fuzz-auth.sh "$tmp/color.log" 2 >/dev/null 2>&1; then echo "FALLO: no detectó el aviso con colores"; exit 1; fi
# Un log vacío o sin la salida de Schemathesis no puede dar por buena la corrida.
: > "$tmp/vacio.log"
if bash scripts/check-fuzz-auth.sh "$tmp/vacio.log" 2 >/dev/null 2>&1; then echo "FALLO: dio por buena una corrida vacía"; exit 1; fi
if bash scripts/check-fuzz-auth.sh "$tmp/no-existe.log" 2 >/dev/null 2>&1; then echo "FALLO: dio por buena una corrida sin log"; exit 1; fi
echo "test-check-fuzz-auth: ok"
