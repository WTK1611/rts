#!/usr/bin/env python3
"""Menschen (Low Poly) für Unity mit Skelett und Animationsclips – Blender als Python-Modul (bpy).

Eine Grundfigur als Baukasten (Kopf, Rumpf, Arme, Beine, Haar, Bart, Fellkleidung, Gürtel in
Spielerfarbe), aus der Mann und Frau in sieben Altersklassen entstehen:

  Baby_01 (wird getragen), Kleinkind_M/W, Kind_M/W, Teen_M/W, Mann_01/Frau_01 (erwachsen),
  Mann_02/Frau_02 (mittleres Alter), Alt_M/Alt_W

Jede Figur hat eine Armature (Root, Hips, Spine, Chest, Neck, Head, Left/RightUpperArm, LowerArm,
Hand, Left/RightUpperLeg, LowerLeg, Foot), starre Hautgewichte (ein Körperteil = ein Knochen) und
elf Clips: Stehen, Laufen, Rennen, Knien, Liegen, Schlafen, Jagen, Springen, Tragen, Sammeln, Kaempfen.
Die Clips liegen als Aktionen in der FBX (in Unity „Rig|Laufen“ usw.).

Steckteile (eigene FBX ohne Skelett, Griffpunkt am Ursprung, Länge entlang +Z = Unity +Y):
  Korb, Speer, Bogen, Speerschleuder, Harpune, Keule, Federband, Maske, Stab, Stock, Fackel,
  Tragetuch (mit Baby), Umhang (Winter).

Nur Farben, keine Texturen. Maßstab: Erwachsener 0,68 hoch (1 Einheit = 1 Kachel).
Jahreszeiten wirken nur auf die Kleidung: eine FBX je Figur, die Fellfarben je Jahreszeit stehen
in Menschen_Jahreszeiten.farben.json (Unity tauscht die Materialfarbe).

Aufruf: python3 menschen.py [--render]
"""
import argparse, math, os, sys
import bpy, bmesh
from mathutils import Vector, Quaternion, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lowpoly as lp
from kleinpflanzen import Builder, ORDER, GROUND

FPS = 24

# ----------------------------------------------------------------- Farben (sRGB)
COLORS = {
    "Haut":          (0.91, 0.71, 0.54),   # Hautton 0 (Unity: 4 Stufen aus HumanLook)
    "Haut_Dunkel":   (0.79, 0.55, 0.38),
    "Haar":          (0.35, 0.23, 0.13),   # Haarfarbe aus HumanLook (schwarz, braun, rot, blond)
    "Haar_Grau":     (0.72, 0.70, 0.67),
    "Auge":          (0.14, 0.11, 0.09),
    "Fell":          (0.60, 0.42, 0.24),   # Fellkleidung Sommer
    "Fell_Hell":     (0.73, 0.54, 0.34),
    "Fell_Dunkel":   (0.49, 0.33, 0.19),
    "Leder":         (0.54, 0.35, 0.20),
    "Spielerfarbe":  (0.85, 0.20, 0.16),   # Gürtel, Haarband; Unity ersetzt je Spieler
    "Holz":          (0.55, 0.38, 0.22),
    "Holz_Dunkel":   (0.40, 0.27, 0.15),
    "Stein":         (0.52, 0.52, 0.50),
    "Knochen":       (0.90, 0.86, 0.76),
    "Feder":         (0.92, 0.90, 0.84),
    "Flamme":        (1.00, 0.60, 0.15),
    "Flamme_Hell":   (1.00, 0.88, 0.35),
    "Schnur":        (0.80, 0.72, 0.52),
    "Korb":          (0.76, 0.62, 0.36),
    "Korb_Dunkel":   (0.58, 0.45, 0.24),
}
# Kleidung je Jahreszeit (nur Farbwechsel; Winter dazu Steckteil Umhang)
SEASON_CLOTH = {
    "Fruehling": {"Fell": (0.62, 0.45, 0.27), "Fell_Hell": (0.75, 0.57, 0.37), "Fell_Dunkel": (0.50, 0.35, 0.20)},
    "Sommer":    {"Fell": (0.60, 0.42, 0.24), "Fell_Hell": (0.73, 0.54, 0.34), "Fell_Dunkel": (0.49, 0.33, 0.19)},
    "Herbst":    {"Fell": (0.55, 0.38, 0.22), "Fell_Hell": (0.68, 0.50, 0.30), "Fell_Dunkel": (0.44, 0.29, 0.16)},
    "Winter":    {"Fell": (0.52, 0.40, 0.28), "Fell_Hell": (0.80, 0.72, 0.60), "Fell_Dunkel": (0.40, 0.30, 0.20)},
}
MATS = list(COLORS.keys())

# ----------------------------------------------------------------- Figuren
# Höhe, Kopfanteil, Beinanteil, Schulterbreite (Anteil Höhe), Hüftbreite, Bauch, Vorbeugung (Grad)
AGES = {
    "Kleinkind": dict(h=0.32, head=0.33, leg=0.32, shoulder=0.30, hip=0.28, belly=1.15, stoop=0),
    "Kind":      dict(h=0.45, head=0.26, leg=0.40, shoulder=0.27, hip=0.24, belly=1.0, stoop=0),
    "Teen":      dict(h=0.60, head=0.21, leg=0.46, shoulder=0.26, hip=0.22, belly=0.95, stoop=0),
    "Erwachsen": dict(h=0.68, head=0.20, leg=0.47, shoulder=0.30, hip=0.24, belly=1.0, stoop=0),
    "Mittel":    dict(h=0.67, head=0.20, leg=0.46, shoulder=0.32, hip=0.26, belly=1.12, stoop=4),
    "Alt":       dict(h=0.66, head=0.21, leg=0.44, shoulder=0.28, hip=0.24, belly=1.0, stoop=22),
}
FIGURES = [  # (Dateiname, Altersklasse, Geschlecht)
    ("Kleinkind_M", "Kleinkind", "m"), ("Kleinkind_W", "Kleinkind", "w"),
    ("Kind_M", "Kind", "m"), ("Kind_W", "Kind", "w"),
    ("Teen_M", "Teen", "m"), ("Teen_W", "Teen", "w"),
    ("Mann_01", "Erwachsen", "m"), ("Frau_01", "Erwachsen", "w"),
    ("Mann_02", "Mittel", "m"), ("Frau_02", "Mittel", "w"),
    ("Alt_M", "Alt", "m"), ("Alt_W", "Alt", "w"),
]
CLIPS = ["Stehen", "Laufen", "Rennen", "Knien", "Liegen", "Schlafen", "Jagen", "Springen", "Tragen", "Sammeln", "Kaempfen"]


