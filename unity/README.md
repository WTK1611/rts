# Jäger und Sammler – Unity-Client (Voxel-Low-Poly)

Ein neuer, plattformübergreifender Client für das Browser-RTS in diesem Repo. Er nutzt dieselbe
Welt wie Server und Phaser-Client: Die Weltgenerierung (`shared/worldgen.ts`) ist exakt nach C#
portiert. Seed 81 ergibt also überall dieselben Biome, Flüsse, Bäume und Vulkane. Alles, was man
sieht, ist aus Voxeln gebaut: Gelände, Pflanzen, Steine, Landmarken, das Lager, Tiere und Menschen.

![Sommer am Lager](Docs/voxel-sommer.jpg)

| Herbst | Winter | Nacht |
|---|---|---|
| ![Herbst](Docs/voxel-herbst.jpg) | ![Winter](Docs/voxel-winter.jpg) | ![Nacht](Docs/voxel-nacht.jpg) |

![Modell-Galerie: Stamm und Tiere](Docs/voxel-galerie.jpg)

Die Bilder stammen aus der Browser-Vorschau in `Tools/VoxelPreview`. Sie rendert genau die Meshes,
die der C#-Kern auch in Unity erzeugt, mit nachgebautem Licht. In Unity sieht es durch URP
(SSAO, Farbkorrektur, weichere Schatten) etwas satter aus.

## Öffnen

1. **Unity 6000.6.12f1** oder neuer installieren (Unity Hub). Das Projekt nutzt URP 17, das
   Input System und uGUI; die Pakete lädt Unity beim ersten Öffnen selbst.
2. In Unity Hub **Add → Add project from disk** und den Ordner `unity/` wählen.
3. Beim ersten Öffnen legt das Projekt automatisch Materialien, Palettentexturen und die Szenen
   `Welt` und `Galerie` an und öffnet `Welt`. Danach **Play** drücken.

Falls die automatische Einrichtung nicht lief: Menü **Jäger & Sammler → Demo-Szene erstellen (alles neu)**.

Menü **Jäger & Sammler**:

| Eintrag | Wirkung |
|---|---|
| Demo-Szene erstellen (alles neu) | Materialien, Paletten, Szenen und Build-Einstellungen neu anlegen |
| Welt öffnen | Spielszene mit Stamm, Lager, Tieren, Tag und Nacht |
| Modell-Galerie öffnen | alle Modelle nebeneinander, Tiere und Menschen animiert |
| Voxel-Modelle nach MagicaVoxel exportieren | schreibt jedes Modell als `.vox` nach `unity/VoxModels/` |
| Vox-Modelle importieren | übernimmt geänderte `.vox` aus `VoxModels/` ins Spiel |

## Bedienung (Szene „Welt“)

| Eingabe | Aktion |
|---|---|
| Linksklick auf Figur | Stammesmitglied auswählen (Tab: alle) |
| Linksklick auf Baum, Busch, Stein, Pilz, Kraut, Kaktus | Auswahl geht sammeln, der Vorrat steigt |
| Linksklick auf Boden | Auswahl läuft in Formation dorthin |
| WASD / Pfeiltasten, rechte oder mittlere Maustaste ziehen | Kamera verschieben |
| Mausrad, + / − | zoomen |
| Q / E | Kamera in 45°-Schritten drehen |
| 1–4 | Frühling, Sommer, Herbst, Winter |
| T / N / Leertaste | Zeitraffer / Nacht / Pause |
| F | zurück zum Lager |
| H | Hilfe |
| Touch | 1 Finger verschieben, 2 Finger zoomen und drehen, Tippen = Klick |

Nachts setzt sich der Stamm ans Feuer, das Feuer wirft weiche Schatten, und der Mond übernimmt.
Am letzten Tag einer Jahreszeit blendet die Palette in die nächste über.

## Stil

- **Voxelgrößen nach Bedeutung:** Gelände 1/8 m (ein Feld = 8×8 Voxel), Bäume 1/12 m,
  kleine Pflanzen 1/16 m, Menschen 1/28 m, Tiere 1/20 bis 1/40 m. Wichtige Dinge sind
  feiner aufgelöst als die Landschaft.
