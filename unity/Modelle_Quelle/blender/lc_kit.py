# Lunar Cleanup Tycoon – Blender-Baukasten für Bosse und Fahrzeuge (Fabian 03.12.)
# Kreaturen entstehen aus einem „Skelettgraphen“: Punkte mit Radius, verbunden zu Ketten (Rumpf, Hals, Beine, Schwanz).
# Daraus macht der Skin-Modifier eine geschlossene Hülle, Subdivision glättet sie, eine Verschiebung mit Rauschen gibt
# Struktur (Fels, Haut, Panzer). Dasselbe Skelett wird zur Armatur; Gewichte rechnen wir selbst (Abstand zu den Knochen).
# Materialnamen B_rrggbb_<Leuchten×10>_<Glanz×100> liest Unity (LcKit.Remap) direkt als Farbe.
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Euler

# ---------------------------------------------------------------- Szene
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for a in (bpy.data.actions, bpy.data.materials, bpy.data.meshes, bpy.data.armatures, bpy.data.textures):
        for x in list(a): a.remove(x)

def link(ob):
    bpy.context.scene.collection.objects.link(ob); return ob

def activate(ob):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob

# ---------------------------------------------------------------- Materialien
_mats = {}
def mat(hexcol, emit=0.0, gloss=0.3, rough=None):
    """Material mit Unity-lesbarem Namen. emit 0..8, gloss 0..1."""
    hexcol = hexcol.lstrip('#').lower(); name = "B_%s_%d_%d" % (hexcol, round(emit * 10), round(gloss * 100))
    if name in _mats: return _mats[name]
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes.get("Principled BSDF")
    c = tuple(int(hexcol[i:i + 2], 16) / 255.0 for i in (0, 2, 4)); lin = tuple(x ** 2.2 for x in c)
    b.inputs["Base Color"].default_value = lin + (1,)
    b.inputs["Roughness"].default_value = rough if rough is not None else 1 - gloss * .8
    if emit > 0:
        b.inputs["Emission Color"].default_value = lin + (1,); b.inputs["Emission Strength"].default_value = emit
    _mats[name] = m; return m

def add_mat(ob, m):
    if m.name not in [s.name for s in ob.data.materials]: ob.data.materials.append(m)
    return [s.name for s in ob.data.materials].index(m.name)

# ---------------------------------------------------------------- Skelettgraph → Hülle
class Graph:
    def __init__(self): self.p = []; self.r = []; self.e = []; self.tag = []
    def add(self, p, r, tag=""): self.p.append(Vector(p)); self.r.append(r); self.tag.append(tag); return len(self.p) - 1
    def chain(self, pts, radii, start=None, tag=""):
        """Kette von Punkten; start = Index, an den die Kette anschließt. Gibt Indizes zurück."""
        ids = []; prev = start
        for p, r in zip(pts, radii):
            i = self.add(p, r, tag)
            if prev is not None: self.e.append((prev, i))
            prev = i; ids.append(i)
        return ids

def skin_mesh(name, g, subdiv=2, root=0):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in g.p], g.e, []); ob = link(bpy.data.objects.new(name, me))
    sk = ob.modifiers.new("Skin", "SKIN"); sk.use_smooth_shade = True; sk.branch_smoothing = .6
    for i, sv in enumerate(me.skin_vertices[0].data): sv.radius = (g.r[i], g.r[i]); sv.use_root = (i == root)
    ss = ob.modifiers.new("Glatt", "SUBSURF"); ss.levels = subdiv; ss.render_levels = subdiv
    return ob

def apply_all(ob):
    activate(ob)
    for m in list(ob.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)

def displace(ob, strength=.08, size=.6, kind="VORONOI", seed=0):
    t = bpy.data.textures.new(ob.name + "_struktur", kind)
    if kind == "VORONOI": t.noise_scale = size; t.distance_metric = "DISTANCE"
    else: t.noise_scale = size
    d = ob.modifiers.new("Struktur", "DISPLACE"); d.texture = t; d.strength = strength; d.mid_level = .5
    return d

def smooth_shade(ob, angle=50):
    for p in ob.data.polygons: p.use_smooth = True

