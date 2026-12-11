# 3D-Modelle (Low Poly) für Unity

Modelle, die mit Blender als Python-Modul (`bpy`, Blender 5.3) aus Skripten in
`unity/Tools/Blender/` erzeugt werden. Jedes Skript baut sein Modell vollständig aus Code,
damit Form, Farben und Maße nachvollziehbar und wiederholbar sind.

**Grundsätze**

- **Nur Farben, keine Texturen.** Jede Fläche gehört zu einem Material mit einer Grundfarbe;
  dieselben Farben liegen zusätzlich als Vertex-Farben (`Farbe`) im Mesh. Es gibt keine UV-Maps
  und keine Bilddateien.
- **Flat Shading, sichtbare Facetten.** Kleine zufällige Abweichungen an den Kanten machen die
  Silhouette unregelmäßig, wie in den Stilbildern unter `../Elemente/`.
- **Ursprung am Fuß**, +Y nach oben (Unity), Vorderseite −Z. Der FBX ist mit
  `bake_space_transform` exportiert, in Unity erscheint er mit Rotation 0 und Skalierung 1.
- **Farben im Export sind sRGB.** Blender rechnet intern linear; die Skripte tragen für FBX und
  OBJ die sRGB-Werte ein, damit Unity (das Materialfarben als sRGB liest) dieselben Farben zeigt.
  Die Werte stehen auch in `<Modell>.farben.json`.

## Maßstab

| Größe | Wert | Herkunft |
|---|---|---|
| 1 Einheit (Blender = Unity) | 1 Spielfeld (Kachel) | `TerrainSampler.TileVox = 8`, Voxel 1/8 |
| Mensch | 0,68 hoch (19 Voxel × 1/28) | `VoxelCreatures.Human` |
| Nadelbaum (prozedural, Voxel) | 2,25–2,75 hoch, Ø bis 1,33 | `VoxelModels.Conifer` |
| Laubbaum (prozedural, Voxel) | bis 2,67 hoch, Ø etwa 1,5 | `VoxelModels.Deciduous` |
| Mammut | 1,45 hoch, 1,30 lang | `VoxelCreatures` |

Wer in Metern denkt: Ein Mensch im Spiel ist 0,68 Einheiten, also entspricht **1 Einheit etwa
2,5 m**. Eine Kachel ist damit 2,5 m × 2,5 m und der Nadelbaum unten etwa 6,7 m hoch. Die Figuren
sind gegenüber der Landschaft bewusst groß (Diorama-Maßstab), damit man sie in der Draufsicht
erkennt.

## Nadelbaum_01

![Nadelbaum_01](Nadelbaum_01_vorschau.png)

*Vorschau mit Cycles: Kachelraster 1 × 1, Mensch-Platzhalter 0,68 hoch.*

| | |
|---|---|
| Dateien | `Assets/JaegerUndSammler/Models/Baeume/Nadelbaum_01.{fbx,obj,mtl,blend,farben.json}` |
| Skript | `Tools/Blender/nadelbaum.py` (`python3 nadelbaum.py --render`) |
| Maße | Höhe 2,68, Ø 1,29 (unterster Kranz), Stamm Ø 0,17 am Fuß |
| Geometrie | 72 Vertices, 96 Flächen (Stamm 6-seitig, 4 Nadelkränze zu 8 Zacken, Spitze) |
| Materialien | `Rinde` #6B4524, `Nadeln_Dunkel` #296B4A, `Nadeln_Hell` #408F5C, `Nadeln_Unterseite` #1C4C38 |
| Entspricht | `PropKind.TreeConifer`, Palette `Bark`, `Conifer`, `Conifer2` |

Aufbau: ein sich verjüngender Stamm mit Wurzelansatz, darüber vier überlappende Kränze. Jeder
Kranz ist ein Kegel mit acht Zacken (jeder zweite Punkt liegt weiter innen), die Kränze sind
gegeneinander verdreht, abwechselnd dunkel und hell, die Unterseiten dunkler. `--seed N` erzeugt
Varianten mit anderen Zacken und Neigungen.

## Laubbaum_01

![Laubbaum_01](Laubbaum_01_vorschau.png)

| | |
|---|---|
| Dateien | `Assets/JaegerUndSammler/Models/Baeume/Laubbaum_01.{fbx,obj,mtl,blend,farben.json}` |
| Skript | `Tools/Blender/laubbaum.py` (`python3 laubbaum.py --render`) |
| Maße | Höhe 2,43, Krone Ø 1,87, Stamm Ø 0,30 am Fuß |
| Geometrie | 266 Vertices, 204 Flächen (Stamm 7-seitig, 5 Wurzeln, 3–4 Äste, Krone aus 8–9 vereinigten Ikosaeder-Kugeln) |
| Materialien | `Rinde` #734A26, `Laub_Dunkel` #4D8F29, `Laub_Hell` #7DBD33, `Laub_Unterseite` #386B21 |
| Entspricht | `PropKind.TreeDeciduous`, Palette `Bark`, `Leaf` |

Aufbau: Stamm mit fünf Wurzelkeilen und Ästen, die in die Krone hineinragen (im Winter wären sie
nach Entfernen der Krone sichtbar). Die Krone besteht aus Ikosaeder-Kugeln (eine Unterteilung),
die mit einem exakten Boolean zu einem Mesh vereinigt sind; Flächen werden nach ihrer Neigung
gefärbt: nach oben hell, nach unten dunkel, dazwischen zufällig gemischt. `--seed N` erzeugt
Varianten.

Gemeinsamer Code für alle Modelle liegt in `Tools/Blender/lowpoly.py` (Materialien, Export mit
sRGB-Farben, Vertex-Farben, Vorschau-Render mit Cycles).

## In Unity verwenden

1. Unity importiert den FBX aus `Assets/JaegerUndSammler/Models/Baeume/` selbst; die vier
   Materialien entstehen beim Import (unter URP mit `Universal Render Pipeline/Lit`).
2. Das Modell als Prefab in die Szene ziehen, Skalierung 1 lassen.
3. Jahreszeiten: Die Nadelfarben bleiben im Winter grün; Schnee auf den Kränzen wäre eine
   fünfte Farbe (`Nadeln_Schnee`) auf den oberen Flächen, die je Jahreszeit getauscht wird.

Noch offen: Die Welt-Streaming-Pipeline (`WorldStreamer`, `PropPlacer`) setzt bisher nur
Voxel-Modelle. Ein Umschalter, der je `PropKind` ein FBX-Prefab statt des Voxel-Modells
instanziiert, ist der nächste Schritt, sobald mehr Modelle vorliegen.
