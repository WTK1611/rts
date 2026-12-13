# Wetter und Zeit (Unity-Sammel-Testszene)

Vier Laufzeitskripte in `unity/Assets/Landschaft/Scripts/` bilden Zeit und Wetter: `Tagesverlauf.cs` (Sonne, Mond, Sterne, Himmelsfarben, Nebel), `Jahresverlauf.cs` (Jahreszeiten, Gelände- und Wasserfarben), `Wetter.cs` (Klar, Wolkig, Regen, Wind, Sturm, Gewitter; Blitz und Donner in `Gewitter.cs`) und `Regenbogen.cs`; dazu `Feuer.cs` für Lagerfeuer und Fackeln. Diese Seite beschreibt die **Regeln** (Dauern, Schwellen, Wahrscheinlichkeiten); die Darstellung jedes Effekts (Partikelwerte, Farben, Licht, Nachbearbeitung) steht gesammelt in [[Effekte]]. Das Stammesbanner zeigt Uhrzeit, Tagesphase, Jahreszeit und Wetter an ([[Statusleiste]]).

![Nadelbaum in vier Jahreszeiten](../Modelle/Nadelbaum_01_Jahreszeiten.png)
![Wasser in vier Jahreszeiten](../Modelle/Wasser_Jahreszeiten.png)

## Tagesverlauf (`Tagesverlauf.cs`)

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Tageslänge | `TagDauer = 480` s; `Zeit` läuft von 0 (Mitternacht) über 0,25 (Sonnenaufgang), 0,5 (Mittag), 0,75 (Sonnenuntergang) nach 1; Start bei `Zeit = 0,4` | `Update()` | 8 Minuten je Tag |
| Sonnenbahn | `Sonnenrichtung(t)` wie am Himmel über `Breitengrad = 48°` (Mitteleuropa): Stundenwinkel `H = (t − 0,5) · 2π`, Deklination `δ = Erdachse (23,44°) · sin(2π · Jahresanteil)` mit Jahresanteil `(Jahreszeit + Fortschritt) / 4` (0 Frühlingsanfang, ¼ Hochsommer, ½ Herbstanfang, ¾ Hochwinter); Höhe `sin e = sin φ sin δ + cos φ cos δ cos H`, Osten +x, Norden +z; der Mond steht genau gegenüber (`mond = −sonne`) | `Sonnenrichtung()`, `Deklination`, `Tageslaenge` | Sonne geht im Osten auf, steht mittags im Süden, geht im Westen unter |
| Jahreszeiten am Himmel | Mittagshöhe `90° − φ + δ`: Frühlings- und Herbstanfang 42°, Hochsommer 65°, Hochwinter 19°; Tageslänge `24 · arccos(−tan φ tan δ) / π`: 12 h, 15,8 h, 8,2 h. Sonnenaufgang im Sommer gegen 4:00, im Winter gegen 8:00 (Uhrzeit = `Zeit · 24`) | `Tageslaenge` | im Winter lange Nächte, flaches Licht und lange Schatten; im Sommer kurze, helle Nächte am Rand (Dämmerung bis spät) |
| Tageslicht | `Tageslicht = SmoothStep(InverseLerp(−0,12; 0,25; sonne.y))`, 0 Nacht … 1 Tag | `Anwenden()` | steuert Nacht (`< 0,12`), Feuerhelligkeit, Sterne |
| **Nacht** | `Wirtschaft.Nacht` ⇔ `Tageslicht < 0,12` | `Wirtschaft.cs` | Menschen schlafen, Fackeln verbrauchen Holz |
| Uhrzeit und Tagesphase | Banner: `Zeit · 24` als „hh:mm“; Phase nach `Zeit`: < 0,2 Nacht, < 0,3 Morgen, < 0,45 Vormittag, < 0,55 Mittag, < 0,7 Nachmittag, < 0,8 Abend, sonst Nacht; Piktogramm Sonne (Ocker) bei `Tageslicht > 0,3`, sonst Mond (Kreide); Sonne bzw. Mond wandern auf der Tagesbahn | `Spielstatus.Banner()` | nur Anzeige, keine Spielwirkung |
| Licht | Richtungslicht folgt der Sonne, solange `sonne.y > −0,04`, sonst dem Mond; Sonne: Farbe von `SonneTief` (1; 0,62; 0,35) nach `SonneHoch` (1; 0,95; 0,84), Stärke 0,15 bis `Sonnenstaerke` 1,9; Mond: `Mondlicht` (0,55; 0,65; 0,90), Stärke 0,004 (Neumond) … 0,035 (Vollmond) × `clamp01(Mondhöhe / 0,3 + 0,2)`; beides × (1 − 0,65 · Trübung) | `Anwenden()` | |
| Dämmerungsglut | `rot = exp(−|sonne.y| / 0,14) · (1 − 0,8 · Trübung)`; Farbe (0,55; 0,22; 0,02) · rot wird dem Horizont und den unteren Bändern beigemischt | | Morgen- und Abendrot, bei Wolken kaum |
| Himmelskuppel | 9 Bänder, je zwei Schattierungen; Farbe `Lerp(Horizont, Zenit, t^0,8)` zwischen Tag (`Zenit` 0,24/0,48/0,88, `Horizont` 0,70/0,84/0,96) und Nacht (`NachtZenit` 0,03/0,04/0,10, `NachtHorizont` 0,10/0,13/0,24), bei Trübung ins Graue (Tag 0,42/0,45/0,50 bis 0,62/0,64/0,68) | `MaterialPropertyBlock` je Submesh | |
| Sonnen-/Mondscheibe | auf Abstand 205 in Blickrichtung, sichtbar ab `y > −0,1`, ausgeblendet bei `Trübung ≥ 0,7` | | |
| Sterne | sichtbar, wenn `Tageslicht < 0,35` und `Trübung < 0,5` | | |
| Umgebungslicht | `ambientSky`, `Equator`, `Ground` zwischen Nacht- und Tagwerten, bei Trübung grau; `Blitz` hellt zusätzlich auf | `RenderSettings` | |
| Nacht | nur Schemen der Umgebung: Himmel (0,004; 0,005; 0,012), Horizont (0,004; 0,005; 0,009), Himmel und Horizont jeweils × (0,5 + 0,9 · Mondschein), Boden fest (0,002; 0,002; 0,003), mit Mondschein = beleuchteter Anteil × Mondhöhe; Wolken hellen die Nacht nicht auf (Trübung nachts nur zu 30 % grau, dazu × 0,5 bei voller Bewölkung) | `Anwenden()` | ohne Feuer und Fackeln sieht man nachts fast nichts; bei Neumond und Wolken ist es stockdunkel |
| Nebel | immer linear, Farbe = Horizont; Start `NebelNah` 70 → 8, Ende `NebelFern` 420 → 60 mit Trübung | `RenderSettings.fog` | Ferne verschwimmt bei Wolken; die Kuppel bleibt dank Shader `Landschaft/Himmel` nebelfrei |
| Kamerahintergrund | = Horizontfarbe | `Kamera.backgroundColor` | |

