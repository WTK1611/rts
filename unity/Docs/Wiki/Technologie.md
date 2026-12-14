# Technologie – Baum, Forschungsziele, Rezepte

Diese Seite ist ein **Vorschlag**. Im Spiel gibt es heute nur die fünf Rezepte unter „Im Spiel“. Alles andere ist geplant und wartet auf die Entscheidungen auf [[Unklar]] (U-30 bis U-37). Werte sind Startwerte zum Ausbalancieren.

Welche dieser Techniken es vor 21 000 Jahren in Frankreich wirklich gab, welche erst später kamen und welche Verarbeitungsketten und Rezepte des Solutréen dazukommen können (Druckretusche, Lorbeerblattspitze, Birkenpech, Knochenfett, Fettlampe, Öhrnadel), steht in [[Steinzeit-Wirtschaft]].

Stand: 13.12.2026.

## Im Spiel (Code, `Rezepte.Alle`)

| Rezept | Zutaten | Ergebnis | Dauer | Soll | Wer |
|---|---|---|---|---|---|
| Klinge | 1 Feuerstein | 2 Klingen | 24 s | 6 | Handwerker am Feuer |
| Faustkeil | 1 Feuerstein | 1 Faustkeil | 30 s | 4 | Handwerker |
| Speer | 1 Holz + 1 Klinge | 1 Speer | 36 s | 6 | Handwerker |
| Korb | 2 Holz | 1 Korb | 40 s | 8 | Handwerker |
| Zelt | 4 Holz + 3 Fell | 1 Zelt | 80 s | 5 | Handwerker |

Werkzeuge bei der Arbeit: der Jäger braucht einen Speer (25 % bricht je Jagd), das Baumfällen einen Faustkeil (10 %). Einzelheiten in [[Wirtschaft]].

## So soll Forschung funktionieren (Vorschlag)

- **Erfahrung statt Forschungsgebäude.** Jeder Gang bringt 1 Punkt in die Fertigkeit der Arbeit (Sammeln, Jagen, Fischen, Handwerk, Feuer). Am Abend am Feuer erzählen die Älteren: jede Person ab 50 gibt 2 Punkte an das gewählte Ziel.
- **Ziel wählen:** Fenster „Technologie“ (Taste T) zeigt den Baum. Ein Klick setzt das nächste Ziel. Ohne Wahl forscht der Stamm am billigsten offenen Ziel.
- **Voraussetzungen:** Ein Ziel öffnet sich, wenn seine Vorgänger bekannt sind und die Fertigkeit genug Punkte hat.
- **Wissen hängt an Menschen:** Stirbt der letzte Kundige, ist die Technik vergessen. Sie lässt sich für die halben Kosten neu lernen.
- **Anzeige:** Neue Technik als Meldung („Der Stamm kennt jetzt: Speerschleuder“), im Baum gold umrandet.

## Technologiebaum

```
STUFE 1 – Feuer und Stein (Start)
  Feuer hüten ──┬── Fackel
                └── Kochgrube ─────────────── Räuchern (Trockengestell)
  Steine schlagen ──┬── Faustkeil ── Baum fällen
                    └── Klinge ──┬── Schilf schneiden ── Korb flechten
                                 ├── Fell schaben ── Lederriemen ──┬── Speer (mit Riemen)
                                 │                                 ├── Tragetuch
                                 │                                 └── Kleidung (Umhang)
                                 └── Holz schnitzen ── Stock, Stab, Keule
  Sammeln ── Beeren, Pilze, Nüsse, Kräuter, Feuerstein

STUFE 2 – Jagd und Gemeinschaft
  Speer ──┬── Einzeljagd (Start)
          ├── Speerschleuder ── Weitwurf (+50 % Reichweite)
          ├── Fischen mit dem Speer ── Harpune (+1 Fisch)
          │   Korb flechten ── Fangkorb (flaches Wasser) ── Reuse (Fisch ohne Aufsicht)
          └── Treibjagd (ab 4 Jägern, Zusammenhalt ≥ 50 %)
  Hund zähmen (Knochen füttern) ── Hundejagd ── Wachhund in der Nacht
  Zelt ── Windschirm ── Winterzelt (Fell doppelt)
  Knochen bearbeiten ── Knochennadel ── genähte Kleidung (Kälteschutz)
  Ocker reiben ── Farbe ── Bemalung, Maske, Totempfahl ── Feiern (+ Zusammenhalt)

STUFE 3 – Übergang zur Sesshaftigkeit
  Bogen (Holz + Sehne) ── Bogenjagd (Vögel, Hasen aus der Ferne)
  Einbaum (Baumstamm + Faustkeil + Feuer) ── Fischen im tiefen Wasser, Inseln erreichen
  Mammutknochenhütte ── Grubenhaus ── Langhaus (feste Siedlung, Lager wird nicht mehr umgezogen)
  Vorratsgrube abdecken ── Wintervorrat (Verderb halbiert)
  Bienen ausräuchern ── Honig (bisher ohne Quelle)
```

## Forschungsziele

