# Panzerkrabbe (Sedna): rot wie der Planet, zerkneift Bohrtürme mit ihren Scheren. Acht Laufbeine, zwei Riesenscheren, Stielaugen.
import math
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("sedna")
    m_panzer = K.mat("b8341f", gloss=.65); m_bauch = K.mat("c99a7e", gloss=.3); m_gelenk = K.mat("5a1a10", gloss=.4); m_spitze = K.mat("1c1414", gloss=.8)
    m_auge = K.mat("ffd27a", emit=5, gloss=.9); m_hell = K.mat("e8a48a", gloss=.5)
    cr.chain("rumpf", [(0, 1.5, 2.4), (0, .2, 2.75), (0, -1.2, 2.6)], [1.5, 2.1, 1.6], kind="spine", amp=.6)
    legs = []
    for k, y in enumerate((1.1, .35, -.4, -1.0)):
        for sd in (-1, 1):
            n = "bein_%s%d" % ("l" if sd < 0 else "r", k); ph = (k % 2) * .5 + (.25 if sd > 0 else 0)
            at = 0 if y > .8 else 1 if y > -.6 else 2
            cr.chain(n, [(sd * 2.1, y, 2.5), (sd * 3.5, y + .2 * (k - 1.5), 3.35), (sd * 4.6, y + .35 * (k - 1.5), 1.2), (sd * 4.95, y + .45 * (k - 1.5), .1)],
                     [.48, .42, .3, .14], parent="rumpf", at=at, kind="leg", phase=ph, axis=2, sign=sd, amp=.8)
            legs.append(n)
    for sd in (-1, 1):
        a = "arm_%s" % ("l" if sd < 0 else "r")
        cr.chain(a, [(sd * 1.7, -1.9, 2.6), (sd * 2.6, -3.1, 3.1), (sd * 2.55, -4.2, 3.0)], [.65, .62, 1.05], parent="rumpf", at=2, kind="arm", phase=.25 * sd, sign=1)
        cr.chain("zange_" + a[-1], [(sd * 2.75, -5.4, 3.05), (sd * 2.85, -6.2, 3.0)], [.55, .22], parent=a, at=-1, kind="claw", axis=2, sign=sd)
        cr.chain("stiel_" + a[-1], [(sd * .55, -1.9, 3.5), (sd * .7, -2.0, 4.4)], [.18, .14], parent="rumpf", at=2, kind="stalk", phase=.3 * sd)
    cr.body(m_gelenk, None, disp=((.05, .5, "CLOUDS"),), tris=12000)
    # Rückenpanzer: flache Kuppel mit Randzacken und Höckern
    shell = K.prim("sphere", loc=(0, .15, 3.05), scale=(2.9, 2.5, 1.15), m=m_panzer, name="Panzer", segments=40, ring_count=20)
    K.displace(shell, .1, .5, kind="CLOUDS"); K.apply_all(shell); cr.part(shell, "rumpf", 0)
    belly = K.prim("sphere", loc=(0, .15, 2.3), scale=(2.4, 2.1, .55), m=m_bauch, name="Bauch", segments=32, ring_count=12); cr.part(belly, "rumpf", 0)
    for k in range(14):
        a = k / 14 * C.TAU; p = Vector((math.cos(a) * 2.75, .15 + math.sin(a) * 2.35, 2.85)); d = Vector((math.cos(a), math.sin(a), .15))
        cr.part(K.horn(p, p + d * .7, .2, m_hell, segs=2, name="Randzacke"), "rumpf", 0)
    for p in ((-.9, .6, 4.1), (.9, .6, 4.1), (0, -.4, 4.2), (-.5, 1.4, 3.95), (.5, 1.4, 3.95)):
        cr.part(K.horn(p, Vector(p) + Vector((0, .2, .55)), .25, m_hell, segs=2, name="Hoecker"), "rumpf", 0)
    for sd in (-1, 1):
        s = "stiel_%s" % ("l" if sd < 0 else "r")
        e = K.prim("sphere", loc=cr.p(s, 1) + Vector((0, 0, .2)), scale=(.24, .24, .24), m=m_auge, name="Auge"); cr.part(e, s, 1)
        z = "zange_%s" % ("l" if sd < 0 else "r"); a = "arm_%s" % ("l" if sd < 0 else "r")
        claw = K.prim("sphere", loc=cr.p(a, 2) + Vector((0, -.3, 0)), scale=(1.0, 1.35, .8), m=m_panzer, name="Schere", segments=24, ring_count=12); cr.part(claw, a, 2)
        fixed = K.horn(cr.p(a, 2) + Vector((-sd * .35, -1.0, -.1)), cr.p(a, 2) + Vector((-sd * .1, -2.4, -.05)), .38, m_spitze, segs=4, bend=(sd * .3, 0, 0), name="Scherenfinger"); cr.part(fixed, a, 2)
        mov = K.horn(cr.p(z, 0) + Vector((sd * .15, .1, .1)), cr.p(z, 1) + Vector((-sd * .25, -.2, .05)), .32, m_spitze, segs=4, bend=(-sd * .25, 0, 0), name="Scherenklinge"); cr.part(mov, z, 1)
        for k in range(4):
            cr.part(K.horn(cr.p(a, 1) + Vector((sd * .2, -.2 * k, .5)), cr.p(a, 1) + Vector((sd * .3, -.2 * k - .2, 1.0)), .1, m_hell, segs=1, name="Armzacke"), a, 1)
    for n in legs:
        for i in (1, 2):
            cr.part(K.horn(cr.p(n, i), cr.p(n, i) + Vector((0, 0, .45)), .12, m_hell, segs=1, name="Beinzacke"), n, i)
    arm, body = cr.finish()
    return arm, body, Vector((0, -1.2, 2.6)), 6.0
