# Tests (automatisch, im Unity-Editor)

Seit dem 13.12.2026 prüfen 121 automatische Tests die Sammel-Testszene. Sie decken die Spielregeln, den Aufbau der Welt, das Verhalten im laufenden Spiel und die Darstellung ab. Sie laufen im Unity Test Framework (NUnit) ohne Handgriffe: Die Simulationstests starten selbst den Play-Modus, stellen Tageszeit, Jahreszeit und Wetter ein und klicken mit simulierter Maus und Tastatur. Quelle: `unity/Assets/Landschaft/Editor/Tests/`.

## Ausführen

| Weg | So geht es |
|---|---|
| Unity-Menü | *Window → General → Test Runner*, Reiter **EditMode**, Gruppe `Landschaft.Tests`, *Run All* oder einzelne Tests |
| Nach Kategorie | im Test Runner nach Kategorie filtern: `Logik` (Sekunden), `Szene` (baut die Welt neu, gut 30 s), `Simulation` (Play-Modus, gut 3 min) |
| Kommandozeile | `Unity -batchmode -projectPath "<Projekt>" -runTests -testPlatform EditMode -testCategory "Logik;Szene;Simulation" -testResults ergebnis.xml` |
| Claude/MCP | `run_tests` mit `mode: EditMode`, `category_names: ["Logik","Szene","Simulation"]`, Ergebnis mit `get_test_job` |

Die Reihenfolge ist egal, aber `Szene` baut `Sammeltest_Gross.unity` neu und speichert sie; `Simulation` nimmt die gespeicherte Szene. Während des Play-Modus nichts in die Skriptordner kopieren. Solange die simulierte Eingabe aktiv ist, schaltet `TestHilfen.Laufe` Bild für Bild mit `EditorApplication.Step()` weiter; sonst läuft der Play-Modus frei (auch im Hintergrund, Unity läuft dort weiter). So bestehen die Tests auch, während man in einem anderen Programm arbeitet (gemessen: knapp 4 min für alles). Die Zeit läuft fest mit 0,1 s je Bild (`Time.captureDeltaTime` 0,05 × `timeScale` 2), damit jeder Lauf gleich abläuft.

## Die Gruppen

| Gruppe | Datei | Tests | Was sie prüft |
|---|---|---|---|
| Logik | `LogikTests.cs` | 77 (mit Testfällen) | Regeln ohne Szene, Umzugsknopf (Taste U, Titel, Bilder), Speicher (gezeigte Stücke, Texte, Ort in der Meldung), Feiern (Knopf, Faktoren, Zusammenhalt), Ernährung (Größe, Gewicht, Grundumsatz, kcal, Tätigkeitsfaktoren, Verfassung, Verfall bis zum Tod, Reste und Reihenfolge beim Essen), mit kleinen Testgeländen (40 m × 40 m): A*-Wegsuche, Hindernisse, Vorräte, Rezepte, Holzbedarf, Alter → Tempo und Kraft, Namen, Tageslänge und Sonnenstand nach Breitengrad, Temperatur, Beerenvorrat am Modell, Aufgaben der Befehle, Dateinamen der Komponenten, Randscrollen, Auswahllaute und Lautstärken der Geräusche |
| Szene | `SzenenTests.cs` | 18 | baut die große Welt neu, lädt sie **von der Platte** und prüft ihren Aufbau: nichts fehlt (Skripte, Netze, Materialien), Insel organisch, See, Fluss und Meer, Bäume zufällig gedreht mit vier Jahreszeiten, Pflanzen, Lagerordnung, Menschen, Tiere, Oberfläche, Kameras, Minikarte, Nachbearbeitung; Felsband mit neungeteilter Steinplatte, Gestirn, Bahnmond, Mondabschnitt, Holzrahmen und allen Piktogrammen (je Jahreszeit und Wetter.Art); Strategieknöpfe dreidimensional (Schatten zuunterst, Sockel mit Dicke, Bild, Kante und Rahmen auf dem Körper); je ein Stangenzelt, eine Mammutknochenhütte und eine Kuppelhütte im Zeltring, jedes mit drei versteckten Baustufen und den Gruppen `LowPoly`/`Meshy` mit je vier Jahreszeiten; Bäume zählen auch mit den vier Jahreszeiten in beiden Gruppen |
| Erdball | `ErdballTests.cs`, `ErdballFlickenTests.cs` | 7 + 7 | Eiszeit-Erde ([[Erdball]]): Höhen (Everest, Marianengraben, Altiplano), trockene Schelfe (Doggerland, Beringia, Sundaland, Sahul, Persischer Golf), Mittelmeer Meer, Schwarzes Meer See; Eisschilde (Hudson Bay über 2 km dick, Skandinavien, Schottland, Grönland, Antarktis), Sibirien und Paris eisfrei, Sahara Wüste, Amazonas Regenwald, Mammutsteppe; Meereis ganzjährig/Winter; über 500 Flüsse, über 300 Seen, Bonneville ja, Victoriasee nein; 42 Fundorte nicht im Meer und nicht auf dem Eis; Ebene Jungsteinzeit (29 Orte, Göbekli Tepe bis Karnak, alle jünger als 12 000 Jahre, Taste J blendet ein); Jahreszeiten je Halbkugel (Farben aus den Bodenplatten, Meereis Nord/Süd); Sonne über Äquator und Wendekreisen; gebaute Szene mit Sonne, Mond, Sternen, Wetter, Kamera und Erddrehung; **Flicken** (grobe Fassung der Wanderkarte Frankreich auf der Kugel, `Erdball_Flicken_Frankreich`): ein Viereck je grobem Feld (640 × 700 = 448 000), Keltische Ebene, Doggerland und Nordsee bis 58° N drin, Vézère und Dünkirchen drin, Berlin und Rom nicht, Projektion und Höhe wie die Wanderkarte, keine grobe Ecke mitten im Flicken, Rand ohne Stufe, Biskaya Meer, Ärmelkanal trocken, Alpen höher als das Périgord, Flüsse, 39 feine Fundorte über dem Meer, Taste M überspringt sie, Name Bretagne fein, Brest an Land, Kamera darf über dem Flicken näher heran und bleibt nah über Frankreich, von weit weg frei; Stamm im Vézère-Tal wie auf der Wanderkarte, weiter hinein nur nah über Frankreich ([[Zoomkette]]), hin und zurück ohne Versatz; **Pflanzen** nach Zone (über 50 000, Bäume nur in Kiefern-Birken-Gebieten und Wäldern, Steppe mehr Gras als Bäume, keine auf Meer, See und Eis, unter 4 Mio. Ecken, aus der Ferne und mit Taste V ausgeblendet) |
| Wanderkarte | `WanderkarteTests.cs` | 7 | Frankreich vor 21 000 Jahren ([[Wanderkarte]]): 1 Feld = 500 m, 3 200 × 3 500 Felder; der Erdball-Flicken ist dieselbe Karte grob (2,5 km, gleiche Projektion, gleiche Flüsse, über 85 % gleiche Zonen); Westrand im Atlantik, Keltische Ebene, Doggerland und Jütland trocken, Wales und Schottland unter dem Eisschild, London und Jütland eisfrei, Paris–Lyon 392 km, Dünkirchen–Pyrenäen 945 km; Mont Blanc über 4 000 m unter Eis, Wallis unter dem Rhônegletscher, Pyrenäen, Cantal, Paris im Becken; Biskaya und Mittelmeer Meer, Ärmelkanal und Straße von Dover trocken, Lyon und Bordeaux eisfrei, Anteile Eis (6–35 %) und Meer (6–30 %); über 100 Flussläufe mit Seine, Loire, Rhône, Garonne, Dordogne; über 20 Fundorte auf Land und vor dem Eis (am Eisrand: eisfreies Land höchstens 5 km weiter; jünger als 18 000 Jahre auch unter dem Eis von damals); Wegsuche Vézère–Pincevent auf Blöcken zu 5 × 5 Feldern nur über begehbare Felder, vom Startfeld genau ins Zielfeld, ein Tag = 2,5 s und 25 km; Szene mit Karte, Bäumen (Baum-FBX lesbar), Stamm und Kamera: **50 Bildschirmseiten von Dünkirchen bis zu den Pyrenäen**, nachgeprüft mit Kamerastrahlen, Kamera bis 1 300 heraus; 700 Kacheln, am Stamm jedes Feld, Nordostecke grob, Bäume nur nah, von ganz oben nirgends jedes Feld |
| Zoomkette | `ZoomketteTests.cs` | 4 | Erdball → Wanderkarte → Lager und zurück ([[Zoomkette]]): Reihenfolge der Stufen, Ende an Erdball und Lager, Szenen vorhanden und in der Build-Liste, Rand des Zooms der Spielkamera (ganz nah +1, ganz weit −1, dazwischen und unterwegs 0); Lager parken und wecken (alles aus, danach wieder an, was an war, aktive Szene und Zeitraffer zurück) |
| Simulation | `SimulationTests.cs` | 44 | spielt im Play-Modus: Modellstil (Low-Poly/Meshy tauscht Bäume, Zelte, Menschen und Tiere), Lager abbauen, wandern und aufbauen (mit eingedrückten Knöpfen; die Zelte zeigen dabei ihre Baustufen und stehen danach fertig), Speicher zeigen den Vorrat (Gestell leer/voll, Korbfüllung, Balken im Fenster, Auswahlring), Sammler laden am passenden Speicher ab, Körper und Verbrauch nach Tätigkeit, Imbiss und leeres Lager, Übermüdete schlafen am Tag, kraftlos – am Ende – Tod – Grab, Kinder nach dem Tod der Mutter, Sammler, Beeren, Baumfällung, Befehle, Holzstapel, Feuer, Raubtiere, Hund, Beute, Fackelring, Abend, Nachtwache, Morgen, Kleinkinder, Wetter, Jahreszeiten, Tag und Nacht im Bild, Mond, Sichtfeld, Maus und Tastatur, Auswahlfenster, Statusleiste, Kamera, Erholen am Feuer, Strategien (auch Feiern am Totempfahl), Geräusche |

