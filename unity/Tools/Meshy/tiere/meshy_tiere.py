"""Startet Meshy multi-image-to-3d für die Tiere (je 30 Credits). Aufruf: python3 meshy_tiere.py Name1 Name2 ...
Die Task-IDs landen in vorlagen/meshy_tiere.json (wird ergänzt, nie überschrieben)."""
import json, os, subprocess, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tiere_vorlagen import TIERE
HIER = os.path.dirname(os.path.abspath(__file__))
MESHY = "/private/tmp/claude-501/s/596113034250/scratchpad/meshy.py"   # Hilfsskript, liest den Schlüssel selbst
KLEIN = ("Hase", "Biber", "Otter")
fig = json.load(open(f"{HIER}/vorlagen/auswahl.json"))["figuren"]
pfad = f"{HIER}/vorlagen/meshy_tiere.json"
ids = json.load(open(pfad)) if os.path.exists(pfad) else {}
for n in sys.argv[1:]:
    if n in ids: print(n, "schon gestartet", ids[n]); continue
    was = TIERE[fig[n]][0]
    tp = ("Low-poly faceted stone age animal: " + was + " Flat colors on large triangle facets, no texture noise.")[:800]
    poly = 4000 if n.split("_")[0] in KLEIN else 7000
    files = [f"{HIER}/ansichten/{n}_{w}.png" for w in ("vorn", "links", "hinten", "rechts")]
    args = dict(file_paths=files, ai_model="meshy-7.1", texture_model="meshy-7", texture_prompt=tp, should_remesh=True,
                topology="triangle", target_polycount=poly, image_enhancement=False, remove_lighting=True,
                target_formats=["glb"], multi_view_thumbnails=True, response_format="json")
    r = subprocess.run(["python3", "-I", MESHY, "meshy_multi_image_to_3d", json.dumps(args)], capture_output=True, text=True)
    try: o = json.loads(r.stdout); tid = o.get("task_id") or o.get("result", {}).get("task_id")
    except Exception: tid = None
    print(n, tid if tid else r.stdout[:400], flush=True)
    if tid:
        ids[n] = tid; json.dump(ids, open(pfad, "w"), indent=1)
