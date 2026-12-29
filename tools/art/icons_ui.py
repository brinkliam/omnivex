"""Small sculpted objects used as interface icons. They face -z (the icon camera stands on the -z side), about 1 unit big."""
from omxart import *
from kit import starpts

M = {}
GOLD, GOLDL, GOLDD = 0xFFC02A, 0xFFE98A, 0xE08A12
INK, WHITE, CREAM = 0x1B1A40, 0xFFFFFF, 0xFFF4DC


def icon(f):
    M[f.__name__] = f
    return f


def shine(m, a=0xFFFFFF, amt=0.3):
    """Lighter towards the top, so flat shapes read as candy."""
    lo, hi = m.P[:, 1].min(), m.P[:, 1].max(); t = ((m.P[:, 1] - lo) / (hi - lo + 1e-9))[:, None]
    m.C[:, :3] = m.C[:, :3] * (1 - t * amt) + rgb(a) * t * amt
    return m


def flat(m, k=0.6): return m.scale(1, 1, k)


def pts(*p): return [np.array([x, y, 0.0]) for x, y in p]


def stroke(p, r, col, k=0.03, res=40, z=0.7):
    """Thick rounded marker line through the points."""
    p = pts(*p); return shine(flat(blob([Cap(a, b, r, r, col) for a, b in zip(p[:-1], p[1:])], k, res), z)).mask(gloss=0.7, glow=0.14)


def star3(r=0.5, col=GOLD, core=0.24, tip=0.075, z=0.62, res=44, hi=GOLDL):
    d = [np.array([math.sin(a), math.cos(a), 0]) for a in np.arange(5) * 2 * np.pi / 5]
    m = blob([Cap((0, 0, 0), q * (r - tip), core * r * 2, tip, col) for q in d], 0.05 * r * 2, res)
    return shine(flat(m, z), hi, 0.55).mask(gloss=0.95, glow=0.06)


# ---------------------------------------------------------------- treasure
@icon
def star(): return star3()


@icon
def star_off(): return star3(col=0x3A3F78, hi=0x545CA0).mask(gloss=0.3, glow=0)


@icon
def heart():
    m = blob([Cap((s * 0.21, 0.14, 0), (0, -0.36, 0), 0.25, 0.055, 0xFF2F55) for s in (-1, 1)], 0.045, 44)
    return shine(flat(m, 0.8), 0xFF8A9A, 0.5).mask(gloss=1.0) + ball((-0.24, 0.2, -0.185), (0.085, 0.055, 0.03), 0xFFFFFF, 2).rot(0, 0, 0).mask(glow=0.5)


@icon
def essence():
    q = np.linspace(0, 1, 34); p = [(0.40 * math.sin(math.pi * v) ** 0.95 * (1 - v) ** 0.62 * 1.42 + (0 if v < 1 else 0), -0.5 + 1.08 * v ** 1.12) for v in q]; p[0] = (0, -0.5); p[-1] = (0, 0.58)
    m = lathe(p, 40, 0xFFC21A, hard=False); t = np.clip((m.P[:, 1:2] + 0.5) / 1.0, 0, 1); m.C[:, :3] = rgb(0xFF8A12) * (1 - t) + rgb(0xFFE95A) * t
    a = np.linspace(0, 1, 26); w = tube([(0.29 * math.cos(q * 7.2 + 2.6) * (1 - 0.55 * q), -0.3 + q * 0.56, -0.29 * abs(math.sin(q * 7.2 + 2.6)) * (1 - 0.55 * q) - 0.13) for q in a], 0.035, 0xFFFBD8, 8)
    return m.mask(gloss=1.0, glow=0.22) + ball((-0.15, -0.02, -0.3), (0.05, 0.11, 0.03), 0xFFFFFF, 2).rot(0, 0, -18).mask(glow=0.7)


@icon
def shard():
    def c(x, y, z, s, a, col, lite): return lathe([(0, -0.5), (0.25, -0.26), (0.25, 0.2), (0, 0.56)], 6, col, cols=[mix(col, 0x6A2AC8, 0.35), col, lite]).rot(0, 17, a).scale(s).at(x, y, z)
    return Mesh.join([c(0.02, 0.04, 0, 0.95, -8, 0xC27BFF, 0xF2D4FF), c(-0.28, -0.24, -0.1, 0.52, 24, 0xFF8AE8, 0xFFD8F8), c(0.29, -0.27, -0.08, 0.46, -30, 0x8A9CFF, 0xD8E4FF)]).mask(gloss=1.0, glow=0.12)


@icon
def eon():
    a = np.linspace(0, 2 * np.pi, 49); p = [(0.5 * math.cos(q), 0.27 * math.sin(2 * q), 0.07 * math.sin(q)) for q in a]
    m = tube(p, 0.115, 0xA98AFF, 12, caps=False); t = np.clip(m.P[:, 0:1] + 0.5, 0, 1); m.C[:, :3] = rgb(0x6A7BFF) * (1 - t) + rgb(0xFF8AF0) * t
    return m.mask(gloss=1.0, glow=0.2)


@icon
def xp(): return badge3(0x35B8FF, 0x9AE8FF) + star3(0.27, WHITE, hi=WHITE).at(0, 0.02, -0.12)


