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
| Mensch | Mann 0,68, Frau 0,64 hoch (Tabelle unten; der alte Voxel-Platzhalter 19 Voxel × 1/28) | `VoxelCreatures.Human` |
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

Wer in Metern denkt: Ein Mann im Spiel ist 0,68 Einheiten (1,70 m), eine Frau 0,64 (1,60 m), also entspricht **1 Einheit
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

**Varianten:** `--seed 2` und `--seed 3` liefern `Nadelbaum_02`/`_03` (Höhe 2,48 breit bzw. 2,73 schlank, leicht geneigt), gleiche Materialien.

![Nadelbaum_02](Nadelbaum_02_Jahreszeiten.png)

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

**Varianten:** `--seed 2` und `--seed 3` liefern `Laubbaum_02`/`_03` mit anderer Astverteilung und Krone.

![Laubbaum_02](Laubbaum_02_Jahreszeiten.png)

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

## Menschen: Mann und Frau in sieben Altersklassen, mit Skelett und elf Animationsclips

![Mann von vier Seiten](Mann_01_vier_seiten.png)
![Frau von vier Seiten](Frau_01_vier_seiten.png)
![Altersklassen](Menschen_Alter.png)
![Posen](Menschen_Posen.png)
![Steckteile](Menschen_Steckteile.png)

Skript: `unity/Tools/Blender/menschen.py` → `Assets/Landschaft/Menschen/`

**Zweite Fassung nach dem Modellblatt** `Docs/Elemente/06-menschen/09-mann-von-allen-seiten.png`: Gliedmaßen,
Rumpf und Kopf sind achteckige Ringstapel (`stack`) mit Knie, Wade, Bizeps, Taille, Kinn und Wangen statt
Kästen; Mann_01 hat rund 840 Vertices und 500 Flächen (vorher etwa 150). Der Mann trägt Fellrock mit Zackensaum
(`strip` mit `jag`), Gürtel in Spielerfarbe mit Zahn- und Muschelanhängern, Felltunika mit hellem Fellkragen über
der linken Schulter, Halskette mit Zähnen, Armband links, Handgelenkwickel, Sandalen mit Sohle und Knöchelriemen;
nackte Arme und Beine. Kopf: Vollbart und Schnurrbart als Strip vorn, schulterlanges Haar hinten und seitlich mit
Zackenkante, Brauen, Stirnband in Spielerfarbe. Frauen und Kinder nutzen dieselben Ringstapel mit ihrer bisherigen
Kleidung (Kleid bis zum Knie, Zöpfe, Knoten). Skelett und Clips sind unverändert.

**Dritte Fassung Mann** (alle männlichen Figuren ab Teen, rund 1 000 Flächen): Fell in Strähnen, Fellzotteln am Saum, Schulterkuppel und Fell-Schulterpolster, Zahnkette auf der Brust, Gürtelknoten und Beutel, Stirnbandknoten, längerer Bart mit Strähnen, drei Unterarmwickel, geschnürte Sandalen; zweiseitige Flächen ohne Z-Fighting. Details: Wiki-Seite Menschen.

![Mann nah](Mann_01_nah.png)

**Frau nach dem Modellblatt** `Docs/Elemente/06-menschen/10-frau-von-allen-seiten.png` (Frau_01, Frau_02, Alt_W, Teen_W):
ärmelloses Fellkleid mit Taille, hellem Fellkragen mit Zackenkante (`strip` mit `jag`) und leicht ausgestelltem Rock
bis über das Knie mit Zackensaum, Gürtel in Spielerfarbe in der Taille mit Muschelanhänger, Halskette mit Muscheln
und Zähnen, nackte Arme mit Armband links und Handgelenkwickel rechts, Sandalen mit Knöchelriemen, Haar bis über
die Schultern; Frau_01 und Teen_W tragen dazu einen Zopf, der von hinter dem Ohr nach vorn über die Schulter fällt,
Frau_02 und Alt_W weiter den Haarknoten. Frau_01 hat rund 880 Vertices und 550 Flächen. Modellblatt der Figur:
`Frau_01_vier_seiten.png` (Skript `vier_seiten.py <Figur>`, läuft wie `menschen.py` über `blender_run.py`).

**Figuren** (je `.fbx` mit Skelett und Clips, `.obj` in Ruhepose, `.blend`, `farben.json`):

| Datei | Altersklasse | Höhe | Besonderheit |
|---|---|---|---|
| `Baby_01` | Baby | 0,22 | wird getragen; eigenes kleines Skelett (Root, Hips, Head), Clips Stehen, Liegen, Schlafen |
| `Kleinkind_M` / `_W` | Kleinkind (1–4) | 0,36 / 0,36 | Kopf ⅓ der Höhe, breiter Stand |
| `Kind_M` / `_W` | Kind (5–11) | 0,50 / 0,49 | schlank, Zöpfe bei W |
| `Teen_M` / `_W` | Teen (12–17) | 0,63 / 0,62 | lang und schmal, kein Bart |
| `Mann_01` / `Frau_01` | Erwachsen (18–39) | 0,68 / 0,64 | Grundfigur im Spielmaßstab |
| `Mann_02` / `Frau_02` | Mittleres Alter (40–49) | 0,68 / 0,64 | breiter, Bauch, graue Strähnen (`Haar_Grau`) |
| `Mann_03` / `Frau_03` | Reif (50–62) | 0,67 / 0,63 | leicht gebeugt, grau meliert (Platzhalter) |
| `Alt_M` / `_W` | Alt (ab 63) | 0,66 / 0,62 (gebeugt 22°) | weißes Haar, langer Bart, Fellumhang |

Jede Figur hat 116–152 Flächen. Nur Materialfarben: Haut, Haut_Dunkel, Haar, Haar_Grau, Auge,
Fell, Fell_Hell, Fell_Dunkel, Leder, Spielerfarbe (Gürtel), dazu Holz, Stein, Knochen, Feder,
Flamme, Schnur, Korb für die Steckteile. Hautton und Haarfarbe sind reine Farbwechsel.

**Skelett** (20 Knochen, starre Zuordnung je Körperteil, keine Gewichtsmischung): Root, Hips,
Spine, Chest, Neck, Head, L/RShoulder, L/RUpperArm, L/RLowerArm, L/RHand, L/RUpperLeg,
L/RLowerLeg, L/RFoot. Die Figur schaut in Blender nach −Y, in Unity nach +Z.

**Clips** (in der FBX als `<Figur>_Rig|<Clip>`, 24 fps, alle außer Stehen als Schleife):

| Clip | Frames | Inhalt |
|---|---|---|
| Stehen | 48 | leichtes Atmen |
| Laufen | 24 | Gehschritt, Arme gegenläufig |
| Rennen | 16 | weiter Schritt, Oberkörper vor, Flugphase |
| Knien | 48 | Kniestand, Hände am Boden (Feuer machen, Werkzeug schlagen) |
| Liegen | 48 | Rückenlage, Root am Boden |
| Schlafen | 72 | Seitenlage, angezogene Beine, Atmen |
| Jagen | 36 | geduckte Pirsch mit Speerarm hinten, am Ende Wurf |
| Springen | 30 | Absprung, Flug mit angezogenen Beinen, Landung |
| Tragen | 30 | Gehschritt mit beiden Händen vorn (Korb, Holz, Baby) |
| Sammeln | 48 | Bücken, greifen, aufrichten, in Korb legen |
| Kaempfen | 28 | Ausfallschritt, Keulenschlag von oben |

