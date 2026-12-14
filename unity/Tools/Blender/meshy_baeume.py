#!/usr/bin/env python3
"""Meshy-Bäume für das Spiel: färben, vier Jahreszeiten (Wiki: Objekte, Bäume aus Meshy).

Eingabe: `Tools/Meshy/baeume/modelle/<Baum>.glb` (Meshy smart-topology, ohne Textur), bei Laubbäumen dazu
`<Baum>_Winter.glb` (kahl, aus dem bearbeiteten Winterbild), und die Ansichtstafeln
`Docs/Modelle/Vorlagen/Baeume/<Baum>[_Winter].jpg` (2 × 2: vorn, links, hinten, rechts).

1. Ausrichten: Bodenplatte (mitgebauter Kontaktschatten) und kleine lose Teile am Boden weg, Stammfuß auf den
   Nullpunkt, Höhe auf HOEHE.
2. Färben wie die Zelte (`meshy_zelte.faerbe`): Farbe je Fläche aus der passenden Ansicht, 10 Töne. Jeder Ton ist
   Laub (grün) oder Holz.
3. Jahreszeiten:
   - Laubbaum: Frühling heller, gelbgrün, 7 % der oberen Laubflächen blühen weiß-rosa; Sommer helles, kräftiges
     Grün (`sattgruen`);
     Herbst je Laubbüschel rot, orange oder gold (Helligkeit vom Sommerton); Winter das kahle Modell mit Schnee
     aus der Vorlage und auf den Flächen nach oben. Fehlt das Wintermodell: das Laub wird gelöscht, Stamm und Äste
     bleiben, Schnee auf den Ästen nach oben.
   - Nadelbaum, Mammutbaum: kräftiges kühles Grün (`nadelgruen`), Frühling hellere Triebe auf den Flächen nach oben, Herbst etwas oliv,
     Winter Schnee auf allen Flächen nach oben (Normale z > 0,45).
4. Ausgabe nach Assets/Landschaft/Baeume_Meshy/<Name>_<Jz>.fbx, gleiche Namen wie die Low-Poly-Bäume in
   Assets/Landschaft/Baeume, damit das Spiel zwischen beiden umschalten kann.

Aufruf: Blender -b --python blender_run.py -- meshy_baeume.py [--only Laubbaum_01] [--out <ordner>]
"""
import argparse, colorsys, json, math, os
import bpy, bmesh
from mathutils import Vector
import lowpoly as lp
from meshy_zelte import ansichten, faerbe, verdichte, bodenplatte_weg, kopie

HIER = os.path.dirname(os.path.abspath(__file__))
MESHY = os.path.join(HIER, "..", "Meshy", "baeume", "modelle")
VORLAGEN = os.path.join(HIER, "..", "..", "Docs", "Modelle", "Vorlagen", "Baeume")
OUT = os.path.join(HIER, "..", "..", "Assets", "Landschaft", "Baeume_Meshy")

# Name im Spiel: (Meshy-Datei und Vorlage, Art, Höhe in Einheiten)
BAEUME = {
    "Laubbaum_01": ("Eiche", "laub", 2.5),
    "Laubbaum_02": ("Buche", "laub", 2.9),
    "Laubbaum_03": ("Birke", "laub", 2.7),
    "Nadelbaum_01": ("Fichte", "nadel", 3.0),
    "Nadelbaum_02": ("Kiefer", "nadel", 2.9),
    "Nadelbaum_03": ("Tanne", "nadel", 3.0),
    "Mammutbaum_01": ("Mammutbaum", "nadel", 5.4),
}
JZ = ["Fruehling", "Sommer", "Herbst", "Winter"]
FARBEN = 10
SCHNEE = (0.93, 0.96, 0.98)
BLUETE = (0.96, 0.88, 0.90)
HERBST = [(0.66, 0.20, 0.09), (0.86, 0.46, 0.12), (0.90, 0.70, 0.20)]


