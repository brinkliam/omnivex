"""Harrowgate: houses, shops, towers, works and the fort. World units, base y = 0, fronts face -z.
paint = 1 walls take the instance tint, paint2 = 1 roofs/trim take the second tint."""
from kit import *

M, TINT = {}, {}


def model(f):
    M[f.__name__] = f
    return f


W1 = 0xFFFFFF


def pathway(w, d, z): return Mesh.join([rbox((((i * 37) % 5 - 2) * 0.06, 0.05, z - i * 0.62), (w, 0.1, 0.5), 0.04, 0xE2D6C4 if i % 2 else 0xD2C4B0) for i in range(int(d / 0.62))])


def flowerbox(x, y, z, w=1.2):
    return rbox((x, y, z - 0.18), (w, 0.24, 0.34), 0.05, 0x9A5B34) + Mesh.join([ball((x + (i - 2) * w * 0.19, y + 0.2, z - 0.2), 0.15, [0xFF5A7A, 0xFFD23C, 0xFF8AC8, 0xFFFFFF, 0xFF7A3C][i], 0) for i in range(5)]) + Mesh.join([ball((x + (i - 1.5) * w * 0.24, y + 0.12, z - 0.24), 0.14, 0x55B34A, 0) for i in range(4)])


def bushy(x, z, r=0.6, col=0x58B24C): return blob([E((0, r * 0.55, 0), (r, r * 0.75, r), col), E((r * 0.7, r * 0.4, r * 0.1), r * 0.62, col), E((-r * 0.65, r * 0.42, -r * 0.1), r * 0.66, col)], r * 0.1, 9, bump=lambda p: (noise3(p, 5 / r, 1) - 0.5) * r * 0.16).tint(0xA6E07A, lambda p, n: smooth(0.2, 0.95, n[:, 1]) * 0.7).at(x, 0, z)


def gable2(c, w, d, h, over, rows, along='x', col=0xFFFFFF, wallpaint=1.0):
    """Gable whose tiles take tint 2 and whose end walls take tint 1; trim stays white."""
    L, D = (w, d) if along == 'x' else (d, w); run = D / 2 + over; ang = math.degrees(math.atan2(h, D / 2)); sl = math.hypot(run, h * run / (D / 2)); P = []
    for s in (-1, 1):
        for i in range(rows):
            t = (i + 0.5) / rows; k = 0.9 + 0.1 * ((i * 7) % 3) / 2; P.append(rbox((0, 0, 0), (L + over * 2, 0.17, sl / rows * 1.16), 0.05, (k, k, k)).rot(s * (ang - 3), 0, 0).at(0, h - h * run / (D / 2) * t + 0.06, s * run * t).mask(paint2=1.0))
        tri = np.array([[s * L / 2, 0, -D / 2], [s * L / 2, 0, D / 2], [s * L / 2, h, 0]]); P.append(Mesh(tri, np.tile([s, 0, 0.0], (3, 1)), [(0, 1, 2)]).col(0xFFFFFF).fix().mask(paint=wallpaint))
        for q in (-1, 1): P.append(tube([(s * (L / 2 + over), h * (1 - run / (D / 2)) - 0.02, q * run), (s * (L / 2 + over), h + 0.02, 0)], 0.1, 0xFFFFFF, 5, caps=False))
    P.append(tube([(-L / 2 - over, h + 0.13, 0), (L / 2 + over, h + 0.13, 0)], 0.17, 0xFFFFFF, 7).mask(paint2=1.0)); m = Mesh.join(P)
    if along != 'x': m = m.rot(0, 90, 0)
    return m.at(*c)


@model
def house_a():
    b = gbox((0, 1.6, 0.2), (7.4, 3.2, 6.2), W1, n=(3, 3, 3)).mask(paint=1.0); f = rbox((0, 0.15, 0.2), (7.7, 0.32, 6.5), 0.05, 0x9A92A0)
    p = [b, f, gable2((0, 3.2, 0.2), 7.4, 6.2, 2.5, 0.55, 6), door((-1.7, 0.3, -2.9), 1.15, 2.05, 0x3C8AE0), windows(3.8, 0, 1.1, 2.7, 2, 0, 1, 1.05, 1.15, 3, 0.5, cx=1.75, cz=-2.9), windows(7.4, 5.0, 1.1, 2.7, 0, 2, 1, 1.05, 1.15, 5, 0.4, cz=0.2), flowerbox(0.8, 0.98, -2.95), flowerbox(2.7, 0.98, -2.95), chimney((2.2, 4.0, 1.2), 2.4)]
    p += [rbox((-1.7, 2.75, -3.45), (2.1, 0.16, 1.3), 0.05, W1).mask(paint2=1.0), tube([(-2.55, 0.3, -3.95), (-2.55, 2.7, -3.95)], 0.08, W1, 6), tube([(-0.85, 0.3, -3.95), (-0.85, 2.7, -3.95)], 0.08, W1, 6), rbox((-1.7, 0.18, -3.5), (2.2, 0.3, 1.4), 0.05, 0xD8CCBC), pathway(1.1, 1.0, -4.4), bushy(3.2, -3.5, 0.55), bushy(-3.4, -3.35, 0.5), bushy(4.1, 1.5, 0.6)]
    return Mesh.join(p).ao(0.9, 44, ground=0)


