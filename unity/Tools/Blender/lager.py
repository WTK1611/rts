#!/usr/bin/env python3
"""Lager und Bauten (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Modelle (Jz = vier Jahreszeiten, Winter mit Schnee auf Dächern und Stein, sonst gleiche Geometrie):
  Lagerfeuer_01 (Jz)      Steinkreis, Holzscheite, Asche, Glut      Ø 1,0
  Flamme_Klein/Mittel/Gross  Flamme als gezackte Doppelkegel, ohne Jz   0,3 / 0,5 / 0,8 hoch
  Totem_01/02/03          Stammes-Totem, wächst mit dem Stamm (Jz)  1,4 / 2,0 / 2,5 hoch, Bänder in Spielerfarbe
  Zelt_01 (Jz)            Fellzelt über Stangen, Eingang offen      Ø 1,6, 1,85 hoch
  Windschirm_01 (Jz)      halbrunder Windschutz aus Fell            1,4 breit, 0,9 hoch
  Holzstapel_01 (Jz)      Brennholzstapel                            1,0 lang, 0,5 hoch
  Trockengestell_01 (Jz)  Gestell mit Fleischstreifen und Fell       1,2 lang, 0,9 hoch
  Kochgrube_01 (Jz)       Steinring, Grube, heiße Steine             Ø 0,8
  Vorratsgrube_01 (Jz)    Grube mit Fellabdeckung und Steinen        Ø 0,7
  Mammutknochenhuette_01 (Jz)  Kuppel aus Stoßzähnen und Fellen      Ø 2,4, 1,5 hoch
  Grubenhaus_01 (Jz)      halb eingetieftes Haus mit Schilfdach      2,4 × 2,0, 1,2 hoch
  Langhaus_01 (Jz)        Langhaus aus Holz mit Strohdach            4,0 × 1,8, 1,7 hoch
  Hoehleneingang_01 (Jz)  Felsen mit dunklem Eingang                 2,4 breit, 1,6 hoch
  Abri_01 (Jz)            Felsüberhang mit Wohnplatz                 2,6 breit, 1,6 hoch
  Einbaum_01 (Jz)         ausgehöhlter Stamm mit Paddel              1,8 lang

Nur Farben, keine Texturen. Material `Spielerfarbe` für Stammesbänder (Totem, Zelt).
Maßstab: 1 Einheit = 1 Kachel, Mensch 0,68. Ursprung am Boden. Aufruf: python3 lager.py [--render]
"""
import argparse, math, random
import bpy
from mathutils import Vector
import lowpoly as lp
from kleinpflanzen import Builder, ORDER, GROUND
from steine import rock

BASE = {
    "Holz": (0.52, 0.36, 0.20), "Holz_Dunkel": (0.36, 0.24, 0.13), "Holz_Hell": (0.78, 0.64, 0.42),
    "Fell": (0.62, 0.48, 0.30), "Fell_Hell": (0.76, 0.62, 0.42), "Fell_Dunkel": (0.44, 0.32, 0.20),
    "Stein": (0.60, 0.58, 0.55), "Stein_Hell": (0.72, 0.70, 0.66), "Stein_Dunkel": (0.45, 0.43, 0.41),
    "Asche": (0.40, 0.38, 0.36), "Glut": (1.00, 0.45, 0.12), "Flamme": (1.00, 0.50, 0.10), "Flamme_Hell": (1.00, 0.84, 0.30),
    "Spielerfarbe": (0.85, 0.20, 0.20), "Knochen": (0.90, 0.86, 0.74), "Knochen_Dunkel": (0.74, 0.68, 0.54),
    "Stroh": (0.80, 0.68, 0.36), "Stroh_Dunkel": (0.64, 0.52, 0.26), "Erde": (0.40, 0.28, 0.16), "Erde_Dunkel": (0.26, 0.18, 0.10),
    "Fleisch": (0.62, 0.22, 0.18), "Dunkel": (0.08, 0.07, 0.07), "Schnee": (0.93, 0.96, 0.98), "Ocker": (0.72, 0.42, 0.18),
}
SEASONS = {
    "Fruehling": {**BASE, "Decke": (0.50, 0.74, 0.26)},
    "Sommer":    {**BASE, "Decke": (0.42, 0.62, 0.24)},
    "Herbst":    {**BASE, "Decke": (0.60, 0.58, 0.26)},
    "Winter":    {**BASE, "Decke": (0.93, 0.96, 0.98), "Stein": (0.58, 0.59, 0.60), "Fell": (0.58, 0.46, 0.30)},
}
MATS = list(SEASONS["Sommer"].keys())


