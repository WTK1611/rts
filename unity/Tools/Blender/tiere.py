#!/usr/bin/env python3
"""Tiere der Eiszeit (Low Poly) für Unity mit Skelett und Clips – Blender als Python-Modul (bpy).

Ein Vierbeiner-Baukasten (Rumpf hinten/vorn, Hals, Kopf, Schnauze, Ohren, Schwanz, vier Beine mit
drei Gliedern, dazu Hörner, Geweih, Stoßzähne, Rüssel, Buckel, Mähne) und ein Vogel-Baukasten.
Jedes Tier: Mesh + Armature (Root, Hips, Spine, Neck, Head, Tail, Left/RightFront/BackUpperLeg,
LowerLeg, Foot; Mammut zusätzlich Trunk1–3) mit starren Hautgewichten und Clips
Stehen, Laufen, Rennen, Fressen, Liegen, Angriff (Vögel: Stehen, Laufen, Fliegen).

Tiere: Mammut, Mammut_Kalb, Wollnashorn, Wisent, Auerochse, Rentier, Hirsch, Riesenhirsch, Wildpferd,
Wildschwein, Hase, Hoehlenloewe, Saebelzahnkatze, Hoehlenbaer, Wolf, Hund, Biber, Otter,
Steinadler, Gans, Ente.

Nur Farben. Maßstab: Mensch 0,68; Mammut 1,45 hoch (Buckel), Hase 0,2. Tiere blicken nach -Y
(Blender) = +Z in Unity. Jahreszeiten nur über Farben: eine FBX je Tier, Winterfell in
Tiere_Jahreszeiten.farben.json (Hase weiß, Rentier/Wolf heller usw.).

Aufruf: python3 tiere.py [--render] [--only Name]
"""
import argparse, math, os, sys, json
import bpy
from mathutils import Vector, Quaternion
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lowpoly as lp
from menschen import RigBuilder, box, quad, action_fcurves, key_all, reset_pose, set_root

FPS = 24
COLORS = {
    "Fell":        (0.55, 0.40, 0.25), "Fell_Hell": (0.72, 0.58, 0.40), "Fell_Dunkel": (0.36, 0.26, 0.16),
    "Bauch":       (0.80, 0.70, 0.55), "Nase": (0.15, 0.11, 0.09), "Auge": (0.10, 0.08, 0.06),
    "Horn":        (0.82, 0.76, 0.62), "Horn_Dunkel": (0.30, 0.25, 0.20), "Huf": (0.25, 0.20, 0.15),
    "Zahn":        (0.94, 0.90, 0.80), "Geweih": (0.74, 0.62, 0.46),
    "Feder":       (0.35, 0.26, 0.18), "Feder_Hell": (0.85, 0.80, 0.70), "Schnabel": (0.90, 0.70, 0.25),
    "Kopf_Gruen":  (0.18, 0.45, 0.25), "Weiss": (0.95, 0.95, 0.93), "Grau": (0.55, 0.55, 0.52),
    "Schwarz":     (0.12, 0.11, 0.10), "Zunge": (0.80, 0.40, 0.40),
}
MATS = list(COLORS.keys())

# Fellfarben je Tier (Sommer); Winter in SEASONS unten
LOOK = {
    "Mammut":          dict(Fell=(0.42, 0.28, 0.16), Fell_Hell=(0.55, 0.38, 0.22), Fell_Dunkel=(0.30, 0.19, 0.11), Bauch=(0.38, 0.25, 0.14)),
    "Mammut_Kalb":     dict(Fell=(0.50, 0.34, 0.20), Fell_Hell=(0.62, 0.45, 0.28), Fell_Dunkel=(0.36, 0.24, 0.14), Bauch=(0.46, 0.31, 0.18)),
    "Wollnashorn":     dict(Fell=(0.45, 0.33, 0.22), Fell_Hell=(0.56, 0.43, 0.30), Fell_Dunkel=(0.32, 0.23, 0.15), Bauch=(0.42, 0.31, 0.21)),
    "Wisent":          dict(Fell=(0.40, 0.27, 0.16), Fell_Hell=(0.52, 0.36, 0.22), Fell_Dunkel=(0.25, 0.17, 0.10), Bauch=(0.36, 0.25, 0.15)),
    "Auerochse":       dict(Fell=(0.18, 0.14, 0.11), Fell_Hell=(0.62, 0.52, 0.38), Fell_Dunkel=(0.12, 0.10, 0.08), Bauch=(0.22, 0.17, 0.13)),
    "Rentier":         dict(Fell=(0.55, 0.47, 0.37), Fell_Hell=(0.86, 0.82, 0.74), Fell_Dunkel=(0.40, 0.33, 0.25), Bauch=(0.78, 0.74, 0.66)),
    "Hirsch":          dict(Fell=(0.63, 0.40, 0.22), Fell_Hell=(0.80, 0.62, 0.42), Fell_Dunkel=(0.42, 0.26, 0.15), Bauch=(0.87, 0.77, 0.58),
                            Geweih=(0.88, 0.80, 0.64), Huf=(0.30, 0.26, 0.24), Nase=(0.25, 0.20, 0.18)),
    "Riesenhirsch":    dict(Fell=(0.58, 0.40, 0.24), Fell_Hell=(0.78, 0.64, 0.44), Fell_Dunkel=(0.42, 0.28, 0.16), Bauch=(0.80, 0.70, 0.54)),
    "Wildpferd":       dict(Fell=(0.70, 0.56, 0.36), Fell_Hell=(0.84, 0.74, 0.56), Fell_Dunkel=(0.30, 0.22, 0.14), Bauch=(0.82, 0.74, 0.58)),
    "Wildschwein":     dict(Fell=(0.30, 0.22, 0.15), Fell_Hell=(0.46, 0.36, 0.26), Fell_Dunkel=(0.18, 0.13, 0.09), Bauch=(0.40, 0.32, 0.24)),
    "Hase":            dict(Fell=(0.60, 0.48, 0.33), Fell_Hell=(0.78, 0.68, 0.52), Fell_Dunkel=(0.42, 0.33, 0.22), Bauch=(0.90, 0.86, 0.78)),
    "Hoehlenloewe":    dict(Fell=(0.76, 0.60, 0.36), Fell_Hell=(0.86, 0.74, 0.50), Fell_Dunkel=(0.55, 0.40, 0.22), Bauch=(0.88, 0.80, 0.62)),
    "Saebelzahnkatze": dict(Fell=(0.70, 0.52, 0.30), Fell_Hell=(0.84, 0.70, 0.46), Fell_Dunkel=(0.40, 0.28, 0.16), Bauch=(0.90, 0.82, 0.66)),
    "Hoehlenbaer":     dict(Fell=(0.40, 0.27, 0.16), Fell_Hell=(0.52, 0.38, 0.24), Fell_Dunkel=(0.26, 0.17, 0.10), Bauch=(0.36, 0.25, 0.15)),
    "Wolf":            dict(Fell=(0.52, 0.50, 0.46), Fell_Hell=(0.76, 0.74, 0.68), Fell_Dunkel=(0.30, 0.28, 0.26), Bauch=(0.82, 0.80, 0.74)),
    "Hund":            dict(Fell=(0.68, 0.50, 0.30), Fell_Hell=(0.86, 0.74, 0.54), Fell_Dunkel=(0.38, 0.26, 0.15), Bauch=(0.88, 0.80, 0.64)),
    "Biber":           dict(Fell=(0.42, 0.28, 0.16), Fell_Hell=(0.55, 0.40, 0.25), Fell_Dunkel=(0.26, 0.18, 0.11), Bauch=(0.50, 0.36, 0.22)),
    "Otter":           dict(Fell=(0.36, 0.26, 0.16), Fell_Hell=(0.60, 0.50, 0.36), Fell_Dunkel=(0.24, 0.17, 0.10), Bauch=(0.70, 0.62, 0.48)),
    "Steinadler":      dict(Feder=(0.36, 0.25, 0.14), Feder_Hell=(0.76, 0.60, 0.34)),
    "Gans":            dict(Feder=(0.62, 0.58, 0.52), Feder_Hell=(0.94, 0.94, 0.92)),
    "Ente":            dict(Feder=(0.48, 0.40, 0.30), Feder_Hell=(0.80, 0.74, 0.62)),
}
SEASONS = {   # Winterfell: nur die Tiere, die sich sichtbar verändern
    "Hase":    {"Winter": dict(Fell=(0.95, 0.95, 0.94), Fell_Hell=(0.98, 0.98, 0.97), Fell_Dunkel=(0.80, 0.80, 0.80), Bauch=(0.98, 0.98, 0.97))},
    "Rentier": {"Winter": dict(Fell=(0.72, 0.68, 0.60), Fell_Hell=(0.94, 0.93, 0.90), Fell_Dunkel=(0.52, 0.47, 0.40))},
    "Wolf":    {"Winter": dict(Fell=(0.74, 0.74, 0.72), Fell_Hell=(0.92, 0.92, 0.90), Fell_Dunkel=(0.48, 0.48, 0.46))},
    "Wildpferd": {"Winter": dict(Fell=(0.62, 0.52, 0.36), Fell_Hell=(0.80, 0.72, 0.58))},
    "Hirsch":  {"Winter": dict(Fell=(0.48, 0.36, 0.24), Fell_Hell=(0.66, 0.56, 0.42))},
    "Mammut":  {"Winter": dict(Fell=(0.36, 0.24, 0.14), Fell_Hell=(0.48, 0.33, 0.19))},
    "Hoehlenbaer": {"Winter": dict(Fell=(0.34, 0.23, 0.14))},
}

