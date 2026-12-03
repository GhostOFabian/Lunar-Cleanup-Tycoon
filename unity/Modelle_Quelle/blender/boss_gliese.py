# Sturmrochen (Gliese): gleitet durch die Gewitterstürme, Blitze laufen über die Flügel, peitschender Schwanz.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("gliese"); rnd = random.Random(19)
    m_haut = K.mat("2e3a4a", gloss=.7); m_bauch = K.mat("9099a1", gloss=.5); m_blitz = K.mat("7fe8ff", emit=7, gloss=.6); m_gelb = K.mat("ffe066", emit=6, gloss=.6); m_auge = K.mat("ffe066", emit=7, gloss=.9)
    cr.chain("rumpf", [(0, 1.8, 5.4), (0, 0, 5.6), (0, -1.8, 5.5)], [.9, 1.3, 1.0], kind="spine", amp=.8)
    cr.chain("schwanz", [(0, 3.4, 5.3), (0, 5.4, 5.0), (0, 7.4, 4.6), (0, 9.2, 4.2)], [.45, .3, .2, .12], parent="rumpf", at=0, kind="tail", axis=2, amp=2.0)
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        cr.chain("fluegel_" + s, [(sd * 2.0, -.2, 5.6), (sd * 4.2, .2, 5.9), (sd * 6.4, .9, 5.5)], [.55, .32, .12], parent="rumpf", at=1, kind="wing", axis=2, sign=-sd, amp=.9)
        cr.chain("horn_" + s, [(sd * .8, -2.9, 5.4), (sd * .9, -3.8, 5.2)], [.35, .18], parent="rumpf", at=-1, kind="stalk", phase=.2 * sd, amp=.6)
    cr.body(m_haut, m_bauch, belly_dot=-.4, disp=((.04, .5, "CLOUDS"),), tris=10000)
    for sd in (-1, 1):  # Flügelflächen
        n = "fluegel_" + ("l" if sd < 0 else "r")
        for i, (w, d) in enumerate(((2.4, 3.6), (2.3, 2.6))):
            a = Vector((sd * 1.2, -.2, 5.6)) if i == 0 else cr.p(n, 0); b = cr.p(n, i + 1) if i == 0 else cr.p(n, 2)
            mid = (a + b) / 2 + Vector((0, .5, 0))
            top = K.prim("sphere", loc=mid, scale=((b - a).length * .62, d * .6, .22), m=m_haut, name="Fluegel", segments=28, ring_count=12); top.rotation_euler = (0, sd * .06, 0); K.apply_all(top); cr.part(top, n, i)
            und = K.prim("sphere", loc=mid - Vector((0, 0, .1)), scale=((b - a).length * .6, d * .58, .18), m=m_bauch, name="Fluegelunterseite", segments=24, ring_count=10); cr.part(und, n, i)
        for j in range(4):  # Blitzlinien (Zickzack aus kurzen Leuchtstäben)
            p = Vector((sd * 1.4, -.6 + j * .5, 5.85))
            for q in range(5):
                nxt = p + Vector((sd * (.9 + rnd.uniform(-.2, .2)), rnd.uniform(-.5, .5), .02)); bar = K.horn(p, nxt, .05, m_blitz if j % 2 else m_gelb, segs=1, name="Blitz")
                cr.part(bar, n, 0 if abs(nxt.x) < 4.3 else 1); p = nxt
        e = K.prim("sphere", loc=(sd * .75, -2.5, 5.95), scale=(.22, .2, .16), m=m_auge, name="Auge"); cr.part(e, "rumpf", 1)
    for i in range(4):
        p = cr.p("schwanz", i); cr.part(K.horn(p + Vector((0, 0, .2)), p + Vector((0, .4, .7)), .12, m_blitz, segs=1, name="Schwanzdorn"), "schwanz", i)
    for k in range(10):  # aufgewirbelte Staubbrocken unter ihm
        a = k / 10 * C.TAU; r = 1.2 + (k % 3) * .6
        st = K.prim("ico", loc=(math.cos(a) * r, .8 + math.sin(a) * r, .3 + (k % 4) * .5), scale=[.18 + (k % 3) * .08] * 3, m=m_bauch, name="Staub", subdivisions=1); cr.part(st, "Wurzel")
    arm, body = cr.finish(falloff=4.0)
    return arm, body, Vector((0, .8, 4.6)), 7.0
