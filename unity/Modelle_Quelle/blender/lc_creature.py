# Allgemeine Kreatur aus Ketten (Rumpf, Hals, Kopf, Beine, Arme, Schwanz, Tentakel, Flügel).
# Jede Kette wird Teil der Hülle (Skin-Modifier) und bekommt je Abschnitt einen Knochen <kette>_<i>.
# Animationen Idle / Laufen / Angriff entstehen automatisch aus der Art der Ketten.
import math
from mathutils import Vector, Matrix
import lc_kit as K

TAU = 2 * math.pi

class Creature:
    def __init__(self, key):
        self.key = key; self.g = K.Graph(); self.ch = {}; self.order = []; self.parts = []; self.extra_anim = None; self.root_at = None

    def chain(self, name, pts, radii, parent=None, at=-1, kind="spine", phase=0.0, axis=0, amp=1.0, sign=1, bones=True):
        """axis 0 = lokale X-Achse, 2 = lokale Z-Achse für die Hauptschwingung. sign kehrt die Richtung um (linke/rechte Seite)."""
        pts = [Vector(p) for p in pts]; start = None; bp = list(pts)
        if parent:
            pc = self.ch[parent]; start = pc["ids"][at]; bp = [self.g.p[start]] + pts
        ids = self.g.chain(pts, radii, start=start, tag=name)
        self.ch[name] = dict(ids=ids, kind=kind, parent=parent, at=at, phase=phase, axis=axis, amp=amp, sign=sign, bp=bp, bones=bones)
        self.order.append(name); return ids

    def p(self, name, i): return Vector(self.g.p[self.ch[name]["ids"][i]])
    def bone(self, name, seg=-1):
        c = self.ch[name]; n = len(c["bp"]) - 1; seg = seg if seg >= 0 else n + seg; return "%s_%d" % (name, max(0, min(n - 1, seg)))

    def part(self, ob, chain, seg=-1):
        K.mark_rigid(ob, self.bone(chain, seg) if chain != "Wurzel" else "Wurzel"); self.parts.append(ob); return ob

    # ------------------------------------------------------------ Hülle
    def body(self, m_main, m_belly=None, belly_dot=-.45, disp=((.12, .5, "CLOUDS"),), tris=14000, subdiv=2, belly_up=Vector((0, 0, 1))):
        ob = K.skin_mesh(self.key + "_Koerper", self.g, subdiv=subdiv)
        for s, sz, kind in disp: K.displace(ob, strength=s, size=sz, kind=kind)
        K.apply_all(ob); K.decimate(ob, tris); K.add_mat(ob, m_main)
        if m_belly:
            ib = K.add_mat(ob, m_belly)
            for p in ob.data.polygons:
                if p.normal.dot(belly_up) < belly_dot: p.material_index = ib
        self.mesh = ob; return ob

    # ------------------------------------------------------------ Skelett
    def rig(self):
        first = self.ch[self.order[0]]; r0 = first["bp"][0]
        bones = [("Wurzel", (r0.x, r0.y, min(0, r0.z) - 1), (r0.x, r0.y, min(0, r0.z)), None)]
        for name in self.order:
            c = self.ch[name]; bp = c["bp"]
            for i in range(len(bp) - 1):
                if i == 0:
                    if c["parent"]:
                        pc = self.ch[c["parent"]]; at = c["at"] if c["at"] >= 0 else len(pc["ids"]) + c["at"]
                        par = "%s_%d" % (c["parent"], max(0, min(len(pc["bp"]) - 2, at if pc["parent"] else at - 1)))
                    else: par = "Wurzel"
                else: par = "%s_%d" % (name, i - 1)
                bones.append(("%s_%d" % (name, i), tuple(bp[i]), tuple(bp[i + 1]), par))
        self.arm = K.armature(self.key + "_Skelett", bones); self.bone_names = [b[0] for b in bones]
        return self.arm

    def finish(self, falloff=3.0):
        self.rig(); body = K.join([self.mesh] + self.parts, self.key + "_Koerper")
        K.skin_to(body, self.arm, only=[b for b in self.bone_names if b != "Wurzel"], falloff=falloff); self.mesh = body
        self.animate(); return self.arm, body

    # ------------------------------------------------------------ Animationen
    def _set(self, pb, bn, v, axis):
        if bn not in pb: return
        e = list(pb[bn].rotation_euler); e[axis] += v; pb[bn].rotation_euler = e

    def pose(self, t, mode, pb):
        w = TAU * t
        def strike(x):  # Ausholen (−), Zuschlagen (+), zurück
            if x < .4: return -math.sin(x / .4 * math.pi / 2)
            if x < .55: return -1 + 1.6 * math.sin((x - .4) / .15 * math.pi / 2)
            return .6 * (1 - (x - .55) / .45)
        for name in self.order:
            c = self.ch[name]; n = len(c["bp"]) - 1; k0 = c["kind"]; ax = c["axis"]; s = c["sign"]; a = c["amp"]; ph = TAU * c["phase"]
            for i in range(n):
                bn = "%s_%d" % (name, i); f = (i + 1) / n
                if k0 == "spine":
                    if mode == "Idle": self._set(pb, bn, .03 * math.sin(w + i * .6), 0)
                    elif mode == "Laufen": self._set(pb, bn, .05 * a * math.sin(w + i * .5), 2); self._set(pb, bn, .025 * math.sin(2 * w), 0)
                    else: self._set(pb, bn, .08 * a * strike(t) * f, 0)
                elif k0 in ("neck", "head"):
                    if mode == "Idle": self._set(pb, bn, .07 * math.sin(w + 1), 0); self._set(pb, bn, .1 * math.sin(w), 2)
                    elif mode == "Laufen": self._set(pb, bn, .06 * math.sin(2 * w), 0)
                    else: self._set(pb, bn, .35 * a * strike(t), 0)
                elif k0 == "jaw":
                    o = .1 + .08 * math.sin(2 * w) if mode == "Idle" else .15 if mode == "Laufen" else .15 + .7 * max(0, -strike(t) if t < .45 else 0) + .5 * max(0, min(1, (t - .35) / .1)) * max(0, 1 - (t - .45) / .3)
                    self._set(pb, bn, o * s, ax)
                elif k0 == "leg":
                    if mode == "Laufen":
                        v = (.42 * math.sin(w + ph) if i == 0 else -.38 * max(0, math.sin(w + ph + 1.2)) if i == 1 else .2 * math.sin(w + ph + 2))
                        self._set(pb, bn, v * a * s, ax)
                    elif mode == "Idle": self._set(pb, bn, .02 * math.sin(w + ph) * s, ax)
                    else: self._set(pb, bn, (.08 * strike(t) if i == 0 else 0) * s, ax)
                elif k0 == "arm":
                    if mode == "Laufen": self._set(pb, bn, (.35 * math.sin(w + ph) if i == 0 else -.2 + .1 * math.sin(w + ph)) * a * s, ax)
                    elif mode == "Idle": self._set(pb, bn, (.05 * math.sin(w + ph) if i == 0 else -.1) * s, ax)
                    else: self._set(pb, bn, (1.3 * strike(t) if i == 0 else .7 * strike(t)) * a * s, ax)
                elif k0 == "claw":  # Schere/Zange: öffnet und schnappt
                    o = .15 + .1 * math.sin(2 * w) if mode != "Angriff" else .15 + .6 * max(0, -strike(t))
                    self._set(pb, bn, o * s, ax)
                elif k0 in ("tail", "tentacle"):
                    amp = (.1 if mode == "Idle" else .2 if mode == "Laufen" else .3) * a
                    sp = 1 if mode != "Laufen" else 1
                    self._set(pb, bn, amp * math.sin(w * sp - i * .8 + ph) * s, ax)
                    if k0 == "tentacle": self._set(pb, bn, amp * .7 * math.sin(w - i * .6 + ph + 1.3), 2 - ax if ax in (0, 2) else 0)
                    if mode == "Angriff" and k0 == "tail" and c["amp"] > 1.2: self._set(pb, bn, .5 * strike(t) * f, 0)
                elif k0 == "wing":
                    fl = (.18 * math.sin(w * 2 + ph) if mode == "Idle" else .5 * math.sin(w * 2 + ph) if mode == "Laufen" else .6 * math.sin(w * 3 + ph))
                    self._set(pb, bn, fl * a * s * (1 if i == 0 else .5), ax)
                elif k0 == "stalk":
                    self._set(pb, bn, .12 * math.sin(w + ph + i) * a, 0); self._set(pb, bn, .1 * math.sin(w + ph * 2 + i), 2)
        if self.extra_anim: self.extra_anim(t, mode, pb)

    def animate(self):
        import bpy
        for name, frames in (("Idle", 72), ("Laufen", 40), ("Angriff", 48)):
            a = K.action(self.arm, name, frames, lambda t, pb, md=name: self.pose(t, md, pb)); K.push_nla(self.arm, a)
        self.arm.animation_data.action = bpy.data.actions.get("Idle")

