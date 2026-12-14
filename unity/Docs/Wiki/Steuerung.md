# Steuerung, Auswahl, Befehle und Minikarte (Unity-Sammel-Testszene)

In der Unity-Szene steuert der Spieler die Kamera, wählt Menschen mit der linken Maustaste aus und gibt ihnen mit der rechten Befehle; ohne Befehl handeln Menschen und Tiere von selbst. Beide Kameras nutzen das **neue Input System** (`UnityEngine.InputSystem`, `#if ENABLE_INPUT_SYSTEM`) und hängen an der Kamera „Kamera“ (Blickfeld 42°, Near 0,1, Far 500). Die aktive große Welt (`S = 2`, vierfache Fläche) bekommt die `Spielkamera`; die `Flugkamera` gab es nur in der stillgelegten kleinen Welt (`SammeltestSzene.Build()`: `S > 1` → Spielkamera). Die Minikarte unten rechts zeigt Zielpunkt und Blickrichtung der Spielkamera.

## Flugkamera (`Flugkamera.cs`, kleine Szene)

Freie Kamera; Startposition (−9; 7,5; −12) mit Blick auf (0,5; 0,3; 1,5) über das Lager.

| Eingabe | Wirkung | Werte | Code |
|---|---|---|---|
| W / S, Pfeil hoch / runter | vor / zurück in Blickrichtung | `Tempo = 6` Einheiten/s (Testszene setzt 6) | `Update()` |
| A / D, Pfeil links / rechts | seitwärts | | |
| E oder Leertaste | hoch | | |
| Q oder Strg (links) | runter | | |
| Umschalt (links/rechts) | schneller | × `Schnell = 3` | |
| Mausrad | Grundtempo ändern | × 1,15 je Raste, begrenzt 0,5–60 | |
| rechte Maustaste halten | umsehen; Cursor wird eingefangen und versteckt | `Empfindlichkeit = 0,12°` je Pixel; Neigung −89° … 89° | `UmsehenNurMitRechterMaustaste = true` |
| Mindesthöhe | Kamera bleibt `MinHoehe = 0,5` über Gelände und Wasserspiegel | `Gelaende.HoeheBei`, `Gelaende.Wasser` | nie unter den Boden |

Bewegung läuft mit `Time.unscaledDeltaTime` (unabhängig von der Spielzeit). Beim Deaktivieren wird der Cursor freigegeben.

## Spielkamera (`Spielkamera.cs`, große Welt 4×)

Blickt von oben schräg auf einen Zielpunkt `Ziel` am Boden, wie in einem Strategiespiel.

| Eingabe | Wirkung | Werte | Code |
|---|---|---|---|
| W A S D / Pfeile | schieben den Zielpunkt über die Karte, in Blickrichtung der Kamera | `Tempo = 18` Einheiten/s beim größten Abstand, nah nur 25 % davon (`Lerp(0,25; 1; Abstand)`) | `Update()` |
| Maus am Bildschirmrand | schiebt die Karte wie W A S D (Randscrollen); auch wenn die Maus über den Fensterrand hinaus geschoben ist; Ecken schieben schräg | Randstreifen `Randbreite = 8` px; nur mit Fensterfokus, nicht während eine Maustaste gedrückt ist (Auswahlrahmen, Drehen); `Randscrollen = false` schaltet es ab | `Rand()`, `Randrichtung()` |
| Umschalt | schneller | × `Schnell = 2,5` | |
| Q / E | drehen in 90°-Schritten um den Zielpunkt, weich animiert | `Drehtempo = 4` (exponentiell) | `sollDrehung ∓ 90` |
| Mausrad | Abstand zum Boden | × 1,2 je Raste; `MinAbstand = 6` … `MaxAbstand = 90`; `Zoomtempo = 6`. Am größten Abstand führt eine weitere Raste auf die Wanderkarte ([[Zoomkette]]) | |
| Neigung | **bleibt beim Zoomen fest** bei `Neigung = 50°`; nur die rechte Maustaste ändert sie (als Versatz `neigungVersatz`) | `Neigung`, `MinNeigung = 15°` … `MaxNeigung = 85°` | gleicher Blickwinkel in jeder Höhe |
| rechte Maustaste + Maus hoch/runter | Neigung von Hand | `Empfindlichkeit = 0,15°` je Pixel, begrenzt auf 15°–85° | `neigungVersatz` |
| rechte Maustaste + Maus links/rechts | Drehung frei | beim Loslassen rastet die Drehung auf das nächste 90° ein | `Mathf.Round(sollDrehung / 90) · 90` |
| Grenze | Zielpunkt bleibt im Quadrat `Mitte ± Grenze` | Testszene: `Mitte = (0, 0)`, `Grenze = 40 · S` (große Welt 80) | `Mathf.Clamp` |
| Geländehöhe | `Ziel.y = max(Geländehöhe, Wasserspiegel)` | | Zielpunkt folgt Hügeln |
| Mindesthöhe | Kamera nie tiefer als `MinHoehe` über Gelände und Wasser; falls doch, wird sie hochgeschoben und blickt weiter auf das Ziel (`LookAt`) | Szenenbauer: `MinHoehe = höchster Baum · 1,2`, `MinAbstand = max(6, MinHoehe)`; Konsole: „Spielkamera: höchster Baum x m, Mindesthöhe y m.“ | `Lege()` |
| Start | `Ziel = (0, 0, 0)`, `Abstand = 28`, `Drehung = 0` | `Build()` bei `S > 1` | |