# ----------------------------------------------------------------- Vierbeiner-Spezifikation
# L Rumpflänge, Hs Schulterhöhe (Rumpfunterkante = Hs*belly), W Breite, hump Buckelhöhe (Anteil Hs),
# neck_len, neck_up (Winkel, Anteil), head (l,w,h), snout (l,w,h), ears, tail (len, up), leg_r
def Q(**k):
    base = dict(L=1.0, Hs=0.7, W=0.35, belly=0.55, hump=0.0, rump=0.95, neck_len=0.3, neck_up=0.5, neck_r=0.6,
                head=(0.28, 0.18, 0.18), snout=(0.12, 0.10, 0.09), ears=(0.06, 0.04, 0.10), ear_out=0.0,
                tail=(0.25, -0.6), tail_r=0.03, leg_r=0.07, leg_split=0.5, hoof=True, horns=None, antlers=None,
                tusks=None, trunk=False, mane=False, beard=False, stripe=False, back_hell=False, fur_shag=False,
                sabers=False, flat_tail=False, sit=False, paws=False, ear_mat="Fell", nose=True,
                neck_segs=1, chest=0.0, spiegel=False,   # Hals aus 1 oder 2 Stücken, Brustblock (Anteil der Rumpfhöhe), heller Spiegel am Hinterteil
                lofted=False, hock=0.0, leg_dark=False)  # facettierter Rumpf/Hals/Kopf aus Achteckringen, Sprunggelenk hinten (y-Versatz), dunkle Läufe
    base.update(k); return base

QUADS = {
    "Mammut":          Q(L=1.40, Hs=1.10, W=0.60, belly=0.45, hump=0.32, rump=0.85, neck_len=0.18, neck_up=0.3, neck_r=0.9,
                         head=(0.42, 0.40, 0.46), snout=(0.0, 0, 0), ears=(0.05, 0.14, 0.14), ear_out=0.3, tail=(0.35, -0.8), tail_r=0.025,
                         leg_r=0.12, hoof=False, tusks=(0.55, 0.045), trunk=True, fur_shag=True, nose=False),
    "Mammut_Kalb":     Q(L=0.62, Hs=0.48, W=0.28, belly=0.5, hump=0.22, rump=0.9, neck_len=0.08, neck_up=0.3, neck_r=0.9,
                         head=(0.20, 0.19, 0.22), snout=(0.0, 0, 0), ears=(0.03, 0.07, 0.07), ear_out=0.3, tail=(0.16, -0.8), tail_r=0.015,
                         leg_r=0.06, hoof=False, tusks=(0.08, 0.015), trunk=True, fur_shag=True, nose=False),
    "Wollnashorn":     Q(L=1.35, Hs=0.95, W=0.55, belly=0.45, hump=0.18, rump=0.9, neck_len=0.22, neck_up=-0.1, neck_r=0.8,
                         head=(0.46, 0.26, 0.26), snout=(0.14, 0.22, 0.18), ears=(0.05, 0.05, 0.10), tail=(0.30, -0.7), tail_r=0.025,
                         leg_r=0.10, horns=("nashorn",), fur_shag=True),
    "Wisent":          Q(L=1.20, Hs=0.92, W=0.45, belly=0.5, hump=0.26, rump=0.78, neck_len=0.22, neck_up=0.05, neck_r=0.8,
                         head=(0.34, 0.24, 0.26), snout=(0.12, 0.18, 0.14), ears=(0.05, 0.05, 0.10), tail=(0.35, -0.7),
                         leg_r=0.08, horns=("kurz", 0.16), beard=True, fur_shag=True),
    "Auerochse":       Q(L=1.30, Hs=0.95, W=0.42, belly=0.5, hump=0.08, rump=0.95, neck_len=0.26, neck_up=0.2, neck_r=0.75,
                         head=(0.36, 0.22, 0.24), snout=(0.12, 0.18, 0.14), ears=(0.05, 0.05, 0.10), tail=(0.40, -0.75),
                         leg_r=0.08, horns=("lang", 0.32), stripe=True),
    "Rentier":         Q(L=0.90, Hs=0.62, W=0.30, belly=0.55, hump=0.06, rump=0.92, neck_len=0.28, neck_up=0.45, neck_r=0.65,
                         head=(0.28, 0.16, 0.16), snout=(0.10, 0.12, 0.10), ears=(0.04, 0.04, 0.10), tail=(0.08, 0.3),
                         leg_r=0.05, antlers=("rentier", 0.34), back_hell=False, beard=True),
    "Hirsch":          Q(L=0.90, Hs=0.68, W=0.28, belly=0.55, hump=0.04, rump=0.90, neck_len=0.40, neck_up=0.7, neck_r=0.8,
                         head=(0.27, 0.13, 0.14), snout=(0.10, 0.08, 0.08), ears=(0.04, 0.05, 0.11), ear_out=0.25, tail=(0.09, 0.5), tail_r=0.025,
                         leg_r=0.042, leg_split=0.56, antlers=("hirsch", 0.46), lofted=True, hock=0.045, leg_dark=True),
    "Riesenhirsch":    Q(L=1.20, Hs=0.95, W=0.38, belly=0.52, hump=0.10, rump=0.9, neck_len=0.40, neck_up=0.6, neck_r=0.65,
                         head=(0.34, 0.18, 0.19), snout=(0.12, 0.13, 0.11), ears=(0.05, 0.06, 0.14), tail=(0.10, 0.4),
                         leg_r=0.06, antlers=("schaufel", 0.75)),
    "Wildpferd":       Q(L=1.00, Hs=0.80, W=0.32, belly=0.55, hump=0.0, rump=0.98, neck_len=0.36, neck_up=0.65, neck_r=0.6,
                         head=(0.30, 0.14, 0.18), snout=(0.12, 0.11, 0.11), ears=(0.04, 0.04, 0.10), tail=(0.40, -0.85), tail_r=0.05,
                         leg_r=0.05, mane=True, stripe=True, ear_mat="Fell_Dunkel"),
    "Wildschwein":     Q(L=0.70, Hs=0.42, W=0.28, belly=0.45, hump=0.10, rump=0.8, neck_len=0.10, neck_up=-0.2, neck_r=0.85,
                         head=(0.26, 0.18, 0.20), snout=(0.12, 0.10, 0.09), ears=(0.04, 0.06, 0.09), tail=(0.14, -0.4), tail_r=0.015,
                         leg_r=0.045, tusks=(0.06, 0.012), fur_shag=True),
    "Hase":            Q(L=0.25, Hs=0.16, W=0.12, belly=0.4, hump=0.3, rump=0.95, neck_len=0.04, neck_up=0.6, neck_r=0.7,
                         head=(0.10, 0.07, 0.08), snout=(0.03, 0.04, 0.04), ears=(0.02, 0.03, 0.12), tail=(0.04, 0.5), tail_r=0.02,
                         leg_r=0.02, hoof=False, sit=True, paws=True),
    "Hoehlenloewe":    Q(L=1.00, Hs=0.66, W=0.32, belly=0.55, hump=0.0, rump=0.95, neck_len=0.20, neck_up=0.3, neck_r=0.75,
                         head=(0.26, 0.20, 0.18), snout=(0.10, 0.12, 0.09), ears=(0.04, 0.05, 0.06), tail=(0.60, -0.3), tail_r=0.025,
                         leg_r=0.06, hoof=False, paws=True, mane=False),
    "Saebelzahnkatze": Q(L=0.95, Hs=0.68, W=0.36, belly=0.55, hump=0.06, rump=0.82, neck_len=0.20, neck_up=0.3, neck_r=0.8,
                         head=(0.28, 0.21, 0.20), snout=(0.11, 0.13, 0.10), ears=(0.04, 0.05, 0.06), tail=(0.18, -0.4), tail_r=0.025,
                         leg_r=0.065, hoof=False, paws=True, sabers=True),
    "Hoehlenbaer":     Q(L=1.30, Hs=0.85, W=0.55, belly=0.42, hump=0.18, rump=0.9, neck_len=0.16, neck_up=0.1, neck_r=0.85,
                         head=(0.34, 0.26, 0.24), snout=(0.14, 0.14, 0.12), ears=(0.05, 0.07, 0.07), tail=(0.06, 0.2), tail_r=0.03,
                         leg_r=0.10, hoof=False, paws=True, fur_shag=True),
    "Wolf":            Q(L=0.70, Hs=0.48, W=0.22, belly=0.55, hump=0.0, rump=0.92, neck_len=0.16, neck_up=0.35, neck_r=0.7,
                         head=(0.20, 0.13, 0.13), snout=(0.10, 0.07, 0.07), ears=(0.03, 0.04, 0.08), tail=(0.36, -0.35), tail_r=0.04,
                         leg_r=0.035, hoof=False, paws=True),
    "Hund":            Q(L=0.60, Hs=0.42, W=0.20, belly=0.55, hump=0.0, rump=0.92, neck_len=0.14, neck_up=0.4, neck_r=0.7,
                         head=(0.17, 0.12, 0.12), snout=(0.08, 0.07, 0.07), ears=(0.03, 0.05, 0.08), ear_out=0.6, tail=(0.22, 0.9), tail_r=0.03,
                         leg_r=0.03, hoof=False, paws=True),
    "Biber":           Q(L=0.40, Hs=0.20, W=0.20, belly=0.3, hump=0.2, rump=1.0, neck_len=0.05, neck_up=0.1, neck_r=0.85,
                         head=(0.14, 0.11, 0.10), snout=(0.05, 0.07, 0.06), ears=(0.02, 0.03, 0.03), tail=(0.22, -0.1), tail_r=0.02,
                         leg_r=0.025, hoof=False, paws=True, flat_tail=True),
    "Otter":           Q(L=0.45, Hs=0.15, W=0.14, belly=0.3, hump=0.0, rump=0.9, neck_len=0.08, neck_up=0.2, neck_r=0.8,
                         head=(0.11, 0.09, 0.08), snout=(0.04, 0.06, 0.05), ears=(0.015, 0.02, 0.02), tail=(0.30, -0.2), tail_r=0.025,
                         leg_r=0.02, hoof=False, paws=True),
}
BIRDS = {   # body (l,w,h), Standhöhe, Flügelspanne, Schnabel, Hals
    "Steinadler": dict(body=(0.30, 0.16, 0.16), stand=0.30, span=0.95, beak=0.05, neck=0.04, legs=0.07, hook=True, cap="Feder_Hell"),
    "Gans":       dict(body=(0.34, 0.16, 0.17), stand=0.32, span=0.70, beak=0.05, neck=0.16, legs=0.09, hook=False, cap=None),
    "Ente":       dict(body=(0.22, 0.11, 0.11), stand=0.20, span=0.46, beak=0.04, neck=0.06, legs=0.05, hook=False, cap="Kopf_Gruen"),
}
# Maßstab: der Mensch ist 0,68 Einheiten für 1,70 m (menschen.py), also 0,4 Einheiten je Meter.
# Reale Schulterhöhen in Metern (Vögel: Standhöhe); build_quad/build_bird skalieren das fertige Modell
# samt Skelett darauf, die Bauparameter oben bleiben Proportionen.
MASSSTAB = 0.68 / 1.70
SCHULTER = {
    "Mammut": 3.0, "Mammut_Kalb": 1.2, "Wollnashorn": 1.8, "Wisent": 1.8, "Auerochse": 1.6, "Rentier": 1.1, "Hirsch": 1.25,
    "Riesenhirsch": 1.9, "Wildpferd": 1.35, "Wildschwein": 0.85, "Hase": 0.30, "Hoehlenloewe": 1.2, "Saebelzahnkatze": 1.0,
    "Hoehlenbaer": 1.5, "Wolf": 0.8, "Hund": 0.5, "Biber": 0.30, "Otter": 0.25,
    "Steinadler": 0.75, "Gans": 0.80, "Ente": 0.38,
}

