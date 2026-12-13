# Ernährung

Jeder Mensch der Unity-Szene hat einen eigenen Körper (`Koerper.cs`). Der Körper verbraucht laufend Kalorien und Wasser, je nach Größe, Gewicht, Geschlecht, Alter und Tätigkeit. Gegessen und getrunken wird aus dem Lager des Stammes, bei drei Mahlzeiten am Tag (`Wirtschaft.cs`). Aus Energie, Reserve, Wasser und Müdigkeit ergeben sich die Verfassung und die Leistung (Tempo und Kraft). Wer zu lange hungert oder dürstet, wird kraftlos, dann liegt er nur noch, schließlich stirbt er. Gerechnet wird in `Ernaehrung.cs` (ohne Zustand, testbar).

Ein Spieltag dauert 480 s (`Tagesverlauf.TagDauer`). Alle Raten je Tag werden darauf umgerechnet: Eine Spielstunde sind 20 s.

![Profil mit Energie und Müdigkeit](../Tests/fenster_mensch.jpg)

## Das Modell auf einen Blick

| Schritt | Was passiert | Abschnitt |
|---|---|---|
| 1. Körper | Größe und Gewicht aus Alter und Geschlecht, daraus der **Grundumsatz** (Schofield) | Körper je Person |
| 2. Verbrauch | jede Sekunde Grundumsatz · Tätigkeitsfaktor (MET, gedämpft) · Kälte; dazu Wasser 1 ml je kcal | Verbrauch nach Tätigkeit |
| 3. Speicher | der Verbrauch leert zuerst die **Energie** (Magen, 0,6 Tagesbedarf), dann die **Reserve** (Fett, gerafft 2,3 Tagesbedarf); Wasser hat einen eigenen Speicher, danach trocknet man aus | Speicher im Körper |
| 4. Müdigkeit | steigt wach je nach Anstrengung, sinkt im Schlaf, beim Erholen und beim Feiern | Speicher im Körper |
| 5. Essen | drei Mahlzeiten am Tag und Imbisse aus dem Lager, in fester Rangfolge der Esser; beim Fest ein Festmahl mit Opfergabe | Essen, Feiern |
| 6. Verfassung | Mix aus Kraft, Energie und Wachheit mal Lebensfaktor (Reserve, Wasser, Wunden) | Verfassung, Leistung, Stufen |
| 7. Leistung | das Schwächste aus Energie, Müdigkeit und Verfassung, mal Zusammenhalt des Stammes; bestimmt Tempo und Kraft | Verfassung, Leistung, Stufen |
| 8. Folgen | angeschlagen, kraftlos (nur leichte Arbeit), am Ende (liegt), Tod mit Grabhügel | Stufen, Sterben und Grab |

Kurz: **Arbeit kostet Energie und macht müde, Essen füllt die Energie, Schlaf und Feste nehmen die Müdigkeit, und wem beides fehlt, der wird langsamer, schwächer und stirbt schließlich.**

## Vorher (bis 13.12.2026)

- Der Verbrauch lief nur auf Stammesebene: jeder Erwachsene 3 „Mahlzeiten“ je Tag, jedes Kind 1,5. Eine Mahlzeit war eine beliebige Einheit, 1 Pilz sättigte so viel wie 1 kg Fleisch.
- Kalorien, Tätigkeit, Größe und Geschlecht spielten keine Rolle. Hunger und Durst waren nur Stammes-Flags, sobald das Lager leer war.
- Verfassung = 1 − Verletzung, −0,4 bei Hunger, −0,3 bei Durst. Müdigkeit gab es nicht. Niemand starb.

## Körper je Person

Größe aus einer Wachstumstabelle nach Alter und Geschlecht, linear dazwischen, dazu je Person eine feste Streuung von ±4 % aus dem Namen (`Ernaehrung.Streuung`). Gewicht = BMI · Größe² (steinzeitlich schlank).