Hilfsdateien: `TestHilfen.cs` (Szene öffnen, Spiel vorantreiben, Spiegelung auf private Felder, Bilder rendern und auswerten), `Eingabe.cs` (eigene Maus und Tastatur im Input System; die Spielskripte lesen `Mouse.current` und `Keyboard.current` und merken keinen Unterschied).

**Eingabe mit und ohne Fensterfokus.** Mit Fokus gehen Maus- und Tastendrücke als echte Ereignisse durch das Input System: Der Test ruft vor jedem Bild `InputSystem.Update()` auf (Modus `ProcessEventsManually`) und wartet, bis genau ein Spielbild gelaufen ist. Dann zählt ein Druck ein Bild lang als „in diesem Bild gedrückt“. Ohne Fokus leitet der Unity-Editor diese Ereignisse nicht ins Spiel weiter, auch nicht mit `IgnoreFocus` und `AllDeviceInputAlwaysGoesToGameView`. Deshalb rufen `Klick`, `Ziehe` und `Taste` dann dieselben Spielmethoden direkt auf: Linksklick über `Auswahl.Naechste` und `WaehleAlle`, Rahmen über `ImRahmen`, Rechtsklick über `Befehle.Befehl`, Ziffern über `WaehleGruppe`. Q, E, Mausrad und der Mouse-over-Hinweis der Statusleiste werden nur mit Fokus geprüft. Fokus erkennt der Test an `InternalEditorUtility.isApplicationActive`; `Application.isFocused` meldet im Play-Modus auch im Hintergrund `true`.

## Logik im Einzelnen

