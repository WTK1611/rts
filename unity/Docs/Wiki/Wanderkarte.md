# Wanderkarte Frankreich

Frankreich vor 21 000 Jahren als Karte, über die der Stamm wandert: **1 Feld = 1 Bodenplatte = 500 m**, 3 200 × 3 500 Felder (1 600 × 1 750 km, 11,2 Mio. Felder), von den Pyrenäen bis Schottland und Jütland und vom Atlantik hinter der Schelfkante (12,5° W) bis an die Alpen. Von Dünkirchen bis zu den Pyrenäen sind es **50 Bildschirmseiten**.

Am 14.12.2026 wurde sie zweimal umgebaut. Zuerst wurde sie nach Westen und Norden vergrößert (vorher 440 × 416 Felder, England bis Pyrenäen). Danach wurde sie **fünfmal feiner** (vorher 1 Feld = 2,5 km, 640 × 700 Felder, 10 Bildschirmseiten), weil Frankreich von West nach Ost fünfmal breiter sein sollte. Damit das bei 25-mal so vielen Feldern flüssig bleibt, liegt das Gelände in Kacheln mit Detailstufen (Abschnitt „Kacheln und Detailstufen“). Szene `Assets/Landschaft/Szenen/Wanderkarte_Frankreich.unity`, Menü **Landschaft → Wanderkarte Frankreich bauen**.

Sie ist die mittlere von drei Stufen: [[Erdball]] (die ganze Erde) → **Wanderkarte** (1 Einheit = 500 m) → Lager, die Sammel-Testszene ([[Welt]], 1 Einheit = 2,5 m). Zwischen Karte und Lager liegt der Faktor 200 (vorher 1 000). Auf dem Erdball liegt eine grobe Fassung derselben Karte (2,5 km je Feld, `Erdball_Flicken_Frankreich`) als feiner Flicken über Frankreich (siehe [[Erdball]], Abschnitt Flicken).

![Dieselben 100 × 100 km um das Vézère-Tal: links die alte Karte mit 2,5 km je Feld, rechts die neue mit 500 m. Täler, Flüsse und Waldränder folgen jetzt dem Gelände.](../Erde/Wanderkarte500_Vergleich_Vezere.jpg)

![Übersicht: Frankreich vor 21 000 Jahren, trockener Ärmelkanal, Alpen- und Pyrenäengletscher, Eiskappen im Zentralmassiv](../Erde/Wanderkarte_Uebersicht.jpg)

## Maßstab

| Größe | Lager (Sammel-Testszene) | Wanderkarte |
|---|---|---|
| 1 Einheit | 2,5 m | **500 m** (bis 14.12.2026: 2,5 km) |
| eine Bildschirmseite | etwa 46 × 38 Einheiten | 23 × 19 km |
| Dünkirchen – Pyrenäen | – | 1 890 Einheiten = **50 Seiten** (Kamera: Abstand 36, Neigung 50°, Sichtwinkel 40°) |
| Kameraabstand | 3 … 60 | 6 … 1 300 Einheiten (3 km … 650 km), Tempo 550 Einheiten/s ganz weit |
| Höhen | wie gebaut | 5-fach überhöht: Mont Blanc 49 Einheiten hoch, Paris 1,6 |
| Menschen | 0,7 Einheiten (1,75 m) | Sinnbild 1,5 Einheiten (in echter Größe wären sie 0,0035 Einheiten groß) |
| Bäume | wie gebaut | Sinnbild 0,7–1,1 Einheiten; je Waldfeld zu 35 %, Kiefern-Birken 20 %, Tundra 0,5 %; rund 102 000 auf der Karte, gebaut nur nahe der Kamera |
| Zeit | Tag und Nacht in Minuten | **1 Tag = 2,5 s**, Jahreszeit = 91 Tage (knapp 4 min) |
| Tagesstrecke | – | 25 km in der Steppe; Tundra ×1,1, Kiefern ×1,2, Wald ×1,4, Gebirge ×3, Steigung kostet dazu |

Eine Bildschirmseite misst die Kamera senkrecht in der Bildmitte (oberer bis unterer Bildrand am Boden). Der Test rechnet das nach und prüft es mit Strahlen durch die Kamera.

## Kacheln und Detailstufen

