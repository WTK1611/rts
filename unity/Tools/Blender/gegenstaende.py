#!/usr/bin/env python3
"""Werkzeuge, Waffen und Rohstoffe (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Kleine Modelle für Figuren-Hände, Lagerplätze und Ressourcen-Symbole. Ursprung = Griff bzw.
Auflagepunkt am Boden; Werkzeuge liegen entlang +Z (wie die Steckteile der Menschen).
Keine Jahreszeiten (ein Mesh je Gegenstand). Nur Materialfarben, keine Texturen.

Modelle: Faustkeil_01, Steinbeil_01, Klinge_01, Schaber_01, Knochennadel_01, Pfeil_01,
Schleuder_01, Reuse_01, Angel_01, Lederbeutel_01, Fellbuendel_01, Fleischstueck_01,
Fisch_Beute_01, Beerenkorb_01, Nuesse_01, Honigwabe_01, Feuerbohrer_01, Zunder_01, Feuerstein_Knolle_01, Ocker_01,
Speicherteile: Korb_Leer_01, Fuellung_Beeren_01, Fuellung_Pilze_01, Knochen_01, Kraeuterbuendel_01, Fell_Haut_01, Fleischstreifen_01

Aufruf: python3 gegenstaende.py [--render] [--only Name[,Name…]]   (genaue Namen, mit Komma getrennt)
"""
import argparse, math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import lowpoly as lp
from kleinpflanzen import Builder
from menschen import box, quad, stick

COLORS = {
    "Holz": (0.55, 0.38, 0.20), "Holz_Dunkel": (0.38, 0.26, 0.14), "Holz_Hell": (0.72, 0.56, 0.34),
    "Stein": (0.52, 0.50, 0.46), "Stein_Hell": (0.66, 0.64, 0.58), "Feuerstein": (0.24, 0.24, 0.26), "Feuerstein_Hell": (0.42, 0.42, 0.46),
    "Kreide": (0.92, 0.90, 0.84),
    "Knochen": (0.90, 0.86, 0.74), "Schnur": (0.62, 0.52, 0.34), "Leder": (0.58, 0.40, 0.24), "Leder_Dunkel": (0.42, 0.28, 0.16),
    "Fell": (0.60, 0.42, 0.24), "Fell_Hell": (0.76, 0.60, 0.40), "Fell_Dunkel": (0.44, 0.30, 0.18),
    "Fleisch": (0.78, 0.30, 0.28), "Fleisch_Hell": (0.90, 0.56, 0.50), "Fett": (0.94, 0.88, 0.78),
    "Fisch": (0.50, 0.58, 0.56), "Fisch_Hell": (0.86, 0.86, 0.78), "Flosse": (0.40, 0.46, 0.42),
    "Korb": (0.78, 0.64, 0.38), "Korb_Dunkel": (0.60, 0.46, 0.26),
    "Beere_Rot": (0.84, 0.16, 0.20), "Beere_Blau": (0.26, 0.30, 0.62), "Nuss": (0.56, 0.36, 0.18), "Nuss_Hell": (0.72, 0.52, 0.30),
    "Wachs": (0.94, 0.76, 0.28), "Honig": (0.90, 0.58, 0.14), "Zunder": (0.46, 0.40, 0.30), "Zunder_Hell": (0.70, 0.62, 0.48),
    "Glut": (0.96, 0.44, 0.10), "Ocker": (0.80, 0.44, 0.16), "Ocker_Hell": (0.90, 0.60, 0.28), "Feder": (0.86, 0.84, 0.78), "Feder_Dunkel": (0.30, 0.26, 0.22),
    "Pilz_Hut": (0.62, 0.38, 0.22), "Pilz_Stiel": (0.90, 0.86, 0.76), "Kraut": (0.40, 0.56, 0.26), "Kraut_Dunkel": (0.28, 0.40, 0.18),
    "Bluete": (0.74, 0.62, 0.88), "Fleisch_Trocken": (0.52, 0.20, 0.16),
}
MATS = list(COLORS.keys())