Alle Bewegungen laufen mit `Time.unscaledDeltaTime`. `Ziel`, `Drehung`, `Abstand`, `MinAbstand` und `MaxAbstand` liest die Minikarte für ihren Keil und für die Drehung der ganzen Karte: Q/E (und die rechte Maustaste) drehen Karte und Himmelsrichtungen mit, die Blickrichtung zeigt auf der Karte stets nach oben.

## Minikarte (`Minikarte.cs`, `MinikarteBauer.cs`)

![Konzept der Minikarte](../Modelle/Minikarte_konzept_elevenlabs.png)

Runde Karte unten rechts auf der Leinwand der Statusleiste, gebaut nach dem Konzeptbild oben (`Docs/Modelle/Minikarte_konzept_elevenlabs.png`). Der Szenenbauer ruft `MinikarteBauer.Baue(leinwand, font, radius 34·S, kameraHoehe, spielKam, lager (0,0,0))` auf.

| Element | Was man sieht | Werte | Code |
|---|---|---|---|
| Lage und Größe | Kreis 210 px, Rand 14 px, Anker unten rechts, 16 px vom rechten und 14 px vom unteren Rand | `groesse = 210`, `rand = 14` | `MinikarteBauer.Baue()` |
| Karte | Luftbild der Insel, Norden oben (+z) | eigene orthografische Kamera senkrecht nach unten (Drehung 90°), `orthographicSize = Radius = 34 · S`, Höhe `clamp(höchster Geländepunkt + 2; 10–18,5)` (die Wolken ziehen in 30–40 Höhe), Hintergrund Meerblau (0,2; 0,42; 0,68), ohne Nachbearbeitung, Schatten und Kantenglättung; rendert in eine 512 × 512 `RenderTexture` | `Kartenkamera`, `Karte` |
| Kartentakt | die Kamera wird alle `Kartentakt = 6` s für genau einen Frame eingeschaltet; während ihres Renderns ist der Nebel (`RenderSettings.fog`) aus | Jahreszeiten, Schnee und Eis erscheinen mit bis zu 6 s Verzögerung | `Minikarte.Update()`, `VorKamera()`/`NachKamera()` |
| Nebel des Krieges | dieselbe Nebeltextur wie in der Szene ([[Welt]], Abschnitt Sichtfeld): Unbekanntes schwarz, schon Erkundetes, das gerade niemand sieht, halbdunkel (55 %), gerade Gesehenes klar | `Nebel.texture = Sichtfeld.Aktiv.Textur`, zugewiesen, sobald das Sichtfeld sie hat; ohne Textur bleibt das `RawImage` aus (sonst zeichnete es weiß) | `Minikarte.Update()` |
| Runde Maske | `Mask` mit weicher Scheibe (`Scheibe()`-Sprite 128 px) | | |
| Holzring | gemalter Ring aus einem gebogenen Ast mit Lederschnur, Kerben und Ockerpunkten (ElevenLabs, gpt-image; Original `unity/Tools/Minikarte/kompassring-elevenlabs.jpg`). `unity/Tools/kompassring.py` sucht Mitte und Bandkanten und legt das Band polar genau auf die Maße der Karte (innen 210/238 des Außenradius), 512 px mit Alpha: `Assets/Landschaft/UI/Minikarte/Kompassring.png`, ungetönt. Fehlt die Datei, zeichnet `Ring()` den alten Ring (256 px, Perlin-Maserung 0,85–1,0, Seilkanten 0,55, getönt 0,62/0,45/0,24). Der Ring dreht sich nicht mit, nur die Plaketten wandern | `Kompassring()`, `Ring()` | |
| Plaketten N, O, S, W | vier abgerundete Plaketten 22 × 22 (0,93; 0,86; 0,70) auf dem Ring, Schrift 13 fett dunkelbraun | oben N, rechts O, unten S, links W | `Plakette()` |
| Lagerpunkt | oranger Punkt 7 px (1; 0,6; 0,15) am Lager (0, 0) | `Lagerpunkt` | |
| Menschenpunkte | weiße Punkte 4 px für jede `Person` in `Person.Alle`, jeden Frame nachgeführt | `Punkte`, `Punktbild` | |
| Keil | heller Keil (weiß α 0,75, Spitze unten = Zielpunkt, Öffnung = Blickrichtung) an `Spielkamera.Ziel`, gedreht um `−Drehung`; Größe `Lerp(14; 40)` zwischen `MinAbstand` und `MaxAbstand` | nur, wenn eine `Spielkamera` vorhanden ist (große Welt); in der kleinen Szene mit Flugkamera fehlt der Keil | `Keil()`, `Spiel` |
| Abbildung | Weltposition → Karte: `x / Radius · halbeBreite`, `z / Radius · halbeBreite`, auf ±1 begrenzt | `Auf()` | |