| Bereich | Prüfung |
|---|---|
| Wegsuche | gerade Linie ohne Hindernis; Umweg um eine Mauer; kein Weg über Wasser; aus einem dichten Ring von sechs Sträuchern hinaus und hinein (ohne Durchschlupf kein Weg), eine ferne Mauer bleibt dicht; neues Hindernis verwirft das Raster; Start im Hindernis findet eine freie Zelle; Zähler `Gefunden`/`Gescheitert` |
| Hindernisse | `Drin` und `Schiebe` (schiebt auf Radius + 0,6 · Körper); `Lenke` weicht vor einem Pfahl seitlich aus; `Entferne` nimmt das nächste |
| Stamm | Obergrenze kappt den Vorrat; `Nimm` nur, wenn genug da ist; `Bilanz` zählt Änderungen der letzten Minute |
| Rezepte | Klingen, Faustkeile, Speere, Körbe und Zelte vollständig, `Rezepte.Fuer` findet sie |
| Wirtschaft | `HolzBisMorgen` = halber Tagesbedarf ohne Tagesverlauf, `HolzJeTag` 14, nimmt im Lauf des Tages ab |
| Person | Alter → Tempo, Kraft, Altersklasse (6 Fälle: 2, 7, 15, 25, 45, 62 Jahre); Verletzung senkt die Verfassung |
| Tag und Wetter | Tageslänge auf 48° N: Frühling 12 h, Sommer 15,5–16,5 h, Winter 7,5–8,5 h; Sonne morgens Ost, mittags Süd (65,4° im Sommer, 18,6° im Winter), abends West; Temperaturwörter; Temperatur folgt Jahreszeit, Tageszeit und Wetter |
| Beerenvorrat | Pflücken blendet Beeren-Dreiecke anteilig aus, Blätter bleiben; zwei Beeren-Teilnetze auf einem Mesh ergeben eine Kopie; Abschalten stellt das Original her und gibt die Kopie frei |
| Komponenten | jede Komponente im Namensraum `Landschaft` liegt in einer gleichnamigen Datei (sonst „Missing Script“ nach dem Laden) |
| Befehle | Beschreibungen nennen das Angebot (Beeren, Holz, Fleisch …, auch die neuen Zelte); jedes Weltobjekt mit Ertrag hat eine Aufgabe |
| Zeltbau | Stufe zum Fortschritt: unter 3 % nichts, dann Gerüst, halbe Hülle, fast fertig, bei 100 % das fertige Zelt |
| Strategietasten | neun Knöpfe, Tasten eindeutig und frei von WASD, Q/E, 1–4, Esc; jede Strategie hat ihr Bild |
| Strategie setzen | jeder Wechsel zählt `Stand` hoch, erneutes Sammeln wechselt die Sache, T stellt die eigene Wahl her |
| Treffer und Ertrag | Trefferchance steigt mit Kraft und Helfern, große Tiere sind schwerer; Ertrag nach Tiergröße |
| Neigung | Männer ab 16 neigen zu Jagen und Fischen, Frauen zu Beeren, Pilzen, Nüssen; Kinder ohne Neigung |

## Simulation im Einzelnen

