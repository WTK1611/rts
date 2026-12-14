#!/usr/bin/env python3
"""Baut aus unity/Docs/Wiki/*.md die Landing Page mit Wiki unter public/wiki/ (statisch, wird von Vite mit ausgeliefert).

Aufruf: python3 scripts/wiki-bauen.py
- Start.md wird zur Landing Page index.html (Icon, Titel, Karten zu allen Seiten).
- Jede andere Seite wird zu <name>.html mit Seitenleiste.
- [[Wikilinks]] und Links auf .md werden zu .html; verlinkte Bilder aus Docs werden nach public/wiki/bilder/ kopiert
  und als JPEG mit höchstens 1200 px Kante abgelegt (sips, macOS), damit die Seite leicht bleibt.
"""
import re, shutil, subprocess, sys
from pathlib import Path
import markdown

WURZEL = Path(__file__).resolve().parent.parent
QUELLE = WURZEL / "unity" / "Docs" / "Wiki"
ZIEL = WURZEL / "public" / "wiki"
BILDER = ZIEL / "bilder"

REIHENFOLGE = ["Start", "Welt", "Erdball", "Wanderkarte", "Zoomkette", "Steinzeit-Leben", "Alltag", "Steinzeit-Wirtschaft", "Fundstaetten", "Objekte", "Menschen", "Ernaehrung", "Tiere", "Wirtschaft", "Technologie", "Lager", "Oberflaeche", "Statusleiste",
               "Wetter-und-Zeit", "Effekte", "Steuerung", "Strategien", "Geraeusche", "Gestaltung", "Designsystem", "Regeln-Webspiel", "Werkzeuge", "Tests", "Bilder", "Unklar"]

STIL = """
/* Gestaltung nach dem Design-System des Spiels (Gestaltung.cs): Höhlenmalerei, Ocker und Kreide auf dunklem Stein, Holz und Leder */
:root { --grund:#1c1713; --stein:#3a3029; --stein2:#2c241f; --rand:#6b5844; --ocker:#e0a04a; --kreide:#f2e6d0; --roetel:#c9553b;
        --holz:#9e733d; --gold:#f5d17a; --text:#f2ede0; --dim:#c9bda4; --titel:#dcc79a; --gras:#7bb662; }
* { box-sizing:border-box }
body { margin:0; font:16px/1.6 -apple-system, "Segoe UI", Roboto, sans-serif; color:var(--text);
       background:var(--grund) radial-gradient(ellipse at 20% 0%, #2a221c 0%, transparent 60%) fixed }
a { color:var(--ocker); text-decoration:none } a:hover { color:var(--gold); text-decoration:underline }
.kopf { display:flex; align-items:center; gap:16px; padding:12px 24px; position:sticky; top:0; z-index:5;
        background:linear-gradient(#433730, #2c241f); border-bottom:2px solid var(--rand); box-shadow:0 3px 12px #0008 }
.kopf img { width:46px; height:46px; border-radius:10px; border:2px solid var(--holz) }
.kopf h1 { font:700 21px Georgia, "Times New Roman", serif; margin:0; color:var(--kreide); letter-spacing:.3px } .kopf .dim { color:var(--dim); font-size:13px }
.rahmen { display:grid; grid-template-columns:240px 1fr; min-height:calc(100vh - 74px) }
nav { padding:18px 12px; background:#17130f; border-right:2px solid #3a3029 }
nav a { display:block; padding:6px 12px; margin:2px 0; border-radius:8px; color:var(--text); border:1px solid transparent }
nav a.aktiv, nav a:hover { background:var(--stein); border-color:var(--rand); color:var(--gold); text-decoration:none }
main { padding:28px 40px; max-width:1040px }
main img { max-width:100%; border-radius:10px; border:2px solid var(--holz); box-shadow:0 4px 14px #0009; margin:8px 0 }
h1, h2, h3 { font-family:Georgia, "Times New Roman", serif; color:var(--kreide); line-height:1.25 }
h1 { font-size:30px } h2 { color:var(--titel); border-bottom:2px dotted var(--rand); padding-bottom:6px; margin-top:38px } h3 { color:var(--ocker) }
strong { color:var(--kreide) }
table { border-collapse:separate; border-spacing:0; width:100%; margin:14px 0; font-size:14.5px; border:2px solid var(--rand); border-radius:10px; overflow:hidden }
th, td { border-bottom:1px solid #4a3d33; border-right:1px solid #4a3d33; padding:6px 10px; text-align:left; vertical-align:top }
th { background:linear-gradient(#433730, #352b24); color:var(--titel); font-weight:600 } tr:nth-child(even) td { background:#ffffff06 }
tr > :last-child { border-right:0 } tr:last-child td { border-bottom:0 }
code { background:#120f0c; border:1px solid #3a3029; padding:1px 5px; border-radius:5px; font-size:0.92em; color:var(--gold) }
pre { background:#120f0c; border:1px solid var(--rand); padding:12px; border-radius:8px; overflow:auto } pre code { border:0 }
blockquote { border-left:4px solid var(--ocker); background:#2c241f88; margin:0; padding:6px 14px; color:var(--dim); border-radius:0 8px 8px 0 }
hr { border:0; border-top:2px dotted var(--rand) }
.held { display:grid; grid-template-columns:1fr 1fr; gap:32px; align-items:center; margin:12px 0 28px }
.held img { width:100%; max-width:420px; border:0; box-shadow:none } .held p { font-size:18px; color:var(--dim) }
.held h1 { font-size:38px; color:var(--kreide); text-shadow:0 2px 6px #000 }
.karten { display:grid; grid-template-columns:repeat(auto-fill, minmax(230px, 1fr)); gap:14px; margin:18px 0 }
.karte { display:block; background:linear-gradient(#3a3029, #2c241f); border:2px solid var(--rand); border-radius:14px; padding:14px 16px; color:var(--text);
         box-shadow:0 3px 10px #0007, inset 0 1px 0 #ffffff14 }
.karte:hover { border-color:var(--ocker); text-decoration:none; color:var(--text) } .karte b { display:block; font-family:Georgia, serif; color:var(--ocker); margin-bottom:4px; font-size:17px }
.knopf { display:inline-block; background:linear-gradient(#e7ae5c, #c98a35); color:#1c1410; padding:10px 18px; border-radius:10px; font-weight:700; margin-right:10px;
         border:2px solid #7a5428; box-shadow:0 3px 8px #0008 }
.knopf:hover { color:#1c1410; text-decoration:none; filter:brightness(1.08) }
@media (max-width: 800px) { .rahmen { grid-template-columns:1fr } nav { display:flex; flex-wrap:wrap; gap:4px; border-right:0; border-bottom:2px solid #3a3029 } .held { grid-template-columns:1fr } main { padding:20px } }
"""

