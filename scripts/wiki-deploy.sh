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
# Stempel: Schritt 3 prüft, dass der Server genau diesen Stand ausliefert, nicht nur irgendeine Seite
STAND="$(git rev-parse --short HEAD) $(date +%Y-%m-%dT%H:%M:%S)"
echo "$STAND" > public/wiki/stand.txt
echo "[wiki] 2/3 nach ${HOST}:/opt/rts-wiki"
# Frischer Ordner, dann tauschen (gelöschte Seiten bleiben so nicht liegen); voriger Stand als /opt/rts-wiki.prev.
# Ohne Zwischenspeicher bauen und den Container immer neu starten: am 14.12.2026 nahm Docker für „COPY site“ den alten
# Stand aus dem Zwischenspeicher, das Abbild blieb gleich und der Container lief mit den alten Seiten weiter.
COPYFILE_DISABLE=1 tar -c --no-xattrs -s ',^wiki,site,' -C deploy/wiki Dockerfile Caddyfile docker-compose.yml -C ../../public wiki \
  | ssh "$HOST" 'set -e; N=/opt/rts-wiki.new; rm -rf "$N"; mkdir -p "$N"; tar -x -C "$N"
    rm -rf /opt/rts-wiki.prev; if [ -d /opt/rts-wiki ]; then mv /opt/rts-wiki /opt/rts-wiki.prev; fi; mv "$N" /opt/rts-wiki
    cd /opt/rts-wiki && docker compose build --no-cache && docker compose up -d --force-recreate && docker image prune -f >/dev/null'
echo "[wiki] 3/3 Prüfung"
ssh "$HOST" "for i in \$(seq 1 15); do s=\$(curl -s http://127.0.0.1:8790/stand.txt || true); [ \"\$s\" = '$STAND' ] && { echo 'rts-wiki: neuer Stand $STAND'; exit 0; }; sleep 2; done; echo \"rts-wiki: liefert '\$s' statt '$STAND'\"; docker logs --tail 20 rts-wiki; exit 1"
echo "[wiki] fertig: https://staemme.37-120-165-227.sslip.io/"