| Test | Ablauf | Erwartung |
|---|---|---|
| Start | Szene im Play-Modus | alle Systeme da; Lagerfeuer mit den Partikelsystemen Rauch, Flammen, Funken und Glut (jedes einzeln geprüft), Rauch auf der Effektebene; jedes Feuer mit Licht; jede Person mit Namensschild auf der Schildebene; Hund ohne Wildtierlogik; Stammeszählung stimmt |
| Sammler | 60 s freies Spiel | mehr als 4 abgeschlossene Gänge, höchstens jede 7. Wegsuche gescheitert, höchstens 3 aufgegebene Wege, niemand steht fest |
| Beeren | Befehl „Beeren sammeln“ an einen vollen Strauch | Vorrat sinkt, Modell zeigt den Vorrat |
| Baum fällen | Befehl an den nächsten erreichbaren Baum, Holz auf 10 | Baum verschwindet, Stumpf an derselben Stelle, Hindernis entfernt, mindestens 2 Holz mehr im Lager |
| Befehl bleibt | Jagdbefehl, 45 s | Aufgabe bleibt „Tiere jagen“, Befehl gilt weiter |
| Holzstapel | Holz voll, dann 2 | Stapel mindestens 1,8-mal so hoch, wenn voll |
| Speicher | Fleisch, Fisch, Fell auf 0, voll, halb; Trockengestell wählen | leer hängt nichts, voll alles, halb ⌈Anteil · Plätze⌉; drei Zeilen „Bestand / Obergrenze“ mit passenden Balken; Ring zeigt nach oben und liegt außen; Beeren steigen im Korb ([[Lager]]) |
| Abladen | alle Sammler, dann bis zu 90 s laufen | jeder Hauptertrag hat seinen Speicher; der erste Abladende steht an dessen Ablage (unter 1,6 m) |
| Modellstil | `Modellstil.Setze(false)`, dann `true` (ohne Speichern) | Knöpfe Low-Poly und Meshy da; Laubbäume, Nadelbäume, alle drei Zelte, jeder Mensch, Wölfe und Hirsche umschaltbar; jede umschaltbare Figur hat einen Low-Poly-Begleiter, der bei Low-Poly denselben Clip spielt; je Stil genau die passende Gruppe sichtbar und das Objekt nicht unsichtbar; der gewählte Knopf ist heller; Bilder `modellstil_lowpoly`, `modellstil_meshy` |
| Feuer | Holz auf 0 | Feuer erlischt, schützt nicht mehr; mit Holz brennt es wieder |
| Raubtier | Wolf 4 m neben einem Menschen fern vom Feuer (Hund aus), danach am Feuer | greift fern an, am brennenden Feuer nicht |
| Hund verteidigt | Wolf 9 m vor dem Lager | Hund geht in „Stellt Wolf“, kommt auf Schreckabstand heran, der Wolf zieht sich zurück |
| Hund jagt mit | Jagdbefehl | Hund begleitet den Jäger |
| Beute flieht | Rentier oder Hirsch 2,5 m neben einem Menschen | flieht und entfernt sich |
| Fackelring | Mitternacht, Hirsch oder Wildpferd mit Revier um das Lager, 30 s | alle Fackeln brennen, das Tier bleibt mindestens 4,2 m von jedem Feuer |
| Abend | Abenddämmerung | alle Kinder im Zelt |
| Nacht | Mitternacht, bis 150 s | 2 Wachen innerhalb 4,5 m vom Feuer, Kinder im Zelt, höchstens einer noch unterwegs, Umgebungslicht unter 0,06, Sonne aus, Fackeln leuchten, Sterne und Mond |
| Morgen | 7:26 Uhr | niemand mehr im Zelt, Wache und Schlaf beendet |
| Kleinkinder | 40 s Proben | Kinder bis 7 Jahre in 90 % der Proben höchstens 6 m von einer Frau; spielt das Kind im Lager (Mutter am Feuer), gilt der Spielring: höchstens Lagerweite + Spielring außen = 13,6 m |
| Wetter | Regen bei Morgensonne, Winter, Sturm, Gewitter, Klar | Regentropfen und Regenbogen; im Winter Schnee statt Regen, kein Regenbogen; Sturm mit Wind, Blitzen und schnellen Wolken; Gewitter: ein sichtbarer Blitzstrahl in 40–220 m (Bild `wetter_gewitter`), Donner frühestens nach der Schalllaufzeit, Starkregen, ein `AudioListener` ist da; Regen hört auf |
| Jahreszeiten | Sommer und Winter im Bild | Wintermodelle aktiv, See zugefroren und heller als der offene Fluss, mindestens 15 Prozentpunkte mehr weiße Fläche; Herbstmodelle im Herbst |
| Tag und Nacht | Bild abseits des Lagers, dann Lager nachts | Tagbild mit Kontrast und Farbvielfalt, Nacht unter 35 % der Taghelligkeit, im Lager Feuerschein |
| Sonne und Mond | Mittag, ein Tag im Zeitraffer | Mittagssonne hoch und sichtbar, Mondphase rückt um 1/`Mondmonat` weiter |
| Sichtfeld | Mensch in eine unentdeckte Ecke | Lager sichtbar, neues Gebiet wird entdeckt, Minikarte zeigt den Nebel |
| Nebel ohne Zustand | ein Strauch wird an eine Nebelstelle gesetzt (16 Richtungen bei 0,7 · Radius, Sicht < 0,05, kein Mensch in doppelter Sichtweite), dann geerntet; Tiere im Nebel | der Strauch zeigt weiter den alten Vorrat, Tiere im Nebel sind aus und nicht wählbar, das Fenster schreibt „Außer Sicht · Zustand unbekannt“; danach steht der Strauch wieder an seinem Platz (`Sichtfeld_ImNebelKeinZustand`, vorher immer „unentschieden“, weil alle Sträucher am Lager stehen) |
| Steuerung | simulierte Maus und Tastatur (ohne Fokus: dieselben Spielmethoden direkt) | Klick wählt den Menschen, Klick ins Leere hebt auf, Rahmen wählt mehrere (Kacheln), Klick auf die zweite Kachel holt dieses Mitglied nach vorn, Tasten 1–4 wählen Stamm, Männer, Frauen, Kinder, Escape hebt auf, Rechtsklick auf einen Strauch gibt „Beeren sammeln“, Rechtsklick auf freie Fläche schickt hin, Klick auf das Männer-Symbol wählt die Männer, Q und E drehen um 90°, Minikarte dreht mit, Mausrad zoomt |
| Fenster | Mensch, Zelt, Feuer, Hund | Name, Tempo, Alter, Verfassung, Angebot, Porträt; Zelt mit Schlafplätzen und Bewohnern, jedes Zelt nennt alle Zugeteilten (auch Kinder mit Zelt über den Begleiter); Feuer mit Holzlage und Balken, Umriss ohne Rauch; Hund mit Tätigkeit |
| Statusleiste | Holz 37, dann +3 | Zahl und Obergrenze; Leiste beginnt links, Einstellungsknopf endet rechts oben, ohne Lücke dazwischen, Leiste nicht höher als 10 % des Bildes, Posten ragen nicht in den Knopf; nach dem Zugang pulsiert die Bilanz „+…“ (über 1,3-fach groß) und schrumpft wieder auf 1; Banner mit Name, Uhrzeit, Jahreszeit, Wetter, Temperatur und Hinweisen |; Felsband: Gestirn und Füllung der Tagesbahn stehen bei der Tageszeit, Uhr- und Jahreszeit-Piktogramm stimmen, Mondphase im Abschnitt, nachts der Mond auf der Bahn, Hinweis für alle 6 Abschnitte, Band im Bild
| Kamera | ganz nah heran, mit D gegen den Rand | nie unter der Mindesthöhe über den Baumwipfeln; bleibt in der Weltgrenze |
| Strategie Lager | H, 45 s, dann 20 s, dann T | alle Beteiligten höchstens 5 m vom Feuer und bleiben; nach T arbeitet wieder jemand |
| Strategie Sammeln | G, (Feld nach 6 s zu: G öffnet es wieder, Sache bleibt), noch einmal G, Klick auf „Beeren sammeln“ im Feld, Einzelbefehl an einen | alle ab 12 auf Pilze, dann die nächste Sache, dann Beeren; der Einzelbefohlene ist ausgenommen, erneutes G holt ihn zurück |
| Strategie Verteidigen | Wolf 12 m vor dem Lager, mindestens 6 m von jeder Fackel (`FreierPlatz(12, 6)`; mit 10 m Abstand gab es zwischen den Fackeln keinen Platz), Hund aus, V | mindestens zwei Verteidiger in 3 m, der Wolf zieht sich zurück |
| Strategie Jagen | 6 Speere, J | Pirsch, innerhalb 180 s ein Treffer, Fleisch steigt in 90 s, das erlegte Tier kehrt zurück (Nachwuchs) |
| Strategie Zelte und Erholen | Z, dann R | alle mit Zelt liegen darin und bleiben; das Schild über jedem Zelt nennt sie (Bild `zelt_namen`); bei R alle am Feuer, Kräuter unverändert |
| Nacht vor Strategie | Sammeln, dann Mitternacht | alle schlafen oder halten Wache |
| Strategie Lager abbauen, wandern, aufbauen | U, bis die Hälfte verpackt ist, bis zum Ende, Rechtsklick ins Wasser, Rechtsklick auf freien Boden 22–40 m entfernt, bis 85 % dort sind, U, bis das Lager steht | mindestens 20 Teile mit Zelt, Fackel, Holzstapel, Trockengestell, Vorratsgrube, Totem, Lagerfeuer; der Knopf ist eingedrückt; jemand baut, das Feuer geht zuletzt; alle Teile weg, Feuer unsichtbar, Vorräte unverändert, Knopf „Lager aufbauen“ mit Aufbaubild, mehr als 3 Bündel, niemand im Zelt; Wasser wird abgelehnt; Zugpunkt und Ablage wandern mit; unterwegs steht nichts wieder; Handwerker geht mit; Aufbau höchstens 6,5 m vom Ziel, danach jedes Teil im selben Abstand zum Feuer (±5 cm), Feuer sichtbar und brennt, keine Bündel, „Jeder seine Arbeit“; Knopf der laufenden Strategie sitzt tiefer und zeigt die gedrückte Kante; Bilder `umzug_abbau`, `umzug_unterwegs`, `umzug_aufgebaut`, `strategie_knoepfe`; danach steht das Lager wieder am alten Platz |
| Strategie Feiern | Zusammenhalt 0,5, F, bis 60 s, dann ein Tanz, eine Gebetsphase, dann T | mindestens 80 % am Totem_02 (höchstens Reigenradius + 1,5 m); Meldung „Feiern am Totempfahl … Zusammenhalt“; der Reigen dreht sich in 3 s um mehr als 0,3 m; Festmahl unter 60 % Energie mit Opfergabe; Müdigkeit 0,6 sinkt in 23 s um mehr als 0,05; beim Beten „Betet zum Totempfahl“; Zusammenhalt über 0,62; Handwerker feiert; nach T wieder Arbeit; Bild `feiern` |
| Geräusche | Winternacht, Sommerregen am Tag, Wahl einer Frau und des Hundes | Winter-Nachtschleife hörbar, keine Sommerschleife; Regen und Sommertag hörbar; Gewitter hat aufgenommene Donner; Auswahllaut „Frau“, dann „Hund“ |

