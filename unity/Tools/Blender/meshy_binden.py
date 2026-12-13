#!/usr/bin/env python3
"""Bindet ein Meshy-Modell (GLB, eine Textur, A-Pose) an das Skelett der Menschen aus menschen.py und exportiert es
mit allen elf Clips als Ersatz für die gebaute Figur (gleiche Knochennamen, gleiche Clips, gleiche Anhängepunkte).

Ablauf:
  1. GLB einlesen, auf die Spielhöhe der Figur bringen (Erwachsene 0,68), Füße auf z = 0, Blick nach −Y.
  2. A-Pose in Ruhepose: ein Hilfsskelett mit Heat-Weights dreht die Arme um das Schultergelenk bis auf
     ARM_REST Grad an den Körper (ganz senkrecht würden die Oberarme in die Brust schneiden), dann wird das
     Netz in dieser Haltung festgeschrieben.
  3. Das Spielskelett (Root, Hips, Spine, Chest, Neck, Head, je Seite Shoulder, UpperArm, LowerArm, Hand, UpperLeg,
     LowerLeg, Foot) wird an die gemessenen Gelenke gelegt, Root verformt nicht; automatische Gewichte.
  4. Clips aus menschen.py (pose_frame) und FBX-Export wie lowpoly.export. Die Textur (auf TEXTUR px verkleinert)
     liegt als <Name>_textur.png neben der FBX; das Material heißt <Name>_Meshy, Unity hängt die Textur beim Import
     an (Editor/MeshyTexturen.cs).

Die Gelenke stehen als Anteile der Höhe in MASSE (gemessen mit einem Schnittraster durch das Netz, siehe Wiki
„Menschen“, Meshy). Aufruf:
  Blender -b --python blender_run.py -- meshy_binden.py ../Meshy/bild1/Mann_01_meshy.glb --name Mann_01
          [--figur Erwachsen m] [--textur 1024] [--out ../../Assets/Landschaft/Menschen] [--probe]
"""
import argparse, math, os, sys
import bpy
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lowpoly as lp
import menschen as me

ARM_REST = 5.0   # Grad: Restabstand der Arme vom Körper in der Ruhepose

# Gelenke als Anteil der Höhe (x seitlich, z hoch); y wird aus dem Netz gemessen
MASSE = {
    "Mann_01": dict(
        schulter=(0.125, 0.80),    # Schultergelenk (Drehpunkt der Arme)
        ellbogen=(0.21, 0.60),     # in der A-Pose
        handgelenk=(0.28, 0.47),
        handende=(0.30, 0.39),
        schulter_innen=0.03, hals=0.84, kopf=0.875, scheitel=1.0,
        huefte=0.47, becken_oben=0.60, brust_unten=0.68, bein_x=0.085,
    ),
}


def lade(pfad, hoehe):
    vorher = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=pfad)
    neu = [o for o in bpy.data.objects if o not in vorher]
    netze = [o for o in neu if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in netze: o.select_set(True)
    bpy.context.view_layer.objects.active = netze[0]
    if len(netze) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in neu:
        if o != ob and o.name in bpy.data.objects: bpy.data.objects.remove(o)
    ob.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    vs = [v.co for v in ob.data.vertices]
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    k = hoehe / (hi.z - lo.z); mitte = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    for v in ob.data.vertices: v.co = (v.co - mitte) * k
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=hoehe * 0.0005)        # Nähte schließen, damit die Heat-Weights greifen
    bpy.ops.object.mode_set(mode="OBJECT")
    return ob


def y_mitte(ob, H, x0, x1, z0, z1):
    ys = [v.co.y for v in ob.data.vertices if x0 * H <= v.co.x <= x1 * H and z0 * H <= v.co.z <= z1 * H]
    return (min(ys) + max(ys)) / 2 if ys else 0.0


