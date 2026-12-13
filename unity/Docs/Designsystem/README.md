# Stämme – Gestaltung

Das Design-System des Steinzeit-Strategiespiels **Stämme – Jäger und Sammler**: Ocker und Kreide auf dunklem Stein, Rahmen aus Holz und Leder, Bilder wie Höhlenmalerei. Eine Quelle für Farben, Schrift, Abstände, Bewegung und Lautstärken der Spieloberfläche (Unity, uGUI) und für das Wiki.

**Quelle im Code:** `unity/Assets/Landschaft/Scripts/Gestaltung.cs`. Builder und Laufzeitskripte holen ihre Werte dort; dieses System zeigt dieselben Werte.

## Grundsätze

1. **Höhlenmalerei statt Interface.** Zeichen sind gemalte Piktogramme in Ocker auf Stein, keine Linien-Icons. Flächen sind Steinplatten mit leichtem Verlauf (`stein` → `stein-tief`) und `steinrand`.
2. **Eine Schriftgröße.** Alle Spieltexte haben dieselbe Bildschirmgröße (`schrift`, 12 Einheiten der 1600er Kopfleiste). Hervorhebung nur über Fettdruck (`schrift-fett`) und Farbe, nie über die Größe. Ausnahme: Tastenbuchstaben auf Strategieknöpfen und Kompassplaketten gehören zur Grafik (`Schriftfest`).
3. **Die Landschaft bleibt sichtbar.** Leisten sind durchscheinend (`leistengrund`), Fenster höchstens 60 % der Bildhöhe, die Kopfleiste höchstens 10 %.
4. **Farbe sagt Zustand.** `plus`/`minus` für die Bilanz, `warnung` pulsiert bei leerem Vorrat, `gold` heißt gewählt. Rot nie als Schmuck.
5. **Alles skaliert mit dem Bildschirm.** Kopfleiste und Symbole wachsen mit der Bildbreite, übriger Platz geht in die Abstände.

## Farben

| Token | Wert | Wofür |
|---|---|---|
| `stein` / `stein-tief` | #3a3029 / #2c241f | Steinplatten, Karten |
| `steinrand` | #6b5844 | Ränder, Trenner |
| `ocker` | #e0a04a | Piktogramme, Akzent |
| `kreide` | #f2e6d0 | helle Zeichen, Titel |
| `roetel` | #c9553b | Gefahr, Kälte (Zeichen) |
| `holz` | #9e733d | Fenster- und Kachelrahmen |
| `gold` | #f5d17a | gewählt |
| `text` / `text-gedaempft` / `titel` | #f2ede0 / #a6a194 / #dbc799 | Text |
| `plus` / `minus` / `warnung` | #8ce673 / #ff8066 / #ff594d | Bilanz und Warnung |

Kontrast: `text` auf `stein` 10:1, `ocker` auf `stein` 5,1:1, `text-gedaempft` auf `stein-tief` 6:1. `roetel` auf `stein` reicht nur für Zeichen (3:1); roter Text nimmt `warnung`.

## Schrift

Im Spiel Unitys `LegacyRuntime` (Arial-artig) mit Schatten `schatten-schrift`; im Web Arial/Helvetica für Text und Georgia für Titel. Keine eigenen Schriftdateien.

## Bilder

Statuskacheln, Strategieknöpfe und der Einstellungsknopf sind mit ElevenLabs gemalt: *cave painting, ochre and chalk pigment on dark stone, simple pictogram, centered, square, no text*. `status-kacheln.py` misst das Motiv an der Ockerfarbe und schneidet so zu, dass die längste Seite 78 % der Kachel füllt; so wirken alle gleich groß. Rahmen und Kompassring sind gemaltes Holz.

<img src="/_blob/1f7bbe68109bb243eef4b3f3968e82f4" width="56" height="56" alt="Beeren" style="border-radius:8px"> <img src="/_blob/1c64ace5ded763d074d0d5f60543d6dc" width="56" height="56" alt="Holz" style="border-radius:8px"> <img src="/_blob/f82c7c87d93ae7b1ce6e650d33225c3c" width="56" height="56" alt="Feuerstein" style="border-radius:8px"> <img src="/_blob/39694049bc32c3814782a94349de1963" width="56" height="56" alt="Zelte" style="border-radius:8px"> <img src="/_blob/082912148f8ee6e518cbafa73ff0fd12" width="56" height="56" alt="Einstellungen" style="border-radius:8px">

## Bausteine

Kopfleisten-Posten, Einstellungsknopf, Hinweisfeld, Strategieknopf, Sammelauswahl, Auswahlfenster, Banner (untere Leiste, drei Entwürfe offen) und Meldungszeile. Jeder Baustein nennt seine Tokens und die Unity-Klasse, die ihn baut.

## Ton

Grundlautstärken: `ton-gesamt` 1, `ton-umgebung` 0,55, `ton-wetter` 0,7, `ton-auswahl` 0,8, `ton-donner` 1.
