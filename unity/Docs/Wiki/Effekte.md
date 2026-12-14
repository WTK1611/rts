# Effekte (Unity-Sammel-Testszene)

Diese Seite sammelt **alle sichtbaren Effekte** der Unity-Szene: was man sieht, wann es auftritt, welche Werte es steuern und in welcher Datei es steht. Die Regeln dahinter (Tageslänge, Wetterwürfel, Holzverbrauch) stehen in [[Wetter-und-Zeit]] und [[Wirtschaft]]; diese Seite beschreibt die Darstellung. Alle Effekte sind aus Code gebaut (keine Texturen aus Dateien, keine Prefabs von Hand); Skripte liegen in `unity/Assets/Landschaft/Scripts/`, der Szenenbauer ist `unity/Assets/Landschaft/Editor/SammeltestSzene.cs`.

![Wasser in vier Jahreszeiten](../Modelle/Wasser_Jahreszeiten.png)
![Lager mit Flammen in vier Jahreszeiten](../Modelle/Lager_Jahreszeiten.png)

## Sonne und Mond (`Tagesverlauf.cs`, Himmel aus `SammeltestSzene.cs`)

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Sonnenbahn | die Sonne wandert in einem Bogen über den Himmel, der Mond genau gegenüber | immer, `TagDauer = 480` s je Umlauf | `Sonnenrichtung(t)`: astronomisch mit Stundenwinkel `(Zeit − 0,5) · 2π`, `Breitengrad = 48°` und der Deklination der Jahreszeit; `Zeit` 0 Mitternacht, 0,5 Mittag, Auf- und Untergang je nach `Tageslaenge` ([[Wetter-und-Zeit]]); Start 0,4. Das Feld `Bahnneigung` wird nicht mehr benutzt | `Tagesverlauf.Sonnenrichtung()`, `Update()` |
| Sonnenscheibe | hellgelbe 12-eckige Scheibe (Radius 10, Farbe 1/0,96/0,78) an der Kuppel | sichtbar ab `sonne.y > −0,1`, versteckt bei `Trübung ≥ 0,7` | Abstand 205 vom Ursprung, Material `Himmel_Sonne` (Shader `Landschaft/Himmel`, unbeleuchtet, nebelfrei) | `SammeltestSzene.BaueGestirne()`, `Tagesverlauf.Anwenden()` |
| Mondscheibe | blassblaue 10-eckige Scheibe (Radius 7, Farbe 0,86/0,89/0,96) | sichtbar ab `mond.y > −0,1`, versteckt bei `Trübung ≥ 0,7` | Abstand 205 gegenüber der Sonne | ebd. |
| Mondphasen | Sichel bis Vollmond; die dunkle Seite ist eine zweite Scheibe (Radius 7,3) in der Himmelsfarbe des Bandes, in dem der Mond gerade steht | immer, Phase rückt bei jedem Tageswechsel um `1 / 29,5` weiter (`Mondmonat = 29,5`), Start 0,3 | Versatz `x = ±2 · 7 · f`, `f = (1 − cos(Phase · 2π)) / 2`; zunehmend rechts hell; bei `f ≥ 0,985` keine Schattenscheibe (Vollmond) | `Tagesverlauf.Anwenden()`, `MondSchatten` |
| Sterne | 180 kleine weiße Dreiecke (Größe 0,5–1,2) auf Abstand 214, Elevation 8°–88° | nur wenn `Tageslicht < 0,35` und `Trübung < 0,5` | Material `Himmel_Stern` (0,95/0,95/1) | `BaueGestirne()`, `Anwenden()` |
| Richtungslicht | Sonnenlicht mit weichen Schatten; nachts kühles Mondlicht | folgt der Sonne, solange `sonne.y > −0,04`, sonst dem Mond | Sonne: Farbe `SonneTief` (1/0,62/0,35) → `SonneHoch` (1/0,95/0,84) mit Höhe; Stärke 0,15 → `Sonnenstaerke` 1,9 (zwischen `y = −0,04` und 0,3); Mond: `Mondlicht` (0,55/0,65/0,90), Stärke `Lerp(0,004; 0,035; Mondphase voll) · clamp(mond.y / 0,3 + 0,2)`; beides × (1 − 0,65 · Trübung); Blitz: +3 und bläulich | `Tagesverlauf.Anwenden()`; Licht „Sonne“ aus `Build()`: `LightShadows.Soft`, Startstärke 1,9, Schattenstärke 0,8 |
| Himmelsfarben je Tageszeit | Kuppel aus 9 Bändern von Horizont zu Zenit, zwei Schattierungen je Band (×1 / ×0,96) zufällig gemischt; tags Hellblau, nachts Dunkelblau, in der Dämmerung Glut am Horizont | immer | Tag `Horizont` (0,70/0,84/0,96) → `Zenit` (0,24/0,48/0,88); Nacht `NachtHorizont` (0,10/0,13/0,24) → `NachtZenit` (0,03/0,04/0,10); Übergang mit `Tageslicht`; Bandfarbe `Lerp(Horizont, Zenit, (b/8)^0,8) + Glut · (1 − t) · 0,6` | `Tagesverlauf.Anwenden()`, `SammeltestSzene.BaueHimmel()` (Radius 220 · S = 440, 28 Segmente, −12° … 90°) |
| Morgen- und Abendrot | rötlich-orange Glut am Horizont, wenn die Sonne tief steht | wenn `|sonne.y|` klein ist | `rot = exp(−|sonne.y| / 0,14) · (1 − 0,8 · Trübung)`; Glutfarbe (0,55/0,22/0,02) · rot; Horizont + 0,8 · Glut, Umgebungslicht (Equator) + 0,3 · Glut | `Anwenden()` |
| Bewölkter Himmel | Kuppel wird grau | mit `Trübung` (vom Wetter) | Grau Tag 0,42/0,45/0,50 (Zenit) bis 0,62/0,64/0,68 (Horizont), Nacht 0,07/0,08/0,10 bis 0,12/0,13/0,15; `Lerp(farbe, grau, Trübung)` | `Anwenden()` |
| Umgebungslicht | Trilight-Ambient (Himmel, Äquator, Boden) wechselt mit Tag und Trübung | immer | Tag: `AmbientHimmel` (0,46/0,60/0,80), `AmbientAequator` (0,48/0,50/0,42), `AmbientBoden` (0,24/0,28/0,17); Nacht: Himmel (0,004/0,005/0,012) und Äquator (0,004/0,005/0,009), beide × (0,5 + 0,9 · Mondschein), Boden (0,002/0,002/0,003); bei Trübung ins Graue, Boden × (1 − 0,4 · Trübung) | `RenderSettings.ambient*` in `Anwenden()`; die Startwerte aus `Build()` werden im ersten Bild ersetzt |
| Nebel (Luftperspektive) | die Ferne verschwimmt in der Horizontfarbe; bei Wolken und Regen dichter | immer (leichter Dunst), stärker mit Trübung | linear, Start `Lerp(NebelNah 70; 8; Trübung)`, Ende `Lerp(NebelFern 420; 60; Trübung)`, Farbe = Horizont; Himmelskuppel, Sonne, Mond, Sterne und Regenbogen sind durch eigene Shader nebelfrei | `RenderSettings.fog*` in `Anwenden()`; `Shader/Himmel.shader`, `Shader/Regenbogen.shader` |
| Kamerahintergrund | Farbe hinter allem = Horizontfarbe | immer | `Kamera.backgroundColor` | `Anwenden()` |

