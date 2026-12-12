#!/usr/bin/env python3
"""Vorschau der Unity-Schauszene „Landschaft" ohne Unity: importiert alle FBX aus Assets/Landschaft,
stellt sie wie das Editor-Skript LandschaftSzene.cs auf (Gruppen, je Modell eine Reihe mit vier
Jahreszeiten-Spalten, Einzelmodelle als Raster) und rendert eine Übersicht nach Docs/Modelle.
Nutzung: python3 szene_vorschau.py [--gruppe Baeume]"""
import argparse, glob, math, os, re, sys
import bpy
import lowpoly as lp

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Landschaft"))
DOCS = os.path.normpath(os.path.join(HERE, "..", "..", "Docs", "Modelle"))
SEASONS = ["Fruehling", "Sommer", "Herbst", "Winter"]
GROUND = [(0.55, 0.78, 0.40), (0.42, 0.68, 0.30), (0.72, 0.55, 0.25), (0.90, 0.93, 0.96)]
ORDER = ["Baeume", "Totholz", "Pflanzen", "Steine", "Wasser", "Lager", "Tiere", "Menschen", "Gegenstaende", "Heilig"]

def models(group):
    """{name: {season_idx|None: path}}"""
    out = {}
    for f in sorted(glob.glob(os.path.join(ROOT, group, "*.fbx"))):
        base = os.path.splitext(os.path.basename(f))[0]
        season = None; name = base
        for i, s in enumerate(SEASONS):
            if base.endswith("_" + s): season = i; name = base[: -len(s) - 1]
        out.setdefault(name, {})[season] = f
    return out

FIXED = set()
def fix_colors():
    """Die FBX tragen sRGB-Werte (für Unity); Blender liest sie als linear → hier zurückrechnen."""
    for m in bpy.data.materials:
        if m.name in FIXED or not m.use_nodes: continue
        FIXED.add(m.name)
        bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if not bsdf: continue
        c = bsdf.inputs["Base Color"].default_value
        c[0], c[1], c[2] = lp.srgb_to_linear((c[0], c[1], c[2]))

def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    roots = [o for o in new if o.parent is None]
    for o in new:
        if o.animation_data: o.animation_data.action = None
    fix_colors()
    bpy.context.view_layer.update()
    size = 0.0
    for o in new:
        if o.type == "MESH": size = max(size, o.dimensions.x, o.dimensions.y)
    return roots, max(size, 0.3)

def move(roots, loc):
    for r in roots: r.location = (r.location.x + loc[0], r.location.y + loc[1], r.location.z + loc[2])

def plane(x, y, w, d, col, name):
    bpy.ops.mesh.primitive_plane_add(size=1, location=(x, y, -0.002))
    pl = bpy.context.object; pl.scale = (w, d, 1)
    pl.data.materials.append(lp.make_material(name, col))