def badge3(col, lite, rim=GOLD):
    o = [(math.sin(a) * 0.5, math.cos(a) * 0.52) for a in np.arange(6) * np.pi / 3]
    return slab(o, 0.16, rim, 0.12, plane='xy').mask(gloss=0.9) + shine(slab([(x * 0.8, y * 0.8) for x, y in o], 0.22, col, 0.1), lite, 0.6).mask(gloss=0.9)


@icon
def badge(): return badge3(0x7A4BFF, 0xC0A0FF)


@icon
def trophy():
    cup = lathe([(0, -0.02), (0.1, 0.0), (0.24, 0.08), (0.32, 0.24), (0.345, 0.5), (0.375, 0.53), (0.345, 0.56), (0.31, 0.53), (0.28, 0.3), (0, 0.16)], 30, GOLD, hard=False)
    h = tube([(0.31, 0.46, 0), (0.46, 0.46, 0), (0.52, 0.34, 0), (0.44, 0.2, 0), (0.27, 0.14, 0)], 0.045, GOLD, 8)
    base = lathe([(0, -0.26), (0.075, -0.24), (0.06, -0.1), (0.11, 0.0)], 18, GOLDD, hard=False) + lathe([(0.2, -0.36), (0.2, -0.3), (0.1, -0.23), (0, -0.23)], 24, GOLD, hard=False)
    foot = rbox((0, -0.45, 0), (0.56, 0.2, 0.4), 0.05, 0x6A3CE0) + rbox((0, -0.45, -0.19), (0.26, 0.09, 0.04), 0.02, GOLDL)
    return shine(cup + h.mirror() + base).mask(gloss=1.0) + foot.mask(gloss=0.6) + star3(0.16, WHITE, hi=WHITE).at(0, 0.32, -0.33)


@icon
def crown():
    P = [lathe([(0.44, -0.3), (0.47, -0.27), (0.47, -0.12), (0.44, -0.1), (0.46, 0.1)], 30, GOLD, hard=False), lathe([(0.44, 0.1), (0.42, -0.25)], 30, GOLDD, hard=False, inside=True), lathe([(0.41, -0.2), (0.33, 0.1), (0, 0.22)], 20, 0xE0305A, hard=False)]
    for i in range(8): a = (i + 0.5) / 8 * 2 * np.pi; d = np.array([math.sin(a), 0, math.cos(a)]); P += [cone(d * 0.45 + [0, 0.02, 0], d * 0.55 + [0, 0.42, 0], 0.14, 0.02, GOLD, 8, GOLDL, caps=False), ball(d * 0.55 + [0, 0.45, 0], 0.065, 0xFFF6D0, 2), ball(d * 0.475 + [0, -0.19, 0], 0.06, [0xFF3B5C, 0x3CB8FF, 0x5CE87A, 0xFF8AE0][i % 4], 2)]
    return Mesh.join(P).mask(gloss=1.0)


# ---------------------------------------------------------------- eggs
def shell(y0=-0.62, y1=0.62, cream=0xFFF3DA, seed=0, spots=True):
    n = 26; q = np.linspace(-1, 1, n); prof = [(0.46 * math.sqrt(max(0, 1 - v * v)) * (1 - 0.17 * v), 0.6 * v) for v in q]
    m = lathe(prof, 44, cream, hard=False); c = m.P[m.T].mean(1)
    if spots:
        for i, (a, y, r, col) in enumerate([(-100, 0.2, 0.15, 0x2FD0C8), (-58, -0.12, 0.17, 0xFF7AB8), (-128, -0.24, 0.15, 0xFFB23C), (-88, -0.42, 0.13, 0x8A7BFF), (-62, 0.36, 0.1, 0xFFB23C), (-140, 0.12, 0.1, 0xFF7AB8), (-30, 0.14, 0.13, 0x2FD0C8), (-20, -0.3, 0.13, 0x8A7BFF), (-160, -0.1, 0.12, 0x2FD0C8), (90, 0.0, 0.2, 0x2FD0C8), (40, -0.2, 0.18, 0xFF7AB8), (130, 0.2, 0.18, 0xFFB23C)]):
            rr = 0.46 * math.sqrt(1 - (y / 0.6) ** 2) * (1 - 0.17 * y / 0.6); p = np.array([math.cos(math.radians(a)) * rr, y, math.sin(math.radians(a)) * rr]); d = np.linalg.norm(m.P - p, axis=1); k = 1 - smooth(r * 0.86, r, d); m.C[:, :3] = m.C[:, :3] * (1 - k[:, None]) + rgb(col) * k[:, None]
    return m


def eggmesh():
    """Fine sphere-like grid so the painted spots stay round."""
    u, v = np.meshgrid(np.linspace(0, 2 * np.pi, 361), np.linspace(-np.pi / 2, np.pi / 2, 241)); s = np.sin(v); r = 0.46 * np.cos(v) * (1 - 0.17 * s)
    P = np.stack([np.cos(u) * r, 0.6 * s, np.sin(u) * r], -1).reshape(-1, 3); N = np.stack([np.cos(u) * np.cos(v) / 0.46, s / 0.6 + 0.12, np.sin(u) * np.cos(v) / 0.46], -1).reshape(-1, 3); N /= np.linalg.norm(N, axis=1, keepdims=True)
    from omxart import _grid_tris
    return Mesh(P, N, _grid_tris(361, 241)).col(0xFFF3DA).fix()


