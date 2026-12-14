# Menschen

Wie Jäger und Sammler lebten (Gruppengröße, Arbeitszeit, Kinder, Lebensalter, Glaube) und was das für die Figuren bedeutet: [[Steinzeit-Leben]]. Tageslauf, Arbeitsteilung und Rollen wie Kundschafter, Großmutter oder Heilerin als Vorschlag: [[Alltag]].

Die Menschen der Unity-Szene sind FBX-Figuren aus `unity/Tools/Blender/menschen.py` (Ordner `Assets/Landschaft/Menschen/`) mit Skelett und elf Animationsclips. In der Sammel-Testszene bekommt jede Figur eine Startrolle über die Komponenten `Sammler.cs`, `Handwerker.cs` oder `Streuner.cs`. Ab dem ersten Gang wählen Sammler ohne Befehl ihre Aufgabe selbst (Abschnitt „Selbstständiges Handeln“); der Spieler kann ihnen mit der rechten Maustaste Befehle geben ([[Steuerung]]). Jedes Stammesmitglied hat einen Namen (`Person.cs`, `Namen.cs`), der als Schild über dem Kopf steht.

![Mann von vier Seiten (Meshy)](../Modelle/Mann_01_meshy_vier_seiten.jpg)
![Frau von vier Seiten](../Modelle/Frau_01_vier_seiten.png)
![Altersklassen](../Modelle/Menschen_Alter.png)
![Posen](../Modelle/Menschen_Posen.png)
![Steckteile](../Modelle/Menschen_Steckteile.png)

*Modellblätter (Vorlagen):* ![Mann](../Elemente/06-menschen/09-mann-von-allen-seiten.png) ![Frau](../Elemente/06-menschen/10-frau-von-allen-seiten.png)
*Konzept Tätigkeiten:* ![Sammeln](../Elemente/06-menschen/04-sammeln.png) ![Pirsch](../Elemente/06-menschen/03-pirsch.png) ![Fischen](../Elemente/06-menschen/05-fischen.png) ![Feuerstein schlagen](../Elemente/06-menschen/02-feuerstein-schlagen.png)

## Mann, vierte Fassung: Meshy (Dezember 2026)