# ----------------------------------------------------------------- Helfer
def pole(b, p0, p1, r, mat, n=5, r1=None):
    """Stange/Balken von p0 nach p1 als n-seitige Röhre mit Endkappen."""
    p0, p1 = Vector(p0), Vector(p1)
    d = (p1 - p0).normalized()
    side = d.cross(Vector((0, 0, 1)))
    if side.length < 1e-4: side = d.cross(Vector((0, 1, 0)))
    side.normalize(); up = d.cross(side)
    r1 = r if r1 is None else r1
    a = [b.v(*(p0 + side * (r * math.cos(i * 2 * math.pi / n)) + up * (r * math.sin(i * 2 * math.pi / n)))) for i in range(n)]
    c = [b.v(*(p1 + side * (r1 * math.cos(i * 2 * math.pi / n)) + up * (r1 * math.sin(i * 2 * math.pi / n)))) for i in range(n)]
    b.tube(a, c, mat)
    b.fan(list(reversed(a)), b.v(*p0), mat); b.fan(c, b.v(*p1), mat)


def box(b, cx, cy, z0, sx, sy, sz, mat, mat_top=None, rot=0.0):
    """Quader, Mittelpunkt cx/cy, Unterkante z0, um Z gedreht."""
    c, s = math.cos(rot), math.sin(rot)
    def P(x, y, z): return b.v(cx + x * c - y * s, cy + x * s + y * c, z)
    hx, hy = sx / 2, sy / 2
    v = [P(-hx, -hy, z0), P(hx, -hy, z0), P(hx, hy, z0), P(-hx, hy, z0), P(-hx, -hy, z0 + sz), P(hx, -hy, z0 + sz), P(hx, hy, z0 + sz), P(-hx, hy, z0 + sz)]
    b.face((v[3], v[2], v[1], v[0]), mat)
    b.face((v[4], v[5], v[6], v[7]), mat_top or mat)
    for i in range(4):
        b.face((v[i], v[(i + 1) % 4], v[(i + 1) % 4 + 4], v[i + 4]), mat)


def snow_cap(b, rng, x, y, z, r, hr=0.4):
    ring = b.ring(7, r, z, x, y, rng.uniform(0, 1), wave=0.85)
    b.fan(ring, b.v(x, y, z + r * hr), "Schnee")


def stone_ring(b, rng, n, R, r, z=0.0):
    for k in range(n):
        a = k * 2 * math.pi / n + rng.uniform(-0.15, 0.15)
        rock(b, rng, R * math.cos(a), R * math.sin(a), r * rng.uniform(0.9, 1.2), r * 0.9, r * 0.8, top="Decke", top_share=0.25, subdiv=1, jag=0.15, bury=0.3)


# ----------------------------------------------------------------- Modelle
def lagerfeuer(b, rng):
    stone_ring(b, rng, 9, 0.42, 0.09)
    ring = b.ring(8, 0.3, 0.012, 0, 0, 0.1, wave=0.85); b.fan(ring, b.v(0, 0, 0.02), "Asche")
    for k in range(4):
        a = k * math.pi / 2 + 0.4
        pole(b, (0.3 * math.cos(a), 0.3 * math.sin(a), 0.05), (-0.1 * math.cos(a), -0.1 * math.sin(a), 0.16), 0.045, "Holz" if k % 2 else "Holz_Dunkel", n=6)
    for k in range(5):
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.0, 0.12)
        t = b.ring(3, 0.035, 0.05, d * math.cos(a), d * math.sin(a), rng.uniform(0, 1)); b.fan(t, b.v(d * math.cos(a), d * math.sin(a), 0.08), "Glut")


def flamme(b, rng, h):
    def cone(r, hh, z0, mat, n=7):
        ring = b.ring(n, r, z0, 0, 0, rng.uniform(0, 1), wave=0.6)
        mids = [b.v(v.co.x * 0.55, v.co.y * 0.55, z0 + hh * rng.uniform(0.35, 0.6)) for v in ring]
        top = b.v(rng.uniform(-0.02, 0.02) * r, rng.uniform(-0.02, 0.02) * r, z0 + hh)
        for i in range(n):
            b.face((ring[i], ring[(i + 1) % n], mids[(i + 1) % n], mids[i]), mat)
            b.face((mids[i], mids[(i + 1) % n], top), mat)
        b.fan(list(reversed(ring)), b.v(0, 0, z0), mat)
    cone(h * 0.32, h, 0.0, "Flamme")
    cone(h * 0.18, h * 0.62, 0.02, "Flamme_Hell")


