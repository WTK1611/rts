# Wirtschaft (Unity-Sammel-Testszene)

Die Wirtschaft der Unity-Szene besteht aus Zählern je Schlüssel im `Stamm` (`Stamm.cs`), dem Verbrauch in `Wirtschaft.cs`, der Erzeugung durch die `Sammler`-Komponenten der Menschen ([[Menschen]]) und der Herstellung durch den `Handwerker` nach `Rezepte.Alle` (`Wirtschaft.cs`). Die Statusleiste zeigt alles an ([[Statusleiste]]). Jeder Vorrat hat eine Obergrenze (`Stamm.Grenzen`), siehe [[Statusleiste]]. Vorschläge für Einkommen, Verbrauch, Verderb und Verarbeitungsketten der Steinzeit: [[Steinzeit-Wirtschaft]].

## Der Stamm als Zähler (`Stamm.cs`)

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Bestände | `Dictionary<string,int>`, beim `Awake` aus `Anfang` (Liste Schlüssel/Menge) gefüllt; `Stamm.Aktiv` ist die aktive Instanz | `Stamm.Awake()` | ein Stamm je Szene |
| Menschen zählen | `ZaehleMenschen()` beim `Start` nach Modellnamen → `Maenner`, `Frauen`, `Kinder` | `Stamm.Start()` | 4 / 5 / 3 in der Testszene |
| `Fuege(schluessel, menge)` | erhöht oder senkt (nie unter 0), **kappt an der Obergrenze** `Obergrenze(schluessel)` (Überschuss verfällt) und merkt (Zeit, Schlüssel, Menge) als Ereignis; löst `Geaendert` aus | `Stamm.Fuege()` | Sammler liefern damit ab; bei vollem Lager bringt der Gang nichts |
| `Obergrenze(schluessel)` | aus `Grenzen`: `Fest`, falls > 0, sonst `JePerson · max(1; Erwachsene + Kinder)`; 0 = keine Grenze | `Stamm.Obergrenze()` | Tabelle in [[Statusleiste]]; mit 12 Menschen z. B. Holz 120, Wasser 48 |
| `Name` | Name des Stammes für das Banner („der Mammuts“) | `Stamm.Name` | Banner zeigt „Stamm der Mammuts“ |
| `Nimm(schluessel, menge)` | nur wenn genug da ist; sonst false, nichts passiert | `Stamm.Nimm()` | Essen, Trinken, Holz, Zutaten, Verschleiß |
| `Bilanz(schluessel)` | Summe aller Ereignisse der letzten `Fenster = 60` s; ältere werden verworfen | `Stamm.Bilanz()` | „letzte Minute“ in der Leiste |
| `Hunger`, `Durst` | bool, von der Wirtschaft gesetzt | | Anzeige rot |

## Ressourcen-Schlüssel

Schlüssel sind die Strings, die `Sammler.Ertraege`, `Rezepte`, `Stamm` und `SpielstatusBauer.Zeilen` gemeinsam benutzen.