| Ziel | Stufe | Voraussetzung | Kosten (Punkte, Fertigkeit) | Öffnet | Modell vorhanden |
|---|---|---|---|---|---|
| Fackel | 1 | Feuer hüten | 20 Feuer | Fackeln am Lager, Licht beim Wandern | Fackel ✔ |
| Kochgrube | 1 | Feuer hüten | 30 Feuer | Fleisch und Fisch +20 % kcal | Kochgrube ✔ |
| Räuchern | 1 | Kochgrube | 40 Feuer | Fleisch und Fisch verderben halb so schnell | Trockengestell ✔ |
| Schilf schneiden | 1 | Klinge | 15 Sammeln | Rohstoff Schilf | – (Schilfbüschel fehlt) |
| Korb flechten | 1 | Schilf schneiden | 20 Handwerk | Rezept Korb aus Schilf | Korb ✔ |
| Lederriemen | 1 | Klinge | 25 Handwerk | Rohstoff Lederriemen | – |
| Holz schnitzen | 1 | Klinge | 20 Handwerk | Stock, Stab, Keule | Stock, Stab, Keule ✔ |
| Speerschleuder | 2 | Speer, Lederriemen | 60 Jagen | +50 % Wurfweite, Jagd aus 9 m statt 6 m | Speerschleuder ✔ |
| Harpune | 2 | Speer, Knochen bearbeiten | 40 Fischen | Fischertrag +1 | Harpune ✔ |
| Fangkorb | 1 | Korb flechten | 20 Fischen | Frauen und Kinder ab 7 fangen im flachen Wasser kleine Fische | – |
| Reuse | 2 | Fangkorb | 50 Fischen | Fischfalle füllt sich ohne Fischer | – |
| Treibjagd | 2 | Speer, Zelt | 80 Jagen | gemeinsame Jagd auf Herden (siehe unten) | – |
| Hund zähmen | 2 | Einzeljagd | 60 Jagen + 10 Knochen | Hundejagd, Wachhund | Hund ✔ |
| Winterzelt | 2 | Zelt, Lederriemen | 50 Handwerk | Kälte im Zelt halbiert | Zelt ✔ |
| Knochennadel | 2 | Knochen bearbeiten | 40 Handwerk | genähte Kleidung, Kälteschutz +30 % | Umhang ✔ |
| Farbe | 2 | Ocker reiben | 30 Handwerk | Bemalung, Maske; Feiern +25 % Zusammenhalt | Maske, Federband ✔ |
| Bogen | 3 | Holz schnitzen, Lederriemen | 120 Jagen | Bogenjagd | Bogen ✔ |
| Einbaum | 3 | Faustkeil, Kochgrube | 120 Handwerk | Fischen im tiefen Wasser | Einbaum ✔ |
| Mammutknochenhütte | 3 | Winterzelt, Treibjagd | 150 Handwerk + 20 Knochen | festes Haus für 6 | Mammutknochenhütte ✔ |
| Grubenhaus | 3 | Mammutknochenhütte | 150 Handwerk | festes Haus für 8 | Grubenhaus ✔ |
| Langhaus | 3 | Grubenhaus | 250 Handwerk | Siedlung, kein Umzug mehr | Langhaus ✔ |
| Honig | 3 | Fackel, Korb flechten | 60 Sammeln | Honig aus Bienenstöcken | Honigwabe ✔ |

## Rezepte (Vorschlag, mit den neuen Rohstoffen)

Schreibweise wie im Beispiel des Nutzers: Zutaten → Ergebnis. „Werkzeug“ wird nicht verbraucht, nutzt sich aber ab.

| Rezept | Zutaten | Werkzeug | Ergebnis | Dauer | Ab Ziel |
|---|---|---|---|---|---|
| Klinge | 1 Feuerstein | – | 2 Klingen | 24 s | Start |
| Faustkeil | 1 Feuerstein | – | 1 Faustkeil | 30 s | Start |
| Lederriemen | 1 Fell | Klinge (5 %) | 3 Lederriemen | 30 s | Lederriemen |
| **Speer** | **1 Klinge + 1 Holz + 1 Lederriemen** | – | 1 Speer | 36 s | Start (ohne Riemen bis Lederriemen bekannt ist) |
| Korb | 3 Schilf | Klinge (5 %) | 1 Korb | 40 s | Korb flechten |
| Tragetuch | 1 Fell + 2 Lederriemen | Klinge | 1 Tragetuch | 40 s | Lederriemen |
| Stock / Stab | 1 Holz | Klinge | 1 Stock | 15 s | Holz schnitzen |
| Keule | 2 Holz + 1 Lederriemen | Klinge | 1 Keule | 30 s | Holz schnitzen |
| Speerschleuder | 1 Holz + 1 Knochen + 1 Lederriemen | Klinge | 1 Speerschleuder | 45 s | Speerschleuder |
| Harpune | 1 Holz + 2 Knochen + 1 Lederriemen | Klinge | 1 Harpune | 45 s | Harpune |
| Knochennadel | 1 Knochen | Klinge | 3 Nadeln | 20 s | Knochennadel |
| Umhang | 2 Fell + 1 Nadel + 2 Lederriemen | – | 1 Umhang | 60 s | Knochennadel |
| Farbe | 1 Ocker + 1 Wasser | – | 3 Farbe | 15 s | Farbe |
| Maske | 1 Holz + 1 Farbe + 1 Lederriemen | Klinge | 1 Maske | 45 s | Farbe |
| Zelt | 4 Holz + 3 Fell | – | 1 Zelt | 80 s | Start |
| Winterzelt | 4 Holz + 6 Fell + 4 Lederriemen | Nadel | 1 Winterzelt | 120 s | Winterzelt |
| Fangkorb | 3 Schilf | Klinge | 1 Fangkorb | 40 s | – (Bildvorlage: Frau kniet mit Fangkorb am Ufer) |
| Reuse | 4 Schilf + 2 Holz | Klinge | 1 Reuse | 60 s | Reuse |
| Bogen | 1 Holz + 2 Lederriemen | Klinge | 1 Bogen | 60 s | Bogen |
| Pfeile | 1 Holz + 1 Klinge | – | 4 Pfeile | 30 s | Bogen |
| Einbaum | 1 Baumstamm (6 Holz) | Faustkeil (20 %), Feuer | 1 Einbaum | 300 s | Einbaum |

