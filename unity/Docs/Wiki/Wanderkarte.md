# Wanderkarte Frankreich

Frankreich vor 21 000 Jahren als Karte, über die der Stamm wandert: **1 Feld = 1 Bodenplatte = 2,5 km**, 640 × 700 Felder (1 600 × 1 750 km), von den Pyrenäen bis Schottland und Jütland und vom Atlantik hinter der Schelfkante (12,5° W) bis an die Alpen. Am 14.12.2026 wurde sie nach Westen und Norden vergrößert (vorher 440 × 416 Felder, England bis Pyrenäen). Von Dünkirchen bis zu den Pyrenäen sind es **10 Bildschirmseiten**. Szene `Assets/Landschaft/Szenen/Wanderkarte_Frankreich.unity`, Menü **Landschaft → Wanderkarte Frankreich bauen**.

Sie ist die mittlere von drei Stufen: [[Erdball]] (die ganze Erde) → **Wanderkarte** (1 Einheit = 2,5 km) → Lager, die Sammel-Testszene ([[Welt]], 1 Einheit = 2,5 m). Zwischen Karte und Lager liegt genau der Faktor 1 000. Auf dem Erdball liegt die Wanderkarte als feiner Flicken über Frankreich (siehe [[Erdball]], Abschnitt Flicken).

![Übersicht: Frankreich vor 21 000 Jahren, trockener Ärmelkanal, Alpen- und Pyrenäengletscher, Eiskappen im Zentralmassiv](../Erde/Wanderkarte_Uebersicht.jpg)

## Maßstab

| Größe | Lager (Sammel-Testszene) | Wanderkarte |
|---|---|---|
| 1 Einheit | 2,5 m | **2,5 km** |
| eine Bildschirmseite | etwa 46 × 38 Einheiten | 115 × 95 km |
| Dünkirchen – Pyrenäen | – | 378 Einheiten = **10 Seiten** (Kamera: Abstand 36, Neigung 50°, Sichtwinkel 40°) |
| Höhen | wie gebaut | 5-fach überhöht: Mont Blanc 10 Einheiten hoch, Paris 0,3 |
| Menschen | 0,7 Einheiten (1,75 m) | Sinnbild 1,5 Einheiten (in echter Größe wären sie 0,0007 Einheiten groß) |
| Bäume | wie gebaut | Sinnbild 0,7–1,1 Einheiten, bis zu zwei je Waldfeld |
| Zeit | Tag und Nacht in Minuten | **1 Tag = 2,5 s**, Jahreszeit = 91 Tage (knapp 4 min) |
| Tagesstrecke | – | 25 km in der Steppe; Tundra ×1,1, Kiefern ×1,2, Wald ×1,4, Gebirge ×3, Steigung kostet dazu |

Eine Bildschirmseite misst die Kamera senkrecht in der Bildmitte (oberer bis unterer Bildrand am Boden). Der Test rechnet das nach und prüft es mit Strahlen durch die Kamera.

## Daten

`Tools/Erde/wanderkarte.py` (siehe [[Werkzeuge]]) rechnet aus:

- **Höhen:** ETOPO 2022 mit 15 Bogensekunden (NOAA, gemeinfrei, etwa 460 m je Zelle). Vier 15°-Kacheln, zusammen 112 MB; sie liegen nicht im Repo und werden bei Bedarf geladen. Je Feld zählen 6 × 6 Stichproben (halb Mittel, halb Höchstwert, damit Gipfel nicht wegmitteln). Die Projektion ist sinusförmig um 1,3° W: Nord–Süd-Strecken und Flächen stimmen.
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

Drei Fundorte liegen am Eis, und das stimmt so: Gargas lag am Rand des Garonne-Gletschers, der wenige Kilometer daneben bei Montréjeau endete; bei 2,5 km je Feld fällt die Höhle auf das Randfeld. Ebenso fällt Chufín (Tal der Nansa, Kantabrien) auf ein Randfeld des Gebirgseises der Karte. Niaux liegt unter dem Eis von vor 21 000 Jahren, die Bilder entstanden erst vor 14 000 Jahren, als das Eis geschmolzen war.

## Der Stamm

Sieben Figuren der Low-Poly-Menschen, vergrößert, stehen im Vézère-Tal bei Les Eyzies. **Linksklick** auf die Karte: Der Stamm sucht einen Weg (A* über die Felder, nicht über Meer und Gletscher) und wandert los. Die Meldung nennt Strecke und Tage. Unterwegs wippen die Figuren, rastend stehen sie im Kreis um das Lagerfeuer. Oben links stehen Tag, Jahreszeit, gewanderte km, Zone und Höhe am Standort, Länge und Breite und der nächste Fundort.

![Eine Bildschirmseite: der Stamm am Lagerfeuer im Vézère-Tal, Lascaux, Rouffignac, Laugerie-Haute, Cussac, Dordogne](../Erde/Wanderkarte_Vezere_Seite.jpg)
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
| `Tools/Erde/wanderkarte.py` | rechnet die Karte (gut 3 s) |
| `Assets/Landschaft/Erde/Wanderkarte_Frankreich.bytes` | gzip: Eckhöhen (m, Eis = Eisoberfläche), Zone und Stufe je Feld |
| `Assets/Landschaft/Erde/Wanderkarte_Frankreich.json` | Flüsse, Namen, Fundorte, Startpunkt, Projektion |
| `Scripts/Wanderkarte.cs` | baut Gelände (Blöcke zu 64 × 64 Feldern), Meer, Flüsse, Bäume, Namen; Höhe, Zone, Begehbarkeit, Länge/Breite |
| `Scripts/Wanderstamm.cs` | Stamm, Wegsuche, Tage, Tasten, Anzeige; `Seitentiefe` rechnet die Bildschirmseite |
| `Scripts/Spielkamera.cs` | die Kamera der Sammel-Testszene; `Bodenhoehe` lässt sie auf der Karte dem Gelände folgen |
| `Editor/WanderkarteSzene.cs` | baut die Szene |
| `Editor/Tests/WanderkarteTests.cs` | 6 Tests ([[Tests]]) |

## Offen

- Tiere (Mammut-, Rentier- und Pferdeherden) ziehen noch nicht über die Karte.
- Kein Wetter und keine Tageszeit; der Himmel ist der Standardhimmel von Unity mit Dunst.
- Klick auf einen Fundort öffnet noch keine Lagerszene: Der Übergang Karte → Lager ist der nächste Schritt.
- Die Flüsse frieren im Winter nicht zu.