11,2 Mio. Felder mit je vier Ecken wären 45 Mio. Eckpunkte, zu viel auf einmal. Darum liegt das Gelände in **700 Kacheln zu 128 × 128 Feldern** (25 × 28). Jede Kachel kennt sechs Detailstufen: ein Viereck je 1, 2, 4, 8, 16 oder 32 Felder.

- **Welche Stufe:** Ein Viereck darf auf dem Bildschirm höchstens **6 Bildpunkte** groß sein (`Bildpunkte`, gerechnet für höchstens 1 080 Zeilen, sonst baut ein Retina-Bildschirm viermal so viel). Nah an der Kamera ist darum jedes Feld ein eigenes Viereck, weit weg genügen 4 oder 8 Felder. Kacheln außerhalb des Bildes bekommen höchstens Stufe 3 (8 Felder), damit beim Drehen nichts fehlt.
- **Farben:** Ein Feld zeigt Zone und Stufe (hell, mittel, dunkel) wie bisher. Ein grobes Viereck nimmt die Zone des mittleren Felds und die gemittelte Stufe von bis zu 4 × 4 Feldern, sonst flimmern die Flecken in der Ferne.
- **Ritzen:** Wo eine feine an eine grobe Kachel stößt, passen die Kanten nicht genau. Jede Kachel hat darum am Rand **Schürzen**: senkrechte Streifen bis unter ihren tiefsten Punkt, in der Farbe des Randfelds.
- **Bauen:** Zuerst entstehen alle Kacheln in der gröbsten Stufe. Danach baut die Karte je Bild höchstens **6 ms** lang feinere Stufen nach (`BauzeitMs`), die nächsten Kacheln zuerst; was weit weg nicht mehr gebraucht wird, wird freigegeben. Beim Szenenbau, in Tests und für Bilder geht `Verfeinere(kamera, true)` ohne Zeitgrenze.
- **Bäume** stehen nur auf Kacheln näher als 140 Einheiten (70 km), die im Bild liegen und Stufe 0 oder 1 haben, je Kachel und Material zu einem Mesh zusammengefasst. Ob ein Feld einen Baum trägt, entscheidet eine feste Zufallszahl je Feld; derselbe Wald sieht also immer gleich aus, egal in welcher Reihenfolge die Kacheln entstehen. Dabei fiel ein alter Fehler auf: Im Spiel blieben die Bäume leer, weil Unity nur lesbar importierte Meshes zusammenfassen kann. Der Szenenbau schaltet bei den Baum-FBX jetzt **Read/Write** ein, ein Test prüft das.

Gemessen im Editor (1 600 × 900): Laden und Bauen der gröbsten Stufe knapp 1 s. Gezeigt werden je nach Ansicht 2,5 bis 4,6 Mio. Eckpunkte, mit Flüssen und Küste. Ganz weit (Abstand 1 300) ist nirgends jedes Feld nötig; feinste Stufe 1 bis 2.

## Daten

`Tools/Erde/wanderkarte.py` (siehe [[Werkzeuge]]) rechnet aus:

- **Zwei Durchgänge:** Das Skript rechnet erst **grob** (2,5 km je Feld, 640 × 700) wie bisher: Gletscher, Abfluss, Flussläufe und das Rauschen der Zonen. Daraus entstehen der Erdball-Flicken (`Erdball_Flicken_Frankreich.*`) und das Kartenbild. Dann rechnet es **fein** (500 m, 3 200 × 3 500): Höhen, Meer, Eisschilde, Eis, Zonen und die heutige Küste neu aus ETOPO. Die grobe Eisoberfläche wird mit dem feinen Gelände verschnitten: Grate, die mehr als 150 m über das Eis ragen, bleiben als Nunatakker frei. Die Flüsse kommen aus dem groben Durchgang, fünffach vergrößert; jeder Punkt rückt an die tiefste Stelle im Umkreis von 1,5 km, so folgen sie den feinen Tälern. Beides zusammen dauert etwa 14 s.
- **Höhen:** ETOPO 2022 mit 15 Bogensekunden (NOAA, gemeinfrei, etwa 460 m je Zelle). Bei 500 m je Feld ist das gerade fein genug. Vier 15°-Kacheln, zusammen 112 MB; sie liegen nicht im Repo und werden bei Bedarf geladen. Je Feld zählen grob 6 × 6, fein 2 × 2 Stichproben (halb Mittel, halb Höchstwert, damit Gipfel nicht wegmitteln). Die Projektion ist sinusförmig um 1,3° W: Nord–Süd-Strecken und Flächen stimmen.
- **Meer:** 120 m tiefer als heute. Der Ärmelkanal und die Straße von Dover sind trocken, die Küste der Biskaya liegt weiter draußen, die Grotte Cosquer hat ihren Eingang an Land.
- **Gletscher:** Schneegrenze, Eisgefälle und größte Eisdicke an Stützpunkten (Alpen 1 250–1 350 m, Pyrenäen 1 600–1 900 m, Zentralmassiv 1 200 m, Vogesen 950 m …). Das Eis fließt von allen Feldern über der Schneegrenze bergab, bis seine Oberfläche unter das Gelände fällt. Unterhalb der Schneegrenze wird es dünner, darum bleiben Talgletscher in den Tälern. Gipfel 900 m über der Schneegrenze tragen Eiskappen. Ergebnis: Der Rhônegletscher endet vor Lyon, die Pyrenäengletscher reichen bis ins Vorland (Lourdes, Montréjeau), im Zentralmassiv liegen kleine Eiskappen (Cantal, Mont-Dore, Margeride).
- **Eisschilde:** Der Britisch-Irische und der Skandinavische Eisschild folgen dem Umriss `EURASIEN` aus `erde_eiszeit.py`, wie auf dem [[Erdball]]. Die Eisoberfläche wächst mit der Wurzel aus dem Abstand zum Eisrand (Dicke = √(13,3 · Abstand in m)), auch über der Irischen See. Wales und Schottland liegen unter dem Eis, London und Jütland nicht.
- **Neues Land im Westen und Norden:** Die **Keltische Ebene** zwischen Bretagne und Cornwall ist trocken und reicht bis etwa 10° W. Davor liegen lange Sandrücken am Schelfrand. **Doggerland** verbindet England mit dem Festland bis 56° N.
- **Heutige Küste:** Die 0-m-Linie von heute ist eine feine helle Linie (Taste **K** schaltet sie ein und aus). An ihr erkennt man Bretagne, Cornwall, Ärmelkanal und Niederlande, obwohl dort vor 21 000 Jahren trockenes Land lag. Die Linie wird aus denselben Höhen gerechnet (Marching Squares, Douglas-Peucker), kleine Ringe unter 25 km fallen weg.
- **Zonen:** Tundra im atlantischen Norden und in der Höhe, Mammutsteppe in der Mitte, Kiefern und Birken in Aquitanien und im Süden, Wald in den Rückzugsgebieten am Mittelmeer und an der Biskaya, Schotterebenen vor dem Eis, Fels über der Schneegrenze. Die Farben kommen aus den Bodenplatten, je Zone, Jahreszeit und Stufe, wie beim [[Erdball]].

Eine Liste von 354 echten Fundorten und heiligen Plätzen mit Koordinaten, Kultur und Feldkoordinaten dieser Karte steht in [[Fundstaetten]] (Datei `unity/Tools/Erde/fundstaetten.csv`). Dort steht auch, welche davon sich zum Ergänzen eignen.
- **Flüsse:** aus dem Gelände gerechnet (Priority-Flood über das Felsbett). Die Flüsse von Natural Earth sind 40 m tief eingebrannt, damit Seine, Loire und Garonne in ihren Tälern bleiben. Gezeichnet werden Läufe ab etwa 1 000 km² Einzugsgebiet, rund 200 Stück, unter dem Eis keine. Schmelzwasser tritt am Gletschertor aus. Der **Ärmelkanal-Strom** sammelt Seine, Somme und Themse und fließt nach Westen in den Atlantik.
- **Namen:** Gebirge, Landschaften, Meere, Gletscher und die großen Flüsse (Seine, Loire, Rhône, Garonne, Dordogne, Rhein, Maas, Mosel …).

| Zone | Anteil |
|---|---|
| Tundra | 30 % |
| Gletscher und Eisschilde | 28 % |
| Meer | 24 % |
| Mammutsteppe | 14 % |
| Kiefern und Birken | 2 % |
| Schotterebene vor dem Eis | 2 % |
| Wald | 1 % |

![Kartenbild aus wanderkarte.py](../Erde/Wanderkarte_Frankreich_Karte.jpg)

## Fundorte

Taste **M** springt von Fundort zu Fundort, oben links stehen Name, Alter und Fund. Taste **J** schaltet auf die jüngere Steinzeit um (■ mit Alter, graues Steinmal), wie beim [[Erdball]].

