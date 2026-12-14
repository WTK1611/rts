#!/usr/bin/env python3
"""Heilige Orte (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Modelle (vier Jahreszeiten, nur Farben: Moos/Schnee auf den Oberseiten; Geometrie identisch):
  Steinkreis_01      zehn stehende Steine im Kreis, Ø 3,3, 1,0 hoch, Feuerstelle in der Mitte  (`Steinkreis`)
  Monolith_01        einzelner Menhir mit Ritzzeichen, 1,17 breit, 2,5 hoch                     (`Monolith`)
  Stonehenge_01      Trilithen-Ring, Ø 3,3, 1,33 hoch                                          (`Stonehenge`)
  Opferstein_01      flacher Altarstein mit Gaben (Beil, Beeren, Bernstein), Pfahlfiguren       neu
  Heiliges_Feuer_01  großes Feuer mit Steinkreis, vier Ahnenpfählen (Schädel, Federn)           neu
  Hoehlenmalerei_01  Felswand 1,6 × 1,2 mit Ockermalerei (Hände, Tiere, Jäger)                 neu
  Huenengrab_01      Großsteingrab: Tragsteine, zwei Decksteine, Erdhügel, 2,6 lang, 1,1 hoch  spätere Epoche
  Menhirreihe_01     fünf Menhire in einer Reihe, 3,2 lang, bis 1,4 hoch                        spätere Epoche

Nur Materialfarben. Maßstab: 1 Einheit = 1 Kachel, Mensch 0,68. Ursprung am Boden, Mitte.
Aufruf: python3 heilig.py [--render] [--only Name]
"""
import argparse, math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import lowpoly as lp
from kleinpflanzen import Builder
from steine import rock, GREY, GREY_W, GROUND_S, ORDER
from lager import pole, box as lbox, flamme, snow_cap

REST = {
    "Erde": (0.46, 0.34, 0.20), "Erde_Hell": (0.58, 0.44, 0.26), "Gras": (0.52, 0.68, 0.30),
    "Holz": (0.52, 0.36, 0.20), "Holz_Dunkel": (0.36, 0.24, 0.13), "Knochen": (0.90, 0.86, 0.74),
    "Feder": (0.88, 0.86, 0.80), "Feder_Rot": (0.82, 0.22, 0.18), "Schnur": (0.62, 0.52, 0.34),
    "Asche": (0.40, 0.38, 0.36), "Glut": (1.00, 0.45, 0.12), "Flamme": (1.00, 0.50, 0.10), "Flamme_Hell": (1.00, 0.84, 0.30),
    "Ocker": (0.74, 0.36, 0.14), "Ocker_Dunkel": (0.52, 0.22, 0.10), "Kohle": (0.16, 0.14, 0.13),
    "Fels_Wand": (0.66, 0.58, 0.48), "Fels_Wand_Hell": (0.78, 0.70, 0.58),
    "Bernstein": (0.94, 0.66, 0.20), "Beere_Rot": (0.84, 0.16, 0.20), "Feuerstein": (0.20, 0.20, 0.22), "Schnee": (0.93, 0.96, 0.98),
}
SEASONS = {
    "Fruehling": {**GREY, **REST, "Decke": (0.50, 0.74, 0.26), "Gras": (0.56, 0.74, 0.34)},
    "Sommer":    {**GREY, **REST, "Decke": (0.42, 0.62, 0.24)},
    "Herbst":    {**GREY, **REST, "Decke": (0.60, 0.58, 0.26), "Gras": (0.66, 0.60, 0.30)},
    "Winter":    {**GREY_W, **REST, "Decke": (0.93, 0.96, 0.98), "Gras": (0.90, 0.93, 0.96), "Erde_Hell": (0.86, 0.88, 0.90)},
}
MATS = list(SEASONS["Sommer"].keys())


# ----------------------------------------------------------------- Helfer
def menhir(b, rng, cx, cy, w, d, h, lean=0.0, rot=None, top_share=0.4):
    """Stehender Stein: hoher, schmaler Block mit gezackten Kanten (rock mit kleinem bury)."""
    r = rot if rot is not None else rng.uniform(0, math.pi)
    return rock(b, rng, cx, cy, w / 2, d / 2, h / 2 / 0.8, top="Decke", top_share=top_share, subdiv=1, jag=0.12, bury=0.2, angular=0.15)