Die Formen (Scheibe, Ring, Keil, Plakette, Kreis) werden einmal als PNG-Sprites nach `Assets/Landschaft/UI/Icons/` gezeichnet (`SpielstatusBauer.Form()`) und danach wiederverwendet.

## Auswahl mit der Maus (`Auswahl.cs`, `AuswahlBauer.cs`)

Linksklick wählt ein Stammesmitglied, ein Tier oder ein Weltobjekt; mit gedrückter linker Maustaste zieht man einen Rahmen, der alle Figuren darin wählt. Links erscheint ein Fenster mit Porträt und Angaben. Befehle gibt die rechte Maustaste (Abschnitt unten). Die Auswahl selbst zeigt, was ist.

| Was | Regel | Werte | Code |
|---|---|---|---|
| Klick auf Figur | die Figur (Person oder Tier), deren Bild dem Zeiger am nächsten liegt; ohne Collider, deshalb ein großzügiger Radius um die Figurenmitte (`position + Hoehe/2`) | `Trefferradius = 36` px | `Naechste()` |
| Tiere | nur wählbar, wo der Stamm gerade hinsieht (`Sichtfeld.Sichtbar > 0,25`); Kinder, die zwar einen `Streuner` tragen, zählen als Personen | | `Kandidaten()` |
| Klick auf Objekt | trifft der Klick keine Figur, wird das Weltobjekt gewählt, dessen Schirm-Umriss (projizierte Renderer-Bounds, 4 px Toleranz) den Zeiger enthält; bei mehreren das kleinste. Nur entdeckte Objekte (`Entdeckt > 0,25`), nicht Gelände, Wasser, Meer, Himmel, Wolken, Zielmarken, nichts über 40 m Breite | | `ObjektUnter()` |
| Rahmen | ab 6 px Mausweg erscheint ein weißer Rand ohne Füllung; beim Loslassen werden alle Figuren gewählt, deren Mitte im Rahmen liegt. Sind Menschen dabei, fallen Tiere heraus (ein Rahmen über eine gemischte Gruppe meint den Stamm) | Rand 1,5 px, α 0,85 | `ZeigeRahmen()`, `ImRahmen()` |
| Gesperrte Flächen | Klicks auf Leiste, Stammesbanner, Minikarte und das Auswahlfenster wählen nichts | `Gesperrt[]` | `UeberHud()` |
| Abwählen | Escape oder Klick ins Leere (Boden, Wasser, Gras, Kiesel, Schilf, Seerosen und Bodenplatten zählen als Leere); das Fenster verschwindet | `SchmuckNamen` | `Schmuck()` |
| Objektumriss | der Zeiger muss in einer Ellipse im Schirm-Rechteck des Objekts liegen, die leeren Ecken des Rechtecks zählen nicht | `ex² + ey² ≤ 1,15` | `ObjektUnter()` |
| Schnellauswahl | Taste **1** ganzer Stamm, **2** Männer (männlich, ≥ 18), **3** Frauen (weiblich, ≥ 18), **4** Kinder und Jugendliche (< 18); ebenso ein **Klick auf das Symbol Männer, Frauen oder Kinder in der Statusleiste** (`Spielstatus.Hinweis()`) | | `WaehleGruppe()` |
| Markierung | gelber flacher Ring am Boden, unbeleuchtet, keine gefüllte Scheibe. Menschen und Tiere: Kreisring 0,30–0,38 m (40 Segmente), bei Tieren × `clamp(Höhe · 1,4; 0,8–4)`. **Objekte: Ring außen um den Umriss** (innen halbe größte Breite + 0,12 m, 0,1 m breit, 48 Segmente), jeder Punkt 4 cm über dem Gelände, damit er am Hang nicht einsinkt; neu gebaut nur, wenn sich Objekt oder Umriss ändern. Beide Ringe zeigen mit der Fläche nach oben (vor dem 13.12.2026 nach unten, also von oben unsichtbar) | | `RingMesh()`, `Objektring()` |
| Fenster | links, vertikal mittig, 200 px breit, dunkel (α 0,9), Innenabstand 15 px, umrahmt vom **Holzrahmen** (vier mit Lederschnur gebundene Äste, Feuersteinspitzen an den Ecken; ElevenLabs, zugeschnitten mit `unity/Tools/auswahlrahmen.py` zu `UI/Auswahl/Rahmen.png`, 256 px, 9-Slice mit 34 px Ecken, `pixelsPerUnitMultiplier` 1,7, ragt 6 px über das Fenster), so passt er zu jeder Fenstergröße. Inhalt: Porträt 225 px hoch, **Kopfzeile „Name (Alter)“** (18 fett) mit Geschlechtszeichen (16 px, hellblaues ♂ bzw. rosa ♀), bei Menschen keine eigene Altersszeile; Gruppe (bei Menschen nur die Altersklasse); **Balken Tempo** (blau) und **Kraft** (orange) mit 38-px-Beschriftung; Verfassung mit Balken (grün ≥ 0,8, gelb ≥ 0,5, sonst rot), Tätigkeit (kursiv), darunter die **Aufgabenzeile** (10 pt, beige): bei Menschen zuerst, was vorgeht: „Aufgabe: Hält Nachtwache“, „Aufgabe: Nachtruhe“, „Aufgabe: Verteidigt das Lager“, „Aufgabe: Jagd auf Hirsch“; sonst „Strategie „Alle sammeln“: Pilze sammeln“, „Befohlen: …“ oder „Selbstständig: Beeren sammeln“, beim Handwerker „Handwerker am Feuer“; bei Objekten und Tieren, was sie bieten, schützen, heilen oder speichern | | `AuswahlBauer.Baue()`, `Auswahl.Aufgabenzeile()`, `Ziel.Angebot` |
| Porträt | eigene Kamera (FOV 28, ohne Nachbearbeitung, Hintergrund dunkelgrün) in eine 256 × 320-`RenderTexture`, nur eingeschaltet, solange etwas gewählt ist; Menschen von schräg vorn auf Kopf und Oberkörper (Abstand 1,5 · Höhe), Tiere von der Seite (2,6 · Höhe), Objekte von schräg oben, ganz im Bild (1,7 · größte Kante + 0,6 m) | | `Folge()` |
| Mehrfachauswahl | Porträt und Angaben der ersten Figur, darunter „n gewählt“ und ein Raster kleiner Porträtkacheln (3 je Reihe, 56 × 66 px, Holzrahmen, Name 8 pt darunter). Eine zweite Kamera (`Kachel-Kamera`, FOV 28, 96 × 112-Textur je Kachel) rendert reihum eine Kachel je Frame; die erste Kachel ist hell, die übrigen leicht gedimmt. Klick auf eine Kachel macht dieses Mitglied zum Hauptporträt (`Auswahl.KachelBei()` prüft das selbst, weil die Leinwand keinen `GraphicRaycaster` hat; bis 13.12.2026 tat der Klick nichts) | | `NeueKachel()`, `Folge()` |
| Namensschilder | liegen auf der Ebene „Namensschilder“ (vom Szenenbauer in den Projekteinstellungen angelegt, sonst „Ignore Raycast“); Porträt-, Kachel- und Minikartenkamera lassen diese Ebene weg, nur die Spielkamera zeigt die Namen | | `Person.Schildebene`, `AuswahlBauer.Schildebene()` |

