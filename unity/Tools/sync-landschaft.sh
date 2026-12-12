#!/usr/bin/env bash
# Kopiert die Low-Poly-Modelle (unity/Assets/Landschaft) in den Assets-Ordner eines
# Unity-Projekts, z. B. auf dem Mac. Unity legt die .meta-Dateien beim nächsten Fokus selbst an.
#
#   ./unity/Tools/sync-landschaft.sh                       # Standardziel (siehe ZIEL)
#   ./unity/Tools/sync-landschaft.sh "/Pfad/zu/Projekt/Assets"
#
# Erwartet Git LFS, damit .fbx/.blend echte Dateien sind (git lfs pull).
set -euo pipefail
HIER="$(cd "$(dirname "$0")/.." && pwd)"
QUELLE="$HIER/Assets/Landschaft"
ZIEL="${1:-/Volumes/Dock/unity/staemme3d/My project (1)/Assets}"

if [ ! -d "$ZIEL" ]; then
  echo "Zielordner nicht gefunden: $ZIEL" >&2; exit 1
fi
if head -c 7 "$QUELLE"/Baeume/*.fbx 2>/dev/null | grep -q "version"; then
  echo "Die .fbx-Dateien sind noch LFS-Zeiger. Bitte erst: git lfs pull" >&2; exit 1
fi

# nur FBX und Farblisten, keine .obj/.mtl-Doppel (FBX genügt Unity), kein .blend
( cd "$QUELLE" && find . -type f \( -name '*.fbx' -o -name '*.farben.json' \) ) | while read -r f; do
  mkdir -p "$ZIEL/Landschaft/$(dirname "$f")"
  cp -v "$QUELLE/$f" "$ZIEL/Landschaft/$f"
done
echo
echo "Fertig: $(find "$ZIEL/Landschaft" -name '*.fbx' | wc -l | tr -d ' ') FBX-Dateien in $ZIEL/Landschaft"
echo "In Unity: Project-Fenster → Assets/Landschaft/Baeume; FBX in die Szene ziehen, Skalierung 1 lassen."
