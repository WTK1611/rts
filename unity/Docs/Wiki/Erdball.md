# Erdball (die Erde vor 21 000 Jahren)

Eine eigene Unity-Szene zeigt die ganze Erde zur Zeit der Jäger und Sammler auf dem **Höhepunkt der letzten Eiszeit** (Letztes Glaziales Maximum, vor rund 21 000 Jahren) als drehbare Low-Poly-Kugel: echte Geografie mit Bergen, Flüssen, Seen und Meeresboden, Eisschilde und Polkappen, Klimazonen, Jahreszeiten je Halbkugel, Sonne mit Achsneigung, Mond, Sterne, Lufthülle, Wolken und Wetter. Szene `Assets/Landschaft/Szenen/Erdball_Eiszeit.unity`, gebaut von `ErdballSzene.cs` (Menü **Landschaft → Erdball (Eiszeit) bauen**). Seit 13.12.2026.

![Europa im Sommer vor 21 000 Jahren: Eisschild über Skandinavien und Britannien, Doggerland, Mammutsteppe, Schwarzes Meer als See](../Erde/Erdball_Europa_Sommer.jpg)

## Maßstab

Erster Erdball **10 × kleiner** als später geplant: Radius **64 Einheiten** (1 Einheit = 100 km; die Erde hat 6 371 km Radius). Ein späterer Ausbau auf Radius 637 (1 Einheit = 10 km) ist nur eine Zahl im Bau (`ErdballSzene.Build(radius, aufloesung)`). Höhen sind **überhöht**, sonst wäre der Mount Everest auf dieser Kugel 0,09 Einheiten hoch: an Land × 25 (Everest gut 2 Einheiten), im Meer × 8 (Marianengraben knapp 1 Einheit tief).

Die Kugel ist eine Würfelkugel aus 6 × 256 × 256 Vierecken (gut 393 000, je rund 39 km), flach schattiert wie alle Modelle des Spiels. Sie wird beim Laden aus den Daten gebaut (auch im Editor), nichts davon liegt als Mesh im Projekt.

## Daten (`Tools/Erde/erde_eiszeit.py`)

Das Python-Skript (numpy, scipy, Pillow) rechnet die Eiszeit-Erde auf ein Raster von 0,25° (1 440 × 720 Zellen) und schreibt nach `Assets/Landschaft/Erde/`:

| Datei | Inhalt |
|---|---|
| `Erde_Eiszeit.bytes` | gzip: je Zelle Höhe (int16, m über dem heutigen Meer, mit Eis), Zone (uint8), Meereis (0 / 1 Winter / 2 ganzjährig) |
| `Erde_Eiszeit_Fluesse.json` | 1 063 Flussläufe als Punktketten (Länge, Breite) mit Rang 0–7 |
| `Erde_Eiszeit_Seen.json` | 585 Seen als Dreiecke mit Spiegelhöhe |
| `Erde_Eiszeit_Namen.json` | Beschriftungen (Gebirge, Eisschilde, Landbrücken, Seen, Meere), 42 Fundorte der Altsteinzeit und 29 Orte der jüngeren Steinzeit |
| `Erde_Eiszeit.json` | Zonen mit Bodenplatte, Seen, Land- und Zonenanteile, Quellen |

**Quellen** (Rohdaten nicht im Repo; das Skript lädt sie, wenn sie fehlen):
- **Höhen:** NOAA ETOPO5 (5 Bogenminuten, Land und Meeresboden, 18,7 MB). Je 3 × 3 Werte ergeben eine Zelle; an Land zählt der höchste Wert zu 55 % mit, damit Gipfel und Grate nicht weggemittelt werden (Everest-Zelle 6 109 m, Altiplano 3 700–4 000 m).
- **Seen und Flüsse:** Natural Earth 1 : 10 Mio. (gemeinfrei): `ne_10m_lakes`, `ne_10m_lakes_pluvial` (eiszeitliche Seen des Großen Beckens), `ne_10m_rivers_lake_centerlines`, `ne_10m_geography_regions_points`, zusammen 13 MB.

**So wird aus der heutigen Erde die Eiszeit-Erde:**

