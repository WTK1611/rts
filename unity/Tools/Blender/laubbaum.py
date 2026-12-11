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

COLORS = {
    "Rinde":           (0.45, 0.29, 0.15),
    "Laub_Dunkel":     (0.30, 0.56, 0.16),
    "Laub_Hell":       (0.49, 0.74, 0.20),
    "Laub_Unterseite": (0.22, 0.42, 0.13),
}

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
        tips.append(start + d * L)
    for o in parts:
        o.data.materials.append(lp.make_material("Rinde", COLORS["Rinde"]))
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return lp.join(parts), tips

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
    # Farbe nach Flächenneigung: oben hell, unten dunkel, dazwischen gemischt
    for p in c.data.polygons:
        nz = p.normal.z
        if nz < -0.35: p.material_index = 2
        elif (nz > 0.45 and rng.random() < 0.8) or (nz > 0.05 and rng.random() < 0.45): p.material_index = 1
        else: p.material_index = 0
    return c

def build(seed):
    rng = random.Random(seed)
    tr, tips = trunk(rng)
    cr = crown(rng, tips)
    ob = lp.join([tr, cr])
    ob.name = "Laubbaum_%02d" % seed
    ob.data.name = ob.name
    ob.data.shade_flat()
    lp.paint_vertex_colors(ob, COLORS)
    return ob

def main():
    a = lp.default_args(argparse.ArgumentParser(), "Baeume").parse_args()
    lp.new_scene()
    ob = build(a.seed)
    print(lp.stats(ob))
    lp.export(ob, a.out, ob.name, COLORS)
    if a.render:
        lp.render(ob, a.render_dir, ob.name, HEIGHT)

if __name__ == "__main__":
    main()
