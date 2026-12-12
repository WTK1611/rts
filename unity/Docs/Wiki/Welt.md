# Welt (Unity-Sammel-Testszene)

Die Welt der Unity-Szene ist eine einzelne Insel als Diorama-Scheibe im Meer. Sie wird vom Editor-Skript `unity/Assets/Landschaft/Editor/SammeltestSzene.cs` aus Code erzeugt (Menü **Landschaft → Sammel-Testszene erzeugen (neu)**), nichts ist von Hand gesetzt. Zur Laufzeit halten `Gelaende.cs`, `Wellen.cs`, `Wolke.cs` und `Jahresverlauf.cs` die Welt am Leben.

![Probelandschaft der Schauszene](../Modelle/Szene_Landschaft.png)

*Stilvorlagen (Konzeptbilder, nicht Spielgrafik):*
![Mischwald](../Elemente/04-landschaften/06-mischwald.png)
![Küste](../Elemente/04-landschaften/05-kueste.png)
![Blumenwiese](../Elemente/04-landschaften/07-blumenwiese.png)

## Maßstab

| Größe | Wert | Quelle |
|---|---|---|
| 1 Einheit (Blender = Unity) | 1 Spielfeld (Kachel), entspricht etwa 2,5 m | `Modelle/README.md`, Abschnitt Maßstab |
| Mensch | 0,68 Einheiten hoch | `Modelle/README.md` |
| Rasterzelle des Höhenfelds | 0,5 Einheiten (`Zelle = 0.5f`) | `SammeltestSzene.cs` |

Im Wiki werden Einheiten der Einfachheit halber oft als „m“ geschrieben, so wie es die Quelldoku tut (z. B. „Insel 80 m × 80 m“).

## Insel und Gelände

| Regel | Wert | Wo im Code | Wirkung |
|---|---|---|---|
| Gitter | `N = 161` Knoten je Achse, `Ursprung = -40`, Zelle 0,5 → Fläche 80 × 80 (Insel plus Meeresboden) | `SammeltestSzene.cs`, `Build()`, `BaueGelaende()` | Jede Figur und jedes Objekt fragt `Gelaende.Hoehe(x, z)` nach der Bodenhöhe |
| Inselrand | `Rand(winkel)` mischt zwei Rauschlagen: eine grobe (Perlin mit Frequenz 1,3 um den Kreis, Gewicht 7) für große Buchten und eine feine (Frequenz 3,1, Gewicht 3) für Landzungen; Radius = (21 + 7 · grob + 3 · fein) · S, also **21–31** je Richtung | `SammeltestSzene.Rand()`, `Innen()`, `RandAbstand()` | Die Insel wirkt aus der Ferne nicht mehr wie eine Scheibe; außerhalb sinkt der Boden unter den Meeresspiegel, `Innen()` prüft bei jedem Setzen |
| Höhenform | 3 Oktaven Perlin-Rauschen (Frequenz 1/14), Softplus-Boden bei 0, vier Hügel: Südwest (−13, −12; r 7; h 2,4; Felsplateau), Nordost (16, 14; r 10; h 2,8; Mammutbäume), Süd (6, −16; r 7; h 1,3; Steinkreis), West (−20, 2; r 6; h 1,0); Feinrelief ±0,09 und ±0,03 | `SammeltestSzene.Form()`, `Huegel()` | Nur See und Fluss liegen unter dem Wasserspiegel, der Rest ist Land |
| Lager eben | Höhe wird im Radius 3–9 um den Ursprung auf 0 geglättet (`Glatt(3, 9, r)`) | `Form()` | Zelte, Feuer, Holzstapel stehen auf Höhe 0 |
| Geländematerialien | 6 Submeshes: Gras, Gras_Dunkel, Sand, Fels, Erde, Gras_Hell. Sand, wenn ein Eckpunkt unter Wasser + 0,12 liegt; Fels, wenn die Flächennormale flacher als 0,72 ist; drei Grasfarben nach Rauschen (> 0,60 hell, < 0,44 dunkel) | `BaueGelaende()`, `Stoff` | Flat Shading, keine Texturen |
| Diorama-Sockel | Randkanten des Gitters werden als Erdwand bis `Meer − 6` nach unten gezogen | `BaueGelaende()`, Submesh 4 (Erde) | Die Welt sieht von der Seite wie eine Scheibe aus |
| Diagonale der Zellen | Hash `Gelaende.Diagonale(i, j)` entscheidet, wie jede Zelle in zwei Dreiecke geteilt wird | `Gelaende.cs` | `Hoehe()` rechnet exakt auf denselben Dreiecken wie das Mesh, Figuren schweben nicht |
| Steilheit | `Steil()` misst den Gradienten über ±0,4; Objekte werden nur bis `maxSteil = 0.9` gestreut | `SammeltestSzene.Streue()` | Keine Bäume an Klippen |

