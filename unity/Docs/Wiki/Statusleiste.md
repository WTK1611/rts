# Statusleiste und Stammesbanner (Unity-Sammel-Testszene)

Die Statusleiste ist eine Zeile am oberen Bildschirmrand (uGUI), das Stammesbanner eine Steinplatte unten mittig („Felsband“). Beides baut der Editor in `unity/Assets/Landschaft/Editor/SpielstatusBauer.cs` beim Szenenbau; zur Laufzeit füllt `unity/Assets/Landschaft/Scripts/Spielstatus.cs` die Zahlen aus dem `Stamm` ([[Wirtschaft]]) und zeigt beim Überfahren mit der Maus ein Hinweisfeld. Die Symbole rendert `SymbolBilder.cs` aus den 3D-Modellen (die gemalten Bilder des Webspiels sind abgeschaltet, `NutzeWebBilder = false`). Die Minikarte unten rechts hängt an derselben Leinwand, steht aber in [[Steuerung]].

## Aufbau der Leiste

| Element | Werte | Code |
|---|---|---|
| Leinwand | `Canvas` ScreenSpaceOverlay, `sortingOrder 10`; `CanvasScaler` ScaleWithScreenSize, Referenz 1600 × 900, `matchWidthOrHeight = 0` (auf die Bildbreite gestreckt) | `SpielstatusBauer.Baue()` |
| Größe (seit 13.12.2026) | nach dem ersten Layout misst `Spielstatus.Anpassen()` die natürliche Breite der Leiste. `Einpassen()` setzt dann jeden Frame die Vergrößerung `Skala = Bildbreite / (natürliche Breite + Knopf 60)`, sodass Leiste und Einstellungsknopf zusammen genau die Breite füllen; Symbole, Zahlen und Balken wachsen und schrumpfen mit. Obergrenze: die Leiste wird nie höher als `HoeheMax = 10 %` der Bildhöhe; bremst das (sehr breite, flache Fenster), verteilt sich der übrige Platz gleichmäßig auf die Abstände zwischen den Posten, statt als Lücke vor dem Knopf zu bleiben. Untergrenze `SkalaMin = 0,4`. Gemessen wird an `Canvas.pixelRect`, weil `Screen.height` im Editor von der Spielansicht abweicht | `Einpassen()`, `Skala`, `HoeheMax` |
| Einstellungsknopf | oben rechts, 60 × 60 im Grund der Leiste (wächst mit `Skala`); darin seit 13.12.2026 ein 3D-Steinknopf (46 × 46): weicher Schlagschatten, Sockel 4 tief, Körper aus Stein (0,36/0,30/0,25) mit dem gemalten Steinrad `UI/Status/Einstellungen.png`, Kantenlicht und Rahmen, dieselben Sprites wie die Strategieknöpfe (`StrategieBauer.Weich/Flaeche/Kante/Ring`). `Spielstatus.KnopfZeigen()`: unter der Maus 1,5 höher und 4 % größer, Schatten tiefer; beim Klick (0,14 s) und solange das Fenster offen ist 3 tiefer, Kantenlicht umgekehrt, Rad dunkler und um 45° gedreht (`KnopfLage` −1/0/1). Mouse-over zeigt rechtsbündig darunter „Einstellungen – Lautstärke von Umgebung, Wetter, Tierrufen, Donner und Auswahllauten“; Klick löst `Spielstatus.EinstellungenGeklickt` aus, das [[Oberflaeche|Einstellungsfenster]] öffnet oder schließt sich; sperrt Auswahlklicks wie die Leiste | `SpielstatusBauer.Baue()`, `Einstellungen`, `KnopfZeigen()` |
| Einstellungsfenster | `Einstellungsfenster.cs` (gebaut von `EinstellungenBauer`), 330 breit, unter dem Knopf, mit `Skala` vergrößert. Oben die Zeile „Modelle“ mit zwei Knöpfen 100 × 28 (`StilLowPoly`, `StilMeshy`): Klick ruft `Modellstil.Setze(false/true)`, der gewählte ist hell (0,62/0,50/0,30) mit goldener Kante, der andere gedämpft. Darunter je Schlüssel `Gesamt, Umgebung, Wetter, Tiere, Donner, Auswahl` eine Zeile: Name, Prozentzahl, Spur mit goldener Füllung und Steingriff; Klick oder Ziehen setzt `Anteil(spur, maus)`. `Setze()` wendet den Wert an (Geraeusche.Gesamt/Umgebung/WetterLaut/Auswahl, Tierrufe.Lautstaerke, Gewitter.Lautstaerke) und schreibt PlayerPrefs `Staemme.Ton.<Schlüssel>`; beim Start werden gespeicherte Werte geladen, „Standard“ löscht sie und setzt die Vorgaben aus `Gestaltung`. Escape, × oder Klick neben Fenster und Knopf schließt | `Einstellungsfenster`, `EinstellungenBauer` |
| Leiste | Bild oben, Höhe 60, Farbe (0,09; 0,07; 0,05; α 0,66); `HorizontalLayoutGroup` mit Padding 10/10/3/3, Abstand 7 | `Baue()` |
| Gruppen | vier Gruppen (Stamm, Lebensmittel, Rohstoffe, Hergestellt) mit Titel (Schrift 11, fett, Farbe 0,86/0,78/0,6, Mindestbreite = Textbreite + 2 beim Bau, zur Laufzeit von `Spielstatus.Anpassen()` auf Textbreite + 3 gesetzt) und dünnem Trennstrich (1 × 30, α 0,22) dazwischen | |
| Posten, links (Symbolspalte) | **Beschriftung über dem Symbol** (Schrift 9, Farbe 0,85/0,82/0,75, Höhe 10, Mindestbreite 34), darunter das Symbol 32 × 32 (`preserveAspect`; fehlt es, weißes Quadrat mit α 0,15), darunter der **Füllbalken** 32 × 3 (Hintergrund weiß α 0,18, Füllung farbig) | |
| Posten, rechts (Zahlen) | **Bestand** fett (Schrift 15, weiß) und direkt dahinter die **Obergrenze** gedämpft (Schrift 11, Farbe 0,65/0,63/0,58, Text „/40“), darunter die Bilanz (Schrift 10, fett, grün/rot, Mindestbreite 22) | |
| Hinweisfeld | Bild (0,07; 0,06; 0,05; α 0,94), Padding 10/10/7/8, Text 12 pt mit Rich Text, bevorzugte Breite 340, `ContentSizeFitter`; anfangs versteckt | |
| Schriftart | `LegacyRuntime.ttf`, alle Texte mit Schatten (1, −1, α 0,8) | `Schrift()` |
| Schriftgröße | **eine Größe für alles** (`Gestaltung.Schrift` = 12 Leisteneinheiten): Titel, Beschriftung, Bestand, Obergrenze, Bilanz, Banner und Hinweis; Unterschiede nur durch Fettdruck und Farbe. Die Größenangaben der Zeilen oben sind die alten Werte vor dem 13.12.2026; `Schriftmass` setzt zur Laufzeit alle auf dieselbe Bildschirmgröße | `Schriftmass`, [[Gestaltung]] |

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
| Stamm | Männer (`Maenner`) | gerendert: Menschen/Mann_01 | gezählt | – | „Männer des Stammes: Jäger, Holzsammler, Fischer, Handwerker. Ein Mann braucht rund 2.800 kcal und 2,8 l Wasser am Tag, mehr bei schwerer Arbeit.“ + Namen |
| | Frauen (`Frauen`) | gerendert: Menschen/Frau_01 | gezählt | – | „Frauen des Stammes: Sammlerinnen, Wasserträgerin. Eine Frau braucht rund 2.100 kcal und 2,1 l Wasser am Tag, stillend 500 kcal mehr.“ + Namen |
| | Kinder (`Kinder`) | gerendert: Menschen/Kind_M | gezählt | – | „Kinder: sammeln Nüsse, suchen Feuerstein oder spielen am Lager. Ein Kind braucht 1.100–1.700 kcal am Tag; Kinder essen zuerst.“ + Namen |
| Lebensmittel | Fleisch | gerendert: Gegenstaende/Fleischstueck | 6 | Nahrung | „Fleisch von der Jagd auf Rentiere, Wildpferde und Wildschweine. 1 kg, 1.500 kcal. Quelle: Jäger mit Speer, 3 je Jagd.“ |
| | Beeren | gerendert: Gegenstaende/Beerenkorb | 0 | Nahrung | „Beeren von den Sträuchern der drei Beerenfelder ums Lager. Quelle: Sammlerinnen mit Korb, 3 je Korb.“ |
| | Pilze | gerendert: Pflanzen/Pilze | 5 | Nahrung | „Pilze aus den Beerenfeldern und vom Waldrand. Quelle: Sammlerin, 1 je Gang.“ |
| | Fisch | gerendert: Gegenstaende/Fisch_Beute | 3 | Nahrung | „Fisch aus dem See, mit der Harpune gestochen. Quelle: Fischer am Ufer, 2 je Fang (nicht jeder Stich trifft).“ |
| | Nüsse (`Nuesse`) | gerendert: Gegenstaende/Nuesse | 9 | Nahrung | „Nüsse unter den Laubbäumen der Wiese. Quelle: Kind, 2 je Gang.“ |
| | Honig | gerendert: Gegenstaende/Honigwabe | 1 | Nahrung | „Honig aus wilden Bienenstöcken; selten, 0,25 kg, 750 kcal; wird zuletzt gegessen. Quelle: keine in dieser Szene.“ |
| | Wasser | Drehkörper „Tropfen“ | 12 | Wasser | „Trinkwasser vom Fluss. Jeder Mensch trinkt täglich. Quelle: Wasserträger, 6 je Gang.“ |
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
| ElevenLabs-Symbole (seit 13.12.2026) | für alle 21 Posten: Höhlenmalerei in Ocker auf dunklem Stein, derselbe Stil wie die Strategieknöpfe; Originale `unity/Tools/Status/elevenlabs/<Schluessel>.jpg`, zugeschnitten von `Tools/status-kacheln.py` zu 96-px-Kacheln mit Steinrand in `Assets/Landschaft/UI/Status/<Schluessel>.png`. `SpielstatusBauer.Gemalt()` nimmt sie vor allem anderen, `SymbolFuer()` auch für die Sammelauswahl der Strategieleiste | `GemaltOrdner` |
| Webspiel-Bilder | abgeschaltet (`NutzeWebBilder = false` in `SpielstatusBauer`): die handgemalten Bilder des alten Webspiels unter `Assets/Landschaft/UI/Webicons/` (holz, wasser, beeren, piltze, fleisch, fische, steine, felle) liegen noch bereit, die Leiste zeigt aber die Bilder der 3D-Modelle | `WebBilder`, `WebOrdner` |
| Gerenderte Symbole | Ersatz, wenn kein ElevenLabs-Bild da ist; alle Posten außer Wasser und Knochen: beim Szenenbau wird das Modell weit außerhalb der Szene auf eine eigene Ebene gestellt, mit Orthokamera von schräg vorn **zweimal** aufgenommen (vor Schwarz und vor Weiß) und daraus ein freigestelltes PNG mit Alpha berechnet; Figuren in Ruhepose | Dateien in `Assets/Landschaft/UI/Icons/<Modell>.png`, nur neu, wenn sie fehlen |
| Drehkörper | `SymbolBilder.Knochen()` für Knochen (kein Modell vorhanden); `Tropfen()` für Wasser | |
| Gezeichnete Formen | `SpielstatusBauer.Form(name, n, pixel)` malt Kreis, Scheibe, Ring, Keil, Plakette pixelweise und legt sie einmal als PNG-Sprite unter `UI/Icons/` ab (Banner-Punkte, Minikarte) | |
| Fehlt ein Sprite | Bildfarbe weiß mit α 0,15 | leeres Kästchen statt Symbol |

