#!/usr/bin/env python3
"""Laubbaum (Low Poly) für Unity – Blender als Python-Modul (bpy).

Dicker Stamm mit Wurzelansatz, drei bis vier Äste, Krone aus verschmolzenen Facetten-Kugeln
(wie das Stilbild 01-baeume/02-laubbaum.png). Nur Materialfarben, keine Texturen.

Maßstab: 1 Einheit = 1 Kachel, Mensch 0,68. Der Voxel-Laubbaum ist bis 2,67 hoch und etwa
1,5 breit; dieses Modell ist 2,5 hoch, Krone Ø 1,7. Ursprung am Stammfuß, +Y oben in Unity.

Aufruf:  python3 laubbaum.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy, bmesh
from mathutils import Vector, Matrix
import lowpoly as lp

HEIGHT = 2.50
TRUNK_H = 1.00          # Stamm bis zur Astgabel
TRUNK_R = 0.15          # Stammradius unten (Ø 0,30)
CROWN_R = 0.85          # Kronenradius (Ø 1,7)
CROWN_Z = 1.70          # Kronenmitte

# Farben (sRGB) je Jahreszeit. Gleiche Krone, nur die Farben wechseln; "Laub_Akzent" sind
# zufällig verteilte Facetten: Frühling Blüten, Sommer helles Laub, Herbst Rot. Winter: kahl.
SEASONS = {
    "Fruehling": {
        "Rinde":           (0.45, 0.29, 0.15),
        "Laub_Dunkel":     (0.42, 0.66, 0.22),
        "Laub_Hell":       (0.62, 0.82, 0.30),
        "Laub_Unterseite": (0.30, 0.50, 0.17),
        "Laub_Akzent":     (0.96, 0.72, 0.80),
    },
    "Sommer": {
        "Rinde":           (0.45, 0.29, 0.15),
        "Laub_Dunkel":     (0.30, 0.56, 0.16),
        "Laub_Hell":       (0.49, 0.74, 0.20),
        "Laub_Unterseite": (0.22, 0.42, 0.13),
        "Laub_Akzent":     (0.56, 0.78, 0.24),
    },
    "Herbst": {
        "Rinde":           (0.42, 0.27, 0.14),
        "Laub_Dunkel":     (0.80, 0.42, 0.12),
        "Laub_Hell":       (0.93, 0.70, 0.18),
        "Laub_Unterseite": (0.55, 0.30, 0.10),
        "Laub_Akzent":     (0.78, 0.18, 0.10),
    },
    "Winter": {
        "Rinde":           (0.36, 0.26, 0.18),
        "Schnee":          (0.93, 0.96, 0.98),
    },
}
COLORS = SEASONS["Sommer"]
GROUND = {"Fruehling": (0.62, 0.78, 0.40), "Sommer": (0.70, 0.78, 0.46), "Herbst": (0.72, 0.64, 0.32), "Winter": (0.93, 0.95, 0.97)}
ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]

def cone_obj(name, r1, r2, depth, segs, loc, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name
    return o

def trunk(rng):
    """Stamm, Wurzeln und Äste als ein Objekt (Rinde)."""
    parts = []
    # Stamm: 7-seitig, unten etwas breiter, oben in die Gabel
    parts.append(cone_obj("Stamm", TRUNK_R, TRUNK_R * 0.72, TRUNK_H + 0.1, 7, (0, 0, (TRUNK_H + 0.1) / 2)))
    # Wurzelansatz: 5 abgeflachte Keile nach außen
    n = 5
    for i in range(n):
        a = i * 2 * math.pi / n + rng.uniform(-0.3, 0.3)
        L = rng.uniform(0.34, 0.46)
        o = cone_obj("Wurzel", 0.10, 0.02, L, 4, (0, 0, 0))
        o.rotation_euler = (0, math.radians(90 + rng.uniform(-8, 0)), a)
        o.location = (math.cos(a) * L * 0.45, math.sin(a) * L * 0.45, 0.07)
        o.scale = (1.0, 1.5, 1.0)      # breiter als hoch
        parts.append(o)
    # Äste: aus der Gabel schräg nach oben in die Krone
    tips = []
    twig_tips = []
    nb = rng.randint(3, 4)
    for b in range(nb):
        a = (b + rng.uniform(0.1, 0.6)) / nb * 2 * math.pi
        L = rng.uniform(0.55, 0.75)
        elev = math.radians(rng.uniform(38, 55))
        d = Vector((math.cos(a) * math.cos(elev), math.sin(a) * math.cos(elev), math.sin(elev)))
        start = Vector((0, 0, TRUNK_H - rng.uniform(0.05, 0.2)))
        mid = start + d * (L / 2)
        o = cone_obj("Ast", TRUNK_R * 0.45, 0.03, L, 5, mid)
        o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
        parts.append(o)
        tip = start + d * L
        tips.append(tip)
        # Zweige: zwei bis drei dünne Kegel ab der Astspitze, im Sommer in der Krone verborgen
        for z in range(rng.randint(2, 3)):
            za = a + rng.uniform(-1.1, 1.1)
            ze = elev + math.radians(rng.uniform(-25, 30))
            zd = Vector((math.cos(za) * math.cos(ze), math.sin(za) * math.cos(ze), math.sin(ze)))
            zl = rng.uniform(0.25, 0.4)
            zo = cone_obj("Zweig", 0.028, 0.008, zl, 4, tip - d * 0.08 + zd * (zl / 2))
            zo.rotation_euler = zd.to_track_quat("Z", "Y").to_euler()
            parts.append(zo)
            twig_tips.append(tip - d * 0.08 + zd * zl)
    for o in parts:
        o.data.materials.append(lp.make_material("Rinde", COLORS["Rinde"]))
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return lp.join(parts), tips, twig_tips

def snow(rng, tips, twig_tips):
    """Winter: flache Schneehauben auf Astgabel, Astspitzen und Zweigen (eigenes Material)."""
    caps = []
    def cap(p, r, sq):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r, location=p)
        o = bpy.context.object; o.name = "Schnee"
        o.scale = (1.0 + rng.uniform(-0.1, 0.2), 1.0 + rng.uniform(-0.1, 0.2), sq)
        o.rotation_euler = (0, 0, rng.uniform(0, 3))
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        caps.append(o)
    cap(Vector((0, 0, TRUNK_H + 0.05)), 0.21, 0.35)                     # Astgabel
    for t in tips:
        cap(t + Vector((0, 0, 0.03)), rng.uniform(0.10, 0.14), 0.4)      # Astspitzen
    for t in twig_tips:
        if rng.random() < 0.7:
            cap(t + Vector((0, 0, 0.015)), rng.uniform(0.05, 0.07), 0.45)  # Zweige
    s = lp.join(caps)
    s.data.materials.clear()
    s.data.materials.append(lp.make_material("Schnee", SEASONS["Winter"]["Schnee"]))
    for p in s.data.polygons: p.material_index = 0
    return s

def blob(name, r, loc, rng, squash=0.8):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r, location=loc)
    o = bpy.context.object; o.name = name
    o.scale = (1.0 + rng.uniform(-0.1, 0.15), 1.0 + rng.uniform(-0.1, 0.15), squash + rng.uniform(-0.08, 0.08))
    o.rotation_euler = (rng.uniform(0, 1), rng.uniform(0, 1), rng.uniform(0, 3))
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return o

def crown(rng, tips):
    """Hauptkugel plus Seitenkugeln an den Astspitzen, zu einem Mesh vereinigt."""
    blobs = [blob("Krone", CROWN_R * 0.78, (0, 0, CROWN_Z + 0.05), rng, squash=0.85)]
    for i, t in enumerate(tips):
        p = t + Vector((0, 0, 0.12))
        blobs.append(blob("Krone", CROWN_R * rng.uniform(0.48, 0.58), p, rng, squash=0.85))
    # zwei kleine Zusatzkugeln oben und seitlich für eine unregelmäßige Silhouette
    for k in range(3):
        a = rng.uniform(0, 2 * math.pi)
        p = (math.cos(a) * CROWN_R * 0.45, math.sin(a) * CROWN_R * 0.45, CROWN_Z + rng.uniform(0.25, 0.45))
        blobs.append(blob("Krone", CROWN_R * rng.uniform(0.38, 0.46), p, rng, squash=0.9))
    c = lp.boolean_union(blobs[0], blobs[1:])
    c.data.materials.clear()
    c.data.materials.append(lp.make_material("Laub_Dunkel", COLORS["Laub_Dunkel"]))
    c.data.materials.append(lp.make_material("Laub_Hell", COLORS["Laub_Hell"]))
    c.data.materials.append(lp.make_material("Laub_Unterseite", COLORS["Laub_Unterseite"]))
    c.data.materials.append(lp.make_material("Laub_Akzent", COLORS["Laub_Akzent"]))
    # Farbe nach Flächenneigung: oben hell, unten dunkel, dazwischen gemischt; 22 % Akzent
    for p in c.data.polygons:
        nz = p.normal.z
        if nz < -0.35: p.material_index = 2
        elif nz > -0.1 and rng.random() < 0.22: p.material_index = 3
        elif (nz > 0.45 and rng.random() < 0.8) or (nz > 0.05 and rng.random() < 0.45): p.material_index = 1
        else: p.material_index = 0
    return c

def build(seed, season="Sommer"):
    """Baum einer Jahreszeit. Gleicher Seed = gleiche Geometrie; Winter ohne Krone."""
    rng = random.Random(seed)
    tr, tips, twig_tips = trunk(rng)
    if season == "Winter":
        ob = lp.join([tr, snow(rng, tips, twig_tips)])
    else:
        cr = crown(rng, tips)
        ob = lp.join([tr, cr])
    ob.name = "Laubbaum_%02d_%s" % (seed, season)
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
    a = lp.default_args(argparse.ArgumentParser(), "Baeume").parse_args()
    lp.new_scene()
    objs = []
    for k, season in enumerate(ORDER):
        ob, colors = build(a.seed, season)
        print(lp.stats(ob))
        lp.export(ob, a.out, ob.name, colors, save_blend=(k == len(ORDER) - 1))
        objs.append(ob)
    if a.render:
        lp.render_row(objs, a.render_dir, "Laubbaum_%02d_Jahreszeiten" % a.seed, HEIGHT,
                      [GROUND[s] for s in ORDER], ORDER, gap=2.1)

if __name__ == "__main__":
    main()