def build_group(g, x0, y0):
    """Stellt eine Gruppe ab (x0, y0) auf; gibt (Länge, Breite, Anzahl) zurück."""
    ms = models(g)
    seasonal = {n: v for n, v in ms.items() if any(k is not None for k in v)}
    singles = {n: v[None] for n, v in ms.items() if None in v and len(v) == 1}
    # Pass 1: importieren und messen
    rows = []
    for name, v in sorted(seasonal.items()):
        cells = []
        for s in range(4):
            path = v.get(s) or v.get(None)
            cells.append(import_fbx(path) if path else ([], 0.0))
        rows.append((name, cells, max(c[1] for c in cells)))
    sing = [(name, *import_fbx(path)) for name, path in sorted(singles.items())]
    # Pass 2: aufstellen
    gap = max([r[2] for r in rows] + [0.8]) * 1.15 + 0.6
    y = y0; width = 4 * gap; n = 0
    for name, cells, size in rows:
        depth = size * 1.15 + 0.6
        for s, (roots, sz) in enumerate(cells):
            x = x0 + (s - 1.5) * gap
            plane(x, y + depth / 2, gap, depth, GROUND[s], "Boden_%d" % s)
            if roots: move(roots, (x, y + depth / 2, 0)); n += 1
        y += depth
    if sing:
        cell = max(e[2] for e in sing) * 1.15 + 0.5
        if not rows:   # Gruppe nur aus Einzelmodellen: Raster mit 4–6 Spalten, Breite daraus
            cols = 4 if len(sing) <= 24 else 6
            width = cols * cell
        else:
            cols = max(1, int(width // cell))
        for i, (name, roots, sz) in enumerate(sing):
            c, r = i % cols, i // cols
            x = x0 + (c - (cols - 1) / 2) * cell
            yy = y + r * cell + cell / 2
            plane(x, yy, cell, cell, (0.80, 0.80, 0.70), "Boden_Einzel")
            move(roots, (x, yy, 0)); n += 1
        y += (-(-len(sing) // cols)) * cell
    return y - y0, width, n

def build(groups, cols=1):
    lp.new_scene()
    # Gruppen in Spalten verteilen (für das Gesamtbild), sonst untereinander
    x = 0.0; col_len = []; col_w = []; total = 0
    per_col = -(-len(groups) // cols)
    for k in range(0, len(groups), per_col):
        y = 0.0; w = 0.0
        for g in groups[k:k + per_col]:
            if not models(g): continue
            length, width, n = build_group(g, x, y)
            total += n; y += length + 2.0; w = max(w, width)
        col_len.append(y); col_w.append(w)
        x += w + 3.0
    length = max(col_len); width = sum(col_w) + 3.0 * (len(col_w) - 1)
    # Szene um die Mitte zentrieren
    cx = (width - col_w[-1]) / 2 if cols > 1 else 0.0
    for o in bpy.data.objects:
        if o.parent is None: o.location.x -= cx
    return length, width, total

def render(name, length, width, res=(2400, 3000), samples=32):
    sc = bpy.context.scene
    cy = length / 2 - 1
    dist = max(length * 0.75, width * 1.1)
    bpy.ops.object.camera_add(location=(dist * 0.45, cy - dist * 0.8, dist * 0.85))
    cam = bpy.context.object; cam.data.lens = 35; sc.camera = cam
    cam.data.clip_end = 10000
    target = bpy.data.objects.new("Ziel", None); sc.collection.objects.link(target); target.location = (0, cy, 0)
    c = cam.constraints.new("TRACK_TO"); c.target = target; c.track_axis = "TRACK_NEGATIVE_Z"; c.up_axis = "UP_Y"
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(40), math.radians(15), math.radians(30)))
    sun = bpy.context.object; sun.data.energy = 4; sun.data.angle = math.radians(5)
    sc.world = bpy.data.worlds.new("Welt"); sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.55, 0.70, 0.90, 1)
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = samples; sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.view_settings.view_transform = "Standard"
    os.makedirs(DOCS, exist_ok=True)
    sc.render.filepath = os.path.join(DOCS, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("Saved:", sc.render.filepath)

if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("--gruppe"); ap.add_argument("--samples", type=int, default=32)
    a = ap.parse_args()
    if a.gruppe:
        length, width, n = build([a.gruppe])
        print(f"Szene {a.gruppe}: {n} Modelle, Länge {length:.1f}, Breite {width:.1f}")
        render("Szene_Landschaft_" + a.gruppe, length, width, res=(2400, 1600), samples=a.samples)
    else:
        for g in ORDER:   # je Gruppe ein Bild, wie die Gruppenblöcke der Unity-Szene
            length, width, n = build([g])
            print(f"Szene {g}: {n} Modelle, Länge {length:.1f}, Breite {width:.1f}")
            render("Szene_Landschaft_" + g, length, width, res=(2400, 1600), samples=a.samples)
        length, width, n = build(ORDER, cols=4)
        print(f"Szene gesamt: {n} Modelle, Länge {length:.1f}, Breite {width:.1f}")
        render("Szene_Landschaft", length, width, res=(2400, 2000), samples=a.samples)