## Laufzeit (`Spielstatus.cs`)

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Aktualisierung | bei jedem `Stamm.Geaendert` und zusätzlich jede 1 s (`takt`), damit die Bilanz auch ohne neue Ereignisse altert | `Spielstatus.Update()`, `Aktualisiere()` | |
| Zahl | `Stamm.Wert(Schluessel)`; dahinter „/Grenze“, wenn eine Obergrenze gilt | | |
| Bilanz | `Stamm.Bilanz(Schluessel)` über 60 s; Text „+n“, „−n“ oder leer; Farbe `Plus` (0,55; 0,9; 0,45) bei ≥ 0, `Minus` (1; 0,5; 0,4) bei < 0 | | Zuwachs grün, Verbrauch rot |
| Bilanz-Puls | ändert sich der Bestand (Zugang oder Verbrauch) und die Bilanz ist nicht 0, springt die Zahl auf `PulsGroesse = 2,2`-fache Größe und schrumpft in `PulsDauer = 0,7` s (Echtzeit) mit leichtem Nachfedern auf 1; links verankert, damit sie nicht wandert | `Pulse()`, `Pulsiert()` | „+6“ fällt ins Auge |
| Füllbalken | Anteil Bestand/Grenze, Farbe nach Stufen 40/75/100 % | | siehe oben |
| Warnung Nahrung | Zahl in `Rot` (1; 0,35; 0,3), wenn `Stamm.Hunger` (seit 13.12.2026: mindestens einer hungert) | `Warnung.Nahrung` an allen sechs Lebensmitteln | alle Lebensmittel werden rot, nicht nur das leere |
| Warnung Wasser | Zahl rot, wenn `Stamm.Durst` | `Warnung.Wasser` | |
| Warnung Holz | Zahl rot, wenn Bestand `== 0` | `Warnung.Holz` | unabhängig von der Wirtschaft |
| Mouse-over | `Mouse.current.position` (neues Input System, **ohne EventSystem**); erster Posten, dessen `Feld` den Punkt enthält, wird gezeigt; Feld erscheint unter dem Posten (6 px Abstand) und wird nach links geschoben, wenn es über den rechten Rand (8 px) hinausragte | `Hinweis()` | |
| Hinweistext | „**Titel**   Bestand n / Grenze   letzte Minute ±n“, dann der Erklärtext; dazu orange „Vorrat voll …“; rot (`#ff5a4c`): „Hunger: …“ / „Durst: …“ mit den Namen der Hungernden bzw. Durstigen; bei jedem Lebensmittel „1 Einheit = Portion, kcal. Alle Lebensmittel: X kcal, der Stamm braucht Y kcal am Tag, reicht Z Tage.“, bei Wasser „Der Stamm trinkt rund N l am Tag“ ([[Ernaehrung]]) / „Kein Holz: das Feuer sinkt zu Glut zusammen.“; grün (`#8ee87a`): „<Name> stellt gerade her: <Rezept>“ mit dem Namen der Person (`Person.NameVon`), wenn ein `Handwerker.Aktuell` gleich dem Rezeptnamen des Postens ist; bei Männern, Frauen, Kindern zuletzt die **Namen aller Mitglieder dieser Gruppe**, alphabetisch, durch Komma getrennt | `Hinweistext()` | siehe [[Menschen]] |
| Speicher | bei jedem Rohstoff steht im Hinweis „Lager: <Speicher> (Klick zeigt es)“; **ein Klick auf den Rohstoff wählt seinen Speicher** im Lager und fährt die Kamera hin (`Speicher.Fuer()`, `Auswahl.WaehleObjekt()`, [[Lager]]); ein Klick auf Männer, Frauen oder Kinder wählt wie bisher die Gruppe | `Hinweis()` | |