## Jagdarten

| Jagdart | Voraussetzung | Wer | Ablauf | Ertrag | Risiko |
|---|---|---|---|---|---|
| **Einzeljagd** | Speer | 1 Jäger (16–54) | pirscht an ein Tier am Rand der Herde, wirft aus 6 m (mit Speerschleuder 9 m); Herde flieht | Rentier: 3 Fleisch, 1 Fell, 1 Knochen; Speer bricht zu 25 % | Verletzung 5 % (Wildschwein 10 %) |
| **Hundejagd** | Hund zähmen | 1 Jäger + Hund | der Hund spürt auf und hetzt das Tier zum Jäger; kürzere Suche (−40 %), Wurf aus 4 m | wie Einzeljagd, Erfolg 90 % statt 70 % | Verletzung 2 %, der Hund kann verletzt werden |
| **Treibjagd** | Treibjagd, ≥ 4 Jäger mit Speeren, Zusammenhalt ≥ 50 % | ganze Gruppe, Kinder ab 12 als Treiber | Treiber gehen in einem Bogen hinter die Herde und scheuchen sie zu den Werfern; 2–4 Tiere auf einmal; auch Mammut und Wisent | 2–4 Tiere, Mammut: 20 Fleisch, 4 Fell, 8 Knochen | Verletzung 8 %, beim Mammut 15 % |

Die Strategie „Alle jagen“ (Taste J, [[Strategien]]) wählt künftig selbst: Treibjagd, wenn sie bekannt ist und genug Jäger da sind, sonst Hundejagd, sonst Einzeljagd.

## Fischfang (Entscheidung 13.12.2026)

Fische fängt man auf drei Arten (siehe [[Unklar]] U-07, U-28):

| Art | Gerät | Wer | Wo | Ablauf | Ertrag (Vorschlag) |
|---|---|---|---|---|---|
| **Speerfischen** | Speer (später Harpune) | Männer und Frauen ab 12 | am Ufer, im knietiefen Wasser | steht still, sticht zu, 50 % Treffer | 1 Fisch je Treffer, Harpune +1 |
| **Fangkorb** | Fangkorb aus Schilf (unten offen, oben ein Loch zum Hineingreifen) | Frauen, Kinder ab 7 helfen | flaches Wasser, Bachläufe | stülpt den Korb über einen Fisch und greift ihn durchs obere Loch | 1–2 kleine Fische je Gang |
| **Reuse** | Reuse aus Schilf und Holz | wer sie stellt und leert | im Fluss, mit der Öffnung gegen die Strömung | bleibt liegen und fängt allein | 1 Fisch je 2 Spielstunden, höchstens 4 darin |

## Jagdbeute ins Lager (Entscheidung 13.12.2026)

Ein gejagtes Tier stirbt wirklich. Der Jäger trägt es ins Lager (große Tiere tragen zwei oder mehr), dort wird es am Trockengestell zerlegt: **Fleisch**, **Fell**, **Knochen**, **Sehnen**. Aus Fell wird mit Klinge und Zeit **Leder** (gegerbt), daraus Lederriemen. Die Herde wird kleiner und wächst langsam nach (siehe [[Unklar]] U-08, U-25).

## Rohstoffe, die dazukommen

| Schlüssel | Quelle | Verwendung | Speicher ([[Lager]]) |
|---|---|---|---|
| `Schilf` | Schilfbüschel am Ufer, Sammlerinnen mit Klinge | Korb, Reuse | neben dem Beerenkorb, Bündel |
| `Lederriemen` | Rezept aus Fell | Speer, Tragetuch, Keule, Bogen, Zelt | Werkzeuggestell |
| `Farbe` | Rezept aus Ocker und Wasser | Maske, Bemalung beim Feiern | Werkplatz |
| `Nadeln` | Rezept aus Knochen | Kleidung | Werkplatz |
