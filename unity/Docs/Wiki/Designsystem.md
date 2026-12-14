# Designsystem

Das Design-System **„Stämme – Gestaltung“** als Nachschlagewerk: Grundsätze, alle Tokens und die Bausteine der Oberfläche. Es liegt als Claude-Artefakt (Typ „Design System“) vor; eine Kopie seiner Dateien steht in `unity/Docs/Designsystem/` (`tokens.json`, `design-system.json`, `components/<Baustein>/README.md` und `preview.html`). Diese Seite schreibt `scripts/designsystem-wiki.py` aus der Kopie. Quelle im Code bleibt `Gestaltung.cs`; Erklärungen zu Bildregeln, Kopfleiste und Entwürfen stehen auf [[Gestaltung]].

![Bausteine des Design-Systems](../Designsystem/Bausteine.jpg)

## Grundsätze

1. **Höhlenmalerei statt Interface.** Zeichen sind gemalte Piktogramme in Ocker auf Stein, keine Linien-Icons. Flächen sind Steinplatten mit leichtem Verlauf (`stein` → `stein-tief`) und `steinrand`.
2. **Eine Schriftgröße.** Alle Spieltexte haben dieselbe Bildschirmgröße (`schrift`, 12 Einheiten der 1600er Kopfleiste). Hervorhebung nur über Fettdruck (`schrift-fett`) und Farbe, nie über die Größe. Ausnahme: Tastenbuchstaben auf Strategieknöpfen und Kompassplaketten gehören zur Grafik (`Schriftfest`).
3. **Die Landschaft bleibt sichtbar.** Leisten sind durchscheinend (`leistengrund`), Fenster höchstens 60 % der Bildhöhe, die Kopfleiste höchstens 10 %.
4. **Farbe sagt Zustand.** `plus`/`minus` für die Bilanz, `warnung` pulsiert bei leerem Vorrat, `gold` heißt gewählt. Rot nie als Schmuck.
5. **Alles skaliert mit dem Bildschirm.** Kopfleiste und Symbole wachsen mit der Bildbreite, übriger Platz geht in die Abstände.

## Farben

| Token | Wert | Wofür |
|---|---|---|
| `grund` | `#1c1713` | Tiefster Grund: Seiten, Fensterhintergrund im Web. Text darauf: text, kreide, ocker. |
| `stein` | `#3a3029` | Flächen: Kopfleiste, Strategieknopf, Karten. Text darauf: text (10:1), ocker (5,1:1). |
| `stein-tief` | `#2c241f` | Untere Hälfte des Steinverlaufs, Kachelgrund. |
| `steinrand` | `#6b5844` | Ränder, gepunktete Trenner, Umrisse der Steinplatten (3:1 auf grund). |
| `leistengrund` | `rgba(23, 18, 13, 0.66)` | Grund der Kopfleiste im Spiel, durchscheinend über der Landschaft (Gestaltung.Grund). |
| `hinweisgrund` | `rgba(18, 15, 13, 0.94)` | Hinweisfeld beim Überfahren, fast deckend (Gestaltung.Hinweisgrund). |
| `fenstergrund` | `rgba(15, 18, 15, 0.9)` | Auswahlfenster, Banner, Sammelauswahl (Gestaltung.Fenstergrund). |
| `ocker` | `#e0a04a` | Die Erdfarbe der Höhlenmalerei: Piktogramme, Akzente, Links. Nie als Fläche unter Fließtext. |
| `kreide` | `#f2e6d0` | Helle Zeichen und Titel, Nachtfarbe der Tagesbahn. |
| `roetel` | `#c9553b` | Gefahr und Kälte als Zeichenfarbe. Für Text auf stein warnung nehmen. |
| `holz` | `#9e733d` | Rahmen von Auswahlfenster und Porträtkacheln (Gestaltung.Holz). |
| `gold` | `#f5d17a` | Gewählt: Strategieknopf, Zeile der Sammelauswahl. |
| `text` | `#f2ede0` | Fließtext und Zahlen auf stein, grund, fenstergrund. |
| `text-gedaempft` | `#a6a194` | Nebentext: Obergrenze /40, Zusätze im Banner (6:1 auf stein-tief). |
| `titel` | `#dbc799` | Titel der Postengruppen, Überschriften. |
| `plus` | `#8ce673` | Bilanz positiv (+3). |
| `minus` | `#ff8066` | Bilanz negativ (−2). |
| `warnung` | `#ff594d` | Vorrat am Ende, pulsierend; Kältewarnung als Text. |
| `balken-gruen` | `#73c759` | Balken voll/gut (Tempo, Verfassung). |
| `balken-gelb` | `#e6cc4d` | Balken mittel. |
| `balken-orange` | `#f2993f` | Balken knapp. |
| `balken-rot` | `#e64d40` | Balken leer, Gefahr. |