| Schritt | Regel |
|---|---|
| Meeresspiegel | **120 m tiefer** als heute. Was zwischen −120 m und 0 m liegt, ist trockenes Land: **Beringia** (Sibirien–Alaska), **Doggerland** (Nordsee), **Sundaland** (Malaysia–Indonesien), **Sahul** (Australien–Neuguinea–Tasmanien), Persischer Golf, Patagonischer Schelf. Meer ist nur, was mit dem Weltmeer zusammenhängt (über die Datumsgrenze hinweg); Rotes Meer und Mittelmeer bleiben über Bab el-Mandeb und Gibraltar verbunden. |
| Seen | Abgeschlossene Becken: **Neuer Euxinischer See** (das Schwarze Meer war ein Süßwassersee bei −110 m), **Kaspisches Meer**, **Lake Carpentaria** (zwischen Australien und Neuguinea). Dazu alle Seen aus Natural Earth außer Stauseen, Salzpfannen der Trockengebiete und Seen, die damals **trocken** waren (Victoriasee, Tschadsee, Aralsee, Eyresee, Great Salt Lake, Turkana) oder **unter dem Eis** lagen (Große Seen, Ladoga). Die Eiszeitseen **Bonneville** und **Lahontan** kommen aus `ne_10m_lakes_pluvial`. |
| Eisschilde | Umrisse nach Ehlers & Gibbard (2011), Dyke (2004), Hughes u. a. (2016): **Laurentidisch** und **Kordilleren** (Nordamerika bis New York, Ohio und Seattle), **Eurasisch** (Britisch-Irisch, Fennoskandisch, Barents-Kara; bis Berlin, Warschau, Moskauer Gebiet nicht ganz), **Grönland**, **Antarktis** und **Island** bis an die Schelfkante, **Alpen**, **Patagonien**. Dicke als Kuppel aus plastischem Eis: h = √(13,3 · Abstand zum Rand in m), über der Hudson Bay gut 3 km. |
| Gebirgsgletscher | Über der eiszeitlichen Schneegrenze (je nach Breite 0–4 300 m, rund 1 000 m tiefer als heute); im trockenen Landesinneren bis 1 900 m höher, deshalb bleiben **Sibirien und Beringia eisfrei**, wie es war. Tibet (5 600 m) und Altiplano (5 100 m) tragen nur Gletscher auf den höchsten Ketten. |
| Klimazonen | Breitengürtel und Regionen nach der LGM-Vegetationskarte (Ray & Adams 2001, BIOME 6000), Ränder mit Rauschen verzerrt. Höhe: Waldgrenze → Tundra, Felsgrenze → Gebirge, steile Hänge (5 Zellen > 1 800 m Unterschied) → Gebirge. Am Eisrand Kies (Sander, Moränen) und Tundra. |
| Flüsse | Läufe aus Natural Earth, ohne die Teile unter dem Eis. Wo ein Fluss heute ins Meer mündet, fließt er weiter über den trockenen Schelf bis zur eiszeitlichen Küste; die Richtung kommt aus dem Gelände (Priority-Flood): so wird der Rhein mit der Themse zum **Fleuve Manche** im Ärmelkanal. |
| Meereis | Ganzjährig im Nordpolarmeer und um die Antarktis; im Winter im Nordatlantik bis etwa 45–50° N, im Beringmeer, Ochotsk- und Japanischen Meer, im Süden bis rund 47° S (nach CLIMAP, GLAMAP, MARGO). |

**Anteile an der Landfläche** (Land 34,8 % der Erde, heute 29 %): Eis 24 %, Mammutsteppe 16 %, Wüste 15 %, Savanne 13 %, Tundra 7 %, Regenwald 5 %, Trockenwald 4 %, Halbwüste 4 %, Gebirge 4 %, Wald 3 %, Taiga 2 %, Seen 1 %, Polarwüste 1 %.

![Karte der Eiszeit-Erde: Zonen, Eis, Meereis im Winter (hellblau), Flüsse und Seen](../Erde/Erde_Eiszeit_Karte.jpg)

## Klimazonen und Bodenplatten

Jede Zone zeigt die Farben einer Bodenplatte (Dunkel, Mittel, Hell in Flecken wie auf der Kachel) in der passenden Jahreszeit. Dafür kamen **vier neue Bodenplatten** dazu: Eis, Tundra, Steppe, Regenwald (siehe [[Objekte]]); die sieben vorhandenen werden weiter genutzt.

| Zone | Bodenplatte | Wo vor 21 000 Jahren |
|---|---|---|
| Meer, See | Wasser | Meeresgrund nach Tiefe abgedunkelt (Tiefsee, Hang, Schelf), darüber halbdurchsichtige Meeresoberfläche mit Sonnenglanz |
| Eis | Eis (neu) | Eisschilde, Gletscher, Meereis |
| Polarwüste | Kies | Eisrand (Sander, Moränen), nördlich 76° |
| Tundra | Tundra (neu) | am Eis, Hochlagen, Südspitze Südamerikas |
| Mammutsteppe | Steppe (neu) | von Frankreich über Kasachstan bis Alaska, dazu Prärie und Pampa |
| Taiga | Moos | nur kleine Rückzugsgebiete (Appalachen, Japan, Mandschurei) |
| Wald | Gras | Südosten der USA, Südchina, Balkan, Kaukasus, Südostbrasilien, Ostaustralien |
| Savanne | Steppe (Sommerkleid) | Sahel, Ostafrika, Indien, Cerrado, Nordaustralien |
| Halbwüste | Erde | Iran, Arabien-Rand, Kalahari-Rand, Patagonien-Vorland, Australien |
| Wüste | Sand | **Sahara bis 14° N**, Arabien, Thar, Taklamakan, Gobi, Atacama, Inneraustralien |
| Regenwald | Regenwald (neu) | nur Rückzugsgebiete: Amazonas-Kern, Kongobecken, Westafrika, Sundaland, Neuguinea |
| Gebirge | Stein | Hochgebirge über der Felsgrenze und steile Ketten |
| Trockenwald | Gras (Sommerkleid) | Mittelamerika, Zentralafrika, Indochina |

