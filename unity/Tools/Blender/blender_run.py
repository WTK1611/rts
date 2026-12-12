"""Startet eines der Skripte hier in der Blender-App (wenn bpy nicht als Python-Modul installiert ist):

  Blender -b --python blender_run.py -- menschen.py --only Frau_01
  Blender -b --python blender_run.py -- vier_seiten.py Frau_01

Alles nach „--“ wird zu sys.argv des Skripts."""
import os, runpy, sys
i = sys.argv.index("--")
script = sys.argv[i + 1]
sys.argv = [script] + sys.argv[i + 2:]
sys.path.insert(0, os.path.dirname(os.path.abspath(script)))
runpy.run_path(script, run_name="__main__")