**Steckteile** (ohne Skelett, Griff am Ursprung, Länge entlang +Z; in Unity als Kind von
`RHand`/`LHand` bzw. `Head`/`Chest` setzen): Korb, Speer, Bogen, Speerschleuder, Harpune, Keule,
Federband (Häuptling), Maske und Stab (Schamane), Stock (Alt), Fackel, Tragetuch (mit Baby),
Umhang (Winter).

**Jahreszeiten**: nur Kleidung. `Menschen_Jahreszeiten.farben.json` enthält die Fellfarben je
Jahreszeit (Winter heller, dichter), im Winter kommt das Steckteil Umhang dazu.

## Tiere: 18 Vierbeiner und 3 Vögel mit Skelett und Clips

![Übersicht](Tiere_Uebersicht.png)
![Hirsch von vier Seiten](Hirsch_vier_seiten.png)
![Mammut von vier Seiten](Mammut_vier_seiten.png)
![Posen Rentier](Tiere_Posen_Rentier.png)
![Posen Mammut](Tiere_Posen_Mammut.png)
![Posen Wolf](Tiere_Posen_Wolf.png)
![Posen Vögel](Tiere_Posen_Voegel.png)

Skript: `unity/Tools/Blender/tiere.py` → `Assets/Landschaft/Tiere/`

| Modell | Spiel | Schulterhöhe | Besonderheit |
|---|---|---|---|
| Mammut, Mammut_Kalb | `Mammoth` | 1,45 / 0,8 | Buckel, Rüssel mit drei Knochen, gebogene Stoßzähne |
| Wollnashorn | neu | 1,1 | zwei Hörner, Buckel |
| Wisent, Auerochse | `Bison` | 1,0 / 1,0 | Buckel und Bart bzw. lange Hörner |
| Rentier, Hirsch, Riesenhirsch | `Reindeer`, `Deer`, `Megaloceros` | 0,8 / 0,8 / 1,2 | Geweihe als Facetten |
| Wildpferd | neu | 0,9 | Stehmähne, Aalstrich |
| Wildschwein | neu | 0,5 | Hauer, Borstenkamm |
| Hase | `Hare` | 0,2 | sitzend, lange Ohren |
| Hoehlenloewe, Saebelzahnkatze | `CaveLion` | 0,7 / 0,7 | Pranken, Säbelzähne |
| Hoehlenbaer | `Bear` | 0,9 | Pranken, Buckel |
| Wolf, Hund | `Wolf` | 0,5 / 0,45 | Pranken, Rute |
| Biber, Otter | neu | 0,2 | flacher Schwanz bzw. lang |
| Steinadler, Gans, Ente | neu | 0,3 / 0,35 / 0,2 | Vogelskelett |

Materialien tragen das Tier als Suffix (`Fell_Rentier`), damit Unity sie getrennt anlegt.
`Tiere_Jahreszeiten.farben.json` enthält das Winterfell für Hase (weiß), Rentier, Wolf,
Wildpferd, Hirsch, Mammut und Höhlenbär; alle anderen bleiben gleich.

**Skelett Vierbeiner**: Root, Hips, Spine, Neck, Head, (Trunk1–3 beim Mammut), Tail, je Bein
UpperLeg, LowerLeg, Foot (Left/RightFront, Left/RightBack). **Clips**: Stehen, Laufen (Diagonalgang),
Rennen (Galopp), Fressen, Liegen, Angriff (Pflanzenfresser: Kopf-runter-Sturm, Raubtiere: Sprung).
**Vögel**: Root, Body, Head, Tail, L/RWing, L/RLeg; Clips Stehen, Laufen, Fliegen.

Modellblätter: `Hirsch_vier_seiten.png` und `Mammut_vier_seiten.png` (Skript `vier_seiten.py <Tier>`, Blender-Render des Spielmodells).
Zum Vergleich `Hirsch_vier_seiten_elevenlabs.png`: dieselbe Vorgabe als KI-Bild (ElevenLabs, gpt-image-2.5),
ein glatterer Low-Poly-Hirsch mit runderem Körper, als Anregung für eine spätere Überarbeitung des Modells.

## Wasser: Flächen, Wasserfall, Fische, Eis, Geysir

![Jahreszeiten](Wasser_Jahreszeiten.png)
![Fische](Wasser_Fische.png)
![Geysir](Wasser_Geysir.png)

Skript: `unity/Tools/Blender/wasser.py` → `Assets/Landschaft/Wasser/`

| Modell | Maß | Hinweis |
|---|---|---|
| `Wasserflaeche_01_<Jz>` | 1 × 1 | eine Kachel als Facetten-Netz in drei Blautönen |
| `Wasserflaeche_04_<Jz>` | 4 × 4 | Seefläche, Ränder bündig zur Kachel |
| `Wasserfall_01_<Jz>` | 1,6 breit, 1 hoch | Terrassenstufe mit Felswangen, Gischt unten; Winter: Eisvorhang und Zapfen |
| `Fisch_01/02/03` | 0,22 / 0,32 / 0,40 lang | Forelle, Lachs, Hecht; Skelett Root/Body/Tail, Clips Schwimmen, Springen |
| `Eiszapfen_01` | 0,4 | für Felskanten im Winter |
| `Geysir_01` | Ø 2,2, 0,45 hoch | Sinterterrasse mit Becken, in allen Jahreszeiten gleich |
| `Geysir_Fontaene_01` | 1,6 hoch | Fontäne zum Ein- und Ausblenden, Dampf als Partikel in Unity |

Winter ist Eis: Wasserfarben werden zu Eisblau, der Wasserfall friert ein. Der Geysir bleibt in
allen Jahreszeiten gleich (ein Mesh, keine Varianten), weil er warm ist.

## Gegenstände: Werkzeuge, Waffen, Rohstoffe

![Gegenstände](Gegenstaende.png)

Skript: `unity/Tools/Blender/gegenstaende.py` → `Assets/Landschaft/Gegenstaende/`. Keine Jahreszeiten,
ein Mesh je Gegenstand. Werkzeuge haben den Griff am Ursprung und liegen entlang +Z (wie die
Steckteile der Menschen), Rohstoffe stehen mit dem Ursprung am Boden.

| Modell | Maß | Hinweis |
|---|---|---|
| Faustkeil_01, Klinge_01, Schaber_01 | 0,16 / 0,21 / 0,08 | Feuerstein, zwei Grautöne nach Seite |
| Steinbeil_01 | 0,36 | geschliffenes Beil, Schaft mit Schnur (Jungsteinzeit) |
| Knochennadel_01 | 0,09 | mit Öhr und Faden |
| Pfeil_01 | 0,50 | Schaft, Steinspitze, drei Federn; Nocke am Ursprung |
| Schleuder_01 | 0,31 | Ledertasche mit Stein |
| Reuse_01, Angel_01 | 0,52 / 0,75 | Fischfang |
| Lederbeutel_01, Fellbuendel_01 | 0,17 / 0,24 | Vorräte, Felle (Rohstoff `Felle`) |
| Fleischstueck_01, Fisch_Beute_01 | 0,18 / 0,40 | Nahrung |
| Beerenkorb_01, Nuesse_01, Honigwabe_01 | 0,26 / 0,03 / 0,03 | Sammelgut |
| Feuerbohrer_01, Zunder_01 | 0,33 / 0,08 | Feuer machen |
| Feuerstein_Knolle_01, Ocker_01 | 0,12 / 0,05 | Rohstoffe Feuerstein und Farbe |

