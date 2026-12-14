# Werkzeuge (Blender-Skripte, Sync, Unity-Menü)

Alle Modelle entstehen aus Python-Skripten in `unity/Tools/Blender/` mit Blender als Python-Modul (`bpy`, Blender 5.3) oder in der Blender-App über `blender_run.py`. Die Ergebnisse (FBX, OBJ/MTL, `.blend`, `.farben.json`) liegen unter `unity/Assets/Landschaft/<Gruppe>/`, Vorschaubilder unter `unity/Docs/Modelle/`. Das Unity-Projekt ist `unity/` selbst; Editor-Skripte unter `unity/Assets/Landschaft/Editor/` bauen daraus Katalog und Szenen. Quelle: `unity/Docs/Modelle/README.md` und die Skriptköpfe.

## Blender-Skripte

Gemeinsame Bausteine in `lowpoly.py`: Materialien aus sRGB-Farbe (`make_material`, Roughness 0,9), Export mit sRGB-Farben und Vertex-Farben, Vorschau-Render mit Cycles, `default_args()` mit den Standardoptionen `--out <Assets/Landschaft/<Gruppe>>`, `--seed N` (Standard 1), `--render`, `--render-dir <Docs/Modelle>`.

| Skript | Erzeugt | Ziel-Ordner | Besonderheiten |
|---|---|---|---|
| `nadelbaum.py` | Nadelbaum_01 (vier Jahreszeiten) | `Baeume/` | `--seed 2` / `3` → Nadelbaum_02 / _03 |
| `laubbaum.py` | Laubbaum_01 | `Baeume/` | Winter als zweites Mesh; Seeds 2, 3 für Varianten |
| `mammutbaum.py` | Mammutbaum_01 | `Baeume/` | |
| `busch.py` | Busch_01, Beerenstrauch_01, Beerenstrauch_02 | `Pflanzen/` | ein Lauf erzeugt alle drei (`SHAPE` je Modell) |
| `kleinpflanzen.py` | Pilze_01–03, Gras_01–02, Kraut_01 | `Pflanzen/` | ein Lauf erzeugt alle sechs; Pilze ohne Jahreszeit |
| `pflanzen2.py` | Trockengras_01, Schilf_01, Kaktus_01/02, Farn_01, Seerosen_01 | `Pflanzen/` | Kakteen ohne Jahreszeiten |
| `totholz.py` | Baumstumpf_01/02, Totholz_01/02, Totbaum_01 | `Totholz/` | Winter zweites Mesh |
| `steine.py` | Kiesel_01, Stein_01–03, Feuerstein_01, Fels_01/02, Felsplateau_01, Vulkan_01 | `Steine/` | |
| `wasser.py` | Wasserflaeche_01/04, Wasserfall_01, Fisch_01–03 (mit Skelett), Eiszapfen_01, Geysir_01, Geysir_Fontaene_01 | `Wasser/` | |
| `lager.py` | Flammen, Lagerfeuer, Totem_01–03, Zelt, Windschirm, Holzstapel, Trockengestell, Kochgrube, Vorratsgrube, Einbaum, Mammutknochenhütte, Grubenhaus, Langhaus, Höhleneingang, Abri | `Lager/` | `--only Trockengestell_01,Vorratsgrube_01` baut nur diese (genaue Namen, alle Jahreszeiten); Trockengestell leer, Vorratsgrube offen ([[Lager]]); Material `Spielerfarbe` zum Ersetzen pro Spieler |
| `gegenstaende.py` | Werkzeuge, Waffen, Rohstoffe und Speicherteile (Korb_Leer, Fuellung_Beeren/Pilze, Knochen, Kraeuterbuendel, Fell_Haut, Fleischstreifen) | `Gegenstaende/` | ohne Jahreszeiten; `--only Name1,Name2` (genaue Namen) |
| `heilig.py` | Steinkreis, Monolith, Stonehenge, Opferstein, Heiliges Feuer, Höhlenmalerei, Hünengrab, Menhirreihe | `Heilig/` | |
| `bodenplatten.py` | Boden_<Art>_<Jahreszeit> für Gras, Erde, Sand, Stein, Kies, Wasser, Moos, Eis, Tundra, Steppe, Regenwald | `Boden/` | Aufruf: `Blender -b --python blender_run.py -- bodenplatten.py [--out DIR] [--seed N] [--only Eis,Tundra] [--render]`; `--only` baut nur die genannten Arten |
| `menschen.py` | 15 Figuren (`FIGURES`: Kleinkind_M/W, Kind_M/W, Teen_M/W, Mann_01, Frau_01, Mann_02, Frau_02, Mann_03, Frau_03, Alt_M, Alt_W, dazu Baby_01; Höhen aus `hoehe(alter, geschlecht)`, siehe [[Menschen]]; `--only` nimmt eine Liste mit Kommas) mit Skelett und 11 Clips, Steckteile, `Menschen_Jahreszeiten.farben.json` | `Menschen/` | `--only <Figur>`, `--render`, `--render-only` |
| `tiere.py` | 18 Vierbeiner (`QUADS`) und 3 Vögel (`BIRDS`) mit Skelett und Clips, `Tiere_Jahreszeiten.farben.json` (Winterfell) | `Tiere/` | `--only <Tier>`, `--render`, `--render-only` |
| `szene_vorschau.py` | Vorschau der Schauszene ohne Unity: importiert alle FBX, stellt sie wie `LandschaftSzene.cs` auf, rendert `Szene_Landschaft.png` und `Szene_Landschaft_<Gruppe>.png` | `Docs/Modelle/` | `--gruppe Baeume`, `--samples 32` |
| `vier_seiten.py` | Modellblatt einer Figur oder eines Tieres: viermal nebeneinander (vorn, links, hinten, rechts), Ruhepose „Stehen“, leere Hände → `Docs/Modelle/<Name>_vier_seiten.png` | `Docs/Modelle/` | `python3 vier_seiten.py Frau_01 [--samples 64] [--out-dir …]`, `python3 vier_seiten.py Hirsch`; Menschen aus `menschen.FIGURES`, Tiere aus `tiere.QUADS`/`BIRDS`; Winkel 0°, −90°, 180°, 90°; fremde Modelle mit `--datei <glb/fbx/obj> [--hoehe 0.68]` (z. B. Meshy) |
| `meshy_binden.py` | Bindet ein Meshy-Modell (GLB, eine Textur, A-Pose) an das Spielskelett: auf Spielhöhe skalieren, Nähte schließen, Arme mit einem Hilfsskelett aus der A-Pose bis 5° an den Körper drehen, Spielskelett (Namen wie `menschen.build_armature`) an die Gelenke aus `MASSE` legen, automatische Gewichte, Clips aus `menschen.add_clips`, FBX-Export; Textur auf 1024 px als `<Name>_textur.png` neben die FBX | `Menschen/` | `Blender -b --python blender_run.py -- meshy_binden.py ../Meshy/bild1/Mann_01_meshy.glb --name Mann_01 [--textur 1024] [--probe]`; Gelenke je Figur als Anteile der Höhe in `MASSE` |
| `meshy_binden.py`: Gelenke messen | `messe(ob, H, d)` findet Schulter, Ellbogen, Handgelenk, Handende, Hals, Kopf, Hüfte und Beinabstand selbst: waagrechte Schnitte durch das Netz (jedes Dreieck mit der Ebene geschnitten, zu x-Abschnitten vereinigt), der Rumpf ist der Abschnitt um x = 0, die Arme die äußeren; eine Ausgleichsgerade durch die Armschnitte gibt Schulter, Ellbogen (47 % der Armlänge) und Handgelenk; Hals ist die schmalste Stelle im Kopf-Fenster der Altersklasse. Werte in `MASSE` (von Hand, Mann_01 und Frau_01) gehen vor. `--messen` gibt nur die Messung aus. `--figur <Altersklasse> <m/w>` legt die Spielhöhe fest (`menschen.hoehe()`) |
| `meshy_binden.py --baby` | Baby im Bündel (Meshy): Höhe 0,22, Skelett Root/Hips/Head wie `Baby_01`, Hals an der schmalsten Stelle zwischen 40 und 72 % der Höhe, weiche Gewichte (6 % der Höhe) zwischen Hips und Head, Clips aus `menschen.baby_clips()`, Textur 512 px |
| `Tools/Meshy/ansichten.py` | Schneidet ein Modellblatt mit vier Ansichten (ElevenLabs, 1280 × 720) in `<Name>_vorn/links/hinten/rechts.png` (je 768²): Trennspalten sind die leersten Spalten nahe ¼, ½ und ¾ der Breite (gemessen über die oberen 85 % der Figur, damit Bodenschatten nicht stören), Hintergrund aus dem Eckmedian |
| `scripts/wiki-bilder.py` | Schreibt die Wiki-Seite [[Bilder]] mit allen erzeugten Bildern; `wiki-bauen.py` ruft es zuerst auf |
| `meshy_tiere_binden.py` | Bindet ein Meshy-Tier (GLB) an das Vierbeiner-Skelett aus `tiere.py`: baut das Tier der Art, misst Fußpunkte (untere 6 % der Ecken), Schnauze und Schwanzende, ersetzt das Netz, skaliert so, dass der Rücken in der Rumpfmitte (`ruecken()`, 97 % der Höhe nahe der Wirbelsäule) der realen Schulterhöhe `SCHULTER` entspricht, verschiebt die Knochen stückweise linear (Füße auf Füße, vor den Vorderbeinen bis zur Schnauze, hinter den Hinterbeinen bis zum Schwanz), automatische Gewichte mit Rückfall auf Knochenabstand (`naechste_knochen()`), Clips aus `tiere.add_clips`, Textur 1024 px (Hase, Biber, Otter 512) | `Tiere/<Art>_M/_W.fbx` + `.blend` + `_textur.png` | `Blender -b --python blender_run.py -- meshy_tiere_binden.py ../Meshy/tiere/modelle/Hirsch_M.glb [--bild <png>] [--probe <png>]`; `--bild` rendert danach die sechs Clips |
| `Tools/Meshy/ansichten_raster.py` | Zerlegt ein 2×2-Modellblatt (Tiere: vorn, links, hinten, rechts) in vier quadratische Ansichten (768²): Trennlinien an der leersten Fuge (oben/unten zwischen 30 und 70 % der Höhe, links/rechts je Reihe zwischen 20 und 65 % der Breite), Hintergrund aus dem Eckmedian, alle vier im selben Maßstab (größter Kasten × 1,1), Füße 5 % über dem Rand | `Meshy/tiere/ansichten/` | `python3 ansichten_raster.py <bild> <Name> <ziel>` |
| `meshy_zelte.py` | Macht aus den drei Meshy-Zelten (GLB ohne Textur) Lagermodelle: Bodenplatte weg, Eingang per Strahl finden und nach −Y drehen, Farben je Fläche aus der Ansichtstafel (Ansicht nach Normale, verdeckte per BVH-Strahl), Nachbarn angleichen, 10 Töne als Materialien, vier Jahreszeiten (Winter: Schnee auf Flächen nach oben), Baustufen `Bau_<Name>_1–3` (Gerüst im Skript gebaut, dazu die Hülle bis 40 / 75 %) | `Lager/Zelt_<Art>_<Jz>.fbx`, `Lager/Bau_Zelt_<Art>_<n>.fbx`, `<Name>.zelt.json` | `Blender -b --python blender_run.py -- meshy_zelte.py [--only Zelt_Mammut] [--out <ordner>]` |
| `meshy_baeume.py` | Meshy-Bäume (GLB ohne Textur) zu Spielbäumen: Normalen nach außen, Bodenplatte und lose Teile weg, Stammfuß auf 0, Höhe je Baum; Farben aus der Ansichtstafel (`meshy_zelte.faerbe`), Laub und Holz getrennt verdichtet, graue Glanzflecken im Laub werden Laub, Nadeln kräftig grün (`nadelgruen`), Sommerlaub hell (`sattgruen`); vier Jahreszeiten (Laub umfärben, Herbst je Büschel, Winter kahles Modell oder Schnee) | `Baeume_Meshy/<Name>_<Jz>.fbx` (gleiche Namen wie `Baeume/`), `<Name>.baum.json` | `Blender -b --python blender_run.py -- meshy_baeume.py [--only Laubbaum_01]` |
| `Tools/Meshy/tiere/meshy_tiere.py`, `meshy_tiere_warten.py` | Startet „Multi-Image to 3D“ für die gewählten Tiere (meshy-7.1, Textur meshy-7, Dreiecke, 7 000 Flächen, kleine Tiere 4 000; Texturvorgabe „Low-poly faceted stone age animal …“); merkt jeden Auftrag in `meshy_tiere.json` und startet keinen Namen zweimal. Das zweite Skript fragt alle 30 s nach und lädt fertige GLB nach `modelle/` | `Meshy/tiere/modelle/` | `python3 -I meshy_tiere.py`, `python3 -I meshy_tiere_warten.py` (Schlüssel aus der Claude-Konfiguration) |
| `meshy_posen.py` | Posenblatt einer gebundenen Figur: jeder Clip bei einem kennzeichnenden Frame, mit Speer, Keule oder Korb | `Docs/Modelle/<Name>_posen.png` | `Blender -b --python blender_run.py -- meshy_posen.py Menschen/Mann_01.blend Mann_01_meshy` |
| `blender_run.py` | Starter für alle Skripte in der Blender-App, wenn `bpy` nicht als Modul installiert ist: `Blender -b --python blender_run.py -- menschen.py --only Frau_01`; alles nach `--` wird `sys.argv` des Skripts | – | |

