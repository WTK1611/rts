#!/usr/bin/env python3
"""Die Erde vor 21 000 Jahren (Höhepunkt der letzten Eiszeit) als Datensatz für den Erdball (Wiki: Erdball).

Quelle der Höhen: NOAA ETOPO5 (5 Bogenminuten, Land und Meeresboden), `ETOPO5.DAT` neben diesem Skript
(fehlt sie, lädt das Skript sie von www.ngdc.noaa.gov, 18,7 MB). Alles Weitere ist eine nachvollziehbare
Näherung aus der Forschungsliteratur:

  Meeresspiegel     120 m unter heute (Lambeck u. a. 2014); was zwischen −120 m und 0 m liegt, ist trockenes
                    Land: Beringia, Doggerland, Sundaland, Sahul, Persischer Golf, Patagonischer Schelf.
  Eisschilde        Umrisse nach Ehlers & Gibbard (2011), Dyke (2004), Hughes u. a. (2016, DATED-1):
                    Laurentidisch-Kordilleren, Eurasisch (Britisch-Irisch, Skandinavisch, Barents-Kara),
                    Grönland, Antarktis (bis an die Schelfkante), Island, Alpen, Patagonien; Gebirgsgletscher
                    über der eiszeitlichen Schneegrenze (rund 1000 m tiefer als heute). Eisdicke als
                    Kuppel (plastisches Eis, Fließspannung 60 kPa): h = sqrt(13,3 · Abstand zum Rand).
  Seen              eiszeitliche Seen mit Spiegelhöhe: Neuer Euxinischer See (Schwarzes Meer), Kaspisches Meer,
                    Lake Bonneville, Lake Lahontan, Baikal, Titicaca, Tanganjika, Malawi, Lake Carpentaria.
  Klimazonen        Regeln nach Breite, Höhe, Abstand zum Eis und Regionen nach der LGM-Vegetationskarte von
                    Ray & Adams (2001) und BIOME 6000: Mammutsteppe von Frankreich bis Alaska, Tundra am Eis,
                    größere Wüsten (Sahara bis 14° N, Australien), Regenwald nur in Rückzugsgebieten.
  Seen, Flüsse      Natural Earth 1:10 Mio. (gemeinfrei, `ne_10m_*.geojson` neben diesem Skript): Seen ohne Stauseen,
                    ohne die in der Eiszeit trockenen (Victoria, Tschad, Aral, Eyre) und ohne die unter dem Eis;
                    die eiszeitlichen Seen des Großen Beckens (Bonneville, Lahontan …) aus `ne_10m_lakes_pluvial`;
                    Flussläufe ohne die Teile unter dem Eis, auf dem trockenen Schelf bis zur eiszeitlichen Küste
                    verlängert (Fließrichtung aus dem Gelände: Priority-Flood), z. B. Rhein und Themse als Fleuve Manche.
  Meereis           ganzjährig im Nordpolarmeer und um die Antarktis, im Winter bis rund 45–52° N im
                    Nordatlantik, im Beringmeer und bis rund 47° S (CLIMAP, GLAMAP, MARGO).

Ausgabe (Assets/Landschaft/Erde/):
  Erde_Eiszeit.bytes        gzip: 1440 × 720 Zellen (0,25°), Zeile 0 = 90° N, Spalte 0 = 180° W;
                            int16 Höhe (m über heutigem Meer, mit Eis), uint8 Zone, uint8 Meereis (0/1 Winter/2 immer)
  Erde_Eiszeit_Fluesse.json Flussläufe als Punktketten [Länge, Breite] mit Rang (0 groß … 7 klein)
  Erde_Eiszeit_Seen.json    Seen als Dreiecke [Länge, Breite …] mit Spiegelhöhe
  Erde_Eiszeit_Namen.json   Beschriftungen: Gebirge, Eisschilde, Landbrücken, Seen, Meere
  Erde_Eiszeit.json         Zonen (Name, Bodenplatte, warm/kalt), Seen, Meeresspiegel, Quellen
  Docs/Erde/Erde_Eiszeit_Karte.jpg   Karte zum Prüfen

Aufruf: python3 erde_eiszeit.py
"""
import gzip, heapq, json, math, os, sys, urllib.request
import numpy as np
from scipy import ndimage

HIER = os.path.dirname(os.path.abspath(__file__))
UNITY = os.path.normpath(os.path.join(HIER, "..", ".."))
AUS = os.path.join(UNITY, "Assets", "Landschaft", "Erde")
DOCS = os.path.join(UNITY, "Docs", "Erde")
QUELLE = "https://www.ngdc.noaa.gov/mgg/global/relief/ETOPO5/TOPO/ETOPO5/ETOPO5.DAT"
MEER = -120.0          # Meeresspiegel vor 21 000 Jahren (m unter heute)
W, H = 1440, 720       # 0,25°
LAT = 90.0 - (np.arange(H) + 0.5) * 0.25
LON = -180.0 + (np.arange(W) + 0.5) * 0.25
LONG, LATG = np.meshgrid(LON, LAT)
KM = 111.2 * 0.25      # Zellhöhe in km


def _rauschen(seed, sigma):
    r = np.random.default_rng(seed).standard_normal((H, W)).astype(np.float32)
    r = ndimage.gaussian_filter(r, sigma, mode="wrap")
    return r / r.std()


LONV = LONG + 2.6 * _rauschen(11, 10)    # verzerrte Länge/Breite: Zonenränder ohne Rechteckkanten
LATV = LATG + 1.8 * _rauschen(12, 10)

# ---------------------------------------------------------------- Zonen
ZONEN = [  # Code, Name, Bodenplatte, warm (kein Schnee, Tropen-Jahreszeiten)
    (0, "Meer", "Wasser", False), (1, "See", "Wasser", False), (2, "Eis", "Eis", False),
    (3, "Polarwüste", "Kies", False), (4, "Tundra", "Tundra", False), (5, "Mammutsteppe", "Steppe", False),
    (6, "Taiga", "Moos", False), (7, "Wald", "Gras", False), (8, "Savanne", "Steppe", True),
    (9, "Halbwüste", "Erde", True), (10, "Wüste", "Sand", True), (11, "Regenwald", "Regenwald", True),
    (12, "Gebirge", "Stein", False), (13, "Trockenwald", "Gras", True),
]
MEERZ, SEE, EIS, KIES, TUNDRA, STEPPE, TAIGA, WALD, SAVANNE, HALB, WUESTE, REGEN, GEBIRGE, TROCKEN = range(14)
ABFLUSS = {KIES: 0.6, TUNDRA: 0.6, STEPPE: 0.45, TAIGA: 1.2, WALD: 1.4, SAVANNE: 0.7, HALB: 0.12, WUESTE: 0.02,
           REGEN: 3.0, GEBIRGE: 1.3, TROCKEN: 1.3, EIS: 1.0, SEE: 0.5}

