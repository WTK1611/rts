# Statusleiste und Stammesbanner (Unity-Sammel-Testszene)

Die Statusleiste ist eine Zeile am oberen Bildschirmrand (uGUI), das Stammesbanner ein Kasten unten mittig. Beides baut der Editor in `unity/Assets/Landschaft/Editor/SpielstatusBauer.cs` beim Szenenbau; zur Laufzeit füllt `unity/Assets/Landschaft/Scripts/Spielstatus.cs` die Zahlen aus dem `Stamm` ([[Wirtschaft]]) und zeigt beim Überfahren mit der Maus ein Hinweisfeld. Die Symbole rendert `SymbolBilder.cs` aus den 3D-Modellen (die gemalten Bilder des Webspiels sind abgeschaltet, `NutzeWebBilder = false`). Die Minikarte unten rechts hängt an derselben Leinwand, steht aber in [[Steuerung]].

## Aufbau der Leiste

| Element | Werte | Code |
|---|---|---|
| Leinwand | `Canvas` ScreenSpaceOverlay, `sortingOrder 10`; `CanvasScaler` ScaleWithScreenSize, Referenz 1600 × 900, `matchWidthOrHeight = 0` (immer auf die Bildschirmbreite gestreckt). Nach dem ersten Layout misst `Spielstatus.Anpassen()` den Platzbedarf der Leiste (+12) und hebt die Referenzbreite an, falls nötig, damit alle Gruppen in eine Zeile passen und kein Gruppentitel überdeckt wird | `SpielstatusBauer.Baue()`, `Spielstatus.Anpassen()` |
| Leiste | Bild oben, Höhe 60, Farbe (0,09; 0,07; 0,05; α 0,66); `HorizontalLayoutGroup` mit Padding 10/10/3/3, Abstand 7 | `Baue()` |
| Gruppen | vier Gruppen (Stamm, Lebensmittel, Rohstoffe, Hergestellt) mit Titel (Schrift 11, fett, Farbe 0,86/0,78/0,6, Mindestbreite = Textbreite + 2 beim Bau, zur Laufzeit von `Spielstatus.Anpassen()` auf Textbreite + 3 gesetzt) und dünnem Trennstrich (1 × 30, α 0,22) dazwischen | |
| Posten, links (Symbolspalte) | **Beschriftung über dem Symbol** (Schrift 9, Farbe 0,85/0,82/0,75, Höhe 10, Mindestbreite 34), darunter das Symbol 32 × 32 (`preserveAspect`; fehlt es, weißes Quadrat mit α 0,15), darunter der **Füllbalken** 32 × 3 (Hintergrund weiß α 0,18, Füllung farbig) | |
| Posten, rechts (Zahlen) | **Bestand** fett (Schrift 15, weiß) und direkt dahinter die **Obergrenze** gedämpft (Schrift 11, Farbe 0,65/0,63/0,58, Text „/40“), darunter die Bilanz (Schrift 10, fett, grün/rot, Mindestbreite 22) | |
| Hinweisfeld | Bild (0,07; 0,06; 0,05; α 0,94), Padding 10/10/7/8, Text 12 pt mit Rich Text, bevorzugte Breite 340, `ContentSizeFitter`; anfangs versteckt | |
| Schriftart | `LegacyRuntime.ttf`, alle Texte mit Schatten (1, −1, α 0,8) | `Schrift()` |