## Schrift

Familien: `spiel` = Arial, "Helvetica Neue", Helvetica, sans-serif, `titel` = Georgia, "Times New Roman", serif.

| Stil | Gruppe | Größe / Zeile | Gewicht | Wofür | Beispiel |
|---|---|---|---|---|---|
| `schrift` | Spiel | 12px / 16px | 400 | Die EINE Größe aller Spieltexte (12 Einheiten der 1600er Leiste, Schriftmass rechnet sie in Bildschirmpixel um). | Beeren 24/40 +3 |
| `schrift-fett` | Spiel | 12px / 16px | 700 | Hervorhebung nur über Fettdruck: Bestand, Name, gewählte Zeile. | Stamm der Mammuts |
| `titel-gross` | Web | 38px / 1.1 | 700 | Seitentitel im Wiki und in Entwürfen. | Stämme – Jäger und Sammler |
| `titel` | Web | 24px / 1.25 | 700 | Abschnittstitel im Wiki. | Farben |
| `karte` | Web | 17px / 1.3 | 700 | Kartentitel in ocker. | Wirtschaft |
| `fliesstext` | Web | 16px / 1.6 | 400 | Fließtext im Wiki. | Ein Steinzeit-Strategiespiel |

## Abstände

| Token | Wert | Wofür |
|---|---|---|
| `abstand-xs` | `3px` | Zwischen Zahl und Obergrenze. |
| `abstand-s` | `6px` | Zwischen Symbol und Wert. |
| `abstand-m` | `8px` | Innenabstand kleiner Chips. |
| `abstand-l` | `12px` | Zwischen Posten der Leiste. |
| `abstand-xl` | `16px` | Innenrand von Fenstern und Leisten. |
| `zeile` | `24px` | Zeilenhöhe in Listen = 2 × Schrift (Sammelauswahl). |
| `leistenhoehe` | `60px` | Kopfleiste, höchstens 10 % der Bildhöhe. |

## Radien

| Token | Wert | Wofür |
|---|---|---|
| `radius-s` | `6px` | Kleine Kacheln in der Leiste (30 px). |
| `radius-m` | `10px` | Fenster, Hinweisfeld, Statuskachel 56 px (16 %). |
| `radius-l` | `14px` | Steinplatten: Kopfleiste, Strategieknopf, Felsband. |
| `radius-rund` | `999px` | Lederschilder, Punkte. |

## Schatten

| Token | Wert | Wofür |
|---|---|---|
| `schatten-platte` | `0 4px 14px rgba(0, 0, 0, 0.6)` | Steinplatten über der Landschaft. |
| `schatten-schrift` | `1px 1px 0 rgba(0, 0, 0, 0.8)` | Textschatten aller Spieltexte (1, −1, α 0,8). |

## Dauer

| Token | Wert | Wofür |
|---|---|---|
| `puls` | `0.7s` | Bilanzpuls, Faktor 2,2. |
| `meldung` | `6s` | Meldungszeile sichtbar. |
| `ueberblenden` | `0.5s` | Ein- und Ausblenden. |

## Lautstärken

| Token | Wert | Wofür |
|---|---|---|
| `ton-gesamt` | `1` | Gesamtlautstärke. |
| `ton-umgebung` | `0.55` | Jahreszeit- und Tageszeitschleifen. |
| `ton-wetter` | `0.7` | Wind, Sturm, Regen, Schnee. |
| `ton-auswahl` | `0.8` | Laut beim Wählen. |
| `ton-donner` | `1` | Donner. |

## Bausteine

### Kopfleistenposten

Ein Vorrat in der Kopfleiste: gemalte Kachel, Bestand fett, Obergrenze gedämpft, Bilanz grün oder rot.

- Grund `leistengrund`, Rand `steinrand`, Radius `radius-l`; Abstand zwischen Posten mindestens `abstand-l`, übriger Platz der Bildbreite geht in die Abstände.
- Bestand `schrift-fett` in `text`, Obergrenze `schrift` in `text-gedaempft`, Bilanz `plus`/`minus`; nach einem Zugang pulsiert die Bilanz (`puls`).
- Leerer Vorrat: Bestand in `warnung`, pulsierend.
- Unity: `SpielstatusBauer`, `Spielstatus.Einpassen()`.

### Einstellungsknopf

Das Steinrad rechts oben neben der Kopfleiste, in derselben Kachelgröße wie die Vorräte.

