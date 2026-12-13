# Objekte (Modellfamilien)

Alle Weltobjekte der Unity-Szenen sind Low-Poly-FBX-Modelle, die Blender-Skripte in `unity/Tools/Blender/` aus Code erzeugen (siehe [[Werkzeuge]]). Grundsätze (`unity/Docs/Modelle/README.md`): nur Farben, keine Texturen; Flat Shading; Ursprung am Fuß, +Y oben, Vorderseite −Z; Farben als sRGB auch in `<Modell>.farben.json`. Modelle mit Jahreszeiten liegen als vier Dateien `<Name>_{Fruehling,Sommer,Herbst,Winter}` vor; in der Sammel-Testszene schaltet `Jahresverlauf.cs` zwischen ihnen um ([[Wetter-und-Zeit]]).

**Rolle in der Testszene** meint die Unity-Sammel-Testszene (`SammeltestSzene.cs`); „nur Schauszene“ heißt, das Modell existiert, steht aber nicht auf der Insel. Menschen und Tiere haben eigene Seiten: [[Menschen]], [[Tiere]].

## Bäume (`Assets/Landschaft/Baeume/`, vier Jahreszeiten)

![Nadelbaum](../Modelle/Nadelbaum_01_Jahreszeiten.png)
![Laubbaum](../Modelle/Laubbaum_01_Jahreszeiten.png)
![Mammutbaum](../Modelle/Mammutbaum_01_Jahreszeiten.png)

| Name | Datei | Maße | Jahreszeiten | Rolle in der Testszene |
|---|---|---|---|---|
| Nadelbaum_01 | `Nadelbaum_01_<Jz>.fbx`, Skript `nadelbaum.py` | Höhe 2,68, Ø 1,29, Stamm Ø 0,17 | nur Farben: Zone `Nadeln_Spitze` Frühling hellgrün, Herbst olive, Winter Schnee; `*_Oben` im Winter weiß | Wald im Norden und Osten (40 + 22), 3 einzeln auf der Wiese; Ziel des Holzsammlers; Hindernis `Width · 0,11`; wiegt sich im Wind |
| Nadelbaum_02 / _03 | `--seed 2` / `--seed 3` | 2,48 breit bzw. 2,73 schlank | wie _01 | `Modell("Baeume", "Nadelbaum")` wählt zufällig unter allen Nadelbaum_* |
| Laubbaum_01 | `Laubbaum_01_<Jz>.fbx`, Skript `laubbaum.py` | Höhe 2,44, Krone Ø 1,77; Winter kahl 1,71 | Frühling Blüten (rosa Facetten), Sommer grün, Herbst orange/gold/rot; Winter eigenes Mesh ohne Krone mit Schneehauben | Wald (26 + 16), 5 einzeln; Startziele für Nüsse sind die 5 lagernächsten Laubbäume, danach jeder Laubbaum in Tagesreichweite (Selbstwahl) |
| Laubbaum_02 / _03 | Seeds 2, 3 | andere Astverteilung | wie _01 | wie _01 |
| Mammutbaum_01 | `Mammutbaum_01_<Jz>.fbx`, Skript `mammutbaum.py` | Höhe 5,40, Krone Ø 2,44, Stamm Ø 0,80 | nur Farben; Polsterkuppen und Spitze als `Nadeln_Spitze` | 2 Stück auf dem Nordosthügel bei (15, 15) und (18, 10) |

### Baumvorlagen für Meshy (13.12.2026)

Die Bäume sollen wie die Zelte aus Meshy neu entstehen, low-poly, je in vier Jahreszeiten: drei Laubbäume (Eiche, Buche, Birke), drei Nadelbäume (Fichte, Waldkiefer, Weißtanne) und ein Mammutbaum. Je Baum eine Ansichtstafel (2 × 2: vorn, links, hinten, rechts), für die Laubbäume dazu eine Wintertafel, die aus dem Sommerbild bearbeitet ist (gleicher Stamm, gleiche Äste, kahl mit etwas Schnee), damit Sommer- und Wintermodell zusammenpassen. Frühling und Herbst entstehen später in Blender durch Umfärben des Laubs, die Nadelbäume bekommen im Winter Schnee auf die Flächen nach oben. Dateien `unity/Docs/Modelle/Vorlagen/Baeume/<Baum>.jpg`, Erzeugungs-IDs in `unity/Tools/Meshy/baeume/vorlagen/generationen.json`. Kosten bei ElevenLabs: 7 Sommerbilder × 190 und 3 Winterbilder (Bearbeitung mit Vorlage) × 433 = 2.629 Credits. Freigegeben am 13.12.2026.

![Baumvorlagen: Eiche, Buche, Birke im Sommer und Winter; Fichte, Kiefer, Tanne; Mammutbaum](../Modelle/Vorlagen/Baeume/uebersicht_baeume.jpg)

### Bäume aus Meshy (`Assets/Landschaft/Baeume_Meshy/`, vier Jahreszeiten)

Aus der Vorderansicht jeder Tafel (`Tools/Meshy/baeume/vorlagen/<Baum>_vorn.png`, 1024² auf Cremegrund) baut Meshy „Image to 3D“ das Modell: meshy-t2, Smart-Topology, 3 000 Flächen, ohne Textur, je 5 Credits. Bisher fertig: **Eiche** und **Fichte** (10 Credits, danach war das Guthaben beim Meshy-Zugang leer). Auftrags-IDs in `Tools/Meshy/baeume/vorlagen/meshy_aufgaben.json`, GLB in `Tools/Meshy/baeume/modelle/`. Es fehlen noch Buche, Birke, Kiefer, Tanne, Mammutbaum und die drei kahlen Wintermodelle (8 Aufträge, 40 Credits).