def decimate(ob, tris):
    n = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if n > tris: d = ob.modifiers.new("Weniger", "DECIMATE"); d.ratio = tris / n; apply_all(ob)

# ---------------------------------------------------------------- Teile
def prim(kind, loc=(0, 0, 0), scale=(1, 1, 1), rot=(0, 0, 0), m=None, name="Teil", **kw):
    fn = {"cone": bpy.ops.mesh.primitive_cone_add, "sphere": bpy.ops.mesh.primitive_uv_sphere_add, "ico": bpy.ops.mesh.primitive_ico_sphere_add,
          "cube": bpy.ops.mesh.primitive_cube_add, "cyl": bpy.ops.mesh.primitive_cylinder_add, "torus": bpy.ops.mesh.primitive_torus_add}[kind]
    fn(location=loc, rotation=rot, **kw); ob = bpy.context.active_object; ob.name = name; ob.scale = scale
    if m: ob.data.materials.append(m)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); smooth_shade(ob)
    return ob

def bevel(ob, w=.05, seg=2):
    b = ob.modifiers.new("Fase", "BEVEL"); b.width = w; b.segments = seg; b.limit_method = "ANGLE"; return b

def aim(ob, direction, up=(0, 0, 1)):
    """Lokale +Z-Achse des Teils entlang direction drehen (Kegel/Zylinder zeigen nach +Z)."""
    d = Vector(direction).normalized(); ob.rotation_euler = d.to_track_quat("Z", "Y").to_euler()

def horn(base, tip, r, m, segs=5, bend=(0, 0, 0), name="Horn"):
    """Gebogenes Horn: Kette kleiner Kegelstümpfe von base nach tip, nach bend gekrümmt."""
    parts = []; base = Vector(base); tip = Vector(tip); bend = Vector(bend)
    pts = [base.lerp(tip, i / segs) + bend * math.sin(math.pi * i / segs) for i in range(segs + 1)]
    for i in range(segs):
        a, b = pts[i], pts[i + 1]; ra = r * (1 - i / segs) + .01; rb = r * (1 - (i + 1) / segs) + .005
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=ra, radius2=rb, depth=(b - a).length * 1.08, location=(a + b) / 2)
        c = bpy.context.active_object; aim(c, b - a); c.data.materials.append(m); smooth_shade(c); parts.append(c)
    return join(parts, name)

def join(obs, name):
    obs = [o for o in obs if o]; activate(obs[0])
    for o in obs: o.select_set(True)
    bpy.ops.object.join(); ob = bpy.context.active_object; ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True); return ob

# ---------------------------------------------------------------- Armatur und Gewichte
def armature(name, bones):
    """bones: Liste (name, head, tail, parent_name)."""
    ad = bpy.data.armatures.new(name); ob = link(bpy.data.objects.new(name, ad)); activate(ob)
    bpy.ops.object.mode_set(mode="EDIT")
    for bn, h, t, par in bones:
        eb = ad.edit_bones.new(bn); eb.head = Vector(h); eb.tail = Vector(t)
        if par: eb.parent = ad.edit_bones[par]; eb.use_connect = (Vector(ad.edit_bones[par].tail) - Vector(h)).length < 1e-4
    bpy.ops.object.mode_set(mode="OBJECT")
    return ob

def _seg_dist(p, a, b):
    ab = b - a; t = max(0, min(1, (p - a).dot(ab) / max(ab.length_squared, 1e-9))); return (a + ab * t - p).length

