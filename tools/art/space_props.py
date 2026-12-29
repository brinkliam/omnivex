"""Stage 5. Planets have diameter 1 and are painted per vertex (no textures). Little prey planets wear faces."""
from kit import *

M, TINT = {}, {}


def model(f):
    M[f.__name__] = f
    return f


def globe(sub=4): return ball((0, 0, 0), 0.5, 0xFFFFFF, sub)
def raise_(m, d): m = m.copy(); m.P = m.P * (1 + d)[:, None]; return m.renormal()
def warpn(p, f, s, k=0.35): return p + k * np.column_stack([noise3(p, f, s) - 0.5, noise3(p, f, s + 1) - 0.5, noise3(p, f, s + 2) - 0.5])


def earth(sub=4, seed=3, sea=(0x1F6AE0, 0x4AC8F0), land=(0x4FB84A, 0xC8E06A), high=0xE8C88A, cap=0xFFFFFF, clouds=True, lvl=0.5):
    m = globe(sub); q = warpn(m.P * 2, 1.6, seed); h = fbm3(q, 1.5, 4, seed); L = smooth(lvl, lvl + 0.02, h); y = np.abs(m.P[:, 1]) * 2; c = mix(sea[0], sea[1], smooth(lvl - 0.12, lvl, h)); g = mix(land[0], land[1], noise3(q, 4, seed + 5)); g = mix(g, high, smooth(lvl + 0.12, lvl + 0.2, h)); c = mix(c, g, L); s = smooth(0.8, 0.86, y + (h - 0.5) * 0.4); c = mix(c, cap, s)
    m = raise_(m, L * 0.03 + smooth(lvl + 0.1, lvl + 0.3, h) * 0.05 + s * 0.02); m.C[:, :3] = c; m.A[:, 2] = 0.9 - 0.6 * L
    if clouds: rs = np.random.RandomState(seed); m = m + Mesh.join([blob([E((0, 0, 0), (0.12, 0.035, 0.07), 0xFFFFFF), E((0.08, 0.0, 0.02), (0.08, 0.03, 0.05), 0xFFFFFF), E((-0.09, 0, -0.01), (0.07, 0.028, 0.05), 0xFFFFFF)], 0.015, 8).at(0, 0.555, 0).rot(a, b, 0) for a, b in ((38, 20), (70, 110), (62, 200), (110, 300), (48, 285), (95, 30))]).mask(gloss=0.05, glow=0.05)
    return m


@model
def pl_earth(): return earth()
@model
def pl_ocean(): return earth(4, 21, (0x0F5AC8, 0x3AE0D8), (0xFFE39A, 0x7AD86A), 0x5AB84A, lvl=0.6)
@model
def pl_pink(): return earth(4, 33, (0xB83AD0, 0xFF8AE8), (0x6A4AF0, 0x9A8AFF), 0xF4E0FF, 0xFFF0A8, True, 0.52)


def craters(m, n, seed, rmax=0.16, depth=0.05):
    rs = np.random.RandomState(seed); d = np.zeros(len(m.P)); rim = np.zeros(len(m.P)); u = m.P / np.linalg.norm(m.P, axis=1, keepdims=True); cs = fib(n)[rs.permutation(n)]
    for c in cs: r = rmax * (0.3 + 0.7 * rs.rand() ** 2); x = np.linalg.norm(u - c, axis=1) / (r * 2); d -= np.clip(1 - x ** 2, 0, 1) ** 0.6 * depth * r / rmax * (x < 1); k = np.exp(-((x - 1.05) / 0.16) ** 2); d += k * depth * 0.5 * r / rmax; rim = np.maximum(rim, k)
    return d, rim


@model
def pl_moon():
    m = globe(4); d, rim = craters(m, 38, 2); n = fbm3(m.P, 5, 3, 1); m = raise_(m, d); m.C[:, :3] = mix(mix(0x7A7E9A, 0xC8CCE0, np.clip(0.5 + d * 9 + (n - 0.5) * 0.9, 0, 1)), 0xF4F6FF, rim * 0.7); return m.mask(gloss=0.15)


@model
def pl_mars():
    m = globe(4); d, rim = craters(m, 22, 5, 0.2); n = fbm3(warpn(m.P * 2, 1.5, 4), 1.8, 4, 6); b = np.sin(m.P[:, 1] * 22 + n * 9) * 0.5 + 0.5; m = raise_(m, d + (n - 0.5) * 0.06); y = np.abs(m.P[:, 1]) * 2; m.C[:, :3] = mix(mix(mix(0xA83A1F, 0xFF9A4A, n * 0.7 + b * 0.3), 0xFFC88A, rim * 0.6), 0xFFF4E8, smooth(0.88, 0.94, y)); return m.mask(gloss=0.2)


