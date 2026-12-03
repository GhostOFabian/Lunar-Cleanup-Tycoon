# Eiskrake (Europa): bricht durch das Eis. Acht Fangarme aus gefrorenem Ozeanwasser, Augen wie Polarlicht.
import math
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("europa")
    m_haut = K.mat("4f78a8", gloss=.55); m_bauch = K.mat("a9c8e0", gloss=.6); m_eis = K.mat("dff6ff", emit=.4, gloss=.95); m_auge = K.mat("6ff2d2", emit=7, gloss=.9)
    m_saug = K.mat("cfe6f5", gloss=.7); m_dunkel = K.mat("26405e", gloss=.4)
    cr.chain("rumpf", [(0, 0, 2.2), (0, .35, 4.2), (0, .8, 6.3), (0, 1.25, 7.9), (0, 1.5, 8.7)], [1.9, 2.45, 2.25, 1.5, .7], kind="spine", amp=1.2)
    ten = []
    for k in range(8):
        a = (k + .5) / 8 * C.TAU; ca, sa = math.cos(a), math.sin(a); curl = 1 if k % 2 else -1
        pts = []; rs = [.78, .62, .5, .4, .3, .2, .12]
        for j, (d, z) in enumerate(((1.9, 1.5), (3.1, .75), (4.3, .45), (5.4, .55), (6.3, 1.1), (6.8, 1.9), (6.7, 2.7))):
            tw = curl * .18 * j * j / 6; pts.append((ca * d - sa * tw * d * .2, sa * d + ca * tw * d * .2, z))
        n = "arm_%d" % k; cr.chain(n, pts, rs, parent="rumpf", at=0, kind="tentacle", phase=k / 8, axis=0, amp=1.0); ten.append(n)
    cr.body(m_haut, m_bauch, belly_dot=-.35, disp=((.08, .5, "CLOUDS"),), tris=16000)
    for sd in (-1, 1):
        for big, (dx, dz) in ((True, (1.15, 4.7)), (False, (1.55, 5.5))):
            r = .45 if big else .22
            e = K.prim("sphere", loc=(sd * dx, -1.75 if big else -1.25, dz), scale=(r, r * .7, r), m=m_auge, name="Auge", segments=20, ring_count=10); cr.part(e, "rumpf", 1)
            lid = K.prim("sphere", loc=(sd * dx, -1.6 if big else -1.1, dz + r * .55), scale=(r * 1.25, r * .9, r * .45), m=m_dunkel, name="Lid"); cr.part(lid, "rumpf", 1)
    for n in ten:  # Saugnäpfe unten, Eiszacken oben
        for j in range(1, 6):
            p = cr.p(n, j); rad = cr.g.r[cr.ch[n]["ids"][j]]
            cr.part(K.prim("cyl", loc=p - Vector((0, 0, rad * .85)), scale=(1, 1, 1), m=m_saug, name="Napf", radius=rad * .38, depth=.1, vertices=12), n, j)
            if j % 2: cr.part(K.horn(p + Vector((0, 0, rad * .8)), p + Vector((0, 0, rad * .8 + .35 + .1 * (6 - j))), rad * .35, m_eis, segs=2, name="Eiszacke"), n, j)
    import random; rnd = random.Random(11)
    for k in range(10):  # Eiszacken auf dem Kopf
        a = rnd.uniform(0, C.TAU); z = rnd.uniform(5.2, 8.0); rr = 2.3 - (z - 5.2) * .5
        p = Vector((math.cos(a) * rr * .8, .8 + math.sin(a) * rr * .8 + .4, z))
        if p.y < -.6: continue
        cr.part(K.horn(p, p + (p - Vector((0, .9, z - .3))).normalized() * rnd.uniform(.6, 1.2), .2, m_eis, segs=2, name="Kopfeis"), "rumpf", 2 if z > 6.3 else 1)
    for k in range(11):  # Eisschollen ringsum
        a = k / 11 * C.TAU + rnd.uniform(-.2, .2); d = rnd.uniform(4.5, 7.5)
        sc = K.prim("cube", loc=(math.cos(a) * d, math.sin(a) * d, .1), scale=(rnd.uniform(.5, 1.1), rnd.uniform(.4, .9), rnd.uniform(.15, .35)), rot=(rnd.uniform(-.25, .25), rnd.uniform(-.25, .25), rnd.uniform(0, 3)), m=m_eis, name="Scholle")
        K.bevel(sc, .06); K.apply_all(sc); cr.part(sc, "Wurzel")
    arm, body = cr.finish(falloff=3.5)
    return arm, body, Vector((0, 0, 3.4)), 6.6