@model
def house_b():
    """Family home with a garage wing and a dormer."""
    p = [gbox((-1.3, 1.7, 0.4), (5.6, 3.4, 6.4), W1, n=(3, 3, 3)).mask(paint=1.0), gbox((2.9, 1.3, -0.4), (3.2, 2.6, 5.6), W1, n=(2, 3, 3)).mask(paint=1.0), gable2((-1.3, 3.4, 0.4), 5.6, 6.4, 2.3, 0.5, 6), gable2((2.9, 2.6, -0.4), 3.2, 5.6, 1.3, 0.4, 4, along='z')]
    p += [rbox((2.9, 1.0, -3.25), (2.5, 1.9, 0.1), 0.03, 0xF4F0E8)] + [quads([(2.9, 0.35 + i * 0.45, -3.32)], (0, 0, -1), 1.15, 0.17, 0xD6D0C6) for i in range(4)] + [box((2.9, 0.03, -4.3), (2.6, 0.06, 2.0), 0xB4AEB8)]
    p += [door((-2.6, 0.2, -2.8), 1.1, 2.0, 0xE8503A), windows(2.8, 0, 1.1, 2.8, 1, 0, 1, 1.7, 1.25, 2, 0.8, cx=-0.4, cz=-2.8), flowerbox(-0.4, 0.98, -2.85, 1.8), windows(5.6, 5.6, 1.1, 2.8, 0, 2, 1, 1.0, 1.15, 8, 0.4, cx=-1.3, cz=0.6), rbox((-2.6, 0.12, -3.3), (1.8, 0.24, 1.1), 0.05, 0xD8CCBC), pathway(1.1, 1.1, -4.1)]
    p += [gbox((-1.3, 4.35, -1.5), (1.7, 1.3, 1.6), W1, n=(1, 1, 1)).mask(paint=1.0), gable2((-1.3, 5.0, -1.5), 1.7, 1.9, 0.75, 0.22, 3, along='z'), windows(1.7, 0, 3.9, 4.9, 1, 0, 1, 0.85, 0.75, 1, 1.0, cx=-1.3, cz=-2.3), chimney((-3.2, 4.0, 1.7), 2.1, 0xC8695A), bushy(0.9, -3.3, 0.5), bushy(-3.9, -3.2, 0.5, 0x6CBF54)]
    return Mesh.join(p).ao(0.9, 44, ground=0)


@model
def house_c():
    """Tall Victorian: front gable, round turret, wrap porch."""
    p = [gbox((0.7, 2.4, 0.5), (5.2, 4.8, 6.0), W1, n=(3, 4, 3)).mask(paint=1.0), gable2((0.7, 4.8, 0.5), 5.2, 6.0, 2.3, 0.45, 6, along='z'), lathe([(1.45, 0), (1.45, 5.4)], 14, W1).at(-2.5, 0, -1.6).mask(paint=1.0), lathe([(1.75, 5.3), (1.55, 5.45), (0.75, 7.0), (0.0, 8.3)], 14, W1).at(-2.5, 0, -1.6).mask(paint2=1.0), ball((-2.5, 8.35, -1.6), 0.2, 0xFFD23C, 1), lathe([(1.55, 2.6), (1.55, 2.85)], 14, 0xFFFFFF).at(-2.5, 0, -1.6)]
    for a in (150, 185, 220):
        n = np.array([math.sin(math.radians(a)), 0, math.cos(math.radians(a))])
        for y in (1.5, 4.1): p += [quads([np.array([-2.5, y, -1.6]) + n * 1.47], n, 0.42, 0.72, 0xFFFFFF), quads([np.array([-2.5, y, -1.6]) + n * 1.5], n, 0.33, 0.62, WARM if (a + y * 10) % 3 > 1 else SKY, WARM if (a + y * 10) % 3 > 1 else DEEP, glow=0.8 if (a + y * 10) % 3 > 1 else 0, gloss=1)]
    p += [door((0.4, 0.3, -2.5), 1.15, 2.05, 0x3CA86A), windows(1.6, 0, 1.1, 2.7, 1, 0, 1, 1.1, 1.2, 4, 0.7, cx=2.2, cz=-2.5), windows(5.0, 0, 3.4, 4.7, 2, 0, 1, 1.0, 1.1, 6, 0.6, cx=0.9, cz=-2.5), disc((0.7, 5.75, -2.53), 0.52, 0xFFFFFF, 14, (0, 0, -1)), disc((0.7, 5.75, -2.56), 0.4, WARM, 14, (0, 0, -1)).mask(glow=0.8), windows(5.2, 5.0, 1.0, 4.6, 0, 2, 2, 0.95, 1.1, 7, 0.4, cx=0.7, cz=0.7)]
    p += [rbox((1.2, 2.75, -3.3), (4.3, 0.18, 1.8), 0.05, W1).mask(paint2=1.0), rbox((1.2, 0.16, -3.3), (4.4, 0.3, 1.8), 0.05, 0xD8CCBC)] + [tube([(x, 0.3, -4.05), (x, 2.7, -4.05)], 0.09, W1, 6) for x in (-0.75, 0.9, 3.15)] + [rbox((2.05, 0.85, -4.05), (2.1, 0.1, 0.1), 0.02, W1)] + [box((1.2 + i * 0.35, 0.58, -4.05), (0.07, 0.5, 0.07), W1) for i in range(6)] + [bushy(-3.2, -3.4, 0.55), chimney((2.2, 5.2, 2.0), 2.0)]
    return Mesh.join(p).ao(0.9, 48, ground=0)


