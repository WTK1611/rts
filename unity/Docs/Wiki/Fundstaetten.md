# Fundstätten und heilige Plätze

Echte Fundorte der Steinzeit mit Koordinaten zum Eintragen in die Karte: Bilderhöhlen, Felsdächer, Lagerplätze, Gräber und die Bauten der Jungsteinzeit (Steinreihen von Carnac, Stonehenge, Dolmen, Menhire). Gesucht wurde im Rechteck 6° West bis 10° Ost und 42° bis 52° Nord. Das umfasst Frankreich, Südengland, die Benelux-Länder, Westdeutschland, die Schweiz und Nordspanien, also das Gebiet der [[Wanderkarte]] und etwas mehr. Dazu kommen einige berühmte Orte weiter weg.

**Datei:** `unity/Tools/Erde/fundstaetten.csv` (im Wiki: [fundstaetten.csv](daten/fundstaetten.csv)). Sie hat 354 Orte, davon 307 auf der Wanderkarte. Trennzeichen ist das Semikolon, die Kodierung UTF-8.

| Spalte | Inhalt |
|---|---|
| `name` | Name, deutsch, wenn Wikidata einen hat, sonst französisch, englisch oder spanisch |
| `breite`, `laenge` | Koordinaten in Grad (WGS 84), **unverändert aus Wikidata** (P625), auf 4 Stellen gerundet (etwa 10 m) |
| `art` | Bilderhöhle, Fundplatz, Dolmen, Menhir, Steinreihe, Steinkreis, Henge, Erdwerk, Grabhügel, Bergwerk, Denkmal |
| `kultur`, `alter_vor_heute` | Kultur und Richtwert des Alters in Jahren vor heute; leer, wenn ungeprüft |
| `gruppe` | Zeitgruppe 1–7, siehe unten |
| `alter_quelle` | **W** = aus den gelesenen Wikipedia-Artikeln ([[Steinzeit-Leben]]); **S** = steht schon im Spiel (`wanderkarte.py`); **F** = aus dem Fachwissen, **nicht nachgeprüft**; leer = unbekannt |
| `fund` | was dort gefunden wurde, kurz |
| `auf_wanderkarte`, `feld_x`, `feld_z` | ob der Ort im Kartenrechteck liegt, und seine Feldkoordinaten nach der Projektion von `wanderkarte.py` (`nach_xz`, 1 Feld = 2,5 km; auf der Wanderkarte mit 500 m je Feld das Fünffache). Ob das Feld in der Eiszeit Meer oder Eis ist, ist nicht geprüft |
| `wikidata`, `sitelinks` | Wikidata-Kennung und Zahl der Wikipedia-Sprachen (ein Maß für die Bekanntheit) |

**Wie die Liste entstand (14.12.2026):** Abfragen an den Wikidata-Abfragedienst nach den Klassen „Höhle mit vorgeschichtlicher Kunst“ (Q11269813), „Fundplatz der Altsteinzeit“ (Q12137573), Dolmen, Menhir, Steinreihe, Steinkreis, Ganggrab, Henge, Grabhügel, Feuersteinbergwerk und Erdwerk im Rechteck sowie nach Zeitabschnitten (P2348). Dazu kamen Namenssuchen für bekannte Orte, die in keiner Klasse standen (Hohle Fels, Pincevent, Solutré, Creswell Crags und weitere). Bei Megalithen sind nur Orte mit mindestens 4 Wikipedia-Sprachen dabei, sonst wären es Tausende Dolmen. Ausgeschlossen wurden römische, eisen- und bronzezeitliche Grabhügel (Hochdorf, Vix, Magdalenenberg, belgische Römerhügel) und Fehltreffer.

**Grenzen:**
- Bei einigen Orten liegt die Koordinate auf dem Dorf, nicht auf dem Fundplatz: Gönnersdorf, Andernach, Verberie, Le Grand-Pressigny, Wéris, Chassey-le-Camp, Herxheim und Maisières. Bei Bonn-Oberkassel liegt sie auf dem Bahnhof, bei Gavrinis und Er Lannic auf der Insel, bei Unteruhldingen auf dem Museum.
- Ohne Koordinate in Wikidata: **Volgu** (Hortfund der großen Lorbeerblattspitzen, Gemeinde Rigny-sur-Arroux, 46.5328, 4.0278) und **Combe Saunière** (erste sichere Speerschleuder, Gemeinde Sorges, 45.3078, 0.8733). Die Zahlen in Klammern sind die Koordinaten der Gemeinde, nicht des Fundplatzes; beide stehen nicht in der Datei.
- Altersangaben mit **F** sind Richtwerte aus dem Gedächtnis und sollten vor dem Einbau geprüft werden. Viele Bilderhöhlen haben mehrere Phasen; dann steht eine Spanne da.
- Die Liste ist nicht vollständig. Allein in Frankreich gibt es etwa 150 Bilderhöhlen und in Spanien etwa 125 (Höhlenmalerei). In der Datei stehen 100 Bilderhöhlen.

## Für das Spiel

Unser Stamm lebt vor 21 000 Jahren im **Solutréen**. Für ihn haben die Orte drei verschiedene Bedeutungen:

| Zeitgruppe | Für den Stamm vor 21 000 Jahren | Vorschlag |
|---|---|---|
| 1 Alt- und Mittelpaläolithikum | uralt, nur Knochen und Steine im Boden | Fundstelle: Ein Kind findet einen alten Faustkeil (Ereignis) |
| 2 Aurignacien und Gravettien (45 000–22 000) | **schon da**: Chauvet, Cussac, Gargas, Pech Merle, Arcy-sur-Cure und Cosquer sind bemalt, die Maler vergessen | **Ahnenhöhle**: heiliger Ort, Feiern dort geben mehr Zusammenhalt; den Eingang muss ein Kundschafter finden ([[Alltag]]) |
| 3 Solutréen (22 000–17 500) | **Gegenwart**: Laugerie-Haute, Solutré, Roc-de-Sers, Tête du Lion, Fourneau du Diable, Le Placard | gute Lagerplätze, Jagdplätze und Treffpunkte mit Nachbargruppen |
| 4 Magdalénien und Azilien (ab etwa 18 000) | **noch nicht da**: Lascaux, Font-de-Gaume und Niaux sind leere Höhlen, in Altamira fehlt die berühmte Decke noch | **Höhle, die der Stamm bemalen kann** (Fettlampe, Farbe, [[Steinzeit-Wirtschaft]]); ein Bild macht sie zum heiligen Ort |
| 6 Jungsteinzeit (7 000–4 000) | gibt es nicht | spätere Karte, Ebene Jungsteinzeit ([[Erdball]], Taste J) |

**Küste:** Cosquer (bei Marseille) liegt heute 37 m unter dem Meer. Vor 21 000 Jahren lag der Eingang an Land, die Wanderkarte rechnet mit 120 m tieferem Meer. Südengland ist mit dem Festland verbunden, Creswell Crags und Kents Cavern sind zu Fuß erreichbar, wenn auch nahe am Eis.

**Dichte:** Die meisten Orte liegen im Südwesten: Vézère-Tal (Les Eyzies), Quercy, Pyrenäen und Kantabrien. Das passt zu den Refugien des Letzteiszeitlichen Maximums ([[Steinzeit-Leben]]). Der Norden Frankreichs ist fast leer.

## Abgleich mit der Wanderkarte

Die [[Wanderkarte]] (`unity/Tools/Erde/wanderkarte.py`) kennt 39 Fundorte (`FUNDORTE`) und 8 Orte der Jungsteinzeit (`SPAET`). In den Tabellen unten sind sie in der Spalte **Spiel** mit ✔ markiert. Die Koordinaten im Spiel sind auf 0,01° gerundet und stimmen mit Wikidata auf wenige Kilometer überein.

Am 14.12.2026 kamen 17 Orte dazu (jetzt 39 Fundorte der Eiszeit): Pair-non-Pair, La Gravette, Goyet, Tête du Lion, Grotte Chabot, Gorge d'Enfer, Fourneau du Diable, Roc-de-Sers, Le Placard, Chufín, El Mirón, Erralla, Ekain, Les Combarelles, Teyjat, Verberie und Bonn-Oberkassel. Ausgewählt wurden alle Orte auf der Karte, deren Kultur oder Alter aus den gelesenen Wikipedia-Artikeln stammt (Quelle **W**). Fehlt das Jahr, gilt die Mitte der Kultur (Gravettien 26 000, Solutréen 20 000, Magdalénien 15 000). Einzelheiten stehen in [[Wanderkarte]].

Noch nicht auf der Karte, weil ihr Alter nur aus dem Gedächtnis stammt (Quelle **F**) und erst geprüft werden sollte:

| Ort | Warum |
|---|---|
| Abri Pataud, Abri de Cro-Magnon, Abri du Poisson, Cougnac | Gravettien und älter, nahe am Startgebiet |
| Cap Blanc, Les Trois-Frères, Tuc d'Audoubert, Roc-aux-Sorciers | später bemalt, gute Kandidaten für „Höhle, die der Stamm bemalen kann“ |
| Grotte de Spy, La Ferrassie, Le Moustier | Neandertaler-Orte für Ereignisse mit alten Knochen |

## Alle Orte

Sortiert nach Zeitgruppe, innerhalb der Gruppe nach Bekanntheit (Wikipedia-Sprachen). „Feld x, z“ ist die Lage auf der Wanderkarte, „außerhalb“ heißt außerhalb des Kartenrechtecks.

### Alt- und Mittelpaläolithikum (18)

Viel älter als unsere Zeit: Lagerplätze des Homo heidelbergensis und der Neandertaler. Für unseren Stamm sind das höchstens Höhlen mit sehr alten Knochen.

