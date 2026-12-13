# Lager und Speicher (Unity-Sammel-Testszene)

Jeder Rohstoff hat im Lager **einen festen Speicher**. Dort laden die Sammler ihn ab, und dort sieht man, wie viel davon da ist: am 3D-Modell (Stücke hängen, liegen oder stehen, der Korb füllt sich, der Holzstapel wächst) und im linken Kasten, sobald man den Speicher anklickt. Code: `Speicher.cs` (Füllstand, Ablage, Verzeichnis), `SammeltestSzene.Speicherorte()` (Aufbau), `Sammler.HeimTragen()` / `Abladeort` (Abladen), `Auswahl` (Balken im Fenster), `Spielstatus` (Klick in der Statusleiste).

![Lager mit allen Speichern](../Tests/speicher_lager.jpg)

## Welcher Rohstoff wohin

Winkel im Uhrzeigersinn von Norden (+z), Abstand vom Lagerfeuer in Metern.

| Rohstoff | Speicher | Ort | Füllstand im 3D | Modelle |
|---|---|---|---|---|
| Beeren | **Beerenkorb** | 1,3 m @ 60°, am Feuer | Beerenhaufen steigt im Korb | `Korb_Leer_01` (× 2,2) + `Fuellung_Beeren_01` |
| Pilze | **Pilzkorb** | 1,3 m @ 82°, neben dem Beerenkorb | Pilzhaufen steigt | `Korb_Leer_01` + `Fuellung_Pilze_01` |
| Nüsse, Honig | **Vorratsgrube** (offen, Felldecke eingerollt am Rand) | 3,9 m @ 30° | 4 Nusshaufen, 3 Waben in der Grube | `Vorratsgrube_<Jz>`, `Nuesse_01`, `Honigwabe_01` |
| Wasser | **Wasserschläuche** auf einem Fell | 4,6 m @ 52° | 0–6 Schläuche | `Fell_Haut_01`, `Lederbeutel_01` |
| Fleisch, Fisch, Fell | **Trockengestell** (leer gebaut, zwei Stangen) | 4,1 m @ 270° | oben links 5 Fleischstreifen, oben rechts 3 Felle, unten 5 Fische | `Trockengestell_<Jz>`, `Fleischstreifen_01`, `Fell_Haut_01`, `Fisch_Beute_01` |
| Knochen | **Knochenhaufen** | 4,75 m @ 247°, neben dem Gestell | 0–8 Knochen in Lagen | `Knochen_01` |
| Holz | **Holzstapel** | 4,2 m @ 150° | der Stapel wächst gleichmäßig von 60 % auf 125 %; leer verschwindet er | `Holzstapel_<Jz>` |
| Feuerstein, Ocker | **Werkplatz** des Handwerkers, auf einem Fell | 2,25 m @ 284° | 0–6 Knollen, 0–4 Ockerbrocken | `Fell_Haut_01`, `Feuerstein_Knolle_01`, `Ocker_01` |
| Kräuter | **Kräutergestell** (kleines Trockengestell, × 0,6) | 4,4 m @ 0° | 0–6 Kräuterbündel hängen | `Trockengestell_<Jz>`, `Kraeuterbuendel_01` |

Hergestelltes (Klingen, Speere, Faustkeile, Körbe, Zelte) hat keinen Speicher. Das Fellbündel am Feuer ist Schmuck.

## Füllstand

| Regel | Wert | Code |
|---|---|---|
| Anteil | Bestand ÷ Obergrenze des Stammes (`Stamm.Obergrenze`) | `Speicher.Anteil()` |
| gezeigte Stücke | 0 bei leerem Vorrat, sonst ⌈Anteil · Plätze⌉, mindestens 1 | `Speicher.Sichtbar()` |
| Korbfüllung | unsichtbar, wenn leer; Höhe von 2 cm bis zum Rand (11,5 cm), Breite 72 → 100 % (der Korb ist unten schmaler) | `Fuellung`, `FuellungUnten/Oben` |
| Holzstapel | Maßstab 0,6 → 1,25 der Grundgröße, leer unsichtbar | `Wachsen`, `WachsenVon/Bis` |
| Takt | alle 0,5 s nachgezogen | `Speicher.Update()` |

