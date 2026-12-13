# Meshy-Prompt: Mann_01 (Entwurf, noch nicht erzeugt)

Ziel: das Vier-Seiten-Blatt des Nutzers (13.12.2026), gespeichert als `Mann_01_ziel.png` in diesem Ordner. Bisheriger Mann: `Docs/Modelle/Mann_01_vier_seiten.png`. Stilvorlagen: die Jagdszene (Wildpferde) und die Fischerszene (Einbaum, Reuse) des Nutzers, als `stil_jagd.png` und `stil_fischen.png`, dazu der sitzende Feuersteinschläger als `stil_handwerk.png` (Vorlage auch für Handwerker und Werkplatz). Daraus: sichtbare Facetten auch auf der Haut, Fell aus kantigen Scherben, kräftige Statur, warme Töne.

## Weg

**Bild-zu-3D mit mehreren Ansichten:** Das Zielblatt wird in die vier Ansichten vorn, links, hinten, rechts zerschnitten. Meshy bekommt sie als eine Figur, der Prompt dient als Textur-Prompt. So bleibt die Gestalt des Zielbilds erhalten. Nur Text-zu-3D mit demselben Prompt ist der Ersatzweg, falls die Mehrbildfunktion fehlt.

## Prompt (565 von 600 Zeichen)

```
Low-poly faceted stone age hunter, adult man, full body, A-pose, stylized heroic proportions: broad shoulders, big hands, sturdy legs. Warm tanned skin with visible triangle facets. Long wavy dark brown hair, full beard, brown leather headband knotted at the back. One-shoulder tunic of shaggy brown fur in angular shards over the left shoulder, right shoulder bare, jagged light tan hem. Bead necklace with bone fangs, wide leather belt with bone knife and shell pendants, leather upper-arm bands, wrapped wrist straps. Sandals with crisscross straps up the shins.
```

## Negativ-Prompt

```
smooth realistic skin, photo texture, noise, weapon in hands, base, pedestal, ground plane, multiple characters, armor, metal, modern clothing, T-pose
```

## Einstellungen

| Feld | Wert | Warum |
|---|---|---|
| Ablauf | erst Vorschau (Form), ansehen, dann Textur | Textur-Credits erst, wenn die Form passt |
| Topologie | Dreiecke, Ziel 6.000, Remesh an | Low-Poly wie die übrigen Figuren, im RTS klein zu sehen |
| Symmetrie | aus | Fellwickel nur über einer Schulter |
| Pose | A-Pose | zum Binden an unser Skelett |
| Textur | Stil-Referenzbild beim Texturieren: `stil_fischen.png` (der Mann vorn); Zusatz „flat colors, low-poly faceted, no texture noise“ | Stil der Zielbilder |
| Höhe | 1,75 m | in Unity auf Mann_01 abgeglichen |

## Danach

Meshys eigenes Auto-Rigging ersetzt nicht unsere 11 Clips. Das Netz wird in Blender an das Skelett aus `menschen.py` gebunden (automatische Gewichte, dann von Hand nachbessern). Die Steckpunkte für Speer, Korb und Fackel bleiben so erhalten. Für Winterfell und Jahreszeiten braucht es eine zweite Textur oder ein Material zum Tauschen.