| Alter | Größe Mann | Größe Frau | BMI |
|---|---|---|---|
| 0 | 0,62 m | 0,61 m | 16 |
| 1 | 0,75 m | 0,74 m | 16 |
| 3 | 0,95 m | 0,94 m | 16 |
| 8 | 1,25 m | 1,24 m | 16 |
| 15 | 1,60 m | 1,54 m | 19,5 (12–17 Jahre) |
| 20–55 | 1,66 m | 1,56 m | Mann 21, Frau 20,5 |
| 70 | 1,62 m | 1,52 m | 20 (ab 55) |

**Grundumsatz** nach Schofield (WHO/FAO 1985), W = Gewicht in kg, kcal je Tag (`Ernaehrung.Grundumsatz`):

| Alter | Mann | Frau |
|---|---|---|
| 0–2 | 59,5 · W − 30 | 58,3 · W − 31 |
| 3–9 | 22,7 · W + 495 | 22,5 · W + 499 |
| 10–17 | 17,5 · W + 651 | 12,2 · W + 746 |
| 18–29 | 15,3 · W + 679 | 14,7 · W + 496 |
| 30–59 | 11,6 · W + 879 | 8,7 · W + 829 |
| ab 60 | 13,5 · W + 487 | 10,5 · W + 596 |

**Tagesbedarf** = Grundumsatz · PAL (üblicher Aktivitätsgrad bei Jägern und Sammlern): Kleinkind 1,4, Kind 1,6, Männer 1,8, Frauen 1,7, Alte 1,6. Er ist die Bezugsgröße für die Speicher und die Anzeige; verbraucht wird nach der wirklichen Tätigkeit.

| Person | Größe / Gewicht | Grundumsatz | Tagesbedarf |
|---|---|---|---|
| Mann, 29 | 1,66 m / 58 kg | 1.564 | 2.816 |
| Frau, 29 | 1,56 m / 50 kg | 1.229 | 2.090 (stillend 2.590) |
| Jugendlicher, 15 | 1,60 m / 50 kg | 1.525 | 2.744 |
| Kind, 8 | 1,25 m / 25 kg | 1.063 | 1.700 |
| Kleinkind, 3 | 0,95 m / 14 kg | 823 | 1.152 |
| Alter Mann, 60 | 1,65 m / 54 kg | 1.219 | 1.951 |

Der Stamm der Testszene (12 Menschen) braucht so rund 25.000 kcal am Tag; gemessen wurden 27.000–28.000 (Messfahrt unten).

## Verbrauch nach Tätigkeit

Verbrauch je Sekunde = Grundumsatz / 480 · wirksamer Faktor · Kältezuschlag (+ Zuschläge je Tag / 480).

- **MET:** Die Tabelle nennt für jede Tätigkeit ein Vielfaches des Grundumsatzes, wie MET (`Ernaehrung.Faktor`, `Arbeit`, `Handwerk`). Er kommt aus dem Zustand des Sammlers und seiner Aufgabe, beim Handwerker aus dem Rezept, beim Kind aus dem Begleiter.
- **Wirksamer Faktor** = 1 + (MET − 1) · 0,55 (`Ernaehrung.Wirksam`, `Arbeitsanteil`); Schlafen und Liegen bleiben bei 0,9 bzw. 1,0. Grund: Die Figuren arbeiten den ganzen hellen Tag ohne Pause, echte Jäger und Sammler 4–7 Stunden. Mit dem vollen MET kam die erste Messfahrt auf einen PAL von 2,7–3,1 und knapp 5.000 kcal für einen Mann, mit dem wirksamen Faktor auf 1,7–2,1, wie bei heutigen Jägern und Sammlern gemessen. Bis zur Messfahrt am 13.12.2026 zählte der volle MET.
- Die Zeile im Profil zeigt beides, z. B. „Holz sammeln ×2,7 (MET 4,0)“.