## Wolken (`Wolke.cs`, Formen aus `SammeltestSzene.BaueWolken()`)

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Wolkenformen | drei Low-Poly-Formen aus 4–7 abgeflachten Icosphere-Klumpen mit flacher Unterseite; weiß (0,97/0,97/0,99), ohne Schattenwurf | immer | Klumpen Radius 0,8–1,6, Skalierung (r; 0,55 r; 0,9 r), Streuung 4,5 × 1,8; `Anz(12)` = 48 Instanzen in der großen Welt, Skalierung 1,1–2,1, Höhe 30–40, zufällige Drehung | `BaueWolken()`, `Icosphere()` |
| Treiben | Wolken ziehen langsam in Windrichtung; wer das Feld verlässt, kommt auf der Gegenseite wieder herein | immer | `Tempo = 0,15–0,3` Einheiten/s bei Windstille; Richtung `Wetter.Windrichtung` (ohne Wetter (1; 0; 0,25)); Faktor `WolkenTempo = 1 + 5 · Windstärke`; Feld: Kreis Radius 48 · S (96) um (0, 0), Sprung um 2 · Radius zurück | `Wolke.Update()`, `Wetter.WolkenTempo` |

## Wetterpartikel und Wind (`Wetter.cs`)

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Regen | weiche, gestreckte, halbdurchsichtige Striche (0,78/0,85/0,95, α 0,55), die schräg im Wind fallen | Zustand Regen oder Sturm, außer im Winter (`Schnee = false`) | Rate `Niederschlag · 420`; Lebensdauer 1,45 s; 3000 Teilchen; Größe 0,03–0,05, Stretch-Länge 7; Fall −8,5 … −10; seitlich `Windrichtung · wind · 7`; Box 40 × 0,5 × 40, 12 über dem Punkt 9 vor der Kamera (folgt ihr) | `Wetter.Niederschlagssystem(false)`, `Emittiere()` |
| Schnee | kleine weiße Würfel (0,97/0,98/1), die langsam taumelnd fallen | Regen oder Sturm im Winter (`Jahreszeit == 3`) | Rate `Niederschlag · 260`; Lebensdauer 7 s; 2500 Teilchen; Größe 0,035–0,07; Fall −1,1 … −1,6; seitlich `wind · 4`; Rauschen 0,5; Box 44, 8 über dem Fokus | `Niederschlagssystem(true)` |
| Böen | Wind schwankt; im Sturm zusätzlich unregelmäßig | immer, Stärke je Wetter | `wind = Windstärke · (0,75 + 0,25 · sin(0,9 t) · sin(0,37 t + 1) + Sturm: 0,3 · Perlin(0,8 t))`; Windstärke je Zustand: Klar 0,08, Wolkig 0,2, Regen 0,3, Wind 0,65, Sturm 1 | `Wetter.Update()` |
| Wind in Bäumen | Bäume kippen vom Wind weg und wiegen sich, Stammfuß als Drehpunkt | immer (bei Klar kaum) | `Wiege(Baeume, …, grad 5°, tempo 1,6)`: Winkel `wind · 5° · (0,55 + 0,45 · sin(1,6 t + Phase)) + 0,4° · sin(1,3 t + 2 Phase)` um die Achse ⟂ Windrichtung; Phase je Baum zufällig | `Wetter.Wiege()`; Liste `Baeume` vom Szenenbauer (`Beweglich()`) |
| Wind in Gras, Kraut, Schilf, Farn | stärkeres, schnelleres Wiegen | immer | `Wiege(Pflanzen, …, 16°, 2,6)` | ebd., Liste `Pflanzen` |
| Blitze | kurzes Aufhellen von Licht, Himmel und Umgebungslicht, bläulich | nur `Sturm` mit `Niederschlag > 0,6` | `Blitz = 1` alle 4–18 s, klingt mit 6 je s ab (≈ 0,17 s); Licht `+3 · Blitz`, Farbe → (0,85/0,9/1); Himmel zu 70 % weiß; Ambient Sky + 0,5 · Blitz | `Wetter.Update()`, `Tagesverlauf.Anwenden()` |
| Trübung | Himmel grau, Licht gedämpft, Nebel dichter, Sonne/Mond/Sterne verschwinden | je Zustand: Klar 0, Wolkig 0,45, Regen 0,75, Wind 0,3, Sturm 0,95 | Licht × (1 − 0,65 · Trübung); Sonne/Mond aus ab 0,7; Sterne aus ab 0,5; Glut × (1 − 0,8 · Trübung) | `Wetter.Update()` → `Tag.Truebung` |
| Übergänge | Wetterwechsel ohne Sprung | bei jedem Wechsel (Dauer je Wetter 90–240 s) | Lerp-Faktor `clamp01(dt / 15 · 3)` für Wind, Trübung, Niederschlag; Windrichtung mit halbem Faktor per Slerp | `Wetter.Update()`, `Uebergang = 15` |
| Jahreszeiten-Partikel | Frühling Blütenblätter (rosa-weiß, 18/s), Herbst Laub (rot-gold, 40/s, taumelnd), Winter Schnee (260/s), Sommer nichts; kleine Würfel um den Kamerafokus | **nicht in der Testszene angehängt** (Komponente vorhanden, `Create(parent, jahreszeit, fokus)`) | Radius 22, Höhe 14 über dem Fokus, 1500 Teilchen, Lebensdauer 9 s | `WetterEffekte.cs` |