## Jahreszeiten je Halbkugel

Die Uhr ist der vorhandene `Jahresverlauf` (45 s je Jahreszeit; Jahreszeit = Nordhalbkugel). Der **Süden hat die Gegenjahreszeit**. In den Tropen (zwischen den Wendekreisen) und in warmen Zonen (Savanne, Halbwüste, Wüste, Regenwald, Trockenwald) bleibt das Sommerkleid. **Schnee** nur, wo es kalt ist (Eis, Tundra, Polarwüste, Taiga, Gebirge, polwärts von 42° oder über 1 800 m); milde Winter zeigen Herbstfarben. Das **Meereis** wächst im Winter und Frühling der jeweiligen Halbkugel und schmilzt im Sommer zurück.

![Europa im Winter: Schnee bis ans Mittelmeer, Wintereis im Nordatlantik](../Erde/Erdball_Europa_Winter.jpg)

## Himmel, Sonne, Mond, Sterne

`ErdballHimmel.cs`: Die Erde dreht sich in **24 s** einmal von West nach Ost (Tag- und Nachtgrenze wandert). Die Sonne steht fest im Raum; ihre Höhe folgt der **Achsneigung 23,44°**: Frühlingsanfang über dem Äquator, Sommeranfang über dem nördlichen Wendekreis, Winteranfang über dem südlichen. Am Nordpol herrscht dann Polarnacht. Sonnenscheibe und Sterne nutzen den Shader `Landschaft/Himmel` der Sammel-Testszene; 2 600 Sterne in verschiedenen Größen und ein Band aus 5 000 schwachen Sternen als **Milchstraße**. Der **Mond** ist eine Low-Poly-Kugel mit Kratern, umläuft die Erde in 29,5 Tagen mit 5° Bahnneigung und zeigt immer dieselbe Seite; seine **Phasen** entstehen von selbst durch das Sonnenlicht. Eine **Lufthülle** (Shader `Landschaft/Atmosphaere`) leuchtet blau am Rand der Tagseite. Die Nachtseite ist dunkel; nur die **Lagerfeuer** an den Fundorten leuchten orange.

## Wolken und Wetter

`ErdballWetter.cs`: 260 Wolken aus Icosphere-Klumpen wie in der Sammel-Testszene, mit der Erde drehend. Sie entstehen nach dem Klima:
- in der **innertropischen Konvergenzzone** (wandert mit der Sonne: halbe Deklination + 2°), dort viel Regen und **Gewitter mit Blitzen**;
- an den **Sturmbahnen** der mittleren Breiten (um 44° N und 48° S), Regen, im kalten Winter **Schnee**, Stürme;
- über den Polen; kaum über den **Wüsten** der Wendekreise.

Sie ziehen mit den **Windgürteln**: Passat nach Westen, Westwinddrift nach Osten, polare Ostwinde. **Wirbelstürme** (Wetter.Art Sturm) entstehen über warmem Meer zwischen 9° und 25° im Sommer der Halbkugel, drehen sich (Nord gegen, Süd mit dem Uhrzeigersinn) und ziehen polwärts. Regenwolken sind dunkler und haben Regenstriche bis zum Boden, über kaltem Land Schneeflocken. Die Arten sind dieselben wie im Spiel (`Wetter.Art`: Klar, Wolkig, Regen, Wind, Sturm, Gewitter). Jede Wolke lebt 25–75 s, dann entsteht anderswo eine neue.

## Wo lebten die Menschen in der Steinzeit?

Vor 21 000 Jahren lebten alle Menschen als **Jäger und Sammler**, weltweit vermutlich nur einige Hunderttausend bis wenige Millionen. Sie mieden das Eis und die kältesten Steppen und drängten sich in **Rückzugsgebiete** mit Wasser, Wild und Brennholz: Südwestfrankreich und Nordspanien, die Ukraine und der Don, das Niltal, die Levante, Süd- und Ostafrika, Südasien, Sundaland, Sahul. Weil das Meer 120 m tiefer lag, liefen sie über Landbrücken: von Asien nach Australien fehlten nur kurze Meeresstraßen, Tasmanien und Neuguinea hingen an Australien, Beringia verband Sibirien mit Alaska. Viele Küstenlager von damals liegen heute unter Wasser.

