#!/usr/bin/env python3
"""Knopfbilder der Stammesstrategien aus den ElevenLabs-Bildern (gpt-image, 1280x720, Höhlenmalerei auf dunklem Stein)
in Tools/Strategien/elevenlabs/*.jpg: Motiv suchen, quadratisch zuschneiden (leerer Stein wird gespiegelt ergänzt),
abgerundete Kachel mit Steinrand, 128 px mit Alpha nach Assets/Landschaft/UI/Strategien/.
Aufruf ohne Argumente; braucht Pillow und numpy. Die SVG-Entwürfe (strategie-bilder.py) bleiben als Ersatz."""
import os, sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
hier = os.path.dirname(os.path.abspath(__file__))
quelle = sys.argv[1] if len(sys.argv) > 1 else os.path.join(hier, "Strategien", "elevenlabs")
ziel = sys.argv[2] if len(sys.argv) > 2 else os.path.join(hier, "..", "Assets", "Landschaft", "UI", "Strategien")
N = 128
for name in ["Lager","Verteidigen","Sammeln","Jagen","Erholen","Zelte","Feiern","Selbst"]:
    im = Image.open(f"{quelle}/{name}.jpg").convert("RGB"); a = np.asarray(im).astype(np.float32)
    h, w, _ = a.shape
    grund = np.median(a.reshape(-1,3), axis=0)
    diff = np.abs(a - grund).sum(axis=2)
    maske = diff > 90
    maske = np.asarray(Image.fromarray((maske*255).astype(np.uint8)).filter(ImageFilter.MinFilter(5))) > 0   # Körnung weg
    ys, xs = np.nonzero(maske)
    x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
    cx, cy = (x0+x1)/2, (y0+y1)/2
    seite = int(max(x1-x0, y1-y0) * 1.15)          # Rand rundum
    # Hintergrund gespiegelt erweitern, damit ein Quadrat größer als 720 geht
    pad = max(0, seite)
    # gespiegelt wird nur der leere Stein: Motivteile (großzügig erweitert) durch die Grundfarbe ersetzen
    weit = np.asarray(Image.fromarray((maske*255).astype(np.uint8)).filter(ImageFilter.MaxFilter(41))) > 0
    leer = np.asarray(im).copy(); leer[weit] = grund.astype(np.uint8)
    gross = np.pad(leer, ((pad,pad),(pad,pad),(0,0)), mode="reflect")
    gross[pad:pad+h, pad:pad+w] = np.asarray(im)
    l = int(cx - seite/2) + pad; t = int(cy - seite/2) + pad
    q = Image.fromarray(gross[t:t+seite, l:l+seite]).resize((N*4, N*4), Image.LANCZOS)
    # abgerundete Kachel mit Steinrand, wie die SVG-Fassung
    S = N*4; r = int(S*0.16)
    alpha = Image.new("L", (S,S), 0); ImageDraw.Draw(alpha).rounded_rectangle([2,2,S-3,S-3], r, fill=255)
    rand = Image.new("RGBA", (S,S), (0,0,0,0)); ImageDraw.Draw(rand).rounded_rectangle([4,4,S-5,S-5], r, outline=(0x6b,0x58,0x44,255), width=10)
    kachel = q.convert("RGBA"); kachel.putalpha(alpha); kachel = Image.alpha_composite(kachel, rand)
    kachel.resize((N,N), Image.LANCZOS).save(f"{ziel}/{name}.png")
    print(name, x1-x0, y1-y0, seite)