### Mondphasen

| Regel | Werte | Code |
|---|---|---|
| Phase | `Mondphase` 0 Neumond, 0,25 zunehmender Halbmond, 0,5 Vollmond, 0,75 abnehmend; Start 0,3 | Feld |
| Fortschritt | jeden Tageswechsel (`Zeit ≥ 1`) um `1 / Mondmonat` (`Mondmonat = 29,5` Tage) | `Update()` |
| Darstellung | dunkle Schattenscheibe (Radius 7,3, Himmelsfarbe des Bands, in dem der Mond steht) seitlich vor dem Mond versetzt: `x = ±2 · MondRadius (7) · f`, `f = (1 − cos(Phase · 2π)) / 2`; links bei zunehmendem Mond; bei `f ≥ 0,985` (Vollmond) ausgeblendet | `Anwenden()` |

## Jahresverlauf (`Jahresverlauf.cs`)

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Dauer | `JahreszeitDauer = 240` s je Jahreszeit; Reihenfolge 0 Fruehling, 1 Sommer, 2 Herbst, 3 Winter; Start Sommer | `Update()`, `Setze()` | ein Jahr = 16 min = 2 Tage |
| Modelle | jeder `Satz` hat vier Varianten; nur die der aktuellen Jahreszeit ist aktiv | `Anwenden()`, `Objekte` | Bäume, Sträucher, Totholz, Steine, Lager, Heilige Orte wechseln die Farbe/Form |
| Geländefarben | je Jahreszeit für Gras, GrasDunkel, GrasHell, Sand, Fels (Erde bleibt); Winter weiß (Gras 0,91/0,93/0,96) | `Gras[]`, `Sand[]` … | Schnee ohne Partikel auf dem Boden |
| Wasser | See (`Submesh 0`): `WasserFarbe[Jz]`, Deckkraft `WasserDeckkraft = 0,72`, im Winter mindestens 0,94 (Eis, undurchsichtig, Farbe 0,80/0,90/0,97) | | **der See friert zu** |
| Fluss | `Submesh 1`: `FlussFarbe[Jz]`, im Winter dunkel (0,30/0,44/0,60) mit Deckkraft 0,86 | | der Fluss bleibt offen |
| Meer | `MeerFarbe[Jz]`, Deckkraft immer 0,92 | | bleibt offen |
| Menschen und Tiere | keine Jahreszeiten-Halter | `Instanz()` | Winterfell/Umhang werden nicht geschaltet |