| Messfahrt | `Messfahrt.cs`, Kategorie `Messfahrt`, nur auf Aufruf (`Explicit`) | 3 Spieltage, Sommer, „Jeder seine Arbeit“: erzeugte und verbrauchte kcal je Lebensmittel und Person, Deckung, Vorrat, schlechteste Verfassung, Tote; Ergebnis in `Captures/Tests/messfahrt.txt` ([[Ernaehrung]]) |
| Erholen | Mensch mit der Ablage am weitesten vom Feuer (Holzsammler), Verletzung 0,9, keine Kräuter, 16 m entfernt | geht bis auf 2,5 m ans Lagerfeuer, Verletzung sinkt dort |
## Letzter Lauf (14.12.2026, Wanderkarte fünfmal feiner: 1 Feld = 500 m)

- **Tests:**
  - Erdball, Wanderkarte und Zoomkette: **25 von 25 bestanden** (neu: `ErdballFlicken_GrobeFassungDerselbenKarte`; angepasst: Maßstab, Fundorte am Eisrand in km, Wegsuche auf Blöcken, Szene mit 50 Seiten und Kacheln).
  - Logik und Szene: **107 von 107 bestanden** (vor den letzten Änderungen an Bäumen und Stufen, die nur die Wanderkarte betreffen).
- **Unterwegs gefunden:**
  - Die feine Eismaske zuerst aus „grobe Eisoberfläche über feinem Gelände“ zu rechnen, durchlöcherte die Alpengletscher. Jetzt gilt die grobe Maske, nur hohe Grate bleiben frei.
  - Gargas lag auf der feinen Karte im Eis: Die Prüfung „eisfreies Land höchstens 2 Felder weiter“ meinte 5 km und rechnet jetzt in km.
  - **Bäume im Spiel leer:** `CombineMeshes` braucht im Spiel lesbare Meshes, die Baum-FBX waren es nicht. Im Editor fiel das nie auf. Der Szenenbau schaltet Read/Write ein, der Szenentest prüft es.
  - Weit weg flimmerten die hellen und dunklen Flecken. Grobe Vierecke mitteln jetzt die Stufe.
- **Play-Durchlauf:** Erdball → Wanderkarte (Ankunft am Vézère-Tal, Abstand 172) → Wald (6 902 Bäume gebaut) → 300 → 1 300 → Alpen → zurück zum Erdball über 44,94° N, 1,01° O. Bilder in [[Wanderkarte]].

## Lauf davor (14.12.2026, Lager bleibt beim Zoomen erhalten)

- **Tests:**
  - Erdball, Wanderkarte und Zoomkette: **24 von 24 bestanden**.
  - Logik und Szene: **107 von 107 bestanden**.
  - Aus der Simulation, weil `Koerper` und `ClipSpieler` geändert wurden, **5 von 5 bestanden**: Start, Sammler, Kamera, Modellstil und Tod mit Grab.
- **Play-Durchlauf:** Lager → Wanderkarte → Erdball → Wanderkarte → Lager.
  - **Vorher:** Tag 0, 0,4152 (knapp 10 Uhr), 22 Holz, 12 Menschen.
  - **Zurück im Lager:** Tag 0, 0,4175, 22 Holz, 12 Menschen. Der kleine Zeitsprung sind die 0,45 s Abblenden, in denen das Lager noch läuft.
  - **Danach** läuft es weiter (0,4302).
  - **Unterwegs:** Auf Karte und Erdball waren 2 Szenen geladen, keine Menschen des Lagers aktiv.
- **Reihenfolge:** Die Reihenfolge in `Person.Alle` ändert sich beim Wecken. Sie wird nur durchlaufen, nie nach Stelle gelesen.

## Lauf davor (14.12.2026, Zoomkette Erdball → Wanderkarte → Lager)

Erdball, Wanderkarte und Zoomkette: **23 von 23 bestanden** (neu: `ZoomketteTests` mit 3 Tests und `ErdballFlickenTests.Zoomkette_ErdballUndWanderkarte`). Weil Spielkamera und Nebel des Lagers geändert wurden, liefen auch Logik und Szene: **107 von 107 bestanden**. Die Simulation (Eingabetests im Play-Modus) lief diesmal nicht. Dazu ein Durchlauf im Play-Modus mit einem Treiber über `EditorApplication.update`: Erdball über dem Stamm → Wanderkarte → Lager → Wanderkarte → Erdball, an jeder Stufe ein Bild ([[Zoomkette]]). Dabei gefunden und behoben:
- **Lager von oben nur grau:** Bei Regenwetter endet der Nebel nach 60 Einheiten. Er rückt jetzt mit der Kamerahöhe hinaus.
- **Maßstab sprang:** Die Kamera landete auf der Wanderkarte ganz oben (650 km) statt in der Höhe, in der sie den Erdball verließ. Jetzt wird die Höhe in km umgerechnet.
- **Kamera wanderte im Test ab:** Das Randscrollen verschob die Karte, weil die Maus beim Testlauf in der Fensterecke stand. Der Treiber schaltet das Randscrollen ab; im Spiel ist es unverändert.
Der Stamm auf dem Erdball steht jetzt im Vézère-Tal; der Test prüft, dass er auf dem Startpunkt der Wanderkarte steht.

## Lauf davor (14.12.2026, Wanderkarte nach Westen und Norden, Stamm zum Größenvergleich)