def rock(b, rng, cx, cy, cz, rx, ry, rz, mat, mat2=None, n=7, rings=3):
    """Unregelmäßiger Knollen-/Steinkörper aus Ringen."""
    prev = None
    for i in range(rings + 1):
        t = i / rings
        r = math.sin(t * math.pi) * 0.5 + 0.5 if 0 < i < rings else 0.0
        if i == 0 or i == rings:
            apex = b.v(cx + rng.uniform(-0.1, 0.1) * rx, cy + rng.uniform(-0.1, 0.1) * ry, cz + (t * 2 - 1) * rz)
            if prev is None: first = apex
            else: b.fan(prev, apex, mat2 if (mat2 and i == rings) else mat)
            continue
        ring = []
        for k in range(n):
            a = k / n * 2 * math.pi + rng.uniform(-0.15, 0.15)
            s = rng.uniform(0.8, 1.15)
            ring.append(b.v(cx + math.cos(a) * rx * r * s, cy + math.sin(a) * ry * r * s, cz + (t * 2 - 1) * rz))
        if prev is None: b.fan(ring, first, mat, flip=True)
        else: b.tube(prev, ring, mat)
        prev = ring


def flake(b, p0, p1, p2, p3, thick, mat, mat2):
    """Flache Klinge: zwei Flächen plus Kanten (p0..p3 im Uhrzeigersinn, Dicke entlang y)."""
    top = [b.v(x, y + thick / 2, z) for x, y, z in (p0, p1, p2, p3)]
    bot = [b.v(x, y - thick / 2, z) for x, y, z in (p0, p1, p2, p3)]
    b.face(tuple(top), mat); b.face(tuple(reversed(bot)), mat2)
    for i in range(4):
        b.face((bot[i], bot[(i + 1) % 4], top[(i + 1) % 4], top[i]), mat2 if i % 2 else mat)


