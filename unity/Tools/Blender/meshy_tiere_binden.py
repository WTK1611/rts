#!/usr/bin/env python3
"""Bindet ein Meshy-Tier (GLB, eine Textur, Kopf nach −Y) an das Vierbeinerskelett aus tiere.py und exportiert es mit
den sechs Clips (Stehen, Laufen, Rennen, Fressen, Liegen, Angriff) als <Art>_<M|W>.fbx neben die gebauten Tiere.

Ablauf:
  1. Das gebaute Tier der Art (tiere.build_quad) liefert Skelett, Spielgröße und Maße für die Clips.
  2. Das Meshy-Netz wird so skaliert, dass sein Rücken in der Rumpfmitte (nahe der Wirbelsäule, damit ein Geweih über dem Rücken
     nicht mitzählt) so hoch ist wie die reale Schulterhöhe aus tiere.SCHULTER (0,4 Einheiten je Meter). Der Beinabstand taugt
     dafür nicht: Meshy stellt die Beine enger als das gebaute Tier, die Tiere wurden so 35 % zu groß. Füße auf z = 0, Mitte auf x = 0.
  3. Die Knochen werden vom gebauten Tier auf das Meshy-Netz übertragen: y über die Beinpaare (Füße vorn/hinten), davor bis zur
     Schnauzenspitze, dahinter bis zum Schwanzende; x über den Beinabstand; Kopf und Hals in z über die Höhe der Schnauze.
  4. Automatische Gewichte (scheitern sie, bekommen die Ecken Gewichte nach dem Abstand zu den zwei nächsten Knochen), Clips aus tiere.add_clips/pose_quad, Textur auf TEXTUR px, FBX-Export wie meshy_binden.export.

Aufruf: Blender -b --python blender_run.py -- meshy_tiere_binden.py ../Meshy/tiere/modelle/Hirsch_M.glb [--textur 1024]
        [--out ../../Assets/Landschaft/Tiere] [--probe BILD.png]
"""
import argparse, math, os, sys
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lowpoly as lp
import tiere as ti
import meshy_binden as mb

KLEIN = ("Hase", "Biber", "Otter")


def ecken(ob):
    return [ob.matrix_world @ v.co for v in ob.data.vertices]


def beine(vs):
    """Fußpunkte: Ecken der unteren 6 % der Höhe, nach vorn/hinten (y-Mitte zwischen äußersten Fußecken) und links/rechts.
    Gibt (y_vorn, y_hinten, x_seite) zurück."""
    H = max(v.z for v in vs); unten = [v for v in vs if v.z < H * 0.06]
    y0, y1 = min(v.y for v in unten), max(v.y for v in unten); ym = (y0 + y1) / 2
    vorn = [v for v in unten if v.y < ym]; hinten = [v for v in unten if v.y >= ym]
    yv = sum(v.y for v in vorn) / len(vorn); yh = sum(v.y for v in hinten) / len(hinten)
    xs = sum(abs(v.x) for v in unten) / len(unten)
    return yv, yh, xs


def ruecken(vs, yv, yh):
    """Rückenhöhe in der Rumpfmitte: 97 % der Höhe aller Ecken zwischen 35 und 65 % des Beinabstands, nur nahe der Wirbelsäule
    (|x| bis ein Drittel der Rumpfbreite; ein Geweih, das über den Rücken ragt, steht weiter außen). Wenige Ecken: breiter suchen."""
    a, b = min(yv, yh) + 0.35 * abs(yh - yv), min(yv, yh) + 0.65 * abs(yh - yv)
    band = [v for v in vs if a <= v.y <= b]
    xs = sorted(abs(v.x) for v in band); breit = xs[int(len(xs) * 0.9)]
    for teil in (3.0, 2.0, 1.0):
        zs = sorted(v.z for v in band if abs(v.x) <= breit / teil)
        if len(zs) >= 8: break
    return zs[min(len(zs) - 1, int(len(zs) * 0.97))]


def spitze(vs, yv):
    """Schnauze: die vordersten Ecken (2 % der Länge) oberhalb eines Viertels der Höhe; (y, mittleres z)."""
    H = max(v.z for v in vs); ob = [v for v in vs if v.z > H * 0.25 and v.y < yv]
    y0 = min(v.y for v in ob); L = max(v.y for v in vs) - min(v.y for v in vs)
    sp = [v for v in ob if v.y < y0 + L * 0.02]
    return y0, sum(v.z for v in sp) / len(sp)


def naechste_knochen(ob, rig, ecken_ids):
    """Gewichte nach Abstand: je Ecke die zwei nächsten verformenden Knochen (Strecke Kopf–Schwanz), Gewicht ~ 1/d⁴."""
    segs = [(b.name, rig.matrix_world @ b.head_local, rig.matrix_world @ b.tail_local) for b in rig.data.bones if b.use_deform]
    def ab(p, a, b):
        ab_ = b - a; t = max(0.0, min(1.0, (p - a).dot(ab_) / max(1e-9, ab_.dot(ab_)))); return (p - (a + ab_ * t)).length
    gruppen = {n: (ob.vertex_groups.get(n) or ob.vertex_groups.new(name=n)) for n, _, _ in segs}
    for i in ecken_ids:
        p = ob.matrix_world @ ob.data.vertices[i].co
        d = sorted((ab(p, a, b), n) for n, a, b in segs)[:2]
        w = [1.0 / max(1e-6, x) ** 4 for x, _ in d]; sw = sum(w)
        for (x, n), wi in zip(d, w): gruppen[n].add([i], wi / sw, "REPLACE")


def lade(pfad):
    ob = mb.lade(pfad, 1.0)   # Höhe 1, Füße auf 0, Mitte auf 0 (vorläufig)
    return ob