Speer, Keule, Harpune, Speerschleuder, Bogen, Korb und Fackel gibt es schon als Steckteile unter
`Assets/Landschaft/Menschen/`.

## Heilige Orte (vier Jahreszeiten)

![Übersicht](Heilig_Uebersicht.png)
![Jahreszeiten](Heilig_Jahreszeiten.png)

Skript: `unity/Tools/Blender/heilig.py` → `Assets/Landschaft/Heilig/`. Jahreszeiten nur über
Farben: Moos auf den Steinen (Frühling frisch, Sommer grün, Herbst olive), im Winter Schnee; der
Erdhügel des Hünengrabs wird im Winter weiß.

| Modell | Maß | Spiel |
|---|---|---|
| Steinkreis_01 | Ø 3,65, 1,05 hoch | `Steinkreis`; zehn Menhire, Feuerstelle in der Mitte |
| Monolith_01 | 1,2 breit, 2,6 hoch | `Monolith`; Ritzzeichen in Ocker |
| Stonehenge_01 | Ø 3,6, 1,33 hoch | `Stonehenge`; sechs Trilithen, innerer Hufeisenring, Altarstein |
| Opferstein_01 | 2,1 × 0,8, 0,9 hoch | neu; Altarstein mit Beil, Beeren, Bernstein, Schädel, zwei Pfahlfiguren |
| Heiliges_Feuer_01 | Ø 2,8, 1,46 hoch | neu; großes Feuer, vier Ahnenpfähle mit Schädel und Federn, Sitzsteine |
| Hoehlenmalerei_01 | 1,6 × 0,5, 1,2 hoch | neu; Felswand mit Wisent, Jäger, Hirsch, Handabdrücken, Feuerstelle |
| Huenengrab_01 | 4,1 × 2,6, 1,16 hoch | spätere Epoche; acht Tragsteine, zwei Decksteine, Erdhügel, Umfassung |
| Menhirreihe_01 | 3,5 lang, 1,17 hoch | spätere Epoche; fünf Menhire aufsteigend |

## Bodenplatten: Gras, Erde, Sand, Stein, Kies, Wasser, Moos (vier Jahreszeiten)

![Bodenplatten in vier Jahreszeiten](Boden_Jahreszeiten.png)

`unity/Tools/Blender/bodenplatten.py` erzeugt je Bodenart eine Kachel von 1 × 1 Einheit, 12 × 12 Felder
(288 Dreiecke Grundfläche, mit Aufbauten 290–810), damit der Boden nicht wie eine glatte Scheibe wirkt:

- **Relief** aus überlagerten Sinuswellen, je Art unterschiedlich stark (Sand 2 cm, Stein 7 cm mit
  scharfen Bruchgraten, Wasser flache Wellen). Die Ränder liegen genau auf 0, die Höhe blendet zum Rand
  hin aus: die Platten passen nahtlos aneinander. Die Diagonalen der Felder kippen zufällig.
- **Drei Farbtöne** je Platte (dunkel, mittel, hell) in Flecken nach Rauschen plus Körnung, flach schattiert.
- **Aufbauten:** Gras hat Büschel aus beidseitigen Halmen und zwei Blüten, Erde Klumpen und Steinchen,
  Stein lose Brocken und Flechten, Kies 26 Kiesel in zwei Tönen, Moos Kissen und zwei Pilze.
  Sand und Wasser leben vom Relief allein.
- **Jahreszeiten** ändern nur die Farben, die Form bleibt (gleicher Seed je Art): Frühling frisch, Sommer
  satt, Herbst stumpf, Winter Schnee auf allem, Wasser wird zu Eis (blasse Fläche, Wellen auf ein Viertel).

Dateien in `Assets/Landschaft/Boden/`: `Boden_<Art>_<Jahreszeit>.fbx` mit `.farben.json`, in Unity als
Gruppe „Boden“ mit vier Varianten (`LandschaftSzene.FindModels()`), eigene Reihe am Ende der Schauszene.

## In Unity verwenden

**Ohne manuelles Kopieren:** `unity/` im Repo ist selbst ein vollständiges Unity-Projekt
(ProjectSettings, Packages, Assets). Am einfachsten öffnet man in Unity Hub direkt `~/rts/unity`.
Dann liegen alle Modelle schon an Ort und Stelle.

Das Editor-Skript `Assets/Landschaft/Editor/LandschaftGitSync.cs` holt neue Commits selbst:
Sobald Unity den Fokus bekommt (frühestens alle 45 s), führt es im Repo `git fetch`,
`git merge --ff-only` und `git lfs pull` aus und importiert die Änderungen. Liegt das Projekt
*nicht* im Repo (z. B. `/Volumes/Dock/unity/staemme3d/My project (1)`), zieht es im Repo
(Standard `~/rts`, änderbar unter **Landschaft → Git: Repo-Pfad setzen…**) und kopiert danach
`unity/Assets/Landschaft` ins Projekt, veraltete Skripte werden dabei entfernt.
Menü: **Landschaft → Git: jetzt holen** (sofort) und **Git: automatisch beim Fokus** (Schalter).
Das Skript ruft `git` über eine Login-Shell auf, Homebrew-Pfade sind enthalten.

Nur noch für den allerersten Abgleich oder ohne das Skript: `unity/Tools/sync-landschaft.sh
[Ziel-Assets-Ordner]` kopiert FBX, Farblisten und Editor-Skripte nach `<Assets>/Landschaft/`;
ohne Argument nimmt es den Mac-Pfad oben. Vorher `git lfs pull`.

### Blender MCP auf dem Mac

Für die Arbeit direkt in Blender mit Viewport-Bildern siehe [BLENDER-MCP.md](BLENDER-MCP.md).

### Im Spiel: Umschalter Voxel → FBX

`Assets/Landschaft/Scripts/LandschaftModelle.cs` ist der Modellkatalog: ein ScriptableObject unter
`Assets/Landschaft/Resources/LandschaftModelle.asset`, das der Editor aus allen FBX unter `Assets/Landschaft`
erzeugt (Menü **Landschaft → Modellkatalog für das Spiel erzeugen**; läuft auch mit der Schauszene mit).
Je Modellname hält er die vier Jahreszeiten-Prefabs (0 Frühling … 3 Winter) oder das Einzelmodell.

