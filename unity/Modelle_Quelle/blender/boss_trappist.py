# Kristallhydra (Trappist): drei Köpfe auf langen Hälsen, Körper aus lebendem Kristall.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("trappist"); rnd = random.Random(16)
    m_haut = K.mat("3a3050", gloss=.6); m_bauch = K.mat("7a6a9a", gloss=.5); m_kristall = K.mat("b98cff", emit=2.5, gloss=1.0); m_hell = K.mat("e0d0ff", emit=4, gloss=1.0)
    m_auge = K.mat("6ff2d2", emit=7, gloss=.9); m_zahn = K.mat("f0eaff", gloss=.7)
    cr.chain("rumpf", [(0, 2.4, 2.6), (0, .6, 3.4), (0, -1.2, 3.6)], [1.8, 2.5, 2.1], kind="spine", amp=.8)
    cr.chain("schwanz", [(0, 4.0, 2.2), (0, 5.6, 1.4), (.8, 6.9, .8), (1.8, 7.6, .6)], [1.2, .9, .6, .3], parent="rumpf", at=0, kind="tail", axis=2, amp=1.2)
    heads = []
    for k, (x, ph) in enumerate(((-1.6, 0), (0, .33), (1.6, .66))):
        nn = "hals_%d" % k
        cr.chain(nn, [(x * .7, -2.2, 4.6), (x * 1.0, -3.0, 6.0), (x * 1.15, -3.4, 7.4), (x * 1.25, -3.5, 8.4)], [1.0, .82, .72, .7], parent="rumpf", at=-1, kind="neck", phase=ph)
        hn = "kopf_%d" % k; cr.chain(hn, [(x * 1.3, -4.4, 8.6), (x * 1.3, -5.4, 8.3)], [.9, .55], parent=nn, at=-1, kind="head", phase=ph)
        jn = "kiefer_%d" % k; cr.chain(jn, [(x * 1.3, -4.4, 7.95), (x * 1.3, -5.3, 7.8)], [.55, .32], parent=nn, at=-1, kind="jaw")
        heads.append((hn, jn, x))
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        cr.chain("vorne_" + s, [(sd * 2.0, -1.3, 3.0), (sd * 3.0, -1.8, 1.6), (sd * 3.1, -2.2, .3)], [.9, .75, .65], parent="rumpf", at=-1, kind="leg", phase=0 if sd < 0 else .5)
        cr.chain("hinten_" + s, [(sd * 2.0, 2.2, 2.6), (sd * 3.0, 2.5, 1.5), (sd * 3.1, 2.1, .3)], [1.0, .8, .65], parent="rumpf", at=0, kind="leg", phase=.5 if sd < 0 else 0)
    cr.body(m_haut, m_bauch, belly_dot=-.45, disp=((.1, .35, "VORONOI"),), tris=15000)
    for hn, jn, x in heads:
        for sd in (-1, 1):
            e = K.prim("sphere", loc=(x * 1.3 + sd * .5, -4.9, 8.95), scale=(.17, .15, .12), m=m_auge, name="Auge"); cr.part(e, hn, 0)
            cr.part(K.horn((x * 1.3 + sd * .4, -4.2, 9.3), (x * 1.3 + sd * .9, -3.4, 10.5), .2, m_kristall, segs=2, name="Kopfkristall"), hn, 0)
            for j in range(4):
                f = j / 3; p = Vector((x * 1.3 + sd * (.35 - .15 * f), -4.4 - .9 * f, 8.15)); cr.part(K.horn(p, p - Vector((0, 0, .3)), .06, m_zahn, segs=1, name="Zahn"), hn, 0)
    for k in range(34):  # Kristallbüschel auf Rücken, Hälsen, Schwanz
        a = rnd.uniform(-1.0, 1.0); y = rnd.uniform(-1.4, 3.2); rr = 2.3
        p = Vector((math.sin(a) * rr, y, 3.2 + math.cos(a) * rr * .9))
        for _ in range(rnd.randint(1, 3)):
            d = Vector((math.sin(a) * .5 + rnd.uniform(-.3, .3), rnd.uniform(-.3, .3), 1)).normalized()
            cr.part(K.horn(p, p + d * rnd.uniform(.8, 2.0), rnd.uniform(.2, .4), m_kristall if rnd.random() < .7 else m_hell, segs=1, name="Kristall"), "rumpf", 0 if y > 1.5 else 1)
    for k in range(3):
        for i in range(3):
            p = cr.p("hals_%d" % k, i); cr.part(K.horn(p + Vector((0, .4, .6)), p + Vector((0, 1.0, 1.3)), .2, m_kristall, segs=1, name="Halskristall"), "hals_%d" % k, i)
    for i in range(4):
        p = cr.p("schwanz", i); cr.part(K.horn(p + Vector((0, 0, .5)), p + Vector((0, .3, 1.4 - i * .2)), .25, m_kristall, segs=1, name="Schwanzkristall"), "schwanz", i)
    arm, body = cr.finish()
    return arm, body, Vector((0, -.8, 4.4)), 6.8