## Wetter (`Wetter.cs`)

Zustände `enum Art { Klar, Wolkig, Regen, Wind, Sturm, Gewitter }`. Zustandsfolge: **Zustand würfeln → Zielwerte anfahren (Übergang) → Dauer abwarten → neu würfeln (nicht derselbe, bis zu 4 Versuche) → neue Windrichtung …**

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Dauer | `DauerMin = 90` … `DauerMax = 240` s je Wetter | `Dauer()` | |
| Übergang | `Uebergang = 15` s; Lerp-Faktor `clamp01(dt / Uebergang · 3)` für Wind, Trübung, Niederschlag (also etwa dreimal schneller als 15 s), Windrichtung halb so schnell per Slerp | `Update()` | weiche Übergänge; beim Start sofort auf Zielwerte |
| Zielwerte | Klar (Wind 0,08; Trübung 0; Niederschlag 0), Wolkig (0,2; 0,45; 0), Regen (0,3; 0,75; 0,6), Wind (0,65; 0,3; 0), Sturm (1; 0,95; 1), Gewitter (0,5; 1; 0,95) | `Ziel` | |
| Windrichtung | bei jedem Wechsel zufällig um die Hochachse | | Wolken und Regen drehen |
| Schnee | `Schnee = (Jahreszeit == 3)`; dann fällt der Niederschlag als Schnee statt Regen | | im Winter nie Regen |
| Böen | `wind = Windstärke · (0,75 + 0,25 · sin(0,9 t) · sin(0,37 t + 1) + Sturm: 0,3 · Perlin)` | | |
| Bäume wiegen | `Wiege(Baeume, …, 5°, 1,6)`: Kippen vom Wind weg um die Achse ⟂ Windrichtung, bis 5° · wind plus 0,4° Grundrauschen | `Wiege()` | Stammfuß ist Drehpunkt |
| Gras wiegt | `Wiege(Pflanzen, …, 16°, 2,6)` | | |
| Regen | Partikelsystem (Stretch, Länge 7, 3000 Teilchen, Fall −8,5 … −10, Box 40 × 0,5 × 40) 12 über dem Punkt 9 vor der Kamera; Rate `Niederschlag · 420`; seitlich `Wind · 7` | `Niederschlagssystem(false)` | |
| Schnee | sechsstrahlige Low-Poly-Flocken 0,07–0,16 (Abschnitt „Schneeflocken“), taumeln ±1,2 rad/s, 2500 Teilchen, Fall −1,1 … −1,6, Box 44, Höhe 8; Rate `Niederschlag · 260`; seitlich `Wind · 4` | `Niederschlagssystem(true)` | |
| Trübung | `Tag.Truebung = Truebung` jeden Frame | | Himmel grau, Licht gedämpft, Nebel dichter, Sterne/Sonne weg |
| Blitze | bei `Niederschlag > 0,6`: **Gewitter** alle 2,5–9 s, 80 % mit Strahl bis zum Boden; **Sturm** alle 4–18 s, 25 % mit Strahl, sonst Wetterleuchten (`Tag.Blitz = 0,6`). `Tag.Blitz` klingt mit 6/s ab; Licht +3 · Blitz und bläulich, Himmel zu 70 % weiß | `Gewitter.Schlag()` | siehe unten |
| Wolken | `WolkenTempo = 1 + 5 · Windstärke` (siehe `Wolke.cs` in [[Welt]]) | | im Sturm sechsfaches Tempo |
| Meer | `Wellen.cs`: Hub × (1 + 1,5 · Windstärke) | | |
| Feuer | Flammen, Funken, Rauch werden umgelegt (siehe unten) | `Feuer.Update()` | |

