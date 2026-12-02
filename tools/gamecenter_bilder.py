import math, csv
from PIL import Image, ImageDraw, ImageFilter
S = 2048; C = S // 2
FONT = "/mnt/user-data/uploads/Lunar Cleanup Tycoon/Assets/Resources/Fonts/Oxanium-Bold.ttf"
TIER = {"b": ((205,127,50),(122,66,22),(244,190,130)), "s": ((196,204,216),(110,118,132),(248,250,255)), "g": ((227,179,65),(140,98,18),(255,236,160))}
INK = (14, 20, 36)
def medal(tier):
    im = Image.new("RGB", (S, S), (7, 11, 22)); d = ImageDraw.Draw(im)
    for r in range(C, 0, -8):  # sanfter Hintergrund
        t = r / C; col = tuple(int(a * (1 - t) + b * t) for a, b in zip((22, 32, 58), (7, 11, 22))); d.ellipse([C - r, C - r, C + r, C + r], fill=col)
    base, dark, light = TIER[tier] if tier in TIER else ((111,242,210),(30,110,96),(200,255,240))
    R = int(S * .43)
    for i in range(R, 0, -6):  # Metall-Verlauf
        t = i / R; col = tuple(int(l * (1 - t) ** .5 * .0 + (b * (1 - abs(t - .55)) + dk * abs(t - .55))) for l, b, dk in zip(light, base, dark))
        d.ellipse([C - i - int(S*.03*(1-t)), C - i - int(S*.05*(1-t)), C + i - int(S*.03*(1-t)), C + i - int(S*.05*(1-t))], fill=col)
    d.ellipse([C - R, C - R, C + R, C + R], outline=dark, width=int(S * .018))
    Ri = int(R * .78); d.ellipse([C - Ri, C - Ri, C + Ri, C + Ri], fill=INK, outline=light, width=int(S * .012))
    for k in range(24):  # Kerben am Rand
        a = k / 24 * 2 * math.pi; x0, y0 = C + math.cos(a) * R * .86, C + math.sin(a) * R * .86; x1, y1 = C + math.cos(a) * R * .95, C + math.sin(a) * R * .95
        d.line([x0, y0, x1, y1], fill=dark, width=int(S * .01))
    return im, d, light
W = (233, 238, 248); M = (111, 242, 210); A = (255, 191, 77)
def U(v): return int(v * S / 1024)
def rr(d, b, r, **k): d.rounded_rectangle([U(x) for x in b], radius=U(r), **k)
def line(d, pts, w, col=W): d.line([U(p) for xy in pts for p in xy], fill=col, width=U(w), joint="curve")
def ell(d, b, **k): d.ellipse([U(x) for x in b], **k)
def poly(d, pts, **k): d.polygon([(U(x), U(y)) for x, y in pts], **k)
def check(d, x, y, s, col=M): line(d, [(x - s, y), (x - s * .3, y + s * .7), (x + s, y - s * .8)], s * .35, col)
def vehicle(d, x, y, s, col=W):
    rr(d, [x - s, y - s * .45, x + s, y + s * .25], s * .15, fill=col); rr(d, [x - s * .45, y - s * .8, x + s * .35, y - s * .4], s * .1, fill=col)
    for wx in (-.6, .6): ell(d, [x + wx * s - s * .27, y + s * .05, x + wx * s + s * .27, y + s * .59], fill=INK, outline=col, width=U(s * .1))
def drone(d, x, y, s, col=W):
    rr(d, [x - s * .35, y - s * .2, x + s * .35, y + s * .2], s * .1, fill=col)
    for sx in (-1, 1):
        line(d, [(x, y), (x + sx * s * .8, y - s * .35)], s * .09, col); ell(d, [x + sx * s * .8 - s * .35, y - s * .43, x + sx * s * .8 + s * .35, y - s * .27], fill=col)
def planet(d, x, y, r, col=W):
    ell(d, [x - r, y - r, x + r, y + r], fill=col); d.arc([U(x - r * 1.6), U(y - r * .45), U(x + r * 1.6), U(y + r * .45)], 200, 340, fill=M, width=U(r * .14))
