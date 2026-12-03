# Methanschleimer (Titan): schwappender Schleimberg aus flüssigem Methan, Augen auf Stielen, Blasen an der Oberfläche.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("titan"); rnd = random.Random(4)
    m_schleim = K.mat("c27a28", emit=.3, gloss=.95); m_tief = K.mat("7a4512", gloss=.9); m_auge = K.mat("fff0a0", emit=6, gloss=.9); m_pupille = K.mat("1a1208", gloss=.9)
    m_blase = K.mat("ffd27a", emit=1.2, gloss=1.0); m_stiel = K.mat("a8641f", gloss=.9)
    cr.chain("rumpf", [(0, 0, 1.3), (0, .1, 3.0), (0, .2, 4.6), (0, .3, 5.6)], [3.0, 2.8, 2.1, 1.2], kind="spine", amp=2.0)
    for k, (x, y) in enumerate(((-1.6, 1.8), (1.9, 1.2), (-2.4, -1.4), (2.3, -1.9), (0, 2.6))):  # Schleimlappen am Boden
        cr.chain("lappen_%d" % k, [(x * 1.2, y * 1.2, .7), (x * 1.6, y * 1.6, .45)], [1.6, 1.0], parent="rumpf", at=0, kind="tentacle", phase=k / 5, amp=.6)
    stalks = []
    for k, (x, y, h) in enumerate(((-1.0, -.9, 7.6), (.9, -1.1, 7.9), (0, -1.6, 7.0), (-1.7, -.2, 6.6), (1.6, -.3, 6.9))):
        n = "stiel_%d" % k; cr.chain(n, [(x * .5, y * .5 + .2, 5.6), (x * .8, y * .9, (5.6 + h) / 2), (x, y, h)], [.28, .2, .16], parent="rumpf", at=-1, kind="stalk", phase=k * .23, amp=1.4); stalks.append(n)
    cr.body(m_schleim, m_tief, belly_dot=-.6, disp=((.25, .9, "CLOUDS"),), tris=14000)
    for n in stalks:
        p = cr.p(n, 2); e = K.prim("sphere", loc=p + Vector((0, -.1, .3)), scale=(.45, .45, .45), m=m_auge, name="Auge", segments=20, ring_count=10); cr.part(e, n, 2)
        pu = K.prim("sphere", loc=p + Vector((0, -.5, .32)), scale=(.2, .1, .2), m=m_pupille, name="Pupille"); cr.part(pu, n, 2)
    for k in range(22):  # Blasen in und auf dem Schleim
        a = rnd.uniform(0, C.TAU); z = rnd.uniform(.6, 5.2); rr = (3.1 - z * .35) * rnd.uniform(.85, 1.0)
        b = K.prim("sphere", loc=(math.cos(a) * rr, math.sin(a) * rr + .1, z), scale=[rnd.uniform(.18, .5)] * 3, m=m_blase, name="Blase", segments=12, ring_count=6)
        cr.part(b, "rumpf", 0 if z < 2.2 else 1 if z < 3.8 else 2)
    for k in range(12):  # Pfützen
        a = rnd.uniform(0, C.TAU); d = rnd.uniform(3.6, 5.5)
        pf = K.prim("cyl", loc=(math.cos(a) * d, math.sin(a) * d, .03), scale=(rnd.uniform(.5, 1.2), rnd.uniform(.4, 1.0), 1), m=m_schleim, name="Pfuetze", radius=1, depth=.08, vertices=16); cr.part(pf, "Wurzel")
    arm, body = cr.finish(falloff=2.5)
    return arm, body, Vector((0, 0, 3.4)), 6.4