## Füllbalken und Obergrenzen

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Obergrenze | `Stamm.Obergrenze(schluessel)`: `Fest`, falls > 0, sonst `JePerson · max(1; Erwachsene + Kinder)`; 0 = keine Grenze (Männer, Frauen, Kinder) | `Stamm.cs`, Liste `Grenzen` aus `SpielstatusBauer.Grenzen` | mit 12 Menschen: Holz 120, Wasser 48, Beeren 60 … |
| Anzeige | Text „/Grenze“ hinter dem Bestand; Balken nur sichtbar, wenn Grenze > 0; Füllung `anchorMax.x = Bestand / Grenze` | `Spielstatus.Aktualisiere()` | |
| Farbstufen | Anteil < 40 % **grün** (0,45; 0,78; 0,35), < 75 % **gelb** (0,9; 0,8; 0,3), < 100 % **orange** (0,95; 0,6; 0,25), voll **rot** (0,9; 0,3; 0,25) | `BalkenGruen`, `BalkenGelb`, `BalkenOrange`, `BalkenRot` | ein Blick zeigt, was knapp und was voll ist |
| Überschuss verfällt | `Stamm.Fuege()` kappt den neuen Wert an der Grenze; was darüber hinausgeht, wird nicht gutgeschrieben und erscheint nicht in der Bilanz | `Stamm.Fuege()` | ein Sammler, der ins volle Lager liefert, hat umsonst gearbeitet |
| Hinweis bei vollem Vorrat | „Vorrat voll: mehr passt nicht ins Lager, Überschuss verfällt.“ in Orange (`#ffb347`) | `Spielstatus.Hinweistext()` | |

Die Werte je Person sind aus dem alten Webspiel übernommen (Kommentar in `SpielstatusBauer.Grenzen`), die festen Grenzen für Hergestelltes sind neu.

| Posten | Je Person | Fest | Grenze bei 12 Menschen |
|---|---|---|---|
| Holz | 10 | – | 120 |
| Wasser | 4 | – | 48 |
| Beeren | 5 | – | 60 |
| Pilze | 4 | – | 48 |
| Fleisch | 8 | – | 96 |
| Fisch | 4 | – | 48 |
| Nüsse | 4 | – | 48 |
| Honig | 2 | – | 24 |
| Feuerstein | 5 | – | 60 |
| Fell | 3 | – | 36 |
| Knochen | 3 | – | 36 |
| Ocker | 2 | – | 24 |
| Kräuter | 3 | – | 36 |
| Klingen | – | 12 | 12 |
| Speere | – | 8 | 8 |
| Faustkeile | – | 6 | 6 |
| Körbe | – | 10 | 10 |
| Zelte | – | 6 | 6 |
| Männer, Frauen, Kinder | – | – | keine |

Die Soll-Mengen des Handwerkers (Klingen 6, Faustkeile 4, Speere 6, Körbe 8, Zelte 5, [[Wirtschaft]]) liegen unter diesen festen Grenzen; er füllt also nie bis zur Grenze.

## Gruppen und Posten (`SpielstatusBauer.Zeilen`)

Jeder Posten: Schlüssel, Titel, Symbolquelle, Anfangsbestand, Hinweistext, Warnung.