def slab(b, rng, cx, cy, z0, sx, sy, sz, rot=0.0, top="Decke"):
    """Liegender Deckstein als unregelmäßiger Quader."""
    c, s = math.cos(rot), math.sin(rot)
    def P(x, y, z):
        jx = rng.uniform(-0.05, 0.05) * sx; jy = rng.uniform(-0.05, 0.05) * sy
        return b.v(cx + (x + jx) * c - (y + jy) * s, cy + (x + jx) * s + (y + jy) * c, z + rng.uniform(-0.03, 0.03) * sz)
    hx, hy = sx / 2, sy / 2
    v = [P(-hx, -hy, z0), P(hx, -hy, z0), P(hx, hy, z0), P(-hx, hy, z0), P(-hx, -hy, z0 + sz), P(hx, -hy, z0 + sz), P(hx, hy, z0 + sz), P(-hx, hy, z0 + sz)]
    b.face((v[3], v[2], v[1], v[0]), "Stein_Dunkel")
    b.face((v[4], v[5], v[6], v[7]), top)
    for i in range(4): b.face((v[i], v[(i + 1) % 4], v[(i + 1) % 4 + 4], v[i + 4]), "Stein" if i % 2 else "Stein_Hell")


def mound(b, rng, cx, cy, rx, ry, h, mat="Gras", n=12):
    ring = [b.v(cx + math.cos(k / n * 6.283) * rx * rng.uniform(0.9, 1.1), cy + math.sin(k / n * 6.283) * ry * rng.uniform(0.9, 1.1), 0.0) for k in range(n)]
    mid = [b.v(cx + math.cos(k / n * 6.283) * rx * 0.6, cy + math.sin(k / n * 6.283) * ry * 0.6, h * 0.8) for k in range(n)]
    b.tube(ring, mid, mat); b.fan(mid, b.v(cx, cy, h), mat)


def fire(b, rng, R, h):
    for k in range(10):
        a = k * 2 * math.pi / 10 + rng.uniform(-0.15, 0.15)
        rock(b, rng, R * math.cos(a), R * math.sin(a), 0.1 * rng.uniform(0.9, 1.2), 0.09, 0.08, top="Decke", top_share=0.25, subdiv=1, jag=0.15, bury=0.3)
    ring = b.ring(8, R * 0.7, 0.012, 0, 0, 0.1, wave=0.85); b.fan(ring, b.v(0, 0, 0.02), "Asche")
    for k in range(5):
        a = k * 2 * math.pi / 5 + 0.4
        pole(b, (R * 0.65 * math.cos(a), R * 0.65 * math.sin(a), 0.05), (-0.1 * math.cos(a), -0.1 * math.sin(a), 0.2), 0.045, "Holz" if k % 2 else "Holz_Dunkel", n=6)
    flamme(b, rng, h)


def ancestor_pole(b, rng, cx, cy, h):
    pole(b, (cx, cy, 0.0), (cx, cy, h), 0.05, "Holz_Dunkel", n=6)
    lbox(b, cx, cy, h - 0.02, 0.13, 0.12, 0.12, "Knochen")                    # Schädel
    lbox(b, cx - 0.03, cy - 0.065, h + 0.04, 0.025, 0.01, 0.02, "Kohle"); lbox(b, cx + 0.03, cy - 0.065, h + 0.04, 0.025, 0.01, 0.02, "Kohle")
    for k in range(3):   # Federn
        a = k * 1.1 - 1.1
        p0 = Vector((cx, cy, h + 0.08)); p1 = Vector((cx + math.sin(a) * 0.08, cy + 0.02, h + 0.22 + 0.02 * k))
        b.face((b.v(*(p0 + Vector((0.012, 0, 0)))), b.v(*(p0 - Vector((0.012, 0, 0)))), b.v(*(p1 - Vector((0.02, 0, 0)))), b.v(*(p1 + Vector((0.02, 0, 0))))), "Feder" if k != 1 else "Feder_Rot")
        b.face((b.v(*(p1 + Vector((0.02, 0, 0)))), b.v(*(p1 - Vector((0.02, 0, 0)))), b.v(*(p0 - Vector((0.012, 0, 0)))), b.v(*(p0 + Vector((0.012, 0, 0))))), "Feder" if k != 1 else "Feder_Rot")
    for k in range(4):   # Schnur mit Knochen
        z = h * 0.55 - k * 0.07
        lbox(b, cx + 0.06, cy, z, 0.02, 0.02, 0.05, "Knochen")