| Gegend | Fundorte der Eiszeit (Jahre vor heute) |
|---|---|
| Vézère-Tal (Dordogne) | Lascaux (17 000), Font-de-Gaume (17 000), Rouffignac (13 000), Laugerie-Haute (21 000), La Madeleine (15 000), Laussel (25 000), Cussac (28 000), **Gorge d'Enfer (20 000), Les Combarelles (13 000), La Gravette (26 000)** |
| Quercy, Pyrenäen, Baskenland | Pech Merle (25 000), Gargas (27 000), Niaux (14 000), Mas d'Azil (13 000), Brassempouy (25 000), Isturitz (22 000), **Erralla (17 500), Ekain (14 000)** |
| Charente, Périgord, Gironde | **Roc-de-Sers (19 000), Le Placard (19 000), Fourneau du Diable (20 000), Teyjat (15 000), Pair-non-Pair (30 000)** |
| Rhônetal, Provence | Chauvet (36 000), Grotte Cosquer (27 000), Solutré (20 000), **Tête du Lion (21 000), Grotte Chabot (20 000)** |
| Norden | Arcy-sur-Cure (28 000), Étiolles (14 000), Pincevent (14 000), Gönnersdorf (15 500), **Verberie (15 000), Goyet (36 000), Bonn-Oberkassel (14 200)** |
| Kantabrien | Altamira (18 500), El Castillo (40 000), **Chufín (20 000), El Mirón (19 000)** |
| Jüngere Steinzeit (J) | Carnac, Gavrinis, Barnenez, Stonehenge, Avebury, Langweiler, Pfahlbauten am Bodensee, Chassey |

Fett gedruckt sind die 17 Fundorte, die am 14.12.2026 aus der Liste [[Fundstaetten]] dazukamen (39 statt 22). Ihre Koordinaten stammen aus Wikidata, Alter und Kultur aus den Wikipedia-Artikeln. Steht dort nur die Kultur, ist das Alter deren Mitte: Gravettien 26 000, Solutréen 20 000, Magdalénien 15 000. Dabei fiel ein alter Fehler auf: La Madeleine stand in der Liste, wurde aber nie angezeigt. Die Prüfung gegen doppelte Sammelorte des Erdballs verwarf jeden Fundort, dessen erstes Wort in einem anderen Namen vorkam („La“ in „Laugerie-Haute“). Sie gilt jetzt nur noch für die Sammelorte.

Drei Fundorte liegen am Eis, und das stimmt so: Gargas lag am Rand des Garonne-Gletschers, der wenige Kilometer daneben bei Montréjeau endete. Die Eisränder sind auf 2,5 km gerechnet, darum fällt die Höhle auf ein Randfeld; eisfreies Land beginnt weniger als 5 km daneben (das prüft der Test). Ebenso fällt Chufín (Tal der Nansa, Kantabrien) auf ein Randfeld des Gebirgseises der Karte. Niaux liegt unter dem Eis von vor 21 000 Jahren, die Bilder entstanden erst vor 14 000 Jahren, als das Eis geschmolzen war.

## Der Stamm

Sieben Figuren der Low-Poly-Menschen, vergrößert, stehen im Vézère-Tal bei Les Eyzies. **Linksklick** auf die Karte: Der Stamm sucht einen Weg und wandert los. Die Wegsuche (A*, nicht über Meer und Gletscher) läuft auf Blöcken zu 5 × 5 Feldern (2,5 km): Über alle 11,2 Mio. Felder wäre sie zu langsam. Der Weg führt vom Startfeld über die Blockmitten genau ins Zielfeld. Die Meldung nennt Strecke und Tage. Unterwegs wippen die Figuren, rastend stehen sie im Kreis um das Lagerfeuer. Oben links stehen Tag, Jahreszeit, gewanderte km, Zone und Höhe am Standort, Länge und Breite und der nächste Fundort.

