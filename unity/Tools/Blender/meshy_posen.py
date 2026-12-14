#!/usr/bin/env python3
"""Posenblatt einer gebundenen Figur (.blend aus meshy_binden.py): jeder Clip bei einem kennzeichnenden Frame,
nebeneinander, mit Korb bzw. Speer wie im Posenbild von menschen.py. Ergebnis: Docs/Modelle/<name>_posen.png.
Aufruf: Blender -b --python blender_run.py -- meshy_posen.py <datei.blend> <name> [m|w]"""
import math, os, sys
import bpy
from mathutils import Matrix
blend, name = sys.argv[1], sys.argv[2]
sex = sys.argv[3] if len(sys.argv) > 3 else "m"
hier = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.open_mainfile(filepath=os.path.abspath(blend))
sys.path.insert(0, hier)
import lowpoly as lp, menschen as me
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE"); ob = next(o for o in bpy.data.objects if o.type == "MESH")
d = me.figure_dims("Erwachsen", sex)
show = {"Stehen": 0.0, "Laufen": 0.25, "Rennen": 0.25, "Knien": 0.0, "Liegen": 0.0, "Schlafen": 0.0,
        "Jagen": 0.40, "Springen": 0.50, "Tragen": 0.25, "Sammeln": 0.5, "Kaempfen": 0.35}
for o in list(bpy.data.objects):
    if o not in (rig, ob): bpy.data.objects.remove(o)
objs = []
for clip in me.CLIPS:
    r2 = rig.copy(); r2.data = rig.data; bpy.context.scene.collection.objects.link(r2); r2.animation_data_clear()
    m2 = ob.copy(); bpy.context.scene.collection.objects.link(m2); m2.parent = r2; m2.modifiers[0].object = r2
    for pb in r2.pose.bones: pb.rotation_mode = "QUATERNION"
    me.pose_frame(r2, clip, show[clip], d)
    if clip in ("Jagen", "Kaempfen", "Sammeln", "Tragen"):
        it, _ = me.build_item("Speer" if clip == "Jagen" else "Keule" if clip == "Kaempfen" else "Korb")
        hand = "LeftHand" if clip in ("Sammeln", "Tragen") else "RightHand"
        it.parent = r2; it.parent_type = "BONE"; it.parent_bone = hand; it.matrix_parent_inverse = Matrix.Identity(4)
        if hand == "RightHand": it.location = (0, -d["H"] * 0.03, 0); it.rotation_euler = (math.radians(180 if clip == "Jagen" else -90), 0, 0)
        else: it.location = (0, -0.02, 0); it.rotation_euler = (math.radians(90), 0, 0)
    objs.append(r2)
rig.hide_render = True; ob.hide_render = True
lp.render_row(objs, os.path.join(hier, "..", "..", "Docs", "Modelle"), name + "_posen", 0.68, [(0.70, 0.78, 0.46)] * len(objs), me.CLIPS,
              gap=0.85, samples=48, dist_scale=0.9, elev=-0.1, xoff=0.1, placeholder=False)
print("fertig")
