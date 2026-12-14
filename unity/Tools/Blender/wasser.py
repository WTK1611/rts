#!/usr/bin/env python3
"""Wasser und Ufer (Low Poly) für Unity – Blender als Python-Modul (bpy).

Modelle:
  Wasserflaeche_01   eine Kachel (1 × 1) Wasser mit Wellen-Facetten, vier Jahreszeiten (Winter = Eis)
  Wasserflaeche_04   4 × 4 Kacheln am Stück (Seen), vier Jahreszeiten
  Wasserfall_01      Terrassenstufe (1 hoch) mit fallendem Wasser, Gischt und Becken; Winter = Eisvorhang
  Fisch_01/02/03     Forelle, Lachs, Hecht mit Mini-Skelett (Root, Body, Tail) und Clips Schwimmen, Springen
  Eiszapfen_01       Eiszapfenreihe für Felskanten (nur Winter)
  Geysir_01          Sinterterrasse mit Becken (in allen Jahreszeiten gleich)
  Geysir_Fontaene_01 Wassersäule mit Gischt, getrennt, zum Ein-/Ausblenden

Nur Farben, keine Texturen. Maßstab: 1 Einheit = 1 Kachel. Wasser liegt bei z = 0 (Wasserspiegel).
Aufruf: python3 wasser.py [--render]
"""
import argparse, math, os, random, sys
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lowpoly as lp
from kleinpflanzen import Builder, ORDER, GROUND
from menschen import RigBuilder, box, quad, action_fcurves, key_all, reset_pose, set_root
from tiere import rotw

COLORS = {
    "Wasser":        (0.28, 0.64, 0.72), "Wasser_Hell": (0.42, 0.76, 0.80), "Wasser_Tief": (0.16, 0.44, 0.60),
    "Gischt":        (0.92, 0.96, 0.97), "Eis": (0.78, 0.88, 0.94), "Eis_Hell": (0.90, 0.95, 0.98), "Eis_Dunkel": (0.62, 0.76, 0.86),
    "Fels":          (0.50, 0.48, 0.44), "Fels_Hell": (0.62, 0.60, 0.55), "Fels_Dunkel": (0.36, 0.34, 0.31),
    "Sinter":        (0.90, 0.84, 0.70), "Sinter_Hell": (0.96, 0.92, 0.82), "Sinter_Orange": (0.86, 0.60, 0.30),
    "Moos":          (0.40, 0.58, 0.28), "Dampf": (0.93, 0.93, 0.95),
    "Fisch":         (0.48, 0.56, 0.44), "Fisch_Hell": (0.86, 0.84, 0.70), "Fisch_Rot": (0.80, 0.36, 0.30),
    "Fisch_Punkte":  (0.22, 0.20, 0.18), "Flosse": (0.40, 0.44, 0.36), "Auge": (0.10, 0.08, 0.06),
}
MATS = list(COLORS.keys())
SEASON = {   # Wasser je Jahreszeit; Winter = Eis
    "Fruehling": {"Wasser": (0.30, 0.66, 0.74), "Wasser_Hell": (0.46, 0.78, 0.82), "Wasser_Tief": (0.18, 0.46, 0.62), "Moos": (0.50, 0.70, 0.32)},
    "Sommer":    {"Wasser": (0.28, 0.64, 0.72), "Wasser_Hell": (0.42, 0.76, 0.80), "Wasser_Tief": (0.16, 0.44, 0.60), "Moos": (0.40, 0.58, 0.28)},
    "Herbst":    {"Wasser": (0.26, 0.56, 0.64), "Wasser_Hell": (0.40, 0.68, 0.72), "Wasser_Tief": (0.14, 0.38, 0.52), "Moos": (0.52, 0.52, 0.26)},
    "Winter":    {"Wasser": (0.78, 0.88, 0.94), "Wasser_Hell": (0.90, 0.95, 0.98), "Wasser_Tief": (0.62, 0.76, 0.86), "Moos": (0.92, 0.94, 0.96)},
}
FISH = {   # Länge, Höhe, Farben
    "Fisch_01": dict(L=0.22, H=0.05, name="Forelle", Fisch=(0.48, 0.56, 0.44), Fisch_Hell=(0.86, 0.84, 0.70), Fisch_Rot=(0.80, 0.36, 0.30), dots=6),
    "Fisch_02": dict(L=0.32, H=0.07, name="Lachs", Fisch=(0.52, 0.58, 0.60), Fisch_Hell=(0.88, 0.88, 0.84), Fisch_Rot=(0.86, 0.42, 0.34), dots=3),
    "Fisch_03": dict(L=0.40, H=0.06, name="Hecht", Fisch=(0.42, 0.50, 0.30), Fisch_Hell=(0.80, 0.80, 0.56), Fisch_Rot=(0.60, 0.62, 0.36), dots=8),
}