def build(name, rng):
    b = Builder(MATS, "")
    if name == "Faustkeil_01":        # Mandelform, Spitze oben, 0,16 hoch
        flake(b, (-0.05, 0, 0.0), (-0.035, 0, 0.11), (0.0, 0, 0.16), (0.035, 0, 0.11), 0.035, "Feuerstein", "Feuerstein_Hell")
        flake(b, (0.035, 0, 0.11), (0.05, 0, 0.0), (0.0, 0, -0.02), (-0.05, 0, 0.0), 0.035, "Feuerstein_Hell", "Feuerstein")
    elif name == "Steinbeil_01":      # geschliffenes Beil mit Schaft, Griff am Ursprung
        stick(b, 0.014, -0.02, 0.36, "Holz"); stick(b, 0.02, 0.28, 0.34, "Schnur", 8)
        box(b, 0, 0.0, 0.27, 0.36, 0.05, 0.03, 0.08, 0.025, "Stein", yoff1=0.0)
        box(b, 0.0, 0.0, 0.27, 0.36, 0.05, 0.03, 0.14, 0.015, "Stein_Hell", yoff1=0.0)
    elif name == "Klinge_01":         # Feuersteinklinge mit Ledergriff
        stick(b, 0.012, 0.0, 0.07, "Leder", 6); flake(b, (-0.012, 0, 0.07), (-0.014, 0, 0.17), (0.0, 0, 0.21), (0.014, 0, 0.17), 0.012, "Feuerstein", "Feuerstein_Hell")
        flake(b, (0.014, 0, 0.17), (0.012, 0, 0.07), (0.0, 0, 0.065), (-0.012, 0, 0.07), 0.012, "Feuerstein_Hell", "Feuerstein")
    elif name == "Schaber_01":        # breiter Abschlag
        flake(b, (-0.04, 0, 0.0), (-0.045, 0, 0.05), (0.0, 0, 0.075), (0.045, 0, 0.05), 0.012, "Feuerstein_Hell", "Feuerstein")
        flake(b, (0.045, 0, 0.05), (0.04, 0, 0.0), (0.0, 0, -0.01), (-0.04, 0, 0.0), 0.012, "Feuerstein", "Feuerstein_Hell")
    elif name == "Knochennadel_01":   # Nadel mit Öhr und Faden
        stick(b, 0.004, 0.0, 0.09, "Knochen", 5, r1=0.0015); box(b, 0, 0, 0.0, 0.012, 0.008, 0.004, 0.006, 0.004, "Knochen")
        box(b, 0.0, 0.0, 0.003, 0.009, 0.003, 0.006, 0.003, 0.006, "Schnur")
        quad(b, (0.0, 0.0, 0.006), (0.0, 0.0, 0.004), (-0.06, 0.02, -0.01), (-0.06, 0.02, -0.006), "Schnur")
        quad(b, (-0.06, 0.02, -0.006), (-0.06, 0.02, -0.01), (0.0, 0.0, 0.004), (0.0, 0.0, 0.006), "Schnur")
    elif name == "Pfeil_01":          # Schaft mit Steinspitze und Federn, Nocke am Ursprung
        stick(b, 0.004, 0.0, 0.46, "Holz_Hell", 5)
        t = b.ring(3, 0.012, 0.45); b.fan(t, b.v(0, 0, 0.50), "Feuerstein"); b.fan(t, b.v(0, 0, 0.44), "Feuerstein", flip=True)
        for k in range(3):
            a = k * 2.094
            c, s = math.cos(a), math.sin(a)
            quad(b, (0.004 * c, 0.004 * s, 0.02), (0.004 * c, 0.004 * s, 0.09), (0.02 * c, 0.02 * s, 0.075), (0.016 * c, 0.016 * s, 0.025), "Feder" if k else "Feder_Dunkel")
            quad(b, (0.016 * c, 0.016 * s, 0.025), (0.02 * c, 0.02 * s, 0.075), (0.004 * c, 0.004 * s, 0.09), (0.004 * c, 0.004 * s, 0.02), "Feder" if k else "Feder_Dunkel")
    elif name == "Schleuder_01":      # Ledertasche mit zwei Schnüren, Griff am Ursprung
        for sx in (-1, 1):
            quad(b, (sx * 0.004, 0.0, 0.0), (sx * 0.004, 0.0, 0.006), (sx * 0.03, 0.0, 0.28), (sx * 0.024, 0.0, 0.28), "Schnur")
            quad(b, (sx * 0.024, 0.0, 0.28), (sx * 0.03, 0.0, 0.28), (sx * 0.004, 0.0, 0.006), (sx * 0.004, 0.0, 0.0), "Schnur")
        box(b, 0, 0, 0.27, 0.29, 0.07, 0.03, 0.06, 0.02, "Leder")
        stick(b, 0.014, 0.29, 0.31, "Stein", 7, r1=0.008)
    elif name == "Reuse_01":          # Weidenreuse, liegt am Boden entlang +X
        rings = [b.ring(7, r, 0.0) for r in (0.03, 0.09, 0.11, 0.09, 0.05)]
        # entlang X legen: y->z-Tausch nach dem Bau; einfacher: Ringe in z stapeln und das Objekt kippen
        zs = (0.0, 0.14, 0.30, 0.44, 0.52)
        rings = [b.ring(7, r, z, 0.0, 0.0) for r, z in zip((0.03, 0.09, 0.11, 0.09, 0.05), zs)]
        for a, t in zip(rings, rings[1:]): b.tube(a, t, "Korb")
        b.fan(rings[0], b.v(0, 0, -0.02), "Korb_Dunkel", flip=True)
        inner = b.ring(7, 0.03, 0.40); b.tube(rings[-1], inner, "Korb_Dunkel")
        for k in range(7):   # Längsruten
            a = k / 7 * 2 * math.pi
            stick(b, 0.006, 0.0, 0.52, "Korb_Dunkel", 4, math.cos(a) * 0.095, math.sin(a) * 0.095)
    elif name == "Angel_01":          # Rute mit Schnur und Knochenhaken, Griff am Ursprung
        stick(b, 0.010, -0.15, 0.75, "Holz", 6, r1=0.004)
        quad(b, (0.0, 0.0, 0.75), (0.002, 0.0, 0.75), (0.04, 0.0, 0.10), (0.038, 0.0, 0.10), "Schnur")
        quad(b, (0.038, 0.0, 0.10), (0.04, 0.0, 0.10), (0.002, 0.0, 0.75), (0.0, 0.0, 0.75), "Schnur")
        quad(b, (0.039, 0.0, 0.10), (0.039, 0.0, 0.06), (0.05, 0.0, 0.065), (0.052, 0.0, 0.08), "Knochen")
        quad(b, (0.052, 0.0, 0.08), (0.05, 0.0, 0.065), (0.039, 0.0, 0.06), (0.039, 0.0, 0.10), "Knochen")
    elif name == "Lederbeutel_01":    # Beutel mit Schnürung, steht am Boden
        a = b.ring(8, 0.05, 0.0); m = b.ring(8, 0.075, 0.07); t = b.ring(8, 0.045, 0.13); k = b.ring(8, 0.03, 0.15)
        b.fan(a, b.v(0, 0, 0.0), "Leder_Dunkel", flip=True); b.tube(a, m, "Leder"); b.tube(m, t, "Leder"); b.tube(t, k, "Leder_Dunkel")
        b.fan(k, b.v(0, 0, 0.17), "Leder_Dunkel")
        s1 = b.ring(8, 0.048, 0.125); s2 = b.ring(8, 0.048, 0.135); b.tube(s1, s2, "Schnur")
    elif name == "Fellbuendel_01":    # zusammengerollte Felle, liegt am Boden
        for i, (cx, cz, r) in enumerate(((0.0, 0.07, 0.07), (0.0, 0.17, 0.06))):
            a = b.ring(8, r, cz - r * 0.9, cx); t = b.ring(8, r, cz + r * 0.9, cx)
            rot = [b.v(v.co.x, v.co.y, v.co.z) for v in a]
            # Rolle liegend: Achse entlang y -> Ringe in y versetzt
            ra = [b.v(cx + math.cos(k / 8 * 6.283) * r, -0.12, cz + math.sin(k / 8 * 6.283) * r) for k in range(8)]
            rb = [b.v(cx + math.cos(k / 8 * 6.283) * r, 0.12, cz + math.sin(k / 8 * 6.283) * r) for k in range(8)]
            b.tube(ra, rb, "Fell" if i == 0 else "Fell_Hell")
            b.fan(ra, b.v(cx, -0.125, cz), "Fell_Dunkel", flip=True); b.fan(rb, b.v(cx, 0.125, cz), "Fell_Dunkel")
        box(b, 0, 0, 0.0, 0.24, 0.17, 0.016, 0.15, 0.016, "Schnur")
    elif name == "Fleischstueck_01":  # Keule mit Knochen
        rock(b, rng, 0.0, 0.0, 0.06, 0.09, 0.06, 0.06, "Fleisch", "Fleisch_Hell", n=8)
        stick(b, 0.012, 0.0, 0.16, "Knochen", 5, 0.08, 0.0); stick(b, 0.02, 0.15, 0.18, "Knochen", 6, 0.08, 0.0)
        box(b, -0.03, 0.0, 0.10, 0.125, 0.06, 0.04, 0.05, 0.03, "Fett")
    elif name == "Fisch_Beute_01":    # erlegter Fisch, liegt auf der Seite
        rings = [b.ring(6, r, 0.0) for r in (0.0,)]
        pts = [(0.0, 0.0), (0.06, 0.03), (0.16, 0.045), (0.28, 0.03), (0.34, 0.012)]
        prev = None
        for x, r in pts:
            ring = [b.v(x, math.cos(k / 6 * 6.283) * r * 0.6, 0.03 + math.sin(k / 6 * 6.283) * r) for k in range(6)]
            if prev is None: b.fan(ring, b.v(-0.02, 0.0, 0.03), "Fisch", flip=True)
            else: b.tube(prev, ring, "Fisch" if x < 0.3 else "Fisch_Hell")
            prev = ring
        quad(b, (0.34, 0.0, 0.03), (0.40, 0.0, 0.07), (0.40, 0.0, -0.0), (0.34, 0.0, 0.03), "Flosse")
        quad(b, (0.34, 0.0, 0.03), (0.40, 0.0, 0.0), (0.40, 0.0, 0.07), (0.34, 0.0, 0.03), "Flosse")
        quad(b, (0.12, 0.0, 0.07), (0.18, 0.0, 0.10), (0.22, 0.0, 0.07), (0.12, 0.0, 0.07), "Flosse")
        quad(b, (0.12, 0.0, 0.07), (0.22, 0.0, 0.07), (0.18, 0.0, 0.10), (0.12, 0.0, 0.07), "Flosse")
    elif name == "Beerenkorb_01":     # Korb am Boden voller Beeren
        a = b.ring(8, 0.07, 0.0); m = b.ring(8, 0.11, 0.10); t = b.ring(8, 0.105, 0.14)
        b.fan(a, b.v(0, 0, 0.0), "Korb_Dunkel", flip=True); b.tube(a, m, "Korb"); b.tube(m, t, "Korb_Dunkel")
        inner = b.ring(8, 0.09, 0.12); b.tube(t, inner, "Korb_Dunkel"); b.fan(inner, b.v(0, 0, 0.11), "Korb", flip=True)
        for k in range(14):
            a2 = rng.uniform(0, 6.283); r = rng.uniform(0, 0.07)
            stick(b, 0.014, 0.11, 0.14, "Beere_Rot" if k % 3 else "Beere_Blau", 5, math.cos(a2) * r, math.sin(a2) * r)
        quad(b, (-0.10, 0.0, 0.13), (-0.085, 0.0, 0.13), (-0.01, 0.0, 0.26), (-0.03, 0.0, 0.26), "Korb_Dunkel")
        quad(b, (0.085, 0.0, 0.13), (0.10, 0.0, 0.13), (0.03, 0.0, 0.26), (0.01, 0.0, 0.26), "Korb_Dunkel")
        box(b, 0, 0, 0.255, 0.265, 0.03, 0.012, 0.03, 0.012, "Korb_Dunkel")
    elif name == "Korb_Leer_01":      # Vorratskorb: Form des Beerenkorbs, aber leer und tief (die Füllung kommt als eigenes Modell)
        a = b.ring(8, 0.07, 0.0); m = b.ring(8, 0.11, 0.10); t = b.ring(8, 0.105, 0.14)
        b.fan(a, b.v(0, 0, 0.0), "Korb_Dunkel", flip=True); b.tube(a, m, "Korb"); b.tube(m, t, "Korb_Dunkel")
        inner = b.ring(8, 0.092, 0.13); deep = b.ring(8, 0.062, 0.015)
        b.tube(t, inner, "Korb_Dunkel"); b.tube(inner, deep, "Korb_Dunkel"); b.fan(deep, b.v(0, 0, 0.012), "Korb_Dunkel", flip=True)
        for k in range(8):   # Flechtstreifen außen
            a2 = k * 6.283 / 8 + 0.2
            quad(b, (math.cos(a2) * 0.111, math.sin(a2) * 0.111, 0.095), (math.cos(a2 + 0.25) * 0.111, math.sin(a2 + 0.25) * 0.111, 0.095),
                 (math.cos(a2 + 0.25) * 0.08, math.sin(a2 + 0.25) * 0.08, 0.025), (math.cos(a2) * 0.08, math.sin(a2) * 0.08, 0.025), "Korb")
        quad(b, (-0.10, 0.0, 0.13), (-0.085, 0.0, 0.13), (-0.01, 0.0, 0.26), (-0.03, 0.0, 0.26), "Korb_Dunkel")
        quad(b, (0.085, 0.0, 0.13), (0.10, 0.0, 0.13), (0.03, 0.0, 0.26), (0.01, 0.0, 0.26), "Korb_Dunkel")
        box(b, 0, 0, 0.255, 0.265, 0.03, 0.012, 0.03, 0.012, "Korb_Dunkel")
    elif name in ("Fuellung_Beeren_01", "Fuellung_Pilze_01"):   # Haufen in Korbbreite (Ø 0,19), Ursprung unten; Unity hebt ihn mit dem Füllstand
        beeren = name == "Fuellung_Beeren_01"
        ring = b.ring(8, 0.095, 0.0); top = b.ring(8, 0.06, 0.022)
        b.fan(ring, b.v(0, 0, 0.0), "Korb_Dunkel", flip=True); b.tube(ring, top, "Beere_Rot" if beeren else "Pilz_Stiel")
        b.fan(top, b.v(0, 0, 0.03), "Beere_Rot" if beeren else "Pilz_Stiel")
        if beeren:
            for k in range(18):
                a2 = rng.uniform(0, 6.283); r = rng.uniform(0, 0.08); z = 0.022 * (1 - r / 0.095)
                stick(b, 0.014, z, z + 0.026, "Beere_Rot" if k % 3 else "Beere_Blau", 5, math.cos(a2) * r, math.sin(a2) * r)
        else:
            for k in range(7):
                a2 = k * 0.9 + rng.uniform(-0.2, 0.2); r = 0.0 if k == 0 else rng.uniform(0.035, 0.07); z = 0.022 * (1 - r / 0.095)
                cx, cy = math.cos(a2) * r, math.sin(a2) * r
                stick(b, 0.008, z, z + 0.025, "Pilz_Stiel", 5, cx, cy)
                hut = b.ring(6, 0.026, z + 0.022, cx, cy); b.fan(hut, b.v(cx, cy, z + 0.048), "Pilz_Hut"); b.fan(hut, b.v(cx, cy, z + 0.02), "Pilz_Stiel", flip=True)
    elif name == "Knochen_01":        # Röhrenknochen, liegt entlang x, 0,3 lang, Gelenkknollen an beiden Enden
        n = 6; r = 0.017
        a = [b.v(-0.11, math.cos(k / n * 6.283) * r, 0.03 + math.sin(k / n * 6.283) * r) for k in range(n)]
        m = [b.v(0.0, math.cos(k / n * 6.283) * r * 0.85, 0.03 + math.sin(k / n * 6.283) * r * 0.85) for k in range(n)]
        t = [b.v(0.11, math.cos(k / n * 6.283) * r, 0.03 + math.sin(k / n * 6.283) * r) for k in range(n)]
        b.tube(a, m, "Knochen"); b.tube(m, t, "Knochen")
        for x in (-0.13, 0.13):
            rock(b, rng, x, 0.012, 0.032, 0.03, 0.026, 0.026, "Knochen", "Kreide", n=6)
            rock(b, rng, x, -0.014, 0.03, 0.026, 0.022, 0.024, "Kreide", "Knochen", n=6)
    elif name == "Kraeuterbuendel_01":   # hängender Strauß, Ursprung oben an der Schnur, reicht 0,3 nach unten
        stick(b, 0.004, -0.05, 0.0, "Schnur", 4)
        stick(b, 0.016, -0.075, -0.05, "Schnur", 6)
        s0 = b.ring(6, 0.013, -0.075); s1 = b.ring(6, 0.022, -0.15); b.tube(s0, s1, "Kraut_Dunkel")
        l0 = b.ring(8, 0.03, -0.15, wave=0.7); l1 = b.ring(8, 0.075, -0.25, wave=0.6)
        b.tube(s1, l0, "Kraut_Dunkel"); b.tube(l0, l1, "Kraut"); b.fan(l1, b.v(0, 0, -0.3), "Kraut_Dunkel")
        for k in range(7):
            a2 = k * 0.9; c, s = math.cos(a2), math.sin(a2)
            b.face((b.v(c * 0.03, s * 0.03, -0.16), b.v(c * 0.085 - s * 0.02, s * 0.085 + c * 0.02, -0.22),
                    b.v(c * 0.09, s * 0.09, -0.29), b.v(c * 0.085 + s * 0.02, s * 0.085 - c * 0.02, -0.22)), "Kraut" if k % 2 else "Kraut_Dunkel", two_sided=True)
        for k in range(5):
            a2 = k * 1.3 + 0.4
            rock(b, rng, math.cos(a2) * 0.06, math.sin(a2) * 0.06, -0.27, 0.012, 0.012, 0.01, "Bluete", n=5, rings=2)
    elif name == "Fell_Haut_01":      # ausgebreitetes Fell in der x-y-Ebene, Ursprung Mitte der Oberkante; 0,34 breit, 0,42 lang (nach −y)
        pts = [(-0.17, 0.0), (-0.12, -0.02), (-0.2, -0.08), (-0.14, -0.13), (-0.15, -0.3), (-0.21, -0.36), (-0.12, -0.38),
               (-0.04, -0.42), (0.04, -0.42), (0.12, -0.38), (0.21, -0.36), (0.15, -0.3), (0.14, -0.13), (0.2, -0.08), (0.12, -0.02), (0.17, 0.0)]
        top = [b.v(x, y, 0.008) for x, y in pts]; bot = [b.v(x, y, 0.0) for x, y in pts]
        c_top = b.v(0.0, -0.2, 0.012); c_bot = b.v(0.0, -0.2, -0.004)
        n = len(pts)
        for i in range(n):
            j = (i + 1) % n
            b.face((top[i], top[j], c_top), "Fell" if i % 3 else "Fell_Hell")
            b.face((bot[j], bot[i], c_bot), "Leder")
            b.face((bot[i], bot[j], top[j], top[i]), "Fell_Dunkel")
    elif name == "Fleischstreifen_01":   # Trockenfleisch, hängt am Ursprung (oben), 0,3 lang, flach
        b.face((b.v(-0.03, 0.0, 0.0), b.v(0.03, 0.0, 0.0), b.v(0.022, 0.006, -0.3), b.v(-0.018, 0.006, -0.3)), "Fleisch_Trocken", two_sided=True)
        b.face((b.v(0.035, -0.004, -0.02), b.v(0.07, -0.004, -0.02), b.v(0.062, 0.002, -0.26), b.v(0.034, 0.002, -0.24)), "Fleisch", two_sided=True)
        b.face((b.v(-0.07, -0.004, -0.02), b.v(-0.035, -0.004, -0.02), b.v(-0.034, 0.002, -0.22), b.v(-0.06, 0.002, -0.24)), "Fleisch_Trocken", two_sided=True)
        stick(b, 0.004, -0.02, 0.0, "Schnur", 4)
    elif name == "Nuesse_01":         # Haselnüsse mit Blättern, Häufchen
        for k in range(7):
            a2 = k * 0.9; r = 0.0 if k == 0 else 0.03 + 0.012 * (k % 2)
            cx, cy = math.cos(a2) * r, math.sin(a2) * r
            stick(b, 0.016, 0.0, 0.02, "Nuss", 6, cx, cy, r1=0.012); t = b.ring(6, 0.012, 0.02, cx, cy); b.fan(t, b.v(cx, cy, 0.03), "Nuss_Hell")
        for k in range(3):
            a2 = k * 2.1 + 0.5
            quad(b, (math.cos(a2) * 0.04, math.sin(a2) * 0.04, 0.002), (math.cos(a2 + 0.5) * 0.09, math.sin(a2 + 0.5) * 0.09, 0.004),
                 (math.cos(a2) * 0.11, math.sin(a2) * 0.11, 0.006), (math.cos(a2 - 0.5) * 0.09, math.sin(a2 - 0.5) * 0.09, 0.004), "Korb_Dunkel")
    elif name == "Honigwabe_01":      # Wabenstück, tropfender Honig
        for i in range(3):
            for j in range(3):
                cx = (i - 1) * 0.052 + (j % 2) * 0.026; cy = (j - 1) * 0.045
                a = b.ring(6, 0.028, 0.0, cx, cy, rot=0.5); t = b.ring(6, 0.028, 0.03, cx, cy, rot=0.5)
                b.tube(a, t, "Wachs"); inner = b.ring(6, 0.02, 0.03, cx, cy, rot=0.5); b.tube(t, inner, "Wachs"); b.fan(inner, b.v(cx, cy, 0.022), "Honig", flip=True)
                b.fan(a, b.v(cx, cy, 0.0), "Wachs", flip=True)
        stick(b, 0.012, 0.0, 0.03, "Honig", 5, 0.08, -0.03, r1=0.004)
    elif name == "Feuerbohrer_01":    # Brett mit Bohrstab und Bogen, Glut
        box(b, 0, 0, 0.0, 0.02, 0.24, 0.06, 0.24, 0.06, "Holz_Hell")
        stick(b, 0.008, 0.02, 0.30, "Holz_Dunkel", 6, 0.03, 0.0)
        stick(b, 0.01, 0.0, 0.025, "Glut", 6, 0.03, 0.0, r1=0.02)
        box(b, 0.03, 0.0, 0.30, 0.33, 0.04, 0.04, 0.035, 0.035, "Stein")
        pts = [(-0.14, 0.14), (-0.06, 0.20), (0.06, 0.22), (0.16, 0.18), (0.22, 0.12)]
        rings = [b.ring(5, 0.006, z, x, 0.0) for x, z in pts]
        for a, t in zip(rings, rings[1:]): b.tube(a, t, "Holz")
        quad(b, (-0.14, 0.0, 0.14), (-0.14, 0.001, 0.14), (0.22, 0.001, 0.12), (0.22, 0.0, 0.12), "Schnur")
        quad(b, (0.22, 0.0, 0.12), (0.22, 0.001, 0.12), (-0.14, 0.001, 0.14), (-0.14, 0.0, 0.14), "Schnur")
    elif name == "Zunder_01":         # Zunderschwamm-Stück mit Fasern und Funken
        rock(b, rng, 0.0, 0.0, 0.03, 0.07, 0.05, 0.03, "Zunder", "Zunder_Hell", n=7)
        for k in range(5):
            a2 = k * 1.26; quad(b, (math.cos(a2) * 0.02, math.sin(a2) * 0.02, 0.04), (math.cos(a2) * 0.06, math.sin(a2) * 0.06, 0.07),
                                (math.cos(a2 + 0.3) * 0.07, math.sin(a2 + 0.3) * 0.07, 0.06), (math.cos(a2 + 0.3) * 0.02, math.sin(a2 + 0.3) * 0.02, 0.04), "Zunder_Hell")
        stick(b, 0.008, 0.055, 0.075, "Glut", 5, 0.0, 0.0, r1=0.003)
    elif name == "Ocker_01":          # Farbpigment: Ockerbrocken mit Reibstein
        rock(b, rng, -0.03, 0.0, 0.03, 0.05, 0.04, 0.03, "Ocker", "Ocker_Hell", n=7)
        rock(b, rng, 0.05, 0.02, 0.02, 0.03, 0.025, 0.02, "Ocker_Hell", "Ocker", n=6)
        box(b, 0.02, -0.06, 0.0, 0.02, 0.10, 0.06, 0.09, 0.05, "Stein_Hell")
    elif name == "Feuerstein_Knolle_01":   # Rohstoff: Knolle mit Kreiderinde, aufgeschlagen
        rock(b, rng, 0.0, 0.0, 0.06, 0.09, 0.075, 0.06, "Kreide", "Feuerstein", n=8)
        flake(b, (0.04, -0.06, 0.02), (0.06, -0.06, 0.07), (0.1, -0.05, 0.05), (0.09, -0.06, 0.0), 0.01, "Feuerstein_Hell", "Feuerstein")
    ob, cols = b.finish(name, COLORS)
    return ob, cols