# ---------------------------------------------------------------- Eisschilde (Länge, Breite)
NORDAMERIKA = [(-124, 47.5), (-122, 47), (-117, 47.8), (-113, 48.6), (-110, 47.9), (-104, 47.6), (-100, 45.6), (-97, 44),
    (-94, 41.6), (-93, 42.6), (-90, 41.6), (-89, 39), (-86, 39.2), (-84, 39.3), (-81, 40.8), (-78, 41.5), (-75, 41.1),
    (-73.5, 40.6), (-70, 41), (-66, 42.3), (-62, 43), (-56, 45), (-50, 46.5), (-52, 52), (-56, 57), (-60, 62), (-62, 66),
    (-66, 70), (-70, 74), (-74, 78), (-68, 80.5), (-80, 83.2), (-95, 82.5), (-110, 79.5), (-120, 77), (-124, 72.5),
    (-128, 70.2), (-136, 69.3), (-135, 67), (-134, 64), (-136, 62), (-141, 61.4), (-146, 62.3), (-150, 63.2), (-154, 61),
    (-153, 58.5), (-148, 59.6), (-140, 59.2), (-134, 56), (-131, 53), (-128, 50.5), (-126, 49)]
EURASIEN = [(-10.5, 51.5), (-8, 51.6), (-5, 51.8), (-4, 51.6), (-2.5, 52.4), (0.5, 52.9), (1.5, 54), (0.5, 55.5), (3, 56.6),
    (7, 56.4), (9, 56.7), (10.5, 54.7), (13, 53.1), (14.5, 52.5), (17, 52.3), (21, 52.1), (24, 53.2), (26, 54), (29, 54.6),
    (31, 56), (33, 57.2), (36, 59), (38, 60), (42, 62), (45, 65), (48, 67.5), (55, 68.6), (62, 70.1), (68, 71.6), (72, 73),
    (78, 75.5), (90, 79), (98, 80.5), (90, 81.6), (65, 82), (50, 82), (30, 81.6), (15, 81.2), (10, 78), (13, 74), (16, 70.5),
    (10, 67), (5, 63.5), (2, 61.5), (-1, 61), (-4, 60), (-8, 58.5), (-11, 56), (-11.5, 53.5)]
ALPEN = [(5.5, 45), (7, 44.2), (8, 45.7), (10, 45.6), (12, 45.9), (14, 46.3), (15.5, 47), (13, 47.8), (10, 47.9), (8, 47.7),
    (6.5, 46.8), (5.5, 45.9)]
# Nordrand an den Llanquihue-Moränen (Monte Verde liegt davor), Ostrand vor der Magellanstraße (Fell-Höhle eisfrei)
PATAGONIEN = [(-74.2, -42.05), (-72.95, -41.7), (-72.3, -40.4), (-71.7, -38.6), (-71, -38.6), (-71, -42), (-71.5, -46), (-71, -50),
    (-70.2, -52.4), (-68.6, -53.6), (-67.5, -54.5), (-66, -55.3), (-68, -56.2), (-72, -55.2), (-76, -52), (-76, -48), (-75.5, -44), (-74.8, -42.6)]
GROENLAND = [(-74, 76), (-70, 80), (-60, 82.8), (-30, 84), (-12, 82), (-14, 76), (-18, 70), (-24, 66), (-34, 62.5), (-43, 58.8),
    (-50, 60), (-55, 64.5), (-58, 69), (-62, 73.5)]
ISLAND = [(-26, 63.5), (-26, 67.5), (-12, 67.5), (-11, 63.5), (-18, 62.2)]
# Seen: Name, Länge, Breite, Spiegel (m über heutigem Meer), höchstens so viele Grad vom Startpunkt
SEEN = [("Neuer Euxinischer See (Schwarzes Meer)", 34, 43, -110, 9), ("Kaspisches Meer", 51, 42, -25, 9),
    ("Lake Carpentaria", 139, -14, -55, 5)]
TROCKEN_SEEN = ["Lake Victoria", "Lake Chad", "North Aral Sea", "South Aral Sea", "Lake Eyre North", "Lake Eyre South",
    "Lake Okeechobee", "Tonle Sap", "Great Salt Lake", "Lake Turkana"]
NAMEN = [  # Beschriftungen (Art, Name, Länge, Breite)
    ("Gebirge", "Alpen", 10, 46.3), ("Gebirge", "Pyrenäen", 0.5, 42.7), ("Gebirge", "Kaukasus", 44, 42.7), ("Gebirge", "Himalaya", 84, 28.3),
    ("Gebirge", "Karakorum", 76.5, 35.8), ("Gebirge", "Hindukusch", 70, 35.8), ("Gebirge", "Tian Shan", 80, 42), ("Gebirge", "Altai", 89, 49.5),
    ("Gebirge", "Ural", 59, 60), ("Gebirge", "Zagros", 49, 32.5), ("Gebirge", "Atlas", -4, 31.5), ("Gebirge", "Äthiopisches Hochland", 39, 10),
    ("Gebirge", "Hochland von Tibet", 88, 33), ("Gebirge", "Rocky Mountains", -108, 40), ("Gebirge", "Sierra Madre", -104, 23),
    ("Gebirge", "Appalachen", -80, 37.5), ("Gebirge", "Anden", -68, -22), ("Gebirge", "Great Dividing Range", 148, -30),
    ("Gebirge", "Drakensberge", 29.5, -29.5), ("Gebirge", "Karpaten", 24, 47.5), ("Gebirge", "Werchojansker Gebirge", 128, 66),
    ("Gebirge", "Neuguinea-Hochland", 141, -5), ("Gebirge", "Neuseeländische Alpen", 170.5, -43.5),
    ("Eis", "Laurentidischer Eisschild", -85, 60), ("Eis", "Kordilleren-Eisschild", -126, 55), ("Eis", "Fennoskandischer Eisschild", 20, 64),
    ("Eis", "Britisch-Irischer Eisschild", -4, 56), ("Eis", "Barents-Kara-Eisschild", 50, 76), ("Eis", "Grönland", -40, 73),
    ("Eis", "Antarktis", 0, -80), ("Eis", "Patagonischer Eisschild", -72.5, -47),
    ("Land", "Beringia", -170, 64), ("Land", "Doggerland", 3.5, 53), ("Land", "Sundaland", 108, 2), ("Land", "Sahul", 135, -10),
    ("Land", "Mammutsteppe", 75, 56), ("Land", "Sahara", 10, 23), ("Land", "Amazonien", -62, -4), ("Land", "Kongobecken", 21, 0),
    ("See", "Lake Bonneville", -113, 40.5), ("See", "Neuer Euxinischer See", 34, 43.5), ("See", "Kaspisches Meer", 51, 42),
    ("See", "Baikalsee", 108, 53.5), ("See", "Lake Carpentaria", 139, -14),
    ("Meer", "Pazifik", -150, 5), ("Meer", "Atlantik", -35, 25), ("Meer", "Indischer Ozean", 75, -20), ("Meer", "Nordpolarmeer", 0, 86),
    ("Meer", "Mittelmeer", 18, 35)]
