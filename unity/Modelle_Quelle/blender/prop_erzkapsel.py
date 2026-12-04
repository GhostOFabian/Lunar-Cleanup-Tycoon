# Erzkapsel: fliegt von der Erzkanone zum Fangtrichter. Metallhülle mit leuchtenden Ringen, Leitflossen hinten, Bug nach −Y.
import math
from mathutils import Vector
import lc_kit as K

def build(out):
    m_stahl = K.mat("c9d2e0", gloss=.8); m_dunkel = K.mat("2b313c", gloss=.5); m_glut = K.mat("ffbf4d", emit=5, gloss=.6); m_akz = K.mat("ff8a2a", gloss=.5)
    parts = [K.prim("cyl", loc=(0, 0, 0), rot=(math.pi / 2, 0, 0), m=m_stahl, name="Huelle", radius=.42, depth=1.3, vertices=20)]
    parts.append(K.prim("sphere", loc=(0, -.65, 0), scale=(.42, .55, .42), m=m_stahl, name="Bug", segments=20, ring_count=10))
    parts.append(K.prim("sphere", loc=(0, .65, 0), scale=(.42, .3, .42), m=m_dunkel, name="Heck", segments=20, ring_count=10))
    for y in (-.3, .25): parts.append(K.prim("torus", loc=(0, y, 0), rot=(math.pi / 2, 0, 0), m=m_glut, name="Ring", major_radius=.43, minor_radius=.05, major_segments=24, minor_segments=8))
    for k in range(4):
        a = k * math.pi / 2; f = K.prim("cube", loc=(math.cos(a) * .5, .75, math.sin(a) * .5), scale=(.04, .25, .22), rot=(0, a, 0), m=m_akz, name="Flosse")
        f.rotation_euler = (0, -a, 0); K.apply_all(f); parts.append(f)
    parts.append(K.prim("cyl", loc=(0, .95, 0), rot=(math.pi / 2, 0, 0), m=m_glut, name="Duese", radius=.2, depth=.12, vertices=16))
    return [K.join(parts, "Kapsel")], Vector((0, 0, 0)), 1.1