| Ort | Art | Kultur | Alter (vor heute) | Fund | Breite, Länge | Feld x, z | Spiel | Quelle | Wikidata |
|---|---|---|---|---|---|---|---|---|---|
| grotte de Spy | Fundplatz | Neandertaler | 40 000 | Neandertaler-Skelette | 50.4802, 4.6745 | 295.8, 366.3 |  | F | [Q2672127](https://www.wikidata.org/wiki/Q2672127) |
| El-Sidron-Höhle | Bilderhöhle | Neandertaler | 49 000 | Neandertaler-Knochen | 43.3836, -5.3289 | außerhalb |  | F | [Q1323820](https://www.wikidata.org/wiki/Q1323820) |
| Terra Amata | Fundplatz | Altpaläolithikum | 400 000 | Lagerplatz am Meer | 43.6978, 7.2894 | 390.3, 66.3 |  | F | [Q1857046](https://www.wikidata.org/wiki/Q1857046) |
| Grotte Mandrin | Fundplatz | Neandertaler, früher Homo sapiens | 54 000 | frühe moderne Menschen | 44.4695, 4.7714 | 308.1, 100.4 |  | F | [Q3117102](https://www.wikidata.org/wiki/Q3117102) |
| La Quina | Fundplatz | Neandertaler |  | Neandertaler-Knochen | 45.5072, 0.2928 | 166.7, 146.3 |  | F | [Q1165428](https://www.wikidata.org/wiki/Q1165428) |
| Boxgrove Quarry | Fundplatz | Altpaläolithikum | 500 000 | Homo heidelbergensis, Faustkeile | 50.8703, -0.6874 | 144.5, 383.6 |  | F | [Q2600371](https://www.wikidata.org/wiki/Q2600371) |
| Grotte du Lazaret | Fundplatz | Altpaläolithikum | 170 000 | Hütte in der Höhle | 43.6907, 7.2948 | 390.5, 65.9 |  | F | [Q1547643](https://www.wikidata.org/wiki/Q1547643) |
| Schöninger Speere | Fundplatz | Altpaläolithikum | 300 000 | älteste Speere der Welt | 52.1335, 10.9893 | außerhalb |  | F | [Q320796](https://www.wikidata.org/wiki/Q320796) |
| Roc de Marsal | Fundplatz | Neandertaler |  | Kindergrab | 44.8953, 0.9768 | 187.7, 119.2 |  | F | [Q17644673](https://www.wikidata.org/wiki/Q17644673) |
| Grotte de Fontéchevade | Fundplatz | Mittelpaläolithikum |  | frühe Menschenreste | 45.6783, 0.4789 | 172.7, 153.9 |  | F | [Q768949](https://www.wikidata.org/wiki/Q768949) |
| Swanscombe | Fundplatz | Altpaläolithikum | 400 000 | Schädelreste, Faustkeile | 51.4456, 0.2991 | 172.8, 409.0 |  | F | [Q7653649](https://www.wikidata.org/wiki/Q7653649) |
| La Roche-Cotard | Fundplatz | Neandertaler | 57 000 | Fingerspuren in Lehm | 47.3370, 0.4307 | 172.6, 227.3 |  | F | [Q65721546](https://www.wikidata.org/wiki/Q65721546) |
| Grotte du Vallonnet | Fundplatz | Altpaläolithikum | 1 000 000 | eine der ältesten Spuren in Europa | 43.7643, 7.4698 | 395.9, 69.2 |  | F | [Q3117247](https://www.wikidata.org/wiki/Q3117247) |
| grotte de Néron | Fundplatz | Neandertaler |  | Höhle | 44.8829, 4.8475 | 309.8, 118.7 |  | F | [Q3117155](https://www.wikidata.org/wiki/Q3117155) |
| Menez Dregan | Fundplatz | Altpaläolithikum | 450 000 | mögliche Feuerstelle | 47.9859, -4.4747 | 27.0, 256.0 |  | F | [Q150144](https://www.wikidata.org/wiki/Q150144) |
| Combe Grenal | Fundplatz | Neandertaler |  | viele Schichten | 44.8056, 1.2269 | 195.6, 115.3 |  | F | [Q20717650](https://www.wikidata.org/wiki/Q20717650) |
| Höhle von Arago (Tautavel) | Fundplatz | Altpaläolithikum | 450 000 | Mensch von Tautavel | 42.8394, 2.7550 | 244.7, 28.3 |  | F | [Q1643777](https://www.wikidata.org/wiki/Q1643777) |
| Pech de l'Azé | Fundplatz | Neandertaler |  | Feuerstellen | 44.8583, 1.2533 | 196.4, 117.6 |  | F | [Q2065991](https://www.wikidata.org/wiki/Q2065991) |

### Aurignacien und Gravettien (30)

Älter als unsere Zeit (45 000–22 000). Die Bilder in Chauvet, Cussac, Gargas und Pech Merle **gibt es vor 21 000 Jahren schon**: Unser Stamm kann sie finden. Im Spiel wären es Ahnenhöhlen, deren Maler niemand mehr kennt.

| Ort | Art | Kultur | Alter (vor heute) | Fund | Breite, Länge | Feld x, z | Spiel | Quelle | Wikidata |
|---|---|---|---|---|---|---|---|---|---|
| Chauvet-Höhle | Fundplatz | Aurignacien, Gravettien | 36 000–28 000 | älteste große Höhlenmalerei: Löwen, Nashörner, Mammuts | 44.3881, 4.4161 | 296.9, 96.8 | ✔ | W | [Q374096](https://www.wikidata.org/wiki/Q374096) |
| Dolní Věstonice | Fundplatz | Gravettien | 29 000 | Venus aus gebranntem Ton, Mammutjäger | 48.8872, 16.6438 | außerhalb |  | F | [Q1075975](https://www.wikidata.org/wiki/Q1075975) |
| Pavlov | Fundplatz | Gravettien | 26 000 | Schnurabdrücke auf gebranntem Ton | 48.8742, 16.6723 | außerhalb |  | W | [Q667920](https://www.wikidata.org/wiki/Q667920) |
| Abri de Cro-Magnon | Fundplatz | Aurignacien, Gravettien | 28 000 | Gräber, Namensgeber des Cro-Magnon-Menschen | 44.9403, 1.0097 | 188.8, 121.2 |  | F | [Q331409](https://www.wikidata.org/wiki/Q331409) |
| Henry-Cosquer-Höhle | Bilderhöhle | Gravettien, Solutréen | 27 000 und 19 000 | Eingang heute 37 m unter dem Meer, damals an Land; Handnegative, Robben, Pinguine | 43.2028, 5.4492 | 332.0, 44.4 | ✔ | W | [Q747992](https://www.wikidata.org/wiki/Q747992) |
| Pech Merle | Fundplatz | Gravettien | 25 000 | gefleckte Pferde und Handnegative | 44.5081, 1.6444 | 208.7, 102.1 | ✔ | W | [Q1758359](https://www.wikidata.org/wiki/Q1758359) |
| Höhle von Gargas | Bilderhöhle | Gravettien | 27 000 | über 200 Handnegative | 43.0556, 0.5363 | 172.4, 37.9 | ✔ | S | [Q25063](https://www.wikidata.org/wiki/Q25063) |
| Hohle Fels | Fundplatz | Aurignacien | 40 000 | Venus vom Hohle Fels, Flöten | 48.3792, 9.7556 | außerhalb |  | F | [Q875927](https://www.wikidata.org/wiki/Q875927) |
| Red Lady of Paviland | Fundplatz | Gravettien | 33 000 | „Rote Dame“, rot gefärbtes Grab | 51.5501, -4.2552 | 46.8, 413.6 |  | F | [Q1378083](https://www.wikidata.org/wiki/Q1378083) |
| Geissenklösterle | Fundplatz | Aurignacien | 42 000 | Flöten aus Elfenbein und Knochen | 48.3983, 9.7722 | außerhalb |  | F | [Q1282892](https://www.wikidata.org/wiki/Q1282892) |
| Vogelherdhöhle | Fundplatz | Aurignacien | 40 000 | kleine Tierfiguren aus Elfenbein | 48.5586, 10.1943 | außerhalb |  | F | [Q2529989](https://www.wikidata.org/wiki/Q2529989) |
| Kents Cavern | Fundplatz | Aurignacien | 41 000 | Kieferrest eines frühen Homo sapiens | 50.4682, -3.5030 | 64.0, 365.8 |  | F | [Q835378](https://www.wikidata.org/wiki/Q835378) |
| Hohlenstein-Stadel | Fundplatz | Aurignacien | 40 000 | Löwenmensch | 48.5493, 10.1724 | außerhalb |  | F | [Q1498134](https://www.wikidata.org/wiki/Q1498134) |
| Höhle von Pair-non-Pair | Bilderhöhle | Gravettien | 30 000 | Gravuren | 45.0390, -0.5018 | 141.3, 125.6 | ✔ | W | [Q1643799](https://www.wikidata.org/wiki/Q1643799) |
| Fisch-Abri | Bilderhöhle | Gravettien | 25 000 | Lachs als Relief an der Decke | 44.9442, 0.9983 | 188.4, 121.4 |  | F | [Q480763](https://www.wikidata.org/wiki/Q480763) |
| Rock of Solutré | Fundplatz | Gravettien, Solutréen | 20 000 | Fels über dem Pferdejagdplatz; Knochenlager über 1 ha | 46.2992, 4.7192 | 303.7, 181.3 | ✔ | W | [Q3437539](https://www.wikidata.org/wiki/Q3437539) |
| Maisières | Fundplatz | Gravettien | 33 000 | Maisières-Canal (Koordinate des Orts) | 50.4902, 3.9628 | 275.6, 366.8 |  | F | [Q3278531](https://www.wikidata.org/wiki/Q3278531) |
| grottes de Cougnac | Bilderhöhle | Gravettien | 25 000 | Riesenhirsche | 44.7571, 1.3757 | 200.3, 113.1 |  | F | [Q1999693](https://www.wikidata.org/wiki/Q1999693) |
| Höhle von Cussac | Bilderhöhle | Gravettien | 28 000 | Gravuren und Gräber | 44.8297, 0.8481 | 183.6, 116.3 | ✔ | W | [Q3087510](https://www.wikidata.org/wiki/Q3087510) |
| Grotte des Fées | Fundplatz | Châtelperronien | 42 000 | Namensgeber des Châtelperronien (Châtelperron) | 46.4117, 3.6383 | 270.3, 186.3 |  | F | [Q3117208](https://www.wikidata.org/wiki/Q3117208) |
| Höhlen von Arcy-sur-Cure | Bilderhöhle | Gravettien | 28 000 | Grande Grotte mit Mammuts | 47.5915, 3.7666 | 273.1, 238.5 | ✔ | S | [Q3117249](https://www.wikidata.org/wiki/Q3117249) |
| grotte d'Aurignac | Fundplatz | Aurignacien |  | Namensgeber des Aurignacien | 43.2225, 0.8653 | 183.2, 45.2 |  | F | [Q3117113](https://www.wikidata.org/wiki/Q3117113) |
| Venusfigurinen von Balzi Rossi | Fundplatz | Gravettien |  | Venusfiguren, Gräber | 43.7833, 7.5356 | 398.0, 70.0 |  | F | [Q2513088](https://www.wikidata.org/wiki/Q2513088) |
| Grotte du Renne | Fundplatz | Châtelperronien |  | Wohnhöhle | 47.5904, 3.7626 | 272.9, 238.5 |  | F | [Q5610796](https://www.wikidata.org/wiki/Q5610796) |
| Abri Castanet | Bilderhöhle | Aurignacien | 37 000 | älteste gravierte Blöcke | 44.9996, 1.1013 | 191.7, 123.9 |  | F | [Q2815240](https://www.wikidata.org/wiki/Q2815240) |
| abri de Laussel | Fundplatz | Gravettien | 25 000 | Venus mit dem Horn | 44.9500, 1.1500 | 193.2, 121.7 | ✔ | S | [Q106206549](https://www.wikidata.org/wiki/Q106206549) |
| Grotte du Pape | Fundplatz | Gravettien | 25 000 | Dame von Brassempouy, ältestes Gesicht aus Elfenbein | 43.6294, -0.7185 | 132.4, 63.2 | ✔ | S | [Q18005444](https://www.wikidata.org/wiki/Q18005444) |
| Abri Blanchard | Fundplatz | Aurignacien |  | Wohnplatz | 45.0002, 1.1010 | 191.7, 123.9 |  | F | [Q22988132](https://www.wikidata.org/wiki/Q22988132) |
| La Gravette | Fundplatz | Gravettien |  | Namensgeber des Gravettien | 44.8044, 0.7323 | 179.9, 115.2 | ✔ | W | [Q11752440](https://www.wikidata.org/wiki/Q11752440) |
| Trou Magrite | Fundplatz | Aurignacien |  | Höhle | 50.2222, 4.9136 | 303.0, 354.9 |  | F | [Q104836757](https://www.wikidata.org/wiki/Q104836757) |

### Solutréen (13)

**Unsere Zeit** (22 000–17 500). An diesen Orten lebten, jagten und malten Menschen genau wie unser Stamm. Sie sind gute Lagerplätze und Begegnungsorte mit Nachbarn.

| Ort | Art | Kultur | Alter (vor heute) | Fund | Breite, Länge | Feld x, z | Spiel | Quelle | Wikidata |
|---|---|---|---|---|---|---|---|---|---|
| Höhle von Altamira | Bilderhöhle | Solutréen, Magdalénien | 36 000–13 000 | Decke mit Wisenten (um 18 500) | 43.3833, -4.1167 | 22.1, 52.3 | ✔ | S | [Q133575](https://www.wikidata.org/wiki/Q133575) |
| El-Castillo-Höhle | Bilderhöhle | Aurignacien bis Magdalénien | über 40 000 | rote Scheiben, älteste Höhlenkunst Europas | 43.2923, -3.9655 | 26.7, 48.3 | ✔ | S | [Q770666](https://www.wikidata.org/wiki/Q770666) |
| Höhle von Chufín | Bilderhöhle | Solutréen |  | Bilderhöhle des Solutréen | 43.2906, -4.4581 | 10.7, 48.2 | ✔ | W | [Q5054949](https://www.wikidata.org/wiki/Q5054949) |
| Laugerie-Haute | Bilderhöhle | Solutréen | 21 000 | Felsdach der Solutréen-Jäger | 44.9532, 1.0033 | 188.6, 121.8 | ✔ | S | [Q555427](https://www.wikidata.org/wiki/Q555427) |
| Höhlen von Isturitz und Oxocelhaya | Bilderhöhle | Aurignacien bis Magdalénien | 22 000 | Flöten aus Geierknochen | 43.3528, -1.2061 | 116.2, 51.0 | ✔ | S | [Q770589](https://www.wikidata.org/wiki/Q770589) |
| Abri Pataud | Fundplatz | Aurignacien bis Solutréen | 22 000 | Felsdach mit vielen Schichten | 44.9370, 1.0127 | 188.9, 121.1 |  | F | [Q331390](https://www.wikidata.org/wiki/Q331390) |
| El Mirón Cave | Fundplatz | Solutréen, Magdalénien |  | Öhrnadel des oberen Solutréen | 43.2465, -3.4512 | 43.2, 46.3 | ✔ | W | [Q16554326](https://www.wikidata.org/wiki/Q16554326) |
| grotte Chabot | Bilderhöhle | Solutréen |  | Gravuren | 44.3217, 4.5441 | 301.0, 93.9 | ✔ | W | [Q3117092](https://www.wikidata.org/wiki/Q3117092) |
| Roc-de-Sers | Bilderhöhle | Solutréen | 19 000 | Steinfries mit Reliefs | 45.5750, 0.3294 | 167.9, 149.3 | ✔ | W | [Q2160122](https://www.wikidata.org/wiki/Q2160122) |
| Grotte du Placard | Bilderhöhle | Solutréen, Magdalénien |  | Spitzen, Gravuren | 45.6897, 0.4197 | 170.8, 154.4 | ✔ | W | [Q3117243](https://www.wikidata.org/wiki/Q3117243) |
| Cueva del Parpalló | Fundplatz | Solutréen |  | rund 5 000 bemalte Steinplatten | 39.0042, -0.2717 | außerhalb |  | W | [Q8464929](https://www.wikidata.org/wiki/Q8464929) |
| Fourneau du Diable | Fundplatz | Solutréen |  | Relief, Werkplatz | 45.3349, 0.5950 | 176.0, 138.7 | ✔ | W | [Q1440044](https://www.wikidata.org/wiki/Q1440044) |
| grotte de la Tête du Lion | Bilderhöhle | Solutréen | 21 000 | rotes Wildrind | 44.3276, 4.5484 | 301.2, 94.1 | ✔ | W | [Q2377720](https://www.wikidata.org/wiki/Q2377720) |

### Magdalénien und Azilien (43)

Jünger als unsere Zeit (ab etwa 18 000). Lascaux, Niaux und Font-de-Gaume sind vor 21 000 Jahren **noch nicht bemalt**. Im Spiel sind das Höhlen, die der Stamm selbst bemalen kann (Fettlampe, Farbe).

| Ort | Art | Kultur | Alter (vor heute) | Fund | Breite, Länge | Feld x, z | Spiel | Quelle | Wikidata |
|---|---|---|---|---|---|---|---|---|---|
| Höhle von Lascaux | Fundplatz | Magdalénien | 17 000 | Pferde, Stiere, Hirsche; Seil und Fettlampen gefunden | 45.0538, 1.1710 | 193.9, 126.3 | ✔ | W | [Q172125](https://www.wikidata.org/wiki/Q172125) |
| Andernach | Fundplatz | Magdalénien | 15 500 | Lager am Martinsberg (Koordinate der Stadt) | 50.4397, 7.4017 | 373.2, 364.5 |  | F | [Q490058](https://www.wikidata.org/wiki/Q490058) |
| Verberie | Fundplatz | Magdalénien |  | Jägerlager (Koordinate des Orts) | 49.3106, 2.7314 | 241.2, 314.6 | ✔ | W | [Q815701](https://www.wikidata.org/wiki/Q815701) |
| Gönnersdorf | Fundplatz | Magdalénien | 15 500 | Zeltlager, Zelte bis 8 m, gravierte Schieferplatten (Koordinate des Orts) | 50.4817, 7.2664 | 369.2, 366.4 | ✔ | W | [Q572490](https://www.wikidata.org/wiki/Q572490) |
| Font-de-Gaume | Bilderhöhle | Magdalénien | 17 000 | mehrfarbige Wisente | 44.9347, 1.0289 | 189.4, 121.0 | ✔ | S | [Q914743](https://www.wikidata.org/wiki/Q914743) |
| La Madeleine | Bilderhöhle | Magdalénien | 15 000 | Felsdach, Namensgeber des Magdalénien | 44.9669, 1.0364 | 189.6, 122.4 | ✔ | S | [Q551959](https://www.wikidata.org/wiki/Q551959) |
| Höhle von Rouffignac | Bilderhöhle | Magdalénien | 13 000 | Höhle der hundert Mammuts | 45.0088, 0.9876 | 188.1, 124.3 | ✔ | S | [Q550252](https://www.wikidata.org/wiki/Q550252) |
| Höhle von Niaux | Bilderhöhle | Magdalénien | 14 000–13 000 | Salon noir mit Wisenten | 42.8208, 1.5936 | 206.7, 27.5 | ✔ | W | [Q264242](https://www.wikidata.org/wiki/Q264242) |
| Drei-Brüder-Höhle | Bilderhöhle | Magdalénien | 14 000 | „Zauberer“, ein Mischwesen aus Mensch und Tier | 43.0322, 1.2121 | 194.4, 36.8 |  | F | [Q736006](https://www.wikidata.org/wiki/Q736006) |
| Les Combarelles | Fundplatz | Magdalénien | 13 000 | Hunderte Gravuren | 44.9436, 1.0422 | 189.8, 121.4 | ✔ | W | [Q1487492](https://www.wikidata.org/wiki/Q1487492) |
| Cueva de Tito Bustillo | Bilderhöhle | Magdalénien |  | Bilderhöhle | 43.4608, -5.0678 | außerhalb |  | F | [Q8352475](https://www.wikidata.org/wiki/Q8352475) |
| Creswell Crags | Fundplatz | Magdalénien | 13 000 | Gravuren, nördlichste Höhlenkunst | 53.2612, -1.1979 | außerhalb |  | F | [Q2580424](https://www.wikidata.org/wiki/Q2580424) |
| Höhle von Ekain | Bilderhöhle | Magdalénien | 14 000 | Pferde | 43.2367, -2.2756 | 81.3, 45.9 | ✔ | W | [Q1414019](https://www.wikidata.org/wiki/Q1414019) |
| Grotte de Santimamiñe | Bilderhöhle | Magdalénien |  | Bilderhöhle | 43.3467, -2.6367 | 69.9, 50.7 |  | F | [Q2993079](https://www.wikidata.org/wiki/Q2993079) |
| Mezhyrich | Fundplatz | Epigravettien | 15 000 | Hütten aus Mammutknochen | 49.6150, 31.4342 | außerhalb |  | F | [Q959420](https://www.wikidata.org/wiki/Q959420) |
| Höhle von Mas d’Azil | Bilderhöhle | Magdalénien, Azilien | 13 000 | Höhle, durch die ein Fluss fließt; Namensgeber des Azilien | 43.0694, 1.3547 | 199.0, 38.5 | ✔ | S | [Q1232844](https://www.wikidata.org/wiki/Q1232844) |
| Höhle von Altxerri | Bilderhöhle | Magdalénien |  | Bilderhöhle | 43.2686, -2.1347 | 85.9, 47.3 |  | F | [Q361060](https://www.wikidata.org/wiki/Q361060) |
| Gough's Cave | Fundplatz | spätes Jungpaläolithikum | 14 700 | Knochen mit Schnittspuren | 51.2819, -2.7654 | 87.3, 401.8 |  | F | [Q4274798](https://www.wikidata.org/wiki/Q4274798) |
| grottes de La Garma | Bilderhöhle | Magdalénien |  | Höhle mit Wohnböden | 43.4306, -3.6658 | 36.8, 54.4 |  | F | [Q8348804](https://www.wikidata.org/wiki/Q8348804) |
| Cap Blanc | Bilderhöhle | Magdalénien | 15 000 | Pferdefries als Relief | 44.9456, 1.0969 | 191.5, 121.5 |  | F | [Q122281](https://www.wikidata.org/wiki/Q122281) |
| Laugerie-Basse | Fundplatz | Magdalénien |  | Felsdach mit vielen Kunstgegenständen | 44.9510, 0.9992 | 188.5, 121.7 |  | F | [Q1144686](https://www.wikidata.org/wiki/Q1144686) |
| grotte de Montespan | Bilderhöhle | Magdalénien |  | Bär aus Lehm | 43.0728, 0.8492 | 182.6, 38.6 |  | F | [Q3117151](https://www.wikidata.org/wiki/Q3117151) |
| Höhle von Bedeilhac | Bilderhöhle | Magdalénien |  | Bilderhöhle | 42.8714, 1.5706 | 206.0, 29.7 |  | F | [Q3117126](https://www.wikidata.org/wiki/Q3117126) |
| Höhle von Marsoulas | Bilderhöhle | Magdalénien |  | Bilderhöhle | 43.1031, 0.9861 | 187.0, 40.0 |  | F | [Q3117147](https://www.wikidata.org/wiki/Q3117147) |
| Cueva de La Covaciella | Bilderhöhle | Magdalénien |  | Wisente | 43.3181, -4.8750 | außerhalb |  | F | [Q3531702](https://www.wikidata.org/wiki/Q3531702) |
| Pincevent | Fundplatz | Magdalénien | 14 000 | Rentierjäger-Lager mit Feuerstellen | 48.3680, 2.8932 | 246.4, 272.9 | ✔ | S | [Q3388631](https://www.wikidata.org/wiki/Q3388631) |
| Roc de Saint-Cirq | Bilderhöhle | Magdalénien |  | Gravur eines Mischwesens | 44.9261, 0.9675 | 187.4, 120.6 |  | F | [Q1163298](https://www.wikidata.org/wiki/Q1163298) |
| Höhle von Tuc d’Audoubert | Bilderhöhle | Magdalénien | 14 000 | zwei Wisente aus Lehm | 43.0322, 1.2022 | 194.0, 36.8 |  | F | [Q1643818](https://www.wikidata.org/wiki/Q1643818) |
| Höhle von Teyjat | Bilderhöhle | Magdalénien |  | Gravuren | 45.5861, 0.5714 | 175.5, 149.8 | ✔ | W | [Q1643811](https://www.wikidata.org/wiki/Q1643811) |
| Grotte von Bernifal | Bilderhöhle | Magdalénien |  | Bilderhöhle | 44.9311, 1.0675 | 190.6, 120.8 |  | F | [Q549339](https://www.wikidata.org/wiki/Q549339) |
| Kesslerloch | Fundplatz | Magdalénien | 14 000 | weidendes Rentier auf Lochstab | 47.7454, 8.6936 | 420.4, 245.3 |  | F | [Q1739831](https://www.wikidata.org/wiki/Q1739831) |
| La Marche (Höhle) | Bilderhöhle | Magdalénien | 15 000 | Gesichter auf Kalkplatten | 46.4062, 0.7246 | 180.8, 186.1 |  | F | [Q3117136](https://www.wikidata.org/wiki/Q3117136) |
| Bonn-Oberkassel | Fundplatz | spätes Jungpaläolithikum | 14 200 | Doppelgrab mit Hund (Koordinate des Bahnhofs) | 50.7150, 7.1593 | 365.5, 376.7 | ✔ | W | [Q800555](https://www.wikidata.org/wiki/Q800555) |
| Roc-aux-Sorciers | Fundplatz | Magdalénien | 15 000 | Steinfries mit Frauen und Tieren | 46.7048, 0.8774 | 185.7, 199.3 |  | F | [Q3437324](https://www.wikidata.org/wiki/Q3437324) |
| grotte de la Vache | Bilderhöhle | Magdalénien |  | Wohnhöhle | 42.8214, 1.5878 | 206.5, 27.5 |  | F | [Q3117204](https://www.wikidata.org/wiki/Q3117204) |
| Höhle von Enlène | Bilderhöhle | Magdalénien |  | gravierte Platten | 43.0320, 1.2127 | 194.4, 36.8 |  | F | [Q1643784](https://www.wikidata.org/wiki/Q1643784) |
| Gouy-Höhle | Bilderhöhle | Magdalénien |  | nördlichste Bilderhöhle Frankreichs | 49.3611, 1.1303 | 194.8, 316.8 |  | F | [Q1547622](https://www.wikidata.org/wiki/Q1547622) |
| Le rocher de l’Impératrice | Fundplatz | Azilien | 14 000 | gravierte Schieferplatten | 48.3891, -4.3756 | 31.5, 273.8 |  | F | [Q53286344](https://www.wikidata.org/wiki/Q53286344) |
| grottes de Labastide | Bilderhöhle | Magdalénien |  | Pferd | 43.0328, 0.3458 | 166.2, 36.8 |  | F | [Q3117262](https://www.wikidata.org/wiki/Q3117262) |
| grotte de Gabillou | Bilderhöhle | Magdalénien |  | Gravuren | 45.0398, 0.3807 | 169.1, 125.6 |  | F | [Q105025740](https://www.wikidata.org/wiki/Q105025740) |
| site archéologique à Étiolles | Fundplatz | Magdalénien | 14 000 | Rentierjäger-Lager an der Seine | 48.6331, 2.4655 | 233.7, 284.6 | ✔ | S | [Q127416542](https://www.wikidata.org/wiki/Q127416542) |
| Erralla | Fundplatz | Magdalénien | 17 500 | erster unbestrittener Hund | 43.2083, -2.1822 | 84.3, 44.6 | ✔ | W | [Q16517059](https://www.wikidata.org/wiki/Q16517059) |

Weitere, ohne Alter und Fund:

| Ort | Art | Breite, Länge | Feld x, z | Wikidata |
|---|---|---|---|---|
| grotte du Courbet | Fundplatz | 44.0667, 1.6667 | 209.3, 82.6 | [Q100699221](https://www.wikidata.org/wiki/Q100699221) |

### Jungpaläolithikum, Kultur offen (64)

Bilderhöhlen und Fundplätze, deren Kultur Wikidata nicht nennt und die hier nicht geprüft sind. Wikidata zählt unter „Höhle mit vorgeschichtlicher Kunst“ auch jüngere Felsbilder, etwa die Abris in Aragonien und die Grotta Scritta auf Korsika.

| Ort | Art | Kultur | Alter (vor heute) | Fund | Breite, Länge | Feld x, z | Spiel | Quelle | Wikidata |
|---|---|---|---|---|---|---|---|---|---|
| Sungir | Fundplatz | Jungpaläolithikum | 30 000 | Gräber mit Tausenden Perlen | 56.1758, 40.5092 | außerhalb |  | S | [Q1779534](https://www.wikidata.org/wiki/Q1779534) |
| Höhle von La Pasiega | Bilderhöhle | Jungpaläolithikum |  | Höhle im Monte Castillo | 43.2889, -3.9658 | 26.6, 48.2 |  | F | [Q3776436](https://www.wikidata.org/wiki/Q3776436) |
| Höhle von Las Monedas | Bilderhöhle | Jungpaläolithikum |  | Höhle im Monte Castillo | 43.2927, -3.9673 | 26.6, 48.3 |  | F | [Q564822](https://www.wikidata.org/wiki/Q564822) |
| Villars-Höhle | Bilderhöhle | Jungpaläolithikum |  | Bilderhöhle | 45.4423, 0.7852 | 182.0, 143.4 |  | F | [Q177657](https://www.wikidata.org/wiki/Q177657) |
| Höhle von Las Chimeneas | Bilderhöhle | Jungpaläolithikum |  | Höhle im Monte Castillo | 43.2894, -3.9644 | 26.7, 48.2 |  | F | [Q3813716](https://www.wikidata.org/wiki/Q3813716) |
| Combe-Capelle | Fundplatz | Jungpaläolithikum |  | Grab | 44.7528, 0.8486 | 183.6, 112.9 |  | F | [Q1113596](https://www.wikidata.org/wiki/Q1113596) |
| Goyet Caves | Fundplatz | Jungpaläolithikum | 36 000 | Hundeschädel (umstritten) | 50.4467, 5.0089 | 305.3, 364.8 | ✔ | W | [Q3117255](https://www.wikidata.org/wiki/Q3117255) |
| Cueva de Candamo | Fundplatz | Jungpaläolithikum |  | Bilderhöhle | 43.4857, -6.0369 | außerhalb |  | F | [Q555702](https://www.wikidata.org/wiki/Q555702) |
| grotte de la Mouthe | Bilderhöhle | Jungpaläolithikum |  | erste anerkannte Bilderhöhle (1895) | 44.9247, 1.0206 | 189.1, 120.5 |  | F | [Q3117201](https://www.wikidata.org/wiki/Q3117201) |
| grotte de l'Arbreda | Fundplatz | Jungpaläolithikum |  | Höhle mit langer Schichtfolge | 42.1609, 2.7464 | außerhalb |  | F | [Q20875763](https://www.wikidata.org/wiki/Q20875763) |
| Gorge d'Enfer | Fundplatz | Jungpaläolithikum |  | Solutréen-Fundort laut Artikel | 44.9438, 0.9991 | 188.5, 121.4 | ✔ | W | [Q1538191](https://www.wikidata.org/wiki/Q1538191) |

Weitere, ohne Alter und Fund:

| Ort | Art | Breite, Länge | Feld x, z | Wikidata |
|---|---|---|---|---|
| Höhle von El Pendo | Bilderhöhle | 43.3881, -3.9122 | 28.7, 52.6 | [Q798018](https://www.wikidata.org/wiki/Q798018) |
| Höhle von Hornos de la Peña | Bilderhöhle | 43.2611, -4.0297 | 24.5, 46.9 | [Q1150800](https://www.wikidata.org/wiki/Q1150800) |
| Grotte d'El Pindal | Bilderhöhle | 43.3975, -4.5328 | 8.6, 53.0 | [Q555011](https://www.wikidata.org/wiki/Q555011) |
| grotte de Praileaitz | Bilderhöhle | 43.2771, -2.3679 | 78.4, 47.7 | [Q478482](https://www.wikidata.org/wiki/Q478482) |
| Höhle von Covalanas | Bilderhöhle | 43.2457, -3.4521 | 43.2, 46.3 | [Q555083](https://www.wikidata.org/wiki/Q555083) |
| Grotte d'Armintxe | Bilderhöhle | 43.3619, -2.5081 | 74.1, 51.4 | [Q27267104](https://www.wikidata.org/wiki/Q27267104) |
| Grotte de Llonín | Bilderhöhle | 43.3306, -4.6453 | 4.8, 50.0 | [Q5794156](https://www.wikidata.org/wiki/Q5794156) |
| Grotte du Visage | Bilderhöhle | 45.6859, 0.4151 | 170.7, 154.2 | [Q614979](https://www.wikidata.org/wiki/Q614979) |
| grotte de Foissac | Bilderhöhle | 44.5026, 2.0067 | 220.2, 101.9 | [Q2284047](https://www.wikidata.org/wiki/Q2284047) |
| Grotte du Figuier (Saint-Martin-d’Ardèche) | Bilderhöhle | 44.3204, 4.5469 | 301.1, 93.8 | [Q3222768](https://www.wikidata.org/wiki/Q3222768) |
| Grotte de Balmori | Bilderhöhle | 43.4251, -4.8368 | außerhalb | [Q43153926](https://www.wikidata.org/wiki/Q43153926) |
| Grotte aux Points d’Aiguèze | Bilderhöhle | 44.3378, 4.4935 | 299.4, 94.6 | [Q3117109](https://www.wikidata.org/wiki/Q3117109) |
| grotte du Moulin de Laguenay | Bilderhöhle | 45.0962, 1.4725 | 203.4, 128.1 | [Q3117239](https://www.wikidata.org/wiki/Q3117239) |
| grotte des Merveilles | Bilderhöhle | 44.8051, 1.6252 | 208.2, 115.2 | [Q3117219](https://www.wikidata.org/wiki/Q3117219) |
| grotte des Espélugues | Bilderhöhle | 43.0960, -0.0604 | 153.0, 39.6 | [Q3117211](https://www.wikidata.org/wiki/Q3117211) |
| grotte de Mayrière supérieure | Bilderhöhle | 44.0394, 1.6842 | 209.9, 81.4 | [Q3117148](https://www.wikidata.org/wiki/Q3117148) |
| abris de Muriecho | Bilderhöhle | 42.2095, 0.0684 | außerhalb | [Q43148046](https://www.wikidata.org/wiki/Q43148046) |
| abris de Mallata | Bilderhöhle | 42.2136, 0.0361 | außerhalb | [Q43148120](https://www.wikidata.org/wiki/Q43148120) |
| abri d'Arpán | Bilderhöhle | 42.1988, 0.0362 | außerhalb | [Q43148065](https://www.wikidata.org/wiki/Q43148065) |
| Volp-Höhlen | Bilderhöhle | 43.0319, 1.2127 | 194.4, 36.8 | [Q63124196](https://www.wikidata.org/wiki/Q63124196) |
| Roc de Rumbau | Bilderhöhle | 42.0777, 1.2821 | außerhalb | [Q11945835](https://www.wikidata.org/wiki/Q11945835) |
| Höhle von Jovelle | Bilderhöhle | 45.3603, 0.4300 | 170.9, 139.8 | [Q3117129](https://www.wikidata.org/wiki/Q3117129) |
| Höhle der Margot | Bilderhöhle | 47.9929, -0.4007 | 148.5, 256.3 | [Q3117101](https://www.wikidata.org/wiki/Q3117101) |
| Grottes d'Antzoriz | Bilderhöhle | 43.3775, -2.5203 | 73.7, 52.1 | [Q54165696](https://www.wikidata.org/wiki/Q54165696) |
| Grotte Santa Catalina-Antzoriz I | Bilderhöhle | 43.3766, -2.5094 | 74.1, 52.1 | [Q54633223](https://www.wikidata.org/wiki/Q54633223) |
| Grotte Huchard | Bilderhöhle | 44.3216, 4.5468 | 301.1, 93.9 | [Q59582276](https://www.wikidata.org/wiki/Q59582276) |
| Forau del Cocho | Bilderhöhle | 42.0590, 0.3013 | außerhalb | [Q43148160](https://www.wikidata.org/wiki/Q43148160) |
| Cathole Cave | Bilderhöhle | 51.5899, -4.1124 | außerhalb | [Q27957427](https://www.wikidata.org/wiki/Q27957427) |
| Bara-Bahau | Bilderhöhle | 44.9242, 0.9219 | 186.0, 120.5 | [Q1732840](https://www.wikidata.org/wiki/Q1732840) |
| Aldènehöhle | Bilderhöhle | 43.3539, 2.6984 | 242.6, 51.0 | [Q22953847](https://www.wikidata.org/wiki/Q22953847) |
| Abris de Barfaluy | Bilderhöhle | 42.2172, 0.0335 | außerhalb | [Q43147765](https://www.wikidata.org/wiki/Q43147765) |
| Abri de Chimiachas | Bilderhöhle | 42.2065, 0.0213 | außerhalb | [Q56318896](https://www.wikidata.org/wiki/Q56318896) |
| grottes de Saulges | Bilderhöhle | 47.9985, -0.4063 | 148.3, 256.5 | [Q3117271](https://www.wikidata.org/wiki/Q3117271) |
| grotte ornée de Saint-Géry | Bilderhöhle | 44.4881, 1.6133 | 207.7, 101.2 | [Q22939772](https://www.wikidata.org/wiki/Q22939772) |
| grotte du Pech d’Arsou | Bilderhöhle | 44.6108, 1.8838 | 216.3, 106.7 | [Q16640184](https://www.wikidata.org/wiki/Q16640184) |
| grotte du Déroc | Bilderhöhle | 44.3939, 4.4116 | 296.7, 97.1 | [Q2403244](https://www.wikidata.org/wiki/Q2403244) |
| grotte des Deux Ouvertures | Bilderhöhle | 44.3187, 4.5485 | 301.2, 93.7 | [Q3117205](https://www.wikidata.org/wiki/Q3117205) |
| grotte de la Vache | Bilderhöhle | 43.9173, 3.7330 | 275.6, 76.0 | [Q22954198](https://www.wikidata.org/wiki/Q22954198) |
| grotte de Bourrouilla | Bilderhöhle | 43.4369, -1.0545 | 121.2, 54.7 | [Q16516710](https://www.wikidata.org/wiki/Q16516710) |
| grotte Mayenne-Sciences | Bilderhöhle | 47.9915, -0.4041 | 148.4, 256.2 | [Q3117104](https://www.wikidata.org/wiki/Q3117104) |
| baume d'Échenoz | Fundplatz | 47.5925, 6.1259 | 343.9, 238.6 | [Q94004729](https://www.wikidata.org/wiki/Q94004729) |
| abri de Palomera | Bilderhöhle | 42.2917, -0.0767 | 151.6, 4.1 | [Q43147903](https://www.wikidata.org/wiki/Q43147903) |
| Les Fieux | Bilderhöhle | 44.8771, 1.6901 | 210.2, 118.4 | [Q3232604](https://www.wikidata.org/wiki/Q3232604) |
| Lamiñak II | Bilderhöhle | 43.3097, -2.4672 | 75.3, 49.1 | [Q61068888](https://www.wikidata.org/wiki/Q61068888) |
| Grotte du Bison | Bilderhöhle | 47.5911, 3.7637 | 273.0, 238.5 | [Q55597137](https://www.wikidata.org/wiki/Q55597137) |
| Grotta Scritta | Bilderhöhle | 42.7714, 9.3532 | außerhalb | [Q19284380](https://www.wikidata.org/wiki/Q19284380) |
| El Quintanal cave | Bilderhöhle | 43.4243, -4.8321 | außerhalb | [Q5794268](https://www.wikidata.org/wiki/Q5794268) |
| Cueva de la fuente del Trucho | Bilderhöhle | 42.1942, 0.0352 | außerhalb | [Q43148074](https://www.wikidata.org/wiki/Q43148074) |
| Baume-Latrone | Bilderhöhle | 43.9302, 4.3345 | 294.9, 76.5 | [Q14628685](https://www.wikidata.org/wiki/Q14628685) |
| Baume d’Oullins | Bilderhöhle | 44.3416, 4.4578 | 298.3, 94.7 | [Q2892044](https://www.wikidata.org/wiki/Q2892044) |
| Abri de Lecina supérieur | Bilderhöhle | 42.2181, 0.0344 | außerhalb | [Q43147883](https://www.wikidata.org/wiki/Q43147883) |
| Abauntz | Bilderhöhle | 43.0133, -1.6417 | 101.4, 36.0 | [Q16515928](https://www.wikidata.org/wiki/Q16515928) |
| Cau de les Goges | Fundplatz | 42.0257, 2.8587 | außerhalb | [Q20104726](https://www.wikidata.org/wiki/Q20104726) |

### Jungsteinzeit (184)

Bauten und Gräber der ersten Bauern, 7 000 bis 4 000 Jahre vor heute. Vor 21 000 Jahren steht davon nichts. Sie gehören zur Ebene Jungsteinzeit ([[Erdball]], Taste J) und auf eine spätere Karte.

| Ort | Art | Kultur | Alter (vor heute) | Fund | Breite, Länge | Feld x, z | Spiel | Quelle | Wikidata |
|---|---|---|---|---|---|---|---|---|---|
| Stonehenge | Henge | Jungsteinzeit, Bronzezeit | 5 000–4 000 | Steinkreis | 51.1789, -1.8261 | 113.2, 397.2 | ✔ | S | [Q39671](https://www.wikidata.org/wiki/Q39671) |
| Göbekli Tepe | Denkmal | Jungsteinzeit (vorkeramisch) | 11 500 | Göbekli Tepe: Ringanlagen von Jägern und Sammlern | 37.2231, 38.9225 | außerhalb |  | S | [Q214944](https://www.wikidata.org/wiki/Q214944) |
| Çatalhöyük | Denkmal | Jungsteinzeit | 9 000 | große Siedlung ohne Straßen | 37.6675, 32.8283 | außerhalb |  | F | [Q192522](https://www.wikidata.org/wiki/Q192522) |
| Avebury | Henge | Jungsteinzeit | 4 600 | größter Steinkreis Europas | 51.4286, -1.8542 | 113.0, 408.3 | ✔ | S | [Q661855](https://www.wikidata.org/wiki/Q661855) |
| Le Grand-Pressigny | Denkmal | Jungsteinzeit | 4 800 | Feuerstein-Klingen für halb Europa (Koordinate des Orts) | 46.9203, 0.8028 | 183.6, 208.8 |  | F | [Q631435](https://www.wikidata.org/wiki/Q631435) |
| Le Menec | Steinreihe | Jungsteinzeit | 6 500–5 300 | Steinreihen von Carnac (Le Ménec) | 47.5933, -3.0797 | 67.5, 238.6 | ✔ | S | [Q833850](https://www.wikidata.org/wiki/Q833850) |
| Herxheim | Denkmal | Jungsteinzeit | 7 000 | Ritualplatz der Bandkeramik (Koordinate des Orts) | 49.1469, 8.2200 | 401.2, 307.3 |  | F | [Q201065](https://www.wikidata.org/wiki/Q201065) |
| Chassey-le-Camp | Denkmal | Jungsteinzeit | 6 000 | befestigtes Dorf, Namensgeber der Chasséen-Kultur (Koordinate des Orts) | 46.8869, 4.6964 | 302.1, 207.3 | ✔ | S | [Q1613035](https://www.wikidata.org/wiki/Q1613035) |
| Silbury Hill | Denkmal | Jungsteinzeit | 4 400 | größter künstlicher Hügel Europas | 51.4156, -1.8575 | 112.9, 407.7 |  | F | [Q225896](https://www.wikidata.org/wiki/Q225896) |
| Neolithic flint mines of Spiennes | Denkmal | Jungsteinzeit | 6 400 | Feuersteinbergwerk | 50.4200, 3.9826 | 276.2, 363.7 |  | F | [Q677879](https://www.wikidata.org/wiki/Q677879) |
| Dolmen de Menga | Denkmal | Jungsteinzeit | 5 700 | riesiger Dolmen | 37.0240, -4.5485 | außerhalb |  | F | [Q1143218](https://www.wikidata.org/wiki/Q1143218) |
| Pentre Ifan | Dolmen | Jungsteinzeit | 5 500 | Pentre Ifan, Portaldolmen | 51.9990, -4.7700 | außerhalb |  | F | [Q1738425](https://www.wikidata.org/wiki/Q1738425) |
| Woodhenge | Henge | Jungsteinzeit | 4 300 | Holzkreis | 51.1896, -1.7867 | 114.3, 397.7 |  | F | [Q534028](https://www.wikidata.org/wiki/Q534028) |
| Barnenez | Dolmen | Jungsteinzeit | 6 800 | Steinhügel mit elf Grabkammern, älter als die Pyramiden | 48.6675, -3.8586 | 47.7, 286.1 | ✔ | S | [Q808456](https://www.wikidata.org/wiki/Q808456) |
| Sweet Track | Denkmal | Jungsteinzeit | 5 800 | Bohlenweg im Moor (3807 v. Chr.) | 51.1642, -2.8264 | 85.2, 396.6 |  | F | [Q2736549](https://www.wikidata.org/wiki/Q2736549) |
| Gavrinis | Denkmal | Jungsteinzeit | 5 500 | Ganggrab mit verzierten Steinen (Koordinate der Insel) | 47.5739, -2.8978 | 72.9, 237.7 | ✔ | S | [Q1496494](https://www.wikidata.org/wiki/Q1496494) |
| Mên-an-Tol | Menhir | Jungsteinzeit oder Bronzezeit |  | Lochstein | 50.1586, -5.6045 | 3.1, 352.1 |  | F | [Q1899569](https://www.wikidata.org/wiki/Q1899569) |
| Durrington Walls | Denkmal | Jungsteinzeit | 4 500 | Siedlung der Erbauer von Stonehenge | 51.1925, -1.7875 | 114.3, 397.8 |  | F | [Q471738](https://www.wikidata.org/wiki/Q471738) |
| Grand Menhir | Menhir | Jungsteinzeit | 6 500 | größter Menhir Europas, 20 m, zerbrochen | 47.5713, -2.9502 | 71.3, 237.6 |  | F | [Q508651](https://www.wikidata.org/wiki/Q508651) |
| Filitosa | Denkmal | Jungsteinzeit, Bronzezeit |  | Statuenmenhire | 41.7472, 8.8714 | außerhalb |  | F | [Q1025950](https://www.wikidata.org/wiki/Q1025950) |
| West Kennet Long Barrow | Denkmal | Jungsteinzeit | 5 600 | Langgrab | 51.4086, -1.8510 | 113.0, 407.4 |  | F | [Q541312](https://www.wikidata.org/wiki/Q541312) |
| Nekropole von Bougon | Grabhügel | Jungsteinzeit | 6 800 | eine der ältesten Grabanlagen Europas | 46.3740, -0.0675 | 156.5, 184.7 |  | F | [Q1310277](https://www.wikidata.org/wiki/Q1310277) |
| Vallée des Merveilles | Denkmal | Kupferzeit, Bronzezeit | 5 300–3 800 | Zehntausende Felsgravuren | 44.0761, 7.4383 | 394.0, 83.0 |  | F | [Q736943](https://www.wikidata.org/wiki/Q736943) |
| Table des Marchand | Dolmen | Jungsteinzeit | 5 900 | Dolmen mit verziertem Deckstein | 47.5716, -2.9498 | 71.3, 237.6 |  | F | [Q991810](https://www.wikidata.org/wiki/Q991810) |
| Menhir vom Champ-Dolent | Menhir | Jungsteinzeit |  | Menhir, 9,5 m | 48.5353, -1.7394 | 109.7, 280.3 |  | F | [Q2661337](https://www.wikidata.org/wiki/Q2661337) |
| Wéris | Denkmal | Jungsteinzeit | 5 000 | Dolmen und Menhire (Koordinate des Orts) | 50.3264, 5.5311 | 320.4, 359.5 |  | F | [Q3089410](https://www.wikidata.org/wiki/Q3089410) |
| Windmill Hill | Denkmal | Jungsteinzeit | 5 700 | Erdwerk | 51.4415, -1.8762 | 112.4, 408.8 |  | F | [Q4348373](https://www.wikidata.org/wiki/Q4348373) |
| Tumulus St. Michel | Grabhügel | Jungsteinzeit | 6 500 | großer Grabhügel | 47.5881, -3.0736 | 67.6, 238.4 |  | F | [Q1419562](https://www.wikidata.org/wiki/Q1419562) |
| Tinkinswood | Dolmen | Jungsteinzeit | 5 900 | Tinkinswood, Kammergrab | 51.4513, -3.3071 | 72.7, 409.3 |  | F | [Q1859561](https://www.wikidata.org/wiki/Q1859561) |
| Géant du Manio | Menhir | Jungsteinzeit |  | Menhir, 6 m | 47.6037, -3.0560 | 68.2, 239.1 |  | F | [Q11682090](https://www.wikidata.org/wiki/Q11682090) |
| Lanyon Quoit | Denkmal | Jungsteinzeit | 5 500 | Portaldolmen | 50.1473, -5.5990 | 3.2, 351.6 |  | F | [Q1725167](https://www.wikidata.org/wiki/Q1725167) |
| Tumulus von Dissignac | Grabhügel | Jungsteinzeit | 6 500 | Ganggrab | 47.2710, -2.2793 | 90.7, 224.3 |  | F | [Q2459723](https://www.wikidata.org/wiki/Q2459723) |
| Stanton Drew | Henge | Jungsteinzeit | 4 500 | Steinkreise | 51.3672, -2.5756 | 92.8, 405.6 |  | F | [Q1516300](https://www.wikidata.org/wiki/Q1516300) |
| Rollright Stones | Steinkreis | Jungsteinzeit | 4 500 | Rollright Stones, Steinkreis | 51.9756, -1.5708 | außerhalb |  | F | [Q7361310](https://www.wikidata.org/wiki/Q7361310) |
| Merry Maidens | Steinkreis | Jungsteinzeit |  | Steinkreis | 50.0651, -5.5888 | 3.1, 348.0 |  | F | [Q1922063](https://www.wikidata.org/wiki/Q1922063) |
| Pierre de cercueil | Denkmal | Jungsteinzeit |  | Langgrab in Kent | 51.3178, 0.4958 | 178.1, 403.4 |  | F | [Q5141014](https://www.wikidata.org/wiki/Q5141014) |
| Grimes Graves | Denkmal | Jungsteinzeit | 4 600 | Feuersteinbergwerk | 52.4767, 0.6733 | außerhalb |  | F | [Q638485](https://www.wikidata.org/wiki/Q638485) |
| Er Lannic | Denkmal | Jungsteinzeit |  | Steinkreise, halb im Meer (Koordinate der Insel) | 47.5682, -2.8971 | 72.9, 237.5 |  | F | [Q835391](https://www.wikidata.org/wiki/Q835391) |
| Stoney Littleton Long Barrow | Denkmal | Jungsteinzeit | 5 500 | Langgrab | 51.3134, -2.3817 | 98.0, 403.2 |  | F | [Q4443199](https://www.wikidata.org/wiki/Q4443199) |
| Talheim Death Pit | Denkmal | Jungsteinzeit | 7 000 | Massengrab der Bandkeramik | 49.0826, 9.1860 | 429.6, 304.5 |  | F | [Q1907404](https://www.wikidata.org/wiki/Q1907404) |
| Petit Mont | Denkmal | Jungsteinzeit | 6 600 | Steinhügel | 47.5368, -2.9021 | 72.6, 236.1 |  | F | [Q1810047](https://www.wikidata.org/wiki/Q1810047) |
| Pfahlbaumuseum Unteruhldingen | Denkmal | Jungsteinzeit bis Bronzezeit | 5 900 | Pfahlbauten am Bodensee (Museum) | 47.7261, 9.2278 | 436.5, 244.5 | ✔ | S | [Q321923](https://www.wikidata.org/wiki/Q321923) |
| Steinreihen von Kerzerho | Steinreihe | Jungsteinzeit |  | Steinreihen | 47.6347, -3.1481 | 65.5, 240.4 |  | F | [Q1617779](https://www.wikidata.org/wiki/Q1617779) |
| Chûn Quoit | Dolmen | Jungsteinzeit | 5 500 | Portaldolmen | 50.1486, -5.6377 | 2.1, 351.6 |  | F | [Q1091060](https://www.wikidata.org/wiki/Q1091060) |
| Kermario | Steinreihe | Jungsteinzeit | 6 500–5 300 | Steinreihen von Carnac (Kermario) | 47.5981, -3.0622 | 68.0, 238.8 |  | F | [Q1739286](https://www.wikidata.org/wiki/Q1739286) |
| Er Grah | Grabhügel | Jungsteinzeit | 6 500 | Langhügel | 47.5723, -2.9507 | 71.3, 237.7 |  | F | [Q1347902](https://www.wikidata.org/wiki/Q1347902) |
| Medway Tomb | Denkmal | Jungsteinzeit |  | Langgrab in Kent | 51.3167, 0.5000 | 178.3, 403.3 |  | F | [Q6807437](https://www.wikidata.org/wiki/Q6807437) |
| Coldrum Long Barrow | Denkmal | Jungsteinzeit | 5 900 | Langgrab in Kent | 51.3215, 0.3727 | 174.7, 403.5 |  | F | [Q5142542](https://www.wikidata.org/wiki/Q5142542) |
| Belas Knap | Denkmal | Jungsteinzeit | 5 000 | Langgrab | 51.9274, -1.9709 | außerhalb |  | F | [Q815277](https://www.wikidata.org/wiki/Q815277) |
| Dolmen von Bagneux | Dolmen | Jungsteinzeit |  | größter Dolmen Frankreichs | 47.2431, -0.0949 | 156.7, 223.1 |  | F | [Q1235906](https://www.wikidata.org/wiki/Q1235906) |
| Dolmen de la Frébouchère | Denkmal | Jungsteinzeit |  | Dolmen | 46.4483, -1.4690 | 113.6, 187.9 |  | F | [Q15109481](https://www.wikidata.org/wiki/Q15109481) |
| Wayland's Smithy | Denkmal | Jungsteinzeit | 5 600 | Langgrab | 51.5668, -1.5961 | 120.5, 414.4 |  | F | [Q2553002](https://www.wikidata.org/wiki/Q2553002) |
| Hünebett D27 (Borger) | Denkmal | Jungsteinzeit | 5 300 | größtes Hünengrab der Niederlande | 52.9300, 6.7974 | außerhalb |  | F | [Q2688481](https://www.wikidata.org/wiki/Q2688481) |
| Hambledon Hill | Denkmal | Jungsteinzeit | 5 600 | Erdwerk | 50.9137, -2.2218 | 101.5, 385.5 |  | F | [Q5644220](https://www.wikidata.org/wiki/Q5644220) |

Weitere, ohne Alter und Fund:

| Ort | Art | Breite, Länge | Feld x, z | Wikidata |
|---|---|---|---|---|
| Sorginetxe | Dolmen | 42.8296, -2.3783 | 77.0, 27.9 | [Q3491189](https://www.wikidata.org/wiki/Q3491189) |
| Steinkreis von Boskednan | Steinkreis | 50.1606, -5.5937 | 3.4, 352.2 | [Q1541897](https://www.wikidata.org/wiki/Q1541897) |
| Pierre Brunehaut | Menhir | 50.5261, 3.4158 | 260.1, 368.3 | [Q2756350](https://www.wikidata.org/wiki/Q2756350) |
| Creu d’en Cobertella | Dolmen | 42.2570, 3.1971 | 259.5, 2.5 | [Q3034067](https://www.wikidata.org/wiki/Q3034067) |
| Caixa von Rotllan | Dolmen | 42.4811, 2.6011 | 239.7, 12.4 | [Q2933393](https://www.wikidata.org/wiki/Q2933393) |
| Verziau von Gargantua | Menhir | 49.7510, 3.6545 | 267.6, 334.1 | [Q3556312](https://www.wikidata.org/wiki/Q3556312) |
| St Lythans | Dolmen | 51.4426, -3.2951 | 73.0, 408.9 | [Q7594075](https://www.wikidata.org/wiki/Q7594075) |
| Sorginaren Txabola | Dolmen | 42.5676, -2.5536 | 70.7, 16.3 | [Q8344449](https://www.wikidata.org/wiki/Q8344449) |
| Menhir von Kermarquer | Menhir | 47.8248, -2.8588 | 74.7, 248.8 | [Q22992063](https://www.wikidata.org/wiki/Q22992063) |
| Menhir vom Beisenerbierg | Menhir | 49.7592, 6.0761 | 337.2, 334.4 | [Q1920536](https://www.wikidata.org/wiki/Q1920536) |
| Fraubillenkreuz | Menhir | 49.8742, 6.3708 | 345.4, 339.5 | [Q1451520](https://www.wikidata.org/wiki/Q1451520) |
| Eteneta-Menhir | Menhir | 43.2000, -1.9639 | 91.3, 44.2 | [Q19482368](https://www.wikidata.org/wiki/Q19482368) |
| dolmen de la Coma Enestapera | Dolmen | 42.4518, 3.1434 | 257.6, 11.1 | [Q16031910](https://www.wikidata.org/wiki/Q16031910) |
| cromlech de Porlock | Steinkreis | 51.1894, -3.6538 | 62.2, 397.7 | [Q17642112](https://www.wikidata.org/wiki/Q17642112) |
| Withypool Stone Circle | Steinkreis | 51.0963, -3.6604 | 61.7, 393.6 | [Q17678478](https://www.wikidata.org/wiki/Q17678478) |
| Steinkammergrab von Züschen | Dolmen | 51.1739, 9.2406 | 422.1, 397.0 | [Q317680](https://www.wikidata.org/wiki/Q317680) |
| Peyre-Brune | Dolmen | 45.1954, 0.4574 | 171.6, 132.5 | [Q2081846](https://www.wikidata.org/wiki/Q2081846) |
| Mên Scryfa | Menhir | 50.1618, -5.6041 | 3.1, 352.2 | [Q15949914](https://www.wikidata.org/wiki/Q15949914) |
| Menhir von Kerloas | Menhir | 48.4266, -4.6793 | 22.6, 275.5 | [Q1920548](https://www.wikidata.org/wiki/Q1920548) |
| Men-Marz | Menhir | 48.6703, -4.3353 | 33.7, 286.2 | [Q22925646](https://www.wikidata.org/wiki/Q22925646) |
| Marden Henge | Henge | 51.3229, -1.8711 | 112.3, 403.6 | [Q139573](https://www.wikidata.org/wiki/Q139573) |
| Mané Groh | Dolmen | 47.6283, -3.1206 | 66.3, 240.1 | [Q1891974](https://www.wikidata.org/wiki/Q1891974) |
| Lann-Mané-Braz | Dolmen | 47.6341, -3.1316 | 66.0, 240.4 | [Q6748365](https://www.wikidata.org/wiki/Q6748365) |
| La Pouquelaye de Faldouet | Dolmen | 49.2031, -2.0269 | 102.8, 309.8 | [Q2260622](https://www.wikidata.org/wiki/Q2260622) |
| La Noce de Pierres | Steinreihe | 48.3456, -3.9310 | 44.5, 271.9 | [Q6464149](https://www.wikidata.org/wiki/Q6464149) |
| La Longue Rocque | Menhir | 49.4446, -2.6354 | 85.8, 320.5 | [Q19568939](https://www.wikidata.org/wiki/Q19568939) |
| Dolmen von Las Apostados | Dolmen | 42.7488, 2.5204 | 237.0, 24.3 | [Q11077751](https://www.wikidata.org/wiki/Q11077751) |
| Dolmen von Degernau | Grab | 47.6652, 8.3946 | 411.8, 241.8 | [Q1235917](https://www.wikidata.org/wiki/Q1235917) |
| Dolmen von Busnela | Dolmen | 43.0227, -3.7802 | 31.8, 36.4 | [Q5812481](https://www.wikidata.org/wiki/Q5812481) |
| Dolmen vom Coll de la Llosa | Dolmen | 42.6305, 2.6058 | 239.8, 19.0 | [Q16031906](https://www.wikidata.org/wiki/Q16031906) |
| Dolmen des Pascarets | Dolmen | 42.4854, 2.0742 | 222.4, 12.6 | [Q11917570](https://www.wikidata.org/wiki/Q11917570) |
| Dolmen del Barranc | Dolmen | 42.4089, 3.0161 | 253.4, 9.2 | [Q8561496](https://www.wikidata.org/wiki/Q8561496) |
| Dolmen de la Siureda | Dolmen | 42.4631, 2.7914 | 246.0, 11.6 | [Q3034111](https://www.wikidata.org/wiki/Q3034111) |
| Dolmen de la Pierre Levée | Dolmen | 45.5725, -0.2943 | 148.5, 149.2 | [Q759197](https://www.wikidata.org/wiki/Q759197) |
| Dolmen de la Cabana Arqueta | Dolmen | 42.3847, 2.9880 | 252.5, 8.2 | [Q764173](https://www.wikidata.org/wiki/Q764173) |
| Cham des Bondons | Menhir | 44.6667, 4.0000 | 283.3, 109.1 | [Q2948025](https://www.wikidata.org/wiki/Q2948025) |
| Carreg Samson | Dolmen | 51.9583, -5.1330 | außerhalb | [Q15216099](https://www.wikidata.org/wiki/Q15216099) |
| dolmen de la Losa Mora | Dolmen | 42.3057, -0.0891 | 151.2, 4.7 | [Q91106047](https://www.wikidata.org/wiki/Q91106047) |
| dolmen de la Creu de la Llosa | Dolmen | 42.6342, 2.6436 | 241.1, 19.2 | [Q16031913](https://www.wikidata.org/wiki/Q16031913) |
| dolmen de Tella | Dolmen | 42.5799, 0.1791 | 160.3, 16.8 | [Q91106061](https://www.wikidata.org/wiki/Q91106061) |
| dolmen de Santa Cruz | Dolmen | 43.3528, -5.1304 | außerhalb | [Q5812502](https://www.wikidata.org/wiki/Q5812502) |
| dolmen de San Sebastián Sud | Dolmen | 42.9110, -2.8978 | 60.3, 31.5 | [Q122817220](https://www.wikidata.org/wiki/Q122817220) |
| dolmen de San Martin | Dolmen | 42.5619, -2.5942 | 69.3, 16.0 | [Q50689185](https://www.wikidata.org/wiki/Q50689185) |
| dolmen de La Capilleta | Dolmen | 42.3050, 0.0495 | 155.8, 4.6 | [Q56707003](https://www.wikidata.org/wiki/Q56707003) |
| dolmen de Gurpide Sud | Dolmen | 42.9087, -2.8949 | 60.4, 31.4 | [Q122841565](https://www.wikidata.org/wiki/Q122841565) |
| dolmen de Gurpide Nord | Menhir | 42.9092, -2.8957 | 60.3, 31.4 | [Q122841596](https://www.wikidata.org/wiki/Q122841596) |
| dolmen d'El Encinal | Dolmen | 42.5706, -2.5392 | 71.1, 16.4 | [Q50689040](https://www.wikidata.org/wiki/Q50689040) |
| dolmen d'Alto de la Huesera | Dolmen | 42.5695, -2.5661 | 70.3, 16.3 | [Q28662974](https://www.wikidata.org/wiki/Q28662974) |
| Wotanstein in Maden | Menhir | 51.1634, 9.3704 | 425.8, 396.5 | [Q2594258](https://www.wikidata.org/wiki/Q2594258) |
| Whitehawk Camp | Erdwerk | 50.8275, -0.1119 | 160.6, 381.7 | [Q17065050](https://www.wikidata.org/wiki/Q17065050) |
| Tombeau des géants | Menhir | 47.9912, -2.2689 | 92.8, 256.2 | [Q1540678](https://www.wikidata.org/wiki/Q1540678) |
| Taula dels Lladres | Dolmen | 42.3306, 3.1895 | 259.2, 5.8 | [Q21559129](https://www.wikidata.org/wiki/Q21559129) |
| Steinkreis von Duloe | Steinkreis | 50.3981, -4.4836 | 36.0, 362.7 | [Q5313476](https://www.wikidata.org/wiki/Q5313476) |
| Spellenstein | Menhir | 49.2675, 7.0847 | 367.7, 312.7 | [Q2308895](https://www.wikidata.org/wiki/Q2308895) |
| Pierre d’Oblicamp | Menhir | 49.9899, 2.4728 | 233.5, 344.6 | [Q22966530](https://www.wikidata.org/wiki/Q22966530) |
| Pierre de la Fée | Dolmen | 43.5448, 6.4531 | 363.7, 59.5 | [Q1306578](https://www.wikidata.org/wiki/Q1306578) |
| Pierre Levée | Dolmen | 46.5746, 0.3620 | 169.9, 193.5 | [Q3387831](https://www.wikidata.org/wiki/Q3387831) |
| Pierre Courcoulée | Dolmen | 48.3947, -1.1840 | 125.9, 274.1 | [Q2093334](https://www.wikidata.org/wiki/Q2093334) |
| Parc la Mutta | Steinreihe | 46.8000, 9.2356 | außerhalb | [Q2051979](https://www.wikidata.org/wiki/Q2051979) |
| Nine Maidens | Steinreihe | 50.4716, -4.9093 | 24.2, 365.9 | [Q949825](https://www.wikidata.org/wiki/Q949825) |
| Nekropole von Ceuró | Dolmen | 42.0153, 1.3820 | außerhalb | [Q11938506](https://www.wikidata.org/wiki/Q11938506) |
| Nekropole im Bois des Géantes | Dolmen | 44.3678, 4.5800 | 302.1, 95.9 | [Q891063](https://www.wikidata.org/wiki/Q891063) |
| Monolith von St Breock Downs | Menhir | 50.4793, -4.8656 | 25.5, 366.3 | [Q7592702](https://www.wikidata.org/wiki/Q7592702) |
| Menhire von Les Jumeaux | Menhir | 48.3800, -3.3922 | 60.5, 273.4 | [Q22925406](https://www.wikidata.org/wiki/Q22925406) |
| Menhire von Kergadiou | Menhir | 48.4936, -4.7250 | 21.6, 278.4 | [Q3305876](https://www.wikidata.org/wiki/Q3305876) |
| Menhir von Saint-Uzec | Menhir | 48.7887, -3.5445 | 57.3, 291.5 | [Q1920555](https://www.wikidata.org/wiki/Q1920555) |
| Menhir von Kerara | Menhir | 47.8228, -2.8566 | 74.8, 248.8 | [Q22992061](https://www.wikidata.org/wiki/Q22992061) |
| Menhir du Mas Roqué | Menhir | 42.4026, 3.0476 | 254.4, 9.0 | [Q20103701](https://www.wikidata.org/wiki/Q20103701) |
| Menhir dels Palaus | Menhir | 42.4014, 2.8737 | 248.7, 8.9 | [Q46917885](https://www.wikidata.org/wiki/Q46917885) |
| Menhir de la Murtra | Menhir | 42.4025, 2.9778 | 252.2, 9.0 | [Q11692046](https://www.wikidata.org/wiki/Q11692046) |
| Menhir El Cabezudo | Menhir | 42.8817, -4.1639 | 18.9, 30.2 | [Q37790816](https://www.wikidata.org/wiki/Q37790816) |
| Maumbury Rings | Henge | 50.7081, -2.4402 | 94.8, 376.4 | [Q1702090](https://www.wikidata.org/wiki/Q1702090) |
| Mané Kerioned | Dolmen | 47.6150, -3.0864 | 67.3, 239.6 | [Q1891983](https://www.wikidata.org/wiki/Q1891983) |
| Maen Madoc | Menhir | 51.8302, -3.5706 | außerhalb | [Q6729218](https://www.wikidata.org/wiki/Q6729218) |
| Le Guilliguy | Menhir | 48.5543, -4.7032 | 22.4, 281.1 | [Q3223432](https://www.wikidata.org/wiki/Q3223432) |
| La Varde | Dolmen | 49.5022, -2.5367 | 88.8, 323.0 | [Q1617518](https://www.wikidata.org/wiki/Q1617518) |
| La Pierre Plantée von Lussan | Menhir | 44.1931, 4.3941 | 296.4, 88.2 | [Q1799017](https://www.wikidata.org/wiki/Q1799017) |
| Knap Hill | Erdwerk | 51.3719, -1.8272 | 113.6, 405.8 | [Q17643582](https://www.wikidata.org/wiki/Q17643582) |
| Kerlescan | Steinreihe | 47.6044, -3.0499 | 68.4, 239.1 | [Q1739261](https://www.wikidata.org/wiki/Q1739261) |
| Gollenstein | Menhir | 49.2447, 7.2494 | 372.6, 311.7 | [Q593489](https://www.wikidata.org/wiki/Q593489) |
| Dolmen von Touls | Dolmen | 45.1065, 2.9866 | 251.0, 128.6 | [Q22935354](https://www.wikidata.org/wiki/Q22935354) |
| Dolmen von San Adrián | Dolmen | 42.0541, -5.9196 | außerhalb | [Q5812497](https://www.wikidata.org/wiki/Q5812497) |
| Dolmen von Mas Girarols II | Dolmen | 42.4193, 3.0151 | 253.4, 9.7 | [Q11917565](https://www.wikidata.org/wiki/Q11917565) |
| Dolmen von Mas Girarols I | Dolmen | 42.4187, 3.0156 | 253.4, 9.7 | [Q11917563](https://www.wikidata.org/wiki/Q11917563) |
| Dolmen von Gallardet | Dolmen | 43.5866, 3.5101 | 268.7, 61.3 | [Q1235847](https://www.wikidata.org/wiki/Q1235847) |
| Dolmen von Fontenaille | Dolmen | 46.7188, 0.1918 | 164.8, 199.9 | [Q22955837](https://www.wikidata.org/wiki/Q22955837) |
| Dolmen von Curton | Dolmen | 44.7724, -0.1577 | 151.8, 113.8 | [Q3034007](https://www.wikidata.org/wiki/Q3034007) |
| Dolmen von Champ-Vermeil | Dolmen | 44.3624, 4.5535 | 301.3, 95.7 | [Q3033998](https://www.wikidata.org/wiki/Q3033998) |
| Dolmen von Brangoly | Dolmen | 42.4819, 1.9053 | 216.9, 12.5 | [Q18380189](https://www.wikidata.org/wiki/Q18380189) |
| Dolmen vom Coll de les Portes | Dolmen | 42.4466, 3.1236 | 256.9, 10.9 | [Q16031907](https://www.wikidata.org/wiki/Q16031907) |
| Dolmen vom Coll de la Farella | Dolmen | 42.4351, 3.1297 | 257.1, 10.4 | [Q16031905](https://www.wikidata.org/wiki/Q16031905) |
| Dolmen d’Arreganyats | Dolmen | 42.4264, 2.9902 | 252.5, 10.0 | [Q17615668](https://www.wikidata.org/wiki/Q17615668) |
| Dolmen du Calvaire | Dolmen | 44.4289, 4.2922 | 292.9, 98.6 | [Q1235875](https://www.wikidata.org/wiki/Q1235875) |
| Dolmen des Petits Fradets | Dolmen | 46.7315, -2.3798 | 86.3, 200.5 | [Q3034127](https://www.wikidata.org/wiki/Q3034127) |
| Dolmen des Fados | Dolmen | 43.3130, 2.6798 | 242.0, 49.2 | [Q1235871](https://www.wikidata.org/wiki/Q1235871) |
| Dolmen des Combes | Dolmen | 44.4110, 3.5897 | 270.6, 97.8 | [Q14565202](https://www.wikidata.org/wiki/Q14565202) |
| Dolmen des Collets de Cotlliur | Dolmen | 42.5211, 3.0329 | 253.9, 14.2 | [Q15948639](https://www.wikidata.org/wiki/Q15948639) |
| Dolmen del Quer Afumat | Dolmen | 42.3912, 2.9204 | 250.3, 8.5 | [Q43400484](https://www.wikidata.org/wiki/Q43400484) |
| Dolmen de l’Ubac | Dolmen | 43.8563, 5.2314 | 323.8, 73.3 | [Q27493084](https://www.wikidata.org/wiki/Q27493084) |
| Dolmen de les Comes Llobres dels Pils | Dolmen | 42.4349, 3.0508 | 254.5, 10.4 | [Q11917571](https://www.wikidata.org/wiki/Q11917571) |
| Dolmen de la Pierre-Alot | Dolmen | 47.9952, 5.3320 | 319.3, 256.4 | [Q3034089](https://www.wikidata.org/wiki/Q3034089) |
| Dolmen de la Gutina | Dolmen | 42.3965, 2.9804 | 252.2, 8.7 | [Q11917572](https://www.wikidata.org/wiki/Q11917572) |
| Dolmen de la Font del Roure | Dolmen | 42.4348, 2.9766 | 252.1, 10.4 | [Q17600324](https://www.wikidata.org/wiki/Q17600324) |
| Dolmen de la Briande | Dolmen | 43.1781, 6.6347 | 370.5, 43.3 | [Q28041446](https://www.wikidata.org/wiki/Q28041446) |
| Dolmen de la Bie | Dolmen | 46.7037, 0.1404 | 163.2, 199.2 | [Q22956529](https://www.wikidata.org/wiki/Q22956529) |
| Dolmen de La Cabaña | Dolmen | 42.7730, -3.8942 | 27.3, 25.3 | [Q2881521](https://www.wikidata.org/wiki/Q2881521) |
| Dolmen Vinya del Rei | Dolmen | 42.3296, 3.1238 | 257.0, 5.7 | [Q28547108](https://www.wikidata.org/wiki/Q28547108) |
| Dolmen Na Cristiana | Dolmen | 42.4851, 2.8859 | 249.1, 12.6 | [Q1235839](https://www.wikidata.org/wiki/Q1235839) |
| Dolmen La Pierre Laye | Dolmen | 49.4308, 3.2897 | 257.3, 319.9 | [Q3034095](https://www.wikidata.org/wiki/Q3034095) |
| Demoiselles de Langon | Steinreihe | 47.7209, -1.8544 | 104.5, 244.2 | [Q1186017](https://www.wikidata.org/wiki/Q1186017) |
| Cromlech von Kerbourgnec | Steinreihe | 47.5169, -3.1286 | 65.8, 235.2 | [Q2836898](https://www.wikidata.org/wiki/Q2836898) |
| Cova de l’Alarb | Dolmen | 42.5253, 3.0350 | 254.0, 14.4 | [Q3001820](https://www.wikidata.org/wiki/Q3001820) |
| Cordon des Druides | Steinreihe | 48.3919, -1.1536 | 126.8, 273.9 | [Q1132337](https://www.wikidata.org/wiki/Q1132337) |
| Cercle de pierre Fir Clump | Steinkreis | 51.5325, -1.7664 | 115.7, 412.9 | [Q65044187](https://www.wikidata.org/wiki/Q65044187) |
| Casetón de los Moros | Dolmen | 42.1106, -5.9015 | außerhalb | [Q10480834](https://www.wikidata.org/wiki/Q10480834) |
| Cabana del Moro | Dolmen | 42.5527, 2.7508 | 244.6, 15.6 | [Q11350662](https://www.wikidata.org/wiki/Q11350662) |
| Alignement von Leïtan | Steinreihe | 48.3549, -3.8127 | 48.0, 272.3 | [Q22692797](https://www.wikidata.org/wiki/Q22692797) |
| Aizkomendi | Dolmen | 42.8632, -2.3356 | 78.5, 29.3 | [Q12252993](https://www.wikidata.org/wiki/Q12252993) |
| dolmen de Los Llanos | Denkmal | 42.5937, -2.5323 | 71.4, 17.4 | [Q125662196](https://www.wikidata.org/wiki/Q125662196) |
| dolmen de La Mina | Denkmal | 42.7485, -2.9748 | 57.3, 24.3 | [Q122229877](https://www.wikidata.org/wiki/Q122229877) |
| Statuenmenhir U Nativu | Denkmal | 42.6982, 9.3620 | außerhalb | [Q55441104](https://www.wikidata.org/wiki/Q55441104) |
| Hypogée de Longar | Denkmal | 42.5775, -2.3935 | 75.9, 16.7 | [Q66123025](https://www.wikidata.org/wiki/Q66123025) |
| dolmen des Morelles | Denkmal | 42.4203, 2.9979 | 252.8, 9.7 | [Q11917578](https://www.wikidata.org/wiki/Q11917578) |
| dolmen del Mas | Denkmal | 42.3425, 0.9142 | 184.3, 6.3 | [Q11917575](https://www.wikidata.org/wiki/Q11917575) |
| dolmen de la Creu del Senyal | Denkmal | 42.5067, 2.8601 | 248.2, 13.6 | [Q16031914](https://www.wikidata.org/wiki/Q16031914) |
| dolmen de Molers | Denkmal | 42.2295, 1.7623 | 212.2, 1.3 | [Q11917562](https://www.wikidata.org/wiki/Q11917562) |
| dolmen de La Lastra | Denkmal | 42.7413, -2.9726 | 57.4, 23.9 | [Q122223216](https://www.wikidata.org/wiki/Q122223216) |
| dolmen de Fontanilles | Denkmal | 42.4098, 2.9671 | 251.8, 9.3 | [Q11917561](https://www.wikidata.org/wiki/Q11917561) |
| Dolmen de la Cabana de Perauba | Denkmal | 42.3154, 0.9849 | 186.6, 5.1 | [Q21791144](https://www.wikidata.org/wiki/Q21791144) |
| Dolmen dAitzeta | Denkmal | 43.2916, -1.9172 | 93.0, 48.3 | [Q133404886](https://www.wikidata.org/wiki/Q133404886) |

### Bronzezeit (2)

Zu jung, nur der Vollständigkeit halber.

| Ort | Art | Kultur | Alter (vor heute) | Fund | Breite, Länge | Feld x, z | Spiel | Quelle | Wikidata |
|---|---|---|---|---|---|---|---|---|---|
| Boscawen-ûn | Steinkreis | Bronzezeit |  | Steinkreis | 50.0898, -5.6193 | 2.3, 349.0 |  | F | [Q894360](https://www.wikidata.org/wiki/Q894360) |
| The Hurlers | Steinkreis | Bronzezeit |  | drei Steinkreise | 50.5163, -4.4582 | 37.1, 367.9 |  | F | [Q120836](https://www.wikidata.org/wiki/Q120836) |


## Quellen

- Wikidata (Abfragedienst query.wikidata.org und Such-Schnittstelle), abgerufen am 14.12.2026; Lizenz CC0.
- Altersangaben **W**: Wikipedia-Artikel Solutréen, Gravettien, Magdalénien, Höhlenmalerei, Haushund, Speerschleuder, Knochennadel, Rope (gelesen am 14.12.2026, siehe [[Steinzeit-Leben]]).
- Altersangaben **S**: `FUNDORTE` und `SPAET` in `unity/Tools/Erde/wanderkarte.py`.
