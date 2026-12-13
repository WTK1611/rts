#!/usr/bin/env python3
"""Rand der Minikarte aus dem ElevenLabs-Bild Tools/Minikarte/kompassring-elevenlabs.jpg (Holzring mit Lederschnur auf
Schwarz): Mitte und Innen-/Außenradius des Rings suchen, das Band polar auf die Maße der Minikarte umlegen (Karte 210 px,
Rand 14 px, also innen 210/238 des Außenradius) und als 512-px-PNG mit Alpha nach
Assets/Landschaft/UI/Minikarte/Kompassring.png schreiben. Braucht Pillow und numpy."""
import os, numpy as np
from PIL import Image
hier = os.path.dirname(os.path.abspath(__file__))
quelle = os.path.join(hier, "Minikarte", "kompassring-elevenlabs.jpg")
ziel = os.path.join(hier, "..", "Assets", "Landschaft", "UI", "Minikarte", "Kompassring.png")
N, INNEN = 512, 210 / 238
a = np.asarray(Image.open(quelle).convert("RGB")).astype(np.float32); h, w, _ = a.shape
hell = a.max(axis=2) > 45
ys, xs = np.nonzero(hell); cx, cy = (xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2
r = np.hypot(xs - cx, ys - cy)
ro, ri = np.percentile(r, 99.7), np.percentile(r, 0.3)          # Außen- und Innenkante des Bands
print(f"Mitte {cx:.0f},{cy:.0f}  innen {ri:.0f}  außen {ro:.0f}  Band {ro - ri:.0f} px")
S = N * 2                                                          # doppelt rechnen, dann verkleinern
yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
dx, dy = (xx + 0.5) / S * 2 - 1, (yy + 0.5) / S * 2 - 1
rn = np.hypot(dx, dy); phi = np.arctan2(dy, dx)
t = np.clip((rn - INNEN) / (1 - INNEN), 0, 1)                     # 0 innen … 1 außen
rq = ri + t * (ro - ri)
sx = np.clip(np.round(cx + rq * np.cos(phi)).astype(int), 0, w - 1); sy = np.clip(np.round(cy + rq * np.sin(phi)).astype(int), 0, h - 1)
rgb = a[sy, sx]
px = 2.0 / S                                                       # weiche Kante, gut ein Pixel
alpha = np.clip((rn - INNEN) / px + 0.5, 0, 1) * np.clip((1 - rn) / px + 0.5, 0, 1)
bild = np.dstack([rgb, alpha * 255]).astype(np.uint8)
Image.fromarray(bild, "RGBA").resize((N, N), Image.LANCZOS).save(ziel)
print("geschrieben", os.path.normpath(ziel))
