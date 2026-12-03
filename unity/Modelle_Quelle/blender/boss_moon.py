# Staubdrache (Mond): Schlange aus Mondstaub und Geröll, taucht aus dem Regolith auf. Felsplatten auf dem Rücken,
# Knochenstacheln, zwei gebogene Hörner, Unterkiefer mit Zähnen, kalt leuchtende Augen, Geröllring am Austrittsloch.
# Blender: Z oben, Vorderseite −Y. Größe ~10 m.
import math
from mathutils import Vector
import lc_kit as K

KEY = "moon"
COL = dict(glut="7fe3ff", haut="6f7178", bauch="bdb5a3", platte="3e4149", stachel="ece6d6", horn="d9d0bc", auge="9fe8ff", zahn="f2eee4", geroell="77787d", staub="8a8a8e", maul="3a2a2a")

def spine_pt(s):
    return Vector((.9 * math.sin(2 * math.pi * s * .9), 5.2 - 8.4 * s, -1.6 + 9.2 * math.sin(math.pi * s * .6)))

def build(out):
    N = 15; S = [spine_pt(i / (N - 1)) for i in range(N)]
    R = [.55 + .75 * math.sin(math.pi * min(1, i / (N - 1) * 1.15)) for i in range(N)]; R[-1] = 1.05
    g = K.Graph(); sp = g.chain(S, R, tag="rumpf")
    nk = S[-1]; t = (S[-1] - S[-2]).normalized(); fwd = Vector((0, -1, -.15)).normalized()
    head1 = nk + fwd * 1.1 + Vector((0, 0, .15)); snout = nk + fwd * 2.5 + Vector((0, 0, -.1))
    hd = g.chain([head1, snout], [1.35, .8], start=sp[-1], tag="kopf")
    jaw = g.chain([head1 + Vector((0, -.4, -.75)), head1 + Vector((0, -1.7, -1.05))], [.6, .42], start=hd[0], tag="kiefer")
    body = K.skin_mesh("moon_Koerper", g, subdiv=2)
    K.displace(body, strength=.22, size=.35, kind="CLOUDS"); K.displace(body, strength=.18, size=.6); K.apply_all(body); K.decimate(body, 16000)
    m_haut = K.mat(COL["haut"], gloss=.15); m_bauch = K.mat(COL["bauch"], gloss=.2); K.add_mat(body, m_haut); ib = K.add_mat(body, m_bauch)
    # Bauch heller: Flächen, die von der Rückenseite weg zeigen
    def back_n(i):
        a = S[max(0, i - 1)]; b = S[min(N - 1, i + 1)]; tt = (b - a).normalized(); up = Vector((0, 0, 1)); n = up - tt * up.dot(tt)
        return n.normalized() if n.length > 1e-3 else Vector((0, 1, 0))
    BN = [back_n(i) for i in range(N)]
    for p in body.data.polygons:
        c = p.center; i = min(range(N), key=lambda k: (S[k] - c).length)
        if i < N - 1 and p.normal.dot(BN[i]) < -.5: p.material_index = ib
    parts = []
    # Rückenplatten + Stacheln
    m_pl = K.mat(COL["platte"], gloss=.1); m_st = K.mat(COL["stachel"], gloss=.45); m_gl = K.mat(COL["glut"], emit=4, gloss=.8)
    for i in range(2, N - 1):
        a = S[i - 1]; b = S[i + 1]; tt = (b - a).normalized(); n = BN[i]; side = tt.cross(n).normalized()
        pos = S[i] + n * R[i] * .78
        pl = K.prim("cube", loc=pos, scale=(R[i] * .95, .42 * R[i] + .15, .16), m=m_pl, name="Platte")
        mx = K.Matrix((side, tt, n)).transposed(); pl.rotation_euler = mx.to_euler(); K.bevel(pl, .07, 2); K.apply_all(pl)
        K.mark_rigid(pl, "Wirbel_%02d" % min(i, N - 2)); parts.append(pl)
        gl = K.prim("cube", loc=pos - n * .1 - tt * (.42 * R[i] + .12), scale=(R[i] * .9, .05, .07), m=m_gl, name="Glutfuge"); gl.rotation_euler = mx.to_euler(); K.apply_all(gl)
        K.mark_rigid(gl, "Wirbel_%02d" % min(i, N - 2)); parts.append(gl)
        h = .5 + .55 * math.sin(math.pi * i / (N - 1))
        stc = K.horn(pos + n * .1, pos + n * (h + .25) - tt * .35, .2, m_st, segs=3, name="Stachel"); K.mark_rigid(stc, "Wirbel_%02d" % min(i, N - 2)); parts.append(stc)
        for sd in (-1, 1):
            if i % 2 == 0:
                sp2 = K.horn(S[i] + side * sd * R[i] * .85, S[i] + side * sd * (R[i] + .45) + n * .2 - tt * .2, .1, m_st, segs=2, name="Seitenstachel")
                K.mark_rigid(sp2, "Wirbel_%02d" % min(i, N - 2)); parts.append(sp2)
    # Kopf: Hörner, Augen, Zähne, Maul-Innenfarbe
    m_h = K.mat(COL["horn"], gloss=.4); m_eye = K.mat(COL["auge"], emit=6, gloss=.9); m_z = K.mat(COL["zahn"], gloss=.6)
    for sd in (-1, 1):
        hb = head1 + Vector((sd * .75, .35, .7)); ht = hb + Vector((sd * .9, 2.2, 1.0))
        hr = K.horn(hb, ht, .32, m_h, segs=6, bend=(sd * .35, 0, .7), name="Horn"); K.mark_rigid(hr, "Kopf"); parts.append(hr)
        e = K.prim("sphere", loc=head1 + Vector((sd * .66, -.75, .42)), scale=(.2, .17, .14), m=m_eye, name="Auge", segments=16, ring_count=8); K.mark_rigid(e, "Kopf"); parts.append(e)
        brow = K.prim("cube", loc=head1 + Vector((sd * .62, -.62, .62)), scale=(.22, .15, .05), rot=(0.25, sd * .35, 0), m=m_pl, name="Braue"); K.bevel(brow, .04); K.apply_all(brow); K.mark_rigid(brow, "Kopf"); parts.append(brow)
        for k in range(5):
            f = k / 4.0; p = head1.lerp(snout, .25 + .7 * f) + Vector((sd * (.55 - .25 * f), 0, -.42 + .1 * f))
            z = K.horn(p, p + Vector((0, 0, -.34 + .1 * f)), .07, m_z, segs=1, name="Zahn"); K.mark_rigid(z, "Kopf"); parts.append(z)
            jp = g.p[jaw[0]].lerp(g.p[jaw[1]], .2 + .7 * f) + Vector((sd * (.4 - .2 * f), 0, .32))
            z2 = K.horn(jp, jp + Vector((0, 0, .28 - .08 * f)), .06, m_z, segs=1, name="Zahn"); K.mark_rigid(z2, "Kiefer"); parts.append(z2)
    # Geröllring am Austrittsloch (bewegt sich nicht)
    m_g = K.mat(COL["geroell"], gloss=.05); m_s = K.mat(COL["staub"], gloss=.02)
    hole = Vector((S[1].x, S[1].y, 0)); import random; rnd = random.Random(7)
    mound = K.prim("sphere", loc=hole + Vector((0, 0, -.35)), scale=(2.6, 2.4, .7), m=m_s, name="Staubhuegel", segments=24, ring_count=12)
    K.displace(mound, .25, .4, kind="CLOUDS"); K.apply_all(mound); K.mark_rigid(mound, "Wurzel"); parts.append(mound)
    for k in range(13):
        a = k / 13 * 2 * math.pi + rnd.uniform(-.2, .2); rr = 2.2 + rnd.uniform(-.3, .5)
        rk = K.prim("ico", loc=hole + Vector((math.cos(a) * rr, math.sin(a) * rr, rnd.uniform(-.05, .2))), scale=[rnd.uniform(.25, .6)] * 3, m=m_g, name="Brocken", subdivisions=2)
        rk.scale = (1, 1, .7); K.displace(rk, .12, .3, kind="CLOUDS"); K.apply_all(rk); K.mark_rigid(rk, "Wurzel"); parts.append(rk)
    # Armatur
    bones = [("Wurzel", (hole.x, hole.y, -1), (hole.x, hole.y, 0), None)]
    for i in range(N - 1): bones.append(("Wirbel_%02d" % i, tuple(S[i]), tuple(S[i + 1]), "Wurzel" if i == 0 else "Wirbel_%02d" % (i - 1)))
    bones.append(("Kopf", tuple(S[-1]), tuple(snout), "Wirbel_%02d" % (N - 2)))
    bones.append(("Kiefer", tuple(head1 + Vector((0, .2, -.6))), tuple(g.p[jaw[1]]), "Kopf"))
    arm = K.armature("moon_Skelett", bones)
    body = K.join([body] + parts, "moon_Koerper")
    soft = [b[0] for b in bones if b[0] != "Wurzel"]
    K.skin_to(body, arm, only=soft, falloff=3.0)
    # Animationen (Knochen: Y entlang des Knochens; X nickt, Z schwenkt seitlich)
    nb = N - 1
    def idle(t, pb):
        w = 2 * math.pi * t
        for k in range(nb):
            pb["Wirbel_%02d" % k].rotation_euler = (.035 * math.sin(w + k * .55), 0, .03 * math.sin(w + k * .4))
        pb["Kopf"].rotation_euler = (.08 * math.sin(w * 2 + 1), 0, .1 * math.sin(w))
        pb["Kiefer"].rotation_euler = (.12 + .1 * math.sin(w * 2), 0, 0)
    def laufen(t, pb):
        w = 2 * math.pi * t
        for k in range(nb):
            f = min(1, k / 4)
            pb["Wirbel_%02d" % k].rotation_euler = (.05 * math.sin(2 * w - k * .7) * f, 0, .14 * math.sin(w - k * .6) * f)
        pb["Kopf"].rotation_euler = (.06 * math.sin(2 * w), 0, -.12 * math.sin(w - nb * .6))
        pb["Kiefer"].rotation_euler = (.15, 0, 0)
    def angriff(t, pb):
        def ease(x): return x * x * (3 - 2 * x)
        if t < .35: k0 = -ease(t / .35)
        elif t < .55: k0 = -1 + 2.2 * ease((t - .35) / .2)
        else: k0 = 1.2 * (1 - ease((t - .55) / .45))
        for k in range(nb):
            f = max(0, (k - nb * .45) / (nb * .55))
            pb["Wirbel_%02d" % k].rotation_euler = (.16 * k0 * f, 0, .03 * math.sin(2 * math.pi * t * 2 + k))
        pb["Kopf"].rotation_euler = (.35 * k0, 0, 0)
        pb["Kiefer"].rotation_euler = (.15 + .65 * max(0, min(1, (t - .25) / .2)) * (1 - max(0, (t - .6) / .4)), 0, 0)
    for name, frames, fn in (("Idle", 72, idle), ("Laufen", 40, laufen), ("Angriff", 48, angriff)):
        a = K.action(arm, name, frames, fn); K.push_nla(arm, a)
    arm.animation_data.action = bpy_action("Idle")
    return arm, body, Vector((0, 1.0, 3.2)), 6.5

def bpy_action(name):
    import bpy; return bpy.data.actions.get(name)