def skelett(name, knochen, nicht_verformen=()):
    """knochen: Liste (name, kopf, schwanz, eltern, verbunden) in Weltkoordinaten."""
    arm = bpy.data.armatures.new(name); rig = bpy.data.objects.new(name, arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for n, kopf, schwanz, eltern, verbunden in knochen:
        e = arm.edit_bones.new(n); e.head = Vector(kopf); e.tail = Vector(schwanz); e.roll = 0.0
        if eltern: e.parent = arm.edit_bones[eltern]; e.use_connect = verbunden
        e.use_deform = n not in nicht_verformen
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"
    return rig


def binde(ob, rig):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    leer = [v.index for v in ob.data.vertices if not any(g.weight > 1e-4 for g in v.groups)]
    return leer


def ruhepose(ob, H, m):
    """Arme aus der A-Pose an den Körper drehen und das Netz so festschreiben."""
    yt = y_mitte(ob, H, -0.1, 0.1, 0.55, 0.8)
    knochen = [("Koerper", (0, yt, m["huefte"] * H), (0, yt, m["hals"] * H), None, False)]
    for s, sx in (("L", 1), ("R", -1)):
        p = [Vector((sx * x * H, yt, z * H)) for x, z in (m["schulter"], m["ellbogen"], m["handgelenk"], m["handende"])]
        knochen += [("OA_" + s, p[0], p[1], "Koerper", False), ("UA_" + s, p[1], p[2], "OA_" + s, True), ("H_" + s, p[2], p[3], "UA_" + s, True),
                    ("Bein_" + s, (sx * m["bein_x"] * H, yt, m["huefte"] * H), (sx * m["bein_x"] * H, yt, 0.04 * H), "Koerper", False)]
    hilf = skelett("Hilfsskelett", knochen)
    leer = binde(ob, hilf)
    if leer: print("Hilfsskelett: %d Ecken ohne Gewicht" % len(leer))
    bpy.ops.object.mode_set(mode="POSE")
    sx_, sz_ = m["schulter"]; hx, hz = m["handende"]
    winkel = math.degrees(math.atan2(hx - sx_, sz_ - hz)) - ARM_REST
    for s, sx in (("L", 1), ("R", -1)):
        pb = hilf.pose.bones["OA_" + s]; kopf = pb.head.copy()
        dreh = Matrix.Translation(kopf) @ Matrix.Rotation(math.radians(winkel * sx), 4, "Y") @ Matrix.Translation(-kopf)
        pb.matrix = dreh @ pb.matrix
    bpy.ops.object.mode_set(mode="OBJECT"); bpy.context.view_layer.update()
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier=ob.modifiers[0].name)
    ob.parent = None; ob.matrix_world = Matrix.Identity(4)
    ob.vertex_groups.clear(); bpy.data.objects.remove(hilf)
    print("Arme um %.1f° an den Körper gedreht" % winkel)
    return winkel


def spielskelett(name, ob, H, m, d):
    """Knochen wie menschen.build_armature (Namen, Eltern, Verbindungen, Rolle 0), an die Gelenke des Netzes gelegt."""
    yt = y_mitte(ob, H, -0.1, 0.1, 0.55, 0.8); yb = y_mitte(ob, H, 0.04, 0.13, 0.08, 0.3); yk = y_mitte(ob, H, -0.08, 0.08, 0.88, 0.98)
    hz, bo, bu, nz, kz, top = (m[k] * H for k in ("huefte", "becken_oben", "brust_unten", "hals", "kopf", "scheitel"))
    sx_, sz_ = m["schulter"]
    ua = math.dist(m["schulter"], m["ellbogen"]) * H; la = math.dist(m["ellbogen"], m["handgelenk"]) * H
    ha = math.dist(m["handgelenk"], m["handende"]) * H
    up_len = d["leg"] * 0.50; lo_len = d["leg"] * 0.42; fuss = d["leg"] * 0.08
    r = math.radians(ARM_REST)
    kn = [("Root", (0, yt, 0), (0, yt, hz * 0.5), None, False),
          ("Hips", (0, yt, hz), (0, yt, bo), "Root", False),
          ("Spine", (0, yt, bo), (0, yt, bu), "Hips", True),
          ("Chest", (0, yt, bu), (0, yt, nz), "Spine", True),
          ("Neck", (0, yk, nz), (0, yk, kz), "Chest", False),
          ("Head", (0, yk, kz), (0, yk, top), "Neck", True)]
    for side, sx in (("Left", 1), ("Right", -1)):
        s = Vector((sx * sx_ * H, yt, sz_ * H)); rich = Vector((sx * math.sin(r), 0, -math.cos(r)))
        e = s + rich * ua; w = e + rich * la; h = w + rich * ha
        lx = sx * m["bein_x"] * H
        kn += [(side + "Shoulder", (sx * m["schulter_innen"] * H, yt, sz_ * H), tuple(s), "Chest", False),
               (side + "UpperArm", tuple(s), tuple(e), side + "Shoulder", False),
               (side + "LowerArm", tuple(e), tuple(w), side + "UpperArm", True),
               (side + "Hand", tuple(w), tuple(h), side + "LowerArm", True),
               (side + "UpperLeg", (lx, yb, hz), (lx, yb, hz - up_len), "Hips", False),
               (side + "LowerLeg", (lx, yb, hz - up_len), (lx, yb, hz - up_len - lo_len), side + "UpperLeg", True),
               (side + "Foot", (lx, yb, fuss * 0.9), (lx, yb - H * 0.07, fuss * 0.3), side + "LowerLeg", False)]
    return skelett(name, kn, nicht_verformen=("Root",))


