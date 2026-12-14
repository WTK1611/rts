"""Gemeinsame Bausteine für die Low-Poly-Modelle (Blender als Python-Modul, bpy 5.x).

Nur Farben, keine Texturen: ein Material je Farbe, dieselbe Farbe als Vertex-Farbe.
Maßstab: 1 Einheit = 1 Spielfeld (Kachel); Mensch 0,68 hoch. Siehe unity/Docs/Modelle/README.md.
"""
import json, math, os
import bpy, bmesh

def srgb_to_linear(c):
    return tuple((v / 12.92) if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)

def make_material(name, rgb):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    lin = srgb_to_linear(rgb)
    bsdf.inputs["Base Color"].default_value = (*lin, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.9
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.1
    m.diffuse_color = (*lin, 1.0)
    m.roughness = 0.9
    return m

def new_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = "METRIC"; sc.unit_settings.scale_length = 1.0
    return sc

def finish_mesh(name, bm, mat_names, colors):
    """bmesh -> Objekt mit Materialien, Flat Shading und Vertex-Farben."""
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for n in mat_names:
        me.materials.append(make_material(n, colors[n]))
    me.shade_flat()
    col = me.color_attributes.new("Farbe", "BYTE_COLOR", "CORNER")
    for poly in me.polygons:
        rgb = srgb_to_linear(colors[mat_names[poly.material_index]])
        for li in poly.loop_indices:
            col.data[li].color = (*rgb, 1.0)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob

def paint_vertex_colors(ob, colors):
    me = ob.data
    col = me.color_attributes.get("Farbe") or me.color_attributes.new("Farbe", "BYTE_COLOR", "CORNER")
    for poly in me.polygons:
        rgb = srgb_to_linear(colors[me.materials[poly.material_index].name])
        for li in poly.loop_indices:
            col.data[li].color = (*rgb, 1.0)

def boolean_union(target, others):
    """Vereinigt mehrere Objekte zu einem Mesh (exakter Boolean), löscht die Quellen."""
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = target
    for o in others:
        mod = target.modifiers.new("U", "BOOLEAN")
        mod.operation = "UNION"; mod.solver = "EXACT"; mod.object = o
        bpy.ops.object.modifier_apply(modifier=mod.name)
        bpy.data.objects.remove(o, do_unlink=True)
    return target

def join(objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    return objs[0]

def export(ob, out, name, colors, save_blend=True, rig=None, unity_linear=True):
    """FBX und OBJ. Blender rechnet linear, die Zahlen in den Farbtabellen sind sRGB.

    Unitys FBX-Import liest die Materialfarbe als linearen Wert und zeigt ihn in sRGB. Deshalb
    bleiben beim Export die linearen Werte im Material (unity_linear=True, Standard für alle
    Modelle): in Unity erscheint dann genau die sRGB-Zahl der Tabelle, so wie im Blender-Render.
    unity_linear=False schreibt die sRGB-Zahlen roh ins Material; Unity hellt sie dann auf
    (0.62 -> 0.81). Das war bis Dezember 2026 der Weg für alle Modelle und ist nur noch zum
    Vergleich da. farben.json enthält in beiden Fällen die sRGB-Zahlen."""
    os.makedirs(out, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    # Ursprung des Objekts auf den Welt-Nullpunkt (Stammfuß) legen, auch nach join()
    if rig is None: bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    saved = {}
    for m in ob.data.materials:
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        saved[m.name] = (tuple(bsdf.inputs["Base Color"].default_value), tuple(m.diffuse_color))
        rgb = srgb_to_linear(colors[m.name]) if unity_linear else colors[m.name]
        bsdf.inputs["Base Color"].default_value = (*rgb, 1.0); m.diffuse_color = (*rgb, 1.0)
    try:
        if rig is not None:
            # Figur mit Skelett: Armature mit auswählen, Aktionen als Clips mit exportieren.
            # Kein bake_space_transform (bei Armaturen unzuverlässig); Unity dreht die Wurzel selbst.
            rig.select_set(True); bpy.context.view_layer.objects.active = rig
            bpy.ops.export_scene.fbx(
                filepath=os.path.join(out, name + ".fbx"), use_selection=True,
                apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", global_scale=1.0,
                axis_forward="-Z", axis_up="Y", bake_space_transform=False,
                object_types={"ARMATURE", "MESH"}, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", armature_nodetype="NULL",
                bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True,
                bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
                path_mode="STRIP", colors_type="SRGB")
            bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        else:
            bpy.ops.export_scene.fbx(
                filepath=os.path.join(out, name + ".fbx"), use_selection=True,
                apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", global_scale=1.0,
                axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                object_types={"MESH"}, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                add_leaf_bones=False, path_mode="STRIP", colors_type="SRGB")
        if rig is not None: rig.data.pose_position = "REST"
        bpy.ops.wm.obj_export(
            filepath=os.path.join(out, name + ".obj"), export_selected_objects=True,
            forward_axis="NEGATIVE_Z", up_axis="Y", export_materials=True,
            export_colors=True, export_triangulated_mesh=False, path_mode="STRIP")
        if rig is not None: rig.data.pose_position = "POSE"
        used = [m.name for m in ob.data.materials]
        json.dump({m: {"srgb": [round(v, 3) for v in colors[m]],
                       "hex": "#%02X%02X%02X" % tuple(int(round(v * 255)) for v in colors[m])} for m in used},
                  open(os.path.join(out, name + ".farben.json"), "w"), indent=2)
    finally:
        for m in ob.data.materials:
            bsdf = m.node_tree.nodes.get("Principled BSDF")
            bsdf.inputs["Base Color"].default_value, m.diffuse_color = saved[m.name]
    if save_blend:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name + ".blend"))
        b1 = os.path.join(out, name + ".blend1")
        if os.path.exists(b1): os.remove(b1)

def stats(ob):
    me = ob.data
    h = max(v.co.z for v in me.vertices)
    d = 2 * max(math.hypot(v.co.x, v.co.y) for v in me.vertices)
    return f"{ob.name}: {len(me.vertices)} Vertices, {len(me.polygons)} Flächen, Höhe {h:.2f}, Ø {d:.2f}"

def render(ob, out, name, height, samples=48):
    """Vorschau mit Cycles auf der CPU: Modell, Mensch-Platzhalter (0,68), Kachelraster (1×1)."""
    sc = bpy.context.scene
    bpy.ops.mesh.primitive_plane_add(size=6, location=(0, 0, -0.002))
    bpy.context.object.data.materials.append(make_material("Boden", (0.70, 0.78, 0.46)))
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=6, y_subdivisions=6, size=6, location=(0, 0, 0))
    grid = bpy.context.object; grid.name = "Kacheln"
    grid.data.materials.append(make_material("Kachel", (0.45, 0.52, 0.28)))
    bpy.ops.object.modifier_add(type="WIREFRAME"); grid.modifiers[-1].thickness = 0.012
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.09, depth=0.68, location=(1.2, -0.4, 0.34))
    man = bpy.context.object; man.name = "Mensch_0.68"
    man.data.materials.append(make_material("Mensch", (0.85, 0.55, 0.35)))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.09, location=(1.2, -0.4, 0.74))
    bpy.context.object.data.materials.append(bpy.data.materials["Mensch"])
    dist = 1.0 + height * 2.2
    bpy.ops.object.camera_add(location=(dist * 0.72, -dist * 0.66, height * 1.25))
    cam = bpy.context.object; cam.data.lens = lens; sc.camera = cam
    target = bpy.data.objects.new("Ziel", None); sc.collection.objects.link(target); target.location = (0, 0, height * 0.5)
    c = cam.constraints.new("TRACK_TO"); c.target = target; c.track_axis = "TRACK_NEGATIVE_Z"; c.up_axis = "UP_Y"
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(40), math.radians(15), math.radians(30)))
    sun = bpy.context.object; sun.data.energy = 4; sun.data.angle = math.radians(5)
    sc.world = bpy.data.worlds.new("Welt"); sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.55, 0.70, 0.90, 1); bg.inputs[1].default_value = 1.0
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = samples; sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = 1024
    sc.view_settings.view_transform = "Standard"
    os.makedirs(out, exist_ok=True)
    sc.render.filepath = os.path.join(out, name + "_vorschau.png")
    bpy.ops.render.render(write_still=True)

