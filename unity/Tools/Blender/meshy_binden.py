#!/usr/bin/env python3
"""Bindet ein Meshy-Modell (GLB, eine Textur, A-Pose) an das Skelett der Menschen aus menschen.py und exportiert es
mit allen elf Clips als Ersatz für die gebaute Figur (gleiche Knochennamen, gleiche Clips, gleiche Anhängepunkte).

Ablauf:
  1. GLB einlesen, auf die Spielhöhe der Figur bringen (Erwachsene 0,68), Füße auf z = 0, Blick nach −Y.
  2. A-Pose in Ruhepose: ein Hilfsskelett mit Heat-Weights dreht die Arme um das Schultergelenk bis auf
     ARM_REST Grad an den Körper (ganz senkrecht würden die Oberarme in die Brust schneiden), dann wird das
     Netz in dieser Haltung festgeschrieben.
  3. Das Spielskelett (Root, Hips, Spine, Chest, Neck, Head, je Seite Shoulder, UpperArm, LowerArm, Hand, UpperLeg,
     LowerLeg, Foot) wird an die gemessenen Gelenke gelegt, Root verformt nicht; automatische Gewichte. Armknochen
     wirken danach nur auf Ecken, die in der A-Pose zum Arm gehörten (sonst hebt „Springen“ den Rocksaum mit).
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
    "Frau_01": dict(               # Meshy aus Elemente/06-menschen/10-frau-von-allen-seiten (vorn, Seite, hinten)
        schulter=(0.115, 0.76),
        ellbogen=(0.19, 0.58),
        handgelenk=(0.25, 0.45),
        handende=(0.28, 0.36),
        schulter_innen=0.03, hals=0.82, kopf=0.86, scheitel=1.0,
        huefte=0.47, becken_oben=0.59, brust_unten=0.67, bein_x=0.08,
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


def _haufen(xs, luecke):
    """Sortierte x-Werte in Gruppen trennen, wo die Lücke größer als luecke ist: [(min, max), ...]."""
    xs = sorted(xs); g = []
    for x in xs:
        if g and x - g[-1][1] <= luecke: g[-1][1] = x
        else: g.append([x, x])
    return g


def messe(ob, H, d=None):
    """Gelenke aus einem Schnittraster schätzen (für Figuren ohne Eintrag in MASSE).
    Je Höhe z (Schritt 1 % der Höhe) werden die Ecken eines dünnen Bandes nach x in Gruppen getrennt.
    Arme: in der A-Pose die äußeren Gruppen neben dem Rumpf; Schulter = oberste Armhöhe, Handende = unterste.
    Hals: schmalste Stelle zwischen 75 % und 93 %; Hüfte: oberste Höhe mit zwei getrennten Beinen."""
    co = [(v.co.x / H, v.co.z / H) for v in ob.data.vertices]
    flaechen = [[co[i] for i in p.vertices] for p in ob.data.polygons]
    def schnitt(z):
        """Exakter Querschnitt in Höhe z, auf x projiziert: vereinigte Intervalle."""
        iv = []
        for f in flaechen:
            zs = [p[1] for p in f]
            if min(zs) > z or max(zs) < z: continue
            xs = []
            for (x0, z0), (x1, z1) in zip(f, f[1:] + f[:1]):
                if (z0 - z) * (z1 - z) <= 0 and z0 != z1:
                    xs.append(x0 + (x1 - x0) * (z - z0) / (z1 - z0))
            if xs: iv.append((min(xs), max(xs)))
        iv.sort(); g = []
        for lo, hi in iv:
            if g and lo <= g[-1][1] + 0.004: g[-1][1] = max(g[-1][1], hi)
            else: g.append([lo, hi])
        return g
    self_schnitt = {}
    arm = {}; breite = {}
    for k in range(20, 98):
        g = schnitt(k / 100.0); self_schnitt[k] = g
        if not g: continue
        rumpf = min(g, key=lambda a: 0 if a[0] <= 0 <= a[1] else min(abs(a[0]), abs(a[1])))
        breite[k] = rumpf[1] - rumpf[0]
        rechts = [a for a in g if a[0] > rumpf[1]]; links = [a for a in g if a[1] < rumpf[0]]
        if rechts and links and k > 30:
            arm[k] = ((rechts[0][0] + rechts[0][1] - links[-1][0] - links[-1][1]) / 4, (rumpf[1] - rumpf[0]) / 2)
    ks = sorted(arm)
    # längste zusammenhängende Folge von Armhöhen
    folgen, cur = [], []
    for k in ks:
        if cur and k - cur[-1] > 2: folgen.append(cur); cur = []
        cur.append(k)
    if cur: folgen.append(cur)
    lauf = max(folgen, key=len) if folgen else []
    if len(lauf) < 8: return None
    oben, unten = lauf[-1], lauf[0]
    hand_z = unten / 100.0; achsel_z = oben / 100.0
    # Armlinie x(z) durch die Armmitten (kleinste Quadrate), oben bis zur Rumpfkante verlängert
    zs = [k / 100.0 for k in lauf]; xs_ = [arm[k][0] for k in lauf]
    mz = sum(zs) / len(zs); mx = sum(xs_) / len(xs_)
    steig = sum((z - mz) * (x - mx) for z, x in zip(zs, xs_)) / max(1e-9, sum((z - mz) ** 2 for z in zs))
    ax = lambda z: mx + steig * (z - mz)
    schulter_x = arm[oben][1] + 0.01
    schulter_z = (mz + (schulter_x - mx) / steig if steig < -0.05 else achsel_z) + 0.03
    laenge = schulter_z - hand_z
    ell_z = schulter_z - laenge * 0.47; hg_z = hand_z + laenge * 0.19
    kopf_anteil = me.AGES[[k for k, v in me.AGES.items() if abs(v["h"] - H) < 1e-6 or k == "Erwachsen"][0]]["head"] if d is None else d["head_h"] / H
    lo_k, hi_k = int((1 - kopf_anteil * 1.3) * 100), int((1 - kopf_anteil * 0.7) * 100)
    hals_k = min((k for k in breite if lo_k <= k <= hi_k), key=lambda k: breite[k], default=int((1 - kopf_anteil) * 100))
    huefte = (d["leg"] / H) if d is not None else 0.47
    bein_x = 0.085
    g = [x for x in schnitt(min(0.25, huefte * 0.5)) if abs(x[0] + x[1]) / 2 < schulter_x and x[1] - x[0] > 0.02]
    if len(g) == 2: bein_x = (g[1][0] + g[1][1] - g[0][0] - g[0][1]) / 4
    hals = hals_k / 100.0
    m = dict(schulter=(round(schulter_x, 3), round(schulter_z, 3)),
             ellbogen=(round(ax(ell_z), 3), round(ell_z, 3)),
             handgelenk=(round(ax(hg_z), 3), round(hg_z, 3)),
             handende=(round(ax(hand_z), 3), round(hand_z, 3)),
             schulter_innen=0.03, hals=round(hals, 3), kopf=round(hals + 0.035, 3), scheitel=1.0,
             huefte=round(huefte, 3), becken_oben=round(huefte + (hals - huefte) * 0.33, 3),
             brust_unten=round(huefte + (hals - huefte) * 0.57, 3), bein_x=round(bein_x, 3))
    return m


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


ARM_KNOCHEN = [s + t for s in ("Left", "Right") for t in ("UpperArm", "LowerArm", "Hand")]


def armecken(ob, H, m, radius=0.06):
    """Ecken der Arme, solange das Netz in der A-Pose ist (Arme weit weg vom Körper): Abstand zur Armlinie
    Schulter → Ellbogen → Handgelenk → Handende in der x-z-Ebene unter radius · H. Nach dem Anlegen der Arme
    liegen Hände und Rocksaum dicht beieinander; ohne diese Liste zögen die Arme Kleid oder Haar mit."""
    linie = [Vector((x * H, z * H)) for x, z in (m["schulter"], m["ellbogen"], m["handgelenk"], m["handende"])]
    def abstand(p):
        best = 1e9
        for a, b in zip(linie, linie[1:]):
            ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared)); best = min(best, (p - (a + ab * t)).length)
        return best
    return {v.index for v in ob.data.vertices if abstand(Vector((abs(v.co.x), v.co.z))) < radius * H}


def arme_nur_an_armen(ob, arm, H):
    """Armknochen-Gewichte nur an Armecken; übrige Ecken behalten den Rumpf (sonst Hüfte oder Brust)."""
    gruppen = {g.index: g.name for g in ob.vertex_groups}
    entzogen = 0
    for v in ob.data.vertices:
        if v.index in arm: continue
        weg = [g.group for g in v.groups if gruppen[g.group] in ARM_KNOCHEN and g.weight > 0]
        if not weg: continue
        for gi in weg: ob.vertex_groups[gi].remove([v.index])
        entzogen += 1
        if not any(g.weight > 1e-4 for g in v.groups):
            ob.vertex_groups["Hips" if v.co.z < 0.6 * H else "Chest"].add([v.index], 1.0, "REPLACE")
    return entzogen


def ruhepose(ob, H, m):
    """Arme aus der A-Pose an den Körper drehen und das Netz so festschreiben."""
    ob["armecken"] = sorted(armecken(ob, H, m))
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


def baby(ob, name, H):
    """Meshy-Baby im Bündel: Skelett wie Baby_01 (Root, Hips, Head). Der Hals ist die schmalste Stelle zwischen
    Bündelrand und Kopf (oberes Drittel bis 70 % der Höhe); um ihn herum gehen die Gewichte weich von Hips zu Head über."""
    xs = {}
    for v in ob.data.vertices:
        k = round(v.co.z / H, 2)
        if 0.40 <= k <= 0.72: xs.setdefault(k, []).append(abs(v.co.x))
    breite = {k: max(v) for k, v in xs.items() if len(v) > 3}
    hz = H * (min(breite, key=breite.get) if breite else 0.58)
    arm = bpy.data.armatures.new(name + "_Rig"); rig = bpy.data.objects.new(name + "_Rig", arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    e = arm.edit_bones.new("Root"); e.head = (0, 0, 0); e.tail = (0, 0, H * 0.3)
    h = arm.edit_bones.new("Hips"); h.head = (0, 0, H * 0.05); h.tail = (0, 0, hz); h.parent = e
    k = arm.edit_bones.new("Head"); k.head = (0, 0, hz); k.tail = (0, 0, H); k.parent = h; k.use_connect = True
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"
    gh = ob.vertex_groups.new(name="Hips"); gk = ob.vertex_groups.new(name="Head")
    weich = H * 0.06
    for v in ob.data.vertices:
        t = min(1.0, max(0.0, (v.co.z - (hz - weich / 2)) / weich))
        if t < 1: gh.add([v.index], 1.0 - t, "REPLACE")
        if t > 0: gk.add([v.index], t, "REPLACE")
    ob.parent = rig; mod = ob.modifiers.new("Skelett", "ARMATURE"); mod.object = rig
    me.baby_clips(rig, H)
    print("Baby: Hals bei %.2f der Höhe" % (hz / H))
    return rig


def main():
    hier = os.path.dirname(os.path.abspath(__file__))
    ap = argparse.ArgumentParser()
    ap.add_argument("glb")
    ap.add_argument("--name", default="Mann_01")
    ap.add_argument("--figur", nargs=2, default=["Erwachsen", "m"])
    ap.add_argument("--textur", type=int, default=1024)
    ap.add_argument("--out", default=os.path.join(hier, "..", "..", "Assets", "Landschaft", "Menschen"))
    ap.add_argument("--probe", action="store_true", help="nur Posenbild rendern, nichts exportieren")
    ap.add_argument("--messen", action="store_true", help="nur die Gelenke aus dem Schnittraster ausgeben")
    ap.add_argument("--baby", action="store_true", help="Baby im Bündel: Höhe 0,22, Skelett Root/Hips/Head, Clips Stehen/Liegen/Schlafen")
    a = ap.parse_args()
    if a.baby:
        H = 0.22
        lp.new_scene()
        ob = lade(os.path.abspath(a.glb), H); ob.name = a.name
        rig = baby(ob, a.name, H)
        os.makedirs(a.out, exist_ok=True)
        textur_verkleinern(ob, 512, os.path.abspath(a.out), a.name)
        export(ob, rig, a.out, a.name)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(a.out, a.name + ".blend"))
        print("fertig:", os.path.join(a.out, a.name + ".fbx"))
        return
    d = me.figure_dims(*a.figur); H = d["H"]
    lp.new_scene()
    ob = lade(os.path.abspath(a.glb), H); ob.name = a.name
    gemessen = messe(ob, H, d)
    print("Messung:", gemessen)
    m = MASSE.get(a.name) or gemessen
    if m is None: raise SystemExit("keine Arme im Schnittraster gefunden; Gelenke in MASSE eintragen")
    if a.messen: return
    ruhepose(ob, H, m)
    rig = spielskelett(a.name + "_Rig", ob, H, m, d)
    leer = binde(ob, rig)
    print("Spielskelett: %d von %d Ecken ohne Gewicht" % (len(leer), len(ob.data.vertices)))
    arm = set(ob["armecken"]); del ob["armecken"]
    print("Armgewichte: %d Armecken, %d Rumpfecken von den Armen gelöst" % (len(arm), arme_nur_an_armen(ob, arm, H)))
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