SPOTS = [(-100, 0.22, 0.15, 0x2FD0C8), (-60, -0.1, 0.17, 0xFF7AB8), (-128, -0.2, 0.15, 0xFFB23C), (-86, -0.4, 0.12, 0x8A7BFF), (-60, 0.38, 0.1, 0xFFB23C), (-146, 0.14, 0.12, 0xFF7AB8), (-22, 0.16, 0.13, 0x2FD0C8), (-24, -0.32, 0.13, 0x8A7BFF), (-168, -0.14, 0.12, 0x2FD0C8)]


def paintspots(m, gold=False):
    for a, y, r, col in SPOTS:
        rr = 0.46 * math.sqrt(1 - (y / 0.6) ** 2) * (1 - 0.17 * y / 0.6); p = np.array([math.cos(math.radians(a)) * rr, y, math.sin(math.radians(a)) * rr]); d = np.linalg.norm(m.P - p, axis=1); k = 1 - smooth(r * 0.95, r, d); m.C[:, :3] = m.C[:, :3] * (1 - k[:, None]) + rgb(col) * k[:, None]
    return m.mask(gloss=0.95)


def crackline(a): return 0.05 + 0.075 * (np.abs(((a * 11 / (2 * np.pi)) % 1) * 2 - 1) * 2 - 1)


@icon
def egg(): return paintspots(eggmesh())


@icon
def egg_crack():
    m = paintspots(eggmesh()); a = np.arctan2(m.P[:, 2], m.P[:, 0]); d = np.abs(m.P[:, 1] - crackline(a)); k = (1 - smooth(0.012, 0.03, d))[:, None]; m.C[:, :3] = m.C[:, :3] * (1 - k) + rgb(0x3A2A50) * k
    return m


def half(top):
    m = paintspots(eggmesh()); a = np.arctan2(m.P[:, 2], m.P[:, 0]); cl = crackline(a); y = m.P[:, 1]
    m.P[:, 1] = np.maximum(y, cl) if top else np.minimum(y, cl); keep = (y[m.T] > cl[m.T] - 0.02).any(1) if top else (y[m.T] < cl[m.T] + 0.02).any(1); m.T = m.T[keep]
    i = m.copy(); i.N = -i.N; i.T = i.T[:, ::-1]; i.P = i.P * [0.95, 0.97, 0.95]; i = i.col(0xFFD9A0).mask(gloss=0.1)
    return (m + i).fix()


@icon
def egg_top(): return half(True)


@icon
def egg_bottom(): return half(False)


# ---------------------------------------------------------------- places and things
@icon
def calendar():
    b = rbox((0, -0.05, 0), (0.86, 0.82, 0.16), 0.08, WHITE) + rbox((0, 0.27, -0.015), (0.87, 0.22, 0.17), 0.08, 0xFF4460) + Mesh.join([tube([(x, 0.3, -0.03), (x, 0.5, -0.03)], 0.045, 0x4A4F7A, 10) for x in (-0.22, 0.22)])
    d = Mesh.join([rbox((x, y, -0.09), (0.13, 0.11, 0.03), 0.02, 0xC8D4EE) for x in (-0.27, -0.09, 0.09, 0.27) for y in (0.02, -0.15, -0.32) if not (x > 0.2 and y < -0.3)])
    return (b + d).mask(gloss=0.6) + star3(0.23).at(0.12, -0.17, -0.16)


@icon
def target():
    P = [lathe([(0, 0.0), (r, 0.0), (r, 0.06), (r - 0.02, 0.08), (0, 0.08)], 34, c, axis='z').at(0, 0, 0.0 - i * 0.04) for i, (r, c) in enumerate([(0.48, 0xFF3F58), (0.37, WHITE), (0.26, 0xFF3F58), (0.14, WHITE)])]
    a, b = np.array([0.02, 0.02, -0.12]), np.array([0.46, 0.44, -0.46]); d = (b - a) / np.linalg.norm(b - a)
    f = Mesh.join([ball(b - d * 0.08 + np.array(q) * 0.055, (0.06, 0.06, 0.06), 0xFFC02A, 2) for q in ((1, -1, 0), (-1, 1, 0), (0, 0, 1))])
    return (Mesh.join(P) + tube([a, b], 0.035, 0x3A3F7A, 8) + f + cone(a, a - d * 0.1, 0.06, 0.0, 0x3A3F7A, 8)).mask(gloss=0.7)


@icon
def book():
    c = rbox((0, 0, 0.1), (0.78, 0.96, 0.07), 0.03, 0x2F7BFF) + rbox((0, 0, -0.1), (0.78, 0.96, 0.07), 0.03, 0x3F96FF) + rbox((-0.36, 0, 0), (0.1, 0.96, 0.26), 0.045, 0x2466E0) + rbox((0.02, 0, 0), (0.7, 0.88, 0.16), 0.02, 0xFFF6E0) + rbox((0.22, -0.4, -0.02), (0.1, 0.3, 0.05), 0.01, 0xFF4460)
    return c.mask(gloss=0.6) + star3(0.25).at(0.04, 0.06, -0.17)


