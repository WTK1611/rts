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

Der Plan für alle Modelle (fertig und offen) steht in [PLAN.md](PLAN.md).

## Maßstab

| Größe | Wert | Herkunft |
|---|---|---|
| 1 Einheit (Blender = Unity) | 1 Spielfeld (Kachel) | `TerrainSampler.TileVox = 8`, Voxel 1/8 |
| Mensch | 0,68 hoch (19 Voxel × 1/28) | `VoxelCreatures.Human` |
| Nadelbaum (prozedural, Voxel) | 2,25–2,75 hoch, Ø bis 1,33 | `VoxelModels.Conifer` |
| Laubbaum (prozedural, Voxel) | bis 2,67 hoch, Ø etwa 1,5 | `VoxelModels.Deciduous` |
| Mammutbaum (prozedural, Voxel) | etwa 5,5 hoch, Ø bis 2,67, Stamm Ø 0,83 | `VoxelModels.Sequoia` (Raster 32×66×32 bei 1/12) |
| Busch (prozedural, Voxel) | bis 1,0 breit, 0,75 hoch, mit Beeren | `VoxelModels.Bush` (Raster 16×12×16 bei 1/16) |
| Pilzgruppe (prozedural, Voxel) | bis 0,67 breit, 0,5 hoch | `VoxelModels.Mushrooms` (16×12×16 bei 1/24) |
| Kraut (prozedural, Voxel) | 0,6 breit, 0,55 hoch | `VoxelModels.Herb` (12×11×12 bei 1/20) |
| Blumen (prozedural, Voxel) | 0,56 breit, 0,44 hoch | `VoxelModels.Flowers` (9×7×9 bei 1/16) |
| Stein (prozedural, Voxel) | Ø bis 0,75, bis 0,5 hoch | `VoxelModels.Stone` (12×9×12 bei 1/12) |
| Vulkan (prozedural, Voxel) | Ø 5,75, 3,25 über dem Boden | `VoxelModels.Volcano` (46×34×46 bei 1/8, 8 Voxel versenkt) |
| Mammut | 1,45 hoch, 1,30 lang | `VoxelCreatures` |

Wer in Metern denkt: Ein Mensch im Spiel ist 0,68 Einheiten, also entspricht **1 Einheit etwa
2,5 m**. Eine Kachel ist damit 2,5 m × 2,5 m und der Nadelbaum unten etwa 6,7 m hoch. Die Figuren
sind gegenüber der Landschaft bewusst groß (Diorama-Maßstab), damit man sie in der Draufsicht
erkennt.

## Nadelbaum_01 (vier Jahreszeiten)

![Nadelbaum_01 Jahreszeiten](Nadelbaum_01_Jahreszeiten.png)

*Frühling, Sommer, Herbst, Winter; Kachelraster 1 × 1, Mensch-Platzhalter 0,68 hoch.*

| | |
|---|---|
| Dateien | `Assets/Landschaft/Baeume/Nadelbaum_01_{Fruehling,Sommer,Herbst,Winter}.{fbx,obj,mtl,farben.json}`, `Nadelbaum_01_Winter.blend` (enthält alle vier) |
| Skript | `Tools/Blender/nadelbaum.py` (`python3 nadelbaum.py --render`) |
| Maße | Höhe 2,68, Ø 1,29 (unterster Kranz), Stamm Ø 0,17 am Fuß |
| Geometrie | 136 Vertices, 160 Flächen (Stamm 6-seitig, 4 Nadelkränze zu 8 Zacken in drei Farbzonen, Spitze); in allen Jahreszeiten identisch |
| Materialien | 7 je Jahreszeit, Namen mit Suffix, z. B. `Rinde_Winter`: `Rinde`, `Nadeln_Dunkel`, `Nadeln_Hell`, `Nadeln_Unterseite`, `Nadeln_Dunkel_Oben`, `Nadeln_Hell_Oben`, `Nadeln_Spitze` |
| Entspricht | `PropKind.TreeConifer`, Palette `Bark`, `Conifer`, `Conifer2`, `ConiferSnow` |

