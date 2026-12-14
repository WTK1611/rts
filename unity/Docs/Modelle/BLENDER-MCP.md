# Blender MCP auf dem Mac einrichten

Ziel: Claude Code arbeitet lokal auf dem Mac direkt in deiner laufenden Blender-Instanz, sieht den
Viewport als Bild und kann Modelle Schritt für Schritt nachbessern. Aus einer Cloud-Sitzung geht das
nicht, weil sie deinen Rechner nicht erreicht.

## 1. Blender-Add-on (einmalig)

1. Add-on herunterladen: https://github.com/ahujasid/blender-mcp → Datei `addon.py`.
2. In Blender: **Edit → Preferences → Add-ons → Install…**, `addon.py` wählen, Haken setzen.
3. Im 3D-Viewport die Seitenleiste öffnen (Taste **N**), Reiter **BlenderMCP**, **Connect to Claude** klicken.
   Der Server lauscht dann auf Port 9876. Das musst du nach jedem Blender-Start erneut klicken.

## 2. Werkzeuge auf dem Mac

```bash
brew install uv            # Python-Werkzeug, mit dem der MCP-Server läuft
uvx blender-mcp --help     # einmal laden, prüft die Installation
```

## 3. Claude Code mit Blender verbinden

Im Terminal im Repo-Klon (`~/rts`):

```bash
cd ~/rts
claude mcp add blender -- uvx blender-mcp
claude mcp list            # muss "blender" zeigen
```

Damit kennt Claude Code auf dem Mac den Server `blender`. Beim Start von `claude` im Repo stehen
dann Werkzeuge wie `get_scene_info`, `get_viewport_screenshot`, `execute_blender_code` bereit.

## 4. Arbeiten

1. Blender öffnen, in der Seitenleiste **Connect to Claude**.
2. Im Terminal `cd ~/rts && claude` starten.
3. Beispiel: „Lade `unity/Tools/Blender/menschen.py` in Blender, baue Mann_01, zeig mir den Viewport
   und mach die Schultern breiter.“ Claude führt das Skript in deiner Blender-Instanz aus, holt ein
   Bildschirmfoto, ändert das Skript und baut neu.
4. Die Skripte bleiben die Quelle der Wahrheit: Änderungen landen in `unity/Tools/Blender/*.py`,
   der Export nach `unity/Assets/Landschaft/` läuft weiter über die Skripte (`python3 menschen.py`).
5. Das Sync-Skript kopiert die FBX danach ins Unity-Projekt:
   `./unity/Tools/sync-landschaft.sh "/Volumes/Dock/unity/staemme3d/My project (1)/Assets"`

## Hinweise

- Das Add-on bringt optional Hyper3D Rodin (Bild → 3D) und Poly Haven mit; beides lässt sich im
  Add-on-Panel aktivieren, Rodin braucht einen eigenen Schlüssel und ist kostenpflichtig.
- `execute_blender_code` führt beliebigen Python-Code in Blender aus. Vor dem Start einer Sitzung
  die .blend-Datei speichern.
- Läuft `uvx blender-mcp` nicht, weil `bpy` im System-Python fehlt: das ist in Ordnung, der MCP-Server
  braucht kein `bpy`, er spricht nur über den Port mit Blender.