@icon
def flask():
    g = lathe([(0, -0.5), (0.3, -0.49), (0.41, -0.42), (0.4, -0.33), (0.3, -0.12), (0.3, -0.12)], 30, 0x58E86A, hard=False) + lathe([(0.3, -0.12), (0.3, -0.1), (0.13, 0.2), (0.12, 0.4), (0.17, 0.43), (0.17, 0.48), (0.1, 0.48)], 30, 0xCDEFFF, hard=False)
    t = np.clip((g.P[:, 1:2] + 0.5) / 0.4, 0, 1); lq = (g.P[:, 1] < -0.115)[:, None]; g.C[:, :3] = np.where(lq, rgb(0x1FBF6A) * (1 - t) + rgb(0xA8FF6A) * t, g.C[:, :3])
    bub = Mesh.join([ball(c, r, 0xE8FFD0, 2) for c, r in (((-0.12, -0.3, -0.33), 0.06), ((0.1, -0.36, -0.36), 0.045), ((0.04, -0.2, -0.27), 0.05), ((0.05, 0.62, 0), 0.06), ((-0.1, 0.56, 0), 0.04))])
    return g.mask(gloss=1.0) + bub.mask(gloss=1.0, glow=0.3) + ball((-0.17, -0.17, -0.235), (0.03, 0.12, 0.02), 0xFFFFFF, 2).rot(0, 0, 0).mask(glow=0.6)


@icon
def bag():
    b = rbox((0, -0.14, 0), (0.86, 0.72, 0.4), 0.07, 0xFF5AA8, taper=(0.86, 0.86)); h = tube([(math.cos(a) * 0.2, 0.2 + math.sin(a) * 0.26, -0.12) for a in np.linspace(0, np.pi, 17)], 0.045, 0xFFE05A, 8)
    return shine(b, 0xFFB0D8, 0.4).mask(gloss=0.8) + h.mask(gloss=0.6) + star3(0.22, WHITE, hi=WHITE).at(0, -0.14, -0.24)


@icon
def gear():
    o = []; n = 8
    for i in range(n):
        for da, r in ((-0.30, 0.37), (-0.19, 0.5), (0.19, 0.5), (0.30, 0.37)): a = (i + da) * 2 * np.pi / n; o.append((math.sin(a) * r, math.cos(a) * r))
    return shine(slab(o, 0.24, 0x9FB2E8, 0.06), WHITE, 0.45).mask(gloss=0.8) + lathe([(0.27, 0), (0.27, 0.03), (0.23, 0.05), (0, 0.05)], 28, 0x6F80C0, axis='z').rot(0, 180, 0).at(0, 0, -0.12) + lathe([(0.17, 0), (0.17, 0.02), (0, 0.02)], 28, 0x22234E, axis='z').rot(0, 180, 0).at(0, 0, -0.165)


@icon
def camera():
    b = rbox((0, -0.05, 0), (0.98, 0.64, 0.3), 0.09, 0x5B63E8) + rbox((0, 0.3, 0), (0.36, 0.18, 0.24), 0.05, 0x474FD0) + rbox((0, 0.12, -0.01), (0.99, 0.1, 0.3), 0.04, WHITE) + lathe([(0, 0), (0.07, 0), (0.07, 0.05), (0, 0.05)], 16, 0xFF4460).at(-0.33, 0.27, 0)
    l = lathe([(0.29, 0), (0.29, 0.1), (0.24, 0.14), (0.2, 0.11), (0, 0.11)], 30, WHITE, cols=[0xE8EEFF, 0xE8EEFF, 0xAAB8E8, 0x20234E], axis='z').rot(0, 180, 0).at(0, -0.07, -0.13)
    return (b + l).mask(gloss=0.9) + ball((0, -0.07, -0.235), (0.17, 0.17, 0.05), 0x35B8FF, 2).mask(gloss=1.0) + ball((-0.06, 0.0, -0.285), 0.035, WHITE, 1).mask(glow=0.8) + ball((0.36, 0.3, -0.02), 0.06, GOLDL, 1)


@icon
def video():
    b = rbox((0, 0, 0), (1.0, 0.74, 0.22), 0.14, 0x7A3CF0) + rbox((0, 0, -0.03), (0.84, 0.58, 0.22), 0.1, 0xA86BFF)
    p = [(-0.12, -0.17), (0.2, 0), (-0.12, 0.17)]; t = flat(blob([Cap((*a, 0), (*c, 0), 0.055, 0.055, WHITE) for a, c in zip(p, p[1:] + p[:1])] + [E((-0.02, 0, 0), (0.09, 0.09, 0.055), WHITE)], 0.03, 36), 0.8).at(0, 0, -0.17)
    return shine(b, 0xE0C8FF, 0.35).mask(gloss=0.8) + t.mask(gloss=0.4, glow=0.25)