def groesse(name, ist):
    """Skalierungsfaktor, damit die Schulter- bzw. Standhöhe `ist` der realen Höhe aus SCHULTER entspricht."""
    soll = SCHULTER.get(name)
    return 1.0 if soll is None or ist <= 0 else soll * MASSSTAB / ist

def skaliere(ob, rig, k):
    """Mesh und Skelett gleichmäßig um k skalieren (vor den Clips; die Posen sind Winkel und bleiben gültig)."""
    if abs(k - 1.0) < 1e-6: return
    for v in ob.data.vertices: v.co *= k
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for eb in rig.data.edit_bones: eb.head *= k; eb.tail *= k
    bpy.ops.object.mode_set(mode="OBJECT")

def skaliere_d(d, k, keys):
    d = dict(d)
    for key in keys:
        if key in d and isinstance(d[key], (int, float)): d[key] *= k
    return d

ORDER_Q = list(QUADS.keys())
ORDER_B = list(BIRDS.keys())
CLIPS_Q = ["Stehen", "Laufen", "Rennen", "Fressen", "Liegen", "Angriff"]
CLIPS_B = ["Stehen", "Laufen", "Fliegen"]
CLIP_LEN = {"Stehen": 48, "Laufen": 24, "Rennen": 16, "Fressen": 48, "Liegen": 48, "Angriff": 30, "Fliegen": 24}


def colors_for(name):
    c = dict(COLORS); c.update(LOOK.get(name, {})); return c


def shagged(b, cx, cy, z, w, d, mat, n=5):
    """Fellzotteln: hängende Dreiecke am unteren Rumpfrand."""
    for i in range(n):
        x = cx - w / 2 + (i + 0.5) * w / n
        for sy in (-1, 1):
            y = cy + sy * d / 2
            quad(b, (x - w / n * 0.5, y, z + 0.01), (x + w / n * 0.5, y, z + 0.01), (x + w / n * 0.2, y + sy * 0.01, z - 0.05), (x - w / n * 0.2, y + sy * 0.01, z - 0.05), mat)
            quad(b, (x - w / n * 0.2, y + sy * 0.01, z - 0.05), (x + w / n * 0.2, y + sy * 0.01, z - 0.05), (x + w / n * 0.5, y, z + 0.01), (x - w / n * 0.5, y, z + 0.01), mat)


def horn(b, x, y, z, length, r, dx, dy, dz, mat="Horn", segs=3, curl=0.0):
    """Horn/Stoßzahn: Kette aus Stümpfen, Richtung (dx,dy,dz), optional nach oben gekrümmt."""
    p = Vector((x, y, z)); d = Vector((dx, dy, dz)).normalized()
    for i in range(segs):
        f = 1 - i / segs
        d2 = (d + Vector((0, 0, curl * (i + 1) / segs))).normalized()
        q = p + d2 * (length / segs)
        r0 = r * (f + 0.15); r1 = r * (f - 1 / segs + 0.15)
        a = ring_dir(b, p, d2, r0); t = ring_dir(b, q, d2, max(r1, 0.004))
        b.tube(a, t, mat)
        if i == 0: b.fan(a, b.v(*p), mat, flip=True)
        if i == segs - 1: b.fan(t, b.v(*q), mat)
        p = q


def ring_y(b, y, zc, w, h, n=8):
    """Achteck in der XZ-Ebene bei y: Querschnitt von Rumpf oder Kopf, Breite w, Höhe h, Mitte zc."""
    return [b.v(w / 2 * math.cos(2 * math.pi * (i + 0.5) / n), y, zc + h / 2 * math.sin(2 * math.pi * (i + 0.5) / n)) for i in range(n)]


def ring_perp(b, c, d, w, h, n=8):
    """Achteck senkrecht zur Richtung d um den Punkt c (Hals): seitlich w, in Richtung „oben“ h."""
    d = Vector(d).normalized(); u = Vector((0, 0, 1)).cross(d).normalized(); v = d.cross(u).normalized()
    c = Vector(c)
    return [b.v(*(c + u * (w / 2 * math.cos(2 * math.pi * (i + 0.5) / n)) + v * (h / 2 * math.sin(2 * math.pi * (i + 0.5) / n)))) for i in range(n)]


def loft(b, rings, mat, unten=None, grenze=-0.35):
    """Flächen zwischen aufeinanderfolgenden Ringen (von hinten nach vorn bzw. vom Ansatz zur Spitze).
    Flächen, deren Mitte nach unten zeigt (sin < grenze), bekommen das Material `unten` (heller Bauch)."""
    n = len(rings[0])
    for k in range(len(rings) - 1):
        a, t = rings[k], rings[k + 1]
        for i in range(n):
            ang = 2 * math.pi * (i + 1.0) / n
            m = unten if (unten and math.sin(ang) < grenze) else mat
            b.face((a[i], a[(i + 1) % n], t[(i + 1) % n], t[i]), m)


def ring_dir(b, c, d, r, n=5):
    """Fünfeck senkrecht zur Richtung d um den Punkt c."""
    up = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((0, 1, 0))
    u = d.cross(up).normalized(); v = u.cross(d).normalized()
    return [b.v(*(c + (u * math.cos(2 * math.pi * i / n) + v * math.sin(2 * math.pi * i / n)) * r)) for i in range(n)]