`Tools/Blender/meshy_baeume.py` macht daraus Spielmodelle mit **denselben Namen** wie die Low-Poly-Bäume aus `Assets/Landschaft/Baeume/` (Laubbaum_01 = Eiche, _02 Buche, _03 Birke; Nadelbaum_01 = Fichte, _02 Kiefer, _03 Tanne; Mammutbaum_01). Beide Sätze bleiben erhalten, damit das Spiel zwischen ihnen umschalten kann.

1. **Ausrichten:** Normalen nach außen (Meshy liefert sie teils nach innen, dann wählte die Färbung die falsche Ansicht), Bodenplatte und kleine lose Teile am Boden weg, Stammfuß auf den Nullpunkt, Höhe 2,5 (Eiche) bis 5,4 (Mammutbaum).
2. **Färben** wie die Zelte, aber: verdeckte Flächen im Inneren der Krone nehmen die beste Ansicht leicht abgedunkelt (statt schwarz), Proben auf dem Bildhintergrund zählen nicht, die Bildbreite wird oberhalb des Bodenschattens gemessen. **Laub und Holz** werden nach dem Farbton getrennt (Grün: Farbton 0,13–0,50, Sättigung über 0,12) und getrennt auf 6 und 4 Töne verdichtet, sonst mischt sich dunkles Grün mit Rinde zu Grau. Laub wird etwas kräftiger. Helles Grau ganz unten (mitgefärbter Bodenschatten) nimmt den Rindenton.
3. **Jahreszeiten:** Laubbaum: Frühling hell gelbgrün mit wenigen weiß-rosa Blüten, Sommer ein helles, kräftiges Grün (Farbton zum reinen Grün verschoben, Sättigung mindestens 0,62, Helligkeit × 1,45; die Vorlage war zu oliv und dunkel), Herbst je Laubbüschel (Raster 0,35) rot, orange oder gold, Winter das kahle Modell aus der Wintertafel. Bis es da ist, wird das Laub gelöscht und nur behalten, was am Stamm hängt; weil Meshy die Äste im Inneren der Krone nicht baut, bleibt dann nur ein Stamm mit kurzen Aststümpfen. Helle graue Glanzflecken mitten im Laub, die die Projektion als Holz las, werden Laub, wenn mehr als die Hälfte der Nachbarflächen Laub ist. Nadelbaum und Mammutbaum: Nadeln ein kräftiges, kühles Grün (`nadelgruen`: Farbton zu 0,37, Sättigung mindestens 0,5; die Vorlage wirkte im Spiellicht grau-silbern), Frühling hellere Triebe oben, Herbst etwas oliv, Winter Schnee auf allen Flächen nach oben.

![Meshy-Eiche und -Fichte in Frühling, Sommer, Herbst, Winter](../Modelle/Baeume_Meshy_Jahreszeiten.jpg)

### Modellstil umschalten: Low-Poly oder Meshy (seit 13.12.2026)

Im [[Oberflaeche|Einstellungsfenster]] wählt die Zeile **„Modelle“** zwischen **Low-Poly** und **Meshy** (Vorgabe Meshy). Der Wechsel gilt sofort für alle umschaltbaren Objekte und bleibt gespeichert (PlayerPrefs `Staemme.Modelle` = `Meshy` oder `LowPoly`).

- **Wie es gebaut ist:** Gibt es zu einem Modell eine Meshy-Fassung, legt der Szenenbau (`SammeltestSzene.Instanz` → `Paar`) unter das Objekt zwei Gruppen `LowPoly` und `Meshy`, jede mit ihren vier Jahreszeiten (beim Jahresverlauf angemeldet). Die Komponente `Modellstil` zeigt die Gruppe des geltenden Stils; Lage, Größe, Hindernis, Fällen und Wind hängen am Objekt selbst und gelten für beide.
- **Paare:** Bäume aus `Baeume/` und `Baeume_Meshy/` mit gleichem Namen (derzeit Laubbaum_01 = Eiche und Nadelbaum_01 = Fichte, 186 von 574 Bäumen der großen Welt); die drei Meshy-Zelte mit `Zelt_01` als Low-Poly-Gegenstück. Auf- und Abbaustufen der Zelte gibt es nur in der Meshy-Fassung.
- **Menschen und Tiere** (animierte Figuren, `SammeltestSzene.FigurStil`): Skelett, Animator und ClipSpieler der Meshy-Figur bleiben an der Wurzel, die Steckteile (Korb, Speer, Harpune) hängen an ihren Händen; ihr Netz ist die Gruppe Meshy. Die Low-Poly-Figur liegt als Kind `LowPoly` darunter, mit eigenem Animator und eigenen Clips, und spielt als `ClipSpieler.Begleiter` immer denselben Clip im selben Tempo. Paare: Menschen ↔ `Menschen_LowPoly/<Name>` (von `menschen.py --out …/Menschen_LowPoly` neu gebaut, alle 14 Figuren und Baby_01 für Baby_M/_W); Tiere `<Art>_M`/`<Art>_W` ↔ `Tiere/<Art>` aus `tiere.py`. Tiere ohne Meshy-Modell (Auerochse, Wisent, Höhlenlöwe, Mammutkalb …) sind in beiden Stilen Low-Poly.
- **Neue Paare:** ein Meshy-Modell mit gleichem Namen in `<Gruppe>_Meshy/` ablegen; für andere Gruppen als Bäume muss `Paar()` die Gruppe kennen.