@icon
def lock():
    s = tube([(-0.22, 0.0, 0), (-0.22, 0.22, 0)] + [(math.cos(a) * 0.22, 0.22 + math.sin(a) * 0.24, 0) for a in np.linspace(np.pi, 0, 13)][1:] + [(0.22, 0.0, 0)], 0.065, 0xC8D2EE, 10)
    k = lathe([(0, 0), (0.085, 0), (0.085, 0.04), (0, 0.04)], 20, INK, axis='z').at(0, -0.14, -0.2) + rbox((0, -0.26, -0.18), (0.08, 0.18, 0.04), 0.02, INK)
    return s.mask(gloss=0.9) + shine(rbox((0, -0.2, 0), (0.76, 0.58, 0.34), 0.1, GOLD), GOLDL, 0.5).mask(gloss=0.9) + k


@icon
def gift():
    b = rbox((0, -0.18, 0), (0.78, 0.56, 0.6), 0.05, 0xFF4460) + rbox((0, 0.15, 0), (0.9, 0.2, 0.7), 0.05, 0xFF6A80) + rbox((0, -0.18, 0), (0.18, 0.57, 0.62), 0.02, 0xFFE05A) + rbox((0, 0.15, 0), (0.18, 0.21, 0.72), 0.02, 0xFFEE8A)
    bow = Mesh.join([tube([(0, 0.26, 0), (s * 0.13, 0.46, 0), (s * 0.3, 0.44, 0), (s * 0.27, 0.3, 0), (0, 0.26, 0)], 0.055, 0xFFE05A, 8) for s in (-1, 1)]) + ball((0, 0.28, 0), 0.08, 0xFFEE8A, 2)
    return (b + bow).mask(gloss=0.8)


@icon
def skull():
    m = blob([E((0, 0.1, 0), (0.42, 0.38, 0.36), 0xF4F0FF), E((0, -0.22, -0.05), (0.25, 0.2, 0.24), 0xE4DEF8)], 0.05, 64, cut=[E((s * 0.17, 0.02, -0.36), (0.125, 0.14, 0.16), INK) for s in (-1, 1)] + [E((0, -0.14, -0.36), (0.045, 0.06, 0.12), INK)], cutcol=0x2A2458)
    return m.mask(gloss=0.6) + Mesh.join([rbox((x, -0.4, -0.18), (0.1, 0.14, 0.1), 0.03, WHITE) for x in (-0.12, 0, 0.12)])


@icon
def clock():
    f = lathe([(0, 0), (0.46, 0), (0.48, 0.06), (0.44, 0.12), (0.38, 0.1), (0, 0.1)], 36, 0xFFB23C, cols=[0xE08A12, 0xFFB23C, 0xFFC95A, 0xFFB23C, WHITE], axis='z').rot(0, 180, 0)
    return f.mask(gloss=0.7) + stroke([(0, 0), (0, 0.24)], 0.035, INK).at(0, 0, -0.14) + stroke([(0, 0), (0.17, -0.08)], 0.035, 0xFF4460).at(0, 0, -0.14) + Mesh.join([ball((math.sin(a) * 0.31, math.cos(a) * 0.31, -0.11), 0.03, 0x8A94C8, 1) for a in np.arange(12) * np.pi / 6]) + ball((0, 0, -0.17), 0.05, INK, 1)


@icon
def bolt():
    o = [(0.12, 0.52), (-0.3, -0.06), (-0.04, -0.06), (-0.14, -0.52), (0.3, 0.1), (0.05, 0.1), (0.26, 0.52)]
    return shine(slab(o, 0.2, 0xFFC61A, 0.1, edge=0xFF9A12), 0xFFF6A0, 0.7).mask(gloss=0.9, glow=0.25)


@icon
def flame():
    a = blob([Cap((0, -0.22, 0), (0.05, 0.5, 0), 0.29, 0.02, 0xFF5A1F), Cap((-0.16, -0.2, 0), (-0.32, 0.22, 0), 0.19, 0.02, 0xFF5A1F), Cap((0.16, -0.2, 0), (0.33, 0.26, 0), 0.19, 0.02, 0xFF5A1F)], 0.035, 44)
    b = blob([Cap((0, -0.28, 0), (0.02, 0.2, 0), 0.19, 0.02, 0xFFD23C), Cap((0.08, -0.26, 0), (0.17, 0.06, 0), 0.1, 0.015, 0xFFD23C)], 0.03, 34).at(0, 0, -0.17)
    return shine(flat(a, 0.8), 0xFFA03C, 0.6).mask(gloss=0.6, glow=0.2) + shine(flat(b, 0.8), 0xFFFBD0, 0.4).at(0, 0, -0.03).mask(glow=0.45)


@icon
def bite():
    lip = tube([(math.cos(a) * 0.4, math.sin(a) * 0.36, 0) for a in np.linspace(0, 2 * np.pi, 41)], 0.1, 0x2FD8C4, 12, caps=False)
    inn = ball((0, 0, 0.08), (0.4, 0.36, 0.08), 0x7A1238, 2) + ball((0, -0.2, 0.0), (0.2, 0.13, 0.08), 0xFF6A8A, 2); P = [lip.mask(gloss=0.9), inn]
    for x, l in ((-0.24, 0.17), (-0.08, 0.22), (0.08, 0.22), (0.24, 0.17)): y = 0.36 * math.sqrt(1 - (x / 0.4) ** 2) - 0.04; P.append(cone((x, y, -0.05), (x * 0.9, y - l, -0.09), 0.085, 0.012, WHITE, 9))
    for x, l in ((-0.17, 0.15), (0.0, 0.19), (0.17, 0.15)): y = -0.36 * math.sqrt(1 - (x / 0.4) ** 2) + 0.04; P.append(cone((x, y, -0.05), (x * 0.9, y + l, -0.09), 0.08, 0.012, WHITE, 9))
    return Mesh.join(P)