Angebotszeile je Objekt (`Befehle.Beschreibung()`):

| Objekt | Zeile |
|---|---|
| Beerenstrauch, Pilze | Bietet: Beeren (2 je Gang) / Pilze (1 je Gang) |
| Kraut, Farn | Bietet: Kräuter (1 je Gang); Heilkraft: 1 Kraut heilt 0,2 Verletzung bei der Erholung am Feuer |
| Laubbaum | Bietet: Holz (3 je Gang, mit Faustkeil), Nüsse (2 je Gang) |
| Nadelbaum, Mammutbaum, Totbaum | Bietet: Holz (3 je Gang, mit Faustkeil) |
| Totholz, Baumstumpf | Bietet: Holz (2 je Gang, ohne Werkzeug) |
| Fels, Stein, Feuerstein, Kiesel | Bietet: Feuerstein (1, 70 %), Ocker (1, 20 %) |
| Lagerfeuer | Schutz 4,5 m, Heilung 5-mal schneller; **Holzlage:** Holz im Lager, Verbrauch (8 je Tag + 6 Fackeln je 1 je Nacht = 14), Reichweite, und ob es bis Sonnenaufgang durchbrennt (`Wirtschaft.HolzBisMorgen()`). Der Balken im Fenster zeigt Holz ÷ nötig bis zum Morgen (grün ≥ 80 %, gelb ≥ 50 %, rot) |
| Fackel | Schutz vor Raubtieren (4,5 m), Licht am Abend, 1 Holz je Nacht |
| Zelt | Schutz: Schlafplatz für 4, nachts sicher vor Raubtieren; Erholung: Verletzte heilen im Schlaf wie am Feuer; „Schläft hier: …“ mit den zugeteilten Namen und wie viele gerade drin sind. **Ein Klick auf ein Zelt wählt das Zelt als Hauptbild und seine Schläfer als Porträtkacheln** darunter, wie bei der Mehrfachauswahl (`Auswahl.MitBewohnern()`) |
| Speicher: Holzstapel, Trockengestell, Vorratsgrube, Beeren- und Pilzkorb, Wasserschläuche, Knochenhaufen, Werkplatz, Kräutergestell | „Vorrat: n % voll“, je Rohstoff eine Zeile mit Balken und „Bestand / Obergrenze“ (rot leer, gelb unter 25 %, grün), „Speichert: … / Hier laden ab: …“ ([[Lager]]) |
| Totem | Heiliger Ort: Festplatz, beim Feiern (F) tanzt der Stamm hier im Reigen |
| Steinkreis, Opferstein, Monolith | Heiliger Ort, ohne Wirkung |
| Beutetier | Bietet: Fleisch (2), Fell (1, 50 %), Knochen (1, 60 %) je Jagd, mit Speer |
| Raubtier | Gefahr: Jagdweite und Biss; meidet brennendes Feuer |
| Fisch | Bietet: Fisch (1, 80 %, mit Harpune) |