# Wo Menschen vor rund 21 000 Jahren lebten: Fundorte aus der Zeit um das Kältemaximum (± einige tausend Jahre)
MENSCHEN = [  # Name, Länge, Breite, Alter (Jahre vor heute), was dort gefunden wurde
    ("Lascaux und Dordogne (Solutréen)", 1.2, 45.0, 20000, "Höhlenmalerei, Lorbeerblattspitzen; Rückzugsgebiet Südwestfrankreich"),
    ("Altamira und Kantabrien", -4.1, 43.4, 18500, "Höhlenmalerei; Rückzugsgebiet Nordspanien"),
    ("Parpalló (Valencia)", -0.2, 39.0, 21000, "tausende bemalte Steinplatten"),
    ("Dolní Věstonice (Mähren)", 16.6, 48.9, 26000, "Mammutjäger, Venusfigur aus gebranntem Ton (kurz vor dem Kältemaximum)"),
    ("Kostenki (Don)", 39.0, 51.4, 22000, "Mammutknochen-Hütten, Venusfiguren"),
    ("Mesyn und Meschyritsch (Ukraine)", 31.0, 49.8, 18000, "Hütten aus Mammutknochen"),
    ("Sungir (bei Wladimir)", 40.4, 56.2, 32000, "Gräber mit tausenden Elfenbeinperlen (vor dem Kältemaximum)"),
    ("Mal'ta (Baikal)", 103.0, 52.9, 24000, "Mammutjäger, Elfenbeinfiguren; Verwandte der ersten Amerikaner"),
    ("Yana (Nordsibirien)", 135.4, 70.7, 32000, "Lager weit nördlich des Polarkreises (vor dem Kältemaximum)"),
    ("Ohalo II (See Genezareth)", 35.6, 32.7, 23000, "Grashütten, älteste Sammelnutzung von Wildgetreide"),
    ("Wadi Kubbaniya (Nil)", 32.8, 24.1, 19000, "Fischer und Knollensammler im Niltal"),
    ("Ishango (Kongo, Edwardsee)", 29.6, -0.1, 20000, "Knochenwerkzeuge mit Kerben, Fischfang"),
    ("Border Cave und Südafrika", 31.9, -27.0, 24000, "Werkzeuge der Jäger und Sammler"),
    ("Zhoukoudian, Obere Höhle", 115.9, 39.7, 30000, "Gräber, Schmuck aus Muscheln (vor dem Kältemaximum)"),
    ("Xianrendong (China)", 117.0, 28.7, 20000, "älteste bekannte Tonscherben der Welt"),
    ("Japan (Paläolithikum)", 138.0, 36.0, 21000, "geschliffene Steinbeile, Fallgruben"),
    ("Niah-Höhle (Borneo)", 113.8, 3.8, 30000, "Jäger im Regenwald von Sundaland"),
    ("Lake Mungo (Australien)", 143.0, -33.7, 21000, "Fußspuren am See, Feuerstellen; Sahul"),
    ("Neuguinea-Hochland (Ivane-Tal)", 147.1, -8.2, 20000, "Pandanus-Nüsse, Yams"),
    ("Tasmanien (Warreen-Höhle)", 146.3, -42.7, 21000, "südlichste Menschen der Eiszeit, über Land von Australien erreicht"),
    ("White Sands (New Mexico)", -106.4, 32.9, 22000, "Fußspuren am Eiszeitsee Otero: Menschen in Amerika schon zum Kältemaximum"),
    ("Bluefish-Höhlen (Yukon, Beringia)", -140.8, 67.1, 24000, "geschnittene Knochen in Beringia (umstritten)"),
    # weitere bekannte Fundorte der Altsteinzeit (älter oder jünger als das Kältemaximum, Alter angegeben)
    ("Chauvet-Höhle", 4.42, 44.39, 36000, "älteste große Höhlenmalerei: Löwen, Nashörner, Mammuts"),
    ("Grotte Cosquer", 5.45, 43.2, 27000, "Höhle mit Malereien, deren Eingang heute 37 m unter dem Meer liegt"),
    ("Hohle Fels (Schwäbische Alb)", 9.75, 48.38, 40000, "Venus vom Hohle Fels, Flöten aus Geierknochen"),
    ("Willendorf (Wachau)", 15.4, 48.32, 30000, "Venus von Willendorf"),
    ("Předmostí (Mähren)", 17.43, 49.45, 27000, "Mammutjäger, frühe Hunde"),
    ("Gönnersdorf (Rhein)", 7.4, 50.45, 15500, "Zeltlager mit gravierten Schieferplatten"),
    ("Pincevent (Seine)", 2.87, 48.4, 14000, "Rentierjäger-Lager mit Feuerstellen"),
    ("Taforalt (Marokko)", -2.4, 34.8, 15000, "Höhle mit Gräbern, Eicheln und Pinienkernen"),
    ("Haua Fteah (Libyen)", 22.05, 32.9, 20000, "Höhle an der Küste, über 100 000 Jahre bewohnt"),
    ("Apollo-11-Höhle (Namibia)", 17.1, -27.75, 27000, "bemalte Steinplatten mit Tieren"),
    ("Shuidonggou (Gelber Fluss)", 106.5, 38.3, 30000, "Klingen und Straußeneiperlen"),
    ("Afontova Gora (Jenissei)", 92.8, 56.0, 16000, "Mammut- und Rentierjäger in Sibirien"),
    ("Ushki-See (Kamtschatka)", 159.4, 56.2, 13000, "Wohngruben, Gräber, früher Hund"),
    ("Meadowcroft (Pennsylvania)", -80.5, 40.47, 16000, "Felsdach, eine der ältesten Spuren in Nordamerika"),
    ("Paisley-Höhlen (Oregon)", -120.5, 42.75, 14300, "versteinerter Kot mit menschlicher DNA"),
    ("Monte Verde (Chile)", -73.2, -41.5, 14500, "Lager mit Holzhütten und Heilpflanzen"),
    ("Fell-Höhle (Patagonien)", -69.62, -52.06, 12000, "Jäger von Guanakos und Riesenfaultieren"),
    ("Madjedbebe (Arnhemland)", 132.9, -12.5, 65000, "ältester Fundort Australiens, Ocker und Mahlsteine"),
    ("Devil's Lair (Westaustralien)", 115.1, -34.1, 45000, "Höhle mit Perlen aus Knochen"),
    ("Liang Bua (Flores)", 120.46, -8.53, 20000, "Höhle des „Hobbits“ (Homo floresiensis), später moderne Menschen"),
]
# Jüngere Steinzeit (zweite Ebene, Taste J): Orte, die erst lange nach der Eiszeit entstanden; auf dem Erdball von vor
# 21 000 Jahren liegen manche davon noch unter dem Eis (Skara Brae, Newgrange, Ötzi) – genau das zeigt der Vergleich.
SPAETER = [  # Name, Länge, Breite, Alter (Jahre vor heute), was dort ist
    ("Göbekli Tepe", 38.92, 37.22, 11600, "älteste bekannte Kultanlage: Steinpfeiler mit Tierreliefs, von Jägern und Sammlern gebaut"),
    ("Jericho", 35.44, 31.87, 11000, "eine der ältesten Siedlungen, Steinturm und Mauer"),
    ("Çatalhöyük", 32.83, 37.67, 9100, "Stadt aus Lehmhäusern ohne Gassen, Eingang durchs Dach"),
    ("Mehrgarh", 67.6, 29.4, 9000, "frühe Bauern Südasiens: Gerste, Weizen, Ziegen"),
    ("Jiahu", 113.67, 33.6, 9000, "Reisbauern, die ältesten spielbaren Flöten aus Kranichknochen"),
    ("Carnac", -3.08, 47.59, 6500, "Steinreihen mit über 3 000 Menhiren"),
    ("Ötzi (Tisenjoch)", 10.84, 46.78, 5300, "Gletschermumie eines Mannes mit Kupferbeil"),
    ("Newgrange", -6.48, 53.69, 5200, "Ganggrab, zur Wintersonnenwende fällt Licht in die Kammer"),
    ("Skara Brae", -3.34, 59.05, 5100, "Steindorf auf Orkney mit Steinmöbeln"),
    ("Stonehenge", -1.83, 51.18, 5000, "Steinkreis, ausgerichtet auf die Sonnenwenden"),
    ("Karnak", 32.66, 25.72, 4000, "Tempel in Ägypten – schon Bronzezeit, keine Steinzeit mehr (zum Vergleich)"),
    ("Nevalı Çori", 38.6, 37.5, 10400, "Kultbau mit T-Pfeilern, heute im Stausee"),
    ("ʿAin Ghazal (Jordanien)", 35.98, 31.99, 10000, "große Dorfsiedlung, Statuen aus Kalkputz"),
    ("Lepenski Vir (Donau)", 22.03, 44.56, 9000, "Fischerdorf mit Fischmenschen-Skulpturen"),
    ("Kuk-Sumpf (Neuguinea)", 144.33, -5.78, 9000, "Gräben und Beete: früher Feldbau mit Taro und Banane"),
    ("Guilá Naquitz (Oaxaca)", -96.4, 16.9, 10000, "älteste angebaute Kürbisse Amerikas"),
    ("Hemudu (Jangtse-Mündung)", 121.35, 30.0, 7000, "Reisbauern in Pfahlhäusern"),
    ("Banpo (Xi'an)", 109.05, 34.27, 6500, "Dorf mit Rundhäusern und bemalter Keramik"),
    ("Nabta Playa (Sahara)", 30.7, 22.5, 7000, "Steinkreis in der damals grünen Sahara"),
    ("Varna (Schwarzes Meer)", 27.92, 43.2, 6500, "Gräberfeld mit dem ältesten verarbeiteten Gold"),
    ("Langweiler (Rheinland)", 6.3, 50.9, 7300, "Langhäuser der ersten Bauern Mitteleuropas (Bandkeramik)"),
    ("Pfahlbauten am Bodensee", 9.2, 47.72, 5900, "Dörfer auf Pfählen am Seeufer"),
    ("Ġgantija (Gozo, Malta)", 14.27, 36.05, 5600, "Tempel aus riesigen Steinblöcken"),
    ("Hypogäum Ħal Saflieni (Malta)", 14.51, 35.87, 5500, "unterirdische Grabanlage aus dem Fels gehauen"),
    ("Los Millares (Andalusien)", -2.52, 36.96, 5200, "befestigtes Dorf mit Kuppelgräbern"),
    ("Avebury", -1.85, 51.43, 4600, "größter Steinkreis der Welt"),
    ("Sannai-Maruyama (Japan)", 140.7, 40.81, 5900, "Jōmon-Dorf mit großem Pfostenbau"),
    ("Caral (Peru)", -77.52, -10.89, 5000, "Pyramiden und Plätze der ältesten Stadt Amerikas, ohne Metall"),
    ("Poverty Point (Louisiana)", -91.4, 32.64, 3500, "Erdwälle von Jägern, Fischern und Sammlern"),
]
# Becken mit Verbindung zum Weltmeer, die das 5'-Raster abschneidet (Bab el-Mandeb, Gibraltar)
MEERE = [("Rotes Meer", 38, 20), ("Mittelmeer", 18, 35)]


