# Stickstoffspinne (Triton): stelzt auf acht langen Beinen, Hinterleib mit gefrorenem Reif, glühende Augenreihe.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("triton"); rnd = random.Random(12)
    m_chitin = K.mat("3a2e3e", gloss=.75); m_reif = K.mat("e6eef6", emit=.3, gloss=.6); m_bein = K.mat("2a212d", gloss=.7); m_auge = K.mat("ff5a4a", emit=7, gloss=.9); m_streif = K.mat("a6a3a8", gloss=.5)
    cr.chain("rumpf", [(0, 3.4, 6.2), (0, 1.6, 5.6), (0, 0, 5.4), (0, -1.3, 5.3)], [1.9, 2.3, 1.2, 1.1], kind="spine", amp=.5)
    cr.chain("kopf", [(0, -2.2, 5.1), (0, -2.8, 4.8)], [.9, .6], parent="rumpf", at=-1, kind="head")
    for k in range(4):
        for sd in (-1, 1):
            n = "bein_%s%d" % ("l" if sd < 0 else "r", k); ph = (k % 2) * .5 + (.5 if sd > 0 else 0); y = -1.0 + k * .55; spread = (k - 1.5) * 1.6
            cr.chain(n, [(sd * 1.2, y, 5.3), (sd * 3.2, y + spread * .4, 7.6), (sd * 5.6, y + spread, 6.0), (sd * 7.0, y + spread * 1.3, .1)], [.32, .26, .2, .08], parent="rumpf", at=2, kind="leg", phase=ph, axis=2, sign=sd, amp=.6)
    cr.chain("kiefer_l", [(-.35, -3.2, 4.3), (-.25, -3.6, 3.7)], [.18, .08], parent="kopf", at=-1, kind="claw", axis=2, sign=-1)
    cr.chain("kiefer_r", [(.35, -3.2, 4.3), (.25, -3.6, 3.7)], [.18, .08], parent="kopf", at=-1, kind="claw", axis=2, sign=1)
    cr.body(m_chitin, None, disp=((.05, .4, "CLOUDS"),), tris=12000)
    frost = K.prim("sphere", loc=(0, 3.4, 6.5), scale=(2.05, 2.5, 1.9), m=m_reif, name="Reif", segments=32, ring_count=16)
    K.displace(frost, .3, .25, kind="CLOUDS"); K.apply_all(frost); cr.part(frost, "rumpf", 0)
    for k in range(5):  # Streifenmuster auf dem Reif
        st = K.prim("torus", loc=(0, 2.4 + k * .55, 6.5), rot=(math.pi / 2, 0, 0), m=m_streif, name="Streifen", major_radius=1.9 - abs(k - 2) * .25, minor_radius=.08); cr.part(st, "rumpf", 0)
    for j, (x, z, r) in enumerate(((-.3, 5.4, .16), (.3, 5.4, .16), (-.55, 5.25, .11), (.55, 5.25, .11), (-.15, 5.65, .09), (.15, 5.65, .09))):
        e = K.prim("sphere", loc=(x, -2.75, z), scale=(r, r, r), m=m_auge, name="Auge"); cr.part(e, "kopf", 0)
    for k in range(14):
        a = rnd.uniform(0, C.TAU); d = rnd.uniform(3, 7)
        cr.part(K.horn((math.cos(a) * d, math.sin(a) * d, 0), (math.cos(a) * d, math.sin(a) * d, rnd.uniform(.4, 1.2)), rnd.uniform(.15, .3), m_reif, segs=1, name="Eisnadel"), "Wurzel")
    arm, body = cr.finish(falloff=3.5)
    return arm, body, Vector((0, 0, 4.2)), 7.2