@model
def barn():
    p = [gbox((0, 1.9, 0), (7.0, 3.8, 7.4), 0xD8403A, n=(3, 3, 3)), gable((0, 3.8, 0), 7.0, 7.4, 2.6, 0.5, 0x8A93A8, 6, wall=0xD8403A, along='z'), quads([(0, 1.5, -3.76)], (0, 0, -1), 1.5, 1.5, 0xFFFFFF), quads([(0, 1.5, -3.8)], (0, 0, -1), 1.35, 1.36, 0xB82E2A)] + [tube([(-1.35, 0.15, -3.86), (1.35, 2.85, -3.86)], 0.09, W1, 4), tube([(1.35, 0.15, -3.86), (-1.35, 2.85, -3.86)], 0.09, W1, 4), disc((0, 4.75, -3.76), 0.55, 0xFFFFFF, 12, (0, 0, -1)), disc((0, 4.75, -3.8), 0.42, 0x5A2A24, 12, (0, 0, -1))]
    p += [lathe([(1.35, 0), (1.35, 5.2), (1.2, 5.9), (0.7, 6.5), (0, 6.7)], 16, cols=[0xE8ECF4, 0xB8C4D8, 0xB8C4D8, 0xB8C4D8]).at(4.4, 0, 1.2)] + [tube([(4.4 + math.cos(a) * 1.37, y, 1.2 + math.sin(a) * 1.37) for a in np.linspace(0, 2 * np.pi, 17)], 0.05, 0x8A93A8, 4, caps=False) for y in (1.3, 2.6, 3.9, 5.2)] + [rbox((-3.0, 0.45, -4.4), (1.3, 0.9, 0.9), 0.2, 0xF2C84A), rbox((-1.9, 0.45, -4.6), (1.3, 0.9, 0.9), 0.2, 0xE8B83A)]
    return Mesh.join(p).ao(0.9, 44, ground=0)


# ------------------------------------------------------------------ shops with giant food on the roof

def shop(w, d, h, wall, a, b, nm, seed, sign=0xFF4F7A, roofc=0xCFC8D4):
    p = [gbox((0, h / 2, 0), (w, h, d), wall, top=roofc, n=(4, 4, 3)), parapet(w + 0.3, d + 0.3, h, 0.55, 0.35, 0xFFF6E8), quads([(w * 0.17, 1.45, -d / 2 - 0.04)], (0, 0, -1), w * 0.29, 1.12, 0xFFFFFF), quads([(w * 0.17, 1.45, -d / 2 - 0.08)], (0, 0, -1), w * 0.27, 1.0, 0xFFE9B0, 0xFFC86A, glow=0.6, gloss=1), door((-w * 0.31, 0.1, -d / 2), 1.4, 2.3, sign), awning((0, 3.15, -d / 2 - 0.05), w * 0.94, 1.5, 0.75, a, b, 9), windows(w, d, 3.6, h - 0.2, 0, 3, 1, 1.2, 1.1, seed, 0.5), windows(w, d, 0.7, 2.9, 0, 3, 1, 1.2, 1.3, seed + 1, 0.5)]
    p += [Mesh.join([ball((x, 1.0 + 0.1 * math.sin(x * 5), -d / 2 - 0.1), 0.2, [0xFF6A8A, 0xFFD23C, 0x7AD86A, 0xFF9A4A][i % 4], 1) for i, x in enumerate(np.linspace(w * -0.05, w * 0.4, 7))]), rbox((0, 0.08, -d / 2 - 0.5), (w, 0.16, 1.1), 0.05, 0xD8D0DC), ac((w * 0.3, h, d * 0.28), 1.0), rbox((0, h - 0.75, -d / 2 - 0.12), (w * 0.8, 1.0, 0.24), 0.1, sign), text(nm, (0, h - 0.75, -d / 2 - 0.26), 0.17, 0xFFFFFF, glow=0.9)]
    return Mesh.join(p)


@model
def shop_burger():
    y = 6.0; s = shop(11, 9.6, y, 0xFF8A5C, 0xE8283A, 0xFFF6E8, "BURGER", 3, 0xE8283A); r = 2.5; o = (0.2, y + 1.1, -0.6)
    b = lathe([(r * 0.92, 0), (r, 0.18), (r, 0.42), (r * 0.94, 0.55)], 24, 0xE8A04A, hard=False) + lathe([(r * 1.02, 0.55), (r * 1.08, 0.75), (r * 1.02, 0.98)], 24, 0x6A3420, hard=False) + slab([(-r, -r), (r, -r), (r, r), (-r, r)], 0.1, 0xFFC83A, plane='xz').rot(0, 45, 0).scale(0.8, 1, 0.8).at(0, 1.02, 0) + lathe([(r * 1.0, 1.08), (r * 1.03, 1.2), (r, 1.32)], 24, 0xE8384A, hard=False) + tube([(math.cos(a) * r * 1.04, 1.38 + 0.09 * math.sin(a * 11), math.sin(a) * r * 1.04) for a in np.linspace(0, 2 * np.pi, 67)], 0.14, 0x7AD84A, 5, caps=False) + lathe([(r, 1.48), (r * 1.02, 1.7), (r * 0.9, 2.3), (r * 0.6, 2.75), (0, 2.95)], 26, 0xF0A84E, hard=False) + Mesh.join([ball(np.array([q[0] * r * 0.98, 1.5 + q[1] * 1.45, q[2] * r * 0.98]), (0.14, 0.09, 0.14), 0xFFF3D0, 0) for q in fib(46) if q[1] > 0.3])
    return (s + b.mask(gloss=0.7).rot(-14, 0, 0).at(*o) + tube([(0, y, 0), (0, y + 1.3, 0)], 0.5, 0x8A8296, 8)).ao(0.8, 44, ground=0)


