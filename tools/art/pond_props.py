"""Tide-pool scenery. Base at y = 0, about 1 unit tall/wide; the world builder picks the final size.
Plants carry sway in the tail weight and are single-sided sheets (their material draws both sides).
paint = 1 parts take a random tint when the world is assembled."""
from omxart import *

M = {}


def model(f):
    M[f.__name__] = f
    return f


def sway(m, h=1.0, p=1.4, k=1.0):
    return m.w(tail=lambda q, n: np.clip(q[:, 1] / h, 0, 1.3) ** p * k)


def blade(b, d, l, w, c0, c1, bend=0.25, n=5, up=0.75, tipw=0.05):
    """A single-sided leaf strip that starts at b, grows along d and droops; normals lean up for soft light."""
    b = np.array(b, F); d = np.array(d, F); d /= np.linalg.norm(d); s = np.cross(d, [0, 1, 0]); s = np.array([1.0, 0, 0]) if np.linalg.norm(s) < 0.05 else s / np.linalg.norm(s)
    t = np.linspace(0, 1, n); P = []; C = []
    out = np.array([d[0], 0, d[2]]); out = out / (np.linalg.norm(out) + 1e-6)
    for x in t:
        c = b + d * l * x + out * bend * l * x * x - np.array([0, 1, 0]) * bend * l * x * x * 0.45
        ww = w * (math.sin(math.pi * min(1, 0.22 + x * 0.78)) ** 0.8 * (1 - tipw) + tipw) * 0.5
        P += [c - s * ww, c + s * ww]; C += [mix(c0, c1, x)] * 2
    P = np.array(P); T = []
    for i in range(n - 1): T += [(2 * i, 2 * i + 1, 2 * i + 2), (2 * i + 1, 2 * i + 3, 2 * i + 2)]
    nn = np.cross(s, d) * (1 - up) + np.array([0, 1, 0]) * up + out * 0.25; nn /= np.linalg.norm(nn)
    m = Mesh(P, np.tile(nn, (len(P), 1)), T); m.C[:, :3] = np.array(C); return m


def leaf(b, d, l, w, c0, c1, bend=0.3, n=5, up=0.6, fold=0.22, vein=0.35, wave=0.0, tip=0.04, fat=0.42):
    """A leaf with a raised middle rib: three points across, rounded normals, so light rolls over it. Starts at b, grows along d, droops outward."""
    b = np.array(b, F); d = np.array(d, F); d /= np.linalg.norm(d); s = np.cross(d, [0, 1, 0]); s = np.array([1.0, 0, 0]) if np.linalg.norm(s) < 0.05 else s / np.linalg.norm(s)
    out = np.array([d[0], 0, d[2]]); out = out / (np.linalg.norm(out) + 1e-6); P, N, C, T = [], [], [], []
    def at(x): return b + d * l * x + out * bend * l * x * x - np.array([0, 1, 0]) * bend * l * x * x * 0.55
    for i, x in enumerate(np.linspace(0, 1, n)):
        g = at(min(1, x + 0.02)) - at(max(0, x - 0.02)); g /= np.linalg.norm(g); f = np.cross(s, g); f = -f if f[1] < 0 else f
        ww = w * 0.5 * (tip + (1 - tip) * (x / fat if x < fat else 1) ** 0.6 * (1 if x < fat else max(0, 1 - ((x - fat) / (1 - fat)) ** 1.9))) if 0 < x < 1 else w * 0.5 * (0.3 if x == 0 else tip)
        c = at(x) + s * wave * w * math.sin(i * 2.1); k = f * (1 - up) + np.array([0, 1.0, 0]) * up; k /= np.linalg.norm(k); v = mix(c0, c1, x)
        for e in (-1, 0, 1): q = k + s * e * 0.75; P.append(c + s * e * ww + f * (0 if e else fold * ww)); N.append(q / np.linalg.norm(q)); C.append(v * 0.93 if e else v + (1 - v) * vein)
    for i in range(n - 1):
        for e in (0, 1): a = 3 * i + e; T += [(a, a + 1, a + 3), (a + 1, a + 4, a + 3)]
    m = Mesh(np.array(P), np.array(N), T); m.C[:, :3] = np.array(C); return m


def stone(parts, res, seed, base=0x8C95A8, light=0xC9D3DC, moss=0x7FB24A, mossy=0.5, amp=0.05, k=0.05):
    m = blob(parts, k, res + 10, bump=lambda p: (noise3(p, 3.2, seed) - 0.5) * amp * 2.4)
    n = noise3(m.P, 4.5, seed + 3); up = m.N[:, 1]
    m.C[:, :3] = mix(base, light, np.clip(smooth(-0.1, 0.85, up) * 0.95 + (n - 0.5) * 0.25, 0, 1))
    if mossy > 0: m = m.tint(moss, lambda p, q: smooth(0.66, 0.74, q[:, 1] + (n - 0.5) * 0.9) * min(1, mossy * 1.5))
    return m.tint(0x4A5068, lambda p, q: (1 - smooth(-0.1, 0.25, p[:, 1])) * 0.5).mask(gloss=0.25)


