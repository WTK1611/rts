# Neue Grafik: „Lebendiges Diorama“

Konzept und Prototyp, wie *Stämme: Jäger und Sammler* grafisch neu gedacht
werden kann, ohne die Spielidee, den Server oder das Netzwerkprotokoll
anzufassen.

![Vorher / Nachher](grafik-neu/00-vorher-nachher.jpg)

**Prototyp starten:** `npm run dev` → <http://localhost:5173/proto3d.html>
(kein Server nötig, die Welt kommt direkt aus `shared/worldgen.ts`).
URL-Parameter: `?seed=81&season=winter&hour=22&fog=0&zoom=0.5&ui=0&spawn=3`.

> **Nachtrag: Unity-Client im Voxel-Low-Poly-Stil.** Die Umsetzung geht jetzt in
> Unity weiter, plattformübergreifend für Desktop, Mobil und WebGL. Die ganze Welt,
> auch Tiere und Menschen, ist dort aus Voxeln gebaut. Die Weltgenerierung ist
> exakt nach C# portiert, der Seed ergibt also dieselbe Welt wie auf dem Server.
> Alles dazu steht in [`unity/README.md`](../unity/README.md).
>
> ![Voxel-Welt im Herbst](../unity/Docs/voxel-herbst.jpg)

---

## 1. Kurzfassung

- Die Spielidee ist stark und eigenständig: eine dauerhaft laufende
  Steinzeitwelt, ein kleiner Stamm statt einer Armee, Jahreszeiten, Hunger,
  Katastrophen, soziale Regeln. Das gibt es so kaum woanders.
- Grafisch ist das Spiel aber schwächer als seine eigenen Bilder: Lobby- und
  Ereigniskarten zeigen warme Low-Poly-Dioramen, im Spiel selbst sieht man
  flache Rauten, Ellipsen und Kreise.
- **Vorschlag:** Der Welt-Renderer wird von Phaser-2D-Primitiven auf
  **Three.js mit orthografischer Iso-Kamera** umgestellt. Der Stil folgt dem
  Diorama der Karten-Art: terrassiertes Low-Poly-Gelände mit sichtbaren
  Erdschollen, echtes Licht und echte Schatten, Lagerfeuer als echte
  Lichtquelle in der Nacht, Jahreszeiten, die man sieht.
- Server, Simulation, Protokoll und Worldgen **bleiben unverändert**. Der
  Prototyp rendert bereits dieselbe Welt (gleicher Seed, gleiche Bäume, gleiche
  Flüsse) wie der Multiplayer-Server.

## 2. Ist-Analyse

| Bereich | Heute | Problem |
|---|---|---|
| Gelände | 2D-Rauten (64×32), Höhe nur als Versatz + Slope-Shading | Wirkt flach, Biome unterscheiden sich fast nur über den Grünton |
| Objekte | Bäume, Büsche und Tiere aus Ellipsen und Polygonen (`Tree.ts`, `Animal.ts` …) | Kaum lesbar, kein Volumen, kein Schattenwurf |
| Einheiten | Ellipsen-Körper mit Kopfkreis | Austauschbar, wenig Identität für den Stamm |
| Licht | Tag/Nacht als Overlay-Tint mit „Radierern“ für Feuer und Vulkane (`eraseFireGlows`, `nightEraser`) | Aufwendig, und das Feuer leuchtet nichts wirklich an |
| Jahreszeiten | Farbwechsel einzelner Objekte, Winter als eigener Tile-Pfad (`drawWinterTile`) | Doppelter Zeichencode, die Saison ist nur schwach spürbar |
| Nebel des Krieges | Abgedunkelte Vierecke über den Tiles | Harte Kanten |
| Code | `GameScene.ts` mit ~5.100 Zeilen mischt Rendering, Input, HUD und Netzwerk | Grafiktausch ohne vorherigen Schnitt kaum möglich |

Was **gut** ist und bleiben soll: das HTML-HUD (Ressourcenleiste,
Stammesbanner, Toasts, Hilfe-Karten), die Ereigniskarten-Illustrationen, die
deterministische Worldgen und das autoritative Server-Modell.

## 3. Zielbild und Art-Bible

**Leitidee:** Jeder Ausschnitt der Welt sieht aus wie ein handgebautes
Diorama auf dem Tisch, und zwar das aus dem Lobby-Bild, nur lebendig.