KARTEN_TEXT = {
    "Welt": "Insel, Gelände, See, Fluss, Meer, Himmel, Bodenplatten, große Welt",
    "Erdball": "Die Erde vor 21 000 Jahren: Eiszeit, Klimazonen, Flüsse, Seen, Wetter, wo Menschen lebten",
    "Wanderkarte": "Frankreich vor 21 000 Jahren, 1 Feld = 2,5 km: der Stamm wandert über Steppe, Flüsse und an den Eisrand",
    "Zoomkette": "Vom Erdball über die Wanderkarte bis ins Lager des Stamms und zurück, mit dem Mausrad",
    "Steinzeit-Leben": "Wie Jäger und Sammler lebten (nach Harari): Gruppe, Arbeit, Essen, Kinder, Glaube, Jagd – und was das Spiel daraus machen kann",
    "Alltag": "Tageslauf, Arbeit und freie Zeit, Arbeitsteilung, Rollen wie Kundschafter und Großmutter, Erkundung neuer Plätze",
    "Steinzeit-Wirtschaft": "Einkommen und Verbrauch, Verarbeitungsketten, Rezepte und Technologiebaum für das Solutréen",
    "Fundstaetten": "354 echte Fundorte und heilige Plätze mit Koordinaten: Bilderhöhlen, Lagerplätze, Carnac, Stonehenge",
    "Objekte": "Alle Modelle: Bäume, Pflanzen, Steine, Lager, Gegenstände, Heilige Orte",
    "Menschen": "Altersklassen, Clips, Rollen, Tag und Nacht, Werkzeuge",
    "Ernaehrung": "Kalorien je Lebensmittel, Verbrauch nach Tätigkeit, Energie, Müdigkeit, Verfassung, Verfall und Tod",
    "Tiere": "Herden, Leittier, Beute und Raubtiere, Feuerschutz, Wasser und Luft",
    "Wirtschaft": "Ressourcen, Verbrauch, Speisefolge, Rezepte, Handwerker",
    "Technologie": "Technologiebaum, Forschungsziele, Rezepte, Jagdarten (Vorschlag)",
    "Lager": "Speicher je Rohstoff: Korb, Trockengestell, Grube, Holzstapel; Füllstand im 3D und im Fenster",
    "Oberflaeche": "Alle Flächen auf dem Schirm: Leiste, Banner, Minikarte, Auswahlfenster, Befehle",
    "Statusleiste": "Posten, Symbole, Bilanz, Mouse-over, Warnungen",
    "Wetter-und-Zeit": "Tag, Mond, Jahreszeiten, Wetter, Regenbogen, Feuer",
    "Effekte": "Sonne, Mond, Sterne, Wolken, Regen, Schnee, Feuer, Wasser, Tiefenschärfe",
    "Steuerung": "Kamera, Auswahl, Befehle mit rechter Maus, Gruppentasten, Minikarte",
    "Strategien": "Stammesstrategien per Taste: Lager, Verteidigen, Sammeln, Jagen, Erholen, Zelte",
    "Geraeusche": "Alle Geräusche: vorhanden und fehlend, Auslöser, Lautstärken, Vorgaben",
    "Gestaltung": "Design-System: Farben, Schrift, Abstände, Bausteine, Bildregeln, Entwürfe",
    "Designsystem": "Das Design-System „Stämme – Gestaltung“: alle Tokens und Bausteine zum Nachschlagen",
    "Regeln-Webspiel": "Alle Regeln des alten Browserspiels, vollständig, zum Vergleich",
    "Werkzeuge": "Blender-Skripte, Modellblätter, Sync, Menüpunkte",
    "Bilder": "Alle erzeugten Bilder: ElevenLabs-Vorlagen, Meshy-Ausschnitte und -Texturen, Modellbilder, Bildschirmfotos",
    "Unklar": "Alle offenen Fragen an einer Stelle, mit Empfehlung und Feld für die Entscheidung",
    "Tests": "Automatische Tests: Logik, Szenenaufbau, Simulation im Play-Modus, Bildprüfung",
}