### Wetterwahrscheinlichkeiten je Jahreszeit (`Wuerfle()`, Gewichte)

| Jahreszeit | Klar | Wolkig | Regen | Wind | Sturm | Gewitter | Charakter laut Code |
|---|---|---|---|---|---|---|---|
| Frühling | 3 | 3 | 3 | 2 | 0,7 | 0,6 | wechselhaft |
| Sommer | 6 | 2 | 1,2 | 1 | 0,4 | 1,2 | meist klar, aber Gewitter |
| Herbst | 2 | 3 | 2,5 | 3 | 1,5 | 0,4 | Wind und Sturm |
| Winter | 2,5 | 3 | 3 | 1,5 | 1 | 0 | Schnee, keine Gewitter |

Gewichte sind relativ (Sommer: Klar mit 6 von 11,6 ≈ 52 %, Gewitter ≈ 10 %).

### Gewitter: Blitz und Donner (`Gewitter.cs`, seit 13.12.2026)

| Regel | Werte | Code |
|---|---|---|
| Einschlag | zufällig im Bogen ±75° vor der Kamera, 40–220 m entfernt (nahe seltener: Entfernung ∝ Zufall²), auf den Boden gesetzt | `Schlag(true)` |
| Strahl | gezackte Linie (16 Glieder, Ausschlag 4,5 m, oben breiter 0,55 → 0,15) aus 70–90 m Höhe bis zum Boden, dazu ein Seitenast (7 Glieder) | `LineRenderer` „Blitzstrahl“, „Blitzast“ |
| Flackern | an 0–0,07 s, aus bis 0,1 s, wieder an bis 0,22 s (Doppelblitz, der Ast nur beim ersten); Himmel und Licht hellen zweimal auf | `Update()` |
| Wetterleuchten | ohne Strahl, 180–350 m entfernt, nur Aufhellen 0,6 und fernes Grollen | `Schlag(false)` |
| Donner | kommt `Entfernung / Schall` (343 m/s) später, also 0,1–0,6 s; unter 90 m ein scharfer Knall mit Grollen, sonst dumpfes Rollen; Lautstärke `0,9 · clamp(70 / Entfernung, 0,2, 1)` | `Donner`-Zähler |
| Klang | Aufnahmen aus ElevenLabs: `Donner_nah` (2 Fassungen), `Donner_fern` (3), gesetzt von `GeraeuscheBauer` in `NahKlaenge`/`FernKlaenge`; fehlen sie, erzeugt `Donnerklang()` braunes Rauschen mit 3–5 Grollwellen | `Start()` |
| Hörer | fehlt ein `AudioListener`, hängt `Gewitter` einen an die Spielkamera | `Start()` |

Alle Geräusche von Jahreszeit, Tageszeit und Wetter: siehe [[Geraeusche]]. `Seed = 3` in der Testszene; `Automatisch = false` friert den Zustand ein.