def lade():
    pfad = os.path.join(HIER, "ETOPO5.DAT")
    if not os.path.exists(pfad):
        print("lade", QUELLE); urllib.request.urlretrieve(QUELLE, pfad)
    a = np.fromfile(pfad, dtype=">i2").reshape(2160, 4320).astype(np.float32)
    a = np.roll(a, 2160, axis=1)                                   # Spalte 0 = 180° W
    b = a.reshape(H, 3, W, 3)
    mittel, hoch = b.mean(axis=(1, 3)), b.max(axis=(1, 3))
    return np.where(mittel > 0, 0.45 * mittel + 0.55 * hoch, mittel)  # Gipfel nicht wegmitteln: Gebirge bleiben scharf


def im_polygon(poly):
    """Gerade-ungerade-Regel für alle Zellen; Längen ohne Sprung über 180°."""
    x, y = LONG, LATG; drin = np.zeros_like(x, dtype=bool)
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]; x2, y2 = poly[(i + 1) % n]
        kreuzt = ((y1 > y) != (y2 > y)) & (x < (x2 - x1) * (y - y1) / ((y2 - y1) if y2 != y1 else 1e-9) + x1)
        drin ^= kreuzt
    return drin


def box(lo0, lo1, la0, la1, genau=False):
    x, y = (LONG, LATG) if genau else (LONV, LATV)
    if lo0 <= lo1: lo = (x >= lo0) & (x < lo1)
    else: lo = (x >= lo0) | (x < lo1)                              # über die Datumsgrenze
    return lo & (y >= la0) & (y < la1)


def abstand_km(maske, breite_mitte):
    """Abstand jeder Zelle zur nächsten Zelle der Maske (km), Längen mit cos(Breite) der Region gestaucht."""
    if not maske.any(): return np.full(maske.shape, 1e5, np.float32)
    return ndimage.distance_transform_edt(~maske, sampling=(KM, KM * math.cos(math.radians(breite_mitte)))).astype(np.float32)


def schneegrenze(d_kueste):
    """Eiszeitliche Schneegrenze (m): nach Breite, im trockenen Landesinneren höher (Sibirien blieb eisfrei)."""
    A = np.abs(LATG)
    ela = np.interp(A, [0, 15, 25, 32, 40, 47, 55, 65, 75, 90], [4000, 4100, 4300, 3800, 2400, 1500, 900, 450, 150, 0])
    ela = ela + np.where(A > 35, np.clip((d_kueste - 250.0) / 900.0, 0, 1) * 1900, 0)
    ela = np.where(box(76, 104, 29, 39, True), 5600, ela)           # trockenes Tibet: kein geschlossener Eisschild
    ela = np.where(box(-72, -64, -25, -14), 5100, ela)              # Altiplano
    ela = np.where(box(155, -138, 56, 72, True), np.maximum(ela, 1250), ela)   # Beringia: zu trocken für Eis, nur Talgletscher in der Brooks Range
    ela = np.where(box(-82, -66, -32, -3), np.maximum(ela, 4600), ela)   # trockene Westanden
    return ela