Der Ordner `Assets/Landschaft` ist **eigenständig**: seine Skripte (Katalog, Schauszene, Wetterpartikel)
brauchen keine Spielskripte und kompilieren auch in einem leeren Unity-Projekt, in das nur dieser Ordner
kopiert wurde. Alles, was die Prop-Arten des Spiels kennt, liegt im Spiel: `JaegerUndSammler/Scripts/Runtime/
LandschaftZuordnung.cs` sagt, welche FBX-Modelle eine Prop-Art vertreten (`TreeConifer` → Nadelbaum_01–03,
`Bush` → Beerenstrauch_01/02 und Busch_01, `Stone` → Stein_01–03 und Fels_01, `Campfire` → Lagerfeuer_01 usw.);
die Prop-Variante wählt daraus. Der Nebel des Krieges liegt ebenfalls im Spielordner.

- `WorldStreamer.fbxModelle` (Standard an) lädt den Katalog per `Resources.Load`. Jede `ChunkView` setzt
  für Props mit Modell das Prefab unter einem Knoten „Modelle“ und lässt sie aus dem Voxel-Mesh
  „Objekte“ weg (`PropPlacer.BuildMesh(..., skip)`). Prop-Arten ohne FBX bleiben Voxel, so lässt sich
  Modell für Modell umschalten. Gefällte Bäume verschwinden über `RebuildProps` auch als FBX.
- `WorldStreamer.SetSeason` (aus `GameBootstrap.Update` mit `Clock.Season`) tauscht alle FBX-Props gegen
  die Jahreszeiten-Variante; Tasten 1–4 springen wie bisher zur Jahreszeit.
- `CampfireView` nimmt Lagerfeuer, Totem, Zelt, Holzstapel und die drei Flammen als FBX, wenn der Katalog
  sie hat, und zieht die Jahreszeit nach (Zelt mit Schnee). FBX-Flammen flackern über Skalierung und
  Drehung statt Mesh-Tausch. Dazu kommt eine Rauchsäule (`Landschaft.Partikel.Rauch`).
- `Assets/Landschaft/Scripts/WetterEffekte.cs` hängt in `GameBootstrap.StartWorld` an der Welt: Partikel
  um den Kamerafokus, Herbst Laub, Frühling Blüten, Winter Schnee, Sommer nichts. Jahreszeit und Fokus
  kommen als zwei Funktionen herein, damit das Skript ohne Spielcode auskommt.
- `JaegerUndSammler/Scripts/Runtime/NebelDesKrieges.cs`: Nebel des Krieges auf Chunk-Ebene. Chunks, die kein
  Stammesmitglied je gesehen hat, bleiben unsichtbar; erkundete ohne Sicht werden abgedunkelt und entsättigt
  (MaterialPropertyBlock `_BaseColor`, kein eigener Shader); Chunks in Sichtweite (9 Kacheln um Stamm und Lager)
  sind normal. Schalter `GameBootstrap.nebelDesKrieges`.
- Fehlt der Katalog (z. B. Projekt ohne `Assets/Landschaft`), läuft alles wie vorher mit Voxeln.

Geprüft ist das nur als Kompilat gegen die Unity-Referenzen; in Unity selbst ist der Umschalter noch
nicht gelaufen. Die FBX-Prefabs haben keine Collider, Auswahl und Ressourcen laufen weiter über
`WorldStreamer.FindResource` auf den Prop-Daten.

### Schauszene „Landschaft“

Vorschau ohne Unity: `unity/Tools/Blender/szene_vorschau.py` importiert alle FBX aus `Assets/Landschaft`
und stellt sie wie das Editor-Skript auf (je Gruppe ein Block, je Modell eine Reihe mit vier
Jahreszeiten-Spalten, Einzelmodelle als Raster). Ergebnis: `Szene_Landschaft.png` (alle Gruppen) und
`Szene_Landschaft_<Gruppe>.png` je Gruppe in diesem Ordner. So sieht man, was Unity nach dem Import zeigt,
ohne das Projekt zu öffnen.

![Szene gesamt](Szene_Landschaft.png)


`Assets/Landschaft/Editor/LandschaftSzene.cs` baut die Szene `Assets/Landschaft/Szenen/Landschaft.unity`
aus **allen** FBX unter `Assets/Landschaft`. Das passiert beim ersten Öffnen des Projekts von selbst
(und immer, wenn sich die Modellliste seit dem letzten Bau geändert hat), außerdem nach jedem Import
neuer FBX (z. B. nach `sync-landschaft.sh`) über einen `AssetPostprocessor`; von Hand über das Menü
**Landschaft → Schauszene erzeugen (neu)** bzw. **Schauszene öffnen**.

- **Reihen:** je Modell eine Reihe, vier Spalten Frühling / Sommer / Herbst / Winter auf Bodenfeldern
  in der Jahreszeitenfarbe, Beschriftung je Reihe und Spalte. Die Reihen sind nach Gruppen
  (Unterordnern) geordnet: Bäume, Totholz, Pflanzen, Steine, … mit Überschrift je Gruppe; die
  Spaltenbreite richtet sich nach der breitesten Reihe der Gruppe, sodass Pilze und Gras nicht so
  weit auseinanderstehen wie Mammutbäume. Einzelne Modelle ohne Jahreszeiten (Pilze, Fische)
  stehen in allen vier Spalten.
- **Menschen:** je Altersklasse eine Reihe (Baby bis Alt), Mann in der zweiten, Frau in der dritten
  Spalte; danach die Steckteile als Raster.
- **Raster:** Gruppen ganz ohne Jahreszeiten (Tiere, Steckteile, Gegenstände) stehen als Raster mit
  vier Modellen je Reihe, Name unter jedem Modell. Animierte Figuren (SkinnedMeshRenderer) sind nicht
  statisch, damit die Clips abspielbar bleiben; in der Szene stehen sie in Ruhepose.
- **Maßstab:** ein Mensch-Platzhalter mit 0,68 Höhe neben der ersten Reihe, solange die Menschen-Modelle fehlen.
- **Probelandschaft:** rechts der Reihen eine Fläche von 16 × 16 Einheiten mit allen Elementen
  gemischt, jeweils die Sommer-Variante: ein Vulkan, Mammutbäume selten, Nadel- und Laubbäume, tote Bäume,
  liegende Stämme, Stümpfe, Beerensträucher, Büsche, Kräuter, Pilze, viel Gras, Felsplateaus, Felsen,
  Steine, Kiesel und eine Feuerstein-Abbaustelle, dazu See, Wasserfall, Geysir, ein Lager (Feuer,
  Zelte, Totem, Holzstapel, Trockengestell), Steinkreis und Monolith, Mammuts, Rentiere, Hasen, Wölfe,
  ein Adler und ein paar Menschen. Große Dinge werden zuerst gesetzt, Kleines füllt die Lücken (Mindestabstand nach Breite).
  Modelle aus Ordnern, die das Skript noch nicht kennt, werden je zweimal verteilt.
- **Licht und Kamera:** Sonne mit weichen Schatten, Umgebungslicht, Kamera schräg von vorn auf alles.

In der Konsole steht nach dem Bau, wie viele Modelle je Gruppe gefunden wurden
(`[Landschaft] Schauszene erzeugt: … (33 Modelle: Baeume 3, Totholz 5, Pflanzen 9 …)`).
Fehlt eine Gruppe, sind ihre FBX nicht im Projekt: `git pull && git lfs pull` und `sync-landschaft.sh`
erneut laufen lassen.

