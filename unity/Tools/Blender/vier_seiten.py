#!/usr/bin/env python3
"""Modellblatt einer Figur aus menschen.py: viermal nebeneinander (vorn, links, hinten, rechts),
Ruhepose „Stehen“, leere Hände. Ergebnis: Docs/Modelle/<Name>_vier_seiten.png.

Aufruf: python3 vier_seiten.py Frau_01 [--samples 64] [--out-dir ...]
"""
import argparse, math, os, sys
import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lowpoly as lp
import menschen as me


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("name")
    ap.add_argument("--samples", type=int, default=64)
    here = os.path.dirname(os.path.abspath(__file__))
    ap.add_argument("--out-dir", default=os.path.join(here, "..", "..", "Docs", "Modelle"))
    a = ap.parse_args()
    fig = next((f for f in me.FIGURES if f[0] == a.name), None)
    if fig is None:
        sys.exit("Unbekannte Figur %s; bekannt: %s" % (a.name, ", ".join(f[0] for f in me.FIGURES)))
    lp.new_scene()
    objs = []
    for ang in (0.0, -90.0, 180.0, 90.0):   # vorn, linke Seite, hinten, rechte Seite
        ob, rig, cols, d = me.build_figure("%s_%d" % (a.name, int(ang)), fig[1], fig[2])
        me.add_clips(rig, d, ["Stehen"])
        me.pose_frame(rig, "Stehen", 0.0, d)
        rig.rotation_euler = (0, 0, math.radians(ang))
        objs.append(rig)
    lp.render_row(objs, a.out_dir, a.name + "_vier_seiten", d["H"], [(0.45, 0.72, 0.30)] * 4, None,
                  gap=0.55, samples=a.samples, dist_scale=0.75, elev=-0.25, xoff=0.0, placeholder=False, lens=60)
    print("fertig:", os.path.join(a.out_dir, a.name + "_vier_seiten.png"))


if __name__ == "__main__":
    main()
