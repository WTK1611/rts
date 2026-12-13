# Stammesstrategien (Unity-Sammel-Testszene)

Der Stamm handelt von selbst: Jeder wählt seine Arbeit nach dem knappsten Vorrat in Reichweite, nach seinem Alter und nach seiner Neigung. Mit einer **Stammesstrategie** lenkt der Spieler alle auf einmal, per Taste oder Klick auf einen Knopf. Die Strategie gilt, bis eine andere gewählt wird. Code: `Strategie.cs` (Zustand und Regeln), `StrategieLeiste.cs` (Knöpfe, Tasten, Auswahlfeld), `StrategieBauer.cs` (Aufbau), Verhalten in `Sammler.FolgeStrategie()`.

## Rangfolge

**Notfall > Strategie > Einzelbefehl > eigene Wahl**

| Stufe | Was gilt | Code |
|---|---|---|
| Notfall | Nachts schlafen alle bzw. halten Wache, Schwerverletzte erholen sich, wer angegriffen wird, flieht. Das geht jeder Strategie vor | `FolgeStrategie()` gibt 0 zurück |
| Strategie | gilt für alle ab 12 Jahren, die nicht ausgenommen sind; Kleinkinder bleiben bei ihrer Mutter (Kinder nie allein) | `Sammler.Los()` → `FolgeStrategie()` |
| Einzelbefehl | ein Rechtsklick-Befehl an Gewählte nimmt nur diese aus der Strategie (`Ausgenommen`); beim nächsten Strategiewechsel machen sie wieder mit | `Sammler.Gehe()`, `Uebernimm()` |
| eigene Wahl | ohne Strategie (T) wählt jeder selbst | `Sammler.WaehleSelbst()` |

Beim Wechsel der Strategie (`Strategie.Stand` zählt jeden Wechsel) unterbrechen die dringenden Strategien Lager, Verteidigen, Zelte und Erholen laufende Gänge sofort; Sammeln, Jagen und Feiern greifen nach dem laufenden Gang (wer gerade Beute heimträgt, lädt erst ab).

## Die Knöpfe

| Taste | Knopf | Bild | Wirkung |
|---|---|---|---|
| **H** | Alle zum Lager | Zelt mit vier Pfeilen | Alle gehen ans Feuer (Ring 2–3 m, Platz nach Namen) und warten dort |
| **V** | Verteidigen | gekreuzte Speere, Krallenspuren | Wer 16–54 ist, läuft zum gefährlichsten Raubtier am Lager (jagt im Tagesradius, sonst das nächste bis 0,6 × Tagesradius vom Feuer) und stellt es auf 1,8 m. Ab **zwei Verteidigern in 3 m** zieht es sich zurück (Höhlenbär: drei). Ohne Gefahr stehen sie 3 m vor dem Feuer mit Blick nach außen. Kinder und Alte gehen ans Feuer |
| **G** | Alle sammeln | Korb mit Pilz und Beeren | **G oder Klick auf den Knopf: Alles sammeln.** Jeder Sammelnde ab 12 holt, was am knappsten ist (dieselbe Wahl wie bei der Selbstwahl: niedrigster Füllstand plus 0,15 je Mitglied, das es schon holt, plus Neigung), aber nur unter Beeren, Pilzen, Kräutern, Nüssen, Holz, Feuerstein, Wasser und Fisch, also ohne Jagd und Baumfällen, im 1,5-fachen Tagesradius (`Sammler.WaehleSammelsache()`). Der Druck öffnet links neben dem Knopf ein Auswahlfeld (6 s offen). Erst dort wird eine **bestimmte Sache** gewählt: Klick auf eine Zeile, oder erneutes G bei offenem Feld schaltet zur nächsten Zeile. G bei geschlossenem Feld heißt immer wieder „Alles sammeln“. Abends nicht |
| **J** | Alle jagen | springender Hirsch, Speer | Wer 16–54 ist und das Lager mindestens einen Speer hat, pirscht sich an die **nächste Beute** an (keine Tierart wählbar; je weiterem Jäger auf dasselbe Tier gilt es 8 m weiter, so verteilen sie sich). Wurf aus 6 m; Treffer → Tier erlegt, Beute heimtragen; Fehlwurf → das Tier flieht. Nach 90 s ohne Erfolg gibt der Jäger auf. Abends nicht |
| **R** | Alle erholen | Feuer, ruhende Figur | Alle ruhen am Feuer; dort heilen Verletzungen fünfmal so schnell (0,02 statt 0,004 je s). Kräuter werden dabei nicht verbraucht |
| **Z** | In die Zelte | Zelt im Regen | Alle mit Zelt gehen hinein und bleiben, sicher vor Raubtieren; wer keins hat, geht ans Feuer |
| **F** | Feiern | drei tanzende Figuren Hand in Hand ums Feuer | Alle treffen sich am **Totempfahl** (ohne Totem am Lagerfeuer), tanzen im Reigen, singen und beten im Takt von 30 s. Erholt schnell (Müdigkeit −1/10 je Spielstunde), heilt wie am Feuer und stärkt den **Zusammenhalt**, kostet aber reichlich Essen: Festmahl ab 60 % Energie plus 25 % Opfergabe. Siehe unten |
| **T** | Jeder seine Arbeit | Figur in Kreispfeilen | Strategie aufheben, jeder wählt wieder selbst (Grundeinstellung) |

