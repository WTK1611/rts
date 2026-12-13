#!/usr/bin/env python3
"""Rahmen des Auswahlfensters aus dem ElevenLabs-Bild Tools/Auswahl/rahmen-elevenlabs.jpg (vier gebundene Äste mit
Feuersteinspitzen an den Ecken, auf Schwarz): Rahmen ausschneiden, schwarzes Innen und Außen durchsichtig machen
(Flutfüllung von Rand und Mitte), auf 256 px verkleinern und als Assets/Landschaft/UI/Auswahl/Rahmen.png schreiben.
Gibt die 9-Slice-Ränder aus (Ecken mit Bindung und Spitze); AuswahlBauer setzt sie als Sprite-Rand. Braucht Pillow, numpy."""
import os, numpy as np
from PIL import Image, ImageDraw
hier = os.path.dirname(os.path.abspath(__file__))
quelle = os.path.join(hier, "Auswahl", "rahmen-elevenlabs.jpg")
ziel = os.path.join(hier, "..", "Assets", "Landschaft", "UI", "Auswahl", "Rahmen.png")
N = 256
im = Image.open(quelle).convert("RGB"); a = np.asarray(im).astype(np.int32)
hell = a.max(axis=2) > 40
ys, xs = np.nonzero(hell); x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
rand = 4
box = (max(0, x0 - rand), max(0, y0 - rand), min(im.width, x1 + rand + 1), min(im.height, y1 + rand + 1))
st = im.crop(box); b = np.asarray(st).astype(np.int32)
# schwarze Flächen, die mit dem Rand oder der Mitte zusammenhängen, werden durchsichtig (Rand: 2 px schwarzer Saum rundum)
dunkel = np.pad((b.max(axis=2) < 28).astype(np.uint8) * 255, 2, constant_values=255)
fl = Image.fromarray(dunkel, "L").copy()   # Kopie: floodfill wirkt sonst nicht auf das Array-Bild
ImageDraw.floodfill(fl, (0, 0), 128, thresh=0); ImageDraw.floodfill(fl, (fl.width // 2, fl.height // 2), 128, thresh=0)
weg = (np.asarray(fl) == 128)[2:-2, 2:-2]
alpha = np.where(weg, 0, 255).astype(np.uint8)
rgba = np.dstack([b.astype(np.uint8), alpha])
# quadratisch (Seitenverhältnis kann um ein paar Pixel abweichen)
bild = Image.fromarray(rgba, "RGBA").resize((N, N), Image.LANCZOS)
bild.save(ziel)
# Ränder fürs 9-Slice: Breite des Bands an der Seitenmitte, Ecke = bis die Ecke (Spitze, Bindung) aufhört
al = np.asarray(bild)[:, :, 3] > 40
band = int(np.argmax(~al[N // 2, 8:]) + 8)                   # erste durchsichtige Spalte von links in der Mitte
breite_zeile = al.sum(axis=1)                                 # deckende Pixel je Zeile: in der Ecke breit
mitte = np.median(breite_zeile[N // 3: 2 * N // 3])
ecke = int(np.argmax(breite_zeile[N // 2::-1][::-1] <= mitte + 2) if False else 0)
for y in range(N // 2):
    if breite_zeile[y] <= mitte + 2 and y > band: ecke = y; break
print(f"Band {band} px, Ecke {ecke} px (bei {N} px)")

# Kachelfassung: die Seiten tragen ein sich wiederholendes Muster (III • III •). Gestreckt (9-Slice „Sliced“) würde es
# verzerrt, darum: Ecken (C px) + genau eine Musterperiode je Seite. Unity kachelt die Seiten dann (Image.Type.Tiled).
C = 34
px = np.asarray(bild).astype(np.float32)
def profil(streifen):            # Helligkeit der Kreidestriche und Punkte entlang des Bands
    return streifen[..., :3].max(axis=-1).mean(axis=0)
oben = profil(px[4:band - 2, :, :]); mitte_p = oben[C:N - C] - oben[C:N - C].mean()
lags = range(24, 90); P = max(lags, key=lambda l: float((mitte_p[:-l] * mitte_p[l:]).sum()) / (len(mitte_p) - l))
def naht(seite):                 # Startpunkt im schlichten Holz (keine Striche, Punkte), an dem Anfang und Ende passen
    hell = seite[..., :3].max(axis=-1).mean(axis=1)            # je Schnittlinie quer zum Band
    ruhig = [st for st in range(C, N - C - P) if hell[st] <= np.percentile(hell[C:N - C], 35) and hell[st + P] <= np.percentile(hell[C:N - C], 35)]
    return min(ruhig or range(C, N - C - P), key=lambda st: float(np.abs(seite[st] - seite[st + P]).mean()))
kachel = np.zeros((2 * C + P, 2 * C + P, 4), np.uint8); a8 = np.asarray(bild)
K = 2 * C + P
kachel[:C, :C] = a8[:C, :C]; kachel[:C, K - C:] = a8[:C, N - C:]; kachel[K - C:, :C] = a8[N - C:, :C]; kachel[K - C:, K - C:] = a8[N - C:, N - C:]
st = naht(px[:C].transpose(1, 0, 2)); kachel[:C, C:C + P] = a8[:C, st:st + P]
st = naht(px[N - C:].transpose(1, 0, 2)); kachel[K - C:, C:C + P] = a8[N - C:, st:st + P]
st = naht(px[:, :C]); kachel[C:C + P, :C] = a8[st:st + P, :C]
st = naht(px[:, N - C:]); kachel[C:C + P, K - C:] = a8[st:st + P, N - C:]
Image.fromarray(kachel, "RGBA").save(ziel)
print(f"Kachelbild {K} px: Ecken {C} px, Musterperiode {P} px")