Aufbau: ein sich verjüngender Stamm mit Wurzelansatz, darüber vier überlappende Kränze. Jeder
Kranz ist ein Kegel mit acht Zacken (jeder zweite Punkt liegt weiter innen), die Kränze sind
gegeneinander verdreht, abwechselnd dunkel und hell, die Unterseiten dunkler.

**Jahreszeiten nur über Farben:** Jeder Kranz hat drei Zonen (0–12 %, 12–28 %, ab 28 % der
Kranzhöhe; die obere Hälfte verschwindet im nächsten Kranz). Die untere Zone trägt immer die
Kranzfarbe. Die mittlere Zone (`*_Oben`) hat sonst die Kranzfarbe und wird im Winter weiß. Die
obere Zone (`Nadeln_Spitze`) zeigt im Frühling hellgrüne Maitriebe, im Sommer die Kranzfarbe,
im Herbst Olivgrün und im Winter Schnee. So bleibt im Winter nur ein schmaler grüner Rand unter
jedem Kranz. In Unity kann deshalb ein Mesh mit vier Materialsätzen genügen; die vier FBX-Dateien
liefern die Materialsätze fertig mit. `--seed N` erzeugt Varianten mit anderen Zacken.

## Laubbaum_01 (vier Jahreszeiten)

![Laubbaum_01 Jahreszeiten](Laubbaum_01_Jahreszeiten.png)

*Frühling mit Blüten, Sommer, Herbst, Winter kahl mit Schneehauben.*

| | |
|---|---|
| Dateien | `Assets/Landschaft/Baeume/Laubbaum_01_{Fruehling,Sommer,Herbst,Winter}.{fbx,obj,mtl,farben.json}`, `Laubbaum_01_Winter.blend` (enthält alle vier) |
| Skript | `Tools/Blender/laubbaum.py` (`python3 laubbaum.py --render`) |
| Maße | Höhe 2,44, Krone Ø 1,77, Stamm Ø 0,30 am Fuß; Winter (kahl) Höhe 1,71, Ø 1,33 |
| Geometrie | Frühling–Herbst 298 Vertices, 231 Flächen (Stamm 7-seitig, 5 Wurzeln, 3–4 Äste mit je 2–3 Zweigen, Krone aus 8–9 vereinigten Ikosaeder-Kugeln); Winter 248 Vertices, 282 Flächen (Stamm, Wurzeln, Äste, Zweige, Schneehauben) |
| Materialien | je Jahreszeit mit Suffix, z. B. `Laub_Hell_Herbst`: `Rinde`, `Laub_Dunkel`, `Laub_Hell`, `Laub_Unterseite`, `Laub_Akzent`; Winter `Rinde_Winter` und `Schnee_Winter` |
| Entspricht | `PropKind.TreeDeciduous`, Palette `Bark`, `Leaf`, `Blossom`; im Winter schneidet die Voxel-Palette das Laub ebenfalls weg |

Aufbau: Stamm mit fünf Wurzelkeilen, Äste mit Zweigen, die in die Krone hineinragen und im
Winter den kahlen Baum bilden. Die Krone besteht aus Ikosaeder-Kugeln (eine Unterteilung), die
mit einem exaktem Boolean zu einem Mesh vereinigt sind; Flächen werden nach ihrer Neigung gefärbt:
nach oben hell, nach unten dunkel, dazwischen zufällig gemischt, dazu 22 % Akzent-Facetten.

**Jahreszeiten nur über Farben:** Frühling–Herbst haben dieselbe Krone, nur die fünf Farben
wechseln: im Frühling frisches Hellgrün mit rosa Blüten-Facetten, im Sommer Grün, im Herbst
Orange und Gold mit roten Facetten. Der Winterbaum ist derselbe Stamm ohne Krone, mit flachen
Schneehauben auf Astgabel, Astspitzen und Zweigen, das heißt ein zweites Mesh; in Unity blendet man zum Winter die Krone aus (eigenes Objekt oder zweites Mesh)
statt Materialien zu tauschen. `--seed N` erzeugt Varianten.