![Dieselbe Waldstelle mit Low-Poly- und Meshy-Bäumen](../Modelle/Modellstil_Vergleich.jpg)

![Das Lager mit Low-Poly- und Meshy-Zelten, -Menschen und -Tieren (vorn Höhlenbär und Wildschwein)](../Modelle/Modellstil_Figuren.jpg)

## Pflanzen (`Assets/Landschaft/Pflanzen/`)

![Büsche](../Modelle/Busch_01_Jahreszeiten.png)
![Pilze](../Modelle/Pilze_Uebersicht.png)
![Gras und Kraut](../Modelle/Gras_Kraut_Jahreszeiten.png)
![Pflanzen 2](../Modelle/Pflanzen2_Jahreszeiten.png)

*Konzept:* ![Beeren](../Elemente/05-sammeln/01-beeren.png) ![Pilze](../Elemente/05-sammeln/02-pilze.png) ![Nüsse](../Elemente/05-sammeln/03-nuesse.png)

| Name | Datei | Maße | Jahreszeiten | Rolle in der Testszene |
|---|---|---|---|---|
| Busch_01 | `Busch_01_<Jz>.*`, Skript `busch.py` | Höhe 0,60, Ø 0,87 | Frühling Blüten, Sommer grün, Herbst orange-braun; Winter zweites Mesh (Zweige + Schnee) | 2 je Beerenfeld als Deko; Hindernis `Width · 0,42` |
| Beerenstrauch_01 (rot, Himbeere) | `Beerenstrauch_01_<Jz>.*` | Höhe 0,71, Ø 0,81, 18 Beeren | Sommer rote Beeren, Herbst Hagebutten, Winter 5 Hagebutten bleiben | 5 je Beerenfeld (3 Felder); **Ziele der zwei Beerensammlerinnen**: 2 Beeren je Gang |
| Beerenstrauch_02 (blau, Heidelbeere) | `Beerenstrauch_02_<Jz>.*` | Höhe 0,51, Ø 1,00, 22 Beeren | Sommer blaue Beeren, Herbst dunkelblau | wie _01 (zufällige Wahl) |

**Beerenvorrat (`Vorkommen.cs`):** jeder Strauch in der Testszene trägt 6–10 Beeren (`Max`). Ein Sammelgang nimmt die Ertragsmenge (2) sofort beim Pflücken; der Strauch zeigt nur noch so viele Beeren, wie übrig sind (die Dreiecke des Teilnetzes mit Material `Beere…` werden anteilig weggelassen, in allen vier Jahreszeiten-Varianten). Leere Sträucher werden von Sammlern übersprungen. In Sommer und Herbst wächst alle 40 s eine Beere nach, in Frühling und Winter nicht. Ins Lager kommt nur, was der Strauch hergab. Je Mesh entsteht genau eine Kopie, auch wenn mehrere Teilnetze Beeren tragen (Frühling: Blüten und Beeren); beim Abschalten kehrt das Originalnetz zurück. Die Strauchmodelle werden mit Read/Write importiert (`Editor/LesbareModelle.cs`), sonst ließe Unity die Dreiecke im Spiel nicht ändern (bis 13.12.2026 brach das Pflücken mit Fehlermeldungen ab; gefunden von den Simulationstests, siehe [[Tests]]).

**Baum fällen (`Faellung.cs`):** endet ein Gang „Baum fällen“, kippt der Baum in 1,8 s vom Fäller weg um den Fuß (bis 88°, beschleunigt), liegt 0,8 s, sinkt in 0,6 s ein und verschwindet. Sofort beim Kippen wird sein Hindernis entfernt, der Wind lässt ihn los, und er heißt `Gefaellt_…` (kein Ziel mehr). An seiner Stelle entsteht ein Baumstumpf (Modell zufällig `Baumstumpf_01` oder `_02`, Objektname immer `Baumstumpf_01`) mit vier Jahreszeiten-Varianten (Prefabs in `Befehle.Stumpf`), eingetragen beim Jahresverlauf und als Hindernis (r 0,3): er dient fortan „Holz sammeln“. Die Wegsuche baut ihr Raster danach neu.
| Pilze_01 (Steinpilze) | `Pilze_01.*`, Skript `kleinpflanzen.py` | 0,25 hoch, Ø 0,52 | keine (ein Mesh) | 8 im Nordwald, 2 je Beerenfeld; Ziele für „Pilze sammeln“ (alle Pilze in Tagesreichweite, auch die Waldpilze): 1 Pilz je Gang |
| Pilze_02 (Pfifferlinge) | `Pilze_02.*` | 0,13 hoch, Ø 0,35 | keine | wie _01 |
| Pilze_03 (Fliegenpilze) | `Pilze_03.*` | 0,32 hoch, Ø 0,51 | keine | wie _01 |
| Gras_01 (Büschel) | `Gras_01_<Jz>.*` | 0,34 hoch, Ø 0,53 | Farben: Frühling hellgrün, Sommer grün, Herbst gelb, Winter beige mit Schnee | 480 überall; kein Hindernis; wiegt sich im Wind (`Wetter.Pflanzen`) |
| Gras_02 (Blumenwiese) | `Gras_02_<Jz>.*` | 0,34 hoch, 4 Blüten | wie Gras_01, Sommer rote Blüten | wie Gras_01 |
| Kraut_01 | `Kraut_01_<Jz>.*` | 0,45 hoch, Ø 0,50 | Sommer lila Dolden | 3 je Beerenfeld, 30 überall; Aufgabe „Kräuter sammeln“ (nur per Befehl, nicht selbstständig): 1 Kraut; Kräuter heilen Schwerverletzte |
| Trockengras_01 | `Trockengras_01_<Jz>.*`, Skript `pflanzen2.py` | Ø 0,7, 0,45 hoch | Winter Schneefleck am Fuß | 70 überall; wiegt sich im Wind |
| Schilf_01 | `Schilf_01_<Jz>.*` | Ø 0,6, 1,0 hoch | Winter fahl und gebrochen | 18 am Seeufer, 16 an den Flussufern (`Ufer()`, Höhe des Uferpunkts wird übernommen: bis 13.12.2026 verwarf die Wasserprüfung fast alles, es standen nur 2 Halme); Hindernis `Width · 0,3`; wiegt sich im Wind |
| Kaktus_01 / _02 | `Kaktus_01.*`, `Kaktus_02.*` | 0,86 / 0,7 hoch | keine | nicht in der Testszene gesetzt (nur Schauszene) |
| Farn_01 | `Farn_01_<Jz>.*` | Ø 0,9, 0,45 hoch | Winter braun hängend | 10 im Nordwald (große Welt zusätzlich 24); wiegt sich im Wind |
| Seerosen_01 | `Seerosen_01_<Jz>.*` | Ø 1,0, flach | Frühling Knospen, Sommer Blüten, Herbst braun, Winter unter Eis | 3 im tiefen See auf Höhe `Wasser + 0,01`; das eigene Wassermaterial wird durch `Unsichtbar()` ersetzt |

