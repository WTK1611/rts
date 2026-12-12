# Plan: alle 3D-Modelle für „Jäger und Sammler“ (Unity, Low Poly)

Stand: 12.12.2026. Alle Modelle entstehen per Skript mit Blender als Python-Modul (bpy),
nur Farben, keine Texturen, Ursprung am Fuß, 1 Einheit = 1 Kachel, Mensch 0,68.
Jahreszeiten wo sinnvoll nur über Farben (gleiche Geometrie), sonst ein zweites Mesh.
Jedes Modell: `.fbx` für Unity, `.obj`/`.mtl`, `.farben.json`, `.blend`, Vorschaubild,
Abschnitt in `README.md`. Die Schauszene in Unity baut sich bei neuen FBX von selbst neu.

Legende: ✅ fertig · 🔧 in Arbeit · ⬜ offen · Jz = vier Jahreszeiten

## 1. Bäume (`Assets/Landschaft/Baeume`) ✅
| Modell | Spiel | Status |
|---|---|---|
| Nadelbaum_01 | `TreeConifer` | ✅ Jz |
| Laubbaum_01 | `TreeDeciduous` | ✅ Jz (Winter kahl, Schneehauben) |
| Mammutbaum_01 | `Sequoia` | ✅ Jz |
| Nadelbaum_02/03, Laubbaum_02/03 (Varianten per `--seed 2`, `--seed 3`) | | ✅ Jz; Nadelbaum-Varianten höher/schlanker bzw. breiter, Laubbaum mit anderer Krone |

## 2. Pflanzen (`Assets/Landschaft/Pflanzen`) ✅
| Modell | Spiel | Status |
|---|---|---|
| Busch_01 | `Bush` | ✅ Jz |
| Beerenstrauch_01 (rot), _02 (blau) | `Bush` mit Beeren | ✅ Jz |
| Pilze_01 Steinpilz, _02 Pfifferling, _03 Fliegenpilz | `Mushroom` | ✅ |
| Gras_01 Büschel, Gras_02 Blumenwiese | `GrassTuft`, `Flowers` | ✅ Jz |
| Kraut_01 | `Herb` | ✅ Jz |
| Trockengras_01 (Steppe/Savanne) | `DryGrass` | ✅ |
| Schilf_01 (Ufer) | `Reeds` | ✅ |
| Kaktus_01, _02 (Wüste) | `Cactus` | ✅ |
| Farn_01, Seerosen_01 | neu | ✅ |

## 3. Totholz (`Assets/Landschaft/Totholz`) ✅
| Modell | Status |
|---|---|
| Baumstumpf_01 klein, Baumstumpf_02 groß mit Wurzeln | ✅ Jz |
| Totholz_01 umgefallener Stamm mit Wurzelteller, Totholz_02 abgebrochen mit Aststummeln | ✅ Jz |
| Totbaum_01 stehender toter Baum | ✅ Jz |

## 4. Steine und Felsen (`Assets/Landschaft/Steine`) ✅
| Modell | Spiel |
|---|---|
| Stein_01–03 (Feldsteine, drei Größen) ✅ | `Stone` |
| Kiesel_01 (Gruppe) ✅ | `Pebbles` |
| Fels_01–02 (Felsblöcke mit Moos) ✅, Felsplateau_01 (Kante) ✅ | `Felsen`-Biom |
| Feuerstein_01 (Rohstoff, Abbaustelle) ✅ | neu (Werkzeuge) |
| Vulkan_01 ✅ | `Volcano` |

