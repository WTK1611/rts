#!/usr/bin/env bash
# Rollt Landing Page und Wiki (public/wiki) auf netcup aus: Container rts-wiki in /opt/rts-wiki, wie blox3d.
# Vorher einmalig scripts/wiki-caddy.sh, damit der gemeinsame Caddy die Adresse kennt.
#   ./scripts/wiki-deploy.sh            (HOST=netcup, SSH-Alias aus ~/.ssh/config)
set -euo pipefail
HOST="${HOST:-netcup}"
cd "$(dirname "$0")/.."
echo "[wiki] 1/3 Wiki bauen"
python3 scripts/wiki-bauen.py >/dev/null
[ -f public/wiki/index.html ] || { echo "public/wiki/index.html fehlt"; exit 1; }
echo "[wiki] 2/3 nach ${HOST}:/opt/rts-wiki"
# Frischer Ordner, dann tauschen (gelöschte Seiten bleiben so nicht liegen); voriger Stand als /opt/rts-wiki.prev
COPYFILE_DISABLE=1 tar -c --no-xattrs -s ',^wiki,site,' -C deploy/wiki Dockerfile Caddyfile docker-compose.yml -C ../../public wiki \
  | ssh "$HOST" 'set -e; N=/opt/rts-wiki.new; rm -rf "$N"; mkdir -p "$N"; tar -x -C "$N"
    rm -rf /opt/rts-wiki.prev; if [ -d /opt/rts-wiki ]; then mv /opt/rts-wiki /opt/rts-wiki.prev; fi; mv "$N" /opt/rts-wiki
    cd /opt/rts-wiki && docker compose up -d --build && docker image prune -f >/dev/null'
echo "[wiki] 3/3 Prüfung"
ssh "$HOST" 'for i in $(seq 1 15); do c=$(curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8790/index.html || true); [ "$c" = 200 ] && { echo "rts-wiki: antwortet ($c)"; exit 0; }; sleep 2; done; echo "rts-wiki: $c"; docker logs --tail 20 rts-wiki; exit 1'
echo "[wiki] fertig: https://staemme.37-120-165-227.sslip.io/"