## Mammutbaum_01 (vier Jahreszeiten)

![Mammutbaum_01 Jahreszeiten](Mammutbaum_01_Jahreszeiten.png)

*Frühling mit hellen Maitrieben, Sommer, Herbst olive, Winter mit Schnee auf jedem Polster und der Spitze.*

| | |
|---|---|
| Dateien | `Assets/Landschaft/Baeume/Mammutbaum_01_{Fruehling,Sommer,Herbst,Winter}.{fbx,obj,mtl,farben.json}`, `Mammutbaum_01_Winter.blend` (enthält alle vier) |
| Skript | `Tools/Blender/mammutbaum.py` (`python3 mammutbaum.py --render`) |
| Maße | Höhe 5,40 (≈ 8 Menschen, doppelt so hoch wie der Nadelbaum), Krone Ø 2,44, Stamm Ø 0,80 am Fuß mit Wurzelflare bis Ø 1,2 |
| Geometrie | 604 Vertices, 622 Flächen (Stamm 8-seitig in 10 Ringen, 5 Wurzelkeile, 20 Nadelpolster an Aststummeln, Gipfelpolster, Spitze); in allen Jahreszeiten identisch |
| Materialien | 6 je Jahreszeit mit Suffix, z. B. `Rinde_Dunkel_Sommer`: `Rinde`, `Rinde_Dunkel`, `Nadeln_Dunkel`, `Nadeln_Hell`, `Nadeln_Unterseite`, `Nadeln_Spitze` |
| Entspricht | `PropKind.Sequoia`, Palette `SequoiaBark`, `SequoiaBark2`, `SequoiaNeedle`, `SequoiaNeedle2` |

Aufbau: Der Stamm hat am Fuß einen Wurzelflare mit Rippen und verjüngt sich bis unter die
Spitze. Jede zweite Seitenfläche trägt das dunklere Rindenmaterial, das ergibt die geriffelte
Mammutbaum-Rinde ohne Textur. Die Nadelpolster liegen spiralig (goldener Winkel) um den Stamm,
unten groß und weit außen, oben klein und eng; jedes hängt an einem kurzen 4-seitigen
Aststummel und überlappt den Stamm. Ein Polster ist ein 7-zackiger Rand, ein Bauchring bei
55 % der Höhe (rund statt kegelig), eine Kuppe und eine dunkle Unterseite.

**Jahreszeiten nur über Farben:** Die Kuppe jedes Polsters und die Baumspitze sind
`Nadeln_Spitze`: Frühling hellgrüne Maitriebe, Sommer Kranzfarbe, Herbst olive, Winter Schnee.
Rinde und Nadeln wechseln dazu leicht (Herbst stumpfer, Winter dunkel-blaugrün und kühlere Rinde).

## Busch_01, Beerenstrauch_01 (rot) und Beerenstrauch_02 (blau), vier Jahreszeiten

![Büsche Jahreszeiten](Busch_01_Jahreszeiten.png)

*Vorn der rote Beerenstrauch (Himbeere, hoch und aufrecht), Mitte der blaue (Heidelbeere, niedrig und breit), hinten der einfache Busch. Frühling mit Blüten, Sommer mit Beeren, Herbst mit Hagebutten bzw. dunkelblauen Beeren, Winter kahl mit Schnee; am roten Strauch bleiben ein paar Hagebutten hängen. Jeder Strauch trägt nur eine Beerensorte.*