## Regenbogen (`Regenbogen.cs`)

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Geometrie | sieben Ringbänder (Submeshes) um den Sonnengegenpunkt, äußerer roter Rand bei `Winkel = 42,4°`, `Bandbreite = 0,7°` je Band, `Segmente = 64`, nur der obere Bogen (−15° … 195°); Mesh bei Abstand 1, skaliert mit `Abstand = 110`; Shader `Landschaft/Regenbogen` (weiche Kanten, kein Nebel) | `Baue()`, `Start()` | wie ein echter Regenbogen, Mittelpunkt unter dem Horizont |
| Farben | Rot (1; 0,25; 0,2), Orange, Gelb, Grün, Hellblau, Blau, Violett; `Deckkraft = 0,9` | `Farben` | |
| Bedingungen | Ziel = `clamp01((Niederschlag − 0,05) / 0,3)` **·** `clamp01((1 − Trübung) · 2,5)` **·** `clamp01((42,4 − Sonnenhöhe) / 12)` **·** `clamp01(Tageslicht · 2)`; nur wenn `!Schnee` und `sonne.y > 0,02` | `Update()` | es muss regnen, die Sonne muss durchkommen (bei Regen mit Trübung 0,75 zu 63 %, bei Sturm mit 0,95 nur zu 13 %), tief genug stehen (voll ab 30,4°) und Tag sein |
| Einblenden | `Staerke` bewegt sich mit 0,35 je s auf das Ziel zu (voll in rund 3 s) | | |
| Lage | Position = Kamera + Gegenrichtung der Sonne · 110, Blick in diese Richtung | | folgt der Kamera, steht immer der Sonne gegenüber |

## Feuer (`Feuer.cs`)

Jedes Lagerfeuer und jede Fackel hat eine `Feuer`-Komponente (Lagerfeuer `Staerke` 1, `Reichweite` 12, `Helligkeit` 3,5: Lichtradius 12 m; Fackeln in der Testszene `Staerke` 0,35, `Reichweite` 5, `Helligkeit` 1,6: Lichtradius 3 m. Das Lagerfeuer erhellt so viel mehr Raum als eine Fackel, viermal so weit und gut sechsmal so hell) und meldet sich in `Feuer.Alle` an.

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Flammenmesh | die Renderer des Modell-Flammenkegels werden ausgeschaltet (nachts ein dunkler Kegel) | `Start()` | nur Partikelflammen |
| Licht | Punktlicht 0,5 über dem Boden, Farbe (1; 0,62; 0,25), `Reichweite` (12) `· √Stärke`, Stärke `Helligkeit` (3,5) `· Stärke · Flackern · Nacht · 1,6 · Lerp(0,12; 1; Glut)`; nachts Faktor 1, tags 0,35 | `Update()` | das Feuer wirkt nachts heller |
| Flackern | `0,82 + 0,12 sin(11 t) + 0,06 sin(27 t + 1) + 0,08 Perlin(4 t)` | | |
| Glut | `glut` bewegt sich auf `Brennstoff` zu: beim Sinken in 30 s, beim Aufflammen in 8 s; `Brennt = glut > 0,3` | `Update()` | ohne Holz sinkt das Feuer über eine halbe Minute zu Glut, mit Holz flammt es in 8 s wieder auf; `Brennt` ist der Feuerschutz der Tiere ([[Tiere]]) |
| Flammen | Billboards mit Flammentextur, Verlauf Weißgelb → Gelb → Orange → Rot, 34 · Stärke je s, Lebensdauer 0,45–0,8 s, Kegel 8°; Rate × Lerp(0,04; 1; Glut) | `Flammensystem()` | |
| Funken | 9 · Stärke je s plus Schwärme (2–5 Stück alle 1,1 s), leuchtend (Farbe × 1,8 für Bloom), nur solange `Glut > 0,3` | `Funkensystem()` | |
| Glut am Boden | 3 je s, 0,25–0,45 große Flecken, pulsierend | `Glutsystem()` | |
| Rauch | `Partikel.Rauch(…)`, Rate × Lerp(0,35; 1; Glut), steigt mit 0,5 (windstill) bis 0,25 (Sturm) | | |
| Wind | Flammen seitlich `Wind · 1,2`, Funken `Wind · 2,5`, Rauch `Wind · 2,2` (plus 0,1 Grunddrift) in Windrichtung | `Feuer.Update()` | das Feuer legt sich im Wind um |

Der Holzverbrauch, der `Brennstoff` setzt, steht in [[Wirtschaft]].

## Jahreszeiten-Partikel (`WetterEffekte.cs`)

### Schneeflocken

Statt Würfeln fallen sechsstrahlige Low-Poly-Kristalle. `Partikel.Schneeflocken()` baut drei Formen im Code (Durchmesser 1, flach in der XY-Ebene), die der Partikelrenderer zufällig mischt (`SetMeshes`, `UniformRandom`):