| Element | Regel |
|---|---|
| **Formen** | Low-Poly, Flat-Shading, wenige Facetten. Keine Texturen und keine Outlines: Farbe kommt aus Vertex- und Instanzfarben. |
| **Gelände** | Jede Kachel ist ein Block auf einer Terrassenstufe (0,2 Einheiten). Stufen zeigen eine Grasnarbe oben und Erde unten. Am Kartenrand liegt ein Erdschnitt wie ein Tortenstück. |
| **Palette** | Warm und gesättigt: Wiese `#86b94a`, Wald `#4f8b38`, Savanne `#c4b25c`, Wüste `#e6cc8e`, Fels `#9c968c`, Wasser von türkis `#55c9c2` (flach) bis blau `#1d6a96` (tief), Sandrand `#e8d49a` (siehe `src/proto3d/palette.ts`). |
| **Figuren** | Etwa halb so hoch wie ein Baum, große Köpfe, Fellkleidung. Die **Spielerfarbe sitzt als Gürtel, Totem-Banner und Bodenring**, nicht als ganzer Körper. Der Häuptling trägt ein Federband statt einer Krone. |
| **Tiere** | Leicht überzeichnet groß (Mammut ≈ 2 Kacheln), damit man sie aus der Distanz erkennt und die Jagd ein Ereignis ist. |
| **Licht** | Sonnenbogen von Ost nach West mit warmen Morgen- und Abendfarben. Nachts kommt kühles Mondlicht von oben, das **Lagerfeuer ist ein echtes Punktlicht mit Schattenwurf**. Nacht heißt: Der Stamm rückt ans Feuer. |
| **Jahreszeiten** | Frühling hellgrün mit Blüten, Sommer satt mit Beeren und Pilzen, Herbst rot-gold, Winter mit Schnee, kahlen Laubbäumen, bereiften Nadelbäumen und Eis auf dem Wasser. |
| **Nebel des Krieges** | Weiche Sichtkreise. Erkundetes bleibt als entsättigte „Erinnerung“ sichtbar, Unbekanntes ist fast schwarz. |
| **Kamera** | Orthografisch, 38° Neigung, 45° Azimut (wie die heutige Iso-Ansicht). **Neu: In 90°-Schritten drehbar (Q/E)**, damit nichts dauerhaft hinter Felsen versteckt bleibt. |
| **UI** | Bleibt HTML. Stil: dunkles Leder und Holz (`rgba(22,16,10,.7)`), Akzent Bernstein `#e7a64a`, Namen als Pillen mit Farbpunkt. |

### Bilder aus dem Prototyp

| | |
|---|---|
| ![Sommer mit Nebel](grafik-neu/01-sommer-nebel.jpg) Sommer, Nebel des Krieges | ![Diorama](grafik-neu/02-diorama.jpg) Ganzer Ausschnitt (93×93 Kacheln) als Diorama |
| ![Herbst](grafik-neu/03-herbst.jpg) Herbst, Nachmittagslicht | ![Winter](grafik-neu/04-winter.jpg) Winter: Schnee, Eis, kahle Bäume |
| ![Frühling](grafik-neu/05-fruehling.jpg) Frühling, Morgen | ![Nacht](grafik-neu/06-nacht.jpg) Nacht: Der Stamm am Lagerfeuer |
| ![Gedreht](grafik-neu/07-gedreht.jpg) Kamera um 90° gedreht | |

## 4. Technikentscheidung

**Three.js** (WebGL, orthografische Kamera) als Welt-Renderer, HTML für HUD
und Labels.

| Option | Bewertung |
|---|---|
| Phaser behalten, nur neue Sprites | Am günstigsten, aber ohne echtes Licht, Schatten, Saisonwechsel und Kameradrehung. Vorgerenderte Sprites bräuchten 4 Blickrichtungen × 4 Jahreszeiten × Animationen: eine Asset-Explosion. |
| **Three.js (empfohlen)** | Gleiche Sprache und gleiches Bundle-System (TS + Vite). `shared/worldgen.ts` wird direkt importiert. Licht, Schatten, Instancing und Shader gibt es von Haus aus. Der Prototyp-Build (Three.js + Worldgen) ist ~140 KB gzip groß. |
| Babylon.js | Ebenfalls geeignet, aber schwerer. Für diesen Stil bringt es keinen Vorteil. |
| Unity / Godot (WebGL-Export) | Große Downloads, langsamer Start auf dem Handy, die TS-Worldgen müsste portiert werden, und die PWA-Integration ist schlechter. **Nachtrag:** Für native Apps und bessere Grafik fiel die Wahl doch auf Unity. Die Portierung der Worldgen ist erledigt und geprüft (siehe [`unity/README.md`](../unity/README.md)). |