| | |
|---|---|
| Dateien | `Assets/Landschaft/Pflanzen/{Busch_01,Beerenstrauch_01,Beerenstrauch_02}_{Fruehling,Sommer,Herbst,Winter}.*` je als `.fbx`, `.obj`/`.mtl`, `.farben.json`; `*_Winter.blend` enthält alle vier |
| Skript | `Tools/Blender/busch.py` (`python3 busch.py --render`, erzeugt alle drei Modelle) |
| Maße | Busch Höhe 0,60, Ø 0,87; rot Höhe 0,71, Ø 0,81; blau Höhe 0,51, Ø 1,00 (knie- bis hüfthoch am Menschen) |
| Geometrie | Busch 268 Vertices, 208 Flächen; rot 492/573 (18 Beeren); blau 536/650 (22 kleinere Beeren); Winter: Zweige, Schneehauben, Schneehaufen am Fuß, rot dazu 5 Hagebutten |
| Materialien | je Jahreszeit mit Suffix: `Zweig`, `Laub_Dunkel`, `Laub_Hell`, `Laub_Unterseite`, `Laub_Akzent`, `Schnee`, `Beere_Rot` bzw. `Beere_Blau` (nur die im Mesh verwendeten) |
| Entspricht | `PropKind.Bush`, Palette `BushLeaf`, `BushLeaf2`, `Berry`, `BerryDark` |

Aufbau: Zweige mit je einem Seitenzweig vom Boden schräg nach außen; darauf das Laub aus einer
Hauptkugel und Seitenkugeln (Ikosaeder, eine Unterteilung), per Boolean vereinigt und nach
Flächenneigung gefärbt wie beim Laubbaum. Beeren sitzen als kleine Ikosaeder auf zufälligen,
nach oben zeigenden Laubflächen. Die Form je Modell steht in `SHAPE`: der rote Strauch hat
9 lange Ruten und eine hohe, schmale Krone, der blaue 6 kurze Zweige und eine flache, breite
Krone aus mehr Kugeln, der Busch liegt dazwischen.

**Jahreszeiten:** Frühling–Herbst gleiche Geometrie, nur Farben: hellgrün mit rosa
Blüten-Facetten und weißen „Beeren“ (Blüten), Sommergrün mit roten Himbeeren bzw. blauen
Heidelbeeren, Herbst orange-braun mit dunkelroten Hagebutten bzw. dunkelblauen Beeren. Winter ist
ein zweites Mesh (Zweige und Schnee), wie beim Laubbaum.

## Pilze_01–03, Gras_01–02, Kraut_01

![Pilze](Pilze_Uebersicht.png)

*Pilze_01 Steinpilze, Pilze_02 Pfifferlinge, Pilze_03 Fliegenpilze; rechts der Mensch (0,68).*

![Gras und Kraut Jahreszeiten](Gras_Kraut_Jahreszeiten.png)

*Vorn Gras_01 (Büschel), Mitte Gras_02 (Blumenwiese), hinten Kraut_01 (Staude mit Dolden), je Frühling, Sommer, Herbst, Winter.*

| | |
|---|---|
| Dateien | `Assets/Landschaft/Pflanzen/Pilze_0{1,2,3}.*` (ohne Jahreszeit), `Gras_01_*`, `Gras_02_*`, `Kraut_01_*` je `.fbx`, `.obj`/`.mtl`, `.farben.json`, `.blend` |
| Skript | `Tools/Blender/kleinpflanzen.py` (`python3 kleinpflanzen.py --render`, erzeugt alle sechs) |
| Maße | Steinpilze 0,25 hoch, Ø 0,52; Pfifferlinge 0,13 hoch, Ø 0,35; Fliegenpilze 0,32 hoch, Ø 0,51; Gras 0,34 hoch, Ø 0,53; Kraut 0,45 hoch, Ø 0,50 |
| Geometrie | Pilze 153 / 240 / 166 Flächen; Gras_01 64 Flächen (16 Halme), Gras_02 120 (13 Halme, 4 Blüten); Kraut_01 229 (7 Stängel mit je 6 Blättern und Dolde, Bodenrosette). Halme, Blätter und Blüten sind beidseitig (Rückseite eingebaut), da Unity Rückseiten nicht zeichnet |
| Materialien | Pilze: `Stiel`, `Lamellen`, `Hut_Braun(_Hell)`, `Hut_Rot(_Hell)`, `Punkte`, `Pfifferling(_Innen/_Stiel)`; Gras je Jahreszeit `Gras_Dunkel`, `Gras_Hell`, `Stiel`, `Bluete`, `Bluete_Mitte`; Kraut `Stengel`, `Blatt_Dunkel`, `Blatt_Hell`, `Dolde`, `Dolde_Mitte` |
| Entspricht | `PropKind.Mushroom` (Palette `MushroomCap/Dots/Stem`), `PropKind.Herb` (`Herb`, `Herb2`, `HerbFlower`), Grasbüschel und Blumen (`Grass`, `Flower*`) |