@model
def rock_c(): return stone([E((0, 0.1, 0), (0.5, 0.2, 0.42), 0), E((-0.16, 0.24, 0.03), (0.28, 0.16, 0.25), 0)], 14, 3, base=0x9A8C8C, light=0xD8CBBE, mossy=0.35).ao(0.7, ground=0)


# ------------------------------------------------------------------ big rocks: the shape only. Layers, cracks and moss are painted per pixel (Shaders/OMX_Stone.shader)

def crag(lumps, seed, res, base=0x7C86A2, light=0xC2CCDC, faces=11, deep=(0.62, 0.90)):
    """A chiselled boulder. Each lump (centre, radii) is cut by its own flat faces, then they are joined: broad planes, clear edges, a step where one block leans on the next."""
    rs = np.random.RandomState(seed); P = []
    for c, e in lumps:
        c = np.array(c, F); e = np.array(e, F); n = []; turn = rs.rand() * 6.28
        for i in range(faces):
            y = -0.30 + 1.28 * ((i + 0.5) / faces); a = turn + i * 2.39996 + (rs.rand() - 0.5) * 0.7; r = math.sqrt(max(0, 1 - y * y)); q = np.array([math.cos(a) * r, y, math.sin(a) * r])
            n.append((q, float(c @ q) + float(np.sqrt(((e * q) ** 2).sum())) * (deep[0] + (deep[1] - deep[0]) * rs.rand())))
        P.append(Hewn(c, e, n))
    m = blob(P, 0.018, res, kcut=0.01, bump=lambda p: (noise3(p, 4.0, seed) - 0.5) * 0.022)
    m.C[:, :3] = mix(base, light, np.clip(smooth(-0.35, 0.95, m.N[:, 1]) + (noise3(m.P, 2.2, seed + 3) - 0.5) * 0.35, 0, 1))
    return m.tint(0x4A5068, lambda p, q: (1 - smooth(-0.12, 0.22, p[:, 1])) * 0.55).ao(0.85, ground=0)


class Hewn:
    """An egg shape cut by planes, with softened edges: one block of a boulder."""
    def __init__(self, c, e, planes, col=0xFFFFFF): self.e = E(c, e, col); self.n = np.stack([q for q, _ in planes]); self.k = np.array([k for _, k in planes]); self.col = self.e.col
    def d(self, p):
        D = np.concatenate([self.e.d(p)[None], (p @ self.n.T - self.k).T]); m = D.max(0); s = 0.014
        return m + s * np.log(np.exp((D - m) / s).sum(0))
    def box(self): return self.e.box()


@model
def boulder_a(): return crag([((0, 0.18, 0), (0.50, 0.42, 0.44)), ((0.30, 0.06, 0.20), (0.27, 0.26, 0.26))], 11, 19)
@model
def boulder_b(): return crag([((-0.08, 0.30, 0), (0.36, 0.58, 0.36)), ((0.24, 0.12, -0.08), (0.30, 0.36, 0.30)), ((-0.24, 0.02, 0.24), (0.24, 0.22, 0.22))], 12, 21, base=0x868AA0, light=0xCBD0DA)
@model
def boulder_c(): return crag([((0.04, 0.06, 0), (0.54, 0.24, 0.46)), ((-0.12, 0.24, -0.02), (0.36, 0.22, 0.32))], 13, 19, base=0x8E8494, light=0xD6CCC8)
@model
def cliff(): return crag([((0, 0.34, 0), (0.44, 0.70, 0.44)), ((0.26, 0.14, 0.20), (0.32, 0.44, 0.32)), ((-0.28, 0.20, -0.10), (0.30, 0.50, 0.32))], 14, 22, base=0x66728F, light=0xA8B6CC)
@model
def cliff_b(): return crag([((0.02, 0.22, 0), (0.56, 0.44, 0.44)), ((-0.24, 0.40, 0.04), (0.30, 0.50, 0.32)), ((0.30, 0.16, 0.12), (0.28, 0.40, 0.30))], 15, 22, base=0x66728F, light=0xA8B6CC)


@model
def pebbles():
    rs = np.random.RandomState(4); P = []
    for i in range(7):
        a = rs.rand() * 6.28; d = rs.rand() ** 0.6 * 0.42; r = 0.05 + rs.rand() * 0.07
        P.append(ball((math.cos(a) * d, r * 0.35, math.sin(a) * d), (r * (1 + rs.rand() * 0.5), r * 0.75, r), [0xC8CED8, 0x9AA6BA, 0xE6D8C4, 0xB8A6A0, 0xDDE6EA][i % 5], 1))
    return Mesh.join(P).tint(0x55607A, lambda p, n: 1 - smooth(-0.3, 0.3, n[:, 1])).mask(gloss=0.5)


# ------------------------------------------------------------------ corals

def branch(p, d, l, r, depth, rs, P, tips, c0, c1, lv=0, mx=3):
    q = p + d * l; P.append(Cap(p, q, r, r * 0.8, mix(c0, c1, (lv + 0.3) / mx)))
    if depth == 0: tips.append((q, r * 0.8)); return
    n = 3 if lv == 0 else 2
    for i in range(n):
        a = rs.rand() * 0.7 + i * (6.283 / n) + lv * 1.3; e = np.array([math.cos(a), 0, math.sin(a)]) * 0.85 + d * 0.62 + np.array([0, 0.2, 0]); e /= np.linalg.norm(e)
        branch(q, e, l * (0.72 + rs.rand() * 0.22), r * 0.82, depth - 1, rs, P, tips, c0, c1, lv + 1, mx)


