# Tiere

Die Tiere der Unity-Szene sind FBX-Figuren aus `unity/Tools/Blender/tiere.py` (Ordner `Assets/Landschaft/Tiere/`, Fische unter `Assets/Landschaft/Wasser/`). In der Sammel-Testszene steuert sie die Komponente `Streuner.cs`; sie streifen in Herden, fliehen vor Menschen oder jagen sie.

![Übersicht](../Modelle/Tiere_Uebersicht.png)
![Hirsch von vier Seiten](../Modelle/Hirsch_vier_seiten.png)
![Mammut von vier Seiten](../Modelle/Mammut_vier_seiten.png)
![Posen Rentier](../Modelle/Tiere_Posen_Rentier.png)
![Posen Mammut](../Modelle/Tiere_Posen_Mammut.png)
![Posen Wolf](../Modelle/Tiere_Posen_Wolf.png)
![Posen Vögel](../Modelle/Tiere_Posen_Voegel.png)

Zum Vergleich ein KI-Bild derselben Vorgabe (ElevenLabs, gpt-image-2.5), laut Doku „Anregung für eine spätere Überarbeitung“, nicht das Spielmodell:
![Hirsch ElevenLabs](../Modelle/Hirsch_vier_seiten_elevenlabs.png)

*Konzeptbilder:* ![Mammut](../Elemente/03-tiere/01-mammut.png) ![Rentiere](../Elemente/03-tiere/04-rentiere.png) ![Steinadler](../Elemente/03-tiere/05-steinadler.png) ![Höhlenbär](../Elemente/03-tiere/07-hoehlenbaer.png) ![Rentierjagd](../Elemente/07-jagd/02-rentierjagd.png)

## Modelle: 18 Vierbeiner und 3 Vögel

| Modell | Schulterhöhe real (Einheiten) | Besonderheit | In der Testszene |
|---|---|---|---|
| Mammut, Mammut_Kalb | 3,0 / 1,2 m (1,2 / 0,48) | Buckel, Rüssel mit drei Knochen (Trunk1–3), gebogene Stoßzähne | je 1 (große Welt +2 / +1) |
| Wollnashorn | 1,8 m (0,72) | zwei Hörner, Buckel | nein |
| Wisent, Auerochse | 1,8 / 1,6 m (0,72 / 0,64) | Buckel und Bart bzw. lange Hörner | nein |
| Rentier | 1,1 m (0,44) | Geweih als Facetten | 5 (große Welt +6) |
| Hirsch | 1,25 m (0,5) | Geweih | 2 (große Welt +3) |
| Riesenhirsch | 1,9 m (0,76) | Geweih | nein |
| Wildpferd | 1,35 m (0,54) | Stehmähne, Aalstrich | 3 (große Welt +4) |
| Wildschwein | 0,85 m (0,34) | Hauer, Borstenkamm | 2 (große Welt +3) |
| Hase | 0,30 m (0,12) | sitzend, lange Ohren | 4 (2 + 2; große Welt +3) |
| Hoehlenloewe, Saebelzahnkatze | 1,2 / 1,0 m (0,48 / 0,4) | Pranken, Säbelzähne | große Welt: 2 Löwen, 1 Säbelzahnkatze |
| Hoehlenbaer | 1,5 m (0,6) | Pranken, Buckel | 1, beim Felsplateau |
| Wolf | 0,8 m (0,32) | Pranken, Rute | 2 (große Welt +3) |
| Hund | 0,5 m (0,2) | | 1 |
| Biber, Otter | 0,30 / 0,25 m (0,12 / 0,1) | flacher Schwanz bzw. lang | 2 / 2 |
| Steinadler | 0,75 m (0,3) | Vogelskelett | 1 (kreisend) |
| Gans | 0,80 m (0,32) | Vogelskelett | 3 (große Welt +4) |
| Ente | 0,38 m (0,15) | Vogelskelett | 7 (5 See, 2 Fluss) |
| Fisch_01/02/03 (Forelle, Lachs, Hecht) | 0,22 / 0,32 / 0,40 lang | Skelett Root/Body/Tail | große Welt 18 (12 See, 3 + 3 Fluss) plus 2 Deko-Fische |

