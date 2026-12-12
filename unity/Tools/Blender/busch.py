#!/usr/bin/env python3
"""Büsche (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Drei Modelle aus einem Skript (ein Strauch trägt nur eine Beerensorte):
  Busch_01          einfacher Strauch (Laub, im Frühling einzelne Blüten-Facetten)
  Beerenstrauch_01  rote Beeren: Frühling Blüten, Sommer Himbeeren, Herbst dunkelrote
                    Hagebutten, Winter kahle Zweige mit Schnee und ein paar Hagebutten.
  Beerenstrauch_02  blaue Beeren (Heidelbeere): Frühling Blüten, Sommer blau, Herbst
                    dunkelblau, Winter kahl mit Schnee.

Nur Farben, keine Texturen. Das Laub ist eine Vereinigung facettierter Ikosaeder-Kugeln,
nach Flächenneigung gefärbt (oben hell, unten dunkel). Beeren sind kleine Ikosaeder.

Maßstab (siehe unity/Docs/Modelle/README.md): 1 Einheit = 1 Kachel, Mensch 0,68.
Der Voxel-Busch ist bis 1,0 breit und 0,75 hoch; diese Modelle sind Ø ≈ 0,9 und 0,6 hoch
(kniehoch bis hüfthoch am Menschen). Ursprung am Boden.

Aufruf:  python3 busch.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy
from mathutils import Vector
import lowpoly as lp

# ----------------------------------------------------------------- Maße
H = 0.60            # Gesamthöhe

# ----------------------------------------------------------------- Farben (sRGB) je Jahreszeit
SEASONS = {
    "Fruehling": {
        "Zweig":          (0.40, 0.28, 0.16),
        "Laub_Dunkel":    (0.36, 0.62, 0.24),
        "Laub_Hell":      (0.52, 0.78, 0.30),
        "Laub_Unterseite":(0.26, 0.48, 0.19),
        "Laub_Akzent":    (0.95, 0.76, 0.84),   # Blüten-Facetten (rosa)
        "Schnee":         (0.93, 0.96, 0.98),
    },
    "Sommer": {
        "Zweig":          (0.40, 0.28, 0.16),
        "Laub_Dunkel":    (0.24, 0.49, 0.21),
        "Laub_Hell":      (0.40, 0.66, 0.25),
        "Laub_Unterseite":(0.17, 0.36, 0.15),
        "Laub_Akzent":    (0.47, 0.72, 0.26),
        "Schnee":         (0.93, 0.96, 0.98),
    },
    "Herbst": {
        "Zweig":          (0.38, 0.26, 0.15),
        "Laub_Dunkel":    (0.66, 0.35, 0.16),
        "Laub_Hell":      (0.80, 0.50, 0.20),
        "Laub_Unterseite":(0.48, 0.26, 0.12),
        "Laub_Akzent":    (0.84, 0.26, 0.12),
        "Schnee":         (0.93, 0.96, 0.98),
    },
    "Winter": {
        "Zweig":          (0.34, 0.24, 0.16),
        "Laub_Dunkel":    (0.24, 0.49, 0.21),
        "Laub_Hell":      (0.40, 0.66, 0.25),
        "Laub_Unterseite":(0.17, 0.36, 0.15),
        "Laub_Akzent":    (0.47, 0.72, 0.26),
        "Schnee":         (0.93, 0.96, 0.98),
    },
}
# Beerenfarbe je Sorte und Jahreszeit (Frühling: Blüten statt Beeren)
BERRY = {
    "rot":  {"Fruehling": (0.97, 0.95, 0.92), "Sommer": (0.84, 0.16, 0.22), "Herbst": (0.62, 0.10, 0.14), "Winter": (0.62, 0.10, 0.14)},
    "blau": {"Fruehling": (0.98, 0.92, 0.95), "Sommer": (0.26, 0.30, 0.60), "Herbst": (0.18, 0.20, 0.46), "Winter": (0.18, 0.20, 0.46)},
}
KINDS = {"Busch_01": None, "Beerenstrauch_01": "rot", "Beerenstrauch_02": "blau"}
# Form je Modell: der rote Strauch (Himbeere) wächst hoch und aufrecht aus langen Ruten,
# der blaue (Heidelbeere) bleibt niedrig, breit und dicht; der Busch liegt dazwischen.
SHAPE = {
    "Busch_01":         dict(r=0.44, z0=0.34, squash=0.88, side=5, twigs=7, twig_len=1.0, berries=0,  berry_r=0.032),
    "Beerenstrauch_01": dict(r=0.40, z0=0.42, squash=1.00, side=4, twigs=9, twig_len=1.15, berries=18, berry_r=0.034),
    "Beerenstrauch_02": dict(r=0.50, z0=0.24, squash=0.62, side=6, twigs=6, twig_len=0.8,  berries=22, berry_r=0.026),
}
GROUND = {"Fruehling": (0.62, 0.78, 0.40), "Sommer": (0.70, 0.78, 0.46), "Herbst": (0.72, 0.64, 0.32), "Winter": (0.93, 0.95, 0.97)}
ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]


def mat(name):
    return lp.make_material(name, SEASONS["Sommer"].get(name, BERRY["rot" if name == "Beere_Rot" else "blau"]["Sommer"]))


def cone(name, r1, r2, depth, segs, loc, rot):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name
    return o


def twigs(rng, sh):
    n, lf = sh["twigs"], sh["twig_len"]
    """Zweige vom Boden schräg nach außen/oben; liefert Objekt und Spitzen für Schnee."""
    objs, tips = [], []
    for k in range(n):
        a = k * 2 * math.pi / n + rng.uniform(-0.3, 0.3)
        tilt = rng.uniform(0.35, 0.75)
        L = rng.uniform(0.34, 0.50) * lf
        base = Vector((rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05), 0.0))
        d = Vector((math.cos(a) * math.sin(tilt), math.sin(a) * math.sin(tilt), math.cos(tilt)))
        mid = base + d * (L / 2)
        rot = d.to_track_quat("Z", "Y").to_euler()
        objs.append(cone("Zweig", 0.022, 0.008, L, 5, mid, rot))
        tip = base + d * L
        tips.append(tip)
        # ein Seitenzweig je Hauptzweig
        a2 = a + rng.uniform(-1.2, 1.2)
        d2 = Vector((math.cos(a2) * 0.7, math.sin(a2) * 0.7, 0.75)).normalized()
        L2 = L * 0.45
        p0 = base + d * (L * rng.uniform(0.45, 0.7))
        objs.append(cone("Zweig", 0.012, 0.005, L2, 4, p0 + d2 * (L2 / 2), d2.to_track_quat("Z", "Y").to_euler()))
        tips.append(p0 + d2 * L2)
    ob = lp.join(objs)
    ob.data.materials.clear(); ob.data.materials.append(mat("Zweig"))
    return ob, tips


def blob(r, loc, rng, squash):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r, location=loc)
    o = bpy.context.object; o.name = "Laub"
    o.scale = (1 + rng.uniform(-0.1, 0.15), 1 + rng.uniform(-0.1, 0.15), squash + rng.uniform(-0.06, 0.06))
    o.rotation_euler = (rng.uniform(0, 1), rng.uniform(0, 1), rng.uniform(0, 3))
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return o


def foliage(rng, accent, sh):
    R, z0, sq, side = sh["r"], sh["z0"], sh["squash"], sh["side"]
    """Laub: Hauptkugel plus 5 Seitenkugeln, vereinigt und nach Neigung gefärbt."""
    blobs = [blob(R * 0.74, (0, 0, z0), rng, sq)]
    for k in range(side):
        a = k * 2 * math.pi / side + rng.uniform(-0.3, 0.3)
        d = R * rng.uniform(0.42, 0.55)
        blobs.append(blob(R * rng.uniform(0.42, 0.52), (math.cos(a) * d, math.sin(a) * d, z0 * rng.uniform(0.6, 0.95)), rng, sq * 0.95))
    c = lp.boolean_union(blobs[0], blobs[1:])
    c.data.materials.clear()
    for n in ("Laub_Dunkel", "Laub_Hell", "Laub_Unterseite", "Laub_Akzent"):
        c.data.materials.append(mat(n))
    for p in c.data.polygons:
        nz = p.normal.z
        if nz < -0.3: p.material_index = 2
        elif nz > 0.0 and rng.random() < accent: p.material_index = 3
        elif (nz > 0.45 and rng.random() < 0.8) or (nz > 0.05 and rng.random() < 0.45): p.material_index = 1
        else: p.material_index = 0
    return c


def berries(rng, crown_ob, n, br, mname):
    """Beeren als Ikosaeder auf nach oben/außen zeigenden Laubflächen (eine Sorte je Strauch)."""
    cands = [p for p in crown_ob.data.polygons if p.normal.z > -0.05]
    rng.shuffle(cands)
    objs = []
    for p in cands[:n]:
        pos = crown_ob.matrix_world @ (p.center + p.normal * br * 0.55)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=0, radius=br * rng.uniform(0.85, 1.15), location=pos)
        o = bpy.context.object; o.name = "Beere"
        o.rotation_euler = (rng.uniform(0, 3), rng.uniform(0, 3), 0)
        bpy.ops.object.transform_apply(rotation=True)
        o.data.materials.append(mat(mname))
        objs.append(o)
    return lp.join(objs) if objs else None


def snow(rng, tips):
    objs = []
    for t in tips:
        if rng.random() < 0.75:
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=rng.uniform(0.045, 0.065), location=t + Vector((0, 0, 0.01)))
            o = bpy.context.object; o.scale = (1, 1, 0.45); bpy.ops.object.transform_apply(scale=True)
            o.data.materials.append(mat("Schnee")); objs.append(o)
    # Schneehaufen am Fuß
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.16, location=(0, 0, 0.04))
    o = bpy.context.object; o.scale = (1.2, 1.2, 0.3); bpy.ops.object.transform_apply(scale=True)
    o.data.materials.append(mat("Schnee")); objs.append(o)
    return lp.join(objs)


def winter_berries(rng, tips, n=5):
    objs = []
    for t in rng.sample(tips, min(n, len(tips))):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=0, radius=0.03, location=t + Vector((rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03), -0.04)))
        o = bpy.context.object; o.data.materials.append(mat("Beere_Rot")); objs.append(o)
    return lp.join(objs)


def build(name, seed, season):
    """name: Busch_01, Beerenstrauch_01 (rot) oder Beerenstrauch_02 (blau). Gleicher Seed = gleiche Zweige."""
    sorte, sh = KINDS[name], SHAPE[name]
    rng = random.Random(seed * 10 + list(KINDS).index(name))
    tw, tips = twigs(rng, sh)
    parts = [tw]
    if season == "Winter":
        parts.append(snow(rng, tips))
        if sorte == "rot":
            parts.append(winter_berries(rng, tips))
    else:
        accent = 0.14 if season == "Fruehling" else 0.10
        fo = foliage(rng, accent, sh)
        parts.append(fo)
        if sorte:
            b = berries(rng, fo, sh["berries"], sh["berry_r"], "Beere_Rot" if sorte == "rot" else "Beere_Blau")
            if b: parts.append(b)
    ob = lp.join(parts)
    ob.name = "%s_%s" % (name, season)
    ob.data.name = ob.name
    ob.data.shade_flat()
    colors = {}
    for i, m in enumerate(ob.data.materials):
        base = m.name.split(".")[0]
        rgb = BERRY[sorte][season] if base.startswith("Beere") else SEASONS[season][base]
        colors[f"{base}_{season}"] = rgb
        ob.data.materials[i] = lp.make_material(f"{base}_{season}", rgb)
    lp.paint_vertex_colors(ob, colors)
    return ob, colors


def main():
    a = lp.default_args(argparse.ArgumentParser(), "Pflanzen").parse_args()
    lp.new_scene()
    rows = []
    for name in KINDS:
        objs = []
        for k, season in enumerate(ORDER):
            ob, colors = build(name, a.seed, season)
            lp.export(ob, a.out, ob.name, colors, save_blend=(k == len(ORDER) - 1))
            print(lp.stats(ob))
            objs.append(ob)
        rows.append(objs)
    if a.render:
        # drei Reihen in einem Bild: vorn Beerenstrauch rot, Mitte blau, hinten Busch
        order = [rows[1], rows[2], rows[0]]
        for i, r in enumerate(order):
            for ob in r:
                ob.location.y += 1.5 * i
        lp.render_row(sum(order, []), a.render_dir, "Busch_01_Jahreszeiten", H,
                      [GROUND[s] for s in ORDER] * 3, ORDER * 3, gap=1.3, dist_scale=1.0, rows=3, row_gap=1.5)


if __name__ == "__main__":
    main()