Erdball und Wanderkarte: **19 von 19 bestanden** (mit dem neuen Test `Pflanzen_NachZone`). Erst waren die Pflanzen als GPU-Instanzen der Low-Poly-Modelle (URP Lit) gedacht; auf dem Erdball wirkten sie fast schwarz, weil die Kugel ihr eigenes Licht hat, darum sind es jetzt schlichte Formen im Material des Bodens. Die Wanderkarte misst jetzt 640 × 700 Felder (bis 12,5° W und 58° N), der Flicken auf dem Erdball 448 000 Vierecke. Dabei gefunden: Gargas lag nach dem neuen Raster ein Feld im Eis des Garonne-Gletschers; die Regel am Eisrand erlaubt jetzt eisfreies Land bis 2 Felder (5 km) weiter. Die Anteile Eis (28 %) und Meer (24 %) stiegen über die alten Grenzen von 20 %, weil das obere Drittel unter den Eisschilden und der Westrand im Atlantik liegt; die Grenzen sind jetzt 35 % und 30 %. Die Kamera prüft im Test, dass sie nah über Frankreich bleibt und von weit weg frei dreht.

## Lauf davor (14.12.2026, Flicken der Wanderkarte auf dem Erdball)

Erdball und Wanderkarte: **18 von 18 bestanden**, darunter die 5 neuen Flicken-Tests (`Landschaft.Tests.ErdballFlickenTests`). Voller Lauf mit 172 Tests: **165 bestanden, 6 gescheitert, 1 übersprungen** (die lange Messfahrt), in 505 s. Gescheitert sind nur die Eingabetests mit simulierter Maus und Tastatur: `Steuerung_KlickRahmenTastenRechtsklickUndLeiste`, `Kamera_MindesthoeheUndGrenze`, `Strategie_AlleZumLagerUndZurueck`, `Strategie_AlleSammelnUndEinzelbefehl`, `Einstellungen_SteinknopfOeffnetReglerFenster` und `Geraeusche_JahreszeitWetterUndAuswahl`. Einzeln wiederholt bestand nur `Kamera_MindesthoeheUndGrenze`. Das Spielfenster war wieder nur 2024 × 371 Punkte groß, die Maus blieb bei (0, 0) ([[Unklar]] U-46). Die Tests laufen in der Sammel-Testszene und berühren Erdball und Wanderkarte nicht.

## Lauf davor (14.12.2026, Wanderkarte Frankreich)

Wanderkarte: **6 von 6 bestanden** (`Landschaft.Tests.WanderkarteTests`). Weil die gemeinsame Spielkamera einen Haken für den Boden bekam (`Spielkamera.Bodenhoehe`), liefen auch Logik, Szene und Erdball neu: **113 von 113 bestanden**. Dabei gefunden und behoben: Der Gipfel des Mont Blanc ragte als Fels aus dem Eis (Gipfel 900 m über der Schneegrenze tragen jetzt Eiskappen); die Pyrenäengletscher deckten die Hügel zwischen den Tälern (größte Eisdicke je Gebirge, unterhalb der Schneegrenze dünner). Gargas liegt am Eisrand auf dem Randfeld; der Test lässt am Gletscherrand ein eisfreies Nachbarfeld gelten. Hinweis: Ist die Wanderkarte als Szene offen, startet der Testlauf manchmal nicht rechtzeitig (die Karte baut sich beim Laden); vorher eine leere Szene öffnen.

## Lauf vom 13.12.2026 (Erdball der Eiszeit)

Erdball: **7 von 7 bestanden** (`Landschaft.Tests.ErdballTests`, mit der Ebene Jungsteinzeit und 42 Fundorten). Dabei gefunden: Monte Verde und die Fell-Höhle lagen unter dem Patagonischen Eis (Nordrand jetzt an den Llanquihue-Moränen, Ostrand vor der Magellanstraße; Koordinaten der Fell-Höhle berichtigt); Küstenfundorte wie die Grotte Cosquer dürfen in einer Meereszelle neben Land liegen. Davor: Gefunden und behoben: Die Bluefish-Höhlen in Beringia lagen unter einem Gebirgsgletscher (Schneegrenze in Beringia jetzt mindestens 1 250 m: zu trocken für Eis); Gipfel wurden beim Mitteln zu flach (Höchstwert zählt jetzt zu 55 %). Ein Prüfpunkt fürs Altiplano lag am Yungas-Hang und wurde zum Salar de Uyuni verlegt. Die anderen Gruppen liefen nicht neu: der Erdball ändert keine gemeinsamen Skripte.

## Lauf davor (13.12.2026, Schalter Low-Poly/Meshy auch für Menschen und Tiere)

Logik und Szene: **106 von 106 bestanden**. Gezielt aus der Simulation: `Modellstil_SchalterWechseltBaeumeZelteMenschenUndTiere`, `Start_SystemeUndLaufzeitEffekte`, `Raubtier_GreiftAnAberNichtAmFeuer`, `Hund_BegleitetJaeger`, `Kleinkinder_BleibenBeiEinerFrau`, `Sichtfeld_NebelUndMinikarte`, `Fenster_ZeigtMenschZeltFeuerUndHund`, `Ernaehrung_KraftlosAmEndeTodUndGrab`, `Sammler_FindenWegeUndBringenVorraeteHeim`, `Strategie_LagerAbbauenWandernAufbauen`: **10 von 10 bestanden** (95 s). In der großen Welt sind 61 Figuren umschaltbar (12 Menschen, 49 Tiere). Die ganze Simulation lief nicht; die Eingabetests hängen weiter an der Fenstergröße ([[Unklar]] U-46).

## Lauf davor (13.12.2026, nach dem Schalter Low-Poly/Meshy für Bäume und Zelte)

Logik und Szene 106 von 106; gezielt Modellstil, Baumfällung, Jahreszeiten, Lagerumzug und Sammler: 5 von 5 bestanden.

## Lauf davor (13.12.2026, nach den Meshy-Zelten mit Auf- und Abbau)

Logik und Szene: **106 von 106 bestanden**. Simulation (46): **41 bestanden, 5 gescheitert**, in 484 s. Alle Zelt- und Umzugstests bestanden (`Strategie_LagerAbbauenWandernAufbauen` mit Baustufen beim Ab- und Aufbau), ebenso `Sammler_FindenWegeUndBringenVorraeteHeim` mit dem neuen Durchschlupf (höchstens 3 aufgegebene Wege). Gescheitert sind nur Eingabetests: `Steuerung_KlickRahmenTastenRechtsklickUndLeiste`, `Strategie_AlleZumLagerUndZurueck`, `Strategie_AlleSammelnUndEinzelbefehl`, `Einstellungen_SteinknopfOeffnetReglerFenster` (Regler) und `Geraeusche_JahreszeitWetterUndAuswahl`. Einzeln wiederholt bestand nur der erste. Die Diagnose zeigt die Ursache: **Das Spielfenster war nur 2082 × 329 Punkte groß**, Klicks bei y ≈ 800 lagen außerhalb, die Maus blieb bei (0, 0). Das hängt am Fensterlayout des Editors ([[Unklar]] U-46), nicht am Spiel.

