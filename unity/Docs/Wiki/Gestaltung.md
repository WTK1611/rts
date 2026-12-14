# Gestaltung: das Design-System von Stämme

Eine Quelle für alles, was man sieht und hört: `unity/Assets/Landschaft/Scripts/Gestaltung.cs`. Die Builder (Kopfleiste, Strategieleiste, Auswahlfenster, Minikarte) und die Laufzeitskripte holen Farben, Schrift, Abstände, Bewegung und Lautstärken dort, statt sie selbst festzulegen. Auch dieses Wiki ist danach gestaltet.

Alle Tokens und Bausteine als Nachschlagewerk, aus dem Design-System-Artefakt „Stämme – Gestaltung“: [[Designsystem]].

**Stil:** Höhlenmalerei. Ocker und Kreide auf dunklem Stein, Rahmen aus Holz und Leder, Bilder wie mit Erdfarben auf Fels gemalt.

![Gestaltungsblatt: Farben, Maße, Statuskacheln, Strategieknöpfe und Bausteine](../Entwuerfe/Gestaltung/Gestaltung_Blatt.png)

## Farben

| Name | Wert | Wofür |
|---|---|---|
| Grund | rgba(23, 18, 13, 0,66) | Kopfleiste und Einstellungsknopf, durchscheinend |
| Hinweisgrund | rgba(18, 15, 13, 0,94) | Hinweisfeld beim Überfahren |
| Fenstergrund | rgba(15, 18, 15, 0,9) | Auswahlfenster, Banner, Sammelauswahl |
| Stein | #3a3029 | Flächen |
| Steinrand | #6b5844 | Ränder, Trenner |
| Ocker | #e0a04a | Zeichen, Akzent |
| Kreide | #f2e6d0 | Titel, helle Zeichen |
| Rötel | #c9553b | Gefahr, Kälte |
| Holz | #9e733d | Rahmen von Fenster und Kacheln |
| Gold | #f5d17a | gewählt (Strategieknopf, Zeile der Sammelauswahl) |
| Text | #f2ede0 | Fließtext |
| Gedämpft | #a6a194 | Nebentext, Obergrenze |
| Titel | #dbc799 | Überschriften, Posten-Titel |
| Plus / Minus | #8ce673 / #ff8066 | Bilanz in der Kopfleiste |
| Warnung | #ff594d | Vorrat am Ende, rot pulsierend |
| Balken | Grün #73c759, Gelb #e6cc4d, Orange #f2993f, Rot #e64d40 | Tempo, Kraft, Verfassung, Fortschritt |

## Schrift

- **Eine Größe überall:** `Gestaltung.Schrift` = 12 Einheiten der 1600er Kopfleiste. `Schriftmass` rechnet sie in Bildschirmpixel um (12 · Skalierung der Leinwand · `Spielstatus.Skala`) und setzt jeden Text der Oberfläche auf genau diese Größe, auch in verkleinerten Fenstern. Hervorhebung nur über **Fettdruck** und Farbe, nie über die Größe.
- **Ausnahmen** tragen den Marker `Schriftfest`: der Tastenbuchstabe auf den Strategieknöpfen und die Plaketten N/O/S/W am Kompassring. Sie gehören zur Grafik.
- Schriftart im Spiel: Unitys `LegacyRuntime`, mit Schatten (1, −1) in Schwarz zu 80 %. Im Wiki und in Entwürfen sind Titel in Georgia gesetzt.

## Maße und Bewegung

| Wert | Größe |
|---|---|
| Abstände XS, S, M, L, XL | 3, 6, 8, 12, 16 Einheiten |
| Kachelradius | 16 % der Kantenlänge |
| Kopfleiste | 60 Einheiten hoch, höchstens 10 % der Bildhöhe |
| Zeile in Listen | 2 × Schrift |
| Auswahlfenster | höchstens 60 % der Bildhöhe (Porträt und Kacheln schrumpfen, die Schrift nicht) |
| Puls der Bilanz | 0,7 s, Faktor 2,2 |
| Meldung | 6 s sichtbar |
| Überblenden | 0,5 s |

## Ton

Grundlautstärken der Geräuschgruppen (0–1): Gesamt 1, Umgebung 0,55, Wetter 0,7, Auswahl 0,8, Donner 1. Siehe [[Geraeusche]].

## Bausteine