# ---------------------------------------------------------------- häufige Anbauteile
def eyes(cr, chain, center, side_x, fwd, m_eye, r=.18, seg=-1, n=1, spread=.3):
    out = []
    for sd in (-1, 1):
        for k in range(n):
            p = Vector(center) + Vector((sd * (side_x + k * spread * .3), 0, k * spread * .5)) + Vector(fwd) * .0
            e = K.prim("sphere", loc=p, scale=(r, r * .85, r * .8), m=m_eye, name="Auge", segments=16, ring_count=8); cr.part(e, chain, seg); out.append(e)
    return out

def spikes_along(cr, chain, m, h0=.4, h1=.9, back=Vector((0, 0, 1)), every=1, r=.18, tilt=.3, start=0, end=None):
    ids = cr.ch[chain]["ids"]; end = end if end is not None else len(ids)
    for i in range(start, end, every):
        p = cr.p(chain, i); rad = cr.g.r[ids[i]]; f = (i - start) / max(1, end - start - 1)
        h = h0 + (h1 - h0) * math.sin(math.pi * f)
        prev = cr.p(chain, max(0, i - 1)); nxt = cr.p(chain, min(len(ids) - 1, i + 1)); t = (nxt - prev); t = t.normalized() if t.length > 1e-4 else Vector((0, -1, 0))
        b = Vector(back) - t * Vector(back).dot(t); b = b.normalized() if b.length > 1e-4 else Vector((0, 0, 1))
        base = p + b * rad * .85; tip = base + b * h - t * h * tilt
        cr.part(K.horn(base, tip, r, m, segs=3, name="Stachel"), chain, max(0, min(len(cr.ch[chain]["bp"]) - 2, i if cr.ch[chain]["parent"] else i - 1)))

