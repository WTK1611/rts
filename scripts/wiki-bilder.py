#!/usr/bin/env python3
"""Erzeugt unity/Docs/Wiki/Bilder.md: alle erzeugten Bilder des Projekts an einer Stelle.

Regel: jedes erzeugte Bild kommt ins Wiki. Die Seite wird bei jedem Wiki-Bau neu geschrieben
(wiki-bauen.py ruft dieses Skript zuerst auf) und sammelt:
  - ElevenLabs-Vorlagen der Menschen (unity/Docs/Modelle/Vorlagen/<Figur>_<n>.jpg) und ihre Übersichten
  - die vier Ausschnitte je Figur, die an Meshy gingen (unity/Tools/Meshy/**/<Figur>_{vorn,links,hinten,rechts,seite}.png),
    als ein Streifen je Figur in unity/Docs/Modelle/Vorlagen/Ansichten/
  - Meshy-Texturen (unity/Tools/Meshy/**/*_base_color.png, *_textur.png)
  - alle übrigen Bilder aus unity/Docs/Modelle, unity/Docs/Elemente, unity/Docs/Entwuerfe, unity/Docs/Tests
"""
import re
from collections import OrderedDict
from pathlib import Path

WURZEL = Path(__file__).resolve().parent.parent
DOCS = WURZEL / "unity" / "Docs"
SEITE = DOCS / "Wiki" / "Bilder.md"
VORL = DOCS / "Modelle" / "Vorlagen"
MESHY = WURZEL / "unity" / "Tools" / "Meshy"
BILD = (".png", ".jpg", ".jpeg", ".webp")
REIHE = ["Baby_01", "Baby_W", "Kleinkind_M", "Kleinkind_W", "Kind_M", "Kind_W", "Teen_M", "Teen_W",
         "Mann_01", "Frau_01", "Mann_02", "Frau_02", "Mann_03", "Frau_03", "Alt_M", "Alt_W"]


def rel(p: Path) -> str:
    return "../" + p.relative_to(DOCS).as_posix() if DOCS in p.parents else "../../" + p.relative_to(WURZEL / "unity").as_posix()


def ansichten_streifen():
    """Je Figur die Ausschnitte für Meshy zu einem Streifen zusammensetzen (nur wenn neuer als der Streifen)."""
    try:
        from PIL import Image
    except ImportError:
        return []
    ziel = VORL / "Ansichten"; ziel.mkdir(parents=True, exist_ok=True)
    gruppen = OrderedDict()
    for p in sorted(MESHY.rglob("*.png")):
        m = re.match(r"(.+)_(vorn|links|hinten|rechts|seite|ziel)$", p.stem)
        if m and "aus" not in p.parts: gruppen.setdefault((p.parent, m.group(1)), {})[m.group(2)] = p
    fertig = []
    for (ordner, name), teile in gruppen.items():
        reihe = [teile[k] for k in ("ziel", "vorn", "links", "seite", "hinten", "rechts") if k in teile]
        out = ziel / f"{name}_ansichten.jpg"
        if not out.exists() or out.stat().st_mtime < max(t.stat().st_mtime for t in reihe):
            h = 300
            bilder = [Image.open(t).convert("RGB") for t in reihe]
            bilder = [b.resize((max(1, int(b.width * h / b.height)), h)) for b in bilder]
            streifen = Image.new("RGB", (sum(b.width for b in bilder) + 8 * (len(bilder) - 1), h), (40, 30, 22))
            x = 0
            for b in bilder: streifen.paste(b, (x, 0)); x += b.width + 8
            streifen.save(out, quality=84)
        fertig.append((name, out, [k for k in ("ziel", "vorn", "links", "seite", "hinten", "rechts") if k in teile]))
    return fertig


def bilder_in(ordner: Path, ohne=()):
    return [p for p in sorted(ordner.rglob("*")) if p.suffix.lower() in BILD and not any(o in p.parts for o in ohne)]


def main():
    z = ["# Bilder", "",
         "Alle erzeugten Bilder des Projekts an einer Stelle: Vorlagen aus ElevenLabs (auch die nicht gewählten Varianten), "
         "die Ausschnitte für Meshy, Meshy-Texturen, Modellbilder aus Blender, Bildschirmfotos aus Unity und Testbilder. "
         "Die Seite schreibt `scripts/wiki-bilder.py` bei jedem Wiki-Bau neu; neue Bilder unter `unity/Docs/` oder `unity/Tools/Meshy/` "
         "erscheinen hier von selbst. Erklärt werden die Bilder auf den Fachseiten, vor allem [[Menschen]] und [[Objekte]].", ""]
    # Übersichten
    ueb = sorted(VORL.glob("uebersicht_*.jpg"))
    if ueb:
        z += ["## Übersichten der Vorlagen", ""]
        for p in ueb: z += [f"![{p.stem.replace('_', ' ')}]({rel(p)})", ""]
    # Vorlagen je Figur
    figuren = OrderedDict()
    for p in sorted(VORL.glob("*.jpg")):
        m = re.match(r"(.+)_(\d+)$", p.stem)
        if m: figuren.setdefault(m.group(1), []).append(p)
    if figuren:
        z += ["## ElevenLabs-Vorlagen der Menschen", "",
              "Je Figur vier Varianten eines Modellblatts mit vier Ansichten (Modell `gpt-image-2.5-sunburst`, Flow „Stämme Figuren“). "
              "Die gewählte Variante ging an Meshy (siehe [[Menschen]], Abschnitt „Weitere Meshy-Figuren“).", ""]
        for name in sorted(figuren, key=lambda n: (REIHE.index(n) if n in REIHE else 99, n)):
            z += [f"### {name}", ""]
            for p in figuren[name]: z += [f"![{name} Variante {p.stem.rsplit('_', 1)[1]}]({rel(p)})", ""]
    # Ausschnitte für Meshy
    st = ansichten_streifen()
    if st:
        z += ["## Ausschnitte für Meshy", "", "Zielbild und die quadratischen Ansichten (768 px), die an Meshy „Multi-Image to 3D“ gingen (`unity/Tools/Meshy/ansichten.py`).", ""]
        for name, p, teile in st: z += [f"![{name}: {', '.join(teile)}]({rel(p)})", ""]
    # Texturen
    tex = [p for p in sorted(MESHY.rglob("*.png")) if p.stem.endswith(("_base_color", "_textur"))]
    if tex:
        z += ["## Meshy-Texturen", ""]
        for p in tex: z += [f"![{p.stem}]({rel(p)})", ""]
    # übrige Ordner
    for titel, ordner, ohne in (("Modelle (Blender, Unity, Meshy)", DOCS / "Modelle", ("Vorlagen",)), ("Elemente (Bildvorlagen der Spielwelt)", DOCS / "Elemente", ()),
                                ("Entwürfe", DOCS / "Entwuerfe", ()), ("Testbilder", DOCS / "Tests", ()), ("Sonstige", DOCS, ("Modelle", "Elemente", "Entwuerfe", "Tests", "Wiki"))):
        if not ordner.exists(): continue
        liste = bilder_in(ordner, ohne) if ordner != DOCS else [p for p in sorted(DOCS.glob("*")) if p.suffix.lower() in BILD]
        if not liste: continue
        z += [f"## {titel}", ""]
        for p in liste: z += [f"![{p.stem.replace('_', ' ')}]({rel(p)})", ""]
    SEITE.write_text("\n".join(z), encoding="utf-8")
    print(f"Bilder.md: {sum(1 for l in z if l.startswith('!['))} Bilder")


if __name__ == "__main__":
    main()