| Baustein | Aussehen | Code |
|---|---|---|
| Kopfleiste | Steingrund, gemalte Kachel, Zahl fett, Obergrenze gedämpft, Bilanz grün/rot | `SpielstatusBauer`, `Spielstatus` ([[Statusleiste]]) |
| Einstellungsknopf | 3D-Steinknopf mit dem Steinrad in Ocker, rechts neben der Leiste, gleiche Kachelgröße; öffnet das Einstellungsfenster (Hinweisgrund, goldene Linie oben, Regler mit goldener Füllung und Steingriff) | `SpielstatusBauer`, `EinstellungenBauer` |
| Hinweisfeld | fast deckender Stein, Titel in der Titelfarbe | `Spielstatus` |
| Strategieknopf | Steinplatte, gemaltes Bild, Taste unten rechts, gewählt mit Goldrand, Fortschrittsbalken | `StrategieBauer`, `StrategieLeiste` ([[Strategien]]) |
| Sammelauswahl | Fenstergrund, gewählte Zeile in Gold; Breite und Zeilenhöhe aus der Schriftgröße | `StrategieLeiste.FeldAnpassen` |
| Auswahlfenster | Holzrahmen um Porträt und Kacheln, Balken in den Balkenfarben | `AuswahlBauer`, `Auswahl` ([[Oberflaeche]]) |
| Banner (unten), „Felsband“ | Steinplatte im gemalten Holzrahmen, Abschnitte mit Ocker-Piktogramm, Wert fett, Zusatz gedämpft, Steinfugen; Mondphase; Tagesbahn mit Sonne oder Mond | `SpielstatusBauer.Banner` |
| Meldungen | Zeilen über dem Banner, verblassen nach 6 s | `Meldungen` |
| Minikarte | Kompassring aus Holz mit Plaketten | `MinikarteBauer` |

## Bilder

- **Statuskacheln, Strategieknöpfe, Einstellungsknopf:** gemalt mit ElevenLabs als Höhlenmalerei, Ocker und Kreide auf dunklem Stein, quadratisch mit runden Ecken. `unity/Tools/status-kacheln.py` misst das Motiv an der Ockerfarbe und schneidet so zu, dass die längste Seite 78 % der Kachel füllt. Dadurch wirken alle Symbole gleich groß.
- **Rahmen und Kompassring:** gemaltes Holz, als Single-Sprite importiert.
- **Neue Bilder** folgen derselben Vorgabe: *cave painting, ochre and chalk pigment on dark stone, simple pictogram, centered, square, no text*.

## Entwürfe

### Untere Statusleiste (Banner)

Drei Vorschläge für ein Spieldesign der unteren Leiste, gezeichnet auf echtem Spielhintergrund (Quelle `unity/Docs/Entwuerfe/Unterleiste/entwuerfe.html`). **Eingebaut ist A, das Felsband** (13.12.2026, Einzelheiten in [[Statusleiste]]), zusätzlich verziert mit dem Holzrahmen des Auswahlfensters und mit einem Mondabschnitt. B und C bleiben als Alternativen.

![Entwürfe für die untere Statusleiste: A Felsband, B Sonnenbogen, C Kerbholz](../Entwuerfe/Unterleiste/Unterleiste_Entwuerfe.png)

| Entwurf | Idee | Stärken | Schwächen |
|---|---|---|---|
| A Felsband | dieselbe Steinplatte wie die Kopfleiste, Ocker-Piktogramme (Hand, Blatt, Sonne/Mond, Wind/Wolke, Flamme), Sonne oder Mond wandert auf einer Lederbahn mit Aufgang und Untergang | passt am besten zur Kopfleiste, ruhig, gut lesbar; nachts Kreide und Rötel | wenig eigener Charakter |
| B Sonnenbogen | Halbkreis in der Mitte: Sonnenbahn von Aufgang bis Untergang, Uhrzeit groß darunter; Stamm und Wetter auf zwei Platten links und rechts | die Tageszeit ist auf einen Blick klar, starker Mittelpunkt | braucht mehr Höhe, verdeckt mehr Spielfeld |
| C Kerbholz | Holzbrett mit Lederschildern, der Tag als 24 eingeschnittene Kerben, vergangene in Ocker | sehr steinzeitlich, erzählt den Tag als Zählholz | Holz neben Stein bricht mit der Kopfleiste, Kerben sind kleiner als eine Bahn |

![Felsband im Spiel, mit Holzrahmen](../Entwuerfe/Unterleiste/Felsband_im_Spiel.png)

![Felsband nachts](../Entwuerfe/Unterleiste/Felsband_nachts.png)