`Gelaende.cs` ist die Laufzeitkomponente: Felder `N`, `Zelle`, `Ursprung`, `Wasser = -0.45`, `Hoehen[]`; statisch `Gelaende.Aktiv`, `HoeheBei(p)`, `AufBoden(p)`.

## See, Fluss, Wasserspiegel

| Regel | Wert | Wo im Code | Wirkung |
|---|---|---|---|
| Wasserspiegel See/Fluss | `Wasser = -0.45` | `SammeltestSzene.cs`, `Gelaende.Wasser` | Alles unter −0,45 ist Wasser; Landtiere meiden Höhen unter `Wasser + 0.1` |
| See | Senke um `seeMitte = (−13, 10)` mit welligem Radius 5,2 ± 1,6 (Perlin); Boden bis −1,6 | `Form()` | Nordwesten der Insel |
| Fluss | Polylinie `flussGrund` von (−9,5, 10,5) über (2, 10,5), (7, 7), (13, −4), (20, −16) bis (27, −23); Rinne auf `Wasser − 0.6` innerhalb 0,9–2,8 Abstand | `Form()`, `FlussAbstand()`, `FlussPunkt(t)` | Entspringt dem See, fließt nördlich am Lager vorbei nach Osten ins Meer |
| Mündung | `Wasserspiegel()` senkt den Spiegel von −0,45 auf `Meer + 0.02` innerhalb 3–12 Einheiten vom Inselrand | `SammeltestSzene.Wasserspiegel()` | Der Fluss läuft ins Meer, ohne Stufe |
| Wasserfläche | eigenes Mesh über allen Zellen (Rasterweite 0,5), die unter den Spiegel reichen; Wellen ±0,04 aus Perlin; Submesh 0 See, Submesh 1 Fluss | `BaueWasser()`, `IstSee` (Abstand zur Seemitte < 9,5 und nicht im Flussbett östlich von +4,8) | Im Winter friert nur der See zu (siehe [[Wetter-und-Zeit]]) |
| Deckkraft | 0,72 (Fische darunter sichtbar) | `Jahresverlauf.WasserDeckkraft`, `Durchsichtig()` | halbdurchsichtiges URP-Lit |
| Ufer | `Ufer(von, richtung, bis = 12)` sucht in 0,2-Schritten den ersten Punkt mit Höhe > Wasser + 0,03 und < Wasser + 0,35 | `SammeltestSzene.Ufer()` | Schilf, Einbaum, Wasserstellen, Fischplätze und Biber stehen genau am Ufer |

## Meer und Strand

| Regel | Wert | Wo im Code | Wirkung |
|---|---|---|---|
| Meeresspiegel | `Meer = -1.0` | `SammeltestSzene.cs` | Strand liegt zwischen Meer und Wasser + 0,12 |
| Strand | Inselrand blendet über 9 Einheiten von `Meer − 0.7` auf Landhöhe; außerhalb fällt der Boden mit 0,1 je Einheit weiter | `Form()`, `RandAbstand()` | flacher Sandstrand, dann Meeresboden |
| Meerfläche | Scheibe Radius 235, Zellen 3, Perlin-Jitter ±0,06, Inselinneres ab `RandAbstand > 4` ausgespart; Deckkraft 0,92 | `BaueMeer()` | sichtbar bis zum Horizont, scheint nicht im See durch |
| Gezeiten | `Wellen.cs`: `Hub = 0.06`, `Periode = 9` s, plus 30 % Überlagerung bei 1,7 rad/s; bei Wind Hub × (1 + 1,5 · Windstärke) | `Wellen.Update()` | Die Wasserlinie am Strand wandert langsam |
| Treibgut | 9 Stück Totholz und 16 Kiesel/Steine im Ring 17–28 um die Mitte auf Höhe `Meer + 0,12 … + 0,55`, mindestens 2,5 vom Fluss | `Build()`, Abschnitt Strand | Strandschmuck |

