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

REIHENFOLGE = ["Start", "Welt", "Objekte", "Menschen", "Tiere", "Wirtschaft", "Oberflaeche", "Statusleiste",
               "Wetter-und-Zeit", "Effekte", "Steuerung", "Regeln-Webspiel", "Werkzeuge", "Tests"]

STIL = """
:root { --bg:#14201a; --karte:#1d2b23; --rand:#2f4336; --text:#e8e4d8; --dim:#a8b3a4; --akzent:#e0a040; --gras:#7bb662; }
* { box-sizing:border-box } body { margin:0; font:16px/1.6 -apple-system, "Segoe UI", Roboto, sans-serif; background:var(--bg); color:var(--text) }
a { color:var(--akzent); text-decoration:none } a:hover { text-decoration:underline }
.kopf { display:flex; align-items:center; gap:16px; padding:14px 24px; border-bottom:1px solid var(--rand); background:#0f1813; position:sticky; top:0; z-index:5 }
.kopf img { width:44px; height:44px; border-radius:10px } .kopf h1 { font-size:20px; margin:0 } .kopf .dim { color:var(--dim); font-size:13px }
.rahmen { display:grid; grid-template-columns:240px 1fr; min-height:calc(100vh - 73px) }
nav { border-right:1px solid var(--rand); padding:18px 12px; background:#111a15 } nav a { display:block; padding:6px 10px; border-radius:8px; color:var(--text) }
nav a.aktiv, nav a:hover { background:var(--karte); text-decoration:none; color:var(--akzent) }
main { padding:28px 40px; max-width:1000px } main img { max-width:100%; border-radius:10px; border:1px solid var(--rand); margin:8px 0 }
h1, h2, h3 { color:#fff; line-height:1.25 } h2 { border-bottom:1px solid var(--rand); padding-bottom:6px; margin-top:36px }
table { border-collapse:collapse; width:100%; margin:12px 0; font-size:14.5px } th, td { border:1px solid var(--rand); padding:6px 10px; text-align:left; vertical-align:top } th { background:var(--karte) }
code { background:#0f1813; padding:1px 5px; border-radius:5px; font-size:0.92em; color:#f0d9a8 } pre { background:#0f1813; padding:12px; border-radius:8px; overflow:auto }
blockquote { border-left:3px solid var(--akzent); margin:0; padding:4px 14px; color:var(--dim) }
.held { display:grid; grid-template-columns:1fr 1fr; gap:32px; align-items:center; margin:12px 0 28px }
.held img { width:100%; max-width:420px; border:0 } .held p { font-size:18px; color:var(--dim) }
.karten { display:grid; grid-template-columns:repeat(auto-fill, minmax(230px, 1fr)); gap:14px; margin:18px 0 }
.karte { display:block; background:var(--karte); border:1px solid var(--rand); border-radius:12px; padding:14px 16px; color:var(--text) }
.karte:hover { border-color:var(--akzent); text-decoration:none } .karte b { display:block; color:var(--akzent); margin-bottom:4px }
.knopf { display:inline-block; background:var(--gras); color:#0f1813; padding:10px 18px; border-radius:10px; font-weight:600; margin-right:10px }
@media (max-width: 800px) { .rahmen { grid-template-columns:1fr } nav { display:flex; flex-wrap:wrap; gap:4px; border-right:0; border-bottom:1px solid var(--rand) } .held { grid-template-columns:1fr } main { padding:20px } }
"""

KARTEN_TEXT = {
    "Welt": "Insel, Gelände, See, Fluss, Meer, Himmel, Bodenplatten, große Welt",
    "Objekte": "Alle Modelle: Bäume, Pflanzen, Steine, Lager, Gegenstände, Heilige Orte",
    "Menschen": "Altersklassen, Clips, Rollen, Tag und Nacht, Werkzeuge",
    "Tiere": "Herden, Leittier, Beute und Raubtiere, Feuerschutz, Wasser und Luft",
    "Wirtschaft": "Ressourcen, Verbrauch, Speisefolge, Rezepte, Handwerker",
    "Oberflaeche": "Alle Flächen auf dem Schirm: Leiste, Banner, Minikarte, Auswahlfenster, Befehle",
    "Statusleiste": "Posten, Symbole, Bilanz, Mouse-over, Warnungen",
    "Wetter-und-Zeit": "Tag, Mond, Jahreszeiten, Wetter, Regenbogen, Feuer",
    "Effekte": "Sonne, Mond, Sterne, Wolken, Regen, Schnee, Feuer, Wasser, Tiefenschärfe",
    "Steuerung": "Kamera, Auswahl, Befehle mit rechter Maus, Gruppentasten, Minikarte",
    "Regeln-Webspiel": "Alle Regeln des alten Browserspiels, vollständig, zum Vergleich",
    "Werkzeuge": "Blender-Skripte, Modellblätter, Sync, Menüpunkte",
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
<title>{titel} – Stämme: Jäger und Sammler</title><link rel="icon" href="favicon.ico"><style>{STIL}</style></head>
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
            '<p><a class="knopf" href="https://js.tobis.io/">Spiel starten</a><a class="knopf" style="background:var(--akzent)" href="Wirtschaft.html">Regeln lesen</a></p></div>'
            '<img src="icon.png" alt="Jäger und Sammler"></section>'
            f'<div class="karten">{karten}</div>')
    return seite_html("Start", held + html, "Start", namen)


def main():
    if not QUELLE.exists():
        sys.exit(f"Wiki-Quelle fehlt: {QUELLE}")
    ZIEL.mkdir(parents=True, exist_ok=True)
    # Icon und Favicon liegen mit im Wiki-Ordner: das eigenständige Wiki (deploy/wiki) liefert nur public/wiki aus,
    # dort gäbe es kein ../icon.png
    for name in ("icon.png", "favicon.ico"):
        quelle = WURZEL / "public" / name
        if quelle.exists(): shutil.copy2(quelle, ZIEL / name)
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