def render_row(objs, out, name, height, ground_colors, labels=None, gap=1.7, samples=48, dist_scale=1.0, rows=1, row_gap=1.1, elev=0.0, xoff=0.4, depth=None, placeholder=True, lens=50):
    """Mehrere Varianten nebeneinander (z. B. Jahreszeiten), je Variante ein Bodenstreifen.
    rows>1: die Objekte stehen in mehreren Reihen hintereinander (y bereits versetzt, Reihe 1 = vorn)."""
    sc = bpy.context.scene
    row2 = rows > 1
    n = -(-len(objs) // rows)   # Objekte je Reihe, aufgerundet
    depth = depth or (row_gap if row2 else 3.0)
    for i, ob in enumerate(objs):
        col = i % n
        x = (col - (n - 1) / 2) * gap
        y = ob.location.y
        ob.location = (x, y, ob.location.z)   # z bleibt (Bodenplatten liegen leicht über dem Streifen)
        bpy.ops.mesh.primitive_plane_add(size=1, location=(x, y, -0.002))
        pl = bpy.context.object; pl.scale = (gap, depth, 1)
        pl.data.materials.append(make_material("Boden_%d" % col, ground_colors[i]))
        bpy.ops.mesh.primitive_grid_add(x_subdivisions=1, y_subdivisions=1 if row2 else 3, size=1, location=(x, y, 0))
        gr = bpy.context.object; gr.scale = (gap, depth, 1)
        gr.data.materials.append(make_material("Kachel", (0.45, 0.52, 0.28)))
        bpy.ops.object.modifier_add(type="WIREFRAME"); gr.modifiers[-1].thickness = 0.012
    mx = (n - 1) / 2 * gap + 1.0
    if placeholder: bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.09, depth=0.68, location=(mx - 0.5, -0.4 if row2 else -0.6, 0.34))
    if placeholder:
        man = bpy.context.object; man.data.materials.append(make_material("Mensch", (0.85, 0.55, 0.35)))
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.09, location=(mx - 0.5, -0.4 if row2 else -0.6, 0.74))
        bpy.context.object.data.materials.append(bpy.data.materials["Mensch"])
    width = n * gap + 2
    dist = width * 1.15 * dist_scale
    cy = (rows - 1) * row_gap / 2 if row2 else 0.0
    bpy.ops.object.camera_add(location=(xoff * dist, cy - dist, height * 1.1 + 0.6 + elev + (dist * 0.28 if row2 else 0)))
    cam = bpy.context.object; cam.data.lens = lens; sc.camera = cam
    target = bpy.data.objects.new("Ziel", None); sc.collection.objects.link(target); target.location = (0, cy, height * 0.5)
    c = cam.constraints.new("TRACK_TO"); c.target = target; c.track_axis = "TRACK_NEGATIVE_Z"; c.up_axis = "UP_Y"
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(40), math.radians(15), math.radians(30)))
    sun = bpy.context.object; sun.data.energy = 4; sun.data.angle = math.radians(5)
    sc.world = bpy.data.worlds.new("Welt"); sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.55, 0.70, 0.90, 1); bg.inputs[1].default_value = 1.0
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = samples; sc.cycles.use_denoising = False
    sc.render.resolution_x = 2048; sc.render.resolution_y = 1024
    sc.view_settings.view_transform = "Standard"
    os.makedirs(out, exist_ok=True)
    sc.render.filepath = os.path.join(out, name + ".png")
    bpy.ops.render.render(write_still=True)

def default_args(parser, sub):
    here = os.path.dirname(os.path.abspath(__file__))
    parser.add_argument("--out", default=os.path.join(here, "..", "..", "Assets", "Landschaft", sub))
    parser.add_argument("--seed", type=int, default=1)
    parser.add_argument("--render", action="store_true")
    parser.add_argument("--render-dir", default=os.path.join(here, "..", "..", "Docs", "Modelle"))
    return parser
