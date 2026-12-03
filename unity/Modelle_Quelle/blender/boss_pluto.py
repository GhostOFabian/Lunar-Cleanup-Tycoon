# Frostmammut (Pluto): uraltes Eis-Mammut, Fell zu Eisnadeln gefroren, Stoßzähne aus Stickstoffeis, langer Rüssel.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("pluto"); rnd = random.Random(13)
    m_fell = K.mat("7a6a5c", gloss=.15); m_bauch = K.mat("5a4c40", gloss=.1); m_zahn = K.mat("d8e8f4", emit=.6, gloss=.95); m_nadel = K.mat("cfe0ec", emit=.3, gloss=.8)
    m_auge = K.mat("9fe8ff", emit=5, gloss=.9); m_huf = K.mat("2e2620", gloss=.3)
    cr.chain("rumpf", [(0, 2.6, 4.2), (0, .6, 5.0), (0, -1.3, 5.6)], [2.2, 2.8, 2.5], kind="spine", amp=.6)
    cr.chain("kopf", [(0, -2.7, 6.1), (0, -3.5, 5.6)], [1.7, 1.3], parent="rumpf", at=-1, kind="head")
    cr.chain("ruessel", [(0, -4.3, 4.9), (0, -4.6, 3.7), (0, -4.5, 2.5), (0, -4.0, 1.6)], [.75, .6, .48, .4], parent="kopf", at=-1, kind="tail", axis=0, amp=1.4)
    cr.chain("schwanz", [(0, 4.6, 4.0), (0, 5.2, 3.0)], [.35, .2], parent="rumpf", at=0, kind="tail", axis=2)
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        cr.chain("vorne_" + s, [(sd * 1.6, -1.3, 3.6), (sd * 1.7, -1.4, 1.8), (sd * 1.7, -1.3, .35)], [1.05, .9, .9], parent="rumpf", at=-1, kind="leg", phase=0 if sd < 0 else .5)
        cr.chain("hinten_" + s, [(sd * 1.6, 2.6, 3.0), (sd * 1.7, 2.8, 1.6), (sd * 1.7, 2.6, .35)], [1.1, .9, .9], parent="rumpf", at=0, kind="leg", phase=.5 if sd < 0 else 0)
    cr.body(m_fell, m_bauch, belly_dot=-.5, disp=((.3, .25, "CLOUDS"), (.12, .6, "VORONOI")), tris=15000)
    for sd in (-1, 1):
        tusk = K.horn((sd * .8, -3.9, 4.6), (sd * 1.4, -6.2, 4.2), .38, m_zahn, segs=8, bend=(sd * .9, 0, -1.2), name="Stosszahn"); cr.part(tusk, "kopf", 1)
        e = K.prim("sphere", loc=(sd * 1.05, -3.6, 6.4), scale=(.2, .16, .16), m=m_auge, name="Auge"); cr.part(e, "kopf", 1)
        ear = K.prim("sphere", loc=(sd * 1.6, -2.3, 6.6), scale=(.25, .9, 1.0), m=m_fell, name="Ohr"); cr.part(ear, "kopf", 0)
        for leg in ("vorne_", "hinten_"):
            h = K.prim("cyl", loc=cr.p(leg + ("l" if sd < 0 else "r"), 2) - Vector((0, 0, .25)), m=m_huf, name="Huf", radius=.95, depth=.35, vertices=16); cr.part(h, leg + ("l" if sd < 0 else "r"), 2)
    hump = K.prim("sphere", loc=(0, -.8, 7.0), scale=(1.9, 2.2, 1.4), m=m_fell, name="Hoecker"); K.displace(hump, .25, .25, kind="CLOUDS"); K.apply_all(hump); cr.part(hump, "rumpf", 1)
    for k in range(60):  # gefrorene Fellnadeln, an den Seiten nach unten
        a = rnd.uniform(-1.9, 1.9); y = rnd.uniform(-2.2, 3.0); rr = 2.6
        p = Vector((math.sin(a) * rr, y, 4.9 + math.cos(a) * rr * .9)); d = Vector((math.sin(a) * .6, .15, -1.0 + math.cos(a) * .4)).normalized()
        cr.part(K.horn(p, p + d * rnd.uniform(.5, 1.1), rnd.uniform(.08, .16), m_nadel, segs=1, name="Nadel"), "rumpf", 0 if y > 1.5 else 1)
    arm, body = cr.finish()
    return arm, body, Vector((0, -.8, 4.0)), 6.4