@model
def coral_branch():
    """Rubbery branch coral, all joints melted together, with bright round tips."""
    P, tips = [], []; branch(np.array([0, -0.05, 0]), np.array([0, 1.0, 0]), 0.33, 0.088, 2, np.random.RandomState(3), P, tips, 0xA8A8A8, 0xFFFFFF)
    m = blob(P + [E((0, -0.04, 0), (0.2, 0.08, 0.2), 0x9A9A9A)], 0.022, 40).mask(paint=1.0); t = Mesh.join([ball(q, r * 1.22, 0xFFFFFF, 1) for q, r in tips]).mask(glow=0.15)
    return (m + t).ao(0.6, ground=0).mask(gloss=0.7)


@model
def coral_tubes():
    P = []; rs = np.random.RandomState(5)
    for i in range(8):
        a = i * 2.4; d = 0.07 * math.sqrt(i + 0.3) * 1.55; h = 0.42 + rs.rand() * 0.5 - d * 0.4; r = 0.085 + rs.rand() * 0.035; b = np.array([math.cos(a) * d, 0, math.sin(a) * d]); l = np.array([math.cos(a) * d * 0.8, h, math.sin(a) * d * 0.8])
        body = tube([b, b + l * 0.55, b + l], [r * 0.7, r * 0.95, r * 1.18], sides=9, cols=[0xB4B4B4, 0xE2E2E2, 0xFFFFFF], caps=False).mask(paint=1.0)
        R = look(l); hole = Mesh.join([lathe([(r * 1.18, 0), (r * 1.1, 0.03), (r * 0.8, 0.02)], 9, 0xFFFFFF, hard=False).mask(paint=0.35), disc((0, 0.015, 0), r * 0.82, 0x3A1030, 9, (0, 1, 0))]).rot(90, 0, 0)
        P += [body, hole.mat(R).at(*(b + l))]
    return Mesh.join(P).ao(0.6, ground=0).mask(gloss=0.45)


@model
def coral_brain():
    """Bubble coral: a dome of shiny melted-together bubbles."""
    P = [E((0, 0.06, 0), (0.42, 0.34, 0.42), 0x7C7C7C)]; n = 34
    for i in range(n):
        y = 1 - (i + 0.5) / n * 1.12; r = math.sqrt(max(0, 1 - y * y)); a = i * 2.39996; s = 0.105 + 0.03 * math.sin(i * 1.9); P.append(E((math.cos(a) * r * 0.42, 0.08 + y * 0.35, math.sin(a) * r * 0.42), s, 0xFFFFFF if i % 3 else 0xE4E4E4))
    m = blob(P, 0.018, 36); keep = m.P[:, 1] > -0.09; m.T = m.T[keep[m.T].all(1)]
    return m.mask(paint=1.0, gloss=0.85).ao(0.75, ground=0)


@model
def coral_fan():
    """Three chunky sea fans on one foot: scalloped, with raised ribs, so it has a body from every side. Sways gently."""
    def fan(ribs, n):
        a = np.linspace(-1.2, 1.2, n); r = 0.88 + 0.08 * np.cos(a * ribs * np.pi / 1.2); o = [(-0.05, 0.0), (0.05, 0.0)] + [(math.sin(q) * k * 0.9, 0.08 + math.cos(q) * k * 0.92) for q, k in zip(a[::-1], r[::-1])]
        m = slab(o, 0.1, 0xFFFFFF, 0.04, 0xFFFFFF).tint(0x8A8A8A, lambda p, n: 1 - smooth(0.05, 0.75, np.hypot(p[:, 0], p[:, 1] - 0.08))).mask(paint=1.0)
        R = [tube([(math.sin(q) * 0.06, 0.12 + math.cos(q) * 0.06, f * 0.045), (math.sin(q) * 0.76, 0.08 + math.cos(q) * 0.78, f * 0.05)], [0.045, 0.02], 0xFFFFFF, 5, caps=False).mask(paint=0.5) for q in np.linspace(-1.2, 1.2, 2 * ribs + 1)[1::2] for f in (-1, 1)]
        return m + Mesh.join(R)
    m = fan(5, 26).rot(14, 0, 0) + fan(4, 21).scale(0.72).rot(12, 0, 34).rot(0, 58, 0).at(0.05, 0, -0.06) + fan(4, 21).scale(0.62).rot(-12, 0, -30).rot(0, -48, 0).at(-0.05, 0, 0.08)
    return sway(m + tube([(0, -0.08, 0), (0, 0.14, 0)], [0.13, 0.07], 0xA8A8A8, 8).mask(paint=1.0), 1, 1.3, 0.5).ao(0.5, ground=0).mask(gloss=0.6)