@model
def shop_donut():
    y = 5.6; s = shop(11, 9.6, y, 0x8AD8E8, 0xFF7AB8, 0xFFFFFF, "DONUTS", 5, 0xFF4F9A); t = blob([Tor((0, 0, 0), 1.75, 0.95, 0xE8A858)], 0.05, 26); up = lambda p: smooth(-0.05, 0.2, p[:, 1] + 0.16 * np.sin(np.arctan2(p[:, 2], p[:, 0]) * 9)); t = t.tint(0xFF7AB8, lambda p, n: up(p)); t.P += t.N * (up(t.P) * 0.07)[:, None]
    rs = np.random.RandomState(4); sp = []
    for i in range(34): a = rs.rand() * 6.28; f = rs.rand() * 1.9 + 0.62; n = np.array([math.cos(a) * math.cos(f), math.sin(f), math.sin(a) * math.cos(f)]); q = np.array([math.cos(a), 0, math.sin(a)]) * 1.75 + n * 1.02; e = np.cross(n, rs.randn(3)); e /= np.linalg.norm(e); sp.append(tube([q - e * 0.14, q + e * 0.14], 0.07, [0xFFFFFF, 0xFFE24A, 0x4AD8FF, 0x8CFF7A, 0xB06CFF][i % 5], 5))
    return (s + (t + Mesh.join(sp)).mask(gloss=0.9).rot(-52, 0, 0).at(0, y + 2.65, -0.2) + rbox((0, y + 0.4, 0.3), (2.4, 0.8, 1.2), 0.1, 0x8A8296)).ao(0.8, 44, ground=0)


@model
def shop_icecream():
    y = 5.4; s = shop(11, 9.6, y, 0xFFE08A, 0x4AC8B8, 0xFFFFFF, "ICE POP", 7, 0x2FB8A8)
    c = lathe([(0, -2.9), (1.15, 0.1), (1.25, 0.25), (1.15, 0.35)], 20, 0xE8A858, hard=False); g = np.sin(np.arctan2(c.P[:, 2], c.P[:, 0]) * 10 + c.P[:, 1] * 5); c = c.tint(0xB87838, (g > 0.6) * 0.6)
    b = blob([E((0, 0.75, 0), (1.3, 1.05, 1.3), 0xFF9AC0), E((0.05, 2.0, 0), (1.05, 0.92, 1.05), 0xFFF6E0), E((0, 3.0, 0), (0.78, 0.7, 0.78), 0x9AE8C8)] + [E((math.cos(a) * 1.05, 0.2 - 0.12 * math.sin(a * 3), math.sin(a) * 1.05), 0.34, 0xFF9AC0) for a in np.arange(7) * 0.8976], 0.06, 26)
    k = ball((0.1, 3.85, 0), 0.36, 0xE8283A, 2) + tube([(0.1, 4.1, 0), (0.25, 4.5, 0.05), (0.5, 4.7, 0.05)], 0.05, 0x4A8A3A, 5) + tube([(-0.6, 2.7, -0.2), (-1.4, 4.7, -0.4)], 0.17, 0xC87A3A, 8)
    return (s + (c + b + k).mask(gloss=0.85).rot(62, 0, 0).rot(0, 24, 0).scale(0.95).at(0.5, y + 1.75, -0.6)).ao(0.8, 46, ground=0)


# ------------------------------------------------------------------ apartments and towers