Pilze haben keine Jahreszeiten (im Spiel wachsen sie im Sommer und Herbst; der `PropPlacer`
blendet sie dann ein). Hutpilze: 7-seitiger Stiel, Hut als Kuppel mit zwei Rindentönen im
Wechsel und flacher Lamellen-Unterseite; Fliegenpilz mit kleinen Punkt-Scheiben auf dem Hut.
Pfifferlinge: Stiel geht in einen welligen Trichter über, innen dunkler.

**Gras und Kraut, Jahreszeiten nur über Farben** (gleiche Geometrie): Frühling frisches
Hellgrün mit weißen Blüten, Sommer Grün mit roten (Gras_02) bzw. lila Blüten (Kraut),
Herbst trocken-gelb mit braunen Samenständen, Winter fahles Beige mit Schnee-weißen Blüten.

## Baumstumpf_01/02, Totholz_01/02, Totbaum_01 (vier Jahreszeiten)

![Totholz Jahreszeiten](Totholz_Jahreszeiten.png)

*Von vorn: kleiner Stumpf, großer Stumpf mit Wurzeln, umgefallener Stamm mit Wurzelteller, abgebrochener Stamm mit Aststummeln, stehender toter Baum; je Frühling, Sommer, Herbst, Winter.*

| | |
|---|---|
| Dateien | `Assets/Landschaft/Totholz/{Baumstumpf_01,Baumstumpf_02,Totholz_01,Totholz_02,Totbaum_01}_{Fruehling,Sommer,Herbst,Winter}.*` je `.fbx`, `.obj`/`.mtl`, `.farben.json`; `*_Winter.blend` |
| Skript | `Tools/Blender/totholz.py` (`python3 totholz.py --render`) |
| Maße | Stumpf klein 0,30 hoch, Ø 0,8 mit Wurzeln (Stamm Ø 0,3); Stumpf groß 0,54 hoch, Ø 1,35 (Stamm Ø 0,5); Totholz_01 2,0 lang, Ø 0,3; Totholz_02 1,4 lang, Ø 0,24; Totbaum 2,35 hoch |
| Geometrie | 68 / 84 / 147 / 128 / 104 Flächen (Frühling–Herbst identisch); Winter ein zweites Mesh mit Schnee: 82 / 98 / 271 / 252 / 188 Flächen |
| Materialien | je Jahreszeit mit Suffix: `Rinde`, `Rinde_Dunkel`, `Rinde_Alt`, `Rinde_Alt_Dunkel`, `Schnitt`, `Schnitt_Kern`, `Holz_Alt`, `Moos` |
| Entspricht | neu (kein Voxel-Vorbild); passt als Deko in Wald-Biome und als Holzquelle |

Stümpfe: 8-seitig mit Flare, Wurzelkeile, gezackter und geneigter Rand, Schnittfläche mit
dunklem Kern, Mooskissen. Liegende Stämme entlang +X mit Verjüngung, Bruchende gezackt,
Schnittende mit Kern, Wurzelteller als Keilstern, Aststummel mit heller Bruchfläche, Moos oben.
Totbaum: 7-seitig, abgebrochene Spitze, 5 kahle Äste mit Seitenzweig, Wurzelkeile.

**Jahreszeiten:** Frühling bis Herbst nur über Farben (Moos frisch, grün, olive; Rinde im Herbst stumpfer).
Der **Winter** ist wie beim Laubbaum ein zweites Mesh: dieselbe Geometrie plus Material `Schnee`
als Schneehaube auf jeder Schnittfläche, eine durchgehende Schneedecke auf der Oberseite der
liegenden Stämme, Schneehauben auf den Ästen und der Bruchspitze des Totbaums und Schneewehen
am Boden rund um Stümpfe und Stämme. Moos und Bruchholz sind im Winter weiß, die Rinde kühler.