ITEMS = ["Faustkeil_01", "Steinbeil_01", "Klinge_01", "Schaber_01", "Knochennadel_01", "Pfeil_01", "Schleuder_01",
         "Reuse_01", "Angel_01", "Lederbeutel_01", "Fellbuendel_01", "Fleischstueck_01", "Fisch_Beute_01",
         "Beerenkorb_01", "Nuesse_01", "Honigwabe_01", "Feuerbohrer_01", "Zunder_01", "Feuerstein_Knolle_01", "Ocker_01",
         "Korb_Leer_01", "Fuellung_Beeren_01", "Fuellung_Pilze_01", "Knochen_01", "Kraeuterbuendel_01", "Fell_Haut_01", "Fleischstreifen_01"]
# Werkzeuge, die am Ursprung gegriffen werden und daher in der Vorschau angehoben werden
HANDHELD = {"Steinbeil_01": 0.05, "Klinge_01": 0.0, "Pfeil_01": 0.0, "Schleuder_01": 0.0, "Angel_01": 0.15, "Knochennadel_01": 0.02}


def main():
    ap = lp.default_args(argparse.ArgumentParser(), "Gegenstaende")
    ap.add_argument("--only", default="")
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    for name in ITEMS:
        if a.only and name not in a.only.split(","): continue
        lp.new_scene(); rng = random.Random(hash(name) % 1000)
        ob, cols = build(name, rng)
        lp.export(ob, a.out, name, cols, save_blend=False); print(lp.stats(ob))
    if a.render:
        lp.new_scene(); objs = []
        for i, name in enumerate(ITEMS):
            rng = random.Random(hash(name) % 1000); ob, _ = build(name, rng)
            ob.location.z = HANDHELD.get(name, 0.0); ob.location.y = (i // 10) * 0.8
            if name in ("Reuse_01",): ob.rotation_euler.y = math.radians(90); ob.location.z = 0.11
            if name in ("Angel_01", "Pfeil_01", "Steinbeil_01", "Klinge_01", "Schleuder_01", "Knochennadel_01"):
                ob.rotation_euler.x = math.radians(-20)
            objs.append(ob)
        lp.render_row(objs, a.render_dir, "Gegenstaende", 0.5, [(0.70, 0.78, 0.46)] * len(objs), ITEMS,
                      gap=0.42, samples=48, dist_scale=0.55, rows=2, row_gap=0.8, elev=0.3, xoff=0.1, placeholder=True, lens=35)


if __name__ == "__main__":
    main()