@model
def apartments():
    w, d, h = 13.4, 22.5, 13.2; p = [gbox((0, h / 2, 0), (w, h, d), 0xFFFFFF, top=0xB8AEC0, n=(4, 6, 6)).mask(paint=lambda q, n: (n[:, 1] < 0.5) * 1.0)]
    p += [box((0, y, 0), (w + 0.24, 0.26, d + 0.24), 0xFFF6E8) for y in (3.1, h - 0.15)] + [parapet(w + 0.3, d + 0.3, h, 0.6, 0.4, 0xFFF6E8), windows(w, d, 3.4, h - 0.4, 4, 7, 3, 1.35, 1.7, 11, 0.4, span=0.94), door((0, 0.1, -d / 2), 2.2, 2.5, 0x5A3A8A), awning((0, 3.0, -d / 2), 3.4, 1.3, 0.5, 0x5A3A8A, 0xFFE24A, 5), windows(w, d, 0.4, 2.9, 4, 7, 1, 1.5, 1.5, 13, 0.7, span=0.94, skip=lambda x, y, z: abs(x) < 2.2 and z < -d / 2 + 0.1)]
    for i, x in enumerate((-w * 0.36, w * 0.36)):   # balconies with washing and plants
        for j, y in enumerate((3.55, 6.65, 9.75)): p += [rbox((x, y, -d / 2 - 0.6), (2.6, 0.16, 1.2), 0.04, 0xFFF6E8), box((x, y + 0.5, -d / 2 - 1.15), (2.6, 0.08, 0.08), 0x4A4452)] + [box((x - 1.2 + k * 0.4, y + 0.27, -d / 2 - 1.15), (0.05, 0.5, 0.05), 0x4A4452) for k in range(7)] + [ball((x + (0.8 if (i + j) % 2 else -0.8), y + 0.3, -d / 2 - 0.8), 0.3, 0x5CB84C if j % 2 else 0xFF7AA0, 1)]
    p += [watertank((-3.6, h, 5.5), 1.5, 2.7), gbox((3.4, h + 1.1, 4.5), (3.2, 2.2, 3.2), 0xF2E6DA, top=0x9A8FA6, n=(1, 1, 1)), door((3.4, h, 2.9), 1.0, 1.7, 0x4A6AE0), ac((2.4, h, -0.6), 1.2), ac((4.4, h, -0.6), 1.2)]
    p += [rbox((-3.2, h + 0.25, -5.6), (5.2, 0.5, 6.4), 0.08, 0x9A5B34), rbox((-3.2, h + 0.44, -5.6), (4.9, 0.2, 6.1), 0.05, 0x6CC255)] + [bushy(x, z, 0.55, c).at(0, h + 0.45, 0) for x, z, c in ((-4.6, -7.4, 0x58B24C), (-2.2, -7.2, 0x7CC84C), (-4.4, -4.2, 0x7CC84C), (-1.9, -4.6, 0x58B24C))] + [tube([(1.0, h, -8.8), (1.0, h + 2.2, -8.8)], 0.07, 0x4A4452, 5), tube([(5.6, h, -8.8), (5.6, h + 2.2, -8.8)], 0.07, 0x4A4452, 5), tube([(1.0, h + 2.1, -8.8), (3.3, h + 1.85, -8.8), (5.6, h + 2.1, -8.8)], 0.03, 0xFFFFFF, 4)] + [rbox((1.6 + i * 0.85, h + 1.45, -8.8), (0.62, 0.8, 0.06), 0.02, c) for i, c in enumerate((0xFF5A7A, 0xFFFFFF, 0x4AA8FF, 0xFFD23C, 0x7AD86A))]
    return Mesh.join(p).ao(0.9, 48, ground=0)


@model
def tower_a():
    """Glass office tower with a stepped crown and a helipad."""
    w, h = 13.2, 25.0; p = [gbox((0, 1.7, 0), (w + 0.8, 3.4, w + 0.8), 0xE8E2F0, n=(3, 2, 3)), gbox((0, 3.4 + (h - 3.4) * 0.5, 0), (w, h - 3.4, w), 0xFFFFFF, top=0x9AA6C0, n=(4, 7, 4)).mask(paint=lambda q, n: (n[:, 1] < 0.5) * 1.0), bands(w, w, 3.6, h - 0.3, 9, 1.55, 3, 0.35, cells=7)]
    p += [rbox((s1 * w / 2, 3.4 + (h - 3.4) / 2, s2 * w / 2), (0.6, h - 3.4, 0.6), 0.1, 0xFFFFFF) for s1 in (-1, 1) for s2 in (-1, 1)] + [parapet(w + 0.4, w + 0.4, h, 0.6, 0.45, 0xFFFFFF), gbox((0, h + 1.6, 0.5), (w * 0.7, 3.2, w * 0.62), 0xFFFFFF, top=0x8A96B4, n=(2, 2, 2)).mask(paint=lambda q, n: (n[:, 1] < 0.5) * 1.0), bands(w * 0.7, w * 0.62, h + 0.4, h + 3.0, 1, 1.6, 4, 0.8, cz=0.5, cells=5), helipad((0, h + 3.2, 0.5), 3.6)]
    p += [windows(w + 0.8, w + 0.8, 0.4, 3.2, 3, 4, 1, 2.2, 2.0, 5, 0.8, skip=lambda x, y, z: abs(x) < 1.5 and z < -w / 2), door((0, 0, -w / 2 - 0.4), 2.6, 2.6, 0x3A4A7A), ac((-4.8, h, -4.6), 1.3), ac((-3.0, h, -4.7), 1.3), tube([(5.3, h, -4.6), (5.3, h + 6.0, -4.6)], [0.14, 0.05], 0xE8384A, 6), ball((5.3, h + 6.1, -4.6), 0.2, 0xFF3040, 1).mask(glow=1.0)]
    return Mesh.join(p).ao(0.8, 48, ground=0)


