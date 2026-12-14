#!/usr/bin/env python3
"""Pilze, Kräuter und Gras (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Modelle:
  Pilze_01   Steinpilze, drei Stück (brauner Hut, cremefarbener Stiel) – keine Jahreszeiten
  Pilze_02   Pfifferlinge, fünf gelbe Trichter – keine Jahreszeiten
  Pilze_03   Fliegenpilze, großer und kleiner (roter Hut mit weißen Punkten) – keine Jahreszeiten
  Gras_01    Grasbüschel aus Halmen                      – vier Jahreszeiten (nur Farben)
  Gras_02    Blumenwiese: Grasbüschel mit Blütenstielen  – vier Jahreszeiten (nur Farben)
  Kraut_01   Kräuterstaude: Stängel, Blätter, Blütendolden – vier Jahreszeiten (nur Farben)

Nur Farben, keine Texturen. Halme, Blätter und Blüten sind beidseitig (Rück-Flächen
mitgebaut), weil Unity Rückseiten nicht zeichnet.

Maßstab (siehe unity/Docs/Modelle/README.md): 1 Einheit = 1 Kachel, Mensch 0,68.
Voxel-Vorbilder: Pilzgruppe 0,67 breit, 0,5 hoch; Kraut 0,6 breit, 0,55 hoch; Blumen 0,56 breit.
Diese Modelle: Pilze 0,15–0,32 hoch, Gras Ø 0,5 / 0,35 hoch, Kraut Ø 0,55 / 0,45 hoch.

Aufruf:  python3 kleinpflanzen.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy, bmesh
from mathutils import Vector
import lowpoly as lp

ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]
GROUND = {"Fruehling": (0.62, 0.78, 0.40), "Sommer": (0.70, 0.78, 0.46), "Herbst": (0.72, 0.64, 0.32), "Winter": (0.93, 0.95, 0.97)}

# ----------------------------------------------------------------- Farben (sRGB)
PILZ = {
    "Stiel":              (0.92, 0.86, 0.75),
    "Lamellen":           (0.85, 0.78, 0.62),
    "Hut_Braun":          (0.56, 0.33, 0.16),
    "Hut_Braun_Hell":     (0.66, 0.42, 0.22),
    "Hut_Rot":            (0.82, 0.21, 0.17),
    "Hut_Rot_Hell":       (0.90, 0.30, 0.22),
    "Punkte":             (0.96, 0.94, 0.88),
    "Pfifferling":        (0.96, 0.78, 0.22),
    "Pfifferling_Innen":  (0.84, 0.60, 0.15),
    "Pfifferling_Stiel":  (0.90, 0.72, 0.26),
}
GRAS = {
    "Fruehling": {"Gras_Dunkel": (0.42, 0.72, 0.26), "Gras_Hell": (0.58, 0.84, 0.34), "Stiel": (0.42, 0.66, 0.26), "Bluete": (0.96, 0.95, 0.90), "Bluete_Mitte": (0.97, 0.82, 0.24)},
    "Sommer":    {"Gras_Dunkel": (0.36, 0.58, 0.19), "Gras_Hell": (0.52, 0.75, 0.28), "Stiel": (0.35, 0.60, 0.23), "Bluete": (0.91, 0.27, 0.23), "Bluete_Mitte": (0.97, 0.82, 0.24)},
    "Herbst":    {"Gras_Dunkel": (0.61, 0.54, 0.24), "Gras_Hell": (0.78, 0.69, 0.35), "Stiel": (0.63, 0.54, 0.25), "Bluete": (0.62, 0.45, 0.24), "Bluete_Mitte": (0.50, 0.36, 0.18)},
    "Winter":    {"Gras_Dunkel": (0.72, 0.68, 0.56), "Gras_Hell": (0.85, 0.81, 0.66), "Stiel": (0.70, 0.66, 0.52), "Bluete": (0.93, 0.96, 0.98), "Bluete_Mitte": (0.93, 0.96, 0.98)},
}
KRAUT = {
    "Fruehling": {"Stengel": (0.40, 0.64, 0.26), "Blatt_Dunkel": (0.33, 0.60, 0.26), "Blatt_Hell": (0.48, 0.76, 0.32), "Dolde": (0.96, 0.95, 0.90), "Dolde_Mitte": (0.97, 0.82, 0.24)},
    "Sommer":    {"Stengel": (0.36, 0.58, 0.24), "Blatt_Dunkel": (0.27, 0.52, 0.22), "Blatt_Hell": (0.42, 0.70, 0.30), "Dolde": (0.65, 0.48, 0.88), "Dolde_Mitte": (0.82, 0.72, 0.95)},
    "Herbst":    {"Stengel": (0.56, 0.48, 0.24), "Blatt_Dunkel": (0.52, 0.52, 0.22), "Blatt_Hell": (0.68, 0.64, 0.28), "Dolde": (0.55, 0.40, 0.20), "Dolde_Mitte": (0.44, 0.32, 0.16)},
    "Winter":    {"Stengel": (0.50, 0.42, 0.28), "Blatt_Dunkel": (0.62, 0.58, 0.48), "Blatt_Hell": (0.74, 0.70, 0.58), "Dolde": (0.93, 0.96, 0.98), "Dolde_Mitte": (0.93, 0.96, 0.98)},
}


# ----------------------------------------------------------------- bmesh-Helfer
class Builder:
    """Sammelt Flächen mit Materialindex; two_sided baut die Rückseite gleich mit."""
    def __init__(self, mats, suffix=""):
        self.bm = bmesh.new(); self.mats = list(mats); self.faces = []
        self.names = [m + suffix for m in self.mats]   # Materialnamen mit Jahreszeit, z. B. Gras_Hell_Winter

    def v(self, x, y, z): return self.bm.verts.new((x, y, z))

    def face(self, verts, mat, two_sided=False):
        f = self.bm.faces.new(verts); self.faces.append((f, self.mats.index(mat)))
        if two_sided:   # Rückseite mit eigenen Vertices (bmesh erlaubt keine zwei Flächen auf denselben)
            back = [self.bm.verts.new(v.co) for v in reversed(verts)]
            g = self.bm.faces.new(back); self.faces.append((g, self.mats.index(mat)))

    def ring(self, n, r, z, cx=0.0, cy=0.0, rot=0.0, wave=1.0):
        return [self.v(cx + r * (1.0 if i % 2 == 0 else wave) * math.cos(rot + i * 2 * math.pi / n),
                       cy + r * (1.0 if i % 2 == 0 else wave) * math.sin(rot + i * 2 * math.pi / n), z) for i in range(n)]

    def tube(self, a, b, mat):
        n = len(a)
        for i in range(n): self.face((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]), mat)

    def fan(self, ring_vs, apex, mat, flip=False):
        n = len(ring_vs)
        for i in range(n):
            tri = (ring_vs[(i + 1) % n], ring_vs[i], apex) if flip else (ring_vs[i], ring_vs[(i + 1) % n], apex)
            self.face(tri, mat)

    def finish(self, name, colors):
        """colors: Farben je Basisname; die Materialien bekommen den Suffix."""
        self.bm.normal_update()
        for f, mi in self.faces: f.material_index = mi
        cols = {n: colors[m] for m, n in zip(self.mats, self.names)}
        return lp.finish_mesh(name, self.bm, self.names, cols), cols


# ----------------------------------------------------------------- Pilze
def mushroom(b, rng, cx, cy, h, r_stem, R_cap, cap_h, cap_mat, cap_mat2, stem_mat, mid_r=0.68, sides=10, dots=0):
    """Hutpilz: Stiel (7-seitig), Hut als Kuppel mit Rand, flache Lamellen-Unterseite."""
    rot = rng.uniform(0, 1)
    s0 = b.ring(7, r_stem * 1.15, 0.0, cx, cy, rot)
    s1 = b.ring(7, r_stem * 0.9, h * 0.55, cx, cy, rot)
    s2 = b.ring(7, r_stem, h, cx, cy, rot)
    b.fan(s0, b.v(cx, cy, 0.0), stem_mat, flip=True)
    b.tube(s0, s1, stem_mat); b.tube(s1, s2, stem_mat)
    rim = b.ring(sides, R_cap, h - 0.004, cx, cy, rot, wave=0.94)
    mid = b.ring(sides, R_cap * mid_r, h + cap_h * 0.62, cx, cy, rot + math.pi / sides)
    apex = b.v(cx + rng.uniform(-0.004, 0.004), cy + rng.uniform(-0.004, 0.004), h + cap_h)
    # Hut: Rand -> Mitte in zwei Tönen (jede zweite Fläche heller), Kuppe
    n = sides
    for i in range(n):
        b.face((rim[i], rim[(i + 1) % n], mid[(i + 1) % n], mid[i]), cap_mat if i % 2 == 0 else cap_mat2)
    b.fan(mid, apex, cap_mat)
    # Unterseite: Rand -> Mitte (Lamellen), der Stiel endet darunter
    b.fan(rim, b.v(cx, cy, h - 0.003), "Lamellen", flip=True)
    # Punkte (Fliegenpilz): kleine flache Scheiben auf dem Hut
    for k in range(dots):
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.25, 0.85) * R_cap
        px, py = cx + d * math.cos(a), cy + d * math.sin(a)
        t = d / R_cap
        pz = h + cap_h * (1 - t * t) * 0.98 + 0.004
        pr = R_cap * rng.uniform(0.10, 0.16)
        ring = b.ring(5, pr, pz, px, py, rng.uniform(0, 1))
        b.fan(ring, b.v(px, py, pz + pr * 0.5), "Punkte")


def chanterelle(b, rng, cx, cy, h, r_stem, R, funnel_h):
    """Pfifferling: Stiel geht in einen welligen Trichter über, innen dunkler."""
    rot = rng.uniform(0, 1)
    s0 = b.ring(6, r_stem * 1.1, 0.0, cx, cy, rot)
    s1 = b.ring(6, r_stem * 0.9, h * 0.6, cx, cy, rot)
    s2 = b.ring(6, r_stem * 1.2, h, cx, cy, rot)
    b.fan(s0, b.v(cx, cy, 0.0), "Pfifferling_Stiel", flip=True)
    b.tube(s0, s1, "Pfifferling_Stiel"); b.tube(s1, s2, "Pfifferling_Stiel")
    rim = b.ring(10, R, h + funnel_h, cx + rng.uniform(-0.01, 0.01), cy + rng.uniform(-0.01, 0.01), rot, wave=0.82)
    for v in rim: v.co.z += rng.uniform(-0.012, 0.012)
    mid = b.ring(10, R * 0.55, h + funnel_h * 0.45, cx, cy, rot)
    # außen: Stielkopf -> Mitte -> Rand
    b.fan(mid, b.v(cx, cy, h), "Pfifferling", flip=True)
    b.tube(mid, rim, "Pfifferling")
    # innen: Rand -> Trichterboden
    b.fan(rim, b.v(cx, cy, h + funnel_h * 0.35), "Pfifferling_Innen", flip=True)


def pilze(kind, seed):
    rng = random.Random(seed * 7 + {"Pilze_01": 1, "Pilze_02": 2, "Pilze_03": 3}[kind])
    b = Builder(PILZ)
    if kind == "Pilze_01":      # Steinpilze
        for (cx, cy, s) in ((0.0, 0.02, 1.0), (-0.17, -0.08, 0.68), (0.14, -0.14, 0.5)):
            mushroom(b, rng, cx, cy, 0.17 * s, 0.045 * s, 0.11 * s, 0.075 * s, "Hut_Braun", "Hut_Braun_Hell", "Stiel", mid_r=0.72)
    elif kind == "Pilze_02":    # Pfifferlinge
        for k in range(5):
            a = k * 2 * math.pi / 5 + rng.uniform(-0.4, 0.4); d = rng.uniform(0.06, 0.16)
            s = rng.uniform(0.6, 1.0)
            chanterelle(b, rng, d * math.cos(a), d * math.sin(a), 0.07 * s, 0.018 * s, 0.065 * s, 0.07 * s)
    else:                       # Fliegenpilze
        mushroom(b, rng, 0.0, 0.0, 0.22, 0.04, 0.12, 0.10, "Hut_Rot", "Hut_Rot_Hell", "Stiel", mid_r=0.62, dots=9)
        mushroom(b, rng, -0.16, 0.10, 0.12, 0.028, 0.065, 0.06, "Hut_Rot", "Hut_Rot_Hell", "Stiel", mid_r=0.62, sides=8, dots=5)
    return b.finish(kind, PILZ)


# ----------------------------------------------------------------- Gras
def blade(b, rng, x, y, h, lean_dir, lean, w, mat):
    """Ein Halm: Quad unten, Dreieck oben, nach außen geneigt; beidseitig."""
    dx, dy = math.cos(lean_dir), math.sin(lean_dir)
    px, py = -dy * w, dx * w
    b0, b1 = b.v(x - px, y - py, 0), b.v(x + px, y + py, 0)
    mz = h * 0.55; ml = lean * 0.4
    m0, m1 = b.v(x - px * 0.7 + dx * ml, y - py * 0.7 + dy * ml, mz), b.v(x + px * 0.7 + dx * ml, y + py * 0.7 + dy * ml, mz)
    tip = b.v(x + dx * lean, y + dy * lean, h)
    b.face((b0, b1, m1, m0), mat, two_sided=True)
    b.face((m0, m1, tip), mat, two_sided=True)


def flower(b, rng, x, y, h, lean_dir, petal_mat, mid_mat, r=0.028):
    """Blütenstiel (3-seitig) mit sechsblättriger Blüte als flacher Fächer, beidseitig."""
    dx, dy = math.cos(lean_dir) * 0.04, math.sin(lean_dir) * 0.04
    s0 = b.ring(3, 0.006, 0.0, x, y)
    s1 = b.ring(3, 0.004, h, x + dx, y + dy)
    b.tube(s0, s1, "Stiel")
    cx, cy, cz = x + dx, y + dy, h + 0.004
    ring = b.ring(6, r, cz, cx, cy, rng.uniform(0, 1), wave=0.55)
    center = b.v(cx, cy, cz + r * 0.35)
    n = 6
    for i in range(n):
        b.face((ring[i], ring[(i + 1) % n], center), petal_mat, two_sided=True)
    # Blütenmitte: kleines Dreieck obenauf
    mr = b.ring(3, r * 0.3, cz + r * 0.36, cx, cy)
    b.face(mr, mid_mat, two_sided=True)


def gras(kind, seed, season):
    rng = random.Random(seed * 7 + {"Gras_01": 4, "Gras_02": 5}[kind])
    cols = GRAS[season]
    b = Builder(cols, "_" + season)
    n = 16 if kind == "Gras_01" else 13
    for k in range(n):
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.0, 0.14)
        x, y = d * math.cos(a), d * math.sin(a)
        h = rng.uniform(0.18, 0.34)
        blade(b, rng, x, y, h, a + rng.uniform(-0.5, 0.5), rng.uniform(0.06, 0.16), rng.uniform(0.012, 0.02),
              "Gras_Hell" if rng.random() < 0.5 else "Gras_Dunkel")
    if kind == "Gras_02":
        for k in range(4):
            a = k * 2 * math.pi / 4 + rng.uniform(-0.5, 0.5); d = rng.uniform(0.04, 0.14)
            flower(b, rng, d * math.cos(a), d * math.sin(a), rng.uniform(0.22, 0.34), a, "Bluete", "Bluete_Mitte")
    return b.finish("%s_%s" % (kind, season), cols)


# ----------------------------------------------------------------- Kraut
def leaf(b, x, y, z, direction, length, width, tilt, mat):
    """Blatt als Raute (vier Ecken), leicht angehoben, beidseitig."""
    dx, dy = math.cos(direction), math.sin(direction)
    px, py = -dy, dx
    base = b.v(x, y, z)
    mid_l = b.v(x + dx * length * 0.45 - px * width, y + dy * length * 0.45 - py * width, z + length * tilt * 0.5)
    mid_r = b.v(x + dx * length * 0.45 + px * width, y + dy * length * 0.45 + py * width, z + length * tilt * 0.5)
    tip = b.v(x + dx * length, y + dy * length, z + length * tilt)
    b.face((base, mid_r, tip, mid_l), mat, two_sided=True)


def kraut(seed, season):
    rng = random.Random(seed * 7 + 6)
    cols = KRAUT[season]
    b = Builder(cols, "_" + season)
    stems = 7
    for k in range(stems):
        a = k * 2 * math.pi / stems + rng.uniform(-0.3, 0.3)
        tilt = rng.uniform(0.25, 0.55)
        h = rng.uniform(0.30, 0.45)
        d = Vector((math.cos(a) * math.sin(tilt), math.sin(a) * math.sin(tilt), math.cos(tilt)))
        top = d * h
        s0 = b.ring(3, 0.008, 0.0, 0, 0)
        s1 = b.ring(3, 0.005, top.z, top.x, top.y)
        b.tube(s0, s1, "Stengel")
        # Blätter paarweise am Stängel
        for j in range(3):
            t = 0.3 + j * 0.22
            p = d * (h * t)
            for side in (-1, 1):
                leaf(b, p.x, p.y, p.z, a + side * rng.uniform(0.9, 1.4), rng.uniform(0.07, 0.11), rng.uniform(0.018, 0.028),
                     rng.uniform(0.2, 0.5), "Blatt_Hell" if rng.random() < 0.5 else "Blatt_Dunkel")
        # Blütendolde: flacher Fächer mit Mitte
        ring = b.ring(7, rng.uniform(0.028, 0.04), top.z + 0.01, top.x, top.y, rng.uniform(0, 1), wave=0.75)
        center = b.v(top.x, top.y, top.z + 0.022)
        for i in range(7):
            b.face((ring[i], ring[(i + 1) % 7], center), "Dolde", two_sided=True)
        mr = b.ring(3, 0.01, top.z + 0.024, top.x, top.y)
        b.face(mr, "Dolde_Mitte", two_sided=True)
    # Bodenrosette: 6 größere Blätter flach am Boden
    for k in range(6):
        a = k * 2 * math.pi / 6 + rng.uniform(-0.3, 0.3)
        leaf(b, 0, 0, 0.005, a, rng.uniform(0.14, 0.20), rng.uniform(0.03, 0.045), rng.uniform(0.15, 0.35), "Blatt_Dunkel")
    return b.finish("Kraut_01_%s" % season, cols)


# ----------------------------------------------------------------- main
def main():
    a = lp.default_args(argparse.ArgumentParser(), "Pflanzen").parse_args()
    lp.new_scene()
    # Pilze (ohne Jahreszeiten)
    pilz_objs = []
    for kind in ("Pilze_01", "Pilze_02", "Pilze_03"):
        ob, colors = pilze(kind, a.seed)
        lp.export(ob, a.out, kind, colors, save_blend=True)
        print(lp.stats(ob)); pilz_objs.append(ob)
    # Gras und Kraut (vier Jahreszeiten)
    rows = []
    for kind in ("Gras_01", "Gras_02", "Kraut_01"):
        objs = []
        for k, season in enumerate(ORDER):
            ob, colors = kraut(a.seed, season) if kind == "Kraut_01" else gras(kind, a.seed, season)
            lp.export(ob, a.out, ob.name, colors, save_blend=(k == len(ORDER) - 1))
            print(lp.stats(ob)); objs.append(ob)
        rows.append(objs)
    if a.render:
        for ob in pilz_objs + sum(rows, []): ob.hide_render = True
        for ob in pilz_objs: ob.hide_render = False
        lp.render_row(pilz_objs, a.render_dir, "Pilze_Uebersicht", 0.32, [GROUND["Sommer"]] * 3, gap=0.7, dist_scale=0.75)
        lp.new_scene()
        objs2 = []
        for i, r in enumerate(rows):
            for k, season in enumerate(ORDER):
                ob, colors = kraut(a.seed, season) if i == 2 else gras(("Gras_01", "Gras_02")[i], a.seed, season)
                ob.location.y += 0.9 * i; objs2.append(ob)
        lp.render_row(objs2, a.render_dir, "Gras_Kraut_Jahreszeiten", 0.45, [GROUND[s] for s in ORDER] * 3, ORDER * 3,
                      gap=0.8, dist_scale=0.85, rows=3, row_gap=0.9)


if __name__ == "__main__":
    main()