| Tätigkeit | Faktor |
|---|---|
| Schlafen | 0,9 |
| Liegen (am Ende) | 1,0 |
| Erholen am Feuer | 1,2 |
| Stehen, Warten, Wache, bereitstehen zum Verteidigen | 1,4 |
| Abladen | 2,0 |
| Kind bei der Mutter | 2,0 |
| Beeren, Pilze, Kräuter, Nüsse sammeln, Fische fangen | 2,5 |
| Speer bauen | 2,5 |
| Korb flechten | 2,0 |
| Gehen (Hinweg, Befehl, zum Schlafplatz, zur Wache) | 3,0 |
| Kind spielt im Lager (seit 13.12.2026 wirklich 3,0; vorher fiel „Spielen“ auf 1,4 zurück) | 3,0 |
| Wasser holen | 3,0 |
| Klinge oder Faustkeil schlagen | 3,0 |
| Feuerstein suchen | 3,5 |
| Zelt bauen | 3,5 |
| Holz sammeln | 4,0 |
| Pirsch, Tiere jagen | 4,0 |
| Heimtragen mit Last | 4,5 |
| Fest: Beten (kniend) | 1,3 |
| Fest: Singen (auch der Handwerker an seinem Platz) | 1,8 |
| Fest: Tanzen im Reigen | 4,5 |
| Baum fällen, Speerwurf | 6,0 |
| Verteidigen am Raubtier | 6,5 |
| Rennen (Verteidiger zum Raubtier) | 8,0 |

- **Kälte:** unter 15 °C (`Wetter.Temperatur`) +1 % je Grad, höchstens +25 %. Wer im Umkreis von 4,5 m an einem brennenden Feuer ist oder im Zelt liegt, bekommt keinen Zuschlag.
- **Stillen:** Eine Frau, der ein Baby (bis 1 Jahr) folgt, braucht +500 kcal am Tag. Das Baby isst nichts aus dem Lager. In der Testszene gibt es noch kein Baby.
- **Zuschlag:** `Koerper.Zuschlag` (kcal je Tag) ist für eine spätere Schwangerschaft vorbereitet (+300). Schwangerschaft gibt es in der Unity-Szene noch nicht; im Webspiel schon ([[Regeln-Webspiel]]).

## Lebensmittel

Eine Lagereinheit ist eine feste Portion. Der Brennwert je 100 g ist der echte Wert (`Ernaehrung.Speisen`).

| Posten | 1 Einheit | kcal je 100 g | kcal je Einheit |
|---|---|---|---|
| Fleisch (Wild) | 1 kg | 150 | 1.500 |
| Fisch | 0,8 kg essbar | 110 | 880 |
| Nüsse (Hasel) | 0,2 kg | 630 | 1.260 |
| Honig | 0,25 kg | 300 | 750 |
| Beeren | 0,5 kg | 50 | 250 |
| Pilze | 0,5 kg | 25 | 125 |
| Kräuter | – | – | 0, Heilmittel |
| Wasser | 1 l | – | Bedarf 1 ml je verbrauchter kcal |

Ein Mann braucht damit am Tag knapp 2 kg Wild oder 11 Einheiten Beeren (5,6 kg), dazu rund 2,8 l Wasser.

## Speicher im Körper (`Koerper.cs`)

| Speicher | Größe | Verhalten |
|---|---|---|
| Energie | 0,6 Tagesbedarf | Kurzzeitspeicher (Magen, Glykogen); sinkt laufend um den Verbrauch |
| Reserve | 2,3 Tagesbedarf | Körperfett, **gerafft**: echt wären es 7.700 kcal je kg Fett und Wochen bis zum Verhungern. Ist die Energie leer, zehrt der Körper von der Reserve („hungert“). Sie wächst nur um höchstens 0,5 Tagesbedarf am Tag wieder an |
| Gewicht | Normalgewicht bei voller Reserve, BMI 13 bei leerer | wird im Profil angezeigt |
| Wasser | 0,5 Tagesbedarf in ml | ist er leer, steigt die Austrocknung in einem Spieltag von 0 auf 1; Trinken gleicht erst die Austrocknung aus |
| Müdigkeit | 0 … 1 | wach +1/22 je Spielstunde · (0,6 + 0,4 · MET / 2,5), MET höchstens 6; Schlaf −1/7 je Stunde (im Zelt ×1,15, draußen unter 5 °C ohne Feuer ×0,8); Liegen ×0,6; Erholen am Feuer −1/30 je Stunde; **beim Feiern −1/10 je Stunde, auch beim Tanzen**; der Anstieg im Wachen wird mit dem Zusammenhalt multipliziert (×1,15 bei 0, ×1 bei 0,5, ×0,85 bei 1) |