# ----------------------------------------------------------------- Modelle
def steinkreis(b, rng):
    for k in range(10):
        a = k * 2 * math.pi / 10
        menhir(b, rng, 1.55 * math.cos(a), 1.55 * math.sin(a), 0.45, 0.28, rng.uniform(0.8, 1.05))
    fire(b, rng, 0.4, 0.45)


def monolith(b, rng):
    menhir(b, rng, 0, 0, 1.0, 0.5, 2.5, top_share=0.5)
    # Ritzzeichen: Spiralen und Striche als flache Quads auf der Vorderseite (-y)
    y = -0.27
    for k in range(5):
        z = 0.5 + k * 0.35; w = 0.18 if k % 2 else 0.26
        lbox(b, 0.0, y, z, w, 0.02, 0.03, "Ocker_Dunkel")
    for k in range(6):
        a = k / 6 * 6.283; r = 0.12
        lbox(b, math.cos(a) * r, y, 1.9 + math.sin(a) * r, 0.05, 0.02, 0.04, "Ocker")


def stonehenge(b, rng):
    for k in range(6):
        a = k * 2 * math.pi / 6; a2 = (k + 1) * 2 * math.pi / 6
        for aa in (a - 0.22, a + 0.22):
            menhir(b, rng, 1.5 * math.cos(aa), 1.5 * math.sin(aa), 0.42, 0.34, 1.05, rot=aa)
        # Sturz über den beiden Steinen
        cx, cy = 1.5 * math.cos(a), 1.5 * math.sin(a)
        slab(b, rng, cx, cy, 1.02, 0.95, 0.36, 0.3, rot=a + math.pi / 2)
    for k in range(5):   # innerer Hufeisenring kleiner Steine
        a = math.pi * 0.7 + k * 0.4
        menhir(b, rng, 0.7 * math.cos(a), 0.7 * math.sin(a), 0.25, 0.18, 0.55)
    slab(b, rng, 0.0, 0.0, 0.0, 0.7, 0.4, 0.12, rot=0.3, top="Stein_Hell")   # Altarstein


def opferstein(b, rng):
    slab(b, rng, 0.0, 0.0, 0.0, 1.2, 0.8, 0.5, rot=0.1)
    for k in range(3):   # Tragsteine darunter sichtbar
        rock(b, rng, -0.4 + k * 0.4, 0.0, 0.18, 0.3, 0.2, top=None, subdiv=1, jag=0.1, bury=0.4)
    z = 0.5
    lbox(b, -0.35, 0.1, z, 0.1, 0.05, 0.08, "Feuerstein"); pole(b, (-0.3, 0.1, z + 0.04), (-0.05, 0.25, z + 0.04), 0.014, "Holz")   # Steinbeil
    for k in range(8):   # Beeren
        a = rng.uniform(0, 6.283); r = rng.uniform(0, 0.08)
        lbox(b, 0.25 + math.cos(a) * r, -0.15 + math.sin(a) * r, z, 0.03, 0.03, 0.03, "Beere_Rot")
    for k in range(4):   # Bernstein
        lbox(b, 0.3 + k * 0.06, 0.2, z, 0.04, 0.035, 0.03, "Bernstein", rot=k)
    lbox(b, 0.0, -0.05, z, 0.14, 0.14, 0.12, "Knochen")   # Schädel
    for sx in (-1, 1):   # Pfahlfiguren links und rechts
        x = sx * 0.95
        pole(b, (x, 0.0, 0.0), (x, 0.0, 0.9), 0.06, "Holz_Dunkel", n=6)
        lbox(b, x, 0.0, 0.62, 0.14, 0.14, 0.14, "Holz"); lbox(b, x - 0.03, -0.075, 0.7, 0.03, 0.01, 0.03, "Kohle"); lbox(b, x + 0.03, -0.075, 0.7, 0.03, 0.01, 0.03, "Kohle")
        lbox(b, x, -0.075, 0.64, 0.05, 0.01, 0.02, "Ocker")
        lbox(b, x, 0.0, 0.76, 0.16, 0.16, 0.04, "Ocker_Dunkel")


def heiliges_feuer(b, rng):
    fire(b, rng, 0.55, 0.8)
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        ancestor_pole(b, rng, 1.1 * math.cos(a), 1.1 * math.sin(a), 1.1 + 0.1 * (k % 2))
    for k in range(4):   # Sitzsteine
        a = k * math.pi / 2
        rock(b, rng, 1.2 * math.cos(a), 1.2 * math.sin(a), 0.22, 0.18, 0.14, top="Decke", top_share=0.3, subdiv=1, jag=0.12, bury=0.35)


