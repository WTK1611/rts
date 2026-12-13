# Oberfläche: was auf dem Bildschirm steht (Unity-Sammel-Testszene)

Die Spieloberfläche besteht aus acht festen Flächen und einer Auswahl in der Welt. Alles ist uGUI auf einer Leinwand (Bezugsgröße 1600 × 900, auf die Bildbreite gestreckt). Jede Fläche passt sich dem Fenster an: die Kopfleiste füllt mit dem Einstellungsknopf die Breite, Minikarte und Strategieleiste folgen der Höhe. Der Editor baut sie beim Szenenbau (`SpielstatusBauer`, `MinikarteBauer`, `AuswahlBauer`), zur Laufzeit füllen `Spielstatus`, `Minikarte`, `Auswahl` und `Befehle` sie.

![Unity-Editor mit der Sammel-Testszene](../Modelle/Unity_Editor_Sammeltest.jpg)

| Fläche | Wo | Zeigt | Bedienung | Seite |
|---|---|---|---|---|
| **Statusleiste** | oben, eine Zeile; wächst mit der Bildbreite, bis sie mit dem Einstellungsknopf die Breite füllt (höchstens 10 % der Bildhöhe, übriger Platz geht in die Abstände) | Stamm (Männer, Frauen, Kinder), Lebensmittel, Rohstoffe, Hergestelltes: je Posten ein gemaltes Symbol (Höhlenmalerei in Ocker auf Stein, ElevenLabs, wie die Strategieknöpfe; seit 13.12.2026, vorher Bilder der 3D-Modelle), Bestand/Obergrenze, Füllbalken und Bilanz (+/− der letzten Minute); ändert sich ein Bestand, springt die Bilanz groß auf und schrumpft in 0,7 s zurück | Mouse-over über einem Posten öffnet eine Erklärung mit Quelle, Verbrauch und Rezept | [[Statusleiste]] |
| **Einstellungsknopf** | oben rechts, setzt die Kopfleiste fort | 3D-Steinknopf wie die Strategieknöpfe (Schlagschatten, Sockel, Steinkörper mit dem gemalten Steinrad, Kantenlicht, Rahmen); hebt sich unter der Maus, sinkt beim Klick ein und bleibt gedrückt, solange das Fenster offen ist, das Steinrad dreht sich dabei um 45° | Klick öffnet und schließt das Einstellungsfenster | [[Statusleiste]] |
| **Einstellungsfenster** (seit 13.12.2026) | unter dem Steinknopf, rechtsbündig, wächst mit der Kopfleiste | „Einstellungen · Ton“: sechs Regler mit Prozentzahl – Gesamtlautstärke, Umgebung, Wetter, Tierrufe, Donner, Auswahllaute –, Schließkreuz und „Standard“ | Klick oder Ziehen auf einem Regler setzt den Wert sofort; Escape, × oder ein Klick daneben schließt; Werte bleiben gespeichert (PlayerPrefs `Staemme.Ton.*`); sperrt Auswahlklicks | [[Geraeusche]] |
| **Stammesbanner** („Felsband“) | unten mittig, Steinplatte mit Ocker-Piktogrammen | Stammesname, Jahreszeit mit Viertel, Uhrzeit mit Tageszeit, Wetter mit Wind, Temperatur (°C und Wort); darunter ein Balken mit dem Tagesfortschritt (leer um Mitternacht, halb mittags) mit Strichen und Uhrzeiten für Sonnenaufgang und -untergang. Die Kopfzahl ist ausgeblendet (seit 13.12.2026) | Mouse-over auf jedem Chip erklärt ihn | [[Statusleiste]] |
| **Meldungen** | über dem Banner, mittig | Ereigniszeilen: „Monika hat Beeren gesammelt (+3 Beeren)“, „Rainer hat Hirsch gejagt (+4 Fleisch, +1 Fell)“, morgens „Ein neuer Tag beginnt. Der Stamm besteht aus …“; die neueste unten, ältere rücken auf, nach 6 s steigen sie weiter und verblassen (höchstens 6) | keine | [[Statusleiste]] |
| **Strategieleiste** | rechter Rand, mittig zwischen Kopfleiste und Minikarte; wächst und schrumpft mit der Bildhöhe, höchstens so groß, dass sie dazwischen passt | neun Knöpfe mit Höhlenmalerei (H, V, G, J, R, Z, U, F, T) als erhabene Steinknöpfe mit Schatten und Kantenlicht, die laufende eingedrückt und hell mit Fortschrittsbalken; U wechselt zwischen „Lager abbauen“ und „Lager aufbauen“, Meldung links daneben | Taste oder Klick; G öffnet das Auswahlfeld der Sachen (mit Symbolen) | [[Strategien]] |
| **Minikarte** | unten rechts, rund, im gemalten Holzring mit Lederschnur; Größe folgt der Bildhöhe (`Hoehenskala`: gebaute Größe bei 900 px, 0,45- bis 1,6-fach) | Gelände, Wasser, Lager und Figuren von oben; die Karte dreht sich mit der Kamera (Q/E, rechte Maustaste), die Blickrichtung zeigt nach oben und die Plaketten N/O/S/W wandern am Ring mit (Schrift bleibt aufrecht); Unbekanntes schwarz, Erkundetes gedämpft, Sichtbares voll; ein Keil zeigt die Blickrichtung der Kamera | keine Klicks | [[Steuerung]] |
| **Auswahlfenster** | links, vertikal mittig, im Holzrahmen aus gebundenen Ästen (Ecken fest, Seiten gekachelt, damit das Muster nicht verzerrt); höchstens 60 % der Bildhöhe (`FensterHoeheMax`): wird es höher, schrumpfen Porträt (225 → bis 30 %) und Kacheln, die Schrift bleibt in der einen Größe (`Auswahl.LateUpdate`) | Porträt, „Name (Alter)“ mit Geschlechtszeichen ♂/♀, Altersklasse, Balken für Tempo und Kraft (wirkliche Werte mit der Leistung des Körpers), Energie (grün, unter 25 % rot) und Müdigkeit (violett), eine kleine Zeile mit kcal, Tagesbedarf, Tätigkeit mit Faktor, Größe und Gewicht ([[Ernaehrung]]), Verfassung mit Balken, Tätigkeit, Aufgabe; bei Objekten Art, Jahreszeiten-Gestalt, Maße, Sammelziel; **bei Speichern** „Vorrat: n % voll“ und je Rohstoff eine Zeile mit Balken und „Bestand / Obergrenze“ ([[Lager]]); bei mehreren Gewählten kleine Porträtkacheln | Klick auf eine Kachel holt die Figur nach vorn; Esc schließt | [[Steuerung]]  Ein gewähltes Objekt im Nebel zeigt „Außer Sicht · Zustand unbekannt“, Tiere im Nebel fallen aus der Auswahl ([[Welt]], Sichtfeld). |
| **Welt** | | Auswahlring am Boden der Gewählten, Namensschilder über Menschen, über jedem Zelt die Namen derer, die gerade darin liegen, Befehlsmarke (schrumpfender Ring) am Zielpunkt, Nebel des Krieges als Unschärfe | Linksklick wählt, Rahmen wählt mehrere, Rechtsklick befiehlt, Tasten 1–4 wählen Gruppen | [[Steuerung]], [[Welt]] |