Die Szene markiert **42 Fundorte der Altsteinzeit** (▲ und Lagerfeuer, Taste M springt von einem zum nächsten; oben links stehen Alter und Fund). Alle sind bekannte, gut erforschte Fundstätten. Die meisten stammen aus der Zeit um das Kältemaximum, einige berühmte sind älter (Chauvet 36 000, Hohle Fels 40 000, Madjedbebe 65 000 Jahre) oder jünger (Gönnersdorf, Monte Verde):

| Gegend | Fundorte |
|---|---|
| Europa (Eiszeitkunst, Mammutjäger) | Lascaux und Dordogne (Solutréen), Altamira und Kantabrien, Parpalló, Chauvet, Grotte Cosquer (Eingang heute 37 m unter dem Meer), Hohle Fels, Willendorf, Dolní Věstonice, Předmostí, Gönnersdorf, Pincevent, Kostenki (Don), Mesyn und Meschyritsch (Hütten aus Mammutknochen), Sungir |
| Sibirien, Ostasien | Mal'ta am Baikal (Verwandte der ersten Amerikaner), Afontova Gora, Yana jenseits des Polarkreises, Ushki-See (Kamtschatka), Zhoukoudian, Shuidonggou, Xianrendong (älteste Tonscherben), Japan |
| Afrika, Levante | Ohalo II am See Genezareth (Grashütten, Wildgetreide), Wadi Kubbaniya am Nil, Taforalt, Haua Fteah, Ishango, Border Cave, Apollo-11-Höhle |
| Sundaland, Sahul | Niah-Höhle (Borneo), Liang Bua (Flores), Madjedbebe, Devil's Lair, Lake Mungo, Ivane-Tal (Neuguinea), Warreen-Höhle (Tasmanien) |
| Amerika | White Sands (Fußspuren genau aus dem Kältemaximum), Bluefish-Höhlen in Beringia (umstritten), Meadowcroft, Paisley-Höhlen, Monte Verde, Fell-Höhle |

### Zweite Ebene: jüngere Steinzeit (Taste J)

Bekannte Orte wie Stonehenge oder Göbekli Tepe sind **viel jünger** als die Eiszeit: Sie entstanden, als das Eis geschmolzen war, das Meer gestiegen und die Menschen sesshaft wurden. Auf dem Erdball von vor 21 000 Jahren gab es sie noch nicht; Taste **J** schaltet auf diese zweite Ebene um (■ mit Alter im Namen, graues Steinmal; die Eiszeit-Fundorte sind dann aus, damit sich die Namen nicht überlagern; Taste M springt zwischen den Orten der gezeigten Ebene). Der Vergleich zeigt etwas: **Skara Brae** und **Newgrange** stehen noch auf dem Eisschild, **Ötzi** im Alpengletscher, **Stonehenge** in der Tundra am Eisrand. **Karnak** ist zum Vergleich dabei, gehört aber schon in die Bronzezeit der Pharaonen.

| Gegend | Orte (Alter in Jahren vor heute) |
|---|---|
| Vorderasien (erste Bauern und Tempel) | Göbekli Tepe (11 600), Nevalı Çori (10 400), Jericho (11 000), ʿAin Ghazal (10 000), Çatalhöyük (9 100) |
| Europa | Lepenski Vir (9 000), Langweiler (7 300, Bandkeramik), Varna (6 500, ältestes Gold), Carnac (6 500), Pfahlbauten am Bodensee (5 900), Ġgantija und Ħal Saflieni auf Malta (5 600, 5 500), Ötzi (5 300), Newgrange (5 200), Los Millares (5 200), Skara Brae (5 100), Stonehenge (5 000), Avebury (4 600) |
| Afrika | Nabta Playa (7 000, Steinkreis in der grünen Sahara), Karnak (4 000, Bronzezeit) |
| Asien, Neuguinea | Mehrgarh (9 000), Jiahu (9 000), Kuk-Sumpf (9 000, Feldbau), Hemudu (7 000, Reis), Banpo (6 500), Sannai-Maruyama (5 900, Jōmon) |
| Amerika | Guilá Naquitz (10 000, Kürbis), Caral (5 000, Pyramiden ohne Metall), Poverty Point (3 500) |

![Ebene jüngere Steinzeit in Europa: Stonehenge, Avebury und Carnac in der Tundra, Skara Brae und Newgrange noch unter dem Eis, Ötzi im Alpengletscher](../Erde/Erdball_Jungsteinzeit_Europa.jpg)
![Ebene jüngere Steinzeit in Vorderasien: Göbekli Tepe, Çatalhöyük, Jericho, Nabta Playa, Karnak](../Erde/Erdball_Jungsteinzeit_Vorderasien.jpg)