## 5. Wasser und Ufer (`Assets/Landschaft/Wasser`) ✅
| Modell | Hinweis |
|---|---|
| Wasserfläche_01 (1×1), Wasserfläche_04 (4×4) | Facetten-Netz je Jahreszeit, Winter = Eis |
| Wasserfall_01 (Terrassenstufe) | neu, passt zum terrassierten Gelände |
| Fisch_01–03 (Forelle, Lachs, Hecht) | `Fish`; Skelett Root/Body/Tail, Clips Schwimmen, Springen |
| Eisfläche, Eiszapfen_01 (Winter) | Farbwechsel der Wasserfläche, Eiszapfen als Steckteil |
| Geysir_01 (Sinterterrasse, Fontäne, Dampf als Partikel) | neu, Geländeobjekt; in allen Jahreszeiten gleich (ein Mesh, keine Jz-Varianten) |

## 6. Tiere (`Assets/Landschaft/Tiere`) ✅
Ein Skript `tiere.py` für alle Tiere: Skelett (Root, Hips, Spine, Neck, Head, Tail, 4 Beine à 3 Knochen; Mammut mit Rüsselknochen) und Clips Stehen, Laufen, Rennen, Fressen, Liegen, Angriff; Vögel mit Flügelknochen und Clips Stehen, Laufen, Fliegen. Winterfell als Farbwechsel (`Tiere_Jahreszeiten.farben.json`).
| Tier | Spiel | Maß (Höhe) |
|---|---|---|
| Mammut (mit Kalb) | `Mammoth` | 1,45 |
| Wollnashorn | neu | 1,1 |
| Wisent, Auerochse | `Bison` | 1,0 |
| Rentier, Hirsch, Riesenhirsch | `Reindeer`, `Deer`, `Megaloceros` | 0,8 / 0,8 / 1,2 |
| Wildpferd | neu | 0,9 |
| Wildschwein | neu | 0,5 |
| Hase | `Hare` | 0,2 |
| Höhlenlöwe, Säbelzahnkatze | `CaveLion` | 0,7 |
| Höhlenbär | `Bear` | 0,9 |
| Wolf, Hund | `Wolf` | 0,5 |
| Biber, Otter (ersetzen `Alligator` am Fluss) | neu | 0,2 |
| Steinadler, Gänse, Enten | neu | 0,3 |

## 7. Menschen (`Assets/Landschaft/Menschen`) ✅
Eine **Grundfigur** als Baukasten (Kopf, Rumpf, Arme, Beine, Haar, Bart, Fellkleidung, Gürtel in
Spielerfarbe mit eigenem Material `Spielerfarbe`), aus der per Skript **Mann und Frau in sieben
Altersklassen** entstehen. Die Proportionen ändern sich mit dem Alter (Kinder haben große Köpfe und
kurze Beine, Alte sind gebeugt), nicht nur die Größe. Erwachsener 0,68 hoch (Maßstab des Spiels).

Das Spiel kennt bisher nur Kind / Erwachsen / Alt (`growth.childAgeSec` 240 s, `oldThresholdSec`
1440 s, `maxAgeSec` 1920 s) und `gender` m/f. Die feineren Stufen leiten sich aus `ageSec` ab;
die Spanne je Stufe steht unten als Vorschlag (Anteil am Lebensalter, Sekunden bei Standardwerten).

| Altersklasse | Spielalter (Vorschlag) | Höhe | Proportionen / Merkmale | Mann | Frau |
|---|---|---|---|---|---|
| Baby | 0–3 % (0–60 s) | 0,22 | wird getragen (Tragetuch am Rücken / auf dem Arm der Mutter), großer Kopf, Fellbündel | `Baby_01` | `Baby_01` (gleiche Figur, ohne Geschlecht) |
| Kleinkind | 3–7 % (60–130 s) | 0,32 | breiter Stand, Kopf ⅓ der Höhe, kurze Arme, Fellhemdchen | `Kleinkind_M` | `Kleinkind_W` |
| Kind | 7–12,5 % (130–240 s) | 0,45 | schlank, Kopf ¼ der Höhe, kurzes Haar / Zöpfe, Spielzeug (Stock, kleiner Korb) | `Kind_M` | `Kind_W` |
| Teen | 12,5–20 % (240–385 s) | 0,60 | lang und schmal, erste Werkzeuge (Speer kürzer, Korb), kein Bart | `Teen_M` | `Teen_W` |
| Erwachsen | 20–50 % (385–960 s) | 0,68 | Grundfigur, kräftig, volle Fellkleidung, Werkzeuge der Rolle | `Mann_01` | `Frau_01` |
| Mittleres Alter | 50–75 % (960–1440 s) | 0,67 | etwas breiter, Bart länger / Haar hochgesteckt, erste graue Strähnen (eigenes Material `Haar_Grau`) | `Mann_02` | `Frau_02` |
| Alt | 75–100 % (1440–1920 s) | 0,62 | gebeugt, Stock, graues / weißes Haar, langer Bart, Umhang aus Fell | `Alt_M` | `Alt_W` |

