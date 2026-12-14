#!/usr/bin/env bash
# Deja la demo como nueva: borra la base (volumen incluido) y vuelve a levantar todo. Requiere JWT_KEY y ADMIN_PASSWORD.
set -euo pipefail
cd "$(dirname "$0")/.."
docker compose -f docker-compose.demo.yml down -v
docker compose -f docker-compose.demo.yml up -d --build
echo "Demo reiniciada: http://localhost:8080"