Was das Fenster zeigt:

| Gewählt | Name | Alter | Gruppe | Verfassung | Tätigkeit |
|---|---|---|---|---|---|
| Mensch | Name aus dem Pool ([[Menschen]]) | Jahre nach Modell: Kleinkind 2–4, Kind 6–11, Teen 13–17, Mann/Frau_01 20–31, _02 30–44, Alt 56–71 | Altersklasse (Kleinkind ≤ 4, Kind ≤ 11, Jugendlich ≤ 17, Erwachsen < 55, Alt) und Geschlecht | 1,0; −0,4 bei Hunger, −0,3 bei Durst des Stammes, −0,1 ab 55 Jahren, −0,05 bis 4 Jahre → Gut ≥ 0,8, Angeschlagen ≥ 0,5, sonst Schlecht | aus dem Sammler-Zustand (Unterwegs zur Arbeit, Arbeitet, Bringt die Beute heim, Lädt ab, Rastet, Geht schlafen, Schläft), „Stellt her: …“ beim Handwerker, sonst „Hält sich im Lager auf“ |
| Tier | Art aus dem Modellnamen (Mammutkalb erkannt) | „Tier“ | Raubtier, Beutetier oder Tier | immer Gut | Flieht, Jagt, Greift an, Zieht sich zurück, Folgt der Gruppe, Zieht umher |
| Objekt | Art aus dem Modellnamen (Beerenstrauch, Laubbaum, Fels, Zelt …) | Jahreszeiten-Gestalt (Frühling/Sommer/Herbst/Winter) oder Ganzjährig | Höhe und Breite in m | „Unversehrt“, kein Balken | „Sammelziel: Beeren (2 dabei)“, wenn Sammler das Objekt als Ziel haben (Ertrag aus `Sammler.Ertraege`, Zahl der gerade dorthin Unterwegsen); Feuer: „Brennt, wärmt und schützt“ bzw. „Fackel, brennt“; sonst „Teil der Landschaft“ |

