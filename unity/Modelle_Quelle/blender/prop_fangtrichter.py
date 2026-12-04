# Fangtrichter (Fabian 04.12.): steht am Basisrand und fängt die Erzkapseln aller Bohrtürme und Außenlager. Großer Trichter auf vier
# Beinen, leuchtender Fangring, sechs Klappen am Rand (je eigenes Objekt „Klappe_<n>“, Drehpunkt am Scharnier – Unity klappt sie auf),
# darunter Sammelbunker mit Pumpstation; die Leitung ins Rohstofflager läuft unterirdisch (Unity zieht sie nicht extra).
import math
from mathutils import Vector
import bpy
import lc_kit as K

def origin_to(ob, p):
    sc = bpy.context.scene; sc.cursor.location = p; K.activate(ob); bpy.ops.object.origin_set(type="ORIGIN_CURSOR"); sc.cursor.location = (0, 0, 0)

def build(out):
    m_beton = K.mat("5e636d", gloss=.1); m_stahl = K.mat("8a93a3", gloss=.7); m_dunkel = K.mat("2b313c", gloss=.4); m_akz = K.mat("ff8a2a", gloss=.5)
    m_ring = K.mat("6ff2d2", emit=5, gloss=.7); m_warn = K.mat("ffbf4d", gloss=.4); m_weiss = K.mat("d9dee6", gloss=.5); m_innen = K.mat("3a3f48", gloss=.3)
    H = 7.5; R = 4.2
    fix = [K.prim("cyl", loc=(0, 0, .3), m=m_beton, name="Fundament", vertices=8, radius=5.2, depth=.6), K.prim("cyl", loc=(0, 0, .62), m=m_warn, name="Rand", vertices=8, radius=5.22, depth=.06)]
    # Bunker und Pumpstation
    bk = K.prim("cyl", loc=(0, 0, 1.6), m=m_weiss, name="Bunker", vertices=24, radius=1.9, depth=2.0); fix.append(bk)
    fix.append(K.prim("cyl", loc=(0, 0, 2.65), m=m_akz, name="Bunkerdeckel", vertices=24, radius=1.95, depth=.1))
    ph = K.prim("cube", loc=(3.4, 0, 1.4), scale=(1.1, .9, .8), m=m_weiss, name="Pumpenhaus"); K.bevel(ph, .08); K.apply_all(ph); fix.append(ph)
    fix.append(K.prim("cube", loc=(3.4, 0, 2.23), scale=(1.15, .95, .05), m=m_akz, name="Pumpendach"))
    fix.append(K.prim("cyl", loc=(2.3, 0, 1.2), rot=(0, math.pi / 2, 0), m=m_stahl, name="Leitung", radius=.25, depth=1.0, vertices=12))
    fix.append(K.prim("cyl", loc=(4.6, 0, .55), m=m_dunkel, name="Schacht", radius=.45, depth=.2, vertices=16))
    # vier Beine mit Querstreben
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4; top = Vector((math.cos(a) * R * .8, math.sin(a) * R * .8, H - 1.6)); bot = Vector((math.cos(a) * 4.4, math.sin(a) * 4.4, .6))
        leg = K.horn(bot, top, .32, m_dunkel, segs=1, name="Bein"); fix.append(leg)
        mid = bot.lerp(top, .45); nxt = Vector((math.cos(a + math.pi / 2) * 4.4, math.sin(a + math.pi / 2) * 4.4, .6)).lerp(Vector((math.cos(a + math.pi / 2) * R * .8, math.sin(a + math.pi / 2) * R * .8, H - 1.6)), .45)
        fix.append(K.horn(mid, nxt, .1, m_stahl, segs=1, name="Strebe"))
    # Trichter: Kegelmantel innen dunkel, außen weiß, Fallrohr in den Bunker
    fix.append(K.prim("cone", loc=(0, 0, H - 1.0), m=m_weiss, name="Trichter", vertices=32, radius1=.8, radius2=R, depth=2.6))
    fix.append(K.prim("cone", loc=(0, 0, H - .9), m=m_innen, name="Trichterinnen", vertices=32, radius1=.7, radius2=R - .15, depth=2.5))
    fix.append(K.prim("cyl", loc=(0, 0, (H - 2.3 + 2.65) / 2), m=m_stahl, name="Fallrohr", radius=.7, depth=H - 2.3 - 2.65 + .2, vertices=16))
    fix.append(K.prim("torus", loc=(0, 0, H + .3), m=m_ring, name="Fangring", major_radius=R + .1, minor_radius=.16, major_segments=48, minor_segments=10))
    for k in range(12):
        a = k / 12 * 2 * math.pi; fix.append(K.prim("cube", loc=(math.cos(a) * (R + .1), math.sin(a) * (R + .1), H + .05), scale=(.12, .12, .35), rot=(0, 0, a), m=m_dunkel, name="Ringhalter"))
    for k in range(4):
        a = k * math.pi / 2; fix.append(K.prim("sphere", loc=(math.cos(a) * (R + .3), math.sin(a) * (R + .3), H + .7), scale=(.2, .2, .2), m=m_warn, name="Warnlampe"))
    root = K.join(fix, "Fangtrichter")
    flaps = []
    for k in range(6):  # Klappen: hängen außen am Rand, klappen beim Einschlag nach außen auf
        a = (k + .5) / 6 * 2 * math.pi; hinge = Vector((math.cos(a) * (R + .05), math.sin(a) * (R + .05), H + .1))
        f = K.prim("cube", loc=hinge + Vector((math.cos(a) * .9, math.sin(a) * .9, .05)), scale=(.9, 1.0, .06), rot=(0, 0, a), m=m_akz, name="Klappe_%d" % k)
        K.bevel(f, .04); K.apply_all(f); origin_to(f, hinge); f.parent = root; f.matrix_parent_inverse = root.matrix_world.inverted(); flaps.append(f)
    return [root] + flaps, Vector((0, 0, 4.2)), 6.5