Die Listen mit Alter und Fund stehen in `erde_eiszeit.py` (`MENSCHEN`, `SPAETER`) und in `Erde_Eiszeit_Namen.json`.

![Europa aus der Nähe: Fundorte, Gebirge, Flüsse, Eisschild](../Erde/Erdball_Europa_Nah.jpg)

## Bedienung

`ErdballKamera.cs` (Input System): **linke Maustaste ziehen** dreht, **Mausrad** (oder Bild ↑/↓) zoomt von gut 5 Erdradien bis knapp über die Berge (über dem Flicken in Frankreich bis 220 km; dort führt eine weitere Raste auf die Wanderkarte, [[Zoomkette]]), **Pfeiltasten** drehen. **1–4** Jahreszeit (Nord: Frühling … Winter), **Leertaste** Zeit anhalten, **+ / −** Zeitraffer (× 0,25 bis × 16), **N** Namen ein/aus, **M** nächster Fundort, **J** Ebene jüngere Steinzeit, **K** heutige Küste im Flicken, **V** Pflanzen im Flicken, **S** mit der Sonne mitdrehen (Tagseite bleibt vorn), **H** Anzeige aus. Oben links stehen Tag, Uhrzeit in Greenwich, Sonnenstand, Jahreszeiten beider Halbkugeln, Zahl der Regen-, Gewitter- und Sturmwolken und was unter der Bildmitte liegt (Zone, Höhe). Namen erscheinen je nach Abstand: Meere und Eisschilde von weit, Gebirge, Länder und Seen näher, Fundorte aus der Nähe.

![Beringia: die Landbrücke zwischen Sibirien und Alaska, eisfrei, Kordilleren-Eisschild](../Erde/Erdball_Beringia.jpg)
![Nordpol im Sommer: Eisschilde, ganzjähriges Meereis](../Erde/Erdball_Nordpol.jpg)
![Amerika: Laurentidischer Eisschild bis an die Großen Seen, Lake Bonneville](../Erde/Erdball_Amerika.jpg)
![Afrika: Sahara bis 14° N, Regenwald nur im Kongobecken und in Westafrika](../Erde/Erdball_Afrika.jpg)
![Südostasien und Australien: Sundaland, Sahul, Lake Carpentaria](../Erde/Erdball_Asien_Australien.jpg)
![Nachtseite mit Lagerfeuern](../Erde/Erdball_Nacht_Feuer.jpg)

## Die Spielwelt auf dem Globus

Die Spielwelt ist 160 × 160 Einheiten groß, eine Einheit sind etwa 2,5 m ([[Welt]]): rund **400 m × 400 m**, eine Lichtung mit Lager, Wald, See und Bach. Auf dem Erdball wäre sie:

| Erdball | 1 Einheit | Spielwelt auf dem Globus | Verhältnis |
|---|---|---|---|
| Radius 64 (heute) | 100 km | 0,004 Einheiten | ein Viereck des Globus (39 km) ist etwa **100 Spielwelten breit**, also rund 10 000 Spielwelten groß |
| Radius 637 (geplant) | 10 km | 0,04 Einheiten | ein Viereck (3,9 km) ist etwa 10 Spielwelten breit |
| Spielmaßstab | 2,5 m | 160 Einheiten | die Erde hätte einen Radius von 2,5 Mio. Einheiten; das kann Unity mit seinen Gleitkommazahlen nicht mehr genau darstellen (ab etwa 100 000 Einheiten vom Ursprung ruckeln Figuren) |

Die Spielwelt ist auf dem Globus also kleiner als ein Pixel. Einbinden ließe sie sich nur über **Zoomstufen**: Globus → Landschaft der Gegend (z. B. 40 × 40 km aus denselben Daten, mit den Bodenplatten als Kacheln) → die Spielwelt als eigene Szene an einem gewählten Punkt, etwa in der Dordogne oder am Don. Dabei würde der Globus Klima, Jahreszeit, Höhe und Zone für den Ort liefern (`Erdball.ZoneBei`, `HoeheBei`).

### Beispiel: in 10 Bildschirmseiten durch Frankreich

Daraus ist die [[Wanderkarte]] geworden: erst 1 Einheit = 2,5 km (genau 1 000 × größer als im Lager, Dünkirchen bis Pyrenäen in 10 Bildschirmseiten), seit dem 14.12.2026 fünfmal feiner mit 1 Einheit = 500 m (200 × größer als im Lager, 50 Bildschirmseiten). Die Höhen stammen aus ETOPO 2022 mit 15″. Das ergibt drei Stufen: **Erdball** (Überblick) → **Wanderkarte** (der Stamm zieht als Gruppe über Steppe, Flüsse und an den Eisrand) → **Lager** (die Sammel-Testszene, 1 Einheit = 2,5 m). Mit dem Mausrad geht es durch alle drei hindurch: [[Zoomkette]].