Vorhandene Modellblätter: `Mann_01_meshy_vier_seiten.jpg` (aktueller Mann), `Mann_01_vier_seiten.png` (dritte Fassung), `Frau_01_vier_seiten.png`, `Hirsch_vier_seiten.png`, `Mammut_vier_seiten.png`; zum Vergleich `Hirsch_vier_seiten_elevenlabs.png` (KI-Bild derselben Vorgabe, keine Spielgrafik).

![Mann_01 Vorschau](../Modelle/Mann_01_vorschau.png)

Für die Arbeit direkt in Blender mit Viewport-Bildern beschreibt `unity/Docs/Modelle/BLENDER-MCP.md` die Blender-MCP-Anbindung; der Plan aller Modelle (fertig und offen) steht in `unity/Docs/Modelle/PLAN.md`.

## Wanderkarte (`Tools/Erde/wanderkarte.py`)

Rechnet die [[Wanderkarte]] Frankreich vor 21 000 Jahren: 3 200 × 3 500 Felder zu 500 m (Pyrenäen bis 58° N, Atlantik bis Alpen); erst grob mit 2,5 km (Gletscher, Flüsse, Erdball-Flicken), dann fein aus ETOPO 2022 (15″), Meer 120 m tiefer, Gletscher aus Schneegrenze, Eisgefälle und Eisdicke je Gebirge, Zonen, Flüsse (Priority-Flood mit eingebrannten Natural-Earth-Flüssen), Namen und Fundorte (nutzt `erde_eiszeit.py`). Aufruf `python3 -I wanderkarte.py` (etwa 14 s, braucht rund 3 GB Speicher). Fehlen die vier Kacheln `ETOPO2022/ETOPO_2022_v1_15s_*_surface.tif` (112 MB, nicht im Repo), lädt das Skript sie von NOAA. Ausgabe `Assets/Landschaft/Erde/Wanderkarte_Frankreich.{bytes,json}` (fein, 11 MB), `Erdball_Flicken_Frankreich.{bytes,json}` (grob) und die Prüfkarte `Docs/Erde/Wanderkarte_Frankreich_Karte.jpg`. Danach in Unity **Landschaft → Wanderkarte Frankreich bauen**.