| Gruppe | Posten (Schlüssel) | Symbol | Anfang | Warnung | Hinweistext (wörtlich) |
|---|---|---|---|---|---|
| Stamm | Männer (`Maenner`) | gerendert: Menschen/Mann_01 | gezählt | – | „Männer des Stammes: Jäger, Holzsammler, Fischer, Handwerker. Jeder Erwachsene isst 3 Mahlzeiten und trinkt 3 Wasser je Tag.“ + Namen |
| | Frauen (`Frauen`) | gerendert: Menschen/Frau_01 | gezählt | – | „Frauen des Stammes: Sammlerinnen, Wasserträgerin. Jede Erwachsene isst 3 Mahlzeiten und trinkt 3 Wasser je Tag.“ + Namen |
| | Kinder (`Kinder`) | gerendert: Menschen/Kind_M | gezählt | – | „Kinder: sammeln Nüsse, suchen Feuerstein oder spielen am Lager. Ein Kind isst 1,5 Mahlzeiten und trinkt 1,5 Wasser je Tag.“ + Namen |
| Lebensmittel | Fleisch | gerendert: Gegenstaende/Fleischstueck | 6 | Nahrung | „Fleisch von der Jagd auf Rentiere, Wildpferde und Wildschweine. Wird zuerst gegessen. Quelle: Jäger mit Speer, 2 je Jagd.“ |
| | Beeren | gerendert: Gegenstaende/Beerenkorb | 0 | Nahrung | „Beeren von den Sträuchern der drei Beerenfelder ums Lager. Quelle: Sammlerinnen mit Korb, 2 je Korb.“ |
| | Pilze | gerendert: Pflanzen/Pilze | 5 | Nahrung | „Pilze aus den Beerenfeldern und vom Waldrand. Quelle: Sammlerin, 1 je Gang.“ |
| | Fisch | gerendert: Gegenstaende/Fisch_Beute | 3 | Nahrung | „Fisch aus dem See, mit der Harpune gestochen. Quelle: Fischer am Ufer, 1 je Fang (nicht jeder Stich trifft).“ |
| | Nüsse (`Nuesse`) | gerendert: Gegenstaende/Nuesse | 9 | Nahrung | „Nüsse unter den Laubbäumen der Wiese. Quelle: Kind, 2 je Gang.“ |
| | Honig | gerendert: Gegenstaende/Honigwabe | 1 | Nahrung | „Honig aus wilden Bienenstöcken; selten und wird zuletzt gegessen. Quelle: keine in dieser Szene.“ |
| | Wasser | Drehkörper „Tropfen“ | 12 | Wasser | „Trinkwasser vom Fluss. Jeder Mensch trinkt täglich. Quelle: Wasserträgerin, 4 je Gang.“ |
| Rohstoffe | Holz | gerendert: Lager/Holzstapel | 24 | Holz | „Brennholz aus dem Wald. Das Lagerfeuer verbrennt 8 je Tag, nachts jede Fackel 1. Quelle: Totholz und Baumstümpfe sammeln, 2 je Gang; Bäume fällen mit Faustkeil, 3 je Baum.“ |
| | Feuerstein | gerendert: Gegenstaende/Feuerstein_Knolle | 7 | – | „Feuerstein-Knollen von den Felsen. Quelle: Jugendliche sucht an den Felsen, 1 je Gang (nicht immer fündig).“ |
| | Fell | gerendert: Gegenstaende/Fellbuendel | 4 | – | „Felle von der Jagd. Quelle: Jäger, 1 bei jeder zweiten Jagd.“ |
| | Knochen | Drehkörper „Knochen“ | 5 | – | „Knochen von der Jagd, für Schmuck und Werkzeug. Quelle: Jäger, 1 bei den meisten Jagden.“ |
| | Ocker | gerendert: Gegenstaende/Ocker | 2 | – | „Ocker-Farberde von den Felsen, für Bemalung und Höhlenmalerei. Quelle: Jugendliche an den Felsen, selten.“ |
| | Kräuter (`Kraeuter`) | gerendert: Pflanzen/Kraut_01 | 0 | – | „Heilkräuter von Kraut und Farn. Ein Schwerverletzter verbraucht eines und heilt sofort ein Stück. Quelle: Befehl „Kräuter sammeln“ (Rechtsklick auf Kraut oder Farn), 1 je Gang.“ |
| Hergestellt | Klingen | gerendert: Gegenstaende/Klinge | 3 | – | „Steinklingen, vom Handwerker aus Feuerstein geschlagen.“ |
| | Speere | gerendert: Menschen/Speer | 4 | – | „Speere für die Jagd. Ohne Speer bleibt der Jäger am Lager; bei jeder vierten Jagd zerbricht einer.“ |
| | Faustkeile | gerendert: Gegenstaende/Faustkeil | 2 | – | „Faustkeile zum Hacken. Wer einen Baum fällt, braucht einen; ab und zu geht einer kaputt.“ |
| | Körbe (`Koerbe`) | gerendert: Menschen/Korb | 3 (Parameter) | – | „Körbe der Sammlerinnen.“ |
| | Zelte | gerendert: Lager/Zelt_01 | 3 (Parameter) | – | „Zelte des Lagers.“ |

An jeden Hinweistext hängt `SpielstatusBauer.Hinweis()` automatisch an:

- für Posten mit Rezept (`Rezepte.Fuer(Schluessel)`): „Herstellen (Handwerker am Feuer): 1 Holz + 1 Klingen → 1 Speer, etwa 36 s. Vorrat bis 6.“ (Zutaten mit ihren Titeln aus der Leiste),
- für Rohstoffe, die in Rezepten vorkommen: „Gebraucht für: Speer (1), Korb (2), Zelt (4).“ (Beispiel Holz).

Rezeptwerte siehe [[Wirtschaft]].

## Symbole (`SymbolBilder.cs`, `SpielstatusBauer.Symbol()`)