| Gruppe | Schlüssel | Anfang | Quelle (je Gang) | Verbrauch |
|---|---|---|---|---|
| Stamm | `Maenner`, `Frauen`, `Kinder` | aus der Szene gezählt | – | bestimmen Essen und Trinken |
| Lebensmittel | `Fleisch` | 6 | Jäger: 3 (100 %), bis 13.12.2026: 2 | 1 kg, 1.500 kcal; Speisefolge Platz 4 ([[Ernaehrung]]) |
| | `Fisch` | 3 | Fischer: 2 (80 %), bis 13.12.2026: 1 | 0,8 kg, 880 kcal; Platz 3 |
| | `Pilze` | 5 | Pilzsammlerin: 1 (100 %) | 0,5 kg, 125 kcal; Platz 2 |
| | `Beeren` | 0 | Beerensammlerinnen: je 3 (100 %), bis 13.12.2026: 2 | 0,5 kg, 250 kcal; Platz 1 |
| | `Nuesse` | 9 | Kind: 2 (100 %) | 0,2 kg, 1.260 kcal; Platz 5 |
| | `Honig` | 1 | keine Quelle in der Szene | 0,25 kg, 750 kcal; Platz 6 |
| | `Wasser` | 12 | Wasserträger: 6 (100 %), bis 13.12.2026: 4 | 1 l; Trinken |
| Rohstoffe | `Holz` | 24 | Holzsammler: Baum fällen per Befehl (braucht Faustkeil); selbstständig meist Holz sammeln (Totholz, Baumstümpfe): 2 (100 %) | Lagerfeuer 8/Tag, Fackeln 1/Nacht je Fackel (6 Fackeln), Rezepte Speer, Korb, Zelt |
| | `Feuerstein` | 7 | Teen_W an den Felsen: 1 (70 %) | Rezepte Klinge, Faustkeil |
| | `Fell` | 4 | Jäger: 1 (50 %) | Rezept Zelt |
| | `Knochen` | 5 | Jäger: 1 (60 %) | kein Verbrauch |
| | `Ocker` | 2 | Teen_W an den Felsen: 1 (20 %) | kein Verbrauch |
| Hergestellt | `Klingen` | 3 | Handwerker | Rezept Speer |
| | `Speere` | 4 | Handwerker | Jäger braucht 1, 25 % Verschleiß je Jagd |
| | `Faustkeile` | 2 | Handwerker | Holzsammler braucht 1, 10 % Verschleiß je Gang |
| | `Koerbe` | 3 (Parameter `koerbe: 3` des Bauers) | Handwerker | kein Verbrauch |
| | `Zelte` | 3 (Parameter `zelte: 3`, die drei Zelte der Szene) | Handwerker | kein Verbrauch; es entsteht kein Zeltmodell |

Anfangsbestände stehen in `SpielstatusBauer.Zeilen` (Feld `Anfang`); `Zelte` und `Koerbe` kommen aus den Parametern von `SpielstatusBauer.Baue(...)`.

## Verbrauch je Spieltag (`Wirtschaft.cs`)

Ein Spieltag ist `Tagesverlauf.TagDauer = 480` s (Fallback `Wirtschaft.TagDauer = 480`). `Update()` rechnet jeden Frame den Tagesanteil `dt = Time.deltaTime / tag` und sammelt Bruchteile, bis eine ganze Einheit fällig ist.

| Regel | Werte | Code | Folge |
|---|---|---|---|
| Essen | drei Mahlzeiten (Sonnenaufgang + 1 h, 12:30, 19:00) und ein Imbiss, sobald jemandes Energie unter 15 % fällt; jeder isst so viele kcal, wie ihm fehlen, aus dem Lager. Bis 13.12.2026 aß jeder Erwachsene 3 und jedes Kind 1,5 beliebige Einheiten am Tag | `Wirtschaft.Mahlzeit()` | Stamm der Testszene: rund 27.000 kcal am Tag; Einzelheiten in [[Ernaehrung]] |
| Speisefolge | Beeren, Pilze, Fisch, Fleisch, Nüsse, Honig (Verderbliches zuerst, `Ernaehrung.Speisefolge`); angebrochene Einheiten bleiben als Rest in kcal (`Stamm.Reste`) | `Stamm.NimmKcal()` | Beeren werden zuerst aufgebraucht, Honig zuletzt |
| Hunger | `Stamm.Hunger = true`, solange mindestens einer hungert (Energie leer) | | Zahlen der Lebensmittel rot, Hinweis „Hunger: …“ mit den Namen |
| Trinken | bei denselben Gelegenheiten, bis der Wasserspeicher voll ist: 1 ml je verbrauchter kcal | `Stamm.NimmMl()` | rund 25 l am Tag; ein Wasserträger bringt 6 je Gang |
| Durst | `Stamm.Durst = true`, solange einer kein Wasser mehr im Körper hat | | Wasser rot, Hinweis „Durst: …“ mit den Namen |
| Lagerfeuer | `FeuerHolzJeTag = 8` | | 1 Holz etwa alle 60 s |
| Fackeln | in der Dämmerung und nachts (`Nacht` oder `Tageslicht < 0,5`) `Fackeln.Length · FackelHolzJeNacht (1) · 2` je Tagesanteil (die Nacht ist knapp die Hälfte des Tages, daher ×2) | | 6 Fackeln ≈ 6 Holz je Nacht |
| Brennstoff | `brennt = Holz > 0`; jede fällige Holzeinheit wird mit `Nimm("Holz", 1)` abgebucht; `Lagerfeuer.Brennstoff` und alle `Fackeln[].Brennstoff` werden auf 1 (Holz da) oder 0 gesetzt | | ohne Holz sinken Feuer und Fackeln zu Glut ([[Wetter-und-Zeit]]), der Feuerschutz vor Wölfen fällt ([[Tiere]]). Ist das Lager zum Umzug abgebaut (`Lagerumzug.Gepackt`), brennt kein Feuer und es wird kein Holz verbraucht; eingepackte Fackeln zählen nicht ([[Strategien]]) |
| Nacht | `Wirtschaft.Nacht` = `Tagesverlauf.Aktiv.Tageslicht < 0,12` | statische Eigenschaft | steuert Schlafen der Menschen; die Fackeln brennen schon ab `Tageslicht < 0,5` |