## Erdball-Daten (`Tools/Erde/erde_eiszeit.py`)

Rechnet die Erde vor 21 000 Jahren für den [[Erdball]]: ETOPO5-Höhen, Meer 120 m tiefer, Eisschilde, Gletscher, Klimazonen, Meereis, Flüsse und Seen aus Natural Earth, Fundorte der Menschen. Aufruf `python3 erde_eiszeit.py` (numpy, scipy, Pillow; gut 4 s). Fehlen die Rohdaten (`ETOPO5.DAT`, 18,7 MB, und vier `ne_10m_*.geojson`, 13 MB; nicht im Repo, siehe `.gitignore`), lädt das Skript sie von NOAA bzw. GitHub (natural-earth-vector). Ausgabe nach `Assets/Landschaft/Erde/` und die Prüfkarte `Docs/Erde/Erde_Eiszeit_Karte.jpg`. Danach in Unity **Landschaft → Erdball (Eiszeit) bauen**.

## Sync ins Unity-Projekt

| Weg | Was passiert | Werte | Code |
|---|---|---|---|
| Projekt im Repo öffnen | `unity/` ist ein vollständiges Unity-Projekt (ProjectSettings, Packages, Assets); in Unity Hub `~/rts/unity` öffnen, alle Modelle liegen an Ort und Stelle | – | `Modelle/README.md` |
| `LandschaftGitSync.cs` (automatisch) | sobald Unity den Fokus bekommt, frühestens alle 45 s (`MinAbstandSek = 45`): `git fetch`, `git merge --ff-only`, `git lfs pull` im Repo, dann Import | Repo-Suche: nach oben bis `.git`; sonst EditorPrefs-Pfad; sonst `~/rts`, `/Volumes/dock/code/rts`, `~/code/rts` | `LandschaftGitSync.Holen()` |
| Projekt außerhalb des Repos (z. B. `/Volumes/Dock/unity/staemme3d/My project (1)`) | das Skript zieht im Repo und kopiert danach aus `unity/Assets/Landschaft` die FBX, Farblisten (`*.farben.json`), Skripte, Shader und Bilder (PNG) ins Projekt; veraltete Skripte werden entfernt. Es wechselt dabei fest auf den Zweig `claude/grafik-diorama-prototyp` | `git` läuft über eine Login-Shell (Homebrew-Pfade enthalten) | |
| `unity/Tools/sync-landschaft.sh [Ziel-Assets-Ordner]` | kopiert FBX, Farblisten, alle Skripte, Shader und Bilder (PNG) nach `<Assets>/Landschaft/`; ohne Argument Standardziel `/Volumes/Dock/unity/staemme3d/My project (1)/Assets`; bricht ab, wenn die FBX noch LFS-Zeiger sind | nur für den allerersten Abgleich oder ohne das Skript; vorher `git lfs pull` | `sync-landschaft.sh` |

