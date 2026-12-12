#!/usr/bin/env bash
# Trägt das Wiki in den gemeinsamen Caddy auf netcup ein (einmalig): staemme.37-120-165-227.sslip.io -> rts-wiki:80.
# Sichert das Caddyfile, prüft mit „caddy validate“ und stellt bei Fehler den alten Stand wieder her.
# Eigene Domain später: DNS-A-Eintrag auf 37.120.165.227 und die Domain vor die sslip-Adresse in den Block schreiben.
set -euo pipefail
HOST="${HOST:-netcup}"
ssh "$HOST" 'bash -s' <<'REMOTE'
set -euo pipefail
F=/opt/soapify/deploy/Caddyfile
C=soapify-caddy-1
if grep -q '^staemme\.37-120-165-227\.sslip\.io' "$F"; then echo "Wiki steht schon im Caddyfile."; exit 0; fi
B="/root/Caddyfile.bak-$(date +%F-%H%M)-rts-wiki"
cp "$F" "$B"
printf '\nstaemme.37-120-165-227.sslip.io {\n\tencode zstd gzip\n\theader {\n\t\tStrict-Transport-Security "max-age=31536000"\n\t\tX-Content-Type-Options nosniff\n\t\tReferrer-Policy strict-origin-when-cross-origin\n\t}\n\treverse_proxy rts-wiki:80\n}\n' >> "$F"
if docker exec "$C" caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile >/dev/null 2>&1; then
  docker exec "$C" caddy reload --config /etc/caddy/Caddyfile --adapter caddyfile
  echo "Caddy neu geladen. Sicherung: $B"
else
  cat "$B" > "$F"
  echo "Caddyfile ungültig, alter Stand wiederhergestellt (Sicherung: $B)."
  exit 1
fi
REMOTE
echo "Fertig: https://staemme.37-120-165-227.sslip.io/ (Zertifikat holt Caddy beim ersten Aufruf)."