Gemeinsamer Code für alle Modelle liegt in `Tools/Blender/lowpoly.py` (Materialien, Export mit
sRGB-Farben, Vertex-Farben, Vorschau-Render mit Cycles).

## Kiesel_01, Stein_01–03, Feuerstein_01, Fels_01/02, Felsplateau_01, Vulkan_01 (vier Jahreszeiten)

![Steine Jahreszeiten](Steine_Jahreszeiten.png)

*Von vorn: Kiesel, Stein klein / mittel / groß, Feuerstein-Abbaustelle, Fels_01, Fels_02, Felsplateau; je Frühling, Sommer, Herbst, Winter.*

![Vulkan Jahreszeiten](Vulkan_Jahreszeiten.png)

| | |
|---|---|
| Dateien | `Assets/Landschaft/Steine/{Kiesel_01,Stein_01,Stein_02,Stein_03,Feuerstein_01,Fels_01,Fels_02,Felsplateau_01,Vulkan_01}_{Fruehling,Sommer,Herbst,Winter}.*` je `.fbx`, `.obj`/`.mtl`, `.farben.json`; `*_Winter.blend` |
| Skript | `Tools/Blender/steine.py` (`python3 steine.py --render`) |
| Maße | Kiesel Ø 0,4 (Gruppe); Stein Ø 0,46 / 0,72 / 1,35 (mit Begleitsteinen), 0,22 / 0,33 / 0,48 hoch; Feuerstein Ø 1,3, 0,5 hoch; Fels_01 Ø 1,7, 1,0 hoch; Fels_02 Ø 2,2, 1,34 hoch; Felsplateau Ø 2,8, 0,74 hoch; Vulkan Ø 6,2, 3,26 hoch |
| Geometrie | 220 / 80 / 80 / 240 / ≈230 / 160 / 320 / 290 / ≈580 Flächen; in allen Jahreszeiten identisch |
| Materialien | je Jahreszeit mit Suffix: `Stein`, `Stein_Hell`, `Stein_Dunkel`, `Decke` (Moos/Schnee), `Kreide*`, `Feuerstein*`, `Vulkan_Fels*`, `Asche`, `Lava`, `Lava_Hell` |
| Entspricht | `Stone` (Stein_01–03), `Pebbles` (Kiesel), `Felsen`-Biom (Fels, Felsplateau), `Volcano` (Vulkan); Feuerstein neu als Rohstoff für Werkzeuge |

Steine und Felsen entstehen aus Ikosphären (80 Flächen), radial gezackt, anisotrop skaliert,
zufällig gedreht und unten abgeschnitten, sodass sie ein Stück im Boden stecken. Die Flächen
sind nach Normale gefärbt: Oberseiten hell, Seiten mittel, Unterseiten dunkel, dazu zufällige
Flecken; ein Teil der Oberseiten trägt die `Decke`. Einzelne Vertices sind herausgezogen, das gibt
Kanten. Kiesel sind elf flache Ikosaeder in drei Grautönen. Die Feuerstein-Abbaustelle ist ein
Kreidefelsen mit acht dunklen Knollen auf der Oberfläche und Abschlägen am Boden. Das Felsplateau
ist ein unregelmäßiges Zehneck mit gezackter Klippe, Kantenfase und Fächer-Oberseite.
Der Vulkan: 16-seitiger Kegel aus sechs Ringen, Kraterrand ausgezackt, Innenhang zum Lavasee,
drei Lavaströme als Streifen auf der Flanke, Brocken am Fuß.

**Jahreszeiten nur über Farben:** `Decke` ist Moos (Frühling frisch, Sommer grün, Herbst olive)
und im Winter Schnee; Stein wird im Winter etwas kühler. Am Vulkan wird die `Asche` der oberen
Flanke im Winter zu Schnee, die Lava bleibt. In Unity sollten `Lava` und `Lava_Hell` ein
Emissions-Material bekommen, damit sie nachts leuchten (die FBX trägt nur die Farbe).

