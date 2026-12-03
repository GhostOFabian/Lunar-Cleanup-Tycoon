# Rostgolem (Mars): Riese aus verrosteten Rovern und Fels, der Kern in der Brust glüht wie ein Hochofen.
import math
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("rostgolem")
    m_rost = K.mat("8c4d2e", gloss=.25); m_dunkel = K.mat("4a2c1e", gloss=.15); m_metall = K.mat("6b7078", gloss=.7); m_glut = K.mat("ff7a1a", emit=6, gloss=.5)
    m_auge = K.mat("ff5a4a", emit=6, gloss=.6); m_fels = K.mat("7a5442", gloss=.05); m_gummi = K.mat("1e1c1c", gloss=.2)
    cr.chain("rumpf", [(0, 0, 3.3), (0, .15, 4.6), (0, .25, 6.0), (0, .1, 7.1)], [1.35, 1.7, 2.05, 1.2], kind="spine", amp=1.5)
    cr.chain("kopf", [(0, -.25, 7.8), (0, -.55, 8.3)], [.85, .62], parent="rumpf", at=-1, kind="head")
    for sd, ph in ((-1, 0), (1, .5)):
        n = "bein_l" if sd < 0 else "bein_r"
        cr.chain(n, [(sd * 1.25, 0, 2.9), (sd * 1.45, -.35, 1.6), (sd * 1.5, 0, .55), (sd * 1.5, -.65, .3)], [1.05, .9, .75, .8], parent="rumpf", at=0, kind="leg", phase=ph)
        a = "arm_l" if sd < 0 else "arm_r"
        cr.chain(a, [(sd * 2.4, .2, 6.3), (sd * 3.1, .15, 4.7), (sd * 3.3, -.25, 3.2), (sd * 3.35, -.5, 2.45)], [1.15, .92, .82, 1.1], parent="rumpf", at=2, kind="arm", phase=ph + .5)
    cr.body(m_rost, m_dunkel, belly_dot=-.55, disp=((.22, .35, "CLOUDS"), (.15, .7, "VORONOI")), tris=15000)
    # Brustkern mit Ofengitter und Glutrissen
    core = K.prim("sphere", loc=(0, -1.75, 5.7), scale=(.75, .45, .75), m=m_glut, name="Kern", segments=24, ring_count=12); cr.part(core, "rumpf", 1)
    for k in range(5):
        z = 5.15 + k * .26; bar = K.prim("cube", loc=(0, -2.12, z), scale=(.85, .07, .05), m=m_metall, name="Gitter"); K.bevel(bar, .02); K.apply_all(bar); cr.part(bar, "rumpf", 1)
    ring = K.prim("torus", loc=(0, -1.95, 5.7), rot=(math.pi / 2, 0, 0), m=m_metall, name="Ofenring", major_radius=.95, minor_radius=.14); cr.part(ring, "rumpf", 1)
    import random; rnd = random.Random(5)
    for k in range(9):  # Glutrisse auf Brust und Bauch
        a = rnd.uniform(-1.1, 1.1); z = rnd.uniform(3.8, 6.8); p = Vector((math.sin(a) * 1.75, -math.cos(a) * 1.75 + .2, z))
        c = K.prim("cube", loc=p, scale=(.05, .05, rnd.uniform(.3, .7)), rot=(0, rnd.uniform(-.6, .6), a), m=m_glut, name="Riss"); cr.part(c, "rumpf", 1 if z > 5 else 0)
    # Rover-Schrott: Schulterpanzer mit Rädern, Antenne, Rückenplatten
    for sd, a in ((-1, "arm_l"), (1, "arm_r")):
        sh = K.prim("cube", loc=(sd * 2.5, .25, 7.05), scale=(1.0, .95, .35), rot=(0, sd * -.35, 0), m=m_metall, name="Schulter"); K.bevel(sh, .1, 2); K.apply_all(sh); cr.part(sh, a, 0)
        for dy in (-.55, .55):
            w = K.prim("cyl", loc=(sd * 3.25, .25 + dy, 6.55), rot=(0, math.pi / 2, 0), m=m_gummi, name="Rad", radius=.42, depth=.3, vertices=20); cr.part(w, a, 0)
        fist_spikes = [K.horn(cr.p(a, 3) + Vector((sd * .3 + dx, -.7, dz)), cr.p(a, 3) + Vector((sd * .4 + dx * 1.3, -1.3, dz * 1.3)), .17, m_metall, segs=2, name="Knoechel") for dx, dz in ((-.35, .25), (0, .35), (.35, .25))]
        for f in fist_spikes: cr.part(f, a, 2)
    ant = K.horn((.35, .1, 8.6), (.6, .5, 10.0), .06, m_metall, segs=3, name="Antenne"); cr.part(ant, "kopf", 1)
    tip = K.prim("sphere", loc=(.6, .5, 10.05), scale=(.12, .12, .12), m=m_auge, name="Funk"); cr.part(tip, "kopf", 1)
    for sd in (-1, 1):
        e = K.prim("sphere", loc=(sd * .33, -1.0, 8.35), scale=(.17, .1, .11), m=m_auge, name="Auge"); cr.part(e, "kopf", 1)
    brow = K.prim("cube", loc=(0, -.95, 8.62), scale=(.7, .25, .12), rot=(.3, 0, 0), m=m_dunkel, name="Stirn"); K.bevel(brow, .05); K.apply_all(brow); cr.part(brow, "kopf", 1)
    for k in range(7):  # Felsbrocken auf Rücken und Schultern
        p = Vector((rnd.uniform(-1.6, 1.6), rnd.uniform(1.3, 2.0), rnd.uniform(4.5, 7.0)))
        rk = K.prim("ico", loc=p, scale=[rnd.uniform(.4, .75)] * 3, m=m_fels, name="Fels", subdivisions=2); K.displace(rk, .15, .3, kind="CLOUDS"); K.apply_all(rk); cr.part(rk, "rumpf", 1 if p.z > 5.3 else 0)
    for i in (1, 2):
        C.plate(cr, "rumpf", i, m_metall, w=1.1, l=.7, t=.16, up=Vector((0, 1, .4)), lift=.9)
    arm, body = cr.finish()
    return arm, body, Vector((0, 0, 4.6)), 5.4