![Trockengestell leer](../Tests/speicher_leer.jpg) ![Trockengestell voll](../Tests/speicher_voll.jpg)

## Abladen

- Wer heimträgt, geht zum Speicher seines **Hauptertrags** (der erste Ertrag des Gangs mit Menge, beim Jäger Fleisch), zur **Ablage**: ein Punkt 0,5 m vor dem Speicher auf der Feuerseite, mit 0,15–0,45 m Streuung (`Speicher.Ablageplatz()`).
- Ohne passenden Speicher bleibt es beim alten Ablageplatz neben dem Feuer (`Sammler.Lager`).
- Die Meldung nennt den Ort: „Monika hat Beeren gesammelt (+3 Beeren, in den Beerenkorb)“ (`Sammler.Speicherort()`).
- Behoben: Der Holzsammler brachte früher auch Beeren zum Holzstapel, weil sein Ablageplatz fest war.

## Im linken Kasten

Ein Klick auf einen Speicher zeigt:

- Titel („Trockengestell“), darunter **„Vorrat: 67 % voll“**.
- Je Rohstoff eine Zeile mit Name, Balken und „Bestand / Obergrenze“. Die Balkenfarbe ist rot bei leerem Vorrat, gelb unter 25 %, sonst grün.
- „Lager des Stammes“, und wie viele gerade etwas hierher bringen.
- „Speichert: … / Hier laden ab: …“ mit den Aufgaben, deren erster Ertrag hierher gehört (`Befehle.SpeicherText()`).

![Trockengestell im Auswahlfenster](../Tests/speicher_trockengestell.jpg)

## In der Statusleiste

Der Hinweis jedes Rohstoffs nennt seinen Speicher („Lager: Trockengestell (Klick zeigt es)“). Ein Klick auf den Rohstoff wählt den Speicher und fährt die Kamera hin (`Auswahl.WaehleObjekt()`).

## Auswahlring

Gewählte Objekte bekommen einen gelben Ring **außen um ihren Umriss** (halbe größte Breite + 0,12 m, 0,1 m breit), dessen Punkte jeweils 4 cm über dem Gelände liegen, damit er am Hang nicht einsinkt (`Auswahl.Objektring()`). Früher lag der Ring unter Zelt und Gestell und zeigte zudem nach unten, war also von oben gar nicht zu sehen. Das galt auch für den Ring unter Menschen und Tieren.

## Umziehen

Das ganze Lager lässt sich abbauen, an einen anderen Platz tragen und dort wieder aufstellen (Strategie **Lager abbauen / Lager aufbauen**, Taste U, siehe [[Strategien]]). Alle Speicher werden dabei eingepackt und behalten ihre Bestände; am neuen Platz stehen sie im selben Abstand zum Feuer (gedreht, wenn es nicht anders passt), und die Sammler laden wieder an ihnen ab.

## Tests

| Test | prüft |
|---|---|
| `LogikTests.Speicher_SichtbareStueckeFolgenDemVorrat` | 0 / 1 / halb / voll / über voll → 0, 1, 3, 5, 5 Stücke |
| `LogikTests.Speicher_BeschreibungStimmt`, `Speicher_OrtInDerMeldung` | Texte im Fenster und in der Meldung |
| `SzenenTests.Lager_JederRohstoffHatGenauEinenSpeicher` | 13 Rohstoffe, je ein Speicher mit Titel, Ablage, Stücken; im Lager, nicht im Zelt, nicht statisch |
| `SimulationTests.Speicher_ZeigenDenVorratImLagerUndImFenster` | Gestell leer/voll/halb, Balken und Zahlen im Fenster, Auswahlring nach oben und außen, Korbfüllung steigt |
| `SimulationTests.Speicher_SammlerLadenAmPassendenSpeicherAb` | jeder Sammler mit Ertrag hat den passenden Speicher, der erste Abladende steht an dessen Ablage |