## Feuer (`Feuer.cs`, Partikelhelfer in `WetterEffekte.cs`, Klasse `Partikel`)

Gilt für das Lagerfeuer (`Staerke = 1`, `Reichweite = 12`, `Helligkeit = 3,5`: Lichtradius 12 m) und die sechs Fackeln (`Staerke = 0,35`, `Reichweite = 5`, `Helligkeit = 1,6`: Lichtradius 3 m, ein Sechstel der Helligkeit). Das Lagerfeuer erhellt das ganze Lager, die Fackeln nur ihren Fuß. Die Fackeln brennen von der Abenddämmerung (`Tageslicht < 0,5`) bis zur Morgendämmerung, nicht nur in der eigentlichen Nacht. Viele Größen skalieren mit `k = √Stärke`.

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Flammenmesh aus | der feste Flammenkegel des FBX-Modells (`Flamme_Mittel`) ist unsichtbar | ab Start | alle Renderer unter `Flammenmesh` werden deaktiviert („nachts ein dunkler Kegel“) | `Feuer.Start()` |
| Flammenzungen | weiche Flammen, unten breit, oben spitz; Kern weißgelb, Rand orange; verblassen nach oben zu Rot | solange Glut > 0,04 (Rate × `Lerp(0,04; 1; Glut)`) | Textur 64 × 96 aus Code (`Flammentextur()`); Rate `34 · Stärke`/s; Lebensdauer 0,45–0,8 s · `Lerp(0,45; 1; k)`; Startgeschwindigkeit 0,5–1,0 · k; Größe x 0,16–0,26 k, y 0,3–0,5 k; Kegel 8°, Radius 0,14 k; Farbverlauf (1/1/0,85) → (1/0,85/0,25) bei 30 % → (1/0,45/0,05) bei 65 % → (0,75/0,1/0,02), Alpha bis 0; Auftrieb 1,0 k ± 0,25 k; Rauschen 0,18; durchsichtiges Material mit Alpha-Mischung (nicht additiv; Funken und Glut sind additiv) | `Feuer.Flammensystem()`, `Partikel.Flammentextur()`, `Partikel.Durchsichtig()` |
| Funken | kleine, gestreckte, leuchtende Punkte, die aufsteigen, abdriften und erlöschen; ab und zu ein Schwarm | nur wenn `Glut > 0,3` | Rate `9 · Stärke`/s + Burst 2–5 Stück alle 1,1 s; Lebensdauer 0,8–2,2 s; Größe 0,018–0,035; Farbe (1/0,95/0,6) · 1,8 bzw. (1/0,7/0,25) · 1,8 (> 1 für Bloom); Schwerkraft 0,12; Kegel 22°; Auftrieb 0,9 ± 0,5; Rauschen 0,7 | `Feuer.Funkensystem()` |
| Glut am Boden | große, schwache, orange Lichtflecken, die langsam pulsieren | immer (auch ohne Holz) | Rate 3/s, Lebensdauer 1,5–3 s, Größe 0,25–0,45 k, Farbe (1/0,45/0,1, α 0,35) bis (1/0,25/0,04, α 0,3), Kreis Radius 0,12 k; horizontale Billboards 0,06 über dem Boden | `Feuer.Glutsystem()` |
| Rauch | graue, weiche Schwaden, die aufsteigen, größer werden (0,5 → 3,2-fach), verwehen und verblassen; nachts dunkel (beleuchtetes Material) | immer, Rate × `Lerp(0,35; 1; Glut)` | Rate `7 · Stärke`/s; Lebensdauer 4–7 s; Startgröße 0,25–0,4; Farbe (0,75/0,75/0,77) bis (0,55/0,55/0,58), α 0 → 0,55 → 0,3 → 0; Startpunkt 0,45 · k über dem Feuer; Drift x 0,05–0,2, y 0,35–0,6; Rauschen 0,3 | `Partikel.Rauch()`, `Feuer.Start()` |
| Feuerlicht | flackerndes orangefarbenes Punktlicht, das nachts das Lager erhellt | immer; nachts heller | Punktlicht 0,5 über dem Boden, Farbe `Lichtfarbe` (1/0,62/0,25), Reichweite `Reichweite · k` (Lagerfeuer 12); Stärke `Helligkeit · Stärke · Flackern · Nacht · 1,6 · Lerp(0,12; 1; Glut)`; Flackern `0,82 + 0,12 sin(11 t) + 0,06 sin(27 t + 1) + 0,08 Perlin(4 t)`; Nachtfaktor `Lerp(0,35; 1; 1 − Tageslicht)`; keine Schatten | `Feuer.Start()`, `Feuer.Update()` |
| Brennstoff | ohne Holz sinkt das Feuer zu Glut (Flammen fast aus, Funken aus, Rauch dünner, Licht auf 12 %); mit Holz flammt es wieder auf | `Brennstoff` 1 oder 0 von `Wirtschaft.cs` gesetzt | `glut → Brennstoff` mit `MoveTowards`: sinken in 30 s, aufflammen in 8 s; `Brennt = glut > 0,3` (für den Feuerschutz der Tiere) | `Feuer.Update()`, `Wirtschaft.Update()` |
| Wind am Feuer | Flammen, Funken und Rauch legen sich in Windrichtung | immer mit `Wetter.Aktiv` | Flammen seitlich `Wind · 1,2`, Funken `Wind · 2,5`, Rauch `0,1 + Wind · 2,2`, Rauchauftrieb `Lerp(0,5; 0,25; Wind)` | `Feuer.Update()`, `Zwei()` (Kurven als zwei Konstanten) |
| Fackelflamme | kleine Flamme an der Spitze jedes Fackelmodells | immer | Spitze aus den Renderer-Grenzen (−0,03), `Staerke = 0,35` → `k ≈ 0,59`: kurze Flammen (`l = Lerp(0,45; 1; k)`) | `SammeltestSzene.Build()` |