@model
def anemone():
    P = [lathe([(0.24, 0), (0.2, 0.12), (0.22, 0.24), (0.16, 0.27), (0, 0.25)], 10, 0xD8D8D8, hard=False).mask(paint=1.0)]
    for i in range(18):
        a = i * 2.39996; d = 0.05 * math.sqrt(i + 0.5); o = np.array([math.cos(a), 0, math.sin(a)]); t = d / 0.21; l = 0.5 + 0.12 * math.sin(i * 1.7); b = o * d + [0, 0.24, 0]
        pts = [b, b + o * l * 0.3 * t + [0, l * (0.55 - 0.12 * t), 0], b + o * l * (0.35 + 0.6 * t) + [0, l * (0.95 - 0.4 * t), 0]]
        P.append(tube(pts, [0.034, 0.038, 0.032], sides=4, cols=[0xC8C8C8, 0xF0F0F0, 0xFFFFFF], caps=False).mask(paint=0.9)); P.append(ball(pts[-1], 0.058, 0xFFFFFF, 0).mask(glow=0.3))
    return sway(Mesh.join(P), 0.8, 1.6, 0.8).ao(0.6, ground=0).mask(gloss=0.6)


# ------------------------------------------------------------------ plants

@model
def kelp():
    """Tall leafy kelp, 1 unit high: broad leaves in a spiral, seen well from above."""
    P = []
    def st(y): return np.array([math.sin(y * 5.0) * 0.05 * y, y, math.cos(y * 4.0) * 0.04 * y])
    ys = np.linspace(0, 1, 6); P.append(tube([st(y) for y in ys], [0.026, 0.023, 0.02, 0.016, 0.012, 0.006], sides=5, cols=[mix(0x1C7A54, 0x8AE67A, y) for y in ys], caps=False))
    for i in range(12):
        y = 0.07 + i * 0.077; a = i * 2.39996; P.append(leaf(st(y), (math.cos(a), 0.62 + 0.5 * y, math.sin(a)), 0.36 - 0.16 * y, 0.15 - 0.045 * y, mix(0x17824F, 0x3FC45E, y), mix(0x5CDC62, 0xDDF97E, y), 0.4, 5, wave=0.05))
    for i, y in enumerate((0.3, 0.52, 0.74)): a = i * 2.4 + 1.2; P.append(ball(st(y) + np.array([math.cos(a) * 0.04, 0.02, math.sin(a) * 0.04]), 0.032, 0xFFDF4A, 1).mask(gloss=1.0))
    P.append(leaf(st(0.97), (0.25, 1, 0.1), 0.13, 0.075, 0x8AE26A, 0xF0FF9A, 0.2, 4))
    return sway(Mesh.join(P), 1, 1.5, 1.0).mask(gloss=0.55)


@model
def ribbonweed():
    """Broad wavy ribbons."""
    P = []
    for i in range(7): a = i * 0.8976 + 0.3; k = i % 2; P.append(leaf((math.cos(a) * 0.05, 0, math.sin(a) * 0.05), (math.cos(a) * (0.5 + 0.3 * k), 1, math.sin(a) * (0.5 + 0.3 * k)), 0.92 - 0.3 * k, 0.2, 0x0F7A70, 0x6FF5C4 if k else 0x4CE0B4, 0.42, 7, wave=0.16, fat=0.5))
    return sway(Mesh.join(P), 1, 1.4, 1.1).mask(gloss=0.6)


@model
def seagrass():
    """A round tuft of juicy blades."""
    P = []
    for i in range(12): a = i * 2.39996; k = math.sqrt((i + 0.5) / 12); P.append(leaf((math.cos(a) * 0.06 * k, 0, math.sin(a) * 0.06 * k), (math.cos(a) * (0.15 + 0.75 * k), 1, math.sin(a) * (0.15 + 0.75 * k)), 0.86 - 0.34 * k, 0.13, 0x2A9A54, mix(0xD6F97E, 0x9BEA66, k), 0.36, 4, fat=0.34))
    return sway(Mesh.join(P), 0.8, 1.4, 0.8).mask(gloss=0.5)


@model
def lilypad():
    """Floating pad with a flower (used as big shade plants on stalks near the rim)."""
    a = np.linspace(0.18, 2 * np.pi - 0.18, 25); P = np.concatenate([[[0, 1.0, 0]]] + [np.column_stack([np.sin(a) * r, np.full_like(a, y), np.cos(a) * r]) for r, y in ((0.25, 0.99), (0.44, 1.0), (0.5, 1.035))]); T = [(0, 1 + i, 2 + i) for i in range(24)]
    for k in range(2): T += [t for i in range(24) for t in ((1 + k * 25 + i, 1 + (k + 1) * 25 + i, 2 + k * 25 + i), (2 + k * 25 + i, 1 + (k + 1) * 25 + i, 2 + (k + 1) * 25 + i))]
    m = Mesh(P, np.tile([0, 1.0, 0], (len(P), 1)), T); v = np.cos(np.arctan2(P[:, 0], P[:, 2]) * 9) > 0.75; m.C[:, :3] = mix(0x3FAE5A, 0x8FE06A, np.clip(np.hypot(P[:, 0], P[:, 2]) * 1.7, 0, 1)); m.C[v, :3] = rgb(0xB8F08A)
    st = tube([(0.06, 0, 0.05), (0.02, 0.5, -0.04), (0, 0.99, 0)], [0.028, 0.022, 0.018], 0x2E8A4A, 5, caps=False)
    fl = Mesh.join([blade((math.cos(q) * 0.02 + 0.14, 1.01, math.sin(q) * 0.02 - 0.1), (math.cos(q), h, math.sin(q)), l, 0.085, 0xFF8AC8, 0xFFE6F4, -0.25, 4) for h, l, o in ((0.4, 0.2, 0), (1.2, 0.17, 0.4)) for q in np.arange(7) * 0.8976 + o]) + ball((0.14, 1.05, -0.1), 0.04, 0xFFD23C, 1)
    return sway(m.fix() + st + fl, 1, 1.5, 0.35).mask(gloss=0.6)