def antlers(b, kind, size, hx, hy, hz, hw):
    for sx in (-1, 1):
        x0 = sx * hw * 0.3
        if kind == "schaufel":   # Riesenhirsch: Stange, dann breite Schaufel mit Zacken
            horn(b, x0, hy, hz, size * 0.35, 0.025, sx * 0.9, 0.3, 0.9, "Geweih", 2)
            tx, ty, tz = x0 + sx * size * 0.30, hy + size * 0.10, hz + size * 0.30
            box(b, tx + sx * size * 0.18, ty, tz, tz + size * 0.04, size * 0.45, size * 0.26, size * 0.55, size * 0.3, "Geweih")
            for k in range(4):
                horn(b, tx + sx * (k * size * 0.12), ty - size * 0.12, tz + size * 0.04, size * 0.18, 0.015, sx * 0.3, -0.4, 1.0, "Geweih", 2)
        elif kind == "rentier":  # geschwungene Stange nach hinten-oben, Augsprosse nach vorn
            horn(b, x0, hy, hz, size * 0.6, 0.02, sx * 0.5, 0.55, 1.0, "Geweih", 3, curl=0.4)
            horn(b, x0, hy, hz + 0.02, size * 0.35, 0.014, sx * 0.3, -0.9, 0.5, "Geweih", 2)
            horn(b, x0 + sx * size * 0.25, hy + size * 0.3, hz + size * 0.5, size * 0.3, 0.012, sx * 0.4, -0.3, 1.0, "Geweih", 2)
        else:                    # Hirsch: Stange nach hinten-oben-außen, Aug-, Eis- und Mittelsprosse nach vorn, Krone aus drei Enden
            horn(b, x0, hy, hz, size * 0.78, 0.024, sx * 0.35, 0.45, 1.0, "Geweih", 3, curl=0.25)
            horn(b, x0 + sx * size * 0.04, hy + size * 0.02, hz + size * 0.08, size * 0.26, 0.011, sx * 0.25, -0.85, 0.55, "Geweih", 2)   # Augsprosse
            horn(b, x0 + sx * size * 0.11, hy + size * 0.10, hz + size * 0.26, size * 0.22, 0.010, sx * 0.45, -0.65, 0.65, "Geweih", 2)  # Eissprosse
            horn(b, x0 + sx * size * 0.20, hy + size * 0.22, hz + size * 0.46, size * 0.24, 0.010, sx * 0.4, -0.5, 0.85, "Geweih", 2)   # Mittelsprosse
            kx, ky, kz = x0 + sx * size * 0.30, hy + size * 0.36, hz + size * 0.66                                                 # Krone
            horn(b, kx, ky, kz, size * 0.22, 0.009, sx * 0.15, 0.45, 1.0, "Geweih", 2)
            horn(b, kx, ky, kz, size * 0.20, 0.009, sx * 0.9, 0.0, 0.75, "Geweih", 2)
            horn(b, kx, ky, kz, size * 0.18, 0.009, -sx * 0.35, 0.25, 0.95, "Geweih", 2)