### Sammel-Testszene

`Assets/Landschaft/Editor/SammeltestSzene.cs` baut über das Menü **Landschaft → Sammel-Testszene erzeugen (neu)**
die Szene `Assets/Landschaft/Szenen/Sammeltest_Gross.unity` (160 m × 160 m; die kleine 80-m-Insel `Sammeltest.unity` ist seit dem 13.12.2026 stillgelegt): eine organisch geformte Insel zum Ausprobieren von
Sammeln und Animation.

- **Gelände:** ein Höhenfeld aus Perlin-Rauschen und vier Hügeln (Südwest mit Felsplateau, Nordost mit
  Mammutbäumen, Süd mit Steinkreis, West), unter dem Rauschen ein weicher Boden, damit nur See und Fluss
  Wasser führen. Das Lager in der Mitte liegt eben auf Höhe 0. Der Inselrand ist ein Kreis mit welligem
  Radius (23–27); außerhalb gibt es kein Mesh, die Randkanten werden als Erdwand nach unten gezogen
  (Diorama-Scheibe). Das Mesh ist flach schattiert mit fünf Materialien: zwei Grasfarben nach Rauschen,
  Sand direkt am Ufer, Fels an Steilhängen, Erde für die Wand. Die Komponente `Gelaende`
  (`Assets/Landschaft/Scripts/Gelaende.cs`) hält die Knotenhöhen und liefert mit `Hoehe(x, z)` die
  Bodenhöhe an jeder Stelle, genau wie die Dreiecke des Meshes geteilt sind.
- **See und Fluss:** der See ist eine Senke mit welligem Rand im Nordwesten; der Fluss entspringt ihm,
  fließt nördlich am Lager vorbei nach Osten und verlässt die Insel durch den Ostwald (Polylinie
  `fluss`, als Rinne unter den Wasserspiegel −0,45 geschnitten). Die Wasserfläche ist ein eigenes, leicht
  gewelltes Mesh über allen Zellen, die unter den Wasserspiegel reichen. Schilf steht an den Ufern von See
  und Fluss (`Ufer()` sucht vom Wasser aus den ersten Punkt knapp über dem Spiegel), Seerosen und Fische
  im Tiefen, der Einbaum am Strand auf der Lagerseite.
- **Himmel:** eine Low-Poly-Kuppel (Radius 220) von innen, neun Breitenbänder mit Farbverlauf vom hellen
  Horizont zum Zenitblau, je Band zwei Schattierungen zufällig gemischt (Unlit-Materialien
  `Himmel_*`), dazu eine Sonnenscheibe in Richtung des Lichts.
- **Wolken:** drei Wolkenformen aus abgeflachten Icosphere-Klumpen mit flacher Unterseite, zwölf
  Instanzen in 19–27 m Höhe; `Wolke.cs` lässt sie langsam nach Osten treiben und auf der Gegenseite
  wieder hereinkommen.
- **Welt:** Lager (Feuer, drei Zelte, Holzstapel, Trockengestell, Vorratsgrube, Totem), Wald im Norden
  und Osten, drei Beerenfelder diesseits des Flusses, Felsen, Steinkreis mit Opferstein, Monolith, Gras,
  Kräuter und Pilze. Alles wird auf Geländehöhe gesetzt, nur an Land, nicht zu steil, mit Mindestabstand.

Zur Insel gehören außerdem Meer und Strand (das Gitter reicht bis 40 m, der Meeresboden fällt flach ab,
die Meerfläche ist eine Scheibe mit `Wellen.cs`), Flussmündung, Fackeln an den Zelten und eine Himmelskuppel
mit Sonne, Mond und Sternen. Alles Gesetzte meldet sich bei `Hindernisse` an (Kreise mit Rasterhash), und
`Setze()` rückt Neues so lange vom Nachbarn weg, bis der Platz frei ist (Zelt und Totem standen ineinander).

Im Play-Modus arbeiten die Laufzeitskripte in `Assets/Landschaft/Scripts` zusammen:

- **ClipSpieler** spielt die FBX-Clips (`<Figur>_Rig|<Clip>`) über die Playables-API mit Überblenden
  und eigener Schleife ab, weil die Clips aus Blender nicht als „loop“ markiert sind.
- **Hindernisse** hält alle Kreise (Bäume als Stammradius, Felsen, Zelte, Lager); `Lenke()` steuert
  tangential um das nächste Hindernis herum und merkt sich die Seite, `Schiebe()` drückt aus Kreisen heraus.
  Für Landtiere zählt Wasser als Hindernis.
- **Streuner** lässt Tiere umherziehen: ruhen mit zufälligem Ruheclip, drehen, laufen, um Hindernisse herum.
  `Lebensraum` Land/Wasser/Beides: Enten und Fische bleiben im Wasser (Fische getaucht), Biber und Otter
  dürfen beides, Landtiere bleiben vor dem Ufer stehen; Vögel mit Flughöhe fliegen dauernd.
- **Streuner, Beute und Raubtiere:** jede Herde hat eine `Art`. Beute (alle Huftiere, Hasen, Gänse) scheut
  Menschen: kommt einer näher als `Scheu` (4 m, Mammuts 2,5 m), rennt das Tier mit Clip Rennen davon, bis
  der Abstand doppelt so groß ist, und kehrt dann in sein Revier zurück. Raubtiere (Wölfe) jagen Menschen
  in `Jagdweite` (9 m) mit Rennen, greifen mit Clip Angriff an und ziehen sich danach für `Angriffspause`
  (15 s) ins Revier zurück; sie brechen ab, sobald der Mensch näher als `Feuerschutz` (4,5 m) an einem
  brennenden Lagerfeuer oder einer Fackel steht (`Feuer.Alle`, `Feuer.Brennt`). Der Hund ist gleichgültig.
  **Gruppen:** das erste Tier jeder Herde ist das `Leittier`, die anderen suchen ihre Ziele im `Folgeabstand`
  (1,5–3 m) um es herum, brechen ihre Ruhe ab, wenn es weiterzieht, und richten ein laufendes Ziel neu aus.
  Alle Tiere einer Herde teilen die Liste `Gruppe`: flieht eines, fliehen alle vor demselben Menschen;
  jagt ein Wolf, jagt das Rudel mit.
- **Sammler** ist das gemeinsame Verhalten aller Holer: zu einem der `Ziele` laufen, dort mit dem Clip
  `Arbeiten` arbeiten, mit `Zurueck` (Tragen) zum `Lager` gehen, die `Ertraege` (je Posten Menge und
  Wahrscheinlichkeit) beim Stamm abliefern, kurz stehen, von vorn. `Braucht` nennt ein Werkzeug, ohne das
  der Mensch am Lager wartet (Jäger: Speer, Holzsammler: Faustkeil); mit `Verschleiss` geht es je Gang
  kaputt. Das Steckteil in `Getragen` (Korb, Harpune, Speer) bleibt beim Armschwung aufrecht. Nachts
  (`Wirtschaft.Nacht`, Tageslicht unter 0,12) geht jeder an seinen `Nachtplatz` am Feuer und schläft, morgens
  geht es weiter. Ablage- und Schlafplätze liegen nie im Feuer oder Zelt.