## Regenbogen (`Regenbogen.cs`, Shader `Landschaft/Regenbogen`)

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Bogen | sieben durchsichtige Farbbänder (Rot außen bis Violett innen) als Kreisbogen gegenüber der Sonne, Mittelpunkt unter dem Horizont | bei Regen (nicht Schnee), Sonne über dem Horizont (`y > 0,02`) und tiefer als 42,4°, nicht ganz hinter Wolken, bei Tag | Ziel = `clamp01((Niederschlag − 0,05)/0,3) · clamp01((1 − Trübung) · 2,5) · clamp01((42,4 − Sonnenhöhe)/12) · clamp01(Tageslicht · 2)`; bei Regen (Trübung 0,75) höchstens 63 %, bei Sturm (0,95) 13 %; voll nur bei Sonnenhöhe ≤ 30,4° | `Regenbogen.Update()` |
| Geometrie | 7 Ringbänder (Submeshes), `Winkel = 42,4°` außen, `Bandbreite = 0,7°`, `Segmente = 64`, nur −15° … 195° des Kreises; weiche Kanten über uv.y | | Mesh bei Abstand 1, skaliert mit `Abstand = 110` (innerhalb der Kuppel 440) | `Regenbogen.Baue()` |
| Farben | (1/0,25/0,2), (1/0,6/0,15), (1/0,95/0,3), (0,35/0,85/0,35), (0,25/0,65/1), (0,3/0,35/0,95), (0,65/0,35/0,9) mit `Deckkraft = 0,9 · Stärke` | | `MaterialPropertyBlock` je Band, `_BaseColor` | `Regenbogen.Update()` |
| Ein-/Ausblenden | erscheint und verschwindet weich | bei Änderung der Bedingungen | `Stärke` mit 0,35 je s zum Ziel (≈ 3 s); Renderer aus unter 0,005 | `Regenbogen.Update()` |
| Lage | steht immer der Sonne gegenüber, folgt der Kamera | | Position `Kamera + (−Sonne) · 110`, Blick in Gegenrichtung | ebd. |