Wichtig: Die Welt bleibt **eine Funktion des Seeds**. Client und Server
rechnen weiter getrennt, über das Netz gehen nur Mutationen. Der neue Renderer
ist ein reiner Austausch auf der Client-Seite.

## 5. Architektur

```
 net.ts ──► ClientState (Einheiten, Tiere, Ressourcen, Mutationen, Zeit)
                │
       ┌────────┴─────────┐
       ▼                  ▼
  WorldRenderer        HUD (HTML, bleibt)
  ├─ TerrainChunks     ← worldgen + tileOverrides (crack/flood/ice/lava/ash)
  ├─ PropInstances     ← worldgen + removed/respawn/treeGrowth
  ├─ Units/Animals     ← state snapshots (interpoliert)
  ├─ Lighting          ← dayPhase, season, campfires, volcanoes
  ├─ FogOfWar          ← eigene Sichtquellen
  └─ Fx                ← catastropheEvents, footprints, floating text
       ▲
  Input (Raycast-Picking, Touch, WASD, Q/E) ──► Kommandos an net.ts
```

1. **Schnitt zuerst:** `GameScene.ts` wird in `ClientState`, `Input`, `Hud`
   und `WorldRenderer` zerlegt. Der Phaser-Renderer wird zur ersten
   Implementierung von `WorldRenderer`. So bleibt das Spiel während des Umbaus
   jederzeit spielbar.
2. **Chunks:** Wie heute 16×16 Kacheln. Pro Chunk gibt es ein Gelände-Mesh
   (Vertex-Farben) und Instanz-Puffer für Bäume, Steine usw. Nicht sichtbare
   Chunks werden entladen.
3. **Mutationen ohne Neubau:** Ein abgebautes Objekt bekommt die
   Instanz-Matrix `scale=0`, ein Respawn stellt sie wieder her, die 4
   Wachstumsstadien eines Baums werden zur Instanz-Skalierung. Tile-Overrides
   (Riss, Flut, Eis, Lava, Asche) bauen nur den betroffenen Chunk neu.
4. **Nebel des Krieges** ist ein Shader-Patch für alle Materialien
   (`src/proto3d/fogOfWar.ts`): Sichtkreise als Uniform-Array, die erkundete
   Fläche als `DataTexture`. Es gibt keine zusätzlichen Overlay-Geometrien mehr.
5. **Picking:** Ein Raycast auf das Gelände-Mesh ersetzt `screenToGrid`. Für
   Einheiten und Tiere gibt es einfache Bounding-Spheres.

### Abbildung alt → neu

| Heute (Phaser) | Neu (Three.js) |
|---|---|
| `Tree.ts` (Laub/Nadel, 4 Stadien, Saisonfarben) | 2 InstancedMeshes (Stamm + Krone), Stadium = Skalierung, Saison = Instanzfarbe |
| `Bush.ts`, `Mushroom.ts`, `Kreuter.ts`, `Cactus.ts`, `Stone.ts` | je ein InstancedMesh pro Chunk |
| `Sequoia.ts`, `Volcano.ts`, `Artifact.ts` | Einzelmodelle; Vulkan mit Punktlicht, Artefakte mit pulsierendem Goldring |
| `Unit.ts` (Ellipsen, Haare nach Alter, Fell-Umhang) | Low-Poly-Figur: Haarfarbe nach Alter (grau/weiß), Kinder kleiner, Fell als Umhang-Mesh, Waffe in der Hand |
| `Animal.ts` (8 Arten) | Low-Poly-Modelle mit Bein-Animation; Raubtiere bei Nacht mit leuchtenden Augen |
| `Campfire.ts` + Night-Eraser | Punktlicht mit Schatten, Flammen-Cones, Funken-Partikel |
| Fußspuren (Graphics) | Instanzierte Decal-Quads, die per Alpha ausbleichen |
| Katastrophen-FX | Beben: Kamera-Shake + Risse; Flut: steigende Wasser-Instanzen; Meteor: Vorwarn-Ring + Krater; Waldbrand: Feuer-Partikel pro Baum; Sturm: wandernde Wolkenschatten + Regen |
| Minimap (Canvas) | Bleibt; der Diorama-Blick von oben ist zusätzlich als Lobby-Hintergrund nutzbar |

## 6. Performance-Budget

Gemessen im Prototyp (93×93 = 8.649 Kacheln, alles sichtbar, inkl.
Schattenpass): **~150–180 Draw Calls, ~330 k Dreiecke**.