| Form | Aufbau | Dreiecke |
|---|---|---|
| Stern | sechs schlanke Rautenstrahlen, kleines Sechseck in der Mitte | 60 |
| Farn | sechs dünne Strahlen mit je zwei Seitenästen bei 60° | 156 |
| Platte | sechs breite Strahlen auf einer Sechseckplatte | 60 |

Jeder Strahl ist eine Raute mit einem Grat vorn und hinten (geschlossen, 8 Dreiecke). Die Flocke ist daher von beiden Seiten sichtbar und facettiert. Das Material (`Partikel.FlockenMaterial()`, URP Particles/Lit, GPU-Instancing) ist weiß, leicht glänzend (Glätte 0,55) und leuchtet schwach bläulich: Beim Taumeln blitzen die Grate auf, nachts bleiben die Flocken sichtbar. Bei Kameraabstand 3–12 m sind sie etwa 10–40 px groß.

Nicht in der Sammel-Testszene eingebaut: die Komponente `WetterEffekte` (`Create(parent, jahreszeit, fokus)`) streut um einen Kamerafokus Partikel: Winter Schnee (260/s, dieselben Flocken 0,07–0,15), Herbst Laub (40/s, rot-gold, 0,08–0,14, taumelnd), Frühling Blütenblätter (18/s, rosa-weiß), Sommer nichts; Radius 22, Höhe 14 über dem Fokus. Jahreszeit und Fokus kommen als zwei Funktionen herein. Die Datei liefert außerdem die Partikelhelfer (`Partikel`) für Feuer und Rauch ([[Effekte]]).

## Tiefenschärfe (`Schaerfe.cs`)

Autofokus für das URP-Volume der Testszene (Bokeh f/4,5, 55 mm, 6 Blätter; Bloom 0,45; Vignette 0,26; Farbanpassung Kontrast +10, Sättigung +8, Belichtung +0,25; ACES): tastet den Blickstrahl in 0,5-Schritten bis `MaxAbstand = 60` am Gelände (und Wasserspiegel) ab und zieht `focusDistance` mit `Tempo = 2` weich dorthin, mindestens `MinAbstand = 2`.

## Temperatur (`Wetter.Temperatur`)

Lufttemperatur in °C, jeden Frame aus Jahreszeit, Tageszeit und Wetter berechnet und im Banner unten als eigener Abschnitt gezeigt (Flamme in Ocker, unter 5 °C Rötel mit roter Zahl; Wort: eisig < −5, frostig < 3, kalt < 10, mild < 17, warm < 25, heiß).

| Anteil | Formel | Werte |
|---|---|---|
| Jahresgang | Mitte der Jahreszeiten Frühling 7, Sommer 21, Herbst 9, Winter −6 °C; zwischen den Mitten linear über `Fortschritt` interpoliert | |
| Tagesgang | `4 · cos((Zeit − 0,62) · 2π)`: wärmster Punkt gegen 15 Uhr, kältester gegen 3 Uhr | ±4 °C |
| Sonne | `+2 · Tageslicht · (1 − Trübung)` | bis +2 |
| Wetter | `−3 · Trübung − 2 · Niederschlag − 4 · Windstärke` (Windkühle) | bis −9 |

Beispiele: Sommermittag klar ≈ 26 °C, Sommernacht ≈ 17, Winternacht bei Sturm ≈ −17 °C. Die Temperatur hat noch keine Spielwirkung (kein Frieren); Schnee richtet sich weiter nach der Jahreszeit.

**Was Regen bewirkt** (Stand 13.12.2026): nur Bild und Temperatur. Regen setzt Bewölkung 0,75, Niederschlag 0,6 und Wind 0,3 (Sturm 0,95/1/1): Regenstriche (im Winter Schneeflocken) um die Kamera, grauer Himmel, gedämpftes Licht, dichterer Nebel (Sichtweite 8–60 statt Dunst), bei tiefer Sonne ein Regenbogen, und es wird kühler (Sonne fällt weg, −3 · Bewölkung, −2 · Niederschlag, −4 · Wind, zusammen etwa −5 bis −6 °C). Auf Sammeln, Laufen, Feuer, Heilung, Tiere oder Vorräte wirkt Regen nicht; der Banner-Hinweis „Boden dunkler“ beschreibt keine eigene Wirkung im Code.