- **Wirtschaft** rechnet den Verbrauch: Erwachsene essen 3 Mahlzeiten und trinken 3 Wasser je Spieltag,
  Kinder je 1,5; gegessen wird in der `Speisefolge` Fleisch, Fisch, Pilze, Beeren, Nüsse, Honig. Das
  Lagerfeuer verbrennt 8 Holz je Tag, nachts jede Fackel 1. Ist kein Holz mehr da, sinken Feuer und
  Fackeln über eine halbe Minute zu Glut zusammen (`Feuer.Brennstoff`), bis der Holzsammler nachlegt. Gibt es
  nichts mehr zu essen oder zu trinken, setzt der Stamm `Hunger` bzw. `Durst` (Anzeige rot).
- **Handwerker** sitzt am Feuer (Knien) und stellt nach den `Rezepte.Alle` her, immer das, dessen Vorrat
  gegenüber dem Soll am knappsten ist und dessen Zutaten da sind: Klinge (1 Feuerstein → 2 Klingen),
  Faustkeil (1 Feuerstein), Speer (1 Holz + 1 Klinge), Korb (2 Holz), Zelt (4 Holz + 3 Fell). Die Zutaten
  werden beim Beginn entnommen, das Ergebnis nach der Dauer eingelegt; ohne Zutaten wartet er, nachts schläft er.
- **Tagesverlauf** dreht Sonne und Mond auf einer geneigten Bahn (`TagDauer` 480 s), färbt Himmelskuppel,
  Licht und Nebel, blendet Sterne ein; Mondphasen über eine Schattenscheibe (`Mondmonat` 29,5 Tage).
- **Jahresverlauf** schaltet alle Vierer-Sätze (`Satz`) auf die Jahreszeit um (`JahreszeitDauer` 240 s) und
  färbt Gelände und Wasser; im Winter friert der See zu, Fluss und Meer bleiben offen.
- **Wetter** würfelt nach Jahreszeit Klar, Wolkig, Regen, Wind oder Sturm mit weichen Übergängen: Trübung
  des Himmels, Regen (weiche Streifen) oder Schnee, Wind in Bäumen und Gras, Wolkentempo, Blitze im Sturm.
- **Feuer** macht aus Lagerfeuer und Fackeln Flammenzungen (Textur mit Verlauf Weißgelb → Orange → Rot),
  glühende Funken mit Schwärmen, Glut am Boden, weichen Rauch im Wind und ein flackerndes Punktlicht,
  das nachts heller wirkt.
- **Flugkamera** (kleine Szene): WASD/Pfeile, Q/E oder Strg/Leertaste hoch und runter, Umschalt schneller,
  Mausrad Tempo, rechte Maustaste zum Umsehen (neues Input System).
- **Spielkamera** (große Szene): blickt von oben schräg auf einen Zielpunkt am Boden. WASD/Pfeile schieben den
  Punkt über die Karte (in Blickrichtung, innerhalb `Grenze`), Umschalt schneller; Q und E drehen in 90°-Schritten
  weich um den Punkt; Mausrad ändert den Abstand zum Boden (6–90 m, die Neigung bleibt dabei 50°); mit gedrückter
  rechter Maustaste ändert die Maus Neigung (hoch/runter, 15–85°) und Drehung (links/rechts, rastet beim
  Loslassen auf 90° ein). Der Zielpunkt folgt der Geländehöhe, und die Kamera bleibt immer mindestens
  `MinHoehe` über Gelände und Wasser; der Szenenbauer setzt sie auf den höchsten Baum plus 20 %.
- **Regenbogen**: sieben durchsichtige Farbbänder (Shader `Landschaft/Regenbogen`, weiche Kanten, kein Nebel)
  als Kreisbogen 42° um den Sonnengegenpunkt, von der Kamera aus gesehen, wie ein echter Regenbogen. Er
  erscheint bei Regen (nicht Schnee), wenn die Sonne unter 42° steht und nicht ganz hinter Wolken liegt,
  und blendet über ein paar Sekunden ein und aus. **Schaerfe** stellt die Tiefenschärfe des URP-Volumes
  (Bokeh, Bloom, Vignette, ACES) auf das Gelände unter der Bildmitte scharf.
- **Stamm** und **Spielstatus**: Zähler je Schlüssel (Männer, Frauen, Kinder aus den Figurennamen; Fleisch,
  Beeren, Pilze, Fisch, Nüsse, Honig, Wasser; Holz, Feuerstein, Fell, Knochen, Ocker; Klingen, Speere,
  Faustkeile, Körbe, Zelte). Jede Änderung wird mit Zeit gemerkt, `Bilanz()` summiert die letzte Minute.
  Die Statusleiste (`SpielstatusBauer.cs`) ist eine Zeile am oberen Bildschirmrand, vier Gruppen mit
  Trennstrichen, je Posten Symbol, Zahl und darunter die Bilanz in Grün oder Rot (Leinwand auf 1600 Breite,
  immer auf die Bildschirmbreite gestreckt, damit die Zeile hineinpasst). Fährt die Maus über einen Posten
  (Abfrage über `Mouse.current`, ohne EventSystem), zeigt ein Hinweisfeld Titel, Bestand, Bilanz, Erklärung,
  Quelle, das Rezept aus `Rezepte.Alle` („1 Holz + 1 Klingen → 1 Speer, etwa 36 s“), wofür ein Rohstoff
  gebraucht wird, Hunger-, Durst- und Holzwarnungen und woran der Handwerker gerade arbeitet. Die Symbole
  rendert der Editor (`SymbolBilder.cs`) beim Szenenbau aus den Modellen: zweimal vor Schwarz und Weiß
  aufgenommen und daraus freigestellt, Figuren in Ruhepose, nach `Assets/Landschaft/UI/Icons/`. Tropfen und
  Knochen sind Drehkörper.
- **Statusleiste im Stil des Webspiels:** je Posten steht die Beschriftung über dem Symbol, darunter ein
  dünner Füllbalken (grün unter 40 %, gelb bis 75 %, orange bis 100 %, rot voll); rechts daneben der Bestand
  fett und die Obergrenze gedämpft („27/40“), darunter die Bilanz. Die Obergrenzen kommen aus
  `Stamm.Grenzen` (`Obergrenze()`): je Person wie im Webspiel (Holz 10, Wasser 4, Beeren 5, Pilze 4,
  Fleisch 8, Fisch 4, Nüsse 4, Honig 2, Feuerstein 5, Fell 3, Knochen 3, Ocker 2 × Stammesgröße) oder fest
  für Hergestelltes (Klingen 12, Speere 8, Faustkeile 6, Körbe 10, Zelte 6). `Fuege()` kappt an der Grenze,
  Überschuss verfällt, der Hinweis sagt „Vorrat voll“. Alle Symbole der Leiste sind Bilder der 3D-Modelle
  (`SymbolBilder`, beim Szenenbau gerendert, wie beim Zelt); die gemalten Webspiel-Bilder in
  `Assets/Landschaft/UI/Webicons` bleiben nur als Vorlage (`NutzeWebBilder = false`). Die Leinwand passt
  ihre Referenzbreite beim ersten Frame an den Platzbedarf an (`Spielstatus.Anpassen`), damit alle Gruppen in
  eine Zeile passen und kein Gruppentitel überdeckt wird.
