# Stämme – Jäger und Sammler – Wiki

![Spiel-Icon](../../../public/icon.png)

Dieses Wiki beschreibt die Unity-3D-Version von „Stämme – Jäger und Sammler“, so wie sie **heute im Code steht**: die Objekte, die Verhalten und die Regeln. Es ist keine Wunschliste. Zahlen (Sekunden, Meter, Mengen) stammen direkt aus den Skripten; bei jeder Regel steht, wo sie im Code liegt (Datei, ggf. Feldname), wann sie ausgelöst wird und was im Spiel daraus folgt.

Das Spiel liegt im Repo `/Volumes/dock/code/rts` unter `unity/`: ein Unity-Projekt (URP) mit Low-Poly-Modellen aus Blender-Skripten. Das Editor-Skript `unity/Assets/Landschaft/Editor/SammeltestSzene.cs` baut die **Sammel-Testszene**: eine Insel mit Lager, 12 benannten Menschen und 87 Tieren, Wirtschaft mit Rezepten, Tag und Nacht, Jahreszeiten, Wetter, Statusleiste mit Füllbalken, Stammesbanner und Minikarte. Daneben gibt es die **Schauszene** mit allen Modellen in Reihen.

## Seiten

- [[Welt]] – Insel mit Buchten und Landzungen, Gelände, See, Fluss, Meer, Strand, Himmel, Wolken, Bodenplatten, große Welt (4×)
- [[Objekte]] – alle Modellfamilien: Bäume, Pflanzen, Totholz, Steine, Wasser, Lager und Bauten, Gegenstände, Heilige Orte, Bodenplatten, mit Jahreszeiten-Varianten
- [[Menschen]] – Altersklassen, Clips, Steckteile, Namen und Namensschilder, Rollen in der Testszene, Nacht und Schlaf, Werkzeugbedarf, Verschleiß
- [[Tiere]] – alle Tiere mit Clips, Lebensraum, Herden, Leittier, Beute und Raubtier, Feuerschutz, Wasser- und Flugtiere
- [[Wirtschaft]] – Ressourcen-Schlüssel, Quellen, Verbrauch je Tag, Speisefolge, Feuerholz, Rezepte, Handwerker, Hunger und Durst, Obergrenzen
- [[Technologie]] – Technologiebaum, Forschungsziele, Rezepte und Jagdarten (Vorschlag)
- [[Unklar]] – alle offenen Fragen an einer Stelle, mit Empfehlung und Feld für die Entscheidung
- [[Bilder]] – alle erzeugten Bilder: ElevenLabs-Vorlagen (auch nicht gewählte), Meshy-Ausschnitte und -Texturen, Modellbilder, Bildschirmfotos
- [[Statusleiste]] – Posten mit Symbol, Füllbalken und Obergrenze, Mouse-over-Hinweise, Warnungen, Stammesbanner mit Uhr, Jahreszeit und Wetter
- [[Wetter-und-Zeit]] – Tagesverlauf, Mondphasen, Jahreszeiten, Wetterarten, Wind, Regenbogen, Feuer (Regeln)
- [[Effekte]] – alle sichtbaren Effekte: Sonne und Mond, Himmelsfarben, Nebel, Wolken, Regen, Schnee, Blitze, Wind, Feuer, Regenbogen, Wasser und Eis, Jahreszeitenwechsel, Tiefenschärfe, Bloom, Schatten
- [[Steuerung]] – Flugkamera, Spielkamera und Minikarte
- [[Werkzeuge]] – Blender-Skripte, `vier_seiten.py`, `blender_run.py`, Sync ins Unity-Projekt, Menü „Landschaft → …“

## Kurzbeschreibung des Spiels

Steinzeit. Ein Stamm („Stamm der Mammuts“) aus Jägerinnen und Sammlern lebt an einem Lagerfeuer auf einer Insel und muss Nahrung, Wasser und Brennholz heranschaffen, bevor Hunger, Durst oder die Nacht ohne Feuer kommen.

