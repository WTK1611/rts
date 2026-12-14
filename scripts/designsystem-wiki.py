#!/usr/bin/env python3
"""Bringt das Design-System „Stämme – Gestaltung“ (Claude-Artefakt, Kopie unter unity/Docs/Designsystem/) ins Wiki.

- liest tokens.json (Farben, Schrift, Abstände, Radien, Schatten, Dauer, Lautstärken) und die Bausteine components/*/
- fotografiert jede Vorschau (preview.html) mit den Tokens als CSS-Variablen für sich und setzt sie auf ein Blatt; Bilder des Artefakts (/_blob/<id>)
  werden über design-system.json auf die Dateien unter unity/Assets/Landschaft/UI/ umgelenkt
- Fotos mit Chrome ohne Fenster, Blatt mit Pillow → unity/Docs/Designsystem/Bausteine.jpg
- schreibt unity/Docs/Wiki/Designsystem.md (danach scripts/wiki-bauen.py)

Aufruf: python3 scripts/designsystem-wiki.py
"""
import json, os, re, subprocess, tempfile
from pathlib import Path

WURZEL = Path(__file__).resolve().parent.parent
DS = WURZEL / "unity" / "Docs" / "Designsystem"
UI = WURZEL / "unity" / "Assets" / "Landschaft" / "UI"
WIKI = WURZEL / "unity" / "Docs" / "Wiki" / "Designsystem.md"
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
REIHE = ["Kopfleistenposten", "Einstellungsknopf", "Hinweisfeld", "Strategieknopf", "Sammelauswahl", "Auswahlfenster", "Banner", "Meldung"]


def blobs():
    """Bild-ID des Artefakts → lokale Datei (gesucht nach Dateiname unter UI/ und Docs/)."""
    d = json.loads((DS / "design-system.json").read_text())
    dateien = {}
    for wo in (UI, WURZEL / "unity" / "Docs"):
        for p in wo.rglob("*.png"): dateien.setdefault(p.name, p)
    karte = {}
    for g in d.get("assetGroups", {}).values():
        for name, f in g["files"].items():
            if name in dateien: karte[f["blob"]] = dateien[name]
    return karte


def css(t):
    z = [":root{"]
    for teil in ("color", "spacing", "radius", "shadow", "dauer"):
        for x in t[teil]["tokens"]: z.append(f"--{x['name']}:{x['value']};")
    for k, v in t["type"]["families"].items(): z.append(f"--font-{k}:{v};")
    z.append("}")
    return "".join(z)


def einzeln(t, karte, n):
    """Ein Baustein als eigene Seite mit den Tokens als CSS-Variablen; Rückgabe (html, höhe)."""
    h = (DS / "components" / n / "preview.html").read_text()
    m = re.search(r"height=(\d+)", h); hoehe = int(m.group(1)) if m else 200
    h = re.sub(r"<script>.*?</script>", "", h, flags=re.S)
    h = re.sub(r"<!--.*?-->", "", h, flags=re.S)
    h = re.sub(r"/_blob/([0-9a-f]+)", lambda m: karte[m.group(1)].as_uri() if m.group(1) in karte else "", h)
    return f'<!DOCTYPE html><html><head><meta charset="utf-8"><style>{css(t)}</style></head><body>{h}</body></html>', hoehe


def foto(html, breite, hoehe, tmp, name):
    q = Path(tmp) / f"{name}.html"; q.write_text(html); png = Path(tmp) / f"{name}.png"
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files",
                    f"--screenshot={png}", f"--window-size={breite},{hoehe}", "--default-background-color=1c1713ff", q.as_uri()],
                   check=True, capture_output=True)
    return png


def rendern(t, karte, ziel):
    """Jeder Baustein für sich fotografiert, dann zweispaltig mit Überschrift auf ein Blatt."""
    from PIL import Image, ImageDraw, ImageFont
    B = 560
    with tempfile.TemporaryDirectory() as tmp:
        bilder = []
        for n in REIHE:
            if not (DS / "components" / n / "preview.html").exists(): continue
            html, hoehe = einzeln(t, karte, n)
            im = Image.open(foto(html, B, hoehe + 200, tmp, n)).convert("RGB")
            px = im.load(); g = px[1, im.height - 1]; unten = im.height
            while unten > 40 and all(sum(abs(a - b) for a, b in zip(px[x, unten - 1], g)) < 6 for x in range(0, B, 3)): unten -= 1
            bilder.append((n, im.crop((0, 0, B, unten + 16))))
    try: schrift = ImageFont.truetype("/System/Library/Fonts/Supplemental/Georgia Bold.ttf", 20)
    except OSError: schrift = ImageFont.load_default()
    rand, kopf, spalten = 16, 30, 2
    zeilen = [bilder[i:i + spalten] for i in range(0, len(bilder), spalten)]
    hoehe = rand + 44 + sum(kopf + max(b.height for _, b in z) + rand for z in zeilen)
    blatt = Image.new("RGB", (rand + spalten * (B + rand), hoehe), (28, 23, 19))
    d = ImageDraw.Draw(blatt)
    d.text((rand, rand), "Stämme – Gestaltung: Bausteine", fill=(242, 230, 208), font=ImageFont.truetype("/System/Library/Fonts/Supplemental/Georgia Bold.ttf", 26) if schrift != ImageFont.load_default() else schrift)
    y = rand + 44
    for z in zeilen:
        for i, (n, b) in enumerate(z):
            x = rand + i * (B + rand)
            d.text((x, y), n, fill=(224, 160, 74), font=schrift)
            blatt.paste(b, (x, y + kopf))
            d.rectangle((x - 1, y + kopf - 1, x + B, y + kopf + b.height), outline=(107, 88, 68))
        y += kopf + max(b.height for _, b in z) + rand
    blatt.save(ziel, quality=90)