## Menü „Landschaft → …“ in Unity

| Menüpunkt | Priorität | Wirkung | Code |
|---|---|---|---|
| Schauszene erzeugen (neu) | 1 | baut `Assets/Landschaft/Szenen/Landschaft.unity` aus allen FBX neu (Reihen je Modell mit vier Jahreszeiten, Raster, Probelandschaft 16 m breit, so tief wie die Modellreihen); läuft auch automatisch beim ersten Öffnen, bei geänderter Modellliste und nach jedem FBX-Import (`AssetPostprocessor`) | `LandschaftSzene.cs` |
| Schauszene öffnen | 2 | öffnet die Schauszene | `LandschaftSzene.cs` |
| Sammel-Testszene erzeugen (neu) | 3 | baut `Sammeltest_Gross.unity` (`Build(2f)`, 160 m × 160 m), siehe [[Welt]] | `SammeltestSzene.cs` |
| Sammel-Testszene öffnen | 4 | öffnet sie, baut sie, wenn sie fehlt | |
| Erdball (Eiszeit) bauen | – | baut `Erdball_Eiszeit.unity` (Radius 64, 256 Vierecke je Würfelseite), siehe [[Erdball]] | `ErdballSzene.cs` |
| Wanderkarte Frankreich bauen | – | baut `Wanderkarte_Frankreich.unity` (1 Feld = 500 m, Stamm im Vézère-Tal, Kamera für 50 Bildschirmseiten; schaltet Read/Write der Baum-FBX ein), siehe [[Wanderkarte]] | `WanderkarteSzene.cs` |
| Modellkatalog für das Spiel erzeugen | 10 | schreibt `Assets/Landschaft/Resources/LandschaftModelle.asset` aus allen FBX (je Name vier Jahreszeiten-Prefabs oder Einzelmodell); läuft auch mit der Schauszene mit | `LandschaftModelleBauer.cs`, `LandschaftModelle.cs` |
| Git: jetzt holen | 50 | sofort `fetch`, `merge --ff-only`, `lfs pull`, Import | `LandschaftGitSync.cs` |
| Git: automatisch beim Fokus | 51 | Schalter (Häkchen) für das automatische Holen | |
| Git: Repo-Pfad setzen… | 52 | Ordnerdialog; der Ordner muss `.git` enthalten, sonst Meldung „Kein Git-Repo“ | |