class RigBuilder(Builder):
    """Builder mit Vertex-Gruppen: jedes Körperteil gehört zu genau einem Knochen."""
    def __init__(self, mats, suffix=""):
        super().__init__(mats, suffix)
        self.groups = {}; self.cur = None

    def part(self, bone):
        self.cur = bone; self.groups.setdefault(bone, [])

    def v(self, x, y, z):
        vert = self.bm.verts.new((x, y, z))
        if self.cur: self.groups[self.cur].append(vert)
        return vert


def box(b, cx, cy, z0, z1, w0, d0, w1=None, d1=None, mat="Haut", rot=0.0, yoff1=0.0):
    """Kasten / Pyramidenstumpf: unten w0 × d0, oben w1 × d1 (Breite x, Tiefe y). yoff1 verschiebt die Oberseite."""
    w1 = w0 if w1 is None else w1; d1 = d0 if d1 is None else d1
    def ring(w, d, z, yo):
        pts = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]
        c, s = math.cos(rot), math.sin(rot)
        return [b.v(cx + x * c - y * s, cy + yo + x * s + y * c, z) for x, y in pts]
    a = ring(w0, d0, z0, 0.0); t = ring(w1, d1, z1, yoff1)
    b.face((a[3], a[2], a[1], a[0]), mat)       # Boden (Normale nach unten)
    b.face((t[0], t[1], t[2], t[3]), mat)       # Deckel
    for i in range(4):
        b.face((a[i], a[(i + 1) % 4], t[(i + 1) % 4], t[i]), mat)
    return a, t


def quad(b, p0, p1, p2, p3, mat):
    b.face((b.v(*p0), b.v(*p1), b.v(*p2), b.v(*p3)), mat)


# ----------------------------------------------------------------- Figur bauen
def figure_dims(age, sex):
    a = AGES[age]
    H = a["h"]
    head_h = H * a["head"]
    leg = H * a["leg"]
    neck = H * 0.03
    torso = H - head_h - leg - neck
    sh = H * a["shoulder"] * (1.0 if sex == "m" else 0.9)
    hip = H * a["hip"] * (1.0 if sex == "m" else 1.15)
    return dict(H=H, head_h=head_h, leg=leg, neck=neck, torso=torso, shoulder=sh, hip=hip, belly=a["belly"], stoop=a["stoop"])


def build_figure(name, age, sex, x=0.0):
    """Mesh + Armature. Figur blickt nach -Y (Blender) = +Z in Unity. Gibt (mesh, rig) zurück."""
    d = figure_dims(age, sex)
    H, head_h, leg, neck_h, torso, sh, hip = d["H"], d["head_h"], d["leg"], d["neck"], d["torso"], d["shoulder"], d["hip"]
    adult = age in ("Erwachsen", "Mittel", "Alt")
    old = age == "Alt"
    teen = age == "Teen"
    child = age in ("Kleinkind", "Kind")
    hair_mat = "Haar_Grau" if old else "Haar"
    b = RigBuilder(MATS)

    # --- Beine
    up_len = leg * 0.50; lo_len = leg * 0.42; foot_h = leg * 0.08
    leg_w = H * 0.07 * (1.15 if age == "Kleinkind" else 1.0)
    hip_z = leg
    for side, sx in (("Left", 1), ("Right", -1)):
        lx = sx * hip * 0.28
        b.part(side + "UpperLeg")
        if sex == "w" and not child:
            # Rock/Kleid: der Oberschenkel ist breiter und fellfarben (Kleid bis zum Knie)
            box(b, lx, 0, hip_z - up_len, hip_z, leg_w * 1.5, leg_w * 1.4, leg_w * 1.25, leg_w * 1.25, "Fell")
        else:
            box(b, lx, 0, hip_z - up_len, hip_z, leg_w * 0.95, leg_w * 0.95, leg_w * 1.2, leg_w * 1.15, "Leder" if adult or teen else "Fell_Hell")
        b.part(side + "LowerLeg")
        kz = hip_z - up_len
        box(b, lx, 0, kz - lo_len, kz, leg_w * 0.8, leg_w * 0.85, leg_w * 0.9, leg_w * 0.9, "Fell_Hell" if adult or teen else "Haut")
        b.part(side + "Foot")
        fz = kz - lo_len
        box(b, lx, -leg_w * 0.25, 0.0, foot_h, leg_w * 0.9, leg_w * 1.7, leg_w * 0.85, leg_w * 1.5, "Leder" if not child else "Haut")

    # --- Rumpf: Hüfte (Hips) und Brust (Chest) als zwei Stümpfe
    hips_h = torso * 0.42; chest_h = torso * 0.58
    belly = d["belly"]
    b.part("Hips")
    box(b, 0, 0, hip_z, hip_z + hips_h, hip * 0.95, hip * 0.62 * belly, hip * 1.0, hip * 0.66 * belly, "Fell")
    if adult or teen:   # Gürtel in Spielerfarbe
        box(b, 0, 0, hip_z + hips_h * 0.55, hip_z + hips_h * 0.75, hip * 1.04, hip * 0.70 * belly, hip * 1.04, hip * 0.70 * belly, "Spielerfarbe")
    b.part("Chest")
    cz = hip_z + hips_h
    box(b, 0, 0, cz, cz + chest_h, hip * 1.0, hip * 0.66 * belly, sh, hip * 0.62, "Fell" if sex == "m" or child else "Fell_Dunkel")
    if sex == "m" and adult:   # Fellhemd mit hellem Kragen
        box(b, 0, 0, cz + chest_h * 0.78, cz + chest_h * 1.0, sh * 0.92, hip * 0.64, sh * 1.02, hip * 0.66, "Fell_Hell")
    if sex == "w" and not child:  # Halsband / Besatz
        box(b, 0, 0, cz + chest_h * 0.85, cz + chest_h * 1.0, sh * 0.85, hip * 0.60, sh * 0.95, hip * 0.62, "Fell_Hell")

    # --- Hals, Kopf
    b.part("Neck")
    nz = cz + chest_h
    box(b, 0, 0, nz - 0.004, nz + neck_h, head_h * 0.34, head_h * 0.34, head_h * 0.34, head_h * 0.34, "Haut")
    b.part("Head")
    hz = nz + neck_h
    hw = head_h * (0.86 if child else 0.80); hd = head_h * 0.84
    box(b, 0, 0, hz, hz + head_h, hw * 0.92, hd * 0.92, hw, hd * 0.96, "Haut")
    # Nase, Augen
    ny = -hd * 0.46
    box(b, 0, ny - head_h * 0.03, hz + head_h * 0.40, hz + head_h * 0.52, head_h * 0.14, head_h * 0.08, head_h * 0.10, head_h * 0.06, "Haut_Dunkel")
    for sx in (-1, 1):
        ex = sx * hw * 0.22
        quad(b, (ex - head_h * 0.06, ny - 0.002, hz + head_h * 0.56), (ex + head_h * 0.06, ny - 0.002, hz + head_h * 0.56),
             (ex + head_h * 0.06, ny - 0.002, hz + head_h * 0.64), (ex - head_h * 0.06, ny - 0.002, hz + head_h * 0.64), "Auge")
    # Haar: Kappe oben und hinten
    cap0 = hz + head_h * 0.72
    box(b, 0, hd * 0.02, cap0, hz + head_h * 1.06, hw * 1.08, hd * 1.08, hw * 0.9, hd * 0.9, hair_mat)
    if sex == "w" or (child and sex == "w"):
        # langes Haar hinten bis zu den Schultern, bei Kindern zwei Zöpfe
        box(b, 0, hd * 0.40, hz - head_h * 0.35 if not child else hz + head_h * 0.1, cap0 + 0.004, hw * 0.9, hd * 0.34, hw * 1.0, hd * 0.34, hair_mat)
        if child or teen:
            for sx in (-1, 1):
                box(b, sx * hw * 0.52, hd * 0.05, hz - head_h * 0.25, hz + head_h * 0.75, head_h * 0.14, head_h * 0.16, head_h * 0.12, head_h * 0.14, hair_mat)
        if age in ("Mittel", "Alt"):  # hochgesteckt: Knoten
            box(b, 0, hd * 0.35, cap0 + head_h * 0.2, cap0 + head_h * 0.45, hw * 0.4, hd * 0.4, hw * 0.3, hd * 0.3, hair_mat)
        if adult or teen:  # Haarband in Spielerfarbe
            box(b, 0, 0, cap0 - head_h * 0.02, cap0 + head_h * 0.08, hw * 1.1, hd * 1.1, hw * 1.1, hd * 1.1, "Spielerfarbe")
    else:
        box(b, 0, hd * 0.42, hz + head_h * 0.35, cap0 + 0.004, hw * 0.95, hd * 0.26, hw * 1.02, hd * 0.26, hair_mat)
    if age == "Mittel":  # graue Strähnen an den Schläfen
        for sx in (-1, 1):
            box(b, sx * hw * 0.5, 0, hz + head_h * 0.55, cap0 + 0.002, head_h * 0.10, hd * 0.5, head_h * 0.08, hd * 0.5, "Haar_Grau")
    if sex == "m" and adult:  # Bart
        bl = {"Erwachsen": 0.28, "Mittel": 0.40, "Alt": 0.62}[age]
        box(b, 0, ny + head_h * 0.08, hz - head_h * bl, hz + head_h * 0.36, hw * 0.75, head_h * 0.22, hw * 0.9, head_h * 0.30, hair_mat)

    # --- Arme
    arm_len = torso * 1.25 + neck_h
    ua = arm_len * 0.48; la = arm_len * 0.40; hand = arm_len * 0.12
    aw = H * 0.055
    sz = nz - chest_h * 0.08   # Schulterhöhe
    for side, sx in (("Left", 1), ("Right", -1)):
        ax = sx * (sh / 2 + aw * 0.6)
        b.part(side + "UpperArm")
        box(b, ax, 0, sz - ua, sz, aw * 0.9, aw * 0.9, aw * 1.15, aw * 1.1, "Fell" if sex == "m" or child else "Fell_Dunkel")
        b.part(side + "LowerArm")
        ez = sz - ua
        box(b, ax, 0, ez - la, ez, aw * 0.75, aw * 0.75, aw * 0.85, aw * 0.85, "Haut")
        b.part(side + "Hand")
        wz = ez - la
        box(b, ax, 0, wz - hand, wz, aw * 0.8, aw * 0.5, aw * 0.75, aw * 0.5, "Haut")

    # --- Stock des Alten gehört zur Hand (Steckteil, hier nicht gebaut) – Umhang ist Steckteil.
    ob, cols = b.finish(name, COLORS)
    me = ob.data
    # Vertex-Gruppen: die Reihenfolge der Vertices im Mesh entspricht der Erzeugungsreihenfolge.
    # Wir rekonstruieren die Zuordnung über die Reihenfolge der part()-Aufrufe (gleich viele Vertices).
    counts = [(bone, len(vs)) for bone, vs in b.groups.items()]
    i = 0
    for bone, n in counts:
        vg = ob.vertex_groups.new(name=bone)
        vg.add(list(range(i, i + n)), 1.0, "REPLACE")
        i += n
    assert i == len(me.vertices), (i, len(me.vertices))

    rig = build_armature(name + "_Rig", d, sz, ua, la, hand, up_len, lo_len, foot_h, hip, sh, aw, leg_w)
    ob.parent = rig
    mod = ob.modifiers.new("Skelett", "ARMATURE"); mod.object = rig
    rig.location = (x, 0, 0)
    return ob, rig, cols, d


