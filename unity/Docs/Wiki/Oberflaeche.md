# Oberfläche: was auf dem Bildschirm steht (Unity-Sammel-Testszene)

Die Spieloberfläche besteht aus vier festen Flächen und einer Auswahl in der Welt. Alles ist uGUI auf einer Leinwand (Bezugsgröße 1600 × 900 beim Bau; zur Laufzeit hebt `Spielstatus` die Bezugsbreite auf die gemessene Leistenbreite + 12 an, damit die Leiste ins Fenster passt). Der Editor baut sie beim Szenenbau (`SpielstatusBauer`, `MinikarteBauer`, `AuswahlBauer`), zur Laufzeit füllen `Spielstatus`, `Minikarte`, `Auswahl` und `Befehle` sie.

![Unity-Editor mit der Sammel-Testszene](../Modelle/Unity_Editor_Sammeltest.jpg)

| Fläche | Wo | Zeigt | Bedienung | Seite |
|---|---|---|---|---|
| **Statusleiste** | oben, eine Zeile | Stamm (Männer, Frauen, Kinder), Lebensmittel, Rohstoffe, Hergestelltes: je Posten ein Symbol (Bild des 3D-Modells, beim Szenenbau gerendert, wie beim Zelt), Bestand/Obergrenze, Füllbalken und Bilanz (+/− der letzten Minute) | Mouse-over über einem Posten öffnet eine Erklärung mit Quelle, Verbrauch und Rezept | [[Statusleiste]] |
| **Stammesbanner** | unten mittig | Stammesname, Kopfzahl, Jahreszeit mit Viertel, Uhrzeit mit Tageszeit, Wetter mit Wind, Temperatur (°C und Wort); darunter ein Balken mit dem Tagesfortschritt (leer um Mitternacht, halb mittags) | Mouse-over auf jedem Chip erklärt ihn | [[Wetter-und-Zeit]] |
| **Minikarte** | unten rechts, rund | Gelände, Wasser, Lager und Figuren von oben; die Karte dreht sich mit der Kamera (Q/E, rechte Maustaste), die Blickrichtung zeigt nach oben und die Plaketten N/O/S/W wandern am Ring mit (Schrift bleibt aufrecht); Unbekanntes schwarz, Erkundetes gedämpft, Sichtbares voll; ein Keil zeigt die Blickrichtung der Kamera | keine Klicks | [[Steuerung]] |
| **Auswahlfenster** | links, vertikal mittig | Porträt, Name, Alter, Gruppe, Verfassung mit Balken, Tätigkeit; bei Objekten Art, Jahreszeiten-Gestalt, Maße, Sammelziel; bei mehreren Gewählten kleine Porträtkacheln | Klick auf eine Kachel holt die Figur nach vorn; Esc schließt | [[Steuerung]] |
| **Welt** | | Auswahlring am Boden der Gewählten, Namensschilder über Menschen, Befehlsmarke (schrumpfender Ring) am Zielpunkt, Nebel des Krieges als Unschärfe | Linksklick wählt, Rahmen wählt mehrere, Rechtsklick befiehlt, Tasten 1–4 wählen Gruppen | [[Steuerung]], [[Welt]] |

## Was die Oberfläche kann

| Funktion | Wie | Wo erklärt |
|---|---|---|
| Vorräte lesen | Zahl = Bestand, kleine Zahl = Obergrenze (je Person oder fest), Balken = Füllstand, grüne/rote Zahl darunter = Bilanz der letzten 60 s | [[Statusleiste]], [[Wirtschaft]] |
| Warnungen | Zahl rot bei Hunger (keine Nahrung), Durst (kein Wasser) und ohne Holz; Erklärung nennt den Grund. Für Werkzeuge gibt es keine Warnung | [[Statusleiste]] |
| Rezepte nachsehen | Mouse-over auf Klingen, Speere, Faustkeile, Körbe, Zelte zeigt Zutaten und Dauer | [[Wirtschaft]] |
| Zeit und Wetter ablesen | Banner: Jahreszeit ¼ … 4/4, Uhrzeit, Tageszeit (Nacht, Morgen, Mittag, Abend), Wetter und Wind in Prozent | [[Wetter-und-Zeit]] |
| Figur prüfen | Linksklick: Verfassung (Gut, Angeschlagen, Schlecht, „verletzt“ ab Verletzung 0,3), Alter, Tätigkeit mit Aufgabe | [[Menschen]] |
| Gruppe wählen | Rahmen ziehen, Tasten 1 (Stamm), 2 (Männer), 3 (Frauen), 4 (Kinder) oder Klick auf das Symbol Männer, Frauen, Kinder in der Statusleiste | [[Steuerung]] |
| Feuer ansehen | Klick aufs Lagerfeuer: Holzvorrat, Verbrauch, Reichweite; der Balken sagt, ob das Holz bis Sonnenaufgang reicht | [[Steuerung]] |
| Zelt ansehen | Klick auf ein Zelt: Zelt als Hauptbild, die Schläfer als Kacheln, Angebotszeile nennt sie | [[Steuerung]] |
| Befehlen | Rechtsklick auf Boden (gehen), Strauch, Baum, Fels, Kraut, Wasser, Meer, Beutetier (Aufgabe) oder Lager (heimkehren) | [[Steuerung]] |
| Kamera | WASD/Pfeile schieben, Q/E drehen um 90°, Scrollrad zoomen (Neigung bleibt), rechte Maustaste mit Bewegung neigt und dreht frei | [[Steuerung]] |
| Orientierung | Minikarte mit Himmelsrichtungen und Blickkeil, mitdrehend mit der Kamera; Erkundetes bleibt sichtbar | [[Steuerung]] |

## Was fehlt

Kein Menü, kein Pausieren, keine Speicherstände, keine Klicks auf die Minikarte, keine Baumenüs. Die Oberfläche zeigt und befiehlt, verwaltet aber nichts.