Nach dem Bau der Schauszene steht in der Konsole, wie viele Modelle je Gruppe gefunden wurden (`[Landschaft] Schauszene erzeugt: … (n Modelle: Baeume n, Totholz n, Pflanzen n …)`); fehlt eine Gruppe, fehlen ihre FBX (`git pull && git lfs pull`, dann `sync-landschaft.sh`). Nach dem Bau der Testszene: `[Landschaft] Sammel-Testszene erzeugt (Größe S×): … (n Weltobjekte, n Tiere, n Menschen). Play drücken.`

## Automatische Tests und Importregeln

89 Tests in `unity/Assets/Landschaft/Editor/Tests/` prüfen Regeln, Szenenaufbau, Verhalten im Play-Modus und Darstellung; Start über *Window → General → Test Runner* (EditMode), Einzelheiten und Ergebnisse auf [[Tests]]. `Editor/LesbareModelle.cs` (AssetPostprocessor) importiert die Beerensträucher mit Read/Write, weil `Vorkommen` ihre Beeren-Dreiecke zur Laufzeit ausblendet. `Editor/MeshyTexturen.cs` hängt an jedes Material `<Name>_Meshy` die Textur `<Name>_textur.png` aus demselben Ordner (Grundfarbe weiß, Glätte 0,15) und begrenzt solche Texturen auf 1024 px.

