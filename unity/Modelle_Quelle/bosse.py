# Fabian 02.12.: Planetenbosse – Konzeptbilder. Jede Figur ist ein Distanzfeld (glatte, organische Formen statt Klötzchen),
# gerendert per Raymarching mit weichen Schatten, Umgebungsverdeckung und Leuchtteilen. Dieselben Felder lassen sich später
# per Marching Cubes in Meshes für Unity umwandeln (bosse.py → OBJ).
# Aufruf: python3 bosse.py [schlüssel …]  → bilder/boss_<schlüssel>.jpg
import math, sys, os, time
import numpy as np
from PIL import Image, ImageDraw, ImageFont

F = np.float32

# ---------------------------------------------------------------- Grundformen (P: (N,3))
def v3(*a): return np.array(a, dtype=F)
def length(P): return np.sqrt((P * P).sum(-1))
def sph(c, r): c = v3(*c); return lambda P: length(P - c) - r
def ell(c, rad):
    c = v3(*c); rad = v3(*rad)
    def f(P):
        q = (P - c) / rad; k0 = length(q); k1 = length(q / rad); return k0 * (k0 - 1) / np.maximum(k1, 1e-6)
    return f
def cone(a, b, r1, r2):
    """Rundkegel von a (Radius r1) nach b (Radius r2)."""
    a = v3(*a); b = v3(*b); ba = b - a; l2 = float(ba @ ba); rr = r1 - r2; a2 = l2 - rr * rr; il2 = 1.0 / l2
    def f(P):
        pa = P - a; y = pa @ ba; z = y - l2; x2 = ((pa * l2 - y[:, None] * ba) ** 2).sum(-1); y2 = y * y * l2; z2 = z * z * l2
        k = np.sign(rr) * rr * rr * x2
        out = (np.sqrt(x2 * a2 * il2) + y * rr) * il2 - r1
        m1 = np.sign(z) * a2 * z2 > k; out = np.where(m1, np.sqrt(x2 + z2) * il2 - r2, out)
        m2 = np.sign(y) * a2 * y2 < k; out = np.where(m2, np.sqrt(x2 + y2) * il2 - r1, out)
        return out
    return f