## Lauf davor (13.12.2026, nach den Meshy-Frauen, Babys und 55-Jährigen)

Voller Lauf mit 139 Tests: **137 bestanden, 2 gescheitert**, in 528 s: `Kamera_MindesthoeheUndGrenze` („Taste D bewegt die Kamera nicht“, die Kamera stand still bei x 79,950) und `Geraeusche_JahreszeitWetterUndAuswahl` („Winternacht nicht zu hören“, Lautstärke 0). Diesmal scheiterten beide auch einzeln wiederholt; Unity lag dabei im Hintergrund (ohne Fensterfokus). Beide laufen über Echtzeit (gedrückte Taste, Überblendung in unskalierter Zeit) und haben mit den Figuren nichts zu tun; in früheren Läufen bestanden sie einzeln. Offen als [[Unklar]] U-46.

Lauf davor (nach Nebel ohne Zustand, Meshy-Männern und neuem Maßstab der Menschen):

Voller Lauf mit 139 Tests (Logik, Szene, Simulation): **136 bestanden, 3 gescheitert**, in 288 s. Die drei sind wieder die Eingabetests mit simulierter Maus und Tastatur (`Steuerung_KlickRahmenTastenRechtsklickUndLeiste`: der Klick traf `Frau_02`, wählte aber niemanden, das Spielfenster meldete nur 1626 × 329 Punkte; `Strategie_AlleZumLagerUndZurueck`, `Strategie_AlleSammelnUndEinzelbefehl`). Einzeln wiederholt bestanden alle drei. Im Lauf davor scheiterten auf dieselbe Weise `Kamera_MindesthoeheUndGrenze` und `Geraeusche_JahreszeitWetterUndAuswahl`, einzeln ebenfalls bestanden. Diese Tests hängen an Fensterfokus und Fenstergröße ([[Unklar]] U-46).

Lauf davor (nach Lager abbauen/aufbauen und den 3D-Knöpfen):

Voller Lauf mit 138 Tests (Logik, Szene, Simulation): **138 bestanden**, in 231 s. Der Umzugstest fand beim ersten Durchgang einen Fehler: Arbeiteten zwei Leute an Feuerteilen, stellte der zweite das Feuer nach dem Abbau wieder auf (seither `Lagerumzug.Offen()`).

Lauf davor (nach der Strategie Feiern): 121 von 121 bestanden, in 198 s. Auch die drei Eingabetests, die im Lauf davor an der simulierten Maus und Tastatur scheiterten (`Steuerung_KlickRahmenTastenRechtsklickUndLeiste`, `Strategie_AlleZumLagerUndZurueck`, `Strategie_AlleSammelnUndEinzelbefehl`), bestanden diesmal. Sie hängen davon ab, ob Unity im Vordergrund ist; schlägt einer fehl, zuerst einzeln wiederholen.

## Bildprüfung

Die Tests rendern mit der Spielkamera in eine Textur (`TestHilfen.Rendere`) und werten die Pixel aus: mittlere Helligkeit, Streuung, Farbvielfalt (Farben auf 4 Bit je Kanal) und Anteile bestimmter Farben (Feuerschein: rot über 170, grün über 90, wenig blau; Schnee: hell und ungesättigt). Gesamthelligkeit taugt im Winter nicht als Schneemaß, weil die Wintersonne tiefer steht und das Bild dunkler macht. Bildschirmfotos samt Oberfläche nimmt `ScreenCapture` auf. Alle Bilder landen im Modellprojekt unter `Captures/Tests/`, eine Auswahl hier:

![Tag abseits des Lagers](../Tests/darstellung_tag.jpg)
![Lager bei Nacht: Feuer und Fackelring](../Tests/darstellung_lager_nacht.jpg)
![Sommer und Winter aus derselben Kamera](../Tests/jahreszeit_sommer.jpg)
![Winter](../Tests/jahreszeit_winter.jpg)
![Regen mit Blick nach Westen, Minikarte gedreht](../Tests/wetter_regenbogen.jpg)
![Auswahlfenster des Lagerfeuers mit Holzlage](../Tests/fenster_feuer.jpg)

Die Kamera rechnet in Kamerapixeln (`Camera.pixelWidth`), nicht in `Screen.width`: Ohne Fensterfokus meldet `Screen` im Editor die Größe in Punkten, auf Retina-Bildschirmen also die halbe Pixelzahl.

## Was die Tests gefunden haben (13.12.2026)