## Himmel, Gestirne, Wolken

| Element | Wert | Wo im Code |
|---|---|---|
| Himmelskuppel | Low-Poly-Kugel von innen, Radius 220, 9 Breitenbänder (`HimmelRinge = 9`) × 28 Segmente von −12° bis 90°; je Band zwei Schattierungen (×1 und ×0,96) zufällig gemischt; Materialien `Himmel_<Band>_<Schatt>` mit Shader `Landschaft/Himmel` (unbeleuchtet, nebelfrei) | `BaueHimmel()`, `MatHimmel()` |
| Sonne | 12-eckige Scheibe Radius 10, Material `Himmel_Sonne`; vom Tagesverlauf auf Abstand 205 gesetzt | `BaueGestirne()`, `Tagesverlauf.Anwenden()` |
| Mond | 10-eckige Scheibe Radius 7, davor eine Schattenscheibe Radius 7,3 in Himmelsfarbe für die Phasen | `BaueGestirne()`, `Tagesverlauf.MondSchatten` |
| Sterne | 180 kleine Dreiecke (Größe 0,5–1,2) an der Kuppel bei Abstand 214, Elevation 8°–88° | `BaueGestirne()` |
| Wolken | 3 Formen aus 4–7 abgeflachten Icosphere-Klumpen (flache Unterseite), 12 Instanzen (`Anz(12)`), Höhe 19–27, Skalierung 1,1–2,1, Wolkenfeld Radius 48 | `BaueWolken()` |
| Wolkendrift | `Wolke.cs`: Tempo 0,15–0,3 Einheiten/s bei Windstille in Richtung (1, 0, 0,25); mit `Wetter.Aktiv` in Windrichtung und × `WolkenTempo = 1 + 5 · Windstärke`; verlässt eine Wolke das Feld, springt sie um 2 · Radius zurück | `Wolke.Update()` |

Die Farben von Kuppel, Licht, Nebel und Umgebungslicht setzt `Tagesverlauf.cs` jeden Frame, siehe [[Wetter-und-Zeit]].

## Weltobjekte: Setzen und Streuen

Alle Objekte werden auf Geländehöhe gesetzt, nur an Land, nicht zu steil, mit Mindestabstand und nie im Lager (`sperre`: Kreis Radius 4,8 um das Feuer).

| Regel | Wert | Wo im Code |
|---|---|---|
| Überlappung | `Setze()` prüft gegen `belegt` (Kreise mit Radius `Width · 0,5 · scale`) und rückt bis zu 12-mal vom Nachbarn weg (+0,25 Luft) | `SammeltestSzene.Setze()` |
| Streuen | `Streue(group, prefix, count, Rect, rf)` würfelt bis `count · 60` Versuche; Bäume Skalierung 0,8–1,25, zufällig gespiegelt, bis ±3,5° geneigt; anderes 0,9–1,1 | `Streue()` |
| Hindernisse für Figuren | `HindernisRadius()`: Bäume `Width · 0,11` (0,18–1,1), Beerenstrauch/Busch `Width · 0,42`, Schilf/Kaktus `Width · 0,3`, Gegenstände `Width · 0,35`, Steine/Totholz/Lager/Heilig `max(0,15; Width · 0,45)`, Gras/Tiere/Menschen 0 | `HindernisRadius()`, `Hindernisse.Fuege()` |
| Jahreszeiten-Halter | Modelle mit 4 Varianten bekommen einen Halter mit 4 Kindern (Fruehling, Sommer, Herbst, Winter), nur eins aktiv; `Jahresverlauf.Objekte` schaltet um | `Instanz()` |
| Beweglich | Bäume kommen in `Wetter.Baeume`, Gras/Trockengras/Kraut/Schilf/Farn in `Wetter.Pflanzen` (nicht statisch, wiegen sich im Wind); alles andere ist `isStatic` | `Beweglich()` |

### Was wo steht (Standardgröße, Rechteck = x, z, Breite, Höhe)