- **Stammesbanner** unten mittig (`SpielstatusBauer.Banner`): Punkt, „Stamm der Mammuts“ (Name aus den
  Stammesnamen des Webspiels), Chip mit der Zahl der Menschen, Jahreszeit-Chip („Sommer 2/4“, Punkt in der
  Farbe der Jahreszeit), Uhr-Chip mit Tagesphase (Nacht, Morgen, Vormittag, Mittag, Nachmittag, Abend; Sonne
  gelb oder Mond blass), Wetter-Chip (Klar, Wolkig, Wind, Regen, Schnee, Sturm, Schneesturm mit Windstärke in
  Prozent). Der grüne Streifen am unteren Rand ist der **Tagesfortschritt**: leer um Mitternacht, halb am
  Mittag, voll vor der nächsten Mitternacht.
- **Namen:** `Namen.cs` enthält die Namenspools des Webspiels (`shared/names.ts`, zwölf Sprachen, je 25
  Männer- und 25 Frauennamen, dazu die Stammesnamen); erzeugt durch das Python-Stück im Szenenbauer-Commit,
  nicht von Hand ändern. Jede Figur bekommt beim Szenenbau eine `Person` (Name ohne Wiederholung aus dem
  deutschen Pool, Geschlecht, Gruppe Männer/Frauen/Kinder) und ein Namensschild über dem Kopf (TextMesh mit
  dunklem Schatten, dreht sich zur Kamera, wächst mit der Entfernung, ab 45 m ausgeblendet). Das Hinweisfeld
  der Posten Männer, Frauen, Kinder zählt die Namen auf, der Handwerker-Hinweis nennt die Person.
- **Minikarte** unten rechts (`Minikarte.cs`, `MinikarteBauer.cs`, Konzept in
  `Docs/Modelle/Minikarte_konzept_elevenlabs.png`): eine orthografische Kamera unter den Wolken schaut
  senkrecht nach unten (Norden oben) und rendert alle 6 s einen Frame in eine 512er Textur (Nebel dabei aus,
  keine Nachbearbeitung). Darüber liegt die Nebeltextur des Sichtfelds (siehe unten). Runde Maske, Holzring mit Seilkanten, vier Plaketten N, O, S, W, oranger Lagerpunkt, weiße
  Punkte für die Menschen, ein heller Keil für Zielpunkt und Blickrichtung der Spielkamera (wächst mit dem
  Abstand). Die Formen werden einmal als Sprites nach `UI/Icons` gezeichnet (`SpielstatusBauer.Form`).
- **Inselrand:** `Rand(winkel)` mischt jetzt zwei Rauschlagen (große Buchten und Landzungen, 21–31 m je
  Richtung), damit die Insel aus der Ferne nicht mehr wie eine Scheibe wirkt. Wolken liegen auf 30–40 m,
  damit die Spielkamera nicht hindurchfliegt.
- **Sichtfeld und Nebel des Krieges** (`Sichtfeld.cs`, `Shader/NebelSchleier.shader`,
  `Editor/NebelSchleierBauer.cs`): ein 128er Raster über ±34·S m hält je Zelle *entdeckt* (bleibt) und
  *sichtbar* (jeden 0,4 s aus allen Personen mit Sichtweite 12·√S und dem Lager mit 20·√S neu berechnet). Die
  Textur (Alpha 1 unbekannt, 0,55 entdeckt ohne Sicht, 0 sichtbar) liegt als globale Shader-Textur `_Nebel`
  vor. In der Szene verwischt ein URP-Vollbild-Pass (Full Screen Pass Renderer Feature am PC-Renderer, vor
  der Nachbearbeitung, aus der Tiefe rekonstruierte Weltlage, 5×5-Kasten bis 5 Texel) alles Unbekannte bei
  gleichen Farben und gleicher Helligkeit; die Minikarte zeigt dieselbe Textur schwarz. Tiere sind nur im
  gerade Sichtbaren zu sehen.
- **Befehle** (`Befehle.cs`): Rechtsklick ohne Mausbewegung befiehlt den gewählten Sammlern. Boden heißt
  gehen (dort stehen bleiben bis zum nächsten Befehl), Beerenstrauch/Pilze/Kraut heißt sammeln (Korb), Baum
  fällen (Faustkeil), Totholz Holz sammeln, Fels Feuerstein suchen, See oder Fluss Wasser holen, Meer oder Fisch
  fischen (Harpune), Beutetier jagen (Speer), Lagerobjekt heimkehren. Das Objekt und bis zu fünf gleichartige im
  Umkreis von 10 m werden Ziele. Jeder Sammler trägt Korb, Harpune und Speer als Steckteile, nur das der
  Aufgabe ist sichtbar. Ein gelber Ring markiert den Zielpunkt. Neuer Posten „Kräuter“ (noch ohne Verwendung).
  Tasten 1–4 wählen Stamm, Männer, Frauen, Kinder. Klick ins Leere (Boden, Wasser, Gras, Kiesel …) schließt das
  Auswahlfenster; der Hinweistext darin ist weg.
- **Hund** (`Hund.cs`): geht mit auf die Jagd (folgt dem Jäger, Beute flieht vor ihm, +1 Fleisch) und verteidigt
  das Lager (stellt Raubtiere im Umkreis von 14 m, die dann abziehen; nur der Höhlenbär nicht). **Lager neu:** Feuer
  in der Mitte, drei Zelte gleichmäßig darum, sechs Fackeln als äußerer Ring, der für Wildtiere die Grenze des
  sicheren Lagers ist. **Minikarte** dreht sich mit der Kamera, Himmelsrichtungen wandern mit.
- **Kinder nie allein** (`Begleiter.cs`): bis 7 Jahre tagsüber bei der Mutter, alle Kinder von Sonnenuntergang bis
  Sonnenaufgang im Zelt. **Alter bestimmt Tempo und Kraft** (`Person.Tempofaktor/Kraftfaktor`): Gehtempo,
  Arbeitsdauer und schwere Erträge. **Temperatur** im Banner mit Mouse-over für alle Chips.
- **Wegsuche:** A* auf einem 0,5-m-Raster (Hindernisse, Wasser), geglättet zu Wegpunkten; Sammler wählen nur
  erreichbare Ziele und suchen bei Stocken neu (`Wegsuche.cs`).
- **Beeren verschwinden beim Pflücken** (`Vorkommen.cs`, 6–10 je Strauch, Nachwuchs im Sommer und Herbst); **Bäume
  fallen beim Fällen** und hinterlassen einen Stumpf (`Faellung.cs`); der **Holzstapel wächst und schrumpft** mit dem
  Holzvorrat (`Holzstapel`).
- **Abend und Nacht:** Kinder gehen in der Abenddämmerung ins Zelt, Erwachsene halten Wache am Feuer, zwei bleiben
  die ganze Nacht (`Nachtwachen`). Nacht nochmals dunkler (nur Schemen). Klick auf Männer/Frauen/Kinder in der
  Leiste wählt die Gruppe; Klick auf ein Zelt zeigt seine Schläfer als Kacheln.