## Trockengras_01, Schilf_01, Kaktus_01/02, Farn_01, Seerosen_01

![Pflanzen2 Jahreszeiten](Pflanzen2_Jahreszeiten.png)

*Reihen von vorn: Trockengras, Schilf, Kaktus_01, Kaktus_02, Farn, Seerosen; Spalten Frühling, Sommer, Herbst, Winter (Kakteen ohne Jahreszeiten).*

| | |
|---|---|
| Dateien | `Assets/Landschaft/Pflanzen/{Trockengras_01,Schilf_01,Farn_01,Seerosen_01}_{Jahreszeit}.*`, `Kaktus_01.*`, `Kaktus_02.*` |
| Skript | `Tools/Blender/pflanzen2.py` |
| Maße | Trockengras Ø 0,7, 0,45 hoch; Schilf Ø 0,6, 1,0 hoch; Kaktus 0,86 / 0,7 hoch; Farn Ø 0,9, 0,45 hoch; Seerosen Ø 1,0, flach |
| Entspricht | `DryGrass`, `Reeds`, `Cactus`; Farn und Seerosen neu |

Trockengras ist ein lockeres Büschel aus geknickten Halmen mit Rispen, im Winter mit Schneefleck am Fuß. Schilf hat
gerade Halme mit braunen Kolben; im Winter stehen die Halme fahl und gebrochen. Die Kakteen sind
achteckige Säulen mit Armen und Blütenkronen und haben keine Jahreszeiten. Der Farn besteht aus
gefiederten Wedeln (`frond()`), die im Winter braun hängen. Die Seerosen sind Blätter mit Kerbe auf
dem Wasser, Blüten im Sommer, geschlossene Knospen im Frühling, braune Blätter im Herbst, im Winter
nur Blätter unter einer dünnen Eis-/Schneefläche.

## Lager und Bauten (vier Jahreszeiten)

![Lager Jahreszeiten](Lager_Jahreszeiten.png)

*Reihen von vorn: Flammen klein/mittel/groß, Lagerfeuer, Totem_01–03, Zelt, Windschirm, Holzstapel, Trockengestell, Kochgrube, Vorratsgrube, Einbaum.*

![Bauten Jahreszeiten](Bauten_Jahreszeiten.png)

*Reihen von vorn: Mammutknochenhütte, Grubenhaus, Langhaus, Höhleneingang, Abri.*

| | |
|---|---|
| Dateien | `Assets/Landschaft/Lager/<Modell>_{Jahreszeit}.*`; Flammen ohne Jahreszeit: `Flamme_Klein`, `Flamme_Mittel`, `Flamme_Gross` |
| Skript | `Tools/Blender/lager.py` |
| Maße | Lagerfeuer Ø 1,0, 0,38 hoch; Totem 1,0 × 2,5 (Totem_03 mit Flügeln 1,5 breit); Zelt Ø 1,6, 1,5 hoch; Windschirm 1,4 breit; Holzstapel 1,1 × 0,56 × 0,9; Trockengestell 1,4 × 1,2; Kochgrube / Vorratsgrube Ø 0,8; Mammutknochenhütte Ø 2,4, 1,5 hoch; Grubenhaus 2,2 × 1,8; Langhaus 4,0 × 1,8 × 1,7; Höhleneingang 3,0 × 2,0; Abri 3,0 × 1,6; Einbaum 2,2 × 0,5 |
| Materialien | `Holz`, `Holz_Dunkel`, `Fell`, `Fell_Hell`, `Stein`, `Knochen`, `Lehm`, `Schilf`, `Spielerfarbe` (Totem-Bänder, Zelt-Streifen, Flaggen), `Flamme`, `Flamme_Hell`, `Glut`, `Decke`/`Schnee` im Winter |
| Entspricht | `Campfire`, `Flame*`, `Totem`, `Tent`, `LogPile`; alles andere neu |

