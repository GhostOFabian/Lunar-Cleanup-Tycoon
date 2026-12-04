# Lunar Cleanup Tycoon – Blender-Bauskript. Unity startet es über „Lunar Cleanup/Blender: Modelle bauen“:
#   Blender -b --factory-startup --python build.py -- --projekt <Unity-Projekt> boss moon [boss mars …] | alle
# Je Modell: Vorschaubilder nach Temp/blender/<key>_<n>.png, FBX (mit Skelett + Animationen Idle/Laufen/Angriff)
# nach Assets/Resources/LC/Bosse/<key>.fbx, Blender-Datei nach Modelle_Quelle/blender/out/<key>.blend (zum Nachbearbeiten).
import sys, os, time, traceback, importlib
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
import bpy
import lc_kit as K

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
proj = os.getcwd(); todo = []
i = 0
while i < len(argv):
    if argv[i] == "--projekt": proj = argv[i + 1]; i += 2; continue
    if argv[i] == "boss": todo.append(("boss", argv[i + 1])); i += 2; continue
    if argv[i] == "prop": todo.append(("prop", argv[i + 1])); i += 2; continue
    if argv[i] == "props": todo += [("prop", f[5:-3]) for f in sorted(os.listdir(here)) if f.startswith("prop_") and f.endswith(".py")]; i += 1; continue
    if argv[i] == "alle": todo.append(("alle", "")); i += 1; continue
    i += 1
if not todo: todo = [("alle", "")]
BOSSES = [f[5:-3] for f in sorted(os.listdir(here)) if f.startswith("boss_") and f.endswith(".py")]
jobs = []
for kind, key in todo:
    if kind == "alle": jobs += [("boss", k) for k in BOSSES]
    else: jobs.append((kind, key))

tmp = os.path.join(proj, "Temp", "blender"); os.makedirs(tmp, exist_ok=True)
outdir = os.path.join(proj, "Assets", "Resources", "LC", "Bosse"); os.makedirs(outdir, exist_ok=True)
blends = os.path.join(here, "out"); os.makedirs(blends, exist_ok=True)
report = []
propdir = os.path.join(proj, "Assets", "Resources", "LC", "Kanone"); os.makedirs(propdir, exist_ok=True)
for kind, key in jobs:
    t0 = time.time()
    if kind == "prop":  # 04.12.: Bauteile ohne Skelett (Erzkanone, Kapsel, Fangtrichter) – Teile mit eigenem Drehpunkt als Kinder
        try:
            importlib.reload(K); K.clear(); mod = importlib.import_module("prop_" + key); importlib.reload(mod); K.setup_render(720)
            objs, center, size = mod.build(None); K.render_views(os.path.join(tmp, "prop_" + key), center, size)
            for o in objs:
                if o.name.startswith("Lauf"): o.rotation_euler = (0, 0, 0)  # Ruhelage exportieren
            K.export_fbx(os.path.join(propdir, key + ".fbx"), objs)
            tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)
            report.append("ok %s %d Dreiecke, %d Teile, %.0f s" % (key, tris, len(objs), time.time() - t0))
        except Exception:
            report.append("FEHLER %s\n%s" % (key, traceback.format_exc()))
        continue
    try:
        importlib.reload(K); K.clear(); mod = importlib.import_module("boss_" + key); importlib.reload(mod)
        K.setup_render(720)
        arm, body, center, size = mod.build(None)
        tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
        imgs = K.render_views(os.path.join(tmp, key), center, size)
        if arm.animation_data and bpy.data.actions.get("Laufen"):  # Kontrolle der Animation: Laufen und Angriff mitten im Schritt
            for nm, fr, idx in (("Laufen", 11, 2), ("Angriff", 22, 3)):
                arm.animation_data.action = bpy.data.actions.get(nm); bpy.context.scene.frame_set(fr)
                K.render_views(os.path.join(tmp, key + "_" + nm.lower()), center, size, views=((22, -30),))
            arm.animation_data.action = bpy.data.actions.get("Idle"); bpy.context.scene.frame_set(1)
        K.export_fbx(os.path.join(outdir, key + ".fbx"), [arm, body])
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(blends, key + ".blend"))
        report.append("ok %s %d Dreiecke, %d Knochen, %.0f s" % (key, tris, len(arm.data.bones), time.time() - t0))
    except Exception:
        report.append("FEHLER %s\n%s" % (key, traceback.format_exc()))
with open(os.path.join(tmp, "bericht.txt"), "w") as f: f.write("\n".join(report))
print("\n".join(report))
