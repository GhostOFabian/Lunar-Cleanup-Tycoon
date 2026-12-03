# Lavawurm (Io): Riesenwurm bricht aus einem Lavasee. Zwischen den Panzerringen glüht flüssiges Gestein, Rundmaul mit Zahnreihen.
import math, random
from mathutils import Vector
import lc_kit as K, lc_creature as C

def build(out):
    cr = C.Creature("io"); rnd = random.Random(9)
    m_panzer = K.mat("2a2422", gloss=.35); m_glut = K.mat("ff5a10", emit=6, gloss=.4); m_zahn = K.mat("e8dcc8", gloss=.6); m_lava = K.mat("ff7a1a", emit=4, gloss=.3); m_kruste = K.mat("1e1a18", gloss=.1)
    pts = [(0, .6 * math.sin(i * .5), .2 + i * 1.0 - .06 * i * i) for i in range(10)]
    pts = [(0.3 * math.sin(i * .7), 2.0 - .5 * i * (i / 9) ** 1.4 * 1.8, .3 + 1.05 * i) for i in range(10)]
    cr.chain("rumpf", pts, [1.55, 1.6, 1.62, 1.6, 1.55, 1.5, 1.45, 1.4, 1.45, 1.55], kind="spine", amp=2.5)
    cr.body(m_glut, None, disp=((.05, .4, "CLOUDS"),), tris=10000, subdiv=2)
    for i in range(1, 10):  # Panzerringe
        p = cr.p("rumpf", i); a = cr.p("rumpf", i - 1); t = (p - a).normalized(); r = cr.g.r[cr.ch["rumpf"]["ids"][i]]
        ring = K.prim("torus", loc=p - t * .25, m=m_panzer, name="Ring", major_radius=r * .98, minor_radius=.34, major_segments=28, minor_segments=10)
        ring.rotation_euler = t.to_track_quat("Z", "Y").to_euler(); K.displace(ring, .08, .3, kind="CLOUDS"); K.apply_all(ring); cr.part(ring, "rumpf", i - 1)
        for k in range(3 if i % 2 else 0):
            ang = k / 3 * C.TAU + i; d = Vector((math.cos(ang), math.sin(ang), 0)); d = (d - t * d.dot(t)).normalized()
            cr.part(K.horn(p + d * r * 1.15, p + d * (r + .9) - t * .3, .22, m_kruste, segs=2, name="Dorn"), "rumpf", i - 1)
    top = cr.p("rumpf", 9); t = (top - cr.p("rumpf", 8)).normalized()
    mouth = K.prim("cyl", loc=top + t * .55, m=m_kruste, name="Maul", radius=1.35, depth=.3, vertices=32); mouth.rotation_euler = t.to_track_quat("Z", "Y").to_euler(); cr.part(mouth, "rumpf", 8)
    for ring_r, n in ((1.15, 16), (.75, 11)):  # Zahnreihen nach innen
        for k in range(n):
            a = k / n * C.TAU; side = Vector((math.cos(a), math.sin(a), 0)); side = (side - t * side.dot(t)).normalized(); base = top + t * .75 + side * ring_r
            cr.part(K.horn(base, base - side * .55 + t * .2, .13, m_zahn, segs=2, name="Zahn"), "rumpf", 8)
    pool = K.prim("cyl", loc=(0, 2.0, .02), scale=(1, 1, 1), m=m_lava, name="Lavasee", radius=3.6, depth=.06, vertices=40); cr.part(pool, "Wurzel")
    for k in range(16):
        a = k / 16 * C.TAU + rnd.uniform(-.15, .15); rr = 3.7 + rnd.uniform(-.2, .4)
        rk = K.prim("ico", loc=(math.cos(a) * rr, 2.0 + math.sin(a) * rr, .1), scale=[rnd.uniform(.35, .7)] * 3, m=m_kruste, name="Kruste", subdivisions=2); rk.scale = (1, 1, .6)
        K.displace(rk, .12, .3, kind="CLOUDS"); K.apply_all(rk); cr.part(rk, "Wurzel")
    arm, body = cr.finish()
    return arm, body, Vector((0, 0, 4.8)), 6.6