## Was die Oberfläche kann

| Funktion | Wie | Wo erklärt |
|---|---|---|
| Vorräte lesen | Zahl = Bestand, kleine Zahl = Obergrenze (je Person oder fest), Balken = Füllstand, grüne/rote Zahl darunter = Bilanz der letzten 60 s | [[Statusleiste]], [[Wirtschaft]] |
| Warnungen | Zahl rot bei Hunger (keine Nahrung), Durst (kein Wasser) und ohne Holz; Erklärung nennt den Grund. Für Werkzeuge gibt es keine Warnung | [[Statusleiste]] |
| Rezepte nachsehen | Mouse-over auf Klingen, Speere, Faustkeile, Körbe, Zelte zeigt Zutaten und Dauer | [[Wirtschaft]] |
| Zeit und Wetter ablesen | Banner: Jahreszeit ¼ … 4/4, Uhrzeit, Tageszeit (Nacht, Morgen, Mittag, Abend), Wetter und Wind in Prozent | [[Wetter-und-Zeit]] |
| Figur prüfen | Linksklick: Verfassung (Gut, Angeschlagen, Kraftlos, Am Ende, Tot, mit Gründen wie „hungrig“, „müde“, „verletzt“), Energie, Müdigkeit, Alter, Tätigkeit mit Aufgabe; das Porträt hat ein eigenes Licht und ist auch nachts hell | [[Menschen]], [[Ernaehrung]] |
| Gruppe wählen | Rahmen ziehen, Tasten 1 (Stamm), 2 (Männer), 3 (Frauen), 4 (Kinder) oder Klick auf das Symbol Männer, Frauen, Kinder in der Statusleiste | [[Steuerung]] |
| Feuer ansehen | Klick aufs Lagerfeuer: Holzvorrat, Verbrauch, Reichweite; der Balken sagt, ob das Holz bis Sonnenaufgang reicht | [[Steuerung]] |
| Zelt ansehen | Klick auf ein Zelt: Zelt als Hauptbild, die Schläfer als Kacheln, Angebotszeile nennt sie | [[Steuerung]] |
| Befehlen | Rechtsklick auf Boden (gehen), Strauch, Baum, Fels, Kraut, Wasser, Meer, Beutetier (Aufgabe) oder Lager (heimkehren) | [[Steuerung]] |
| Kamera | WASD/Pfeile schieben, Q/E drehen um 90°, Scrollrad zoomen (Neigung bleibt), rechte Maustaste mit Bewegung neigt und dreht frei | [[Steuerung]] |
| Orientierung | Minikarte mit Himmelsrichtungen und Blickkeil, mitdrehend mit der Kamera; Erkundetes bleibt sichtbar | [[Steuerung]] |

## Was fehlt

Kein Hauptmenü (das Einstellungsfenster kennt bisher nur den Ton, keine Grafik und keine Tasten), kein Pausieren, keine Speicherstände, keine Klicks auf die Minikarte, keine Baumenüs. Die Oberfläche zeigt und befiehlt, verwaltet aber nichts.

## Eine Schriftgröße, ein Design-System

Alle Texte der Oberfläche haben dieselbe Bildschirmgröße: `Schriftmass` setzt jeden Text auf `Gestaltung.Schrift` (12 Einheiten der Kopfleiste), umgerechnet mit der Skalierung der Leinwand und der Kopfleiste; nur Tastenbuchstaben der Strategieknöpfe und die Kompassplaketten sind `Schriftfest`. Farben, Abstände und Bewegung kommen aus `Gestaltung.cs`, siehe [[Gestaltung]]. Für die untere Leiste (Banner) liegen drei Entwürfe vor, ebenfalls dort.
