#!/usr/bin/env bash
# D12: todo <input> y <textarea> de las pantallas tiene un límite (maxlength, max / [max] o calendario matDatepicker).
# Checkbox, radio y hidden quedan exceptuados. Uso: bash scripts/check-inputs.sh [carpeta]   (por defecto src/frontend/src/app)
set -euo pipefail
carpeta="${1:-src/frontend/src/app}"
python3 - "$carpeta" <<'PY'
import glob, re, sys
malos = []
for ruta in sorted(glob.glob(sys.argv[1] + '/*.ts') + glob.glob(sys.argv[1] + '/*.html')):
    if ruta.endswith('.spec.ts'):
        continue
    texto = open(ruta, encoding='utf-8').read()
    for m in re.finditer(r'<(input|textarea)\b[^>]*>', texto, re.S):
        tag = m.group(0)
        if re.search(r'type\s*=\s*["\'](checkbox|radio|hidden)["\']', tag):
            continue
        if re.search(r'\bmaxlength\s*=|\[maxlength\]|\bmax\s*=|\[max\]|matDatepicker', tag):
            continue
        linea = texto.count('\n', 0, m.start()) + 1
        malos.append(f'{ruta}:{linea}: {" ".join(tag.split())[:110]}')
if malos:
    print('check-inputs: campos sin límite (maxlength, max o calendario):')
    print('\n'.join('  ' + x for x in malos))
    sys.exit(1)
print('check-inputs: ok (todos los campos tienen límite)')
PY