def build_armature(name, d, sz, ua, la, hand, up_len, lo_len, foot_h, hip, sh, aw, leg_w):
    arm = bpy.data.armatures.new(name)
    rig = bpy.data.objects.new(name, arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.edit_bones
    H, leg, torso, neck_h, head_h = d["H"], d["leg"], d["torso"], d["neck"], d["head_h"]
    hip_z = leg; hips_h = torso * 0.42; cz = hip_z + hips_h; nz = cz + torso * 0.58; hz = nz + neck_h
    def bone(n, head, tail, parent=None, connect=False):
        e = eb.new(n); e.head = Vector(head); e.tail = Vector(tail); e.roll = 0.0
        if parent: e.parent = eb[parent]; e.use_connect = connect
        return e
    bone("Root", (0, 0, 0), (0, 0, hip_z * 0.5))
    bone("Hips", (0, 0, hip_z), (0, 0, cz), "Root")
    bone("Spine", (0, 0, cz), (0, 0, cz + torso * 0.30), "Hips", True)
    bone("Chest", (0, 0, cz + torso * 0.30), (0, 0, nz), "Spine", True)
    bone("Neck", (0, 0, nz), (0, 0, hz), "Chest", True)
    bone("Head", (0, 0, hz), (0, 0, hz + head_h), "Neck", True)
    for side, sx in (("Left", 1), ("Right", -1)):
        ax = sx * (sh / 2 + aw * 0.6)
        bone(side + "Shoulder", (sx * sh * 0.15, 0, sz), (ax, 0, sz), "Chest")
        bone(side + "UpperArm", (ax, 0, sz), (ax, 0, sz - ua), side + "Shoulder")
        bone(side + "LowerArm", (ax, 0, sz - ua), (ax, 0, sz - ua - la), side + "UpperArm", True)
        bone(side + "Hand", (ax, 0, sz - ua - la), (ax, 0, sz - ua - la - hand), side + "LowerArm", True)
        lx = sx * hip * 0.28
        bone(side + "UpperLeg", (lx, 0, hip_z), (lx, 0, hip_z - up_len), "Hips")
        bone(side + "LowerLeg", (lx, 0, hip_z - up_len), (lx, 0, hip_z - up_len - lo_len), side + "UpperLeg", True)
        bone(side + "Foot", (lx, 0, foot_h * 0.9), (lx, -leg_w * 1.0, foot_h * 0.3), side + "LowerLeg")
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"
    return rig


# ----------------------------------------------------------------- Posen / Clips
def set_rot(rig, bone, fwd=0.0, side=0.0, twist=0.0):
    """Knochen relativ zur Ruhelage drehen (Grad). fwd: Spitze schwingt nach vorn (-Y) bzw. bei
    aufrechten Knochen (Rumpf/Kopf) neigt sich der Körper nach vorn; Fuß: Zehen nach unten.
    side: Spitze schwingt von der Körpermitte weg. twist: um die eigene Achse."""
    pb = rig.pose.bones[bone]; bn = pb.bone
    M = bn.matrix_local.to_3x3()
    dvec = (bn.tail_local - bn.head_local).normalized()
    if abs(dvec.z) > 0.5: sf = 1.0 if dvec.z > 0 else -1.0
    else: sf = 1.0                          # Fuß (zeigt nach -Y): +X dreht die Zehen nach unten
    ss = -1.0 if bn.head_local.x > 1e-4 else 1.0
    q = Quaternion((sf, 0, 0), math.radians(fwd)) @ Quaternion((0, ss, 0), math.radians(side)) @ Quaternion(dvec, math.radians(twist))
    pb.rotation_quaternion = (M.inverted().to_quaternion() @ q @ M.to_quaternion()).normalized()


def set_rot_world(rig, bone, q):
    """Knochen um eine Welt-Drehung (Quaternion) relativ zur Ruhelage drehen."""
    pb = rig.pose.bones[bone]; M = pb.bone.matrix_local.to_3x3()
    pb.rotation_quaternion = (M.inverted().to_quaternion() @ q @ M.to_quaternion()).normalized()


def set_root(rig, up=0.0, forward=0.0):
    """Root verschieben: up = Welt-Z, forward = Welt -Y (Root-Knochen zeigt nach oben)."""
    pb = rig.pose.bones["Root"]
    M = pb.bone.matrix_local.to_3x3()
    pb.location = M.inverted() @ Vector((0.0, -forward, up))


def key_all(rig, frame):
    for pb in rig.pose.bones:
        pb.keyframe_insert("rotation_quaternion", frame=frame)
    rig.pose.bones["Root"].keyframe_insert("location", frame=frame)


def reset_pose(rig):
    for pb in rig.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)