def bild_kopieren(pfad: Path) -> str:
    """Kopiert als JPEG mit höchstens 1200 px Breite nach bilder/ (sips, macOS); PNG-Renderings sind sonst mehrere MB groß."""
    BILDER.mkdir(parents=True, exist_ok=True)
    ziel = BILDER / (pfad.stem + ".jpg")
    if not ziel.exists() or ziel.stat().st_mtime < pfad.stat().st_mtime:
        subprocess.run(["sips", "-s", "format", "jpeg", "-s", "formatOptions", "82", "--resampleHeightWidthMax", "1200", str(pfad), "--out", str(ziel)], capture_output=True)
        if not ziel.exists():
            shutil.copy2(pfad, BILDER / pfad.name)
            return "bilder/" + pfad.name
    return "bilder/" + ziel.name


def vorbereiten(md: str, seite: Path) -> str:
    def wikilink(m):
        ziel, _, text = m.group(1).partition("|")
        return f"[{text or ziel}]({ziel.strip().replace(' ', '-')}.html)"
    md = re.sub(r"\[\[([^\]]+)\]\]", wikilink, md)

    def bild(m):
        alt, rel = m.group(1), m.group(2)
        if rel.startswith("http"):
            return m.group(0)
        pfad = (seite.parent / rel).resolve()
        if not pfad.exists():
            print(f"  fehlendes Bild: {rel} in {seite.name}", file=sys.stderr)
            return f"*(Bild fehlt: {rel})*"
        return f"![{alt}]({bild_kopieren(pfad)})"
    md = re.sub(r"!\[([^\]]*)\]\(([^)]+)\)", bild, md)
    md = re.sub(r"\]\(([A-Za-z0-9_-]+)\.md(#[^)]*)?\)", r"](\1.html\2)", md)
    return md


def rendern(md: str) -> str:
    return markdown.markdown(md, extensions=["tables", "fenced_code", "toc", "sane_lists"])


def seiten_namen():
    namen = [p.stem for p in QUELLE.glob("*.md")]
    return [n for n in REIHENFOLGE if n in namen] + sorted(n for n in namen if n not in REIHENFOLGE)


