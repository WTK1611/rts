#!/usr/bin/env python3
"""Die drei Meshy-Zelte für das Spiel: färben, vier Jahreszeiten, drei Baustufen.

Eingabe: `Tools/Meshy/zelte/modelle/<Typ>.glb` (Meshy smart-topology, ohne Textur) und die Ansichtstafel
`Docs/Modelle/Vorlagen/Zelte/<Vorlage>.jpg` (2 × 2: vorn, links, hinten, rechts).

1. Ausrichten: mitgebaute Bodenplatte weg, Boden auf z = 0, Mitte auf den Nullpunkt, größter Durchmesser auf
   DURCHMESSER; Eingang nach −Y wie Zelt_01 (gefunden als tiefste Einbuchtung auf Kniehöhe, per Strahl).
2. Färben ohne Textur, wie alle Lagermodelle: jede Fläche nimmt die Farbe aus der Ansicht, in die ihre Normale am
   meisten zeigt (verdeckte Flächen aus der nächstbesten, ganz verdeckte dunkel); die Flächenfarben werden auf
   FARBEN Töne verdichtet (k-Mittel), je Ton ein Material `<Name>_F<nn>`.
3. Jahreszeiten: Frühling, Sommer, Herbst gleich; im Winter werden nach oben weisende Flächen über 25 % der Höhe
   zu Schnee.
4. Baustufen für Auf- und Abbau (ohne Jahreszeit, `Bau_<Name>_1..3`): 1 Gerüst (Stangen, Ruten oder Knochen,
   gebaut), 2 Gerüst + Hülle bis 40 % der Höhe, 3 Gerüst + Hülle bis 75 %. Stufe 4 ist das fertige Zelt.

Ausgabe nach Assets/Landschaft/Lager: <Name>_<Jz>.fbx (+ .blend vom Winter), Bau_<Name>_<n>.fbx, farben.json.
Aufruf: Blender -b --python blender_run.py -- meshy_zelte.py [--only Zelt_Stangen] [--render]
"""
import argparse, json, math, os, random
import bpy, bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import lowpoly as lp

HIER = os.path.dirname(os.path.abspath(__file__))
MESHY = os.path.join(HIER, "..", "Meshy", "zelte", "modelle")
VORLAGEN = os.path.join(HIER, "..", "..", "Docs", "Modelle", "Vorlagen", "Zelte")
OUT = os.path.join(HIER, "..", "..", "Assets", "Landschaft", "Lager")

# Name im Spiel: (Meshy-Datei, Vorlage, größter Durchmesser in Einheiten, Gerüstart). 0,4 Einheiten je Meter.
ZELTE = {
    "Zelt_Stangen": ("Stangenzelt", "Stangenzelt_1", 1.6, "stangen"),         # 4 m
    "Zelt_Mammut":  ("Mammutknochenhuette", "Mammutknochenhuette_1", 2.0, "knochen"),   # 5 m
    "Zelt_Kuppel":  ("Kuppelhuette", "Kuppelhuette_2", 1.7, "ruten"),          # gut 4 m
}
JZ = ["Fruehling", "Sommer", "Herbst", "Winter"]
FARBEN = 10
SCHNEE = (0.93, 0.96, 0.98)
STUFEN = (0.0, 0.40, 0.75)   # Hüllenhöhe je Baustufe (Anteil)