@model
def pl_ice():
    from hero import cracks
    m = globe(4); c = cracks(m.P, 5, 0.035, 3); n = fbm3(m.P, 3, 3, 2); m = raise_(m, -c * 0.03 + (n - 0.5) * 0.05); m.C[:, :3] = mix(mix(0x8AD8FF, 0xF4FDFF, np.clip(n * 1.3 - 0.1, 0, 1)), 0x2A7AE8, c * 0.9); m.A[:, 1] = c * 0.35; return m.mask(gloss=1.0)


@model
def pl_lava():
    from hero import cracks
    m = globe(4); c = cracks(m.P, 4.6, 0.04, 8); n = fbm3(m.P, 4, 3, 2); m = raise_(m, -c * 0.045 + (n - 0.5) * 0.06); m.C[:, :3] = mix(mix(0x2E1C28, 0x7A4A48, n), mix(0xFF4A0A, 0xFFE05A, c), smooth(0.15, 0.6, c)); m.A[:, 1] = smooth(0.15, 0.7, c); return m.mask(gloss=0.3)


def gas(cols, seed, swirl=0.09, spot=None):
    m = globe(4); q = m.P * 2; n = fbm3(q * [1, 2.2, 1], 2.0, 3, seed) - 0.5; t = np.clip((q[:, 1] + n * swirl * 5 * (0.35 + 0.65 * (1 - q[:, 1] ** 2)) + 1) / 2, 0, 0.9999) * len(cols); i = t.astype(int); C = np.stack([rgb(c) for c in cols]); f = smooth(0.72, 1.0, t - i); c = C[i] * (1 - f[:, None]) + C[np.minimum(i + 1, len(cols) - 1)] * f[:, None]
    if spot is not None: d = np.array([0.35, -0.28, -0.9]); d /= np.linalg.norm(d); u = q / np.linalg.norm(q, axis=1, keepdims=True); x = np.linalg.norm((u - d) * [1, 1.7, 1], axis=1); c = mix(c, 0xFFFFFF, (1 - smooth(0.3, 0.37, x)) * 0.7); c = mix(c, spot, 1 - smooth(0.24, 0.3, x))
    m.C[:, :3] = np.clip(c, 0, 1); return m.mask(gloss=0.55)


@model
def pl_gas(): return gas([0xB8683A, 0xF4C88A, 0xD8884A, 0xFFE8C0, 0xE8A05A, 0xFFF0D8, 0xC87840, 0xF4C88A, 0xA85A34], 4, 0.09, 0xF05A3A)
@model
def pl_blue(): return gas([0x1F3AC8, 0x3A7AF0, 0x5AB8FF, 0x2F5AE0, 0x7AD8FF, 0x3A8AF4, 0x2440C8], 9, 0.07, 0xE8FAFF)
@model
def pl_candy(): return gas([0xFF5AA8, 0xFFF0F8, 0xFF8AC8, 0x9AE8FF, 0xFFF0F8, 0xFF5AA8, 0xFFD86A, 0xFFF0F8, 0x9AE8FF, 0xFF8AC8], 13, 0.13)
@model
def pl_toxic(): return gas([0x2A8A3A, 0x8AF04A, 0xD8FF5A, 0x4AC84A, 0xEAFF8A, 0x6AE04A, 0x1F7A4A], 17, 0.16, 0x7A3AF0)


@model
def pl_ring():
    """Ring system for any planet: outer radius ~1.05 (planet radius 0.5)."""
    P, T, C, G = [], [], [], []; n = 56; rs = [0.66, 0.72, 0.735, 0.8, 0.86, 0.875, 0.93, 1.0, 1.05]; cs = [0.55, 0.8, 0.35, 0.95, 1.0, 0.4, 0.85, 0.7, 0.4]
    a = np.arange(n + 1) * 2 * np.pi / n
    for r, c in zip(rs, cs): P.append(np.column_stack([np.cos(a) * r, np.zeros(n + 1), np.sin(a) * r])); C.append(np.full((n + 1, 3), c))
    P = np.concatenate(P); T = __import__('omxart')._grid_tris(n + 1, len(rs)); m = Mesh(P, np.tile([0, 1.0, 0], (len(P), 1)), T).fix(); m.C[:, :3] = np.concatenate(C); m = m.mask(paint=1.0, gloss=0.6, glow=0.15); b = m.copy(); b.N = -b.N; b.T = b.T[:, ::-1]; return m + b