Die Tasten gelten nach dem **Zeichen** auf der Tastatur, nicht nach der Lage (`Keyboard.FindKeyOnCurrentKeyboardLayout`), Z ist also auch auf QWERTZ das Z. Sie überschneiden sich nicht mit WASD, Q/E, 1–4 und Esc (F war frei) (Test `Strategie_TastenEindeutigUndFrei`). Esc schließt das Auswahlfeld.

## Feiern

![Feiern am Totempfahl](../Tests/feiern.jpg)

| Regel | Wert | Code |
|---|---|---|
| Festplatz | der nächste Totempfahl (`Totem…` unter der Welt) im Tagesradius ums Lagerfeuer, je Strategiewechsel einmal gesucht; sonst das Lagerfeuer. In der Testszene steht Totem_02 6,2 m südlich des Feuers | `Strategie.Totem`, `Festplatz`, `FestOrt` |
| Wer feiert | alle, die einer Strategie folgen (ab 12 Jahren, nicht ausgenommen); Kleinkinder bleiben bei ihrer Mutter und sind so mit dabei; der Handwerker macht sein Stück fertig und singt an seinem Platz mit | `Sammler.ZumFest()`, `Handwerker.Feiert` |
| Reigen | jeder bekommt einen Platz im Kreis, gleichmäßig verteilt (2,3 m um das Totem, 2,7 m um das Feuer), geht hin und ist dann „am Fest“ | `Sammler.Festpunkt()`, `AmFest` |
| Takt | für alle gleich, ab dem Druck auf F: 14 s **Tanzen** (der Kreis dreht sich mit 0,16 rad/s, knapp 0,4 m/s; Clip Springen, Blick in Drehrichtung), 8 s **Singen** (stehen, zur Mitte schauen), 8 s **Beten** (knien, zur Mitte schauen) | `Strategie.FestPhase`, `Tanzzeit`, `Sammler.Feiere()` |
| Nacht | nachts schlafen alle (zwei halten Wache); am Morgen geht das Fest weiter, bis eine andere Strategie gewählt wird | Notfall vor Strategie |
| Meldung | „Feiern am Totempfahl: Tanz · 9 von 9 feiern · Zusammenhalt 71 %“, nachts „(Nachtruhe)“; der Balken zeigt den Anteil am Fest | `Strategie.Rechne()` |
| Wirkung | Verbrauch nach Tätigkeit (Tanzen 4,5, Singen 1,8, Beten 1,3), Müdigkeit −1/10 je Spielstunde, Heilung wie am Feuer, Festmahl, Opfergabe, Zusammenhalt | [[Ernaehrung]] |

**Zusammenhalt** (`Stamm.Zusammenhalt`, 0 … 1, Anfang 0,5): Beim Fest steigt er um 1/4 je Spielstunde mal dem Anteil der Beteiligten am Festplatz, ohne Fest sinkt er um 1/6 je Spieltag. Bei 0,5 ist er neutral; darüber ermüden alle langsamer (bis ×0,85) und Müde oder Hungrige leisten mehr (bis ×1,06, höchstens volle Leistung), darunter ermüden sie schneller (bis ×1,15) und leisten weniger (bis ×0,94). Ein Fest von 2 Spielstunden (40 s) bringt ihn von 0,5 auf 1; danach hält er knapp drei Spieltage über 0,5.

## Leiste