@model
def tower_b():
    """Art-deco skyscraper with a golden spire."""
    p = [gbox((0, 1.6, 0), (14, 3.2, 14), 0xF6E6CC, n=(3, 2, 3))]; y = 3.2
    for i, (w, hh) in enumerate(((13, 11.5), (10.4, 6.5), (7.4, 4.2), (4.6, 2.4))):
        p += [gbox((0, y + hh / 2, 0), (w, hh, w), 0xFFFFFF, top=0xE8D8B8, n=(4, 5, 4)).mask(paint=lambda q, n: (n[:, 1] < 0.5) * 1.0), rbox((0, y + hh, 0), (w + 0.35, 0.4, w + 0.35), 0.1, 0xFFE2A0)]; k = max(2, int(w / 2.1)); nf = max(1, int(hh / 2.2))
        p += [windows(w, w, y + 0.2, y + hh - 0.5, k, k, nf, 0.95, hh / nf * 0.66, 20 + i, 0.45, frame=None, span=0.9)] + [rbox((x, y + hh / 2, -w / 2 - 0.08), (0.3, hh + 0.7, 0.3), 0.06, 0xFFE8BC) for x in np.linspace(-w * 0.45, w * 0.45, k + 1)] + [rbox((s * (w / 2 + 0.08), y + hh / 2, z), (0.3, hh + 0.7, 0.3), 0.06, 0xFFE8BC) for s in (-1, 1) for z in np.linspace(-w * 0.45, w * 0.45, k + 1)]; y += hh
    p += [lathe([(1.9, 0), (1.75, 0.5), (1.2, 1.3), (0.6, 2.0), (0.22, 3.2), (0, 6.2)], 12, 0xFFC83A).at(0, y + 0.1, 0).mask(gloss=1.0), door((0, 0, -7), 2.6, 2.5, 0x8A5A2A), windows(14, 14, 0.5, 2.9, 5, 5, 1, 1.5, 1.7, 9, 0.9, skip=lambda x, yy, z: abs(x) < 1.4 and z < -6.9)] + [ball((sx * 5.9, 15.4, sz * 5.9), 0.42, 0xFFC83A, 2).mask(gloss=1.0) for sx in (-1, 1) for sz in (-1, 1)]
    return Mesh.join(p).ao(0.8, 52, ground=0)


# ------------------------------------------------------------------ civic, works, fort

@model
def hall():
    p = [rbox((0, 0.35, 0), (18, 0.7, 9.6), 0.06, 0xD8CCBE), rbox((0, 0.2, -4.9), (9.5, 0.4, 1.6), 0.05, 0xE6DCCE), gbox((0, 3.5, 0.6), (16.6, 5.8, 7.2), 0xFFF0DC, n=(5, 3, 3)), hip((0, 6.4, 0.6), 16.6, 7.2, 1.8, 0.5, 0x4A9A8A, 4, ridge=0.6), windows(16.6, 7.2, 1.2, 6.0, 7, 2, 2, 1.2, 1.5, 4, 0.5, cz=0.6, span=0.94, skip=lambda x, y, z: abs(x) < 3.0 and z < -2.9)]
    p += [slab([(-4.2, 0), (4.2, 0), (0, 1.9)], 1.6, 0xFFF6E8, 0.0, 0xE8DCC8).at(0, 6.3, -3.6), rbox((0, 6.1, -3.6), (8.8, 0.5, 2.0), 0.08, 0xFFF6E8)] + [lathe([(0.52, 0), (0.42, 0.15), (0.36, 0.3), (0.33, 4.7), (0.46, 4.95), (0.52, 5.15)], 12, 0xFFFFFF, hard=False).at(x, 0.7, -4.1) for x in (-3.5, -1.2, 1.2, 3.5)] + [door((0, 0.7, -3.0), 2.0, 3.2, 0x8A4A24)]
    p += [gbox((0, 9.3, 0.8), (3.4, 4.6, 3.4), 0xFFF0DC, n=(2, 3, 2)), rbox((0, 11.6, 0.8), (3.9, 0.4, 3.9), 0.08, 0xFFFFFF), lathe([(1.7, 0), (1.75, 0.6), (1.3, 1.6), (0.6, 2.3), (0.15, 2.6), (0, 4.0)], 14, 0x4A9A8A, hard=False).at(0, 11.7, 0.8), disc((0, 10.1, -0.93), 1.25, 0xFFC83A, 22, (0, 0, -1)), disc((0, 10.1, -0.97), 1.08, 0xFFFFFF, 22, (0, 0, -1)).mask(glow=0.5), quads([(0, 10.45, -1.0)], (0, 0, -1), 0.07, 0.42, 0x2A2A3C), quads([(0.26, 10.1, -1.01)], (0, 0, -1), 0.32, 0.06, 0x2A2A3C)]
    p += [tube([(s * 7.2, 6.9, 0.4), (s * 7.2, 10.2, 0.4)], 0.08, 0xE8E8F0, 5) for s in (-1, 1)] + [sheet(lambda u, v, s=s: np.column_stack([s * 7.2 + u * 1.7, 9.2 + v * 0.95, 0.4 + np.sin(u * 6) * 0.16 * u]), 7, 3, [0xE8384A, 0x3C7AE8][s > 0]) for s in (-1, 1)]
    return Mesh.join(p).ao(0.9, 48, ground=0)