### Warum die Küsten anders aussehen als heute

Der Erdball zeigt die Erde vor 21 000 Jahren, auf dem Höhepunkt der letzten Eiszeit. Damals war so viel Wasser als Eis an Land gebunden, dass der Meeresspiegel rund **120 m tiefer** lag. Alles Meer, das heute flacher als 120 m ist, war trockenes Land:

- **Ärmelkanal und Nordsee** waren eine Ebene. England hing am Festland, ein großer Fluss (Ärmelkanal-Strom aus Seine, Somme und Themse) floss nach Westen in den Atlantik.
- **Doggerland** verband England mit den Niederlanden und Dänemark.
- Vor der **Bretagne** und **Cornwall** lag die Keltische Ebene; die Küste der Biskaya lag weiter draußen.
- **Britannien und Irland** lagen bis etwa auf Höhe von Wales unter einem Eisschild, Skandinavien unter einem noch größeren.

Damit man trotzdem weiß, wo man ist, zeigt der Flicken die **heutige Küste als helle Linie** (Taste K).

### Flicken: die Wanderkarte auf dem Erdball

Über Frankreich liegt die [[Wanderkarte]] als feiner **Flicken** auf der Kugel. Dort ist jedes Viereck 2,5 km breit statt rund 39 km, also etwa 15-mal feiner. Seit die Wanderkarte 500 m je Feld hat (14.12.2026), liest der Erdball eine eigene, grobe Fassung derselben Karte (`Erdball_Flicken_Frankreich.*`, 640 × 700 Felder), die `wanderkarte.py` im ersten Durchgang rechnet. Die feine Karte hätte 25-mal so viele Vierecke. Die Höhen stammen aus ETOPO 2022 (15″) statt ETOPO5. Ein Flicken für die ganze Erde in dieser Auflösung bräuchte rund 100 Millionen Vierecke und etwa 10 GB Höhendaten, deshalb gibt es ihn nur dort, wo die Wanderkarte schon gerechnet ist.

| | grobe Kugel | Flicken |
|---|---|---|
| Fläche | ganze Erde | Pyrenäen bis Schottland und Jütland, Atlantik (12,5° W) bis Alpen (1 600 × 1 750 km) |
| Viereck | rund 39 km | 2,5 km (5 × 5 Felder der Wanderkarte) |
| Vierecke | 6 × 256 × 256 = 393 216 | 640 × 700 = 448 000 |
| Höhendaten | ETOPO5 (5′) | ETOPO 2022 (15″) |

![Westeuropa vor 21 000 Jahren auf dem Erdball: in der Mitte der Flicken von den Pyrenäen bis 58° N mit Eisschild über Britannien, Doggerland, Flüssen und der hellen Linie der heutigen Küste](../Erde/Erdball_Flicken_frankreich.jpg)

So passt der Flicken auf die Kugel:

- **Aussparen:** Grobe Vierecke, deren vier Ecken alle im Flicken liegen, werden nicht gebaut (bei Auflösung 256 sind es 1 961). Seen und Flüsse der Kugel fallen im Flicken weg; dort zeigt die Wanderkarte ihre eigenen 322 Flüsse.
- **Höhe:** Die große Form kommt von der Kugel, also dieselbe Höhe mit derselben Überhöhung (Land 25-fach). Dazu kommen die feinen Täler und Grate der Wanderkarte, 8-fach überhöht (`FlickenUeberhoehung`). Mit 25-fach wären 2,5 km breite Täler senkrechte Schluchten.
- **Rand:** Auf den äußeren 20 Feldern (50 km, `FlickenRand`) gehen die Einzelheiten gegen null. So schließt der Flicken ohne Stufe an die Kugel an. Ganz am Rand liegt er knapp unter der Kugel, deren Randvierecke dort ein Stück überstehen.
- **Küste:** Land liegt über, Meer unter dem eiszeitlichen Meeresspiegel. Es gilt die Küste der Wanderkarte; das Meer ist nach der Tiefe getönt wie auf der Kugel. Ecken zwischen Land und Meer liegen genau auf der Wasserlinie. Vorher kippten schmale Sandrücken mit ihren Ecken unter Wasser und wirkten als schwarze Zacken.
- **Heutige Küste:** Eine feine helle Linie zeigt die Küste von heute (Taste **K**), damit Bretagne, Cornwall und die Niederlande zu erkennen sind. Über dem eiszeitlichen Meer liegt sie knapp über dem Wasser.
- **Namen:** Aus der Nähe zeigt der Flicken auch die Namen der Wanderkarte (Bretagne, Cornwall, Keltische Ebene, Doggerland, Jütland, Ärmelkanal-Strom …). Die groben Namen der Kugel im Flicken weichen ihnen.
- **Farben und Jahreszeiten:** Zone und Stufe kommen aus der Wanderkarte, die Farben aus derselben Palette der Bodenplatten. Der Flicken färbt sich mit der Kugel um.
- **Fundorte:** Kommt die Kamera näher als 1,25 Erdradien (`FlickenNah`), zeigt der Flicken die 39 Fundorte der Wanderkarte mit kleinem Feuer. Dafür verschwinden die groben Sammelorte des Erdballs samt großem Feuer, etwa „Lascaux und Dordogne“. Überdecken sich zwei feine Namen auf dem Bildschirm, bleibt nur der erste stehen. Taste **M** springt weiter nur die groben Fundorte an.
- **Kamera:** Sie startet über Frankreich (47° N, 1,5° O, Abstand 1,3 Erdradien). Über dem Flicken darf sie bis 2,2 Einheiten (220 km) an den Meeresspiegel heran, sonst bis 6 Einheiten. So nah bleibt sie über dem Flicken: Drehen über seinen Rand hinaus wird zurückgenommen. Erst wer weiter als `MinAbstand` herauszoomt, kann wieder um die ganze Erde drehen.
- **Stamm zum Größenvergleich:** Im Vézère-Tal bei Les Eyzies (44,94° N, 1,01° O, `StammLager`; bis 14.12.2026 an der Somme) steht derselbe Stamm wie auf der Wanderkarte und im Lager ([[Zoomkette]]), 25 Menschen: Feuer und Name, darum zwei orange Ringe für **einen Tag zu Fuß (25 km)** und eine **Jahresrunde (150 km)**. Die Menschen selbst wären auf dem Erdball nur Millionstel einer Einheit groß, die Ringe zeigen die Größe. Der Name bleibt bei Überdeckung immer stehen.
- **Pflanzen:** Jedes Feld trägt Sinnbilder nach seiner Zone (`ErdballPflanzen.cs`), wie die Bäume der Wanderkarte. Zusammen sind es rund 288 000 Pflanzen mit 2,9 Millionen Ecken, je 64 × 64 Felder zu einem Mesh gefasst. Sie liegen im Material des Bodens und werden deshalb wie das Gelände beleuchtet. Aus der Ferne (weiter als 1,25 Erdradien) sind sie ausgeblendet, Taste **V** schaltet sie ab.

| Zone | Pflanzen je Feld (Erwartung) |
|---|---|
| Mammutsteppe | Trockengras 0,8, Gras 0,4, Kräuter (Beifuß) 0,25, Zwergstrauch 0,05 |
| Tundra | Zwergstrauch (Zwergbirke, Weide) 0,6, Gras 0,5, Kräuter 0,1, einzelne Birken und Kiefern |
| Kiefern und Birken | Kiefer 1,0, Birke 0,5, Zwergstrauch 0,2, Gras 0,25 |
| Wald | Birke 1,2, Kiefer 0,7, Strauch 0,4, Gras und Kräuter |
| Schotterebene, Gebirge | vereinzelt Trockengras, Gras, Zwergstrauch |
| Meer, See, Eis | keine |

  Die Formen sind schlicht: Kiefer als fünfseitiger Kegel, Birke als Krone (Doppelpyramide), Gräser, Kräuter und Sträucher als dreiseitige Pyramiden. Ein Baum ist 1 Feld hoch (2,5 km, Sinnbild), Sträucher und Gräser 0,3 bis 0,45 Felder. Die Farben wechseln mit der Jahreszeit: im Herbst gelbe Birken und rote Zwergsträucher, im Winter Schnee auf Sträuchern und Gräsern, die Birken kahl.
- **Abfragen:** `Punkt(breite, länge)` liefert im Flicken die feine Höhe, so stehen Namen, Feuer und Steinmale auf dem feinen Gelände. `ImFlicken`, `FlickenFeld`, `FlickenGrad` und `FlickenHoehe` rechnen zwischen Breite/Länge und den Feldern der Wanderkarte um, mit derselben Projektion wie `wanderkarte.py`.