def zonen_rechnen(hoehe, land, eis, d_eis, d_kueste):
    A = np.abs(LATV)                                                # Breitengürtel mit natürlichen Rändern
    z = np.full(hoehe.shape, STEPPE, np.uint8)
    z[A < 40] = STEPPE; z[A < 32] = WUESTE; z[A < 18] = SAVANNE; z[A < 7] = REGEN
    z[A >= 63] = TUNDRA
    def setze(code, m): z[m] = code
    # --- Nordhalbkugel, außertropisch
    setze(WALD, box(-98, -75, 25, 34)); setze(WALD, box(105, 123, 20, 32)); setze(WALD, box(129, 142, 30, 36))
    setze(TAIGA, box(-100, -70, 33, 47)); setze(TAIGA, box(136, 146, 36, 46)); setze(TAIGA, box(124, 136, 38, 49)); setze(TAIGA, box(128, 143, 45, 55))
    setze(STEPPE, box(-12, 45, 36, 62))                                            # Europa: Steppe und Steppentundra
    for b in [(-10, -6, 41, 44.5), (14, 18.5, 37, 41), (19, 24, 37, 41), (36, 42, 40, 43.5)]: setze(WALD, box(*b))   # Rückzugswälder
    setze(WUESTE, box(52, 63, 37, 46)); setze(WUESTE, box(75, 91, 36, 42)); setze(WUESTE, box(90, 112, 38, 46))
    setze(HALB, box(44, 62, 26, 37)); setze(HALB, box(62, 72, 25, 36)); setze(STEPPE, box(100, 120, 33, 42))
    setze(STEPPE, box(160, -140, 55, 72))                                          # Beringia
    setze(STEPPE, box(-110, -98, 33, 48)); setze(STEPPE, box(-121, -110, 36, 46)); setze(HALB, box(-118, -103, 23, 34))
    setze(STEPPE, box(-106, -97, 16, 25)); setze(HALB, box(-117, -108, 22, 30)); setze(HALB, box(-84.5, -79, 24, 30.5))
    setze(TROCKEN, box(-95, -60, 7, 22))                                           # Mittelamerika, Karibik
    # --- Afrika, Arabien
    setze(STEPPE, box(-10, 12, 29, 38)); setze(WUESTE, box(-18, 35, 14, 30)); setze(WUESTE, box(34, 60, 12, 32))
    setze(SAVANNE, box(-18, 42, 10, 14)); setze(SAVANNE, box(-18, 42, 5, 10)); setze(HALB, box(40, 52, 2, 12))
    setze(TROCKEN, box(-18, 32, -8, 5))
    for b in [(12, 28, -3, 3), (8, 14, -3, 6), (-12, -6, 5, 8.5)]: setze(REGEN, box(*b))
    setze(SAVANNE, box(29, 42, -12, 5)); setze(SAVANNE, box(11, 36, -20, -8)); setze(WUESTE, box(17, 28, -28, -17))
    setze(WUESTE, box(11, 16.5, -29, -14)); setze(HALB, box(16, 27, -34, -28)); setze(WALD, box(17, 24, -35, -32)); setze(WALD, box(26, 33.5, -34, -24))
    setze(SAVANNE, box(43, 47.5, -26, -12)); setze(REGEN, box(47.5, 51, -25, -12)); setze(HALB, box(43, 47, -26, -23))
    # --- Südamerika
    setze(TROCKEN, box(-55, -34, -10, 0)); setze(HALB, box(-45, -34, -16, -2)); setze(SAVANNE, box(-60, -43, -24, -10))
    setze(SAVANNE, box(-73, -60, 3, 11)); setze(REGEN, box(-80, -76, -2, 8)); setze(SAVANNE, box(-65, -57, -27, -18))
    setze(STEPPE, box(-66, -56, -39, -29)); setze(HALB, box(-70, -64, -40, -28)); setze(STEPPE, box(-72, -62, -56, -39))
    setze(WALD, box(-74, -70, -38, -30)); setze(WALD, box(-50, -39, -30, -12) & (d_kueste < 300))
    setze(WUESTE, box(-82, -69, -30, -4) & (d_kueste < 200)); setze(WUESTE, box(-71, -67, -28, -18))
    # --- Süd- und Südostasien, Australien, Neuseeland
    setze(SAVANNE, box(68, 92, 8, 28)); setze(WUESTE, box(68, 76, 23, 30)); setze(TROCKEN, box(73, 77, 8, 16) & (d_kueste < 120))
    setze(TROCKEN, box(88, 98, 18, 28)); setze(TROCKEN, box(97, 110, 8, 23)); setze(REGEN, box(95, 121, -9, 7))
    setze(SAVANNE, box(102, 112, -5, 3)); setze(TROCKEN, box(117, 127, 5, 19)); setze(REGEN, box(130, 152, -11, 0))
    setze(HALB, box(112, 155, -45, -10)); setze(WUESTE, box(118, 145, -32, -19)); setze(SAVANNE, box(120, 150, -19, -10))
    setze(WALD, box(140, 154, -39, -28) & (d_kueste < 300)); setze(WALD, box(114, 120, -36, -31)); setze(STEPPE, box(142, 150, -44, -38))
    setze(WALD, box(166, 179, -39, -34)); setze(STEPPE, box(166, 179, -48, -39))
    z[(LATG < -48) & land] = TUNDRA
    z[(LATG > 76) & land] = KIES
    # --- am Eis: Kies (Sander, Moränen), Tundra
    A = np.abs(LATG)
    nah = land & ~eis
    z[nah & (d_eis < 260) & np.isin(z, [STEPPE, TAIGA, WALD]) & (A > 38)] = TUNDRA
    z[nah & (d_eis < 70)] = KIES
    # --- Höhe: Schneegrenze, Waldgrenze, Hochland
    ela = schneegrenze(d_kueste)
    fels = np.maximum(ela - 700, 900)
    alpin = (hoehe >= np.maximum(ela - 1500, 500)) & (hoehe < fels)
    z[alpin & (A > 30)] = TUNDRA
    z[alpin & (A <= 30) & np.isin(z, [REGEN, TROCKEN, SAVANNE, WALD])] = STEPPE
    z[hoehe >= fels] = GEBIRGE
    # schroffes Hochgebirge auch unter der Felsgrenze: starke Höhenunterschiede auf engem Raum (Himalaya, Anden, Alpen)
    relief = ndimage.maximum_filter(hoehe, size=5, mode="wrap") - ndimage.minimum_filter(hoehe, size=5, mode="wrap")
    z[(relief > 1800) & (hoehe > 1400)] = GEBIRGE
    z[(relief > 2600) & (hoehe > 900)] = GEBIRGE
    berg_eis = (hoehe >= ela) & (hoehe >= 300)
    return z, berg_eis


def eisschilde(hoehe):
    """Maske und Eisoberfläche (m). Grönland, Antarktis, Island bis an den Schelf."""
    nord = im_polygon(NORDAMERIKA) | im_polygon(EURASIEN)
    klein = im_polygon(ALPEN) | im_polygon(PATAGONIEN)
    schelf = (im_polygon(GROENLAND) & (hoehe > -500)) | (im_polygon(ISLAND) & (hoehe > -350))
    sued = (LATG < -60) & (hoehe > -700)
    sued = ndimage.binary_opening(sued, iterations=1) | ((LATG < -63) & (hoehe > -1200))
    oberflaeche = np.full(hoehe.shape, np.nan, np.float32)
    for maske, breite in [(nord, 58), (klein, 46), (schelf, 72), (sued, 76)]:
        d = abstand_km(~maske, breite) * 1000.0                    # Abstand zum Rand in m
        dicke = np.sqrt(13.3 * d)
        grund = np.maximum(hoehe, MEER)
        flaeche = np.where(maske, np.maximum(grund + 0.25 * dicke, dicke * 0.9 + np.minimum(grund, 0) * 0.3), np.nan)
        flaeche = np.where(maske, np.maximum(flaeche, grund + 120), np.nan)
        oberflaeche = np.where(maske, flaeche, oberflaeche)
    maske = ~np.isnan(oberflaeche)
    return maske, np.where(maske, oberflaeche, hoehe)