def textur_verkleinern(ob, px, ordner, name):
    for mat in ob.data.materials:
        if not mat or not mat.use_nodes: continue
        for n in mat.node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image:
                img = n.image
                if max(img.size) > px: img.scale(px, px)
                pfad = os.path.join(ordner, name + "_textur.png")
                img.filepath_raw = pfad; img.file_format = "PNG"; img.save()
                if img.packed_file: img.unpack(method="REMOVE")
                img.filepath = pfad; img.reload()
        mat.name = name + "_Meshy"


def export(ob, rig, out, name):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out, name + ".fbx"), use_selection=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", global_scale=1.0,
        axis_forward="-Z", axis_up="Y", bake_space_transform=False,
        object_types={"ARMATURE", "MESH"}, mesh_smooth_type="FACE", use_mesh_modifiers=True,
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", armature_nodetype="NULL",
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True,
        bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
        path_mode="STRIP", embed_textures=False, colors_type="SRGB")


def main():
    hier = os.path.dirname(os.path.abspath(__file__))
    ap = argparse.ArgumentParser()
    ap.add_argument("glb")
    ap.add_argument("--name", default="Mann_01")
    ap.add_argument("--figur", nargs=2, default=["Erwachsen", "m"])
    ap.add_argument("--textur", type=int, default=1024)
    ap.add_argument("--out", default=os.path.join(hier, "..", "..", "Assets", "Landschaft", "Menschen"))
    ap.add_argument("--probe", action="store_true", help="nur Posenbild rendern, nichts exportieren")
    a = ap.parse_args()
    m = MASSE[a.name]; d = me.figure_dims(*a.figur); H = d["H"]
    lp.new_scene()
    ob = lade(os.path.abspath(a.glb), H); ob.name = a.name
    ruhepose(ob, H, m)
    rig = spielskelett(a.name + "_Rig", ob, H, m, d)
    leer = binde(ob, rig)
    print("Spielskelett: %d von %d Ecken ohne Gewicht" % (len(leer), len(ob.data.vertices)))
    os.makedirs(a.out, exist_ok=True)
    textur_verkleinern(ob, a.textur, os.path.abspath(a.out) if not a.probe else os.path.dirname(os.path.abspath(a.glb)), a.name)
    me.add_clips(rig, d)
    print("Netz: %d Dreiecke, %d Ecken; Clips: %s" % (sum(len(p.vertices) - 2 for p in ob.data.polygons), len(ob.data.vertices), ", ".join(me.CLIPS)))
    if a.probe: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(a.glb)), a.name + "_probe.blend")); return
    os.makedirs(a.out, exist_ok=True)
    export(ob, rig, a.out, a.name)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(a.out, a.name + ".blend"))
    print("fertig:", os.path.join(a.out, a.name + ".fbx"))


if __name__ == "__main__":
    main()
