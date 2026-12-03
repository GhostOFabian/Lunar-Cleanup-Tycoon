# Geysirwal (Enceladus): taucht aus dem Eisozean auf, aus den Atemlöchern schießen Fontänen aus Eiskristallen.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("enceladus"); rnd = random.Random(8)
    m_haut = K.mat("4a6c8c", gloss=.7); m_bauch = K.mat("c8dcea", gloss=.6); m_eis = K.mat("eef8ff", emit=1.0, gloss=1.0); m_auge = K.mat("9fe8ff", emit=5, gloss=.9); m_dunkel = K.mat("1c2c3c", gloss=.5)
    cr.chain("rumpf", [(0, 5.0, .6), (0, 3.2, 2.0), (0, 1.0, 3.3), (0, -1.4, 3.8), (0, -3.6, 3.5), (0, -5.0, 2.8)], [.7, 1.6, 2.4, 2.7, 2.4, 1.6], kind="spine", amp=1.3)
    cr.chain("schwanz", [(0, 6.4, .5), (0, 7.4, .9)], [.45, .3], parent="rumpf", at=0, kind="tail", axis=0, amp=1.6)
    cr.chain("kiefer", [(0, -3.8, 2.4), (0, -5.4, 2.2)], [1.7, .9], parent="rumpf", at=-2, kind="jaw", axis=0)
    for sd in (-1, 1):
        s = "l" if sd < 0 else "r"
        cr.chain("flosse_" + s, [(sd * 2.6, -1.2, 2.6), (sd * 4.2, -.6, 1.6), (sd * 5.2, .2, .9)], [.7, .45, .2], parent="rumpf", at=3, kind="wing", axis=2, sign=sd, amp=.8)
    cr.body(m_haut, m_bauch, belly_dot=-.35, disp=((.06, .6, "CLOUDS"),), tris=13000)
    for sd in (-1, 1):  # Schwanzflosse
        fl = K.prim("sphere", loc=(sd * 1.2, 7.6, .95), scale=(1.4, .6, .12), rot=(0, 0, sd * -.4), m=m_haut, name="Fluke"); cr.part(fl, "schwanz", 1)
        e = K.prim("sphere", loc=(sd * 1.7, -3.9, 3.6), scale=(.3, .25, .25), m=m_auge, name="Auge"); cr.part(e, "rumpf", 4)
    for k in range(9):  # Kehlfurchen
        x = (k - 4) * .38; g = K.prim("cube", loc=(x, -3.3, 1.55), scale=(.06, 1.6, .05), m=m_dunkel, name="Furche"); cr.part(g, "kiefer", 0)
    for k, x in enumerate((-.6, .6)):  # Atemlöcher mit Eisfontänen
        hole = K.prim("cyl", loc=(x, -1.2, 6.45), m=m_dunkel, name="Atemloch", radius=.32, depth=.25, vertices=16); cr.part(hole, "rumpf", 2)
        for j in range(16):  # Gischt: nach oben auffächernde Eiskristall-Kugeln
            h = .4 + j * .3; sp = .08 + j * .06; p = Vector((x + rnd.uniform(-1, 1) * sp + x * j * .05, -1.2 + rnd.uniform(-1, 1) * sp, 6.5 + h))
            b = K.prim("ico", loc=p, scale=[.28 - j * .012] * 3, m=m_eis, name="Gischt", subdivisions=1); cr.part(b, "rumpf", 2)
    for k in range(14):  # Seepocken aus Eis
        a = rnd.uniform(-1, 1); y = rnd.uniform(-3, 3); p = Vector((math.sin(a) * 2.4, y, 3.4 + math.cos(a) * 2.0 - abs(y) * .15))
        b = K.prim("cyl", loc=p, m=m_eis, name="Pocke", radius=rnd.uniform(.15, .3), depth=.25, vertices=10); cr.part(b, "rumpf", 2 if y < 0 else 1)
    for k in range(12):
        a = k / 12 * C.TAU; d = rnd.uniform(5.5, 7.5)
        sc = K.prim("cube", loc=(math.cos(a) * d, math.sin(a) * d, .05), scale=(rnd.uniform(.6, 1.2), rnd.uniform(.5, 1.0), .2), rot=(0, 0, rnd.uniform(0, 3)), m=m_eis, name="Scholle"); K.bevel(sc, .06); K.apply_all(sc); cr.part(sc, "Wurzel")
    arm, body = cr.finish()
    return arm, body, Vector((0, 0, 3.6)), 7.4