def hoehlenmalerei(b, rng):
    # Felswand: leicht geneigte Platte mit rauer Oberkante, Vorderseite bei y = -0.25 (Betrachter schaut von -y)
    W, H, D = 1.6, 1.2, 0.5
    def P(x, y, z): return b.v(x, y, z)
    back = [P(-W / 2, D / 2, 0), P(W / 2, D / 2, 0), P(W / 2 + 0.1, D / 2, H * 0.9), P(-W / 2 - 0.05, D / 2, H)]
    front = [P(-W / 2, -D / 2, 0), P(W / 2, -D / 2, 0), P(W / 2 + 0.05, -D / 2 + 0.1, H * 0.92), P(-W / 2 - 0.02, -D / 2 + 0.1, H * 0.98)]
    b.face(tuple(reversed(front)), "Fels_Wand_Hell"); b.face(tuple(back), "Fels_Wand")
    b.face((front[0], back[0], back[3], front[3]), "Fels_Wand"); b.face((back[1], front[1], front[2], back[2]), "Fels_Wand")
    b.face((front[3], back[3], back[2], front[2]), "Decke"); b.face((back[0], front[0], front[1], back[1]), "Stein_Dunkel")
    # Malerei auf der Vorderseite: flache Blöcke, 0,01 vor der Wand
    y = -D / 2 - 0.006
    def mark(x, z, w, h, mat="Ocker"):
        b.face((P(x - w / 2, y, z), P(x + w / 2, y, z), P(x + w / 2, y, z + h), P(x - w / 2, y, z + h)), mat)
        b.face((P(x - w / 2, y, z + h), P(x + w / 2, y, z + h), P(x + w / 2, y, z), P(x - w / 2, y, z)), mat)
    # Wisent (links): Rumpf, Kopf, Beine, Hörner
    mark(-0.45, 0.55, 0.5, 0.26); mark(-0.72, 0.62, 0.16, 0.18); mark(-0.78, 0.8, 0.03, 0.08, "Kohle"); mark(-0.66, 0.8, 0.03, 0.08, "Kohle")
    for x in (-0.62, -0.5, -0.36, -0.26): mark(x, 0.4, 0.05, 0.16, "Ocker_Dunkel")
    # Jäger mit Speer (Mitte): Strichmännchen
    mark(0.0, 0.42, 0.05, 0.28, "Kohle"); mark(0.0, 0.7, 0.08, 0.08, "Kohle"); mark(0.0, 0.6, 0.22, 0.03, "Kohle")
    mark(-0.03, 0.3, 0.03, 0.14, "Kohle"); mark(0.04, 0.3, 0.03, 0.14, "Kohle"); mark(0.18, 0.5, 0.03, 0.4, "Ocker_Dunkel")
    # Hirsch (rechts) und Handabdrücke
    mark(0.5, 0.5, 0.36, 0.2, "Ocker_Dunkel"); mark(0.7, 0.62, 0.1, 0.14, "Ocker_Dunkel"); mark(0.74, 0.78, 0.12, 0.03, "Ocker_Dunkel"); mark(0.72, 0.84, 0.03, 0.1, "Ocker_Dunkel")
    for x in (0.4, 0.52, 0.62): mark(x, 0.36, 0.04, 0.14, "Ocker_Dunkel")
    for (x, z) in ((-0.2, 0.95), (0.35, 0.98), (0.62, 0.3)):
        mark(x, z, 0.08, 0.08, "Ocker"); 
        for k in range(4): mark(x - 0.03 + k * 0.02, z + 0.08, 0.012, 0.05, "Ocker")
    # Boden: Fels, Feuerstelle mit Kohle
    rock(b, rng, 0.55, -0.55, 0.2, 0.16, 0.12, top="Decke", subdiv=1, jag=0.1, bury=0.4)
    ring = b.ring(7, 0.14, 0.01, -0.5, -0.55); b.fan(ring, b.v(-0.5, -0.55, 0.03), "Asche")
    lbox(b, -0.5, -0.55, 0.0, 0.08, 0.04, 0.04, "Kohle", rot=0.5)