- Steinplatte (`stein` → `stein-tief`, `steinrand`, `radius-l`), Kachel gemalt in `ocker`.
- Endet bündig am rechten Bildrand, ohne Lücke zur Leiste.
- Unity: `SpielstatusBauer` (Knopf `Einstellungen`).

### Hinweisfeld

Erklärung beim Überfahren eines Postens: Titel, Bestand, Quelle, Verbrauch.

- Grund `hinweisgrund`, Rand `steinrand`, Radius `radius-m`; Titel `schrift-fett` in `titel`, Rest `schrift` in `text`.
- Erscheint unter dem Posten, bleibt im Bild.
- Unity: `Spielstatus.Hinweisfeld`.

### Strategieknopf

Eine Stammesstrategie, per Klick oder Taste: gemaltes Bild auf Steinplatte, Taste unten rechts.

- Platte `stein` → `stein-tief`, Rand `steinrand`; gewählt: Rand `gold`, darunter ein Fortschrittsbalken.
- Tastenbuchstabe ist `Schriftfest` (Teil der Grafik), weiß mit Schatten.
- Tasten: H Lager, V Verteidigen, G Sammeln, J Jagen, R Erholen, Z Zelte, T Jeder seine Arbeit.
- Unity: `StrategieBauer`, `StrategieLeiste`.

### Sammelauswahl

Das Feld neben dem Knopf „Alle sammeln“: acht Sachen, die gewählte in Gold.

- Grund `fenstergrund`, Rand `steinrand`, Radius `radius-m`; Zeilenhöhe `zeile` (2 × Schrift), Symbol 1,6 × Schrift, Breite aus dem längsten Namen.
- Gewählt: `gold`, fett, leicht hinterlegt.
- G bei offenem Feld schaltet weiter, bei geschlossenem öffnet es das Feld; bleibt 6 s offen.
- Unity: `StrategieLeiste.FeldAnpassen()`.

### Auswahlfenster

Links mittig: Porträt im Holzrahmen, Name mit Alter und Geschlecht, Balken für Tempo, Kraft und Verfassung, Tätigkeit.

- Grund `fenstergrund`, Rahmen `holz` (gemalter Rahmen aus gebundenen Ästen), Balken in `balken-gruen` … `balken-rot`.
- Höchstens 60 % der Bildhöhe: Porträt und Kacheln schrumpfen, die Schrift nicht.
- Mehrere Gewählte: kleine Porträtkacheln (3 Spalten) im `holz`-Rahmen.
- Unity: `AuswahlBauer`, `Auswahl`.

### Banner

Stamm, Jahreszeit, Uhrzeit, Wetter und Temperatur über dem Tagesbalken mit Auf- und Untergang.

- Heute: Chips mit Punkt auf `fenstergrund`, Wert `schrift-fett`, Zusatz `text-gedaempft`, Tagesbalken grün.
- Drei Entwürfe für ein Spieldesign liegen vor (A Felsband, B Sonnenbogen, C Kerbholz, Bild in Assets → Entwürfe); die Vorschau zeigt A: Steinplatte wie die Kopfleiste, Ocker-Piktogramme, Sonne wandert auf einer Lederbahn.
- Unity: `SpielstatusBauer.Banner()`.

### Meldung

Eine Zeile über dem Banner, was der Stamm gerade geschafft hat; verblasst nach `meldung` (6 s).

- `schrift` in `text`, Schatten `schatten-schrift`, ohne Grund; Zahlen in Klammern.
- Neueste unten, ältere blassen aus (`ueberblenden`).
- Unity: `Meldungen.Melde()`.

## Bildgruppen

- **Entwuerfe:** Unterleiste_Entwuerfe
- **Rahmen:** Rahmen, Kompassring
- **Statuskacheln:** Beeren, Einstellungen, Faustkeile, Fell, Feuerstein, Fisch, Fleisch, Frauen, Holz, Honig, Kinder, Klingen, Knochen, Koerbe, Kraeuter, Maenner, Nuesse, Ocker, Pilze, Speere, Wasser, Zelte
- **Strategien:** Lager, Verteidigen, Sammeln, Jagen, Erholen, Zelte, Selbst

## Stand gegen den Code (13.12.2026)

Das Artefakt zeigt den Stand vom Mittag des 13.12.2026. Seither geändert, im Code (`Gestaltung.cs`) gilt:

- **Einstellungsknopf** ist ein 3D-Steinknopf wie die Strategieknöpfe und öffnet das Einstellungsfenster mit sechs Lautstärkereglern (siehe [[Statusleiste]], [[Oberflaeche]]).
- **Lautstärken:** `ton-donner` 0,9 (nicht 1), neu `ton-tiere` 0,8 für die Tierrufe ([[Geraeusche]]).