# ------------------------------------------------------------ little prey planets with faces (radius 0.5)

def face(kind=0, y=0.06):
    e = eyes((0.17, y + 0.06, 0.415), 0.115, look_dir=(0.1, 0.45, 1), iris=0x1A1C34, pupil=0x0A0A18, iris_a=58, pupil_a=56, sides=12)
    if kind == 0: mo = ball((0, y - 0.13, 0.475), (0.06, 0.075, 0.035), 0x5A1030, 2)
    elif kind == 1: mo = tube([(-0.1, y - 0.1, 0.475), (0, y - 0.16, 0.485), (0.1, y - 0.1, 0.475)], 0.02, 0x5A1030, 6)
    else: mo = tube([(-0.1, y - 0.14, 0.47), (-0.05, y - 0.1, 0.485), (0, y - 0.14, 0.485), (0.05, y - 0.1, 0.485), (0.1, y - 0.14, 0.47)], 0.018, 0x5A1030, 6)
    ck = ball((0.29, y - 0.08, 0.375), (0.055, 0.032, 0.03), 0xFF7A9A, 1).mirror(); return (e + mo + ck).rot(-38, 0, 0)      # tipped up so the camera sees the face from above


@model
def lil_earth(): return earth(3, 3, clouds=False).rot(0, 40, 0) + face(0)
@model
def lil_mars():
    m = globe(3); d, rim = craters(m, 12, 5, 0.2, 0.05); m = raise_(m, d); n = fbm3(m.P, 3, 3, 6); m.C[:, :3] = mix(mix(0xD8502A, 0xFF9A5A, n), 0xFFD0A0, rim * 0.6); return m.mask(gloss=0.4) + face(2)
@model
def lil_ice(): m = globe(3); n = fbm3(m.P, 3.5, 3, 2); m.C[:, :3] = mix(0x7AD0FF, 0xFFFFFF, np.clip(n * 1.5 - 0.2, 0, 1)); return m.mask(gloss=1.0) + face(1) + cone((0.05, 0.46, 0), (0.12, 0.78, -0.03), 0.12, 0.01, 0xB8F0FF, 6, 0xFFFFFF).mask(gloss=1)
@model
def lil_candy(): m = globe(3); a = np.arctan2(m.P[:, 0], m.P[:, 2]) + m.P[:, 1] * 5; s = np.sin(a * 4); m.C[:, :3] = np.where((s > 0)[:, None], rgb(0xFF6AB8), rgb(0xFFF4FA)); return m.mask(gloss=0.95) + face(0)
@model
def lil_saturn(): return gas([0xE8A84A, 0xFFE09A, 0xF4C06A, 0xFFF0C8, 0xF4B85A, 0xE8A04A], 4, 0.05).scale(1) .mask(gloss=0.6) + face(1) + M['pl_ring']().scale(0.86).rot(-16, 0, 12).tint(0xFFE0B0, 0.6)


# ------------------------------------------------------------ rocks, stars, machines

@model
def asteroid_a(): m = ball((0, 0, 0), (0.5, 0.38, 0.42), 0xFFFFFF, 3); d, rim = craters(m, 12, 7, 0.26, 0.09); m = raise_(m, d + (fbm3(m.P, 3.2, 3, 4) - 0.5) * 0.5); m.C[:, :3] = mix(mix(0x5A5068, 0xB8A8B0, fbm3(m.P, 5, 2, 2)), 0xE8DCD8, rim * 0.6); return m.mask(gloss=0.15).ao(0.5)
@model
def asteroid_b(): m = ball((0, 0, 0), (0.42, 0.4, 0.5), 0xFFFFFF, 3); d, rim = craters(m, 9, 3, 0.3, 0.1); m = raise_(m, d + (fbm3(m.P, 2.6, 3, 14) - 0.5) * 0.6); m.C[:, :3] = mix(mix(0x4A5272, 0x9AA8C8, fbm3(m.P, 5, 2, 9)), 0xD8E4F4, rim * 0.6); return m.mask(gloss=0.2).ao(0.5)


def flare(a, b, r, w):
    """One loop of glowing gas standing on the sun's surface (a, b = where, r = how big)."""
    u = np.linspace(0, np.pi, 13); return tube([(math.cos(t) * r, 0.47 + math.sin(t) * r * 1.25, 0) for t in u], [w * (0.35 + 0.65 * math.sin(t)) for t in u], 0xFFFFFF, 6, caps=False).rot(0, (a * 7) % 180, 0).rot(a, b, 0).mask(paint=1.0, glow=1.0)


