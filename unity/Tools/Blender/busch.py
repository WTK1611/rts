#!/usr/bin/env python3
"""Büsche (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Zwei Modelle aus einem Skript:
  Busch_01          einfacher Strauch (Laub, im Frühling einzelne Blüten-Facetten)
  Beerenstrauch_01  Strauch mit Beeren: Frühling Blüten, Sommer rote und dunkelblaue Beeren,
                    Herbst dunkelrote Hagebutten, Winter kahle Zweige mit Schnee und
                    ein paar Hagebutten.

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
R = 0.44            # Grundradius des Laubs (Ø ≈ 0,9)
H = 0.60            # Gesamthöhe
BERRY_R = 0.032     # Beerenradius
BERRIES = 16        # Beeren je Strauch

# ----------------------------------------------------------------- Farben (sRGB) je Jahreszeit
SEASONS = {
    "Fruehling": {
        "Zweig":          (0.40, 0.28, 0.16),
        "Laub_Dunkel":    (0.36, 0.62, 0.24),
        "Laub_Hell":      (0.52, 0.78, 0.30),
        "Laub_Unterseite":(0.26, 0.48, 0.19),
        "Laub_Akzent":    (0.95, 0.76, 0.84),   # Blüten-Facetten (rosa)
        "Beere":          (0.97, 0.95, 0.92),   # Blüten statt Beeren
        "Beere_Dunkel":   (0.95, 0.72, 0.80),
        "Schnee":         (0.93, 0.96, 0.98),
    },
    "Sommer": {
        "Zweig":          (0.40, 0.28, 0.16),
        "Laub_Dunkel":    (0.24, 0.49, 0.21),
        "Laub_Hell":      (0.40, 0.66, 0.25),
        "Laub_Unterseite":(0.17, 0.36, 0.15),
        "Laub_Akzent":    (0.47, 0.72, 0.26),
        "Beere":          (0.84, 0.16, 0.22),   # Himbeere / Johannisbeere
        "Beere_Dunkel":   (0.24, 0.26, 0.56),   # Heidelbeere
        "Schnee":         (0.93, 0.96, 0.98),
    },
    "Herbst": {
        "Zweig":          (0.38, 0.26, 0.15),
        "Laub_Dunkel":    (0.66, 0.35, 0.16),
        "Laub_Hell":      (0.80, 0.50, 0.20),
        "Laub_Unterseite":(0.48, 0.26, 0.12),
        "Laub_Akzent":    (0.84, 0.26, 0.12),
        "Beere":          (0.62, 0.10, 0.14),   # Hagebutte
        "Beere_Dunkel":   (0.44, 0.08, 0.16),
        "Schnee":         (0.93, 0.96, 0.98),
    },
    "Winter": {
        "Zweig":          (0.34, 0.24, 0.16),
        "Laub_Dunkel":    (0.24, 0.49, 0.21),
        "Laub_Hell":      (0.40, 0.66, 0.25),
        "Laub_Unterseite":(0.17, 0.36, 0.15),
        "Laub_Akzent":    (0.47, 0.72, 0.26),
        "Beere":          (0.62, 0.10, 0.14),   # übrig gebliebene Hagebutten
        "Beere_Dunkel":   (0.44, 0.08, 0.16),
        "Schnee":         (0.93, 0.96, 0.98),
    },
}
GROUND = {"Fruehling": (0.62, 0.78, 0.40), "Sommer": (0.70, 0.78, 0.46), "Herbst": (0.72, 0.64, 0.32), "Winter": (0.93, 0.95, 0.97)}
ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]


def mat(name):
    return lp.make_material(name, SEASONS["Sommer"][name])


def cone(name, r1, r2, depth, segs, loc, rot):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name
    return o


def twigs(rng, n=7):
    """Zweige vom Boden schräg nach außen/oben; liefert Objekt und Spitzen für Schnee."""
    objs, tips = [], []
    for k in range(n):
        a = k * 2 * math.pi / n + rng.uniform(-0.3, 0.3)
        tilt = rng.uniform(0.35, 0.75)
        L = rng.uniform(0.34, 0.50)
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


def foliage(rng, accent):
    """Laub: Hauptkugel plus 5 Seitenkugeln, vereinigt und nach Neigung gefärbt."""
    blobs = [blob(R * 0.74, (0, 0, 0.34), rng, 0.88)]
    for k in range(5):
        a = k * 2 * math.pi / 5 + rng.uniform(-0.3, 0.3)
        d = R * rng.uniform(0.42, 0.55)
        blobs.append(blob(R * rng.uniform(0.42, 0.52), (math.cos(a) * d, math.sin(a) * d, rng.uniform(0.20, 0.32)), rng, 0.85))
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


def berries(rng, crown_ob, n, dark_share):
    """Beeren als Ikosaeder auf nach oben/außen zeigenden Laubflächen."""
    cands = [p for p in crown_ob.data.polygons if p.normal.z > -0.05]
    rng.shuffle(cands)
    objs = []
    for p in cands[:n]:
        pos = crown_ob.matrix_world @ (p.center + p.normal * BERRY_R * 0.55)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=0, radius=BERRY_R * rng.uniform(0.85, 1.15), location=pos)
        o = bpy.context.object; o.name = "Beere"
        o.rotation_euler = (rng.uniform(0, 3), rng.uniform(0, 3), 0)
        bpy.ops.object.transform_apply(rotation=True)
        o.data.materials.append(mat("Beere_Dunkel" if rng.random() < dark_share else "Beere"))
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
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=0, radius=BERRY_R * 0.9, location=t + Vector((rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03), -0.04)))
        o = bpy.context.object; o.data.materials.append(mat("Beere")); objs.append(o)
    return lp.join(objs)


def build(kind, seed, season):
    """kind: 'Busch' oder 'Beerenstrauch'. Gleicher Seed = gleiche Zweige."""
    rng = random.Random(seed * 10 + (1 if kind == "Busch" else 2))
    tw, tips = twigs(rng)
    parts = [tw]
    if season == "Winter":
        parts.append(snow(rng, tips))
        if kind == "Beerenstrauch":
            parts.append(winter_berries(rng, tips))
    else:
        accent = 0.14 if season == "Fruehling" else 0.10
        fo = foliage(rng, accent)
        parts.append(fo)
        if kind == "Beerenstrauch":
            dark = 0.0 if season == "Herbst" else (0.35 if season == "Fruehling" else 0.45)
            b = berries(rng, fo, BERRIES, dark)
            if b: parts.append(b)
    ob = lp.join(parts)
    ob.name = "%s_%02d_%s" % (kind, seed, season)
    ob.data.name = ob.name
    ob.data.shade_flat()
    colors = {}
    for i, m in enumerate(ob.data.materials):
        base = m.name.split(".")[0]
        colors[f"{base}_{season}"] = SEASONS[season][base]
        ob.data.materials[i] = lp.make_material(f"{base}_{season}", SEASONS[season][base])
    lp.paint_vertex_colors(ob, colors)
    return ob, colors


def main():
    a = lp.default_args(argparse.ArgumentParser(), "Pflanzen").parse_args()
    lp.new_scene()
    rows = []
    for kind in ("Busch", "Beerenstrauch"):
        objs = []
        for k, season in enumerate(ORDER):
            ob, colors = build(kind, a.seed, season)
            lp.export(ob, a.out, ob.name, colors, save_blend=(k == len(ORDER) - 1))
            print(lp.stats(ob))
            objs.append(ob)
        rows.append(objs)
    if a.render:
        # beide Modelle in einem Bild: Reihe 1 Busch (hinten), Reihe 2 Beerenstrauch (vorn)
        for ob in rows[0]:
            ob.location.y += 1.1
        lp.render_row(rows[0] + rows[1], a.render_dir, "Busch_%02d_Jahreszeiten" % a.seed, H,
                      [GROUND[s] for s in ORDER] * 2, ORDER * 2, gap=1.2, dist_scale=0.9, row2=True)


if __name__ == "__main__":
    main()
