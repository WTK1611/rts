# Regeln des alten Webspiels (zum Vergleich)

Diese Seite beschreibt das alte Browser-Spiel (Phaser-Client in `src/`, autoritativer Node-Server in `server/`, geteilte Logik in `shared/`); die Regeln der Unity-3D-Version stehen in den anderen Kapiteln ([[Start]], [[Welt]], [[Menschen]], [[Tiere]], [[Wirtschaft]], [[Statusleiste]], [[Wetter-und-Zeit]], [[Steuerung]]). Alle Zahlen sind die Standardwerte aus dem Code (`shared/protocol.ts`, `server/balancing.ts`, `server/sim.ts`, `shared/worldgen.ts`); fast alle Spielwerte sind zur Laufzeit über `server/balancing.ts` änderbar (Schlüssel in Backticks, z. B. `hunt.range`). Wo `docs/*.md` oder README dem Code widersprechen, gilt der Code (siehe [Unklar](#unklar)).

## Überblick

| Regel | Wert | Quelle |
|---|---|---|
| Spielart | Mehrspieler-RTS in der Steinzeit, eine dauerhaft laufende Welt, isometrisch | `README.md` |
| Spieler | `MAX_PLAYERS = 10` Slots; Standard 5 KI-Stämme (`BOT_COUNT`, Umgebungsvariable `RTS_BOT_COUNT`); ein weiterer Mensch verdrängt bei vollem Server den kleinsten KI-Stamm | `shared/protocol.ts`, `server/index.ts` |
| Ziel | überleben, wachsen, Stamm teilen; Wertung am Ende: `score = round(Zeit in s + gesammelt · 5 + größte erreichte Stammesgröße · 30)` (`maxTribeSize`) | `computeScore` in `src/scenes/GameScene.ts` |
| Kein PvP | Stämme greifen sich nicht an; sie tauschen nur Frauen aus (siehe unten) | `server/sim.ts` |
| Sieg | wenn mindestens zwei Stämme aktiv sind und alle denselben Ursprungsstamm (`tribeOrigin`) haben, also alle durch Teilung aus einem Stamm entstanden | `Sim.winnerOrigin` |
| Niederlage | der eigene Stamm hat 0 Mitglieder; Game-Over-Anzeige nach 2,4 s, Punktzahl wird an die Bestenliste geschickt | `GameScene.checkGameOver` |

## Welt und Karte

| Regel | Wert | Code |
|---|---|---|
| Größe | unendlich; jede Kachel (Tile, `i`, `j`) ist eine reine Funktion von Seed und Koordinate (`hash3`, Value-Noise, fBm) | `shared/worldgen.ts` |
| Seed | beim Serverstart zufällig `(Date.now() ^ Zufall) >>> 0`; Neustart = neue Welt | `server/index.ts` |
| Tiere und Vulkane | nur in einem Quadrat `±animals.spawnRadius = 200` Tiles um den Ursprung angelegt | `server/balancing.ts`, `Sim.spawnAnimals`, `scanVolcanoes` |
| Höhe | `elevationAt`: 4 Oktaven fBm, Frequenz 0,03; Wasser unter `WATER_LEVEL = 0,30`; Höhe nur optisch, `MAX_TERRAIN_HEIGHT_PX = 72` | `worldgen.ts` |
| Pfade | A* auf dem Tile-Raster, Walkability als Callback | `shared/pathfinding.ts` |
| Chunks (Client) | 16 × 16 Tiles | `CHUNK_SIZE` in `GameScene.ts` |

### Biome (`biomeRaw`)

| Biom | Entstehung | Begehbar | Besonderheit |
|---|---|---|---|
| `lake` | Höhe < 0,30 | nein (im Winter ja) | Fische, Haie, Wale (tief: Höhe < 0,18) |
| `river` | Flussmaske `|Noise − 0,5| < 0,025` und Höhe < 0,62 | nein (im Winter ja) | immer flach |
| `gebirge` | Höhe > 0,85 | nein | – |
| `lava` | Höhe 0,72–0,85 und Lava-Noise > 0,62 | nein | – |
| `felsen` | Höhe 0,72–0,85 sonst | ja | Stein 12 %, Vulkane |
| `canyon` | trocken (Temperatur > 0,58, Feuchte < 0,5) und Rinnen-Noise < 0,022 | ja | Stein 9 % |
| `wueste` | Temperatur > 0,58, Feuchte < 0,38 | ja | Kakteen 5 %, Stein 6 % |
| `savanne` | Temperatur > 0,58, Feuchte 0,38–0,6 | ja | Stein 5 % |
| `wald` | Temperatur > 0,58 und Feuchte ≥ 0,6, oder Feuchte > 0,6 | ja | Bäume, Pilze 6 %, Kräuter 0,8 %, Stein 3 % |
| `wiesen` | Rest | ja | Büsche 4,5 %, Pilze 2,5 %, Kräuter 0,4 %, Stein 4 % |

### Spawns und Objekte

| Regel | Wert | Code |
|---|---|---|
| Spawnpunkte | `SPAWN_COUNT = 10`; erster zufällig in ±140 Tiles, jeder weitere 22–38 Tiles (`SPAWN_DISTANCE_MIN/MAX`) von einem vorhandenen; mindestens 78 % Land im Radius 9 (sinkt in der zweiten Hälfte der Versuche bis 58 %; die Untergrenze 55 % im Code wird nie erreicht) | `spawnsFromSeed` |
| Schutzzone | `SPAWN_GUARD_RADIUS = 3`: Biom erzwungen `wiesen`, keine Objekte | `isInsideSpawnGuard` |
| Bäume | Schwelle je Biom: Wald 0,45, Wiese 0,78, Savanne 0,88, Wüste 0,96; Holzgehalt `18 + hash % 12` (18–29); Nadel-/Laubbaum nach Biom | `hasTreeAt`, `treeWoodAt`, `treeSpeciesAt` |
| Mammutbäume | Zelle 5 × 5, Wald 1,8 %, Wiese 0,5 % | `hasSequoiaAt` |
| Büsche | nur Wiese 4,5 %; Beeren `6 + hash % 5` (6–10) | `hasBushAt`, `bushBerriesAt` |
| Pilze | Wald 6 %, Wiese 2,5 %; Menge `2 + hash % 3` (2–4) | `hasMushroomAt` |
| Kräuter | Wald 0,8 %, Wiese 0,4 %; Menge `2 + hash % 2` (2–3) | `hasKreuterAt` |
| Stein | Felsen 12 %, Canyon 9 %, Wüste 6 %, Savanne 5 %, Wiese 4 %, Wald 3 %; Menge `4 + hash % 4` (4–7) | `hasStoneAt` |
| Kakteen | Wüste 5 %; Menge `4 + hash % 4` | `hasCactusAt` |
| Fische | See 28 %, Fluss 22 % der Wasserkacheln; Hai 2 % (tief) / 1 % (flach); Wal 0,8 % (nur tief) | `hasFishAt`, `hasSharkAt`, `hasWhaleAt` |
| Vulkane | Zelle `VOLCANO_CELL = 22`, mit 45 % ein Vulkan auf einer Felsenkachel | `volcanoForCell` |
| Artefakte | `ARTIFACT_COUNT = 10` im Quadrat ±180, ≥ 18 Tiles von Spawns, ≥ 36 Tiles voneinander, auf freien Landkacheln; Art Stonehenge, Steinkreis oder Monolith | `artifactsFromSeed` |

Ein Tile trägt höchstens ein Objekt (feste Prüfreihenfolge Mammutbaum, Baum, Busch, Pilz, Kraut, Stein, Kaktus).

## Stamm und Personen

| Regel | Wert | Code |
|---|---|---|
| Start | 4 Personen, Geschlechter fest `m, f, m, f`; Startposition ein 2 × 2-Block am Spawnpunkt des Slots | `STARTING_GENDERS`, `Sim.addPlayer` |
| Startalter | die ersten zwei (m, f) 480 s, die anderen zwei 240 s; alle damit erwachsen | `BAL.childAgeSec` |
| Startvorrat | Holz 10, Wasser 8, Felle 8, sonst 0; alle vier tragen ein Fell | `startingResources` |
| Größe | `MAX_TRIBE_SIZE = 12` (`growth.maxTribeSize`) | `protocol.ts` |
| HP | `unit.hpMax = 100` | `balancing.ts` |
| Tempo | 3,5 Tiles/s; nachts × 0,2 (0,7 Tiles/s) | `SimUnit.speed`, `Sim.step` |
| Altersstufen | Kind bis 240 s (`growth.childAgeSec`), alt ab 1440 s (`growth.oldThresholdSec`, keine Schwangerschaft mehr), Tod durch Alter bei 1920 s (`growth.maxAgeSec`, 32 min) | `balancing.ts` |
| Namen | 12 Namenssprachen (`de es fr it en pt sv el ru pl us br`), je 25 Männer- und 25 Frauennamen; 12 Stammesnamen je Sprache (`TRIBE_NAME_POOL_SIZE = 12`); Name per Hash aus Seed, Slot, Index, Wiederholungen werden übersprungen, sonst „Name 2“ | `shared/names.ts`, `pickFirstName` |
| Sprache | Spieler wählen eine von sechs (`LANGUAGES`: de es fr it en pt); sonst `languageForSlot(seed, slot)`; KI-Stämme zufällig aus allen zwölf | `server/index.ts` |
| Stammesname | Mensch: eingegebener Name (höchstens 20 Zeichen); KI und Teilstämme: `tribeNameAt(Sprache, Index)` | `server/index.ts` |
| Häuptling | genau einer je Stamm (`isChief`): bevorzugt ein Mann, bei Gleichstand der älteste; wechselt, wenn er stirbt oder geht | `Sim.updateChiefs` |
| Farbe | `PLAYER_COLORS[slot]`, zehn feste Farben | `server/sim.ts` |
| Felle | `hasFell`: Start alle; Neugeborene nehmen 1 Fell aus dem Vorrat, falls vorhanden; wer ohne Fell an irgendeinem Feuer steht (auch einem fremden, nachts auch an einem Vulkan), nimmt eins (`unitAtAnyFire`) | `spawnNewTribeMember`, `Sim.step` |
| Rollen | keine festen Berufe: alle gleich; nur Geschlecht (`m`/`f`), Häuptling und Alter zählen | `SimUnit` |

### Geburt

Jede Frau hat einen eigenen Timer (`pregnancyTimer`), mehrere Schwangerschaften laufen parallel (`Sim.growthCheck`).

| Bedingung (je Tick) | Wert |
|---|---|
| Frau erwachsen und nicht alt | Alter 240 s bis < 1440 s |
| Stamm hat mindestens 1 reifen Mann und ≥ 2 Mitglieder | `canConceive` |
| Gesundheit | `hp / hpMax ≥ growth.pregnancyHealthMinFrac = 0,30` |
| Dauer | `growth.requiredSec = 288` s; wird eine Bedingung verletzt, wird der Timer gelöscht |
| Ergebnis | neues Mitglied am Stammesschwerpunkt, Alter 0, Geschlecht 50/50 (Hash), Name aus Stammessprache |
| Obergrenze | je Tick höchstens so viele Geburten wie Plätze bis 12 frei sind |
| Nahrung | wird **nicht** geprüft (Hilfetext „genug Nahrung“ ist nur Text) |

Ist der Stamm voll (12) und eine Geburt fällig, **teilt** er sich (`splitOffNewTribe`): ein freier Slot muss existieren; Gründer sind jeder zweite Mann und jede zweite Frau (nach Alter absteigend, die Mutter ausgenommen), mindestens 2 Gründer und mindestens 1 Zurückbleibender. Der neue Stamm erbt Sprache, Ursprung und `followChiefEnabled`, bekommt leeren Vorrat und wird von einem KI-Bot gesteuert; er wandert 14 Tiles weg. Gelingt die Teilung nicht, wartet der Timer bei 288 s.

### Tod

- HP ≤ 0 oder Alter ≥ 1920 s: die Person verschwindet (`Sim.reapDeadUnits`).
- Beim Tod fällt `floor(Vorrat / Stammesgröße vor dem Tod)` jeder Ressource in einen **Beutehaufen** (`DropPile`); stirbt das letzte Mitglied, fällt der ganze Vorrat. Der Haufen bleibt `DROP_PILE_LIFETIME_SEC = 180` s, ist erst nach 4 s aufnehmbar (`DROP_PILE_PICKUP_DELAY_SEC`), Radius 0,7; jede Einheit **jedes** Stammes nimmt ihn auf (bis zur Obergrenze).
- Stirbt der ganze Stamm (`extinctTribes`): ein Mensch sieht Game Over; KI-Stämme starten nach 12 s neu (`BOT_RESPAWN_DELAY_MS`).

### Begegnung zweier Stämme (Frauentausch)

| Regel | Wert | Code |
|---|---|---|
| Auslöser | die Schwerpunkte zweier Stämme liegen ≤ `growth.encounterRange = 5` Tiles auseinander (Prüfung alle 10 Ticks = 0,5 s) oder ein Spieler klickt einen fremden Häuptling an (`greetTribe`, ohne Entfernungsprüfung) | `encounterCheck`, `cmdGreetTribe` |
| Abklingzeit | `growth.encounterCooldownSec = 60` s je Stammespaar | `balancing.ts` |
| Bilanz | nur Erwachsene zählen; `Überschuss M = Männer − min(Männer, Frauen)`, entsprechend F | `transferWomenForBalance` |
| Tausch | hat A Frauen-Überschuss und B Männer-Überschuss, wandern `min(ÜberschussF_A, ÜberschussM_B, 12 − |B|)` Frauen von A nach B (und umgekehrt); Kinder wandern nie | `transferWomen` |
| Folgen | die Frau verliert Pfad, Aufträge, Häuptlingsstatus und Schwangerschaft, übernimmt Farbe des neuen Stamms | |

## Ressourcen und Obergrenzen

Es gibt neun Ressourcen (`RESOURCE_KEYS`). Die Obergrenze gilt **je Person**: `resourceCap(key, Stammesgröße) = RESOURCE_CAP_PER_PERSON[key] · Stammesgröße`. `Sim.gainResource` kappt jeden Zuwachs am freien Platz; was nicht passt, verfällt. Am Start (4 Personen) ist also z. B. Holz auf 40 begrenzt, bei 12 Personen auf 120.

| Ressource | Quelle | Cap je Person | Verbrauch / Verwendung | Start |
|---|---|---|---|---|
| `holz` | Bäume, Kakteen | 10 | Lagerfeuer anzünden (5 auto, 1 von Hand), Nachlegen (Feuergröße je Intervall), Keule und Speer je 1 | 10 |
| `wasser` | Ufer-Autopick, Kakteen | 4 | 1 je Person und Tag (siehe unten) | 8 |
| `beeren` | Büsche | 5 | Auto-Essen, +3 HP | 0 |
| `pilze` | Pilze | 4 | Auto-Essen, +2 HP | 0 |
| `fleisch` | erlegte Tiere, Artefakt | 8 | Auto-Essen, +15 HP | 0 |
| `fisch` | Kleinfische am Ufer, Artefakt | 4 | Auto-Essen, +12 HP | 0 |
| `stein` | Felsbrocken | 5 | Feuer 1, Stein-Waffe/Speer je 1 | 0 |
| `kreuter` | Kräuter | 3 | Auto-Essen, +35 HP (am Zelt für Kranke ×2) | 0 |
| `felle` | Jagdbeute | 3 | Zelt (Schwelle 3, 1 je Nacht), Fell für Neugeborene und Fellose | 8 |

## Nahrung, Hunger und Durst

Es gibt **keinen Hungerzähler**. Nahrung wirkt nur als Heilung; Verlust entsteht durch Stoffwechsel, Bewegung, Durst und Kälte.

| Quelle des Verlusts | Rate | Bedingung | Code |
|---|---|---|---|
| Stoffwechsel (Stehen) | 0,12 HP/s (`unit.hpLossPerSecIdle`), ca. 833 s von 100 auf 0 | `wasser > 0` und nicht am Feuer | `Sim.step` |
| Bewegung | 0,4 % von `hpMax` je betretener Kachel = 0,4 HP (`unit.hpLossPercentPerTile`), bei 3,5 Tiles/s ca. 1,4 HP/s | nicht im Feuerradius | `maybeFootprint` |
| Durst | `hpMax / Tageslänge` = 100/240 ≈ 0,42 HP/s statt Stoffwechsel; **auch am Feuer keine Heilung** | `wasser ≤ 0` | `Sim.step` |
| Kälte | 0,5 HP/s (`unit.coldHpLossPerSecAtNight`) | Nacht, kein Fell, nicht im Feuerradius, nicht am eigenen Zelt | `Sim.step` |
| Heilung am Feuer | +1,2 · 1,5 = 1,8 HP/s ohne Vorrat zu verbrauchen | im Radius eines Feuers, `wasser > 0` | `Sim.step` |

**Auto-Essen** (`Sim.autoEat`): alle `eat.intervalSec = 1` s je Person. Unter `eat.autoeatHpThreshold = 0,51` (51 HP) wird genau 1 Einheit in der Reihenfolge Kräuter (+35), Fleisch (+15), Fisch (+12), Pilze (+2), Beeren (+3) verzehrt. Ist die Person gesund, aber ein Vorrat steht auf seiner Obergrenze, isst sie davon eine Einheit (damit die nächste Beute nicht verfällt). Wasser heilt nicht.

**Wasser:** `consumeWater` verbraucht je Person `eat.waterPerUnitPerDay / 240 s` = 1 Einheit pro 240 s, mal Jahreszeit (Sommer 1,6; Winter 0,8; sonst 1,0) und Dürre-Faktor. Bei `wasser = 0` greift der Durstverlust.

**Krank:** unter 30 % HP (`isSick`) nimmt die Person keine Sammel- und Jagdbefehle an und sucht nicht selbst nach Nahrung.

## Sammeln und Jagen

Zwei Wege liefern Ressourcen:

**1. Automatisch im Vorbeigehen** (`tryAutoPick`, beim Betreten jeder neuen Kachel):

| Objekt | Ertrag | Wiederkehr |
|---|---|---|
| Baum | der **ganze** Holzgehalt (18–29), höchstens bis zur Obergrenze; Baum verschwindet | 1200 s in 4 Stufen à 300 s (`regrow.treeSec`) |
| Busch | `harvest.bushAutopick = 1` Beere | 120 s (`regrow.bushSec`) |
| Pilz | 1 (Herbst 2) | 60 s |
| Stein | 1 | 600 s (`regrow.stoneSec`) |
| Kaktus | 1 Holz + 1 Wasser | 180 s |
| Kraut | 1 (Frühling 2) | 300 s |
| Wasser | +1 (`harvest.waterAutopick`), wenn eine der 8 Nachbarkacheln See oder Fluss ist und Platz da ist | – |
| Fisch | +1, wenn ein Kleinfisch im Fangradius 1,4 einer Nachbarkachel schwimmt | Fische vermehren sich selbst |

Das Objekt ist danach „entfernt“ (`removedKeys`); die Wiederkehr von Busch und Pilz läuft im Herbst 0,6-fach (schneller, `seasonRegrowMultiplier`); Baum, Stein, Kaktus und Kraut kehren immer nach fester Zeit wieder. Die Jahreszeit-Faktoren für Beeren/Pilze/Kräuter laufen durch `Math.max(1, round(…))`: bei Standardwerten bleibt es meist bei 1, Pilze geben im Herbst (×1,5) aber 2. Ein stehender Fischer fängt zusätzlich alle `fish.shoreCatchInterval = 2` s einen Fisch, wenn er am Wasser untätig ist. Im Winter und Frühling gelingt jeder Fang nur mit 50 % (`seasonFishCatchMultiplier`).

**2. Befehl `harvest`** (Klick auf ein Objekt): die Person läuft auf oder neben die Kachel (8 Nachbarn), dann alle `harvest.intervalSec = 1,2` s ein Hieb, bis der Vorrat des Objekts erschöpft ist oder der Stamm voll ist:

| Objekt | je Hieb | Vorrat des Objekts |
|---|---|---|
| Baum | 5 Holz (`harvest.treeAmount`) | 18–29 |
| Busch | 3 Beeren | 6–10 |
| Pilz | 1 | 2–4 |
| Stein | 2 | 4–7 |
| Kaktus | 1 Holz + 1 Wasser | 4–7 |
| Kraut | 1 | 2–3 |

Nur beim **Stein** wird nach dem Abbau ein Nachwachsen eingeplant (600 s); bei den anderen Objekten setzt `applyHarvestTick` keinen Wachstumstimer (siehe [Unklar](#unklar)).

**Selbstständig mit dem Häuptling** (`followChiefEnabled`, für alle Menschen und KI-Stämme an): alle 0,3 s (`animals.followChiefScanSec`) suchen freie, gesunde Personen im Radius 5 (`animals.chiefVisionRadius`) um den Häuptling das nächste Pilz-, Beeren-, Stein-, Kaktus- oder Kräuter-Objekt oder ein auto-jagbares Tier (je nach Platz im Vorrat) und holen es; sonst laufen sie zum Häuptling zurück (`tryAutoForage`, `cohereTribes`, `followChief`). Holz wird so nicht gesucht.

### Jagen (`hunt`)

- Die Person läuft bis `hunt.range = 1,5` an das Tier und schlägt alle `hunt.intervalSec = 0,9` s zu. Das Tier läuft weiter, der Pfad wird neu geplant. Betritt jemand eine Kachel mit einem Tier und ist Platz für Fleisch, beginnt er automatisch zu jagen (`tryEngageAnimalOnTile`), egal welches Tier.
- Beim Treffer greift ein Tier mit `damage > 0` zurück (Aggro `aggroDurationSec`); Tiere ohne Schaden fliehen. Alle Stammesmitglieder helfen: `callForHelp` (wird eine Person angegriffen, jagen **alle** Mitglieder das Tier) und `rallyAlliesToHunt` (Mitglieder im Radius `hunt.groupFightRange = 7` ohne Auftrag schließen sich an).
- Beim Tod des Tiers gutgeschrieben: `meat` Fleisch und `felle` Felle (bis zur Obergrenze), siehe Tiertabelle. Auto-Jagd bricht ab, wenn kein Platz für Fleisch mehr ist.

## Waffen und Werkzeuge

Es gibt **keinen Handwerksbefehl**; Waffen entstehen selbstständig, sobald eine Person in Reichweite des Ziels ist (`craftBetterWeapon`, `payWeaponCost` in `server/weapons.ts`). Jede Person hat ihre eigene Waffe, die dauerhaft bleibt (kein Verschleiß).

| Waffe | Kosten (aus dem Stammesvorrat, einmalig) | Schaden je Schlag | Bedingung |
|---|---|---|---|
| Fäuste (`fists`) | – | 2 (`hunt.fistDamage`) | Standard |
| Steine (`stones`) | 1 Stein | 3 (`hunt.stoneDamage`) | nur aus Fäusten, wenn kein Holz, aber Stein da ist |
| Keule (`club`) | 1 Holz | 4 (`hunt.clubDamage`) | nur aus Fäusten, wenn Holz da ist (und nicht beides) |
| Speer (`spear`) | 1 Holz + 1 Stein | 5 (`hunt.spearDamage`) | sobald beides da ist, aus jeder Stufe |

Weitere Werkzeuge gibt es nicht. Die Hilfetexte im Client nennen Stein als erste Waffe, Keule und Speer.

## Tiere

Neun Arten (`AnimalKind`). Zahlen aus `ANIMAL_DEFAULTS` (`server/balancing.ts`) und `ANIMAL_STATIC` (`server/animals.ts`).

| Tier | Biome | HP | Tempo | Fleisch | Felle | Dichte je Tile | Reife / Tragzeit / Höchstalter (s) |
|---|---|---|---|---|---|---|---|
| Hase `hare` | Wiese, Wald, Savanne | 3 | 4,0 | 2 | 1 | 0,0220 | 25 / 30 / 140 |
| Rentier `reindeer` | Wiese, Wald | 8 | 3,0 | 6 | 2 | 0,0040 | 50 / 55 / 260 |
| Riesenhirsch `megaloceros` | Wald, Wiese | 15 | 3,4 | 10 | 3 | 0,0025 | 60 / 65 / 300 |
| Bison `bison` | Savanne, Wiese, Wüste | 18 | 2,6 | 12 | 4 | 0,0035 | 60 / 70 / 320 |
| Höhlenlöwe `caveLion` | Felsen, Wüste, Savanne, Wiese | 12 | 4,0 | 6 | 2 | 0,0008 | 55 / 60 / 280 |
| Mammut `mammoth` | Wiese, Savanne, Wüste | 30 | 1,8 | 25 | 8 | 0,0014 | 90 / 100 / 420 |
| Alligator `alligator` | See, Fluss (Ufer 3 Tiles) | 14 | 2,6 | 8 | 3 | 0,0070 | 50 / 70 / 320 |
| Bär `bear` | Wald, Felsen | 22 | 3,0 | 14 | 5 | 0,0016 | 70 / 80 / 360 |
| Wolf `wolf` | Wald, Wiese, Felsen | 10 | 4,5 | 4 | 2 | 0,0003 (Rudel) | 45 / 55 / 260 |

| Tier | Art | Schaden | Aggro-Reichweite | Angriffsreichweite | Aggro-Dauer (s) | Schaden an Tieren | Auto-jagbar |
|---|---|---|---|---|---|---|---|
| Hase, Rentier, Riesenhirsch | Beute | 0 | – | 1,5 | – | – | ja (Radius 6 / 5 / 5, ungenutzt, s. u.) |
| Bison | aggressiv | 4 | 4 | 1,5 | 8 | – | nein |
| Höhlenlöwe | aggressiv, Räuber | 5 | 5 | 1,5 | 14 | 5 | nein |
| Mammut | passiv, wehrt sich | 10 | 4 | 1,8 | 10 | – | nein |
| Alligator | aggressiv, Räuber, Wasser | 6 | 5 | 1,6 | 18 | 6 | ja |
| Bär | aggressiv, Räuber | 8 | 6 | 1,6 | 22 | 7 | nein |
| Wolf | aggressiv, Räuber, Rudel | 4 | 5 | 1,4 | 14 | 3 | nein |

**Verhalten (`Sim.stepAnimals`, `stepAnimalAttack`):**

- **Beute** (nicht aggressiv, kein Räuber: Hase, Rentier, Riesenhirsch, **Mammut**): flieht vor Menschen und Räubern im Radius `hunt.preyFleeRange = 6` mit 0,85 · Tempo, neuer Fluchtpfad alle 0,8 s; Menschen am Feuer erschrecken sie nicht. Das Mammut greift nie von sich aus an, wehrt sich aber (Schaden 10), sobald es getroffen wurde.
- **Aggressive** (Bison, Löwe, Alligator, Bär, Wolf) wählen die nächste Person im Aggro-Radius, verfolgen sie mit 0,7 · Tempo (nachts 0,85) und schlagen alle `hunt.animalAttackInterval = 1` s zu (Schaden aufgerundet). Das Ziel wird aufgegeben, wenn die Aggro-Dauer abläuft, die Person weiter als `Aggro-Reichweite · 1,8` (`hunt.animalEscapeRangeMult`) weg ist oder das Tier mehr als `3 · wanderRadius` von seinem Heimat-Tile entfernt ist.
- **Räuber** jagen zusätzlich Beutetiere (Hase, Rentier, Riesenhirsch, Mammut) im Aggro-Radius mit 0,9 · Tempo.
- **Nacht:** aggressive und Räuber sehen ×1,6 weiter (`hunt.nightPredatorDetectMult`), halten ×1,4 länger durch, machen ×1,25 Schaden.
- **Feuer:** aggressive und Räuber fliehen vor jedem Lagerfeuer im Radius `fire.range + fire.repelRadiusBonus = 3,5 + 2,5 = 6` (nachts auch vor Vulkanen).
- **Wanderung:** alle 2–7 s mit 50 % ein Ziel im `wanderRadius` (5–14 Tiles) um das Heimat-Tile, mit 0,5 · Tempo.
- **Wolfsrudel:** Wölfe entstehen als Rudel von 2–4 Tieren (`spawnWolfPackAround`); wird ein Wolf aggressiv, ziehen alle Wölfe im Radius 8 mit (`alertWolfPack`). **Vollmond** (Tagindex % 4 = 0, nur nachts): Sicht, Schaden und Aggro-Dauer der Wölfe ×1,25 und Rudelradius 16.
- **Alligatoren** leben im Wasser plus einen Uferstreifen von 3 Tiles (`amphibianRange`).
- **Vermehrung:** reife Tiere derselben Art im Abstand < 2,5 Tiles sammeln `gestationSec`, dann ein Junges (Höchstzahl je Art `max(20, ⌈Anfangsbestand · 2⌉)`). **Nachschub:** unter den Anfangsbestand gefallene Arten werden alle 0,5 s an zufälligen Orten ≥ 12 Tiles von Menschen ergänzt (höchstens `round(140 · Jahreszeit-Faktor)` neue Tiere je Durchgang, je Tier bis zu 60 Ortsversuche; die Balancing-Beschriftung „Versuche“ ist irreführend).
- **Alter:** Tod bei `maxAgeSec · (0,85 … 1,15)`.
- **Sichtbarkeit:** der Server schickt einem Spieler nur Tiere und Fische im Radius `ANIMAL_VIEW_RADIUS = 10` seiner Einheiten.
- **Fische:** Kleinfische schwimmen mit `fish.speed = 0,6` in 4,5 Tiles Heimatradius, vermehren sich ab 30 s Alter alle 55 s, sind das Fischfangziel. Haie (0,75-faches Tempo) und Wale (0,4) schwimmen nur; eine Wirkung auf Menschen steht nicht im Code.

Details zur 3D-Version siehe [[Tiere]].

## Bauten

Das Webspiel hat nur das **Lagerfeuer** (mit optionalem Zelt) als Bauwerk; kein Gebäude kann frei gebaut werden.

| Regel | Wert | Code |
|---|---|---|
| Anzahl | höchstens ein Feuer je Stamm (`cf_p<Slot>`) | `Sim.campfireIdFor` |
| Automatisches Anzünden | nachmittags und nachts, wenn kein Feuer brennt, ≥ 5 Holz (`fire.igniteHolzCost`) und ≥ 1 Stein (`fire.igniteSteinCost`) im Vorrat sind, mindestens 2 (`fire.igniteMinUnits`) untätige Personen im Radius 2,5 (`fire.igniteClusterRadius`) um ihren Schwerpunkt stehen und kein Vulkan im Feuerradius liegt; Feuer am Schwerpunkt | `tickIgniteFor` |
| Von Hand | Doppelklick (400 ms, gleiche Kachel) auf freies, sichtbares Land, höchstens 10 Tiles von einer eigenen Person; Kosten 1 Holz + 1 Stein; innerhalb 1,5 Tiles eines vorhandenen Feuers wächst es um 1 (bis `fire.maxSize = 6`), sonst wird es dort neu gesetzt | `cmdIgniteCampfire` |
| Reichweite | `fire.range = 3,5` Tiles (Standardwert 2,5 in `protocol.ts` wird beim Start von `balancing.ts` überschrieben) | `CAMPFIRE_RANGE` |
| Brennstoff | nur nachts: alle `Nachtlänge / day.nightCampfireHolzPerNight (40)` s (Frühling/Herbst 3 s, Sommer 1,5 s, Winter 4,8 s) werden `Feuergröße` Holz abgebucht; fehlt das Holz, erlischt das Feuer. Stein wird nicht nachgelegt. Eine ganze Nacht kostet bei Größe 1 etwa 40 Holz | `campfireStep` |
| Ende | alle Feuer werden jeden Morgen entfernt | `campfireStep` |
| Wirkung | Heilung 1,8 HP/s, kein Verlust durch Stoffwechsel und Bewegung, kein Kälteschaden, Räuber fliehen, Beute fürchtet Personen am Feuer nicht, Sichtbonus (Client) 4,5 Tiles | `Sim.step`, `GameScene` |
| Sammeln am Feuer | existiert ein Feuer, holt `gatherAtCampfireStep` alle 5 Ticks Personen ohne Handbefehl zum Feuer; tagsüber werden dabei ihre Sammelaufträge gelöscht, Jagden nur wenn das Tier > 2 Tiles entfernt ist | `gatherAtCampfireStep` |
| Zelt | `hasTent`, wenn beim Anzünden `felle ≥ tent.felleThreshold = 3`; bei jedem Einbruch der Nacht neu geprüft: genug Felle → Zelt, 1 Fell (`tent.fellePerNight`) abgebucht, sonst Zelt weg. Wirkung: kein Kälteschaden im Radius 3,5, kranke Personen heilen mit Kräutern doppelt | `onNightfall`, `unitNearTent` |
| Vulkane | wirken nachts wie ein Feuer (Wärme, Räuberschutz, kein Holz nötig) | `unitAtAnyFire`, `nearestRepellent` |
| Artefakte | wer sich einem unentdeckten Artefakt auf ≤ `ARTIFACT_DISCOVERY_RADIUS = 4` nähert, löst die Belohnung für seinen Stamm aus; Reihenfolge nach Index: neues Mitglied, 50 Fleisch, 50 Fisch, 100 Beeren, 200 Pilze (dann wieder von vorn); bei vollem Stamm 50 Fleisch statt Mitglied; einmalig, gekappt an den Obergrenzen (außer dem Mitglied) | `spawnArtifacts`, `applyArtifactReward` |
| Fußspuren | jede neue Kachel hinterlässt eine Spur, 25 s sichtbar (`FOOTPRINT_LIFETIME_TICKS`) | `maybeFootprint` |

## Tag, Nacht und Jahreszeiten

Der Server zählt `gameTimeSec` ab 30 s (Frühling, Tag 1, Morgen) nach der echten Zeit (`dt = vergangene Sekunden`).

| Größe | Wert | Code |
|---|---|---|
| Tag | 240 s = Morgen 50 + Mittag 30 + Nachmittag 40 + Nacht 120 | `protocol.ts`, `day.*LenSec` |
| Jahreszeit | `SEASON_LEN_DAYS = 4` Tage = 960 s; Reihenfolge Frühling, Sommer, Herbst, Winter; Jahr = 16 Tage = 3840 s (64 min) | `seasonAt` |
| Nachtlänge | Nacht × 0,5 (Sommer), × 1,6 (Winter), × 1,0 sonst; der Rest des 240-s-Tags verteilt sich im selben Verhältnis auf Tagphasen; die Nacht ist mindestens 10 %, höchstens 90 % des Tages | `phaseLengthsFor` |
| Vollmond | Nacht jedes 4. Tages (`FULL_MOON_PERIOD_DAYS`) | `isFullMoonNight` |

| Jahreszeit | Morgen / Mittag / Nachmittag / Nacht (s) | Wasserverbrauch | Tier-Nachschub | Fischfang | Sonstiges |
|---|---|---|---|---|---|
| Frühling | 50 / 30 / 40 / 120 | ×1,0 | ×0,8 | ×0,5 | Kräuter-Ertrag ×1,5 |
| Sommer | 75 / 45 / 60 / 60 | ×1,6 | ×1,0 | ×1,0 | – |
| Herbst | 50 / 30 / 40 / 120 | ×1,0 | ×1,8 | ×1,0 | Nachwuchs von Büschen und Pilzen ×0,6 der Zeit |
| Winter | 20 / 12 / 16 / 192 | ×0,8 | ×0,5 | ×0,5 | Seen und Flüsse begehbar (Eis) |

Wirkungen der Tageszeit: Nacht = Tempo ×0,2, Kälteschaden ohne Fell, stärkere Räuber, Feuer brennt Holz, Sichtradius im Client 2,5 statt 5,5 Tiles; ab Nachmittag zündet sich das Feuer automatisch an; morgens erlöschen alle Feuer.

### Katastrophen

Täglich einmal beim Tageswechsel (`maybeTriggerDailyCatastrophes`): die ersten 3 Tage sind frei; danach tritt mit Wahrscheinlichkeit `min(Summe der Tageschancen, 0,95)` **eine** Katastrophe ein, Typ gewichtet nach `CATASTROPHE_DAILY_CHANCE`; Schweregrad 1 (65 %), 2 (27 %), 3 (8 %); Ort: ein zufälliger aktiver Stamm, dann ein passendes Tile 4–18 Tiles um seinen Häuptling (nur als Notlösung irgendwo im Bereich ±120 um den Ursprung, `pickLocationFor`).

| Typ | Chance je Tag Frühling / Sommer / Herbst / Winter | Radius · Dauer (Schwere `s`) | Wirkung |
|---|---|---|---|
| `quake` | 0,02 überall | 4+2s · sofort | Schaden 18+22s, Bäume zerstört, Feuer gelöscht, `crack`-Kacheln (dauerhaft unpassierbar) |
| `flood` | 0,18 / 0,01 / 0,06 / 0,02 | 5+2s · 60+60s s | Kacheln überflutet, Büsche/Pilze/Kräuter zerstört, Feuer gelöscht |
| `drought` | 0 / 0,18 / 0,04 / 0 | 14+6s · 90+60s s | Wasserverbrauch × (1 + 0,25s), kleine Seen trocknen |
| `freeze` | 0 / 0 / 0,03 / 0,20 | 12+5s · 80+50s s | Schaden (1+0,8s) HP/s außerhalb von Feuern; der Kältefaktor 1+0,4s wird gesetzt, aber nie gelesen (`catastropheColdMultiplier` ohne Aufrufer) |
| `meteor` | 0,005 überall | 5+3s · Vorwarnung 6 s | Einschlag mit Flächenschaden, Krater |
| `eruption` | 0,03 / 0,04 / 0,03 / 0,03 | 5+2s · 30+30s s | Lava-Kacheln, kann Waldbrand auslösen |
| `wildfire` | 0,03 / 0,22 / 0,12 / 0 | 6+2s · 60+40s s | Feuer breitet sich über Bäume aus |
| `storm` | 0,10 / 0,06 / 0,14 / 0,05 | 5+2s · 30+25s s | wandernd, fällt Bäume (0,15/s) und schlägt Blitze (0,1/s); keine Bewegungs- oder Sichtstrafe |
| `lightning` | 0,04 / 0,06 / 0,05 / 0,01 | 1,5 | Punkttreffer, zündet Bäume |
| `locusts` | 0 / 0,06 / 0,04 / 0 | 4+2s · 60+30s s | wandernd, frisst Beeren/Pilze/Kräuter |
| `landslide` | 0,06 / 0,02 / 0,03 / 0,02 | 3+s · 8+4s s | Spur aus Geröll, Schaden entlang des Pfads |

## Kampf und andere Stämme (KI-Bot)

- Kampf gibt es nur **Mensch gegen Tier** (und Tier gegen Tier). Stämme tun einander nichts; die Begegnung ist der Frauentausch.
- KI-Stämme (`server/aiBot.ts`) laufen auf denselben Befehlen wie Spieler (`cmdMove`, `cmdHarvest`, `cmdHunt`) und starten mit `BOT_COUNT = 5` Stämmen; Teilstämme werden zu Bots. Jede untätige Person entscheidet alle 0,7–1,7 s in dieser Reihenfolge:

| Schritt | Regel | Werte |
|---|---|---|
| Fliehen | gefährliches Tier näher als Erkennungsradius + 1 (gesucht wird bis + 5) und HP < 70 oder tödliche Art (Mammut, Löwe, Alligator, Wolf) | Erkennungsradius Bison 4, Löwe 7, Mammut 3, Alligator 5, Wolf 8 (der Bär steht nicht in der Liste) |
| Sammeln | weiter als 7 Tiles vom Stammesschwerpunkt (verletzte Frauen: 4) zurück zum Schwerpunkt | `REGROUP_RADIUS = 7` |
| Mitjagen | Beute eines Stammesmitglieds im Radius 6 jagen | HP ≥ 55 (Frauen ≥ 80) |
| Jagen | nur sichere Tiere (Hase, Rentier, Riesenhirsch) im Radius 9, höchstens 10 vom Schwerpunkt | HP ≥ 55; Frauen nur bei HP ≥ 80 und Fleisch+Fisch < 8; nicht bei Fleisch+Fisch ≥ 30 ohne Speermaterial |
| Ernten | wichtigstes Bedürfnis zuerst: Wasser < 8, Holz < 16–20, Früchte < 16, Stein < 10, Nahrung < 20, Kräuter bei Verletzten | Suchradius 12, Ziele ≤ 10 vom Schwerpunkt |
| Wandern | zufälliges Ziel um den Mittelpunkt aus Stamm und driftendem Erkundungszentrum | Drift alle 60–150 s um 6 Tiles |

- Nachts bleibt ein Bot im Lager (nur fliehen und regruppieren), wenn Holz ≥ 1, Stein ≥ 1, Wasser ≥ 2 und Nahrung ≥ 2 da sind; brennt das Feuer, gilt nur die Fluchtregel.
- Bots haben keinen Handel, keine Diplomatie und keine Absicht gegen Spieler.

## Steuerung und Oberfläche

Alle Eingaben sind in `src/scenes/GameScene.ts` umgesetzt.

| Eingabe | Wirkung | Code |
|---|---|---|
| Linksklick/Tippen auf Boden | `move` für **alle** eigenen Personen (weicht auf nächste freie Kachel aus) | `commandAllUnits`, `dispatchUnitCommand` |
| auf Tier | `hunt` für alle | `animalNearScreenPoint` |
| auf sichtbares Objekt | `harvest` für alle | `harvestableAt` |
| auf fremden Häuptling | `greetTribe` | `foreignChiefNearScreenPoint` |
| Doppelklick (400 ms) | Lagerfeuer anzünden (Prüfungen: sichtbar, Holz ≥ 1 und Stein ≥ 1, Land, kein Objekt, ≤ 10 Tiles von eigener Person) | `tryIgniteCampfireAt` |
| Mausrad / R und F | Zoom ×1,1 je Rast bzw. stetig; begrenzt auf 0,5–2,5 | `GameScene` |
| Mauszeiger am Rand | Kamera schwenkt (Randbreite `max(140 px, 18 % der kleineren Seite)`) | `applyEdgePan` |
| Touch: wischen / Zwei-Finger-Pinch | schwenken / zoomen | `onTouchMove` |
| M | Minikarte ein/aus (anfangs aus) | `toggleMinimap` |
| H / I / P | Hilfetipps / Stammesübersicht / Leistungsanzeige | `toggleHelp`, `toggleInfo`, `togglePerf` |
| 1–4, 0 | KI-Stämme beobachten / zurück zum eigenen | `spectateBot` |

Die Kamera folgt dem Stammesschwerpunkt, bis man selbst schwenkt. Es gibt keine Einzelauswahl und keine Boxauswahl im Code (siehe [Unklar](#unklar)); ein Klick, der sich um mehr als 8 px bewegt hat, zählt nicht als Befehl.

**Sicht:** `SIGHT_RADIUS = 5,5` Tiles um jede eigene Person (nachts `NIGHT_SIGHT_RADIUS = 2,5`, am Feuer zusätzlich `CAMPFIRE_SIGHT_BONUS = 4,5`); gesehene Tiles bleiben als „erkundet“ abgedunkelt sichtbar (`explored`).

### Statusleiste (`updateHud`)

Das HUD (`#hud`, verschiebbar) zeigt für **jede der neun Ressourcen** (Reihenfolge `RESOURCE_KEYS`) in einer Zeile: Beschriftung, gemaltes Symbol (`ico <schlüssel>`), einen Füllbalken und fett `Bestand` mit gedämpftem `/Obergrenze` (`have/cap`, Obergrenze = `resourceCap(Ressource, Stammesgröße)`). Zuwächse erscheinen kurz als `+n`.

| Balkenanteil | Farbe |
|---|---|
| < 40 % | grün (`tone-green`) |
| 40–74 % | gelb |
| 75–99 % | orange |
| voll (100 %) | rot, Klasse `full` |

Das Stammesbanner (`#tribe-banner`) zeigt Farbpunkt, Stammesname, Flagge, Chip mit 👥 Mitgliederzahl, Jahreszeit-Chip („Sommer 2/4“, `dayOfSeasonAt / SEASON_LEN_DAYS`), Uhrzeit mit Tagesphase und die **Wachstumsleiste** (Fortschritt der am weitesten fortgeschrittenen Schwangerschaft in %, mit Zuständen „Stamm voll“, „zu wenige Mitglieder“, „kein Mann/keine Frau im Stamm“, „Geburt steht bevor“ ab 80 %, „pausiert“, Zähler 🤰). Beim Beobachten eines KI-Stamms zeigt der Mitglieder-Chip dessen Zahl (die Wachstumsleiste zeigt weiter den eigenen Stamm); nachts steht dort die Mitgliederzahl als „?“.

Weitere Anzeigen: Toasts (Begegnung, Geburt, Tod, Teilung, Artefakt, Katastrophen), Hilfekarten (`HELP_TIPS`, z. B. Beeren, Wasser, Feuer, Speer, Wölfe, jede Katastrophe), Info-Panel `I` (Jahreszeit, Tageszeit, Überlebenszeit, Mitglieder, Männer/Frauen, Wachstum, gesammelt gesamt), Game-Over und Bestenliste.

### Minikarte

Quadratisch, `MINIMAP_PX = 200` Pixel bei 4 Pixel je Tile (50 × 50 Tiles um die Kamera), zeichnet nur erkundete Tiles, Aktualisierung alle 0,1 s; Klick auf die Karte setzt die Kamera dorthin (`onMinimapClick`); verschiebbar, anfangs ausgeblendet.

## Netz und Persistenz

| Regel | Wert | Code |
|---|---|---|
| Takt | `TICK_RATE = 20` Hz; `setInterval(tick, 50 ms)`, `dt` ist die real vergangene Zeit | `server/index.ts` |
| Transport | WebSocket (`ws`), JSON, Port `PORT` (Standard 8787); Server ist autoritativ, der Client macht keine Vorhersage und interpoliert | `docs/ARCHITECTURE.md` |
| Nachrichten Server → Client | `init`, `state` (jeden Tick), `opponentJoined`, `opponentLeft`, `error`, `leaderboard`, `balancingUpdate`, `worldInfo` | `shared/protocol.ts` |
| Nachrichten Client → Server | `join`, `move`, `harvest`, `hunt`, `igniteCampfire`, `greetTribe`, `submitScore`, `fetchLeaderboard`, `fetchWorldInfo`, `setBalancing`, `resetBalancing`, `setSpectator` | `shared/protocol.ts` |
| Weltübertragung | die Welt ist deterministisch aus dem Seed; übertragen werden nur Änderungen (entfernte/nachgewachsene Objekte, Einheiten, Tiere, Vorräte, Fußspuren) | `docs/ARCHITECTURE.md` |
| Befehlsprüfung | Befehle werden auf `u.owner === Slot` gefiltert | `Sim.cmd*` |
| Slots | freier Slot mit niedrigstem Index; Trennung gibt den Slot frei und löscht Einheiten und Feuer des Stammes | `joinPlayer`, `disconnect` |
| Weltzustand | nur im Speicher; Serverneustart = neue Welt, neuer Seed | `server/index.ts` |
| Datenbank | SQLite (`node:sqlite`), Datei `RTS_DB_PATH` (Standard `./data/rts.db`, im Docker `/app/data/rts.db`) | `server/db.ts` |
| Tabellen | `scores` (Name, Zeit, gesammelt, Stamm, Punkte, Zeitstempel; Rang nach Punkten, bei Gleichstand der frühere Eintrag) und `balancing` (Schlüssel/Wert der geänderten Spielwerte, beim Start geladen) | `server/db.ts` |
| Bestenliste | Top 50, Name auf 20 Zeichen gekürzt; die Punktzahl berechnet der Client, der Server prüft nur die Typen | `LEADERBOARD_TOP_N`, `sanitizeScore` |
| Balancing | jeder Client darf per `setBalancing` Werte (innerhalb min/max) ändern; sie wirken sofort, werden gespeichert und an alle gesendet; `resetBalancing` setzt alles zurück | `server/balancing.ts` |
| Deployment | Docker, Server hinter Reverse-Proxy unter `/ws`; Frontend statisch aus `dist/` | `README.md`, `docs/DEPLOYMENT.md` |

## Unterschiede zur 3D-Version

Nur Dinge, die auch im Unity-Wiki belegt sind (Seiten in Klammern).

| Thema | Webspiel | Unity-Szene |
|---|---|---|
| Spielform | Mehrspieler-RTS, bis 10 Stämme, Befehle an den Stamm | eine Sammel-Testszene mit einem Stamm; keine Auswahl, keine Befehle an Figuren, Spieler bewegt nur die Kamera ([[Steuerung]]) |
| Welt | unendlich, prozedural aus Seed, 10 Biome | handgesetzte Insel 80 × 80 (große Welt 160 × 160) aus dem Editor-Skript ([[Welt]]) |
| Maßstab | 1 Kachel = 1 Spielfeld | 1 Einheit = 1 Kachel ≈ 2,5 m ([[Welt]]) |
| Tag | 240 s | 480 s ([[Wetter-und-Zeit]]) |
| Jahreszeit | 4 Tage = 960 s, Jahr 64 min; Beginn Frühling | 240 s je Jahreszeit, Jahr 16 min; Beginn Sommer ([[Wetter-und-Zeit]]) |
| Wirkung der Jahreszeiten | ändert Wasserverbrauch, Fischfang, Tiernachschub, Nachtlänge | Modelle, Geländefarben, Wasser/Eis und Wetterwahrscheinlichkeit ([[Wetter-und-Zeit]]) |
| Wetter | keins (nur Katastrophen) | Klar, Wolkig, Regen, Wind, Sturm, Schnee im Winter; Katastrophen im Wiki nicht beschrieben ([[Wetter-und-Zeit]]) |
| Stamm | 4 Start, bis 12; Geburt, Alter, Tod, Teilung | 12 benannte Menschen (4 Männer, 5 Frauen, 3 Kinder), feste Rollen; niemand verliert Leben ([[Menschen]], [[Wirtschaft]]) |
| Namen | Pools in zwölf Sprachen, 25 + 25 Namen, 12 Stammesnamen | übernommen (`Namen.cs`), Namensschilder über den Köpfen ([[Menschen]]) |
| Gesundheit | HP 0–100, Stoffwechsel, Kälte, Durst | keine HP; Hunger und Durst färben nur die Zahlen rot ([[Wirtschaft]]) |
| Essen | Auto-Essen bei HP < 51 %, Heilwert je Sorte | Erwachsene 3, Kinder 1,5 Mahlzeiten je Tag in fester Speisefolge Fleisch, Fisch, Pilze, Beeren, Nüsse, Honig ([[Wirtschaft]]) |
| Wasser | 1 je Person und Tag | 3 je Erwachsener, 1,5 je Kind und Tag ([[Wirtschaft]]) |
| Ressourcen | 9 (`holz` … `felle`) | 5 Lebensmittel plus Wasser, Rohstoffe (Holz, Feuerstein, Fell, Knochen, Ocker) und Hergestelltes (Klingen, Speere, Faustkeile, Körbe, Zelte); Kräuter nicht als Posten ([[Statusleiste]]) |
| Obergrenzen | je Person: Holz 10, Wasser 4, Beeren 5, Pilze 4, Fleisch 8, Fisch 4, Stein 5, Kräuter 3, Felle 3 | je Person übernommen (Holz 10, Wasser 4, Beeren 5, Pilze 4, Fleisch 8, Fisch 4, Feuerstein 5, Fell 3), Hergestelltes mit festen Grenzen; Überschuss verfällt ebenfalls ([[Statusleiste]]) |
| Sammeln | im Vorbeigehen oder per Befehl, Ertrag aus dem Objekt | Sammler mit festem Gang Hinweg, Arbeit, Rückweg, Abliefern; Ertrag mit Wahrscheinlichkeit ([[Wirtschaft]]) |
| Waffen | Fäuste, Steine, Keule, Speer entstehen beim Jagen aus Vorrat, kein Verschleiß | Rezepte (`Rezepte.Alle`) durch einen Handwerker, Speer zu 25 % zerbrochen, Faustkeil zu 10 % kaputt ([[Wirtschaft]]) |
| Zelt | automatisch am Feuer bei ≥ 3 Fellen, 1 Fell je Nacht | Rezept 4 Holz + 3 Fell, nur Zähler, kein Modell in der Welt ([[Wirtschaft]]) |
| Lagerfeuer | 5 Holz + 1 Stein, nachts etwa 40 Holz, nur nachts, morgens weg | brennt dauerhaft, 8 Holz je Tag plus Fackeln ([[Wirtschaft]], [[Wetter-und-Zeit]]) |
| Tiere | 9 Arten mit HP, Schaden, Beute und Nachwuchs | 18 Vierbeiner, 3 Vögel, Fische; Herden mit Leittier; keine HP ([[Tiere]]) |
| Wölfe | verletzen Menschen, Rudel, Vollmond-Bonus | jagen bis ans Feuer (Jagdweite 9, Feuerschutz 4,5), der Angriff hat keine Wirkung auf Menschen ([[Tiere]]) |
| Jagd | Mensch tötet Tier, Fleisch und Felle | Jäger scheucht die Herde, Fleisch kommt aus dem Gang ohne dass ein Tier stirbt ([[Tiere]]) |
| Heilige Orte | 10 Artefakte mit Belohnung | Steinkreis, Opferstein, Monolith als Objekte; keine Belohnung beschrieben ([[Welt]], [[Objekte]]) |
| Sicht | Fog of War (5,5 / nachts 2,5 Tiles) | kein Nebel in der Welt; „Nebel des Unbekannten“ nur auf der Minikarte ([[Steuerung]]) |
| Statusleiste | HUD mit Symbol, Füllbalken und `Bestand/Cap` je Ressource, Farbstufen 40/75/100 % | übernommen: Leiste oben mit Symbol, Füllbalken (gleiche Stufen) und fettem Bestand samt `/Grenze`, Bilanz der letzten Minute, Mouse-over-Hinweise ([[Statusleiste]]) |
| Banner | Name, Mitglieder, Jahreszeit mit Tag n/4, Uhr, Wachstumsleiste | Name, Mitglieder, Jahreszeit n/4, Uhr, Wetter, Tagesfortschritt ([[Statusleiste]]) |
| Minikarte | quadratisch 200 px, Klick setzt die Kamera | rund 210 px unten rechts, Himmelsrichtungen, Menschenpunkte, kein Klick ([[Steuerung]]) |
| Kamera | isometrisch 2D, folgt dem Stamm, Zoom 0,5–2,5 | Flug- und Spielkamera im 3D-Raum, Drehung, Neigung ([[Steuerung]]) |
| Grafik | Phaser-Kacheln, gemalte Symbole | Low-Poly-Modelle aus Blender; acht gemalte Symbole aus dem Webspiel übernommen ([[Objekte]], [[Statusleiste]]) |

## Unklar

- **Auswahl und WASD:** `README.md`, `docs/GAMEPLAY.md` und `docs/ARCHITECTURE.md` nennen Einzel- und Boxauswahl, Rechtsklick-Befehle und WASD/Pfeiltasten. In `GameScene.ts` ist nichts davon zu finden: jeder Klick befiehlt alle eigenen Personen, die Kamera wird über Rand, Rad, R/F und Karte bewegt.
- **Veraltete Doku:** `docs/GAMEPLAY.md` meldet „keine Gebäude“ und „`felle` wird nicht verwendet“ (Zelt und Fell-Ausrüstung existieren), „+1 Holz je Baum-Kachel“ (der Code gibt den ganzen Holzgehalt), Nachtboni auch für das Mammut (im Code nicht), Feuerreichweite 2,5 (Standard im Spiel 3,5) und `MAX_TERRAIN_HEIGHT_PX = 76` (Code 72). `docs/SOZIALREGELN.md` nennt Altersgrenzen 720/960 s und Feuer-Reichweite 2,5 (Code 1440/1920 s, 3,5) und Nachlegen mit Holz **und** Stein (Code: nur Holz).
- **Nachwachsen nach aktiver Ernte:** `applyHarvestTick` plant nur beim Stein ein Nachwachsen ein; Bäume, Büsche, Pilze, Kakteen und Kräuter, die per `harvest` leer geerntet werden, scheinen im Code nicht zurückzukehren (nur der Auto-Pickup-Weg tut es). Absicht oder Lücke ist offen. Ebenso prüft die aktive Ernte von Büschen und Pilzen die Jahreszeit nicht.
- **Nachtsperre:** ein Kommentar in `gatherAtCampfireStep` sagt, Befehle würden nachts abgelehnt; `cmdMove`, `cmdHarvest`, `cmdHunt` enthalten keine solche Prüfung (Handbefehle werden dort sogar ausdrücklich ausgenommen).
- **Auto-Jagd-Radius:** `autoHuntRange` wird nur in `maybeAutoEngage` gelesen, und diese Methode wird nirgends aufgerufen; die tatsächliche Auto-Jagd läuft über `tryAutoForage` (Radius 5 um den Häuptling) und `tryEngageAnimalOnTile`.
- **Wolfsrudel:** der Kommentar in `server/sim.ts` („Setzt 3–5 Wölfe“) spricht von 3–5, `spawnWolfPackAround` ergibt 2–4 Tiere.
- **Haie und Wale:** werden angelegt und bewegt, im Code ist weder Fang noch Schaden zu finden.
- **Kinder:** eine Einschränkung der Arbeit von Kindern (unter 240 s) ist im Code nicht zu finden; Alter wirkt nur auf Schwangerschaft, Frauentausch und Tod.
- **Schwangerschaft und Nahrung:** der Hilfetext verlangt „genug Nahrung“, `growthCheck` prüft nur Gesundheit, einen reifen Mann und das Alter.
- **KI-Bär:** `DANGER_DETECT` in `aiBot.ts` enthält Bison, Höhlenlöwe, Mammut, Alligator und Wolf, aber keinen Bär; Bots weichen ihm also nie gezielt aus.
- **Ungeschützte Balancing-Nachrichten:** `setBalancing` und `resetBalancing` prüft der Server nicht auf Berechtigung; jeder verbundene Client kann alle Spielwerte ändern, auch die Obergrenzen.
- **Punktzahl:** `computeScore` und `collected` stammen vom Client; der Server übernimmt sie, wenn die Typen stimmen.
- **Minikarte:** `docs/GAMEPLAY.md` nennt sie nur auf Touch-Geräten standardmäßig aus; `GameScene.ts` setzt `minimapVisible = false` für alle Geräte.