def ground_ring(cr, center, m_rock, m_dust=None, r=2.6, n=12, seed=3, mound=True):
    import random; rnd = random.Random(seed); c = Vector(center)
    if mound and m_dust:
        md = K.prim("sphere", loc=c + Vector((0, 0, -.35)), scale=(r, r * .92, .6), m=m_dust, name="Huegel", segments=24, ring_count=12)
        K.displace(md, .2, .4, kind="CLOUDS"); K.apply_all(md); cr.part(md, "Wurzel")
    for k in range(n):
        a = k / n * TAU + rnd.uniform(-.2, .2); rr = r * .85 + rnd.uniform(-.3, .4)
        rk = K.prim("ico", loc=c + Vector((math.cos(a) * rr, math.sin(a) * rr, rnd.uniform(-.05, .15))), scale=[rnd.uniform(.25, .55)] * 3, m=m_rock, name="Brocken", subdivisions=2)
        rk.scale = (1, 1, .7); K.displace(rk, .1, .3, kind="CLOUDS"); K.apply_all(rk); cr.part(rk, "Wurzel")

def plate(cr, chain, i, m, w=1.0, l=.6, t=.14, up=Vector((0, 0, 1)), lift=.8, bev=.06, seg=None):
    ids = cr.ch[chain]["ids"]; p = cr.p(chain, i); rad = cr.g.r[ids[i]]
    a = cr.p(chain, max(0, i - 1)); b = cr.p(chain, min(len(ids) - 1, i + 1)); tt = (b - a).normalized(); n = Vector(up) - tt * Vector(up).dot(tt); n = n.normalized() if n.length > 1e-4 else Vector((0, 0, 1)); side = tt.cross(n).normalized()
    pl = K.prim("cube", loc=p + n * rad * lift, scale=(rad * w, l * rad + .1, t), m=m, name="Platte")
    pl.rotation_euler = Matrix((side, tt, n)).transposed().to_euler(); K.bevel(pl, bev, 2); K.apply_all(pl)
    bi = seg if seg is not None else max(0, min(len(cr.ch[chain]["bp"]) - 2, i if cr.ch[chain]["parent"] else i - 1))
    return cr.part(pl, chain, bi)
