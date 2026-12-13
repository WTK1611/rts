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
from mathutils import Vector, Quaternion, Matrix, geometry
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lowpoly as lp
from kleinpflanzen import Builder, ORDER, GROUND

FPS = 24

# ----------------------------------------------------------------- Farben (sRGB)
COLORS = {
    "Haut":          (0.88, 0.65, 0.47),   # Hautton 0 (Unity: 4 Stufen aus HumanLook)
    "Haut_Dunkel":   (0.76, 0.52, 0.36),
    "Haar":          (0.35, 0.23, 0.13),   # Haarfarbe aus HumanLook (schwarz, braun, rot, blond)
    "Haar_Dunkel":   (0.26, 0.17, 0.10),   # Schattenstränen in Bart und Haar
    "Haar_Grau":     (0.72, 0.70, 0.67),
    "Auge":          (0.14, 0.11, 0.09),
    "Fell":          (0.60, 0.42, 0.24),   # Fellkleidung Sommer
    "Fell_Hell":     (0.73, 0.54, 0.34),
    "Fell_Dunkel":   (0.49, 0.33, 0.19),
    "Leder":         (0.54, 0.35, 0.20),
    "Leder_Dunkel":  (0.38, 0.24, 0.14),   # Wickel, Schnürung, Beutel
    "Spielerfarbe":  (0.85, 0.20, 0.16),   # Gürtel, Haarband; Unity ersetzt je Spieler
    "Holz":          (0.55, 0.38, 0.22),
    "Holz_Dunkel":   (0.40, 0.27, 0.15),
    "Stein":         (0.52, 0.52, 0.50),
    "Knochen":       (0.90, 0.86, 0.76),
    "Muschel":       (0.96, 0.93, 0.86),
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
    "Kleinkind": dict(h=0.36, head=0.33, leg=0.32, shoulder=0.30, hip=0.28, belly=1.15, stoop=0),
    "Kind":      dict(h=0.50, head=0.26, leg=0.40, shoulder=0.27, hip=0.24, belly=1.0, stoop=0),
    "Teen":      dict(h=0.63, head=0.21, leg=0.46, shoulder=0.26, hip=0.22, belly=0.95, stoop=0),
    "Erwachsen": dict(h=0.68, head=0.20, leg=0.47, shoulder=0.30, hip=0.24, belly=1.0, stoop=0),
    "Mittel":    dict(h=0.68, head=0.20, leg=0.46, shoulder=0.32, hip=0.26, belly=1.12, stoop=4),
    "Reif":      dict(h=0.67, head=0.20, leg=0.45, shoulder=0.31, hip=0.26, belly=1.08, stoop=10),
    "Alt":       dict(h=0.66, head=0.21, leg=0.44, shoulder=0.28, hip=0.24, belly=1.0, stoop=22),
}
# Maßstab: 1 Einheit = 2,5 m. Männer nach AGES["h"], Frauen gut 6 % kleiner (Tabelle in Docs/Wiki/Menschen.md).
#   Baby 0,22 (55 cm) · Kleinkind 0,36/0,36 (90 cm) · Kind 0,50/0,49 (1,25 m) · Teen 0,63/0,62 (1,58/1,55 m)
#   Erwachsen 0,68/0,64 (1,70/1,60 m) · Mittel 0,68/0,64 · Reif 0,67/0,63 · Alt 0,66/0,62 (1,65/1,55 m)
FRAU_FAKTOR = {"Kleinkind": 1.0, "Kind": 0.98, "Teen": 0.984, "Erwachsen": 0.941, "Mittel": 0.941, "Reif": 0.940, "Alt": 0.939}


SKALA = 1.0   # Korrektur beim Bauen: Haarknoten, Zopf und Federn ragen über den Scheitel, die Figur wird so weit verkleinert


def hoehe(age, sex):
    """Spielhöhe einer Figur in Einheiten (auf 0,01 gerundet)."""
    return round(AGES[age]["h"] * (1.0 if sex == "m" else FRAU_FAKTOR[age]), 2) * SKALA