def huenengrab(b, rng):
    mound(b, rng, 0.0, 0.0, 1.9, 1.3, 0.35)
    xs = (-0.9, -0.3, 0.3, 0.9)
    for x in xs:
        for sy in (-1, 1):
            menhir(b, rng, x, sy * 0.5, 0.45, 0.3, 0.95, rot=0.0)
    slab(b, rng, -0.6, 0.0, 0.85, 1.35, 1.3, 0.3, rot=0.05)
    slab(b, rng, 0.65, 0.0, 0.85, 1.2, 1.25, 0.28, rot=-0.04)
    # Eingangssteine am Ende
    menhir(b, rng, 1.45, 0.0, 0.3, 0.6, 0.45, rot=1.57)
    for k in range(8):   # Umfassungssteine
        a = k / 8 * 6.283
        rock(b, rng, math.cos(a) * 1.9, math.sin(a) * 1.3, 0.16, 0.13, 0.12, top="Decke", top_share=0.3, subdiv=1, jag=0.12, bury=0.4)


def menhirreihe(b, rng):
    for k in range(5):
        x = -1.4 + k * 0.7
        menhir(b, rng, x, 0.0, 0.38 + 0.03 * k, 0.28, 0.75 + 0.16 * k, rot=0.1 * k)
        rock(b, rng, x + 0.25, 0.3 * (1 if k % 2 else -1), 0.1, 0.08, 0.06, top="Decke", subdiv=1, jag=0.12, bury=0.4)


NAMES = ["Steinkreis_01", "Monolith_01", "Stonehenge_01", "Opferstein_01", "Heiliges_Feuer_01", "Hoehlenmalerei_01", "Huenengrab_01", "Menhirreihe_01"]
HEIGHT = {"Steinkreis_01": 1.05, "Monolith_01": 2.5, "Stonehenge_01": 1.33, "Opferstein_01": 0.9, "Heiliges_Feuer_01": 1.3, "Hoehlenmalerei_01": 1.2, "Huenengrab_01": 1.15, "Menhirreihe_01": 1.4}
BUILD = dict(Steinkreis_01=steinkreis, Monolith_01=monolith, Stonehenge_01=stonehenge, Opferstein_01=opferstein, Heiliges_Feuer_01=heiliges_feuer,
             Hoehlenmalerei_01=hoehlenmalerei, Huenengrab_01=huenengrab, Menhirreihe_01=menhirreihe)


def build(name, seed, season):
    rng = random.Random(seed * 13 + NAMES.index(name) * 101)
    b = Builder(MATS, "_" + season)
    BUILD[name](b, rng)
    return b.finish("%s_%s" % (name, season), SEASONS[season])


def main():
    ap = lp.default_args(argparse.ArgumentParser(), "Heilig")
    ap.add_argument("--only", default="")
    a = ap.parse_args()
    lp.new_scene()
    rows = {}
    for name in NAMES:
        if a.only and a.only not in name: continue
        objs = []
        for k, season in enumerate(ORDER):
            ob, cols = build(name, a.seed, season)
            lp.export(ob, a.out, ob.name, cols, save_blend=(k == len(ORDER) - 1))
            print(lp.stats(ob)); objs.append(ob)
        rows[name] = objs
    if a.render:
        # Vorschau 1: Sommer-Übersicht aller acht Orte, gedreht; Vorschau 2: vier Jahreszeiten von Steinkreis, Opferstein, Hünengrab
        for ob in bpy.data.objects: ob.hide_render = True
        objs = []
        for i, name in enumerate(NAMES):
            ob = rows[name][1]; ob.hide_render = False; ob.rotation_euler.z = math.radians(-20); ob.location.y = (i // 4) * 4.2; objs.append(ob)
        lp.render_row(objs, a.render_dir, "Heilig_Uebersicht", 1.6, [GROUND_S["Sommer"]] * len(objs), None,
                      gap=4.2, samples=48, dist_scale=0.72, rows=2, row_gap=4.2, elev=2.5, xoff=0.1, depth=4.2, lens=35)
        for ob in bpy.data.objects: ob.hide_render = True
        objs = []
        for i, name in enumerate(("Steinkreis_01", "Opferstein_01", "Huenengrab_01")):
            for ob in rows[name]: ob.hide_render = False; ob.rotation_euler.z = 0.0; ob.location.y = i * 4.0; objs.append(ob)
        lp.render_row(objs, a.render_dir, "Heilig_Jahreszeiten", 1.2, [GROUND_S[s] for s in ORDER] * 3, ORDER * 3,
                      gap=4.2, samples=48, dist_scale=0.62, rows=3, row_gap=4.0, elev=2.5, xoff=0.1, depth=4.0, lens=35)


if __name__ == "__main__":
    main()