def main():
    hier = os.path.dirname(os.path.abspath(__file__))
    ap = argparse.ArgumentParser()
    ap.add_argument("glb")
    ap.add_argument("--name", default="")
    ap.add_argument("--textur", type=int, default=0)
    ap.add_argument("--out", default=os.path.join(hier, "..", "..", "Assets", "Landschaft", "Tiere"))
    ap.add_argument("--probe", default="", help="nur Posenbild nach PROBE rendern, nichts exportieren")
    ap.add_argument("--bild", default="", help="nach dem Export Posenbilder nach BILD (…/Name.png) rendern")
    a = ap.parse_args()
    name = a.name or os.path.basename(a.glb)[:-4]
    art = name.split("_")[0]
    s = ti.QUADS[art]
    lp.new_scene()
    gob, rig, cols, d = ti.build_quad(art, s)
    gv = ecken(gob)
    gyv, gyh, gx = beine(gv); gsy, gsz = spitze(gv, gyv)
    gty = max(v.y for v in gv); gL = gty - min(v.y for v in gv)
    bpy.data.objects.remove(gob)

    ob = lade(os.path.abspath(a.glb)); ob.name = name
    mv = ecken(ob); myv, myh, _ = beine(mv); mL = max(v.y for v in mv) - min(v.y for v in mv)
    k = ti.SCHULTER[art] * ti.MASSSTAB / ruecken(mv, myv, myh)   # Rücken in der Rumpfmitte = reale Schulterhöhe
    for v in ob.data.vertices: v.co *= k
    mv = ecken(ob); myv, myh, mx = beine(mv); msy, msz = spitze(mv, myv); mty = max(v.y for v in mv)
    print("%s: Maßstab %.3f, Füße y %.3f/%.3f (gebaut %.3f/%.3f), Schnauze y %.3f z %.3f (gebaut %.3f/%.3f)" % (name, k, myv, myh, gyv, gyh, msy, msz, gsy, gsz))

    def umy(y):
        if y < gyv: return myv + (y - gyv) * (msy - myv) / (gsy - gyv)          # vor den Vorderbeinen bis zur Schnauze
        if y > gyh: return myh + (y - gyh) * (mty - myh) / max(1e-4, gty - gyh)  # hinter den Hinterbeinen bis zum Schwanzende
        return myv + (y - gyv) * (myh - myv) / (gyh - gyv)
    kopf = {"Neck", "Head", "Trunk1", "Trunk2", "Trunk3"}
    zk = msz / gsz if gsz > 1e-4 else 1.0
    def um(p, b):
        z = p.z
        if b in kopf:   # Kopf und Hals: z an die Schnauzenhöhe anpassen, am Halsansatz unverändert
            t = max(0.0, min(1.0, (gyv - p.y) / max(1e-4, gyv - gsy)))
            z = p.z * (1 + (zk - 1) * t)
        return Vector((p.x * (mx / gx if gx > 1e-4 else 1.0), umy(p.y), z))
    bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    alt = {e.name: (e.head.copy(), e.tail.copy()) for e in rig.data.edit_bones}
    for e in rig.data.edit_bones:
        if e.use_connect: continue
        e.head = um(alt[e.name][0], e.name)
    for e in rig.data.edit_bones:
        e.tail = um(alt[e.name][1], e.name)
        for c in e.children:
            if c.use_connect: c.head = e.tail
    rig.data.edit_bones["Root"].use_deform = False
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"

    leer = mb.binde(ob, rig)
    print("Gewichte: %d von %d Ecken ohne Gewicht" % (len(leer), len(ob.data.vertices)))
    if leer: naechste_knochen(ob, rig, leer); print("  nach Knochenabstand ergänzt")
    px = a.textur or (512 if art in KLEIN else 1024)
    out = os.path.abspath(a.out) if not a.probe else os.path.dirname(os.path.abspath(a.glb))
    os.makedirs(out, exist_ok=True)
    mb.textur_verkleinern(ob, px, out, name)
    ti.add_clips(rig, d, ti.pose_quad, ti.CLIPS_Q)
    print("Netz: %d Dreiecke; Clips: %s" % (sum(len(p.vertices) - 2 for p in ob.data.polygons), ", ".join(ti.CLIPS_Q)))
    if a.probe: posenbild(ob, rig, d, a.probe); return
    mb.export(ob, rig, out, name)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name + ".blend"))
    print("fertig:", os.path.join(out, name + ".fbx"))
    if a.bild: posenbild(ob, rig, d, a.bild)


def posenbild(ob, rig, d, pfad):
    """Je Clip ein Bild (Seitenansicht von schräg vorn), nebeneinander als PNG."""
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
    sc.render.resolution_x, sc.render.resolution_y = 400, 300
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.9, 0.87, 0.8, 1)
    vs = ecken(ob); H = max(v.z for v in vs); L = max(v.y for v in vs) - min(v.y for v in vs); size = max(H, L)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = size * 1.5
    c = Vector((0, 0, H * 0.45)); cam.location = c + Vector((1.0, -0.8, 0.35)).normalized() * size * 4
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sc.collection.objects.link(sun)
    sun.data.energy = 3; sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    bilder = []
    zeit = {"Stehen": 0.0, "Laufen": 0.25, "Rennen": 0.25, "Fressen": 0.4, "Liegen": 0.0, "Angriff": 0.45}
    for clip in ti.CLIPS_Q:
        rig.animation_data.action = None
        ti.pose_quad(rig, clip, zeit[clip], d); bpy.context.view_layer.update()
        p = pfad[:-4] + "_" + clip + ".png"; sc.render.filepath = p; bpy.ops.render.render(write_still=True); bilder.append(p)
    print("Posenbilder:", ", ".join(bilder))


if __name__ == "__main__":
    main()