Mann und Frau unterscheiden sich in Schulter- und Hüftbreite, Haartracht (Zöpfe, langes Haar,
Haarband) und Kleidung (Frau: längeres Fellkleid mit Gürtel, Mann: Fellhemd und Beinkleid),
dazu Bart nur beim Mann ab Erwachsen. Hautton (4 Stufen) und Haarfarbe (schwarz, braun, rot,
blond, grau) kommen wie bisher aus `HumanLook` und sind reine Farbwechsel.

**Rollen als Steckteile** (an jede erwachsene Figur, teils an Teen): Korb (Sammeln), Speer, Bogen,
Speerschleuder (Jagd), Harpune (Fischen), Federband (Häuptling), Maske und Stab (Schamane), Stock
(Alt), Tragetuch mit Baby (Mutter). Die Steckteile sind eigene FBX mit gemeinsamem Ankerpunkt.

| Figur / Teil | Hinweis |
|---|---|
| Grundfigur Mann / Frau, je 7 Altersklassen | 14 Figuren aus einem Skript `menschen.py`, Parameter je Alter |
| Steckteile: Korb, Speer, Bogen, Speerschleuder, Harpune, Keule, Federband, Maske, Stab, Stock, Fackel, Tragetuch | `ToolKind` erweitern |
| Skelett | 20 Knochen (Root, Hips, Spine, Chest, Neck, Head, Schulter/Ober-/Unterarm/Hand, Ober-/Unterschenkel/Fuß je Seite), starre Zuordnung je Körperteil; Baby mit Root/Hips/Head |
| Animationsclips (in jeder FBX) | Stehen, Laufen, Rennen, Knien, Liegen, Schlafen, Jagen, Springen, Tragen, Sammeln, Kämpfen; Baby: Stehen, Liegen, Schlafen |
| Jahreszeiten | nur Kleidung: Sommer leichtes Fell, Winter Kapuze und Umhang (Farbwechsel plus Steckteil Umhang) |

Umgesetzt: Grundfigur Mann/Frau, alle Altersklassen, Steckteile und die elf Clips kommen aus
`menschen.py`; Unity liest die Clips als `<Figur>_Rig|<Clip>`. Die Schauszene zeigt die 14 Figuren als Reihe nach Alter,
Mann und Frau nebeneinander, der Mensch-Platzhalter entfällt dann.

## 8. Lager und Bauten (`Assets/Landschaft/Lager`) ✅
| Modell | Spiel |
|---|---|
| Lagerfeuer_01 (Steinkreis, Holz, Flamme klein/mittel/groß) | `Campfire`, `Flame*` |
| Totem_01–03 (wächst mit dem Stamm) | `Totem` |
| Zelt_01 (Felle über Stangen), Windschirm_01 | `Tent` |
| Holzstapel_01 | `LogPile` |
| Trockengestell (Fleisch, Felle), Kochgrube, Vorratsgrube | neu |
| Mammutknochenhütte_01, Grubenhaus_01, Langhaus_01 (späte Stufen) | neu |
| Höhleneingang_01, Abri_01 (Felsüberhang) | neu, Geländeobjekt |
| Einbaum_01 | neu |