## Mouse-over im Banner

Jeder Chip des unteren Banners zeigt beim Überfahren einen Hinweis über dem Chip (`Spielstatus.Bannerhinweis()`): Stamm (Erwachsene, Kinder, Gruppenwahl), Jahreszeit (Nummer, Fortschritt, Dauer, Folgen), Uhrzeit (Tagdauer, Sonnenauf- und -untergang, Tageslicht, Nachtregeln), Wetter (Wind, Bewölkung, Niederschlag, Wirkung, Wechselrhythmus) und Temperatur (Zusammensetzung).

Der Abschnitt **Mond** (seit 13.12.2026) nennt Phase, zu-/abnehmend, beleuchteten Anteil in Prozent, die Tage bis zum nächsten Vollmond (`(0,5 − Phase) mod 1 · Mondmonat`) und den Umlauf; dazu den Hinweis, dass der Mond der Sonne gegenübersteht und eine volle Scheibe die Nacht heller macht.

## Tagesverläufe je Jahreszeit (gemessen in der großen Welt)

Aufnahmen des Lagers bei klarem Himmel und Vollmond, neun Uhrzeiten je Jahreszeit (0:00, 4:05, 6:00, 7:55, 12:00, 16:05, 18:00, 19:55, 21:36). Die Jahreszeit beginnt jeweils am Anfang (Frühling und Herbst: Tagundnachtgleiche, Sommer und Winter: Sonnenwende).

![Tagesverläufe in vier Jahreszeiten](../Modelle/Tagesverlauf_Jahreszeiten.jpg)

| Jahreszeit | Deklination | Tageslänge | Sonnenaufgang | Mittagshöhe (`sonne.y`) | Sonnenuntergang | Nacht (`Tageslicht = 0`) |
|---|---|---|---|---|---|---|
| Frühling (Anfang) | 0° | 12,0 h | 6:00 | 0,67 (42°) | 18:00 | ab etwa 18:40 bis 5:20 |
| Sommer (Anfang) | +23,4° | 15,8 h | 4:05 | 0,91 (65°) | 19:55 | ab etwa 20:50 bis 3:10; um 21:36 steht die Sonne erst 12° unter dem Horizont, der Himmel ist noch dunkelblau |
| Herbst (Anfang) | 0° | 12,0 h | 6:00 | 0,67 (42°) | 18:00 | wie Frühling, Boden in Ockertönen |
| Winter (Anfang) | −23,4° | 8,2 h | 7:55 | 0,32 (19°) | 16:05 | ab etwa 16:55 bis 7:05; der Schnee gibt dem Mondlicht einen blauen Schimmer |

Gemessene Helligkeit des Umgebungslichts (Grauwert von `ambientEquatorColor`): Nacht 0,023–0,034, Sonnenauf- und -untergang 0,22, Tag 0,49. Am Lager ist nachts nur der Feuerschein zu sehen, die Zelte und die nächsten Figuren; in der Dämmerung (`Tageslicht` 0,25) wird das Gelände grau sichtbar, mit Morgen- und Abendrot am Horizont.

## Unklar

- `Uebergang = 15` s ist als „Sekunden“ beschriftet, der Lerp-Faktor `dt / Uebergang · 3` erreicht die Zielwerte aber deutlich schneller als in 15 s (exponentielle Annäherung mit Zeitkonstante 5 s).
- Die Modelle-Doku sagt, der Regenbogen erscheine, „wenn die Sonne unter 42° steht“; im Code beginnt die Einblendung bei 42,4° und ist erst 12° darunter (≈ 30°) voll.

## Geräusche

Jede Jahreszeit hat eine eigene Tag- und Nachtschleife (Frühling: Vogelchor, Kuckuck; Sommer: Grillen, Zikaden; Herbst: Laub, Krähen; Winter: Stille, kalter Wind; nachts Frösche, Grillen, Eule, ferner Wolf). Tag und Nacht blenden mit dem Tageslicht ineinander, Regen dämpft sie. Dazu Wind, Sturm, Regen, Starkregen (Gewitter) und Schneetreiben nach dem Wetter. Einzelheiten und Lautstärken: [[Geraeusche]].