@model
def star():
    """A little sun: boiling surface, loops of fire. The halo around it is added in the game."""
    m = globe(4); q = warpn(m.P * 2, 2.2, 4, 0.5); n = fbm3(q, 2.4, 4, 6); g = np.clip((n - 0.32) * 2.6, 0, 1); m = raise_(m, (g - 0.5) * 0.05); m.C[:, :3] = mix(mix(0xE05A48, 0xFFC8A8, smooth(0.05, 0.5, g)), 0xFFFFFF, smooth(0.45, 0.85, g)); m = m.mask(paint=1.0, glow=0.55 + 0.45 * g, gloss=0.0)
    return m + Mesh.join([flare(a, b, r, w) for a, b, r, w in ((78, 10, 0.13, 0.034), (64, 95, 0.10, 0.028), (84, 170, 0.15, 0.036), (58, 235, 0.09, 0.026), (80, 300, 0.12, 0.032), (28, 50, 0.10, 0.028), (30, 215, 0.12, 0.03))])


@model
def bh_core():
    """The nothing in the middle of a black hole, with the ring of light that never got away."""
    r = np.linspace(0, 2 * np.pi, 49); return globe(3).col(0x05030E).mask(gloss=0.0, glow=0.0) + tube([(math.cos(t) * 0.545, 0, math.sin(t) * 0.545) for t in r], 0.03, 0xFFE6B0, 6, caps=False).mask(glow=1.0)


@model
def starseed():
    """Glowing puffy star, swallowed whole."""
    a = np.arange(5) * 2 * np.pi / 5; m = blob([E((0, 0, 0), (0.24, 0.24, 0.19), 0xFFFFFF)] + [Cap((0, 0, 0), (math.sin(x) * 0.36, math.cos(x) * 0.36, 0), 0.16, 0.08, 0xFFFFFF) for x in a], 0.05, 18).mask(paint=1.0, glow=0.34, gloss=0.9)
    d = np.hypot(m.P[:, 0], m.P[:, 1])[:, None]; m.C[:, :3] = m.C[:, :3] * (1 - 0.28 * smooth(0.12, 0.42, d)); smile = tube([(math.cos(t) * 0.055, -0.05 + math.sin(t) * 0.055, 0.252) for t in np.linspace(np.pi * 1.12, np.pi * 1.88, 7)], 0.012, 0x5A2A1A, 5)
    face = eyes((0.095, 0.05, 0.212), 0.066, look_dir=(0.1, 0.1, 1), iris=0x1A1C34, pupil=0x0A0A18, iris_a=66, pupil_a=60, sides=10) + smile + Mesh.join([ball((s * 0.17, -0.035, 0.222), (0.032, 0.02, 0.014), 0xFF7A9A, 1) for s in (-1, 1)])
    return (m + face).rot(-82, 0, 0)


def galaxy(arms, seed, core=0xFFF6D8, a=0xFF7AD8, b=0x6A8AFF):
    """Flat disc for the additive glow material: colour carries the light, alpha the strength."""
    nr, na = 26, 72; P, C = [], []
    for i in range(nr):
        r = (i / (nr - 1)) ** 0.8; t = np.arange(na + 1) * 2 * np.pi / na; ph = arms * (t - 3.6 * r ** 0.72); q = np.column_stack([np.cos(t) * r * 4, np.full(na + 1, seed * 3.0), np.sin(t) * r * 4]); n = fbm3(q, 1.6, 3, seed); s = np.clip(np.cos(ph) * 0.5 + 0.5, 0, 1) ** 2.2; br = (0.16 + 0.95 * s) * (1 - smooth(0.62, 1.0, np.full(na + 1, r))) * (0.45 + 0.9 * n); br = br * smooth(0, 0.2, np.full(na + 1, r)) + np.exp(-(r / 0.13) ** 2) * 1.35; c = mix(mix(a, b, np.clip(r * 1.25 + (n - 0.5) * 0.8, 0, 1)), core, np.full(na + 1, math.exp(-(r / 0.2) ** 2))); P.append(np.column_stack([np.cos(t) * r * 0.5, np.full(na + 1, 0.05 * math.exp(-(r / 0.16) ** 2)), np.sin(t) * r * 0.5])); C.append(np.column_stack([np.clip(c, 0, 1), np.clip(br, 0, 1)]))
    m = Mesh(np.concatenate(P), np.tile([0, 1.0, 0], (nr * (na + 1), 1)), __import__('omxart')._grid_tris(na + 1, nr)).fix(); m.C = np.concatenate(C); m.A[:, 1] = 1.0; return m