Die Flammen sind drei Größen eines gezackten Doppelkegels, ohne Jahreszeit; das Lagerfeuer trägt
Steinkreis, Holzscheite und Glut und wird in Unity mit einer Flamme kombiniert. Die Totems wachsen
mit dem Stamm: Pfahl mit Gesichtern, dann Hörner, dann Flügel. `Spielerfarbe` ist ein eigenes
Material, das in Unity pro Spieler ersetzt wird. Zelt (Stangen mit Fellbahnen), Windschirm,
Trockengestell (Fleisch und Felle an Stangen) und die Gruben sind kleine Lagerprops; die Bauten
(Mammutknochenhütte aus Stoßzahnbögen und Knochen, Grubenhaus mit Rasendach, Langhaus mit
Flechtwänden und Schilfdach, Höhleneingang und Abri als Geländeobjekte) sind die späteren Stufen.
Jahreszeiten nur über Farben: Rasen- und Mooskappen wechseln, im Winter liegen Schneehauben auf
Dächern, Stangen und Totems.

## In Unity verwenden

Liegt das Unity-Projekt woanders (z. B. `/Volumes/Dock/unity/staemme3d/My project (1)/Assets`
auf dem Mac), kopiert `unity/Tools/sync-landschaft.sh [Ziel-Assets-Ordner]` die FBX-Dateien,
Farblisten und das Editor-Skript nach `<Assets>/Landschaft/`; ohne Argument nimmt es diesen
Mac-Pfad. Vorher `git lfs pull`, damit die FBX keine LFS-Zeiger sind.

### Schauszene „Landschaft“

`Assets/Landschaft/Editor/LandschaftSzene.cs` baut die Szene `Assets/Landschaft/Szenen/Landschaft.unity`
aus **allen** FBX unter `Assets/Landschaft`. Das passiert beim ersten Öffnen des Projekts von selbst
(und immer, wenn sich die Modellliste seit dem letzten Bau geändert hat), außerdem nach jedem Import
neuer FBX (z. B. nach `sync-landschaft.sh`) über einen `AssetPostprocessor`; von Hand über das Menü
**Landschaft → Schauszene erzeugen (neu)** bzw. **Schauszene öffnen**.

- **Reihen:** je Modell eine Reihe, vier Spalten Frühling / Sommer / Herbst / Winter auf Bodenfeldern
  in der Jahreszeitenfarbe, Beschriftung je Reihe und Spalte. Die Reihen sind nach Gruppen
  (Unterordnern) geordnet: Bäume, Totholz, Pflanzen, Steine, … mit Überschrift je Gruppe; die
  Spaltenbreite richtet sich nach der breitesten Reihe der Gruppe, sodass Pilze und Gras nicht so
  weit auseinanderstehen wie Mammutbäume. Modelle ohne Jahreszeiten (Pilze) stehen in allen vier Spalten.
- **Maßstab:** ein Mensch-Platzhalter mit 0,68 Höhe neben der ersten Reihe.
- **Probelandschaft:** rechts der Reihen eine Fläche von 16 × 16 Einheiten mit allen Elementen
  gemischt, jeweils die Sommer-Variante: ein Vulkan, Mammutbäume selten, Nadel- und Laubbäume, tote Bäume,
  liegende Stämme, Stümpfe, Beerensträucher, Büsche, Kräuter, Pilze, viel Gras, Felsplateaus, Felsen,
  Steine, Kiesel und eine Feuerstein-Abbaustelle. Große Dinge werden zuerst gesetzt, Kleines füllt die Lücken (Mindestabstand nach Breite).
  Modelle aus Ordnern, die das Skript noch nicht kennt, werden je zweimal verteilt.
- **Licht und Kamera:** Sonne mit weichen Schatten, Umgebungslicht, Kamera schräg von vorn auf alles.

In der Konsole steht nach dem Bau, wie viele Modelle je Gruppe gefunden wurden
(`[Landschaft] Schauszene erzeugt: … (33 Modelle: Baeume 3, Totholz 5, Pflanzen 9 …)`).
Fehlt eine Gruppe, sind ihre FBX nicht im Projekt: `git pull && git lfs pull` und `sync-landschaft.sh`
erneut laufen lassen.