## Technik: Unity-Editor mit der großen Welt

![Unity-Editor mit der Sammel-Testszene](../Modelle/Unity_Editor_Sammeltest.jpg)

So sieht die Arbeit am Spiel aus (Stand 13.12.2026): Unity 6 (6000.6.12f1, Metal) mit der Universal Render Pipeline. Die Szenenansicht zeigt das Lager auf dem Hügel, drei Zelte, die Fackeln, Holzstapel und Menschen, ringsum Wald, Felsen und Beerensträucher, rechts den See. Die Hierarchie zeigt die Wurzel `Sammeltest` (alle Laufzeitskripte wie `Sichtfeld`, `Jahresverlauf`, `Wirtschaft`, `Tagesverlauf` hängen daran), die Minikarten-, Porträt- und Spielkamera sowie die HUD-Leinwand `Auswahlrahmen`. Der Inspector rechts zeigt die Werte der Skripte, die in diesem Wiki stehen, hier `Hindernisse`, `Jahresverlauf`, `Sichtfeld`, `Strategie` (Nachwuchs 300 s) und `Wirtschaft`. Die Szene selbst wird nicht von Hand gebaut, sondern vom Editor-Skript `SammeltestSzene.cs` über das Menü „Landschaft“ erzeugt; die Modelle kommen als FBX aus den Blender-Skripten.