## 9. Werkzeuge, Waffen, Rohstoffe (`Assets/Landschaft/Gegenstaende`) ✅
Kleine Modelle für Figuren-Hände, Lagerplätze und Ressourcen-Symbole.
| Modell |
|---|
| Faustkeil, Steinbeil, Klinge, Schaber, Knochennadel |
| Speer, Speerschleuder, Bogen mit Pfeil, Keule, Schleuder |
| Harpune, Reuse, Angel |
| Korb, Lederbeutel, Fellbündel, Fleischstück, Fisch, Beerenkorb, Nüsse, Honigwabe |
| Fackel, Feuerbohrer, Zunder, Feuerstein-Knolle, Ocker |

## 10. Heilige Orte (`Assets/Landschaft/Heilig`) ✅
| Modell | Spiel |
|---|---|
| Steinkreis_01, Monolith_01, Stonehenge_01 | `Steinkreis`, `Monolith`, `Stonehenge` (bestehende Props) |
| Opferstein_01, Heiliges Feuer, Höhlenmalerei (Wandstück) | neu |
| Hünengrab_01, Menhir-Reihe | spätere Epoche |

## 11. Gelände und Effekte ✅ (Spielcode, keine Modelle)
| Element | Stand |
|---|---|
| Kachel-Terrassen mit Erdkante | ✅ kommt aus `TerrainBuilder` (Voxel-Boden bleibt), Farbpalette je Jahreszeit über `VoxelMaterials.SetSeason` |
| Biom-Übergänge, Schnee-Decke | ✅ Vertex-Farben im Boden-Mesh, Jahreszeiten-Blend in `DayNightCycle` |
| Rauch, Funken | ✅ Rauchsäule als Partikelsystem am Lagerfeuer (`Landschaft.Partikel.Rauch`), Funken wie bisher in `CampfireView` |
| Blätter, Blüten, Schneeflocken | ✅ `Landschaft/Scripts/WetterEffekte.cs`: Partikel um den Kamerafokus, Herbst Laub, Frühling Blüten, Winter Schnee |
| Nebel des Krieges | ✅ einfache Fassung je Chunk in `JaegerUndSammler/Scripts/Runtime/NebelDesKrieges.cs` (Unerkundetes unsichtbar, Erkundetes abgedunkelt per MaterialPropertyBlock, kein eigener Shader); feinere Fassung je Kachel als Shader später mit der Server-Anbindung |

## Reihenfolge
1. ✅ Bäume → ✅ Sträucher → ✅ Pilze/Gras/Kraut → ✅ Totholz
2. ✅ Steine, Felsen, Vulkan
3. ✅ restliche Pflanzen (Trockengras, Schilf, Kakteen, Farn, Seerosen)
4. ✅ Lager und Bauten (Lagerfeuer, Totem, Zelt, Holzstapel, Gestelle, Gruben, Hütten, Höhle, Abri, Einbaum)
5. ✅ Menschen (Grundfigur mit Skelett, Baby bis Alt, Rollen als Steckteile, elf Animationsclips)
6. ✅ Tiere (alle 21 des Plans, mit Skelett und Clips)
7. ✅ Wasser/Wasserfall/Fische/Geysir → ✅ Gegenstände → ✅ heilige Orte
8. ✅ Umschalter in `WorldStreamer`/`PropPlacer`/`CampfireView`: FBX-Prefabs statt Voxel je `PropKind`
   über den Katalog `Assets/Landschaft/Resources/LandschaftModelle.asset` (Menü **Landschaft → Modellkatalog
   für das Spiel erzeugen**, wird mit der Schauszene mitgebaut); Zuordnung in `JaegerUndSammler/Scripts/Runtime/LandschaftZuordnung.cs`,
   Schalter `WorldStreamer.fbxModelle`, Jahreszeiten-Tausch über `WorldStreamer.SetSeason`
9. ✅ Animationen für Menschen, Tiere und Fische (Rig in Blender per Skript, Export mit Clips in der FBX)
