#!/usr/bin/env python3
"""Nadelbaum (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Nur Farben, keine Texturen: jede Fläche gehört zu einem Material mit einer
Grundfarbe (Rinde, Nadeln dunkel, Nadeln hell, Nadeln Unterseite). Zusätzlich
liegen dieselben Farben als Vertex-Farben im Mesh.

Maßstab (siehe unity/Docs/Modelle/README.md):
  1 Blender-/Unity-Einheit = 1 Spielfeld (Kachel). Ein Mensch im Spiel ist 0,68
  Einheiten hoch. Der prozedurale Voxel-Nadelbaum ist 2,25–2,75 Einheiten hoch,
  dieses Modell 2,6 (etwa 3,8 Menschen). Ursprung am Stammfuß, +Y ist oben in Unity.

Aufruf:  python3 nadelbaum.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy, bmesh

# ----------------------------------------------------------------- Maße
HEIGHT = 2.60          # Gesamthöhe in Einheiten (Kacheln)
TRUNK_H = 0.55         # sichtbarer Stamm bis zum ersten Kranz
TRUNK_R0 = 0.085       # Stammradius unten
TRUNK_R1 = 0.045       # Stammradius oben (unter der Spitze)
TIERS = 4              # Nadelkränze
TIER_R0 = 0.62         # Radius des untersten Kranzes (Ø 1,24 ≈ 1¼ Kacheln)
TIER_RTOP = 0.22       # Radius des obersten Kranzes
SIDES = 8              # Ecken je Kranz (zackig durch Wechsel der Radien)

# ----------------------------------------------------------------- Farben (sRGB)
COLORS = {
    "Rinde":            (0.42, 0.27, 0.14),
    "Nadeln_Dunkel":    (0.16, 0.42, 0.29),
    "Nadeln_Hell":      (0.25, 0.56, 0.36),
    "Nadeln_Unterseite":(0.11, 0.30, 0.22),
}

import lowpoly as lp

# ----------------------------------------------------------------- Geometrie
def ring(bm, n, r, z, rot, jitter, rng, rz=0.0):
    """Ring aus n Vertices; jeder zweite Punkt etwas nach innen -> zackige Kontur."""
    vs = []
    for i in range(n):
        a = rot + i * 2 * math.pi / n
        rr = r * (1.0 if i % 2 == 0 else 0.78)
        rr *= 1 + rng.uniform(-jitter, jitter)
        zz = z + rng.uniform(-rz, rz)
        vs.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), zz)))
    return vs

def skirt(bm, faces_mat, ring_vs, apex, mat):
    """Kegel aus einem Ring zu einer Spitze (Fächer von Dreiecken)."""
    n = len(ring_vs)
    for i in range(n):
        f = bm.faces.new((ring_vs[i], ring_vs[(i + 1) % n], apex))
        faces_mat.append((f, mat))

def tube(bm, faces_mat, lower, upper, mat):
    n = len(lower)
    for i in range(n):
        f = bm.faces.new((lower[i], lower[(i + 1) % n], upper[(i + 1) % n], upper[i]))
        faces_mat.append((f, mat))

def build_tree(seed):
    rng = random.Random(seed)
    bm = bmesh.new()
    faces_mat = []
    mats = list(COLORS)
    M_RINDE, M_DUNKEL, M_HELL, M_UNTEN = range(4)

    # Stamm: 6-seitig, Wurzelansatz, Verjüngung bis in die Krone hinein.
    trunk_top = TRUNK_H + (HEIGHT - TRUNK_H) * 0.55
    rings = []
    for z, r in ((0.0, TRUNK_R0 * 1.35), (0.06, TRUNK_R0), (TRUNK_H, TRUNK_R0 * 0.8), (trunk_top, TRUNK_R1)):
        rings.append(ring(bm, 6, r, z, 0.0, 0.0, rng))
    faces_mat.append((bm.faces.new(list(reversed(rings[0]))), M_RINDE))  # Boden (zeigt nach unten)
    for a, b in zip(rings, rings[1:]):
        tube(bm, faces_mat, a, b, M_RINDE)
    faces_mat.append((bm.faces.new(rings[-1]), M_RINDE))

    # Kränze: von unten nach oben, überlappend; Spitze zeigt nach oben.
    span = HEIGHT - TRUNK_H
    for t in range(TIERS):
        f = t / (TIERS - 1)
        z0 = TRUNK_H + span * (0.0 + f * 0.70)               # Unterkante des Kranzes
        tier_h = span * (0.46 - 0.12 * f)                    # Kranzhöhe, oben kürzer
        r = TIER_R0 + (TIER_RTOP - TIER_R0) * f
        rot = (t % 2) * math.pi / SIDES + rng.uniform(-0.1, 0.1)
        rim = ring(bm, SIDES, r, z0, rot, 0.06, rng, rz=0.03)
        apex = bm.verts.new((rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02), z0 + tier_h))
        skirt(bm, faces_mat, rim, apex, M_HELL if t % 2 else M_DUNKEL)
        # Unterseite: flacher Kegel nach innen/unten, dunkler.
        under = bm.verts.new((0, 0, z0 - tier_h * 0.12))
        n = len(rim)
        for i in range(n):
            fc = bm.faces.new((rim[(i + 1) % n], rim[i], under))
            faces_mat.append((fc, M_UNTEN))

    # Spitze
    z0 = TRUNK_H + span * 0.78
    rim = ring(bm, 6, TIER_RTOP * 0.55, z0, 0.0, 0.04, rng)
    apex = bm.verts.new((0, 0, HEIGHT))
    skirt(bm, faces_mat, rim, apex, M_DUNKEL)
    under = bm.verts.new((0, 0, z0 - 0.04))
    for i in range(6):
        fc = bm.faces.new((rim[(i + 1) % 6], rim[i], under)); faces_mat.append((fc, M_UNTEN))

    bm.normal_update()
    for fc, mi in faces_mat:
        fc.material_index = mi
    return bm, mats

def make_object(name, seed):
    bm, mat_names = build_tree(seed)
    return lp.finish_mesh(name, bm, mat_names, COLORS)

def main():
    a = lp.default_args(argparse.ArgumentParser(), "Baeume").parse_args()
    lp.new_scene()
    name = "Nadelbaum_%02d" % a.seed
    ob = make_object(name, a.seed)
    print(lp.stats(ob))
    lp.export(ob, a.out, name, COLORS)
    if a.render:
        lp.render(ob, a.render_dir, name, HEIGHT)

if __name__ == "__main__":
    main()