- Die Menschen haben Namen und Startrollen, wählen aber selbst, was der Stamm am dringendsten braucht: sie laufen von selbst zu Beerenfeldern, Pilzen, Laubbäumen, Felsen, Fluss, See, Wald und Jagdplätzen und bringen ihre Ausbeute zum Lager; ein Handwerker stellt Klingen, Faustkeile, Speere, Körbe und Zelte her; abends halten Erwachsene Wache am Feuer, nachts bleiben zwei Wachen auf, die anderen schlafen im Zelt oder am Feuer ([[Menschen]], [[Wirtschaft]]).
- Tiere streifen in Herden, fliehen vor Menschen, Wölfe jagen bis an den Rand des Feuerscheins ([[Tiere]]).
- Ein Tag dauert 480 s, eine Jahreszeit 240 s; das Wetter wechselt zwischen Klar, Wolkig, Regen, Wind und Sturm, im Winter fällt Schnee und der See friert zu ([[Wetter-und-Zeit]], [[Effekte]]).
- Der Spieler bewegt die Kamera, liest die Statusleiste oben (Bestand/Obergrenze mit Füllbalken je Posten), das Stammesbanner unten mittig (Menschen, Jahreszeit, Uhr, Wetter, Tagesfortschritt) und die Minikarte unten rechts mit Nebel des Unbekannten ([[Statusleiste]], [[Steuerung]]). Mit der linken Maustaste wählt er Menschen aus, mit der rechten gibt er Befehle (hingehen, Aufgabe am angeklickten Objekt) ([[Steuerung]]).

## Wie dieses Wiki gepflegt wird

- **Quellen sind ausschließlich** `unity/Docs/Modelle/README.md` (Modelle, Schauszene, Sammel-Testszene, Laufzeitskripte), die Laufzeitskripte in `unity/Assets/Landschaft/Scripts/*.cs` und die Editor-Skripte in `unity/Assets/Landschaft/Editor/*.cs` (`SammeltestSzene.cs`, `SpielstatusBauer.cs`, `MinikarteBauer.cs`, `SymbolBilder.cs`, `LandschaftSzene.cs`, `LandschaftGitSync.cs`). Was dort nicht steht, steht auch nicht im Wiki. Regeln des alten Webspiels gehören nicht hierher; wo etwas aus ihm übernommen wurde (Namenspools, Obergrenzen je Person, gemalte Symbole), wird nur die Übernahme genannt.
- **Bei jeder Änderung am Code** wird die betroffene Wiki-Seite nachgezogen: neue Zahl → Zahl hier ändern; neues Verhalten → Zustandsfolge hier ergänzen; neues Modell → Zeile in [[Objekte]], [[Menschen]] oder [[Tiere]]. Faustregel: Wer ein `public`-Feld, einen Standardwert in einem Konstruktor, eine Rezeptzeile in `Rezepte.Alle`, eine Grenze in `SpielstatusBauer.Grenzen` oder eine Posten-Zeile in `SpielstatusBauer.Zeilen` ändert, ändert dieselbe Zahl im Wiki.
- Jede Regel wird in einem Satz erklärt: **was** passiert, **wann** es ausgelöst wird, **welche Werte** es steuern, **wo** es im Code steht (Datei, Feldname) und **was die Folge** im Spiel ist. Verhalten (Sammler, Handwerker, Tiere, Wetter) wird als Zustandsfolge beschrieben.
- Bilder werden nur verlinkt, nicht kopiert: Renderings aus `unity/Docs/Modelle/*.png`, Konzeptbilder aus `unity/Docs/Elemente/**/*.png` (Stilvorlagen, keine Spielgrafik), das Spiel-Icon aus `public/icon.png`. Dasselbe App-Bild ist Favicon (`public/favicon.ico` mit 16, 32 und 48 px, dazu `pwa-192x192.png` und `apple-touch-icon-180x180.png` fürs Handy); `wiki-bauen.py` kopiert alle vier in den Wiki-Ordner.
- Widersprüche zwischen Doku und Code werden nicht stillschweigend aufgelöst, sondern auf der betroffenen Seite unter „Unklar“ notiert; maßgeblich ist der Code.
