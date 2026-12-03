# Geisterkoloss (Poltergeist): schwebender Koloss aus Pulsarlicht und Weltraumschrott, Ketten aus Satellitenringen.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("poltergeist"); rnd = random.Random(20)
    m_geist = K.mat("9fe8d0", emit=1.5, gloss=.8); m_kern = K.mat("e0fff4", emit=7, gloss=.8); m_schrott = K.mat("636a75", gloss=.75); m_dunkel = K.mat("2a2f38", gloss=.5)
    m_auge = K.mat("e0fff4", emit=8, gloss=.9); m_rost = K.mat("8a5a3a", gloss=.3)
    cr.chain("rumpf", [(0, 0, 1.4), (0, .1, 3.0), (0, .2, 4.8), (0, .1, 6.4)], [.5, 1.5, 2.2, 2.0], kind="spine", amp=1.4)
    cr.chain("kopf", [(0, -.3, 7.6), (0, -.6, 8.3)], [1.3, .9], parent="rumpf", at=-1, kind="head")
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        cr.chain("arm_" + s, [(sd * 2.5, .2, 6.2), (sd * 3.6, -.3, 4.8), (sd * 4.0, -1.0, 3.4), (sd * 4.0, -1.5, 2.6)], [.8, .65, .55, .7], parent="rumpf", at=-1, kind="arm", phase=.5 if sd < 0 else 0)
    for k in range(3):  # schleifende Ketten
        a = (k - 1) * .7; cr.chain("kette_%d" % k, [(math.sin(a) * 1.2, 1.2, 2.4), (math.sin(a) * 1.8, 2.6, 1.2), (math.sin(a) * 2.2, 4.2, .4), (math.sin(a) * 2.4, 5.8, .2)], [.12, .1, .1, .1], parent="rumpf", at=1, kind="tail", phase=k / 3, axis=2, amp=.8)
    cr.body(m_geist, None, disp=((.25, .5, "CLOUDS"),), tris=12000)
    core = K.prim("sphere", loc=(0, -1.6, 5.0), scale=(.7, .5, .7), m=m_kern, name="Pulsarkern"); cr.part(core, "rumpf", 2)
    for k in range(3):
        ring = K.prim("torus", loc=(0, -1.6, 5.0), rot=(k * 1.0, k * .6, 0), m=m_kern, name="Strahlring", major_radius=1.0 + k * .12, minor_radius=.035); cr.part(ring, "rumpf", 2)
    for sd in (-1, 1):
        e = K.prim("sphere", loc=(sd * .5, -1.45, 8.0), scale=(.25, .15, .32), m=m_auge, name="Auge"); cr.part(e, "kopf", 0)
    for k in range(16):  # Schrott: Platten, Antennen, Solarzellen, im Geisterkörper
        p = Vector((rnd.uniform(-2.0, 2.0), rnd.uniform(-1.6, 1.8), rnd.uniform(2.5, 7.2)))
        kind = k % 3
        if kind == 0: o = K.prim("cube", loc=p, scale=(rnd.uniform(.3, .8), rnd.uniform(.05, .15), rnd.uniform(.3, .7)), rot=(rnd.uniform(0, 3), rnd.uniform(0, 3), 0), m=m_schrott, name="Platte")
        elif kind == 1: o = K.horn(p, p + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(.5, 1.2))), .05, m_schrott, segs=1, name="Antenne")
        else: o = K.prim("cube", loc=p, scale=(rnd.uniform(.5, .9), .03, rnd.uniform(.3, .5)), rot=(rnd.uniform(0, 3), 0, rnd.uniform(0, 3)), m=m_dunkel, name="Solarzelle")
        cr.part(o, "rumpf", 1 if p.z < 4 else 2 if p.z < 6 else 3)
    for k in range(3):  # Satellitenringe an den Ketten
        n = "kette_%d" % k
        for i in range(4):
            r = K.prim("torus", loc=cr.p(n, i), rot=(rnd.uniform(0, 3), rnd.uniform(0, 3), 0), m=m_rost if (i + k) % 2 else m_schrott, name="Kettenring", major_radius=.38, minor_radius=.09); cr.part(r, n, i)
    for sd in (-1, 1):
        a = "arm_" + ("l" if sd < 0 else "r"); fist = K.prim("cube", loc=cr.p(a, 3), scale=(.7, .7, .7), rot=(.3, .4, .2), m=m_schrott, name="Schrottfaust"); K.bevel(fist, .1); K.apply_all(fist); cr.part(fist, a, 3)
        dish = K.prim("sphere", loc=(sd * 2.3, .6, 7.0), scale=(.9, .9, .25), rot=(0, sd * .9, 0), m=m_schrott, name="Schuessel"); cr.part(dish, "rumpf", 3)
    for k in range(10):  # Geisterschweif als Lichtfetzen unten
        a = k / 10 * C.TAU; p = Vector((math.cos(a) * .8, math.sin(a) * .8, .9))
        cr.part(K.horn(p, p + Vector((math.cos(a) * .6, math.sin(a) * .6, -.9)), .3, m_geist, segs=2, name="Schweif"), "rumpf", 0)
    arm, body = cr.finish()
    return arm, body, Vector((0, 0, 4.4)), 6.0