@icon
def dash():
    ch = lambda x, c: stroke([(x - 0.14, 0.3), (x + 0.16, 0), (x - 0.14, -0.3)], 0.095, c, res=36)
    return ch(-0.27, 0x35C8FF) + ch(0.02, 0x8AE8FF) + ch(0.31, WHITE)


@icon
def shield():
    o = [(0, 0.52), (0.2, 0.45), (0.42, 0.42), (0.42, 0.02), (0.34, -0.2), (0.18, -0.4), (0, -0.52), (-0.18, -0.4), (-0.34, -0.2), (-0.42, 0.02), (-0.42, 0.42), (-0.2, 0.45)]
    return shine(slab(o, 0.16, 0xDDE6FF, 0.08)).mask(gloss=0.9) + shine(slab([(x * 0.78, y * 0.78) for x, y in o], 0.24, 0x3F8CFF, 0.06), 0xA8D8FF, 0.5).mask(gloss=0.9) + star3(0.2, WHITE, hi=WHITE).at(0, 0.03, -0.14)


@icon
def dice():
    m = rbox((0, 0, 0), (0.74, 0.74, 0.74), 0.13, WHITE, seg=2).mask(gloss=0.8); P = [m]
    def pip(p, n): P.append(ball(np.array(p, F) * 0.372, tuple(0.075 if q == 0 else 0.02 for q in n), 0x6A3CE0, 2))
    for x, y in ((-1, 1), (1, -1), (0, 0), (-1, -1), (1, 1)): pip((x * 0.55, y * 0.55, -1), (0, 0, 1))
    for x, z in ((-1, 1), (1, -1), (0, 0)): pip((x * 0.55, 1, z * 0.55), (0, 1, 0))
    for y, z in ((-1, 1), (1, -1)): pip((-1, y * 0.5, z * 0.5), (1, 0, 0))
    return Mesh.join(P)


@icon
def palette():
    p = blob([E((0, 0, 0), (0.5, 0.4, 0.07), 0xE8A868), E((0.12, 0.12, 0), (0.36, 0.3, 0.07), 0xE8A868)], 0.05, 40, cut=[E((0.2, -0.22, 0), (0.1, 0.09, 0.3), 0)])
    return shine(p, 0xFFD8A0, 0.4).mask(gloss=0.7) + Mesh.join([ball((x, y, -0.09), (0.095, 0.085, 0.05), c, 2) for x, y, c in ((-0.33, 0.02, 0xFF4460), (-0.2, 0.22, 0xFFC02A), (0.04, 0.29, 0x4CE070), (0.27, 0.2, 0x35B8FF), (-0.22, -0.2, 0xB06BFF))]).mask(gloss=1.0)


@icon
def leaf():
    from pond_life import petal
    return Mesh.join([petal((0, -0.45, 0), d, l, w, 0x2FB84A, 0xA8F06A, 0.12) for d, l, w in (((0, 1, -0.15), 1.0, 0.36), ((-0.75, 0.75, 0.05), 0.72, 0.28), ((0.75, 0.75, 0.05), 0.72, 0.28))]).mask(gloss=0.7)


@icon
def note():
    return (ball((-0.24, -0.32, 0), (0.17, 0.13, 0.1), 0xFF6AD5, 2).rot(0, 0, 0) + ball((0.24, -0.24, 0), (0.17, 0.13, 0.1), 0xFF6AD5, 2) + tube([(-0.1, -0.3, 0), (-0.1, 0.36, 0)], 0.045, 0xFF6AD5, 8) + tube([(0.38, -0.22, 0), (0.38, 0.44, 0)], 0.045, 0xFF6AD5, 8) + tube([(-0.1, 0.34, 0), (0.38, 0.44, 0)], 0.085, 0xFFA0E8, 8)).mask(gloss=0.9)


@icon
def speaker():
    b = slab([(-0.46, -0.14), (-0.28, -0.14), (-0.03, -0.38), (-0.03, 0.38), (-0.28, 0.14), (-0.46, 0.14)], 0.2, WHITE, 0.05, 0xB9C6FF)
    w = Mesh.join([stroke([(-0.02 + r * math.cos(a), r * math.sin(a)) for a in np.linspace(-0.8, 0.8, 11)], 0.055, 0x35C8FF, res=44) for r in (0.22, 0.44)])
    return b.mask(gloss=0.8) + w