@model
def mushroom():
    """Rot-garden toadstool: glowing gills and dots."""
    def one(x, z, h, r, tilt):
        k = 20 if r > 0.3 else 14; pr = [(math.cos(q) * r * 1.03, math.sin(q) * r * 0.88) for q in np.linspace(0, math.pi / 2, 8)]; pr[-1] = (0, r * 0.88)
        c = lathe([(r * 0.94, -r * 0.05)] + pr, k, 0xFFFFFF, hard=False).mask(paint=1.0); g = lathe([(r * 0.95, -r * 0.05), (r * 0.55, r * 0.06), (0.03, r * 0.1)], k, 0xD8FF8A, hard=False, inside=True).mask(glow=0.7); d = []
        for q, z in zip([(0.1, 0.98, 0.1), (0.75, 0.62, 0.2), (-0.55, 0.75, 0.38), (0.1, 0.62, -0.78), (0.35, 0.72, 0.65), (-0.62, 0.62, -0.45), (-0.15, 0.5, 0.88), (0.62, 0.45, -0.55), (-0.9, 0.35, 0.1)], (0.2, 0.17, 0.2, 0.17, 0.12, 0.15, 0.14, 0.12, 0.13)):
            v = np.array(q) / np.linalg.norm(q); t = v / np.array([1.03, 0.88, 1.03]); d.append(disc(v * r * np.array([1.03, 0.88, 1.03]) + t / np.linalg.norm(t) * r * 0.02, r * z, 0xF8FFDC, 9, t))
        s = tube([(0, 0, 0), (0.02, h * 0.5, 0), (0, h + 0.02, 0)], [0.1 * r / 0.3, 0.065 * r / 0.3, 0.07 * r / 0.3], 0xF0E4FF, 8, caps=False)
        return ((c + g + Mesh.join(d).mask(glow=0.35)).at(0, h, 0) + s).rot(tilt, 0, tilt * 0.7).at(x, 0, z)
    return sway(one(0, 0, 0.6, 0.34, 4) + one(0.3, 0.14, 0.32, 0.2, -10) + one(-0.26, 0.2, 0.22, 0.15, 12), 1, 1.5, 0.25).ao(0.5, ground=0).mask(gloss=0.7)


@model
def spiral_fern():
    """Fat curled fronds, like candy canes rolled up at the end."""
    P = []
    for i in range(6):
        a = i * 1.0472 + 0.2; o = np.array([math.cos(a), 0, math.sin(a)]); s = 0.62 + 0.38 * (i % 3) / 2; pts, rad, cs = [], [], []; R = 0.17
        for t in np.concatenate([np.linspace(0, 0.42, 4), np.linspace(0.42, 1, 17)[1:]]):
            if t < 0.42: k = t / 0.42; q = o * (0.05 + 0.13 * k * k) + np.array([0, 0.72 * k, 0])
            else: k = (t - 0.42) / 0.58; an = k * 8.2; r = R * (1 - k * 0.8); c = R * (1 - k * 0.05); q = o * (0.18 + c - math.cos(an) * r) + np.array([0, 0.72 + math.sin(an) * r, 0])
            pts.append(q * s); rad.append((0.052 - 0.026 * t) * (0.75 + 0.25 * s)); cs.append(mix(0x5A2AA8, 0xF08CFF, t ** 0.8))
        P.append(tube(pts, rad, sides=6, cols=cs, caps=False).mask(glow=0.1)); P.append(ball(pts[-1], 0.045 * s + 0.01, 0xF2FF8A, 1).mask(glow=0.8))
    return sway(Mesh.join(P), 1, 1.5, 0.6).ao(0.4, ground=0).mask(gloss=0.8)


# ------------------------------------------------------------------ crystals, vents, treasures

def shard(h, r, c0, c1, c2): return lathe([(r * 0.85, 0), (r, h * 0.62), (0, h)], 6, cols=[c0, c1]).flat().tint(c2, lambda p, n: smooth(h * 0.55, h, p[:, 1]) * 0.8).tint(c0, lambda p, n: 1 - smooth(0, h * 0.4, p[:, 1]))


@model
def crystal():
    P = [];
    for ax, az, h, r, x, z in ((4, 6, 1.0, 0.15, 0, 0), (28, -16, 0.7, 0.115, 0.13, 0.13), (-24, -30, 0.62, 0.1, 0.17, -0.1), (-20, 28, 0.74, 0.11, -0.14, -0.1), (34, 34, 0.46, 0.085, -0.16, 0.14), (48, 0, 0.34, 0.07, 0.02, 0.24)): P.append(shard(h, r, 0x2A6AE0, 0x5CC8FF, 0xF0FEFF).rot(ax, 0, az).at(x, -0.04, z))
    return Mesh.join(P).mask(gloss=1.0, glow=lambda p, n: smooth(0.2, 1.0, p[:, 1]) * 0.35).ao(0.6, ground=0)


