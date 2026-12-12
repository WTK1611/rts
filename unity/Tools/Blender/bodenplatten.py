#!/usr/bin/env python3
"""Bodenplatten (Low Poly, feiner unterteilt) für Unity – erzeugt mit Blender (bpy).

Je Platte eine Kachel (1 × 1 Einheit), 12 × 12 Felder = 288 Dreiecke, damit der Boden
nicht wie eine glatte Scheibe aussieht: leichtes Relief, zufällig gekippte Diagonalen,
drei Farbtöne je Platte in Flecken, dazu kleine Aufbauten (Grasbüschel, Steine, Erdklumpen,
Kiesel, Sandrippen). Die Ränder liegen genau auf 0, damit die Platten nahtlos aneinanderpassen.

Modelle (je vier Jahreszeiten, nur Farben, gleiche Form):
  Boden_Gras     Wiese mit Grasbüscheln
  Boden_Erde     nackte Erde mit Klumpen und Steinchen
  Boden_Sand     Sand mit Rippen
  Boden_Stein    Fels mit Bruchkanten und losen Brocken
  Boden_Kies     Kiesbett aus vielen kleinen Steinen
  Boden_Wasser   Wasser mit flachen Wellen (Winter: Eis)
  Boden_Moos     Moosiger Waldboden mit Pilzen

Maßstab (siehe unity/Docs/Modelle/README.md): 1 Einheit = 1 Kachel, Mensch 0,68.

Aufruf:  Blender -b --python blender_run.py -- bodenplatten.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy, bmesh
from mathutils import Vector, Matrix
import lowpoly as lp

ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]
N = 12                                   # Felder je Seite
KINDS = ["Gras", "Erde", "Sand", "Stein", "Kies", "Wasser", "Moos"]
RELIEF = {"Gras": 0.035, "Erde": 0.03, "Sand": 0.022, "Stein": 0.07, "Kies": 0.03, "Wasser": 0.012, "Moos": 0.04}

# Drei Töne je Platte und Jahreszeit (sRGB): Dunkel, Mittel, Hell; dazu Aufbauten.
FARBEN = {
    "Gras": {
        "Fruehling": {"Dunkel": (0.40, 0.66, 0.26), "Mittel": (0.50, 0.75, 0.31), "Hell": (0.60, 0.82, 0.38), "Halm": (0.56, 0.80, 0.33), "Bluete": (0.97, 0.93, 0.80)},
        "Sommer":    {"Dunkel": (0.36, 0.56, 0.22), "Mittel": (0.46, 0.64, 0.27), "Hell": (0.55, 0.71, 0.33), "Halm": (0.52, 0.72, 0.30), "Bluete": (0.95, 0.80, 0.25)},
        "Herbst":    {"Dunkel": (0.58, 0.50, 0.22), "Mittel": (0.68, 0.60, 0.28), "Hell": (0.76, 0.68, 0.34), "Halm": (0.74, 0.62, 0.30), "Bluete": (0.70, 0.45, 0.22)},
        "Winter":    {"Dunkel": (0.86, 0.89, 0.93), "Mittel": (0.92, 0.94, 0.97), "Hell": (0.97, 0.98, 1.00), "Halm": (0.72, 0.70, 0.58), "Bluete": (0.80, 0.78, 0.66)},
    },
    "Erde": {
        "Fruehling": {"Dunkel": (0.40, 0.28, 0.17), "Mittel": (0.50, 0.36, 0.22), "Hell": (0.60, 0.45, 0.28), "Klumpen": (0.44, 0.31, 0.19), "Steinchen": (0.60, 0.58, 0.54)},
        "Sommer":    {"Dunkel": (0.46, 0.33, 0.19), "Mittel": (0.56, 0.41, 0.24), "Hell": (0.66, 0.51, 0.31), "Klumpen": (0.50, 0.36, 0.21), "Steinchen": (0.62, 0.60, 0.55)},
        "Herbst":    {"Dunkel": (0.42, 0.29, 0.16), "Mittel": (0.52, 0.37, 0.21), "Hell": (0.62, 0.46, 0.27), "Klumpen": (0.46, 0.32, 0.18), "Steinchen": (0.60, 0.57, 0.52)},
        "Winter":    {"Dunkel": (0.80, 0.82, 0.86), "Mittel": (0.90, 0.92, 0.95), "Hell": (0.96, 0.97, 0.99), "Klumpen": (0.46, 0.34, 0.22), "Steinchen": (0.62, 0.62, 0.62)},
    },
    "Sand": {
        "Fruehling": {"Dunkel": (0.78, 0.68, 0.46), "Mittel": (0.86, 0.77, 0.54), "Hell": (0.93, 0.86, 0.64)},
        "Sommer":    {"Dunkel": (0.82, 0.72, 0.48), "Mittel": (0.90, 0.81, 0.56), "Hell": (0.96, 0.90, 0.68)},
        "Herbst":    {"Dunkel": (0.76, 0.64, 0.42), "Mittel": (0.84, 0.73, 0.50), "Hell": (0.91, 0.82, 0.60)},
        "Winter":    {"Dunkel": (0.84, 0.84, 0.84), "Mittel": (0.91, 0.92, 0.94), "Hell": (0.97, 0.97, 0.99)},
    },
    "Stein": {
        "Fruehling": {"Dunkel": (0.44, 0.44, 0.46), "Mittel": (0.56, 0.56, 0.58), "Hell": (0.68, 0.68, 0.70), "Brocken": (0.52, 0.52, 0.54), "Flechte": (0.62, 0.68, 0.42)},
        "Sommer":    {"Dunkel": (0.46, 0.45, 0.46), "Mittel": (0.58, 0.57, 0.58), "Hell": (0.70, 0.69, 0.70), "Brocken": (0.54, 0.53, 0.54), "Flechte": (0.58, 0.64, 0.38)},
        "Herbst":    {"Dunkel": (0.45, 0.43, 0.44), "Mittel": (0.57, 0.55, 0.56), "Hell": (0.69, 0.67, 0.68), "Brocken": (0.53, 0.51, 0.52), "Flechte": (0.66, 0.60, 0.34)},
        "Winter":    {"Dunkel": (0.62, 0.64, 0.68), "Mittel": (0.84, 0.86, 0.90), "Hell": (0.96, 0.97, 0.99), "Brocken": (0.58, 0.58, 0.60), "Flechte": (0.90, 0.92, 0.95)},
    },
    "Kies": {
        "Fruehling": {"Dunkel": (0.56, 0.52, 0.46), "Mittel": (0.66, 0.62, 0.56), "Hell": (0.76, 0.72, 0.66), "Kiesel": (0.70, 0.68, 0.64), "Kiesel2": (0.52, 0.50, 0.48)},
        "Sommer":    {"Dunkel": (0.58, 0.54, 0.47), "Mittel": (0.68, 0.64, 0.57), "Hell": (0.78, 0.74, 0.67), "Kiesel": (0.72, 0.70, 0.65), "Kiesel2": (0.54, 0.52, 0.49)},
        "Herbst":    {"Dunkel": (0.56, 0.51, 0.44), "Mittel": (0.66, 0.61, 0.54), "Hell": (0.76, 0.71, 0.64), "Kiesel": (0.70, 0.67, 0.62), "Kiesel2": (0.52, 0.49, 0.46)},
        "Winter":    {"Dunkel": (0.80, 0.82, 0.86), "Mittel": (0.90, 0.92, 0.95), "Hell": (0.96, 0.97, 0.99), "Kiesel": (0.74, 0.74, 0.74), "Kiesel2": (0.56, 0.56, 0.58)},
    },
    "Wasser": {
        "Fruehling": {"Dunkel": (0.22, 0.46, 0.66), "Mittel": (0.30, 0.56, 0.76), "Hell": (0.42, 0.66, 0.84)},
        "Sommer":    {"Dunkel": (0.20, 0.48, 0.70), "Mittel": (0.28, 0.58, 0.80), "Hell": (0.40, 0.68, 0.88)},
        "Herbst":    {"Dunkel": (0.24, 0.42, 0.58), "Mittel": (0.32, 0.52, 0.68), "Hell": (0.44, 0.62, 0.76)},
        "Winter":    {"Dunkel": (0.72, 0.82, 0.90), "Mittel": (0.82, 0.90, 0.96), "Hell": (0.92, 0.96, 1.00)},
    },
    "Moos": {
        "Fruehling": {"Dunkel": (0.26, 0.46, 0.22), "Mittel": (0.34, 0.56, 0.27), "Hell": (0.44, 0.66, 0.33), "Pilzhut": (0.56, 0.33, 0.16), "Pilzstiel": (0.90, 0.84, 0.72)},
        "Sommer":    {"Dunkel": (0.22, 0.42, 0.20), "Mittel": (0.30, 0.52, 0.25), "Hell": (0.40, 0.62, 0.31), "Pilzhut": (0.60, 0.36, 0.18), "Pilzstiel": (0.92, 0.86, 0.75)},
        "Herbst":    {"Dunkel": (0.36, 0.40, 0.18), "Mittel": (0.46, 0.48, 0.22), "Hell": (0.58, 0.56, 0.28), "Pilzhut": (0.82, 0.21, 0.17), "Pilzstiel": (0.92, 0.88, 0.80)},
        "Winter":    {"Dunkel": (0.78, 0.82, 0.84), "Mittel": (0.88, 0.91, 0.94), "Hell": (0.95, 0.97, 0.99), "Pilzhut": (0.50, 0.32, 0.18), "Pilzstiel": (0.80, 0.78, 0.70)},
    },
}


# ----------------------------------------------------------------- Helfer
def wert_rauschen(x, y, rng_seed, oktaven=3):
    """Weiches, kachelunabhängiges Rauschen aus Sinus-Überlagerungen (deterministisch je Seed)."""
    r = random.Random(rng_seed)
    s = 0.0; amp = 1.0; freq = 1.0
    for _ in range(oktaven):
        px, py, ph = r.uniform(-9, 9), r.uniform(-9, 9), r.uniform(0, 6.28)
        s += amp * math.sin(x * freq * 6.0 + px) * math.cos(y * freq * 5.0 + py + ph)
        amp *= 0.5; freq *= 2.1
    return s / 1.75


def fuege_mesh(bm, verts, faces, mat, matrix):
    """Fügt ein Teilmesh (Punkte, Flächen als Indexlisten) transformiert in bm ein."""
    vs = [bm.verts.new(matrix @ Vector(v)) for v in verts]
    out = []
    for f in faces:
        try:
            face = bm.faces.new([vs[i] for i in f]); face.material_index = mat; out.append(face)
        except ValueError:
            pass
    return out


def kugel(r, sub=1, platt=0.6):
    """Ikosaeder-Kugel (flach gedrückt) als Punkte/Flächen."""
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=sub, radius=r)
    verts = [(v.co.x, v.co.y, v.co.z * platt) for v in tmp.verts]
    tmp.verts.ensure_lookup_table()
    faces = [[v.index for v in f.verts] for f in tmp.faces]
    tmp.free()
    return verts, faces


def halm(h, b):
    """Grashalm: zwei Dreiecke (Vorder- und Rückseite), leicht gebogen."""
    verts = [(-b, 0, 0), (b, 0, 0), (b * 0.3, 0.02, h)]
    return verts, [[0, 1, 2], [2, 1, 0]]


# ----------------------------------------------------------------- Platten
def platte(kind, season, rng_form):
    """Eine Bodenplatte als bmesh. rng_form bestimmt die Form (je Art gleich für alle Jahreszeiten)."""
    rng = random.Random(rng_form)
    farben = FARBEN[kind][season]
    mats = ["Dunkel", "Mittel", "Hell"] + [k for k in farben if k not in ("Dunkel", "Mittel", "Hell")]
    mat_names = [f"Boden_{kind}_{m}" for m in mats]
    colors = {f"Boden_{kind}_{m}": farben[m] for m in mats}
    idx = {m: i for i, m in enumerate(mats)}
    bm = bmesh.new()
    relief = RELIEF[kind]
    seed_h, seed_f = rng.randint(0, 9999), rng.randint(0, 9999)

    def hoehe(x, y):
        u, v = x / N, y / N
        rand = min(u, v, 1 - u, 1 - v)                      # 0 am Rand … 0.5 in der Mitte
        fade = min(1.0, rand * 4.0)                          # Ränder exakt 0, damit es nahtlos kachelt
        h = wert_rauschen(u, v, seed_h) * relief
        if kind == "Stein": h = (abs(h) * 1.6 - relief * 0.4)   # Bruchkanten: scharfe Grate
        if kind == "Sand":  h += math.sin((u * 2.2 + v * 0.8) * 2 * math.pi * 2.0) * 0.008   # Rippen
        if kind == "Wasser": h = math.sin(u * 2 * math.pi * 1.0 + 0.8) * math.cos(v * 2 * math.pi * 1.0) * relief
        if kind == "Wasser" and season == "Winter": h *= 0.25
        return h * fade

    grid = [[bm.verts.new((x / N - 0.5, y / N - 0.5, hoehe(x, y))) for y in range(N + 1)] for x in range(N + 1)]
    for x in range(N):
        for y in range(N):
            a, b, c, d = grid[x][y], grid[x + 1][y], grid[x + 1][y + 1], grid[x][y + 1]
            # Farbfleck: Rauschen in drei Stufen, etwas Körnung
            w = wert_rauschen((x + 0.5) / N, (y + 0.5) / N, seed_f, 2) + rng.uniform(-0.25, 0.25)
            m = 0 if w < -0.25 else (2 if w > 0.3 else 1)
            if kind == "Wasser": m = 0 if w < -0.4 else (2 if w > 0.45 else 1)
            tris = ([a, b, c], [a, c, d]) if rng.random() < 0.5 else ([a, b, d], [b, c, d])
            for t in tris:
                f = bm.faces.new(t); f.material_index = m

    # ---- Aufbauten
    def frei(rand=0.1):
        return rng.uniform(-0.5 + rand, 0.5 - rand), rng.uniform(-0.5 + rand, 0.5 - rand)

    def boden_z(px, py):
        return hoehe((px + 0.5) * N, (py + 0.5) * N)

    if kind == "Gras":
        for _ in range(7):
            px, py = frei()
            for _ in range(rng.randint(3, 5)):
                v, f = halm(rng.uniform(0.06, 0.12), rng.uniform(0.006, 0.01))
                m = Matrix.Translation((px + rng.uniform(-0.03, 0.03), py + rng.uniform(-0.03, 0.03), boden_z(px, py) - 0.005)) @ Matrix.Rotation(rng.uniform(0, 6.28), 4, "Z") @ Matrix.Rotation(rng.uniform(-0.3, 0.3), 4, "X")
                fuege_mesh(bm, v, f, idx["Halm"], m)
        for _ in range(2):
            px, py = frei()
            v, f = kugel(0.012, 0, 1.0)
            fuege_mesh(bm, v, f, idx["Bluete"], Matrix.Translation((px, py, boden_z(px, py) + 0.03)))
            v, f = halm(0.035, 0.004)
            fuege_mesh(bm, v, f, idx["Halm"], Matrix.Translation((px, py, boden_z(px, py) - 0.003)))
    elif kind == "Erde":
        for _ in range(5):
            px, py = frei(); r = rng.uniform(0.025, 0.045)
            v, f = kugel(r, 0, 0.55)
            fuege_mesh(bm, v, f, idx["Klumpen"], Matrix.Translation((px, py, boden_z(px, py) + r * 0.2)) @ Matrix.Rotation(rng.uniform(0, 6.28), 4, "Z"))
        for _ in range(3):
            px, py = frei(); r = rng.uniform(0.012, 0.02)
            v, f = kugel(r, 0, 0.7)
            fuege_mesh(bm, v, f, idx["Steinchen"], Matrix.Translation((px, py, boden_z(px, py) + r * 0.3)))
    elif kind == "Stein":
        for _ in range(3):
            px, py = frei(0.14); r = rng.uniform(0.05, 0.09)
            v, f = kugel(r, 1, 0.6)
            fuege_mesh(bm, v, f, idx["Brocken"], Matrix.Translation((px, py, boden_z(px, py) + r * 0.15)) @ Matrix.Rotation(rng.uniform(0, 6.28), 4, "Z") @ Matrix.Scale(rng.uniform(0.8, 1.3), 4, (1, 0, 0)))
        for _ in range(4):
            px, py = frei(0.08)
            v, f = kugel(rng.uniform(0.02, 0.035), 0, 0.12)
            fuege_mesh(bm, v, f, idx["Flechte"], Matrix.Translation((px, py, boden_z(px, py) + 0.004)))
    elif kind == "Kies":
        for _ in range(26):
            px, py = frei(0.04); r = rng.uniform(0.012, 0.03)
            v, f = kugel(r, 0, 0.55)
            fuege_mesh(bm, v, f, idx["Kiesel" if rng.random() < 0.65 else "Kiesel2"], Matrix.Translation((px, py, boden_z(px, py) + r * 0.25)) @ Matrix.Rotation(rng.uniform(0, 6.28), 4, "Z") @ Matrix.Scale(rng.uniform(0.8, 1.4), 4, (1, 0, 0)))
    elif kind == "Moos":
        for _ in range(4):
            px, py = frei(0.1); r = rng.uniform(0.03, 0.05)
            v, f = kugel(r, 1, 0.5)
            fuege_mesh(bm, v, f, idx["Hell"], Matrix.Translation((px, py, boden_z(px, py))))      # Mooskissen
        for _ in range(2):
            px, py = frei(0.12); h = rng.uniform(0.04, 0.07)
            v, f = kugel(0.012, 0, 1.0)                                                        # Stiel als gestreckte Kugel
            fuege_mesh(bm, v, f, idx["Pilzstiel"], Matrix.Translation((px, py, boden_z(px, py) + h * 0.45)) @ Matrix.Scale(h / 0.024, 4, (0, 0, 1)))
            v, f = kugel(rng.uniform(0.025, 0.04), 1, 0.45)
            fuege_mesh(bm, v, f, idx["Pilzhut"], Matrix.Translation((px, py, boden_z(px, py) + h)))
    # Sand und Wasser: nur Relief

    bm.normal_update()
    return bm, mat_names, colors


def main():
    a = lp.default_args(argparse.ArgumentParser(), "Boden").parse_args()
    lp.new_scene()
    random.seed(a.seed)
    alle = []
    for kind in KINDS:
        rng_form = a.seed * 100 + KINDS.index(kind)
        for k, season in enumerate(ORDER):
            bm, mat_names, colors = platte(kind, season, rng_form)
            ob = lp.finish_mesh(f"Boden_{kind}_{season}", bm, mat_names, colors)
            lp.export(ob, a.out, ob.name, colors, save_blend=(k == len(ORDER) - 1))
            alle.append((ob, colors, season))
            print(f"{ob.name}: {len(ob.data.polygons)} Flächen")
    if a.render:
        # Übersicht: eine Reihe je Jahreszeit (vorn Frühling), je Spalte eine Bodenart
        objs = []; grounds = []
        for k, season in enumerate(ORDER):
            for kind in KINDS:
                ob = next(o for o, _, s in alle if s == season and o.name == f"Boden_{kind}_{season}")
                ob.location.y = k * 1.25; ob.location.z = RELIEF[kind] + 0.004      # Senken nicht unter den Streifen
                objs.append(ob); grounds.append((0.55, 0.60, 0.40))
        lp.render_row(objs, a.render_dir, "Boden_Jahreszeiten", 0.25, grounds, gap=1.25, rows=4, row_gap=1.25, dist_scale=0.75, elev=0.6, placeholder=False, lens=60)


if __name__ == "__main__":
    main()