## Befehle mit der rechten Maustaste (`Befehle.cs`)

Ein Rechtsklick (ohne Mausbewegung; mit Bewegung ist es der Kameraschwenk der [[Steuerung|Spielkamera]]) gibt allen gewählten Stammesmitgliedern mit `Sammler` einen Befehl. Handwerker nehmen keine Befehle an. Was der Befehl bedeutet, entscheidet das Getroffene:

| Rechtsklick auf | Befehl | Aufgabe (Clip, Dauer, Ertrag je Gang, Werkzeug, in der Hand) |
|---|---|---|
| Boden, Strand, Mensch, Raubtier, Zelt-fremdes Objekt | **gehen**: zum Punkt laufen und dort stehen bleiben („Wartet auf Befehle“); nach 15 s ohne neuen Befehl handelt die Person wieder selbstständig; nachts schlafen | mehrere verteilen sich im Kreis (Radius 0,5 m + 0,25 je 4 Personen) um den Punkt |
| Beerenstrauch | Beeren sammeln | Sammeln, 4 s, Beeren 2, Korb |
| Pilze | Pilze sammeln | Sammeln, 5 s, Pilze 1, Korb |
| Kraut, Farn | Kräuter sammeln | Sammeln, 4 s, Kräuter 1, Korb |
| Laubbaum, Nadelbaum, Mammutbaum, Totbaum | Baum fällen | Sammeln, 6 s, Holz 3, **braucht Faustkeil** (10 % Verschleiß je Gang) |
| Totholz, Baumstumpf | Holz sammeln | Sammeln, 4 s, Holz 2 |
| Fels, Stein, Felsplateau, Feuerstein, Kiesel | Feuerstein suchen | Sammeln, 6 s, Feuerstein 1 (70 %), Ocker 1 (20 %) |
| See oder Fluss (Gelände unter dem Wasserspiegel) | Wasser holen | Knien, 3 s, Wasser 4; Ziel ist eine neue Marke „Wasserstelle“ am Ufer |
| Meer (Gelände unter dem Meeresspiegel) oder Fisch | Fische fangen | Stehen, 9 s, Fisch 1 (80 %), Harpune; Marke „Fischplatz“ am Ufer |
| Beutetier | Tiere jagen | Jagen, 7 s, Fleisch 2, Fell 1 (50 %), Knochen 1 (60 %), **braucht Speer** (25 % Verschleiß), Speer; Marke „Jagdplatz“ dort, wo das Tier stand |
| Zelt, Feuer, Holzstapel, Trockengestell, Vorratsgrube, Totem, Fackel | heimkehren | gehen zum Lagerfeuer |

