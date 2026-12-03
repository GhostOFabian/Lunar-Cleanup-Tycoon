# Sporentitan (Kepler): wandelnder Riesenpilz aus dem Dschungel, leuchtende Sporen und Lamellen, Wurzelbeine, Rankenarme.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("kepler"); rnd = random.Random(17)
    m_stiel = K.mat("d8ccb0", gloss=.25); m_hut = K.mat("8a2e4a", gloss=.55); m_lamelle = K.mat("f0d8c0", gloss=.2); m_punkt = K.mat("fff0c8", emit=4, gloss=.6)
    m_spore = K.mat("6ff2d2", emit=6, gloss=.6); m_wurzel = K.mat("6a5838", gloss=.2); m_auge = K.mat("6ff2d2", emit=7, gloss=.9)
    cr.chain("rumpf", [(0, 0, 1.6), (0, -.1, 3.4), (0, -.2, 5.0), (0, -.2, 6.2)], [1.4, 1.25, 1.15, 1.25], kind="spine", amp=1.6)
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        cr.chain("bein_" + s, [(sd * .9, 0, 1.4), (sd * 1.4, -.4, .7), (sd * 1.8, -.7, .2)], [.85, .7, .6], parent="rumpf", at=0, kind="leg", phase=0 if sd < 0 else .5)
        cr.chain("arm_" + s, [(sd * 1.3, -.2, 4.9), (sd * 2.6, -.5, 4.4), (sd * 3.4, -.9, 3.3), (sd * 3.7, -1.2, 2.4)], [.45, .38, .3, .26], parent="rumpf", at=2, kind="arm", phase=.5 if sd < 0 else 0)
    for k in range(4):  # Wurzelranken am Fuß
        a = (k + .5) / 4 * C.TAU; cr.chain("wurzel_%d" % k, [(math.cos(a) * 1.6, math.sin(a) * 1.6, .5), (math.cos(a) * 2.6, math.sin(a) * 2.6, .15)], [.35, .18], parent="rumpf", at=0, kind="tentacle", phase=k / 4, amp=.4)
    cr.body(m_stiel, None, disp=((.1, .3, "CLOUDS"),), tris=10000)
    cap = K.prim("sphere", loc=(0, -.2, 7.4), scale=(4.2, 4.2, 2.1), m=m_hut, name="Hut", segments=48, ring_count=24)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(cap.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -.02], context="VERTS"); bm.to_mesh(cap.data); bm.free()
    sol = cap.modifiers.new("Dicke", "SOLIDIFY"); sol.thickness = .35; K.displace(cap, .12, .6, kind="CLOUDS"); K.apply_all(cap); cr.part(cap, "rumpf", 2)
    gills = K.prim("cyl", loc=(0, -.2, 7.25), m=m_lamelle, name="Lamellen", radius=4.0, depth=.25, vertices=48); cr.part(gills, "rumpf", 2)
    for k in range(36):
        a = k / 36 * C.TAU; fin = K.prim("cube", loc=(math.cos(a) * 2.5, -.2 + math.sin(a) * 2.5, 7.05), scale=(1.4, .03, .25), rot=(0, 0, a), m=m_lamelle, name="Lamelle"); cr.part(fin, "rumpf", 2)
    for k in range(26):  # leuchtende Punkte auf dem Hut
        a = rnd.uniform(0, C.TAU); r = rnd.uniform(.4, 3.6); z = 7.4 + 2.1 * math.sqrt(max(0, 1 - (r / 4.2) ** 2))
        d = K.prim("sphere", loc=(math.cos(a) * r, -.2 + math.sin(a) * r, z + .05), scale=(rnd.uniform(.2, .45), rnd.uniform(.2, .45), .12), m=m_punkt, name="Punkt"); cr.part(d, "rumpf", 2)
    for k in range(30):  # schwebende Sporen unter dem Hut
        a = rnd.uniform(0, C.TAU); r = rnd.uniform(1.6, 4.4)
        s = K.prim("sphere", loc=(math.cos(a) * r, -.2 + math.sin(a) * r, rnd.uniform(4.5, 7.0)), scale=[rnd.uniform(.06, .14)] * 3, m=m_spore, name="Spore", segments=8, ring_count=4); cr.part(s, "rumpf", 2)
    for sd in (-1, 1):
        e = K.prim("sphere", loc=(sd * .5, -1.35, 5.7), scale=(.2, .12, .25), m=m_auge, name="Auge"); cr.part(e, "rumpf", 2)
    mouth = K.prim("cube", loc=(0, -1.3, 5.0), scale=(.45, .1, .08), m=m_wurzel, name="Mund"); cr.part(mouth, "rumpf", 2)
    for k in range(8):  # kleine Pilze am Stiel
        a = rnd.uniform(0, C.TAU); z = rnd.uniform(1.6, 5.4); p = Vector((math.cos(a) * 1.25, math.sin(a) * 1.25 - .1, z))
        st = K.horn(p, p + Vector((math.cos(a) * .4, math.sin(a) * .4, .25)), .08, m_stiel, segs=1, name="Pilzstiel"); cr.part(st, "rumpf", 0 if z < 3 else 1)
        hut = K.prim("sphere", loc=p + Vector((math.cos(a) * .45, math.sin(a) * .45, .32)), scale=(.3, .3, .14), m=m_hut, name="Pilzhut"); cr.part(hut, "rumpf", 0 if z < 3 else 1)
    for sd in (-1, 1):
        a = "arm_" + ("l" if sd < 0 else "r")
        for j in range(3): cr.part(K.horn(cr.p(a, 3), cr.p(a, 3) + Vector((sd * (j - 1) * .3, -.5, -.6)), .1, m_wurzel, segs=2, name="Rankenfinger"), a, 3)
    arm, body = cr.finish()
    return arm, body, Vector((0, 0, 4.6)), 6.4