def colors_season(season, extra=None):
    c = dict(COLORS); c.update(SEASON[season]); c.update(extra or {}); return c


# ----------------------------------------------------------------- Wasserfläche
def water_tile(b, rng, n, size, season, z0=0.0):
    """n × n Kacheln als Facetten-Netz: Ecken leicht versetzt, Dreiecke in drei Blautönen."""
    half = size * n / 2
    pts = {}
    for i in range(n * 2 + 1):
        for j in range(n * 2 + 1):
            x = -half + i * size / 2; y = -half + j * size / 2
            edge = i in (0, n * 2) or j in (0, n * 2)
            dx = 0 if edge else rng.uniform(-0.09, 0.09) * size
            dy = 0 if edge else rng.uniform(-0.09, 0.09) * size
            dz = 0 if edge or season == "Winter" else rng.uniform(-0.012, 0.012)
            pts[(i, j)] = b.v(x + dx, y + dy, z0 + dz)
    mats = ["Wasser", "Wasser", "Wasser_Hell", "Wasser_Tief"] if season != "Winter" else ["Eis", "Eis", "Eis_Hell", "Eis_Dunkel"]
    for i in range(n * 2):
        for j in range(n * 2):
            a, c2, d, e = pts[(i, j)], pts[(i + 1, j)], pts[(i + 1, j + 1)], pts[(i, j + 1)]
            if (i + j) % 2 == 0:
                b.face((a, c2, d), rng.choice(mats)); b.face((a, d, e), rng.choice(mats))
            else:
                b.face((a, c2, e), rng.choice(mats)); b.face((c2, d, e), rng.choice(mats))
    if season == "Winter":   # Risse / Schneeflecken auf dem Eis
        for k in range(n * n):
            x = rng.uniform(-half * 0.8, half * 0.8); y = rng.uniform(-half * 0.8, half * 0.8); r = rng.uniform(0.06, 0.16) * size
            ring = b.ring(6, r, z0 + 0.004, x, y, rng.uniform(0, 1), wave=0.7)
            b.fan(ring, b.v(x, y, z0 + 0.006), "Gischt")


def build_water(name, n, season, seed=1):
    rng = random.Random(seed)
    b = Builder(MATS, "_" + season)
    water_tile(b, rng, n, 1.0, season)
    return b.finish("%s_%s" % (name, season), colors_season(season))