## Wasser (`Wellen.cs`, `Jahresverlauf.cs`, Meshes aus `SammeltestSzene.cs`)

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Gezeiten am Strand | die Meerfläche hebt und senkt sich, die Wasserlinie am Sandstrand wandert | immer; bei Wind stärker | `Hub = 0,06`, `Periode = 9` s plus 30 % Überlagerung bei 1,7 rad/s; Hub × (1 + 1,5 · Windstärke) | `Wellen.Update()` am Objekt „Meer“ |
| Gewelltes Wasser | See und Fluss sind ein facettiertes, halbdurchsichtiges Mesh mit festen Wellen; das Meer eine gejitterte Scheibe | immer (statisch) | See/Fluss: Perlin ±0,04 auf dem Wasserspiegel, Deckkraft 0,72; Meer: Perlin ±0,06, Deckkraft 0,92, Radius 235 · S (470), Zellen 3 · S (6); keine Schatten | `BaueWasser()`, `BaueMeer()`, `Durchsichtig()` |
| Wasserfarben je Jahreszeit | See/Fluss/Meer wechseln die Blautöne | bei jedem Jahreszeitenwechsel | türkise Palette: See `WasserFarbe` (0,22/0,72/0,82 Frühling, 0,20/0,74/0,84 Sommer, 0,22/0,62/0,74 Herbst, Winter Eis 0,80/0,90/0,97), Fluss `FlussFarbe` (ähnlich, Winter 0,30/0,44/0,60), Meer `MeerFarbe` (0,14/0,58/0,74 … Winter 0,26/0,36/0,50) | `Jahresverlauf.Anwenden()` |
| Eis im Winter | der See wird zu einer blassen, undurchsichtigen Fläche; der Fluss bleibt dunkel und offen, das Meer bleibt offen | `Jahreszeit == 3` | See Farbe (0,80/0,90/0,97), Deckkraft `max(0,72; 0,94)`; Fluss (0,30/0,44/0,60), Deckkraft 0,86; Meer Deckkraft 0,92 | `Jahresverlauf.Anwenden()`, Submesh 0 See / 1 Fluss |
| Fische unter Wasser | Fische schwimmen sichtbar knapp unter der Oberfläche | immer | `Tauchen = −0,12`, Wasser halbdurchsichtig | `Streuner.cs`, siehe [[Tiere]] |
| Seerosen | Blätter auf dem Wasser, Blüten im Sommer, Eis im Winter | 3 im See auf `Wasser + 0,01` | eigenes Wassermaterial des Modells wird durch `Unsichtbar()` ersetzt | `SammeltestSzene.Build()` |
| Geysir, Wasserfall | Sinterterrasse mit Fontäne zum Ein- und Ausblenden; Terrassenstufe mit Gischt, im Winter Eisvorhang und Zapfen | **nur Schauszene**, nicht in der Testszene gesetzt; Dampf „als Partikel in Unity“ ist laut Doku nicht umgesetzt | Modelle `Geysir_01`, `Geysir_Fontaene_01`, `Wasserfall_01_<Jz>` aus `wasser.py` | `Modelle/README.md`, siehe [[Objekte]] |