def build_quad(name, s, x=0.0):
    colors = colors_for(name)
    b = RigBuilder(MATS, "_" + name)      # Materialnamen je Tier (eigene Farben, keine Kollision in Unity)
    L, Hs, W = s["L"], s["Hs"], s["W"]
    belly_z = Hs * s["belly"]              # Rumpfunterkante
    top_f = Hs + Hs * s["hump"]            # Rückenhöhe vorn (Buckel)
    top_r = Hs * s["rump"]                 # Rückenhöhe hinten
    yf, yr = -L * 0.5, L * 0.5
    fur = "Fell"
    # --- Rumpf hinten (Hips) und vorn (Spine)
    b.part("Hips")
    if s["lofted"]:
        # Facettierter Rumpf: Achteckringe von der Keule bis zur Brust; Brust tiefer als die Flanke, Bauch hinten hochgezogen,
        # Unterseite und Hinterteil hell (Bauch, Spiegel)
        hr, hf = top_r - belly_z, top_f - belly_z
        rings = [ring_y(b, yr + 0.02, belly_z + hr * 0.5, W * 0.5, hr * 0.55),
                 ring_y(b, yr - L * 0.10, belly_z + 0.03 + (hr - 0.03) * 0.5, W * 0.98, hr - 0.03),
                 ring_y(b, yr - L * 0.30, belly_z + 0.02 + (hr - 0.02) * 0.5, W * 0.94, hr - 0.02)]
        b.fan(rings[0], b.v(0, yr + 0.035, belly_z + hr * 0.5), "Bauch", flip=True)          # Spiegel: heller Rumpfabschluss
        b.part("Spine")
        rings += [ring_y(b, 0.0, belly_z - 0.01 + (hr + 0.02) * 0.5, W * 1.0, hr + 0.02),
                  ring_y(b, yf + L * 0.18, belly_z - 0.05 + (hf + 0.05) * 0.5, W * 1.0, hf + 0.05),
                  ring_y(b, yf - 0.01, belly_z - 0.03 + (hf - 0.01) * 0.5, W * 0.82, hf + 0.02),
                  ring_y(b, yf - 0.07, belly_z + hf * 0.42, W * 0.5, hf * 0.5)]
        loft(b, rings[:1] + rings[1:2], fur, "Bauch", grenze=0.2)                              # Keule rund um den Spiegel hell
        loft(b, rings[1:], fur, "Bauch")
        b.fan(rings[-1], b.v(0, yf - 0.09, belly_z + hf * 0.4), "Bauch")                       # Brust
    else:
        box(b, 0, L * 0.25, belly_z, top_r, W * 0.92, L * 0.5, W * 0.85, L * 0.5, fur)
    if s["back_hell"] or s["stripe"]:
        box(b, 0, L * 0.25, top_r, top_r + 0.012, W * 0.25, L * 0.5, W * 0.2, L * 0.5, "Fell_Hell")
    if not s["lofted"]: b.part("Spine")
    if s["lofted"]:
        pass
    elif s["hump"] > 0.12:   # Buckel: Vorderrumpf verjüngt sich nach oben, dunkler Kamm
        box(b, 0, -L * 0.25, belly_z, top_f, W, L * 0.5, W * 0.62, L * 0.40, fur)
        box(b, 0, -L * 0.27, top_f - 0.01, top_f + 0.02, W * 0.55, L * 0.34, W * 0.35, L * 0.22, "Fell_Dunkel")
    else:
        box(b, 0, -L * 0.25, belly_z, top_f, W, L * 0.5, W * 0.9, L * 0.5, fur)
    if s["stripe"]:
        box(b, 0, -L * 0.25, top_f, top_f + 0.012, W * 0.25, L * 0.5, W * 0.2, L * 0.5, "Fell_Hell")
    # Bauch heller
    if not s["lofted"]: box(b, 0, 0, belly_z - 0.01, belly_z + 0.02, W * 0.7, L * 0.8, W * 0.75, L * 0.8, "Bauch")
    if s["fur_shag"]:
        shagged(b, 0, 0, belly_z, W, L * 0.9, "Fell_Dunkel", 6)
    if s["mane"]:
        box(b, 0, yf + 0.02, top_f, top_f + Hs * 0.10, W * 0.18, 0.08, W * 0.12, 0.06, "Fell_Dunkel")
    # --- Hals (Neck): gescherter Kasten von der Brust zum Kopf
    b.part("Neck")
    nl = s["neck_len"]; nr = W * s["neck_r"]
    nz0 = belly_z + (top_f - belly_z) * 0.55
    ny0 = yf + 0.02
    ny1 = ny0 - nl * (1 - abs(s["neck_up"]) * 0.5)
    nz1 = nz0 + nl * s["neck_up"] * 0.9
    if s["lofted"]:
        # Hals: kräftig an der Brust, schlank am Kopf, Ringe senkrecht zur Halsrichtung; Kehle hell
        p0 = Vector((0, ny0 + 0.03, nz0 - 0.02)); p1 = Vector((0, ny1, nz1)); d = p1 - p0
        pts = [p0 + d * t for t in (0.0, 0.33, 0.66, 1.0)]
        hf = top_f - belly_z
        nrings = [ring_perp(b, pts[0], d, W * 0.78, hf * 0.72), ring_perp(b, pts[1], d, W * 0.66, hf * 0.56),
                  ring_perp(b, pts[2], d, W * 0.56, hf * 0.46), ring_perp(b, pts[3], d, W * 0.48, hf * 0.40)]
        loft(b, nrings, fur, "Bauch", grenze=-0.6)
        b.fan(nrings[0], b.v(*(pts[0] - d.normalized() * 0.03)), fur, flip=True)
        b.fan(nrings[-1], b.v(*(pts[3] + d.normalized() * 0.02)), fur)
    else:
        box(b, 0, ny0, nz0 - nr * 0.35, nz0 + nr * 0.35, nr, nr * 0.9, nr * 0.85, nr * 0.8, fur, yoff1=0.0)
    if s["lofted"]:
        pass
    elif s["chest"] > 0:   # Brust: Block vor dem Rumpf, der den Hals anbindet (Hirsch, Pferd)
        box(b, 0, yf - nl * 0.08, belly_z + 0.01, belly_z + (top_f - belly_z) * s["chest"] + nr * 0.2, W * 0.8, nl * 0.3, nr * 1.05, nl * 0.22, fur)
    # Hals als Zwischenstück: Ring am Rumpf, Ring am Kopf; bei zwei Stücken ein Knick dazwischen (erst flach, dann steil)
    if not s["lofted"]:
        a = b.ring(6, nr * 0.5, 0.0, 0, 0); t = b.ring(6, nr * 0.42, 0.0, 0, 0)
        for v in a: v.co = Vector((v.co.x, ny0 + 0.0, nz0 + (v.co.y)))
        for v in t: v.co = Vector((v.co.x, ny1, nz1 + (v.co.y)))
    if s["lofted"]:
        pass   # Hals ist schon geloftet
    elif s["neck_segs"] > 1:
        m = b.ring(6, nr * 0.47, 0.0, 0, 0)
        for v in m: v.co = Vector((v.co.x, ny0 - nl * 0.42, nz0 + (nz1 - nz0) * 0.32 + (v.co.y)))
        b.tube(a, m, fur); b.tube(m, t, fur)
    else:
        b.tube(a, t, fur)
    if s["mane"]:
        quad(b, (0, ny0, nz0 + nr * 0.45), (0, ny1, nz1 + nr * 0.4), (0, ny1 + 0.02, nz1 + nr * 0.4 + Hs * 0.1), (0, ny0 + 0.02, nz0 + nr * 0.45 + Hs * 0.1), "Fell_Dunkel")
        quad(b, (0, ny0 + 0.02, nz0 + nr * 0.45 + Hs * 0.1), (0, ny1 + 0.02, nz1 + nr * 0.4 + Hs * 0.1), (0, ny1, nz1 + nr * 0.4), (0, ny0, nz0 + nr * 0.45), "Fell_Dunkel")
    # --- Kopf (Head)
    b.part("Head")
    hl, hw, hh = s["head"]
    hy = ny1 - hl * 0.5; hz = nz1
    sl, sw, sh = s["snout"]
    if s["lofted"]:
        # Keilkopf: breit an den Augen, schmal an der Nase; Unterseite der Schnauze hell, Nasenspiegel dunkel
        krings = [ring_y(b, hy + hl * 0.5, hz - hh * 0.05, hw * 0.75, hh * 0.8),
                  ring_y(b, hy + hl * 0.12, hz, hw * 1.0, hh * 1.0),
                  ring_y(b, hy - hl * 0.30, hz - hh * 0.12, hw * 0.78, hh * 0.72),
                  ring_y(b, hy - hl * 0.5 - sl * 0.75, hz - hh * 0.30, sw * 0.8, sh * 0.9),
                  ring_y(b, hy - hl * 0.5 - sl * 1.05, hz - hh * 0.28, sw * 0.6, sh * 0.7)]
        b.fan(krings[0], b.v(0, hy + hl * 0.55, hz - hh * 0.05), fur, flip=True)
        loft(b, krings[:3], fur)
        loft(b, krings[2:4], fur, "Fell_Hell", grenze=-0.2)
        loft(b, krings[3:], "Fell_Hell")
        b.fan(krings[-1], b.v(0, hy - hl * 0.5 - sl * 1.1, hz - hh * 0.28), "Nase")
        sl = 0   # Schnauze ist Teil des Keils
    else:
        box(b, 0, hy, hz - hh * 0.5, hz + hh * 0.5, hw * 0.9, hl, hw, hl * 0.9, fur)
    if sl > 0:
        sy = hy - hl * 0.5 - sl * 0.5
        box(b, 0, sy, hz - hh * 0.42, hz - hh * 0.42 + sh, sw, sl, sw * 0.9, sl, "Fell_Hell" if not s["sabers"] else fur)
        if s["nose"]:
            box(b, 0, sy - sl * 0.5 - 0.004, hz - hh * 0.42 + sh * 0.55, hz - hh * 0.42 + sh * 0.95, sw * 0.5, 0.012, sw * 0.4, 0.01, "Nase")
    for sx in (-1, 1):   # Augen
        quad(b, (sx * hw * 0.5 + 0.001, hy - hl * 0.15, hz + hh * 0.05), (sx * hw * 0.5 + 0.001, hy - hl * 0.05, hz + hh * 0.05),
             (sx * hw * 0.5 + 0.001, hy - hl * 0.05, hz + hh * 0.22), (sx * hw * 0.5 + 0.001, hy - hl * 0.15, hz + hh * 0.22), "Auge")
        quad(b, (sx * hw * 0.5 + 0.001, hy - hl * 0.15, hz + hh * 0.22), (sx * hw * 0.5 + 0.001, hy - hl * 0.05, hz + hh * 0.22),
             (sx * hw * 0.5 + 0.001, hy - hl * 0.05, hz + hh * 0.05), (sx * hw * 0.5 + 0.001, hy - hl * 0.15, hz + hh * 0.05), "Auge")
    el, ew, eh = s["ears"]
    for sx in (-1, 1):   # Ohren
        ex = sx * (hw * 0.5 - ew * 0.3 + s["ear_out"] * ew)
        box(b, ex, hy + hl * 0.25, hz + hh * 0.4, hz + hh * 0.4 + eh, ew, el, ew * 0.6, el * 0.6, s["ear_mat"], yoff1=0.0)
    if s["beard"]:
        box(b, 0, hy + hl * 0.1, hz - hh * 0.5 - hh * 0.45, hz - hh * 0.5 + 0.01, hw * 0.5, hl * 0.5, hw * 0.7, hl * 0.6, "Fell_Dunkel")
    if s["sabers"]:
        for sx in (-1, 1):
            horn(b, sx * sw * 0.3, hy - hl * 0.5 - sl * 0.6, hz - hh * 0.42, hh * 0.9, 0.012, 0, -0.1, -1.0, "Zahn", 2)
    if s["tusks"]:
        tl, tr = s["tusks"]
        if s["trunk"]:
            for sx in (-1, 1):
                horn(b, sx * hw * 0.3, hy - hl * 0.45, hz - hh * 0.35, tl, tr, sx * 0.25, -0.9, -0.5, "Zahn", 4, curl=0.9)
        else:
            for sx in (-1, 1):
                horn(b, sx * sw * 0.45, hy - hl * 0.5 - sl * 0.7, hz - hh * 0.42 + sh * 0.4, tl, tr, sx * 0.3, -0.3, 1.0, "Zahn", 2)
    if s["horns"]:
        kind = s["horns"][0]
        if kind == "nashorn":
            horn(b, 0, hy - hl * 0.40, hz + hh * 0.45, Hs * 0.42, 0.065, 0, -0.45, 1.0, "Horn_Dunkel", 3, curl=0.0)
            horn(b, 0, hy - hl * 0.02, hz + hh * 0.48, Hs * 0.18, 0.045, 0, -0.15, 1.0, "Horn_Dunkel", 2)
        elif kind == "kurz":
            for sx in (-1, 1):
                horn(b, sx * hw * 0.45, hy + hl * 0.2, hz + hh * 0.4, s["horns"][1], 0.03, sx * 0.9, 0.0, 0.6, "Horn", 3, curl=0.8)
        else:
            for sx in (-1, 1):
                horn(b, sx * hw * 0.45, hy + hl * 0.2, hz + hh * 0.4, s["horns"][1], 0.03, sx * 0.9, -0.6, 0.5, "Horn", 3, curl=0.6)
    if s["antlers"]:
        antlers(b, s["antlers"][0], s["antlers"][1], 0, hy + hl * 0.2, hz + hh * 0.5, hw)
    # --- Rüssel (Mammut): drei Glieder, eigene Knochen
    trunk_pts = []
    if s["trunk"]:
        ty = hy - hl * 0.5; tz = hz - hh * 0.2
        r0 = hw * 0.30
        pts = [(ty, tz), (ty - hl * 0.15, tz - hh * 0.45), (ty - hl * 0.1, tz - hh * 0.95), (ty + hl * 0.05, tz - hh * 1.35)]
        for i in range(3):
            b.part("Trunk%d" % (i + 1))
            (y0, z0), (y1, z1) = pts[i], pts[i + 1]
            r_a = r0 * (1 - i * 0.22); r_b = r0 * (1 - (i + 1) * 0.22)
            a = b.ring(6, r_a, 0); t = b.ring(6, r_b, 0)
            for v in a: v.co = Vector((v.co.x, y0 + v.co.y, z0))
            for v in t: v.co = Vector((v.co.x, y1 + v.co.y, z1))
            b.tube(a, t, fur)
            if i == 2: b.fan(t, b.v(0, y1, z1 - 0.01), "Fell_Dunkel")
        trunk_pts = pts
    if s["spiegel"] and not s["lofted"]:   # heller Spiegel am Hinterteil (Hirsch, Reh)
        box(b, 0, yr + 0.004, belly_z + (top_r - belly_z) * 0.2, top_r - 0.04, W * 0.55, 0.012, W * 0.45, 0.01, "Bauch")
    # --- Schwanz (Tail)
    b.part("Tail")
    tlen, tup = s["tail"]; tr = s["tail_r"]
    tz0 = top_r - 0.02; ty0 = yr - 0.01
    if s["flat_tail"]:
        box(b, 0, ty0 + tlen * 0.5, tz0 - Hs * 0.3, tz0 - Hs * 0.3 + 0.025, W * 0.5, tlen, W * 0.6, tlen * 0.9, "Fell_Dunkel")
    else:
        a = b.ring(5, tr, 0); t = b.ring(5, tr * 0.6, 0)
        for v in a: v.co = Vector((v.co.x, ty0, tz0 + v.co.y))
        ty1 = ty0 + tlen * (1 - abs(tup) * 0.4); tz1 = tz0 + tlen * tup
        for v in t: v.co = Vector((v.co.x, ty1, tz1 + v.co.y))
        b.tube(a, t, fur if not s["paws"] else "Fell_Dunkel")
        b.fan(t, b.v(0, ty1, tz1), "Bauch" if s["lofted"] else "Fell_Dunkel")
        if tup < -0.5 and not s["trunk"]:   # Quaste (Pferd, Rind)
            box(b, 0, ty1, tz1 - tlen * 0.3, tz1 + 0.01, tr * 2.5, tr * 2.5, tr * 1.5, tr * 1.5, "Fell_Dunkel")
    # --- Beine
    lr = s["leg_r"]
    leg_len = belly_z
    up_len = leg_len * s["leg_split"]; lo_len = leg_len - up_len - lr * 0.6
    foot_h = lr * 0.6
    for pos, py in (("Front", yf + lr * 1.3), ("Back", yr - lr * 1.5)):
        for side, sx in (("Left", 1), ("Right", -1)):
            lx = sx * (W * 0.5 - lr * 0.75)
            b.part(side + pos + "UpperLeg")
            if s["sit"] and pos == "Back":   # Hase: Hinterläufe angewinkelt neben dem Rumpf
                box(b, lx, py - lr * 0.5, foot_h + lo_len * 0.3, belly_z + Hs * 0.3, lr * 2.2, lr * 3.0, lr * 1.6, lr * 2.0, "Fell")
            else:
                hk = s["hock"] if pos == "Back" else 0.0
                if s["lofted"]:   # Keule breit und in den Rumpf eingebettet, Vorderbein schlank; Knie bei hk nach hinten
                    if pos == "Back": box(b, lx, py + hk, belly_z - up_len, belly_z + 0.06, lr * 1.5, lr * 1.8, lr * 2.4, lr * 3.6, fur, yoff1=-hk - lr * 0.6)
                    else: box(b, lx, py + hk, belly_z - up_len, belly_z + 0.05, lr * 1.4, lr * 1.5, lr * 1.9, lr * 2.4, fur, yoff1=-hk)
                else:
                    box(b, lx, py + hk, belly_z - up_len, belly_z + 0.02, lr * 1.8, lr * 1.8, lr * 2.3, lr * 2.4, "Fell_Dunkel" if s["stripe"] else fur, yoff1=-hk)
            b.part(side + pos + "LowerLeg")
            kz = belly_z - up_len if not (s["sit"] and pos == "Back") else foot_h + lo_len * 0.3
            hk = s["hock"] if (pos == "Back" and not s["sit"]) else 0.0
            lmat = "Fell_Dunkel" if (s["stripe"] or s["paws"] or s["leg_dark"]) else "Fell_Hell" if s["hoof"] else fur
            if s["lofted"]: box(b, lx, py, foot_h, kz, lr * 1.1, lr * 1.1, lr * 1.4, lr * 1.6, lmat, yoff1=hk)
            else: box(b, lx, py, foot_h, kz, lr * 1.3, lr * 1.3, lr * 1.6, lr * 1.6, lmat, yoff1=hk)
            b.part(side + pos + "Foot")
            if s["hoof"]:
                box(b, lx, py - lr * 0.1, 0.0, foot_h, lr * 1.7, lr * 1.9, lr * 1.5, lr * 1.6, "Huf")
            else:
                box(b, lx, py - lr * 0.4, 0.0, foot_h, lr * 1.9, lr * 2.6, lr * 1.7, lr * 2.0, "Fell_Dunkel" if s["paws"] else fur)
    ob, cols = b.finish(name, colors)
    i = 0
    for bone, vs in b.groups.items():
        vg = ob.vertex_groups.new(name=bone); vg.add(list(range(i, i + len(vs))), 1.0, "REPLACE"); i += len(vs)
    assert i == len(ob.data.vertices)
    rig = quad_armature(name + "_Rig", s, dict(belly_z=belly_z, top_f=top_f, top_r=top_r, yf=yf, yr=yr, ny0=ny0, nz0=nz0, ny1=ny1, nz1=nz1,
                                             hy=hy, hz=hz, hl=hl, up_len=up_len, foot_h=foot_h, lr=lr, W=W, trunk=trunk_pts,
                                             tail=(ty0, tz0, tlen, tup), sit=s["sit"], lo_len=lo_len, hock=s["hock"]))
    ob.parent = rig; mod = ob.modifiers.new("Skelett", "ARMATURE"); mod.object = rig
    k = groesse(name, Hs); skaliere(ob, rig, k)
    rig.location = (x, 0, 0)
    return ob, rig, cols, skaliere_d(dict(s, belly_z=belly_z, top=top_f, up_len=up_len, lo_len=lo_len, lr=lr), k,
                                     ("L", "Hs", "W", "neck_len", "belly_z", "top", "up_len", "lo_len", "lr"))