## Totholz (`Assets/Landschaft/Totholz/`, vier Jahreszeiten)

![Totholz](../Modelle/Totholz_Jahreszeiten.png)

| Name | Datei | Maße | Jahreszeiten | Rolle in der Testszene |
|---|---|---|---|---|
| Baumstumpf_01 (klein) | `Baumstumpf_01_<Jz>.*`, Skript `totholz.py` | 0,30 hoch, Ø 0,8 | Moos wechselt; Winter zweites Mesh mit Schneehaube auf der Schnittfläche | 6 im Nordwald, 2 auf der Wiese; Hindernis `Width · 0,45` |
| Baumstumpf_02 (groß) | `Baumstumpf_02_<Jz>.*` | 0,54 hoch, Ø 1,35 | wie oben | wie oben (zufällige Wahl) |
| Totholz_01 (umgefallener Stamm) | `Totholz_01_<Jz>.*` | 2,0 lang, Ø 0,3 | Winter Schneedecke auf der Oberseite | 5 im Nordwald; Treibholz am Strand |
| Totholz_02 (abgebrochener Stamm) | `Totholz_02_<Jz>.*` | 1,4 lang, Ø 0,24 | wie oben | wie oben |
| Totbaum_01 | `Totbaum_01_<Jz>.*` | 2,35 hoch | Winter Schneehauben auf Ästen | 2 am Nordwaldrand (−22, 11, 44, 4) |

Totholz und Baumstümpfe sind Ziele der Aufgabe „Holz sammeln“ (2 Holz je Gang, ohne Werkzeug); Totbäume gehören zu „Baum fällen“ ([[Wirtschaft]]).

## Steine (`Assets/Landschaft/Steine/`, vier Jahreszeiten)

![Steine](../Modelle/Steine_Jahreszeiten.png)
![Vulkan](../Modelle/Vulkan_Jahreszeiten.png)

| Name | Datei | Maße | Jahreszeiten | Rolle in der Testszene |
|---|---|---|---|---|
| Kiesel_01 | `Kiesel_01_<Jz>.*`, Skript `steine.py` | Ø 0,4 (Gruppe aus 11) | `Decke` Moos → Winter Schnee | 16 überall, Strandkiesel |
| Stein_01 / _02 / _03 | `Stein_0x_<Jz>.*` | Ø 0,46 / 0,72 / 1,35; 0,22 / 0,33 / 0,48 hoch | wie oben | 12 überall, Strand; Hindernis |
| Feuerstein_01 (Abbaustelle) | `Feuerstein_01_<Jz>.*` | Ø 1,3, 0,5 hoch | wie oben | 1 bei (−11,5, −13,8); Ziel für „Feuerstein suchen“ wie Felsen, Steine und Kiesel in Tagesreichweite |
| Fels_01 / _02 | `Fels_0x_<Jz>.*` | Ø 1,7 / 2,2; 1,0 / 1,34 hoch | wie oben | 3 Felsen bei (−16, −8,5), (−14, −17), (14, −14,5); Startziele der Feuersteinsucherin; in der großen Welt (× S) 36–44 m vom Lager und damit außerhalb der Tagesreichweite (31 m) |
| Felsplateau_01 | `Felsplateau_01_<Jz>.*` | Ø 2,8, 0,74 hoch | wie oben | 1 bei (−13, −12), fest (rückt nicht mit S nach außen, der Südwesthügel liegt in der großen Welt bei (−26, −24)); der Höhlenbär lebt dort |
| Vulkan_01 | `Vulkan_01_<Jz>.*` | Ø 6,2, 3,26 hoch | `Asche` → Schnee, Lava bleibt | nicht in der Testszene (nur Schauszene) |

## Wasser (`Assets/Landschaft/Wasser/`)

