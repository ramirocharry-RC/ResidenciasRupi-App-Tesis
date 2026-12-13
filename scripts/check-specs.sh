#!/usr/bin/env bash
# Cada historia con spec debe tener al menos un criterio de error y uno de borde (Definition of Ready).
set -u; fail=0
shopt -s nullglob
files=(docs/specs/Spec-*.md docs/historias/HU*.md)
[ ${#files[@]} -gt 0 ] || { echo "Sin specs todavía"; exit 0; }
for f in "${files[@]}"; do
  awk -v F="$f" '
    /^### H[UR]/ { if (id!="") chk(); id=$2; e=0; b=0 }
    /\[error/ { e=1 } /\[borde/ { b=1 }
    END { if (id!="") chk() }
    function chk() { if (!e || !b) { printf "FALTA en %s %s: error=%d borde=%d\n", F, id, e, b; bad=1 } }
    END { exit bad }' "$f" || fail=1
done
exit $fail
