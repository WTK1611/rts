#!/usr/bin/env python3
"""Spielgeräusche aufbereiten: ElevenLabs-Fassungen (Tools/Geraeusche/elevenlabs/<Name>_<n>.mp3) → Assets/Landschaft/Audio.

Liste und Gruppen: Tools/Geraeusche/liste.json (Name, Gruppe, Vorgabe, Dauer, loop).
- Schleifen (Umgebung, Wetter): die gleichmäßigste Fassung (kleinste Streuung des Pegels in 0,5-s-Blöcken, keine Stille)
  wird ausgewählt, auf den Zielpegel gebracht und unverändert als nahtlose Schleife geschrieben → <Gruppe>/<Name>.ogg
- Einzelklänge (Auswahl, Donner): jede Fassung bleibt (Abwechslung beim Abspielen), Stille vorn/hinten wird
  abgeschnitten, kurze Ein-/Ausblendung, Zielpegel → <Gruppe>/<Name>_<n>.ogg
Zielpegel (RMS in dBFS über die lauten Blöcke, ungefähr LUFS): Umgebung −28, Wetter −24, Auswahl −20, Donner −16;
Spitzen höchstens −1 dBFS. Ausgabe Ogg Vorbis (ffmpeg, eingebauter Encoder), 44,1 kHz.
Bericht: Tools/Geraeusche/auswahl.json (gewählte Fassungen, Pegel).

Aufruf: python3 unity/Tools/geraeusche.py [Namensanfang …]   (ohne Angabe alle; z. B. „Ruf_“ nur die Tierrufe)
"""
import json, os, subprocess, sys
import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
QUELLE = os.path.join(HIER, "Geraeusche", "elevenlabs")
LISTE = os.path.join(HIER, "Geraeusche", "liste.json")
ZIEL = os.path.join(HIER, "..", "Assets", "Landschaft", "Audio")
FFMPEG = "/Users/tobias/homebrew/bin/ffmpeg" if os.path.exists("/Users/tobias/homebrew/bin/ffmpeg") else "ffmpeg"
RATE = 44100
PEGEL = {"Umgebung": -28.0, "Wetter": -24.0, "Auswahl": -20.0, "Donner": -16.0, "Tiere": -18.0}
SPITZE = 10 ** (-1.0 / 20)


def lade(pfad):
    roh = subprocess.run([FFMPEG, "-v", "error", "-i", pfad, "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(roh, dtype=np.float32).reshape(-1, 2).copy()


def schreibe(pfad, a):
    os.makedirs(os.path.dirname(pfad), exist_ok=True)
    subprocess.run([FFMPEG, "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i", "-",
                    "-c:a", "vorbis", "-strict", "-2", "-q:a", "4", pfad], input=a.astype(np.float32).tobytes(), check=True)


def bloecke(a, sek=0.1):
    n = max(1, int(RATE * sek)); m = len(a) // n
    if m == 0: return np.array([np.sqrt(np.mean(a ** 2)) + 1e-9])
    return np.sqrt(np.mean(a[:m * n].reshape(m, n, 2) ** 2, axis=(1, 2))) + 1e-9


def pegel(a):
    """RMS in dBFS über die Blöcke, die nicht fast still sind (−60 dB-Schwelle)."""
    b = bloecke(a); laut = b[b > 10 ** (-60 / 20)]
    if len(laut) == 0: return -120.0
    return float(20 * np.log10(np.sqrt(np.mean(laut ** 2))))


def gleichmass(a):
    """Für Schleifen: Streuung des Pegels (dB) in 0,5-s-Blöcken + Strafe für stille Blöcke; kleiner = besser."""
    db = 20 * np.log10(bloecke(a, 0.5))
    still = np.mean(db < db.max() - 30)
    return float(np.std(db) + 20 * still)


def zuschneiden(a, schwelle_db=-50.0):
    b = bloecke(a, 0.01); laut = np.where(20 * np.log10(b) > schwelle_db)[0]
    if len(laut) == 0: return a
    n = int(RATE * 0.01); anf = max(0, laut[0] * n - 2 * n); ende = min(len(a), (laut[-1] + 1) * n + 4 * n)
    a = a[anf:ende].copy()
    ein, aus = min(len(a), int(RATE * 0.005)), min(len(a), int(RATE * 0.03))
    a[:ein] *= np.linspace(0, 1, ein)[:, None]; a[len(a) - aus:] *= np.linspace(1, 0, aus)[:, None]
    return a


def anpassen(a, ziel_db):
    for _ in range(3):   # nachmessen: durch die Verstärkung rutschen leise Blöcke über die −60-dB-Schwelle der Messung
        g = 10 ** ((ziel_db - pegel(a)) / 20); a = a * g
    s = np.max(np.abs(a))
    if s > SPITZE: a = a * (SPITZE / s)
    return a


def main():
    liste = json.load(open(LISTE))["klaenge"]
    bericht = []
    nur = sys.argv[1:]
    for k in liste:
        name, gruppe, schleife = k["name"], k["gruppe"], k["loop"]
        if nur and not any(name.startswith(x) for x in nur): continue
        fassungen = sorted(f for f in os.listdir(QUELLE) if f.rsplit("_", 1)[0] == name and f.endswith(".mp3"))
        if not fassungen: print("FEHLT", name); continue
        ziel_db = PEGEL[gruppe]
        if schleife:
            werte = [(gleichmass(lade(os.path.join(QUELLE, f))), f) for f in fassungen]
            werte.sort(); wahl = werte[0][1]
            a = anpassen(lade(os.path.join(QUELLE, wahl)), ziel_db)
            schreibe(os.path.join(ZIEL, gruppe, name + ".ogg"), a)
            bericht.append({"name": name, "gruppe": gruppe, "gewaehlt": wahl, "gleichmass": [round(w, 2) for w, _ in werte],
                            "pegel": round(pegel(a), 1), "sekunden": round(len(a) / RATE, 2)})
        else:
            for i, f in enumerate(fassungen, 1):
                a = anpassen(zuschneiden(lade(os.path.join(QUELLE, f))), ziel_db)
                schreibe(os.path.join(ZIEL, gruppe, f"{name}_{i}.ogg"), a)
                bericht.append({"name": f"{name}_{i}", "gruppe": gruppe, "quelle": f, "pegel": round(pegel(a), 1), "sekunden": round(len(a) / RATE, 2)})
        print(name, "ok")
    pfad = os.path.join(HIER, "Geraeusche", "auswahl.json")
    if nur and os.path.exists(pfad):   # Teilauf: den Bericht der übrigen Klänge behalten
        alt = [b for b in json.load(open(pfad)) if not any(b["name"].startswith(x) for x in nur)]
        bericht = alt + bericht
    json.dump(bericht, open(pfad, "w"), ensure_ascii=False, indent=1)
    print(len(bericht), "Dateien")


if __name__ == "__main__":
    sys.exit(main())