![Wasser](../Modelle/Wasser_Jahreszeiten.png)
![Fische](../Modelle/Wasser_Fische.png)
![Geysir](../Modelle/Wasser_Geysir.png)

*Konzept:* ![See](../Elemente/02-wasser/02-see.png) ![Wasserfall](../Elemente/02-wasser/03-wasserfall.png)

| Name | Datei | Maße | Jahreszeiten | Rolle in der Testszene |
|---|---|---|---|---|
| Wasserflaeche_01 / _04 | `Wasserflaeche_01_<Jz>`, `_04_<Jz>`, Skript `wasser.py` | 1 × 1 bzw. 4 × 4 Kachel | Winter Eisblau | nicht gesetzt; die Testszene hat ein eigenes Wassermesh ([[Welt]]) |
| Wasserfall_01 | `Wasserfall_01_<Jz>` | 1,6 breit, 1 hoch | Winter Eisvorhang | nur Schauszene |
| Fisch_01 / _02 / _03 (Forelle, Lachs, Hecht) | `Fisch_0x.fbx` mit Skelett Root/Body/Tail, Clips Schwimmen, Springen | 0,22 / 0,32 / 0,40 lang | keine | 13 Fische als `Streuner` im See und Fluss (siehe [[Tiere]]); 2 weitere als starre Deko im See |
| Eiszapfen_01 | `Eiszapfen_01` | 0,4 | Winterdeko | nur Schauszene |
| Geysir_01, Geysir_Fontaene_01 | `Geysir_01`, `Geysir_Fontaene_01` | Ø 2,2, 0,45 hoch; Fontäne 1,6 | keine (warm) | nur Schauszene |

## Lager und Bauten (`Assets/Landschaft/Lager/`, vier Jahreszeiten)

![Lager](../Modelle/Lager_Jahreszeiten.png)
![Bauten](../Modelle/Bauten_Jahreszeiten.png)

*Konzept:* ![Fellzelt](../Elemente/09-unterkuenfte/03-fellzelt.png) ![Herdstelle](../Elemente/09-unterkuenfte/04-herdstelle.png) ![Sommerlager](../Elemente/09-unterkuenfte/07-sommerlager.png)

| Name | Datei | Maße | Jahreszeiten | Rolle in der Testszene |
|---|---|---|---|---|
| Lagerfeuer_01 | `Lagerfeuer_01_<Jz>`, Skript `lager.py` | Ø 1,0, 0,38 hoch | Winter Schnee | Mitte (0, 0); darauf das Objekt „Feuer“ mit `Feuer.cs` (Stärke 1) – Lichtquelle, Partikel, Feuerschutz vor Wölfen, verbrennt 8 Holz je Tag |
| Flamme_Klein / _Mittel / _Gross | `Flamme_*.fbx` ohne Jahreszeit | drei Größen Doppelkegel | keine | `Flamme_Mittel` sitzt auf dem Feuer; `Feuer.cs` **schaltet die Renderer des Flammenmeshes aus** und ersetzt sie durch Partikelflammen |
| Totem_01 / _02 / _03 | `Totem_0x_<Jz>` | 1,0 × 2,5 (Totem_03 1,5 breit) | Winter Schneehaube | Totem_02 außerhalb des Fackelrings (6,2 @ 180°); `Spielerfarbe`-Material (Bänder) |
| Zelt_Stangen | `Zelt_Stangen_<Jz>` (Meshy) | Ø 1,6, 1,2 hoch | Winter Schnee auf den Fellen | Zelt bei 90° (Radius 3,4, Eingang zum Feuer); mit Baustufen `Bau_Zelt_Stangen_1–3`; Hindernis |
| Zelt_Mammut | `Zelt_Mammut_<Jz>` (Meshy) | Ø 2,0, 0,9 hoch | Winter Schnee auf dem Dach | Zelt bei 210°; Baustufen `Bau_Zelt_Mammut_1–3` |
| Zelt_Kuppel | `Zelt_Kuppel_<Jz>` (Meshy) | Ø 1,7, 1,0 hoch | Winter Schnee auf der Kuppel | Zelt bei 330°; Baustufen `Bau_Zelt_Kuppel_1–3` |
| Zelt_01 | `Zelt_01_<Jz>` | Ø 1,6, 1,5 hoch | Winter Schnee | früheres Zelt aus `lager.py`; Low-Poly-Fassung der drei Meshy-Zelte (Schalter „Modelle“ im Einstellungsfenster), Ersatz, falls die Meshy-Zelte fehlen, und Symbol des Postens „Zelte“ (startet mit 3) |
| Windschirm | `Windschirm_<Jz>` | 1,4 breit | | nur Schauszene |
| Holzstapel | `Holzstapel_<Jz>` | 1,0 × 0,42 × 0,67 | | 4,2 @ 150° zwischen zwei Zelten; **Speicher für Holz**; Symbol für „Holz“; **wächst und schrumpft mit dem Holzvorrat** (`Speicher.Wachsen`: Maßstab 0,6 … 1,25, leer unsichtbar; [[Lager]]) |
| Trockengestell | `Trockengestell_<Jz>` | 1,3 × 0,9 × 0,54 | Winter Schneehaube | 4,1 @ 270°; **leer gebaut** mit zwei Stangen (oben 0,88 m, unten 0,5 m) und Schnürung; **Speicher für Fleisch, Fisch und Fell**, die je nach Vorrat daran hängen; ein zweites mit Maßstab 0,6 ist das **Kräutergestell** (4,4 @ 0°) ([[Lager]]) |
| Kochgrube | `Kochgrube_<Jz>` | Ø 0,8 | | nur Schauszene |
| Vorratsgrube | `Vorratsgrube_<Jz>` | Ø 0,8 | Winter Schneehaube | 3,9 @ 30°; **offen**, die Felldecke liegt eingerollt am Rand; **Speicher für Nüsse und Honig** ([[Lager]]) |
| Einbaum | `Einbaum_<Jz>` | 2,2 × 0,5 | | am Seestrand Richtung Lager; Hindernis `Width · 0,4` |
| Mammutknochenhuette, Grubenhaus, Langhaus, Hoehleneingang, Abri | `<Name>_<Jz>` | Ø 2,4 / 2,2 × 1,8 / 4,0 × 1,8 × 1,7 / 3,0 × 2,0 / 3,0 × 1,6 | Winter Schnee auf Dächern | nur Schauszene („spätere Stufen“) |