def icon(key, d):
    x, y = 512, 512
    if key == "cells":
        for i in range(3):
            for j in range(3): rr(d, [392 + i * 84, 392 + j * 84, 464 + i * 84, 464 + j * 84], 14, fill=M if (i + j) % 2 == 0 else W)
    elif key == "hand":
        rr(d, [430, 330, 470, 520], 18, fill=W); rr(d, [380, 510, 520, 580], 20, fill=M)
        for k in range(3): d.arc([U(540), U(420 + k * 40), U(680), U(560 + k * 40)], 200, 330, fill=W, width=U(18))
    elif key == "unload":
        poly(d, [(410, 460), (614, 460), (590, 650), (434, 650)], fill=W); line(d, [(512, 330), (512, 430)], 30, M); poly(d, [(470, 410), (554, 410), (512, 460)], fill=M)
    elif key == "combo":
        for k in range(3): line(d, [(380 + k * 90, 420), (450 + k * 90, 512), (380 + k * 90, 604)], 34, M if k == 2 else W)
    elif key == "meteor":
        for k in range(3): line(d, [(380 + k * 40, 380 - k * 10), (520, 520)], 18, A)
        ell(d, [480, 480, 640, 640], fill=W); ell(d, [520, 520, 560, 560], fill=(170, 180, 200))
    elif key == "reach":
        planet(d, 470, 540, 100); line(d, [(560, 420), (650, 330)], 26, M); poly(d, [(620, 320), (670, 310), (660, 360)], fill=M)
    elif key == "done":
        planet(d, 490, 520, 120); check(d, 600, 600, 60)
    elif key == "stage":
        for k in range(3): rr(d, [380 + k * 96, 600 - (k + 1) * 80, 460 + k * 96, 620], 12, fill=M if k == 2 else W)
    elif key == "expand":
        rr(d, [452, 452, 572, 572], 16, fill=W)
        for a in range(4):
            dx, dy = [(1, 0), (-1, 0), (0, 1), (0, -1)][a]; line(d, [(512 + dx * 100, 512 + dy * 100), (512 + dx * 180, 512 + dy * 180)], 24, M)
    elif key == "fleet":
        vehicle(d, 430, 470, 70, (170, 180, 200)); vehicle(d, 590, 470, 70, (170, 180, 200)); vehicle(d, 510, 580, 90)
    elif key == "vlvl":
        vehicle(d, 480, 560, 110); line(d, [(640, 560), (640, 380)], 30, M); poly(d, [(595, 400), (685, 400), (640, 340)], fill=M)
    elif key == "lifts":
        drone(d, 512, 450, 140); line(d, [(512, 490), (512, 560)], 10); rr(d, [462, 560, 562, 640], 12, fill=A)
    elif key == "air":
        drone(d, 512, 430, 170); line(d, [(470, 480), (440, 580)], 10); line(d, [(554, 480), (584, 580)], 10); rr(d, [410, 580, 614, 650], 14, fill=A)
    elif key == "bricks":
        for j in range(4):
            for i in range(3): rr(d, [360 + i * 104 + (52 if j % 2 else 0), 400 + j * 62, 452 + i * 104 + (52 if j % 2 else 0), 452 + j * 62], 8, fill=W if (i + j) % 2 else (200, 160, 120))
    elif key == "barren":
        for j, (ox, oy) in enumerate([(-70, 40), (70, 40), (0, -40)]): poly(d, [(x + ox - 90, y + oy + 50), (x + ox + 90, y + oy + 50), (x + ox + 60, y + oy - 30), (x + ox - 60, y + oy - 30)], fill=A if j == 2 else W)
    elif key == "rockets":
        poly(d, [(512, 330), (570, 430), (570, 600), (454, 600), (454, 430)], fill=W); ell(d, [487, 440, 537, 490], fill=M)
        poly(d, [(454, 540), (400, 630), (454, 610)], fill=M); poly(d, [(570, 540), (624, 630), (570, 610)], fill=M); poly(d, [(480, 600), (544, 600), (512, 690)], fill=A)
    elif key == "earned":
        for k in range(4): ell(d, [400, 560 - k * 50, 624, 640 - k * 50], fill=A, outline=INK, width=U(10))
    elif key == "sold":
        rr(d, [400, 470, 580, 630], 14, fill=W); line(d, [(400, 540), (580, 540)], 10, INK); line(d, [(560, 450), (650, 360)], 26, M); poly(d, [(615, 350), (665, 345), (660, 395)], fill=M)
    elif key == "finds":
        ell(d, [400, 400, 580, 580], outline=W, width=U(34)); line(d, [(560, 560), (650, 650)], 44, W)
    elif key == "albums":
        rr(d, [380, 380, 560, 640], 16, fill=(170, 180, 200)); rr(d, [450, 400, 640, 660], 16, fill=W); rr(d, [490, 450, 600, 540], 10, fill=M)
    elif key == "wonders":
        poly(d, [(360, 512), (440, 440), (584, 440), (664, 512), (584, 584), (440, 584)], fill=W); ell(d, [452, 452, 572, 572], fill=M); ell(d, [492, 492, 532, 532], fill=INK)
    elif key in ("flags", "allflags"):
        n = 1 if key == "flags" else 3
        for k in range(n):
            ox = 0 if n == 1 else (k - 1) * 110
            line(d, [(450 + ox, 360), (450 + ox, 660)], 16); poly(d, [(458 + ox, 370), (600 + ox if n == 1 else 540 + ox, 410), (458 + ox, 450)], fill=M if k != 1 else A)
    elif key == "crystals":
        for ox, h, col in ((-80, 180, W), (0, 260, M), (80, 200, W)): poly(d, [(512 + ox - 40, 640), (512 + ox - 40, 640 - h + 50), (512 + ox, 640 - h), (512 + ox + 40, 640 - h + 50), (512 + ox + 40, 640)], fill=col)
    elif key == "wrecks":
        rr(d, [470, 450, 554, 574], 12, fill=W); rr(d, [330, 480, 450, 544], 6, fill=M); rr(d, [574, 480, 694, 544], 6, fill=M); line(d, [(512, 450), (540, 380)], 10); ell(d, [520, 350, 570, 400], fill=A)
    elif key == "storms":
        poly(d, [(540, 330), (440, 530), (510, 530), (470, 690), (600, 470), (530, 470), (590, 330)], fill=A)
    elif key == "geysers":
        poly(d, [(470, 660), (490, 420), (534, 420), (554, 660)], fill=W)
        for dx, dy in ((-60, 380), (0, 330), (60, 380), (-30, 300), (30, 300)): ell(d, [512 + dx - 22, dy - 22, 512 + dx + 22, dy + 22], fill=M)
    elif key == "reset":
        d.arc([U(392), U(392), U(632), U(632)], 40, 330, fill=M, width=U(36)); poly(d, [(600, 400), (660, 470), (580, 480)], fill=M)
    elif key == "daily":
        rr(d, [380, 400, 644, 640], 20, fill=W); rr(d, [380, 400, 644, 470], 20, fill=M); check(d, 512, 560, 60, INK)
    elif key == "night":
        ell(d, [400, 390, 630, 620], fill=W); ell(d, [460, 360, 680, 580], fill=INK)
    else:  # Geschichts-Erfolge: verborgenes Zeichen – Ringe und Route
        for r, col in ((180, M), (120, W), (60, M)): ell(d, [x - r, y - r, x + r, y + r], outline=col, width=U(16))
        pts = [(x + math.cos(a) * 150, y + math.sin(a) * 150) for a in (0.3, 1.9, 3.4, 4.6)]
        line(d, pts, 10, A)
        for px, py in pts: ell(d, [px - 22, py - 22, px + 22, py + 22], fill=A)
rows = list(csv.DictReader(open("/home/claude/lunar-cleanup-tycoon/docs/gamecenter_erfolge.csv", encoding="utf-8"), delimiter=";"))
for r in rows:
    parts = r["id"].split("."); story = parts[3] == "story"; key = parts[4] if not story else "story"; tier = parts[5] if not story else "x"
    im, d, light = medal(tier); icon(key, d)
    im = im.resize((1024, 1024), Image.LANCZOS); im.save("/tmp/gc/out/%s.png" % r["id"], optimize=True)
print(len(rows))