def beschrifte_rund(maske):
    """Zusammenhängende Gebiete, mit Verbindung über die Datumsgrenze."""
    lab, n = ndimage.label(maske)
    rechts, links = lab[:, -1], lab[:, 0]
    eltern = list(range(n + 1))
    def wurzel(a):
        while eltern[a] != a: eltern[a] = eltern[eltern[a]]; a = eltern[a]
        return a
    for a, b in zip(rechts, links):
        if a and b: eltern[wurzel(a)] = wurzel(b)
    abb = np.array([wurzel(i) for i in range(n + 1)])
    return abb[lab]


def zelle(lon, lat):
    return int((90 - lat) / 0.25), int((lon + 180) / 0.25) % W


def wasser_und_seen(hoehe, eis):
    unter = (hoehe < MEER) & ~eis
    lab = beschrifte_rund(unter)
    welt = set()
    for lon, lat in [(-150, 0), (-30, -30), (80, -30), (0, -60)] + [(lo, la) for _, lo, la in MEERE]:
        i, j = zelle(lon, lat); welt.add(lab[i, j])
    welt.discard(0)
    meer = np.isin(lab, list(welt))
    see = np.zeros_like(meer); spiegel = np.full(hoehe.shape, np.nan, np.float32); namen = []
    for name, lon, lat, lvl, rad in SEEN:
        tief = (hoehe < lvl) & ~meer & ~eis & (np.abs(LATG - lat) < rad) & (np.abs(((LONG - lon + 180) % 360) - 180) < rad / max(0.3, math.cos(math.radians(lat))))
        l2, _ = ndimage.label(tief); i, j = zelle(lon, lat)
        if l2[i, j] == 0:   # Startpunkt knapp daneben: tiefste Zelle im Umkreis
            ii, jj = np.unravel_index(np.argmin(np.where(tief, hoehe, 1e9)), hoehe.shape); i, j = ii, jj
        if l2[i, j] == 0: print("Warnung: See ohne Becken:", name); continue
        m = l2 == l2[i, j]
        see |= m; spiegel[m] = lvl; namen.append({"name": name, "laenge": lon, "breite": lat, "spiegel": lvl, "zellen": int(m.sum())})
    return meer, see, spiegel, namen


def meereis(meer):
    e = np.zeros(meer.shape, np.uint8)
    lat, lon = LATV, LONV                                           # Eisränder ohne gerade Linien
    winter = np.zeros(meer.shape, bool)
    kante = np.interp(lon, [-80, -60, -40, -20, 0, 20, 40], [44, 43, 46, 50, 56, 66, 70])   # Nordatlantik, Winter
    winter |= box(-80, 40, 0, 90) & (lat > kante)
    winter |= box(135, -150, 50, 90) | box(128, 145, 42, 52)        # Beringmeer, Ochotsk, Japanisches Meer
    winter |= lat > 60
    winter |= lat < -47
    immer = (lat > 77) | (box(-180, 180, 70, 90) & ~box(-25, 25, 60, 79)) | box(-82, -52, 66, 80) | (lat < -63)
    e[meer & winter] = 1; e[meer & immer] = 2
    return e


def fluesse(hoehe, meer, see, spiegel, zone, eis):
    """Priority-Flood von Meer und abflusslosen Seen aus; Abfluss gewichtet mit Zone und Zellfläche."""
    land = ~meer
    z = np.where(see, spiegel, hoehe).astype(np.float64)
    senke_seen = [n for n in SEEN if n[0] in ("Kaspisches Meer", "Lake Bonneville", "Lake Lahontan", "Titicacasee", "Neuer Euxinischer See (Schwarzes Meer)")]
    ziel = np.zeros(meer.shape, bool)
    for name, lon, lat, lvl, rad in senke_seen:
        i, j = zelle(lon, lat); ziel |= see & (np.abs(spiegel - lvl) < 1) & (np.abs(LATG - lat) < rad + 3)
    n = H * W
    fertig = np.zeros(n, bool); unten = np.full(n, -1, np.int64); reihe = []
    zf = z.ravel(); landf = land.ravel(); zielf = ziel.ravel()
    heap = []
    # Start: Landzellen am Meer und Seezellen der Senken
    rand = land & ndimage.binary_dilation(meer, structure=np.ones((3, 3)))
    for idx in np.flatnonzero((rand | ziel).ravel()):
        heapq.heappush(heap, (zf[idx], int(idx))); fertig[idx] = True
    nach = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)]
    while heap:
        hz, idx = heapq.heappop(heap); reihe.append(idx)
        i, j = divmod(idx, W)
        for di, dj in nach:
            ii = i + di
            if ii < 0 or ii >= H: continue
            k = ii * W + (j + dj) % W
            if fertig[k] or not landf[k]: continue
            fertig[k] = True; unten[k] = idx
            zf[k] = max(zf[k], hz + 1e-3)
            heapq.heappush(heap, (zf[k], k))
    flaeche = np.cos(np.radians(LATG)).ravel()
    gew = np.vectorize(lambda c: ABFLUSS.get(int(c), 0.0))(zone.ravel()) * flaeche
    menge = gew.copy()
    for idx in reversed(reihe):
        u = unten[idx]
        if u >= 0: menge[u] += menge[idx]
    return menge.reshape(H, W), unten.reshape(H, W)


def flusslaeufe(menge, unten, meer, eis, see, schwelle=900.0):
    fluss = (menge >= schwelle) & ~meer & ~eis & ~see
    zufluss = np.zeros(fluss.shape, np.int32)
    for idx in np.flatnonzero(fluss.ravel()):
        u = unten.ravel()[idx]
        if u >= 0 and fluss.ravel()[u]: zufluss.ravel()[u] += 1
    laeufe = []
    besucht = np.zeros(fluss.size, bool)
    starts = [idx for idx in np.flatnonzero(fluss.ravel()) if zufluss.ravel()[idx] == 0]
    def punkt(idx):
        i, j = divmod(int(idx), W); return [round(float(LON[j]), 3), round(float(LAT[i]), 3)]
    for s in starts:
        kette = [s]; idx = s
        while True:
            u = unten.ravel()[idx]
            if u < 0: break
            kette.append(u)
            if besucht[u] or not fluss.ravel()[u]: break
            besucht[u] = True; idx = u
        if len(kette) >= 3:
            laeufe.append({"p": [punkt(k) for k in kette], "q": [round(float(menge.ravel()[k]), 1) for k in kette]})
    return laeufe


# ---------------------------------------------------------------- Natural Earth: Seen und Flüsse
NE_QUELLE = "https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/"


def ne(name):
    """Natural Earth 1:10 Mio. (gemeinfrei); fehlt die Datei, wird sie geladen."""
    pfad = os.path.join(HIER, name + ".geojson")
    if not os.path.exists(pfad):
        print("lade", NE_QUELLE + name + ".geojson"); urllib.request.urlretrieve(NE_QUELLE + name + ".geojson", pfad)
    return json.load(open(pfad))["features"]