### Zeltvorlagen für Meshy (13.12.2026)

Drei steinzeitliche Zelttypen als Bildvorlagen, je eine Ansichtstafel mit vier Ansichten im gleichen Maßstab (oben links vorn mit Eingang, oben rechts linke Seite, unten links hinten, unten rechts rechte Seite), Low-Poly mit großen flachen Facetten auf Cremegrund wie die Tiervorlagen. Je Typ vier Varianten, `unity/Docs/Modelle/Vorlagen/Zelte/<Typ>_<1–4>.jpg`; Erzeugungs-IDs in `unity/Tools/Meshy/zelte/vorlagen/generationen.json`. ElevenLabs gpt-image-2.5-sunburst, 16:9, 12 Bilder × 190 = 2.280 Credits.

| Typ | Vorbild | Aufbau |
|---|---|---|
| Stangenzelt | Jäger der Eiszeit, etwa 4 m breit, 3,5 m hoch | Stangenkegel, oben gebunden, mit vernähten Fellen; Steinring am Fuß; Fellklappe als Tür |
| Mammutknochenhütte | Eiszeit (wie Meschyritsch), etwa 5 m breit, 3 m hoch | flache Kuppel, Sockel aus Mammutkiefern und -schädeln, Stoßzahnbogen über dem Eingang, Dach aus Mammutfell und Grassoden |
| Kuppelhütte | Mittelsteinzeit, etwa 4 m breit, 2,5 m hoch | gebogene Weiden- und Haselruten, Birkenrinde und Schilfbündel, Lederflicken, Fellvorhang am Eingang |

![Drei Zelttypen, je vier Varianten: Stangenzelt, Mammutknochenhütte, Kuppelhütte](../Modelle/Vorlagen/Zelte/uebersicht_zelte.jpg)

![Stangenzelt, Variante 1](../Modelle/Vorlagen/Zelte/Stangenzelt_1.jpg)

![Mammutknochenhütte, Variante 1](../Modelle/Vorlagen/Zelte/Mammutknochenhuette_1.jpg)

![Kuppelhütte, Variante 1](../Modelle/Vorlagen/Zelte/Kuppelhuette_1.jpg)

### Die Zelte als 3D-Modelle (Meshy, 13.12.2026)

Aus der Vorderansicht je einer Variante (Stangenzelt 1, Mammutknochenhütte 1, Kuppelhütte 2; oberes linkes Viertel der Tafel, 1024² auf Cremegrund, `Tools/Meshy/zelte/vorlagen/<Typ>_vorn.png`) hat Meshy „Image to 3D“ je ein Modell gebaut: meshy-t2, Smart-Topology, 3 000 Flächen, **ohne Textur**, je 5 Credits (15 zusammen; Meshy hatte nur 25, jetzt 10 bis zum 13.01.2027). Auftrags-IDs in `Tools/Meshy/zelte/vorlagen/meshy_aufgaben.json`, Ergebnis-GLB in `Tools/Meshy/zelte/modelle/`.

`Tools/Blender/meshy_zelte.py` macht daraus Spielmodelle wie die übrigen Lagermodelle (Farben als Materialien, keine Textur):

1. **Ausrichten:** Meshy baut den Bodenschatten der Vorlage als flache Platte mit; waagrechte Flächen in den untersten 4 % fallen weg. Boden auf 0, Mitte auf den Nullpunkt, Durchmesser 1,6 / 2,0 / 1,7 (4 m, 5 m, gut 4 m). Der **Eingang** wird per Strahl gesucht (72 Richtungen auf Kniehöhe, wo die Hülle am tiefsten nach innen reicht) und nach −Y gedreht wie bei Zelt_01, damit er im Lager zum Feuer zeigt.
2. **Färben aus der Ansichtstafel:** Jede Fläche nimmt ihre Farbe aus der Ansicht, in die ihre Normale am meisten zeigt (vorn, links, hinten, rechts; das Modell wird auf den Umriss im Bild gelegt). Verdeckte Flächen (Strahl zur Kamera trifft das Modell) nehmen die nächstbeste Ansicht, ganz verdeckte werden dunkel (Innenraum). Median über die Fläche im Bild, dann gleichen sich ähnliche Nachbarflächen an (drei Runden), danach k-Mittel auf **10 Töne**, je Ton ein Material `<Name>_F<nn>`.
3. **Jahreszeiten:** Frühling bis Herbst gleich; im **Winter** werden nach oben weisende Flächen (Normale z > 0,55) über 25 % der Höhe zu Schnee.
4. **Baustufen** (ohne Jahreszeit): `Bau_<Name>_1` nur das **Gerüst**, im Skript gebaut: neun Stangen zum Kegel (Stangenzelt), Knochenstümpfe im Ring mit Stoßzahnbögen am Eingang und Dachsparren (Mammut), vier gekreuzte Rutenbögen mit zwei Ringen (Kuppel). `_2` Gerüst und Hülle bis 40 % der Höhe, `_3` bis 75 %.