Ein normaler Tag mit 16 Stunden Arbeit endet bei einer Müdigkeit um 0,8, die Nacht baut sie wieder ab. Wer ab einer Müdigkeit von 0,85 am Tag auf dem Hinweg ist, wartet oder steht, legt sich schlafen (Zelt, sonst Feuer), bis sie unter 0,35 liegt (nicht bei den Strategien Verteidigen und Lager). Nachtwächter schlafen dadurch am Morgen nach, ohne Sonderregel.

## Essen (`Wirtschaft.cs`)

| Regel | Wert |
|---|---|
| Mahlzeiten | Sonnenaufgang + 1 h, 12:30 und 19:00 (`Mahlzeiten`): jeder isst aus dem Lager, bis die Energie voll ist; wer untergewichtig ist, isst zusätzlich für die Reserve (höchstens 0,5 Tagesbedarf am Tag) |
| Imbiss | jede Sekunde: wessen Energie unter 15 % fällt (`Imbiss`) oder wer kein Wasser mehr hat, isst und trinkt sofort |
| Festmahl | wer feiert, isst schon unter 60 % Energie (`Ernaehrung.FestImbiss`); zu allem, was er dabei isst, gehen 25 % als Opfergabe und Reste aus dem Lager (`Opfergabe`, Tageszähler `Wirtschaft.OpferHeute`) |
| Reihenfolge der Esser | wer am Ende ist, Kinder, stillende Mütter, Alte, Erwachsene; innerhalb einer Gruppe der Hungrigste zuerst. Wird es knapp, hungern die Erwachsenen zuerst (`Wirtschaft.Rang`) |
| Reihenfolge der Speisen | Verderbliches zuerst: Beeren, Pilze, Fisch, Fleisch, Nüsse, Honig (`Ernaehrung.Speisefolge`) |
| Reste | eine angebrochene Einheit bleibt als Rest in kcal liegen (`Stamm.Reste`) und wird zuerst gegessen; eine Mahlzeit von 400 kcal nimmt also kein ganzes Kilo Fleisch weg. Wasser ebenso in ml |
| Trinken | bei denselben Gelegenheiten, bis der Wasserspeicher voll ist |
| Hunger, Durst | `Stamm.Hunger`: mindestens einer hungert (Energie leer); `Stamm.Durst`: mindestens einer hat kein Wasser mehr. Die Statusleiste nennt die Namen |

## Verfassung, Leistung, Stufen

**Verfassung** = (0,35 · Kraft + 0,35 · Energie + 0,30 · (1 − Müdigkeit)) · Lebensfaktor (`Ernaehrung.Verfassung`):

- Kraft = (1 − Verletzung) · Ernährungszustand; der Ernährungszustand ist 1 bei einer Reserve über 70 % und fällt linear auf 0 bei leerer Reserve.
- Energie = 0,6 · min(1, Energie / halbe Kapazität) + 0,4 · Reserve. Mit leerem Magen, aber voller Reserve ist man nur angeschlagen.
- Lebensfaktor = min(1, Reserve / 30 %) · min(1, (1 − Austrocknung) / 0,8) · min(1, (1,05 − Verletzung) / 0,2). Er geht gegen 0, wenn die Reserve aufgebraucht oder der Körper ausgetrocknet ist. Eine Verletzung von 1 allein lässt ihn auf 0,25 fallen (am Ende, aber nicht tot).

| Fall | Verfassung |
|---|---|
| satt und ausgeruht (Müdigkeit 0,1) | 0,97, Gut |
| nach der Nachtwache (Müdigkeit 0,9, Energie 70 %) | 0,67, Angeschlagen |
| leerer Magen, volle Reserve, Müdigkeit 0,3 | 0,70, Angeschlagen |
| hungert seit gut einem Tag (Reserve 42 %) | 0,48, Kraftlos |