@model
def factory():
    w, d, h = 23, 12.4, 6.6; p = [gbox((0, h / 2, 0), (w, h, d), 0xC8735A, top=0x8A8296, n=(6, 3, 4)), rbox((0, 0.3, 0), (w + 0.3, 0.6, d + 0.3), 0.05, 0x7A7286)]
    for i in range(4):   # sawtooth skylights
        x = -w / 2 + (i + 0.5) * w / 4 * 0.78 + 0.3; v = [(-1.95, 0), (1.95, 0), (-1.95, 2.0)]; p.append(slab(v, d * 0.92, 0xB8C2D4, 0, 0x6E7A94).at(x, h, 0)); p.append(quads([(x + 0.03, h + 1.04, 0)], (2.0, 3.9, 0), d * 0.42, 1.75, 0xBFE8FF, 0x6AA8E0, gloss=1.0, up=(-1, 0.5, 0)))
    for x, z, hh in ((7.6, 2.6, 8.6), (10.0, 0.4, 6.8)): p += [lathe([(1.05, 0), (0.85, hh * 0.98), (1.0, hh), (0.75, hh + 0.05), (0.75, hh - 0.4)], 16, 0xE8E2DC).at(x, h - 0.6, z)] + [lathe([(1.01 - k * 0.012 * hh, hh * (0.5 + k * 0.17)), (1.0 - k * 0.012 * hh, hh * (0.585 + k * 0.17))], 16, 0xE8384A).at(x, h - 0.6, z) for k in range(3)]
    p += [windows(w * 0.62, 0, 2.6, 5.8, 6, 0, 1, 2.0, 1.9, 4, 0.8, cx=-3.6, cz=-d / 2), quads([(6.8, 2.0, -d / 2 - 0.05)], (0, 0, -1), 2.5, 2.0, 0x4A5270), Mesh.join([quads([(6.8, 0.35 + i * 0.5, -d / 2 - 0.09)], (0, 0, -1), 2.4, 0.18, 0x7A86A8) for i in range(8)]), lathe([(0, 0), (1.5, 0), (1.5, 4.4), (1.1, 5.0), (0, 5.2)], 16, cols=[0xFFC83A, 0xFFC83A, 0xE8A81F, 0xE8A81F]).at(10.4, 0, -4.4), lathe([(1.52, 1.4), (1.52, 1.9)], 16, 0xFFFFFF).at(10.4, 0, -4.4), tube([(8.9, 3.6, -4.4), (7.6, 3.6, -5.2), (6.0, 5.6, -6.0), (2.0, 5.6, -6.6)], 0.28, 0x5AC8E8, 8), rbox((-7.0, 0.7, -6.9), (1.8, 1.4, 1.3), 0.06, 0xC98544), rbox((-4.8, 0.6, -7.0), (1.4, 1.2, 1.2), 0.06, 0xE0A860), rbox((-6.3, 1.9, -6.9), (1.3, 1.0, 1.1), 0.06, 0xB8743A)]
    return Mesh.join(p).ao(0.9, 48, ground=0)


@model
def substation():
    p = [rbox((0, 0.15, 0), (6, 0.3, 6), 0.05, 0xB4AEBC)]
    for x, z in ((-1.5, 1.2), (1.5, 1.2)): p += [gbox((x, 1.35, z), (1.9, 2.2, 1.9), 0x5C8AB8, top=0x8AB4DC, n=(1, 2, 1))] + [rbox((x + k * 0.38, 1.3, z - 1.05), (0.16, 1.7, 0.3), 0.04, 0x47709A) for k in (-2, -1, 0, 1, 2)] + [lathe([(0.12, 0), (0.3, 0.12), (0.12, 0.26), (0.3, 0.4), (0.12, 0.54), (0.3, 0.68), (0.1, 0.82)], 10, 0xE8DCD0, hard=False).at(x + s * 0.5, 2.45, z) for s in (-1, 1)] + [ball((x + s * 0.5, 3.4, z), 0.22, 0x9CF4FF, 1).mask(glow=1.0) for s in (-1, 1)]
    p += [tube([(-2.4, 0, -1.4), (-2.4, 4.0, -1.4)], 0.13, 0x8A93A8, 6), tube([(2.4, 0, -1.4), (2.4, 4.0, -1.4)], 0.13, 0x8A93A8, 6), tube([(-2.8, 3.8, -1.4), (2.8, 3.8, -1.4)], 0.12, 0x8A93A8, 6)] + [tube([(x, 3.8, -1.4), (x * 0.95, 3.2, 0.0), (x, 3.4, 1.2)], 0.035, 0x2A2A34, 4) for x in (-2.0, -1.0, 1.0, 2.0)] + [rbox((0, 1.1, -2.4), (1.6, 1.4, 0.16), 0.05, 0xFFD23C), slab([(0.12, 0.5), (-0.28, -0.05), (0.0, -0.02), (-0.12, -0.5), (0.3, 0.1), (0.02, 0.08)], 0.06, 0x24242E).at(0, 1.1, -2.52), lathe([(0.35, 0.3), (0.35, 1.7), (0.6, 1.9), (0.6, 2.3), (0.35, 2.4)], 12, 0xE8504A, hard=False).at(0, 0, 2.2)]
    return Mesh.join(p).ao(0.8, 40, ground=0)