def pose_frame(rig, clip, t, d):
    """Stellt die Pose für Clip `clip` bei Phase t (0..1) ein. d: Figurmaße."""
    reset_pose(rig)
    r = lambda *a, **k: set_rot(rig, *a, **k)
    s = lambda ph: math.sin(2 * math.pi * ph)
    c = lambda ph: math.cos(2 * math.pi * ph)
    stoop = d["stoop"]
    r("Spine", fwd=stoop * 0.6); r("Chest", fwd=stoop * 0.4); r("Head", fwd=-stoop * 0.5)
    lo_len = d["leg"] * 0.42; up_len = d["leg"] * 0.50
    if clip == "Stehen":
        r("Chest", fwd=stoop * 0.4 + 2.0 * s(t)); r("Head", fwd=-stoop * 0.5 + 1.5 * s(t + 0.25))
        r("LeftUpperArm", side=6 + 2 * s(t)); r("RightUpperArm", side=6 + 2 * s(t + 0.5))
        r("LeftLowerArm", fwd=8); r("RightLowerArm", fwd=8)
    elif clip in ("Laufen", "Tragen"):
        amp = 28 if clip == "Laufen" else 22
        r("LeftUpperLeg", fwd=amp * s(t)); r("RightUpperLeg", fwd=-amp * s(t))
        r("LeftLowerLeg", fwd=-max(0.0, 45 * s(t + 0.25)) - 4); r("RightLowerLeg", fwd=-max(0.0, -45 * s(t + 0.25)) - 4)
        r("LeftFoot", fwd=8 * s(t + 0.5)); r("RightFoot", fwd=-8 * s(t + 0.5))
        if clip == "Laufen":
            r("LeftUpperArm", fwd=-22 * s(t), side=5); r("RightUpperArm", fwd=22 * s(t), side=5)
            r("LeftLowerArm", fwd=20); r("RightLowerArm", fwd=20)
        else:   # Last vor der Brust: beide Arme angewinkelt nach vorn
            r("LeftUpperArm", fwd=40, side=4); r("RightUpperArm", fwd=40, side=4)
            r("LeftLowerArm", fwd=85); r("RightLowerArm", fwd=85)
            r("Spine", fwd=stoop * 0.6 - 4)
        r("Hips", twist=4 * s(t)); r("Chest", fwd=stoop * 0.4 + 3, twist=-6 * s(t))
        set_root(rig, up=0.012 * abs(c(t)) - 0.006)
    elif clip == "Rennen":
        r("LeftUpperLeg", fwd=48 * s(t) - 5); r("RightUpperLeg", fwd=-48 * s(t) - 5)
        r("LeftLowerLeg", fwd=-max(0.0, 85 * s(t + 0.2)) - 10); r("RightLowerLeg", fwd=-max(0.0, -85 * s(t + 0.2)) - 10)
        r("LeftFoot", fwd=12 * s(t + 0.5)); r("RightFoot", fwd=-12 * s(t + 0.5))
        r("LeftUpperArm", fwd=-45 * s(t) + 10, side=8); r("RightUpperArm", fwd=45 * s(t) + 10, side=8)
        r("LeftLowerArm", fwd=85); r("RightLowerArm", fwd=85)
        r("Spine", fwd=stoop * 0.6 + 12); r("Chest", fwd=stoop * 0.4 + 4, twist=-10 * s(t)); r("Hips", twist=6 * s(t))
        set_root(rig, up=0.03 * abs(c(t)) - 0.01)
    elif clip == "Knien":
        # rechtes Knie am Boden (Schienbein liegt hinten), linker Fuß steht vorn
        r("RightUpperLeg", fwd=-5); r("RightLowerLeg", fwd=-92); r("RightFoot", fwd=40)
        r("LeftUpperLeg", fwd=88); r("LeftLowerLeg", fwd=-88); r("LeftFoot", fwd=0)
        r("LeftUpperArm", fwd=35, side=6); r("LeftLowerArm", fwd=60)
        r("RightUpperArm", fwd=10 + 3 * s(t), side=8); r("RightLowerArm", fwd=25)
        r("Spine", fwd=stoop * 0.6 + 8 + 2 * s(t)); r("Head", fwd=-stoop * 0.5 + 6)
        set_root(rig, up=-lo_len * 0.95, forward=0.0)
    elif clip in ("Liegen", "Schlafen"):
        # auf dem Rücken (Liegen) bzw. auf der Seite (Schlafen); Root so tief, dass die Hüfte am Boden liegt
        hip_half = d["hip"] * 0.66 * d["belly"] / 2
        if clip == "Liegen":
            r("Hips", fwd=-90)
            r("LeftUpperArm", side=12); r("RightUpperArm", side=12)
            r("LeftLowerArm", fwd=10); r("RightLowerArm", fwd=10)
            r("LeftUpperLeg", fwd=-2); r("RightUpperLeg", fwd=-2)
            r("Head", fwd=-stoop * 0.5 - 4)
            r("Chest", fwd=stoop * 0.4 + 2 * s(t))
            up = -d["leg"] + hip_half
            set_root(rig, up=up, forward=0.0)
            # Beine liegen flach: Oberschenkel in der Hüftdrehung mitgedreht, nur Fuß anwinkeln
            r("LeftFoot", fwd=-30); r("RightFoot", fwd=-30)
        else:
            # auf der linken Seite, Kopf nach +Y: erst auf den Rücken (um X), dann um die Längsachse (Y) rollen
            set_rot_world(rig, "Hips", Quaternion((0, 1, 0), math.radians(90)) @ Quaternion((1, 0, 0), math.radians(-90)))
            r("LeftUpperLeg", fwd=55); r("RightUpperLeg", fwd=45)
            r("LeftLowerLeg", fwd=-70); r("RightLowerLeg", fwd=-60)
            r("LeftUpperArm", fwd=70, side=5); r("LeftLowerArm", fwd=80)
            r("RightUpperArm", fwd=40, side=10); r("RightLowerArm", fwd=95)
            r("Spine", fwd=stoop * 0.6 + 10); r("Chest", fwd=stoop * 0.4 + 6 + 2 * s(t)); r("Head", fwd=-stoop * 0.5 + 12)
            set_root(rig, up=-d["leg"] + d["shoulder"] * 0.5, forward=0.0)
    elif clip == "Jagen":
        # Speerwurf: Ausholen (0–0,45), Stoß nach vorn (0,45–0,65), Nachschwingen
        if t < 0.45: p = t / 0.45; wind = p; thrust = 0.0
        elif t < 0.65: p = (t - 0.45) / 0.2; wind = 1.0 - p; thrust = p
        else: p = (t - 0.65) / 0.35; wind = 0.0; thrust = 1.0 - p * 0.6
        r("RightUpperArm", fwd=-110 * wind + 70 * thrust + 10, side=35 + 20 * wind)
        r("RightLowerArm", fwd=70 * wind + 15)
        r("RightHand", fwd=-20 * wind)
        r("LeftUpperArm", fwd=55 + 25 * wind, side=10); r("LeftLowerArm", fwd=10)
        r("LeftUpperLeg", fwd=28 + 10 * thrust); r("LeftLowerLeg", fwd=-35 - 10 * thrust)
        r("RightUpperLeg", fwd=-22, side=8); r("RightLowerLeg", fwd=-10)
        r("Hips", twist=-25 * wind + 15 * thrust); r("Chest", fwd=stoop * 0.4 + 8 + 14 * thrust, twist=-20 * wind + 20 * thrust)
        r("Head", fwd=-stoop * 0.5 - 4)
        set_root(rig, up=-0.03, forward=0.03 * thrust)
    elif clip == "Springen":
        # Hocke (0–0,3), Absprung/Flug (0,3–0,7), Landung (0,7–1)
        if t < 0.3: p = t / 0.3; crouch = p; air = 0.0
        elif t < 0.7: p = (t - 0.3) / 0.4; crouch = max(0.0, 1 - p * 3); air = math.sin(p * math.pi)
        else: p = (t - 0.7) / 0.3; crouch = math.sin(p * math.pi) * 0.8; air = 0.0
        kb = 70 * crouch + 25 * air
        r("LeftUpperLeg", fwd=kb * 0.8); r("RightUpperLeg", fwd=kb * 0.8)
        r("LeftLowerLeg", fwd=-kb * 1.3); r("RightLowerLeg", fwd=-kb * 1.3)
        r("LeftFoot", fwd=25 * air - 10 * crouch); r("RightFoot", fwd=25 * air - 10 * crouch)
        r("LeftUpperArm", fwd=-60 * crouch - 150 * air, side=15 + 25 * air); r("RightUpperArm", fwd=-60 * crouch - 150 * air, side=15 + 25 * air)
        r("LeftLowerArm", fwd=20); r("RightLowerArm", fwd=20)
        r("Spine", fwd=stoop * 0.6 + 25 * crouch - 5 * air); r("Head", fwd=-stoop * 0.5 - 10 * crouch)
        set_root(rig, up=-up_len * 0.55 * crouch + 0.30 * air)
    elif clip == "Sammeln":
        # bücken, greifen, zum Korb an der Hüfte zurück
        ph = (1 - math.cos(2 * math.pi * t)) / 2        # 0 → 1 → 0
        r("Spine", fwd=stoop * 0.6 + 45 * ph); r("Chest", fwd=stoop * 0.4 + 20 * ph); r("Head", fwd=-stoop * 0.5 - 25 * ph)
        r("LeftUpperLeg", fwd=15 * ph); r("RightUpperLeg", fwd=12 * ph, side=6)
        r("LeftLowerLeg", fwd=-25 * ph); r("RightLowerLeg", fwd=-20 * ph)
        r("RightUpperArm", fwd=35 + 55 * ph, side=8); r("RightLowerArm", fwd=20 - 10 * ph)
        r("LeftUpperArm", fwd=30, side=8); r("LeftLowerArm", fwd=80)   # hält den Korb
        set_root(rig, up=-0.04 * ph)
    elif clip == "Kaempfen":
        # Keulenschlag: ausholen über dem Kopf (0–0,4), Schlag nach unten (0,4–0,6), zurück
        if t < 0.4: p = t / 0.4; wind = p; hit = 0.0
        elif t < 0.6: p = (t - 0.4) / 0.2; wind = 1 - p; hit = p
        else: p = (t - 0.6) / 0.4; wind = 0.0; hit = 1 - p
        r("RightUpperArm", fwd=-160 * wind + 60 * hit + 20, side=30 + 15 * wind)
        r("RightLowerArm", fwd=60 * wind + 20)
        r("LeftUpperArm", fwd=60, side=25); r("LeftLowerArm", fwd=95)   # Deckung
        r("LeftUpperLeg", fwd=22, side=12); r("RightUpperLeg", fwd=-15, side=12)
        r("LeftLowerLeg", fwd=-30); r("RightLowerLeg", fwd=-15)
        r("Hips", twist=-20 * wind + 15 * hit); r("Chest", fwd=stoop * 0.4 + 5 + 25 * hit, twist=-15 * wind + 15 * hit)
        r("Head", fwd=-stoop * 0.5 - 6)
        set_root(rig, up=-0.04 - 0.03 * hit)


