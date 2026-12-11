#!/usr/bin/env python3
"""Nadelbaum (Low Poly) für Unity – erzeugt mit Blender als Python-Modul (bpy).

Nur Farben, keine Texturen: jede Fläche gehört zu einem Material mit einer
Grundfarbe (Rinde, Nadeln dunkel, Nadeln hell, Nadeln Unterseite). Zusätzlich
liegen dieselben Farben als Vertex-Farben im Mesh.

Maßstab (siehe unity/Docs/Modelle/README.md):
  1 Blender-/Unity-Einheit = 1 Spielfeld (Kachel). Ein Mensch im Spiel ist 0,68
  Einheiten hoch. Der prozedurale Voxel-Nadelbaum ist 2,25–2,75 Einheiten hoch,
  dieses Modell 2,6 (etwa 3,8 Menschen). Ursprung am Stammfuß, +Y ist oben in Unity.

Aufruf:  python3 nadelbaum.py [--out DIR] [--seed N] [--render]
"""
import argparse, math, os, random, sys
import bpy, bmesh
from mathutils import Vector

# ----------------------------------------------------------------- Maße
HEIGHT = 2.60          # Gesamthöhe in Einheiten (Kacheln)
TRUNK_H = 0.55         # sichtbarer Stamm bis zum ersten Kranz
TRUNK_R0 = 0.085       # Stammradius unten
TRUNK_R1 = 0.045       # Stammradius oben (unter der Spitze)
TIERS = 4              # Nadelkränze
TIER_R0 = 0.62         # Radius des untersten Kranzes (Ø 1,24 ≈ 1¼ Kacheln)
TIER_RTOP = 0.22       # Radius des obersten Kranzes
SIDES = 8              # Ecken je Kranz (zackig durch Wechsel der Radien)

# ----------------------------------------------------------------- Farben (sRGB)
COLORS = {
    "Rinde":            (0.42, 0.27, 0.14),
    "Nadeln_Dunkel":    (0.16, 0.42, 0.29),
    "Nadeln_Hell":      (0.25, 0.56, 0.36),
    "Nadeln_Unterseite":(0.11, 0.30, 0.22),
}

def srgb_to_linear(c):
    return tuple((v / 12.92) if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)

def make_material(name, rgb):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    lin = srgb_to_linear(rgb)
    bsdf.inputs["Base Color"].default_value = (*lin, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.9
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.1
    m.diffuse_color = (*lin, 1.0)   # für Workbench-Render und OBJ/MTL
    m.roughness = 0.9
    return m

# ----------------------------------------------------------------- Geometrie
def ring(bm, n, r, z, rot, jitter, rng, rz=0.0):
    """Ring aus n Vertices; jeder zweite Punkt etwas nach innen -> zackige Kontur."""
    vs = []
    for i in range(n):
        a = rot + i * 2 * math.pi / n
        rr = r * (1.0 if i % 2 == 0 else 0.78)
        rr *= 1 + rng.uniform(-jitter, jitter)
        zz = z + rng.uniform(-rz, rz)
        vs.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), zz)))
    return vs

def skirt(bm, faces_mat, ring_vs, apex, mat):
    """Kegel aus einem Ring zu einer Spitze (Fächer von Dreiecken)."""
    n = len(ring_vs)
    for i in range(n):
        f = bm.faces.new((ring_vs[i], ring_vs[(i + 1) % n], apex))
        faces_mat.append((f, mat))

def tube(bm, faces_mat, lower, upper, mat):
    n = len(lower)
    for i in range(n):
        f = bm.faces.new((lower[i], lower[(i + 1) % n], upper[(i + 1) % n], upper[i]))
        faces_mat.append((f, mat))