Hunger und Durst haben Folgen: Wer hungert oder dürstet, wird erst langsamer, dann kraftlos, liegt am Ende und stirbt ([[Ernaehrung]]). Bis 13.12.2026 gab es nur die Anzeige.

## Erzeugung (Überblick, Details in [[Menschen]])

Jeder Gang eines Sammlers dauert Hinweg + `SammelDauer` + Rückweg + `Pause`; die Erträge werden erst beim Abladen gutgeschrieben, je Posten mit eigener Wahrscheinlichkeit (`Sammler.Abliefern()`). Abgeladen wird am **Speicher des Hauptertrags** (Beerenkorb, Trockengestell, Vorratsgrube …), der den Vorrat auch zeigt; siehe [[Lager]].

Startwerte aus dem Szenenbau; ab dem ersten Gang wählt jeder Sammler ohne Befehl selbst, was der Stamm am dringendsten braucht ([[Menschen]], Abschnitt „Selbstständiges Handeln“), mit Zielen aus der ganzen Tagesreichweite.

| Holer | Weg | Arbeit | Ertrag |
|---|---|---|---|
| 2 Beerensammlerinnen | Beerenfeld 1 bzw. 2 (etwa 9 Einheiten vom Lager), Tempo 0,5 | 4 s | 3 Beeren |
| Pilzsammlerin | Pilze der Beerenfelder, Tempo 0,4 | 5 s | 1 Pilz |
| Kind | nächste Laubbäume, Tempo 0,42 | 4 s | 2 Nüsse |
| Feuersteinsucherin | Felsen, Steine, Kiesel und Feuerstein in Reichweite des Stammes (die drei großen Felsen liegen 36–44 m vom Lager, außerhalb der Tagesreichweite von 31 m), Tempo 0,48 | 6 s | 1 Feuerstein (70 %), 1 Ocker (20 %) |
| Wasserträgerin | Flussufer, Tempo 0,5 | 3 s (Knien) | 6 Wasser |
| Holzsammler | 8 nächste Bäume beim Holzstapel, Tempo 0,55 | 5 s | 3 Holz; Faustkeil zu 10 % kaputt |
| Fischer | Seeufer, Tempo 0,5 | 9 s (Stehen, Harpune) | 1 Fisch (80 %) |
| Jäger (mit Hund +1 Fleisch, wenn er beim Zuschlagen näher als 6 m ist) | drei Jagdplätze, Tempo 0,6 | 7 s (Jagen) | 2 Fleisch, 1 Fell (50 %), 1 Knochen (60 %); Speer zu 25 % zerbrochen |

## Rezepte (`Rezepte.Alle` in `Wirtschaft.cs`)

Ein `Rezept` hat Name, Ergebnis-Schlüssel, Menge, Zutaten (Schlüssel, Menge), Dauer in Sekunden und Soll (Vorrat, bis zu dem der Handwerker nachlegt). `Rezepte.Fuer(ergebnis)` findet das Rezept zu einem Posten (für die Hinweise der Statusleiste).