def ringe(geo):
    """Außenringe eines Polygon/MultiPolygon (Inseln im See bleiben unberücksichtigt)."""
    if geo["type"] == "Polygon": return [geo["coordinates"][0]]
    if geo["type"] == "MultiPolygon": return [p[0] for p in geo["coordinates"]]
    return []


def linien(geo):
    if geo["type"] == "LineString": return [geo["coordinates"]]
    if geo["type"] == "MultiLineString": return geo["coordinates"]
    return []


def vereinfache(pkte, tol):
    """Douglas-Peucker in Grad."""
    if len(pkte) < 3: return pkte
    a = np.array(pkte, float)
    if len(a) > 3 and np.allclose(a[0], a[-1]):     # geschlossener Ring: am entferntesten Punkt teilen
        k = int(np.argmax(np.hypot(*(a - a[0]).T)))
        return vereinfache(pkte[:k + 1], tol)[:-1] + vereinfache(pkte[k:], tol)
    def dp(i, j):
        if j <= i + 1: return [i]
        p, q = a[i], a[j]; d = q - p; n = math.hypot(*d) or 1e-12
        r_ = a[i + 1:j] - p; abst = np.abs(d[0] * r_[:, 1] - d[1] * r_[:, 0]) / n
        k = int(np.argmax(abst))
        if abst[k] > tol: m = i + 1 + k; return dp(i, m) + dp(m, j)
        return [i]
    return [list(a[k]) for k in dp(0, len(a) - 1)] + [list(a[-1])]


def zellen_im_ring(ring):
    r = np.array(ring, float); lo0, la0 = r.min(0); lo1, la1 = r.max(0)
    i0, i1 = max(0, int((90 - la1) / 0.25)), min(H - 1, int((90 - la0) / 0.25))
    j0, j1 = max(0, int((lo0 + 180) / 0.25)), min(W - 1, int((lo1 + 180) / 0.25))
    x, y = LONG[i0:i1 + 1, j0:j1 + 1], LATG[i0:i1 + 1, j0:j1 + 1]
    drin = np.zeros(x.shape, bool)
    for k in range(len(r) - 1):
        (x1, y1), (x2, y2) = r[k], r[k + 1]
        if y1 == y2: continue
        drin ^= ((y1 > y) != (y2 > y)) & (x < (x2 - x1) * (y - y1) / (y2 - y1) + x1)
    m = np.zeros((H, W), bool); m[i0:i1 + 1, j0:j1 + 1] = drin
    if not m.any():   # kleiner als eine Zelle: die Zelle der Mitte
        ci, cj = zelle(float(r[:, 0].mean()), float(r[:, 1].mean())); m[ci, cj] = True
    return m


def ohrschnitt(ring):
    """Dreiecke eines einfachen Polygons (Ohrenschneiden)."""
    p = [tuple(q) for q in ring]
    if p[0] == p[-1]: p = p[:-1]
    if len(p) < 3: return []
    flaeche = sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))
    if flaeche < 0: p.reverse()
    idx = list(range(len(p))); tris = []
    def links(a, b, c): return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    def drin(pt, a, b, c): return links(a, b, pt) >= 0 and links(b, c, pt) >= 0 and links(c, a, pt) >= 0
    schutz = 0
    while len(idx) > 3 and schutz < 20000:
        schutz += 1; n = len(idx); gefunden = False
        for k in range(n):
            ia, ib, ic = idx[k - 1], idx[k], idx[(k + 1) % n]; a, b, c = p[ia], p[ib], p[ic]
            if links(a, b, c) <= 1e-12: continue
            if any(drin(p[m], a, b, c) for m in idx if m not in (ia, ib, ic)): continue
            tris.append((a, b, c)); idx.pop(k); gefunden = True; break
        if not gefunden: idx.pop(0)   # entartet: Punkt verwerfen
    if len(idx) == 3: tris.append(tuple(p[m] for m in idx))
    return tris


def teile(tri, maxkante=0.6):
    a, b, c = tri
    kanten = [math.dist(a, b), math.dist(b, c), math.dist(c, a)]
    if max(kanten) <= maxkante: return [tri]
    ab = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); bc = ((b[0] + c[0]) / 2, (b[1] + c[1]) / 2); ca = ((c[0] + a[0]) / 2, (c[1] + a[1]) / 2)
    out = []
    for t in [(a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)]: out += teile(t, maxkante)
    return out


def ne_seen(roh, eis, meer):
    """Seen aus Natural Earth: Raster (Zellmaske, Spiegel) und Dreiecke für den Erdball."""
    maske = np.zeros((H, W), bool); spiegel = np.full((H, W), np.nan, np.float32); liste = []
    quellen = [(f, False) for f in ne("ne_10m_lakes")] + [(f, True) for f in ne("ne_10m_lakes_pluvial")]
    for f, pluvial in quellen:
        pr = f["properties"]; name = pr.get("name") or ("Eiszeitsee" if pluvial else "See")
        if not pluvial and (pr.get("featurecla") == "Reservoir" or name in TROCKEN_SEEN): continue
        if not pluvial and pr.get("featurecla") == "Alkaline Lake" and ringe(f["geometry"]) and ringe(f["geometry"])[0][0][1] < 35: continue   # Salzpfannen
        for ring in ringe(f["geometry"]):
            m = zellen_im_ring(ring)
            if (m & (eis | meer)).sum() * 2 >= m.sum(): continue        # unter dem Eis oder im Meer
            m &= ~eis & ~meer
            werte = roh[m]
            lvl = float(np.percentile(werte, 85 if pluvial else 30)) if werte.size else 0.0
            maske |= m; spiegel[m] = lvl
            r = vereinfache(ring, 0.02)
            tris = []
            for t in ohrschnitt(r):
                for u in teile(t): tris += [round(v, 4) for pt in u for v in pt]
            if tris: liste.append({"name": name, "spiegel": round(lvl, 1), "pluvial": pluvial, "d": tris})
    return maske, spiegel, liste


def ne_fluesse(roh, meer, eis, see, unten, hoehe):
    kueste = ndimage.binary_dilation(roh < 0, iterations=3) & ~meer & ~eis   # heutiger Küstensaum auf trockenem Schelf
    """Flüsse aus Natural Earth, ohne die Teile unter dem Eis, auf dem Schelf bis zum Meer verlängert."""
    laeufe = []
    untenf = unten.ravel(); meerf = meer.ravel()
    def zf(lon, lat): i, j = zelle(lon, lat); return i * W + j
    for f in ne("ne_10m_rivers_lake_centerlines"):
        pr = f["properties"]
        if pr.get("featurecla") != "River" or pr.get("scalerank") is None or pr["scalerank"] > 7: continue
        rang = int(pr["scalerank"])
        for linie in linien(f["geometry"]):
            stueck = []
            for lon, lat in linie:
                k = zf(lon, lat)
                if eis.ravel()[k] or meerf[k]:
                    if len(stueck) >= 2: laeufe.append({"p": stueck, "rang": rang, "eis": bool(eis.ravel()[k])})
                    stueck = []; continue
                stueck.append([lon, lat])
            if len(stueck) >= 2: laeufe.append({"p": stueck, "rang": rang, "eis": False})
    # Verlängern: das tiefere Ende folgt der Fließrichtung bis ins eiszeitliche Meer
    for l in laeufe:
        p = l["p"]
        if roh[zelle(*p[0])] < roh[zelle(*p[-1])]: p.reverse()
        k = zf(*p[-1]); weg = []
        if kueste.ravel()[k]:                       # nur von der heutigen Mündung aus über den Schelf
            for _ in range(400):
                u = untenf[k]
                if u < 0 or meerf[u] or eis.ravel()[u]: break
                i, j = divmod(int(u), W); weg.append([float(LON[j]), float(LAT[i])]); k = u
        if weg:
            l["p"] = p + weg; l["schelf"] = len(weg)
        l.pop("eis", None)
        l["p"] = [[round(a, 3), round(b, 3)] for a, b in vereinfache(l["p"], 0.03)]
        l.setdefault("schelf", 0)
    return laeufe