**Low-Poly-Fassung:** Für den Schalter „Modelle“ im [[Oberflaeche|Einstellungsfenster]] baut `menschen.py --out Assets/Landschaft/Menschen_LowPoly` alle Figuren noch einmal aus dem Skript (gleiche Höhentabelle, gleiche elf Clips); im Spiel liegen sie als Kind `LowPoly` unter jeder Meshy-Figur ([[Objekte#Modellstil umschalten: Low-Poly oder Meshy (seit 13.12.2026)|Modellstil]]).

`Mann_01` ist jetzt ein Modell von [Meshy](https://www.meshy.ai) (Bild zu 3D aus vier Ansichten), gebunden an unser Skelett. Alle anderen Figuren sind weiter aus `menschen.py`. Die gebaute dritte Fassung liegt als Sicherung in `unity/Tools/Backup/Mann_01_blender/` (fbx, blend, obj, farben.json); zurück: diese Dateien nach `Assets/Landschaft/Menschen/` kopieren und `Mann_01_textur.png` löschen, oder `menschen.py --only Mann_01`.

![Meshy-Mann im Spiel](../Modelle/Mann_01_meshy_im_Spiel.jpg)
![Meshy-Mann, elf Posen](../Modelle/Mann_01_meshy_posen.jpg)

| Schritt | Werkzeug | Ergebnis |
|---|---|---|
| Vorlage | Modellblatt `Elemente/06-menschen/09-mann-von-allen-seiten.png`, in vier Ansichten zu je 768 px geschnitten | `Tools/Meshy/Mann_01_{vorn,links,hinten,rechts}.png` |
| Erzeugen | Meshy „Multi-Image to 3D“ mit Textur (30 Credits); ein Textentwurf vorher (5 Credits, ohne Textur, verworfen: `Docs/Modelle/Mann_01_meshy_entwurf1_vier_seiten.jpg`) | `Tools/Meshy/bild1/Mann_01_meshy.glb`: 8 000 Dreiecke, eine Textur, A-Pose |
| Binden | `Tools/Blender/meshy_binden.py` (siehe [[Werkzeuge]]) | Arme aus der A-Pose an den Körper (18°), Spielskelett an die gemessenen Gelenke, automatische Gewichte, elf Clips aus `menschen.py` |
| Unity | `Editor/MeshyTexturen.cs` (AssetPostprocessor) | Material `Mann_01_Meshy` (URP Lit, weiß, matt) bekommt `Mann_01_textur.png` (1024 px, DXT1) |

Gleich geblieben: Knochennamen, die elf Clips (`Mann_01_Rig|<Clip>`), Steckteile an `RightHand`/`LeftHand`/`Chest`, Höhe 0,68. Anders: die Haut verformt sich weich (bis zu vier Knochen je Ecke statt starr je Körperteil) und das Material ist eine Textur statt Farbflächen, deshalb gilt für diesen Mann keine Spielerfarbe am Gürtel und kein Farbtausch je Jahreszeit (`Mann_01.farben.json` ist von der alten Fassung).

**Leistung** (gemessen in der Sammel-Testszene, Editor):

| | alt (Blender) | neu (Meshy) |
|---|---|---|
| Dreiecke | 2 008 | 7 971 |
| Ecken | 1 906 | 3 819 |
| Materialien (Teilnetze, je ein Draw Call) | 13 | 1 |
| Textur | – | 1024², DXT1, rund 0,7 MB im Grafikspeicher |
| Knochen je Ecke | 1 | bis 4 |

Die ganze Szene hat rund 994 000 Dreiecke in 3 538 Renderern (14 358 Teilnetze); 101 Figuren mit Skelett tragen 44 000 Dreiecke bei. Der eine Meshy-Mann macht +6 000 Dreiecke (+0,6 %) und spart 12 Draw Calls. Wären alle 12 Stammesmitglieder der Testszene so gebaut: rund +72 000 Dreiecke (+7 %), aber rund 120 Draw Calls weniger und gut 8 MB Texturen; für den Rechner ist das unkritisch. Erst bei Hunderten Figuren lohnt eine Fassung mit weniger Dreiecken (Meshy-Remesh auf 2 000–3 000 oder ein LOD).

## Weitere Meshy-Figuren (Dezember 2026)

Nach dem Mann sind die Frau und alle männlichen Altersstufen Meshy-Modelle. Weg je Figur: ElevenLabs-Modellblatt mit vier Ansichten (vier Varianten, der Nutzer wählt eine; alle Bilder in [[Bilder]]) → `Tools/Meshy/ansichten.py` schneidet vorn/links/hinten/rechts → Meshy „Multi-Image to 3D“ (30 Credits) → `meshy_binden.py` misst die Gelenke selbst (`messe()`, siehe [[Werkzeuge]]) und bindet an das Spielskelett → Unity.

| Figur | gewählte Vorlage | Dreiecke | Gelenke | Alte Fassung |
|---|---|---|---|---|
| `Frau_01` | Modellblatt Frau von allen Seiten | 7 969 | von Hand (`MASSE`) | `Tools/Backup/Frau_01_blender/` |
| `Kleinkind_M` | Variante 1 | 6 000 | gemessen | `Tools/Backup/Kleinkind_M_blender/` |
| `Kind_M` | Variante 2 | 7 000 | gemessen | `Tools/Backup/Kind_M_blender/` |
| `Teen_M` | Variante 2 | 8 000 | gemessen | `Tools/Backup/Teen_M_blender/` |
| `Mann_02` | Variante 1 | 8 000 | gemessen | `Tools/Backup/Mann_02_blender/` |
| `Alt_M` | Variante 2 | 8 000 | gemessen | `Tools/Backup/Alt_M_blender/` |
| `Baby_M` | Variante 2 | 5 000 | Baby-Skelett (`--baby`) | `Baby_01` bleibt |
| `Kleinkind_W` | Variante 1 | 6 000 | gemessen | `Tools/Backup/Kleinkind_W_blender/` |
| `Kind_W` | Variante 1 | 7 000 | gemessen | `Tools/Backup/Kind_W_blender/` |
| `Teen_W` | Variante 1 | 8 000 | gemessen | `Tools/Backup/Teen_W_blender/` |
| `Frau_02` | Variante 1 | 8 000 | gemessen | `Tools/Backup/Frau_02_blender/` |
| `Frau_03` | Variante 1 | 8 000 | gemessen | `Tools/Backup/Frau_03_blender/` (Platzhalter) |
| `Mann_03` | Variante 1 | 8 000 | gemessen | `Tools/Backup/Mann_03_blender/` (Platzhalter) |
| `Alt_W` | Variante 1 | 8 000 | gemessen | `Tools/Backup/Alt_W_blender/` |
| `Baby_W` | Variante 1 | 5 000 | Baby-Skelett (`--baby`) | – |

Damit sind alle 16 Figuren Meshy-Modelle (Meshy-Kosten: 30 Credits je Figur). Babys bekommen ein eigenes kleines Skelett: `meshy_binden.py --baby` skaliert auf 0,22, setzt den Hals an die schmalste Stelle zwischen Bündelrand und Kopf (gemessen 0,65 der Höhe), verteilt die Gewichte weich zwischen Hips und Head und übernimmt die Clips aus `menschen.baby_clips()`. Offen: Wie Babys, Mann_03 und Frau_03 in die Sammel-Testszene kommen ([[Unklar]] U-20, U-21).

![Frau_01 von vier Seiten](../Modelle/Frau_01_meshy_vier_seiten.jpg)
![Frau_01 in allen elf Posen](../Modelle/Frau_01_meshy_posen.jpg)
![Kleinkind_M von vier Seiten](../Modelle/Kleinkind_M_meshy_vier_seiten.jpg)
![Kleinkind_M in allen Posen](../Modelle/Kleinkind_M_meshy_posen.jpg)
![Kind_M von vier Seiten](../Modelle/Kind_M_meshy_vier_seiten.jpg)
![Kind_M in allen Posen](../Modelle/Kind_M_meshy_posen.jpg)
![Teen_M von vier Seiten](../Modelle/Teen_M_meshy_vier_seiten.jpg)
![Teen_M in allen Posen](../Modelle/Teen_M_meshy_posen.jpg)
![Mann_02 von vier Seiten](../Modelle/Mann_02_meshy_vier_seiten.jpg)
![Mann_02 in allen Posen](../Modelle/Mann_02_meshy_posen.jpg)
![Alt_M von vier Seiten](../Modelle/Alt_M_meshy_vier_seiten.jpg)
![Alt_M in allen Posen](../Modelle/Alt_M_meshy_posen.jpg)
![Kleinkind_W von vier Seiten](../Modelle/Kleinkind_W_meshy_vier_seiten.jpg)
![Kleinkind_W in allen Posen](../Modelle/Kleinkind_W_meshy_posen.jpg)
![Kind_W von vier Seiten](../Modelle/Kind_W_meshy_vier_seiten.jpg)
![Kind_W in allen Posen](../Modelle/Kind_W_meshy_posen.jpg)
![Teen_W von vier Seiten](../Modelle/Teen_W_meshy_vier_seiten.jpg)
![Teen_W in allen Posen](../Modelle/Teen_W_meshy_posen.jpg)
![Frau_02 von vier Seiten](../Modelle/Frau_02_meshy_vier_seiten.jpg)
![Frau_02 in allen Posen](../Modelle/Frau_02_meshy_posen.jpg)
![Frau_03 von vier Seiten](../Modelle/Frau_03_meshy_vier_seiten.jpg)
![Frau_03 in allen Posen](../Modelle/Frau_03_meshy_posen.jpg)
![Mann_03 von vier Seiten](../Modelle/Mann_03_meshy_vier_seiten.jpg)
![Mann_03 in allen Posen](../Modelle/Mann_03_meshy_posen.jpg)
![Alt_W von vier Seiten](../Modelle/Alt_W_meshy_vier_seiten.jpg)
![Alt_W in allen Posen](../Modelle/Alt_W_meshy_posen.jpg)
![Baby_M von vier Seiten](../Modelle/Baby_M_meshy_vier_seiten.jpg)
![Baby_W von vier Seiten](../Modelle/Baby_W_meshy_vier_seiten.jpg)

## Mann, dritte Fassung (Sicherung)

Vorlage: Low-Poly-Höhlenmensch mit Fell, Zahnkette, Wickeln und geschnürten Sandalen. Gilt für alle männlichen Figuren ab Teen (`Teen_M`, `Mann_01`, `Mann_02`, `Alt_M`); Bart und Strähnen nur, wo die Figur sie hat.

![Mann nah](../Modelle/Mann_01_nah.png)
![Mann im Spiel](../Modelle/Mann_01_im_Spiel.png)
![Mann vorher](../Modelle/Mann_01_vier_seiten_vorher.png)
![Mann, dritte Fassung von vier Seiten](../Modelle/Mann_01_vier_seiten.png)

| Teil | Neu |
|---|---|
| Fell | Tunika, Lendenrock und Schulterpolster in senkrechten Strähnen Fell / Fell_Hell / Fell_Dunkel (`fell()`); Fellzotteln am Saum (`zacken()`) |
| Rumpf | breiter Brustkorb mit Schulterschräge, kräftigere Arme näher am Körper (Armbreite 0,068 · H) |
| Schulter | Schulterkuppel am Oberarm (keine Lücke mehr im Stehen); links ein Fell-Schulterpolster, oben geschlossen |
| Kette | V-förmiges Lederband auf der Brust mit fünf Zähnen (der mittlere größer) und Muschelperlen; vorher im Brustkorb versteckt |
| Gürtel | Knoten mit zwei hängenden Enden in Spielerfarbe, zusätzlicher Muschelanhänger, Lederbeutel an der rechten Hüfte |
| Kopf | Stirnband aus 12 Flächen (keine Kerben mehr), hinten Knoten mit zwei Bändern; Haar hinten mit dunklen Strähnen |
| Bart | länger (Erwachsen 0,36, Mittel 0,46), zackige Kante, dunkle Strähnen, zwei Kinnzotteln, Schnurrbart mit hängenden Enden |
| Arme | drei Unterarmwickel Leder / Leder_Dunkel / Leder, die der Armdicke folgen |
| Beine | Sandalen mit drei Schnürringen am Schienbein und Riemen vorn |
| Flimmern | zweiseitige Flächen (Bart, Haar, Bänder) haben die Rückseite 1 mm nach innen versetzt; die Sprenkel durch Z-Fighting sind weg (gilt für alle Figuren) |

Neue Farben: `Leder_Dunkel` #613D24, `Haar_Dunkel` #422B1A, `Muschel` #F5EDDB. Skelett, Clips und Steckteile sind unverändert; alle elf Posen laufen mit der neuen Geometrie.

## Altersklassen und Figuren

Je Figur `.fbx` (Skelett + Clips), `.obj` (Ruhepose), `.blend`, `.farben.json`. 116–152 Flächen (erste Fassung); Frau_01 rund 580 Flächen in der zweiten Fassung nach Modellblatt; Mann_01 rund 1 000 Flächen (2 008 Dreiecke) in der dritten Fassung; seit der vierten Fassung ein Meshy-Modell mit 7 971 Dreiecken und Textur (Abschnitt „Mann, vierte Fassung“).

| Datei | Altersklasse (Alter) | Höhe (1 Einheit = 2,5 m) | Modell | Besonderheit | Zählung im `Stamm` |
|---|---|---|---|---|---|
| `Baby_M` / `Baby_W` | Baby (0) | 0,22 (55 cm) | Meshy / Meshy | im Bündel, wird getragen; kleines Skelett (Root, Hips, Head), Clips Stehen, Liegen, Schlafen. Noch nicht in der Sammel-Testszene, nur in der Schauszene (die alte Blender-Fassung `Baby_01` bleibt als Datei) | Kinder |
| `Kleinkind_M` / `_W` | Kleinkind (1–4) | 0,36 / 0,36 (90 cm) | Meshy / Meshy | Kopf ⅓ der Höhe, Zöpfchen bei W | Kinder |
| `Kind_M` / `_W` | Kind (5–11) | 0,50 / 0,49 (1,25 / 1,23 m) | Meshy / Meshy | schlank, Zopf und Stirnband bei W | Kinder |
| `Teen_M` / `_W` | Teen (12–17) | 0,63 / 0,62 (1,58 / 1,55 m) | Meshy / Meshy | lang und schmal, kein Bart; W mit Feder im Stirnband | Männer / Frauen |
| `Mann_01` / `Frau_01` | Erwachsen (18–39) | 0,68 / 0,64 (1,70 / 1,60 m) | Meshy / Meshy | Grundfigur | Männer / Frauen |
| `Mann_02` / `Frau_02` | Mittleres Alter (40–49) | 0,68 / 0,64 | Meshy / Meshy | breiter, Bauch, graue Strähnen; W mit hochgestecktem Zopf | Männer / Frauen |
| `Mann_03` / `Frau_03` | Reif (50–62), **neu** | 0,67 / 0,63 (1,68 / 1,58 m) | Meshy / Meshy | leicht gebeugt (10°), grau meliert, Fellumhang; W mit Kräuterbündel am Gürtel; noch nicht in der Sammel-Testszene | Männer / Frauen |
| `Alt_M` / `_W` | Alt (ab 63) | 0,66 / 0,62 (1,65 / 1,55 m), gebeugt 22° | Meshy / Meshy | weißes Haar, langer Bart, Fellumhang | Männer / Frauen |

**Maßstab (seit 13.12.2026, [[Unklar]] U-06).** Vorher waren alle Erwachsenen 0,68–0,69 hoch, Frauen so groß wie Männer, Kinder zu klein (Kleinkind 0,32, Kind 0,45, Teen 0,60). Jetzt gilt eine feste Tabelle in `Tools/Blender/menschen.py`: `AGES[...]["h"]` ist die Höhe der Männer, `FRAU_FAKTOR` macht Frauen gut 6 % kleiner, `hoehe(alter, geschlecht)` liefert den Wert. Gemessen wird vom Fuß bis zum höchsten Punkt (auch Haarknoten und Federn): ragt etwas über den Scheitel, baut `menschen.py` die Figur mit einem kleineren Maß neu (`SKALA`, 0,97–0,98), Meshy-Modelle werden beim Binden genau auf die Höhe skaliert. Gemessen in Unity (gebackenes Netz, Ruhepose): Mann_01 0,680, Frau_01 0,643, Teen_M 0,630, Kind_M 0,502, Kleinkind_M 0,360; Alt_M 0,64 im Stehen (gebeugt).

![Altersreihe aller Figuren im Spielmaßstab: Baby, Kleinkind M/W, Kind M/W, Teen M/W, Mann_01, Frau_01, Mann_02, Frau_02, Mann_03, Frau_03, Alt_M, Alt_W](../Modelle/Menschen_Altersreihe.jpg)

*Altersreihe im Spielmaßstab (Unity, 13.12.2026), alle Figuren als Meshy-Modelle. Reif und Alt messen im Stehen etwas weniger, weil sie gebeugt stehen (Alt_W 0,60, Mann_03 0,66).*

**Zählregel** (`Stamm.ZaehleMenschen()`, `Stamm.cs`): Beim Start werden die Kinder des Objekts `Menschen` nach Namensanfang gezählt: `Kind`, `Kleinkind`, `Baby` → Kinder; `Mann`, `Alt_M`, `Teen_M` → Männer; `Frau`, `Alt_W`, `Teen_W` → Frauen. Folge: Teens essen und trinken wie Erwachsene (3 je Tag), siehe [[Wirtschaft]].

Materialien: Haut, Haut_Dunkel, Haar, Haar_Dunkel, Haar_Grau, Auge, Fell, Fell_Hell, Fell_Dunkel, Leder, Leder_Dunkel, Muschel, Spielerfarbe (Gürtel, Stirnband), dazu Holz, Stein, Knochen, Feder, Flamme, Schnur, Korb für die Steckteile. Jahreszeiten nur über Kleidung: `Menschen_Jahreszeiten.farben.json` (Winter heller, dichter), im Winter das Steckteil Umhang. In der Testszene wird dieser Kleidungswechsel **nicht** angewendet (Menschen sind Einzelmodelle ohne Jahreszeiten-Halter).

## Skelett

20 Knochen, starre Zuordnung je Körperteil (beim Meshy-Mann weiche Gewichte): Root, Hips, Spine, Chest, Neck, Head, L/RShoulder, L/RUpperArm, L/RLowerArm, L/RHand, L/RUpperLeg, L/RLowerLeg, L/RFoot. Blickrichtung in Blender −Y, in Unity +Z. Steckteile werden an `RightHand`/`LeftHand` (bzw. `Head`/`Chest`) gehängt (`SammeltestSzene.Steckteil()` sucht den Knochen nach Namen).

## Clips

In der FBX als `<Figur>_Rig|<Clip>`, 24 fps. `ClipSpieler.cs` spielt sie über die Playables-API, blendet in 0,25 s über und schleift selbst (Clips sind aus Blender nicht als Loop markiert); `Spiele("Laufen")` findet `Frau_01_Rig|Laufen`.

| Clip | Frames | Inhalt | Verwendung in der Testszene |
|---|---|---|---|
| Stehen | 48 | leichtes Atmen | Abladen, Warten, Kleinkind, Fischer bei der Arbeit |
| Laufen | 24 | Gehschritt | Hinweg (`Sammler.Hin`), zum Schlafplatz, Streuner-Gehen |
| Rennen | 16 | weiter Schritt, Flugphase | – (nur Tiere) |
| Knien | 48 | Kniestand, Hände am Boden | Handwerker arbeitet; Wasserträgerin am Ufer |
| Liegen | 48 | Rückenlage | – |
| Schlafen | 72 | Seitenlage, Atmen | nachts am Nachtplatz (Sammler und Handwerker) |
| Jagen | 36 | geduckte Pirsch, am Ende Wurf | Jäger am Jagdplatz |
| Springen | 30 | Absprung, Flug, Landung | spielendes Kind (Ruheclip) |
| Tragen | 30 | Gehschritt mit beiden Händen vorn | Rückweg aller Sammler (`Zurueck`) |
| Sammeln | 48 | Bücken, greifen, in Korb legen | Beeren, Pilze, Nüsse, Feuerstein, Holz |
| Kaempfen | 28 | Ausfallschritt, Keulenschlag | – |

## Steckteile

Ohne Skelett, Griff am Ursprung, Länge entlang +Z: Korb, Speer, Bogen, Speerschleuder, Harpune, Keule, Federband (Häuptling), Maske und Stab (Schamane), Stock (Alt), Fackel, Tragetuch (mit Baby), Umhang (Winter). In der Testszene verwendet: **Korb** (LeftHand, Beeren- und Pilzsammlerinnen), **Harpune** (RightHand, Fischer), **Speer** (RightHand, Jäger), **Fackel** (als Lagerobjekt neben den Zelten, siehe [[Objekte]]). `Sammler.LateUpdate()` hält das Steckteil in `Getragen` aufrecht (nur die Y-Drehung der Figur), damit es beim Armschwung nicht kippt.

## Namen und Namensschilder (`Person.cs`, `Namen.cs`)

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Namenspool | `Namen.Sprachen`: zwölf Sprachen (de, es, fr, it, en, pt, sv, el, ru, pl, us, br), je 25 Männer- und 25 Frauennamen sowie 12 Stammesnamen; die Listen wurden einmalig aus dem alten Webspiel erzeugt (das Erzeugerskript liegt nicht im Repo) | `Namen.cs` | deutsche Namen wie Hans, Karl, Ingrid, Helga |
| Ziehung | `Namen.Ziehung("de", seed 7)` zieht ohne Wiederholung aus dem deutschen Pool; ist der Pool leer, heißt die Figur „Mann 123“/„Frau 456“ | `SammeltestSzene.Figur()`, `Namen.Ziehung.Naechster()` | 12 verschiedene Namen, bei jedem Szenenbau dieselben (fester Seed) |
| Person | jede Figur der Gruppe „Menschen“ bekommt eine `Person` mit `Name`, `Maennlich` (Mann*, Alt_M, Teen_M, Kind_M, Kleinkind_M) und `Gruppe` (Kind*/Kleinkind* → Kinder, sonst Männer/Frauen) | `SammeltestSzene.Figur()` | `Person.Alle` zählt alle Stammesmitglieder (Minikarte, Hinweise) |
| Namensschild | `TextMesh` (Schrift 64, Zeichengröße 0,016, fett, weiß) 0,12 über der Kopfoberkante (aus den Renderer-Grenzen), dahinter ein zweiter Text in Schwarz (α 0,85, Versatz 0,02/−0,02) als Schatten; keine Schatten im Licht | `Person.Start()` | Name lesbar auch vor hellem Gras |
| Ausrichtung | dreht sich jeden Frame zur Hauptkamera; Größe `clamp(Abstand / 10; 1–4)`, also fern bis viermal größer | `Person.LateUpdate()` | bleibt in jeder Entfernung lesbar |
| Sichtweite | `Sichtweite = 45`: weiter entfernt wird das Schild ausgeblendet | `Person.LateUpdate()` | aus der Flugkamera von weit oben keine Namen |
| Anzeige | Mouse-over auf Männer, Frauen, Kinder in der Statusleiste zählt die Namen der Gruppe alphabetisch auf; der Handwerker-Hinweis nennt die Person („Hans stellt gerade her: Speer“) | `Spielstatus.Hinweistext()`, `Person.NameVon()` | siehe [[Statusleiste]] |
| Stammesname | `Stamm.Name = "der " + Namen.Stammesname("de", 3)` → „Stamm der Mammuts“ im Banner | `SammeltestSzene.Build()` | siehe [[Statusleiste]] |

Namen haben keine Spielwirkung: Rollen, Verbrauch und Zählung hängen weiterhin am Modellnamen (`Stamm.ZaehleMenschen()`).

## Rollen in der Sammel-Testszene

Die 9 Sammler stehen anfangs im Ring mit Radius 1,9 um das Feuer (Winkel aus der Tabelle); Alt_M, Kleinkind_W und Kind_W stehen an eigenen Punkten (Tabelle). Aufgesetzt werden sie von `SammeltestSzene.Build()` (`Holt(...)`, `Steht(...)`, `Streift(...)`). Jeder Sammler bekommt `SammelDauer = dauer · (0,85–1,15)` und `Pause = 1–2 s` zufällig. Die Tabelle zeigt die **Startwerte** aus dem Szenenbau: Schon vor dem ersten Gang wählt jeder Sammler ohne Befehl seine Aufgabe selbst und übernimmt dann Ziele, Dauer, Ertrag und Werkzeug aus der Aufgabenliste von `Befehle` (auch wenn er bei derselben Aufgabe bleibt; bis 13.12.2026 behielt er dabei Ertrag und Werkzeug aus dem Szenenbau, der Holzsammler wartete so ohne Faustkeil, obwohl Totholz-Sammeln keinen braucht).

| Figur | Rolle | Komponente | Ziele (`Ziele`) | Clip bei der Arbeit | Dauer | Tempo (Einh./s) | Ertrag je Gang (`Ertraege`: Menge, Chance) | Ablage (Speicher, [[Lager]]) | Werkzeug (`Braucht`, `Verschleiss`) | Steckteil |
|---|---|---|---|---|---|---|---|---|---|---|
| Frau_01 (20°) | Beerensammlerin | `Sammler` | 5 Beerensträucher des Feldes 1 (7,5, −6) | Sammeln | 4 s | 0,5 | Beeren 3, 100 % | Beerenkorb | – | Korb (LeftHand) |
| Frau_01 (80°) | Beerensammlerin | `Sammler` | 5 Beerensträucher des Feldes 2 (−8, −4,5) | Sammeln | 4 s | 0,5 | Beeren 3, 100 % | Beerenkorb | – | Korb |
| Alt_W (140°) | Pilzsammlerin | `Sammler` | alle Pilze der drei Beerenfelder (bis 6) | Sammeln | 5 s | 0,4 | Pilze 1, 100 % | Pilzkorb | – | Korb |
| Kind_M (200°) | Nüsse sammelndes Kind | `Sammler` | die 5 lagernächsten Laubbäume | Sammeln | 4 s | 0,42 | Nuesse 2, 100 % | Vorratsgrube | – | – |
| Teen_W (260°) | Feuerstein- und Ockersucherin | `Sammler` | die 3 Felsen (`Fels`) | Sammeln | 6 s | 0,48 | Feuerstein 1, 70 %; Ocker 1, 20 % | Werkplatz | – | – |
| Frau_02 (320°) | Wasserträgerin | `Sammler`, `Abstand = 0,7` | 3 Wasserstellen am Flussufer | Knien | 3 s | 0,5 | Wasser 6, 100 % | Wasserschläuche | – | – |
| Mann_01 (50°) | Holzsammler | `Sammler` | die 8 nächsten Bäume zum Holzstapel, die mehr als 5 entfernt sind | Sammeln | 5 s | 0,55 | Holz 3, 100 % | Holzstapel (2,1, −3,6), 4,2 m vom Feuer | `Faustkeile`, 10 % | – |
| Teen_M (110°) | Fischer | `Sammler`, `Abstand = 0,6` | 3 Fischplätze am Seeufer | Stehen | 9 s | 0,5 | Fisch 2, 80 % | Trockengestell | – | Harpune (RightHand) |
| Mann_02 (170°) | Jäger | `Sammler` | 3 Jagdplätze (Rentiere, Wildpferde, Wildschweine) | Jagen | 7 s | 0,6 | Fleisch 3, 100 %; Fell 1, 50 %; Knochen 1, 60 % | Trockengestell | `Speere`, 25 % | Speer (RightHand) |
| Alt_M | Handwerker | `Handwerker` | – (sitzt bei (−1,3, 0,9), Blick zum Feuer) | Knien | je Rezept | – | Rezepte, siehe [[Wirtschaft]] | – | – | – |
| Kleinkind_W | Kleinkind (2–4 Jahre) | `ClipSpieler`, `Begleiter` | startet bei (1,5, −0,7), folgt dann immer einer Frau (siehe Begleiter) | Stehen | – | – | – | – | – | – |
| Kind_W | spielendes Kind (6–11 Jahre) | `Streuner`, `Begleiter` (zählt nicht als Wildtier: der Fackelring lässt es ins Lager, bis 13.12.2026 sperrte er es aus); bis 7 Jahre schaltet der Begleiter das Spielen ab und es folgt einer Frau | Kreis Radius 2,2 um (−2,6, −1,6) | Ruhe: Stehen, Springen (1–3 s) | – | 0,45 | – | – | – | – |

Stammeszählung daraus: 4 Männer (Mann_01, Mann_02, Alt_M, Teen_M), 5 Frauen (2× Frau_01, Frau_02, Alt_W, Teen_W), 3 Kinder (Kind_M, Kind_W, Kleinkind_W).

## Verhalten: Sammler (`Sammler.cs`)

Zustandsfolge (`enum Zustand`): **Hin → Arbeiten → Zurueck → Abladen → (Warten) → Hin …**; nachts **ZumSchlafplatz → Schlafen → Warten → Hin**; beim Umzug **Bauen** (zum Lagerteil gehen, 3,5 s ab- oder aufbauen, [[Strategien]]). Ist das eigene Zelt eingepackt, schläft man am Nachtplatz im Freien. `Tut` liefert den Zustand als Text für Anzeigen.

| Schritt | Was passiert | Auslöser / Werte | Code |
|---|---|---|---|
| Start | Figur wird auf Bodenhöhe gesetzt; ohne `Nachtplatz` gilt `Lager`; `Los()` | `Start()` | `Sammler.Start()` |
| Los | Ist Nacht → `ZumSchlafplatz()`. Fehlt das Werkzeug (`Braucht` gesetzt und `Stamm.Wert(Braucht) < 1`) → Zustand **Warten** 3 s mit Clip Stehen, dann erneut prüfen. Sonst zufälliges Ziel aus `Ziele`; Standpunkt = Ziel + Richtung zum Lager · `Abstand` (0,5; Wasser 0,7; Fisch 0,6) ± 0,2 seitlich; Clip Laufen | `Los()` | `Sammler.Los()` |
| Hin | `Geh(ziel)`: dreht mit `Drehen = 300°/s` zur Richtung aus `Hindernisse.Lenke()`, geht erst los, wenn der Winkel unter 50° ist, mit `Tempo` je Sekunde; Position wird mit `Hindernisse.Schiebe()` aus Kreisen gedrückt und auf Bodenhöhe gesetzt. Erreicht bei Abstand < 0,05; wird der Abstand 2,5 s lang nicht kleiner, sucht er einen neuen Weg, nach dem dritten Neuversuch gilt der Gang als beendet (`Aufgegeben`) | `Geh()` | `Sammler.Geh()` |
| Arbeiten | schaut zum Ziel, spielt `Arbeiten`-Clip für `SammelDauer`; an einem Strauch mit `Vorkommen` wird die Ertragsmenge sofort vom Strauch genommen; „Baum fällen“ löst am Ende die Fällung aus ([[Objekte]]) | `rest = SammelDauer` | `Update()`, Fall Hin → Arbeiten |
| Zurueck | Ablageplatz = `Lager` + Ring 0,6–1,2 zufällig, mit `Schiebe(…, Koerper + 0,2)` aus Feuer und Zelten gedrückt; Clip `Zurueck` (Tragen) | `rest <= 0` | Fall Arbeiten |
| Abladen | `Abliefern()`: je `Ertrag` mit Wahrscheinlichkeit `Chance` `Stamm.Fuege(Schluessel, Menge)`; danach bei `Braucht` mit Wahrscheinlichkeit `Verschleiss` `Stamm.Nimm(Braucht, 1)` (Speer zerbrochen, Faustkeil kaputt); schaut zum Lager, Clip Stehen, wartet `Pause` | Ankunft | `Abliefern()` |
| Warten | zählt `rest` herunter, dann `Los()` | | |
| ZumSchlafplatz | Ziel = `Nachtplatz` + Ring 0,2–0,7, aus Hindernissen gedrückt (`Koerper + 0,3`); Laufen | `Wirtschaft.Nacht` beim `Los()` | `ZumSchlafplatz()` |
| Schlafen | schaut zum Lager, Clip Schlafen; sobald es Tag ist → Warten 1–3 s, dann `Los()` | `!Wirtschaft.Nacht` | Fall Schlafen |

Wer bei Einbruch der Nacht ohne Befehl auf dem Hinweg ist, kehrt sofort um (Wache ans Feuer, sonst schlafen); wer arbeitet, zurückgeht oder ablädt, beendet das erst. Auch Gehen, Stehen und Schlafen prüfen die Nacht in jedem Bild (Abschnitt „Abend und Nacht“). Nacht heißt `Tagesverlauf.Tageslicht < 0,12` ([[Wetter-und-Zeit]]).

**Nachtplätze:** `Nachtplatz()` im Szenenbauer vergibt Plätze im Ring 1,7 um das Feuer bei 35° + n · 33° in der Reihenfolge der Sammler. Der Handwerker schläft, wo er sitzt.

**Ausweichen:** `Koerper = 0,2` (Halbbreite). `Hindernisse.Lenke()` sieht 1,6 Einheiten voraus, wählt die Seite, auf der das Ziel liegt, merkt sich die Seite gegen Flattern und läuft tangential um den Kreis (+0,12 rad Spiel); Wasser zählt für Menschen als Hindernis (`land = true`: Probe 0,9 voraus, Kreis 0,7 + Körper). Ein Hindernis, in dem das Ziel selbst liegt (der Strauch), wird nicht umgangen.

## Wegsuche (`Wegsuche.cs`)

Menschen laufen nicht mehr nur „geradeaus und lokal ausweichen“, sondern suchen vor jedem Gang einen Weg.

| Was | Regel | Werte | Code |
|---|---|---|---|
| Raster | je Körperklasse (0,25-m-Schritte) ein Raster von 0,5 m über dem Gelände; gesperrt sind Zellen in Hindernissen (Kreis + Körperbreite + 0,1) und unter Wasserspiegel + 0,08 | gebaut beim ersten Bedarf, verworfen bei jeder Hindernisänderung (`Hindernisse.Version`) | `Hole()` |
| Suche | A* mit 8 Nachbarn, Ecken werden nicht geschnitten, Oktil-Heuristik; höchstens 40 000 Knoten | | `Finde()` |
| Start/Ziel im Hindernis | nächste freie Zelle im Umkreis von 6 Zellen (Strauch, an den man herantritt); der letzte Wegpunkt ist das echte Ziel | | `FreieZelle()` |
| Durchschlupf | nur wenn die normale Suche scheitert, zweiter Versuch: bis 4 Zellen (2 m) um Start und Ziel darf der Weg durch Zellen gehen, die zwar im Sicherheitsrand liegen, durch die `Hindernisse.Schiebe` den Körper aber noch lässt (0,6 × Körper), nie durch Wasser oder mitten durch einen Strauch: wer zum Pflücken in einen Ring aus Sträuchern gegangen ist, kommt wieder heraus (vorher scheiterten in der großen Welt bis zu 14 von 56 Suchen an einem Strauchring bei (−7; −4,8)) | `Durchschlupf` = 4 | `Finde()`, `Geht()` |
| Fehlschläge | die letzten 30 gescheiterten Suchen mit Start, Ziel, Körper und Grund („Start zu“, „Ziel zu“, „kein Weg“, „zu weit“) für Testmeldungen | | `Wegsuche.Fehlschlaege` |
| Glättung | von jedem Punkt so weit geradeaus wie die Sichtlinie frei ist, nur Eckpunkte bleiben | Abtastung alle halbe Zelle | `Sicht()` |
| Folgen | Wegpunkt gilt ab 0,3 m als erreicht (letzter 0,05 m); `Lenke()` weicht zusätzlich Bewegtem aus | | `Sammler.Geh()` |
| Stocken | 2,5 s ohne Fortschritt → neuer Weg; nach dem dritten Mal gibt der Gang auf (zählt als angekommen) | `Sammler.Aufgegeben` | `Geh()` |
| Zielwahl | `Los()` nimmt nur erreichbare Ziele (bis zu 3 Versuche), sonst 3 s warten; abgeerntete Sträucher und fallende Bäume werden übersprungen | | `Wegsuche.Erreichbar()` |

Tiere nutzen weiterhin nur `Hindernisse.Lenke()` (sie ziehen frei umher, Ziele sind nicht fest).

## Schlafen im Zelt (`Sammler.Zelt`, `Person.ImZelt`)

| Was | Regel | Werte | Code |
|---|---|---|---|
| Zuteilung | der Szenenbauer gibt allen Personen außer dem Handwerker reihum ein Zelt (Kinder zuerst, dann Frauen, dann Männer, innerhalb nach Modellnamen wie `Frau_01`), höchstens 4 je Zelt; Kinder ohne Sammler bekommen es über `Begleiter.Zelt`; wer keins bekommt, schläft wie bisher am Feuer (`Nachtplatz`) | 3 Zelte = 12 Plätze | `SammeltestSzene` |
| Nachts | der Sammler geht zum Eingang (1,4 m vor dem Zelt, Vorderseite zeigt zum Feuer) und legt sich dann versetzt ins Zelt (4 Plätze im Raster 0,5 m) | | `ZumSchlafplatz()`, `InsZelt(true)` |
| Sicherheit | im Zelt ist `Person.ImZelt` gesetzt; Raubtiere übergehen Schlafende im Zelt ([[Tiere]]) | | `Streuner.NaechsterMensch()` |
| Erholung | Verletzte heilen im Zelt mit `HeilungAmFeuer = 0,02`/s, wie am Feuer | | `Person.LateUpdate()` |
| Morgens | tritt die Person vor den Eingang, wartet 1–3 s und nimmt die Arbeit auf | | `InsZelt(false)` |
| Handwerker | schlafen weiterhin an ihrem Platz am Feuer | | |
| Namensschild | im Zelt ausgeblendet (sie lägen übereinander); stattdessen steht **über dem Zelt ein Schild mit den Namen aller, die gerade darin liegen** (einer je Zeile, alphabetisch, alle 0,5 s erneuert, zur Kamera gedreht, wächst mit der Entfernung, ab 45 m aus; leer, wenn niemand drin ist). Kinder zählen zu dem Zelt ihres Begleiters. Das Auswahlfenster des Zelts nennt alle Zugeteilten, auch Kinder mit Zelt über den Begleiter (bis 13.12.2026 fehlten sie, und die Zahl „x/4“ war zu klein) | | `Person.LateUpdate()`, `Zeltschild.cs` |
| Zuteilung | Kinder (unter 12) bekommen zuerst ein Zelt, dann die übrigen nach Namen | | `SammeltestSzene` |

## Alter bestimmt Tempo und Kraft (`Person.Tempofaktor`, `Person.Kraftfaktor`)

| Alter | Tempo | Kraft | Wirkung |
|---|---|---|---|
| Kleinkind (≤ 4) | 40 % | 20 % | folgt der Mutter mit 0,4 Einheiten/s |
| Kind (5–11) | 65 % | 45 % | Nüsse sammeln dauert gut doppelt so lang |
| Jugendlich (12–17) | 90 % | 75 % | |
| Erwachsen (18–39) | 100 % | 100 % | Bezugswert |
| Erwachsen (40–54) | 92 % | 90 % | |
| Alt (≥ 55) | 70 % | 60 % | Holzfällen dauert 10 s statt 6; bringt 2 Holz statt 3 |

Seit 13.12.2026 kommt die Leistung des Körpers dazu ([[Ernaehrung]]): `Person.Tempo = Tempofaktor × Leistung`, `Person.Kraft = Kraftfaktor × Leistung`. Hunger, Müdigkeit und schlechte Verfassung machen also langsamer und schwächer. Gehen: `Sammler.TempoWirksam = Tempo × Person.Tempo`. Arbeiten (Sammeln, Fällen, Jagen, Fischen …): `DauerWirksam = SammelDauer ÷ Person.Kraft`. Schwere Erträge (Holz, Fleisch, Fell): `Menge × Person.Kraft`, mindestens 1; die Trefferchance beim Speerwurf ebenso; Beeren, Pilze, Kräuter, Wasser unverändert. Das Auswahlfenster zeigt „Tempo … %, Kraft … %“ in der Gruppenzeile. Rennen und Jagen der Tiere sind davon unberührt.

## Körper, Hunger, Müdigkeit und Tod (`Koerper.cs`)

Seit 13.12.2026 hat jeder Mensch einen eigenen Körper: Größe und Gewicht nach Alter und Geschlecht, Grundumsatz nach Schofield, Verbrauch nach Tätigkeit, Energie, Fettreserve, Wasser und Müdigkeit. Alles Weitere steht auf der Seite [[Ernaehrung]].

**Feiern** (seit 13.12.2026, Taste F, [[Strategien]]): Die Menschen treffen sich am Totempfahl (sonst am Lagerfeuer), tanzen im Reigen (Clip Springen), singen (Stehen) und beten (Knien), im Takt von 30 s. Das erholt schnell, kostet ein Festmahl mit Opfergabe und stärkt den Zusammenhalt des Stammes (`Stamm.Zusammenhalt`), der Ermüdung und Leistung aller beeinflusst. Im Profil steht dann „Tanzt im Reigen“, „Singt“ oder „Betet zum Totempfahl“.

| Was | Regel |
|---|---|
| Übermüdet | ab Müdigkeit 0,85 legt sich ein Sammler am Tag schlafen (Zelt, sonst Feuer), wenn er auf dem Hinweg ist, wartet oder steht, bis die Müdigkeit unter 0,35 liegt; nicht bei Verteidigen oder Lager, nicht bei einem Befehl |
| Kraftlos | Verfassung unter 0,5: langsamer, nur leichte Arbeit; schwere Arbeit lässt er sofort liegen; keine Wache, kein Verteidigen |
| Am Ende | Verfassung unter 0,25: geht ins Zelt oder ans Feuer und liegt (Zustand `Liegen`, Clip Liegen); Handwerker und Kinder legen sich auf der Stelle hin. Steht wieder auf, sobald es ihm besser geht |
| Tod | Verfassung unter 0,05: liegt, rote Meldung, nach 20 s Grabhügel aus Steinen an der Stelle (`Grab.cs`). Kinder der Toten folgen einer anderen Frau |

## Kinder sind nie allein (`Begleiter.cs`)

| Regel | Umsetzung | Code |
|---|---|---|
| Bis 7 Jahre bei der Mutter | tagsüber folgt das Kind einer Frau des Stammes (nächste erwachsene Frau, bevorzugt mit demselben Zelt): ab 1,6 m Abstand geht es hinterher (Versatz schräg hinter ihr), ab 3,2 m mit 1,6-fachem Tempo; nah bei ihr steht es, schaut zu ihr und hüpft ab und zu. Eigene Komponenten (Sammler, Streuner) sind aus | `Folgt = true`, `Folgen()` |
| Spielen im Lager | ist die Mutter näher als `Lagerweite = 9` m am Lagerfeuer, läuft das Kind ihr nicht nach, sondern spielt im Ring 2,6–4,6 m um das Feuer (nie in der Glut, `Hindernisse.Schiebe`): es läuft zu einem zufälligen Platz, bleibt dort 2–6 s stehen oder hüpft und sucht sich dann den nächsten. Verlässt die Mutter das Lager, folgt es ihr wieder (seit 13.12.2026) | `Spielen()` |
| 8–11 Jahre | spielen oder sammeln tagsüber selbst (Streuner bzw. Sammler bleiben an) | `Folgt = false` |
| Sonnenuntergang bis Sonnenaufgang im Zelt | sobald `Tageslicht < 0,5`, bricht jedes Kind unter 12 ab, geht zum Eingang seines Zelts (zugeteilt; sonst das der Mutter; sonst das nächste) und legt sich hinein (`ImZelt`, sicher vor Raubtieren). Ohne Zelt schläft es neben der Mutter. Morgens tritt es vor den Eingang und folgt wieder bzw. spielt | `Nacht()`, `Aufstehen()` |
| Anzeige | „Spielt im Lager“, „Bei Monika“, „Geht ins Zelt“, „Schläft im Zelt“ im Auswahlfenster | `Text` |

Die Zelte werden Kindern zuerst zugeteilt, dann Frauen, dann Männern (bis 4 je Zelt, Handwerker bleiben am Feuer).

## Abend und Nacht: Kinder und Nachtwache (`Sammler.cs`)

| Regel | Umsetzung | Werte | Code |
|---|---|---|---|
| Kinder abends ins Lager | ab der Abenddämmerung (`Tageslicht < 0,5`) bricht jedes Kind unter 12 seinen Gang ab (außer Heimweg und Abladen) und geht zum Schlafplatz, am besten ins Zelt; es schläft, bis es morgens wieder hell ist (`Tageslicht ≥ 0,5`) | | `Kind`, `Abend` |
| Erwachsene halten abends Wache | Erwachsene (≥ 18) ohne Befehl beginnen am Abend keinen neuen Gang, sondern gehen zum Lager und stehen Wache: Ring 1,4–2,0 m um das Feuer, Blick nach außen, Speer in der Hand, Clip Stehen | | `ZurWache()`, Zustand `Wache` |
| Nachtwache | bei Einbruch der Nacht bleiben `Nachtwachen = 2` Erwachsene (Männer zuerst, dann nach Namen) die ganze Nacht am Feuer; alle anderen gehen schlafen. Der Wachplatz ist immer der Ring 1,4–2,0 m um das Lagerfeuer, auch für den Holzsammler, dessen Ablageplatz der Holzstapel ist (bis 13.12.2026 hielt er dort Wache, 5,5 m vom Feuer und damit außerhalb des Feuerschutzes). Wer als Wache eingeteilt ist, geht auch dann ans Feuer, wenn ihn die Nacht stehend, gehend oder schon schlafend antrifft (bis 13.12.2026 schlief er dann die ganze Nacht). Wer nachts ohne Befehl noch auf dem Hinweg zu einem Strauch, Baum oder Jagdplatz ist, bricht ab und geht ans Feuer (Wache) oder schlafen. Heimkehrer mit Beute laden erst ab. Morgens nimmt die Wache die Arbeit wieder auf | 2 Wächter | `Wachen()`, `Waechter` |
| Befohlene | wer einen Befehl hat, arbeitet bis zur Nacht weiter (wie bisher) | | `Befohlen` |

## Selbstständiges Handeln (`Sammler.WaehleSelbst()`, `Stamm.Zentrum`)

Wer keinen Befehl hat, handelt selbst: vor jedem Gang wählt der Sammler die Aufgabe, die den knappsten Vorrat des Stammes auffüllt, mit dem, was er in Reichweite des Stammeszentrums vorfindet.

| Was | Regel | Werte | Code |
|---|---|---|---|
| Zentrum des Stammes | Schwerpunkt aller Mitglieder und der Lagerplätze (Lagerfeuer, Zelte), jede Sekunde neu berechnet | | `Stamm.RechneZentrum()`, `Lagerplaetze` |
| Reichweite | tags `Tagesradius = 22 · √S` m vom Zentrum, ab der Abenddämmerung (`Tageslicht < 0,5`) nur noch `Nachtradius` = Sichtweite des Stammes (`12 · √S`); Ziele außerhalb werden nicht gewählt, ein laufender Gang wird zu Ende gebracht | kleine Welt 22 m / 12 m, große 31 m / 17 m | `Stamm.Radius` |
| Füllstand | je Posten `Wert / Obergrenze` + 0,15 für jedes andere Mitglied, das diese Aufgabe gerade hat (verteilt die Leute) | | `WaehleSelbst()` |
| Dringlichkeit | reicht das Wasser im Lager weniger als einen Tag (Tagesbedarf des Stammes in Litern), sinkt der Füllstand von Wasser holen um bis zu 0,35; reichen alle Lebensmittel weniger als einen Tag (in kcal), sinkt der Füllstand jeder Nahrungsaufgabe um bis zu 0,25. So gehen mehr Menschen Wasser holen, wenn es knapp wird | seit 13.12.2026 | `WaehleSelbst()` |
| Kraftlos | wer kraftlos ist, wählt nur leichte Arbeit (Beeren, Pilze, Kräuter, Nüsse, Wasser, Fischen) | | [[Ernaehrung]] |
| Auswahl | der niedrigste Füllstand gewinnt, wenn es Ziele in Reichweite gibt und das Werkzeug da ist (Faustkeil zum Fällen, Speer zur Jagd); die laufende Aufgabe bleibt, solange ihr Füllstand höchstens 0,2 über dem besten liegt | | `Befehle.Selbstwahl` |
| Kandidaten | Beeren (Beerenstrauch), Pilze, Nüsse (Laubbaum), Holz sammeln (Totholz, Baumstumpf), Baum fällen, Feuerstein (Fels, Stein), Wasser (Marke Wasserstelle), Fisch (Marke Fischplatz), Fleisch (Marke Jagdplatz). Kräuter nur auf Befehl | bis zu 6 Ziele, nächste zuerst | `Befehle.ZieleIn()` |
| Kinder | unter 12 Jahren keine Aufgaben mit Werkzeug und keine Jagd | | |
| Befohlene | ein Befehl ([[Steuerung]]) setzt `Befohlen`; die Aufgabe bleibt, bis ein neuer Befehl kommt. Nach „gehen“ wartet die Person `Wartezeit = 15` s am Ort und handelt dann wieder selbst | | `Befohlen`, `Zustand.Steht` |
| Werkzeug fehlt | wer eine Werkzeugaufgabe hat und das Werkzeug ist aus, wartet am Lager 3 s und wählt dann neu (Selbstständige nehmen eine andere Aufgabe) | | `Los()` |

## Verhalten: Handwerker (`Handwerker.cs`)

Zustandsfolge: **Warten (Stehen) → Arbeiten (Knien, Zutaten entnommen) → Ergebnis einlegen → Pause → Warten …**; nachts **Schlafen**, sobald kein Stück in Arbeit ist.

| Schritt | Werte | Code |
|---|---|---|
| Rezeptwahl | unter `Rezepte.Alle` das machbare Rezept (alle Zutaten vorhanden) mit größter Not `1 − Bestand/Soll`; Not ≤ 0 (Soll erreicht) wird übersprungen; nichts machbar → 3 s warten | `Handwerker.Update()` |
| Beginn | Zutaten werden sofort entnommen (`Stamm.Nimm`), `Aktuell` = Rezeptname, Dauer = `Dauer · (0,85–1,15)`, Clip Knien | |
| Ende | `Stamm.Fuege(Ergebnis, Menge)`, Clip Stehen, `Pause = 2 s` | |
| Nacht | läuft ein Rezept, wird es zu Ende gearbeitet; dann Clip Schlafen, bis es Tag wird; morgens Stehen und `Pause` | `Wirtschaft.Nacht` |

Rezepte, Soll-Mengen und Zutaten stehen in [[Wirtschaft]]. Die Statusleiste zeigt „<Name> stellt gerade her: <Rezept>“ über `Handwerker.Aktuell` ([[Statusleiste]]).

## Werkzeugbedarf und Verschleiß

| Rolle | Braucht | Verschleiß je Gang | Folge |
|---|---|---|---|
| Holzsammler (Mann_01) | `Faustkeile` ≥ 1 | 10 % | Nur für „Baum fällen“. Ohne Faustkeil wählt er selbstständig „Holz sammeln“ (Totholz, Baumstümpfe, 2 Holz, ohne Werkzeug); das Fällen per Befehl wartet am Lager (3-s-Takt) |
| Jäger (Mann_02) | `Speere` ≥ 1 | 25 % | Ohne Speer wartet er am Lager; der Handwerker muss Speere nachmachen (1 Holz + 1 Klinge) |
| alle anderen | – | – | Körbe werden hergestellt (Soll 8), aber von niemandem gebraucht (`Braucht` leer) |

Der Verschleiß wird erst beim Abliefern gewürfelt; der Gang bringt also noch seinen Ertrag, auch wenn das Werkzeug dabei zerbricht. Startbestände: Faustkeile 2, Speere 4 ([[Statusleiste]]).

## Verletzung und Heilung (`Person.cs`)

| Was | Regel | Werte |
|---|---|---|
| Biss | ein Raubtierangriff ([[Tiere]]) erhöht `Verletzung` (0 … 1) um den `Schaden` der Art (Wolf 0,20, Höhlenbär 0,45, Höhlenlöwe 0,35, Säbelzahnkatze 0,40), zählt `Person.Angriffe` hoch und meldet „Name wurde von Art angegriffen“ an `Stamm.Meldungen` | `Verletze()` |
| Heilung | beginnt 10 s nach dem letzten Angriff: fern vom Feuer `Heilung = 0,004`/s, im Umkreis von 4,5 m um ein brennendes Feuer `HeilungAmFeuer = 0,02`/s (ein Wolfsbiss heilt am Feuer in 10 s, ein Bärenhieb in 23 s) | `LateUpdate()` |
| Verfassung | seit 13.12.2026 ein Mix aus Kraft, Energie und Müdigkeit mal Lebensfaktor ([[Ernaehrung]]); die Verletzung senkt Kraft und Lebensfaktor. Eine Verletzung von 1 allein heißt „Am Ende“, nicht Tod. Der Text nennt Stufe und Gründe: „, hungert“/„, hungrig“, „, verdurstet fast“/„, durstig“, „, müde“, „, verletzt“ ab Verletzung 0,3. Bis 13.12.2026: `1 − Verletzung`, −0,4 bei Hunger, −0,3 bei Durst, −0,1 ab 55, −0,05 bis 4 Jahre | `Verfassung()`, `VerfassungText()` |
| Schwer verletzt | ab Verletzung 0,5 lässt ein Sammler die Arbeit liegen: Zustand `Erholen`; hat der Stamm Kräuter, wird 1 verbraucht und die Verletzung sinkt sofort um 0,2; geht bis 1,6 m ans Lagerfeuer (`Feuerplatz`, auch der Holzsammler, dessen Ablage der Holzstapel ist; bis 13.12.2026 ging er dorthin, außerhalb der schnellen Heilung), sitzt (Clip Sitzen, sonst Stehen) und prüft alle 2 s; unter 0,2 geht es weiter (nachts zur Wache oder zum Schlafplatz). Eine schwer verletzte Wache bleibt auf ihrem Platz am Feuer und heilt dort (bis 13.12.2026 pendelte sie zwischen Erholen und Wache und verbrauchte bei jedem Wechsel ein Kraut). Im Auswahlfenster steht „Erholt sich am Feuer“ | `Sammler.Los()`, `Zustand.Erholen` |
| Folgen | ein Raubtier tötet nicht direkt; schwere Verletzung senkt die Verfassung, zusammen mit Hunger, Durst oder Müdigkeit kann sie zum Tod führen („den Wunden erlegen“, [[Ernaehrung]]). Handwerker arbeiten verletzt weiter, aber langsamer | |

## Menschen und Tiere

Menschen sind für `Streuner` **Beute-Scheucher und Raubtier-Opfer**: `Streuner.Menschen` zeigt auf das Elternobjekt „Menschen“; Beutetiere fliehen, wenn ein Mensch näher als `Scheu` kommt, Raubtiere (Wolf, Höhlenbär, Höhlenlöwe, Säbelzahnkatze) jagen Menschen in ihrer `Jagdweite`, brechen aber ab, wenn der Mensch näher als `Feuerschutz = 4,5` an einem brennenden Feuer steht. Ein Biss verletzt (siehe oben); allein tötet er nicht. Einzelheiten in [[Tiere]].

## Unklar

- Der Statusleisten-Text sagt „Kinder: sammeln Nüsse, suchen Feuerstein“, die Feuersteinsucherin ist aber `Teen_W` und zählt als Frau.
- Der Jäger „jagt“ an festen Jagdplätzen; die Herden dort fliehen vor ihm, aber kein Tier wird getötet oder entfernt. Fleisch, Fell und Knochen entstehen allein aus den `Ertraege`-Wahrscheinlichkeiten. **Entschieden 13.12.2026:** getötete Tiere kommen ins Lager und werden dort zu Fleisch, Fell, Leder … verarbeitet ([[Unklar]] U-08, noch nicht eingebaut).