def cap(a, b, r): return cone(a, b, r, r)
def rbox(c, h, r=0.05, rz=0.0, rx=0.0):
    c = v3(*c); h = v3(*h); R = rotm(rx, 0, rz)
    def f(P):
        q = np.abs((P - c) @ R) - h + r; return length(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r
    return f
def torus(c, R0, r, rx=0.0):
    c = v3(*c); M = rotm(rx, 0, 0)
    def f(P):
        q = (P - c) @ M; t = np.sqrt(q[:, 0] ** 2 + q[:, 1] ** 2) - R0; return np.sqrt(t * t + q[:, 2] ** 2) - r
    return f
def rotm(rx, ry, rz):
    rx, ry, rz = map(math.radians, (rx, ry, rz))
    X = np.array([[1, 0, 0], [0, math.cos(rx), -math.sin(rx)], [0, math.sin(rx), math.cos(rx)]])
    Y = np.array([[math.cos(ry), 0, math.sin(ry)], [0, 1, 0], [-math.sin(ry), 0, math.cos(ry)]])
    Z = np.array([[math.cos(rz), -math.sin(rz), 0], [math.sin(rz), math.cos(rz), 0], [0, 0, 1]])
    return (Z @ Y @ X).astype(F)
def chain(pts, rads):
    """Glatte Kette aus Rundkegeln (Schwänze, Tentakel, Hälse)."""
    fs = [cone(pts[i], pts[i + 1], rads[i], rads[i + 1]) for i in range(len(pts) - 1)]
    return lambda P: np.min(np.stack([f(P) for f in fs]), 0)
def curve(fn, n, r0, r1, pw=1.0):
    pts = [fn(i / (n - 1)) for i in range(n)]; rads = [r0 + (r1 - r0) * (i / (n - 1)) ** pw for i in range(n)]
    return chain(pts, rads)
def _hash(ix, iy, iz):
    h = (ix * 374761393 + iy * 668265263 + iz * 1274126177) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
    return ((h ^ (h >> 16)) & 0xffff).astype(F) / F(65535) * 2 - 1
def vnoise(P):
    """Weiches Wertrauschen (−1…1), trilinear mit Glättung."""
    fl = np.floor(P); f = (P - fl).astype(F); f = f * f * (3 - 2 * f); i = fl.astype(np.int64)
    x, y, z = i[:, 0], i[:, 1], i[:, 2]; u, v, w = f[:, 0], f[:, 1], f[:, 2]
    def g(a, b, c): return _hash(x + a, y + b, z + c)
    x00 = g(0, 0, 0) * (1 - u) + g(1, 0, 0) * u; x10 = g(0, 1, 0) * (1 - u) + g(1, 1, 0) * u
    x01 = g(0, 0, 1) * (1 - u) + g(1, 0, 1) * u; x11 = g(0, 1, 1) * (1 - u) + g(1, 1, 1) * u
    return (x00 * (1 - v) + x10 * v) * (1 - w) + (x01 * (1 - v) + x11 * v) * w
def noise(P, s=1.0):
    Q = P * F(s); return vnoise(Q) * .6 + vnoise(Q * 2.03 + 17.1) * .28 + vnoise(Q * 4.1 + 41.7) * .12

# ---------------------------------------------------------------- Materialien: Farbe, Glanz, Leuchten
def M(col, spec=.25, emit=0.0, rough=24):
    c = tuple(int(col[i:i + 2], 16) / 255 for i in (1, 3, 5)); return (np.array(c, F) ** 2.2, spec, emit, rough)

class Boss:
    def __init__(self, key, name, planet, idea, ground, sky, sun=(0.6, -0.5, 0.65), cam=None, size=10):
        self.key, self.name, self.planet, self.idea = key, name, planet, idea
        self.items = []; self.ground = ground; self.sky = sky; self.sun = np.array(sun, F) / np.linalg.norm(sun)
        self.cam = cam; self.size = size; self.parts = []
    def add(self, f, mat, k=0.25, disp=0.0, ds=1.0, part=None):
        self.items.append((f, mat, k, disp, ds)); self.parts.append(part or getattr(self, "cur_part", "Koerper")); return self
    def bound(self):
        """Hüllkugel aller Teile (einmal geschätzt): weit draußen reicht der Abstand zur Kugel."""
        if getattr(self, "_bd", None) is None:
            g = np.mgrid[-40:40:81j, -40:40:81j, -2:40:43j].reshape(3, -1).T.astype(F)
            d = None
            for f, mat, k, disp, dsc in self.items:
                di = f(g); d = di if d is None else np.minimum(d, di)
            ins = g[d < .5]; c = ins.mean(0) if len(ins) else np.zeros(3, F); r = float(length(ins - c).max()) + 2.5 if len(ins) else 1
            self._bd = (c.astype(F), r)
        return self._bd
    def sdf(self, P, want_mat=False, valid=False):
        if not want_mat:
            c, r = self.bound(); db = length(P - c) - r; near = db < .3
            g = (P[:, 2] - self.ground_h(P)) * F(.8); out = np.minimum(db, g)
            if near.any(): out[near] = np.minimum(self._sdf_items(P[near]), g[near])
            if valid: return out, near | (g <= db)   # nur hier ist der Abstand echt (Schatten/Verdeckung)
            return out
        return self._sdf_full(P)
    def _sdf_items(self, P):
        d = None
        for f, mat, k, disp, dsc in self.items:
            di = f(P)
            if disp: di = di + disp * noise(P, dsc)
            if d is None: d = di
            else:
                h = np.clip(.5 + .5 * (di - d) / k, 0, 1); d = di * (1 - h) + d * h - k * h * (1 - h)
        return d
    def _sdf_full(self, P, want_mat=True):
        d = None; ws = []; ds = []
        for f, mat, k, disp, dsc in self.items:
            di = f(P)
            if disp: di = di + disp * noise(P, dsc)
            ds.append(di)
            if d is None: d = di
            else:
                h = np.clip(.5 + .5 * (di - d) / k, 0, 1); d = di * (1 - h) + d * h - k * h * (1 - h)
        g = (P[:, 2] - self.ground_h(P)) * F(.8)
        if want_mat: return np.minimum(d, g), np.stack(ds), g
        return np.minimum(d, g)
    def ground_h(self, P):
        Q = np.stack([P[:, 0], P[:, 1], np.zeros(len(P), F)], 1)
        return .3 * vnoise(Q * F(.12) + F(3.3)) + .06 * vnoise(Q * F(.6) + F(9.1)) + .015 * vnoise(Q * F(2.6))

# ---------------------------------------------------------------- Raymarching
def render(B, W=900, H=900, out=None):
    t0 = time.time()
    cam = np.array(B.cam[0], F); tgt = np.array(B.cam[1], F); fov = B.cam[2] if len(B.cam) > 2 else 40
    fw = tgt - cam; fw /= np.linalg.norm(fw); rt = np.cross(fw, [0, 0, 1]).astype(F); rt /= np.linalg.norm(rt); up = np.cross(rt, fw)
    ys, xs = np.mgrid[0:H, 0:W].astype(F); sx = (xs + .5) / W * 2 - 1; sy = 1 - (ys + .5) / H * 2
    tf = math.tan(math.radians(fov) / 2); D = fw[None] + (sx.reshape(-1, 1) * tf) * rt[None] + (sy.reshape(-1, 1) * tf * H / W) * up[None]
    D /= length(D)[:, None]; N = D.shape[0]
    t = np.full(N, .5, F); hit = np.zeros(N, bool); alive = np.ones(N, bool); far = 260.0
    for it in range(220):
        idx = np.nonzero(alive)[0]
        if idx.size == 0: break
        P = cam + D[idx] * t[idx, None]; d = B.sdf(P)
        h = d < 0.002 * t[idx]; hit[idx[h]] = True
        t[idx] += np.maximum(d * .7, .004)
        dead = h | (t[idx] > far); alive[idx[dead]] = False
    img = np.zeros((N, 3), F)
    # Himmel
    sk0, sk1 = [np.array(c, F) for c in B.sky]; hz = np.clip(D[:, 2] * 3 + .3, 0, 1)[:, None]; img[:] = sk0 * (1 - hz) + sk1 * hz
    rng = np.random.default_rng(len(B.key)); st = rng.random(N) > .9985; img[st & ~hit & (D[:, 2] > .02)] += .8
    idx = np.nonzero(hit)[0]; P = cam + D[idx] * t[idx, None]
    e = F(.004); n = np.stack([B.sdf(P + v3(e, 0, 0)) - B.sdf(P - v3(e, 0, 0)), B.sdf(P + v3(0, e, 0)) - B.sdf(P - v3(0, e, 0)), B.sdf(P + v3(0, 0, e)) - B.sdf(P - v3(0, 0, e))], 1)
    n /= np.maximum(length(n), 1e-6)[:, None]
    _, ds, g = B.sdf(P, True); dmin = ds.min(0); isg = g < dmin
    mats = [it[1] for it in B.items]; mi = ds.argmin(0)
    alb = np.stack([mats[i][0] for i in mi]) if len(idx) else np.zeros((0, 3), F)
    # weicher Übergang der Farben zwischen Nachbarteilen
    wts = np.exp(-np.maximum(ds - dmin, 0) / .12); wts /= wts.sum(0); alb = (wts[..., None] * np.stack([m[0] for m in mats])[:, None, :]).sum(0)
    spec = (wts * np.array([m[1] for m in mats], F)[:, None]).sum(0); emit = (wts * np.array([m[2] for m in mats], F)[:, None]).sum(0)
    gcol = np.array(B.ground, F) * (1 + .25 * noise(P * F(.6))[:, None]); alb = np.where(isg[:, None], gcol, alb); spec = np.where(isg, .05, spec); emit = np.where(isg, 0, emit)
    # weiche Schatten
    L = B.sun; sh = np.ones(len(idx), F); ts = np.full(len(idx), .08, F); al = np.ones(len(idx), bool)
    for it in range(70):
        j = np.nonzero(al)[0]
        if j.size == 0: break
        d, ok = B.sdf(P[j] + n[j] * .02 + L * ts[j, None], valid=True); sh[j] = np.minimum(sh[j], np.where(ok, 10 * d / ts[j], 1)); ts[j] += np.clip(d, .03, 1.5)
        al[j[(sh[j] < .02) | (ts[j] > 60)]] = False
    sh = np.clip(sh, 0, 1); sh = sh * sh * (3 - 2 * sh)
    # Umgebungsverdeckung
    ao = np.ones(len(idx), F)
    for k in range(1, 6):
        hh = .15 * k * k * .5; d, ok = B.sdf(P + n * hh, valid=True); ao -= np.where(ok, hh - d, 0) * (.5 ** k) * 1.4
    ao = np.clip(ao, 0, 1)
    dif = np.clip(n @ L, 0, 1) * sh; amb = (.35 + .25 * n[:, 2]) * ao
    sky_c = np.array(B.sky[1], F) * 1.6 + .08
    hv = L - D[idx]; hv /= length(hv)[:, None]; sp = np.clip((n * hv).sum(1), 0, 1) ** 40 * spec * sh * 3
    rim = np.clip(1 + (n * D[idx]).sum(1), 0, 1) ** 3 * .35 * ao
    col = alb * (dif[:, None] * np.array([1.0, .95, .88], F) * 2.4 + amb[:, None] * sky_c) + sp[:, None] + rim[:, None] * sky_c * .6 + alb * emit[:, None]
    # Dunst nach Entfernung
    fog = 1 - np.exp(-t[idx] / 220); col = col * (1 - fog[:, None]) + np.array(B.sky[1], F) * fog[:, None]
    img[idx] = col
    img = img / (1 + img) * 1.15; img = np.clip(img, 0, 1) ** (1 / 2.2)
    im = Image.fromarray((img.reshape(H, W, 3) * 255).astype(np.uint8))
    if out: im.save(out, quality=90)
    print(B.key, "%.0f s" % (time.time() - t0), flush=True); return im

def caption(im, B):
    W, H = im.size; out = Image.new("RGB", (W, H + 170), (10, 14, 22)); out.paste(im, (0, 0)); d = ImageDraw.Draw(out)
    try: f1 = ImageFont.truetype(FONT_B, 46); f2 = ImageFont.truetype(FONT_R, 25); f3 = ImageFont.truetype(FONT_R, 21)
    except Exception: f1 = f2 = f3 = ImageFont.load_default()
    d.text((30, H + 14), B.name, font=f1, fill=(240, 244, 250)); d.text((32, H + 72), B.planet + " · ca. " + str(B.size) + " m hoch · Astronaut zum Vergleich 1,8 m", font=f2, fill=(111, 242, 210))
    words = B.idea.split(); line = ""; y = H + 110
    for w in words:
        if d.textlength(line + " " + w, font=f3) > W - 60: d.text((32, y), line, font=f3, fill=(200, 208, 220)); y += 27; line = w
        else: line = (line + " " + w).strip()
    d.text((32, y), line, font=f3, fill=(200, 208, 220)); return out
FONT_B = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"; FONT_R = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"

def human(B, x, y):
    """Astronaut als Größenvergleich (1,8 m)."""
    old = getattr(B, "cur_part", "Koerper"); B.cur_part = "_ref"
    B.add(cap((x, y, .45), (x, y, 1.3), .28), M("#e8ecf2", .4), .05); B.add(sph((x, y, 1.62), .25), M("#e8ecf2", .4), .05)
    B.add(sph((x, y - .12, 1.64), .17), M("#ffb347", .9), .02); B.add(cap((x - .12, y, .1), (x - .12, y, .55), .11), M("#d0d6de"), .05); B.add(cap((x + .12, y, .1), (x + .12, y, .55), .11), M("#d0d6de"), .05)
    B.add(rbox((x, y + .25, 1.1), (.2, .1, .28), .05), M("#6ff2d2", .3), .05)
    B.cur_part = old

# ================================================================ Die Bosse
def b_mars():
    B = Boss("mars", "Rostgolem", "Mars", "Riese aus verrosteten Rovern und Fels – sein Kern glüht wie ein Hochofen.",
             (.55, .27, .14), ((.35, .16, .1), (.85, .55, .38)), sun=(.5, -.6, .55), cam=((9, -22, 4.5), (0, 0, 5.2), 42), size=10)
    rost, fels, glut, stahl = M("#7a3a1e", .3), M("#5a3a2c", .1), M("#ff7a1a", .5, 6), M("#8a8f98", .7)
    B.add(ell((0, 0, 6.0), (2.6, 1.8, 2.4)), rost, .6, .18, 1.2)                     # Brust
    B.add(ell((0, .2, 3.7), (1.8, 1.4, 1.3)), fels, .6, .15, 1.4)                    # Becken
    B.add(sph((0, -1.55, 6.1), .75), glut, .3)                                     # glühender Kern
    B.add(rbox((0, -1.6, 6.1), (1.2, .25, 1.0), .15), stahl, .15, .05)              # Rahmen um den Kern
    B.add(ell((0, -.4, 8.6), (1.0, .95, .85)), rost, .5, .1, 2, part="Kopf")         # Kopf
    for sx in (-1, 1):
        B.add(sph((sx * .38, -1.2, 8.75), .17), glut, .05, part="Kopf")            # Augen
        B.add(sph((sx * 2.9, .1, 7.3), 1.25), fels, .5, .2, 1.3)                   # Schulter
        arm = "Arm_%d" % (0 if sx < 0 else 1); leg = "Bein_%d" % (0 if sx < 0 else 1)
        B.add(cone((sx * 3.3, -.1, 6.8), (sx * 3.9, -.8, 4.3), .95, .75), rost, .4, .12, 1.5, part=arm)   # Oberarm
        B.add(cone((sx * 3.9, -.8, 4.3), (sx * 3.7, -1.6, 2.2), .8, .7), stahl, .3, .08, 2, part=arm)     # Unterarm
        B.add(sph((sx * 3.6, -1.9, 1.5), 1.05), fels, .4, .22, 1.6, part=arm)      # Faust
        B.add(cone((sx * 1.2, .2, 3.4), (sx * 1.5, -.1, .9), 1.0, .9), fels, .4, .15, 1.3, part=leg)     # Bein
        B.add(ell((sx * 1.6, -.5, .45), (1.0, 1.4, .55)), rost, .3, .1, 1.5, part=leg)       # Fuß
        for k in range(3):
            B.add(cone((sx * (2.2 + k * .5), .8, 8.0 - k * .2), (sx * (2.5 + k * .7), 1.6, 9.5 - k * .4), .28, .05), stahl, .2)  # Rohre/Spieße
    B.add(cone((.6, .6, 9.2), (1.1, 1.2, 11.2), .08, .03), stahl, .1); B.add(sph((1.1, 1.2, 11.25), .14), M("#ff5a4a", .2, 5), .05)
    human(B, 4.5, -4.5)
    return B

def b_moon():
    B = Boss("moon", "Staubdrache", "Mond", "Schlange aus Mondstaub und Geröll. Sie taucht aus dem Regolith auf, Staubfahnen hängen von den Rückenplatten.",
             (.42, .42, .44), ((.02, .02, .04), (.12, .13, .18)), sun=(.7, -.3, .5), cam=((12, -20, 5), (0, 2, 7), 48), size=13)
    haut, platte, auge, zahn = M("#8d8f96", .2), M("#5f636c", .15), M("#7fd8ff", .5, 7), M("#e6e2d6", .4)
    f = lambda u: (math.sin(u * 5.0) * 4.5 * (1 - u * .4), 10 * u - 3, 13 * math.sin(u * math.pi * .55) ** 1.3 - 1.5)
    B.add(curve(f, 14, 1.7, .9), haut, .6, .25, .9)
    head = f(1.0); hx, hy, hz = head
    B.add(ell((hx, hy - 1.4, hz + .2), (1.5, 2.6, 1.2)), haut, .6, .15, 1.2)                         # Kopf
    B.add(ell((hx, hy - 2.6, hz - .9), (1.1, 1.8, .45)), haut, .3, .1)                              # Unterkiefer
    for sx in (-1, 1):
        B.add(sph((hx + sx * .8, hy - 2.4, hz + .55), .3), auge, .05)
        B.add(curve(lambda u, sx=sx: (hx + sx * (.9 + u * 1.2), hy - .6 + u * 2.4, hz + 1.0 + u * 1.6), 5, .4, .06), zahn, .2)  # Hörner
        for k in range(4): B.add(cone((hx + sx * .55, hy - 3.6 + k * .5, hz - .4), (hx + sx * .5, hy - 3.6 + k * .5, hz - .95), .12, .02), zahn, .03)
    for k in range(11):
        u = .08 + k * .08; x, y, z = f(u); B.add(cone((x, y, z + 1.0), (x, y + .9, z + 3.0 - u), .55, .05), platte, .25, .1, 2)
    human(B, 6, -6)
    return B

def b_europa():
    B = Boss("europa", "Eiskrake", "Europa", "Bricht durch das Eis. Acht Fangarme aus gefrorenem Ozeanwasser, Augen wie Polarlicht.",
             (.75, .84, .92), ((.02, .03, .06), (.25, .32, .45)), sun=(.4, -.6, .6), cam=((12, -24, 7), (0, 0, 5), 46), size=12)
    eis, haut, auge, kristall = M("#bfe8ff", .8, 0, 60), M("#5d86b8", .5), M("#6ff2d2", .4, 8), M("#dff6ff", .9, .4)
    B.add(ell((0, 1, 7.5), (3.2, 3.6, 4.6)), haut, .8, .12, 1.0)                     # Mantel
    B.add(ell((0, -.6, 4.2), (3.4, 3.0, 2.4)), haut, .9, .1)
    for sx in (-1, 1): B.add(sph((sx * 1.6, -2.7, 5.2), .55), auge, .1)
    for k in range(8):
        a = math.radians(-160 + k * 46); r0 = 2.6
        def tf(u, a=a, k=k): rr = r0 + u * 8.5; return (math.cos(a) * rr + math.sin(u * 6 + k) * .9 * u, math.sin(a) * rr * .9 - 1, 3.2 - u * 3.0 + math.sin(u * 4 + k) * 1.4 * u + (1.6 * u * u if k % 3 == 0 else 0))
        B.add(curve(tf, 10, 1.0, .18), haut, .5, .06)
    for k in range(9):
        a = k * .7; B.add(cone((math.cos(a) * 2.6, 1 + math.sin(a) * 2.6, 9 + (k % 3) * .6), (math.cos(a) * 3.4, 1.4 + math.sin(a) * 3.4, 11.5 + (k % 2)), .45, .04), kristall, .3)
    for k in range(10):
        a = k * .63; r = 9 + (k % 3) * 2; B.add(rbox((math.cos(a) * r, math.sin(a) * r * .8 + 2, .2), (1.4, 1.0, .5), .2, rz=k * 37), eis, .2)
    human(B, 5.5, -7)
    return B

def b_titan():
    B = Boss("titan", "Methanschleimer", "Titan", "Ein schwappender Schleimberg aus flüssigem Methan, Augen auf Stielen, Blasen platzen an der Oberfläche.",
             (.45, .3, .14), ((.25, .14, .05), (.75, .5, .22)), sun=(.4, -.5, .7), cam=((10, -20, 5), (0, 0, 4), 46), size=9)
    schleim, auge, pupille, blase = M("#c27a28", .9, .15, 70), M("#f4efe4", .5), M("#1a1d22", .6), M("#ffd27a", .9, .8)
    B.add(ell((0, 0, 3.6), (4.8, 4.2, 4.0)), schleim, 1.2, .35, .7)
    B.add(ell((0, -.5, 6.5), (2.6, 2.4, 2.4)), schleim, 1.4, .2, .9)
    for k, (x, y, h) in enumerate([(-1.6, -1.8, 10.2), (.2, -2.3, 11.2), (1.9, -1.4, 9.6)]):
        B.add(curve(lambda u, x=x, y=y, h=h: (x * (.6 + .4 * u), y * (.5 + .5 * u), 6 + (h - 6) * u + math.sin(u * 3) * .4), 6, .45, .3), schleim, .6)
        B.add(sph((x, y, h + .3), .75), auge, .2); B.add(sph((x * 1.02, y - .55, h + .35), .35), pupille, .05)
    for k in range(14):
        a = k * 2.4; r = 4.5 + (k % 4) * .8; B.add(sph((math.cos(a) * r, math.sin(a) * r, .4 + (k % 3) * .5), .5 + (k % 3) * .25), schleim, .9)
    for k in range(7):
        a = k * 1.9; B.add(sph((math.cos(a) * 3.2, math.sin(a) * 2.8 - .5, 5 + (k % 3)), .35), blase, .08)
    B.add(ell((0, -3.6, 3.2), (1.8, .4, .7)), M("#3a1d0c", .3), .3)                 # Maul
    human(B, 6, -5)
    return B

def b_io():
    B = Boss("io", "Lavawurm", "Io", "Ein Riesenwurm bricht aus einem Lavasee. Zwischen seinen Panzerringen glüht flüssiges Gestein, im Rundmaul drehen sich Zahnreihen.",
             (.2, .17, .14), ((.05, .02, .01), (.45, .18, .05)), sun=(.3, -.5, .8), cam=((13, -25, 6), (0, -2, 8), 48), size=16)
    panzer, glut, zahn, see = M("#2a2422", .25), M("#ff7a1a", .4, 9), M("#e8dcc8", .4), M("#ff5a10", .3, 5)
    f = lambda u: (math.sin(u * 2.2) * 2.0, 5 - 7 * u ** 2.2, 14 * math.sin(u * math.pi * .62) - .5)
    n = 12
    for k in range(n):
        u0, u1 = k / n, (k + .78) / n; r = 2.5 - k * .05
        B.add(cone(f(u0), f(u1), r, r * .96), panzer, .15, .12, 1.4)
        B.add(cone(f(u1), f((k + 1) / n), r * .86, r * .86), glut, .1)
    hx, hy, hz = f(1.0)
    B.add(ell((hx, hy - 1.0, hz), (2.7, 2.6, 2.7)), panzer, .4, .1)                       # Kopf
    B.add(ell((hx, hy - 3.3, hz), (1.9, .5, 1.9)), M("#1a0a04", .2), .15)                  # Rundmaul
    B.add(ell((hx, hy - 3.0, hz), (1.1, .4, 1.1)), glut, .1)                               # glühender Schlund
    for k in range(14):
        a = k * math.pi / 7; ox, oz = math.cos(a), math.sin(a)
        B.add(cone((hx + ox * 2.0, hy - 3.2, hz + oz * 2.0), (hx + ox * 1.1, hy - 3.9, hz + oz * 1.1), .32, .02), zahn, .04)
    for k in range(6):
        a = k * math.pi / 3 + .3; B.add(cone((hx + math.cos(a) * 2.2, hy - .4, hz + math.sin(a) * 2.2), (hx + math.cos(a) * 3.4, hy + .8, hz + math.sin(a) * 3.4), .45, .05), panzer, .2)
    B.add(ell((0, 3, -.2), (8, 7, .55)), see, .8, .1, .7)
    for k in range(9):
        a = k * .7; B.add(sph((math.cos(a) * 8.5, math.sin(a) * 7.5 + 3, .2), 1.0 + (k % 3) * .3), panzer, .5, .25, 1.2)
    human(B, 6, -9)
    return B

def b_venus():
    B = Boss("venus", "Schwefelkröte", "Venus", "Hockt im giftigen Dunst. Auf dem Rücken wachsen Schwefelkristalle, der Kehlsack leuchtet, bevor sie Säure spuckt.",
             (.5, .42, .2), ((.4, .32, .1), (.95, .8, .4)), sun=(.4, -.6, .6), cam=((13, -21, 4.5), (0, 0, 3.8), 46), size=8)
    haut, bauch, kristall, sack, auge = M("#6b7a2e", .4), M("#c8b46a", .3), M("#e8d040", .7, .6), M("#ffb347", .6, 4), M("#ff5a1a", .6, 5)
    B.add(ell((0, .5, 3.6), (4.6, 5.0, 3.0)), haut, .8, .15, 1.1)
    B.add(ell((0, -2.8, 4.6), (3.2, 2.4, 2.0)), haut, .9, .1, 1.3)               # Kopf
    B.add(ell((0, -3.4, 3.0), (2.2, 1.4, 1.1)), sack, .5)                          # Kehlsack
    B.add(ell((0, -1, 2.2), (3.6, 3.5, 1.6)), bauch, .8)
    for sx in (-1, 1):
        B.add(sph((sx * 1.9, -3.6, 6.0), .8), haut, .3); B.add(sph((sx * 2.05, -4.2, 6.15), .45), auge, .05)
        B.add(cone((sx * 3.5, -2, 2.6), (sx * 4.6, -3.8, .4), .9, .7), haut, .5, .1)
        B.add(ell((sx * 4.9, -4.4, .3), (1.3, 1.0, .35)), haut, .3)
        B.add(ell((sx * 4.6, 2.6, 1.6), (1.8, 2.8, 1.6)), haut, .7, .1)           # Hinterbeine
        B.add(ell((sx * 5.4, 1.2, .3), (1.2, 2.0, .35)), haut, .3)
    for k in range(13):
        a = k * 2.399; r = (k % 5) * .7; x, y = math.cos(a) * r * 1.4, 1 + math.sin(a) * r * 1.6
        B.add(cone((x, y, 5.6), (x * 1.3, y * 1.2 + .4, 7.6 + (k % 3) * .9), .5, .06), kristall, .2)
    human(B, 7, -6)
    return B

def b_ganymed():
    B = Boss("ganymed", "Eispanzerkäfer", "Ganymed", "Ein Käfer so groß wie ein Haus, sein Panzer ist uraltes Gletschereis. Mit dem Horn bricht er Krater auf.",
             (.55, .55, .58), ((.03, .03, .05), (.3, .32, .38)), sun=(.5, -.5, .7), cam=((13, -19, 6), (0, 0, 3), 48), size=7)
    panzer, eis, bein, auge = M("#2d3446", .6, 0, 50), M("#bfe8ff", .9, .1, 80), M("#1a1d22", .5), M("#7fd8ff", .5, 7)
    B.add(ell((0, 1.5, 3.4), (4.2, 5.8, 3.0)), panzer, .4, .05)
    for sx in (-1, 1):
        B.add(ell((sx * 2.0, 2.0, 4.6), (2.3, 5.3, 2.0)), eis, .3, .08, 1.5)
        for k in range(3):
            y = -1.2 + k * 2.4
            B.add(chain([(sx * 3.4, y, 3.0), (sx * 6.2, y - .3, 4.4), (sx * 7.6, y - .8, .1)], [.55, .4, .18]), bein, .2)
        B.add(sph((sx * 1.3, -4.2, 3.2), .38), auge, .05)
    B.add(ell((0, -3.6, 3.0), (2.4, 1.8, 1.7)), panzer, .4)
    B.add(curve(lambda u: (0, -4.8 - u * 3.2, 3.6 + u * 4.2 - u * u * 1.2), 7, .9, .1), eis, .3)
    for sx in (-1, 1): B.add(curve(lambda u, sx=sx: (sx * (.8 + u * .9), -5.0 - u * 2.0, 2.4 - u * 1.4), 5, .35, .05), bein, .1)
    human(B, 7, -7)
    return B

def b_enceladus():
    B = Boss("enceladus", "Geysirwal", "Enceladus", "Taucht aus dem Eisozean auf. Aus seinen Atemlöchern schießen Fontänen aus Eiskristallen hunderte Meter hoch.",
             (.86, .9, .95), ((.02, .03, .06), (.4, .48, .6)), sun=(.6, -.4, .6), cam=((17, -20, 6), (0, 0, 5.5), 50), size=14)
    haut, bauch, fontaene, auge, eis = M("#4a6c8c", .6), M("#d8e4ee", .4), M("#eef8ff", .5, 1.2), M("#1a2a3a", .8), M("#e8f2fa", .6)
    f = lambda u: (math.sin(u * 2) * 1.5, -6 + u * 16, 3 + 5.5 * math.sin(u * math.pi * .9) - u * 3)
    B.add(curve(f, 12, 4.0, .6, .8), haut, .9, .05)
    B.add(ell((0, -4.6, 4.4), (3.5, 3.2, 2.6)), haut, .8)
    B.add(ell((0, -4.8, 2.9), (3.0, 2.8, 1.3)), bauch, .8)
    for sx in (-1, 1):
        B.add(sph((sx * 3.55, -6.4, 4.3), .45), auge, .05)
        B.add(ell((sx * 2.0, -8.6, 2.5), (1.8, .3, .2)), M("#1a2a3a", .3), .1)
        B.add(ell((sx * 4.6, -1.0, 3.4), (2.8, 1.2, .35)), haut, .5)            # Flosse
        x, y, z = f(1.0); B.add(ell((x + sx * 2.4, y + .6, z + .5), (2.6, 1.1, .3)), haut, .4)  # Fluke
    for k, (x, y) in enumerate([(-.6, -1.5), (.7, -1.0)]):
        B.add(cone((x, y, 7.5), (x * 1.6, y - .8, 30), .55, 1.6), fontaene, .8, .25, .8)
    for k in range(12):
        a = k * .52; r = 8 + (k % 3) * 1.5; B.add(rbox((math.cos(a) * r, math.sin(a) * r + 2, .3), (1.6, 1.1, .6), .25, rz=k * 29), eis, .2)
    human(B, 7, -9)
    return B

def b_triton():
    B = Boss("triton", "Stickstoffspinne", "Triton", "Stelzt auf acht langen Beinen über die Stickstoffgeysire. Ihr Hinterleib ist mit gefrorenem Reif überzogen.",
             (.7, .62, .6), ((.03, .02, .04), (.38, .3, .36)), sun=(.5, -.4, .7), cam=((12, -20, 7), (0, 0, 5), 50), size=9)
    chitin, reif, auge, gelenk = M("#3a2e3e", .7, 0, 60), M("#e6e2ea", .4), M("#ff5a4a", .6, 6), M("#8a7a90", .5)
    B.add(ell((0, 3.0, 6.8), (3.2, 4.0, 3.0)), reif, .5, .15, 1.5)               # Hinterleib
    B.add(ell((0, -1.2, 6.2), (2.2, 2.6, 1.6)), chitin, .5)                        # Kopfbrust
    for k in range(8):
        sx = -1 if k < 4 else 1; j = k % 4; y0 = -2.2 + j * 1.0; spread = -1.4 + j * 1.0
        B.add(chain([(sx * 1.6, y0, 6.4), (sx * 5.0, y0 + spread * 1.2, 9.6 - j * .4), (sx * 8.6, y0 + spread * 2.6, .1)], [.38, .28, .06]), chitin, .15)
        B.add(sph((sx * 5.0, y0 + spread * 1.2, 9.6 - j * .4), .42), gelenk, .1)
    for k, (x, z) in enumerate([(-.6, 6.9), (.6, 6.9), (-.3, 7.3), (.3, 7.3), (-.95, 6.5), (.95, 6.5)]):
        B.add(sph((x, -3.6 + abs(x) * .3, z), .24 if k < 2 else .16), auge, .03)
    for sx in (-1, 1): B.add(curve(lambda u, sx=sx: (sx * (.5 + u * .3), -3.6 - u * 1.3, 5.6 - u * 1.4), 4, .3, .05), chitin, .1)
    human(B, 6, -6)
    return B

def b_pluto():
    B = Boss("pluto", "Frostmammut", "Pluto", "Uraltes Eis-Mammut aus der Herzebene. Sein Fell ist zu Eisnadeln gefroren, die Stoßzähne sind aus Stickstoffeis.",
             (.82, .78, .74), ((.03, .03, .05), (.32, .3, .34)), sun=(.6, -.4, .6), cam=((14, -21, 5), (0, 0, 5), 46), size=11)
    fell, haut, zahn, auge, nadel = M("#7a6a5c", .15), M("#5a4c42", .2), M("#f2f4f8", .7), M("#7fd8ff", .5, 6), M("#d8e8f4", .5)
    B.add(ell((0, 2.0, 6.6), (4.0, 6.0, 4.2)), fell, .9, .3, 1.1)
    B.add(ell((0, -3.6, 8.2), (2.8, 2.6, 2.6)), fell, 1.0, .25, 1.3)             # Kopf
    B.add(curve(lambda u: (0, -5.6 - u * 1.4, 7.2 - u * 6.0 + u * u * 1.6), 8, .95, .3), haut, .6, .1)   # Rüssel
    for sx in (-1, 1):
        B.add(sph((sx * 1.6, -5.2, 8.6), .25), auge, .03)
        B.add(curve(lambda u, sx=sx: (sx * (1.4 + u * 1.6), -5.2 - u * 3.8 + u * u * 2.2, 6.4 - u * 2.6 + u * u * 4.4), 10, .55, .14), zahn, .15)
        B.add(ell((sx * 2.8, -2.3, 8.8), (.6, 1.6, 1.8)), haut, .3)              # Ohren
        for y in (-1.0, 4.6):
            B.add(cone((sx * 2.2, y, 4.5), (sx * 2.4, y, .6), 1.5, 1.2), fell, .5, .2, 1.4)
            B.add(cap((sx * 2.4, y, .5), (sx * 2.4, y - .3, .5), 1.25), haut, .3)
    for k in range(26):
        a = k * 2.399; u = (k % 7) / 7; B.add(cone((math.cos(a) * 3.2, 2 + math.sin(a) * 4.5, 9.8 - u * 2), (math.cos(a) * 3.9, 2.2 + math.sin(a) * 5.4, 11.0 - u * 2), .3, .03), nadel, .2)
    human(B, 7, -7)
    return B

def b_eris():
    B = Boss("eris", "Schattenmotte", "Eris", "Flattert lautlos durch die ewige Nacht. Die leuchtenden Augenflecken auf den Flügeln locken Fahrzeuge vom Weg ab.",
             (.36, .36, .4), ((.01, .01, .03), (.08, .08, .14)), sun=(.4, -.5, .7), cam=((10, -24, 6), (0, 0, 8), 50), size=16)
    koerper, fluegel, fleck, auge, fell = M("#2a2630", .3), M("#4a4256", .2), M("#b98cff", .4, 7), M("#e8e0ff", .6, 5), M("#6a6070", .1)
    B.add(ell((0, .5, 8.2), (1.3, 3.4, 1.3)), fell, .5, .15, 2)
    B.add(ell((0, -2.7, 8.8), (1.1, 1.1, 1.0)), koerper, .4)
    B.add(ell((0, 3.8, 7.6), (1.0, 2.6, 1.0)), koerper, .5)
    for sx in (-1, 1):
        B.add(ell((sx * 6.2, -1.0, 10.8), (6.0, 3.6, .22)), fluegel, .3)
        B.add(ell((sx * 5.4, 3.4, 8.6), (4.6, 2.6, .2)), fluegel, .3)
        B.add(sph((sx * 7.0, -1.2, 10.9), 1.1), fleck, .1); B.add(sph((sx * 4.8, 3.6, 8.75), .7), fleck, .1)
        B.add(sph((sx * .65, -3.5, 9.0), .45), auge, .05)
        B.add(curve(lambda u, sx=sx: (sx * (.4 + u * 2.6), -3.4 - u * 2.2, 9.6 + u * 2.8), 6, .12, .05), koerper, .05)
        for j in range(3):
            y = -1.2 + j * 1.5; B.add(chain([(sx * .9, y, 7.6), (sx * 2.4, y - .6, 5.0), (sx * 2.2, y - 1.2, 2.2)], [.2, .14, .06]), koerper, .1)
    human(B, 6, -6)
    return B

def b_sedna():
    B = Boss("sedna", "Panzerkrabbe", "Sedna", "Rot wie Sedna selbst. Mit ihren Scheren zerkneift sie Bohrtürme wie Strohhalme.",
             (.55, .25, .18), ((.04, .01, .01), (.4, .14, .1)), sun=(.5, -.6, .6), cam=((14, -20, 5.5), (0, 0, 3.2), 48), size=7)
    panzer, schere, bein, auge, bauch = M("#b8341f", .6, 0, 40), M("#d0452a", .7, 0, 50), M("#8a2a18", .5), M("#1a1d22", .8), M("#e8b49a", .3)
    B.add(ell((0, 1.0, 3.8), (5.6, 4.0, 2.0)), panzer, .5, .08, 1.5)
    B.add(ell((0, 1.0, 2.6), (4.8, 3.4, 1.0)), bauch, .5)
    for k in range(7): B.add(cone((-3 + k, -2.5 + abs(k - 3) * .3, 4.8), (-3 + k, -3.0 + abs(k - 3) * .3, 5.6), .35, .05), panzer, .2)
    for sx in (-1, 1):
        B.add(cap((sx * .9, -2.4, 4.6), (sx * 1.1, -2.9, 6.6), .2), bein, .1); B.add(sph((sx * 1.1, -2.9, 6.8), .4), auge, .05)
        B.add(chain([(sx * 3.6, -1.8, 3.4), (sx * 6.4, -4.0, 4.6), (sx * 5.0, -6.6, 4.0)], [.8, .7, .6]), schere, .3)
        B.add(ell((sx * 4.6, -8.0, 4.2), (1.6, 2.4, 1.4)), schere, .4, .05)
        B.add(curve(lambda u, sx=sx: (sx * (4.0 + u * .6), -9.8 - u * 1.4, 4.9 - u * .4), 5, .7, .15), schere, .2)
        B.add(curve(lambda u, sx=sx: (sx * (3.7 + u * .4), -9.6 - u * 1.2, 3.4 + u * .3), 5, .55, .12), schere, .2)
        for j in range(4):
            y = -.5 + j * 1.5; B.add(chain([(sx * 4.6, y, 3.2), (sx * 7.6, y + .2, 5.0), (sx * 9.2, y + .6, .1)], [.45, .35, .1]), bein, .15)
    human(B, 8, -7)
    return B

def b_proxima():
    B = Boss("proxima", "Flammenechse", "Proxima b", "Sonnt sich im roten Licht ihres Sterns. Die Rückenstacheln speichern Hitze und glühen, wenn sie wütend wird.",
             (.42, .22, .14), ((.12, .03, .02), (.7, .26, .14)), sun=(.5, -.5, .5), cam=((15, -19, 5), (0, 1, 3.4), 48), size=7)
    haut, bauch, stachel, auge, horn = M("#4a2e24", .4), M("#b8784a", .3), M("#ff7a1a", .5, 6), M("#ffd27a", .6, 7), M("#e8dcc8", .4)
    f = lambda u: (math.sin(u * 3) * 1.6, -3 + u * 17, 3.8 - u * 3.4 + math.sin(u * 5) * .3)
    B.add(curve(f, 14, 2.4, .15, .7), haut, .6, .1, 1.5)
    B.add(ell((0, -4.8, 4.3), (1.8, 2.8, 1.5)), haut, .6, .08)
    B.add(ell((0, -6.2, 3.7), (1.4, 1.6, .7)), bauch, .4)
    for sx in (-1, 1):
        B.add(sph((sx * 1.2, -5.6, 5.0), .34), auge, .05)
        B.add(curve(lambda u, sx=sx: (sx * (1.0 + u * .9), -3.8 + u * 2.4, 5.2 + u * 1.6), 5, .35, .04), horn, .1)
        for y, d in ((-1.5, -1), (5.0, 1)):
            B.add(chain([(sx * 1.6, y, 3.2), (sx * 3.8, y + d * .5, 3.4), (sx * 4.2, y + d * .3, .3)], [.75, .55, .45]), haut, .3)
            B.add(ell((sx * 4.4, y - .6, .25), (.9, 1.3, .3)), haut, .2)
    for k in range(12):
        u = .06 + k * .07; x, y, z = f(u); r = 2.4 - k * .16; B.add(cone((x, y, z + r * .8), (x, y + .5, z + r * .8 + 2.2 - k * .12), .35, .03), stachel, .15)
    human(B, 7, -7)
    return B

def b_trappist():
    B = Boss("trappist", "Kristallhydra", "TRAPPIST-1e", "Drei Köpfe, ein Körper aus lebendem Kristall. Wächst nach jedem Sieg ein Stück größer nach.",
             (.3, .26, .38), ((.03, .02, .06), (.3, .2, .45)), sun=(.4, -.6, .6), cam=((13, -22, 7), (0, 0, 7), 48), size=14)
    haut, kristall, auge, bauch = M("#3a3050", .5), M("#b98cff", .9, 1.2, 80), M("#ffe066", .6, 7), M("#7a6a9a", .3)
    B.add(ell((0, 2.0, 4.0), (4.4, 5.0, 3.4)), haut, .8, .1, 1.2)
    B.add(ell((0, 0, 3.0), (3.6, 3.6, 2.0)), bauch, .8)
    B.add(curve(lambda u: (math.sin(u * 4) * 2, 6 + u * 8, 2.6 - u * 2.4), 10, 1.8, .2), haut, .5)
    for k, a in enumerate((-30, 0, 30)):
        ar = math.radians(a); top = (math.sin(ar) * 6.5, -4.0 - math.cos(ar) * .5, 13 - abs(a) / 12)
        B.add(curve(lambda u, ar=ar, top=top: (math.sin(ar) * 6.5 * u, -1 - 3 * u, 5 + (top[2] - 5) * math.sin(u * math.pi / 2)), 9, 1.2, .75), haut, .5, .05)
        hx, hy, hz = top; B.add(ell((hx, hy - 1.0, hz), (1.1, 2.0, .95)), haut, .5)
        for sx in (-1, 1): B.add(sph((hx + sx * .6, hy - 2.1, hz + .4), .22), auge, .03)
        for j in range(3): B.add(cone((hx + (j - 1) * .5, hy - .3, hz + .7), (hx + (j - 1) * .9, hy + .6, hz + 2.2), .3, .03), kristall, .15)
    for k in range(16):
        a = k * 2.399; r = (k % 6) * .7; B.add(cone((math.cos(a) * r * 1.2, 2 + math.sin(a) * r * 1.5, 6.6), (math.cos(a) * r * 1.6, 2.5 + math.sin(a) * r * 2, 8.6 + (k % 4) * .9), .7, .05), kristall, .2)
    for sx in (-1, 1):
        for y in (-1.5, 4.5): B.add(cone((sx * 3.6, y, 2.8), (sx * 4.6, y - .5, .3), 1.1, .7), haut, .4)
    human(B, 7, -8)
    return B

def b_kepler():
    B = Boss("kepler", "Sporentitan", "Kepler-442b", "Ein wandelnder Riesenpilz aus dem Dschungel. Bei jedem Schritt stäuben leuchtende Sporen aus seinem Hut.",
             (.25, .35, .18), ((.03, .06, .04), (.25, .45, .32)), sun=(.4, -.6, .6), cam=((12, -21, 6), (0, 0, 7.5), 50), size=16)
    hut, lamelle, stamm, punkt, auge, wurzel = M("#8a2e4a", .4), M("#e8c8a8", .2), M("#d8ceb4", .2), M("#6ff2d2", .3, 6), M("#fff0c8", .5, 6), M("#6a5a3a", .2)
    B.add(ell((0, 0, 13.0), (7.0, 7.0, 3.4)), hut, .6, .1, .8)
    B.add(ell((0, 0, 11.6), (6.4, 6.4, 1.2)), lamelle, .3)
    B.add(cone((0, 0, 11.0), (0, 0, 4.8), 2.4, 3.0), stamm, .8, .12, 1.0)
    for sx in (-1, 1):
        B.add(sph((sx * .9, -2.7, 8.8), .42), auge, .05)
        B.add(chain([(sx * 2.4, 0, 8.6), (sx * 4.8, -1.6, 6.6), (sx * 5.0, -3.0, 4.0)], [.8, .6, .45]), stamm, .5, .08)
        B.add(chain([(sx * 1.6, .3, 5.0), (sx * 2.6, -.6, 2.6), (sx * 3.2, -.2, .1)], [1.3, 1.0, .9]), wurzel, .6, .15, 1.2)
        for j in range(3): B.add(curve(lambda u, sx=sx, j=j: (sx * (3.2 + u * 2.2 + j * .4), -.2 + (j - 1) * 1.2 * u, .4 - u * .3), 4, .45, .1), wurzel, .3)
    for k in range(14):
        a = k * 2.399; r = 1.5 + (k % 5) * 1.1; B.add(sph((math.cos(a) * r, math.sin(a) * r, 13 + 3.1 * math.sqrt(max(0, 1 - (r / 7) ** 2))), .55), punkt, .15)
    for k in range(18):
        a = k * 1.7; r = 4 + (k % 5) * 1.6; B.add(sph((math.cos(a) * r, math.sin(a) * r, 5 + (k % 7) * 1.4), .12), punkt, .01)
    human(B, 6, -6)
    return B

def b_cancri():
    B = Boss("cancri", "Diamantskorpion", "55 Cancri e", "Lebt auf dem Diamantplaneten. Sein Stachel ist ein einziger, glühender Diamant.",
             (.2, .2, .24), ((.04, .02, .02), (.45, .2, .12)), sun=(.5, -.5, .6), cam=((15, -18, 7), (0, 1, 3.5), 50), size=9)
    panzer, gelenk, diamant, auge = M("#1e2230", .8, 0, 70), M("#4a5068", .6), M("#dff6ff", 1.0, 2.5, 90), M("#ff5a4a", .6, 7)
    for k in range(5): B.add(ell((0, -1 + k * 1.9, 2.6), (2.4 - k * .15, 1.3, 1.2)), panzer, .4, .04)
    f = lambda u: (0, 8.0 + 3.2 * math.sin(u * 2.4) - 4.5 * u * u, 2.8 + 9.5 * math.sin(u * 2.0))
    B.add(curve(f, 12, 1.0, .45), panzer, .3)
    x, y, z = f(1.0); B.add(cone((x, y, z), (x, y - 1.6, z - 2.6), .9, .05), diamant, .2)
    for sx in (-1, 1):
        B.add(sph((sx * .5, -2.4, 3.6), .2), auge, .03)
        B.add(chain([(sx * 2.0, -2.0, 2.6), (sx * 4.5, -4.0, 3.6), (sx * 3.6, -6.6, 3.2)], [.6, .5, .45]), panzer, .3)
        B.add(ell((sx * 3.4, -8.0, 3.3), (1.2, 2.0, .9)), panzer, .3)
        B.add(curve(lambda u, sx=sx: (sx * (3.1 + u * .5), -9.6 - u * 1.3, 3.7 + u * .1), 5, .5, .1), gelenk, .2)
        B.add(curve(lambda u, sx=sx: (sx * (3.6 + u * .3), -9.5 - u * 1.1, 2.9 - u * .2), 5, .45, .08), gelenk, .2)
        for j in range(4):
            y = -.5 + j * 1.6; B.add(chain([(sx * 2.2, y, 2.4), (sx * 5.2, y + .4, 4.4), (sx * 6.6, y + .8, .1)], [.35, .26, .08]), gelenk, .15)
    for k in range(8): B.add(cone((-9 + k * 1.1, 2 + (k % 3) * 1.5, .2), (-9 + k * 1.1, 2 + (k % 3) * 1.5, 1.4 + (k % 2)), .5, .03), diamant, .1)
    human(B, 8, -7)
    return B

def b_gliese():
    B = Boss("gliese", "Sturmrochen", "Gliese 667 Cc", "Gleitet durch die Gewitterstürme. Über seine Flügel laufen Blitze, sein Schwanz peitscht Staub auf.",
             (.38, .4, .42), ((.03, .04, .07), (.3, .36, .48)), sun=(.4, -.5, .7), cam=((10, -17, 5), (0, 0, 9.2), 56), size=20)
    haut, bauch, blitz, auge = M("#2e3a4a", .6), M("#c8d4e0", .3), M("#7fe8ff", .3, 8), M("#ffe066", .6, 7)
    def wing(P):
        q = P - v3(0, 0, 10); x = np.abs(q[:, 0]); th = .55 * np.clip(1 - x / 11, 0, 1) ** .7 + .05
        prof = np.clip(1 - (x / 11) ** 2, 0, 1); yl = 5.6 * prof - 3.4 * (x / 11); y0 = -3.2 + 2.6 * (x / 11) ** 1.5
        dy = np.maximum(y0 - q[:, 1], q[:, 1] - (y0 + yl)); dz = np.abs(q[:, 2] - .6 * (x / 11) ** 2) - th
        d = np.maximum(np.maximum(dy, dz), x - 11); return d * .7
    B.add(wing, haut, .3)
    B.add(ell((0, -.6, 10.1), (2.6, 3.8, 1.0)), haut, .6)
    B.add(ell((0, -.6, 9.6), (2.2, 3.2, .6)), bauch, .5)
    B.add(curve(lambda u: (math.sin(u * 4) * 1.2, 3 + u * 12, 10 - u * 5 + math.sin(u * 3) * 1.5), 10, .5, .05), haut, .2)
    for sx in (-1, 1):
        B.add(sph((sx * 1.1, -4.0, 10.6), .3), auge, .03)
        B.add(curve(lambda u, sx=sx: (sx * (1.3 + u * .4), -4.0 - u * 1.8, 9.8 - u * .5), 4, .35, .1), haut, .1)
        for j in range(4):
            pts = [(sx * (2 + j * 2.2), -1.5 + j * .4, 10.45 + .02 * j * j), (sx * (3 + j * 2.2), -.4 + j * .5, 10.5 + .02 * j * j), (sx * (2.4 + j * 2.2), .8 + j * .3, 10.48 + .02 * j * j)]
            B.add(chain(pts, [.09, .07, .05]), blitz, .02)
    human(B, 5, -6)
    return B

def b_poltergeist():
    B = Boss("poltergeist", "Geisterkoloss", "PSR B1257+12 (Poltergeist)", "Ein schwebender Koloss aus Pulsarlicht und Weltraumschrott. Ketten aus alten Satellitenringen schleifen hinter ihm her.",
             (.18, .18, .22), ((.01, .01, .02), (.06, .1, .12)), sun=(.4, -.6, .6), cam=((11, -24, 6), (0, 0, 9), 50), size=17)
    geist, kern, auge, ring, schrott = M("#9fe8d0", .5, .9), M("#e8fff6", .4, 4), M("#1a1d22", .9), M("#8a93a3", .8), M("#5a6070", .4)
    B.add(cone((0, 0, 14.0), (0, .6, 3.0), 3.4, 1.0), geist, 1.2, .3, .9)
    B.add(ell((0, -.4, 15.6), (2.4, 2.2, 2.6)), geist, 1.0, .1)                     # Kapuzenkopf
    B.add(ell((0, -2.0, 15.4), (1.6, .6, 1.8)), M("#0a1a16", .3), .3)              # Gesichtsöffnung
    for sx in (-1, 1):
        B.add(sph((sx * .65, -2.25, 15.7), .3), kern, .05)
        B.add(chain([(sx * 2.8, 0, 13.0), (sx * 6.0, -1.8, 11.0), (sx * 6.6, -3.6, 8.0)], [1.2, .9, .6]), geist, .8, .2)
        for j in range(3): B.add(cone((sx * 6.6, -3.6, 8.0), (sx * (6.2 + j * .5), -4.6 + j * .4, 6.4), .3, .06), geist, .2)
        for j in range(5): B.add(torus((sx * (3.5 + j * 1.3), 2 + j * .8, 9 - j * 1.7), .7, .15, rx=60 + j * 40), ring, .02)
    B.add(sph((0, -1.6, 11.0), 1.0), kern, .4)
    for k in range(10):
        a = k * 1.3; B.add(rbox((math.cos(a) * 5, math.sin(a) * 4 + 1, 4 + (k % 4) * 3.2), (.5, .35, .25), .08, rz=k * 40, rx=k * 25), schrott, .05)
    human(B, 6, -7)
    return B

ALL = {"moon": b_moon, "mars": b_mars, "europa": b_europa, "titan": b_titan, "io": b_io, "venus": b_venus, "ganymed": b_ganymed, "enceladus": b_enceladus, "triton": b_triton,
       "pluto": b_pluto, "eris": b_eris, "sedna": b_sedna, "proxima": b_proxima, "trappist": b_trappist, "kepler": b_kepler, "cancri": b_cancri, "gliese": b_gliese, "poltergeist": b_poltergeist}

# ================================================================ Export für Unity (Marching Cubes → OBJ mit Teilen)
def export_obj(B, key, out_dir, res=0.17, group="Monster"):
    """Fläche aus dem Distanzfeld (ohne Boden und Größen-Astronaut) als OBJ. Teile (Kopf, Arm_0 …) bleiben eigene Objekte zum Animieren.
    Farben: Leuchtteile → LC_glut, sonst die nächste Palettenfarbe aus lunar_models.MATS."""
    import lunar_models as LM
    from skimage import measure
    keep = [i for i, p in enumerate(B.parts) if p != "_ref"]
    items = [B.items[i] for i in keep]; parts = [B.parts[i] for i in keep]
    def field(P):
        d = None
        for f, mat, k, disp, dsc in items:
            di = f(P)
            if disp: di = di + disp * noise(P, dsc)
            if d is None: d = di
            else:
                h = np.clip(.5 + .5 * (di - d) / k, 0, 1); d = di * (1 - h) + d * h - k * h * (1 - h)
        return d
    g = np.mgrid[-14:14:res, -14:14:res, -0.5:24:res].astype(F); sh = g.shape[1:]; P = g.reshape(3, -1).T
    d = np.empty(len(P), F)
    for s0 in range(0, len(P), 400000): d[s0:s0 + 400000] = field(P[s0:s0 + 400000])
    vol = np.pad(d.reshape(sh), 1, constant_values=1.0)  # 03.12.: Rand auffüllen – sonst offene Löcher am Boden (Boss wirkte innen hohl)
    verts, faces, normals, _ = measure.marching_cubes(vol, 0.0, spacing=(res, res, res), gradient_direction='ascent')
    fn = np.cross(verts[faces[:, 1]] - verts[faces[:, 0]], verts[faces[:, 2]] - verts[faces[:, 0]])
    if (fn * normals[faces[:, 0]]).sum(1).mean() < 0: faces = faces[:, [0, 2, 1]]  # gegen den Uhrzeigersinn nach außen
    verts = verts + np.array([-14 - res, -14 - res, -0.5 - res], F)
    # 03.12.: Umgebungsverdeckung je Punkt (Falten und Ritzen dunkler) – gibt den Modellen im Spiel Tiefe wie in den Konzeptbildern
    nn = normals / np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-6); ao = np.zeros(len(verts), F)
    for dk in (.25, .6, 1.2):
        q = (verts + nn * dk).astype(F); fv = np.empty(len(q), F)
        for s0 in range(0, len(q), 200000): fv[s0:s0 + 200000] = field(q[s0:s0 + 200000])
        ao += np.clip(fv / dk, 0, 1)
    ao /= 3
    import scipy.sparse as sp  # Verdeckung über Nachbarpunkte glätten, damit keine Flecken entstehen
    ii = np.concatenate([faces[:, 0], faces[:, 1], faces[:, 2], faces[:, 1], faces[:, 2], faces[:, 0]]); jj = np.concatenate([faces[:, 1], faces[:, 2], faces[:, 0], faces[:, 0], faces[:, 1], faces[:, 2]])
    Adj = sp.coo_matrix((np.ones(len(ii), F), (ii, jj)), shape=(len(verts), len(verts))).tocsr(); deg = np.asarray(Adj.sum(1)).ravel() + 1
    for _ in range(4): ao = (Adj @ ao + ao) / deg
    # 03.12.: Farbe je Punkt bestimmen und über Nachbarn glätten – keine fleckigen Übergänge zwischen ähnlich nahen Teilen
    dv = np.stack([it[0](verts.astype(F)) for it in items]); oh = np.zeros((len(verts), len(items)), F); oh[np.arange(len(verts)), dv.argmin(0)] = 1
    for _ in range(3): oh = (Adj @ oh + oh) / deg[:, None]
    vlab = oh.argmax(1); near = np.array([np.bincount(vlab[f3], minlength=len(items)).argmax() for f3 in faces])
    pal = {k: (np.array(LM._srgb(v[0])), v[3]) for k, v in LM.MATS.items()} if hasattr(LM, "_srgb") else {}
    def palname(mat):  # 02.12.: exakte Farben statt Palette – Name trägt Farbe, Leuchten (×10) und Glanz (×100); LcKit.Remap liest das
        col = np.clip(mat[0] ** (1 / 2.2), 0, 1); h = "".join("%02x" % int(round(float(v) * 255)) for v in col)
        return "B_%s_%d_%d" % (h, int(round(mat[2] * 10)), int(round(mat[1] * 100)))
    mats = [palname(it[1]) for it in items]
    lines = ["# Lunar Cleanup Tycoon – Boss %s (aus bosse.py, Marching Cubes)" % key, "# Y oben, Vorderseite +Z, 1 Einheit = 1 m", "mtllib materialien.mtl"]
    vbase = 0
    for pn in sorted(set(parts)):
        fi = np.nonzero(np.array([parts[n] for n in near]) == pn)[0]
        if len(fi) == 0: continue
        F_ = faces[fi]; used = np.unique(F_); remap = {int(u): i for i, u in enumerate(used)}
        lines.append("o %s_%s" % (key, pn))
        for u in used:
            x, y, z = verts[u]; lines.append("v %.4f %.4f %.4f" % LM._conv((float(x), float(y), float(z))))
        for u in used:
            nx, ny, nz = normals[u]; lines.append("vn %.4f %.4f %.4f" % LM._conv((float(nx), float(ny), float(nz))))
        bym = {}
        for t, f3 in zip(fi, F_):
            lv = float(ao[f3].mean()); k = 1.0 if lv > .5 else .72  # nur tiefe Falten dunkler
            it = items[near[t]][1]; bym.setdefault(palname((it[0] * k ** 2.2, it[1], it[2])) if it[2] < .5 else mats[near[t]], []).append(f3)
        for mname, fl in bym.items():
            lines.append("usemtl " + mname)
            for a, b, c in fl:
                A, Bv, C = vbase + remap[int(a)] + 1, vbase + remap[int(b)] + 1, vbase + remap[int(c)] + 1
                lines.append("f %d//%d %d//%d %d//%d" % (A, A, Bv, Bv, C, C))
        vbase += len(used)
    os.makedirs(out_dir, exist_ok=True)
    open(os.path.join(out_dir, key + ".obj"), "w").write("\n".join(lines) + "\n")
    print(key, len(verts), "Punkte,", len(faces), "Dreiecke")


if __name__ == "__main__":
    if len(sys.argv) > 2 and sys.argv[1] == "obj":  # python3 bosse.py obj mars rostgolem
        export_obj(ALL[sys.argv[2]](), sys.argv[3], "/tmp/boss_obj", res=float(sys.argv[4]) if len(sys.argv) > 4 else 0.17); sys.exit()
    os.makedirs("bilder", exist_ok=True)
    keys = sys.argv[1:] or list(ALL)
    for k in keys:
        B = ALL[k](); im = render(B, int(os.environ.get("W", 900)), int(os.environ.get("H", 760))); caption(im, B).save("bilder/boss_%s.jpg" % k, quality=90)