def totem(b, rng, stage):
    h = (1.4, 2.0, 2.5)[stage - 1]; r = 0.15
    z = 0.0
    segs = (3, 4, 5)[stage - 1]
    for s in range(segs):
        sh = (h - 0.3) / segs
        mat = "Holz" if s % 2 == 0 else "Holz_Dunkel"
        ring0 = b.ring(8, r, z, 0, 0, 0.0); ring1 = b.ring(8, r, z + sh, 0, 0, 0.0)
        b.tube(ring0, ring1, mat)
        if s == 0: b.fan(list(reversed(ring0)), b.v(0, 0, 0), mat)
        # Gesicht: Augen, Nase, Mund als Blöcke an der Vorderseite (-Y)
        box(b, 0, -r - 0.03, z + sh * 0.55, 0.16, 0.06, 0.05, "Holz_Hell")
        box(b, -0.06, -r - 0.02, z + sh * 0.7, 0.05, 0.05, 0.05, "Dunkel"); box(b, 0.06, -r - 0.02, z + sh * 0.7, 0.05, 0.05, 0.05, "Dunkel")
        box(b, 0, -r - 0.02, z + sh * 0.3, 0.14, 0.04, 0.03, "Dunkel")
        # Band in Spielerfarbe
        ringb0 = b.ring(8, r + 0.015, z + sh * 0.1, 0, 0, 0.0); ringb1 = b.ring(8, r + 0.015, z + sh * 0.2, 0, 0, 0.0)
        b.tube(ringb0, ringb1, "Spielerfarbe")
        z += sh
    ring1 = b.ring(8, r, z, 0, 0, 0.0)
    if stage == 1:
        b.fan(ring1, b.v(0, 0, z + 0.3), "Holz_Hell")
    elif stage == 2:   # Tierkopf: Block mit Ohren
        box(b, 0, 0, z, 0.42, 0.34, 0.26, "Holz_Hell", rot=0.0); box(b, -0.14, 0, z + 0.26, 0.08, 0.1, 0.1, "Holz_Dunkel"); box(b, 0.14, 0, z + 0.26, 0.08, 0.1, 0.1, "Holz_Dunkel")
        b.fan(ring1, b.v(0, 0, z + 0.01), "Holz")
    else:              # Flügel und Vogelkopf
        box(b, 0, 0, z, 0.3, 0.3, 0.28, "Holz_Hell"); b.fan(ring1, b.v(0, 0, z + 0.01), "Holz")
        for side in (-1, 1):
            box(b, side * 0.4, 0.0, z + 0.06, 0.52, 0.05, 0.16, "Spielerfarbe", rot=0.0)
            box(b, side * 0.62, 0.0, z + 0.14, 0.14, 0.05, 0.14, "Holz_Dunkel", rot=0.0)
        beak = [b.v(-0.05, -0.15, z + 0.12), b.v(0.05, -0.15, z + 0.12), b.v(0, -0.32, z + 0.08)]
        b.face(beak, "Ocker", two_sided=True)


def zelt(b, rng):
    n = 9; R = 0.8; H = 1.55
    base = b.ring(n, R, 0.0, 0, 0, 0.0, wave=0.97)
    mid = b.ring(n, R * 0.55, H * 0.55, 0, 0, 0.0, wave=0.97)
    top = b.ring(n, 0.07, H, 0, 0, 0.0)
    door = 0   # Segment 0 (Richtung -Y) offen
    for i in range(n):
        if i == door:
            # Türöffnung: dunkler Innenraum
            b.face((base[i], base[(i + 1) % n], mid[(i + 1) % n], mid[i]), "Dunkel")
            b.face((mid[i], mid[(i + 1) % n], top[(i + 1) % n], top[i]), "Fell_Dunkel")
            continue
        mat = "Fell" if i % 2 else "Fell_Hell"
        b.face((base[i], base[(i + 1) % n], mid[(i + 1) % n], mid[i]), mat)
        b.face((mid[i], mid[(i + 1) % n], top[(i + 1) % n], top[i]), mat)
    # Bemalung: Band in Spielerfarbe an zwei Segmenten
    for i in (3, 6):
        q = [b.v(base[i].co.x * 0.75 + mid[i].co.x * 0.25, base[i].co.y * 0.75 + mid[i].co.y * 0.25, H * 0.14),
             b.v(base[(i + 1) % n].co.x * 0.75 + mid[(i + 1) % n].co.x * 0.25, base[(i + 1) % n].co.y * 0.75 + mid[(i + 1) % n].co.y * 0.25, H * 0.14),
             b.v(base[(i + 1) % n].co.x * 0.6 + mid[(i + 1) % n].co.x * 0.4, base[(i + 1) % n].co.y * 0.6 + mid[(i + 1) % n].co.y * 0.4, H * 0.24),
             b.v(base[i].co.x * 0.6 + mid[i].co.x * 0.4, base[i].co.y * 0.6 + mid[i].co.y * 0.4, H * 0.24)]
        for v in q: v.co.x *= 1.03; v.co.y *= 1.03
        b.face(q, "Spielerfarbe", two_sided=True)
    # Stangen über die Spitze hinaus
    for i in range(n):
        a = i * 2 * math.pi / n + math.pi / n
        pole(b, (R * 1.02 * math.cos(a), R * 1.02 * math.sin(a), 0.0), (0.14 * math.cos(a), 0.14 * math.sin(a), H + 0.3), 0.022, "Holz_Dunkel", n=4)
    if b.winter:
        for i in range(n):
            a = i * 2 * math.pi / n + math.pi / n
            if i in (0, 1): continue
            r = rng.uniform(0.12, 0.2); d = R * rng.uniform(0.35, 0.6); z = H * (1 - d / R) * 0.95
            ring = b.ring(6, r, z, d * math.cos(a), d * math.sin(a), 0.0, wave=0.8)
            for v in ring: v.co.z += (R - (v.co.x ** 2 + v.co.y ** 2) ** 0.5) / R * H * 0.0 + 0.0
            b.fan(ring, b.v(d * math.cos(a) * 0.9, d * math.sin(a) * 0.9, z + 0.06), "Schnee")
        snow_cap(b, rng, 0, 0, H + 0.02, 0.12, 0.5)