def skin_to(mesh_ob, arm_ob, rigid=None, falloff=4.0, only=None):
    """Gewichte per Abstand zu den Knochen (2 nächste, weich). rigid = {Objektname-Präfix: Knochen} für starre Anbauteile
    (Teile vorher anhand ihrer Vertex-Gruppen 'starr:<Knochen>' markieren). only = nur diese Knochen zulassen."""
    allb = [(b.name, Vector(b.head_local), Vector(b.tail_local)) for b in arm_ob.data.bones]
    bones = [x for x in allb if (only is None or x[0] in only)]
    groups = {bn: mesh_ob.vertex_groups.get(bn) or mesh_ob.vertex_groups.new(name=bn) for bn, _, _ in allb}
    rigid_v = {}
    for vg in list(mesh_ob.vertex_groups):
        if vg.name.startswith("starr:"):
            bn = vg.name[6:]
            for v in mesh_ob.data.vertices:
                for g in v.groups:
                    if g.group == vg.index and g.weight > .5: rigid_v[v.index] = bn
    for v in mesh_ob.data.vertices:
        if v.index in rigid_v:
            bn = rigid_v[v.index]
            if bn in groups: groups[bn].add([v.index], 1.0, "REPLACE"); continue
        p = mesh_ob.matrix_world @ v.co
        ds = sorted(((_seg_dist(p, h, t), bn) for bn, h, t in bones))[:2]
        w = [1.0 / max(d, 1e-3) ** falloff for d, _ in ds]; s = sum(w)
        for (d, bn), wi in zip(ds, w): groups[bn].add([v.index], wi / s, "REPLACE")
    for vg in list(mesh_ob.vertex_groups):
        if vg.name.startswith("starr:"): mesh_ob.vertex_groups.remove(vg)
    mod = mesh_ob.modifiers.new("Skelett", "ARMATURE"); mod.object = arm_ob
    mesh_ob.parent = arm_ob

def mark_rigid(ob, bone):
    vg = ob.vertex_groups.new(name="starr:" + bone); vg.add([v.index for v in ob.data.vertices], 1.0, "REPLACE")

# ---------------------------------------------------------------- Animation
def action(arm_ob, name, frames, fn):
    """fn(frame_index, pose_bones) setzt Rotationen; jede Pose wird als Schlüssel gespeichert. Erster = letzter Frame (Schleife)."""
    arm_ob.animation_data_create(); act = bpy.data.actions.new(name); act.use_fake_user = True; arm_ob.animation_data.action = act
    pbs = arm_ob.pose.bones
    for pb in pbs: pb.rotation_mode = "XYZ"
    for f in range(frames + 1):
        for pb in pbs: pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0)
        fn(f / frames, pbs)
        for pb in pbs:
            pb.keyframe_insert("rotation_euler", frame=f + 1); pb.keyframe_insert("location", frame=f + 1)
    return act

def push_nla(arm_ob, act):
    tr = arm_ob.animation_data.nla_tracks.new(); tr.name = act.name; st = tr.strips.new(act.name, 1, act); st.name = act.name; tr.mute = True

# ---------------------------------------------------------------- Rendern und Export
def setup_render(res=720):
    sc = bpy.context.scene
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try: sc.render.engine = eng; break
        except Exception: pass
    sc.render.resolution_x = sc.render.resolution_y = res; sc.render.film_transparent = False
    w = bpy.data.worlds.new("Himmel"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.012, .014, .022, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 2.2
    try: sc.view_settings.view_transform = "AgX"
    except Exception: pass
    for name, rot, e, col in (("Sonne", (50, 0, -40), 3.2, (1, .95, .88)), ("Gegenlicht", (60, 0, 150), 1.6, (.55, .7, 1.0))):
        l = bpy.data.lights.new(name, "SUN"); l.energy = e; l.color = col; o = link(bpy.data.objects.new(name, l)); o.rotation_euler = [math.radians(a) for a in rot]
    try: sc.eevee.use_shadows = True
    except Exception: pass

def render_views(path_prefix, center, size, views=((22, -30), (12, 70))):
    sc = bpy.context.scene; cd = bpy.data.cameras.new("Kamera"); cd.lens = 50; cam = link(bpy.data.objects.new("Kamera", cd)); sc.camera = cam
    out = []
    for i, (el, az) in enumerate(views):
        d = size * 3.3; e = math.radians(el); a = math.radians(az)
        cam.location = Vector(center) + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * d
        cam.rotation_euler = (Vector(center) - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = "%s_%d.png" % (path_prefix, i); bpy.ops.render.render(write_still=True); out.append(sc.render.filepath)
    bpy.data.objects.remove(cam); return out

def export_fbx(path, objs):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"}, use_mesh_modifiers=True,
                             mesh_smooth_type="FACE", apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, add_leaf_bones=False,
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.5, path_mode="AUTO")