| Regel | Werte | Folge |
|---|---|---|
| Gemalte Symbole | abgeschaltet (`NutzeWebBilder = false` in `SpielstatusBauer`): die handgemalten Bilder des alten Webspiels unter `Assets/Landschaft/UI/Webicons/` (holz, wasser, beeren, piltze, fleisch, fische, steine, felle) liegen noch bereit, die Leiste zeigt aber die Bilder der 3D-Modelle | `WebBilder`, `WebOrdner` |
| Gerenderte Symbole | alle Posten außer Wasser und Knochen: beim Szenenbau wird das Modell weit außerhalb der Szene auf eine eigene Ebene gestellt, mit Orthokamera von schräg vorn **zweimal** aufgenommen (vor Schwarz und vor Weiß) und daraus ein freigestelltes PNG mit Alpha berechnet; Figuren in Ruhepose | Dateien in `Assets/Landschaft/UI/Icons/<Modell>.png`, nur neu, wenn sie fehlen |
| Drehkörper | `SymbolBilder.Knochen()` für Knochen (kein Modell vorhanden); `Tropfen()` für Wasser | |
| Gezeichnete Formen | `SpielstatusBauer.Form(name, n, pixel)` malt Kreis, Scheibe, Ring, Keil, Plakette pixelweise und legt sie einmal als PNG-Sprite unter `UI/Icons/` ab (Banner-Punkte, Minikarte) | |
| Fehlt ein Sprite | Bildfarbe weiß mit α 0,15 | leeres Kästchen statt Symbol |

## Laufzeit (`Spielstatus.cs`)

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Aktualisierung | bei jedem `Stamm.Geaendert` und zusätzlich jede 1 s (`takt`), damit die Bilanz auch ohne neue Ereignisse altert | `Spielstatus.Update()`, `Aktualisiere()` | |
| Zahl | `Stamm.Wert(Schluessel)`; dahinter „/Grenze“, wenn eine Obergrenze gilt | | |
| Bilanz | `Stamm.Bilanz(Schluessel)` über 60 s; Text „+n“, „−n“ oder leer; Farbe `Plus` (0,55; 0,9; 0,45) bei ≥ 0, `Minus` (1; 0,5; 0,4) bei < 0 | | Zuwachs grün, Verbrauch rot |
| Füllbalken | Anteil Bestand/Grenze, Farbe nach Stufen 40/75/100 % | | siehe oben |
| Warnung Nahrung | Zahl in `Rot` (1; 0,35; 0,3), wenn `Stamm.Hunger` | `Warnung.Nahrung` an allen sechs Lebensmitteln | alle Lebensmittel werden rot, nicht nur das leere |
| Warnung Wasser | Zahl rot, wenn `Stamm.Durst` | `Warnung.Wasser` | |
| Warnung Holz | Zahl rot, wenn Bestand `== 0` | `Warnung.Holz` | unabhängig von der Wirtschaft |
| Mouse-over | `Mouse.current.position` (neues Input System, **ohne EventSystem**); erster Posten, dessen `Feld` den Punkt enthält, wird gezeigt; Feld erscheint unter dem Posten (6 px Abstand) und wird nach links geschoben, wenn es über den rechten Rand (8 px) hinausragte | `Hinweis()` | |
| Hinweistext | „**Titel**   Bestand n / Grenze   letzte Minute ±n“, dann der Erklärtext; dazu orange „Vorrat voll …“; rot (`#ff5a4c`): „Hunger: es gibt nichts mehr zu essen.“ / „Durst: das Wasser ist aufgebraucht.“ / „Kein Holz: das Feuer sinkt zu Glut zusammen.“; grün (`#8ee87a`): „<Name> stellt gerade her: <Rezept>“ mit dem Namen der Person (`Person.NameVon`), wenn ein `Handwerker.Aktuell` gleich dem Rezeptnamen des Postens ist; bei Männern, Frauen, Kindern zuletzt die **Namen aller Mitglieder dieser Gruppe**, alphabetisch, durch Komma getrennt | `Hinweistext()` | siehe [[Menschen]] |

## Stammesbanner (`SpielstatusBauer.Banner()`, `Spielstatus.Banner()`)