Maßstab: 0,4 Einheiten je Meter (der Mensch ist 0,68 Einheiten für 1,70 m); `tiere.py` skaliert Mesh und Skelett nach `SCHULTER` auf die reale Schulter- bzw. Standhöhe. Summe in der großen Welt (Standard): 87 Tiere. Materialien tragen das Tier als Suffix (`Fell_Rentier`). `Tiere_Jahreszeiten.farben.json` enthält Winterfell für Hase (weiß), Rentier, Wolf, Wildpferd, Hirsch, Mammut, Höhlenbär; in der Testszene wird es nicht umgeschaltet (Tiere sind Einzelmodelle).

### Skelette und Clips

| Gruppe | Knochen | Clips |
|---|---|---|
| Vierbeiner | Root, Hips, Spine, Neck, Head, (Trunk1–3 beim Mammut), Tail, je Bein UpperLeg, LowerLeg, Foot (Left/RightFront, Left/RightBack) | Stehen, Laufen (Diagonalgang), Rennen (Galopp), Fressen, Liegen, Angriff (Pflanzenfresser: Kopf-runter-Sturm; Raubtiere: Sprung) |
| Vögel | Root, Body, Head, Tail, L/RWing, L/RLeg | Stehen, Laufen, Fliegen |
| Fische | Root, Body, Tail | Schwimmen, Springen |

## Meshy-Modelle (seit 13.12.2026)