| Rezept (`Name`) | Zutaten | Ergebnis (`Ergebnis`, `Menge`) | Dauer | Soll | Hinweistext in der Leiste |
|---|---|---|---|---|---|
| Klinge | 1 Feuerstein | 2 Klingen | 24 s | 6 | „1 Feuerstein → 2 Klinge, etwa 24 s. Vorrat bis 6.“ |
| Faustkeil | 1 Feuerstein | 1 Faustkeile | 30 s | 4 | „1 Feuerstein → 1 Faustkeil, etwa 30 s. Vorrat bis 4.“ |
| Speer | 1 Holz + 1 Klingen | 1 Speere | 36 s | 6 | „1 Holz + 1 Klingen → 1 Speer, etwa 36 s. Vorrat bis 6.“ |
| Korb | 2 Holz | 1 Koerbe | 40 s | 8 | „2 Holz → 1 Korb, etwa 40 s. Vorrat bis 8.“ |
| Zelt | 4 Holz + 3 Fell | 1 Zelte | 80 s | 5 | „4 Holz + 3 Fell → 1 Zelt, etwa 80 s. Vorrat bis 5.“ |

Die tatsächliche Dauer streut: `Dauer · (0,85 + 0,3 · Zufall)`, also 85–115 %.

## Handwerker-Logik (`Handwerker.cs`)

Zustandsfolge: **Warten (Stehen, `Pause = 2` s) → Rezept wählen → Arbeiten (Knien, Zutaten sofort entnommen) → Ergebnis einlegen → Warten …**; nachts **Schlafen**, sobald kein Stück in Arbeit ist.

| Regel | Werte | Folge |
|---|---|---|
| Not eines Rezepts | `not = 1 − clamp01(Bestand(Ergebnis) / max(1, Soll))`; 1 = nichts da, 0 = Soll erreicht | |
| Auswahl | nur Rezepte mit `Machbar()` (alle Zutaten vorhanden) und `not > 0`; das mit der größten Not gewinnt | mit den Anfangsbeständen: Körbe 3/8 (Not 0,625) zuerst, dann Klingen 3/6 und Faustkeile 2/4 (0,5), Zelte 3/5 (0,4), Speere 4/6 (0,33) |
| Nichts machbar | 3 s warten, dann erneut | fehlt z. B. Feuerstein, bleibt er stehen |
| Zutaten | werden beim Beginn mit `Stamm.Nimm` entnommen, nicht erst am Ende | Bilanz zeigt den Abgang sofort |
| Ergebnis | `Stamm.Fuege(Ergebnis, Menge)` nach Ablauf | Klinge liefert 2 Stück |
| Anzeige | `Aktuell` = Rezeptname während der Arbeit, sonst leer | Hinweis „<Name> stellt gerade her: Speer“ (Personenname, z. B. „Karl stellt gerade her: Speer“) im Mouse-over des Postens |

Es gibt genau einen Handwerker (Alt_M). Rezepte erzeugen nur Zählerstände; Körbe und Zelte werden nie verbraucht und nie als Modell in die Welt gesetzt.

## Hunger und Durst – die Kette im Spiel

1. Jeder Körper verbraucht laufend nach Tätigkeit; gegessen und getrunken wird bei den Mahlzeiten und beim Imbiss ([[Ernaehrung]]).
2. Die Zufuhr hängt von den Wegen der Holer ab; nachts schläft jeder, es kommt nichts herein, der Verbrauch läuft aber weiter. Reicht Wasser oder Essen weniger als einen Tag, gehen mehr Selbstständige dafür los (Dringlichkeit in `Sammler.WaehleSelbst`).
3. Ist ein Lebensmittel leer, wird die nächste Sorte gegessen; erst wenn **alle sechs** leer sind, hungern die Menschen. Wasser hat keine Alternative.
4. Wer hungert oder dürstet, verliert Verfassung: angeschlagen, kraftlos, am Ende, tot.
5. Ohne Holz (`Holz == 0`) wird die Holzzahl rot („Kein Holz: das Feuer sinkt zu Glut zusammen.“), Feuer und Fackeln sinken über etwa 30 s zu Glut, und Wölfe können bis ins Lager jagen.

## Unklar

- Die Statusleiste schreibt zu Knochen „1 bei den meisten Jagden“; im Code sind es 60 %.
- Die Modelle-Doku nennt für die Fackeln „nachts jede Fackel 1“; der Code verbrennt `1 · 2` je Tagesanteil während der Nacht, was nur dann genau 1 je Nacht ist, wenn die Nacht die halbe Tageslänge dauert (`Tageslicht < 0,12` ist etwas kürzer).
- `Knochen`, `Ocker`, `Koerbe`, `Zelte` und `Honig` haben keinen Verbrauch bzw. keine Quelle; sie sind reine Zähler.