def navigation(aktiv: str, namen) -> str:
    teile = []
    for n in namen:
        href = "index.html" if n == "Start" else f"{n}.html"
        teile.append(f'<a href="{href}" class="{"aktiv" if n == aktiv else ""}">{n.replace("-", " ")}</a>')
    return "<nav>" + "".join(teile) + "</nav>"


def seite_html(titel: str, inhalt: str, aktiv: str, namen) -> str:
    return f"""<!DOCTYPE html>
<html lang="de"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>{titel} – Stämme: Jäger und Sammler</title><link rel="icon" href="favicon.ico" sizes="any"><link rel="icon" type="image/png" sizes="192x192" href="pwa-192x192.png"><link rel="apple-touch-icon" href="apple-touch-icon-180x180.png"><style>{STIL}</style></head>
<body><header class="kopf"><a href="index.html"><img src="icon.png" alt=""></a><div><h1>Stämme – Jäger und Sammler</h1><div class="dim">Wiki: Objekte, Verhalten und Regeln des Spiels</div></div></header>
<div class="rahmen">{navigation(aktiv, namen)}<main>{inhalt}</main></div></body></html>"""


def landing(md: str, namen) -> str:
    # Erste Überschrift und erster Absatz werden zum Hero, der Rest folgt nach den Karten
    md = vorbereiten(md, QUELLE / "Start.md")
    html = rendern(md)
    karten = "".join(
        f'<a class="karte" href="{n}.html"><b>{n.replace("-", " ")}</b>{KARTEN_TEXT.get(n, "")}</a>' for n in namen if n != "Start")
    held = ('<section class="held"><div><h1>Stämme – Jäger und Sammler</h1><p>Ein Steinzeit-Strategiespiel: ein Stamm aus Jägern und Sammlern, '
            'eine lebendige Insel aus Low-Poly-Modellen, Tage, Jahreszeiten, Wetter und eine Wirtschaft aus Beeren, Holz, Fellen und Feuer.</p>'
            '<p><a class="knopf" href="https://js.tobis.io/">Spiel starten</a><a class="knopf" style="background:linear-gradient(#7a5c45,#5a4332);color:var(--kreide)" href="Wirtschaft.html">Regeln lesen</a></p></div>'
            '<img src="icon.png" alt="Jäger und Sammler"></section>'
            f'<div class="karten">{karten}</div>')
    return seite_html("Start", held + html, "Start", namen)


def main():
    if not QUELLE.exists():
        sys.exit(f"Wiki-Quelle fehlt: {QUELLE}")
    # Seite „Bilder“ zuerst neu schreiben: jedes erzeugte Bild gehört ins Wiki
    import subprocess
    subprocess.run([sys.executable, str(WURZEL / "scripts" / "wiki-bilder.py")], check=True)
    ZIEL.mkdir(parents=True, exist_ok=True)
    # Icon und Favicon liegen mit im Wiki-Ordner: das eigenständige Wiki (deploy/wiki) liefert nur public/wiki aus,
    # dort gäbe es kein ../icon.png
    for name in ("icon.png", "favicon.ico", "pwa-192x192.png", "apple-touch-icon-180x180.png"):
        quelle = WURZEL / "public" / name
        if quelle.exists(): shutil.copy2(quelle, ZIEL / name)
    # Daten zum Herunterladen, die das Wiki verlinkt (daten/…)
    (ZIEL / "daten").mkdir(exist_ok=True)
    for quelle in (WURZEL / "unity" / "Tools" / "Erde" / "fundstaetten.csv",):
        if quelle.exists(): shutil.copy2(quelle, ZIEL / "daten" / quelle.name)
    namen = seiten_namen()
    for n in namen:
        md = (QUELLE / f"{n}.md").read_text(encoding="utf-8")
        if n == "Start":
            (ZIEL / "index.html").write_text(landing(md, namen), encoding="utf-8")
        else:
            html = rendern(vorbereiten(md, QUELLE / f"{n}.md"))
            (ZIEL / f"{n}.html").write_text(seite_html(n.replace("-", " "), html, n, namen), encoding="utf-8")
        print(f"  {n}")
    bilder = list(BILDER.glob("*")) if BILDER.exists() else []
    print(f"fertig: {len(namen)} Seiten, {len(bilder)} Bilder, {sum(b.stat().st_size for b in bilder) / 1e6:.1f} MB nach {ZIEL}")


if __name__ == "__main__":
    main()