@model
def crystal_pink():
    P = [];
    for ax, az, h, r, x, z in ((-6, 10, 0.85, 0.17, 0.02, 0), (26, 20, 0.6, 0.12, -0.14, 0.12), (-26, -24, 0.55, 0.12, 0.15, -0.1), (30, -30, 0.38, 0.08, 0.16, 0.15)): P.append(shard(h, r, 0x8A2AD0, 0xFF7AE0, 0xFFF0FF).rot(ax, 0, az).at(x, -0.04, z))
    return Mesh.join(P).mask(gloss=1.0, glow=lambda p, n: smooth(0.2, 0.9, p[:, 1]) * 0.35).ao(0.6, ground=0)


@model
def vent():
    """Smoking chimney with a molten throat."""
    b = lambda p: (noise3(p, 4, 2) - 0.5) * 0.1 * (1 - smooth(0.45, 0.7, p[:, 1]))
    m = blob([Cap((0, 0, 0), (0.02, 0.8, 0), 0.4, 0.22, 0x5A4048), Cap((0.3, 0, 0.12), (0.34, 0.4, 0.14), 0.2, 0.12, 0x5A4048), E((-0.25, 0.05, -0.15), (0.25, 0.2, 0.25), 0x5A4048)], 0.05, 38, cut=[Cap((0.02, 0.6, 0), (0.02, 1.3, 0), 0.13, 0.17, 0), Cap((0.34, 0.33, 0.14), (0.34, 0.8, 0.14), 0.07, 0.09, 0)], kcut=0.03, bump=b)
    m.C[:, :3] = mix(0x3A2A34, 0x9A7878, np.clip(smooth(-0.2, 1, m.N[:, 1]) + (noise3(m.P, 7, 1) - 0.5) * 0.6, 0, 1)); g = (1 - smooth(0.1, 0.22, np.hypot(m.P[:, 0] - 0.02, m.P[:, 2]))) * (m.P[:, 1] > 0.55) + (1 - smooth(0.05, 0.13, np.hypot(m.P[:, 0] - 0.34, m.P[:, 2] - 0.14))) * (m.P[:, 1] > 0.28)
    from hero import cracks
    c = np.clip(cracks(m.P, 5.0, 0.05, 4) * (1 - smooth(0.1, 0.6, m.P[:, 1])) + g, 0, 1); m.C[:, :3] = m.C[:, :3] * (1 - c[:, None]) + mix(0xFF5A1F, 0xFFE07A, c) * c[:, None]; m.A[:, 1] = c
    return m.ao(0.6, ground=0).mask(gloss=0.45)


@model
def starfish():
    a = np.arange(5) * 2 * np.pi / 5; m = blob([E((0, 0.07, 0), (0.17, 0.1, 0.17), 0xFFFFFF)] + [Cap((0, 0.06, 0), (math.sin(x) * 0.43, 0.04, math.cos(x) * 0.43), 0.105, 0.04, 0xFFFFFF) for x in a], 0.03, 20).mask(paint=1.0)
    d = Mesh.join([ball((math.sin(x) * r, 0.155 - r * 0.2, math.cos(x) * r), 0.03 - r * 0.03, 0xFFF4DC, 0) for x in a for r in (0.1, 0.2, 0.3)] + [ball((0, 0.165, 0), 0.034, 0xFFF4DC, 1)]); return (m + d).ao(0.5, ground=0).mask(gloss=0.35)


@model
def scallop():
    def f(u, v): a = (u - 0.5) * 2.7; r = 0.08 + v * 0.44 * (1 + 0.035 * np.cos(u * 2 * np.pi * 9)); return np.column_stack([np.sin(a) * r, 0.05 + np.sin(v * 2.4) * 0.17 + 0.022 * np.cos(u * 2 * np.pi * 9) * v, np.cos(a) * r - 0.2])
    return (sheet(f, 28, 7, lambda u, v: mix(mix(0xE8A0B8, 0xFFF0E6, np.clip(v * 1.2, 0, 1)), 0xFF9AB4, (np.sin(v * 26) > 0.6) * 0.5), two=True) + ball((0, 0.06, -0.17), (0.12, 0.06, 0.06), 0xF4C8D0, 1)).mask(gloss=0.8)


@model
def conch():
    pts, rad, cs = [], [], []
    for t in np.linspace(0, 1, 40): a = t * 2 * np.pi * 3.4; r = 0.24 * (1 - t) ** 0.9; pts.append((math.cos(a) * r, math.sin(a) * r + 0.22, -0.25 + t * 0.72)); rad.append(0.2 * (1 - t) ** 0.85 + 0.012); cs.append(mix(0xFFE6C8, 0xE8885A, 0.5 + 0.5 * math.sin(t * 44)))
    return (tube(pts, rad, sides=12, cols=cs)).ao(0.4, ground=0).mask(gloss=0.8)


@model
def pearlclam():
    s = M['scallop'](); b = s.scale(1, -0.6, 1).at(0, 0.18, 0); t = s.rot(-52, 0, 0).at(0, 0.2, -0.1); return (b + t + ball((0, 0.17, 0.02), 0.12, 0xFFFFFF, 2).mask(glow=0.35) + ball((0, 0.09, 0), (0.3, 0.06, 0.26), 0xFF9AB0, 2)).ao(0.4, ground=0).mask(gloss=0.95)


