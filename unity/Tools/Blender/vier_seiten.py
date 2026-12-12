#!/usr/bin/env python3
"""Modellblatt einer Figur aus menschen.py oder eines Tieres aus tiere.py: viermal nebeneinander
(vorn, links, hinten, rechts), Ruhepose „Stehen“, leere Hände. Ergebnis: Docs/Modelle/<Name>_vier_seiten.png.

Aufruf: python3 vier_seiten.py Frau_01 [--samples 64] [--out-dir ...]
        python3 vier_seiten.py Hirsch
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


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("name")
    ap.add_argument("--samples", type=int, default=64)
    here = os.path.dirname(os.path.abspath(__file__))
    ap.add_argument("--out-dir", default=os.path.join(here, "..", "..", "Docs", "Modelle"))
    a = ap.parse_args()
    fig = next((f for f in me.FIGURES if f[0] == a.name), None)
    lp.new_scene()
    if fig is not None:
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