| Was | Menge | Wo |
|---|---|---|
| Lager | Lagerfeuer + Flamme_Mittel bei (0, 0); 3 Zelte (`Zelt_01`) im Radius 3,3 bei 150°, 205°, 255°, Eingang zum Feuer; je eine Fackel bei Radius 2,05 (Winkel + 14°); Holzstapel (2,7, −1,9); Trockengestell (−3,1, 2,3); Vorratsgrube (3,1, 1,6); Totem_02 (−4,7, −3,6); Beerenkorb (1,0, 1,1); Fellbündel (−2,2, 0,2) | Mitte |
| Nordwald | 40 Nadelbäume, 26 Laubbäume in (−24, 13, 48, 12); 2 Totbäume, 5 Totholz, 6 Baumstümpfe, 10 Farne, 8 Pilze | Nordrand |
| Ostwald | 22 Nadelbäume, 16 Laubbäume in (13, −24, 12, 37) | Ostrand |
| Wiese | 5 Laubbäume, 3 Nadelbäume, 2 Baumstümpfe einzeln in (−24, −24, 48, 48) | überall |
| Mammutbäume | 2 bei (15, 15) und (18, 10) | Nordosthügel |
| Beerenfelder | 3 Flecken bei (7,5, −6), (−8, −4,5), (4, 4,5); je 5 Beerensträucher im Radius 2,2, 2 Büsche, 3 Kräuter, 2 Pilze | ums Lager, diesseits des Flusses |
| Felsen | Felsplateau (−13, −12); Fels bei (−16, −8,5), (−14, −17), (14, −14,5); Feuerstein_01 (−11,5, −13,8) | Südwesthügel |
| Heilige Orte | Steinkreis (6, −16), Opferstein (9,5, −13), Monolith (−18, 3) | Südhügel, Westen |
| Steine | 12 Steine, 16 Kiesel überall | Insel |
| Gras | 480 Gras, 70 Trockengras, 30 Kraut überall (zuletzt, füllt Lücken) | Insel |
| See | 18 Schilf am Ufer, 3 Seerosen (Wassermaterial unsichtbar geschaltet), Fisch_01/02 als Deko, Einbaum am Strand Richtung Lager | Nordwesten |
| Fluss | 16 Schilf an beiden Ufern | Flusslauf |
| Zielmarken | leere Objekte unter „Zielmarken“: 3 Wasserstellen (Flussanteil 0,3/0,42/0,55, Lagerseite), 3 Fischplätze (Seeufer bei −40°, −15°, 10° zur Lagerrichtung), 3 Jagdplätze (−4, −10), (−2, −19), (−18, 7) | siehe [[Menschen]] |

## Große Welt (4×)

Menü **Landschaft → Sammel-Testszene groß (4×) erzeugen (neu)** ruft `Build(2f)` auf und schreibt `Sammeltest_Gross.unity`.

| Regel | Wert | Wo im Code |
|---|---|---|
| Faktor | `S = 2`: Kantenlänge 160 × 160, Raster 321 × 321 (rund 207 000 Dreiecke), vierfache Fläche | `Build()`: `N = 160·S + 1`, `Ursprung = −40·S` |
| Was mitwächst | Inselrand, Hügel, Fluss, Wälder, Herdenplätze, Felsen, Strand, Wolkenfeld (48·S), Meer (235·S), Himmelskuppel (220·S); Streuflächen über `Flaeche()`; Mengen über `Anz(n) = n·S²` | `Flaeche()`, `Anz()` |
| See | wächst nur mit `S^0,75` (`SeeGroesse`) | `SeeGroesse` |
| Was bleibt | Lager und Beerenfelder bleiben beim Feuer; Holz wird an den nächsten Bäumen geholt | `Build()` |
| Zusätzlich | 4 Außenhügel (22, −36; −32, 26; 4, 34; 36, 8), Südwald (40 Laub-, 30 Nadelbäume), Westwald (36 Nadel-, 20 Laubbäume), 24 Farne; weitere Herden (siehe [[Tiere]]) | `Form()`, `Build()` bei `S > 1` |
| Ergebnis laut Doku | 3280 Weltobjekte, 83 Tiere | `Modelle/README.md` |
| Kamera | Spielkamera statt Flugkamera, `Grenze = 40·S` | siehe [[Steuerung]] |

## Sichtfeld und Nebel des Krieges (`Sichtfeld.cs`, `NebelSchleier.shader`, `NebelSchleierBauer.cs`)