@model
def duck():
    """Lost rubber duck: a landmark that dwarfs a speck."""
    b = blob([E((0, 0.24, -0.04), (0.33, 0.24, 0.42), 0xFFD21F), Cap((0, 0.3, -0.3), (0, 0.5, -0.5), 0.13, 0.05, 0xFFD21F), E((0, 0.62, 0.2), (0.24, 0.23, 0.24), 0xFFD21F), Cap((0, 0.35, 0.14), (0, 0.5, 0.18), 0.17, 0.16, 0xFFD21F)], 0.05, 24)
    bk = blob([E((0, 0.6, 0.47), (0.13, 0.035, 0.12), 0xFF7A1F), E((0, 0.545, 0.44), (0.1, 0.03, 0.09), 0xFF7A1F)], 0.015, 14); wg = ball((0.3, 0.3, -0.1), (0.09, 0.14, 0.24), 0xFFC21F, 2).rot(-8, 6, 0).mirror()
    return (b + bk + wg + eyes((0.11, 0.7, 0.38), 0.055, look_dir=(0.25, 0.3, 1), iris=0x141420, sides=10)).ao(0.7, ground=0).mask(gloss=1.0)


@model
def bottle():
    b = lathe([(0, 0), (0.2, 0.01), (0.22, 0.05), (0.22, 0.6), (0.17, 0.74), (0.085, 0.86), (0.08, 1.0), (0.1, 1.01), (0.1, 1.06), (0.07, 1.06)], 18, 0x4FC88A, hard=False).tint(0xA8F4C8, lambda p, n: smooth(0.2, 0.9, n[:, 0]) * 0.6); l = lathe([(0.226, 0.2), (0.226, 0.5)], 18, 0xFFF3D8); r = lathe([(0.228, 0.42), (0.228, 0.46)], 18, 0xE8384A)
    msg = lathe([(0.0, 0.1), (0.09, 0.1), (0.09, 0.6), (0, 0.6)], 8, 0xFFF0C8); return (b + l + r).rot(0, 0, 82).at(0.5, 0.18, 0).mask(gloss=1.0)


@model
def coin():
    c = lathe([(0, 0.0), (0.48, 0.0), (0.5, 0.02), (0.5, 0.08), (0.48, 0.1), (0.42, 0.1), (0.4, 0.075), (0, 0.075)], 32, 0xFFC83A); s = slab([(math.sin(i * math.pi / 5) * (0.28 if i % 2 == 0 else 0.12), math.cos(i * math.pi / 5) * (0.28 if i % 2 == 0 else 0.12)) for i in range(10)], 0.05, 0xFFE07A, 0.2).rot(-90, 0, 0).at(0, 0.09, 0)
    return (c + s).rot(-14, 0, 6).at(0, 0.08, 0).mask(gloss=1.0)


@model
def marble():
    m = ball((0, 0.44, 0), 0.46, 0xDDF6FF, 4); q = m.P - [0, 0.44, 0]; a = np.arctan2(q[:, 0], q[:, 2]) + q[:, 1] * 5; s = np.sin(a * 2); m.C[:, :3] = np.where((s > 0.35)[:, None], rgb(0xFF5A7A), np.where((s < -0.45)[:, None], rgb(0x3A8AFF), mix(0xBFEAFF, 0xFFFFFF, smooth(-0.3, 0.5, q[:, 1])))); return m.mask(gloss=1.0).ao(0.5, ground=0)


@model
def bubble(): return ball((0, 0, 0), 0.5, 0xE8FBFF, 2).mask(gloss=1.0, glow=0.1)


TINT = {n: ([0xFF6F91, 0xFF9A3C, 0xFFD24A, 0xB06CFF, 0x4AD8C8][i % 5], 0xFF9A3C) for i, n in enumerate(M)}


# ------------------------------------------------------------------ far away
# A grown creature sees hundreds of these at once, each a few dozen pixels tall. Most models only need triangles taken out (build.py, FAR), but these are
# made of many small separate pieces, so they are sculpted a second time with the same outline and colours.
FAR = {}


def far(f): FAR[f.__name__[:-4]] = f; return f


@far
def coral_fan_far():
    def fan(n):
        a = np.linspace(-1.2, 1.2, n); r = 0.88 + 0.07 * np.cos(np.arange(n) * np.pi); o = [(-0.05, 0.0), (0.05, 0.0)] + [(math.sin(q) * k * 0.9, 0.08 + math.cos(q) * k * 0.92) for q, k in zip(a[::-1], r[::-1])]
        return slab(o, 0.1, 0xFFFFFF, 0, 0xFFFFFF).tint(0x8A8A8A, lambda p, n: 1 - smooth(0.05, 0.75, np.hypot(p[:, 0], p[:, 1] - 0.08))).mask(paint=1.0)
    m = fan(9).rot(14, 0, 0) + fan(7).scale(0.72).rot(12, 0, 34).rot(0, 58, 0).at(0.05, 0, -0.06) + fan(7).scale(0.62).rot(-12, 0, -30).rot(0, -48, 0).at(-0.05, 0, 0.08)
    return sway(m, 1, 1.3, 0.5).ao(0.5, ground=0).mask(gloss=0.6)