def action_fcurves(act):
    """F-Curves einer Aktion (Blender 4.4+: in Layern/Strips/Channelbags, davor act.fcurves)."""
    if hasattr(act, "fcurves"): return list(act.fcurves)
    out = []
    for layer in act.layers:
        for strip in layer.strips:
            for bag in strip.channelbags: out.extend(bag.fcurves)
    return out


CLIP_LEN = {"Stehen": 48, "Laufen": 24, "Rennen": 16, "Knien": 48, "Liegen": 48, "Schlafen": 72,
            "Jagen": 36, "Springen": 30, "Tragen": 30, "Sammeln": 48, "Kaempfen": 28}


def add_clips(rig, d, names=CLIPS):
    ad = rig.animation_data_create()
    acts = {}
    for clip in names:
        act = bpy.data.actions.new(clip)
        ad.action = act
        if hasattr(act, "slots"):
            slot = act.slots.new(id_type="OBJECT", name=rig.name) if len(act.slots) == 0 else act.slots[0]
            ad.action_slot = slot
        acts[clip] = act
        n = CLIP_LEN[clip]
        step = 2 if n > 30 else 1
        for f in list(range(0, n + 1, step)):
            pose_frame(rig, clip, (f % n) / n if clip not in ("Jagen", "Springen", "Kaempfen", "Sammeln") else f / n, d)
            key_all(rig, f)
        act.use_frame_range = True
        act.frame_start = 0; act.frame_end = n
        if hasattr(act, "use_cyclic"): act.use_cyclic = clip in ("Stehen", "Laufen", "Rennen", "Tragen")
        # lineare Interpolation (Rotation gleichmäßig)
        for fc in action_fcurves(act):
            for kp in fc.keyframe_points: kp.interpolation = "LINEAR" if clip in ("Laufen", "Rennen", "Tragen") else "BEZIER"
    first = acts[names[0]]
    ad.action = first
    if hasattr(first, "slots"): ad.action_slot = first.slots[0]
    bpy.context.scene.frame_set(0)


