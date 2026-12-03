# Schwefelkröte (Venus): hockt im giftigen Dunst, Schwefelkristalle auf dem Rücken, leuchtender Kehlsack.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("venus"); rnd = random.Random(2)
    m_haut = K.mat("6b7a2e", gloss=.55); m_bauch = K.mat("c9c27a", gloss=.4); m_warze = K.mat("4d5821", gloss=.3); m_kristall = K.mat("e8d040", emit=1.5, gloss=.9)
    m_sack = K.mat("ffb347", emit=3, gloss=.8); m_auge = K.mat("ff5a1a", emit=5, gloss=.9); m_pupille = K.mat("101008", gloss=.9)
    cr.chain("rumpf", [(0, 2.2, 2.2), (0, .6, 3.3), (0, -1.0, 3.5)], [2.2, 3.0, 2.5], kind="spine", amp=.8)
    cr.chain("kopf", [(0, -2.6, 3.4), (0, -3.6, 3.0)], [2.1, 1.5], parent="rumpf", at=-1, kind="head")
    cr.chain("kiefer", [(0, -2.7, 2.3), (0, -4.0, 2.25)], [1.6, 1.0], parent="rumpf", at=-1, kind="jaw", axis=0, sign=1)
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        cr.chain("hinten_" + s, [(sd * 2.8, 2.2, 2.0), (sd * 4.0, 1.0, 2.6), (sd * 3.7, 2.8, .7), (sd * 3.9, .8, .25)], [1.3, 1.0, .7, .55], parent="rumpf", at=0, kind="leg", phase=0, axis=0, amp=.6)
        cr.chain("vorne_" + s, [(sd * 2.2, -1.5, 2.6), (sd * 3.0, -2.4, 1.5), (sd * 3.2, -3.1, .3)], [.8, .6, .55], parent="rumpf", at=-1, kind="leg", phase=.5, amp=.6)
    cr.body(m_haut, m_bauch, belly_dot=-.4, disp=((.18, .5, "CLOUDS"),), tris=14000)
    sack = K.prim("sphere", loc=(0, -3.0, 1.85), scale=(1.4, 1.2, .95), m=m_sack, name="Kehlsack", segments=24, ring_count=12); cr.part(sack, "kiefer", 0)
    for sd in (-1, 1):
        bump = K.prim("sphere", loc=(sd * 1.25, -2.9, 4.6), scale=(.75, .7, .6), m=m_haut, name="Augenhoecker", segments=20, ring_count=10); cr.part(bump, "kopf", 0)
        e = K.prim("sphere", loc=(sd * 1.35, -3.3, 4.85), scale=(.42, .38, .38), m=m_auge, name="Auge"); cr.part(e, "kopf", 0)
        pu = K.prim("cube", loc=(sd * 1.38, -3.66, 4.88), scale=(.24, .03, .07), m=m_pupille, name="Pupille"); cr.part(pu, "kopf", 0)
        for k in range(4):  # Zehen
            n = "vorne_" + ("l" if sd < 0 else "r"); p = cr.p(n, 2) + Vector((sd * (k - 1.5) * .3, -.5, -.1))
            cr.part(K.horn(p, p + Vector((sd * (k - 1.5) * .2, -.6, -.15)), .18, m_bauch, segs=2, name="Zeh"), n, 2)
    for k in range(26):  # Warzen und Schwefelkristalle auf dem Rücken
        a = rnd.uniform(-1.2, 1.2); y = rnd.uniform(-1.5, 2.6); rr = 2.6 - abs(y - .6) * .25
        p = Vector((math.sin(a) * rr, y, 3.2 + math.cos(a) * rr * .85))
        if k % 3 == 0:
            cl = [K.horn(p, p + Vector((rnd.uniform(-.4, .4), rnd.uniform(-.3, .3), rnd.uniform(.8, 1.8))), rnd.uniform(.2, .35), m_kristall, segs=1, name="Kristall") for _ in range(3)]
            for c in cl: cr.part(c, "rumpf", 0 if y > 1 else 1)
        else:
            w = K.prim("sphere", loc=p, scale=[rnd.uniform(.25, .45)] * 3, m=m_warze, name="Warze", segments=12, ring_count=6); cr.part(w, "rumpf", 0 if y > 1 else 1)
    arm, body = cr.finish()
    return arm, body, Vector((0, 0, 2.8)), 5.8