## Jahreszeitenwechsel (`Jahresverlauf.cs`)

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Modelle | Bäume, Sträucher, Gras, Kraut, Totholz, Steine, Lager, Heilige Orte springen auf ihre Jahreszeiten-Variante: Frühling frisch/Blüten, Sommer satt/Beeren, Herbst gelb/orange/Hagebutten, Winter Schnee bzw. kahle Zweige | alle `JahreszeitDauer = 240` s, Reihenfolge Frühling → Sommer → Herbst → Winter, Start Sommer | je `Satz` vier Kinder, nur eins aktiv (`SetActive`) | `Jahresverlauf.Anwenden()`, `Objekte`; Varianten aus `SammeltestSzene.Instanz()` |
| Boden | Gras-, Sand- und Felsfarben des Geländes wechseln; im Winter weiß | ebd. | Gras (0,56/0,74/0,30 → 0,48/0,70/0,28 → 0,68/0,60/0,24 → 0,91/0,93/0,96), GrasDunkel, GrasHell, Sand (… → 0,84/0,84/0,82), Fels (… → 0,74/0,76/0,80); Erde bleibt | `Jahresverlauf.Anwenden()` per `MaterialPropertyBlock` je Submesh |
| Wasser | siehe oben (Eis im Winter) | ebd. | | |
| Wetter | im Winter fällt Schnee statt Regen; Wetterwahrscheinlichkeiten je Jahreszeit ([[Wetter-und-Zeit]]) | ebd. | `Wetter.Schnee = (Jahreszeit == 3)` | `Wetter.Update()` |
| Nicht geschaltet | Menschen (Winterkleidung/Umhang), Tiere (Winterfell), Pilze, Kakteen, Fische, Gegenstände | – | Einzelmodelle ohne Halter | `Instanz()` |