def windschirm(b, rng):
    n = 6; R = 0.7
    pts = [(R * math.cos(math.pi * 0.15 + i * math.pi * 0.7 / (n - 1)), R * math.sin(math.pi * 0.15 + i * math.pi * 0.7 / (n - 1))) for i in range(n)]
    for (x, y) in pts: pole(b, (x, y, 0), (x * 0.9, y * 0.9, 0.95), 0.02, "Holz_Dunkel", n=4)
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        q = [b.v(x0, y0, 0.05), b.v(x1, y1, 0.05), b.v(x1 * 0.92, y1 * 0.92, 0.85), b.v(x0 * 0.92, y0 * 0.92, 0.85)]
        b.face(q, "Fell" if (x0 > 0) else "Fell_Hell", two_sided=True)
    pole(b, (pts[0][0] * 0.9, pts[0][1] * 0.9, 0.88), (pts[-1][0] * 0.9, pts[-1][1] * 0.9, 0.88), 0.02, "Holz", n=4)
    if b.winter:
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            snow_cap(b, rng, (x0 + x1) / 2 * 0.9, (y0 + y1) / 2 * 0.9, 0.9, 0.09, 0.4)


def holzstapel(b, rng):
    z = 0.08
    for row, cnt in enumerate((4, 3, 2)):
        for i in range(cnt):
            y = (i - (cnt - 1) / 2) * 0.17
            pole(b, (-0.5, y, z), (0.5, y, z), 0.08, "Holz" if (i + row) % 2 else "Holz_Dunkel", n=6)
        z += 0.14
    if b.winter:
        for x in (-0.3, 0.0, 0.3): snow_cap(b, rng, x, 0, z - 0.06, 0.2, 0.3)


def trockengestell(b, rng):
    """Leeres Gestell (seit 13.12.2026): die Ware hängt Unity als eigene Stücke daran, je nach Vorrat.
    Obere Stange z 0,88 (Fleisch links, Felle rechts), untere Stange vorn (−y) z 0,5 für Fische."""
    for x in (-0.6, 0.6):
        pole(b, (x, -0.25, 0), (x, 0.0, 0.9), 0.02, "Holz_Dunkel", n=4); pole(b, (x, 0.25, 0), (x, 0.0, 0.9), 0.02, "Holz_Dunkel", n=4)
    pole(b, (-0.65, 0, 0.88), (0.65, 0, 0.88), 0.022, "Holz", n=5)
    pole(b, (-0.64, -0.111, 0.5), (0.64, -0.111, 0.5), 0.016, "Holz", n=5)
    for x in (-0.6, 0.6):   # Schnürung an den Kreuzungen
        pole(b, (x - 0.03, 0, 0.88), (x + 0.03, 0, 0.88), 0.03, "Fell_Dunkel", n=5)
    if b.winter:
        snow_cap(b, rng, 0.0, 0.0, 0.9, 0.05, 0.3)


