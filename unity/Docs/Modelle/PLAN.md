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
| Nadelbaum_02, Laubbaum_02 (Varianten per `--seed`) | | ⬜ später, wenn die Welt sie braucht |

## 2. Pflanzen (`Assets/Landschaft/Pflanzen`) ✅
| Modell | Spiel | Status |
|---|---|---|
| Busch_01 | `Bush` | ✅ Jz |
| Beerenstrauch_01 (rot), _02 (blau) | `Bush` mit Beeren | ✅ Jz |
| Pilze_01 Steinpilz, _02 Pfifferling, _03 Fliegenpilz | `Mushroom` | ✅ |
| Gras_01 Büschel, Gras_02 Blumenwiese | `GrassTuft`, `Flowers` | ✅ Jz |
| Kraut_01 | `Herb` | ✅ Jz |
| Trockengras_01 (Steppe/Savanne) | `DryGrass` | ⬜ |
| Schilf_01 (Ufer) | `Reeds` | ⬜ |
| Kaktus_01, _02 (Wüste) | `Cactus` | ⬜ |
| Farn_01, Seerosen_01 | neu | ⬜ |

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

## 5. Wasser und Ufer (`Assets/Landschaft/Wasser`) ⬜
| Modell | Hinweis |
|---|---|
| Wasserfläche (Fluss, See) | eher Shader/Material mit Vertex-Farbe statt Modell; Wellen-Facetten per Script |
| Wasserfall_01 (Terrassenstufe) | neu, passt zum terrassierten Gelände |
| Fisch_01–03 (Forelle, Lachs, Hecht) | `Fish` |
| Eisfläche, Eiszapfen (Winter) | Farbwechsel der Wasserfläche |

## 6. Tiere (`Assets/Landschaft/Tiere`) ⬜
Ein Skript pro Tier, Posen als getrennte Meshes (stehend, laufend) oder später Rig.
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

## 7. Menschen (`Assets/Landschaft/Menschen`) ⬜
Grundfigur 0,68 hoch, Fellkleidung, Gürtel in Spielerfarbe (eigenes Material `Spielerfarbe`).
| Figur | Hinweis |
|---|---|
| Sammlerin / Sammler mit Korb | `Human`, Rolle Sammeln |
| Jäger mit Speer, mit Bogen, mit Speerschleuder | Waffen als Steckteile |
| Fischer mit Harpune | |
| Häuptling mit Federband | |
| Kind | 0,45 |
| Schamane mit Maske | neu |
| Posen: stehen, gehen, tragen, werfen, sitzen am Feuer | erst Meshes, später Animationen |

## 8. Lager und Bauten (`Assets/Landschaft/Lager`) ⬜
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

## 9. Werkzeuge, Waffen, Rohstoffe (`Assets/Landschaft/Gegenstaende`) ⬜
Kleine Modelle für Figuren-Hände, Lagerplätze und Ressourcen-Symbole.
| Modell |
|---|
| Faustkeil, Steinbeil, Klinge, Schaber, Knochennadel |
| Speer, Speerschleuder, Bogen mit Pfeil, Keule, Schleuder |
| Harpune, Reuse, Angel |
| Korb, Lederbeutel, Fellbündel, Fleischstück, Fisch, Beerenkorb, Nüsse, Honigwabe |
| Fackel, Feuerbohrer, Zunder |

## 10. Heilige Orte (`Assets/Landschaft/Heilig`) ⬜
| Modell | Spiel |
|---|---|
| Steinkreis_01, Monolith_01, Stonehenge_01 | `Steinkreis`, `Monolith`, `Stonehenge` (bestehende Props) |
| Opferstein_01, Heiliges Feuer, Höhlenmalerei (Wandstück) | neu |
| Hünengrab_01, Menhir-Reihe | spätere Epoche |

## 11. Gelände und Effekte ⬜
| Element | Hinweis |
|---|---|
| Kachel-Terrassen mit Erdkante | kommt aus `TerrainBuilder`, braucht nur Farbpalette |
| Biom-Übergänge, Schnee-Decke | Vertex-Farben |
| Rauch, Funken, Blätter, Schneeflocken | Partikel in Unity, keine Modelle |
| Nebel des Krieges | Shader |

## Reihenfolge
1. ✅ Bäume → ✅ Sträucher → ✅ Pilze/Gras/Kraut → ✅ Totholz
2. ✅ Steine, Felsen, Vulkan
3. ⬜ restliche Pflanzen (nächster Schritt) (Trockengras, Schilf, Kakteen, Farn)
4. ⬜ Lager: Lagerfeuer, Totem, Zelt, Holzstapel (die Props, die das Spiel schon hat)
5. ⬜ Menschen (Grundfigur, dann Rollen)
6. ⬜ Tiere (erst die, die das Spiel hat: Mammut, Wisent, Rentier, Hirsch, Riesenhirsch, Hase, Höhlenlöwe, Bär, Wolf, Fisch)
7. ⬜ Gegenstände, heilige Orte, Wasser/Wasserfall
8. ⬜ Umschalter in `WorldStreamer`/`PropPlacer`: FBX-Prefabs statt Voxel je `PropKind`
9. ⬜ Animationen für Menschen und Tiere (Rig in Blender per Skript, Export mit Clips)