## Tiefenschärfe, Bloom, Vignette, Tonemapping (`Schaerfe.cs`, Volume aus `SammeltestSzene.Volumenprofil()`)

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Tiefenschärfe mit Autofokus | der Boden unter der Bildmitte ist scharf, der Hintergrund verschwimmt (Bokeh) | immer | Bokeh, `focusDistance` 12 (Start), Brennweite 55 mm, Blende f/4,5, 6 Blätter; Autofokus tastet den Blickstrahl in 0,5-Schritten bis `MaxAbstand = 60` am Gelände/Wasserspiegel ab, Fokus mit `Tempo = 2` exponentiell nachgezogen, mindestens `MinAbstand = 2` | `Schaerfe.Update()`, `Volumenprofil()` (`Assets/Landschaft/Szenen/Sammeltest_Volume.asset`) |
| Bloom | helle Stellen (Funken, Flammen, Sonne) strahlen | immer | Intensität 0,45, Schwelle 1,05, Scatter 0,6; Funkenfarben × 1,8 liegen über der Schwelle | `Volumenprofil()`, `Feuer.Funkensystem()` |
| Vignette | Bildränder leicht abgedunkelt | immer | Intensität 0,26, Weichheit 0,5, Farbe (0,03/0,08/0,09) | `Volumenprofil()` |
| Farbanpassung | etwas mehr Kontrast und Sättigung, leicht heller | immer | Kontrast +10, Sättigung +8, Belichtung +0,25 | `Volumenprofil()` |
| Tonemapping | ACES | immer | | `Volumenprofil()` |
| Kantenglättung | SMAA | immer | `UniversalAdditionalCameraData.antialiasing = SubpixelMorphologicalAntiAliasing`, `renderPostProcessing = true` | `SammeltestSzene.Build()` |

## Schatten und Licht

| Effekt | Was man sieht | Wann | Werte | Datei |
|---|---|---|---|---|
| Sonnenschatten | weiche Schatten von Bäumen, Zelten, Figuren; die Schattenrichtung wandert mit der Sonne, nachts mit dem Mond | immer | Richtungslicht „Sonne“: `LightShadows.Soft`, Startdrehung (48°, 35°, 0), Startstärke 1,9, Farbe (1/0,95/0,84), Schattenstärke 0,8; Drehung jeden Frame `LookRotation(−richtung)` | `SammeltestSzene.Build()`, `Tagesverlauf.Anwenden()` |
| Kein Schatten | Himmelskuppel, Sonne, Mond, Sterne, Wolken, Wasser, Meer, Regenbogen und alle Partikel werfen keine Schatten | immer | `ShadowCastingMode.Off` | jeweilige Bauer-/Partikelfunktionen |
| Feuerlicht | Punktlichter von Lagerfeuer und Fackeln, ohne Schatten | immer, nachts heller | siehe Feuer | `Feuer.Start()` |
| Flat Shading | alle Meshes (Gelände, Wasser, Modelle, Wolken) zeigen sichtbare Facetten | immer | Dreiecke mit eigenen Vertices (`RecalculateNormals` ohne geteilte Normalen); Modelle ohne Texturen, nur Materialfarben | `SammeltestSzene.cs`, `lowpoly.py` |
| Statisch | Weltobjekte außer Bäumen und wiegenden Pflanzen sind `isStatic` (Licht/Batching); Figuren und Flammen nicht | beim Bau | `Statisch()`, `Beweglich()` | `SammeltestSzene.cs` |

## Figurenanimation (`ClipSpieler.cs`)

Kein Effekt im engeren Sinn, aber sichtbar: Menschen und Tiere spielen ihre FBX-Clips über die Playables-API, blenden in 0,25 s über, schleifen selbst (Clips aus Blender sind nicht als Loop markiert), `Tempo = 1`; `cullingMode = AlwaysAnimate` und `updateWhenOffscreen`, damit auch Figuren außerhalb des Bildes weiterlaufen. Welche Figur wann welchen Clip spielt, steht in [[Menschen]] und [[Tiere]].

## Unklar

- `Feuer.Reichweite` wird mit `√Stärke` skaliert: die Fackeln (`Reichweite = 5`, `Staerke = 0,35`) leuchten wirksam `5 · √0,35 ≈ 3 m` weit.
- Die Modelle-Doku beschreibt für den Geysir „Dampf als Partikel in Unity“; ein solches Partikelsystem gibt es in den Skripten nicht.


## Rauch und die kleinen Kameras

Rauch liegt auf der Ebene 29 (`Partikel.Effektebene`). Porträt-, Kachel- und Minikarten-Kamera lassen diese Ebene weg, weil der weiche Rauch dort als große Quadrate erschien; Flammen, Funken und Glut bleiben sichtbar. Partikel zählen auch nicht zum Umriss eines Objekts im Auswahlfenster (das Feuer ist 0,6 m hoch, nicht 5,6).