# ----------------------------------------------------------------- Baby
def build_baby(name, x=0.0):
    """Baby im Fellbündel (wird getragen). Skelett: Root, Hips, Head."""
    H = 0.22
    b = RigBuilder(MATS)
    b.part("Hips")
    box(b, 0, 0, 0.0, H * 0.62, H * 0.42, H * 0.36, H * 0.46, H * 0.40, "Fell_Hell")
    box(b, 0, 0, H * 0.25, H * 0.40, H * 0.47, H * 0.41, H * 0.47, H * 0.41, "Spielerfarbe")
    b.part("Head")
    hz = H * 0.62; hh = H * 0.38
    box(b, 0, 0, hz, hz + hh, hh * 0.9, hh * 0.9, hh * 0.95, hh * 0.9, "Haut")
    box(b, 0, hh * 0.02, hz + hh * 0.75, hz + hh * 1.05, hh * 1.0, hh * 1.0, hh * 0.85, hh * 0.85, "Haar")
    ny = -hh * 0.46
    for sx in (-1, 1):
        ex = sx * hh * 0.2
        quad(b, (ex - hh * 0.06, ny - 0.001, hz + hh * 0.5), (ex + hh * 0.06, ny - 0.001, hz + hh * 0.5),
             (ex + hh * 0.06, ny - 0.001, hz + hh * 0.58), (ex - hh * 0.06, ny - 0.001, hz + hh * 0.58), "Auge")
    ob, cols = b.finish(name, COLORS)
    i = 0
    for bone, vs in b.groups.items():
        vg = ob.vertex_groups.new(name=bone); vg.add(list(range(i, i + len(vs))), 1.0, "REPLACE"); i += len(vs)
    arm = bpy.data.armatures.new(name + "_Rig"); rig = bpy.data.objects.new(name + "_Rig", arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    e = arm.edit_bones.new("Root"); e.head = (0, 0, 0); e.tail = (0, 0, H * 0.3)
    h = arm.edit_bones.new("Hips"); h.head = (0, 0, H * 0.05); h.tail = (0, 0, hz); h.parent = e
    k = arm.edit_bones.new("Head"); k.head = (0, 0, hz); k.tail = (0, 0, hz + hh); k.parent = h; k.use_connect = True
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"
    ob.parent = rig; mod = ob.modifiers.new("Skelett", "ARMATURE"); mod.object = rig
    rig.location = (x, 0, 0)
    # Clips: Stehen (Strampeln), Liegen, Schlafen
    ad = rig.animation_data_create(); acts = {}
    for clip, n in (("Stehen", 48), ("Liegen", 48), ("Schlafen", 72)):
        act = bpy.data.actions.new(clip); ad.action = act
        if hasattr(act, "slots"): ad.action_slot = act.slots.new(id_type="OBJECT", name=rig.name)
        acts[clip] = act
        for f in range(0, n + 1, 4):
            t = f / n
            reset_pose(rig)
            if clip == "Stehen":
                set_rot(rig, "Head", fwd=4 * math.sin(2 * math.pi * t), side=3 * math.sin(2 * math.pi * t + 1))
            else:
                set_rot(rig, "Hips", fwd=-90); set_rot(rig, "Head", fwd=-6 + 2 * math.sin(2 * math.pi * t))
                set_root(rig, up=-H * 0.0 + 0.0)
                pb = rig.pose.bones["Root"]; M = pb.bone.matrix_local.to_3x3()
                pb.location = M.inverted() @ Vector((0, 0, -H * 0.05 + H * 0.20))
            key_all(rig, f)
        act.use_frame_range = True; act.frame_start = 0; act.frame_end = n
    ad.action = acts["Stehen"]
    if hasattr(acts["Stehen"], "slots"): ad.action_slot = acts["Stehen"].slots[0]
    return ob, rig, cols, dict(H=H)


# ----------------------------------------------------------------- Steckteile
def stick(b, r, z0, z1, mat, n=6, cx=0.0, cy=0.0, r1=None):
    r1 = r if r1 is None else r1
    a = b.ring(n, r, z0, cx, cy); t = b.ring(n, r1, z1, cx, cy)
    b.tube(a, t, mat); b.fan(a, b.v(cx, cy, z0), mat, flip=True); b.fan(t, b.v(cx, cy, z1), mat)


def build_item(name):
    b = Builder(MATS, "")
    if name == "Speer":            # Griff bei 0, Spitze bei +0,9
        stick(b, 0.012, -0.35, 0.52, "Holz"); stick(b, 0.02, 0.50, 0.55, "Schnur", 8)
        t = b.ring(4, 0.03, 0.54); b.fan(t, b.v(0, 0, 0.66), "Stein"); b.fan(t, b.v(0, 0, 0.52), "Stein", flip=True)
    elif name == "Harpune":
        stick(b, 0.011, -0.30, 0.46, "Holz"); stick(b, 0.016, 0.44, 0.48, "Schnur", 8)
        t = b.ring(4, 0.02, 0.47); b.fan(t, b.v(0, 0, 0.60), "Knochen"); b.fan(t, b.v(0, 0, 0.46), "Knochen", flip=True)
        for k in range(3):   # Widerhaken
            z = 0.50 + k * 0.035
            quad(b, (0.0, 0.0, z), (0.0, 0.0, z + 0.02), (0.035, 0.0, z - 0.012), (0.03, 0.0, z - 0.016), "Knochen")
    elif name == "Speerschleuder":  # Brett mit Haken, Griff am Ursprung
        box(b, 0, 0, -0.02, 0.0, 0.04, 0.02, 0.03, 0.02, "Holz")
        box(b, 0, 0, 0.0, 0.40, 0.035, 0.018, 0.028, 0.016, "Holz")
        box(b, 0, -0.012, 0.38, 0.43, 0.014, 0.014, 0.012, 0.012, "Knochen", yoff1=-0.01)
    elif name == "Bogen":           # Griff am Ursprung, Bogen entlang Z gebogen nach -Y
        pts = [(-0.30, 0.0), (-0.22, -0.055), (-0.10, -0.075), (0.0, -0.08), (0.10, -0.075), (0.22, -0.055), (0.30, 0.0)]
        rings = [b.ring(5, 0.014 if abs(z) < 0.12 else 0.009, z, 0.0, y) for z, y in pts]
        for a, t in zip(rings, rings[1:]): b.tube(a, t, "Holz")
        b.fan(rings[0], b.v(0, 0, -0.31), "Holz", flip=True); b.fan(rings[-1], b.v(0, 0, 0.31), "Holz")
        quad(b, (0.002, 0.0, -0.30), (-0.002, 0.0, -0.30), (-0.002, 0.0, 0.30), (0.002, 0.0, 0.30), "Schnur")
        quad(b, (-0.002, 0.0, -0.30), (0.002, 0.0, -0.30), (0.002, 0.0, 0.30), (-0.002, 0.0, 0.30), "Schnur")
    elif name == "Keule":
        stick(b, 0.014, -0.08, 0.20, "Holz"); stick(b, 0.03, 0.18, 0.34, "Holz_Dunkel", 7, r1=0.045)
        t = b.ring(7, 0.045, 0.34); b.fan(t, b.v(0, 0, 0.37), "Holz_Dunkel")
    elif name == "Stab":            # Schamanenstab mit Schädel und Federn
        stick(b, 0.012, -0.30, 0.42, "Holz_Dunkel")
        box(b, 0, 0, 0.42, 0.50, 0.07, 0.065, 0.06, 0.06, "Knochen")
        for k in range(3):
            a = k * 2.1; quad(b, (0.03 * math.cos(a), 0.03 * math.sin(a), 0.40), (0.07 * math.cos(a), 0.07 * math.sin(a), 0.30),
                              (0.09 * math.cos(a), 0.09 * math.sin(a), 0.33), (0.045 * math.cos(a), 0.045 * math.sin(a), 0.41), "Feder")
            quad(b, (0.045 * math.cos(a), 0.045 * math.sin(a), 0.41), (0.09 * math.cos(a), 0.09 * math.sin(a), 0.33),
                 (0.07 * math.cos(a), 0.07 * math.sin(a), 0.30), (0.03 * math.cos(a), 0.03 * math.sin(a), 0.40), "Feder")
    elif name == "Stock":           # Gehstock des Alten: Griff oben am Ursprung, Fuß bei -0,5
        stick(b, 0.011, -0.50, 0.0, "Holz", r1=0.013); box(b, 0, -0.03, -0.01, 0.015, 0.03, 0.09, 0.028, 0.08, "Holz")
    elif name == "Fackel":
        stick(b, 0.012, -0.22, 0.10, "Holz"); stick(b, 0.02, 0.09, 0.14, "Schnur", 8)
        t = b.ring(6, 0.03, 0.14); b.fan(t, b.v(0, 0, 0.22), "Flamme"); b.fan(t, b.v(0, 0, 0.13), "Flamme", flip=True)
        t2 = b.ring(6, 0.018, 0.16, rot=0.5); b.fan(t2, b.v(0, 0, 0.27), "Flamme_Hell"); b.fan(t2, b.v(0, 0, 0.15), "Flamme_Hell", flip=True)
    elif name == "Korb":            # Griff (Henkel) am Ursprung, Korb hängt darunter
        a = b.ring(8, 0.06, -0.16); m = b.ring(8, 0.10, -0.06); t = b.ring(8, 0.095, -0.02)
        b.fan(a, b.v(0, 0, -0.165), "Korb_Dunkel", flip=True); b.tube(a, m, "Korb"); b.tube(m, t, "Korb_Dunkel")
        inner = b.ring(8, 0.08, -0.04); b.tube(t, inner, "Korb_Dunkel"); b.fan(inner, b.v(0, 0, -0.05), "Fell_Hell", flip=True)
        for k in range(3):   # Beeren obenauf
            a2 = k * 2.1; stick(b, 0.014, -0.05, -0.03, "Spielerfarbe", 5, 0.03 * math.cos(a2), 0.03 * math.sin(a2))
        quad(b, (-0.09, 0.0, -0.02), (-0.075, 0.0, -0.02), (-0.012, 0.0, 0.0), (-0.03, 0.0, 0.0), "Korb_Dunkel")
        quad(b, (0.075, 0.0, -0.02), (0.09, 0.0, -0.02), (0.03, 0.0, 0.0), (0.012, 0.0, 0.0), "Korb_Dunkel")
        box(b, 0, 0, -0.005, 0.005, 0.03, 0.012, 0.03, 0.012, "Korb_Dunkel")
    elif name == "Federband":       # Stirnband mit Federn, Ursprung = Kopfmitte, Kopfbreite 0,11
        r0 = 0.062
        a = b.ring(10, r0, -0.01); t = b.ring(10, r0, 0.01); b.tube(a, t, "Spielerfarbe")
        a2 = b.ring(10, r0 - 0.004, -0.01); t2 = b.ring(10, r0 - 0.004, 0.01); b.tube(t2, a2, "Spielerfarbe")
        for k, ang in enumerate((1.3, 1.57, 1.85)):
            x, y = (r0 - 0.005) * math.cos(ang), (r0 - 0.005) * math.sin(ang)
            quad(b, (x - 0.008, y, 0.0), (x + 0.008, y, 0.0), (x + 0.012, y + 0.02, 0.11 - abs(k - 1) * 0.02), (x - 0.012, y + 0.02, 0.11 - abs(k - 1) * 0.02), "Feder")
            quad(b, (x - 0.012, y + 0.02, 0.11 - abs(k - 1) * 0.02), (x + 0.012, y + 0.02, 0.11 - abs(k - 1) * 0.02), (x + 0.008, y, 0.0), (x - 0.008, y, 0.0), "Feder")
    elif name == "Maske":           # Schamanenmaske vor dem Gesicht, Ursprung = Kopfmitte
        y = -0.062
        box(b, 0, y, -0.05, 0.06, 0.10, 0.012, 0.11, 0.012, "Holz_Dunkel")
        for sx in (-1, 1):
            box(b, sx * 0.025, y - 0.006, 0.0, 0.02, 0.025, 0.006, 0.02, 0.006, "Knochen")
        box(b, 0, y - 0.01, -0.03, -0.01, 0.02, 0.012, 0.025, 0.008, "Spielerfarbe")
        for sx in (-1, 1):   # Hörner
            box(b, sx * 0.045, y + 0.004, 0.05, 0.11, 0.02, 0.016, 0.008, 0.008, "Knochen")
    elif name == "Tragetuch":       # Fellbahn mit Baby, Ursprung = Brustmitte der Mutter
        box(b, 0, -0.07, -0.10, 0.06, 0.12, 0.05, 0.10, 0.05, "Fell_Hell")
        box(b, 0, -0.085, -0.02, 0.12, 0.14, 0.03, 0.08, 0.03, "Fell_Hell", rot=0.0)
        box(b, 0, -0.085, 0.03, 0.095, 0.06, 0.055, 0.065, 0.055, "Haut")
        box(b, 0, -0.08, 0.08, 0.11, 0.065, 0.06, 0.05, 0.05, "Haar")
    elif name == "Umhang":          # Winterumhang über den Schultern, Ursprung = Halsansatz
        a = b.ring(10, 0.07, 0.0); t = b.ring(10, 0.16, -0.30); b.tube(a, t, "Fell_Dunkel")
        a = b.ring(10, 0.066, 0.0); t = b.ring(10, 0.156, -0.30); b.tube(t, a, "Fell_Dunkel")
        a2 = b.ring(10, 0.088, 0.0); t2 = b.ring(10, 0.088, -0.04); b.tube(a2, t2, "Fell_Hell")
        a2 = b.ring(10, 0.084, 0.0); t2 = b.ring(10, 0.084, -0.04); b.tube(t2, a2, "Fell_Hell")
    ob, cols = b.finish(name, COLORS)
    return ob, cols


ITEMS = ["Korb", "Speer", "Bogen", "Speerschleuder", "Harpune", "Keule", "Federband", "Maske", "Stab", "Stock", "Fackel", "Tragetuch", "Umhang"]


# ----------------------------------------------------------------- main
def main():
    ap = lp.default_args(argparse.ArgumentParser(), "Menschen")
    ap.add_argument("--only", default="")
    ap.add_argument("--render-only", action="store_true")
    a = ap.parse_args()
    import json
    os.makedirs(a.out, exist_ok=True)
    json.dump(SEASON_CLOTH, open(os.path.join(a.out, "Menschen_Jahreszeiten.farben.json"), "w"), indent=2)

    # --- Figuren: je Figur eine frische Szene (nur ihre eigenen Aktionen landen in der FBX)
    for fname, age, sex in FIGURES:
        if a.only and a.only not in fname: continue
        if a.render_only: break
        lp.new_scene()
        ob, rig, cols, d = build_figure(fname, age, sex)
        add_clips(rig, d)
        lp.export(ob, a.out, fname, cols, save_blend=True, rig=rig)
        print(lp.stats(ob), "| Clips:", ", ".join(CLIPS))
    if (not a.only or "Baby" in a.only) and not a.render_only:
        lp.new_scene()
        ob, rig, cols, d = build_baby("Baby_01")
        lp.export(ob, a.out, "Baby_01", cols, save_blend=True, rig=rig)
        print(lp.stats(ob), "| Clips: Stehen, Liegen, Schlafen")
    # --- Steckteile
    if not a.only and not a.render_only:
        for item in ITEMS:
            lp.new_scene()
            ob, cols = build_item(item)
            lp.export(ob, a.out, item, cols, save_blend=False)
            print(lp.stats(ob))

    if a.render:
        # Altersreihe: 7 Paare (Baby, dann Kleinkind … Alt), Mann und Frau nebeneinander
        lp.new_scene()
        objs = []
        ob, rig, cols, d = build_baby("Baby_01"); objs.append(rig)
        for fname, age, sex in FIGURES:
            ob, rig, cols, d = build_figure(fname, age, sex)
            add_clips(rig, d, ["Stehen"])
            objs.append(rig)
        labels = ["Baby"] + [f for f, _, _ in FIGURES]
        lp.render_row(objs, a.render_dir, "Menschen_Alter", 0.68, [(0.70, 0.78, 0.46)] * len(objs), labels,
                      gap=0.5, samples=64, dist_scale=0.95, elev=-0.2, xoff=0.1, placeholder=False)
        # Posen: Mann_01 je Clip bei einem kennzeichnenden Frame
        lp.new_scene()
        objs = []
        show = {"Stehen": 0.0, "Laufen": 0.25, "Rennen": 0.25, "Knien": 0.0, "Liegen": 0.0, "Schlafen": 0.0,
                "Jagen": 0.40, "Springen": 0.50, "Tragen": 0.25, "Sammeln": 0.5, "Kaempfen": 0.35}
        for i, clip in enumerate(CLIPS):
            ob, rig, cols, d = build_figure("Pose_%s" % clip, "Erwachsen", "m")
            pose_frame(rig, clip, show[clip], d)
            if clip in ("Jagen", "Kaempfen"):
                it, _ = build_item("Speer" if clip == "Jagen" else "Keule")
                it.parent = rig; it.parent_type = "BONE"; it.parent_bone = "RightHand"
                it.matrix_parent_inverse = Matrix.Identity(4)
                it.location = (0, -d["H"] * 0.03, 0); it.rotation_euler = (math.radians(180 if clip == "Jagen" else -90), 0, 0)
            if clip in ("Sammeln", "Tragen"):
                it, _ = build_item("Korb")
                it.parent = rig; it.parent_type = "BONE"; it.parent_bone = "LeftHand"
                it.matrix_parent_inverse = Matrix.Identity(4); it.location = (0, -0.02, 0)
                it.rotation_euler = (math.radians(90), 0, 0)
            objs.append(rig)
        lp.render_row(objs, a.render_dir, "Menschen_Posen", 0.68, [(0.70, 0.78, 0.46)] * len(objs), CLIPS,
                      gap=0.85, samples=64, dist_scale=0.9, elev=-0.1, xoff=0.1, placeholder=False)
        # Steckteile
        lp.new_scene()
        objs = []
        for item in ITEMS:
            ob, cols = build_item(item)
            zmin = min(v.co.z for v in ob.data.vertices)      # für die Vorschau auf den Boden stellen
            for v in ob.data.vertices: v.co.z -= zmin
            objs.append(ob)
        lp.render_row(objs, a.render_dir, "Menschen_Steckteile", 0.5, [(0.70, 0.78, 0.46)] * len(objs), ITEMS,
                      gap=0.4, samples=48, dist_scale=0.9, elev=-0.3, xoff=0.1, placeholder=False)


if __name__ == "__main__":
    main()
