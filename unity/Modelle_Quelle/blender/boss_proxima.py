# Flammenechse (Proxima): sonnt sich im roten Licht, Rückenstacheln speichern Hitze und glühen, langer Schwanz mit Keule.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("proxima"); rnd = random.Random(15)
    m_haut = K.mat("4a2e24", gloss=.45); m_bauch = K.mat("c8a080", gloss=.3); m_stachel = K.mat("ffd27a", emit=4, gloss=.6); m_glut = K.mat("ff7a1a", emit=5, gloss=.5)
    m_auge = K.mat("ffd27a", emit=6, gloss=.9); m_kralle = K.mat("e8dcc8", gloss=.6); m_schuppe = K.mat("35211a", gloss=.5)
    cr.chain("rumpf", [(0, 2.6, 2.4), (0, .9, 2.9), (0, -.9, 3.0), (0, -2.4, 2.9)], [1.3, 1.75, 1.7, 1.25], kind="spine", amp=1.2)
    cr.chain("hals", [(0, -3.6, 3.3)], [.95], parent="rumpf", at=-1, kind="neck")
    cr.chain("kopf", [(0, -4.6, 3.4), (0, -5.8, 3.1)], [1.05, .62], parent="hals", at=-1, kind="head")
    cr.chain("kiefer", [(0, -4.6, 2.75), (0, -5.7, 2.6)], [.6, .35], parent="hals", at=-1, kind="jaw")
    cr.chain("schwanz", [(0, 4.2, 2.2), (.6, 5.8, 1.8), (1.4, 7.2, 1.3), (2.4, 8.2, .9), (3.4, 8.8, .8)], [1.0, .8, .6, .45, .55], parent="rumpf", at=0, kind="tail", axis=2, amp=1.4)
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        cr.chain("vorne_" + s, [(sd * 1.7, -1.9, 2.6), (sd * 3.0, -2.3, 1.9), (sd * 3.3, -2.8, .3)], [.75, .6, .5], parent="rumpf", at=-1, kind="leg", phase=0 if sd < 0 else .5, axis=0)
        cr.chain("hinten_" + s, [(sd * 1.7, 2.3, 2.3), (sd * 3.1, 2.6, 1.6), (sd * 3.3, 2.0, .3)], [.85, .7, .55], parent="rumpf", at=0, kind="leg", phase=.5 if sd < 0 else 0, axis=0)
    cr.body(m_haut, m_bauch, belly_dot=-.45, disp=((.1, .3, "VORONOI"), (.06, .6, "CLOUDS")), tris=14000)
    C.spikes_along(cr, "rumpf", m_stachel, h0=.8, h1=1.8, r=.32, tilt=.4)
    for i in range(5):
        p = cr.p("schwanz", i); rad = cr.g.r[cr.ch["schwanz"]["ids"][i]]
        cr.part(K.horn(p + Vector((0, 0, rad * .8)), p + Vector((0, .3, rad * .8 + 1.0 - i * .15)), .25, m_stachel, segs=2, name="Schwanzstachel"), "schwanz", i)
    club = K.prim("sphere", loc=cr.p("schwanz", 4), scale=(.85, .85, .7), m=m_schuppe, name="Keule"); cr.part(club, "schwanz", 4)
    for k in range(6):
        a = k / 6 * C.TAU; d = Vector((math.cos(a), math.sin(a), .3)); cr.part(K.horn(cr.p("schwanz", 4) + d * .7, cr.p("schwanz", 4) + d * 1.3, .2, m_glut, segs=1, name="Keulendorn"), "schwanz", 4)
    for sd in (-1, 1):
        e = K.prim("sphere", loc=(sd * .62, -5.0, 3.75), scale=(.22, .2, .16), m=m_auge, name="Auge"); cr.part(e, "kopf", 0)
        cr.part(K.horn((sd * .55, -4.4, 4.2), (sd * 1.0, -3.6, 5.0), .22, m_kralle, segs=3, name="Kopfhorn"), "kopf", 0)
        for leg in ("vorne_", "hinten_"):
            n = leg + ("l" if sd < 0 else "r")
            for j in range(3):
                p = cr.p(n, 2) + Vector((sd * (j - 1) * .25, -.4, -.15)); cr.part(K.horn(p, p + Vector((sd * (j - 1) * .15, -.55, -.15)), .1, m_kralle, segs=2, name="Kralle"), n, 2)
        for k in range(5):
            f = k / 4; p = Vector((sd * (.42 - .2 * f), -4.5 - 1.1 * f, 2.85)); cr.part(K.horn(p, p + Vector((0, 0, .28)), .06, m_kralle, segs=1, name="Zahn"), "kiefer", 0)
    for k in range(9):  # Glutrisse an den Flanken
        y = rnd.uniform(-2.2, 2.4); sd = -1 if k % 2 else 1; p = Vector((sd * 1.7, y, 2.6 + rnd.uniform(-.4, .4)))
        cr.part(K.prim("cube", loc=p, scale=(.04, rnd.uniform(.3, .6), .04), rot=(rnd.uniform(-.5, .5), 0, 0), m=m_glut, name="Glutriss"), "rumpf", 0 if y > 1.5 else 1 if y > -.8 else 2)
    arm, body = cr.finish()
    return arm, body, Vector((0, .5, 2.6)), 6.8
