#!/usr/bin/env python3
"""Symbole der Statusleiste (Stamm, Lebensmittel, Rohstoffe, Hergestelltes) und des Einstellungsknopfs oben rechts aus den ElevenLabs-Bildern in
Tools/Status/elevenlabs/<Schluessel>.jpg (gpt-image, 1:1, Höhlenmalerei in Ocker auf dunklem Stein, derselbe Stil wie die
Strategieknöpfe): Motiv an der gemalten Ockerfarbe messen und so quadratisch zuschneiden, dass seine längste Seite bei allen 78 % der Kachel füllt (gleich große Symbole), abgerundete Kachel mit Steinrand, 96 px mit Alpha nach
Assets/Landschaft/UI/Status/<Schluessel>.png. SpielstatusBauer nimmt sie vor den gerenderten Modellbildern, die
Sammelauswahl der Strategieleiste ebenso. Gewählt aus je 3–4 Fassungen (Flow „Stämme – Strategie-Icons“, Knoten „Icon …“).
Aufruf ohne Argumente; braucht Pillow und numpy."""
import os, sys, glob, numpy as np
from PIL import Image, ImageDraw, ImageFilter
hier = os.path.dirname(os.path.abspath(__file__))
quelle = os.path.join(hier, "Status", "elevenlabs")
ziel = os.path.join(hier, "..", "Assets", "Landschaft", "UI", "Status")
N, FUELLE = 96, 0.78        # Kantenlänge; längste Motivseite = 78 % der Kachel, bei allen gleich
os.makedirs(ziel, exist_ok=True)
for datei in sorted(glob.glob(os.path.join(quelle, "*.jpg"))):
    name = os.path.splitext(os.path.basename(datei))[0]
    im = Image.open(datei).convert("RGB"); a = np.asarray(im).astype(np.float32); h, w, _ = a.shape
    grund = np.median(a.reshape(-1, 3), axis=0)
    # Motiv = gemalte Farbe (Ocker, Kreide, Rötel: hell und gesättigt), nicht der Stein; so füllt jedes Motiv gleich viel der Kachel
    hsv = np.asarray(im.convert("HSV")).astype(np.float32) / 255
    farbe = (hsv[..., 2] > 0.45) & (hsv[..., 1] > 0.25)
    farbe = np.asarray(Image.fromarray((farbe * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))) > 0
    ys, xs = np.nonzero(farbe)
    x0, x1 = np.percentile(xs, [0.5, 99.5]); y0, y1 = np.percentile(ys, [0.5, 99.5])   # einzelne Farbspritzer zählen nicht
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; seite = int(max(x1 - x0, y1 - y0) / FUELLE)
    maske = np.abs(a - grund).sum(axis=2) > 90   # fürs Auffüllen über den Bildrand: alles, was nicht leerer Stein ist
    # reicht das Quadrat über den Bildrand, wird leerer Stein gespiegelt ergänzt (Motivteile vorher durch Grundfarbe ersetzt)
    weit = np.asarray(Image.fromarray((maske * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(41))) > 0
    leer = np.asarray(im).copy(); leer[weit] = grund.astype(np.uint8)
    pad = seite; gross = np.pad(leer, ((pad, pad), (pad, pad), (0, 0)), mode="reflect"); gross[pad:pad + h, pad:pad + w] = np.asarray(im)
    l = int(cx - seite / 2) + pad; t = int(cy - seite / 2) + pad
    S = N * 4; q = Image.fromarray(gross[t:t + seite, l:l + seite]).resize((S, S), Image.LANCZOS)
    r = int(S * 0.16)
    alpha = Image.new("L", (S, S), 0); ImageDraw.Draw(alpha).rounded_rectangle([2, 2, S - 3, S - 3], r, fill=255)
    rand = Image.new("RGBA", (S, S), (0, 0, 0, 0)); ImageDraw.Draw(rand).rounded_rectangle([4, 4, S - 5, S - 5], r, outline=(0x6b, 0x58, 0x44, 255), width=12)
    kachel = q.convert("RGBA"); kachel.putalpha(alpha); kachel = Image.alpha_composite(kachel, rand)
    kachel.resize((N, N), Image.LANCZOS).save(os.path.join(ziel, name + ".png"))
    print(f"{name}: Motiv {x1 - x0:.0f}×{y1 - y0:.0f}, Ausschnitt {seite}")