FIGURES = [  # (Dateiname, Altersklasse, Geschlecht)
    ("Kleinkind_M", "Kleinkind", "m"), ("Kleinkind_W", "Kleinkind", "w"),
    ("Kind_M", "Kind", "m"), ("Kind_W", "Kind", "w"),
    ("Teen_M", "Teen", "m"), ("Teen_W", "Teen", "w"),
    ("Mann_01", "Erwachsen", "m"), ("Frau_01", "Erwachsen", "w"),
    ("Mann_02", "Mittel", "m"), ("Frau_02", "Mittel", "w"),
    ("Mann_03", "Reif", "m"), ("Frau_03", "Reif", "w"),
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

    def face(self, verts, mat, two_sided=False):
        f = self.bm.faces.new(verts); self.faces.append((f, self.mats.index(mat)))
        if two_sided:   # Rückseite mit eigenen Vertices, die zum selben Knochen gehören, 1 mm nach innen versetzt (kein Flimmern)
            nrm = geometry.normal([v.co for v in verts])
            back = [self.v(*(v.co - nrm * 0.001)) for v in reversed(verts)]
            g = self.bm.faces.new(back); self.faces.append((g, self.mats.index(mat)))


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


def oct_ring(b, cx, cy, z, w, d, n=8, yoff=0.0, jag=0.0, i0=0):
    """Elliptischer Ring mit n Ecken (Flächen vorn/hinten/seitlich flach). jag: jede zweite Ecke tiefer."""
    pts = []
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        zz = z - (jag if (i + i0) % 2 else 0.0)
        pts.append(b.v(cx + w / 2 * math.cos(a), cy + yoff + d / 2 * math.sin(a), zz))
    return pts


def stack(b, cx, cy, profiles, mat, n=8, cap_bottom=True, cap_top=True, mat_fn=None, jag=0.0):
    """Gliedmaße/Rumpf aus übereinanderliegenden Ringen. profiles: [(z, w, d[, yoff]), ...] von unten nach oben.
    mat: Material oder Liste je Segment. mat_fn(seg, i, x, y) kann je Fläche ein Material wählen."""
    rings = []
    for k, p in enumerate(profiles):
        z, w, d = p[0], p[1], p[2]; yo = p[3] if len(p) > 3 else 0.0
        rings.append(oct_ring(b, cx, cy, z, w, d, n, yo, jag if k == 0 else 0.0))
    for k in range(len(rings) - 1):
        a, t = rings[k], rings[k + 1]
        m = mat[k] if isinstance(mat, list) else mat
        for i in range(n):
            mm = m
            if mat_fn:
                ang = 2 * math.pi * (i + 1.0) / n
                mm = mat_fn(k, i, math.cos(ang), math.sin(ang)) or m
            b.face((a[i], a[(i + 1) % n], t[(i + 1) % n], t[i]), mm)
    m0 = mat[0] if isinstance(mat, list) else mat; m1 = mat[-1] if isinstance(mat, list) else mat
    if cap_bottom: b.face(tuple(reversed(rings[0])), m0)
    if cap_top: b.face(tuple(rings[-1]), m1)
    return rings


def strip(b, cx, cy, profiles, mat, n=8, a0=0.0, a1=math.pi, jag=0.0, two_sided=True, mat_fn=None):
    """Offener Ringausschnitt (Haar hinten, Bart vorn, Tunika schräg): Winkel a0..a1, -Y ist vorn (Winkel 1.5π)."""
    rings = []
    k_n = max(2, int(round(n * (a1 - a0) / (2 * math.pi))) + 1)
    for k, p in enumerate(profiles):
        z, w, d = p[0], p[1], p[2]; yo = p[3] if len(p) > 3 else 0.0
        pts = []
        for i in range(k_n):
            a = a0 + (a1 - a0) * i / (k_n - 1)
            zz = z - (jag if (k == 0 and i % 2) else 0.0)
            pts.append(b.v(cx + w / 2 * math.cos(a), cy + yo + d / 2 * math.sin(a), zz))
        rings.append(pts)
    for k in range(len(rings) - 1):
        a, t = rings[k], rings[k + 1]
        for i in range(k_n - 1):
            b.face((a[i], a[i + 1], t[i + 1], t[i]), (mat_fn(k, i) if mat_fn else None) or mat, two_sided=two_sided)
    return rings


def fell(seg, i):
    """Fellflächen in senkrechten Strähnen hell und dunkel: wirkt wie Fell, ohne Textur."""
    h = (i * 3) % 7   # senkrechte Strähnen über alle Ringe
    return "Fell_Hell" if h == 0 else "Fell_Dunkel" if h == 4 else None


def zacken(b, cx, cy, z, w, d, n, laenge, mat, a0=0.0, a1=2 * math.pi, rand=0.0):
    """Fellbüschel: n flache Dreieckszacken auf einem Ellipsenring, Spitze nach unten (laenge) und leicht nach außen."""
    for i in range(n):
        a = a0 + (a1 - a0) * (i + 0.5) / n; da = (a1 - a0) / n * 0.55
        p = lambda ang, zz, s=1.0: (cx + w / 2 * s * math.cos(ang), cy + d / 2 * s * math.sin(ang), zz)
        l = laenge * (1.0 + rand * ((i * 37) % 7 - 3) / 6.0)
        b.face((b.v(*p(a - da, z)), b.v(*p(a + da, z)), b.v(*p(a, z - l, 1.08))), mat, two_sided=True)


def band(b, p_from, p_to, width, mat, depth_fn, steps=5, front=True):
    """Schräges Band (Tunikaträger) auf der Rumpfoberfläche von p_from=(x,z) nach p_to=(x,z).
    depth_fn(z) liefert die Rumpftiefe; das Band liegt knapp außerhalb der Vorder- bzw. Rückseite."""
    sgn = -1.0 if front else 1.0
    rows = []
    for i in range(steps + 1):
        t = i / steps
        x = p_from[0] + (p_to[0] - p_from[0]) * t; z = p_from[1] + (p_to[1] - p_from[1]) * t
        y = sgn * depth_fn(z) * 0.5 * 1.02
        # Bandrichtung ⟂ zur Verbindungslinie (in der x/z-Ebene)
        dx, dz = p_to[0] - p_from[0], p_to[1] - p_from[1]; ln = math.hypot(dx, dz) or 1.0
        nx, nz = -dz / ln, dx / ln
        rows.append((b.v(x + nx * width / 2, y, z + nz * width / 2), b.v(x - nx * width / 2, y, z - nz * width / 2)))
    for i in range(steps):
        a0, a1 = rows[i]; c0, c1 = rows[i + 1]
        if front: b.face((a1, a0, c0, c1), mat, two_sided=True)
        else: b.face((a0, a1, c1, c0), mat, two_sided=True)


def build_hand(b, ax, wz, hand_len, aw, sx, mat="Haut"):
    """Hand: Handfläche, Fingerblock mit Kerbe, Daumen seitlich (sx: +1 links, -1 rechts)."""
    palm = hand_len * 0.55
    box(b, ax, 0, wz - palm, wz, aw * 0.8, aw * 0.42, aw * 0.72, aw * 0.42, mat)
    for k, (fx, fw) in enumerate(((-0.2, 0.36), (0.2, 0.36))):   # zwei Fingerpaare, leicht getrennt
        box(b, ax + fx * aw * 0.8, 0, wz - hand_len, wz - palm + 0.001, aw * fw, aw * 0.38, aw * fw, aw * 0.4, mat)
    box(b, ax + sx * aw * 0.52, -aw * 0.08, wz - palm * 0.9, wz - palm * 0.15, aw * 0.26, aw * 0.3, aw * 0.22, aw * 0.26, mat)


def pendant(b, cx, cy, z, size, mat):
    """Kleiner hängender Zahn / Muschel: Pyramide mit Spitze nach unten."""
    top = [b.v(cx - size / 2, cy - size * 0.2, z), b.v(cx + size / 2, cy - size * 0.2, z),
           b.v(cx + size / 2, cy + size * 0.2, z), b.v(cx - size / 2, cy + size * 0.2, z)]
    tip = b.v(cx, cy, z - size * 1.6)
    b.face(tuple(top), mat)
    for i in range(4): b.face((top[(i + 1) % 4], top[i], tip), mat)


# ----------------------------------------------------------------- Figur bauen
def figure_dims(age, sex):
    a = AGES[age]
    H = hoehe(age, sex)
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

    # --- Beine (achteckig, mit Knie und Wade); Männer barfuß-beinig mit Sandalen, Frauen Kleid, Kinder Fellhose
    up_len = leg * 0.50; lo_len = leg * 0.42; foot_h = leg * 0.08
    leg_w = H * 0.07 * (1.15 if age == "Kleinkind" else 1.0)
    hip_z = leg
    man = sex == "m" and (adult or teen)
    woman = sex == "w" and (adult or teen)   # Frau_01/02, Alt_W, Teen_W: Kleid nach dem Modellblatt
    d["man"] = man
    for side, sx in (("Left", 1), ("Right", -1)):
        lx = sx * hip * 0.28
        kz = hip_z - up_len; fz = kz - lo_len
        b.part(side + "UpperLeg")
        if sex == "w" and not child:
            leg_mat = "Haut"
            stack(b, lx, 0, [(kz, leg_w * 0.9, leg_w * 0.9), (kz + up_len * 0.45, leg_w * 1.05, leg_w * 1.05),
                             (hip_z, leg_w * 1.15, leg_w * 1.1)], "Haut")
        else:
            leg_mat = "Haut" if man else "Fell_Hell"
            stack(b, lx, 0, [(kz, leg_w * 0.85, leg_w * 0.9), (kz + up_len * 0.5, leg_w * 1.1, leg_w * 1.15),
                             (hip_z, leg_w * 1.25, leg_w * 1.2)], leg_mat)
        b.part(side + "LowerLeg")
        lo_mat = "Haut" if (man or (sex == "w" and not child)) else ("Fell_Hell" if not child else "Haut")
        stack(b, lx, 0, [(fz, leg_w * 0.6, leg_w * 0.65), (fz + lo_len * 0.3, leg_w * 0.8, leg_w * 0.9),
                         (fz + lo_len * 0.62, leg_w * 0.92, leg_w * 1.0), (kz, leg_w * 0.8, leg_w * 0.85)], lo_mat)
        if man or woman:   # Sandalenriemen um den Knöchel
            stack(b, lx, 0, [(fz + lo_len * 0.05, leg_w * 0.72, leg_w * 0.78), (fz + lo_len * 0.16, leg_w * 0.74, leg_w * 0.8)],
                  "Leder", cap_bottom=False, cap_top=False)
        if man:   # Schnürung bis unter die Wade: drei schmale Riemen, vorn ein senkrechter Strang
            for k, zf in enumerate((0.26, 0.38, 0.5)):
                ww = 0.84 + 0.06 * k
                stack(b, lx, 0, [(fz + lo_len * zf, leg_w * ww, leg_w * (ww + 0.08)), (fz + lo_len * (zf + 0.04), leg_w * (ww + 0.01), leg_w * (ww + 0.09))],
                      "Leder_Dunkel", cap_bottom=False, cap_top=False)
            box(b, lx, -leg_w * 0.53, fz + lo_len * 0.1, fz + lo_len * 0.55, leg_w * 0.1, leg_w * 0.04, leg_w * 0.1, leg_w * 0.04, "Leder_Dunkel", yoff1=-leg_w * 0.04)
        b.part(side + "Foot")
        if man or woman:
            box(b, lx, -leg_w * 0.25, 0.0, foot_h * 0.45, leg_w * 0.95, leg_w * 1.75, leg_w * 0.95, leg_w * 1.75, "Leder")   # Sohle
            box(b, lx, -leg_w * 0.2, foot_h * 0.45, foot_h, leg_w * 0.85, leg_w * 1.55, leg_w * 0.7, leg_w * 1.2, "Haut")   # Fuß
            box(b, lx, -leg_w * 0.35, foot_h * 0.55, foot_h * 1.05, leg_w * 0.9, leg_w * 0.25, leg_w * 0.9, leg_w * 0.25, "Leder")  # Riemen
        else:
            box(b, lx, -leg_w * 0.25, 0.0, foot_h, leg_w * 0.9, leg_w * 1.7, leg_w * 0.85, leg_w * 1.5, "Leder" if not child else "Haut")

    # --- Rumpf: Hüfte und Brust achteckig, Taille dazwischen
    hips_h = torso * 0.42; chest_h = torso * 0.58
    belly = d["belly"]
    cz = hip_z + hips_h
    b.part("Hips")
    if man:
        # Lendenschurz / Fellrock mit Zackensaum, über dem Hüftring
        stack(b, 0, 0, [(hip_z + hips_h * 0.1, hip * 0.98, hip * 0.66 * belly), (cz, hip * 1.0, hip * 0.66 * belly)], "Fell")
        strip(b, 0, 0, [(hip_z - up_len * 0.55, hip * 1.25, hip * 0.95 * belly), (hip_z - up_len * 0.1, hip * 1.16, hip * 0.86 * belly),
                        (hip_z + hips_h * 0.55, hip * 1.06, hip * 0.72 * belly)],
              "Fell", n=16, a0=0.0, a1=2 * math.pi, jag=up_len * 0.2, mat_fn=fell)
        zacken(b, 0, 0, hip_z - up_len * 0.5, hip * 1.27, hip * 0.97 * belly, 16, up_len * 0.14, "Fell_Hell", a0=0.2, rand=0.8)
        # Gürtel in Spielerfarbe mit Anhängern
        stack(b, 0, 0, [(hip_z + hips_h * 0.55, hip * 1.1, hip * 0.76 * belly), (hip_z + hips_h * 0.78, hip * 1.1, hip * 0.76 * belly)],
              "Spielerfarbe", cap_bottom=False, cap_top=False)
        gz = hip_z + hips_h * 0.52; gy = -hip * 0.39 * belly
        pendant(b, -hip * 0.22, gy - 0.002, gz, H * 0.018, "Knochen")
        pendant(b, hip * 0.30, gy + hip * 0.03, gz, H * 0.022, "Knochen")
        pendant(b, hip * 0.40, gy + hip * 0.09, gz, H * 0.016, "Muschel")
        # Knoten vorn mit zwei Enden, Beutel aus Leder an der rechten Hüfte
        box(b, hip * 0.05, gy - 0.004, gz + hips_h * 0.02, gz + hips_h * 0.24, H * 0.03, H * 0.02, H * 0.026, H * 0.018, "Spielerfarbe")
        for ex, ew in ((0.0, 1.0), (0.1, 0.8)):
            box(b, hip * ex, gy - 0.005, gz - hips_h * 0.32, gz + hips_h * 0.04, H * 0.012 * ew, H * 0.008, H * 0.016 * ew, H * 0.01, "Spielerfarbe")
        bx = -hip * 0.52; by = -hip * 0.08
        box(b, bx, by, gz - hips_h * 0.55, gz + hips_h * 0.05, H * 0.03, H * 0.045, H * 0.036, H * 0.05, "Leder")
        box(b, bx, by, gz + hips_h * 0.05, gz + hips_h * 0.16, H * 0.024, H * 0.035, H * 0.02, H * 0.03, "Leder_Dunkel")
    else:
        stack(b, 0, 0, [(hip_z, hip * 0.95, hip * 0.62 * belly), (cz, hip * 1.0, hip * 0.66 * belly)], "Fell")
        if woman:   # Kleid: leicht ausgestellter Rock bis über das Knie, Zackensaum (Modellblatt)
            strip(b, 0, 0, [(hip_z - up_len * 0.82, hip * 1.24, hip * 0.96 * belly), (hip_z + hips_h * 0.60, hip * 1.02, hip * 0.68 * belly)],
                  "Fell", n=12, a0=0.0, a1=2 * math.pi, jag=up_len * 0.16)
        if adult or teen:   # Gürtel in Spielerfarbe (Frauen in der Taille)
            bz0, bz1 = (0.72, 0.92) if woman else (0.55, 0.75)
            stack(b, 0, 0, [(hip_z + hips_h * bz0, hip * 1.06, hip * 0.72 * belly), (hip_z + hips_h * bz1, hip * 1.06, hip * 0.72 * belly)],
                  "Spielerfarbe", cap_bottom=False, cap_top=False)
        if woman:   # Muschel am Gürtel, vorn links
            pendant(b, hip * 0.26, -hip * 0.37 * belly, hip_z + hips_h * 0.70, H * 0.022, "Knochen")
    b.part("Chest")
    if man:
        # Oberkörper: Haut, darüber einschultrige Tunika (linke Schulter bedeckt, rechte frei)
        def tunic(seg, i, cx_, cy_):
            # Tunika bedeckt Bauch und linke Seite; rechte Schulter und rechte obere Brust bleiben frei (schräger Schnitt)
            if seg == 0: return fell(seg, i) or "Fell"
            if seg == 1: return "Haut" if cx_ < -0.75 else (fell(seg, i) or "Fell")
            return "Haut" if cx_ < -0.05 else (fell(seg, i) or "Fell")
        # Brust mit Schulterschräge zum Hals hin (Trapez), damit Schulter und Oberarm ineinander übergehen
        prof = [(cz, hip * 1.0, hip * 0.66 * belly), (cz + chest_h * 0.45, hip * 1.16, hip * 0.68 * belly),
                (cz + chest_h * 0.8, sh * 1.1, hip * 0.74), (cz + chest_h * 0.93, sh * 1.12, hip * 0.66), (cz + chest_h * 1.02, sh * 0.7, hip * 0.5)]
        stack(b, 0, 0, prof, "Haut", mat_fn=tunic)
        def depth_at(z):
            for (z0, _, d0), (z1, _, d1) in zip(prof, prof[1:]):
                if z <= z1: return d0 + (d1 - d0) * max(0.0, (z - z0)) / (z1 - z0)
            return prof[-1][2]
        # Träger: von der linken Schulter schräg zur rechten Hüfte, vorn und hinten, heller Fellkragen oben
        band(b, (sh * 0.42, cz + chest_h * 1.0), (-hip * 0.22, cz + chest_h * 0.36), hip * 0.24, "Fell_Dunkel", depth_at, front=True)
        band(b, (sh * 0.42, cz + chest_h * 1.0), (-hip * 0.22, cz + chest_h * 0.36), hip * 0.24, "Fell_Dunkel", depth_at, front=False)
        band(b, (sh * 0.5, cz + chest_h * 1.04), (sh * 0.1, cz + chest_h * 0.82), hip * 0.3, "Fell_Hell", depth_at, steps=2, front=True)
        band(b, (sh * 0.5, cz + chest_h * 1.04), (sh * 0.1, cz + chest_h * 0.82), hip * 0.3, "Fell_Hell", depth_at, steps=2, front=False)
        # Fellsaum der Tunika hängt über den Gürtel
        strip(b, 0, 0, [(cz - hips_h * 0.1, hip * 1.12, hip * 0.78 * belly), (cz + chest_h * 0.12, hip * 1.06, hip * 0.70 * belly)],
              "Fell_Dunkel", n=12, a0=0.0, a1=2 * math.pi, jag=hips_h * 0.14, mat_fn=lambda k, i: "Fell" if i % 3 == 1 else None)
        # Fellbüschel am Tunikasaum und an der linken Schulter
        zacken(b, 0, 0, cz - hips_h * 0.06, hip * 1.16, hip * 0.82 * belly, 14, hips_h * 0.22, "Fell_Dunkel", rand=0.6)
        # Halskette: Lederschnur in V-Form auf der Brust, fünf Zähne, in der Mitte ein großer Reißzahn
        kz0, kz1 = cz + chest_h * 0.99, cz + chest_h * 0.74
        for sx in (-1, 1):
            band(b, (sx * sh * 0.24, kz0), (0.0, kz1), H * 0.007, "Leder_Dunkel", depth_at, steps=4, front=True)
        for k, t in enumerate((-0.75, -0.4, 0.0, 0.4, 0.75)):
            px = t * sh * 0.24; pz = kz1 + abs(t) * (kz0 - kz1) * 0.98
            gross = k == 2
            pendant(b, px, -depth_at(pz) * 0.5 * 1.04 - 0.002, pz, H * (0.026 if gross else 0.016), "Knochen")
            # Perle aus Muschel zwischen den Zähnen
            if k < 4:
                qx = (t + 0.2) * sh * 0.24; qz = kz1 + abs(t + 0.2) * (kz0 - kz1) * 0.98
                box(b, qx, -depth_at(qz) * 0.5 * 1.03 - 0.002, qz - H * 0.005, qz + H * 0.005, H * 0.009, H * 0.006, H * 0.008, H * 0.005, "Muschel")
    elif woman:
        # Ärmelloses Fellkleid: Taille, Brust, Schultern; darüber heller Fellkragen mit Zackenkante (V-Ausschnitt-Wirkung)
        stack(b, 0, 0, [(cz, hip * 1.0, hip * 0.66 * belly), (cz + chest_h * 0.30, hip * 0.86, hip * 0.58 * belly),
                        (cz + chest_h * 0.70, sh * 0.96, hip * 0.64), (cz + chest_h, sh * 1.0, hip * 0.58)], "Fell")
        strip(b, 0, 0, [(cz + chest_h * 0.80, sh * 1.08, hip * 0.72), (cz + chest_h * 1.02, sh * 1.02, hip * 0.64)],
              "Fell_Hell", n=12, a0=0.0, a1=2 * math.pi, jag=chest_h * 0.10)
        # Halskette mit Muscheln und Zähnen, unterhalb des Kragens außen auf der Brust
        stack(b, 0, 0, [(cz + chest_h * 0.64, sh * 1.0, hip * 0.74), (cz + chest_h * 0.68, sh * 1.0, hip * 0.74)],
              "Schnur", cap_bottom=False, cap_top=False)
        for k, px in enumerate((-0.15, 0.0, 0.15)):
            pendant(b, sh * px, -hip * 0.38, cz + chest_h * (0.61 if k == 1 else 0.63), H * (0.018 if k == 1 else 0.014), "Knochen")
    else:
        stack(b, 0, 0, [(cz, hip * 1.0, hip * 0.66 * belly), (cz + chest_h * 0.5, hip * 1.02, hip * 0.64 * belly),
                        (cz + chest_h, sh, hip * 0.62)], "Fell" if child else "Fell_Dunkel")

    # --- Hals, Kopf (achteckig, Kinn schmaler, Wangen breit)
    b.part("Neck")
    nz = cz + chest_h
    stack(b, 0, 0, [(nz - 0.004, head_h * 0.36, head_h * 0.36), (nz + neck_h, head_h * 0.34, head_h * 0.34)], "Haut", cap_bottom=False)
    b.part("Head")
    hz = nz + neck_h
    hw = head_h * (0.86 if child else 0.80); hd = head_h * 0.84
    stack(b, 0, 0, [(hz, hw * 0.68, hd * 0.72, hd * 0.02), (hz + head_h * 0.22, hw * 0.92, hd * 0.9),
                    (hz + head_h * 0.55, hw * 1.0, hd * 1.0), (hz + head_h * 0.82, hw * 0.98, hd * 0.98),
                    (hz + head_h, hw * 0.8, hd * 0.82, hd * 0.03)], "Haut")
    # Nase, Augen, Brauen
    ny = -hd * 0.462
    box(b, 0, ny - head_h * 0.03, hz + head_h * 0.40, hz + head_h * 0.54, head_h * 0.13, head_h * 0.08, head_h * 0.09, head_h * 0.06, "Haut_Dunkel")
    for sx in (-1, 1):
        ex = sx * hw * 0.22
        quad(b, (ex - head_h * 0.06, ny - 0.002, hz + head_h * 0.56), (ex + head_h * 0.06, ny - 0.002, hz + head_h * 0.56),
             (ex + head_h * 0.06, ny - 0.002, hz + head_h * 0.64), (ex - head_h * 0.06, ny - 0.002, hz + head_h * 0.64), "Auge")
        if adult:
            quad(b, (ex - head_h * 0.08, ny - 0.003, hz + head_h * 0.66), (ex + head_h * 0.08, ny - 0.003, hz + head_h * 0.66),
                 (ex + head_h * 0.08, ny - 0.003, hz + head_h * 0.69), (ex - head_h * 0.08, ny - 0.003, hz + head_h * 0.69), hair_mat)
    # Haar: Kappe oben, Strähnen hinten und seitlich bis zu den Schultern (Männer schulterlang wie im Modellblatt)
    cap0 = hz + head_h * 0.72
    stack(b, 0, hd * 0.02, [(cap0, hw * 1.08, hd * 1.08), (hz + head_h * 0.95, hw * 1.06, hd * 1.06), (hz + head_h * 1.08, hw * 0.75, hd * 0.8)],
          hair_mat, cap_bottom=False)
    if sex == "w" or man:
        low = hz - head_h * (0.60 if woman else 0.35 if sex == "w" else 0.22)
        if child: low = hz + head_h * 0.1
        strip(b, 0, hd * 0.02, [(low, hw * 1.0, hd * 1.0), (hz + head_h * 0.3, hw * 1.12, hd * 1.12), (cap0 + 0.004, hw * 1.1, hd * 1.1)],
              hair_mat, n=12, a0=0.05, a1=math.pi - 0.05, jag=head_h * (0.14 if man else 0.08),
              mat_fn=(lambda k, i: "Haar_Dunkel" if (i + k) % 3 == 0 else None) if (man and not old) else None)
        if (child or teen) and sex == "w":
            for sx in (-1, 1):
                box(b, sx * hw * 0.52, hd * 0.05, hz - head_h * 0.25, hz + head_h * 0.75, head_h * 0.14, head_h * 0.16, head_h * 0.12, head_h * 0.14, hair_mat)
        if woman and age not in ("Mittel", "Alt"):  # Zopf vorn über der linken Schulter, unten mit Schnur gebunden
            zx, zy = hw * 0.48, -hd * 0.25
            fwd = -(hip * 0.40 - hd * 0.25)   # unten liegt der Zopf vor der Brust
            stack(b, zx, zy, [(hz - head_h * 0.80, head_h * 0.05, head_h * 0.05, fwd), (hz - head_h * 0.62, head_h * 0.12, head_h * 0.11, fwd * 0.9),
                              (hz - head_h * 0.25, head_h * 0.13, head_h * 0.12, fwd * 0.5), (hz + head_h * 0.12, head_h * 0.12, head_h * 0.11, fwd * 0.1),
                              (hz + head_h * 0.40, head_h * 0.08, head_h * 0.08, 0.0)], hair_mat, n=6)
            stack(b, zx, zy, [(hz - head_h * 0.66, head_h * 0.13, head_h * 0.12, fwd * 0.92), (hz - head_h * 0.60, head_h * 0.13, head_h * 0.12, fwd * 0.91)],
                  "Schnur", n=6, cap_bottom=False, cap_top=False)
        if sex == "w" and age in ("Mittel", "Alt"):  # hochgesteckt: Knoten
            box(b, 0, hd * 0.35, cap0 + head_h * 0.2, cap0 + head_h * 0.45, hw * 0.4, hd * 0.4, hw * 0.3, hd * 0.3, hair_mat)
        if adult or teen:  # Stirnband in Spielerfarbe: zwölfeckig (deckt die Haarkanten), hinten geknotet mit zwei Enden
            stack(b, 0, hd * 0.02, [(cap0 - head_h * 0.04, hw * 1.17, hd * 1.17), (cap0 + head_h * 0.06, hw * 1.17, hd * 1.17)],
                  "Spielerfarbe", n=12, cap_bottom=False, cap_top=False)
            if man:
                ky = hd * 0.02 + hd * 1.17 / 2
                box(b, 0, ky, cap0 - head_h * 0.05, cap0 + head_h * 0.07, head_h * 0.12, head_h * 0.06, head_h * 0.1, head_h * 0.05, "Spielerfarbe")
                for sx in (-1, 1):
                    box(b, sx * head_h * 0.05, ky + head_h * 0.03, cap0 - head_h * 0.42, cap0 - head_h * 0.02,
                        head_h * 0.05, head_h * 0.02, head_h * 0.07, head_h * 0.025, "Spielerfarbe", rot=sx * 0.25)
    else:
        strip(b, 0, hd * 0.02, [(hz + head_h * 0.35, hw * 1.0, hd * 1.0), (cap0 + 0.004, hw * 1.1, hd * 1.1)], hair_mat, n=12, a0=0.1, a1=math.pi - 0.1)
    if age == "Mittel":  # graue Strähnen an den Schläfen
        for sx in (-1, 1):
            box(b, sx * hw * 0.52, 0, hz + head_h * 0.55, cap0 + 0.002, head_h * 0.10, hd * 0.5, head_h * 0.08, hd * 0.5, "Haar_Grau")
    if sex == "m" and adult:  # Vollbart: vorn um Kinn und Wangen, unten spitz zulaufend
        bl = {"Erwachsen": 0.36, "Mittel": 0.46, "Alt": 0.64}[age]
        bart_fn = (lambda k, i: "Haar_Dunkel" if (i * 5 + k) % 4 == 0 else None) if not old else None
        strip(b, 0, 0, [(hz - head_h * bl, hw * 0.42, hd * 0.52, -hd * 0.07), (hz - head_h * bl * 0.4, hw * 0.78, hd * 0.86, -hd * 0.05),
                        (hz + head_h * 0.06, hw * 0.98, hd * 1.04, -hd * 0.02), (hz + head_h * 0.38, hw * 1.06, hd * 1.06)],
              hair_mat, n=14, a0=math.pi + 0.12, a1=2 * math.pi - 0.12, jag=head_h * 0.1, mat_fn=bart_fn)
        # Kinnbüschel: zwei Zacken unter dem Bart
        for sx in (-1, 1):
            zx = sx * hw * 0.09; zy = -hd * 0.07 - hd * 0.26
            b.face((b.v(zx - hw * 0.08, zy, hz - head_h * bl + 0.002), b.v(zx + hw * 0.08, zy, hz - head_h * bl + 0.002),
                    b.v(zx, zy - hd * 0.02, hz - head_h * (bl + 0.1))), hair_mat, two_sided=True)
        # Schnurrbart: Mittelstück und zwei hängende Enden
        box(b, 0, ny - head_h * 0.01, hz + head_h * 0.33, hz + head_h * 0.40, hw * 0.5, head_h * 0.06, hw * 0.42, head_h * 0.05, hair_mat)
        for sx in (-1, 1):
            box(b, sx * hw * 0.25, ny - head_h * 0.005, hz + head_h * 0.18, hz + head_h * 0.36, hw * 0.08, head_h * 0.05, hw * 0.12, head_h * 0.05, hair_mat)

    # --- Arme (achteckig; bei Männern nackt mit Armband und Handgelenkwickel)
    arm_len = torso * 1.25 + neck_h
    ua = arm_len * 0.48; la = arm_len * 0.40; hand = arm_len * 0.12
    aw = H * (0.068 if man else 0.055)
    sz = nz - chest_h * 0.08   # Schulterhöhe
    for side, sx in (("Left", 1), ("Right", -1)):
        ax = sx * (sh * (0.52 if man else 0.5) + aw * 0.6)
        ez = sz - ua; wz = ez - la
        b.part(side + "UpperArm")
        ua_mat = "Haut" if (man or woman) else ("Fell" if sex == "m" or child else "Fell_Dunkel")
        stack(b, ax, 0, [(ez, aw * 0.85, aw * 0.85), (ez + ua * 0.4, aw * 1.15, aw * 1.15), (ez + ua * 0.8, aw * 1.25, aw * 1.2),
                         (sz + aw * 0.15, aw * 1.32, aw * 1.25), (sz + aw * 0.32, aw * 1.05, aw * 1.0), (sz + aw * 0.42, aw * 0.5, aw * 0.5)], ua_mat)   # Schulterkuppe
        if man and side == "Left":   # Fellpolster über der linken Schulter, gehört zum Oberarm (bewegt sich mit)
            strip(b, ax, 0, [(ez + ua * 0.62, aw * 1.62, aw * 1.52), (sz + aw * 0.2, aw * 1.52, aw * 1.45), (sz + aw * 0.5, aw * 0.95, aw * 0.9),
                             (sz + aw * 0.6, aw * 0.02, aw * 0.02)],   # oben zu einer Spitze geschlossen
                  "Fell", n=10, a0=0.0, a1=2 * math.pi, jag=ua * 0.14, mat_fn=fell)
        if (man or woman) and side == "Left":   # Armband
            stack(b, ax, 0, [(ez + ua * 0.62, aw * 1.12, aw * 1.08), (ez + ua * 0.76, aw * 1.12, aw * 1.08)], "Leder", cap_bottom=False, cap_top=False)
        b.part(side + "LowerArm")
        stack(b, ax, 0, [(wz, aw * 0.62, aw * 0.62), (wz + la * 0.4, aw * 0.95, aw * 0.92), (ez, aw * 0.82, aw * 0.8)], "Haut")
        if man:   # Unterarmwickel: drei Lederbinden übereinander, die mittlere dunkler, dazu ein Riemen
            dicke = lambda f: (0.62 + 0.33 * f / 0.4 if f < 0.4 else 0.95 - 0.13 * (f - 0.4) / 0.6) + 0.07   # Armdicke an der Stelle plus Binde
            for k, (z0, z1, m) in enumerate(((0.04, 0.2, "Leder"), (0.24, 0.38, "Leder_Dunkel"), (0.42, 0.56, "Leder"))):
                stack(b, ax, 0, [(wz + la * z0, aw * dicke(z0), aw * dicke(z0) * 0.97), (wz + la * z1, aw * dicke(z1), aw * dicke(z1) * 0.97)], m, n=8, cap_bottom=False, cap_top=False)
        elif woman and side == "Right":   # Handgelenkwickel
            stack(b, ax, 0, [(wz + la * 0.04, aw * 0.72, aw * 0.72), (wz + la * 0.22, aw * 0.76, aw * 0.76)], "Leder", cap_bottom=False, cap_top=False)
        b.part(side + "Hand")
        if adult or teen: build_hand(b, ax, wz, hand, aw, sx)
        else: box(b, ax, 0, wz - hand, wz, aw * 0.8, aw * 0.5, aw * 0.75, aw * 0.5, "Haut")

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
        ax = sx * (sh * (0.52 if d.get("man") else 0.5) + aw * 0.6)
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
    baby_clips(rig, H)
    return ob, rig, cols, dict(H=H)


def baby_clips(rig, H):
    """Clips des Babys (Skelett Root, Hips, Head): Stehen (Strampeln), Liegen, Schlafen. Auch für die Meshy-Babys."""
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
        if a.only and not any(o and o in fname for o in a.only.split(",")): continue
        if a.render_only: break
        global SKALA
        SKALA = 1.0
        lp.new_scene()
        ob, rig, cols, d = build_figure(fname, age, sex)
        ziel = hoehe(age, sex)
        oben = max((ob.matrix_world @ v.co).z for v in ob.data.vertices) - min((ob.matrix_world @ v.co).z for v in ob.data.vertices)
        if oben > ziel * 1.005:   # zu hoch: mit kleinerem Maß neu bauen, damit die ganze Figur genau die Spielhöhe hat
            SKALA = ziel / oben
            lp.new_scene()
            ob, rig, cols, d = build_figure(fname, age, sex)
            print("%s: %.3f statt %.2f, neu gebaut mit Faktor %.3f" % (fname, oben, ziel, SKALA))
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