Kasten unten mittig (Anker unten Mitte, 14 px über dem Rand), Farbe (0,06; 0,07; 0,06; α 0,88), Padding 16/16/8/10, Abstand 10, Größe nach Inhalt. Die Chips sind kleine Kästen (Padding 8/8/4/4, Abstand 5) mit Punkt oder Symbol und Text.

| Element | Was man sieht | Woher | Code |
|---|---|---|---|
| Punkt und Name | blauer Punkt (0,35; 0,55; 1; 12 px), dann „Stamm der Mammuts“ (Schrift 17, fett) | `"Stamm " + Stamm.Name`; der Szenenbauer setzt `Name = "der " + Namen.Stammesname("de", 3)` | `Banner()`, `SammeltestSzene.Build()` |
| Chip Menschen | Symbol Mann_01 (16 px) und Zahl | `Erwachsene + Kinder` (12) | `BannerMenschen` |
| Chip Jahreszeit | farbiger Punkt (10 px) und „Sommer 2/4“ | `Jahresverlauf.Jahreszeit`: Name und `(j + 1)/4`; Farben Frühling (0,55; 0,85; 0,4), Sommer (0,95; 0,8; 0,3), Herbst (0,9; 0,55; 0,25), Winter (0,9; 0,93; 1) | `JahreszeitFarben`, `JahreszeitNamen` |
| Chip Uhr | Gestirn-Punkt (12 px: gelb (1; 0,85; 0,3) bei `Tageslicht > 0,3`, sonst blass (0,85; 0,88; 0,95)), Uhrzeit „hh:mm“ aus `Zeit · 24`, Tagesphase | Nacht (< 0,2), Morgen (< 0,3), Vormittag (< 0,45), Mittag (< 0,55), Nachmittag (< 0,7), Abend (< 0,8), Nacht | `BannerUhr`, `BannerPhase`, `BannerGestirn` |
| Chip Wetter | farbiger Punkt und Name, dahinter „Wind n %“ (wenn Windstärke > 0,05) | Klar gelb (1; 0,85; 0,3); Wolkig grau (0,8); Wind türkis (0,6; 0,85; 0,8); Regen blau (0,4; 0,6; 0,95) bzw. **Schnee** weißblau (0,92; 0,95; 1), wenn `Wetter.Schnee` und Niederschlag > 0,05; Sturm violett (0,75; 0,55; 0,95), im Winter mit Schnee **Schneesturm** | `Spielstatus.Banner()`, `Wetter.Zustand` |
| Chip Temperatur | farbiger Punkt, Temperatur „n °C“ und Wort (z. B. „mild“) | Temperaturformel, Wörter und Punktfarben siehe [[Wetter-und-Zeit]] | `BannerTemperatur`, `BannerTemperaturWort`, `BannerTemperaturPunkt` |
| Tagesfortschrittsstreifen | 4 px hoher Streifen am unteren Rand des Banners (Spur weiß α 0,12, Füllung grün 0,45/0,78/0,35), `anchorMax.x = Tagesverlauf.Zeit` | leer um Mitternacht, halb am Mittag, voll vor der nächsten Mitternacht | `BannerFortschritt` |

Das Banner wird in `Aktualisiere()` mit der Leiste erneuert (bei Änderungen und jede Sekunde).

## Unklar

- Hinweis „Körbe der Sammlerinnen“: kein Sammler hat `Braucht = "Koerbe"`, Körbe werden nur hergestellt (Soll 8), nie gebraucht.
- Hinweis „Kinder: … suchen Feuerstein“: die Feuersteinsucherin ist Teen_W und zählt zu den Frauen.
- „Knochen: 1 bei den meisten Jagden“ gegenüber 60 % im Code; „Fell: 1 bei jeder zweiten Jagd“ entspricht den 50 %.
- `SpielstatusBauer.Baue()` setzt `Stamm.Name = "am Fluss"`, der Szenenbauer überschreibt gleich danach mit „der Mammuts“; die Modelle-Doku im Absatz Stamm beschreibt noch die alte Leiste ohne Füllbalken (Höhe 46, Symbol 28), der Absatz „Statusleiste im Stil des Webspiels“ die aktuelle.