@model
def hangar():
    w, d, h = 21.5, 12.6, 7.6; a = np.linspace(0, np.pi, 15); out = [(math.cos(t) * w / 2, math.sin(t) * (h - 1.6) + 1.6) for t in a] + [(-w / 2, 0), (w / 2, 0)]; p = [slab(out, d, 0x8A9A58, 0, 0x9CB068)]
    p += [tube([(math.cos(t) * (w / 2 + 0.05), math.sin(t) * (h - 1.6) + 1.65, z) for t in a], 0.2, 0x6E7F40, 6) for z in (-d / 2 + 0.2, -d / 6, d / 6, d / 2 - 0.2)] + [quads([(0, 2.6, -d / 2 - 0.04)], (0, 0, -1), 7.0, 2.6, 0x4E5A34), Mesh.join([rbox((x, 2.55, -d / 2 - 0.14), (2.7, 5.0, 0.2), 0.05, 0xB8C48A if i % 2 else 0xA8B47A) for i, x in enumerate((-5.6, -2.8, 0, 2.8, 5.6))]), slab(starpts(2.5), 0.12, 0xFFFFFF).mat(look((0.0, 0.97, -0.24), (0, 0.24, 0.97))).at(0, h + 0.14, -1.0), lathe([(0, 0), (0.7, 0.3), (0.95, 0.9)], 14, 0xE8ECF4, hard=False, inside=True).rot(-30, 30, 0).at(6.4, 6.3, 0), tube([(6.4, 5.4, 0), (6.4, 6.5, 0)], 0.12, 0x5A6438, 6), rbox((0, 5.75, -d / 2 - 0.2), (4.6, 0.8, 0.2), 0.06, 0xFFD23C), text("FORT", (0, 5.75, -d / 2 - 0.32), 0.13, 0x24242E, glow=0)]
    p += [rbox((sx * 8.9, 0.35 + k * 0.42, -d / 2 - 0.9), (2.2 - k * 0.5, 0.45, 0.8), 0.2, 0xD8C08A) for sx in (-1, 1) for k in range(3)]
    return Mesh.join(p).ao(0.8, 48, ground=0)


@model
def bunker():
    p = [blob([Bx((0, 0.9, 0), (8.2, 2.6, 6.2), 0.9, 0xB4B8A0), E((0, 1.7, 0.3), (3.1, 1.6, 2.4), 0xB4B8A0)], 0.4, 26)]; p[0].T = p[0].T[(p[0].P[p[0].T][:, :, 1] > -0.05).all(1)]; p[0] = p[0].tint(0x7C8C54, lambda q, n: (fbm3(q, 0.55, 2, 3) > 0.52) * 0.75)
    p += [rbox((0, 1.55, -3.15), (4.2, 0.55, 0.3), 0.08, 0x24282E), quads([(0, 1.55, -3.32)], (0, 0, -1), 1.9, 0.12, 0xFF8A3A, glow=1.0), tube([(-1.0, 1.55, -3.1), (-1.0, 1.55, -4.6)], 0.12, 0x3A3E48, 7), tube([(1.0, 1.55, -3.1), (1.0, 1.55, -4.6)], 0.12, 0x3A3E48, 7)] + [rbox((x, 0.28 + k * 0.42, -4.3 - 0.1 * k), (1.1, 0.45, 0.65), 0.2, 0xD8C08A if (i + k) % 2 else 0xC8AE78) for k in range(2) for i, x in enumerate(np.linspace(-3.6 + k * 0.5, 3.6 - k * 0.5, 7 - k))] + [tube([(3.0, 2.0, 1.4), (3.0, 5.4, 1.4)], 0.08, 0xE8E8F0, 5), sheet(lambda u, v: np.column_stack([3.0 - u * 1.7, 4.3 + v * 1.0, 1.4 + np.sin(u * 6) * 0.16 * u]), 7, 3, 0x7A9A3A), tube([(-2.4, 2.4, 1.2), (-2.4, 4.6, 1.2)], [0.06, 0.03], 0x3A3E48, 4), ball((-2.4, 4.65, 1.2), 0.13, 0xFF3040, 1).mask(glow=1.0)]
    return Mesh.join(p).ao(0.9, 44, ground=0)


@model
def watertower():
    p = [tube([(x * 1.7, 0, z * 1.7), (x * 1.1, 6.2, z * 1.1)], 0.16, 0xE8EEF6, 6) for x in (-1, 1) for z in (-1, 1)] + [tube([(x * 1.4, 3.0, -1.4), (x * -1.2, 5.6, -1.2)], 0.07, 0xE8EEF6, 5) for x in (-1, 1)] + [lathe([(0, 5.7), (1.4, 6.0), (2.3, 6.9), (2.35, 8.6), (2.45, 8.7), (1.4, 9.8), (0, 10.3)], 20, cols=[0x8AC8F0, 0x8AC8F0, 0xEAF4FF, 0xE8504A, 0xE8504A, 0xE8504A]), lathe([(2.6, 6.75), (2.65, 6.9), (2.3, 6.95)], 20, 0x5A6A8A), rbox((0, 7.75, -2.42), (3.0, 1.5, 0.3), 0.1, 0xFFFFFF), text("YUM", (0, 7.75, -2.6), 0.22, 0xE8384A, glow=0.1), tube([(0, 0, 0), (0, 5.8, 0)], 0.3, 0xC8D4E4, 8)]
    return Mesh.join(p).ao(0.7, 44, ground=0)


TINT = {n: ([0xFFD9A0, 0x9AD0F0, 0xF4A6B8, 0xBFE3A8, 0xFFF3DC, 0xE8A07A][i % 6], [0xD8543C, 0x4A78B8, 0x7A5AA8, 0x3E8A78][i % 4]) for i, n in enumerate(M)}
