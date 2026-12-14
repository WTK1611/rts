#!/usr/bin/env python3
"""Mammutbaum (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Nur Farben, keine Texturen. Der Stamm ist 8-seitig mit Wurzelflare und zwei
Rindentönen im Wechsel (geriffelte Rinde). Das Grün sitzt in zackigen Polstern,
die auf kurzen Aststummeln rund um den Stamm hängen, darüber eine Spitze.

Maßstab (siehe unity/Docs/Modelle/README.md):
  1 Einheit = 1 Kachel. Mensch 0,68. Der Voxel-Mammutbaum ist ~5,5 hoch und bis
  Ø 2,67 breit; dieses Modell ist 5,4 hoch (≈ 8 Menschen, doppelt so hoch wie
  der Nadelbaum), Stamm Ø 0,8 am Fuß, Krone Ø ≈ 2,4. Ursprung am Stammfuß.

Jahreszeiten nur über Farben (gleiche Geometrie): das obere Drittel jedes
Polsters ist "Nadeln_Spitze" – Frühling helle Maitriebe, Sommer Kranzfarbe,
Herbst olive, Winter Schnee. Im Winter ist auch die Baumspitze Schnee.

Aufruf:  python3 mammutbaum.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy, bmesh
import lowpoly as lp
from nadelbaum import ring, skirt, tube

# ----------------------------------------------------------------- Maße
HEIGHT = 5.40          # Gesamthöhe (Kacheln)
TRUNK_TOP = 4.95       # Stamm endet unter der Spitze
TRUNK_R0 = 0.40        # Stammradius am Fuß (Ø 0,8)
TRUNK_R1 = 0.11        # Stammradius oben
FLARE = 1.45           # Wurzelflare: Faktor am Boden
SIDES = 8              # Stammkanten (jede zweite Rinde dunkel -> Riffelung)
PADS = 20              # Nadelpolster
PAD_Z0, PAD_Z1 = 1.95, 4.80   # Höhenbereich der Polster
PAD_R0, PAD_R1 = 0.66, 0.30   # Polsterradius unten / oben
PAD_SIDES = 7

# ----------------------------------------------------------------- Farben (sRGB) je Jahreszeit
SEASONS = {
    "Sommer": {
        "Rinde":            (0.76, 0.42, 0.18),
        "Rinde_Dunkel":     (0.58, 0.30, 0.12),
        "Nadeln_Dunkel":    (0.17, 0.44, 0.24),
        "Nadeln_Hell":      (0.30, 0.60, 0.28),
        "Nadeln_Unterseite":(0.11, 0.30, 0.18),
        "Nadeln_Spitze":    (0.30, 0.60, 0.28),
    },
    "Fruehling": {
        "Rinde":            (0.78, 0.44, 0.20),
        "Rinde_Dunkel":     (0.60, 0.32, 0.14),
        "Nadeln_Dunkel":    (0.19, 0.47, 0.24),
        "Nadeln_Hell":      (0.34, 0.63, 0.28),
        "Nadeln_Unterseite":(0.12, 0.32, 0.18),
        "Nadeln_Spitze":    (0.64, 0.84, 0.36),
    },
    "Herbst": {
        "Rinde":            (0.72, 0.38, 0.16),
        "Rinde_Dunkel":     (0.54, 0.27, 0.11),
        "Nadeln_Dunkel":    (0.17, 0.40, 0.22),
        "Nadeln_Hell":      (0.32, 0.53, 0.24),
        "Nadeln_Unterseite":(0.11, 0.27, 0.16),
        "Nadeln_Spitze":    (0.46, 0.57, 0.22),
    },
    "Winter": {
        "Rinde":            (0.60, 0.36, 0.20),
        "Rinde_Dunkel":     (0.44, 0.25, 0.13),
        "Nadeln_Dunkel":    (0.12, 0.34, 0.27),
        "Nadeln_Hell":      (0.19, 0.45, 0.32),
        "Nadeln_Unterseite":(0.08, 0.23, 0.20),
        "Nadeln_Spitze":    (0.93, 0.96, 0.98),
    },
}
GROUND = {"Fruehling": (0.62, 0.78, 0.40), "Sommer": (0.70, 0.78, 0.46), "Herbst": (0.72, 0.64, 0.32), "Winter": (0.93, 0.95, 0.97)}
ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]
M_RINDE, M_RINDE_D, M_DUNKEL, M_HELL, M_UNTEN, M_SPITZE = range(6)


def trunk_radius(z):
    """Radius des Stamms in Höhe z: Flare am Fuß, danach sanfte Verjüngung."""
    t = min(1.0, max(0.0, z / TRUNK_TOP))
    r = TRUNK_R0 + (TRUNK_R1 - TRUNK_R0) * (t ** 0.85)
    if z < 0.45:
        r *= 1 + (FLARE - 1) * ((0.45 - z) / 0.45) ** 1.6
    return r


def pad(bm, faces_mat, cx, cy, z0, r, h, rot, rng, dark):
    """Ein zackiges, gewölbtes Nadelpolster: Rand, breiter Bauch (Kranzfarbe), Kuppe (Spitze), dunkle Unterseite."""
    rim = ring(bm, PAD_SIDES, r, z0, rot, 0.08, rng, rz=0.03)
    for v in rim:
        v.co.x += cx; v.co.y += cy
    ax, ay = cx + rng.uniform(-0.04, 0.04), cy + rng.uniform(-0.04, 0.04)
    apex = bm.verts.new((ax, ay, z0 + h))
    # Bauchring: bei 55 % der Höhe noch 68 % des Radius -> runde statt kegelige Silhouette
    mid = [bm.verts.new((v.co.x + (ax - v.co.x) * 0.32, v.co.y + (ay - v.co.y) * 0.32, v.co.z + h * 0.55)) for v in rim]
    tube(bm, faces_mat, rim, mid, M_DUNKEL if dark else M_HELL)
    skirt(bm, faces_mat, mid, apex, M_SPITZE)
    under = bm.verts.new((cx, cy, z0 - h * 0.25))
    n = len(rim)
    for i in range(n):
        f = bm.faces.new((rim[(i + 1) % n], rim[i], under))
        faces_mat.append((f, M_UNTEN))


def build_tree(seed):
    rng = random.Random(seed)
    bm = bmesh.new()
    faces_mat = []

    # Stamm: 8-seitig, Ringe mit Flare; jede zweite Seitenfläche dunkler (Riffelung).
    zs = [0.0, 0.10, 0.25, 0.45, 0.9, 1.6, 2.4, 3.3, 4.2, TRUNK_TOP]
    rings = []
    for z in zs:
        r = trunk_radius(z)
        vs = []
        for i in range(SIDES):
            a = i * 2 * math.pi / SIDES
            rr = r * (1.0 if i % 2 == 0 else 0.90)          # Rippen und Rillen
            if z < 0.5:
                rr *= 1 + 0.10 * (i % 2 == 0) * (0.5 - z) / 0.5  # Wurzelrippen am Fuß
            vs.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), z)))
        rings.append(vs)
    faces_mat.append((bm.faces.new(list(reversed(rings[0]))), M_RINDE_D))
    for a, b in zip(rings, rings[1:]):
        n = len(a)
        for i in range(n):
            f = bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
            faces_mat.append((f, M_RINDE if i % 2 == 0 else M_RINDE_D))
    faces_mat.append((bm.faces.new(rings[-1]), M_RINDE_D))

    # Wurzelkeile: 5 kurze, flache Keile am Fuß.
    for k in range(5):
        a = k * 2 * math.pi / 5 + rng.uniform(-0.2, 0.2)
        r0 = trunk_radius(0.0) * 0.92
        L = rng.uniform(0.30, 0.42)
        w = 0.11
        base_in = (r0 * math.cos(a), r0 * math.sin(a))
        tip = ((r0 + L) * math.cos(a), (r0 + L) * math.sin(a), 0.0)
        px, py = -math.sin(a) * w, math.cos(a) * w
        v0 = bm.verts.new((base_in[0] + px, base_in[1] + py, 0.0))
        v1 = bm.verts.new((base_in[0] - px, base_in[1] - py, 0.0))
        v2 = bm.verts.new((base_in[0] * 0.98, base_in[1] * 0.98, 0.34))
        v3 = bm.verts.new(tip)
        for tri in ((v0, v3, v2), (v3, v1, v2), (v1, v3, v0)):
            faces_mat.append((bm.faces.new(tri), M_RINDE_D if k % 2 else M_RINDE))

    # Nadelpolster: spiralig um den Stamm, unten groß und weit außen, oben klein und eng.
    golden = math.pi * (3 - math.sqrt(5))
    rot0 = rng.uniform(0, math.pi)
    for k in range(PADS):
        f = k / (PADS - 1)
        z = PAD_Z0 + (PAD_Z1 - PAD_Z0) * f + rng.uniform(-0.05, 0.05)
        r = PAD_R0 + (PAD_R1 - PAD_R0) * f
        a = rot0 + k * golden
        d = trunk_radius(z) * 0.5 + r * 0.72         # Abstand Polstermitte von der Achse (Polster überlappen den Stamm)
        cx, cy = d * math.cos(a), d * math.sin(a)
        h = r * (0.80 - 0.15 * f)
        # Aststummel vom Stamm zur Polstermitte (4-seitig, dunkle Rinde)
        inner = ring(bm, 4, 0.045, z - 0.05, a, 0.0, rng)
        outer = ring(bm, 4, 0.03, z + 0.05, a, 0.0, rng)
        for v in inner:
            v.co.x += trunk_radius(z) * 0.4 * math.cos(a); v.co.y += trunk_radius(z) * 0.4 * math.sin(a)
        for v in outer:
            v.co.x += cx; v.co.y += cy
        tube(bm, faces_mat, inner, outer, M_RINDE_D)
        pad(bm, faces_mat, cx, cy, z - h * 0.4, r, h, rng.uniform(0, math.pi), rng, dark=(k % 2 == 0))

    # Spitze: zwei Polster übereinander um die Achse, darüber Kegel bis HEIGHT.
    pad(bm, faces_mat, 0, 0, PAD_Z1 - 0.12, 0.40, 0.36, 0.2, rng, dark=True)
    rim = ring(bm, 6, 0.22, PAD_Z1 + 0.10, 0.0, 0.05, rng)
    apex = bm.verts.new((0, 0, HEIGHT))
    skirt(bm, faces_mat, rim, apex, M_SPITZE)
    under = bm.verts.new((0, 0, PAD_Z1 + 0.02))
    for i in range(6):
        fc = bm.faces.new((rim[(i + 1) % 6], rim[i], under)); faces_mat.append((fc, M_UNTEN))

    bm.normal_update()
    for fc, mi in faces_mat:
        fc.material_index = mi
    return bm, list(SEASONS["Sommer"])


def make_object(name, seed, season):
    bm, mat_names = build_tree(seed)
    colors = {f"{m}_{season}": rgb for m, rgb in SEASONS[season].items()}
    return lp.finish_mesh(name, bm, [f"{m}_{season}" for m in mat_names], colors), colors


def main():
    a = lp.default_args(argparse.ArgumentParser(), "Baeume").parse_args()
    lp.new_scene()
    objs = []
    for k, season in enumerate(ORDER):
        name = "Mammutbaum_%02d_%s" % (a.seed, season)
        ob, colors = make_object(name, a.seed, season)
        print(lp.stats(ob))
        lp.export(ob, a.out, name, colors, save_blend=(k == len(ORDER) - 1))
        objs.append(ob)
    if a.render:
        lp.render_row(objs, a.render_dir, "Mammutbaum_%02d_Jahreszeiten" % a.seed, HEIGHT,
                      [GROUND[s] for s in ORDER], ORDER, gap=3.0, dist_scale=1.3)


if __name__ == "__main__":
    main()