| Element | Wie | Werte |
|---|---|---|
| Lage | Spalte am **rechten Rand**, senkrecht mittig zwischen der Unterkante der Kopfleiste und der Oberkante der Minikarte (beide jeden Frame gemessen) | Anker rechts Mitte, 16 px vom Rand |
| Größe | wächst und schrumpft mit der Bildhöhe (`Hoehenskala.Fuer`: 1 bei 900 px, 0,45–1,6), aber höchstens so groß, dass die Spalte mit 12 px Luft oben und unten zwischen Kopfleiste und Minikarte passt (mindestens 0,25) | `StrategieLeiste.Einpassen()`, `Skala` |
| Knopf | 52 × 52 px, 6 px Abstand; Bild, abgerundeter Rahmen (hell = laufende Strategie), Taste oben rechts | |
| Fortschritt | Balken unten im Knopf der laufenden Strategie, z. B. Anteil am Feuer, im Zelt, bei der Arbeit | `Strategie.Fortschritt` |
| Meldungszeile | links neben der Spalte, rechtsbündig, auf Höhe des Knopfs unter der Maus (dann Titel, Taste und Hinweis) bzw. der laufenden Strategie (dann z. B. „Alle zum Lager · 7 von 9 am Feuer“) | `Strategie.Meldung` |
| Auswahlfeld | „Alle sammeln“: neun Zeilen, zuerst „Alles sammeln“ mit dem Bild des Sammelknopfs (`Strategie.Alles`), dann je Sache das Symbol aus der Statusleiste (`Strategie.RessourcenSchluessel`) und der Name; die gewählte gold mit Punkt. Zeilenhöhe (2 × Schrift), Symbol (1,6 × Schrift) und Breite (längster Name + Ränder) richten sich nach der einen Schriftgröße, damit kein Name übersteht (`FeldAnpassen()`). Solange das Feld offen ist, schweigt die Meldungszeile (sie stünde dahinter) | `SymbolFuer()` |
| Klicks | die Leinwand hat keinen `GraphicRaycaster`; `StrategieLeiste.Klick()` prüft die Knöpfe selbst. Leiste und Auswahlfeld sperren Auswahlklicks | `KnopfBei()`, `EintragBei()` |

Die Bilder sind mit ElevenLabs erzeugt (gpt-image, Höhlenmalerei in Ocker auf dunklem Stein), Originale in `unity/Tools/Strategien/elevenlabs/*.jpg`, zugeschnitten mit `unity/Tools/strategie-kacheln.py` zu 128-px-Kacheln in `Assets/Landschaft/UI/Strategien/`. Die früheren SVG-Entwürfe (`Tools/Strategien/*.svg`, `strategie-bilder.py`) bleiben als Ersatz.

## Neigung statt fester Rollen

Ab 16 Jahren bekommen Männer bei „Tiere jagen“ und „Fische fangen“, Frauen bei Beeren, Pilzen und Nüssen einen Vorteil von 0,15 auf den Füllstand in der eigenen Wahl (`Sammler.Neigung()`). Es ist eine Neigung, kein Verbot: Fehlt Fleisch, jagen auch Frauen.

## Jagd mit dem Speer

| Regel | Wert | Code |
|---|---|---|
| Beute | Landtiere, die keine Raubtiere sind, im 1,5-fachen Tagesradius ums Lager | `Strategie.NaechsteBeute()` |
| Trefferchance | (0,3 + 0,3 × Kraft + 0,1 × min(Helfer, 3)) × Größe: Mammut 0,35, Kalb, Hase, Gans 0,6, sonst 1 | `Strategie.Trefferchance()` |
| Ertrag | Kalb 4 Fleisch, 1 Fell, 2 Knochen; Mammut 6/2/3; Hase 1 Fleisch, 1 Fell; Gans 1 Fleisch; sonst 3/1/1; mit Hund 1 Fleisch mehr | `Strategie.Beuteertrag()` |
| Nachwuchs | ein erlegtes Tier kehrt nach 300 s in sein Revier zurück, sobald kein Mensch näher als 10 m ist | `Strategie.Update()`, `Streuner.Wiederkehr()` |

## Ausblick (zweite Stufe, noch nicht gebaut)

| Taste | Strategie | Idee |
|---|---|---|
| B | Treibjagd | alle Jäger treiben eine Herde gegen Wasser oder Fels |
| X | Wintervorrat | Vorräte über die Obergrenze für den Winter anlegen |
| C | Werkzeug | Handwerker und Helfer stellen Speere, Klingen, Körbe her |
| N | Nah am Lager | Tagesradius verkleinern (sicher) bzw. ausschwärmen |
| K | Erkunden | ein paar Erwachsene erkunden den Nebel des Krieges |
