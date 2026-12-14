"""Wartet auf die Meshy-Tieraufträge aus vorlagen/meshy_tiere.json und lädt jedes fertige Modell nach modelle/<Name>.glb."""
import json, os, subprocess, time
HIER = os.path.dirname(os.path.abspath(__file__))
MESHY = "/private/tmp/claude-501/s/596113034250/scratchpad/meshy.py"
erledigt = set()
while True:
    ids = json.load(open(f"{HIER}/vorlagen/meshy_tiere.json"))
    offen = [n for n in ids if n not in erledigt and not os.path.exists(f"{HIER}/modelle/{n}.glb")]
    if not offen: break
    for n in offen:
        r = subprocess.run(["python3", "-I", MESHY, "meshy_get_task_status", json.dumps({"task_id": ids[n], "task_type": "multi-image-to-3d"})], capture_output=True, text=True)
        if "SUCCEEDED" in r.stdout:
            d = subprocess.run(["python3", "-I", MESHY, "meshy_download_model", json.dumps({"task_id": ids[n], "task_type": "multi-image-to-3d", "format": "glb", "save_to": f"{HIER}/modelle/{n}.glb"})], capture_output=True, text=True)
            print(n, "geladen" if os.path.exists(f"{HIER}/modelle/{n}.glb") else "Laden fehlgeschlagen " + d.stdout[:200], flush=True)
        elif "FAILED" in r.stdout or "CANCELED" in r.stdout:
            print(n, "FEHLER", r.stdout[:300], flush=True); erledigt.add(n)
    time.sleep(30)
print("alle fertig")