@far
def mushroom_far():
    def one(x, z, h, r, tilt, dots):
        k = 9 if r > 0.3 else 7; pr = [(math.cos(q) * r * 1.03, math.sin(q) * r * 0.88) for q in np.linspace(0, math.pi / 2, 4)]; pr[-1] = (0, r * 0.88)
        c = lathe([(r * 0.94, -r * 0.05)] + pr, k, 0xFFFFFF, hard=False).mask(paint=1.0); g = lathe([(r * 0.95, -r * 0.05), (0.03, r * 0.1)], k, 0xD8FF8A, hard=False, inside=True).mask(glow=0.7); d = []
        for q, w in ([((0.1, 0.98, 0.1), 0.2), ((0.75, 0.62, 0.2), 0.17), ((-0.55, 0.75, 0.38), 0.2), ((0.1, 0.62, -0.78), 0.17), ((-0.15, 0.5, 0.88), 0.14)])[:dots]:
            v = np.array(q) / np.linalg.norm(q); t = v / np.array([1.03, 0.88, 1.03]); d.append(disc(v * r * np.array([1.03, 0.88, 1.03]) + t / np.linalg.norm(t) * r * 0.05, r * w, 0xF8FFDC, 5, t))
        return ((c + g + Mesh.join(d).mask(glow=0.35)).at(0, h, 0) + tube([(0, 0, 0), (0, h + 0.02, 0)], [0.1 * r / 0.3, 0.07 * r / 0.3], 0xF0E4FF, 5, caps=False)).rot(tilt, 0, tilt * 0.7).at(x, 0, z)
    return sway(one(0, 0, 0.6, 0.34, 4, 5) + one(0.3, 0.14, 0.32, 0.2, -10, 1) + one(-0.26, 0.2, 0.22, 0.15, 12, 1), 1, 1.5, 0.25).ao(0.5, ground=0).mask(gloss=0.7)


@far
def anemone_far():
    P = [lathe([(0.24, 0), (0.21, 0.24), (0, 0.25)], 7, 0xD8D8D8, hard=False).mask(paint=1.0)]
    for i in range(11):
        a = i * 2.39996; d = 0.064 * math.sqrt(i + 0.5); o = np.array([math.cos(a), 0, math.sin(a)]); t = d / 0.21; l = 0.5 + 0.12 * math.sin(i * 1.7); b = o * d + [0, 0.24, 0]; e = b + o * l * (0.35 + 0.6 * t) + [0, l * (0.95 - 0.4 * t), 0]
        P.append(tube([b, b + o * l * 0.3 * t + [0, l * (0.55 - 0.12 * t), 0], e], [0.044, 0.046, 0.04], sides=3, cols=[0xC8C8C8, 0xF0F0F0, 0xFFFFFF], caps=False).mask(paint=0.9)); P.append(lathe([(0, -0.075), (0.075, 0), (0, 0.075)], 4, 0xFFFFFF, hard=False).at(*e).mask(glow=0.3))
    return sway(Mesh.join(P), 0.8, 1.6, 0.8).ao(0.6, ground=0).mask(gloss=0.6)


@far
def coral_tubes_far():
    P = []; rs = np.random.RandomState(5)
    for i in range(8):
        a = i * 2.4; d = 0.07 * math.sqrt(i + 0.3) * 1.55; h = 0.42 + rs.rand() * 0.5 - d * 0.4; r = 0.085 + rs.rand() * 0.035; b = np.array([math.cos(a) * d, 0, math.sin(a) * d]); l = np.array([math.cos(a) * d * 0.8, h, math.sin(a) * d * 0.8])
        P += [tube([b, b + l], [r * 0.75, r * 1.2], sides=6, cols=[0xB4B4B4, 0xFFFFFF], caps=False).mask(paint=1.0), Mesh.join([lathe([(r * 1.2, 0), (r * 0.78, 0.02)], 6, 0xFFFFFF, hard=False).mask(paint=0.35), disc((0, 0.012, 0), r * 0.8, 0x3A1030, 6, (0, 1, 0))]).rot(90, 0, 0).mat(look(l)).at(*(b + l))]
    return Mesh.join(P).ao(0.6, ground=0).mask(gloss=0.45)


@far
def scallop_far():
    def f(u, v): a = (u - 0.5) * 2.7; r = 0.08 + v * 0.44 * (1 + 0.05 * np.cos(u * 2 * np.pi * 5)); return np.column_stack([np.sin(a) * r, 0.05 + np.sin(v * 2.4) * 0.17 + 0.03 * np.cos(u * 2 * np.pi * 5) * v, np.cos(a) * r - 0.2])
    return (sheet(f, 10, 3, lambda u, v: mix(mix(0xE8A0B8, 0xFFF0E6, np.clip(v * 1.2, 0, 1)), 0xFF9AB4, (np.sin(v * 26) > 0.6) * 0.5)) + lathe([(0, -0.05), (0.11, 0), (0, 0.06)], 5, 0xF4C8D0, hard=False).at(0, 0.06, -0.17)).mask(gloss=0.8)