def build_tree(seed):
    rng = random.Random(seed)
    bm = bmesh.new()
    faces_mat = []
    mats = list(COLORS)
    M_RINDE, M_DUNKEL, M_HELL, M_UNTEN = range(4)

    # Stamm: 6-seitig, Wurzelansatz, Verjüngung bis in die Krone hinein.
    trunk_top = TRUNK_H + (HEIGHT - TRUNK_H) * 0.55
    rings = []
    for z, r in ((0.0, TRUNK_R0 * 1.35), (0.06, TRUNK_R0), (TRUNK_H, TRUNK_R0 * 0.8), (trunk_top, TRUNK_R1)):
        rings.append(ring(bm, 6, r, z, 0.0, 0.0, rng))
    faces_mat.append((bm.faces.new(list(reversed(rings[0]))), M_RINDE))  # Boden (zeigt nach unten)
    for a, b in zip(rings, rings[1:]):
        tube(bm, faces_mat, a, b, M_RINDE)
    faces_mat.append((bm.faces.new(rings[-1]), M_RINDE))

    # Kränze: von unten nach oben, überlappend; Spitze zeigt nach oben.
    span = HEIGHT - TRUNK_H
    for t in range(TIERS):
        f = t / (TIERS - 1)
        z0 = TRUNK_H + span * (0.0 + f * 0.70)               # Unterkante des Kranzes
        tier_h = span * (0.46 - 0.12 * f)                    # Kranzhöhe, oben kürzer
        r = TIER_R0 + (TIER_RTOP - TIER_R0) * f
        rot = (t % 2) * math.pi / SIDES + rng.uniform(-0.1, 0.1)
        rim = ring(bm, SIDES, r, z0, rot, 0.06, rng, rz=0.03)
        apex = bm.verts.new((rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02), z0 + tier_h))
        skirt(bm, faces_mat, rim, apex, M_HELL if t % 2 else M_DUNKEL)
        # Unterseite: flacher Kegel nach innen/unten, dunkler.
        under = bm.verts.new((0, 0, z0 - tier_h * 0.12))
        n = len(rim)
        for i in range(n):
            fc = bm.faces.new((rim[(i + 1) % n], rim[i], under))
            faces_mat.append((fc, M_UNTEN))

    # Spitze
    z0 = TRUNK_H + span * 0.78
    rim = ring(bm, 6, TIER_RTOP * 0.55, z0, 0.0, 0.04, rng)
    apex = bm.verts.new((0, 0, HEIGHT))
    skirt(bm, faces_mat, rim, apex, M_DUNKEL)
    under = bm.verts.new((0, 0, z0 - 0.04))
    for i in range(6):
        fc = bm.faces.new((rim[(i + 1) % 6], rim[i], under)); faces_mat.append((fc, M_UNTEN))

    bm.normal_update()
    for fc, mi in faces_mat:
        fc.material_index = mi
    return bm, mats

def make_object(name, seed):
    bm, mat_names = build_tree(seed)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for n in mat_names:
        me.materials.append(bpy.data.materials.get(n) or make_material(n, COLORS[n]))
    # Flat Shading und Vertex-Farben als zweite Quelle derselben Farbe
    me.shade_flat()
    col = me.color_attributes.new("Farbe", "BYTE_COLOR", "CORNER")
    for poly in me.polygons:
        rgb = srgb_to_linear(COLORS[mat_names[poly.material_index]])
        for li in poly.loop_indices:
            col.data[li].color = (*rgb, 1.0)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob

# ----------------------------------------------------------------- Export
def export(ob, out, name):
    """FBX und OBJ. Unity liest Materialfarben als sRGB, Blender rechnet linear: für den Export
    werden die Farben vorübergehend als sRGB-Zahlen eingetragen, damit sie in Unity stimmen."""
    os.makedirs(out, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    saved = {}
    for m in ob.data.materials:
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        saved[m.name] = (tuple(bsdf.inputs["Base Color"].default_value), tuple(m.diffuse_color))
        rgb = COLORS[m.name]
        bsdf.inputs["Base Color"].default_value = (*rgb, 1.0); m.diffuse_color = (*rgb, 1.0)
    try:
        _export_files(ob, out, name)
    finally:
        for m in ob.data.materials:
            bsdf = m.node_tree.nodes.get("Principled BSDF")
            bsdf.inputs["Base Color"].default_value, m.diffuse_color = saved[m.name]

def _export_files(ob, out, name):
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out, name + ".fbx"), use_selection=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", global_scale=1.0,
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        object_types={"MESH"}, mesh_smooth_type="FACE", use_mesh_modifiers=True,
        add_leaf_bones=False, path_mode="STRIP", colors_type="SRGB")
    import json
    json.dump({m: {"srgb": [round(v, 3) for v in rgb], "hex": "#%02X%02X%02X" % tuple(int(round(v * 255)) for v in rgb)}
               for m, rgb in COLORS.items()}, open(os.path.join(out, name + ".farben.json"), "w"), indent=2)
    bpy.ops.wm.obj_export(
        filepath=os.path.join(out, name + ".obj"), export_selected_objects=True,
        forward_axis="NEGATIVE_Z", up_axis="Y", export_materials=True,
        export_colors=True, export_triangulated_mesh=False, path_mode="STRIP")

def render(ob, out, name):
    """Vorschau mit Cycles auf der CPU (läuft ohne GPU): Baum, Mensch-Platzhalter (0,68), Kachelraster (1×1)."""
    sc = bpy.context.scene
    bpy.ops.mesh.primitive_plane_add(size=6, location=(0, 0, -0.002))
    bpy.context.object.data.materials.append(make_material("Boden", (0.70, 0.78, 0.46)))
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=6, y_subdivisions=6, size=6, location=(0, 0, 0))
    grid = bpy.context.object; grid.name = "Kacheln"
    grid.data.materials.append(make_material("Kachel", (0.45, 0.52, 0.28)))
    bpy.ops.object.modifier_add(type="WIREFRAME"); grid.modifiers[-1].thickness = 0.012
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.09, depth=0.68, location=(1.1, -0.3, 0.34))
    man = bpy.context.object; man.name = "Mensch_0.68"
    man.data.materials.append(make_material("Mensch", (0.85, 0.55, 0.35)))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.09, location=(1.1, -0.3, 0.74))
    bpy.context.object.data.materials.append(bpy.data.materials["Mensch"])
    bpy.ops.object.camera_add(location=(5.0, -4.6, 3.4))
    cam = bpy.context.object; cam.data.lens = 50; sc.camera = cam
    target = bpy.data.objects.new("Ziel", None); sc.collection.objects.link(target); target.location = (0, 0, HEIGHT * 0.5)
    c = cam.constraints.new("TRACK_TO"); c.target = target; c.track_axis = "TRACK_NEGATIVE_Z"; c.up_axis = "UP_Y"
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(40), math.radians(15), math.radians(30)))
    sun = bpy.context.object; sun.data.energy = 4; sun.data.angle = math.radians(5)
    sc.world = bpy.data.worlds.new("Welt"); sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.55, 0.70, 0.90, 1); bg.inputs[1].default_value = 1.0
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 48; sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = 1024
    sc.render.filepath = os.path.join(out, name + "_vorschau.png")
    bpy.ops.render.render(write_still=True)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "JaegerUndSammler", "Models", "Baeume"))
    ap.add_argument("--seed", type=int, default=1)
    ap.add_argument("--render", action="store_true")
    ap.add_argument("--render-dir", default=None)
    a = ap.parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = "METRIC"; sc.unit_settings.scale_length = 1.0
    name = "Nadelbaum_%02d" % a.seed
    ob = make_object(name, a.seed)
    me = ob.data
    print(f"{name}: {len(me.vertices)} Vertices, {len(me.polygons)} Flächen, "
          f"Höhe {max(v.co.z for v in me.vertices):.2f}, Ø {2*max(math.hypot(v.co.x, v.co.y) for v in me.vertices):.2f}")
    out = os.path.abspath(a.out)
    export(ob, out, name)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name + ".blend"))
    if a.render:
        render(ob, a.render_dir or out, name)

if __name__ == "__main__":
    main()