def quad_armature(name, s, g):
    arm = bpy.data.armatures.new(name); rig = bpy.data.objects.new(name, arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.edit_bones
    def bone(n, head, tail, parent=None, connect=False):
        e = eb.new(n); e.head = Vector(head); e.tail = Vector(tail); e.roll = 0.0
        if parent: e.parent = eb[parent]; e.use_connect = connect
        return e
    zb = (g["belly_z"] + g["top_r"]) * 0.5
    bone("Root", (0, 0, 0), (0, 0, zb * 0.4))
    bone("Hips", (0, g["yr"], zb), (0, 0, zb), "Root")
    bone("Spine", (0, 0, zb), (0, g["yf"], zb), "Hips", True)
    bone("Neck", (0, g["ny0"], g["nz0"]), (0, g["ny1"], g["nz1"]), "Spine")
    bone("Head", (0, g["ny1"], g["nz1"]), (0, g["hy"] - g["hl"] * 0.5, g["hz"]), "Neck", True)
    if g["trunk"]:
        p = g["trunk"]; parent = "Head"
        for i in range(3):
            bone("Trunk%d" % (i + 1), (0, p[i][0], p[i][1]), (0, p[i + 1][0], p[i + 1][1]), parent, i > 0); parent = "Trunk%d" % (i + 1)
    ty0, tz0, tlen, tup = g["tail"]
    bone("Tail", (0, ty0, tz0), (0, ty0 + tlen * (1 - abs(tup) * 0.4), tz0 + tlen * tup), "Hips")
    lr = g["lr"]
    for pos, py, parent in (("Front", g["yf"] + lr * 1.3, "Spine"), ("Back", g["yr"] - lr * 1.5, "Hips")):
        for side, sx in (("Left", 1), ("Right", -1)):
            lx = sx * (g["W"] * 0.5 - lr * 0.75)
            kz = g["belly_z"] - g["up_len"] if not (g["sit"] and pos == "Back") else g["foot_h"] + g["lo_len"] * 0.3
            hk = g.get("hock", 0.0) if (pos == "Back" and not g["sit"]) else 0.0   # Sprunggelenk nach hinten versetzt
            bone(side + pos + "UpperLeg", (lx, py, g["belly_z"]), (lx, py + hk, kz), parent)
            bone(side + pos + "LowerLeg", (lx, py + hk, kz), (lx, py, g["foot_h"]), side + pos + "UpperLeg", True)
            bone(side + pos + "Foot", (lx, py, g["foot_h"]), (lx, py - lr * 1.2, 0.0), side + pos + "LowerLeg", True)
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"
    return rig


# ----------------------------------------------------------------- Vögel
def build_bird(name, s, x=0.0):
    colors = colors_for(name)
    b = RigBuilder(MATS, "_" + name)
    bl, bw, bh = s["body"]; stand = s["stand"]; legs = s["legs"]
    bz = legs                     # Rumpfunterkante
    b.part("Body")
    box(b, 0, 0, bz, bz + bh, bw * 0.8, bl * 0.9, bw * 0.7, bl * 0.7, "Feder")
    box(b, 0, 0, bz - 0.004, bz + bh * 0.4, bw * 0.75, bl * 0.8, bw * 0.82, bl * 0.9, "Feder_Hell")
    # Schwanz
    b.part("Tail")
    box(b, 0, bl * 0.45 + bl * 0.15, bz + bh * 0.45, bz + bh * 0.55, bw * 0.5, bl * 0.35, bw * 0.7, bl * 0.3, "Feder")
    # Hals und Kopf
    b.part("Head")
    nl = s["neck"]; hy = -bl * 0.45; hz = bz + bh * 0.8
    if nl > 0.05:
        box(b, 0, hy, hz - 0.01, hz + nl, bw * 0.35, bw * 0.35, bw * 0.3, bw * 0.3, "Feder_Hell" if name == "Gans" else "Feder")
    hz2 = hz + nl; hs = bw * 0.5
    box(b, 0, hy - 0.01, hz2 - hs * 0.2, hz2 + hs * 0.8, hs, hs * 1.1, hs * 0.9, hs, s["cap"] or "Feder")
    bk = s["beak"]
    if s["hook"]:
        box(b, 0, hy - hs * 0.55 - bk * 0.5, hz2 + hs * 0.2, hz2 + hs * 0.55, hs * 0.35, bk, hs * 0.2, bk * 0.6, "Schnabel", yoff1=-bk * 0.2)
    else:
        box(b, 0, hy - hs * 0.55 - bk * 0.5, hz2 + hs * 0.15, hz2 + hs * 0.35, hs * 0.5, bk, hs * 0.45, bk, "Schnabel")
    for sx in (-1, 1):
        quad(b, (sx * hs * 0.5 + 0.001, hy - hs * 0.2, hz2 + hs * 0.4), (sx * hs * 0.5 + 0.001, hy - hs * 0.05, hz2 + hs * 0.4),
             (sx * hs * 0.5 + 0.001, hy - hs * 0.05, hz2 + hs * 0.55), (sx * hs * 0.5 + 0.001, hy - hs * 0.2, hz2 + hs * 0.55), "Auge")
        quad(b, (sx * hs * 0.5 + 0.001, hy - hs * 0.2, hz2 + hs * 0.55), (sx * hs * 0.5 + 0.001, hy - hs * 0.05, hz2 + hs * 0.55),
             (sx * hs * 0.5 + 0.001, hy - hs * 0.05, hz2 + hs * 0.4), (sx * hs * 0.5 + 0.001, hy - hs * 0.2, hz2 + hs * 0.4), "Auge")
    # Flügel: flache Platten seitlich, am Rumpf angelenkt (Ruhestellung angelegt)
    span = s["span"]; wl = (span - bw) / 2
    for side, sx in (("Left", 1), ("Right", -1)):
        b.part(side + "Wing")
        x0 = sx * bw * 0.4; z0 = bz + bh * 0.75
        pts_top = [(x0, -bl * 0.3, z0), (x0 + sx * wl, -bl * 0.15, z0 + 0.004), (x0 + sx * wl * 0.9, bl * 0.25, z0 + 0.004), (x0, bl * 0.35, z0)]
        for k in range(len(pts_top)):   # dünne Platte: oben und unten
            pass
        p = pts_top
        quad(b, p[0], p[1], p[2], p[3], "Feder")
        pl = [(a, c, d - 0.012) for a, c, d in p]
        quad(b, pl[3], pl[2], pl[1], pl[0], "Feder_Hell")
        for i in range(4):   # Kanten
            a, c = p[i], p[(i + 1) % 4]; al, cl = pl[i], pl[(i + 1) % 4]
            quad(b, a, al, cl, c, "Feder")
    # Beine
    for side, sx in (("Left", 1), ("Right", -1)):
        b.part(side + "Leg")
        lx = sx * bw * 0.22
        box(b, lx, bl * 0.05, 0.012, bz + 0.01, bw * 0.08, bw * 0.08, bw * 0.08, bw * 0.08, "Schnabel")
        box(b, lx, bl * 0.05 - bw * 0.08, 0.0, 0.012, bw * 0.22, bw * 0.3, bw * 0.2, bw * 0.28, "Schnabel")
    ob, cols = b.finish(name, colors)
    i = 0
    for bone_n, vs in b.groups.items():
        vg = ob.vertex_groups.new(name=bone_n); vg.add(list(range(i, i + len(vs))), 1.0, "REPLACE"); i += len(vs)
    assert i == len(ob.data.vertices)
    arm = bpy.data.armatures.new(name + "_Rig"); rig = bpy.data.objects.new(name + "_Rig", arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.edit_bones
    def bone(n, head, tail, parent=None, connect=False):
        e = eb.new(n); e.head = Vector(head); e.tail = Vector(tail); e.roll = 0.0
        if parent: e.parent = eb[parent]; e.use_connect = connect
    zc = bz + bh * 0.5
    bone("Root", (0, 0, 0), (0, 0, bz * 0.8))
    bone("Body", (0, bl * 0.3, zc), (0, -bl * 0.3, zc), "Root")
    bone("Head", (0, hy, hz), (0, hy, hz2 + hs * 0.6), "Body")
    bone("Tail", (0, bl * 0.4, zc), (0, bl * 0.75, zc + bh * 0.1), "Body")
    for side, sx in (("Left", 1), ("Right", -1)):
        bone(side + "Wing", (sx * bw * 0.4, 0, bz + bh * 0.75), (sx * (bw * 0.4 + wl), 0, bz + bh * 0.75), "Body")
        bone(side + "Leg", (sx * bw * 0.22, bl * 0.05, bz), (sx * bw * 0.22, bl * 0.05, 0.0), "Body")
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"
    ob.parent = rig; mod = ob.modifiers.new("Skelett", "ARMATURE"); mod.object = rig
    k = groesse(name, s["stand"]); skaliere(ob, rig, k)
    rig.location = (x, 0, 0)
    return ob, rig, cols, skaliere_d(dict(s, H=hz2 + hs * 0.8), k, ("stand", "span", "legs", "H"))


# ----------------------------------------------------------------- Posen
def rotw(rig, bone, ax=0.0, ay=0.0, az=0.0):
    """Drehung um Welt-Achsen (Grad, relativ zum Elternknochen). ax>0: um +X (vorn kippt nach unten
    bei Rumpf/Hals, Beine schwingen nach hinten). ay: Rollen. az: Gieren."""
    pb = rig.pose.bones[bone]; M = pb.bone.matrix_local.to_3x3()
    q = Quaternion((1, 0, 0), math.radians(ax)) @ Quaternion((0, 1, 0), math.radians(ay)) @ Quaternion((0, 0, 1), math.radians(az))
    pb.rotation_quaternion = (M.inverted().to_quaternion() @ q @ M.to_quaternion()).normalized()


def leg(rig, pos, side, swing, knee, ankle=0.0):
    """swing>0: Bein nach vorn. knee>0: Unterschenkel nach hinten geknickt (Vorderbein) bzw. nach vorn (Hinterbein)."""
    n = side + pos
    rotw(rig, n + "UpperLeg", ax=-swing)
    rotw(rig, n + "LowerLeg", ax=knee if pos == "Front" else -knee)
    rotw(rig, n + "Foot", ax=ankle)


def pose_quad(rig, clip, t, d):
    reset_pose(rig)
    s = lambda ph: math.sin(2 * math.pi * ph)
    c = lambda ph: math.cos(2 * math.pi * ph)
    big = d["Hs"] > 0.58   # Mammut, Wollnashorn, Wisent, Auerochse, Riesenhirsch, Höhlenbär: schwerer Gang
    amp = 18 if big else 26
    has_trunk = "Trunk1" in rig.pose.bones
    if clip == "Stehen":
        rotw(rig, "Head", ax=4 * s(t), az=6 * s(t * 0.5))
        rotw(rig, "Tail", ay=0, az=25 * s(t * 2))
        rotw(rig, "Neck", ax=2 * s(t + 0.3))
        if has_trunk:
            for i in range(1, 4): rotw(rig, "Trunk%d" % i, ax=10 * s(t + i * 0.1))
        if "Left" + "Front" + "UpperLeg" in rig.pose.bones:
            rotw(rig, "LeftFrontUpperLeg", ax=0)
    elif clip in ("Laufen", "Rennen"):
        run = clip == "Rennen"
        a = amp * (1.6 if run else 1.0)
        if run:   # Galopp: Vorderbeine zusammen, Hinterbeine zusammen, versetzt
            for side, ph in (("Left", 0.0), ("Right", 0.08)):
                leg(rig, "Front", side, a * s(t + ph) - 5, max(0.0, 60 * s(t + ph + 0.25)) + 5)
                leg(rig, "Back", side, a * s(t + 0.5 + ph) + 5, max(0.0, 55 * s(t + ph + 0.75)) + 5)
            rotw(rig, "Spine", ax=-8 * s(t + 0.25)); rotw(rig, "Hips", ax=6 * s(t + 0.25))
            rotw(rig, "Neck", ax=10 * s(t + 0.5)); rotw(rig, "Head", ax=-6 * s(t + 0.5))
            set_root(rig, up=d["Hs"] * 0.06 * abs(c(t)) - d["Hs"] * 0.02)
        else:     # Schritt: diagonale Paare
            leg(rig, "Front", "Left", a * s(t), max(0.0, 35 * s(t + 0.25)))
            leg(rig, "Back", "Right", a * s(t), max(0.0, 30 * s(t + 0.25)))
            leg(rig, "Front", "Right", -a * s(t), max(0.0, -35 * s(t + 0.25)))
            leg(rig, "Back", "Left", -a * s(t), max(0.0, -30 * s(t + 0.25)))
            rotw(rig, "Head", ax=3 * s(t * 2)); rotw(rig, "Tail", az=15 * s(t))
            set_root(rig, up=d["Hs"] * 0.015 * abs(s(t)))
        if has_trunk:
            for i in range(1, 4): rotw(rig, "Trunk%d" % i, ax=15 * s(t + 0.2 * i))
    elif clip == "Fressen":
        ph = (1 - math.cos(2 * math.pi * min(t * 1.2, 1.0))) / 2
        rotw(rig, "Neck", ax=45 * ph); rotw(rig, "Head", ax=30 * ph + 4 * s(t * 3) * ph)
        if big and d["neck_len"] < 0.25:   # kurzer Hals: Vorderbeine etwas spreizen / beugen
            leg(rig, "Front", "Left", 8 * ph, 0); leg(rig, "Front", "Right", -8 * ph, 0)
        rotw(rig, "Tail", az=20 * s(t * 2))
        if has_trunk:
            rotw(rig, "Trunk1", ax=-30 * ph); rotw(rig, "Trunk2", ax=-45 * ph); rotw(rig, "Trunk3", ax=-40 * ph + 10 * s(t * 3))
    elif clip == "Liegen":
        for side in ("Left", "Right"):
            leg(rig, "Front", side, 95, 120)
            leg(rig, "Back", side, 95, 120)
        rotw(rig, "Neck", ax=10 + 2 * s(t)); rotw(rig, "Head", ax=5)
        set_root(rig, up=-(d["belly_z"]) + d["lr"] * 1.3)
        rotw(rig, "Tail", az=10 * s(t * 0.5))
        if has_trunk:
            rotw(rig, "Trunk1", ax=-25); rotw(rig, "Trunk2", ax=-25); rotw(rig, "Trunk3", ax=-20)
    elif clip == "Angriff":
        # Raubtiere: Sprung (Vorderbeine heben, nach vorn schnellen); Pflanzenfresser: Kopf senken und stoßen
        if t < 0.4: p = t / 0.4; rear = p; lunge = 0.0
        elif t < 0.65: p = (t - 0.4) / 0.25; rear = 1 - p; lunge = p
        else: p = (t - 0.65) / 0.35; rear = 0.0; lunge = 1 - p
        if d["paws"]:
            rotw(rig, "Spine", ax=-18 * rear + 8 * lunge); rotw(rig, "Hips", ax=-6 * rear)
            for side in ("Left", "Right"):
                leg(rig, "Front", side, 50 * rear - 10 * lunge, 60 * rear)
                leg(rig, "Back", side, -15 * rear + 30 * lunge, 20 * rear)
            rotw(rig, "Neck", ax=-10 * rear + 15 * lunge); rotw(rig, "Head", ax=-5 * rear + 10 * lunge)
            set_root(rig, up=d["Hs"] * 0.10 * rear + d["Hs"] * 0.15 * lunge, forward=d["L"] * 0.30 * lunge)
        else:
            rotw(rig, "Neck", ax=20 * rear + 35 * lunge); rotw(rig, "Head", ax=10 * rear + 15 * lunge)
            rotw(rig, "Spine", ax=4 * rear - 6 * lunge)
            for side in ("Left", "Right"):
                leg(rig, "Front", side, -10 * rear + 25 * lunge, 10 * rear)
                leg(rig, "Back", side, 15 * rear - 20 * lunge, 15 * rear)
            set_root(rig, up=-d["Hs"] * 0.03 * rear, forward=d["L"] * 0.25 * lunge)
        rotw(rig, "Tail", az=20 * s(t * 2), ax=-20 * rear)
        if has_trunk:
            rotw(rig, "Trunk1", ax=-60 * rear - 10 * lunge); rotw(rig, "Trunk2", ax=-40 * rear); rotw(rig, "Trunk3", ax=-20 * rear)


def pose_bird(rig, clip, t, d):
    reset_pose(rig)
    s = lambda ph: math.sin(2 * math.pi * ph)
    if clip == "Stehen":
        rotw(rig, "Head", ax=5 * s(t), az=20 * s(t * 0.5)); rotw(rig, "Tail", ax=5 * s(t + 0.3))
    elif clip == "Laufen":   # Watscheln
        rotw(rig, "Body", ay=8 * s(t)); rotw(rig, "LeftLeg", ax=-25 * s(t)); rotw(rig, "RightLeg", ax=25 * s(t))
        rotw(rig, "Head", ax=-8 * s(t * 2) + 5); rotw(rig, "Tail", az=10 * s(t))
        set_root(rig, up=d["legs"] * 0.15 * abs(s(t)))
    elif clip == "Fliegen":
        rotw(rig, "LeftWing", ay=-55 * s(t)); rotw(rig, "RightWing", ay=55 * s(t))
        rotw(rig, "LeftLeg", ax=70); rotw(rig, "RightLeg", ax=70)
        rotw(rig, "Body", ax=-10); rotw(rig, "Head", ax=12); rotw(rig, "Tail", ax=8)
        set_root(rig, up=d["H"] * 1.2 + d["H"] * 0.08 * s(t + 0.25))


def add_clips(rig, d, pose_fn, clips):
    ad = rig.animation_data_create(); acts = {}
    for clip in clips:
        act = bpy.data.actions.new(clip); ad.action = act
        if hasattr(act, "slots"): ad.action_slot = act.slots.new(id_type="OBJECT", name=rig.name)
        acts[clip] = act
        n = CLIP_LEN[clip]; step = 2 if n > 30 else 1
        for f in range(0, n + 1, step):
            pose_fn(rig, clip, (f % n) / n if clip not in ("Angriff", "Fressen") else f / n, d)
            key_all(rig, f)
        act.use_frame_range = True; act.frame_start = 0; act.frame_end = n
        for fc in action_fcurves(act):
            for kp in fc.keyframe_points: kp.interpolation = "LINEAR" if clip in ("Laufen", "Rennen", "Fliegen") else "BEZIER"
    first = acts[clips[0]]; ad.action = first
    if hasattr(first, "slots"): ad.action_slot = first.slots[0]
    bpy.context.scene.frame_set(0)


# ----------------------------------------------------------------- main
def main():
    ap = lp.default_args(argparse.ArgumentParser(), "Tiere")
    ap.add_argument("--only", default="")
    ap.add_argument("--render-only", action="store_true", help="nur Vorschaubilder, kein Export")
    a = ap.parse_args()
    if a.render_only: a.render = True
    os.makedirs(a.out, exist_ok=True)
    json.dump(SEASONS, open(os.path.join(a.out, "Tiere_Jahreszeiten.farben.json"), "w"), indent=2)
    for name, s in QUADS.items():
        if a.render_only: break
        if a.only and a.only not in name: continue
        lp.new_scene()
        ob, rig, cols, d = build_quad(name, s)
        add_clips(rig, d, pose_quad, CLIPS_Q)
        lp.export(ob, a.out, name, cols, save_blend=True, rig=rig)
        print(lp.stats(ob), "| Clips:", ", ".join(CLIPS_Q))
    for name, s in BIRDS.items():
        if a.render_only: break
        if a.only and a.only not in name: continue
        lp.new_scene()
        ob, rig, cols, d = build_bird(name, s)
        add_clips(rig, d, pose_bird, CLIPS_B)
        lp.export(ob, a.out, name, cols, save_blend=True, rig=rig)
        print(lp.stats(ob), "| Clips:", ", ".join(CLIPS_B))
    if a.render:
        lp.new_scene(); objs = []
        names = list(QUADS.keys()) + list(BIRDS.keys())
        for i, name in enumerate(names):
            if name in QUADS: ob, rig, cols, d = build_quad(name, QUADS[name])
            else: ob, rig, cols, d = build_bird(name, BIRDS[name])
            rig.rotation_euler.z = math.radians(-35); rig.location.y = (i // 7) * 2.6; objs.append(rig)
        lp.render_row(objs, a.render_dir, "Tiere_Uebersicht", 1.45, [(0.70, 0.78, 0.46)] * len(objs), None,
                      gap=1.8, samples=64, dist_scale=0.72, rows=3, row_gap=2.6, elev=1.6, xoff=0.1, placeholder=True, lens=30)
        # Posen: Rentier je Clip, Mammut je Clip
        for who in ("Rentier", "Mammut", "Wolf"):
            lp.new_scene(); objs = []
            for clip in CLIPS_Q:
                ob, rig, cols, d = build_quad(who, QUADS[who]); pose_quad(rig, clip, {"Stehen": 0.0, "Laufen": 0.25, "Rennen": 0.25, "Fressen": 0.8, "Liegen": 0.0, "Angriff": 0.4}[clip], d)
                rig.rotation_euler.z = math.radians(-50); objs.append(rig)
            lp.render_row(objs, a.render_dir, "Tiere_Posen_%s" % who, QUADS[who]["Hs"] * 1.3, [(0.70, 0.78, 0.46)] * len(objs), CLIPS_Q,
                          gap=QUADS[who]["L"] * 1.6, samples=48, dist_scale=0.85, elev=0.2, xoff=0.12, placeholder=False)
        lp.new_scene(); objs = []
        for name, s in BIRDS.items():
            for clip in CLIPS_B:
                ob, rig, cols, d = build_bird(name, s); pose_bird(rig, clip, 0.25, d); rig.rotation_euler.z = math.radians(-40); objs.append(rig)
        lp.render_row(objs, a.render_dir, "Tiere_Posen_Voegel", 0.6, [(0.70, 0.78, 0.46)] * len(objs), None,
                      gap=0.9, samples=48, dist_scale=0.8, elev=0.0, xoff=0.12, placeholder=False)


if __name__ == "__main__":
    main()