- **Eine Palette für alles:** eine 16×16-Textur mit Point-Filter, wie bei MagicaVoxel. Jeder
  Voxel trägt einen Palettenindex, das Mesh zeigt per UV auf das Texel.
- **Jahreszeiten tauschen nur die Palette.** Kein Mesh wird neu gebaut: Laub färbt sich,
  Gras wird zu Schnee, Wasser zu Eis. Alpha 0 schneidet Voxel weg (kahle Bäume im Winter).
  Damit dabei keine Löcher entstehen, gehört jeder Index zu einer Cutout-Gruppe, die nie
  Flächen anderer Gruppen verdeckt.
- **Terrassen statt Rampen:** Höhen werden in Stufen gezogen; an Kanten sieht man Erd- und
  Gesteinsschichten, an Gebirgen Schneekappen, an Vulkanen Glutrisse.
- **Licht:** URP/Lit ohne Glanzlichter, Trilight-Umgebung, eine Sonne mit 4 Kaskaden, Mond
  bei Nacht, Lagerfeuer als Punktlicht mit Schatten, ACES, Bloom nur für Glut und Feuer.

## Architektur

```
Assets/JaegerUndSammler/Scripts/
  Core/      reines C#, ohne Unity – läuft auch unter .NET (Tests, Vorschau, später Server-Tools)
    WorldGen.cs        exakte Portierung von shared/worldgen.ts (Biome, Höhen, Ressourcen, Spawns)
    GameClock.cs       Tageszeiten und Jahreszeiten wie shared/protocol.ts
    VoxelPalette.cs    Palette je Jahreszeit, Emission, Cutout-Gruppen, Spielerfarben
    VoxelGrid.cs       Voxelgitter mit Formen (Box, Ellipsoid, Zylinder, Kegel, Linie) und LOD
    VoxelMesher.cs     Greedy-Mesher mit Gruppenmaske (fest / ausgeschnitten / Wasser)
    TerrainBuilder.cs  Gelände-Chunks (16×16 Felder) und Wasserflächen
    VoxelModels.cs     prozedurale Modelle: Bäume, Büsche, Steine, Landmarken, Lager, Flammen
    VoxelCreatures.cs  Menschen und Tiere aus Teilen mit Gelenken (für Animation)
    PropPlacer.cs      setzt Ressourcen mit Server-IDs (t_i_j …) und Deko je Chunk
    VoxLoader.cs       MagicaVoxel .vox lesen und schreiben
  Runtime/   Unity-Schicht
    GameBootstrap.cs   Einstieg: Welt, Lager, Stamm, Wildtiere, Klicks, Vorrat
    WorldStreamer.cs   lädt Chunks im Hintergrund-Thread um die Kamera, LOD nach Zoom und Abstand
    DayNightCycle.cs   Sonne, Mond, Umgebungslicht, Nebel, Postprocessing, Palettenwechsel
    IsoCameraRig.cs    isometrische Kamera für Maus, Tastatur und Touch
    Agents.cs          Stammesmitglieder (Sammeln, Laufen, Sitzen am Feuer) und Tiere
    VoxelFigure.cs     baut Figuren aus Teilen und animiert sie prozedural
    CampfireView.cs    Feuer, Totem in Spielerfarbe, Zelt, Holzstapel, Funken, Feuerlicht
    AmbientLife.cs     Tiere je Biom, Fische im Wasser
    HudView.cs         uGUI-Oberfläche (Vorrat, Jahreszeit, Uhrzeit, Knöpfe, Hilfe)
    VoxelMaterials.cs  die drei Materialien (fest, Cutout, Wasser) und Palettentexturen
    InputShim.cs       Eingabe für neues und altes Input System
  Editor/
    JaegerSetup.cs     Einrichtung, Menü, .vox-Export und -Import
```

Der Kern kennt Unity nicht. Deshalb laufen Weltgenerierung und Meshing in Hintergrund-Threads
(WebGL: synchron), und dieselben Dateien lassen sich unter .NET testen.

## Eigene Modelle mit MagicaVoxel

