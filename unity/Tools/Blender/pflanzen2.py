#!/usr/bin/env python3
"""Weitere Pflanzen (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Modelle:
  Trockengras_01  Steppengras-Büschel, gelbbraun, 0,55 hoch (Jz: Frühling leicht grün, Winter fahl mit Schnee am Fuß)
  Schilf_01       Schilfrohr am Ufer mit Kolben, 1,0 hoch (Jz: Winter braun, Kolben weiß)
  Kaktus_01       Säulenkaktus mit zwei Armen, 0,75 hoch (keine Jz, in allen vier Spalten gleich)
  Kaktus_02       Kugelkaktus-Gruppe mit Blüte, 0,35 hoch (keine Jz)
  Farn_01         Farnhorst mit 7 Wedeln, 0,5 hoch (Jz: Herbst braun, Winter liegend, fahl)
  Seerosen_01     Seerosenblätter mit Blüten auf dem Wasser, flach, Ø 0,8 (Jz: Frühling Knospen, Sommer Blüte, Herbst gelb, Winter Eis)

Nur Farben, keine Texturen. Maßstab: 1 Einheit = 1 Kachel, Mensch 0,68. Ursprung am Boden.
Aufruf:  python3 pflanzen2.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, random
import bpy
import lowpoly as lp
from kleinpflanzen import Builder, blade, flower, leaf, ORDER, GROUND

TROCKEN = {
    "Fruehling": {"Halm": (0.72, 0.70, 0.36), "Halm_Hell": (0.84, 0.80, 0.46), "Aehre": (0.80, 0.70, 0.40), "Schnee": (0.93, 0.96, 0.98)},
    "Sommer":    {"Halm": (0.78, 0.66, 0.30), "Halm_Hell": (0.90, 0.80, 0.42), "Aehre": (0.82, 0.66, 0.34), "Schnee": (0.93, 0.96, 0.98)},
    "Herbst":    {"Halm": (0.72, 0.56, 0.26), "Halm_Hell": (0.86, 0.72, 0.36), "Aehre": (0.76, 0.58, 0.30), "Schnee": (0.93, 0.96, 0.98)},
    "Winter":    {"Halm": (0.70, 0.64, 0.48), "Halm_Hell": (0.82, 0.78, 0.64), "Aehre": (0.88, 0.86, 0.80), "Schnee": (0.93, 0.96, 0.98)},
}
SCHILF = {
    "Fruehling": {"Halm": (0.46, 0.68, 0.30), "Halm_Hell": (0.60, 0.80, 0.40), "Kolben": (0.42, 0.28, 0.16), "Blatt": (0.50, 0.72, 0.34)},
    "Sommer":    {"Halm": (0.40, 0.62, 0.26), "Halm_Hell": (0.54, 0.74, 0.34), "Kolben": (0.40, 0.25, 0.14), "Blatt": (0.44, 0.66, 0.30)},
    "Herbst":    {"Halm": (0.66, 0.58, 0.30), "Halm_Hell": (0.78, 0.70, 0.40), "Kolben": (0.36, 0.22, 0.12), "Blatt": (0.70, 0.60, 0.32)},
    "Winter":    {"Halm": (0.68, 0.60, 0.44), "Halm_Hell": (0.80, 0.74, 0.60), "Kolben": (0.92, 0.90, 0.86), "Blatt": (0.72, 0.64, 0.48)},
}
KAKTUS = {"Kaktus": (0.30, 0.56, 0.30), "Kaktus_Hell": (0.42, 0.68, 0.38), "Kaktus_Dunkel": (0.22, 0.44, 0.24),
          "Stachel": (0.92, 0.88, 0.70), "Bluete": (0.96, 0.40, 0.56), "Bluete_Mitte": (0.98, 0.84, 0.30), "Sand": (0.84, 0.72, 0.46)}
FARN = {
    "Fruehling": {"Wedel": (0.36, 0.66, 0.26), "Wedel_Hell": (0.52, 0.80, 0.34), "Stiel": (0.38, 0.30, 0.16)},
    "Sommer":    {"Wedel": (0.28, 0.56, 0.22), "Wedel_Hell": (0.42, 0.70, 0.30), "Stiel": (0.36, 0.28, 0.15)},
    "Herbst":    {"Wedel": (0.62, 0.46, 0.20), "Wedel_Hell": (0.78, 0.62, 0.28), "Stiel": (0.34, 0.24, 0.12)},
    "Winter":    {"Wedel": (0.56, 0.50, 0.36), "Wedel_Hell": (0.72, 0.68, 0.56), "Stiel": (0.32, 0.24, 0.14)},
}
SEEROSE = {
    "Fruehling": {"Blatt": (0.34, 0.60, 0.30), "Blatt_Hell": (0.46, 0.72, 0.36), "Bluete": (0.96, 0.78, 0.84), "Bluete_Mitte": (0.98, 0.86, 0.36), "Wasser": (0.36, 0.62, 0.78)},
    "Sommer":    {"Blatt": (0.26, 0.52, 0.24), "Blatt_Hell": (0.38, 0.66, 0.30), "Bluete": (0.98, 0.95, 0.96), "Bluete_Mitte": (0.98, 0.82, 0.26), "Wasser": (0.30, 0.58, 0.76)},
    "Herbst":    {"Blatt": (0.60, 0.54, 0.22), "Blatt_Hell": (0.76, 0.68, 0.30), "Bluete": (0.90, 0.80, 0.60), "Bluete_Mitte": (0.80, 0.66, 0.24), "Wasser": (0.34, 0.54, 0.66)},
    "Winter":    {"Blatt": (0.62, 0.60, 0.50), "Blatt_Hell": (0.76, 0.74, 0.66), "Bluete": (0.88, 0.90, 0.92), "Bluete_Mitte": (0.80, 0.82, 0.84), "Wasser": (0.80, 0.88, 0.94)},
}


def trockengras(seed, season):
    rng = random.Random(seed * 7 + 11)
    b = Builder(TROCKEN[season], "_" + season)
    for k in range(22):
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.0, 0.13)
        x, y = d * math.cos(a), d * math.sin(a)
        h = rng.uniform(0.32, 0.56); lean = rng.uniform(0.08, 0.22)
        mat = "Halm_Hell" if rng.random() < 0.4 else "Halm"
        blade(b, rng, x, y, h, a + rng.uniform(-0.5, 0.5), lean, 0.008, mat)
        if rng.random() < 0.5:   # Ähre: kleines Dreieck an der Spitze
            dx, dy = math.cos(a) * lean, math.sin(a) * lean
            t0 = b.v(x + dx - 0.012, y + dy, h - 0.03); t1 = b.v(x + dx + 0.012, y + dy, h - 0.03); t2 = b.v(x + dx * 1.15, y + dy * 1.15, h + 0.05)
            b.face((t0, t1, t2), "Aehre", two_sided=True)
    if season == "Winter":   # Schneerest am Fuß
        ring = b.ring(7, 0.17, 0.0, 0, 0, 0.2, wave=0.8)
        b.fan(ring, b.v(0, 0, 0.04), "Schnee")
    return b.finish("Trockengras_01_" + season, TROCKEN[season])


def schilf(seed, season):
    rng = random.Random(seed * 7 + 12)
    b = Builder(SCHILF[season], "_" + season)
    for k in range(9):
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.0, 0.16)
        x, y = d * math.cos(a), d * math.sin(a)
        h = rng.uniform(0.75, 1.0); lean = rng.uniform(0.02, 0.08); ld = rng.uniform(0, 2 * math.pi)
        r0 = b.ring(3, 0.012, 0.0, x, y); r1 = b.ring(3, 0.008, h, x + math.cos(ld) * lean, y + math.sin(ld) * lean)
        b.tube(r0, r1, "Halm_Hell" if k % 3 == 0 else "Halm")
        # Kolben: 5-seitige Walze
        cx, cy = x + math.cos(ld) * lean, y + math.sin(ld) * lean
        k0 = b.ring(5, 0.02, h - 0.02, cx, cy); k1 = b.ring(5, 0.022, h + 0.10, cx, cy); k2 = b.ring(5, 0.012, h + 0.14, cx, cy)
        b.fan(k0, b.v(cx, cy, h - 0.03), "Kolben", flip=True); b.tube(k0, k1, "Kolben"); b.tube(k1, k2, "Kolben"); b.fan(k2, b.v(cx, cy, h + 0.17), "Kolben")
        # zwei Blätter
        for j in range(2):
            z = h * rng.uniform(0.25, 0.55); la = rng.uniform(0, 2 * math.pi)
            leaf(b, x, y, z, la, rng.uniform(0.25, 0.4), 0.012, 0.9, "Blatt")
    return b.finish("Schilf_01_" + season, SCHILF[season])


def column(b, rng, x, y, z0, h, r, n=8, mats=("Kaktus", "Kaktus_Hell", "Kaktus_Dunkel")):
    """Gerippter Zylinder mit Kuppe: jede zweite Rippe heller/dunkler, Stacheln als kleine Dreiecke."""
    rings = []
    for k, (zz, rr) in enumerate(((0.0, r * 0.85), (h * 0.3, r), (h * 0.75, r * 0.95), (h, r * 0.6))):
        rings.append(b.ring(n, rr, z0 + zz, x, y, 0.0, wave=0.86))
    for ra, rb in zip(rings, rings[1:]):
        for i in range(n):
            b.face((ra[i], ra[(i + 1) % n], rb[(i + 1) % n], rb[i]), mats[0] if i % 2 == 0 else (mats[1] if (i // 2) % 2 == 0 else mats[2]))
    b.fan(rings[-1], b.v(x, y, z0 + h + r * 0.35), mats[1])
    b.fan(list(reversed(rings[0])), b.v(x, y, z0), mats[2])
    for k in range(int(h / 0.08)):
        zz = z0 + 0.05 + k * 0.08; a = (k % n) * 2 * math.pi / n
        px, py = x + r * math.cos(a), y + r * math.sin(a)
        t = [b.v(px, py, zz - 0.012), b.v(px, py, zz + 0.012), b.v(px + math.cos(a) * 0.04, py + math.sin(a) * 0.04, zz + 0.01)]
        b.face(t, "Stachel", two_sided=True)


def kaktus(kind, seed):
    rng = random.Random(seed * 7 + 13 + kind)
    b = Builder(KAKTUS)
    if kind == 1:
        column(b, rng, 0, 0, 0.0, 0.62, 0.09)
        for side, z, h in ((1, 0.22, 0.28), (-1, 0.32, 0.2)):   # Arme: kurzer Querzylinder und aufwärts
            ax = side * 0.16
            r0 = b.ring(6, 0.06, z, side * 0.06, 0); r1 = b.ring(6, 0.06, z + 0.02, ax, 0)
            b.tube(r0, r1, "Kaktus_Dunkel")
            column(b, rng, ax, 0, z, h, 0.065, n=6)
        b.fan(b.ring(6, 0.03, 0.62 + 0.09 * 0.35 + 0.02, 0, 0, 0.3, wave=0.5), b.v(0, 0, 0.62 + 0.06 + 0.06), "Bluete")
    else:
        for (x, y, r) in ((0, 0, 0.14), (0.22, 0.08, 0.09), (-0.18, 0.12, 0.08), (0.05, -0.2, 0.07)):
            n = 10
            rings = [b.ring(n, r * f, r * (zf), x, y, 0.0, wave=0.84) for f, zf in ((0.55, 0.0), (0.95, 0.35), (1.0, 0.8), (0.75, 1.3), (0.35, 1.6))]
            for ra, rb in zip(rings, rings[1:]):
                for i in range(n):
                    b.face((ra[i], ra[(i + 1) % n], rb[(i + 1) % n], rb[i]), "Kaktus" if i % 2 == 0 else "Kaktus_Dunkel")
            b.fan(rings[-1], b.v(x, y, r * 1.75), "Kaktus_Hell")
            for k in range(8):
                a = k * 2 * math.pi / 8 + 0.2; px, py, pz = x + r * 0.98 * math.cos(a), y + r * 0.98 * math.sin(a), r * 0.8
                t = [b.v(px, py, pz - 0.01), b.v(px, py, pz + 0.01), b.v(px + math.cos(a) * 0.035, py + math.sin(a) * 0.035, pz + 0.012)]
                b.face(t, "Stachel", two_sided=True)
            if r > 0.1:
                ring = b.ring(7, 0.05, r * 1.72, x, y, 0.1, wave=0.5); c = b.v(x, y, r * 1.72 + 0.03)
                for i in range(7): b.face((ring[i], ring[(i + 1) % 7], c), "Bluete" if i % 2 else "Bluete_Mitte", two_sided=True)
    return b.finish("Kaktus_%02d" % kind, KAKTUS)


def frond(b, rng, x, y, direction, length, tilt, mats, segments=5, droop=False):
    """Farnwedel: Stiel mit Fiederblättern als Rauten, nach außen und oben gebogen, zur Spitze kleiner."""
    dx, dy = math.cos(direction), math.sin(direction)
    px, py = -dy, dx
    pts = []
    for s in range(segments + 1):
        t = s / segments
        z = length * tilt * math.sin(t * math.pi * 0.5) * (1 - 0.55 * t * t) if not droop else 0.04 * (1 - t)
        pts.append((x + dx * length * t, y + dy * length * t, z))
    for (ax, ay, az), (bx, by, bz) in zip(pts, pts[1:]):
        s0 = b.v(ax - px * 0.006, ay - py * 0.006, az); s1 = b.v(ax + px * 0.006, ay + py * 0.006, az)
        s2 = b.v(bx + px * 0.005, by + py * 0.005, bz); s3 = b.v(bx - px * 0.005, by - py * 0.005, bz)
        b.face((s0, s1, s2, s3), mats[2], two_sided=True)
    for s in range(1, segments + 1):
        t = s / segments
        (ax, ay, az) = pts[s - 1]; (bx, by, bz) = pts[s]
        mx, my, mz = (ax + bx) / 2, (ay + by) / 2, (az + bz) / 2
        w = 0.07 * (1 - 0.6 * t); l = 0.09 * (1 - 0.5 * t)
        for side in (1, -1):
            base = b.v(mx, my, mz)
            tip = b.v(mx + px * side * w * 1.6 + dx * l * 0.3, my + py * side * w * 1.6 + dy * l * 0.3, mz - 0.01)
            a1 = b.v(mx + px * side * w * 0.7 - dx * l * 0.4, my + py * side * w * 0.7 - dy * l * 0.4, mz + 0.005)
            a2 = b.v(mx + px * side * w * 0.8 + dx * l * 0.7, my + py * side * w * 0.8 + dy * l * 0.7, mz + 0.005)
            b.face((base, a1, tip, a2) if side > 0 else (base, a2, tip, a1), mats[0] if s % 2 else mats[1], two_sided=True)


def farn(seed, season):
    rng = random.Random(seed * 7 + 14)
    b = Builder(FARN[season], "_" + season)
    mats = ("Wedel", "Wedel_Hell", "Stiel")
    for k in range(7):
        a = k * 2 * math.pi / 7 + rng.uniform(-0.3, 0.3)
        frond(b, rng, 0, 0, a, rng.uniform(0.32, 0.45), rng.uniform(0.9, 1.3), mats, droop=(season == "Winter"))
    return b.finish("Farn_01_" + season, FARN[season])


def seerosen(seed, season):
    rng = random.Random(seed * 7 + 15)
    b = Builder(SEEROSE[season], "_" + season)
    for k in range(7):
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.0, 0.3) if k else 0.0
        x, y = d * math.cos(a), d * math.sin(a); r = rng.uniform(0.08, 0.15)
        n = 9; rot = rng.uniform(0, 1)
        ring = []
        for i in range(n):   # Blatt mit Kerbe: ein Vertex eingezogen
            aa = rot * 2 * math.pi + i * 2 * math.pi / n
            rr = r * (0.35 if i == 0 else rng.uniform(0.9, 1.0))
            ring.append(b.v(x + rr * math.cos(aa), y + rr * math.sin(aa), 0.012))
        c = b.v(x, y, 0.016)
        for i in range(n):
            b.face((ring[i], ring[(i + 1) % n], c), "Blatt" if i % 3 else "Blatt_Hell", two_sided=True)
        if k % 2 == 0 and season != "Winter":   # Blüte: zwei Kränze Blütenblätter, Mitte
            bx, by = x + r * 0.5, y
            closed = season == "Fruehling"
            for ring_i, (pr, pz, tilt) in enumerate(((0.05, 0.02, 0.05), (0.035, 0.03, 0.07))):
                for i in range(6):
                    aa = i * 2 * math.pi / 6 + ring_i * 0.5
                    f = 0.45 if closed else 1.0
                    p0 = b.v(bx, by, pz); p1 = b.v(bx + pr * f * math.cos(aa - 0.35), by + pr * f * math.sin(aa - 0.35), pz + tilt * f)
                    p2 = b.v(bx + pr * 1.3 * f * math.cos(aa), by + pr * 1.3 * f * math.sin(aa), pz + tilt * (1.8 if not closed else 1.1))
                    p3 = b.v(bx + pr * f * math.cos(aa + 0.35), by + pr * f * math.sin(aa + 0.35), pz + tilt * f)
                    b.face((p0, p1, p2, p3), "Bluete", two_sided=True)
            if not closed:
                b.fan(b.ring(6, 0.015, 0.045, bx, by), b.v(bx, by, 0.06), "Bluete_Mitte")
    # Wasserfläche darunter (Kachel), damit das Modell auch allein stehen kann
    sq = [b.v(-0.45, -0.45, 0.0), b.v(0.45, -0.45, 0.0), b.v(0.45, 0.45, 0.0), b.v(-0.45, 0.45, 0.0)]
    b.face(sq, "Wasser")
    return b.finish("Seerosen_01_" + season, SEEROSE[season])


def main():
    a = lp.default_args(argparse.ArgumentParser(), "Pflanzen").parse_args()
    lp.new_scene()
    rows = []
    def jz(fn, name):
        objs = []
        for k, season in enumerate(ORDER):
            ob, cols = fn(a.seed, season)
            lp.export(ob, a.out, ob.name, cols, save_blend=(k == 3)); print(lp.stats(ob)); objs.append(ob)
        rows.append(objs)
    jz(trockengras, "Trockengras_01"); jz(schilf, "Schilf_01")
    for kind in (1, 2):
        ob, cols = kaktus(kind, a.seed); lp.export(ob, a.out, ob.name, cols); print(lp.stats(ob))
        objs = [ob]
        for i in range(3):   # für die Vorschau dreimal kopieren
            cp = ob.copy(); cp.data = ob.data; bpy.context.scene.collection.objects.link(cp); objs.append(cp)
        rows.append(objs)
    jz(farn, "Farn_01"); jz(seerosen, "Seerosen_01")
    if a.render:
        for i, r in enumerate(rows):
            for ob in r: ob.location.y += 1.1 * i
        lp.render_row(sum(rows, []), a.render_dir, "Pflanzen2_Jahreszeiten", 1.0, [GROUND[s] for s in ORDER] * len(rows), ORDER * len(rows),
                      gap=1.3, dist_scale=1.15, rows=len(rows), row_gap=1.1)


if __name__ == "__main__":
    main()
