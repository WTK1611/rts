"""Zerlegt ein 2x2-Tierblatt (oben links vorn, oben rechts links, unten links hinten, unten rechts rechts)
in vier 768er-Quadrate für Meshy, jede Ansicht mittig und im selben Maßstab.

python3 ansichten_raster.py blatt.png Name   -> Name_vorn.png, Name_links.png, Name_hinten.png, Name_rechts.png
"""
import sys
import numpy as np
from PIL import Image

def zerlege(pfad, name, schwelle=40, groesse=768):
    im = Image.open(pfad).convert('RGB'); a = np.asarray(im).astype(int)
    h, w, _ = a.shape
    bg = np.median(np.concatenate([a[:12, :12].reshape(-1, 3), a[:12, -12:].reshape(-1, 3)]), axis=0)
    maske = np.abs(a - bg).sum(axis=2) > schwelle
    def luecke(profil, a, b):   # leerste Stelle zwischen a und b (geglättet)
        pr = np.convolve(profil.astype(float), np.ones(9) / 9, mode='same')
        return a + int(np.argmin(pr[a:b]))
    ym = luecke(maske.sum(axis=1), int(h * 0.3), int(h * 0.7))   # oben / unten trennen
    kaesten = []
    for (r0, r1) in ((0, ym), (ym, h)):
        teil = maske[r0:r1]
        xm = luecke(teil.sum(axis=0), int(w * 0.2), int(w * 0.65))   # Vorder-/Rückansicht schmal links, Profil breit rechts
        for (c0, c1) in ((0, xm), (xm, w)):
            m = teil[:, c0:c1]
            ys = np.where(m.sum(axis=1) > 2)[0]; xs = np.where(m.sum(axis=0) > 2)[0]
            kaesten.append((c0 + xs[0], r0 + ys[0], c0 + xs[-1] + 1, r0 + ys[-1] + 1))
    seite = int(max(max(k[2] - k[0], k[3] - k[1]) for k in kaesten) * 1.1)   # gleicher Maßstab für alle vier
    farbe = tuple(int(c) for c in bg)
    for k, wo in zip(kaesten, ['vorn', 'links', 'hinten', 'rechts']):
        q = Image.new('RGB', (seite, seite), farbe)
        teil = im.crop(k)
        # Boden: Füße auf gleicher Höhe (unten 5 % Rand), waagrecht mittig
        q.paste(teil, ((seite - teil.width) // 2, seite - teil.height - int(seite * 0.05)))
        q.resize((groesse, groesse), Image.LANCZOS).save('%s_%s.png' % (name, wo))
    print(name, 'Ansichten', kaesten)

if __name__ == '__main__':
    zerlege(sys.argv[1], sys.argv[2])
