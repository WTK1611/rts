#!/usr/bin/env python3
"""Knopfbilder „Lager abbauen“ (Zelt → Bündel) und „Lager aufbauen“ (Bündel → Zelt) im Stil der übrigen Strategiekacheln:
Felsmalerei in Ocker und Rot auf dunklem Stein, abgerundete Kachel mit Steinrand, 128 px mit Alpha.
Der Stein ist der Grundton von Lager.png mit weichem Rauschen. Aufruf ohne Argumente; braucht Pillow."""
import os, math, random
from PIL import Image, ImageDraw, ImageFilter
hier = os.path.dirname(os.path.abspath(__file__))
ziel = os.path.join(hier, "..", "Assets", "Landschaft", "UI", "Strategien")
N, S = 128, 512
OCKER, HELL, ROT, SCHNUR = (226, 146, 58, 255), (246, 206, 128, 255), (204, 82, 52, 255), (120, 62, 34, 255)

def stein():
    """Dunkler Stein wie in den übrigen Kacheln: Grundton aus Lager.png (Median), dazu weiches Rauschen in zwei Größen."""
    import statistics
    q = Image.open(os.path.join(ziel, "Lager.png")).convert("RGB"); px = [q.getpixel((x, y)) for x in range(20, 108, 4) for y in range(20, 108, 4)]
    dunkel = sorted(px, key=sum)[: len(px) // 2]
    grund = tuple(int(statistics.median(c[k] for c in dunkel)) for k in range(3))
    rng = random.Random(3); bild = Image.new("RGB", (S, S), grund)
    for groesse, staerke in ((64, 10), (16, 6)):
        n = Image.new("L", (S // groesse * 4, S // groesse * 4)); n.putdata([rng.randint(0, 255) for _ in range(n.size[0] * n.size[1])])
        n = n.resize((S, S), Image.BICUBIC).filter(ImageFilter.GaussianBlur(groesse / 6))
        hell = Image.new("RGB", (S, S), tuple(min(255, c + staerke) for c in grund)); dunk = Image.new("RGB", (S, S), tuple(max(0, c - staerke) for c in grund))
        bild = Image.composite(hell, Image.composite(bild, dunk, n.point(lambda v: 255 if v > 90 else 0)), n.point(lambda v: 255 if v > 165 else 0))
    return bild.filter(ImageFilter.GaussianBlur(1.0)).convert("RGBA")

def strich(d, pts, farbe, breite, rng):
    """Pinselstrich: Linie mit leichtem Zittern und runden Enden."""
    p = [(x + rng.uniform(-2, 2), y + rng.uniform(-2, 2)) for x, y in pts]
    d.line(p, fill=farbe, width=breite, joint="curve")
    for x, y in (p[0], p[-1]): d.ellipse([x - breite / 2, y - breite / 2, x + breite / 2, y + breite / 2], fill=farbe)

def zelt(d, cx, unten, h, rng):
    w = h * 0.86
    d.polygon([(cx, unten - h), (cx - w / 2, unten), (cx + w / 2, unten)], fill=OCKER)
    d.polygon([(cx, unten - h * 0.42), (cx - w * 0.13, unten), (cx + w * 0.13, unten)], fill=(52, 36, 26, 255))   # Eingang
    strich(d, [(cx - h * 0.16, unten - h * 1.12), (cx + h * 0.06, unten - h * 0.86)], OCKER, 12, rng)          # Stangen oben gekreuzt
    strich(d, [(cx + h * 0.16, unten - h * 1.12), (cx - h * 0.06, unten - h * 0.86)], OCKER, 12, rng)
    for k in range(3):   # Zickzackband wie im Zeltbild
        y = unten - h * 0.22; x0 = cx - w * 0.36 + k * w * 0.26
        strich(d, [(x0, y), (x0 + w * 0.06, y - 12), (x0 + w * 0.12, y)], HELL, 7, rng)

def buendel(d, cx, cy, l, rng):
    """Eingerollte Zeltplane mit zwei Schnüren, darüber die gebündelten Stangen."""
    for i, dy in enumerate((-l * 0.34, -l * 0.30)):
        strich(d, [(cx - l * 0.62, cy + dy + i * 10), (cx + l * 0.62, cy + dy - 18 + i * 10)], (186, 120, 52, 255), 10, rng)
    d.rounded_rectangle([cx - l / 2, cy - l * 0.2, cx + l / 2, cy + l * 0.2], radius=int(l * 0.2), fill=OCKER)
    d.ellipse([cx + l / 2 - l * 0.22, cy - l * 0.2, cx + l / 2 + l * 0.06, cy + l * 0.2], fill=HELL)                # Rollenende
    d.ellipse([cx + l / 2 - l * 0.13, cy - l * 0.09, cx + l / 2 - l * 0.03, cy + l * 0.09], fill=OCKER)
    for x in (cx - l * 0.22, cx + l * 0.12): strich(d, [(x, cy - l * 0.22), (x + 6, cy + l * 0.22)], ROT, 10, rng)

def pfeil(d, x0, x1, y, rng):
    strich(d, [(x0, y), (x1 - 24, y)], ROT, 18, rng)
    d.polygon([(x1 + 12, y), (x1 - 30, y - 30), (x1 - 30, y + 30)], fill=ROT)

def kachel(name, motiv):
    rng = random.Random(name)
    bild = stein(); d = ImageDraw.Draw(bild)
    motiv(d, rng)
    r = int(S * 0.16)
    alpha = Image.new("L", (S, S), 0); ImageDraw.Draw(alpha).rounded_rectangle([2, 2, S - 3, S - 3], r, fill=255)
    rand = Image.new("RGBA", (S, S), (0, 0, 0, 0)); ImageDraw.Draw(rand).rounded_rectangle([4, 4, S - 5, S - 5], r, outline=(0x6b, 0x58, 0x44, 255), width=10)
    bild.putalpha(alpha); bild = Image.alpha_composite(bild, rand)
    bild.resize((N, N), Image.LANCZOS).save(os.path.join(ziel, name + ".png")); print(name)

kachel("Abbauen", lambda d, rng: (zelt(d, 150, 330, 190, rng), pfeil(d, 228, 312, 170, rng), buendel(d, 380, 330, 170, rng)))
kachel("Aufbauen", lambda d, rng: (buendel(d, 135, 330, 170, rng), pfeil(d, 206, 290, 170, rng), zelt(d, 375, 340, 210, rng)))