| Ziel | Desktop | Handy |
|---|---|---|
| Draw Calls | < 250 | < 120 (Chunk-Culling, Gras aus bei weitem Zoom) |
| Dreiecke | < 600 k | < 250 k |
| Schatten | 4096², PCF Soft | 2048², nur Sonne, Feuer ohne Schatten |
| Pixel Ratio | ≤ 2 | ≤ 1,5 |
| Ziel-FPS | 60 | 30–60 |

Ein Qualitätsregler im Info-Panel (wie heute die Perf-Anzeige) schaltet
Schatten, Gras und Pixel Ratio stufenweise.

## 7. Fahrplan

| Phase | Inhalt | Ergebnis |
|---|---|---|
| **0 ✓** | Prototyp `proto3d.html`: Gelände, Vegetation, Stamm, Tiere, Licht, Jahreszeiten, Nebel | Stil ist abgesichert |
| 1 | `GameScene` zerlegen (`ClientState` / `Input` / `Hud` / `WorldRenderer`), Phaser als erste Implementierung | Spiel unverändert, aber umbaubar |
| 2 | `ThreeWorldRenderer` hinter `?renderer=3d`: Terrain-Chunks + Instanzen aus Worldgen, Mutationen | Welt im echten Spiel in 3D |
| 3 | Einheiten und Tiere aus Server-Snapshots (Interpolation), Raycast-Picking, Touch | Spielbar in 3D |
| 4 | Tag/Nacht aus `dayPhase`, Saison, Lagerfeuer, Vulkane, Nebel des Krieges | Atmosphäre komplett |
| 5 | Katastrophen-FX, Fußspuren, Floating-Text, Wetter | Feature-Parität |
| 6 | Feinschliff: bessere Modelle (glTF austauschbar, gleiche Schnittstelle), Sound, Qualitätsstufen | Release-Kandidat |
| 7 | 3D als Standard, Phaser-Code entfernen | Abschluss |

## 8. Was die neue Grafik spielerisch möglich macht

Diese Punkte schließen an die Lücken aus `docs/GAMEPLAY.md` („Was es (noch)
nicht gibt“) an:

- **Höhe wird spielrelevant:** Von Felsplateaus aus sieht man weiter (größerer
  Sichtradius), und Klippen sind echte Barrieren. Das ist jetzt auch sichtbar.
- **Felle bekommen einen Zweck:** Ein Zelt oder Windschutz am Lagerfeuer
  verbraucht Felle und verringert den Winter-Stoffwechsel. Es ist das erste
  „Gebäude“ und im Diorama gut darstellbar.
- **Totem als Stammes-Identität:** Es wächst mit Stammesgröße und Artefakt-Funden
  und dient als Heimat- und Sammelpunkt.
- **Nacht als Spannungsphase:** Weil das Feuer wirklich leuchtet, werden
  Raubtier-Augen am Rand des Lichtkreises zum spielbaren Signal.
- **Kamera drehen** macht versteckte Artefakte hinter Felsen zu kleinen
  Entdeckungen.

## 9. Risiken

| Risiko | Gegenmaßnahme |
|---|---|
| Ältere Handys (WebGL-Leistung) | Qualitätsstufen, Chunk-Culling, notfalls Phaser-Renderer als Fallback (dank Schnittstelle aus Phase 1) |
| Großer Umbau von `GameScene.ts` | Phase 1 als reiner Refactor ohne sichtbare Änderung, danach Feature für Feature hinter dem Flag |
| Picking an Terrassenkanten ungenau | Raycast gegen das Gelände, dann auf das Kachelzentrum runden; Toleranzradius für Tiere und Einheiten |
| Stil-Drift bei neuen Objekten | Art-Bible (Abschnitt 3) und `palette.ts` als einzige Farbquelle |

## Dateien des Prototyps

| Datei | Inhalt |
|---|---|
| `proto3d.html` | Seite, Steuerpanel, Labels |
| `src/proto3d/main.ts` | Renderer, Kamera, Licht/Tag-Nacht, Input, Loop |
| `src/proto3d/terrain.ts` | Region aus Worldgen, terrassiertes Gelände, Wasser |
| `src/proto3d/props.ts` | Vegetation, Steine, Vulkane, Artefakte (Instancing) |
| `src/proto3d/figures.ts` | Stamm, Lagerfeuer und Totem, Tiere |
| `src/proto3d/fogOfWar.ts` | Shader-Patch für den Nebel des Krieges |
| `src/proto3d/palette.ts` | Farbpalette der Art-Bible |