@model
def galaxy_a(): return galaxy(2, 3)
@model
def galaxy_b(): return galaxy(3, 7, 0xE8FFFF, 0x5AF0E0, 0x9A5AFF)
@model
def galaxy_c(): return galaxy(4, 11, 0xFFFFFF, 0xFFB84A, 0xFF4A7A)


@model
def blackhole_disc(): m = galaxy(2, 5, 0xFFFFFF, 0xFFB03C, 0xFF3A7A); r = np.hypot(m.P[:, 0], m.P[:, 2]) * 2; m.C[:, 3] = np.clip(np.exp(-((r - 0.42) / 0.14) ** 2) * 1.2 + m.C[:, 3] * (r > 0.45) * 0.8, 0, 1) * (r > 0.3); return m


@model
def comet(): return raise_(globe(2), (fbm3(globe(2).P, 4, 2, 3) - 0.5) * 0.3).scale(0.6).col(0xBFF4FF).mask(glow=0.4, gloss=1.0) + Mesh.join([cone((math.cos(a) * 0.12, math.sin(a) * 0.12, -0.1), (math.cos(a) * 0.05, math.sin(a) * 0.05, -1.2 - 0.2 * (i % 2)), 0.15, 0.0, 0x5CC8FF, 7, 0x2A4AD8, caps=False) for i, a in enumerate(np.arange(5) * 1.2566)]).mask(glow=0.8)


def scowl(brow, r=0.5, y=0.08):
    """An angry face on the front (+z) of something round: glaring eyes, slanted brows, gritted teeth."""
    P = [eyes((0.17, y, r * 0.86), 0.115, look_dir=(0.0, -0.05, 1), iris=0xFF3A1A, pupil=0x14060A, sides=10, glint=True)]
    for q in (-1, 1): P.append(tube([(q * 0.31, y + 0.215, r * 0.78), (q * 0.19, y + 0.155, r * 0.98), (q * 0.055, y + 0.075, r * 1.04)], [0.036, 0.05, 0.04], brow, 7))
    P.append(rbox((0, y - 0.24, r * 0.84), (0.26, 0.085, 0.07), 0.03, 0x2A0A10)); P += [rbox((q * 0.075, y - 0.24, r * 0.92), (0.055, 0.05, 0.03), 0.01, 0xFFFFFF) for q in (-1, 0, 1)]
    return Mesh.join(P).rot(-34, 0, 0)      # tipped up, so the camera above sees the glare


@model
def angry_meteor():
    """Space hunter: a burning rock in a very bad mood, trailing fire."""
    from hero import cracks
    m = globe(3); c = cracks(m.P, 5.2, 0.05, 4); n = fbm3(m.P, 4, 3, 5); m = raise_(m, -c * 0.05 + (n - 0.5) * 0.22); m.C[:, :3] = mix(mix(0x4A2A3A, 0x9A6A6A, n), mix(0xFF5A0A, 0xFFE86A, c), smooth(0.15, 0.6, c)); m.A[:, 1] = smooth(0.15, 0.7, c)
    fire = Mesh.join([cone((math.cos(a) * 0.24, math.sin(a) * 0.24, -0.22), (math.cos(a) * 0.12, math.sin(a) * 0.12, -0.95 - 0.22 * (i % 2)), 0.20, 0.0, 0xFF6A1A, 7, 0xFFE05A, caps=False) for i, a in enumerate(np.arange(6) * 1.0472)]).mask(glow=0.95)
    return m.mask(gloss=0.25) + scowl(0x2E1420) + fire


@model
def angry_sun():
    """Space gunner: a furious little sun with a mane of flares."""
    m = globe(3); n = fbm3(warpn(m.P * 2, 2.2, 9, 0.5), 2.6, 3, 2); m.C[:, :3] = mix(0xFF5A2A, 0xFFE86A, np.clip(n * 2 - 0.4, 0, 1)); m = m.mask(glow=0.75, gloss=0.0)
    mane = Mesh.join([cone((math.cos(a) * 0.40, math.sin(a) * 0.40, -0.05), (math.cos(a + 0.16) * (0.74 + 0.1 * (i % 2)), math.sin(a + 0.16) * (0.74 + 0.1 * (i % 2)), -0.16), 0.15, 0.0, 0xFF8A1A, 6, 0xFFF08A, caps=False) for i, a in enumerate(np.arange(12) * np.pi / 6)]).mask(glow=1.0)
    return m + mane + scowl(0x8A1A10)


TINT = {n: ([0xFFB43C, 0xFF7AD8, 0x5CE8FF][i % 3], 0xFF9A3C) for i, n in enumerate(M)}