# ----------------------------------------------------------------- Wasserfall
def build_waterfall(season, seed=2):
    """Terrassenstufe: Felswand 1,0 hoch, 1,6 breit; Wasser fällt vom oberen Becken (z=1) ins untere (z=0)."""
    rng = random.Random(seed)
    b = Builder(MATS, "_" + season)
    winter = season == "Winter"
    W, H = 1.6, 1.0
    # Felswand mit zwei Vorsprüngen
    box(b, 0, 0.0, -0.3, H, W, 0.5, W * 0.95, 0.42, "Fels")
    box(b, -W * 0.36, -0.2, 0.0, H * 0.55, 0.28, 0.3, 0.2, 0.22, "Fels_Hell")
    box(b, W * 0.33, -0.22, 0.0, H * 0.35, 0.3, 0.26, 0.22, 0.2, "Fels_Dunkel")
    for sx in (-1, 1):   # Moos / Schnee an den Seiten
        box(b, sx * W * 0.42, -0.25, H * 0.75, H + 0.01, 0.16, 0.12, 0.2, 0.14, "Moos")
    # Oberes Becken (Wasser auf z=H), unteres Becken (z=0): kleine Facettenflächen
    b2 = Builder(MATS, "_" + season)
    water_tile(b, rng, 1, 0.9, season, z0=H + 0.002)
    for v in list(b.bm.verts)[-9 * 9:]:
        pass
    # unteres Becken breiter, vor der Wand
    base = len(b.bm.verts)
    water_tile(b, rng, 2, 0.75, season, z0=0.002)
    for v in list(b.bm.verts)[base:]: v.co.y -= 0.85
    # Fallendes Wasser: drei Bahnen, leicht gewölbt; im Winter Eisvorhang
    mat_a, mat_b = ("Eis", "Eis_Hell") if winter else ("Wasser_Hell", "Gischt")
    for k, (x0, w) in enumerate(((-0.25, 0.22), (0.02, 0.3), (0.3, 0.2))):
        y0 = -0.21 - rng.uniform(0.0, 0.04)
        top = [b.v(x0 - w / 2, y0, H + 0.03), b.v(x0 + w / 2, y0, H + 0.03)]
        mid = [b.v(x0 - w / 2 - 0.02, y0 - 0.06, H * 0.55), b.v(x0 + w / 2 + 0.02, y0 - 0.06, H * 0.55)]
        bot = [b.v(x0 - w / 2 - 0.06, y0 - 0.16, 0.02), b.v(x0 + w / 2 + 0.06, y0 - 0.16, 0.02)]
        b.face((top[0], top[1], mid[1], mid[0]), mat_a if k != 1 else mat_b, two_sided=True)
        b.face((mid[0], mid[1], bot[1], bot[0]), mat_b if k != 1 else mat_a, two_sided=True)
    # Gischt / Schnee am Fuß
    for k in range(7):
        x = rng.uniform(-0.55, 0.55); y = -0.35 - rng.uniform(0.0, 0.25); r = rng.uniform(0.05, 0.11)
        ring = b.ring(6, r, 0.01, x, y, rng.uniform(0, 1), wave=0.75)
        b.fan(ring, b.v(x, y, 0.03 + r * 0.4), "Gischt")
    if winter:   # Eiszapfen an der Kante
        for k in range(9):
            x = -0.7 + k * 0.175
            ring = b.ring(4, 0.02, H - 0.02, x, -0.24)
            b.fan(ring, b.v(x, -0.24, H - 0.02 - rng.uniform(0.08, 0.22)), "Eis_Hell", flip=True)
            b.fan(ring, b.v(x, -0.24, H - 0.01), "Eis_Hell")
    return b.finish("Wasserfall_01_%s" % season, colors_season(season))


