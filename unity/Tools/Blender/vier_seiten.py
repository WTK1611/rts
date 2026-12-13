#!/usr/bin/env python3
"""Modellblatt einer Figur aus menschen.py oder eines Tieres aus tiere.py: viermal nebeneinander
(vorn, links, hinten, rechts), Ruhepose „Stehen“, leere Hände. Ergebnis: Docs/Modelle/<Name>_vier_seiten.png.

Aufruf: python3 vier_seiten.py Frau_01 [--samples 64] [--out-dir ...]
        python3 vier_seiten.py Hirsch
        python3 vier_seiten.py Mann_01_meshy --datei pfad/zum/modell.glb [--hoehe 0.68]
          (fremdes Modell, z. B. von Meshy: viermal eingelesen, auf die Höhe gebracht, Füße auf den Boden)
"""
import argparse, math, os, sys
import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lowpoly as lp
import menschen as me
import tiere as ti

ANGLES = (0.0, -90.0, 180.0, 90.0)   # vorn, linke Seite, hinten, rechte Seite


def mensch(name, fig):
    objs = []
    for ang in ANGLES:
        ob, rig, cols, d = me.build_figure("%s_%d" % (name, int(ang)), fig[1], fig[2])
        me.add_clips(rig, d, ["Stehen"])
        me.pose_frame(rig, "Stehen", 0.0, d)
        rig.rotation_euler = (0, 0, math.radians(ang))
        objs.append(rig)
    return objs, d["H"], 0.55, 0.75, 60


def tier(name):
    objs = []
    for ang in ANGLES:
        if name in ti.QUADS:
            s = ti.QUADS[name]
            ob, rig, cols, d = ti.build_quad(name, s); ti.pose_quad(rig, "Stehen", 0.0, d)
            hoehe, gap = d["Hs"] * 1.7, d["L"] * 1.3           # Platz für Geweih und Hörner, Abstand nach Körperlänge
        else:
            s = ti.BIRDS[name]
            ob, rig, cols, d = ti.build_bird(name, s); ti.pose_bird(rig, "Stehen", 0.0, d)
            hoehe, gap = d["H"] * 1.3, max(0.5, d["H"] * 1.4)
        rig.rotation_euler = (0, 0, math.radians(ang))
        objs.append(rig)
    return objs, hoehe, gap, 0.95, 50          # Tiere sind breit: Kamera weiter weg, kürzere Brennweite


def datei(name, pfad, hoehe):
    """Fremdes Modell (GLB/GLTF/FBX/OBJ) viermal einlesen, auf hoehe skalieren, Füße auf z = 0, Blick nach −Y."""
    from mathutils import Vector
    objs = []
    for ang in ANGLES:
        vorher = set(bpy.data.objects)
        ext = os.path.splitext(pfad)[1].lower()
        if ext in (".glb", ".gltf"): bpy.ops.import_scene.gltf(filepath=pfad)
        elif ext == ".fbx": bpy.ops.import_scene.fbx(filepath=pfad)
        elif ext == ".obj": bpy.ops.wm.obj_import(filepath=pfad)
        neu = [o for o in bpy.data.objects if o not in vorher]
        halter = bpy.data.objects.new("%s_%d" % (name, int(ang)), None); bpy.context.scene.collection.objects.link(halter)
        for o in neu:
            if o.parent is None: o.parent = halter
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in neu if o.type == "MESH" for c in o.bound_box]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        k = hoehe / max(1e-6, hi.z - lo.z)
        for o in neu:
            if o.parent is halter: o.location = (o.location - Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))) * k; o.scale = o.scale * k
        halter.rotation_euler = (0, 0, math.radians(ang))
        objs.append(halter)
    return objs, hoehe, 0.55, 0.75, 60


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("name")
    ap.add_argument("--samples", type=int, default=64)
    ap.add_argument("--datei", help="fremdes Modell statt einer Figur aus menschen.py/tiere.py")
    ap.add_argument("--hoehe", type=float, default=0.68, help="Höhe im Spiel (Erwachsene 0,68)")
    here = os.path.dirname(os.path.abspath(__file__))
    ap.add_argument("--out-dir", default=os.path.join(here, "..", "..", "Docs", "Modelle"))
    a = ap.parse_args()
    fig = next((f for f in me.FIGURES if f[0] == a.name), None)
    lp.new_scene()
    if a.datei:
        objs, hoehe, gap, dist, lens = datei(a.name, os.path.abspath(a.datei), a.hoehe)
    elif fig is not None:
        objs, hoehe, gap, dist, lens = mensch(a.name, fig)
    elif a.name in ti.QUADS or a.name in ti.BIRDS:
        objs, hoehe, gap, dist, lens = tier(a.name)
    else:
        sys.exit("Unbekannt: %s; Menschen: %s; Tiere: %s" % (a.name, ", ".join(f[0] for f in me.FIGURES),
                 ", ".join(list(ti.QUADS) + list(ti.BIRDS))))
    lp.render_row(objs, a.out_dir, a.name + "_vier_seiten", hoehe, [(0.45, 0.72, 0.30)] * 4, ["vorn", "links", "hinten", "rechts"],
                  gap=gap, samples=a.samples, dist_scale=dist, elev=-0.25, xoff=0.0, placeholder=False, lens=lens)
    print("fertig:", os.path.join(a.out_dir, a.name + "_vier_seiten.png"))


if __name__ == "__main__":
    main()