![Vézère-Tal aus 260 km Höhe: Lascaux, Font-de-Gaume, Cussac, Flüsse der Wanderkarte, rechts die Gletscher des Zentralmassivs](../Erde/Erdball_Flicken_dordogne.jpg)
![Alpen im Flicken: Eisstromnetz mit Graten und Tälern](../Erde/Erdball_Flicken_alpen.jpg)
![Stamm an seinem ersten Platz an der Somme mit den Ringen für einen Tag zu Fuß (25 km) und eine Jahresrunde (150 km); links der trockene Ärmelkanal, Bretagne und Cornwall an der hellen Linie der heutigen Küste](../Erde/Erdball_Flicken_stamm.jpg)
![Der Stamm aus der Nähe (noch an der Somme): der Tagesring misst 50 km im Durchmesser](../Erde/Erdball_Flicken_stamm_nah.jpg)
![Der Stamm im Vézère-Tal: von hier geht es mit dem Mausrad weiter auf die Wanderkarte](../Erde/Zoomkette_1_erdball.jpg)
![Pflanzen in Aquitanien aus der Nähe: Kiefern-Birken-Wälder an den Flüssen, dazwischen Steppe mit Gräsern](../Erde/Erdball_Pflanzen_aquitanien.jpg)
![Pflanzen an der Somme: Tundra mit Zwergsträuchern und Gras rund um den ersten Platz des Stamms](../Erde/Erdball_Pflanzen_somme.jpg)
![Aquitanien im Herbst: Birken gelb, Zwergsträucher rot](../Erde/Erdball_Pflanzen_herbst.jpg)
![Aquitanien im Winter: Schnee, die Kiefern dunkel, die Birken kahl](../Erde/Erdball_Pflanzen_winter.jpg)
![Bretagne aus der Nähe: die heutige Küste als helle Linie, vor 21 000 Jahren war ringsum Land](../Erde/Erdball_Flicken_bretagne.jpg)
![Westrand: Keltische Ebene vor Cornwall, Sandrücken am Schelfrand, dahinter der Atlantik; oben der Rand des Eisschilds über Irland](../Erde/Erdball_Flicken_westen.jpg)
![Westeuropa von weiter weg: der Flicken in der groben Kugel](../Erde/Erdball_Flicken_europa.jpg)

Die Daten liest der Erdball mit derselben Funktion wie die Wanderkarte (`Wanderkarte.LeseRaster`) aus `Erdball_Flicken_Frankreich.bytes`. `python3 wanderkarte.py` schreibt Flicken und Wanderkarte zusammen; ein Test prüft, dass beide dieselbe Projektion, dieselben Flüsse und zu mehr als 85 % dieselben Zonen haben.

## Dateien

| Datei | Aufgabe |
|---|---|
| `Tools/Erde/erde_eiszeit.py` | Daten rechnen (Aufruf `python3 erde_eiszeit.py`, gut 4 s) |
| `Scripts/Erdball.cs` | Kugel, Meer, Meereis, Seen, Flüsse, Lufthülle, Beschriftung, Jahreszeitenfarben; Abfragen `HoeheBei`, `ZoneBei`, `MeereisBei`, `Punkt` |
| `Scripts/ErdballHimmel.cs` | Erddrehung, Sonne mit Achsneigung, Mond, Sterne |
| `Scripts/ErdballWetter.cs` | Wolken, Windgürtel, Regen, Schnee, Gewitter, Wirbelstürme |
| `Scripts/ErdballFlicken.cs` | Flicken: Wanderkarte Frankreich fein auf der Kugel (Gelände, Flüsse, Fundorte, Umrechnung) |
| `Scripts/ErdballPflanzen.cs` | Pflanzen im Flicken: Sinnbilder je Feld nach Zone, Farben je Jahreszeit |
| `Scripts/ErdballKamera.cs` | Drehen, Zoomen (über dem Flicken näher), Tasten, Anzeige |
| `Editor/ErdballSzene.cs` | Szene bauen, Farben aus den Bodenplatten lesen (`Palette()`) |
| `Shader/Vertexfarbe.shader`, `Shader/Atmosphaere.shader` | Erde (Vertexfarben, Sonne, dunkle Nacht), Lufthülle |
| `Editor/Tests/ErdballTests.cs`, `Editor/Tests/ErdballFlickenTests.cs` | Tests (siehe [[Tests]]) |

## Noch offen

- Die Kacheln selbst (Halme, Kiesel, Spalten) sind bei 39 km je Viereck nicht zu sehen; erst ein näherer Erdball (Radius 637 oder Ausschnitte) kann die Bodenplatten als Modelle zeigen. Ein erster Ausschnitt ist der Flicken über Frankreich (2,5 km).
- Feine Flicken gibt es nur über Frankreich. Weitere Gegenden bräuchten je eine eigene Wanderkarte; für die ganze Erde wären Kacheln nötig, die beim Heranzoomen feiner werden.
- Die Eisumrisse sind von Hand nach Karten gesetzt (rund 50 Punkte je Schild), keine Modellrechnung.
- Die Wolken zeigen das Klima, kein gerechnetes Wetter.
- Dicht beieinander liegende Orte überlagern sich mit den Namen (Jericho und ʿAin Ghazal, Göbekli Tepe und Nevalı Çori, die beiden Malta-Orte).