**Leistung** = Minimum aus Energiefaktor (1 über 25 % Energie, darunter 0,7 + 1,2 · Anteil), Müdefaktor (1 bis 0,6, dann linear auf 0,76 bei 1) und Zustandsfaktor (siehe Stufen), mal dem **Zusammenhalt** des Stammes (0,94 bei 0, 1 bei 0,5, 1,06 bei 1; höchstens 1: ein starker Stamm trägt Müde und Hungrige mit, ein zerstrittener bremst alle). `Person.Tempo` = Tempofaktor des Alters · Leistung, `Person.Kraft` = Kraftfaktor · Leistung. Gehtempo, Arbeitsdauer, Ertrag schwerer Lasten und Trefferchance beim Speerwurf lesen diese Werte ([[Menschen]]).

| Stufe | Verfassung | Wirkung |
|---|---|---|
| Gut | ab 0,8 | volle Leistung |
| Angeschlagen | 0,5–0,8 | Leistung 1 → 0,85 |
| Kraftlos | 0,25–0,5 | Leistung 0,85 → 0,5; nur noch leichte Arbeit (Beeren, Pilze, Kräuter, Nüsse, Wasser, Fischen): schwere Arbeit wird sofort liegen gelassen, keine Jagd, kein Fällen, kein Verteidigen, keine Nachtwache. Orange Meldung „X ist kraftlos“ |
| Am Ende | 0,05–0,25 | arbeitet nicht mehr, geht ins Zelt bzw. ans Feuer und liegt dort (Clip Liegen, Faktor 1,0); Handwerker und Kinder legen sich auf der Stelle hin. Rote Meldung „X ist am Ende seiner/ihrer Kräfte“. Wird bei jeder Mahlzeit zuerst gefüttert |
| Tod | unter 0,05 | stirbt; Grund aus dem kleinsten Teil des Lebensfaktors: verhungert, verdurstet oder den Wunden erlegen |

**Zeitplan** (Logiktest `Ernaehrung_VerfallBisZumTod`, Erwachsener, 16 Stunden Arbeit mit Faktor 2,2, 8 Stunden Schlaf):

| ohne Essen (mit Wasser) | Spieltage |
|---|---|
| Energie leer | 0,49 |
| kraftlos | 1,51 |
| am Ende | 2,34 |
| tot | 2,69 |

| ohne Wasser (mit Essen) | Spieltage |
|---|---|
| kraftlos | 0,98 |
| tot | 1,34 |

Wer kraftlos ist und wieder isst, erholt sich: Die Energie ist sofort voll, die Reserve wächst um 0,5 Tagesbedarf am Tag.

## Feiern und Zusammenhalt

Die Stammesstrategie **Feiern** (Taste F, [[Strategien]]) ist der schnellste Weg, einen müden Stamm wieder auf die Beine zu bringen, ohne ihn schlafen zu legen. Sie kostet Essen und Arbeitszeit.

| Wirkung | Wert | Code |
|---|---|---|
| Treffpunkt | Totempfahl des Lagers (nächstes `Totem…` im Tagesradius ums Feuer), sonst das Lagerfeuer | `Strategie.Totem`, `Festplatz` |
| Ablauf | alle im selben Takt von 30 s: 14 s Tanzen im Reigen (Clip Springen, der Kreis dreht sich mit 0,16 rad/s), 8 s Singen (stehen, zur Mitte schauen), 8 s Beten (knien) | `Strategie.FestPhase`, `Sammler.Feiere()` |
| Verbrauch | Tanzen MET 4,5, Singen 1,8, Beten 1,3: im Mittel des Takts etwa MET 3,0, wirksam ×2,1 | `Ernaehrung.Faktor` |
| Erholung | Müdigkeit −1/10 je Spielstunde (Schlaf −1/7, Erholen am Feuer −1/30) | `Ernaehrung.FestErholung` |
| Heilung | am Festplatz heilen Wunden wie am Feuer (0,02 statt 0,004 je s) | `Person.LateUpdate` |
| Festmahl | essen ab 60 % Energie statt 15 %, dazu 25 % Opfergabe aus dem Lager | `FestImbiss`, `Opfergabe` |
| Zusammenhalt | steigt um 1/4 je Spielstunde · Anteil der Beteiligten am Festplatz; sinkt ohne Fest um 1/6 je Spieltag; Anfang 0,5 (neutral) | `Stamm.Zusammenhalt`, `ZusammenhaltFest`, `ZusammenhaltSchwund` |
| Wirkung des Zusammenhalts | Leistung ×0,94 … ×1,06 (höchstens 1), Ermüdung im Wachen ×1,15 … ×0,85 | `ZusammenhaltLeistung`, `ZusammenhaltMuede` |
| Nacht | nachts wird geschlafen (Wächter halten Wache); morgens geht das Fest weiter | `Sammler.Update`, Zustand `Feiern` |
| Handwerker | macht das laufende Stück fertig, nimmt kein neues und singt an seinem Platz mit | `Handwerker.Feiert` |