def tabelle(kopf, zeilen):
    z = ["| " + " | ".join(kopf) + " |", "|" + "---|" * len(kopf)]
    z += ["| " + " | ".join(str(c).replace("|", "\\|") for c in r) + " |" for r in zeilen]
    return "\n".join(z)


def seite(t):
    readme = (DS / "README.md").read_text()
    grund = re.search(r"## Grundsätze\n\n(.*?)\n## ", readme, flags=re.S).group(1).strip()
    z = ["# Designsystem", "",
         "Das Design-System **„Stämme – Gestaltung“** als Nachschlagewerk: Grundsätze, alle Tokens und die Bausteine der Oberfläche. "
         "Es liegt als Claude-Artefakt (Typ „Design System“) vor; eine Kopie seiner Dateien steht in `unity/Docs/Designsystem/` "
         "(`tokens.json`, `design-system.json`, `components/<Baustein>/README.md` und `preview.html`). Diese Seite schreibt "
         "`scripts/designsystem-wiki.py` aus der Kopie. Quelle im Code bleibt `Gestaltung.cs`; Erklärungen zu Bildregeln, Kopfleiste und Entwürfen stehen auf [[Gestaltung]].", "",
         "![Bausteine des Design-Systems](../Designsystem/Bausteine.jpg)", "",
         "## Grundsätze", "", grund, "",
         "## Farben", "",
         tabelle(["Token", "Wert", "Wofür"], [(f"`{x['name']}`", f"`{x['value']}`", x.get("usage", "")) for x in t["color"]["tokens"]]), "",
         "## Schrift", "",
         "Familien: " + ", ".join(f"`{k}` = {v}" for k, v in t["type"]["families"].items()) + ".", "",
         tabelle(["Stil", "Gruppe", "Größe / Zeile", "Gewicht", "Wofür", "Beispiel"],
                 [(f"`{s['name']}`", g["name"], f"{s['fontSize']} / {s['lineHeight']}", s["fontWeight"], s.get("usage", ""), s.get("sample", ""))
                  for g in t["type"]["groups"] for s in g["styles"]]), ""]
    for teil, titel in (("spacing", "Abstände"), ("radius", "Radien"), ("shadow", "Schatten"), ("dauer", "Dauer"), ("lautstaerke", "Lautstärken")):
        z += [f"## {titel}", "", tabelle(["Token", "Wert", "Wofür"], [(f"`{x['name']}`", f"`{x['value']}`", x.get("usage", "")) for x in t[teil]["tokens"]]), ""]
    z += ["## Bausteine", ""]
    for n in REIHE:
        p = DS / "components" / n / "README.md"
        if not p.exists(): continue
        text = p.read_text().strip().split("\n", 1)
        z += [f"### {n}", "", text[1].strip() if len(text) > 1 else "", ""]
    z += ["## Bildgruppen", ""]
    d = json.loads((DS / "design-system.json").read_text())
    for g, v in d.get("assetGroups", {}).items():
        z.append(f"- **{g}:** " + ", ".join(n[:-4] for n in v["order"]))
    z += ["", "## Stand gegen den Code (13.12.2026)", "",
          "Das Artefakt zeigt den Stand vom Mittag des 13.12.2026. Seither geändert, im Code (`Gestaltung.cs`) gilt:", "",
          "- **Einstellungsknopf** ist ein 3D-Steinknopf wie die Strategieknöpfe und öffnet das Einstellungsfenster mit sechs Lautstärkereglern (siehe [[Statusleiste]], [[Oberflaeche]]).",
          "- **Lautstärken:** `ton-donner` 0,9 (nicht 1), neu `ton-tiere` 0,8 für die Tierrufe ([[Geraeusche]]).",
          ""]
    WIKI.write_text("\n".join(z))


def main():
    t = json.loads((DS / "tokens.json").read_text())
    karte = blobs()
    rendern(t, karte, DS / "Bausteine.jpg")
    seite(t)
    print("Designsystem:", len(karte), "Bilder zugeordnet →", WIKI)


if __name__ == "__main__":
    main()