## Modelle aus Meshy

Meshy (meshy.ai) macht aus Bildern texturierte 3D-Modelle. Zugriff über den Meshy-MCP-Server (`@meshy-ai/meshy-mcp-server`, Schlüssel in der Claude-Konfiguration, nie im Repo). Jeder Auftrag kostet Credits und wird nie wiederholt, ohne zu fragen. Bisher: Mann_01 (Textentwurf 5, Bild zu 3D aus vier Ansichten mit Textur 30 Credits), alle Menschenfiguren und 22 Tiere (11 Arten × 2 Geschlechter, 660 Credits, siehe [[Tiere]]), drei Zelte (Image to 3D ohne Textur, Smart-Topology, je 5 Credits, Farben danach in Blender aus den Vorlagen; siehe [[Objekte]]). Danach Eiche und Fichte (je 5). Stand 13.12.2026 abends: 0 Credits beim Meshy-Zugang des MCP-Servers. Ordner `unity/Tools/Meshy/`: Vorlagen, Prompt (`Mann_01_prompt.md`), Ergebnis-GLB je Versuch (`entwurf1/`, `bild1/`; FBX und einzelne Texturbilder von Meshy sind nicht eingecheckt, das GLB enthält alles). Die Download-Links von Meshy laufen nach wenigen Tagen ab.

Bewährter Weg: ein sauberes Modellblatt mit vier Ansichten im Stil des Spiels → vier quadratische Ausschnitte → „Multi-Image to 3D“ mit Textur → `vier_seiten.py --datei` zur Prüfung → bei Menschen `meshy_binden.py` (unser Skelett und unsere Clips, Rigging und Animation von Meshy werden nicht gebraucht). Textentwürfe ohne Vorlage taugen nicht (zu grob, ohne Textur).

## Bilder aus ElevenLabs (Knöpfe, Rahmen)

Die gemalten Oberflächenbilder stammen aus ElevenLabs (Modell gpt-image, Höhlenmalerei in Ocker auf dunklem Stein, Flow „Stämme – Strategie-Icons“). Die Originale (1280 × 720, als JPEG) liegen in `unity/Tools/`, kleine Python-Skripte (Pillow, numpy) schneiden sie für Unity zu:

| Bild | Original | Skript | Ergebnis |
|---|---|---|---|
| Strategieknöpfe | `Tools/Strategien/elevenlabs/*.jpg` | `strategie-kacheln.py`: Motiv suchen, quadratisch zuschneiden (fehlender Stein wird gespiegelt ergänzt, ohne Motivteile), abgerundete Kachel mit Steinrand, 128 px | `Assets/Landschaft/UI/Strategien/*.png` |
| Knöpfe „Lager abbauen“ und „Lager aufbauen“ | keine Vorlage (ohne ElevenLabs gezeichnet) | `strategie-umzug.py`: Steingrund im Ton von Lager.png mit weichem Rauschen, Zelt, roter Pfeil und gerolltes Fellbündel mit Stangen in Ocker, abgerundete Kachel mit Steinrand wie die anderen, 128 px | `UI/Strategien/Abbauen.png`, `Aufbauen.png` |
| Rand der Minikarte | `Tools/Minikarte/kompassring-elevenlabs.jpg` | `kompassring.py`: Mitte und Bandkanten suchen, Band polar auf innen 210/238 legen, 512 px mit Alpha | `UI/Minikarte/Kompassring.png` |
| Symbole der Statusleiste | `Tools/Status/elevenlabs/<Schluessel>.jpg` (21 Stück, je aus 3–4 Fassungen gewählt, auf 640 px verkleinert) | `status-kacheln.py`: Motiv suchen, eng quadratisch zuschneiden, abgerundete Kachel mit Steinrand, 96 px | `UI/Status/<Schluessel>.png` |
| Rahmen des Auswahlfensters | `Tools/Auswahl/rahmen-elevenlabs.jpg` | `auswahlrahmen.py`: Rahmen ausschneiden, schwarzes Innen und Außen durchsichtig (Flutfüllung); dann **Kachelfassung**: Ecken 34 px + genau eine Musterperiode (82 px, per Autokorrelation der Striche und Punkte gemessen, Naht im schlichten Holz) je Seite, 150 px. Unity kachelt die Seiten (`Image.Type.Tiled`), statt sie zu strecken | `UI/Auswahl/Rahmen.png` |