Im Hinweis zu Stamm, Männern, Frauen und Kindern steht seit 13.12.2026 auch der **Zusammenhalt** des Stammes in Prozent (unter 30 % orange, ab 70 % grün) mit kurzer Erklärung: Feiern (F) stärkt ihn, ohne Fest schwindet er um 17 % am Tag (`Spielstatus.Zusammenhaltszeile()`, [[Ernaehrung]]).

## Stammesbanner „Felsband“ (`SpielstatusBauer.Banner()`, `Spielstatus.Banner()`)

Seit 13.12.2026 im Spieldesign (Entwurf A aus [[Gestaltung]]): eine **Steinplatte** wie die Kopfleiste unten mittig (Anker unten Mitte, 14 px über dem Rand, Größe nach Inhalt, Schatten 4 px nach unten), **verziert mit dem gemalten Holzrahmen des Auswahlfensters**: gebundene Äste mit Feuersteinspitzen an den Ecken (`UI/Auswahl/Rahmen.png`, Seiten gekachelt, Maßstab 1,7, ragt 6 Einheiten über die Platte). Die Platte ist das neungeteilte Sprite `UI/Unterleiste/Felsband.png` (Verlauf #433730 → #2c241f, Rand Steinrand #6b5844, Radius 14, oben eine helle Kante). Padding 14/14/16/42 (innen 14 für den Rahmen), darunter liegen die Uhrzeiten und die Tagesbahn. Die Abschnitte stehen nebeneinander (Padding 16/16/4/4, Abstand 8). Zwischen ihnen sitzt eine **Steinfuge**, ein 2 px breiter Strich in Steinrand zu 75 %. Jeder Abschnitt beginnt mit einem **Ocker-Piktogramm** (22 px, weiß gezeichnet und getönt) in Höhlenmalerei-Art.

![Felsband am Tag](../Entwuerfe/Unterleiste/Felsband_im_Spiel.png)

![Felsband nachts: Mond mit Phase auf der Tagesbahn](../Entwuerfe/Unterleiste/Felsband_nachts.png)

| Element | Was man sieht | Woher | Code |
|---|---|---|---|
| Stamm | Hand und „Stamm der Mammuts“ in Kreide, fett | `"Stamm " + Stamm.Name`; der Szenenbauer setzt `Name = "der " + Namen.Stammesname("de", 3)` | `BannerName` |
| Menschen | Symbol Mann_01 und Zahl; **ausgeblendet** (`SetActive(false)`, seit 13.12.2026), die Zahl steht schon in der Leiste oben. Der Abschnitt bleibt im Banner, damit die Mouse-over-Reihenfolge stimmt; ausgeblendete zählen beim Mouse-over nicht | `Erwachsene + Kinder` | `BannerMenschen` |
| Jahreszeit | Piktogramm je Jahreszeit: Frühling Spross (Ocker), Sommer Blatt (Ocker), Herbst Blatt (Rötel), Winter Flocke (Kreide); dazu „Sommer“ fett und „2/4“ gedämpft | `Jahresverlauf.Jahreszeit`: Name und `(j + 1)/4` | `JahreszeitBilder`, `BannerJahreszeitPunkt` |
| Uhr | Sonne (Ocker) bei `Tageslicht > 0,3`, sonst Mond (Kreide); Uhrzeit „hh:mm“ aus `Zeit · 24` fett, Tagesphase gedämpft | Nacht (< 0,2), Morgen (< 0,3), Vormittag (< 0,45), Mittag (< 0,55), Nachmittag (< 0,7), Abend (< 0,8), Nacht | `BannerGestirn`, `BildSonne`, `BildMond` |
| Mond | Mondscheibe in Kreide (22 px) mit dunkler Schattenscheibe davor (maskiert) und blassem Kreidering, so dass man auch den Neumond sieht; dazu der Name der Phase fett und „zunehmend“ oder „abnehmend“ gedämpft. Der Schatten rückt wie am Himmel um `Breite · beleuchteter Anteil` zur Seite: zunehmend nach links (rechts hell), abnehmend nach rechts | `Tagesverlauf.Mondphase`; beleuchtet = (1 − cos 2π·Phase)/2; Namen: Neumond (< 3 %), Sichel, Halbmond (50 ± 12 %), Dreiviertelmond, Vollmond (> 97 %) | `BannerMond`, `BannerMondZusatz`, `BannerMondSchatten`, `Spielstatus.Mondname()`, `Mondschatten()` |
| Wetter | Piktogramm nach `Wetter.Art`: Klar Sonne bzw. nachts Mond (Kreide), Wolkig Wolke, Regen Wolke mit Tropfen, Wind und Sturm Windlinien, Gewitter Wolke mit Blitz; bei Schnee die Flocke in Kreide. Name fett: Klar, Wolkig, Regen/Schnee, Wind, Sturm/**Schneesturm**, Gewitter. Dahinter „Wind n %“ gedämpft (wenn Windstärke > 0,05) | `Wetter.Zustand`, `Wetter.Schnee` und Niederschlag > 0,05 | `WetterBilder`, `BildSchnee`, `BannerWetterPunkt` |
| Temperatur | Flamme in Ocker, „n °C“ fett und Wort gedämpft; **unter 5 °C** wird die Flamme Rötel und die Zahl Minus-Rot (Kälte) | Temperaturformel und Wörter siehe [[Wetter-und-Zeit]] | `BannerTemperatur`, `BannerTemperaturWort`, `BannerTemperaturPunkt` |
| Tagesbahn | 6 px hohe dunkle Rinne (#1d1714) am Fuß der Platte, 24 px vom Rand, 19 px über dem Boden; Füllung bis zur Uhrzeit (`anchorMax.x = Tagesverlauf.Zeit`), am Tag Ocker, nachts Kreidegrau | leer um Mitternacht, halb am Mittag, voll vor der nächsten Mitternacht | `BannerFortschritt` |
| Gestirn auf der Bahn | Scheibe (22 px) an der Spitze der Füllung mit weichem Schein (40 px): am Tag die Sonne in Gold mit Ockerschein (α 0,55); nachts (`Tageslicht ≤ 0,3`) **der Mond mit seiner Phase** in Kreide mit weißem Schein (α 0,3) | Lage = `Tagesverlauf.Zeit` (der Mond steht der Sonne gegenüber, also nachts am Himmel) | `BannerSonne`, `BannerSchein`, `BannerBahnMond`, `BannerBahnMondSchatten` |
| Sonnenauf- und -untergang | je ein Kreidestrich (3 × 14 px) auf der Bahn an der Stelle der Uhrzeit, darüber gedämpft „Aufgang 04:05“ (rechtsbündig, links vom Strich) und „Untergang 19:55“ (linksbündig, rechts davon) | `12 ∓ Tageslaenge / 2` Stunden, Lage = Stunde / 24 | `BannerAufgang`, `BannerUntergang`, `Spielstatus.Sonnenmarke()` |

Die Piktogramme liegen in `unity/Assets/Landschaft/UI/Unterleiste/`: Hand, Spross, Blatt, Flocke, Sonne, Mond, Wolke, Regen, Gewitter, Wind und Feuer, je 96 px weiß auf transparent. Dazu kommen Felsband (Platte), Bahn (runde Rinne) und Schein. Gezeichnet sind sie als SVG im Stil der Entwürfe und mit Chrome gerastert; die Platte ist mit numpy gerechnet. `SpielstatusBauer.Unterleiste(name, rand)` importiert sie als Single-Sprite, die Piktogramme mit Mipmaps, Platte und Bahn mit Rand für die Neunteilung.

Das Banner wird in `Aktualisiere()` mit der Leiste erneuert (bei Änderungen und jede Sekunde).

## Meldungen über dem Banner (`Meldungen.cs`)

Ereigniszeilen mittig über dem Stammesbanner (Anker unten Mitte, 72 px über dem Rand, 760 px breit). Aufruf von überall mit `Meldungen.Melde(text)`; die letzten 50 stehen in `Meldungen.Verlauf` (für Tests).

| Regel | Wert |
|---|---|
| Stapel | neueste unten, jede ältere eine Zeile (20 px) höher, höchstens 6; ältere leicht gedimmt (bis 60 %) |
| Lebensdauer | 6 s; einblenden in 0,25 s, die letzten 2 s ausblenden und dabei 1,5 Zeilen weiter nach oben steigen |
| Schrift | 14 fett, beige (0,96; 0,91; 0,8) mit Schatten; Tagesmeldung gold (1; 0,85; 0,45) |

| Ereignis | Text | Wo |
|---|---|---|
| Abliefern im Lager | „Monika hat Beeren gesammelt (+3 Beeren)“; das Verb kommt aus der Aufgabe (sammeln → gesammelt, suchen → gesucht, holen → geholt, fangen → gefangen, jagen → gejagt …), alle Posten des Gangs in Klammern | `Sammler.Abliefern()`, `Meldungen.Getan()` |
| Speerbeute | „Rainer hat Hirsch gejagt (+4 Fleisch, +1 Fell, +2 Knochen)“, beim Abliefern | `Sammler.Werfen()` merkt die Tierart |
| Tagesbeginn | wenn die Nacht endet (`Wirtschaft.Nacht` wird falsch): „Ein neuer Tag beginnt. Der Stamm besteht aus 3 Männern, 4 Frauen und 5 Kindern.“ (Kinder: unter 16) | `Meldungen.Tagestext()` |

Geburten gibt es im Spiel noch nicht; eine Meldung „Es wurde ein Kind geboren“ folgt mit dieser Regel.

## Unklar

- Hinweis „Körbe der Sammlerinnen“: kein Sammler hat `Braucht = "Koerbe"`, Körbe werden nur hergestellt (Soll 8), nie gebraucht.
- Hinweis „Kinder: … suchen Feuerstein“: die Feuersteinsucherin ist Teen_W und zählt zu den Frauen.
- „Knochen: 1 bei den meisten Jagden“ gegenüber 60 % im Code; „Fell: 1 bei jeder zweiten Jagd“ entspricht den 50 %.
- `SpielstatusBauer.Baue()` setzt `Stamm.Name = "am Fluss"`, der Szenenbauer überschreibt gleich danach mit „der Mammuts“; die Modelle-Doku im Absatz Stamm beschreibt noch die alte Leiste ohne Füllbalken (Höhe 46, Symbol 28), der Absatz „Statusleiste im Stil des Webspiels“ die aktuelle.