![Die drei Meshy-Zelte: Baustufen 1–3, Sommer, Winter, Rückseite (Blender)](../Modelle/Zelte_Meshy.jpg)

![Im Spiel (Unity): Gerüst, halbe Hülle, fast fertig, Sommer, Winter](../Modelle/Zelte_Meshy_Stufen.jpg)

**Auf- und Abbau in Stufen:** Die Testszene stellt je ein Zelt jeder Art in den Ring und hängt die drei Baustufen als versteckte Kinder an (`Baustufe_1–3`), dazu die Komponente `Zeltbau` (`Fortschritt` 0–1, `Bauzeit` 8 s). Unter 3 % steht nichts, dann je ein Drittel Gerüst, halbe Hülle, fast fertig, bei 100 % das fertige Zelt mit Jahreszeit; beim Wechsel setzt die neue Stufe kurz auf (4 % gestaucht). Wer am Zelt arbeitet, schiebt den Fortschritt (siehe [[Strategien]], Lager abbauen).

Fackeln sind Steckteile der Menschen (`Assets/Landschaft/Menschen/Fackel`), stehen aber in der Testszene als sechs Lagerobjekte im Ring (Radius 5,2) um Feuer und Zelte, jede mit eigenem `Feuer` (Staerke 0,35, Reichweite 5, Helligkeit 1,6): sie brennen von der Abend- bis zur Morgendämmerung, verbrauchen dabei Holz ([[Wirtschaft]]) und bilden die **Grenze des sicheren Lagers**: Wildtiere betreten die Zone um brennende Fackeln (4,5) nicht, Raubtiere brechen die Jagd dort ab ([[Tiere]]).

## Gegenstände (`Assets/Landschaft/Gegenstaende/`, keine Jahreszeiten)

![Gegenstände](../Modelle/Gegenstaende.png)

*Konzept:* ![Faustkeil](../Elemente/08-werkzeuge/01-faustkeil.png) ![Speere](../Elemente/08-werkzeuge/02-speere.png) ![Klingen und Nadeln](../Elemente/08-werkzeuge/08-klingen-und-nadeln.png)

Skript `gegenstaende.py`. Werkzeuge haben den Griff am Ursprung und liegen entlang +Z; Rohstoffe stehen am Boden.

| Name | Maß | Rolle in der Testszene |
|---|---|---|
| Faustkeil_01 | 0,16 | Symbol für Posten „Faustkeile“; der Holzsammler braucht einen (Verschleiß 10 % je Gang) |
| Klinge_01 | 0,21 | Symbol „Klingen“; Zutat für Speere |
| Schaber_01 | 0,08 | nur Schauszene |
| Steinbeil_01 | 0,36 | nur Schauszene (Jungsteinzeit) |
| Knochennadel_01 | 0,09 | nur Schauszene |
| Pfeil_01 | 0,50 | nur Schauszene |
| Schleuder_01 | 0,31 | nur Schauszene |
| Reuse_01, Angel_01 | 0,52 / 0,75 | nur Schauszene |
| Lederbeutel_01 | 0,17 | nur Schauszene |
| Fellbuendel_01 | 0,24 | Lagerdeko 1,3 m vom Feuer bei 300°; Symbol „Fell“ |
| Fleischstueck_01 | 0,18 | Symbol „Fleisch“ |
| Fisch_Beute_01 | 0,40 | Symbol „Fisch“ |
| Beerenkorb_01 | 0,26 | Symbol „Beeren“ (im Lager ersetzt durch `Korb_Leer_01` + `Fuellung_Beeren_01`) |
| Korb_Leer_01 | 0,26 | leerer, tiefer Korb in der Form des Beerenkorbs; im Lager × 2,2 als Beerenkorb (1,3 @ 60°) und Pilzkorb (1,3 @ 82°) |
| Fuellung_Beeren_01, Fuellung_Pilze_01 | 0,05 | flacher Haufen Ø 0,19, Ursprung unten; steigt mit dem Vorrat im Korb |
| Knochen_01 | 0,32 lang | Röhrenknochen mit Gelenkenden; bis 8 im Knochenhaufen |
| Kraeuterbuendel_01 | 0,3 | gebundener Strauß mit Blüten, hängend, Ursprung oben; bis 6 am Kräutergestell |
| Fell_Haut_01 | 0,42 × 0,42 | ausgebreitete Haut, Ursprung Mitte der Oberkante; hängt am Trockengestell, liegt als Unterlage bei Schläuchen und Werkplatz |
| Fleischstreifen_01 | 0,3 | hängender Trockenfleischstreifen, Ursprung oben; bis 5 am Trockengestell |
| Nuesse_01 | 0,03 | Symbol „Nüsse“ |
| Honigwabe_01 | 0,03 | Symbol „Honig“ |
| Feuerbohrer_01, Zunder_01 | 0,33 / 0,08 | nur Schauszene |
| Feuerstein_Knolle_01 | 0,12 | Symbol „Feuerstein“ |
| Ocker_01 | 0,05 | Symbol „Ocker“ |