# ----------------------------------------------------------------- Fische
def build_fish(name, f, x=0.0):
    L, H = f["L"], f["H"]
    b = RigBuilder(MATS, "_" + name)
    W = H * 0.55
    # Körper: Kopf (vorn, -Y) bis Schwanzwurzel; Rumpf an Body, hinteres Drittel an Tail
    b.part("Body")
    # Kopf-Kegel
    nose = b.v(0, -L * 0.5, 0.0)
    r1 = b.ring(6, 1.0, 0.0)
    for v in r1: v.co = Vector((v.co.x * W * 0.5, -L * 0.32, v.co.y * H * 0.45))
    b.fan(r1, nose, "Fisch_Hell", flip=True)
    r2 = b.ring(6, 1.0, 0.0)
    for v in r2: v.co = Vector((v.co.x * W * 0.55, -L * 0.05, v.co.y * H * 0.5))
    b.tube(r1, r2, "Fisch")
    r3 = b.ring(6, 1.0, 0.0)
    for v in r3: v.co = Vector((v.co.x * W * 0.4, L * 0.2, v.co.y * H * 0.38))
    b.tube(r2, r3, "Fisch")
    # Rückenflosse, Bauchflossen, Auge, Punkte, Seitenstreifen
    quad(b, (0, -L * 0.1, H * 0.48), (0, L * 0.12, H * 0.36), (0, L * 0.05, H * 0.75), (0, -L * 0.05, H * 0.8), "Flosse")
    quad(b, (0, -L * 0.05, H * 0.8), (0, L * 0.05, H * 0.75), (0, L * 0.12, H * 0.36), (0, -L * 0.1, H * 0.48), "Flosse")
    for sx in (-1, 1):
        quad(b, (sx * W * 0.4, -L * 0.18, -H * 0.2), (sx * W * 0.45, -L * 0.05, -H * 0.25), (sx * W * 0.8, -L * 0.02, -H * 0.5), (sx * W * 0.7, -L * 0.15, -H * 0.45), "Flosse")
        quad(b, (sx * W * 0.7, -L * 0.15, -H * 0.45), (sx * W * 0.8, -L * 0.02, -H * 0.5), (sx * W * 0.45, -L * 0.05, -H * 0.25), (sx * W * 0.4, -L * 0.18, -H * 0.2), "Flosse")
        quad(b, (sx * W * 0.52, -L * 0.36, H * 0.05), (sx * W * 0.52, -L * 0.32, H * 0.05), (sx * W * 0.52, -L * 0.32, H * 0.15), (sx * W * 0.52, -L * 0.36, H * 0.15), "Auge")
        quad(b, (sx * W * 0.52, -L * 0.36, H * 0.15), (sx * W * 0.52, -L * 0.32, H * 0.15), (sx * W * 0.52, -L * 0.32, H * 0.05), (sx * W * 0.52, -L * 0.36, H * 0.05), "Auge")
        quad(b, (sx * W * 0.56, -L * 0.28, -H * 0.04), (sx * W * 0.56, L * 0.18, -H * 0.03), (sx * W * 0.56, L * 0.18, H * 0.04), (sx * W * 0.56, -L * 0.28, H * 0.05), "Fisch_Rot")
        quad(b, (sx * W * 0.56, -L * 0.28, H * 0.05), (sx * W * 0.56, L * 0.18, H * 0.04), (sx * W * 0.56, L * 0.18, -H * 0.03), (sx * W * 0.56, -L * 0.28, -H * 0.04), "Fisch_Rot")
        rng = random.Random(hash(name) & 0xffff)
        for k in range(f["dots"]):
            y = rng.uniform(-L * 0.25, L * 0.15); z = rng.uniform(H * 0.1, H * 0.35); r = H * 0.06
            quad(b, (sx * W * 0.58, y - r, z - r), (sx * W * 0.58, y + r, z - r), (sx * W * 0.58, y + r, z + r), (sx * W * 0.58, y - r, z + r), "Fisch_Punkte")
            quad(b, (sx * W * 0.58, y - r, z + r), (sx * W * 0.58, y + r, z + r), (sx * W * 0.58, y + r, z - r), (sx * W * 0.58, y - r, z - r), "Fisch_Punkte")
    # Schwanz
    b.part("Tail")
    r4 = b.ring(6, 1.0, 0.0)
    for v in r4: v.co = Vector((v.co.x * W * 0.2, L * 0.4, v.co.y * H * 0.2))
    r3b = b.ring(6, 1.0, 0.0)
    for v in r3b: v.co = Vector((v.co.x * W * 0.4, L * 0.2, v.co.y * H * 0.38))
    b.tube(r3b, r4, "Fisch")
    quad(b, (0, L * 0.38, H * 0.1), (0, L * 0.5, H * 0.5), (0, L * 0.56, 0.0), (0, L * 0.5, -H * 0.5), "Flosse")
    quad(b, (0, L * 0.5, -H * 0.5), (0, L * 0.56, 0.0), (0, L * 0.5, H * 0.5), (0, L * 0.38, H * 0.1), "Flosse")
    b.fan(r4, b.v(0, L * 0.41, 0.0), "Fisch")
    ob, cols = b.finish(name, dict(COLORS, Fisch=f["Fisch"], Fisch_Hell=f["Fisch_Hell"], Fisch_Rot=f["Fisch_Rot"]))
    i = 0
    for bone, vs in b.groups.items():
        vg = ob.vertex_groups.new(name=bone); vg.add(list(range(i, i + len(vs))), 1.0, "REPLACE"); i += len(vs)
    arm = bpy.data.armatures.new(name + "_Rig"); rig = bpy.data.objects.new(name + "_Rig", arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.edit_bones
    e = eb.new("Root"); e.head = (0, 0, 0); e.tail = (0, 0, H * 0.5)
    bo = eb.new("Body"); bo.head = (0, L * 0.2, 0); bo.tail = (0, -L * 0.5, 0); bo.parent = e
    ta = eb.new("Tail"); ta.head = (0, L * 0.2, 0); ta.tail = (0, L * 0.56, 0); ta.parent = bo
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"
    ob.parent = rig; mod = ob.modifiers.new("Skelett", "ARMATURE"); mod.object = rig
    rig.location = (x, 0, 0)
    # Clips
    ad = rig.animation_data_create(); acts = {}
    for clip, n in (("Schwimmen", 24), ("Springen", 36)):
        act = bpy.data.actions.new(clip); ad.action = act
        if hasattr(act, "slots"): ad.action_slot = act.slots.new(id_type="OBJECT", name=rig.name)
        acts[clip] = act
        for fr in range(0, n + 1):
            t = fr / n; reset_pose(rig)
            if clip == "Schwimmen":
                rotw(rig, "Body", az=6 * math.sin(2 * math.pi * t)); rotw(rig, "Tail", az=-28 * math.sin(2 * math.pi * t + 0.8))
            else:   # Sprung: Bogen nach oben, Körper dreht mit der Flugbahn
                up = math.sin(math.pi * t) * L * 1.6
                rotw(rig, "Root", ax=-50 + 100 * t); rotw(rig, "Tail", az=35 * math.sin(2 * math.pi * t * 2))
                set_root(rig, up=up, forward=L * 1.5 * (t - 0.5))
            key_all(rig, fr)
        act.use_frame_range = True; act.frame_start = 0; act.frame_end = n
        for fc in action_fcurves(act):
            for kp in fc.keyframe_points: kp.interpolation = "LINEAR"
    ad.action = acts["Schwimmen"]
    if hasattr(acts["Schwimmen"], "slots"): ad.action_slot = acts["Schwimmen"].slots[0]
    bpy.context.scene.frame_set(0)
    return ob, rig, cols


# ----------------------------------------------------------------- Eiszapfen, Geysir
def build_icicles(seed=3):
    rng = random.Random(seed)
    b = Builder(MATS, "")
    box(b, 0, 0, -0.02, 0.0, 1.0, 0.12, 1.0, 0.12, "Eis")
    for k in range(12):
        x = -0.46 + k * 0.084 + rng.uniform(-0.01, 0.01); r = rng.uniform(0.012, 0.028)
        ring = b.ring(5, r, -0.02, x, rng.uniform(-0.03, 0.03))
        b.fan(ring, b.v(x, 0.0, -0.02 - rng.uniform(0.08, 0.3)), "Eis_Hell" if k % 2 else "Eis", flip=True)
        b.fan(ring, b.v(x, 0.0, -0.01), "Eis")
    return b.finish("Eiszapfen_01", COLORS)


def build_geyser(seed=4):
    """Sinterterrasse: drei flache Stufen, Becken mit heißem Wasser (türkis), orange Sinterränder."""
    rng = random.Random(seed)
    b = Builder(MATS, "")
    for k, (r, z, mat) in enumerate(((1.4, 0.0, "Sinter"), (1.05, 0.12, "Sinter_Hell"), (0.7, 0.24, "Sinter"))):
        ring0 = b.ring(14, r, z, 0, 0, rng.uniform(0, 1), wave=0.88)
        ring1 = b.ring(14, r * 0.92, z + 0.12, 0, 0, rng.uniform(0, 1), wave=0.9)
        if k == 0:
            b.fan(ring0, b.v(0, 0, z - 0.05), "Sinter", flip=True)
        b.tube(ring0, ring1, "Sinter_Orange" if k != 1 else "Sinter")
        if k < 2:
            top = b.ring(14, r * 0.92, z + 0.12, 0, 0, rng.uniform(0, 1), wave=0.9)
            b.tube(ring1, top, mat)   # schmaler Rand
            # Terrassenboden bis zur nächsten Stufe
            inner = b.ring(14, (1.05, 0.7)[k] * 1.02, z + 0.12, 0, 0, rng.uniform(0, 1), wave=0.9)
            b.tube(top, inner, mat)
            b.fan(inner, b.v(0, 0, z + 0.121), mat)
    # Becken oben
    rim = b.ring(12, 0.62, 0.36, 0, 0, 0.0, wave=0.9)
    inner = b.ring(12, 0.5, 0.30, 0, 0, 0.0, wave=0.9)
    b.tube(rim, inner, "Sinter_Orange")
    water = b.ring(12, 0.48, 0.31, 0, 0, 0.2, wave=0.85)
    b.tube(inner, water, "Wasser_Hell"); b.fan(water, b.v(0, 0, 0.312), "Wasser_Hell")
    # kleine Nebenbecken
    for k in range(3):
        a = k * 2.1 + 0.4; x, y = 0.9 * math.cos(a), 0.9 * math.sin(a)
        r0 = b.ring(8, 0.2, 0.125, x, y, rng.uniform(0, 1), wave=0.8); r1 = b.ring(8, 0.14, 0.10, x, y, 0.0, wave=0.8)
        b.tube(r0, r1, "Sinter_Orange"); b.fan(r1, b.v(x, y, 0.105), "Wasser")
    return b.finish("Geysir_01", COLORS)


def build_fountain(seed=5):
    rng = random.Random(seed)
    b = Builder(MATS, "")
    # Wassersäule 1,8 hoch, oben aufgefächert, Gischtkugeln
    a = b.ring(6, 0.10, 0.31); m = b.ring(6, 0.14, 1.2); t = b.ring(6, 0.30, 1.8, rot=0.3, wave=0.7)
    b.tube(a, m, "Wasser_Hell"); b.tube(m, t, "Gischt"); b.fan(t, b.v(0, 0, 1.75), "Gischt")
    for k in range(9):
        ang = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.15, 0.45); z = rng.uniform(1.1, 1.9); r = rng.uniform(0.05, 0.12)
        x, y = d * math.cos(ang), d * math.sin(ang)
        ring = b.ring(6, r, z, x, y, rng.uniform(0, 1), wave=0.8)
        b.fan(ring, b.v(x, y, z + r * 0.8), "Dampf"); b.fan(ring, b.v(x, y, z - r * 0.6), "Gischt", flip=True)
    return b.finish("Geysir_Fontaene_01", COLORS)