Die SVG-Entwürfe der Knöpfe (`Tools/Strategien/*.svg`) rastert `strategie-bilder.py` mit qlmanage nach `Tools/Strategien/png/` (Ersatz). Die Bauer (`StrategieBauer`, `MinikarteBauer`, `AuswahlBauer`) stellen die Importeinstellungen (Sprite, Alpha, 9-Slice-Rand) selbst ein.

## Symbole der Statusleiste

`unity/Assets/Landschaft/Editor/SymbolBilder.cs` rendert beim Szenenbau Sprites aus den Modellen nach `Assets/Landschaft/UI/Icons/` (zweimal vor Schwarz und Weiß aufgenommen, freigestellt; nur neu, wenn sie fehlen); Tropfen und Knochen sind Drehkörper. Details in [[Statusleiste]].

## Eigenständigkeit des Ordners

`Assets/Landschaft` kompiliert auch in einem leeren Unity-Projekt, in das nur dieser Ordner kopiert wurde: Katalog, Schauszene, Testszene, Statusleiste, Minikarte und Wetterpartikel brauchen keine weiteren Skripte.

Übernommen aus dem alten Webspiel, ohne dessen Regeln: die Namenspools in `Namen.cs` (einmalig aus den Namenslisten des Webspiels erzeugt; das Erzeugerskript liegt nicht im Repo) und die acht gemalten Symbole unter `Assets/Landschaft/UI/Webicons/` (holz, wasser, beeren, piltze, fleisch, fische, steine, felle), siehe [[Menschen]] und [[Statusleiste]].

## Geräusche aus ElevenLabs

`unity/Tools/geraeusche.py` bereitet die Fassungen aus `Tools/Geraeusche/elevenlabs/` (129 MP3, darunter 28 Tierrufe `Ruf_*`; Liste und Vorgaben in `liste.json`) für Unity auf: Schleifen bekommen die Fassung mit dem gleichmäßigsten Pegel, Einzelklänge behalten alle Fassungen ohne Stille am Rand; alles auf den Zielpegel der Gruppe, Ogg Vorbis nach `Assets/Landschaft/Audio/`. Braucht ffmpeg und numpy. Mit Namensanfängen als Argument (z. B. `Ruf_`) bereitet es nur diese Klänge auf und behält den übrigen Bericht. Aufruf: `python3 unity/Tools/geraeusche.py`. Einzelheiten und die Liste aller Geräusche: [[Geraeusche]].

## Entwürfe und Gestaltungsblatt

Unter `unity/Docs/Entwuerfe/` liegen HTML-Entwürfe mit ihren Bildern; Chrome rendert sie ohne Fenster zu PNG (`--headless=new --screenshot`): das Gestaltungsblatt (`Gestaltung/blatt.html`) und die drei Vorschläge für die untere Statusleiste (`Unterleiste/entwuerfe.html`). Siehe [[Gestaltung]].

`scripts/designsystem-wiki.py` bringt das Design-System-Artefakt „Stämme – Gestaltung“ ins Wiki: Es liest die Kopie in `unity/Docs/Designsystem/` (`tokens.json`, `design-system.json`, `components/`), fotografiert jede Bausteinvorschau mit Chrome ohne Fenster, setzt die Fotos mit Pillow auf `Bausteine.jpg` und schreibt [[Designsystem]]. Bilder des Artefakts (`/_blob/…`) lenkt es auf die Dateien unter `Assets/Landschaft/UI/` um. Aufruf: `python3 scripts/designsystem-wiki.py`, danach `wiki-bauen.py`.