Speer, Keule, Harpune, Speerschleuder, Bogen, Korb und Fackel liegen als Steckteile unter `Assets/Landschaft/Menschen/` ([[Menschen]]).

## Heilige Orte (`Assets/Landschaft/Heilig/`, vier Jahreszeiten)

![Heilige Orte](../Modelle/Heilig_Uebersicht.png)
![Heilige Orte Jahreszeiten](../Modelle/Heilig_Jahreszeiten.png)

*Konzept:* ![Steinkreis](../Elemente/10-heilige-orte/03-steinkreis.png) ![Opferplatz](../Elemente/10-heilige-orte/02-opferplatz.png)

Skript `heilig.py`. Jahreszeiten nur über Farben (Moos, Winter Schnee). In der Testszene sind sie Deko ohne Regel.

| Name | Maß | Testszene |
|---|---|---|
| Steinkreis_01 | Ø 3,65, 1,05 hoch, zehn Menhire, Feuerstelle | auf dem Südhügel (6, −16) |
| Monolith_01 | 1,2 breit, 2,6 hoch | im Westen (−18, 3) |
| Stonehenge_01 | Ø 3,6, 1,33 hoch | nur Schauszene |
| Opferstein_01 | 2,1 × 0,8, 0,9 hoch | bei (9,5, −13) |
| Heiliges_Feuer_01 | Ø 2,8, 1,46 hoch | nur Schauszene |
| Hoehlenmalerei_01 | 1,6 × 0,5, 1,2 hoch | nur Schauszene |
| Huenengrab_01 | 4,1 × 2,6, 1,16 hoch | nur Schauszene |
| Menhirreihe_01 | 3,5 lang, 1,17 hoch | nur Schauszene |

## Bodenplatten (`Assets/Landschaft/Boden/`, vier Jahreszeiten)

![Bodenplatten](../Modelle/Boden_Jahreszeiten.png)

Skript `bodenplatten.py`: je Bodenart eine Kachel 1 × 1 mit 12 × 12 Feldern (288 Dreiecke Grundfläche, mit Aufbauten 290–810), Ränder exakt auf 0, damit Platten nahtlos anschließen.

| Art | Datei | Relief | Aufbauten | Jahreszeiten |
|---|---|---|---|---|
| Gras | `Boden_Gras_<Jz>.fbx` | Sinuswellen | Büschel aus beidseitigen Halmen, zwei Blüten | Frühling frisch, Sommer satt, Herbst stumpf, Winter Schnee |
| Erde | `Boden_Erde_<Jz>.fbx` | | Klumpen und Steinchen | wie oben |
| Sand | `Boden_Sand_<Jz>.fbx` | 2 cm | keine | wie oben |
| Stein | `Boden_Stein_<Jz>.fbx` | 7 cm, scharfe Bruchgrate | lose Brocken, Flechten | wie oben |
| Kies | `Boden_Kies_<Jz>.fbx` | | 26 Kiesel in zwei Tönen | wie oben |
| Wasser | `Boden_Wasser_<Jz>.fbx` | flache Wellen | keine | Winter Eis: blasse Fläche, Wellen auf ein Viertel |
| Moos | `Boden_Moos_<Jz>.fbx` | | Kissen und zwei Pilze | wie oben |
| Eis (neu 13.12.2026) | `Boden_Eis_<Jz>.fbx` | 4,5 cm, Schollen | Spalten (blau), Firnflecken | immer weiß-blau, Winter frischer Schnee |
| Tundra (neu) | `Boden_Tundra_<Jz>.fbx` | 3 cm, Bülten | Flechten, Zwergsträucher, Steinchen | Frühling fahl, Sommer grün-oliv, Herbst rot-braun, Winter Schnee |
| Steppe (neu) | `Boden_Steppe_<Jz>.fbx` | 2,8 cm | Grasbüschel (Halme), Blüten | Frühling grün, Sommer strohgelb, Herbst braun, Winter Schnee |
| Regenwald (neu) | `Boden_Regenwald_<Jz>.fbx` | 4 cm | große Blätter, Blüten | immer satt dunkelgrün (die Jahreszeiten unterscheiden sich kaum) |

Sie stehen als Gruppe „Boden“ in einer eigenen Reihe am Ende der Schauszene (`LandschaftSzene.FindModels()`); die Sammel-Testszene verwendet sie nicht. Der [[Erdball]] färbt jede Klimazone mit den Farben einer Bodenplatte (`farben.json`: Dunkel, Mittel, Hell je Jahreszeit); dafür kamen Eis, Tundra, Steppe und Regenwald dazu (`bodenplatten.py --only Eis,Tundra,Steppe,Regenwald --render`).

![Neue Bodenplatten für den Erdball: Eis, Tundra, Steppe, Regenwald in vier Jahreszeiten](../Modelle/Boden_Erdball_Jahreszeiten.jpg)

## Modellkatalog für das Spiel

`unity/Assets/Landschaft/Scripts/LandschaftModelle.cs` ist ein ScriptableObject (`Assets/Landschaft/Resources/LandschaftModelle.asset`, Menü **Landschaft → Modellkatalog für das Spiel erzeugen**), das je Modellname die vier Jahreszeiten-Prefabs (0 Frühling … 3 Winter) oder ein Einzelmodell hält (`Get(name, jahreszeit)`). Die Sammel-Testszene liest die Modelle direkt über `LandschaftSzene.FindModels()`; der Katalog ist für spätere Spielszenen gedacht.