**Rechnung für einen Mann (Bedarf 2.800 kcal am Tag):** Eine Spielstunde Fest kostet ihn rund 2,1 · 1.565 / 24 ≈ 137 kcal, beim Holzsammeln wären es 2,7 · 1.565 / 24 ≈ 176 kcal. Das Fest selbst verbraucht also weniger als schwere Arbeit. Teurer wird es durch das Festmahl: Wer unter 60 % Energie fällt, isst sich sofort wieder satt, und auf alles Gegessene kommen 25 % Opfergabe. Dazu bringt in dieser Zeit niemand etwas heim. Dafür sinkt seine Müdigkeit in 3 Spielstunden (1 min) von 0,8 auf 0,5, und der Zusammenhalt steigt in 2 Stunden von 0,5 auf 1.

## Sterben und Grab

`Koerper.Stirb(grund)`:

1. Der Mensch legt sich hin (Clip Liegen), `Person.Tot` und `Koerper.Tot` werden gesetzt.
2. Sammler, Handwerker, Begleiter und Person werden abgeschaltet. Er fällt aus `Person.Alle`, `Sammler.Alle` und `Koerper.Alle`, das Namensschild verschwindet, die Auswahl lässt ihn los (`Auswahl.Vergiss`).
3. Rote Meldung „Wilhelm (29) ist verhungert“ und Eintrag in `Koerper.Tote`. `Stamm.ZaehleMenschen()` überspringt Tote: Männer, Frauen oder Kinder in der Kopfleiste sinken und mit ihnen die Obergrenzen der Vorräte.
4. Kinder, die der Toten folgten, suchen sich die nächste erwachsene Frau (`Begleiter.Mutter` wird null, die Suche überspringt Tote).
5. Nach 20 s (`Koerper.GrabNach`) verschwindet die Figur. An ihrer Stelle (wer im Zelt starb: 2,2 m hinter dem Zelt, auf der dem Eingang abgewandten Seite, `Koerper.Grabplatz`) entsteht ein Grabhügel `Grab_<Name>` (`Grab.cs`): eine flache Erdkuppel (achteckig mit harten Kanten, 0,9 × 1,56 m, 0,2 m hoch, erdbraun), darauf 7–8 Kiesel und Steine aus dem Modellkatalog (Kiesel_01, Stein_01, Stein_02) im Oval 0,85 × 1,5 m, ein Stein auf der Kuppe und ein aufrechter Stein_03 am Kopfende. Anklickbar: „Grab von Wilhelm (29), verhungert am Tag 3“.

![Grab](../Tests/grab.jpg)
![Am Ende](../Tests/fenster_am_ende.jpg)

## Anzeige