| Fehler | Ursache | Behoben in |
|---|---|---|
| Pflücken warf Fehlermeldungen, Beerenvorrat nicht am Modell | Strauchmodelle ohne Read/Write; bei zwei Beeren-Teilnetzen (Frühling) Kopie der Kopie, Abschalten stellte die Kopie statt des Originals her | `Vorkommen.cs` (eine Kopie je Mesh, aus dem Original gelesen), `Editor/LesbareModelle.cs` (Import mit Read/Write) |
| Holzstapel wuchs nach dem Laden der Szene nicht mehr („Missing Script“) | Klasse `Holzstapel` stand in `Faellung.cs`; Unity speichert Komponenten nur aus gleichnamigen Dateien | eigene Datei `Holzstapel.cs`; Logiktest prüft alle Komponenten |
| eingeteilte Nachtwache schlief die Nacht durch | wer bei Einbruch der Nacht stand oder ging, ging immer schlafen | `Sammler.cs`: Wache geht ans Feuer, auch aus dem Schlaf; stand sie außerhalb von 3,5 m, sucht sie alle 3 s einen neuen Platz |
| Holzsammler hielt nachts am Holzstapel Wache, 5,5 m vom Feuer, ungeschützt | der Wachplatz hing am eigenen Ablageplatz (`Sammler.Lager`) | `Sammler.Feuerplatz`: Wachen stehen immer am Lagerfeuer |
| Sammler fanden in der großen Welt keinen Weg (14 von 56 Suchen gescheitert) | ein Ring aus vier Beerensträuchern bei (−7; −4,8): die Pflückerin ging hinein, die Suche fand aus der Tasche nicht heraus | `Wegsuche.cs`: Durchschlupf bis 2 m um Start und Ziel; Fehlschläge stehen jetzt in der Testmeldung |
| „Wolfsgeheul klingt nicht“ | ohne Fensterfokus schalten die Tests den angehaltenen Editor bildweise weiter; Unity hält dann alle AudioSources an, `isPlaying` meldet false | `Tierrufe.Klingt` rechnet nach Spielzeit und Cliplänge; `Start` lädt alle Rufe vor (`LoadAudioData`) |
| Einstellungstest: Klick öffnet das Fenster nicht | ohne Fokus kannte der Ersatzklick (`Eingabe.OhneFokusKlick`) den Einstellungsknopf nicht | Ersatzklick schaltet das Einstellungsfenster um; kommt ein echter Klick nicht an (Maus steht woanders), öffnet der Test direkt und schreibt eine Warnung |
| Holzsammler brachte Beeren zum Holzstapel | sein Ablageplatz (`Sammler.Lager`) war fest, ein Aufgabenwechsel änderte ihn nicht | abgeladen wird jetzt am Speicher des Hauptertrags (`Sammler.Abladeort`) |
| Gewählte Objekte und Menschen ohne sichtbaren Ring | Ringnetz zeigte nach unten (Umlaufsinn), beim Zelt lag der Ring zudem unter der Plane | Umlaufsinn gedreht; Objekte bekommen einen Ring außen um den Umriss, dem Gelände angeschmiegt; Test prüft Normale und Größe |
| Hund blieb im Lager an Zelten hängen, statt den Wolf zu stellen | er lenkte nur örtlich aus | `Hund.cs`: A*-Weg der `Wegsuche` |
| nur 2 Schilfhalme statt 34 | `Ufer()` liefert Punkte knapp über dem Wasser, `Setze(…, pruefen)` verwarf alles unter Wasser + 0,25 | `SammeltestSzene.cs`: Uferhöhe wird übergeben |
| Wache ging nachts noch zum Strauch und kam spät oder gar nicht ans Feuer | ein Gang ohne Befehl lief auf dem Hinweg zu Ende, auch nach Einbruch der Nacht | `Sammler.cs`: nachts bricht der Hinweg ohne Befehl ab, Wachen gehen ans Feuer, die anderen schlafen |
| streifendes Kind (Kind_W) kam nicht ins Lager | es nutzt die Tierlogik `Streuner` und galt als Wildtier, der Fackelring sperrte es aus | `Streuner.Wild` schließt Menschen aus |
| Feuerfenster im Editor ohne Feuer | `FeuerVon` brauchte `Wirtschaft.Aktiv`, das erst im Spiel gesetzt wird | `Auswahl.Ziel.FeuerVon`: nächstes Feuer im Umkreis von 1,5 m |
| Klick auf eine Porträtkachel tat nichts | die Kachel war ein uGUI-Button, der Leinwand fehlen `GraphicRaycaster` und `EventSystem` | `Auswahl.KachelBei()`/`NachVorn()` prüfen den Klick selbst (gefunden beim Abgleich Wiki ↔ Code) |
| Schwerverletzter Holzsammler erholte sich am Holzstapel, außerhalb der schnellen Heilung | `Erholen()` lief zum eigenen Ablageplatz | `Sammler.Erholen()` geht zum `Feuerplatz` |
| schwer verletzte Wache pendelte zwischen Erholen und Wache und verbrauchte bei jedem Wechsel ein Kraut | `Update()` holte sie immer wieder ins Erholen, nachts schickte `Los()` sie zurück zur Wache | Wachen bleiben am Feuer und heilen dort |
| Holzsammler wartete ohne Faustkeil, obwohl Totholz-Sammeln keinen braucht | bei behaltener Aufgabe wurden nur die Ziele ersetzt, Ertrag und Werkzeug aus dem Szenenbau blieben | `WaehleSelbst()` übernimmt die ganze Aufgabe |
| Zeltfenster nannte Kinder ohne Sammler nicht, „x/4“ zu klein | gezählt wurden nur `Sammler.Zelt` | `Befehle.Bewohner()` zählt auch `Begleiter.Zelt` |
| Einbaum-Hindernis zu groß (0,45 statt 0,4 · Breite) | das Modell liegt unter `Lager/`, die Sonderregel stand im Fall `Wasser` | Regel vor der Gruppenabfrage |
| Hund stellte einen Wolf, der Wolf blieb stehen | der Wolf wich dem Hund nur während Jagd und Angriff; stand er ruhig, weil der nächste Mensch am Feuer saß (öfter, seit die Kinder dort spielen), ließ ihn der Hund kalt | `Streuner.Reagiere()`: auch ohne Alarm Rückzug vor dem Hund |
| Absturz der Statusleiste („Index außerhalb“), wenn die Maus über einem Banner-Chip stand und sich ein Vorrat änderte | `Aktualisiere()` schrieb den Hinweis immer als Posten der Leiste, auch für die Banner-Nummern ab 1000 | `Spielstatus.Aktualisiere()` unterscheidet Banner, Einstellungsknopf und Posten |
| Holzrahmen des Auswahlfensters fehlte | das Rahmenbild war als „Multiple“ importiert, dann liefert Unity kein einzelnes Sprite | `AuswahlBauer.HolzrahmenSprite()` stellt den Import auf „Single“ |
| Gewittertest zählte einen noch leuchtenden Sturmblitz | gewartet wurde auf „Strahl sichtbar“ statt auf einen neuen Strahl | Test wartet auf `Sichtbare` + 1 |
| Komponente `Schriftfest` stand in `Gestaltung.cs` | ohne gleichnamige Datei findet Unity sie in gespeicherten Szenen nicht (Test `Komponenten_LiegenInGleichnamigenDateien`) | eigene Datei `Schriftfest.cs` |
| „Feuerstein suchen“ ragte aus dem Auswahlfeld | Feldbreite und Zeilenhöhe fest (186, 24), seit der einen Schriftgröße zu klein | `StrategieLeiste.FeldAnpassen()` |
| Auswahllaut „Feuer“ für Feuerstein, „Fels“ für den Steinkreis | Namensanfänge in falscher Reihenfolge geprüft | `Geraeusche.KlangFuerDing()`: heilige Orte, dann Steine, dann Feuer |
| Sammeltest wählte beim zweiten G nicht die nächste Sache | kein Spielfehler: das Feld war nach 6 s zu, G öffnet es dann nur wieder | Test öffnet das Feld zuerst |
| Git-Sync kopierte keine Shader und Bilder | Dateifilter nur `.fbx`, `.farben.json`, `.cs` | `LandschaftGitSync` und `sync-landschaft.sh` kopieren auch `.shader` und `.png` |