![Eine Bildschirmseite (500 m je Feld): der Stamm an der Vézère, Laugerie-Haute, Gorge d'Enfer, Les Combarelles, Font-de-Gaume](../Erde/Wanderkarte500_Seite.jpg)
![Ankunft vom Erdball: Vézère und Dordogne aus 170 Einheiten (85 km)](../Erde/Wanderkarte500_Ankunft.jpg)
![Wald südlich der Dordogne aus 20 Einheiten (10 km): Kiefern und Birken je Feld](../Erde/Wanderkarte500_Wald.jpg)
![Limousin aus 300 Einheiten (150 km): Vienne und ihre Nebenflüsse](../Erde/Wanderkarte500_150km.jpg)
![Ganz weit (1 300 Einheiten, 650 km): Pariser Becken, Zentralmassiv mit Eiskappen, Alpengletscher](../Erde/Wanderkarte500_Weit.jpg)
![Mont-Blanc-Massiv aus 90 Einheiten: Grate ragen als Nunatakker aus dem Eis](../Erde/Wanderkarte500_Alpen.jpg)

Ältere Bilder mit 2,5 km je Feld (bis 14.12.2026):

![Eine Bildschirmseite (2,5 km je Feld): der Stamm am Lagerfeuer im Vézère-Tal](../Erde/Wanderkarte_Vezere_Seite.jpg)
![Dieselbe Seite im Winter](../Erde/Wanderkarte_Vezere_Winter.jpg)
![Rand des Rhônegletschers östlich von Lyon](../Erde/Wanderkarte_Rhonegletscher.jpg)
![Pyrenäengletscher, Gargas am Eisrand](../Erde/Wanderkarte_Pyrenaeen.jpg)
![Trockener Ärmelkanal: Tundra mit Flüssen](../Erde/Wanderkarte_Aermelkanal.jpg)

## Steuerung

| Taste | Wirkung |
|---|---|
| Linksklick | Stamm wandert dorthin |
| W A S D, Pfeile, Maus am Rand | Karte schieben (wie in der Sammel-Testszene, [[Steuerung]]) |
| Mausrad, Q/E, rechte Maustaste | Zoom, Drehen, Neigen; ganz nah führt eine weitere Raste ins Lager des Stamms, ganz weit zum Erdball ([[Zoomkette]]) |
| Bild↑ / Bild↓ | eine Bildschirmseite nach Norden / Süden |
| F | dem Stamm folgen (an/aus) |
| Pos1 | zum Stamm |
| M | nächster Fundort |
| J | Ebene jüngere Steinzeit |
| N | Namen an/aus |
| 1–4 | Frühling, Sommer, Herbst, Winter |
| Leertaste | Pause |
| H | Hilfe im Kasten an/aus |

Namen haben auf dem Bildschirm eine feste Größe. Überdecken sie sich, bleibt der wichtigere stehen (Gebirge und Meere vor Landschaften, vor Flüssen, vor Fundorten).

## Dateien

| Datei | Aufgabe |
|---|---|
| `Tools/Erde/wanderkarte.py` | rechnet grob und fein (etwa 14 s) |
| `Assets/Landschaft/Erde/Wanderkarte_Frankreich.bytes` | gzip, 11 MB: Eckhöhen (m, Eis = Eisoberfläche), Zone und Stufe je Feld, 500 m |
| `Assets/Landschaft/Erde/Wanderkarte_Frankreich.json` | Flüsse, Namen, Fundorte, Startpunkt, Projektion (1,3 MB) |
| `Assets/Landschaft/Erde/Erdball_Flicken_Frankreich.*` | dieselbe Karte grob (2,5 km, 640 × 700), für den [[Erdball]] |
| `Scripts/Wanderkarte.cs` | baut Gelände (Kacheln zu 128 × 128 Feldern mit Detailstufen), Meer, Flüsse, Bäume je Kachel, Namen; Höhe, Zone, Begehbarkeit, Länge/Breite |
| `Scripts/Wanderstamm.cs` | Stamm, Wegsuche auf Blöcken (`Raster`), Tage, Tasten, Anzeige; `Seitentiefe` rechnet die Bildschirmseite |
| `Scripts/Spielkamera.cs` | die Kamera der Sammel-Testszene; `Bodenhoehe` lässt sie auf der Karte dem Gelände folgen |
| `Editor/WanderkarteSzene.cs` | baut die Szene |
| `Editor/Tests/WanderkarteTests.cs` | 7 Tests ([[Tests]]) |

## Offen

- Tiere (Mammut-, Rentier- und Pferdeherden) ziehen noch nicht über die Karte.
- Kein Wetter und keine Tageszeit; der Himmel ist der Standardhimmel von Unity mit Dunst.
- Klick auf einen Fundort öffnet noch keine Lagerszene: Der Übergang Karte → Lager ist der nächste Schritt.
- Die Flüsse frieren im Winter nicht zu.
