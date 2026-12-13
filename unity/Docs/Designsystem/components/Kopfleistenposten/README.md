# Kopfleistenposten

Ein Vorrat in der Kopfleiste: gemalte Kachel, Bestand fett, Obergrenze gedämpft, Bilanz grün oder rot.

- Grund `leistengrund`, Rand `steinrand`, Radius `radius-l`; Abstand zwischen Posten mindestens `abstand-l`, übriger Platz der Bildbreite geht in die Abstände.
- Bestand `schrift-fett` in `text`, Obergrenze `schrift` in `text-gedaempft`, Bilanz `plus`/`minus`; nach einem Zugang pulsiert die Bilanz (`puls`).
- Leerer Vorrat: Bestand in `warnung`, pulsierend.
- Unity: `SpielstatusBauer`, `Spielstatus.Einpassen()`.