Der Stamm sieht nur, was seine Mitglieder gerade sehen; was er einmal gesehen hat, bleibt bekannt. Das gilt in der Szene und auf der Minikarte ([[Steuerung]]) gleichermaßen, beide lesen dieselbe Textur.

| Was | Regel | Werte | Code |
|---|---|---|---|
| Raster | `Aufloesung²` Zellen über dem Quadrat ±`Radius` um das Lager (gleich dem Minikartenradius) | 128 × 128, Radius 34 · S, Zelle ≈ 0,53 m (klein) bzw. 1,06 m (groß) | `Sichtfeld` |
| Zwei Schichten | `entdeckt[]` bleibt, sobald ein Ort einmal gesehen wurde; `sichtbar[]` wird jeden Takt neu aus allen Mitgliedern berechnet | `Takt = 0,4` s | `Rechne()` |
| Wer sieht | jede `Person` im Umkreis `Sichtweite`, das Lager im Umkreis `Lagerradius` (von Anfang an bekannt) | Sichtweite 12 · √S, Lagerradius 20 · √S; weicher Rand über die äußeren 30 % | `Sieht()`, `Zeichne()` |
| Textur | Alpha je Zelle: 1 unbekannt, `Daemmerung` entdeckt ohne Sicht, 0 sichtbar; globale Shader-Textur `_Nebel`, Parameter `_NebelParam` = (Mitte x, Radius, Mitte z, Verwischung) | Daemmerung 0,55, Verwischung 5 Texel | `Shader.SetGlobalTexture` |
| In der Szene | Vollbild-Pass `Landschaft/NebelSchleier` (URP Full Screen Pass Renderer Feature am `PC_Renderer`, Einschubpunkt vor der Nachbearbeitung, braucht die Tiefentextur): je Pixel wird aus der Tiefe die Weltlage bestimmt, der Nebelwert gelesen und das Bild mit einem 5 × 5-Kasten um `nebel · Verwischung` Texel verwischt. Farben und Helligkeit bleiben, Unbekanntes wird nur unscharf; der Himmel bleibt scharf. Nur die Spielkamera (`Camera.main`) bekommt den Schleier, Porträt-, Kachel- und Minikartenkamera rendern scharf (`beginCameraRendering` setzt die Verwischung je Kamera) | | `NebelSchleierBauer.Einrichten()` legt Material und Feature einmalig an |
| Tiere | nur gezeigt, wo der Stamm gerade hinsieht (`Sichtbar > 0,25`); die Renderer der übrigen sind aus. Bäume, Steine, Pflanzen, Lager bleiben sichtbar, nur unscharf | | `Rechne()` |
| Abfragen | `Entdeckt(welt)` und `Sichtbar(welt)` 0 … 1 für Auswahl und Minikarte | | |

## Bodenplatten

Die Bodenplatten (`Boden_<Art>_<Jahreszeit>.fbx`, sieben Arten) sind Modelle für die Schauszene und den Katalog, siehe [[Objekte]]. Die Sammel-Testszene benutzt sie **nicht**; ihr Boden ist das oben beschriebene Höhenfeld-Mesh.

![Bodenplatten](../Modelle/Boden_Jahreszeiten.png)

## Schauszene „Landschaft“

`unity/Assets/Landschaft/Editor/LandschaftSzene.cs` baut `Assets/Landschaft/Szenen/Landschaft.unity` aus allen FBX: je Modell eine Reihe mit vier Jahreszeiten-Spalten, Gruppen mit Überschrift, Menschen je Altersklasse, Tiere/Steckteile/Gegenstände als Raster, rechts eine Probelandschaft 16 × 16 mit allen Elementen in der Sommer-Variante. Sie baut sich beim ersten Öffnen des Projekts selbst und nach jedem FBX-Import (`AssetPostprocessor`); von Hand über **Landschaft → Schauszene erzeugen (neu)** / **Schauszene öffnen**. Sie hat keine Spielregeln.

## Unklar

- Die Modelle-Doku nennt im Gelände-Absatz noch „Radius 23–27“, im Absatz „Inselrand“ aber 21–31; der Code hat 21–31. Das Gitter ist 80 × 80, die Insel selbst hat etwa 42–62 Durchmesser; der Rest ist Meeresboden.
- Der `Wasserspiegel()` senkt sich zur Mündung, `Gelaende.Wasser` bleibt aber konstant −0,45; Figuren und Tiere prüfen nur gegen diesen festen Wert.