def grube(b, rng, kind):
    R = 0.36 if kind == "koch" else 0.3
    stone_ring(b, rng, 9, R + 0.05, 0.06)
    ring = b.ring(9, R, 0.0, 0, 0, 0.1, wave=0.9)
    inner = b.ring(9, R * 0.55, -0.12, 0, 0, 0.1, wave=0.9)
    b.tube(ring, inner, "Erde"); b.fan(inner, b.v(0, 0, -0.14), "Erde_Dunkel")
    if kind == "koch":
        for k in range(4):
            a = k * 1.6; rock(b, rng, 0.12 * math.cos(a), 0.12 * math.sin(a), 0.05, 0.045, 0.04, pal=("Glut", "Stein_Dunkel", "Stein_Dunkel"), top=None, subdiv=1, bury=0.0)
            for v in b.bm.verts[-12:]: v.co.z -= 0.08
    else:   # offen (seit 13.12.2026): die Felldecke liegt eingerollt am Rand, der Vorrat (Nüsse, Honig) kommt aus Unity
        ra = [b.v(R + 0.13 + math.cos(k / 7 * 6.283) * 0.06, -0.22, 0.06 + math.sin(k / 7 * 6.283) * 0.06) for k in range(7)]
        rb = [b.v(R + 0.13 + math.cos(k / 7 * 6.283) * 0.06, 0.22, 0.06 + math.sin(k / 7 * 6.283) * 0.06) for k in range(7)]
        b.tube(ra, rb, "Fell"); b.fan(ra, b.v(R + 0.13, -0.225, 0.06), "Fell_Dunkel"); b.fan(rb, b.v(R + 0.13, 0.225, 0.06), "Fell_Dunkel", flip=True)
        if b.winter: snow_cap(b, rng, R + 0.13, 0.0, 0.11, 0.08, 0.3)


def knochenhuette(b, rng):
    n = 10; R = 1.2
    levels = [(0.0, R), (0.55, R * 0.9), (1.05, R * 0.62), (1.4, R * 0.25)]
    rings = [b.ring(n, r, z, 0, 0, 0.0, wave=0.96) for z, r in levels]
    for li, (ra, rb) in enumerate(zip(rings, rings[1:])):
        for i in range(n):
            if i == 0 and li == 0:
                b.face((ra[i], ra[(i + 1) % n], rb[(i + 1) % n], rb[i]), "Dunkel"); continue
            b.face((ra[i], ra[(i + 1) % n], rb[(i + 1) % n], rb[i]), "Fell_Dunkel" if (i + li) % 2 else "Fell")
    b.fan(rings[-1], b.v(0, 0, 1.5), "Fell")
    # Stoßzähne als gebogene Bögen über die Kuppel, Schädel am Fuß
    for i in range(n):
        a = i * 2 * math.pi / n + math.pi / n
        prev = None
        for t in (0.0, 0.3, 0.6, 0.85, 1.0):
            r = R * 1.03 * (1 - t) + 0.12 * t; z = 1.52 * math.sin(t * math.pi / 2)
            p = (r * math.cos(a), r * math.sin(a), z)
            if prev: pole(b, prev, p, 0.035 * (1 - 0.5 * t) + 0.01, "Knochen" if i % 2 else "Knochen_Dunkel", n=5)
            prev = p
        if i not in (0, 1): box(b, (R + 0.1) * math.cos(a), (R + 0.1) * math.sin(a), 0.0, 0.26, 0.2, 0.2, "Knochen", rot=a)
    if b.winter:
        for i in range(n):
            a = i * 2 * math.pi / n; snow_cap(b, rng, 0.55 * math.cos(a), 0.55 * math.sin(a), 1.12, 0.2, 0.3)
        snow_cap(b, rng, 0, 0, 1.5, 0.3, 0.3)


def roof(b, rng, length, width, z_eave, z_ridge, mats, stripes=6, overhang=0.15, winter=False):
    """Satteldach entlang X: Streifen abwechselnd, Giebel offen (werden vom Haus gefüllt)."""
    L = length / 2 + overhang
    for side in (-1, 1):
        for s in range(stripes):
            x0 = -L + 2 * L * s / stripes; x1 = -L + 2 * L * (s + 1) / stripes
            q = [b.v(x0, side * (width / 2 + overhang), z_eave), b.v(x1, side * (width / 2 + overhang), z_eave), b.v(x1, 0, z_ridge), b.v(x0, 0, z_ridge)]
            b.face(q if side < 0 else list(reversed(q)), mats[s % 2], two_sided=True)
    pole(b, (-L - 0.05, 0, z_ridge + 0.02), (L + 0.05, 0, z_ridge + 0.02), 0.035, "Holz_Dunkel", n=5)
    if winter:
        for s in range(stripes):
            x = -L + 2 * L * (s + 0.5) / stripes
            for side in (-1, 1):
                snow_cap(b, rng, x, side * width * 0.2, z_ridge - (z_ridge - z_eave) * 0.4, 0.22, 0.25)


