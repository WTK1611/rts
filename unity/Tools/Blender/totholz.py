#!/usr/bin/env python3
"""Baumstümpfe und Totholz (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Modelle (vier Jahreszeiten, nur Farben: Moos wird im Herbst olive, im Winter zu Schnee,
Schnittflächen und Bruchholz tragen im Winter eine Schneeschicht, Rinde wird kühler):
  Baumstumpf_01  kleiner Stumpf, Ø 0,3, mit Moos
  Baumstumpf_02  großer Stumpf mit Wurzelansätzen, Ø 0,5, schräg abgebrochen
  Totholz_01     umgefallener Stamm mit Wurzelteller, 2,0 lang
  Totholz_02     umgefallener, beidseitig abgebrochener Stamm mit Aststummeln, 1,4 lang
  Totbaum_01     stehender toter Baum, 2,3 hoch, abgebrochene Krone, kahle Äste

Nur Farben, keine Texturen: Rinde in zwei Tönen (jede zweite Längsfläche dunkler), helles
Schnittholz mit dunklem Kern, graues verwittertes Holz an Bruchstellen, Moos.

Maßstab (siehe unity/Docs/Modelle/README.md): 1 Einheit = 1 Kachel, Mensch 0,68.
Stamm Ø 0,17 (Nadelbaum) bis 0,30 (Laubbaum), Mammutbaum 0,80. Ursprung am Boden.

Aufruf:  python3 totholz.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy
from mathutils import Vector, Matrix
import lowpoly as lp
from kleinpflanzen import Builder

SEASONS = {
    "Fruehling": {
        "Rinde": (0.47, 0.34, 0.22), "Rinde_Dunkel": (0.35, 0.25, 0.16),
        "Rinde_Alt": (0.56, 0.51, 0.43), "Rinde_Alt_Dunkel": (0.43, 0.39, 0.32),
        "Schnitt": (0.86, 0.74, 0.52), "Schnitt_Kern": (0.62, 0.46, 0.28),
        "Holz_Alt": (0.70, 0.64, 0.52), "Moos": (0.50, 0.74, 0.26), "Schnee": (0.93, 0.96, 0.98),
    },
    "Sommer": {
        "Rinde": (0.46, 0.33, 0.22), "Rinde_Dunkel": (0.34, 0.24, 0.16),
        "Rinde_Alt": (0.55, 0.50, 0.42), "Rinde_Alt_Dunkel": (0.42, 0.38, 0.31),
        "Schnitt": (0.86, 0.74, 0.52), "Schnitt_Kern": (0.62, 0.46, 0.28),
        "Holz_Alt": (0.70, 0.64, 0.52), "Moos": (0.42, 0.62, 0.24), "Schnee": (0.93, 0.96, 0.98),
    },
    "Herbst": {
        "Rinde": (0.44, 0.31, 0.20), "Rinde_Dunkel": (0.32, 0.22, 0.14),
        "Rinde_Alt": (0.54, 0.48, 0.39), "Rinde_Alt_Dunkel": (0.41, 0.36, 0.29),
        "Schnitt": (0.82, 0.70, 0.48), "Schnitt_Kern": (0.58, 0.42, 0.25),
        "Holz_Alt": (0.68, 0.61, 0.48), "Moos": (0.56, 0.54, 0.22), "Schnee": (0.93, 0.96, 0.98),
    },
    "Winter": {
        "Rinde": (0.38, 0.29, 0.22), "Rinde_Dunkel": (0.27, 0.20, 0.15),
        "Rinde_Alt": (0.50, 0.48, 0.44), "Rinde_Alt_Dunkel": (0.38, 0.36, 0.32),
        "Schnitt": (0.90, 0.93, 0.96), "Schnitt_Kern": (0.84, 0.88, 0.92),
        "Holz_Alt": (0.90, 0.93, 0.96), "Moos": (0.93, 0.96, 0.98), "Schnee": (0.93, 0.96, 0.98),
    },
}
COLORS = SEASONS["Sommer"]
ORDER = ["Fruehling", "Sommer", "Herbst", "Winter"]
GROUND_S = {"Fruehling": (0.62, 0.78, 0.40), "Sommer": (0.70, 0.78, 0.46), "Herbst": (0.72, 0.64, 0.32), "Winter": (0.93, 0.95, 0.97)}
GROUND = (0.70, 0.78, 0.46)


# ----------------------------------------------------------------- Bausteine
def stump(b, rng, cx, cy, r, h, roots, tilt=0.0, moss=3):
    """Stumpf: 8-seitig mit Flare, Wurzelkeile, gezackter Rand, Schnittfläche mit Kern."""
    n = 8
    rot = rng.uniform(0, 1)
    rings = []
    for z, f in ((0.0, 1.35), (0.05, 1.18), (h * 0.45, 1.0), (h, 0.96)):
        ring = b.ring(n, r * f, z, cx, cy, rot, wave=0.92)
        for v in ring:
            if z == h:   # gezackter Rand und Neigung der Schnittfläche
                v.co.z += rng.uniform(-0.02, 0.02) + tilt * (v.co.x - cx) / r
        rings.append(ring)
    b.fan(rings[0], b.v(cx, cy, 0.0), "Rinde_Dunkel", flip=True)
    for a, c in zip(rings, rings[1:]):
        for i in range(n):
            b.face((a[i], a[(i + 1) % n], c[(i + 1) % n], c[i]), "Rinde" if i % 2 == 0 else "Rinde_Dunkel")
    top = rings[-1]
    # Schnittfläche: Außenring (hell) -> Kernring (dunkel) -> Mitte
    zc = sum(v.co.z for v in top) / n
    core = b.ring(n, r * 0.42, zc + 0.004, cx, cy, rot)
    for v in core: v.co.z += tilt * (v.co.x - cx) / r
    for i in range(n):
        b.face((top[i], top[(i + 1) % n], core[(i + 1) % n], core[i]), "Schnitt")
    b.fan(core, b.v(cx, cy, zc + 0.006), "Schnitt_Kern")
    # Wurzelkeile
    for k in range(roots):
        a = rot + k * 2 * math.pi / roots + rng.uniform(-0.25, 0.25)
        L = rng.uniform(0.9, 1.4) * r; w = r * 0.28
        r0 = r * 1.3
        px, py = -math.sin(a) * w, math.cos(a) * w
        v0 = b.v(cx + r0 * math.cos(a) + px, cy + r0 * math.sin(a) + py, 0.0)
        v1 = b.v(cx + r0 * math.cos(a) - px, cy + r0 * math.sin(a) - py, 0.0)
        v2 = b.v(cx + r0 * 0.9 * math.cos(a), cy + r0 * 0.9 * math.sin(a), h * 0.45)
        v3 = b.v(cx + (r0 + L) * math.cos(a), cy + (r0 + L) * math.sin(a), 0.0)
        b.face((v0, v3, v2), "Rinde" if k % 2 else "Rinde_Dunkel")
        b.face((v3, v1, v2), "Rinde_Dunkel" if k % 2 else "Rinde")
    moss_caps(b, rng, cx, cy, r, h, moss)
    b.snow.append((cx, cy, zc + 0.012, r * 1.08, 0.5))          # Schneehaube auf der Schnittfläche
    b.snow.append((cx, cy, 0.0, r * 1.9, 0.08))                 # Schneewehe am Fuß


def moss_caps(b, rng, cx, cy, r, h, count):
    """Mooskissen: flache 6-eckige Hauben am Rand der Oberseite / an der Nordseite."""
    for k in range(count):
        a = rng.uniform(0, 2 * math.pi)
        d = r * rng.uniform(0.75, 1.0)
        px, py = cx + d * math.cos(a), cy + d * math.sin(a)
        pr = r * rng.uniform(0.22, 0.34)
        ring = b.ring(6, pr, h - 0.01 + rng.uniform(0, 0.01), px, py, rng.uniform(0, 1), wave=0.8)
        b.fan(ring, b.v(px, py, h + pr * 0.45), "Moos")


def log(b, rng, length, r, axis_z, broken_start, broken_end, roots, stubs, sag=0.0):
    """Liegender Stamm entlang +X. Ursprung am Boden unter der Stammmitte."""
    n = 8
    segs = 6
    rings = []
    for s in range(segs + 1):
        t = s / segs
        x = -length / 2 + length * t
        rr = r * (1.0 - 0.18 * t)                        # verjüngt sich zum Wipfel (+X)
        z = axis_z - sag * math.sin(t * math.pi) * r
        ring = []
        for i in range(n):
            a = i * 2 * math.pi / n + 0.2
            w = 1.0 if i % 2 == 0 else 0.92
            ring.append(b.v(x + rng.uniform(-0.01, 0.01), rr * w * math.cos(a) * 1.0, z + rr * w * math.sin(a)))
        rings.append(ring)
    for a, c in zip(rings, rings[1:]):
        for i in range(n):
            b.face((a[i], c[i], c[(i + 1) % n], a[(i + 1) % n]), "Rinde_Alt" if i % 2 == 0 else "Rinde_Alt_Dunkel")
    # Enden
    for ring, flip, broken in ((rings[0], False, broken_start), (rings[-1], True, broken_end)):
        cx = sum(v.co.x for v in ring) / n; cz = sum(v.co.z for v in ring) / n
        if broken:   # gezackter Bruch: Spitzen nach außen
            for v in ring: v.co.x += rng.uniform(-0.06, 0.06) * (1 if flip else -1) * rng.choice((0, 1, 1))
            b.fan(ring, b.v(cx + (0.05 if flip else -0.05), 0, cz), "Holz_Alt", flip=not flip)
        else:
            core = []
            for v in ring: core.append(b.v(cx + (0.004 if flip else -0.004), v.co.y * 0.45, cz + (v.co.z - cz) * 0.45))
            for i in range(n):
                q = (ring[i], ring[(i + 1) % n], core[(i + 1) % n], core[i])
                b.face(q if flip else tuple(reversed(q)), "Schnitt")
            b.fan(core, b.v(cx + (0.006 if flip else -0.006), 0, cz), "Schnitt_Kern", flip=not flip)
    # Wurzelteller am Stammfuß (-X): Keile sternförmig in der YZ-Ebene
    if roots:
        x0 = -length / 2
        for k in range(roots):
            a = k * 2 * math.pi / roots + rng.uniform(-0.2, 0.2)
            L = r * rng.uniform(1.6, 2.4); w = r * 0.4
            dy, dz = math.cos(a), math.sin(a)
            tip_z = axis_z + dz * L
            if tip_z < 0.0: L = max(r * 0.6, (axis_z - 0.0) / max(1e-6, -dz)); tip_z = axis_z + dz * L
            v0 = b.v(x0 - 0.02, dy * r * 0.9 - dz * w, axis_z + dz * r * 0.9 + dy * w)
            v1 = b.v(x0 - 0.02, dy * r * 0.9 + dz * w, axis_z + dz * r * 0.9 - dy * w)
            v2 = b.v(x0 - r * 0.9, dy * r * 0.8, axis_z + dz * r * 0.8)
            v3 = b.v(x0 - r * 0.25, dy * L, tip_z)
            b.face((v0, v2, v3), "Rinde_Alt_Dunkel"); b.face((v3, v2, v1), "Rinde_Alt"); b.face((v0, v3, v1), "Rinde_Alt_Dunkel")
    # Aststummel: kurze Kegel nach oben/seitlich
    for k in range(stubs):
        t = rng.uniform(0.15, 0.85)
        x = -length / 2 + length * t
        a = rng.uniform(0.3, 2.8)             # Winkel in der YZ-Ebene (oben = pi/2)
        L = rng.uniform(0.18, 0.32); rs = r * 0.3
        d = Vector((rng.uniform(-0.3, 0.3), math.cos(a), math.sin(a))).normalized()
        base = Vector((x, 0, axis_z)) + d * (r * 0.8)
        tip = base + d * L
        ring = []
        side = d.cross(Vector((1, 0, 0))).normalized(); up = d.cross(side)
        for i in range(5):
            ang = i * 2 * math.pi / 5
            p = base + side * (rs * math.cos(ang)) + up * (rs * math.sin(ang))
            ring.append(b.v(*p))
        b.fan(ring, b.v(*tip), "Rinde_Alt_Dunkel")
        tip2 = base + d * (L * 0.85)
        ring2 = [b.v(*(base + side * (rs * 0.6 * math.cos(i * 2 * math.pi / 5)) + up * (rs * 0.6 * math.sin(i * 2 * math.pi / 5)) + d * (L * 0.85))) for i in range(5)]
        b.fan(ring2, b.v(*(tip2 + d * 0.02)), "Holz_Alt")
    # Schnee: eine durchgehende Schneedecke auf der Oberseite (Streifen aus Quads,
    # an den Enden auf die Rinde auslaufend), dazu Wehen am Boden entlang des Stamms
    if b.winter:
        angles = (0.30, 0.75, 1.20, 1.60, 2.00, 2.45, 2.90)      # von der +Y-Seite über den Scheitel zur -Y-Seite
        strip = []
        m = 9
        for k in range(m + 1):
            t = 0.04 + 0.92 * k / m; x = -length / 2 + length * t
            rr = r * (1.0 - 0.18 * t); zc = axis_z - sag * math.sin(t * math.pi) * r
            thick = (0.04 + 0.10 * rr) * math.sin((k / m) * math.pi) ** 0.35      # läuft an den Enden aus
            row = []
            for j, a0 in enumerate(angles):
                a = a0 + rng.uniform(-0.12, 0.12) * (1 if j in (0, len(angles) - 1) else 0.4)
                edge = j in (0, len(angles) - 1)
                rad = rr * 0.99 if edge else rr + thick * (0.6 + 0.4 * math.sin(a))
                row.append(b.v(x, rad * math.cos(a), zc + rad * math.sin(a)))
            strip.append(row)
        for ra, rb in zip(strip, strip[1:]):
            for j in range(len(angles) - 1):
                b.face((ra[j], rb[j], rb[j + 1], ra[j + 1]), "Schnee")
    for k in range(5):
        t = 0.1 + 0.8 * k / 4; x = -length / 2 + length * t
        rr = r * (1.0 - 0.18 * t)
        b.snow.append((x, -rr * 1.1, 0.0, rr * 1.2, 0.14))
        b.snow.append((x + length * 0.08, rr * 1.1, 0.0, rr * 1.0, 0.12))
    # Moos oben auf dem Stamm (folgt Verjüngung und Durchhang)
    for k in range(4):
        t = rng.uniform(0.15, 0.85); x = -length / 2 + length * t
        rr = r * (1.0 - 0.18 * t); zc = axis_z - sag * math.sin(t * math.pi) * r
        pr = rr * rng.uniform(0.45, 0.7)
        y = rng.uniform(-0.25, 0.25) * rr
        ring = b.ring(6, pr, zc + rr * 0.82, x, y, rng.uniform(0, 1), wave=0.8)
        b.fan(ring, b.v(x, y, zc + rr * 0.82 + pr * 0.5), "Moos")


def dead_tree(b, rng, h, r0):
    """Stehender toter Baum: 7-seitiger Stamm, abgebrochene Spitze, 4 kahle Äste."""
    n = 7
    rot = rng.uniform(0, 1)
    zs = (0.0, 0.08, 0.5, 1.2, h * 0.8, h)
    rings = []
    for z in zs:
        t = z / h
        rr = r0 * (1.0 - 0.6 * t) * (1.35 if z == 0 else 1.0)
        ring = b.ring(n, rr, z, 0, 0, rot, wave=0.9)
        if z == h:
            for v in ring: v.co.z += rng.uniform(-0.12, 0.08)
        rings.append(ring)
    b.fan(rings[0], b.v(0, 0, 0), "Rinde_Alt_Dunkel", flip=True)
    for a, c in zip(rings, rings[1:]):
        for i in range(n):
            b.face((a[i], a[(i + 1) % n], c[(i + 1) % n], c[i]), "Rinde_Alt" if i % 2 == 0 else "Rinde_Alt_Dunkel")
    top = rings[-1]
    b.fan(top, b.v(rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02), h + 0.03), "Holz_Alt")   # Bruchspitze
    b.snow.append((0, 0, h + 0.02, r0 * 0.55, 0.9)); b.snow.append((0, 0, 0.0, r0 * 2.4, 0.08))
    # Wurzelkeile
    for k in range(5):
        a = rot + k * 2 * math.pi / 5 + rng.uniform(-0.25, 0.25)
        L = rng.uniform(0.9, 1.3) * r0; w = r0 * 0.28; rb = r0 * 1.3
        px, py = -math.sin(a) * w, math.cos(a) * w
        v0 = b.v(rb * math.cos(a) + px, rb * math.sin(a) + py, 0.0)
        v1 = b.v(rb * math.cos(a) - px, rb * math.sin(a) - py, 0.0)
        v2 = b.v(rb * 0.9 * math.cos(a), rb * 0.9 * math.sin(a), 0.28)
        v3 = b.v((rb + L) * math.cos(a), (rb + L) * math.sin(a), 0.0)
        b.face((v0, v3, v2), "Rinde_Alt"); b.face((v3, v1, v2), "Rinde_Alt_Dunkel")
    # kahle Äste: Kegel schräg nach oben, Ende abgebrochen; je ein Seitenzweig
    for k in range(5):
        a = rot + k * 2 * math.pi / 5 + rng.uniform(-0.5, 0.5)
        z = h * rng.uniform(0.4, 0.85)
        elev = rng.uniform(0.35, 0.8)
        L = rng.uniform(0.45, 0.8) * (1.0 - 0.4 * (z / h))
        d = Vector((math.cos(a) * math.cos(elev), math.sin(a) * math.cos(elev), math.sin(elev)))
        base = Vector((0, 0, z)) + d * (r0 * 0.5)
        rs = r0 * 0.36
        side = d.cross(Vector((0, 0, 1))).normalized(); up = d.cross(side)
        ring = [b.v(*(base + side * (rs * math.cos(i * 2 * math.pi / 5)) + up * (rs * math.sin(i * 2 * math.pi / 5)))) for i in range(5)]
        tip = base + d * L
        b.fan(ring, b.v(*tip), "Rinde_Alt_Dunkel")
        for t in (0.25, 0.6):                                 # Schnee auf dem Ast
            p = base + d * (L * t); b.snow.append((p.x, p.y, p.z + rs * 0.7, rs * 1.6, 0.5))
        # Seitenzweig
        a2 = a + rng.uniform(-1.3, 1.3)
        d2 = Vector((math.cos(a2) * 0.6, math.sin(a2) * 0.6, 0.7)).normalized()
        p0 = base + d * (L * rng.uniform(0.4, 0.7))
        ring2 = [b.v(*(p0 + side * (rs * 0.5 * math.cos(i * 2 * math.pi / 4)) + up * (rs * 0.5 * math.sin(i * 2 * math.pi / 4)))) for i in range(4)]
        b.fan(ring2, b.v(*(p0 + d2 * L * 0.5)), "Rinde_Alt_Dunkel")


# ----------------------------------------------------------------- Modelle
def build(name, seed, season):
    rng = random.Random(seed * 11 + hash(name) % 97)
    b = Builder(SEASONS[season], "_" + season)
    b.snow = []        # (x, y, z, Radius, Höhe/Radius) – nur im Winter gebaut
    b.winter = season == "Winter"
    if name == "Baumstumpf_01":
        stump(b, rng, 0, 0, 0.15, 0.28, roots=4, tilt=0.03, moss=2)
    elif name == "Baumstumpf_02":
        stump(b, rng, 0, 0, 0.25, 0.42, roots=6, tilt=0.12, moss=4)
    elif name == "Totholz_01":
        log(b, rng, 2.0, 0.15, 0.15, broken_start=False, broken_end=True, roots=7, stubs=3, sag=0.0)
    elif name == "Totholz_02":
        log(b, rng, 1.4, 0.12, 0.12, broken_start=True, broken_end=True, roots=0, stubs=4, sag=0.15)
    elif name == "Totbaum_01":
        dead_tree(b, rng, 2.3, 0.13)
    if season == "Winter":   # Winter ist ein zweites Mesh: dieselbe Geometrie plus Schneehauben
        for (x, y, z, r, hr) in b.snow:
            ring = b.ring(7, r, z, x, y, rng.uniform(0, 1), wave=0.85)
            b.fan(ring, b.v(x, y, z + r * hr), "Schnee")
    return b.finish("%s_%s" % (name, season), SEASONS[season])


NAMES = ["Baumstumpf_01", "Baumstumpf_02", "Totholz_01", "Totholz_02", "Totbaum_01"]


def main():
    a = lp.default_args(argparse.ArgumentParser(), "Totholz").parse_args()
    lp.new_scene()
    rows = []
    for name in NAMES:
        objs = []
        for k, season in enumerate(ORDER):
            ob, cols = build(name, a.seed, season)
            lp.export(ob, a.out, ob.name, cols, save_blend=(k == len(ORDER) - 1))
            print(lp.stats(ob)); objs.append(ob)
        rows.append(objs)
    if a.render:
        for i, r in enumerate(rows):
            for ob in r: ob.location.y += 1.3 * i
        lp.render_row(sum(rows, []), a.render_dir, "Totholz_Jahreszeiten", 1.0, [GROUND_S[s] for s in ORDER] * 5, ORDER * 5,
                      gap=2.4, dist_scale=0.95, rows=5, row_gap=1.3)


if __name__ == "__main__":
    main()
