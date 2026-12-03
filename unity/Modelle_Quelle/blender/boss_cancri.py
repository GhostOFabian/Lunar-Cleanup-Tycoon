# Diamantskorpion (Cancri): lebt auf dem Diamantplaneten, Stachel ist ein einziger glühender Diamant.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("cancri"); rnd = random.Random(18)
    m_panzer = K.mat("1e2230", gloss=.85); m_rand = K.mat("4a5068", gloss=.7); m_diamant = K.mat("dff6ff", emit=2.0, gloss=1.0); m_glut = K.mat("ff5a4a", emit=7, gloss=.7)
    m_auge = K.mat("ff5a4a", emit=6, gloss=.9); m_bauch = K.mat("353a4b", gloss=.5)
    cr.chain("rumpf", [(0, 1.6, 1.9), (0, .2, 2.1), (0, -1.2, 2.0)], [1.3, 1.6, 1.3], kind="spine", amp=.5)
    sting = [(0, 3.0, 2.2), (0, 4.0, 3.2), (0, 4.4, 4.6), (0, 3.9, 6.0), (0, 2.8, 7.0), (0, 1.6, 7.2)]
    cr.chain("schwanz", sting, [.95, .85, .75, .65, .55, .45], parent="rumpf", at=0, kind="tail", axis=0, amp=1.5)
    legs = []
    for k in range(4):
        for sd in (-1, 1):
            n = "bein_%s%d" % ("l" if sd < 0 else "r", k); y = -.9 + k * .75; ph = (k % 2) * .5 + (.5 if sd > 0 else 0)
            cr.chain(n, [(sd * 1.5, y, 1.9), (sd * 2.8, y + (k - 1.5) * .3, 2.8), (sd * 3.7, y + (k - 1.5) * .5, .9), (sd * 3.9, y + (k - 1.5) * .6, .1)], [.35, .3, .22, .1], parent="rumpf", at=1, kind="leg", phase=ph, axis=2, sign=sd, amp=.7)
            legs.append(n)
    for sd in (-1, 1):
        a = "arm_" + ("l" if sd < 0 else "r")
        cr.chain(a, [(sd * 1.3, -2.0, 2.1), (sd * 2.2, -3.0, 2.5), (sd * 2.1, -4.0, 2.4)], [.5, .48, .8], parent="rumpf", at=-1, kind="arm", phase=.25 * sd)
        cr.chain("zange_" + a[-1], [(sd * 2.25, -5.0, 2.45), (sd * 2.3, -5.7, 2.4)], [.4, .16], parent=a, at=-1, kind="claw", axis=2, sign=sd)
    cr.body(m_bauch, None, disp=((.03, .5, "CLOUDS"),), tris=11000)
    for i in range(3):  # Rückenplatten
        C.plate(cr, "rumpf", i, m_panzer, w=1.3, l=.9, t=.2, lift=.75)
    for i in range(6):
        p = cr.p("schwanz", i); r = cr.g.r[cr.ch["schwanz"]["ids"][i]]
        seg = K.prim("sphere", loc=p, scale=(r * 1.15, r * 1.15, r * 1.15), m=m_panzer, name="Glied"); cr.part(seg, "schwanz", i)
        if i < 5: cr.part(K.horn(p + Vector((0, 0, r)), p + Vector((0, .2, r + .4)), .12, m_rand, segs=1, name="Gliedzacke"), "schwanz", i)
    tip = cr.p("schwanz", 5); bulb = K.prim("sphere", loc=tip + Vector((0, -.4, -.1)), scale=(.6, .7, .6), m=m_glut, name="Giftblase"); cr.part(bulb, "schwanz", 5)
    gem = K.prim("cone", loc=tip + Vector((0, -1.3, -.4)), m=m_diamant, name="Diamantstachel", vertices=8, radius1=.45, radius2=0, depth=1.6); C.K.aim(gem, (0, -1, -.45)); cr.part(gem, "schwanz", 5)
    for sd in (-1, 1):
        a = "arm_" + ("l" if sd < 0 else "r"); z = "zange_" + a[-1]
        claw = K.prim("sphere", loc=cr.p(a, 2) + Vector((0, -.3, 0)), scale=(.85, 1.15, .65), m=m_panzer, name="Schere"); cr.part(claw, a, 2)
        cr.part(K.horn(cr.p(a, 2) + Vector((-sd * .3, -.9, 0)), cr.p(a, 2) + Vector((-sd * .1, -2.0, 0)), .28, m_rand, segs=3, bend=(sd * .25, 0, 0), name="Scherenfinger"), a, 2)
        cr.part(K.horn(cr.p(z, 0), cr.p(z, 1) + Vector((-sd * .2, -.2, 0)), .24, m_diamant, segs=3, bend=(-sd * .2, 0, 0), name="Scherenklinge"), z, 1)
        for j in range(3): cr.part(K.prim("sphere", loc=(sd * (.3 + j * .22), -1.9, 2.75 + (j % 2) * .12), scale=(.1, .1, .1), m=m_auge, name="Auge"), "rumpf", 1)
    for k in range(16):  # Diamanten im Boden
        a = rnd.uniform(0, C.TAU); d = rnd.uniform(3.5, 6.5); h = rnd.uniform(.4, 1.0)
        dm = K.prim("cone", loc=(math.cos(a) * d, math.sin(a) * d, h / 2), m=m_diamant, name="Diamant", vertices=6, radius1=h * .4, radius2=0, depth=h); cr.part(dm, "Wurzel")
    arm, body = cr.finish()
    return arm, body, Vector((0, 0, 3.2)), 6.0