# ----------------------------------------------------------------- Laden und Ausrichten
def lade(datei):
    lp.new_scene()
    bpy.ops.import_scene.gltf(filepath=os.path.join(MESHY, datei + ".glb"))
    obs = [o for o in bpy.data.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in list(bpy.data.objects):
        if o != ob and o.type != "MESH": bpy.data.objects.remove(o, do_unlink=True)
    ob.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob


def ausrichten(ob, durchmesser):
    vs = [v.co for v in ob.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    mitte = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    k = durchmesser / max(mx.x - mn.x, mx.y - mn.y)
    for v in ob.data.vertices: v.co = (v.co - mitte) * k
    ob.data.update()


def bodenplatte_weg(ob):
    """Meshy baut den Kontaktschatten der Vorlage oft als flache Platte mit: waagrechte Flächen ganz unten weg."""
    me = ob.data; H = max(v.co.z for v in me.vertices)
    bm = bmesh.new(); bm.from_mesh(me)
    weg = [f for f in bm.faces if abs(f.normal.z) > 0.85 and f.calc_center_median().z < H * 0.04]
    bmesh.ops.delete(bm, geom=weg, context="FACES")
    lose = [v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm, geom=lose, context="VERTS")
    bm.to_mesh(me); bm.free()
    # Boden wieder auf z = 0
    z0 = min(v.co.z for v in me.vertices)
    for v in me.vertices: v.co.z -= z0
    me.update()
    return len(weg)


def eingang_nach_vorn(ob):
    """Eingang finden: auf Kniehöhe von außen zur Mitte peilen; wo der Strahl am tiefsten eindringt (oder durchgeht),
    ist der Eingang. Dann so drehen, dass er nach −Y zeigt (wie Zelt_01)."""
    me = ob.data; H = max(v.co.z for v in me.vertices)
    R = max(max(abs(v.co.x), abs(v.co.y)) for v in me.vertices)
    bvh = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    tiefe = []
    for i in range(72):
        a = i * 2 * math.pi / 72; d = Vector((math.cos(a), math.sin(a), 0))
        summe = 0.0
        for z in (0.15, 0.25, 0.35):
            hit = bvh.ray_cast(Vector((0, 0, H * z)) + d * R * 1.5, -d, R * 1.5)
            summe += (hit[0] - Vector((0, 0, H * z))).length if hit[0] is not None else 0.0
        tiefe.append(summe)
    # geglättet über ±15°, kleinster Halbmesser = Eingang
    glatt = [sum(tiefe[(i + k) % 72] for k in range(-3, 4)) for i in range(72)]
    i = min(range(72), key=lambda k: glatt[k]); a = i * 2 * math.pi / 72
    dreh = -math.pi / 2 - a
    c, s_ = math.cos(dreh), math.sin(dreh)
    for v in me.vertices: v.co.x, v.co.y = v.co.x * c - v.co.y * s_, v.co.x * s_ + v.co.y * c
    me.update()
    return math.degrees(a)


# ----------------------------------------------------------------- Färben aus der Ansichtstafel
def ansichten(vorlage, ordner=None):
    """Vier Ansichten der Tafel: (Bild, Blickrichtung zur Kamera, u-Achse, Objektrahmen im Bild)."""
    img = bpy.data.images.load(os.path.join(ordner or VORLAGEN, vorlage + ".jpg"))
    w, h = img.size
    px = list(img.pixels)   # RGBA, Zeilen von unten
    def pixel(x, y):
        i = (y * w + x) * 4
        return px[i], px[i + 1], px[i + 2]
    # Bildviertel (Blender-Bildzeilen laufen von unten): vorn oben links, links oben rechts, hinten unten links, rechts unten rechts
    viertel = {"vorn": (0, h // 2), "links": (w // 2, h // 2), "hinten": (0, 0), "rechts": (w // 2, 0)}
    # Kamera: vorn steht bei −Y (u = +X), hinten bei +Y (u = −X), „links“ bei +X (u = +Y), „rechts“ bei −X (u = −Y)
    achsen = {"vorn": (Vector((0, -1, 0)), Vector((1, 0, 0))), "hinten": (Vector((0, 1, 0)), Vector((-1, 0, 0))),
              "links": (Vector((1, 0, 0)), Vector((0, 1, 0))), "rechts": (Vector((-1, 0, 0)), Vector((0, -1, 0)))}
    out = {}
    for n, (x0, y0) in viertel.items():
        grund = pixel(x0 + 4, y0 + 4)
        xs, ys = [], []
        for y in range(y0 + 2, y0 + h // 2 - 2, 2):
            for x in range(x0 + 2, x0 + w // 2 - 2, 2):
                c = pixel(x, y)
                if sum(abs(c[i] - grund[i]) for i in range(3)) > 0.12: xs.append(x); ys.append(y)
        # Kontaktschatten unten: die Breite nur oberhalb der untersten 6 % der Objekthöhe messen
        y_lo, y_hi = min(ys), max(ys); grenze = y_lo + (y_hi - y_lo) * 0.06
        xo = [x for x, y in zip(xs, ys) if y > grenze] or xs
        rahmen = (min(xo), max(xo), y_lo, y_hi)
        out[n] = (pixel, achsen[n][0], achsen[n][1], rahmen, grund)
    return out


def faerbe(ob, views, verdeckt_dunkel=True):
    """Farbe je Fläche aus der Ansicht, in die die Normale am meisten zeigt. Verdeckte Flächen nehmen die nächstbeste
    Ansicht; ganz verdeckte werden dunkel (Zelte: Innenraum) oder bekommen die beste Ansicht etwas abgedunkelt (Bäume:
    Flächen im Inneren der Krone). Proben auf dem Bildhintergrund zählen nicht."""
    me = ob.data
    vs = [v.co for v in me.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    bvh = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    farben = []
    for f in me.polygons:
        c = f.center; nrm = f.normal
        reihe = sorted(views.items(), key=lambda kv: -nrm.dot(kv[1][1]))
        farbe = None; notfall = None
        for n, (pixel, zur_kamera, u_achse, (x0, x1, y0, y1), grund) in reihe:
            if nrm.dot(zur_kamera) < -0.2: break
            treffer = bvh.ray_cast(c + zur_kamera * 0.01, zur_kamera, 10.0)
            if treffer[0] is not None and verdeckt_dunkel: continue   # verdeckt
            umin = min(mn.dot(u_achse), mx.dot(u_achse)); umax = max(mn.dot(u_achse), mx.dot(u_achse))
            u = (c.dot(u_achse) - umin) / max(1e-6, umax - umin)
            v = (c.z - mn.z) / max(1e-6, mx.z - mn.z)
            x = int(x0 + u * (x1 - x0)); y = int(y0 + v * (y1 - y0))
            # über die Fläche im Bild mitteln (Halbmesser aus der Flächengröße, 2–7 Pixel), Median gegen Kanten
            rad = int(max(2, min(7, math.sqrt(f.area) / max(1e-6, umax - umin) * (x1 - x0) * 0.5)))
            proben = [pixel(min(max(x + dx, 0), 10 ** 6), y + dy) for dy in range(-rad, rad + 1, 2) for dx in range(-rad, rad + 1, 2)]
            proben = [p for p in proben if sum(abs(p[i] - grund[i]) for i in range(3)) > 0.12]
            if not proben: continue   # nur Hintergrund getroffen (Rand des Umrisses)
            wert = tuple(sorted(p[i] for p in proben)[len(proben) // 2] for i in range(3))
            if treffer[0] is not None:   # nur ohne verdeckt_dunkel: merken, falls keine freie Ansicht kommt
                if notfall is None: notfall = tuple(x * 0.7 for x in wert)
                continue
            farbe = wert; break
        if farbe is None: farbe = notfall
        farben.append(farbe if farbe is not None else (0.06, 0.05, 0.05))
    return glaette(me, farben)


def glaette(me, farben, runden=3, schwelle=0.16):
    """Nachbarflächen mit ähnlicher Farbe angleichen (bilateral): Fellbahnen und Knochen werden einheitlich,
    die Grenze zwischen beiden bleibt."""
    nachbarn = [[] for _ in me.polygons]; kante = {}
    for f in me.polygons:
        for ek in f.edge_keys: kante.setdefault(ek, []).append(f.index)
    for fs in kante.values():
        for i in fs:
            for j in fs:
                if i != j: nachbarn[i].append(j)
    for _ in range(runden):
        neu = []
        for i, c in enumerate(farben):
            acc = list(c); w = 1.0
            for j in nachbarn[i]:
                d = sum(abs(farben[j][k] - c[k]) for k in range(3))
                if d < schwelle: acc = [acc[k] + farben[j][k] for k in range(3)]; w += 1
            neu.append(tuple(a / w for a in acc))
        farben = neu
    return farben


def verdichte(farben, k, seed=1):
    """k-Mittel auf den Flächenfarben (sRGB); Rückgabe Töne und Index je Fläche."""
    rng = random.Random(seed)
    pts = list(farben); mitten = [pts[i] for i in rng.sample(range(len(pts)), k)]
    for _ in range(25):
        gruppen = [[] for _ in range(k)]; idx = []
        for p in pts:
            j = min(range(k), key=lambda m: sum((p[i] - mitten[m][i]) ** 2 for i in range(3))); gruppen[j].append(p); idx.append(j)
        mitten = [tuple(sum(q[i] for q in g) / len(g) for i in range(3)) if g else mitten[m] for m, g in enumerate(gruppen)]
    return mitten, idx   # Bildpixel einer 8-Bit-JPG liefert Blender unverändert, also schon sRGB


def materialien(ob, name, toene, idx, winter=None):
    me = ob.data; me.materials.clear(); farben = {}
    for j, t in enumerate(toene):
        mn = "%s_F%02d" % (name, j); farben[mn] = t
        m = bpy.data.materials.get(mn) or bpy.data.materials.new(mn); m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*lp.srgb_to_linear(t), 1.0)
        me.materials.append(m)
    if winter is not None:
        sn = "%s_Schnee" % name; farben[sn] = SCHNEE
        m = bpy.data.materials.get(sn) or bpy.data.materials.new(sn); m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*lp.srgb_to_linear(SCHNEE), 1.0)
        me.materials.append(m)
    for f, j in zip(me.polygons, idx):
        f.material_index = len(toene) if (winter is not None and f.index in winter) else j
    return farben


# ----------------------------------------------------------------- Gerüst für die Baustufen
def stab(bm, a, b, r, n=5):
    a, b = Vector(a), Vector(b); d = (b - a).normalized()
    q = d.orthogonal().normalized(); p = d.cross(q)
    ra = [bm.verts.new(a + (q * math.cos(i * 2 * math.pi / n) + p * math.sin(i * 2 * math.pi / n)) * r) for i in range(n)]
    rb = [bm.verts.new(b + (q * math.cos(i * 2 * math.pi / n) + p * math.sin(i * 2 * math.pi / n)) * r * 0.8) for i in range(n)]
    for i in range(n):
        bm.faces.new((ra[i], ra[(i + 1) % n], rb[(i + 1) % n], rb[i]))
    bm.faces.new(list(reversed(ra))); bm.faces.new(rb)


def bogen(bm, mitte_xy, radius, hoehe, winkel, r, teile=7):
    """Halbkreisbogen über dem Boden (Rute, Stoßzahn) in Richtung winkel."""
    dx, dy = math.cos(winkel), math.sin(winkel)
    pts = [Vector((mitte_xy[0] + dx * radius * math.cos(math.pi * i / teile), mitte_xy[1] + dy * radius * math.cos(math.pi * i / teile),
                   hoehe * math.sin(math.pi * i / teile))) for i in range(teile + 1)]
    for i in range(teile): stab(bm, pts[i], pts[i + 1], r, 4)


def geruest(art, R, H, name):
    """Gerüst als eigenes Objekt mit zwei Materialien (Holz, Knochen)."""
    me = bpy.data.meshes.new(name + "_Geruest"); bm = bmesh.new()
    if art == "stangen":
        for i in range(9):
            a = i * 2 * math.pi / 9 + math.pi / 9
            stab(bm, (R * 0.95 * math.cos(a), R * 0.95 * math.sin(a), 0), (0.08 * math.cos(a), 0.08 * math.sin(a), H * 1.12), 0.022)
    elif art == "ruten":
        for k in range(4): bogen(bm, (0, 0), R * 0.95, H * 0.98, k * math.pi / 4, 0.018)
        for z in (0.35, 0.65):   # waagrechte Ringe
            rr = R * 0.95 * math.cos(math.asin(z)); n = 12
            for i in range(n):
                a0, a1 = i * 2 * math.pi / n, (i + 1) * 2 * math.pi / n
                stab(bm, (rr * math.cos(a0), rr * math.sin(a0), H * z), (rr * math.cos(a1), rr * math.sin(a1), H * z), 0.014, 4)
    else:   # knochen: Ring aus Knochenstümpfen, Stoßzahnbögen über dem Eingang, Dachsparren
        for i in range(14):
            a = i * 2 * math.pi / 14
            if abs(math.atan2(math.sin(a + math.pi / 2), math.cos(a + math.pi / 2))) < 0.35: continue   # Eingang (−Y) frei
            stab(bm, (R * 0.9 * math.cos(a), R * 0.9 * math.sin(a), 0), (R * 0.86 * math.cos(a), R * 0.86 * math.sin(a), H * 0.35), 0.06, 6)
        for s in (-1, 1): bogen(bm, (s * R * 0.18, -R * 0.85), R * 0.25, H * 0.75, math.pi / 2, 0.04)
        for i in range(8):
            a = i * 2 * math.pi / 8 + math.pi / 8
            stab(bm, (R * 0.86 * math.cos(a), R * 0.86 * math.sin(a), H * 0.33), (0.1 * math.cos(a), 0.1 * math.sin(a), H * 0.95), 0.025)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name + "_Geruest", me); bpy.context.scene.collection.objects.link(ob)
    mat_name = "%s_%s" % (name, "Knochen" if art == "knochen" else "Holz")
    farbe = (0.86, 0.80, 0.66) if art == "knochen" else (0.42, 0.29, 0.17)
    m = bpy.data.materials.get(mat_name) or bpy.data.materials.new(mat_name); m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*lp.srgb_to_linear(farbe), 1.0)
    me.materials.append(m)
    return ob, {mat_name: farbe}


def kopie(ob, name):
    cp = ob.copy(); cp.data = ob.data.copy(); cp.name = name; bpy.context.scene.collection.objects.link(cp); return cp


def schneide(ob, zmax):
    """Nur Flächen, deren Mitte unter zmax liegt."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    weg = [f for f in bm.faces if f.calc_center_median().z > zmax]
    bmesh.ops.delete(bm, geom=weg, context="FACES"); bm.to_mesh(ob.data); bm.free()


def verbinde(obs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); ob = bpy.context.view_layer.objects.active; ob.name = name
    return ob


# ----------------------------------------------------------------- Ablauf
def baue(name, a):
    datei, vorlage, durchmesser, art = ZELTE[name]
    ob = lade(datei); ausrichten(ob, durchmesser)
    platte = bodenplatte_weg(ob); ausrichten(ob, durchmesser)
    tuer = eingang_nach_vorn(ob)
    print("ZELT %s: Bodenplatte %d Flächen weg, Eingang lag bei %.0f°" % (name, platte, tuer))
    views = ansichten(vorlage)
    farben = faerbe(ob, views)
    me = ob.data; H = max(v.co.z for v in me.vertices); R = durchmesser / 2
    toene, idx = verdichte(farben, FARBEN)
    winter = {f.index for f in me.polygons if f.normal.z > 0.55 and f.center.z > H * 0.25}
    berichte = []
    objs = []
    for jz in JZ:
        cp = kopie(ob, "%s_%s" % (name, jz))
        cols = materialien(cp, name, toene, idx, winter if jz == "Winter" else None)
        lp.export(cp, a.out, cp.name, cols, save_blend=(jz == "Winter")); berichte.append(lp.stats(cp)); objs.append(cp)
    # Baustufen
    for n, anteil in enumerate(STUFEN, start=1):
        g, gcols = geruest(art, R, H, "Bau_%s_%d" % (name, n))
        teile = [g]; cols = dict(gcols)
        if anteil > 0:
            h = kopie(ob, "Bau_%s_%d_Huelle" % (name, n)); cols.update(materialien(h, name, toene, idx)); schneide(h, H * anteil); teile.append(h)
        st = verbinde(teile, "Bau_%s_%d" % (name, n))
        lp.export(st, a.out, st.name, cols, save_blend=False); berichte.append(lp.stats(st)); objs.append(st)
    json.dump({"vorlage": vorlage, "meshy": datei, "durchmesser": durchmesser, "hoehe": round(H, 3), "toene": len(toene),
               "winterflaechen": len(winter), "flaechen": len(me.polygons)}, open(os.path.join(a.out, name + ".zelt.json"), "w"), indent=1)
    bpy.data.objects.remove(ob, do_unlink=True)
    for b in berichte: print(b)
    return objs


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--out", default=os.path.abspath(OUT))
    ap.add_argument("--render", action="store_true")
    ap.add_argument("--render-dir", default=os.path.abspath(os.path.join(HIER, "..", "..", "Docs", "Modelle")))
    a = ap.parse_args()
    reihen = []
    for name in ZELTE:
        if a.only and name not in a.only.split(","): continue
        reihen.append(baue(name, a))
        if a.render:
            objs = reihen[-1]
            for i, o in enumerate(objs): o.location = (i * 2.6, 0, 0)
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join("/private/tmp/claude-501/s/596113034250/scratchpad", name + "_alle.blend"))


if __name__ == "__main__":
    main()