# ----------------------------------------------------------------- main
def main():
    ap = lp.default_args(argparse.ArgumentParser(), "Wasser")
    ap.add_argument("--render-only", action="store_true")
    ap.add_argument("--only", default="", help="nur Modelle, deren Name das enthält (z. B. Fisch)")
    a = ap.parse_args()
    nur = lambda n: not a.only or a.only in n
    if a.render_only: a.render = True
    import json
    os.makedirs(a.out, exist_ok=True)
    for season in ([] if a.render_only else ORDER):
        for name, n in (("Wasserflaeche_01", 1), ("Wasserflaeche_04", 4)):
            if not nur(name): continue
            lp.new_scene(); ob, cols = build_water(name, n, season, seed=1 if n == 1 else 2)
            lp.export(ob, a.out, "%s_%s" % (name, season), cols, save_blend=season == "Winter"); print(lp.stats(ob))
        if not nur("Wasserfall_01"): continue
        lp.new_scene(); ob, cols = build_waterfall(season)
        lp.export(ob, a.out, "Wasserfall_01_%s" % season, cols, save_blend=season == "Winter"); print(lp.stats(ob))
    for name, f in ({} if a.render_only else FISH).items():
        if not nur(name): continue
        lp.new_scene(); ob, rig, cols = build_fish(name, f)
        lp.export(ob, a.out, name, cols, save_blend=True, rig=rig); print(lp.stats(ob), "(%s) | Clips: Schwimmen, Springen" % f["name"])
    if not a.render_only and not a.only:
        lp.new_scene(); ob, cols = build_icicles(); lp.export(ob, a.out, "Eiszapfen_01", cols, save_blend=False); print(lp.stats(ob))
        lp.new_scene(); ob, cols = build_geyser(); lp.export(ob, a.out, "Geysir_01", cols, save_blend=True); print(lp.stats(ob))
        lp.new_scene(); ob, cols = build_fountain(); lp.export(ob, a.out, "Geysir_Fontaene_01", cols, save_blend=False); print(lp.stats(ob))
    if a.render:
        lp.new_scene(); objs = []
        for row, season in enumerate(ORDER):
            ob, _ = build_water("Wasserflaeche_01", 1, season); ob.location.y = row * 2.4; objs.append(ob)
            ob, _ = build_water("Wasserflaeche_04", 4, season, seed=2); ob.location.y = row * 2.4; objs.append(ob)
            ob, _ = build_waterfall(season); ob.location.y = row * 2.4; objs.append(ob)
        # Reihen nebeneinander statt hintereinander: alle in eine Zeile je Jahreszeit
        lp.render_row(objs, a.render_dir, "Wasser_Jahreszeiten", 1.0, [GROUND[s] for s in ORDER for _ in range(3)], None,
                      gap=4.6, samples=64, dist_scale=0.6, rows=4, row_gap=2.4, elev=2.0, xoff=0.1, placeholder=True, lens=35)
        lp.new_scene(); objs = []
        for name, f in FISH.items():
            ob, rig, cols = build_fish(name, f); rig.rotation_euler.z = math.radians(-60); rig.location.z = 0.15; objs.append(rig)
        for k in range(2):
            ob, rig, cols = build_fish("Fisch_02", FISH["Fisch_02"]); rig.rotation_euler.z = math.radians(-60)
            # Sprungpose
            reset_pose(rig); rotw(rig, "Root", ax=-50 + 100 * (0.3 + 0.4 * k)); set_root(rig, up=math.sin(math.pi * (0.3 + 0.4 * k)) * 0.5); objs.append(rig)
        lp.render_row(objs, a.render_dir, "Wasser_Fische", 0.5, [(0.42, 0.76, 0.80)] * len(objs), None,
                      gap=0.5, samples=64, dist_scale=0.5, elev=0.1, xoff=0.1, placeholder=True, lens=40)
        lp.new_scene(); objs = []
        ob, cols = build_icicles(); ob.location.z = 0.35; objs.append(ob)
        ob, cols = build_geyser(); objs.append(ob)
        ob2, cols = build_fountain(); ob2.location.x = 0; objs.append(ob2)
        lp.render_row(objs, a.render_dir, "Wasser_Geysir", 1.8, [(0.70, 0.78, 0.46)] * len(objs), None,
                      gap=2.4, samples=64, dist_scale=0.55, elev=0.3, xoff=0.1, placeholder=True, lens=35)


if __name__ == "__main__":
    main()