- **Profil** ([[Oberflaeche]]): unter Tempo und Kraft zwei neue Balken, **Energie** (grün, unter 25 % rot) und **Müdigkeit** (violett, die Füllung zeigt die Müdigkeit). Tempo und Kraft zeigen die wirklichen Werte mit der Leistung. Darunter eine Zeile „Energie 1.120 / 1.690 kcal · Bedarf 2.816 kcal/Tag · jetzt: Holz sammeln ×2,7 (MET 4,0) · 1,66 m, 58 kg“. Die Verfassung nennt Stufe und Gründe, z. B. „Angeschlagen, hungrig, müde“.
- **Porträtlicht:** Die Porträtkamera hat ein eigenes Punktlicht, das nur brennt, während sie (oder die Kachelkamera) rendert, nachts stärker (0,4 + 2,2 · Dunkelheit). Vorher war das Porträt nachts schwarz.
- **Zusammenhalt:** in der Meldungszeile beim Feiern („Feiern am Totempfahl: Tanz · 9 von 9 feiern · Zusammenhalt 71 %“) und im Hinweis zu Stamm, Männern, Frauen und Kindern in der Kopfleiste (unter 30 % orange, ab 70 % grün).
- **Tätigkeit im Profil:** „Tanzt im Reigen“, „Singt“, „Betet zum Totempfahl“ bzw. „Betet am Feuer“, „Geht zum Fest am Totempfahl“, beim Handwerker „Singt beim Fest mit“.
- **Statusleiste** ([[Statusleiste]]): Der Hinweis jedes Lebensmittels nennt Portion und kcal je Einheit, den Vorrat aller Lebensmittel in kcal, den Tagesbedarf des Stammes und die Reichweite in Tagen; Wasser nennt den Tagesbedarf in Litern. Bei Hunger oder Durst stehen die Namen der Betroffenen da.

![Profil hungernd](../Tests/fenster_hunger.jpg)

## Messfahrt (13.12.2026)

`Messfahrt.Ernaehrung_DreiSpieltage`: 3 Spieltage, Sommer, klar, „Jeder seine Arbeit“, Start mit dem Bestand der Szene (Pilze 5, Fisch 3, Fleisch 6, Nüsse 9, Honig 1, Wasser 12, zusammen rund 23.000 kcal). Ziel: Der Stamm kommt ohne Eingriff knapp über die Runden, 100–120 % Deckung.

| Lauf | Änderung danach | Ergebnis |
|---|---|---|
| 1 | – | Männer 4.400–5.000 kcal am Tag (PAL 3), kaum Wasser geholt (0 l am ersten Tag), alle 12 am zweiten Tag verdurstet |
| 2 | wirksamer Faktor (0,55 der Mehrarbeit); Dringlichkeit für Wasser und Essen bei der Selbstwahl | Verbrauch 27.000 kcal am Tag, Deckung 110 / 77 / 61 %, Wasser 8 / 28 / 20 l |
| 3 | Beeren 3 je Korb (vorher 2), Wasser 6 je Gang (4), Fisch 2 je Fang (1) | Deckung 134 / 80 / 73 %, insgesamt 97 %, Vorrat sinkt |
| 4 | Jagd 3 Fleisch (2, wie die Jagdstrategie am Hirsch), Dringlichkeit Essen schon unter 1,5 Tagen Vorrat | siehe unten, gewählt |

Gewählter Stand (Lauf 4):

| Tag | erzeugt | verbraucht | Deckung | Wasser geholt / getrunken | Vorrat am Abend |
|---|---|---|---|---|---|
| 1 | 52.580 kcal (Fleisch 21, Beeren 33, Fisch 8, Pilze 6, Nüsse 4) | 28.178 kcal | 187 % | 12 / 24 l | 49.886 kcal, Wasser 0 |
| 2 | 28.175 kcal (Fleisch 8, Beeren 30, Fisch 6, Pilze 7, Nüsse 2) | 27.162 kcal | 104 % | 30 / 30 l | 50.799 kcal, Wasser 0 |
| 3 | 19.520 kcal (Fleisch 8, Beeren 12, Fisch 4, Pilze 8) | 27.453 kcal | 71 % | 30 / 28 l | 42.882 kcal, Wasser 2 |
| zusammen | 100.275 kcal | 82.793 kcal | 121 % | 72 / 82 l | |

