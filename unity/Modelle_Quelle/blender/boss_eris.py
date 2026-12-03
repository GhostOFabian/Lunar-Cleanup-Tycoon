# Schattenmotte (Eris): flattert lautlos durch die ewige Nacht, leuchtende Augenflecken auf den Flügeln, Fühler wie Federn.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("eris"); rnd = random.Random(14)
    m_koerper = K.mat("35303e", gloss=.2); m_fell = K.mat("4c4551", gloss=.1); m_fluegel = K.mat("2a2630", gloss=.3); m_fleck = K.mat("b98cff", emit=6, gloss=.6); m_kern = K.mat("e8e0ff", emit=7, gloss=.6)
    m_auge = K.mat("e8e0ff", emit=6, gloss=.9); m_ader = K.mat("4a4256", gloss=.3)
    cr.chain("rumpf", [(0, 2.8, 5.2), (0, 1.2, 5.6), (0, -.4, 5.9), (0, -1.4, 6.0)], [.75, 1.0, 1.15, .95], kind="spine", amp=.6)
    cr.chain("kopf", [(0, -2.2, 6.0), (0, -2.6, 5.9)], [.85, .55], parent="rumpf", at=-1, kind="head")
    wings = []
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        for k, (dy, z, span) in enumerate(((-.6, 6.2, 6.0), (.9, 5.6, 4.4))):
            n = "fluegel_%s%d" % (s, k); cr.chain(n, [(sd * 1.5, dy, z + .2), (sd * span * .6, dy + .3, z + .9), (sd * span, dy + .8, z + .5)], [.2, .15, .1], parent="rumpf", at=2 if k == 0 else 1, kind="wing", axis=2, sign=-sd, amp=1.0, phase=k * .08)
            wings.append((n, sd, k, span, dy, z))
        cr.chain("bein_%s" % s, [(sd * .9, -.2, 5.2), (sd * 1.6, -.8, 3.6), (sd * 1.9, -1.0, 2.4)], [.15, .12, .08], parent="rumpf", at=2, kind="leg", phase=.5 if sd > 0 else 0, sign=sd)
    cr.body(m_koerper, None, disp=((.12, .25, "CLOUDS"),), tris=9000)
    for n, sd, k, span, dy, z in wings:  # Flügelflächen (je Knochen ein Blatt), Augenfleck, Adern
        for i in range(2):
            a = cr.p(n, i) if i > 0 else Vector((sd * 1.3, dy, z + .2)); b = cr.p(n, i + 1) if i < 1 else cr.p(n, 2)
            mid = (a + b) / 2; w = (b - a).length; h = 3.4 - k * 1.0 - i * .6
            leaf = K.prim("sphere", loc=mid + Vector((0, .3 + h * .35 + k * .3, -.1)), scale=(w * .62, h * .55, .06), m=m_fluegel, name="Fluegel", segments=24, ring_count=12)
            leaf.rotation_euler = (0, sd * -.12, sd * (.15 if k == 0 else -.25)); K.apply_all(leaf); cr.part(leaf, n, i)
        c = cr.p(n, 1) + Vector((sd * .4, 1.0 + k * .3, .0)); r = .85 - k * .25
        for sc, m in ((1.0, m_fleck), (.55, m_fluegel), (.28, m_kern)):
            sp = K.prim("cyl", loc=c + Vector((0, 0, .06 + (1 - sc) * .03)), m=m, name="Augenfleck", radius=r * sc, depth=.04, vertices=24); cr.part(sp, n, 1)
        for j in range(3):
            ad = K.horn(Vector((sd * 1.3, dy, z + .25)), c + Vector((sd * (j - 1) * .8, (j - 1) * .9, .05)), .05, m_ader, segs=1, name="Ader"); cr.part(ad, n, 0)
    for sd in (-1, 1):
        e = K.prim("sphere", loc=(sd * .45, -2.75, 6.1), scale=(.32, .28, .3), m=m_auge, name="Auge"); cr.part(e, "kopf", 1)
        f = K.horn((sd * .3, -2.7, 6.5), (sd * 1.4, -3.6, 8.0), .05, m_fell, segs=4, bend=(sd * .3, 0, .3), name="Fuehler"); cr.part(f, "kopf", 1)
        for j in range(8):
            t = .25 + j * .09; p = Vector((sd * .3, -2.7, 6.5)).lerp(Vector((sd * 1.4, -3.6, 8.0)), t)
            cr.part(K.horn(p, p + Vector((sd * .35, -.15, -.1)), .03, m_fell, segs=1, name="Feder"), "kopf", 1)
    for k in range(18):  # Pelzkragen
        a = rnd.uniform(0, C.TAU); p = Vector((math.cos(a) * 1.05, -1.1 + rnd.uniform(-.3, .3), 6.0 + math.sin(a) * 1.0))
        cr.part(K.horn(p, p + (p - Vector((0, -1.1, 6.0))).normalized() * .5, .14, m_fell, segs=1, name="Pelz"), "rumpf", 2)
    arm, body = cr.finish(falloff=4.0)
    return arm, body, Vector((0, 0, 5.4)), 6.6
