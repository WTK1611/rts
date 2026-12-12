#!/usr/bin/env python3
"""Steine, Felsen, Feuerstein und Vulkan (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Modelle (vier Jahreszeiten, nur Farben; Geometrie in allen Jahreszeiten identisch):
  Kiesel_01        Gruppe kleiner Kiesel, Ø 0,5
  Stein_01/02/03   Feldsteine in drei Größen (Ø 0,35 / 0,55 / 0,85), der große mit Begleitsteinen
  Feuerstein_01    Kreidefelsen mit dunklen Feuersteinknollen und Abschlägen (Rohstoff-Abbaustelle)
  Fels_01/02       Felsblöcke mit Moos, Ø 1,3 / 1,8
  Felsplateau_01   Felskante / Plateau, 2,2 breit, 0,7 hoch
  Vulkan_01        Vulkankegel mit Krater, Lavasee und Lavaströmen, Ø 5,6, 3,2 hoch

Oberseiten tragen das Material "Decke": Moos (Frühling frisch, Sommer grün, Herbst olive),
im Winter Schnee. Der Vulkan trägt oben "Asche", die im Winter zu Schnee wird; Lava bleibt.
Nur Farben, keine Texturen: Stein in drei Grautönen (oben hell, Seiten mittel, unten dunkel),
Flächen nach Normale gefärbt, dazu zufällige Flecken.

Maßstab (siehe unity/Docs/Modelle/README.md): 1 Einheit = 1 Kachel, Mensch 0,68.
Voxel-Vorbild: Stein Ø bis 0,75, Vulkan Ø 5,75 und 3,25 hoch. Ursprung am Boden.

Aufruf:  python3 steine.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy, bmesh
from mathutils import Vector, Matrix
import lowpoly as lp
from kleinpflanzen import Builder

GREY = {"Stein": (0.60, 0.58, 0.55), "Stein_Hell": (0.72, 0.70, 0.66), "Stein_Dunkel": (0.45, 0.43, 0.41)}
GREY_W = {"Stein": (0.58, 0.59, 0.60), "Stein_Hell": (0.70, 0.71, 0.72), "Stein_Dunkel": (0.43, 0.44, 0.46)}
REST = {
    "Kreide": (0.86, 0.84, 0.76), "Kreide_Hell": (0.93, 0.91, 0.84), "Kreide_Dunkel": (0.70, 0.68, 0.60),
    "Feuerstein": (0.17, 0.16, 0.16), "Feuerstein_Hell": (0.32, 0.30, 0.29),
    "Vulkan_Fels": (0.27, 0.23, 0.22), "Vulkan_Fels_Dunkel": (0.19, 0.16, 0.15),
    "Lava": (1.00, 0.42, 0.10), "Lava_Hell": (1.00, 0.69, 0.23),
}
SEASONS = {
    "Fruehling": {**GREY, **REST, "Decke": (0.50, 0.74, 0.26), "Asche": (0.44, 0.41, 0.39)},
    "Sommer":    {**GREY, **REST, "Decke": (0.42, 0.62, 0.24), "Asche": (0.42, 0.39, 0.37)},
    "Herbst":    {**GREY, **REST, "Decke": (0.60, 0.58, 0.26), "Asche": (0.42, 0.39, 0.37)},
    "Winter":    {**GREY_W, **REST, "Decke": (0.93, 0.96, 0.98), "Asche": (0.90, 0.92, 0.94)},
}
MATS = list(SEASONS["Sommer"].keys())
ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]
GROUND_S = {"Fruehling": (0.62, 0.78, 0.40), "Sommer": (0.70, 0.78, 0.46), "Herbst": (0.72, 0.64, 0.32), "Winter": (0.93, 0.95, 0.97)}


# ----------------------------------------------------------------- Felsen aus Ikosaedern
def rock(b, rng, cx, cy, rx, ry, rz, pal=("Stein_Hell", "Stein", "Stein_Dunkel"), top="Decke",
         top_share=0.35, subdiv=2, jag=0.22, bury=0.3, angular=0.3):
    """Ein Stein: Ikosphäre, radial gezackt, anisotrop skaliert, zufällig gedreht, unten abgeschnitten
    (bury = Anteil der Höhe, der im Boden steckt). Flächen nach Normale: oben hell/Decke, Seiten, unten dunkel."""
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=subdiv, radius=1.0)
    rot = Matrix.Rotation(rng.uniform(0, 2 * math.pi), 4, "Z") @ Matrix.Rotation(rng.uniform(-0.4, 0.4), 4, "X") \
        @ Matrix.Rotation(rng.uniform(-0.4, 0.4), 4, "Y")
    for v in tmp.verts:
        k = 1.0 + rng.uniform(-jag, jag)
        if rng.random() < angular: k *= rng.uniform(1.05, 1.25)       # einzelne Kanten herausziehen
        v.co = rot @ Vector((v.co.x * rx * k, v.co.y * ry * k, v.co.z * rz * k))
    zmin = min(v.co.z for v in tmp.verts); zmax = max(v.co.z for v in tmp.verts)
    cut = zmin + (zmax - zmin) * bury
    for v in tmp.verts:
        v.co.z = max(v.co.z, cut) - cut
        v.co.x += cx; v.co.y += cy
    tmp.normal_update()
    tmp.verts.ensure_lookup_table()
    b.last_rock = (cx, cy, -cut, rx, ry, rz, rot)      # Mittelpunkt und Halbachsen des Ellipsoids (Welt)
    vm = {v.index: b.v(*v.co) for v in tmp.verts}
    for f in tmp.faces:
        nz = f.normal.z
        if all(abs(v.co.z) < 1e-6 for v in f.verts): mat = pal[2]            # Bodenfläche
        elif nz > 0.6 and top and rng.random() < top_share: mat = top
        elif nz > 0.45: mat = pal[0]
        elif nz < -0.25: mat = pal[2]
        else: mat = pal[1] if rng.random() > 0.18 else (pal[0] if rng.random() < 0.5 else pal[2])
        b.face([vm[v.index] for v in f.verts], mat)
    tmp.free()
    return zmax - cut


def kiesel(b, rng):
    for k in range(11):
        a = k * 2 * math.pi / 11 + rng.uniform(-0.3, 0.3); d = rng.uniform(0.0, 0.22) if k else 0.0
        r = rng.uniform(0.035, 0.07)
        pal = rng.choice((("Stein_Hell", "Stein", "Stein_Dunkel"), ("Stein", "Stein_Dunkel", "Stein_Dunkel"), ("Stein_Hell", "Stein_Hell", "Stein")))
        rock(b, rng, d * math.cos(a), d * math.sin(a), r * rng.uniform(1.0, 1.5), r, r * 0.6, pal=pal, top=None, subdiv=1, jag=0.1, bury=0.35, angular=0.0)


def stein(b, rng, size):
    if size == 1: rock(b, rng, 0, 0, 0.19, 0.15, 0.13, top_share=0.3)
    elif size == 2: rock(b, rng, 0, 0, 0.29, 0.24, 0.22, top_share=0.4)
    else:
        rock(b, rng, 0, 0, 0.42, 0.34, 0.33, top_share=0.45, angular=0.4)
        rock(b, rng, 0.45, 0.12, 0.17, 0.14, 0.12, top_share=0.3)
        rock(b, rng, -0.36, -0.30, 0.13, 0.11, 0.09, top_share=0.3)


def fels(b, rng, size):
    if size == 1:
        rock(b, rng, 0, 0, 0.62, 0.52, 0.62, top_share=0.5, angular=0.45, bury=0.25)
        rock(b, rng, 0.55, 0.30, 0.26, 0.22, 0.20, top_share=0.4)
    else:
        rock(b, rng, -0.25, 0, 0.78, 0.62, 0.85, top_share=0.5, angular=0.5, bury=0.25)
        rock(b, rng, 0.62, -0.15, 0.48, 0.40, 0.42, top_share=0.5, angular=0.4)
        rock(b, rng, 0.2, 0.62, 0.22, 0.18, 0.16, top_share=0.3)
        rock(b, rng, -0.8, -0.55, 0.17, 0.14, 0.12, top_share=0.3)


def feuerstein(b, rng):
    pal = ("Kreide_Hell", "Kreide", "Kreide_Dunkel")
    rock(b, rng, 0, 0, 0.42, 0.34, 0.36, pal=pal, top="Decke", top_share=0.15, angular=0.4, bury=0.3)
    # Feuersteinknollen: dunkle Ikosaeder, zur Hälfte in der Kreide – auf der Ellipsoid-Oberfläche gesetzt
    cx, cy, cz, rx, ry, rz, rot = b.last_rock
    for k in range(8):
        a = k * 2 * math.pi / 8 + rng.uniform(-0.3, 0.3); el = rng.uniform(0.15, 0.75)
        d = Vector((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el)))
        rr = 1.0 / math.sqrt((d.x / rx) ** 2 + (d.y / ry) ** 2 + (d.z / rz) ** 2)
        p = rot @ (d * rr * 1.02) + Vector((cx, cy, cz))
        if p.z < 0.06: p.z = 0.06
        nr = rng.uniform(0.07, 0.10)
        rock(b, rng, p.x, p.y, nr, nr * 0.85, nr * 0.75, pal=("Feuerstein_Hell", "Feuerstein", "Feuerstein"),
             top=None, subdiv=1, jag=0.15, bury=0.0, angular=0.3)
        for v in b.bm.verts[-12:]: v.co.z += p.z - nr * 0.75
    # Abschläge am Boden: flache Dreiecke
    for k in range(6):
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.45, 0.62)
        cx, cy = d * math.cos(a), d * math.sin(a); s = rng.uniform(0.04, 0.08); r0 = rng.uniform(0, 2 * math.pi)
        tri = [b.v(cx + s * math.cos(r0 + i * 2.1), cy + s * math.sin(r0 + i * 2.1), 0.012 if i == 0 else 0.0) for i in range(3)]
        b.face(tri, "Feuerstein" if k % 2 else "Feuerstein_Hell")
        back = [b.v(v.co.x, v.co.y, v.co.z) for v in reversed(tri)]
        b.face(back, "Feuerstein_Hell")


def felsplateau(b, rng):
    """Felskante: unregelmäßiges Achteck, 0,7 hoch, gezackte Klippe, Oberseite mit Moos-/Schneeflecken."""
    n = 10; rot = rng.uniform(0, 1)
    def ring(r, z, wave, jz=0.0):
        vs = []
        for i in range(n):
            a = rot + i * 2 * math.pi / n + rng.uniform(-0.08, 0.08)
            rr = r * rng.uniform(1 - wave, 1 + wave)
            vs.append(b.v(rr * math.cos(a), rr * math.sin(a), z + rng.uniform(-jz, jz)))
        return vs
    base = ring(1.12, 0.0, 0.08)
    mid = ring(1.02, 0.32, 0.10, 0.04)
    rim = ring(0.98, 0.62, 0.07, 0.03)
    top = ring(0.84, 0.70, 0.06, 0.02)
    for i in range(n):
        b.face((base[i], base[(i + 1) % n], mid[(i + 1) % n], mid[i]), "Stein_Dunkel" if i % 2 else "Stein")
        b.face((mid[i], mid[(i + 1) % n], rim[(i + 1) % n], rim[i]), "Stein" if i % 2 else "Stein_Hell")
        b.face((rim[i], rim[(i + 1) % n], top[(i + 1) % n], top[i]), "Stein_Hell")
    # Oberseite: Fächer um die Mitte, Flecken als Decke
    c = b.v(rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), 0.74)
    for i in range(n):
        b.face((top[i], top[(i + 1) % n], c), "Decke" if rng.random() < 0.5 else "Stein_Hell")
    b.fan(list(reversed(base)), b.v(0, 0, 0), "Stein_Dunkel")
    # kleine Steine am Fuß
    for k in range(3):
        a = rot + k * 2.1 + 0.5; d = 1.25
        rock(b, rng, d * math.cos(a), d * math.sin(a), 0.13, 0.11, 0.09, top_share=0.3)


def vulkan(b, rng):
    n = 16
    # Ringe: (Höhe, Radius, Material der Flanke darüber)
    levels = [(0.0, 2.8), (0.55, 2.35), (1.25, 1.85), (1.95, 1.35), (2.6, 0.95), (3.2, 0.62)]
    rings = []
    for li, (z, r) in enumerate(levels):
        vs = []
        for i in range(n):
            a = i * 2 * math.pi / n + (0.1 if li % 2 else 0.0)
            rr = r * rng.uniform(0.94, 1.06) if li else r * rng.uniform(0.9, 1.1)
            zz = z + (rng.uniform(-0.12, 0.08) if li == len(levels) - 1 else rng.uniform(-0.04, 0.04) * (li > 0))
            vs.append(b.v(rr * math.cos(a), rr * math.sin(a), zz))
        rings.append(vs)
    for li, (ra, rb) in enumerate(zip(rings, rings[1:])):
        for i in range(n):
            x = rng.random()
            if li >= 4: mat = "Asche" if x < 0.85 else "Vulkan_Fels_Dunkel"
            elif li == 3: mat = "Asche" if x < 0.35 else ("Vulkan_Fels" if x < 0.8 else "Vulkan_Fels_Dunkel")
            else: mat = "Vulkan_Fels" if x < 0.72 else "Vulkan_Fels_Dunkel"
            b.face((ra[i], ra[(i + 1) % n], rb[(i + 1) % n], rb[i]), mat)
    # Krater: Innenhang zum Lavasee
    rim = rings[-1]
    inner = [b.v(0.40 * math.cos(i * 2 * math.pi / n), 0.40 * math.sin(i * 2 * math.pi / n), 2.92) for i in range(n)]
    for i in range(n):
        b.face((rim[(i + 1) % n], rim[i], inner[i], inner[(i + 1) % n]), "Vulkan_Fels_Dunkel" if i % 3 else "Asche")
    lava_c = b.v(0, 0, 2.90)
    for i in range(n):
        b.face((inner[(i + 1) % n], inner[i], lava_c), "Lava" if i % 2 else "Lava_Hell")
    b.fan(list(reversed(rings[0])), b.v(0, 0, 0), "Vulkan_Fels_Dunkel")
    # Lavaströme: Streifen auf der Flanke vom Kraterrand bis zum Fuß
    def surface(a, z):
        """Radius der Flanke bei Winkel a und Höhe z (zwischen den Ringen interpoliert)."""
        for (z0, r0), (z1, r1) in zip(levels, levels[1:]):
            if z <= z1 or (z1 == levels[-1][0]):
                t = (z - z0) / (z1 - z0)
                return r0 + (r1 - r0) * max(0.0, min(1.0, t))
        return levels[-1][1]
    for s in range(3):
        a0 = s * 2 * math.pi / 3 + rng.uniform(-0.4, 0.4)
        rows = []
        m = 9
        for k in range(m + 1):
            t = k / m
            z = 3.05 - 3.0 * t ** 0.9
            a = a0 + math.sin(t * 7 + s) * 0.10 + t * rng.uniform(-0.05, 0.05)
            w = 0.07 + 0.10 * t
            row = []
            for j, da in enumerate((-w, 0.0, w)):
                aa = a + da
                rad = surface(aa, z) * (1.0 if j == 1 else 0.995) + (0.035 if j == 1 else 0.004)
                row.append(b.v(rad * math.cos(aa), rad * math.sin(aa), z + (0.02 if j == 1 else 0.0)))
            rows.append(row)
        for ra, rb in zip(rows, rows[1:]):
            b.face((ra[0], rb[0], rb[1], ra[1]), "Lava"); b.face((ra[1], rb[1], rb[2], ra[2]), "Lava_Hell" if rng.random() < 0.5 else "Lava")
    # Vulkanbrocken am Fuß
    for k in range(5):
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(2.75, 3.0)
        rock(b, rng, d * math.cos(a), d * math.sin(a), rng.uniform(0.12, 0.22), 0.13, 0.12,
             pal=("Vulkan_Fels", "Vulkan_Fels", "Vulkan_Fels_Dunkel"), top="Asche", top_share=0.3)


# ----------------------------------------------------------------- Modelle
NAMES = ["Kiesel_01", "Stein_01", "Stein_02", "Stein_03", "Feuerstein_01", "Fels_01", "Fels_02", "Felsplateau_01", "Vulkan_01"]


def build(name, seed, season):
    rng = random.Random(seed * 13 + NAMES.index(name) * 101)
    b = Builder(MATS, "_" + season)
    if name == "Kiesel_01": kiesel(b, rng)
    elif name.startswith("Stein_"): stein(b, rng, int(name[-1]))
    elif name == "Feuerstein_01": feuerstein(b, rng)
    elif name.startswith("Fels_"): fels(b, rng, int(name[-1]))
    elif name == "Felsplateau_01": felsplateau(b, rng)
    elif name == "Vulkan_01": vulkan(b, rng)
    return b.finish("%s_%s" % (name, season), SEASONS[season])


def main():
    a = lp.default_args(argparse.ArgumentParser(), "Steine").parse_args()
    lp.new_scene()
    rows = {}
    for name in NAMES:
        objs = []
        for k, season in enumerate(ORDER):
            ob, cols = build(name, a.seed, season)
            lp.export(ob, a.out, ob.name, cols, save_blend=(k == len(ORDER) - 1))
            print(lp.stats(ob)); objs.append(ob)
        rows[name] = objs
    if a.render:
        small = [n for n in NAMES if n != "Vulkan_01"]
        for ob in rows["Vulkan_01"]: ob.hide_render = True
        objs = []
        for i, n in enumerate(small):
            for ob in rows[n]: ob.location.y += 1.45 * i; objs.append(ob)
        lp.render_row(objs, a.render_dir, "Steine_Jahreszeiten", 1.0, [GROUND_S[s] for s in ORDER] * len(small), ORDER * len(small),
                      gap=2.6, dist_scale=1.12, rows=len(small), row_gap=1.45)
        for ob in objs: bpy.data.objects.remove(ob, do_unlink=True)
        for o in list(bpy.data.objects):
            if o.name.startswith("Vulkan_01"): continue
            bpy.data.objects.remove(o, do_unlink=True)
        for ob in rows["Vulkan_01"]: ob.hide_render = False
        lp.render_row(rows["Vulkan_01"], a.render_dir, "Vulkan_Jahreszeiten", 3.3, [GROUND_S[s] for s in ORDER], ORDER,
                      gap=6.8, dist_scale=0.95, elev=7.0, xoff=0.12, depth=7.0)


if __name__ == "__main__":
    main()