- Niemand hungerte, niemand starb; die schlechteste Verfassung war 0,58 (Angeschlagen, müde nach Nachtwache oder langem Tag).
- **Verbrauch je Person und Tag:** Männer 2.590–3.340 kcal (Wilhelm 29: 2.820–3.340), Frauen 2.340–2.800, die 14-jährige Renate bis 3.390, Kinder 1.230–2.220, Edith (3) 920–1.180, Reinhard (61, Handwerker) 1.640–2.040. PAL meist 1,7–2,1.
- Am ersten Tag bringt die Jagd viel (21 Fleisch), danach wählen die Selbstständigen eher Holz und Feuerstein, weil der Fleischvorrat hoch ist. Sinkt der Vorrat unter 1,5 Tagesbedarfe, gehen wieder mehr auf Nahrung.
- **Wasser ist der Engpass:** Abends ist das Lager fast leer, getrunken wird, was hereinkommt. Wird ein Wasserträger krank oder kraftlos, wird es schnell knapp.
- Die Beeren hängen am Vorrat der Sträucher ([[Objekte]]): am dritten Tag nur noch 12.

## Tests

| Test | Prüft |
|---|---|
| `LogikTests.Ernaehrung_GroesseGewichtUndGrundumsatz` (6 Fälle) | Größe, Gewicht, Schofield-Grundumsatz und Tagesbedarf der Beispielpersonen, feste Streuung |
| `LogikTests.Ernaehrung_LebensmittelUndTaetigkeit` | kcal je Einheit, Speisefolge, Tätigkeitsfaktoren aller Zustände, Aufgaben und Rezepte, leichte Arbeit, Kältezuschlag |
| `LogikTests.Ernaehrung_VerfassungStufenUndTodesgrund` | Verfassungsmix, Stufen, Leistungsfaktoren, Lebensfaktor, Todesgrund |
| `LogikTests.Ernaehrung_VerfallBisZumTod` | Zeitplan ohne Essen und ohne Wasser, Erholung nach dem Essen |
| `LogikTests.Ernaehrung_ResteUndReihenfolgeBeimEssen` | Reste zuerst, Wasser in ml, Kind und Alte vor dem Erwachsenen |
| `SimulationTests.Ernaehrung_JederHatEinenKoerperUndVerbrauchtNachTaetigkeit` | jeder hat einen Körper; Holzsammeln verbraucht mehr als 1,6 × Rasten; Rasten ≈ 1,22 × Grundumsatz (MET 1,4, wirksam) |
| `SimulationTests.Ernaehrung_ImbissMachtSattUndLeeresLagerMachtLangsam` | Imbiss macht alle satt, Beeren zuerst; leeres Lager: Hunger, Verfassung unter 0,8, Tempo sinkt, Energiebalken rot |
| `SimulationTests.Ernaehrung_UebermuedeteSchlafenAmTag` | Müdigkeit 0,95 → schläft am Tag, wacht unter 0,35 auf |
| `SimulationTests.Ernaehrung_KraftlosAmEndeTodUndGrab` | kraftlos nur leichte Arbeit, am Ende liegt er am Feuer, Tod mit Meldung, Stamm zählt einen weniger, Grab an der Stelle |
| `SimulationTests.Ernaehrung_KinderFolgenNachDemTodDerMutterEinerAnderenFrau` | Kind folgt nach dem Tod der Mutter einer lebenden Frau |
| `LogikTests.Strategie_FeiernWerte` | Knopf F über T mit Bild, Faktoren Tanzen 4,5, Singen 1,8, Beten 1,3, Spielen 3,0, Zusammenhalt neutral bei 0,5, Grenzen 0,94/1,06 und 1,15/0,85, Takt 14 + 8 + 8 s |
| `SimulationTests.Strategie_FeiernAmTotempfahl` | F wählt Feiern; mindestens 80 % treffen sich am Totem_02; der Reigen dreht sich; Festmahl mit Opfergabe; Müdigkeit sinkt; beim Beten „Betet zum Totempfahl“; Zusammenhalt steigt; Handwerker feiert mit; nach T wieder Arbeit; Bildschirmfoto `feiern` |
| `Messfahrt.Ernaehrung_DreiSpieltage` (nur auf Aufruf) | kcal-Bilanz über 3 Spieltage, Ergebnis in `Captures/Tests/messfahrt.txt` |