Regeln dazu:

| Was | Regel | Code |
|---|---|---|
| Ziele | das angeklickte Objekt und bis zu fünf gleichartige (gleicher Name vor dem `_`) im Umkreis von 10 m, nächste zuerst; der Sammler zieht danach zufällig zwischen diesen Zielen | `Gleichartige()`, `Umkreis` |
| Ufer | vom ersten Gewählten aus in Richtung Wasserpunkt bis zum letzten Landpunkt (Gelände ≥ Wasserspiegel + 0,05), in 25-cm-Schritten | `Uferstelle()` |
| Bodenpunkt | Strahl der Kamera, in 1-m-Schritten bis 600 m gegen die Geländehöhe, dann 12 Halbierungen | `Bodenpunkt()` |
| Übernahme | die Person gilt als befohlen (`Befohlen`) und wechselt die Aufgabe nicht mehr selbst ([[Menschen]], Selbstständiges Handeln); Ziele, Clip, Dauer, Ertrag, Werkzeugbedarf, Verschleiß und Abstand werden ersetzt; die Aufgabe steht im Fenster („Arbeitet – Beeren sammeln“). Ohne Werkzeug wartet der Mensch am Lager und versucht es alle 3 s wieder. Wer schläft oder sich am Feuer erholt, nimmt die Aufgabe erst danach auf | `Sammler.Uebernimm()` |
| Steckteile | jeder Sammler trägt Korb (linke Hand), Harpune und Speer (rechte Hand) als Steckteile; nur das der Aufgabe ist sichtbar, beim Gehen bleibt das letzte | `Steckteile`, `ZeigeSteckteil()` |
| Marke | gelber Ring am Zielpunkt, schrumpft in 0,8 s | `ZeigeMarke()` |
| Grenzen | Klicks auf Leiste, Banner, Minikarte und Fenster sind keine Befehle; ein Rechtsklick mit mehr als 6 px Bewegung ist ein Kameraschwenk | `Schwenkgrenze` |
| Umzug | ist das Lager abgebaut (Strategie „Lager abbauen“, [[Strategien]]), führt ein Rechtsklick auf den **Boden** den ganzen Stamm dorthin, auch ohne Auswahl; der Ring markiert den Zugpunkt. Ein Rechtsklick auf ein Objekt oder Tier bleibt ein Befehl an die Gewählten; ins Wasser geht es nicht | `Lagerumzug.Ziehe()` |

Was es nicht gibt: Befehle an Handwerker, an Tiere oder an mehrere Gruppen zugleich; Wegpunkte; Angriffe auf Tiere außerhalb der Jagdaufgabe. Kräuter sind ein Posten in der Leiste, haben aber noch keine Verwendung.

## Unklar

- Beim Befehl „gehen“ bleibt das letzte Steckteil in der Hand (eine Beerensammlerin trägt den Korb mit).
- Die Minikarte wird in beiden Szenen gebaut, der Keil braucht aber eine `Spielkamera`; in der kleinen Szene (Flugkamera) bleibt `Spiel` leer und der Keil steht unbewegt in der Mitte.
- `Sichtfeld.Sichtweite` (Aufdeckradius des Nebels, `12 · √S` ≈ 17 m) und `Person.Sichtweite` (45 m Namensschild) sind zwei verschiedene Dinge mit gleichem Namen.