def grubenhaus(b, rng):
    Lx, Ly = 2.4, 2.0
    # Erdwall (Rahmen) und Grubenboden
    box(b, 0, 0, 0.0, Lx + 0.5, Ly + 0.5, 0.22, "Erde", mat_top="Decke")
    box(b, 0, 0, 0.21, Lx - 0.2, Ly - 0.2, 0.02, "Erde_Dunkel")
    for x in (-Lx / 2, Lx / 2):
        pole(b, (x, 0, 0.1), (x, 0, 1.2), 0.04, "Holz", n=5)
        g = [b.v(x, -Ly / 2 - 0.02, 0.22), b.v(x, Ly / 2 + 0.02, 0.22), b.v(x, 0, 1.18)]
        b.face(g if x > 0 else list(reversed(g)), "Holz_Dunkel", two_sided=True)
    door = [b.v(-Lx / 2 - 0.03, -0.22, 0.22), b.v(-Lx / 2 - 0.03, 0.22, 0.22), b.v(-Lx / 2 - 0.03, 0.22, 0.8), b.v(-Lx / 2 - 0.03, -0.22, 0.8)]
    b.face(door, "Dunkel", two_sided=True)
    roof(b, rng, Lx, Ly, 0.24, 1.2, ("Stroh", "Stroh_Dunkel"), stripes=7, overhang=0.2, winter=b.winter)


def langhaus(b, rng):
    Lx, Ly, H = 4.0, 1.8, 0.9
    for k in range(5):   # Wand aus liegenden Stämmen
        z = 0.08 + k * 0.17
        for y in (-Ly / 2, Ly / 2): pole(b, (-Lx / 2, y, z), (Lx / 2, y, z), 0.085, "Holz" if k % 2 else "Holz_Dunkel", n=6)
        for x in (-Lx / 2, Lx / 2): pole(b, (x, -Ly / 2, z), (x, Ly / 2, z), 0.085, "Holz_Dunkel" if k % 2 else "Holz", n=6)
    for x in (-Lx / 2, Lx / 2):
        g = [b.v(x, -Ly / 2, H), b.v(x, Ly / 2, H), b.v(x, 0, 1.7)]
        b.face(g if x > 0 else list(reversed(g)), "Holz_Hell", two_sided=True)
    door = [b.v(Lx / 2 + 0.09, -0.25, 0.0), b.v(Lx / 2 + 0.09, 0.25, 0.0), b.v(Lx / 2 + 0.09, 0.25, 0.75), b.v(Lx / 2 + 0.09, -0.25, 0.75)]
    b.face(door, "Dunkel", two_sided=True)
    roof(b, rng, Lx, Ly, H - 0.05, 1.7, ("Stroh", "Stroh_Dunkel"), stripes=10, overhang=0.25, winter=b.winter)
    box(b, 0, 0, 0.0, Lx + 0.4, Ly + 0.4, 0.03, "Erde", mat_top="Erde")


def hoehle(b, rng):
    rock(b, rng, -0.85, 0.2, 0.55, 0.6, 0.9, top_share=0.4, angular=0.4, bury=0.25)
    rock(b, rng, 0.85, 0.2, 0.55, 0.6, 0.85, top_share=0.4, angular=0.4, bury=0.25)
    rock(b, rng, 0.0, 0.3, 1.2, 0.7, 0.5, top_share=0.5, angular=0.4, bury=0.1)
    for v in b.bm.verts[-42:]: v.co.z += 0.95
    rock(b, rng, 0.0, 0.9, 1.0, 0.6, 0.7, top_share=0.5, angular=0.3, bury=0.3)
    # Höhlenöffnung: dunkle Rückwand und Boden
    arch = [b.v(-0.42, -0.1, 0.0), b.v(0.42, -0.1, 0.0), b.v(0.5, -0.1, 0.5), b.v(0.25, -0.1, 0.95), b.v(-0.25, -0.1, 0.95), b.v(-0.5, -0.1, 0.5)]
    c = b.v(0, -0.1, 0.45)
    for i in range(6): b.face((arch[i], arch[(i + 1) % 6], c), "Dunkel", two_sided=True)
    box(b, 0, -0.35, 0.0, 1.0, 0.6, 0.02, "Erde_Dunkel")
    stone_ring(b, rng, 6, 0.22, 0.05)
    for v in b.bm.verts: pass
    # kleines Feuer vor der Höhle
    for k in range(3):
        a = k * 2.1; pole(b, (-0.25 * math.cos(a) + 0.0, -0.75 + 0.1 * math.sin(a), 0.03), (0.08 * math.cos(a), -0.75 - 0.05 * math.sin(a), 0.1), 0.03, "Holz_Dunkel", n=5)


