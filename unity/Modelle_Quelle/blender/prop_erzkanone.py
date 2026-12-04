# Erzkanone (Fabian 04.12.): steht an jedem Bohrturm/Außenlager und schießt Erzkapseln zur Basis.
# Aufbau: Sockel (fest) → „Drehkranz“ (dreht um die Hochachse, zielt auf den Fangtrichter) → „Lauf“ (Massebeschleuniger mit
# Leuchtspulen, Drehpunkt an den Schildzapfen, kippt für die Neigung und zuckt beim Schuss). Blender: Z oben, Lauf zeigt nach −Y.
import math
from mathutils import Vector
import bpy
import lc_kit as K

def origin_to(ob, p):
    sc = bpy.context.scene; old = sc.cursor.location.copy(); sc.cursor.location = p; K.activate(ob); bpy.ops.object.origin_set(type="ORIGIN_CURSOR"); sc.cursor.location = old

def build(out):
    m_beton = K.mat("5e636d", gloss=.1); m_stahl = K.mat("8a93a3", gloss=.7); m_dunkel = K.mat("2b313c", gloss=.4); m_akz = K.mat("ff8a2a", gloss=.5)
    m_spule = K.mat("6ff2d2", emit=5, gloss=.7); m_warn = K.mat("ffbf4d", gloss=.4); m_gummi = K.mat("1e1c1c", gloss=.2)
    # Sockel: achteckige Plattform mit Stützfüßen, Treppe, Kabelkanal
    base = [K.prim("cyl", loc=(0, 0, .35), m=m_beton, name="Sockel", vertices=8, radius=2.6, depth=.7)]
    base.append(K.prim("cyl", loc=(0, 0, .74), m=m_warn, name="Rand", vertices=8, radius=2.62, depth=.08))
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4; p = Vector((math.cos(a) * 2.5, math.sin(a) * 2.5, .25))
        f = K.prim("cube", loc=p, scale=(.45, .45, .25), rot=(0, 0, a), m=m_dunkel, name="Fuss"); K.bevel(f, .05); K.apply_all(f); base.append(f)
    base.append(K.prim("cube", loc=(2.2, 1.6, .9), scale=(.5, .45, .5), m=m_stahl, name="Schaltkasten"))
    base.append(K.prim("cube", loc=(2.2, 1.6, 1.42), scale=(.52, .47, .04), m=m_akz, name="Kastendeckel"))
    sockel = K.join(base, "Sockel")
    # Drehkranz: Ring, Gehäuse, zwei Lagerböcke
    tur = [K.prim("cyl", loc=(0, 0, .95), m=m_dunkel, name="Kranz", vertices=32, radius=1.7, depth=.35)]
    tur.append(K.prim("torus", loc=(0, 0, 1.12), m=m_stahl, name="Zahnkranz", major_radius=1.72, minor_radius=.08))
    h = K.prim("cube", loc=(0, .6, 1.75), scale=(1.15, 1.0, .8), m=m_stahl, name="Gehaeuse"); K.bevel(h, .12, 2); K.apply_all(h); tur.append(h)
    tur.append(K.prim("cube", loc=(0, .6, 2.58), scale=(1.18, 1.03, .06), m=m_akz, name="Dach"))
    for sx in (-1, 1):
        b = K.prim("cube", loc=(sx * 1.05, -.2, 2.35), scale=(.18, .55, .75), m=m_dunkel, name="Lagerbock"); K.bevel(b, .05); K.apply_all(b); tur.append(b)
    tur.append(K.prim("cyl", loc=(0, 1.55, 1.9), rot=(math.pi / 2, 0, 0), m=m_dunkel, name="Trichterrohr", radius=.35, depth=.6, vertices=16))
    hop = K.prim("cone", loc=(0, 1.95, 2.6), m=m_stahl, name="Ladetrichter", vertices=16, radius1=.35, radius2=.85, depth=1.0); tur.append(hop)
    kranz = K.join(tur, "Drehkranz"); origin_to(kranz, (0, 0, .95))
    # Lauf: zwei Schienen, Leuchtspulen, Mündung; Drehpunkt an den Schildzapfen (0, -.2, 2.6), Lauf nach −Y
    lauf = []
    piv = Vector((0, -.2, 2.6)); L = 5.2
    lauf.append(K.prim("cyl", loc=piv, rot=(0, math.pi / 2, 0), m=m_stahl, name="Zapfen", radius=.32, depth=2.3, vertices=16))
    for sx in (-1, 1):
        r = K.prim("cube", loc=piv + Vector((sx * .38, -L / 2, 0)), scale=(.12, L / 2, .2), m=m_dunkel, name="Schiene"); K.bevel(r, .03); K.apply_all(r); lauf.append(r)
    for k in range(6):
        y = -.6 - k * .8; lauf.append(K.prim("torus", loc=piv + Vector((0, y, 0)), rot=(math.pi / 2, 0, 0), m=m_spule, name="Spule", major_radius=.62, minor_radius=.09, major_segments=24, minor_segments=8))
        if k % 2 == 0: lauf.append(K.prim("cube", loc=piv + Vector((0, y, -.55)), scale=(.5, .08, .08), m=m_stahl, name="Spulenhalter"))
    lauf.append(K.prim("cyl", loc=piv + Vector((0, -L - .1, 0)), rot=(math.pi / 2, 0, 0), m=m_akz, name="Muendung", radius=.55, depth=.4, vertices=20))
    lauf.append(K.prim("cyl", loc=piv + Vector((0, .5, 0)), rot=(math.pi / 2, 0, 0), m=m_dunkel, name="Verschluss", radius=.5, depth=.8, vertices=16))
    lauf.append(K.prim("cube", loc=piv + Vector((0, -L / 2, .32)), scale=(.12, L / 2 - .3, .05), m=m_warn, name="Streifen"))
    rohr = K.join(lauf, "Lauf"); origin_to(rohr, piv)
    # Hierarchie: Sockel ← Drehkranz ← Lauf
    kranz.parent = sockel; kranz.matrix_parent_inverse = sockel.matrix_world.inverted()
    rohr.parent = kranz; rohr.matrix_parent_inverse = kranz.matrix_world.inverted()
    rohr.rotation_euler = (math.radians(35), 0, 0)  # Vorschau: Lauf angehoben
    return [sockel, kranz, rohr], Vector((0, -1.5, 2.2)), 4.2
