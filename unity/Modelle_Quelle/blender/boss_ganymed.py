# Eispanzerkäfer (Ganymed): Käfer so groß wie ein Haus, Panzer aus uraltem Gletschereis, bricht mit dem Horn Krater auf.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("ganymed"); rnd = random.Random(6)
    m_chitin = K.mat("2d3446", gloss=.75); m_eis = K.mat("a8d8f0", emit=.5, gloss=.95); m_hell = K.mat("dff6ff", emit=.8, gloss=1.0); m_auge = K.mat("7fe8ff", emit=6, gloss=.9); m_gelenk = K.mat("1a1d22", gloss=.5)
    cr.chain("rumpf", [(0, 3.2, 2.5), (0, 1.4, 3.0), (0, -.6, 3.0), (0, -2.2, 2.7)], [1.6, 2.2, 2.0, 1.4], kind="spine", amp=.5)
    cr.chain("kopf", [(0, -3.4, 2.5), (0, -4.3, 2.2)], [1.2, .9], parent="rumpf", at=-1, kind="head")
    legs = []
    for k, (y, at) in enumerate(((-1.6, 3), (0, 2), (1.6, 1))):
        for sd in (-1, 1):
            n = "bein_%s%d" % ("l" if sd < 0 else "r", k); ph = (k % 2) * .5 + (.5 if sd > 0 else 0)
            cr.chain(n, [(sd * 2.2, y, 2.4), (sd * 3.6, y - .3, 3.3), (sd * 4.4, y - .6, 1.0), (sd * 4.7, y - .9, .1)], [.5, .42, .32, .18], parent="rumpf", at=at, kind="leg", phase=ph, axis=2, sign=sd, amp=.7)
            legs.append(n)
    cr.body(m_gelenk, None, disp=((.04, .5, "CLOUDS"),), tris=10000)
    for sd in (-1, 1):  # zwei Deckflügel aus Gletschereis
        wing = K.prim("sphere", loc=(sd * 1.25, 1.1, 3.6), scale=(1.55, 3.4, 1.35), m=m_eis, name="Deckfluegel", segments=32, ring_count=16)
        K.displace(wing, .12, .4); K.apply_all(wing); cr.part(wing, "rumpf", 1)
    shield = K.prim("sphere", loc=(0, -2.2, 3.1), scale=(1.9, 1.3, 1.1), m=m_chitin, name="Halsschild", segments=28, ring_count=14); cr.part(shield, "rumpf", 2)
    horn = K.horn((0, -4.2, 3.0), (0, -6.4, 5.4), .65, m_hell, segs=7, bend=(0, -.8, -.4), name="Horn"); cr.part(horn, "kopf", 1)
    for sd in (-1, 1):
        cr.part(K.horn((sd * .6, -4.6, 2.2), (sd * .2, -5.7, 1.7), .22, m_chitin, segs=3, bend=(sd * .3, 0, 0), name="Kieferzange"), "kopf", 1)
        e = K.prim("sphere", loc=(sd * .85, -3.9, 2.85), scale=(.3, .25, .25), m=m_auge, name="Auge"); cr.part(e, "kopf", 0)
        cr.part(K.horn((sd * .5, -3.8, 3.3), (sd * 1.3, -5.0, 4.4), .06, m_chitin, segs=4, bend=(sd * .3, 0, .4), name="Fuehler"), "kopf", 0)
    for k in range(18):  # Eiskristalle auf den Deckflügeln
        sd = -1 if k % 2 else 1; y = rnd.uniform(-1.5, 3.8); p = Vector((sd * rnd.uniform(.5, 2.1), y, 4.4 - abs(y - 1.1) * .25))
        cr.part(K.horn(p, p + Vector((rnd.uniform(-.2, .2), rnd.uniform(-.2, .2), rnd.uniform(.5, 1.1))), rnd.uniform(.15, .3), m_hell, segs=1, name="Eiskristall"), "rumpf", 1)
    for n in legs: cr.part(K.horn(cr.p(n, 1), cr.p(n, 1) + Vector((0, 0, .5)), .14, m_eis, segs=1, name="Beindorn"), n, 1)
    arm, body = cr.finish()
    return arm, body, Vector((0, -1.0, 2.8)), 6.2