1. **Jäger & Sammler → Voxel-Modelle nach MagicaVoxel exportieren.** In `unity/VoxModels/` liegt
   dann jedes Modell als `.vox`, z. B. `TreeDeciduous_0.vox`, `Tent_0.vox`, mit der Spielpalette.
2. In MagicaVoxel bearbeiten und speichern. Mit der eingebetteten Palette bleiben die
   Jahreszeiten erhalten: Ein Blatt-Voxel wird im Herbst rot und im Winter durchsichtig.
3. **Jäger & Sammler → Vox-Modelle importieren.** Nur geänderte Dateien werden übernommen
   (`Assets/JaegerUndSammler/Vox/`), der Rest bleibt prozedural.

Bei einer fremden Palette ordnet der Import jede Farbe der nächstgelegenen Spielfarbe zu.

## Leistung

| | Vertices |
|---|---|
| Laubbaum / Nadelbaum / Busch | ca. 2.800 / 2.000 / 1.500 |
| Stein / Grasbüschel | ca. 580 / 100 |
| Mensch / Mammut | 780 / 5.300 |
| 3×3 Chunks am Spawn: Boden / Objekte / Objekte-LOD | 137k / 784k / 208k |

- Chunks werden in Hintergrund-Threads gebaut, höchstens 2 pro Frame übernommen.
- Objekte haben ein LOD mit doppelter Voxelgröße (etwa ¼ der Vertices). Es greift für alle
  Chunks ab Zoom 30 und sonst für Chunks außerhalb von 60 % des Sichtradius (`WorldStreamer.lodDistance`).
- Pro Chunk gibt es drei Renderer (Boden, Wasser, Objekte), alle mit denselben drei Materialien.
  Der SRP Batcher fasst sie zusammen.
- Für Handy und WebGL: in `Assets/Settings/Mobile_RPAsset` sind Schattenauflösung und -distanz
  kleiner. Ein weiterer Hebel ist `decoration = false` am WorldStreamer (keine Grasbüschel und Blumen).

## Werkzeuge außerhalb von Unity

Mit dem .NET 8 SDK laufen sie ohne Unity:

```bash
# Prüft Determinismus, .vox-Roundtrip, Mesh-Budgets und LOD
dotnet run --project unity/Tools/CoreTests

# Exportiert Welt (Seed 81, 5×5 Chunks) und Galerie für die Browser-Vorschau
cd unity/Tools/VoxelPreview
dotnet run -- 81 world 2 web/world.bin
dotnet run -- 81 gallery 0 web/gallery.bin
npx http-server web   # oder: python3 -m http.server -d web
```

Die Vorschau lädt three.js vom CDN und bildet Palette, Cutout, Wasser, Sonne, Mond, Feuer,
Nebel, ACES und Bloom nach. Beim Spiegeln von Unitys linkshändigem in das rechtshändige
Koordinatensystem werden z und die Dreiecks-Reihenfolge umgedreht.

Die Parität der Weltgenerierung mit `shared/worldgen.ts` wurde für die Seeds 81, 1, 123456,
−987654 und 2147480000 Feld für Feld geprüft (18.615 Werte, 0 Abweichungen).

## Wie es weitergeht

1. **Netzwerk:** Anbindung an den bestehenden Node-WebSocket-Server (`server/`). Auf Desktop und
   Mobil mit `System.Net.WebSockets`, in WebGL über eine kleine `.jslib`. Dann kommen Einheiten,
   Ressourcen und abgebaute Bäume vom Server; `WorldStreamer.RemoveResource(id, i, j)` nimmt
   dessen IDs schon an.
2. **Nebel des Krieges:** Sichtkreise als Textur, die im Shader entsättigt und abdunkelt.
3. **Mehr Animation:** Werfen, Tragen und Jagen; Tierherden mit Flucht vor dem Stamm.
4. **Eigene Shader-Details:** Wind in Laub und Gras, Wellen am Ufer und Glutpulsieren im Vertex-Shader.
5. **Bauen:** Zelte aus Fellen, wachsendes Totem, Lagerplätze; die Voxel-Modelle dafür sind angelegt.
