#!/usr/bin/env bash
# Prueba de check-rules.sh: un repositorio de juguete con un secreto plantado tiene que fallar, y uno limpio (o con
# claves inventadas solo en tests, docs y seed) tiene que pasar. Sale con error si el control no funciona.
set -u
RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
fallas=0

nuevo_repo() {
  d="$(mktemp -d)"; git -C "$d" init -q; mkdir -p "$d/scripts" "$d/src/backend/Rupi.Api" "$d/src/backend/Rupi.Api.Tests"
  cp "$RAIZ/scripts/check-rules.sh" "$d/scripts/"; echo "$d"
}
resultado() { # $1 = descripción, $2 = esperado (0 pasa, 1 falla), $3 = repo
  ( cd "$3" && git add -A && bash scripts/check-rules.sh >/dev/null 2>&1 ); real=$?
  if [ "$real" -eq "$2" ]; then echo "ok:    $1"; else echo "FALLA: $1 (esperado $2, salió $real)"; fallas=1; fi
  rm -rf "$3"
}

r=$(nuevo_repo); echo 'class A { }' > "$r/src/backend/Rupi.Api/A.cs"
resultado "repositorio limpio pasa" 0 "$r"

r=$(nuevo_repo); echo 'var password = "SuperSecreto12345";' > "$r/src/backend/Rupi.Api/Config.cs"
resultado "contraseña en codigo de produccion falla" 1 "$r"

r=$(nuevo_repo); echo '{ "Jwt": { "Key": "clave-real-muy-larga-1234567890" }, "apikey": "abcdefghijk123" }' > "$r/src/backend/Rupi.Api/appsettings.json"
resultado "apikey en appsettings falla" 1 "$r"

r=$(nuevo_repo); echo 'var password = "Clave-larga-12345"; // clave inventada de prueba' > "$r/src/backend/Rupi.Api.Tests/T.cs"
resultado "clave inventada solo en tests pasa" 0 "$r"

r=$(nuevo_repo); printf 'services:\n  api:\n    environment:\n      Jwt__Key: "${JWT_KEY:?definir JWT_KEY}"\n' > "$r/docker-compose.demo.yml"
resultado "referencia a variable de entorno pasa" 0 "$r"

r=$(nuevo_repo); echo 'decimal importe = 1m; double amount = 2.0;' > "$r/src/backend/Rupi.Api/Dinero.cs"
resultado "dinero con double falla" 1 "$r"

r=$(nuevo_repo); echo 'q.Where(u => EF.Functions.ILike(u.Name, patron));' > "$r/src/backend/Rupi.Api/Busca.cs"
resultado "ILike sin Unaccent falla (D14)" 1 "$r"

r=$(nuevo_repo); echo 'q.Where(u => EF.Functions.ILike(EF.Functions.Unaccent(u.Name), EF.Functions.Unaccent(patron), "\\"));' > "$r/src/backend/Rupi.Api/Busca.cs"
resultado "ILike con Unaccent y escape pasa (D14)" 0 "$r"

exit $fallas