def lade(datei, neu=True):
    if neu: lp.new_scene()
    vorher = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(MESHY, datei + ".glb"))
    dazu = [o for o in bpy.data.objects if o not in vorher]
    obs = [o for o in dazu if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in dazu:
        if o != ob and o.name in bpy.data.objects: bpy.data.objects.remove(o, do_unlink=True)
    ob.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob


def ausrichten(ob, hoehe):
    """Höhe auf `hoehe`, Stammfuß (Mittel der untersten 3 % der Ecken) auf den Nullpunkt."""
    me = ob.data; zs = [v.co.z for v in me.vertices]; z0, z1 = min(zs), max(zs)
    fuss = [v.co for v in me.vertices if v.co.z < z0 + (z1 - z0) * 0.03]
    mx = sum(v.x for v in fuss) / len(fuss); my = sum(v.y for v in fuss) / len(fuss)
    k = hoehe / (z1 - z0)
    for v in me.vertices: v.co = Vector(((v.co.x - mx) * k, (v.co.y - my) * k, (v.co.z - z0) * k))
    me.update()


def lose_teile_weg(ob):
    """Kleine Inseln, die ganz unten liegen (Flecken aus dem Nachbarbild, Schattenreste), entfernen."""
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.faces.ensure_lookup_table()
    H = max(v.co.z for v in bm.verts); gesehen = set(); weg = []
    for f in bm.faces:
        if f.index in gesehen: continue
        insel = []; stapel = [f]; gesehen.add(f.index)
        while stapel:
            g = stapel.pop(); insel.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in gesehen: gesehen.add(h.index); stapel.append(h)
        if len(insel) < 40 and max(v.co.z for g in insel for v in g.verts) < H * 0.06: weg += insel
    bmesh.ops.delete(bm, geom=weg, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(ob.data); bm.free()
    return len(weg)


def normalen_nach_aussen(ob):
    """Meshy liefert die Normalen teils nach innen; einheitlich nach außen drehen (wählt die richtige Ansicht)."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(ob.data); bm.free(); ob.data.update()


def ist_laub(c):
    h, sat, v = colorsys.rgb_to_hsv(*c); return 0.13 < h < 0.50 and sat > 0.12 and v > 0.06


def toene_baum(ob, farben, winter=False):
    """Laub und Holz getrennt verdichten (6 und 4 Töne), damit sich dunkles Grün und Rinde nicht mischen; Laub etwas
    kräftiger. Helle graue Flächen ganz unten sind mitgefärbter Bodenschatten: sie nehmen den Rindenton."""
    me = ob.data; H = max(v.co.z for v in me.vertices)
    laub = [ist_laub(c) and not ist_schnee(c) for c in farben]
    if not winter:   # helle graue Glanzlichter mitten im Laub sind Laub: mehrheitlich von Laub umgeben → Laub, Ton des Nachbarn
        nachbarn = [[] for _ in me.polygons]; kanten = {}
        for f in me.polygons:
            for ek in f.edge_keys: kanten.setdefault(ek, []).append(f.index)
        for fs in kanten.values():
            for i in fs: nachbarn[i] += [j for j in fs if j != i]
        for _ in range(3):
            for f in me.polygons:
                i = f.index; c = farben[i]; h_, sat, v = colorsys.rgb_to_hsv(*c)
                if laub[i] or sat > 0.18 or v < 0.4 or not nachbarn[i]: continue
                gruen = [j for j in nachbarn[i] if laub[j]]
                if len(gruen) * 2 > len(nachbarn[i]): laub[i] = True; farben[i] = farben[gruen[0]]
    holz = [c for c, l in zip(farben, laub) if not l and not ist_schnee(c)] or [(0.3, 0.22, 0.15)]
    rinde = tuple(sorted(c[i] for c in holz)[len(holz) // 2] for i in range(3))
    for f in me.polygons:
        c = farben[f.index]
        if f.center.z < H * 0.08 and min(c) > 0.5 and max(c) - min(c) < 0.12 and not (winter and f.normal.z > 0.5): farben[f.index] = rinde
    toene, idx = [], [0] * len(farben)
    for gruppe, k in ((True, 6), (False, 4)):
        nr = [i for i, l in enumerate(laub) if l == gruppe]
        if not nr: continue
        t, j = verdichte([farben[i] for i in nr], min(k, len(nr)))
        if gruppe: t = [kraeftiger(x) for x in t]
        for i, jj in zip(nr, j): idx[i] = len(toene) + jj
        toene += t
    return toene, idx


def sattgruen(c):
    """Sommerlaub der Laubbäume: frisches, helles, kräftiges Grün. Farbton zum reinen Grün hin (0,29), Sättigung
    mindestens 0,62, Helligkeit × 1,45 (dunkle Töne bleiben dunkler als helle, die Facetten bleiben lesbar)."""
    h, sat, v = colorsys.rgb_to_hsv(*c)
    return colorsys.hsv_to_rgb(h + (0.29 - h) * 0.6, max(0.62, min(0.9, sat * 1.4)), min(0.92, v * 1.6 + 0.06))


def nadelgruen(c):
    """Nadeln: kräftiges, kühles Grün; die Vorlage wirkt im Spiellicht sonst grau-silbern."""
    h, sat, v = colorsys.rgb_to_hsv(*c)
    return colorsys.hsv_to_rgb(h + (0.37 - h) * 0.6, max(0.5, min(0.85, sat * 1.6)), min(0.8, v * 1.25 + 0.03))


def kraeftiger(c, faktor=1.3):
    h, sat, v = colorsys.rgb_to_hsv(*c); return colorsys.hsv_to_rgb(h, min(1.0, sat * faktor), min(1.0, v * 1.2))


def ist_schnee(c):
    return min(c) > 0.72 and max(c) - min(c) < 0.12


def mische(a, b, t): return tuple(a[i] * (1 - t) + b[i] * t for i in range(3))


def hell(c): return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


def buesche(c, groesse=0.35):
    """Gleiche Zahl für Flächen eines Laubbüschels (grobes Raster), damit ein Büschel einheitlich färbt."""
    return hash((int(math.floor(c.x / groesse)), int(math.floor(c.y / groesse)), int(math.floor(c.z / groesse)))) & 0xffff


def setze(ob, name, toene_je_flaeche):
    """Materialien aus den Flächenfarben: gleiche Farben teilen ein Material `<Name>_F<nn>`."""
    me = ob.data; me.materials.clear(); index = {}; farben = {}
    for f, t in zip(me.polygons, toene_je_flaeche):
        t = tuple(round(x, 3) for x in t)
        if t not in index:
            mn = "%s_F%02d" % (name, len(index)); index[t] = len(index); farben[mn] = t
            m = bpy.data.materials.get(mn) or bpy.data.materials.new(mn); m.use_nodes = True
            m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*lp.srgb_to_linear(t), 1.0)
            me.materials.append(m)
        f.material_index = index[t]
    return farben


def faerbe_baum(name, datei, hoehe, neu=True):
    ob = lade(datei, neu); ausrichten(ob, hoehe)
    platte = bodenplatte_weg(ob); lose = lose_teile_weg(ob); ausrichten(ob, hoehe)
    normalen_nach_aussen(ob)
    farben = faerbe(ob, ansichten(datei, VORLAGEN), verdeckt_dunkel=False)
    toene, idx = toene_baum(ob, farben, winter=datei.endswith("_Winter"))
    print("BAUM %s (%s): Platte %d, lose %d Flächen, %d Flächen, Töne %s" % (name, datei, platte, lose, len(ob.data.polygons),
          " ".join("%s%.2f/%.2f/%.2f" % ("L" if ist_laub(t) else "S" if ist_schnee(t) else "H", *t) for t in toene)))
    return ob, toene, idx


def baue(name, a):
    datei, art, hoehe = BAEUME[name]
    if not os.path.exists(os.path.join(MESHY, datei + ".glb")): print("BAUM %s: %s.glb fehlt, übersprungen" % (name, datei)); return []
    ob, toene, idx = faerbe_baum(name, datei, hoehe)
    me = ob.data; H = hoehe; objs = []
    for jz in JZ:
        if jz == "Winter" and art == "laub" and os.path.exists(os.path.join(MESHY, datei + "_Winter.glb")):
            w, wt, wi = faerbe_baum(name, datei + "_Winter", hoehe, neu=False)
            t = [SCHNEE if (f.normal.z > 0.6 and f.center.z > H * 0.3) else wt[j] for f, j in zip(w.data.polygons, wi)]
            cp = w; cp.name = "%s_%s" % (name, jz)
        else:
            cp = kopie(ob, "%s_%s" % (name, jz)); t = []
            for f, j in zip(cp.data.polygons, idx):
                c = toene[j]; laub = ist_laub(c); oben = f.normal.z
                if art == "laub":
                    if laub and jz in ("Fruehling", "Sommer"): c = sattgruen(c)
                    if jz == "Fruehling" and laub:
                        c = BLUETE if (oben > 0.3 and buesche(f.center, 0.12) % 100 < 7) else mische(c, (0.66, 0.86, 0.34), 0.40)
                    elif jz == "Herbst" and laub:
                        h = HERBST[buesche(f.center) % 3]; c = tuple(min(1.0, x * (0.55 + hell(toene[j]) * 1.4)) for x in h)
                    elif jz == "Winter":   # kein Wintermodell: Laub fällt weg (unten), Schnee auf den Ästen
                        c = None if laub else (SCHNEE if (oben > 0.5 and f.center.z > H * 0.3) else c)
                else:
                    if laub: c = nadelgruen(c)
                    if jz == "Fruehling" and laub and oben > 0.3: c = mische(c, (0.50, 0.70, 0.26), 0.35)
                    elif jz == "Herbst" and laub: c = mische(c, (0.40, 0.42, 0.20), 0.20)
                    elif jz == "Winter" and oben > 0.45 and f.center.z > H * 0.15: c = SCHNEE
                t.append(c)
        if any(c is None for c in t):   # kahl: Laubflächen löschen, die Reihenfolge der übrigen bleibt
            bm = bmesh.new(); bm.from_mesh(cp.data); bm.faces.ensure_lookup_table()
            for i, c in enumerate(t): bm.faces[i].tag = c is None
            # was danach nicht mehr am Stamm hängt (dunkle Laubreste), fällt mit weg
            start = min((f for f in bm.faces if not f.tag), key=lambda f: f.calc_center_median().z)
            dran = {start}; stapel = [start]
            while stapel:
                g = stapel.pop()
                for e in g.edges:
                    for h in e.link_faces:
                        if not h.tag and h not in dran: dran.add(h); stapel.append(h)
            weg = [f for f in bm.faces if f.tag or f not in dran]
            behalten = [i for i, f in enumerate(bm.faces) if f in dran]
            bmesh.ops.delete(bm, geom=weg, context="FACES")
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
            bm.to_mesh(cp.data); bm.free(); t = [t[i] for i in behalten]
        cols = setze(cp, name, t)
        lp.export(cp, a.out, cp.name, cols, save_blend=False); print(lp.stats(cp)); objs.append(cp)
    bpy.data.objects.remove(ob, do_unlink=True)
    json.dump({"meshy": datei, "art": art, "hoehe": hoehe, "toene": [list(t) for t in toene]},
              open(os.path.join(a.out, name + ".baum.json"), "w"), indent=1)
    return objs


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--out", default=os.path.abspath(OUT))
    a = ap.parse_args(); os.makedirs(a.out, exist_ok=True)
    for name in BAEUME:
        if a.only and name not in a.only.split(","): continue
        baue(name, a)


if __name__ == "__main__":
    main()