- **Schlafen im Zelt:** Sammler bekommen reihum ein Zelt (bis 4 je Zelt) und schlafen nachts darin statt am
  Boden neben dem Feuer: Raubtiere übergehen sie dort, Verletzte heilen wie am Feuer. Morgens treten sie vor
  den Eingang. Ohne Zeltplatz bleibt der Nachtplatz am Feuer.
- **Tiere in realer Größe:** `tiere.py` skaliert jedes Tier samt Skelett auf die reale Schulter- bzw. Standhöhe
  (Mammut 3,0 m, Höhlenbär 1,5 m, Wolf 0,8 m, Hase 0,3 m; 0,4 Einheiten je Meter wie bei den Menschen).
- **Angebotszeile im Auswahlfenster:** unter der Tätigkeit steht, was das Gewählte bietet (Holz, Feuerstein,
  Fleisch und Fell …), schützt (Feuer, Fackel, Zelt), heilt (Feuer, Kräuter) oder speichert (Holzstapel,
  Trockengestell, Vorratsgrube); bei Menschen „Selbstständig: …“ oder „Befohlen: …“. Kräuter haben jetzt eine
  Wirkung: 1 Kraut heilt 0,2 Verletzung, wenn ein Schwerverletzter sich ans Feuer setzt.
- **Selbstständiges Handeln:** Ohne Befehl wählt jeder Sammler vor dem Gang die Aufgabe, die den knappsten
  Vorrat (Wert/Obergrenze, +0,15 je Mitglied mit derselben Aufgabe) auffüllt, mit Zielen in Reichweite des
  Stammeszentrums (Schwerpunkt aller Mitglieder, Feuer und Zelte, jede Sekunde neu): tags 22 m · √S, ab der
  Abenddämmerung nur die Sichtweite. Kinder ohne Werkzeugaufgaben und Jagd. Befohlene behalten ihre Aufgabe.
- **Oberfläche im Wiki:** neue Seite `Oberflaeche.md` erklärt alle Flächen (Leiste, Banner, Minikarte,
  Auswahlfenster, Welt) und was sie können.
- **Licht:** Fackeln sind Abendlicht (Stärke 0,35, Reichweite 5, etwa ein Viertel des Lagerfeuers) und brennen
  von der Abend- bis zur Morgendämmerung (`Tageslicht < 0,5`). Die Nacht ist sehr dunkel (Umgebungslicht um
  0,01–0,03, Mondlicht 0,01–0,09 je Mondphase, Wolken hellen nicht auf). Die Sonne läuft wie über 48° Breite:
  Deklination aus dem Jahresverlauf, Mittagshöhe 19° im Hochwinter bis 65° im Hochsommer, Tageslänge 8 bis 16 h.
- **Raubtiere und Verletzung:** Neben den Wölfen jagen jetzt Höhlenbär (Einzelgänger am Felsplateau, beide
  Welten), Höhlenlöwe (Paar im Westen) und Säbelzahnkatze (Lauerjäger im Osten) in der großen Welt. Jede Art
  hat eigene Jagdwerte (`SammeltestSzene.Raubtiere`: Jagdweite, Jagdtempo, Schaden, Pause, Jagddauer). Ein
  Angriff beißt nach 1 s Anlauf und erhöht `Person.Verletzung` (Wolf 0,20 … Höhlenbär 0,45); Verletzung senkt
  die Verfassung, heilt 10 s nach dem Angriff mit 0,004/s, am brennenden Feuer mit 0,02/s. Ab 0,5 lässt ein
  Sammler die Arbeit liegen und erholt sich am Feuer, bis die Verletzung unter 0,2 liegt. Meldungen in
  `Stamm.Meldungen` und der Konsole. Niemand stirbt.
- **Auswahl** (`Auswahl.cs`, `Editor/AuswahlBauer.cs`): Linksklick wählt die nächste Person oder das
  nächste sichtbare Tier (36 px Trefferradius), sonst das entdeckte Weltobjekt unter dem Zeiger (Umriss der
  Renderer-Bounds, kleinstes gewinnt). Rahmen ziehen (ab 6 px, weißer Rand ohne Füllung) wählt alle Figuren
  darin, Menschen vor Tieren. Fenster links mit Porträt (eigene Kamera, 256×320), Name, Alter (nach
  Modell vergeben), Altersklasse und Geschlecht, Verfassung (Hunger −0,4, Durst −0,3, Alter −0,1) mit
  Balken, Tätigkeit; Objekte zeigen Art, Jahreszeiten-Gestalt, Maße und „Sammelziel: …“. Bei mehreren
  Gewählten ein Raster kleiner Porträtkacheln (eine Kachel je Frame gerendert), Klick auf eine Kachel
  macht sie zum Hauptporträt. Gelber Bodenring (kein gefüllter Kreis) markiert Gewählte. Namensschilder
  liegen auf der Ebene „Namensschilder“, die Porträt- und Kartenkameras weglassen. Escape oder Klick ins
  Leere hebt die Auswahl auf.

Tiere (49): fünf Rentiere, drei Wildpferde, zwei Hirsche, zwei Wildschweine, Mammut mit Kalb, zwei Wölfe,
vier Hasen, drei Gänse, ein Hund, sieben Enten, dreizehn Fische, zwei Biber, zwei Otter und ein kreisender
Steinadler. Menschen (12) mit Rollen: zwei Beerensammlerinnen mit Korb (Frau_01), Pilzsammlerin (Alt_W),
Nüsse sammelndes Kind (Kind_M), Feuerstein- und Ockersucherin an den Felsen (Teen_W), Wasserträgerin vom
Fluss (Frau_02, Knien am Ufer), Holzsammler mit Faustkeil (Mann_01, zu den nächsten Bäumen beim Holzstapel),
Fischer mit Harpune am See (Teen_M), Jäger mit Speer zu den Herden (Mann_02, Clip Jagen; Fleisch, Fell,
Knochen), Handwerker am Feuer (Alt_M), ein spielendes Kind und ein Kleinkind. Die Kamera „Kamera“ blickt
schräg auf das Lager.

**Große Welt (4×):** **Landschaft → Sammel-Testszene groß (4×) erzeugen (neu)** baut `Sammeltest_Gross.unity`
mit `Build(2f)`: doppelte Kantenlänge (160 m × 160 m, Raster 321 × 321, rund 207 000 Dreiecke), vierfache
Fläche. Der Faktor `S` streckt Inselrand, See (mit S^0,75), Fluss, Hügel, Wälder, Herdenplätze, Felsen,
Strand, Wolkenfeld, Meer und Himmelskuppel; `Anz()` vervierfacht die Mengen, `Flaeche()` streckt die
Streuflächen. Lager und Beerenfelder bleiben beim Feuer, Holz wird an den nächsten Bäumen geholt, Jagd-,
Wasser- und Fischplätze rücken mit. Dazu kommen vier Außenhügel, ein Süd- und ein Westwald sowie weitere
Herden (Rentiere, Hirsche, Wildpferde, Wildschweine, Mammuts, ein zweites Wolfsrudel, Hasen, Gänse): 3280
Weltobjekte, 83 Tiere. Die Wege der Holer sind entsprechend länger.