def abri(b, rng):
    rock(b, rng, 0.0, 0.6, 1.3, 0.55, 0.95, top_share=0.5, angular=0.4, bury=0.2)
    rock(b, rng, -1.1, 0.4, 0.5, 0.5, 0.6, top_share=0.4, bury=0.3)
    # Überhang: Platte
    box(b, 0.0, 0.0, 1.25, 2.6, 1.6, 0.3, "Stein", mat_top="Decke")
    rock(b, rng, 0.4, 0.3, 0.6, 0.45, 0.35, top_share=0.6, bury=0.2)
    for v in b.bm.verts[-42:]: v.co.z += 1.5
    back = [b.v(-1.2, 0.2, 0.0), b.v(1.2, 0.2, 0.0), b.v(1.2, 0.2, 1.25), b.v(-1.2, 0.2, 1.25)]
    b.face(back, "Stein_Dunkel", two_sided=True)
    box(b, 0, -0.3, 0.0, 2.4, 1.2, 0.02, "Erde")
    stone_ring(b, rng, 7, 0.25, 0.05)
    q = [b.v(-1.0, -0.6, 0.02), b.v(-0.4, -0.65, 0.02), b.v(-0.35, -0.2, 0.02), b.v(-1.05, -0.15, 0.02)]
    b.face(q, "Fell_Hell", two_sided=True)
    # Malerei an der Rückwand
    for k in range(3):
        x = -0.6 + k * 0.5
        t = [b.v(x - 0.12, 0.19, 0.5), b.v(x + 0.12, 0.19, 0.5), b.v(x + 0.1, 0.19, 0.72), b.v(x - 0.14, 0.19, 0.7)]
        b.face(t, "Ocker", two_sided=True)


def einbaum(b, rng):
    n = 7; L = 1.8
    prof = [(-0.9, 0.0), (-0.75, 0.6), (-0.4, 0.95), (0.0, 1.0), (0.4, 0.95), (0.75, 0.6), (0.9, 0.0)]
    outer = []
    for x, f in prof:
        ring = []
        for i in range(n):   # untere Halbschale + Oberkante
            a = math.pi + i * math.pi / (n - 1)
            ring.append(b.v(x, 0.19 * f * math.cos(a), 0.17 + 0.16 * f * math.sin(a) + (0.0 if f > 0 else 0.1)))
        outer.append(ring)
    for ra, rb in zip(outer, outer[1:]):
        for i in range(n - 1):
            b.face((ra[i], rb[i], rb[i + 1], ra[i + 1]), "Holz" if i % 2 else "Holz_Dunkel")
    # Innenraum: Trog
    inner = []
    for x, f in prof[1:-1]:
        inner.append((b.v(x, -0.13 * f, 0.33), b.v(x, 0.13 * f, 0.33), b.v(x, -0.07 * f, 0.22), b.v(x, 0.07 * f, 0.22)))
    for (a0, a1, a2, a3), (b0, b1, b2, b3) in zip(inner, inner[1:]):
        b.face((a0, a2, b2, b0), "Holz_Dunkel"); b.face((a1, b1, b3, a3), "Holz_Dunkel"); b.face((a2, a3, b3, b2), "Holz_Dunkel")
    # Bordkante
    for ra, (a0, a1, a2, a3) in zip(outer[1:-1], inner):
        pass
    for (ra, rb), (ia, ib) in zip(zip(outer[1:-1], outer[2:-1]), zip(inner, inner[1:])):
        b.face((ra[0], ra[0], ia[0], ib[0])[1:] if False else (ra[0], ib[0], ia[0]), "Holz_Hell"); b.face((rb[0], ib[0], ra[0]), "Holz_Hell")
        b.face((ra[-1], ia[1], ib[1]), "Holz_Hell"); b.face((rb[-1], ra[-1], ib[1]), "Holz_Hell")
    b.face((outer[0][0], inner[0][0], inner[0][1], outer[0][-1]), "Holz_Hell")
    b.face((outer[-1][-1], inner[-1][1], inner[-1][0], outer[-1][0]), "Holz_Hell")
    pole(b, (0.1, 0.25, 0.3), (0.5, 0.2, 0.9), 0.015, "Holz", n=4)
    bl = [b.v(0.5, 0.2, 0.9), b.v(0.56, 0.18, 1.05), b.v(0.52, 0.2, 1.22), b.v(0.44, 0.22, 1.05)]
    b.face(bl, "Holz_Hell", two_sided=True)