@icon
def buzz():
    p = rbox((0, 0, 0), (0.42, 0.8, 0.1), 0.07, 0x3A3F80) + rbox((0, 0.02, -0.04), (0.34, 0.62, 0.05), 0.03, 0x5CF0E0)
    w = [stroke([(s * x, 0.2), (s * (x + 0.07), 0.07), (s * (x - 0.02), -0.07), (s * (x + 0.05), -0.2)], 0.035, 0xFFC02A, res=30) for s in (-1, 1) for x in (0.34,)]
    return p.mask(gloss=0.8) + Mesh.join(w)


@icon
def pointer():
    return shine(flat(blob([Cap((0, 0.38, 0), (-0.32, -0.3, 0), 0.07, 0.09, GOLD), Cap((0, 0.38, 0), (0.32, -0.3, 0), 0.07, 0.09, GOLD), Cap((-0.32, -0.3, 0), (0, -0.14, 0), 0.09, 0.09, GOLD), Cap((0.32, -0.3, 0), (0, -0.14, 0), 0.09, 0.09, GOLD), E((0, 0.02, 0), (0.17, 0.24, 0.09), GOLD)], 0.04, 40), 0.9), GOLDL, 0.5).mask(gloss=0.9)


@icon
def alert(): return star3(col=0xFF3F58, hi=0xFF9AA8)


@icon
def siren():
    d = lathe([(0.3, -0.2), (0.3, 0.12), (0.22, 0.32), (0.1, 0.4), (0, 0.42)], 26, 0xFF2F48, hard=False); r = [stroke([(math.cos(a) * 0.44, 0.1 + math.sin(a) * 0.44), (math.cos(a) * 0.58, 0.1 + math.sin(a) * 0.58)], 0.035, 0xFFC02A, res=16) for a in np.radians((20, 55, 125, 160))]
    return shine(d, 0xFF9AA0, 0.5).mask(gloss=1.0, glow=0.35) + rbox((0, -0.3, 0), (0.84, 0.2, 0.6), 0.06, 0x4A5088).mask(gloss=0.6) + Mesh.join(r)


# ---------------------------------------------------------------- plain signs (white)
@icon
def pause(): return stroke([(-0.18, 0.26), (-0.18, -0.26)], 0.12, WHITE) + stroke([(0.18, 0.26), (0.18, -0.26)], 0.12, WHITE)


@icon
def play():
    p = [(-0.22, -0.32), (0.34, 0), (-0.22, 0.32)]
    return flat(blob([Cap((*a, 0), (*c, 0), 0.09, 0.09, WHITE) for a, c in zip(p, p[1:] + p[:1])] + [E((-0.06, 0, 0), (0.18, 0.18, 0.09), WHITE)], 0.04, 40), 0.8).mask(gloss=0.6)


@icon
def close(): return stroke([(-0.3, 0.3), (0.3, -0.3)], 0.105, WHITE) + stroke([(-0.3, -0.3), (0.3, 0.3)], 0.105, WHITE)


@icon
def check(): return stroke([(-0.36, 0.0), (-0.1, -0.27), (0.38, 0.28)], 0.105, 0x5CF07A)


@icon
def back(): return stroke([(0.16, 0.34), (-0.2, 0), (0.16, -0.34)], 0.11, WHITE)


@icon
def next(): return stroke([(-0.16, 0.34), (0.2, 0), (-0.16, -0.34)], 0.11, WHITE)


@icon
def plus(): return stroke([(-0.34, 0), (0.34, 0)], 0.115, WHITE) + stroke([(0, -0.34), (0, 0.34)], 0.115, WHITE)


@icon
def minus(): return stroke([(-0.34, 0), (0.34, 0)], 0.115, WHITE)


@icon
def up(): return stroke([(-0.32, -0.12), (0, 0.22), (0.32, -0.12)], 0.115, 0x5CF07A)


# ---------------------------------------------------------------- powers that a loose body part would not explain
TEAL, TEALL, ORG, ORGL = 0x1FD4BC, 0x9AF7E6, 0xFF7A2A, 0xFFC27A


@icon
def pow_plates():
    def sc(x, y, z, r, a, b): return shine(flat(blob([E((0, 0, 0), (0.34, 0.27, 0.2), a), Cap((0, 0, 0), (0, -0.3, 0), 0.25, 0.05, a)], 0.05, 34), 0.8), b, 0.55).rot(0, 0, r).at(x, y, z)
    return (sc(0, 0.3, 0.12, 0, TEAL, TEALL) + sc(-0.25, 0.02, 0.02, -10, ORG, ORGL) + sc(0.25, 0.02, 0.0, 10, ORG, ORGL) + sc(0, -0.2, -0.14, 0, TEAL, TEALL)).mask(gloss=1.0)


@icon
def pow_maw():
    m = bite(); m.C[:, :3] = np.where((np.abs(m.C[:, :3] - rgb(0x2FD8C4)).sum(1) < 0.05)[:, None], rgb(0xFF4F9A), m.C[:, :3]); return m + ball((-0.3, 0.42, 0.0), 0.12, WHITE, 2) + ball((0.3, 0.42, 0.0), 0.12, WHITE, 2) + ball((-0.28, 0.42, -0.09), 0.06, INK, 2) + ball((0.28, 0.42, -0.09), 0.06, INK, 2)


