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

# ----------------------------------------------------------------- Farben (sRGB) je Jahreszeit
# Gleiche Geometrie, nur die Farben wechseln. "Nadeln_Spitze" ist die obere Zone jedes Kranzes:
# Frühling hellgrüne Maitriebe, Sommer wie der Kranz, Herbst leicht olive, Winter Schnee.
# "Nadeln_*_Oben" ist die Zone darunter: sonst Kranzfarbe, im Winter ebenfalls Schnee.
SEASONS = {
    "Sommer": {
        "Rinde":            (0.42, 0.27, 0.14),
        "Nadeln_Dunkel":    (0.16, 0.42, 0.29),
        "Nadeln_Hell":      (0.25, 0.56, 0.36),
        "Nadeln_Unterseite":(0.11, 0.30, 0.22),
        "Nadeln_Spitze":    (0.25, 0.56, 0.36),
        "Nadeln_Dunkel_Oben":(0.16, 0.42, 0.29),
        "Nadeln_Hell_Oben":  (0.25, 0.56, 0.36),
    },
    "Fruehling": {
        "Rinde":            (0.44, 0.29, 0.16),
        "Nadeln_Dunkel":    (0.18, 0.45, 0.28),
        "Nadeln_Hell":      (0.30, 0.60, 0.34),
        "Nadeln_Unterseite":(0.12, 0.32, 0.21),
        "Nadeln_Spitze":    (0.62, 0.82, 0.38),
        "Nadeln_Dunkel_Oben":(0.18, 0.45, 0.28),
        "Nadeln_Hell_Oben":  (0.3, 0.6, 0.34),
    },
    "Herbst": {
        "Rinde":            (0.40, 0.25, 0.13),
        "Nadeln_Dunkel":    (0.16, 0.38, 0.25),
        "Nadeln_Hell":      (0.30, 0.50, 0.28),
        "Nadeln_Unterseite":(0.11, 0.27, 0.19),
        "Nadeln_Spitze":    (0.42, 0.55, 0.24),
        "Nadeln_Dunkel_Oben":(0.16, 0.38, 0.25),
        "Nadeln_Hell_Oben":  (0.3, 0.5, 0.28),
    },
    "Winter": {
        "Rinde":            (0.34, 0.24, 0.16),
        "Nadeln_Dunkel":    (0.12, 0.33, 0.30),
        "Nadeln_Hell":      (0.18, 0.43, 0.36),
        "Nadeln_Unterseite":(0.08, 0.23, 0.22),
        "Nadeln_Spitze":    (0.93, 0.96, 0.98),
        "Nadeln_Dunkel_Oben":(0.93, 0.96, 0.98),
        "Nadeln_Hell_Oben":  (0.93, 0.96, 0.98),
    },
}
COLORS = SEASONS["Sommer"]
GROUND = {"Fruehling": (0.62, 0.78, 0.40), "Sommer": (0.70, 0.78, 0.46), "Herbst": (0.72, 0.64, 0.32), "Winter": (0.93, 0.95, 0.97)}
ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]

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
    M_RINDE, M_DUNKEL, M_HELL, M_UNTEN, M_SPITZE, M_DUNKEL_OBEN, M_HELL_OBEN = range(7)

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
        ax, ay = rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02)
        apex = bm.verts.new((ax, ay, z0 + tier_h))
        # Drei Zonen je Kranz. Der nächste Kranz überdeckt die obere Hälfte, sichtbar bleibt
        # 0–50 %: Rand (0–12 %) immer Kranzfarbe, "Oben" (12–28 %) im Winter Schnee,
        # "Spitze" (ab 28 %) Maitriebe im Frühling, Schnee im Winter.
        def between(v, t):
            return bm.verts.new((v.co.x + (ax - v.co.x) * t, v.co.y + (ay - v.co.y) * t,
                                 v.co.z + (z0 + tier_h - v.co.z) * t))
        mid1 = [between(v, 0.12) for v in rim]
        mid2 = [between(v, 0.28) for v in rim]
        dark = t % 2 == 0
        tube(bm, faces_mat, rim, mid1, M_DUNKEL if dark else M_HELL)
        tube(bm, faces_mat, mid1, mid2, M_DUNKEL_OBEN if dark else M_HELL_OBEN)
        skirt(bm, faces_mat, mid2, apex, M_SPITZE)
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
    skirt(bm, faces_mat, rim, apex, M_SPITZE)
    under = bm.verts.new((0, 0, z0 - 0.04))
    for i in range(6):
        fc = bm.faces.new((rim[(i + 1) % 6], rim[i], under)); faces_mat.append((fc, M_UNTEN))

    # Varianten (seed > 1): schlanker und höher oder breiter und gedrungener, leicht geneigte Spitze
    if seed != 1:
        v_rng = random.Random(seed * 7919)
        hs, rs = v_rng.uniform(0.88, 1.18), v_rng.uniform(0.85, 1.12)
        if hs > 1.0: rs = min(rs, 0.95)
        lean = v_rng.uniform(-0.05, 0.05)
        for v in bm.verts:
            v.co.x = v.co.x * rs + v.co.z * lean; v.co.y *= rs; v.co.z *= hs
    bm.normal_update()
    for fc, mi in faces_mat:
        fc.material_index = mi
    return bm, mats

def make_object(name, seed, season="Sommer"):
    """Objekt für eine Jahreszeit; Materialnamen tragen die Jahreszeit (z. B. Rinde_Winter)."""
    bm, mat_names = build_tree(seed)
    colors = {f"{m}_{season}": rgb for m, rgb in SEASONS[season].items()}
    return lp.finish_mesh(name, bm, [f"{m}_{season}" for m in mat_names], colors), colors

def main():
    a = lp.default_args(argparse.ArgumentParser(), "Baeume").parse_args()
    lp.new_scene()
    objs = []
    for k, season in enumerate(ORDER):
        name = "Nadelbaum_%02d_%s" % (a.seed, season)
        ob, colors = make_object(name, a.seed, season)
        print(lp.stats(ob))
        lp.export(ob, a.out, name, colors, save_blend=(k == len(ORDER) - 1))
        objs.append(ob)
    if a.render:
        lp.render_row(objs, a.render_dir, "Nadelbaum_%02d_Jahreszeiten" % a.seed, HEIGHT,
                      [GROUND[s] for s in ORDER], [s for s in ORDER])

if __name__ == "__main__":
    main()
