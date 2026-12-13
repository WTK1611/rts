"""Zerlegt ein Vier-Seiten-Blatt (vorn, links, hinten, rechts) in vier 768er-Quadrate für Meshy.

python3 ansichten.py blatt.png Name   -> Name_vorn.png, Name_links.png, Name_hinten.png, Name_rechts.png
Die Figuren werden über den Abstand zur Hintergrundfarbe gefunden; Schatten bleiben unter der Schwelle.
"""
import sys
import numpy as np
from PIL import Image

def zerlege(pfad, name, schwelle=38, groesse=768):
    im = Image.open(pfad).convert('RGB'); a = np.asarray(im).astype(int)
    h, w, _ = a.shape
    ecken = np.concatenate([a[:20, :20].reshape(-1, 3), a[:20, -20:].reshape(-1, 3)])
    bg = np.median(ecken, axis=0)
    maske = np.abs(a - bg).sum(axis=2) > schwelle
    # Trennstellen: die leersten Spalten nahe 1/4, 1/2, 3/4 der Breite (Schatten am Boden zählen nicht)
    zeilen = np.where(maske.sum(axis=1) > 3)[0]; y0, y1 = zeilen[0], zeilen[-1]
    profil = maske[y0:y0 + int((y1 - y0) * 0.85)].sum(axis=0).astype(float)
    profil = np.convolve(profil, np.ones(9) / 9, mode='same')
    schnitte = [0]
    for f in (0.25, 0.5, 0.75):
        m = int(w * f); r = int(w * 0.07)
        schnitte.append(m - r + int(np.argmin(profil[m - r:m + r])))
    schnitte.append(w)
    teile = []
    for s0, s1 in zip(schnitte, schnitte[1:]):
        xs = np.where(profil[s0:s1] > 1)[0]
        teile.append((s0 + xs[0], s0 + xs[-1] + 1))
    seite = int((y1 - y0) * 1.08)
    farbe = tuple(int(c) for c in bg)
    for (x0, x1), wo in zip(teile, ['vorn', 'links', 'hinten', 'rechts']):
        cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
        q = Image.new('RGB', (seite, seite), farbe)
        l, o = cx - seite // 2, cy - seite // 2
        # Nachbarfiguren ausblenden: nur die eigene Spalte übernehmen
        streifen = im.crop((x0 - 6, max(0, o), x1 + 6, min(h, o + seite)))
        q.paste(streifen, (x0 - 6 - l, max(0, o) - o))
        q.resize((groesse, groesse), Image.LANCZOS).save('%s_%s.png' % (name, wo))
    print(name, 'Figuren', teile, 'Höhe', y1 - y0)

if __name__ == '__main__':
    zerlege(sys.argv[1], sys.argv[2])