@icon
def pow_bulk():
    m = blob([Cap((-0.42, -0.34, 0), (0.08, -0.3, 0), 0.15, 0.17, TEAL), E((-0.1, -0.12, 0), (0.24, 0.2, 0.19), TEAL), Cap((0.14, -0.3, 0), (0.24, 0.18, 0), 0.16, 0.11, TEAL), E((0.2, 0.32, 0), (0.19, 0.17, 0.17), TEAL)], 0.05, 44)
    return shine(m, TEALL, 0.45).mask(gloss=0.95) + Mesh.join([ball((0.06 + i * 0.09, 0.36 - i * 0.015, -0.13), (0.055, 0.075, 0.06), TEALL, 2) for i in range(4)]) + Mesh.join([stroke([(-0.3 + 0.17 * i, 0.24 + 0.05 * i), (-0.33 + 0.17 * i, 0.4 + 0.05 * i)], 0.035, ORG, res=16) for i in range(2)])


@icon
def pow_acid():
    d = essence(); y = np.clip(d.P[:, 1:2] + 0.5, 0, 1); d.C[:, :3] = rgb(0x4CC81E) * (1 - y) + rgb(0xE6FF5A) * y; d = d.scale(0.92)
    return d + ball((0.42, 0.12, 0), 0.12, 0xC8F53A, 2).mask(gloss=1.0) + ball((-0.42, 0.3, 0), 0.08, 0xC8F53A, 2).mask(gloss=1.0) + ball((-0.14, -0.2, -0.33), (0.075, 0.09, 0.05), INK, 2) + ball((0.14, -0.2, -0.33), (0.075, 0.09, 0.05), INK, 2) + rbox((0, -0.36, -0.29), (0.14, 0.05, 0.05), 0.02, INK)


@icon
def pow_mend():
    m = heart(); hit = m.C[:, 0] > 0.97; m.C[:, :3] = np.where((m.C[:, 1:2] < 0.9), m.C[:, [1, 0, 2]] * [0.9, 0.92, 0.9], m.C[:, :3]); return m + stroke([(-0.17, 0.02), (0.17, 0.02)], 0.065, WHITE, res=20).at(0, 0, -0.22) + stroke([(0, 0.19), (0, -0.15)], 0.065, WHITE, res=24).at(0, 0, -0.22)


@icon
def pow_hide():
    from pond_life import petal
    e = Mesh.join([ball((s * 0.17, -0.02, -0.18), 0.155, WHITE, 2) + ball((s * 0.15, -0.02, -0.29), 0.085, INK, 2) + ball((s * 0.15 - 0.03, 0.03, -0.36), 0.026, WHITE, 1) for s in (-1, 1)]).mask(gloss=1.0)
    lv = Mesh.join([petal((0.06 * k, -0.42, 0.06 * abs(k) - 0.02), (0.42 * k, 1, 0.1), 1.0 - 0.13 * abs(k), 0.3, 0x2FA84A if k % 2 else 0x3FC85A, 0xB8F07A, 0.1) for k in (-2, -1, 0, 1, 2)])
    fr = Mesh.join([petal((0.13 * k, -0.52, -0.3), (0.5 * k, 1, 0), 0.5, 0.24, 0x2FB84A, 0x9AE86A, 0.1) for k in (-2, -1, 0, 1, 2)]); return lv.mask(gloss=0.6) + e + fr.mask(gloss=0.6)


@icon
def pow_crush():
    P = []
    for s in (1, -1):
        jaw = tube([(math.cos(a) * 0.42, s * (0.1 + math.sin(a) * 0.34), 0) for a in np.linspace(0, np.pi, 19)], 0.1, 0xA9B6D8, 10); P.append(jaw)
        for a in np.linspace(0.32, np.pi - 0.32, 5): p = np.array([math.cos(a) * 0.4, s * (0.1 + math.sin(a) * 0.32), -0.02]); P.append(cone(p, p + np.array([-math.cos(a) * 0.14, -s * (0.1 + 0.13 * math.sin(a)), -0.03]), 0.085, 0.01, WHITE, 8))
    return Mesh.join(P).mask(gloss=1.0) + Mesh.join([ball((s * 0.45, 0, -0.02), 0.12, ORG, 2) for s in (-1, 1)]).mask(gloss=0.9)


@icon
def pow_spines():
    b = ball((0, -0.34, 0), (0.44, 0.3, 0.36), TEAL, 3); P = [shine(b, TEALL, 0.4)]
    for a, l in ((-62, 0.5), (-32, 0.68), (0, 0.8), (32, 0.68), (62, 0.5)): r = math.radians(a); d = np.array([math.sin(r), math.cos(r), -0.12]); o = np.array([math.sin(r) * 0.32, -0.34 + math.cos(r) * 0.22, 0]); P.append(cone(o, o + d * l, 0.12, 0.008, ORG, 10, 0xFFE2A8))
    for a in (-46, -15, 15, 46): r = math.radians(a); d = np.array([math.sin(r), math.cos(r) * 0.7, -0.75]); d /= np.linalg.norm(d); o = np.array([math.sin(r) * 0.28, -0.3, -0.26]); P.append(cone(o, o + d * 0.3, 0.075, 0.006, ORG, 8, 0xFFE2A8))
    return Mesh.join(P).mask(gloss=0.95)