Elf Vierbeiner gibt es jetzt in beiden Geschlechtern als Modell von [Meshy](https://www.meshy.ai) (Bild zu 3D aus vier Ansichten), gebunden an das Vierbeiner-Skelett von `tiere.py`, mit allen sechs Clips und Textur: **Mammut, Rentier, Hirsch, Wildpferd, Wildschwein, Hase, Höhlenbär, Wolf, Hund, Biber, Otter** (`Assets/Landschaft/Tiere/<Art>_M.fbx` und `<Art>_W.fbx`, Textur `<Art>_M_textur.png` daneben). Die gebauten Modelle aus `tiere.py` bleiben für alle anderen Arten (Wollnashorn, Wisent, Auerochse, Riesenhirsch, Höhlenlöwe, Säbelzahnkatze, Mammut_Kalb, Vögel, Fische).

![Größen im Spiel: Mann, Frau, die 22 Meshy-Tiere, zuletzt Mammutkalb und Höhlenlöwe aus tiere.py](../Modelle/Tiere_Meshy_Groessen.jpg)
![Alle Meshy-Tiere in den sechs Clips](../Modelle/Tiere_Meshy_Posen.jpg)
![Meshy-Tiere, Übersicht](../Modelle/uebersicht_meshy_tiere.jpg)

**Herden:** `SammeltestSzene.Variante(art, i)` nimmt `<Art>_M` für das erste Tier einer Gruppe (Leittier) und wechselt dann ab (M, W, M …), wenn es beide Modelle gibt; sonst das gebaute Tier. Biber und Otter am Wasser wechseln ebenso. In der großen Welt stehen damit 54 Meshy-Tiere. Namen und Verhalten hängen an der Art (`Hirsch_M` ist ein Hirsch: Laut, Beschreibung, Fluchtwerte), nicht am Modell. Die Jahreszeitenfarben (`Tiere_Jahreszeiten.farben.json`, Winterfell) gelten für die texturierten Modelle nicht. Mit dem Schalter „Modelle: Low-Poly“ im Einstellungsfenster zeigt jedes Meshy-Tier wieder das gebaute Tier seiner Art (Kind `LowPoly`, spielt denselben Clip).

**Vorlagen:** je Tier ein Bild mit vier Ansichten (vorn, links, hinten, rechts) im Low-Poly-Stil, ElevenLabs gpt-image-2.5 (341 Credits je Bild, 56 Bilder: 14 Arten × Männchen, Weibchen und zwei Jungtier-Entwürfe). Gewählt sind die Erwachsenen beider Geschlechter und je Art ein Jungtier (`unity/Tools/Meshy/tiere/vorlagen/auswahl.json`); die Jungtiere und die Vögel (Steinadler, Gans, Ente) warten auf neue Meshy-Credits.

![Vorlagen, Übersicht der 42 gewählten Figuren](../Modelle/Vorlagen/uebersicht_tiere.jpg)

**Ablauf** (Werkzeuge siehe [[Werkzeuge]]):

1. `Meshy/ansichten_raster.py` zerlegt das 2×2-Bild in vier quadratische Ansichten (768 px). Es schneidet an der leersten Fuge statt in der Bildmitte, weil die Seitenansichten breiter als das halbe Bild sind, und stellt alle vier auf denselben Maßstab, Füße 5 % über dem Rand.
2. `Meshy/tiere/meshy_tiere.py` startet „Multi-Image to 3D“ (meshy-7.1, Textur meshy-7, Dreiecke, 7 000 Flächen, kleine Tiere 4 000; 30 Credits je Modell, höchstens 10 Aufträge gleichzeitig). `meshy_tiere_warten.py` holt die GLB-Dateien.
3. `Blender/meshy_tiere_binden.py` baut das Tier der Art aus `tiere.py` (Skelett, Clips), misst daran Fußpunkte und Schnauze, ersetzt das Netz durch das Meshy-Netz und verschiebt die Knochen stückweise linear auf dessen Beine, Schnauze und Schwanzende. **Maßstab:** der Rücken in der Rumpfmitte (nahe der Wirbelsäule, damit ein Geweih über dem Rücken nicht zählt) wird so hoch wie die reale Schulterhöhe aus `SCHULTER` (0,4 Einheiten je Meter). Ein erster Lauf skalierte nach dem Beinabstand; Meshy stellt die Beine enger, die Tiere waren 35 % zu groß. Gewichte automatisch; scheitert das (Hase_W, Biber_M), bekommen die Ecken Gewichte nach dem Abstand zu den zwei nächsten Knochen. Textur 1 024 px (Hase, Biber, Otter 512).

Gemessen in Unity (höchster Punkt, Ruhepose): Mann_01 0,65 · Mammut 1,36 · Hirsch_M mit Geweih 0,87, Hirsch_W 0,72 · Rentier 0,75 / 0,65 · Wildpferd 0,73 · Höhlenbär 0,64 · Wolf 0,42–0,45 · Wildschwein 0,38 · Hund 0,30 · Hase 0,20 · Biber, Otter 0,13–0,15.

Kosten: 22 Modelle × 30 = 660 Meshy-Credits (übrig rund 25 bis zur Aufladung am 13.01.2027), Vorlagen rund 19 100 ElevenLabs-Credits.

## Herden in der Sammel-Testszene

Aufgesetzt mit `SammeltestSzene.Herde(name, count, mitte, radius, tempo, ruhe, ruheMin, ruheMax)`. Jede Herde teilt eine Liste `Gruppe`; das erste Tier ist `Leittier`.

| Herde | Anzahl | Mitte (Standardwelt) | Radius | Tempo (Einh./s) | Ruheclips | Ruhe (s) | Art (`Wesen`) |
|---|---|---|---|---|---|---|---|
| Rentier | 5 | (−4, −10) | 3,2 | 0,6 | Stehen, Fressen, Fressen | 2–6 | Beute |
| Wildpferd | 3 | (−2, −19) | 3 | 0,8 | Stehen, Fressen, Fressen | 2–6 | Beute |
| Hirsch | 2 | (9,5, 12) | 2,5 | 0,6 | Stehen, Fressen | 2–6 | Beute |
| Wildschwein | 2 | (−18, 7) | 2 | 0,5 | Stehen, Fressen, Fressen | 2–6 | Beute |
| Mammut | 1 | (−9, −17) | 3 | 0,35 | Stehen, Fressen | 2–6 | Beute, `Scheu = 2,5` |
| Mammut_Kalb | 1 | (−9, −17) | 3 | 0,4 | Stehen, Fressen | 2–6 | Beute, `Scheu = 2,5` |
| Wolf | 2 | (−18, −6) | 2,5 | 0,7 | Stehen, Liegen, Stehen | 2–6 | **Raubtier** |
| Höhlenbär | 1 | (−20, −15) hinter dem Felsplateau, feste Lage | 3 | 0,45 | Stehen, Liegen, Fressen | 4–10 | **Raubtier**, Einzelgänger |
| Hase | 2 + 2 | Beerenfelder 1 und 2 | 2,8 | 0,9 | Stehen, Fressen | 1–4 | Beute |
| Gans | 3 | (−8, 5,5) | 2 | 0,35 | Stehen | 2–6 | Beute |
| Hund | 1 | (1,5, −2,2) im Lager | 2,5 | 0,7 | Stehen, Liegen | 2–6 | Gleichgültig |

Große Welt (`S > 1`) zusätzlich: Rentier 6 (24, −30; r 4), Hirsch 3 (−30, −22; r 3), Wildpferd 4 (34, 10; r 3,5), Wildschwein 3 (−36, 24; r 2,5), Mammut 2 + Kalb 1 (−26, −30; r 4), Wolf 3 (30, 32; r 3), Höhlenlöwe 2 (−40, −8; r 4), Säbelzahnkatze 1 (38, −20; r 3), Hase 3 (16, −14; r 3), Gans 4 (−22, 36; r 2,5). Die Standardherden rücken mit `· S` nach außen.

Je Herdentier: `Koerper = clamp(Width · 0,3; 0,15–0,8)`, `Folgeabstand = clamp(radius · 0,6; 1,5–3)`, Startposition im Kreis `radius · 0,7` (nicht im Wasser), `Menschen` = Elternobjekt der Menschen.

### Wasser- und Flugtiere

| Tier | Anzahl | Ort | `Lebensraum` | Werte |
|---|---|---|---|---|
| Ente | 5 | See, Radius 3,5 | Wasser | Tempo 0,25; Ruhe Stehen 2–5 s; Drehen 90°/s; `Tiefe = 0,12`; Körper 0,15 |
| Ente | 2 | Flusspunkt 0,55, Radius 2,2 | Wasser | wie oben |
| Fisch_01–03 | 7 · `SeeGroesse` (S^0,75, große Welt 12) | See, Radius 3,8 · `SeeGroesse` (≈ 6,4) | Wasser | Tempo 0,35–0,65; keine Ruheclips (Ruhe 0,2–1,2 s); Gehclip Schwimmen; Drehen 160°/s; `Tauchen = −0,12` (unter der Oberfläche); `Tiefe = 0,3`; Körper 0,08 |
| Fisch_01–03 | 3 + 3 | Flusspunkte 0,3 und 0,75, Radius 2,5 | Wasser | wie oben |
| Biber | 2 | Seeufer | Beides | Tempo 0,4; Radius 3; Ruhe Stehen, Fressen 1,5–4 s; Körper 0,2 |
| Otter | 2 | Flussmündung (Punkt 0,08) | Beides | Tempo 0,55; Radius 3; sonst wie Biber |
| Steinadler | 1 | Mitte (0, 0), Radius 15 | – (fliegt) | `Hoehe = 8`; Tempo 2,4; Clips Fliegen; Drehen 45°/s |

## Verhalten: Streuner (`Streuner.cs`)

Grundzustandsfolge: **Ruhen → NeuesZiel → Gehen → (angekommen) Ruhen …**; überlagert von der Alarmfolge **Keiner → Flucht → Keiner** (Beute) bzw. **Keiner → Jagd → Angriff → Rueckzug → Keiner** (Raubtier). `Tut` liefert den Alarmzustand als Text.

### Ruhen und Streifen

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Ruhen | Wartezeit zufällig zwischen `RuheMin` und `RuheMax`; zufälliger Clip aus `Ruhe` | `Ruhen()` | Tiere stehen, fressen, liegen |
| Neues Ziel | zufälliger Punkt im Kreis: Leittier um `Mitte` mit `Radius`, Mitläufer um das Leittier mit `Folgeabstand`; bis 12 Versuche, bis `ZielErlaubt()` (Land: Boden > Wasser + 0,1; Wasser: Boden < Wasser − `Tiefe`); Clip `Gehen` | `NeuesZiel()` | Herde bleibt im Revier |
| Gehen | dreht mit `Drehen` (240°/s) zur Richtung aus `Hindernisse.Lenke()`; geht erst los, wenn der Winkel unter 40° ist („Tiere schwenken nicht seitwärts“); Schritt `Tempo · dt`; Position wird aus Hindernissen gedrückt und mit `AufHoehe()` gesetzt | `Update()` | |
| Angekommen | Abstand < 0,06 → Ruhen (Vögel: sofort neues Ziel) | | |
| Eingekeilt | wird der Abstand 4 s lang nicht kleiner → Ruhen bzw. neues Ziel | `stockt > 4f` | niemand bleibt ewig vor einem Felsen stehen |
| Landtier vor Wasser | liegt der nächste Schritt unter Wasser + 0,05 → Ruhen (neues Ziel später) | `Lebensraum == Land` | Rentiere bleiben vor dem Ufer stehen |
| `Radius <= 0` oder `Tempo <= 0` | nur Ruheclips, keine Bewegung | | |

**Lebensraum** (`enum Raum`): `Land` (Boden; Wasser ist Hindernis), `Wasser` (Höhe = Wasserspiegel + `Tauchen`; Ziel muss `Tiefe` tief sein), `Beides` (Höhe = max(Boden, Wasser − 0,08); alles erlaubt). **Fliegen**: `Hoehe > 0` setzt Ruhe auf 0, Gehclip auf Fliegen (falls vorhanden), Ziele im Ring 60–100 % des Radius, keine Hindernisse; der Adler kreist ohne Pause.

### Gruppen: Leittier und Mitläufer

| Regel | Werte | Code |
|---|---|---|
| Mitläufer suchen Ziele um das Leittier | `Folgeabstand` 1,5–3 | `NeuesZiel()` |
| Abgehängt | ruhender Mitläufer, dessen Leittier weiter als `Folgeabstand · √2,5` entfernt ist, bricht die Ruhe ab und zieht hinterher | `Update()`, `abgehaengt` |
| Laufendes Ziel neu ausrichten | ist das Ziel weiter als `2 · Folgeabstand` vom Leittier weg, wird ein neues Ziel gesucht | `Update()` |
| Gemeinsamer Alarm | flieht ein Tier der `Gruppe`, fliehen alle Beutetiere der Gruppe vor demselben Menschen (`Bedrohung`); jagt ein Wolf, jagt das Rudel mit (wenn seine `pause` abgelaufen ist) | `Reagiere()`, Fall `Alarm.Keiner` |

### Beute: Flucht vor Menschen

Gilt nur für `Art == Beute`, Landtiere, nicht Flieger (`Reagiere()` bricht sonst ab).

| Schritt | Werte | Folge |
|---|---|---|
| Auslöser | nächster Mensch näher als `Scheu` (4; Mammuts 2,5) | Alarm Flucht, `alarmRest = 2,5`, Clip Rennen |
| Flucht | `Renne()` weg vom Menschen (plus 0,4 Anteil Richtung Revier-Mitte) mit **2,2-fachem Tempo**; der nächste Mensch in `Scheu · 2,2` bleibt die Bedrohung | Tier rennt um Hindernisse, nicht ins Wasser |
| Ende | Abstand größer als `2 · Scheu`, **oder** `Renne()` kommt nicht weiter (Wasser), **oder** länger als 8,5 s (`alarmRest < −6`) | zurück zu Ruhen; danach ziehen die Tiere über normale Ziele ins Revier zurück |

### Raubtiere: Jagd auf Menschen

Vier Arten sind Raubtiere (`Wesen.Raubtier`); ihre Jagdwerte setzt der Szenenbauer aus der Tabelle `SammeltestSzene.Raubtiere`:

| Art | Jagdweite (m) | Jagdtempo (× Tempo) | Verletzung je Biss | Pause nach Angriff (s) | längste Jagd (s) | Vorkommen |
|---|---|---|---|---|---|---|
| Wolf | 9 | 2,0 | 0,20 | 15 | 12 | Rudel 2 (Standard) und 3 (große Welt) |
| Höhlenbär | 7 | 1,4 | 0,45 | 25 | 9 | 1 Einzelgänger am Felsplateau (beide Welten) |
| Höhlenlöwe | 11 | 2,2 | 0,35 | 20 | 10 | Paar im Westen (große Welt) |
| Säbelzahnkatze | 8 | 2,4 | 0,40 | 20 | 7 | 1 Lauerjäger im Osten (große Welt) |

| Schritt | Werte | Folge |
|---|---|---|
| Auslöser | `pause <= 0` und nächster Mensch in `Jagdweite`, der **nicht** am Feuer steht | Alarm Jagd, `alarmRest = Jagddauer`, Clip Rennen |
| Jagd | `Renne()` auf den Menschen mit `Jagdtempo`; Abbruch (→ Rückzug), wenn der Mensch ans Feuer kommt, die Jagddauer abläuft oder der Weg versperrt ist | |
| Angriff | bei Abstand < 0,9: Clip Angriff (sonst Rennen), 2,6 s, dreht sich zum Opfer | nach 1 s Anlauf der **Biss**: ist das Opfer noch näher als 1,3 m, steigt seine `Person.Verletzung` um `Schaden` (siehe [[Menschen]], Verletzung); höchstens ein Biss je Angriff |
| Rückzug | Clip Gehen mit 1,4-fachem Tempo Richtung `Mitte`, bis Abstand < `Radius · 0,6`, höchstens 10 s; `pause = Angriffspause` | danach normales Streifen; so lange keine neue Jagd |
| Gruppe | jagt ein Tier der Gruppe, jagen alle Raubtiere der Gruppe mit (Wolfsrudel, Löwenpaar) | `Gruppe`, `Bedrohung` |
| Hund | ein Hund näher als `Hundschreck = 2,5` beendet Jagd und Angriff (Rückzug) und vertreibt auch ein Raubtier, das gerade nicht jagt (seit 13.12.2026), außer beim Höhlenbär; Beute flieht vor dem Hund wie vor einem Menschen | | `Hund.Nah()` |
| Sicheres Lager | Wildtiere (alle außer dem Hund, am Boden) betreten die Schutzzone um brennende Feuer und Fackeln nicht: Ziele dort werden verworfen, ein Schritt hinein (`BetrittLager`) kehrt um (`Ruhen`) bzw. stoppt Jagd und Flucht (`Renne` → false: Jagd → Rückzug, Flucht → Ruhen). Die sechs Fackeln im Ring (Radius 5,2) spannen mit `Feuerschutz = 4,5` eine geschlossene Zone bis etwa 9,7 um das Lager, solange sie brennen (Abend bis Morgen; tagsüber nur das Lagerfeuer, Radius 4,5). Ohne Holz erlischt der Schutz | | `Streuner.Wild`, `BetrittLager()` |
| Zeltschutz | wer im Zelt schläft (`Person.ImZelt`), wird von `NaechsterMensch()` übergangen: unerreichbar | | `Streuner.NaechsterMensch()` |
| Feuerschutz | `AmFeuer(p)`: irgendein `Feuer` in `Feuer.Alle` mit `Brennt` (Glut > 0,3) näher als `Feuerschutz = 4,5` | Lagerfeuer und sechs Fackeln schützen das Lager; ist das Holz aus und das Feuer zu Glut gesunken, fällt der Schutz weg |

Die Meldung „… wurde von Höhlenbär angegriffen“ landet in `Stamm.Meldungen` (letzte 20) und in der Konsole. Modelle ohne Einsatz: Wisent, Wollnashorn, Riesenhirsch und Auerochse liegen fertig im Ordner `Tiere`, stehen aber in keiner Szene.

Der **Hund** (`Gleichgueltig`) reagiert nicht auf Menschen. Enten, Fische, Biber, Otter und der Adler reagieren nicht (kein Land-Lebensraum bzw. Flieger), auch wenn ihnen `Art` zugewiesen wäre; in der Szene bleiben sie `Gleichgueltig`.

### Rennen (`Renne()`)

Ziel 3 Einheiten voraus in Richtung r, Lenken um Hindernisse mit 1,5-facher Drehgeschwindigkeit, Schritt `Tempo · faktor · dt`; liefert false, wenn der nächste Punkt unter Wasser + 0,05 läge (Landtier rennt nicht ins Wasser).

## Der Hund (`Hund.cs`)

Hunde waren in der Steinzeit schon domestiziert (für die Zeit vor 21 000 Jahren eine frühe Annahme: sichere Haushunde gibt es erst seit etwa 15 000 Jahren, siehe [[Steinzeit-Leben]]): der Wolf wurde im späten Jungpaläolithikum zum Hund, der Hund von Bonn-Oberkassel wurde vor rund 14 200 Jahren zusammen mit zwei Menschen bestattet. Der Hund der Testszene gehört zum Stamm und hat drei Aufgaben, geprüft in dieser Reihenfolge jeden Frame:

| Lage | Auslöser | Verhalten | Werte |
|---|---|---|---|
| Verteidigung | ein Raubtier jagt oder greift an, oder kommt dem Lager näher als `Wachradius` | rennt ihm entgegen (`Renntempo` 2,2, auf dem A*-Weg der `Wegsuche` um Zelte, Feuer und Felsen herum; neu gesucht, wenn das Ziel 1,5 m wandert oder alle 3 s), bleibt auf `Stellabstand` stehen, wendet sich ihm zu und bellt (Angriff-Clip alle 1,2 s). Das Raubtier bricht Jagd und Angriff ab oder zieht ab, wenn es nur herumsteht, sobald ein Hund näher als `Hundschreck = 2,5` ist (`Rueckzug`); nur der Höhlenbär lässt sich nicht beeindrucken | Wachradius 14, Stellabstand 1,4 |
| Jagd | ein Sammler mit Aufgabe „Tiere jagen“ ist unterwegs (`Hin` oder `Arbeiten`) und höchstens `Jagdweite` vom Lager entfernt | folgt dem nächsten Jäger schräg hinter ihm (`Folgeabstand` 1,8; ab 6 m im Rennen). Beute flieht auch vor dem Hund (`Hund.Nah(p, Scheu)`); ist beim Zuschlagen ein Hund näher als 6 m, bringt der Gang **1 Fleisch mehr** (`Sammler.mitHund`) | Jagdweite 60 |
| Lager | sonst | streift zwischen Feuer und Fackelring umher (Ring 1,5–4,5), liegt 3–9 s, steht wieder auf | Tempo 0,9 |

Der Hund ist kein Wildtier: ihn hält der Fackelring nicht auf, er betritt das Lager frei. Im Auswahlfenster steht „Begleitet Rainer auf der Jagd“, „Stellt Wolf“, „Liegt am Lager“ oder „Streift ums Lager“.

## Hindernisse (`Hindernisse.cs`)

Register aller festen Hindernisse als Kreise (x, z, r) mit Raster (Zelle 2). `Fuege()` und `Entferne()` (gefällter Baum) zählen `Version` hoch, worauf die [[Menschen|Wegsuche]] ihre Raster neu baut; `Drin(p, rand)` prüft, ob ein Punkt in einem Hindernis liegt. `Lenke(p, ziel, koerper, ref seite, land)` liefert die Laufrichtung: Sichtweite `min(1,6; Abstand)`, Hindernis im Weg wenn seitlicher Abstand < r + Körper, Tangente plus 0,12 rad; steckt man schon im Kreis, seitlich hinaus; Wasser als Hindernis bei `land` (Probe 0,9 voraus, Radius 0,7 + Körper). `Schiebe(p, koerper)` drückt aus allen Kreisen (r + 0,6 · Körper) heraus. Tiere und Menschen sind selbst **keine** Hindernisse (`HindernisRadius` = 0), sie laufen durcheinander hindurch.

## Unklar

- Liegen-Clip bei den Meshy-Huftieren: die Vorderbeine strecken sich nach vorn (Pose aus `tiere.py`), Hufe ragen dabei leicht durch den Körper.

- Jagdplätze liegen in den Revieren von Rentier, Wildpferd und Wildschwein; da der Jäger die Herden nur aufscheucht, entsteht Fleisch ohne dass ein Tier stirbt.