NAMES = ["Lagerfeuer_01", "Flamme_Klein", "Flamme_Mittel", "Flamme_Gross", "Totem_01", "Totem_02", "Totem_03", "Zelt_01", "Windschirm_01",
         "Holzstapel_01", "Trockengestell_01", "Kochgrube_01", "Vorratsgrube_01", "Mammutknochenhuette_01", "Grubenhaus_01", "Langhaus_01",
         "Hoehleneingang_01", "Abri_01", "Einbaum_01"]
NO_SEASON = {"Flamme_Klein", "Flamme_Mittel", "Flamme_Gross"}


def build(name, seed, season):
    rng = random.Random(seed * 17 + NAMES.index(name) * 31)
    b = Builder(MATS, "" if name in NO_SEASON else "_" + season)
    b.winter = season == "Winter"
    if name == "Lagerfeuer_01": lagerfeuer(b, rng)
    elif name.startswith("Flamme"): flamme(b, rng, {"Klein": 0.3, "Mittel": 0.5, "Gross": 0.8}[name.split("_")[1]])
    elif name.startswith("Totem"): totem(b, rng, int(name[-1]))
    elif name == "Zelt_01": zelt(b, rng)
    elif name == "Windschirm_01": windschirm(b, rng)
    elif name == "Holzstapel_01": holzstapel(b, rng)
    elif name == "Trockengestell_01": trockengestell(b, rng)
    elif name == "Kochgrube_01": grube(b, rng, "koch")
    elif name == "Vorratsgrube_01": grube(b, rng, "vorrat")
    elif name == "Mammutknochenhuette_01": knochenhuette(b, rng)
    elif name == "Grubenhaus_01": grubenhaus(b, rng)
    elif name == "Langhaus_01": langhaus(b, rng)
    elif name == "Hoehleneingang_01": hoehle(b, rng)
    elif name == "Abri_01": abri(b, rng)
    elif name == "Einbaum_01": einbaum(b, rng)
    full = name if name in NO_SEASON else "%s_%s" % (name, season)
    return b.finish(full, SEASONS[season])


def main():
    ap = lp.default_args(argparse.ArgumentParser(), "Lager")
    ap.add_argument("--only", default="", help="genaue Namen, mit Komma getrennt (z. B. Trockengestell_01,Vorratsgrube_01)")
    a = ap.parse_args()
    lp.new_scene()
    rows = []
    for name in NAMES:
        if a.only and name not in a.only.split(","): continue
        objs = []
        if name in NO_SEASON:
            ob, cols = build(name, a.seed, "Sommer"); lp.export(ob, a.out, ob.name, cols); print(lp.stats(ob)); objs.append(ob)
            for i in range(3):
                cp = ob.copy(); cp.data = ob.data; bpy.context.scene.collection.objects.link(cp); objs.append(cp)
        else:
            for k, season in enumerate(ORDER):
                ob, cols = build(name, a.seed, season)
                lp.export(ob, a.out, ob.name, cols, save_blend=(k == 3)); print(lp.stats(ob)); objs.append(ob)
        rows.append(objs)
    if a.render:
        small = [i for i, n in enumerate(NAMES) if n not in ("Mammutknochenhuette_01", "Grubenhaus_01", "Langhaus_01", "Hoehleneingang_01", "Abri_01")]
        big = [i for i in range(len(NAMES)) if i not in small]
        for group, fname, gap, rg, ds in ((small, "Lager_Jahreszeiten", 2.2, 1.6, 1.7), (big, "Bauten_Jahreszeiten", 5.0, 3.4, 0.9)):
            for ob in bpy.data.objects:
                if ob.type == "MESH" and ob.name.split("_")[0] not in ("Boden", "Kachel", "Mensch"): ob.hide_render = True
            objs = []
            for ri, i in enumerate(group):
                for ob in rows[i]: ob.hide_render = False; ob.location.y = rg * ri; objs.append(ob)
            lp.render_row(objs, a.render_dir, fname, 1.0, [GROUND[s] for s in ORDER] * len(group), ORDER * len(group),
                          gap=gap, dist_scale=ds, rows=len(group), row_gap=rg)
            for o in list(bpy.data.objects):
                if o.type in ("CAMERA", "LIGHT", "EMPTY") or o.name.startswith(("Boden", "Kachel", "Mensch", "Ziel", "Plane", "Grid", "Cylinder", "Sphere")):
                    bpy.data.objects.remove(o, do_unlink=True)


if __name__ == "__main__":
    main()