FARBE_KARTE = {MEERZ: (40, 90, 150), SEE: (70, 140, 200), EIS: (240, 246, 252), KIES: (170, 160, 145), TUNDRA: (150, 150, 100),
    STEPPE: (205, 190, 115), TAIGA: (60, 105, 60), WALD: (110, 160, 75), SAVANNE: (215, 190, 100), HALB: (175, 130, 80),
    WUESTE: (235, 210, 150), REGEN: (30, 100, 45), GEBIRGE: (140, 140, 145), TROCKEN: (130, 165, 70)}


def main():
    os.makedirs(AUS, exist_ok=True); os.makedirs(DOCS, exist_ok=True)
    roh = lade()
    eis, hoehe = eisschilde(roh)
    meer, see, spiegel, seen = wasser_und_seen(roh, eis)
    ne_maske, ne_spiegel, seen_dreiecke = ne_seen(roh, eis, meer)
    see = see | ne_maske; spiegel = np.where(ne_maske & np.isnan(spiegel), ne_spiegel, spiegel)
    land = ~meer & ~see
    d_eis = abstand_km(eis, 55)
    d_kueste = abstand_km(meer, 30)
    zone, berg_eis = zonen_rechnen(roh, land, eis, d_eis, d_kueste)
    eis_alle = eis | (berg_eis & land)
    zone[eis_alle] = EIS; zone[see] = SEE; zone[meer] = MEERZ
    hoehe = np.where(berg_eis & ~eis & land, roh + 150, hoehe)       # Gletscher: dünne Eisdecke
    hoehe = np.where(see, spiegel, hoehe)
    me = meereis(meer)
    menge, unten = fluesse(hoehe, meer, see, spiegel, zone, eis_alle)
    laeufe = ne_fluesse(roh, meer, eis_alle, see, unten, hoehe)
    json.dump({"seen": seen_dreiecke}, open(os.path.join(AUS, "Erde_Eiszeit_Seen.json"), "w"), separators=(",", ":"), ensure_ascii=False)
    json.dump({"namen": [{"art": a, "name": n, "laenge": lo, "breite": la} for a, n, lo, la in NAMEN],
               "menschen": [{"name": n, "laenge": lo, "breite": la, "alter": al, "fund": f} for n, lo, la, al, f in MENSCHEN],
               "spaeter": [{"name": n, "laenge": lo, "breite": la, "alter": al, "fund": f} for n, lo, la, al, f in SPAETER]},
              open(os.path.join(AUS, "Erde_Eiszeit_Namen.json"), "w"), ensure_ascii=False, indent=0)

    roh_bytes = np.clip(np.round(hoehe), -32000, 32000).astype("<i2").tobytes() + zone.astype(np.uint8).tobytes() + me.tobytes()
    with gzip.open(os.path.join(AUS, "Erde_Eiszeit.bytes"), "wb", compresslevel=9) as f: f.write(roh_bytes)
    # flache Zahlenreihen [Länge, Breite, Länge, Breite …], damit Unitys JsonUtility sie lesen kann
    flach = [{"rang": l["rang"], "schelf": l.get("schelf", 0), "p": [v for q in l["p"] for v in q]} for l in laeufe]
    json.dump({"fluesse": flach}, open(os.path.join(AUS, "Erde_Eiszeit_Fluesse.json"), "w"), separators=(",", ":"), ensure_ascii=False)
    flaeche = np.cos(np.radians(LATG))
    anteil = {name: round(float(flaeche[(zone == c) & ~meer].sum() / flaeche[~meer].sum()) * 100, 1) for c, name, _, _ in ZONEN if c > 0}
    meta = {"zeit": "21 000 Jahre vor heute (Letztes Glaziales Maximum)", "meeresspiegel": MEER, "breite": W, "hoehe": H, "zelle_grad": 0.25,
            "zonen": [{"code": c, "name": n, "platte": p, "warm": w} for c, n, p, w in ZONEN], "seen": seen,
            "landanteil_prozent": round(float(flaeche[~meer].sum() / flaeche.sum()) * 100, 1), "zonenanteil_prozent": anteil,
            "fluesse": len(laeufe), "seen_dreiecke": len(seen_dreiecke),
            "quelle": "NOAA ETOPO5 (5'), Natural Earth 1:10 Mio. (Seen, eiszeitliche Seen, Flüsse), Umrisse und Regeln siehe erde_eiszeit.py"}
    json.dump(meta, open(os.path.join(AUS, "Erde_Eiszeit.json"), "w"), ensure_ascii=False, indent=1)
    # Karte
    from PIL import Image
    rgb = np.zeros((H, W, 3), np.uint8)
    for c, f in FARBE_KARTE.items(): rgb[zone == c] = f
    tief = meer & (roh < -1000); rgb[tief] = (25, 65, 120)
    rgb[(me == 2)] = (215, 228, 240); rgb[(me == 1)] = (150, 185, 215)
    schatten = np.clip(np.gradient(hoehe, axis=1) * 0.02, -40, 40)
    rgb = np.clip(rgb.astype(np.float32) + np.where(land, schatten, 0)[..., None], 0, 255).astype(np.uint8)
    from PIL import ImageDraw
    gross = Image.fromarray(rgb).resize((W * 2, H * 2), Image.NEAREST); d = ImageDraw.Draw(gross)
    xy = lambda lon, lat: ((lon + 180) / 0.125, (90 - lat) / 0.125)
    for l in laeufe:
        pts = [xy(*q) for q in l["p"]]
        for a, b in zip(pts, pts[1:]):
            if abs(a[0] - b[0]) < W: d.line([a, b], fill=(30, 90, 190), width=max(1, 4 - l["rang"] // 2))
    for s_ in seen_dreiecke:
        t = s_["d"]
        for k in range(0, len(t), 6): d.polygon([xy(t[k], t[k + 1]), xy(t[k + 2], t[k + 3]), xy(t[k + 4], t[k + 5])], fill=(60, 130, 205))
    gross.save(os.path.join(DOCS, "Erde_Eiszeit_Karte.jpg"), quality=90)
    print("Land %.1f %%, Flüsse %d, Seen %d" % (meta["landanteil_prozent"], len(laeufe), len(seen)))
    print(json.dumps(anteil, ensure_ascii=False))


if __name__ == "__main__":
    main()
