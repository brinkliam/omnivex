"""Street and garden props for the town and the neon city. World units, base y = 0."""
from kit import *
from town_build import bushy

M, TINT = {}, {}


def model(f):
    M[f.__name__] = f
    return f


def sw(m, lo, hi, k=1.0): return m.w(tail=lambda p, n: np.clip((p[:, 1] - lo) / (hi - lo), 0, 1.2) ** 1.3 * k)


def canopy(parts, r, seed, res=30, puffs=8, size=0.5):
    """Leafy cloud of round puffs in grey values: the tint supplies the season."""
    B = []; rs = np.random.RandomState(seed)
    for c, q in parts:
        q = np.ones(3) * np.array(q, F); c = np.array(c, F); B.append(E(c, q * 0.84, 0xFFFFFF)); a0 = rs.rand() * 6.28
        for i in range(puffs):
            y = 1 - (i + 0.35) / puffs * 1.5; h = math.sqrt(max(0, 1 - y * y)); a = a0 + i * 2.39996; k = q.mean() * size * (0.85 + 0.35 * rs.rand()); B.append(E(c + np.array([math.cos(a) * h, y, math.sin(a) * h]) * (q - k * 0.55), k, 0xFFFFFF))
    m = blob(B, r * 0.035, res); lo, hi = m.P[:, 1].min(), m.P[:, 1].max(); v = np.clip(0.52 + 0.3 * smooth(-0.5, 0.9, m.N[:, 1]) + 0.18 * (m.P[:, 1] - lo) / (hi - lo), 0, 1); m.C[:, :3] = v[:, None]; return m.mask(paint=1.0, gloss=0.35)


@model
def tree_a():
    t = tube([(0, -0.1, 0), (0.05, 0.9, 0), (0, 1.7, 0.03)], [0.3, 0.2, 0.18], 0x9A6A44, 7, caps=False) + tube([(0.04, 1.1, 0), (0.6, 1.8, 0.1)], [0.12, 0.08], 0x9A6A44, 5, caps=False)
    return (t + canopy([((0, 2.7, 0), (1.15, 1.05, 1.15)), ((0.75, 2.2, 0.15), 0.72), ((-0.75, 2.3, -0.1), 0.75), ((0.1, 2.25, -0.75), 0.7), ((0, 3.4, 0.05), 0.72)], 1.2, 3)).ao(0.75, ground=0)


@model
def tree_b():
    """Tall layered fir."""
    P = [tube([(0, -0.1, 0), (0, 1.0, 0)], [0.24, 0.2], 0x8A5A3A, 7, caps=False)]
    for i in range(4):
        r = 1.28 - i * 0.27; y = 0.75 + i * 0.82; a = np.linspace(0, 2 * np.pi, 23); rr = r * (1 + 0.1 * np.cos(a * 11)); pr = np.array([[0, y + 1.35, 0]]); ring = np.column_stack([np.cos(a) * rr, y + 0.06 * np.cos(a * 11), np.sin(a) * rr]); mid = np.column_stack([np.cos(a) * rr * 0.52, np.full(23, y + 0.62), np.sin(a) * rr * 0.52]); V = np.concatenate([ring, mid, np.repeat(pr, 23, 0)]); T = __import__('omxart')._grid_tris(23, 3)
        nn = np.concatenate([np.column_stack([np.cos(a), np.full(23, 0.65), np.sin(a)])] * 3); nn /= np.linalg.norm(nn, axis=1, keepdims=True); m = Mesh(V, nn, T); g = np.repeat([0.66, 0.84, 1.0], 23) * (0.86 + 0.05 * i); m.C[:, :3] = g[:, None]; P.append(m.fix().mask(paint=1.0, gloss=0.15)); u = disc((0, y + 0.03, 0), r * 0.98, 0x5A5A5A, 14, (0, -1, 0)).mask(paint=1.0); P.append(u)
    return Mesh.join(P).ao(0.6, ground=0)


@model
def tree_c():
    """Cherry-blossom / candyfloss tree: wide, flat, several puffs."""
    t = tube([(0, -0.1, 0), (0.12, 0.8, 0), (-0.05, 1.5, 0)], [0.28, 0.2, 0.17], 0x7A5148, 7, caps=False) + tube([(0, 1.2, 0), (0.85, 2.1, 0.2)], [0.13, 0.08], 0x7A5148, 5, caps=False) + tube([(0, 1.3, 0), (-0.8, 2.15, -0.2)], [0.13, 0.08], 0x7A5148, 5, caps=False)
    return (t + canopy([((0.95, 2.4, 0.2), (0.82, 0.58, 0.8)), ((-0.9, 2.45, -0.2), (0.85, 0.6, 0.82)), ((0.05, 2.85, 0.1), (1.0, 0.65, 0.95)), ((0.1, 2.3, -0.75), (0.7, 0.5, 0.6))], 1.0, 9)).ao(0.75, ground=0)


@model
def palm():
    P = [tube([(0, -0.1, 0), (0.12, 1.2, 0), (0.42, 2.5, 0), (0.75, 3.3, 0)], [0.24, 0.17, 0.14, 0.13], 0xC09A6A, 7).tint(0x8A6A48, lambda p, n: (np.sin(p[:, 1] * 16) > 0.3) * 0.7)]
    from pond_props import blade
    for i in range(9): a = i * 0.698; P.append(blade((0.75, 3.3, 0), (math.cos(a), 0.45 + 0.2 * (i % 2), math.sin(a)), 1.9, 0.62, 0x3FA85A, 0xA8E06A, 0.55, 6)); b = P[-1].copy(); b.N = -b.N; b.T = b.T[:, ::-1]; P.append(b.tint(0x2A7A44, 0.5))
    P += [ball((0.75 + math.cos(a) * 0.18, 3.15, math.sin(a) * 0.18), 0.14, 0x8A5A34, 1) for a in (0.5, 2.6, 4.7)]
    return sw(Mesh.join(P), 1.0, 3.6, 0.5).ao(0.4, ground=0)


@model
def bush():
    m = blob([E((0, 0.3, 0), (0.6, 0.42, 0.55), 0x4FAA48)] + [E((math.cos(a) * d, h, math.sin(a) * d), r, 0x5CB84E) for a, d, h, r in ((0, 0, 0.62, 0.36), (0.4, 0.46, 0.34, 0.33), (1.6, 0.42, 0.4, 0.3), (2.7, 0.5, 0.3, 0.32), (3.9, 0.42, 0.38, 0.33), (5.1, 0.45, 0.32, 0.31))], 0.03, 28)
    return m.tint(0xB4EC80, lambda p, n: smooth(0.1, 0.95, n[:, 1]) * smooth(0.1, 0.9, p[:, 1]) * 0.85).mask(gloss=0.3).ao(0.6, ground=0)


@model
def flowers():
    """A little bed of tulips."""
    P = []; rs = np.random.RandomState(6)
    for i in range(9): x, z = (i % 3 - 1) * 0.42 + rs.rand() * 0.14, (i // 3 - 1) * 0.42 + rs.rand() * 0.14; h = 0.4 + rs.rand() * 0.2; P += [tube([(x, 0, z), (x, h, z)], 0.025, 0x4AA84A, 4, caps=False), cone((x, h - 0.02, z), (x, h + 0.2, z), 0.1, 0.13, 0xFFFFFF, 6).mask(paint=1.0), ball((x + 0.07, 0.12, z), (0.12, 0.04, 0.05), 0x5CC050, 0)]
    return sw(Mesh.join(P), 0, 0.7, 0.5)


@model
def lamp():
    return (tube([(0, 0, 0), (0, 4.4, 0)], [0.13, 0.08], 0x3E4660, 7) + lathe([(0.32, 0), (0.3, 0.2), (0.14, 0.4)], 10, 0x3E4660) + tube([(0, 4.3, 0), (0, 4.9, -0.25), (0, 5.0, -0.8)], 0.07, 0x3E4660, 6) + lathe([(0.12, 0.3), (0.42, 0.0), (0.4, -0.05)], 12, 0x3E4660).at(0, 4.85, -0.95) + ball((0, 4.78, -0.95), (0.27, 0.19, 0.27), 0xFFF0B0, 1).mask(glow=1.0)).mask(gloss=0.6)


@model
def lamp_neon():
    return (tube([(0, 0, 0), (0, 5.2, 0)], [0.16, 0.11], 0x2A2F4A, 7) + rbox((0, 2.8, -0.02), (0.1, 4.2, 0.34), 0.03, 0xFFFFFF).mask(paint=1.0, glow=1.0) + rbox((0, 5.3, -0.55), (0.3, 0.16, 1.6), 0.06, 0x2A2F4A) + rbox((0, 5.2, -0.6), (0.2, 0.06, 1.3), 0.02, 0xFFFFFF).mask(paint=0.6, glow=1.0) + rbox((0, 0.15, 0), (0.6, 0.3, 0.6), 0.08, 0x3A4060)).mask(gloss=0.8)


@model
def bench():
    return (Mesh.join([rbox((0, 0.5, -0.22 + i * 0.2), (1.9, 0.08, 0.16), 0.03, 0xC98A50) for i in range(3)] + [rbox((0, 0.72 + i * 0.2, 0.32 + i * 0.03), (1.9, 0.15, 0.07), 0.03, 0xC98A50) for i in range(2)] + [rbox((s * 0.75, 0.25, 0.02), (0.1, 0.5, 0.55), 0.03, 0x3E4660) for s in (-1, 1)]))


@model
def hydrant(): return (lathe([(0.24, 0), (0.24, 0.1), (0.17, 0.12), (0.17, 0.58), (0.23, 0.6), (0.23, 0.66), (0.14, 0.82), (0.05, 0.88), (0, 0.89)], 12, 0xE8382E, hard=False) + tube([(-0.27, 0.42, 0), (0.27, 0.42, 0)], 0.085, 0xF4C83A, 8) + ball((0, 0.42, -0.2), (0.1, 0.1, 0.07), 0xF4C83A, 1)).mask(gloss=0.8)


@model
def mailbox(): return (tube([(0, 0, 0), (0, 0.8, 0)], 0.06, 0xE8E0D4, 5) + tube([(0, 0.95, -0.3), (0, 0.95, 0.3)], 0.2, 0x3C7AE8, 10) + rbox((0, 0.85, 0), (0.4, 0.2, 0.6), 0.03, 0x3C7AE8) + rbox((0.23, 1.1, 0.05), (0.04, 0.3, 0.12), 0.01, 0xE8382E)).mask(gloss=0.8)


@model
def fence():
    """Picket fence, 4 units long along x."""
    return Mesh.join([rbox((0, y, 0), (4, 0.09, 0.06), 0.02, 0xFFFFFF) for y in (0.32, 0.68)] + [slab([(-0.12, 0), (0.12, 0), (0.12, 0.82), (0, 0.98), (-0.12, 0.82)], 0.06, 0xFFFFFF).at(-1.8 + i * 0.4, 0, -0.05) for i in range(10)])


@model
def hedge():
    m = blob([Bx((0, 0.4, 0), (3.8, 0.8, 0.66), 0.25, 0x4FAA48)] + [E((-1.68 + i * 0.373, 0.62 + 0.08 * math.sin(i * 2.6), 0.13 * (-1) ** i), (0.32, 0.36, 0.36), 0x58B24C) for i in range(10)], 0.05, 40).tint(0xB4EC80, lambda p, n: smooth(0.2, 0.95, n[:, 1]) * smooth(0.3, 0.9, p[:, 1]) * 0.8); return m.ao(0.5, ground=0)


@model
def pool():
    r = lathe([(2.3, 0.0), (2.45, 0.06), (2.45, 0.2), (2.05, 0.22), (2.0, 0.1)], 26, 0xFFF6EA, hard=False).scale(1.25, 1, 0.85); w = lathe([(2.03, 0.14), (0, 0.14)], 26, 0x48D2F0).scale(1.25, 1, 0.85).tint(0xC8F8FF, lambda p, n: (np.sin(p[:, 0] * 4 + p[:, 2] * 3) > 0.7) * 0.6).mask(gloss=1.0, glow=0.12)
    f = tube([(1.0 + math.cos(a) * 0.5, 0.24, 0.3 + math.sin(a) * 0.5) for a in np.linspace(0, 2 * np.pi, 21)], 0.17, 0xFF5A7A, 7, caps=False); f = f.tint(0xFFFFFF, lambda p, n: (np.sin(np.arctan2(p[:, 2] - 0.3, p[:, 0] - 1) * 4) > 0) * 1.0); b = rbox((-3.2, 0.32, 0.6), (0.8, 0.1, 1.9), 0.04, 0xFFFFFF) + rbox((-3.2, 0.62, 1.45), (0.8, 0.1, 0.8), 0.04, 0xFFFFFF).rot(0, 0, 0); return r + w + f + b


@model
def trampoline(): return lathe([(1.35, 0.72), (0, 0.72)], 20, 0x2E3550) + tube([(math.cos(a) * 1.42, 0.72, math.sin(a) * 1.42) for a in np.linspace(0, 2 * np.pi, 25)], 0.13, 0x3C8AF0, 7, caps=False) + Mesh.join([tube([(math.cos(a) * 1.35, 0, math.sin(a) * 1.35), (math.cos(a) * 1.35, 0.7, math.sin(a) * 1.35)], 0.05, 0xC8D0DE, 5) for a in np.arange(6) * 1.047])


@model
def parasol():
    P = []
    for i in range(8): a0, a1 = i * np.pi / 4, (i + 1) * np.pi / 4; q = [(math.cos(a0) * 1.35, 1.85, math.sin(a0) * 1.35), (math.cos((a0 + a1) / 2) * 1.35, 1.8, math.sin((a0 + a1) / 2) * 1.35), (math.cos(a1) * 1.35, 1.85, math.sin(a1) * 1.35), (0, 2.5, 0)]; n = np.array([math.cos((a0 + a1) / 2) * 0.45, 0.89, math.sin((a0 + a1) / 2) * 0.45]); P.append(Mesh(q, np.tile(n, (4, 1)), [(0, 1, 3), (1, 2, 3)]).col(0xFFFFFF).fix().mask(paint=1.0 if i % 2 else 0.0))
    return Mesh.join(P) + tube([(0, 0, 0), (0, 2.55, 0)], 0.05, 0xE8E0D4, 5) + lathe([(0.62, 0.72), (0.62, 0.8), (0, 0.8)], 14, 0xFFFFFF) + Mesh.join([lathe([(0.24, 0), (0.22, 0.44), (0, 0.44)], 8, 0xFFD23C).at(math.cos(a) * 0.95, 0, math.sin(a) * 0.95) for a in (0.6, 2.4, 4.3)]) + ball((0.2, 0.88, -0.1), 0.1, 0xFF9A3C, 1) + ball((-0.15, 0.88, 0.1), (0.07, 0.12, 0.07), 0xFF6A8A, 1)


@model
def fountain():
    b = lathe([(3.0, 0), (3.1, 0.12), (3.1, 0.7), (2.7, 0.75), (2.65, 0.5)], 26, 0xE8E0EC, hard=False) + lathe([(2.68, 0.55), (0, 0.55)], 26, 0x5AD0F0).tint(0xD8FAFF, lambda p, n: (np.sin(np.hypot(p[:, 0], p[:, 2]) * 8) > 0.4) * 0.6).mask(gloss=1.0, glow=0.1) + lathe([(0.55, 0.5), (0.35, 0.8), (0.3, 1.5), (1.4, 1.75), (1.45, 1.9), (1.2, 1.85)], 20, 0xE8E0EC, hard=False) + lathe([(1.25, 1.84), (0, 1.84)], 20, 0x5AD0F0).mask(gloss=1.0, glow=0.1) + lathe([(0.2, 1.8), (0.16, 2.5), (0.5, 2.65), (0.5, 2.72), (0, 2.72)], 14, 0xE8E0EC, hard=False)
    j = Mesh.join([tube([(math.cos(a) * r, y, math.sin(a) * r) for r, y in ((0.1, 2.7), (0.5, 3.15), (0.95, 2.9), (1.25, 2.0))], [0.09, 0.08, 0.07, 0.05], 0xD8F6FF, 5) for a in np.arange(8) * 0.785]).mask(gloss=1.0, glow=0.15); return (b + j + ball((0, 2.95, 0), (0.2, 0.36, 0.2), 0xEAFCFF, 1).mask(glow=0.2)).ao(0.5, ground=0)


@model
def statue():
    """The town founder: a golden hot dog on a plinth. Harrowgate has priorities."""
    p = rbox((0, 0.7, 0), (2.4, 1.4, 1.8), 0.08, 0xC8C0D4) + rbox((0, 1.45, 0), (2.8, 0.2, 2.2), 0.06, 0xE8E0EC) + rbox((0, 0.12, 0), (3.0, 0.24, 2.4), 0.06, 0xE8E0EC) + quads([(0, 0.8, -0.92)], (0, 0, -1), 0.8, 0.3, 0xFFC83A, gloss=1)
    b = blob([Cap((-1.2, 0, -0.32), (1.2, 0, -0.32), 0.42, 0.42, 0xF0B050), Cap((-1.2, 0, 0.32), (1.2, 0, 0.32), 0.42, 0.42, 0xF0B050)], 0.08, 26) + tube([(-1.65, 0.33, 0), (-0.8, 0.4, 0), (0.8, 0.4, 0), (1.65, 0.33, 0)], [0.32, 0.36, 0.36, 0.32], 0xD8502E, 12) + tube([(x, 0.76, 0.17 * math.sin(x * 6)) for x in np.linspace(-1.4, 1.4, 21)], 0.075, 0xFFD83C, 6)
    return (p + b.mask(gloss=1.0).rot(-26, 0, 0).at(0, 2.35, 0)).ao(0.6, ground=0)


@model
def trafficlight(): return tube([(0, 0, 0), (0, 3.6, 0), (0.1, 3.9, 0), (1.6, 4.0, 0)], 0.09, 0x3E4660, 6) + rbox((1.6, 3.45, 0), (0.42, 1.15, 0.34), 0.08, 0x2A2F40) + Mesh.join([disc((1.6, 3.8 - i * 0.35, -0.18), 0.13, c, 10, (0, 0, -1)).mask(glow=g) for i, (c, g) in enumerate(((0xFF4040, 1.0), (0xFFC83A, 0.2), (0x4AE87A, 0.2)))])


@model
def busstop(): return rbox((0, 2.5, 0.2), (3.6, 0.14, 1.6), 0.05, 0xE8504A) + Mesh.join([tube([(x, 0, 0.8), (x, 2.5, 0.8)], 0.06, 0x3E4660, 5) for x in (-1.6, 1.6)]) + rbox((0, 1.3, 0.85), (3.2, 1.9, 0.05), 0.01, 0xBFE8FF).mask(gloss=1.0) + rbox((-0.4, 0.5, 0.5), (2.2, 0.1, 0.5), 0.03, 0xC98A50) + rbox((-0.4, 0.25, 0.5), (0.1, 0.5, 0.4), 0.02, 0x3E4660) + rbox((1.62, 1.35, 0.1), (0.12, 1.6, 1.0), 0.04, 0xFFE08A).mask(glow=0.7)


@model
def billboard():
    c = rbox((0, 5.0, 0), (6.4, 3.4, 0.3), 0.08, 0xFFFFFF) + quads([(0, 5.0, -0.17)], (0, 0, -1), 3.0, 1.52, 0xFF5AA0, 0xFFB03C, glow=0.35); ey = eyes((0.42, 5.35, -0.22), 0.36, look_dir=(0.1, -0.1, -1), iris=0x1A1A28, sides=12).rot(0, 0, 0)
    m = ball((-1.1, 4.75, -0.2), (0.95, 0.95, 0.12), 0x25D9C2, 2) + Mesh.join([ball((-1.1 + s * 0.35, 5.0, -0.32), 0.25, 0xFFFFFF, 1) + ball((-1.1 + s * 0.35, 4.98, -0.5), 0.12, 0x14141E, 1) for s in (-1, 1)]) + rbox((-1.1, 4.45, -0.34), (0.9, 0.32, 0.1), 0.05, 0x5A1030); t = text("EAT ME", (1.35, 5.2, -0.2), 0.115, 0xFFFFFF, glow=0.8)
    return c + m + t + Mesh.join([tube([(x, 0, 0.1), (x, 3.4, 0.1)], 0.16, 0x5A6480, 7) for x in (-2.2, 2.2)]) + Mesh.join([ball((x, 6.85, -0.35), 0.14, 0xFFF0B0, 1).mask(glow=1.0) for x in (-2.4, -0.8, 0.8, 2.4)])


@model
def umbrella_cart(): return rbox((0, 0.75, 0), (1.8, 0.9, 1.0), 0.08, 0xFFD23C) + rbox((0, 0.8, -0.52), (1.5, 0.5, 0.05), 0.02, 0xE8384A) + lathe([(0, -0.08), (0.32, -0.08), (0.32, 0.08), (0, 0.08)], 12, 0x2A2F40, axis='z').at(-0.55, 0.32, -0.5) + lathe([(0, -0.08), (0.32, -0.08), (0.32, 0.08), (0, 0.08)], 12, 0x2A2F40, axis='z').at(0.55, 0.32, -0.5) + M['parasol']().scale(0.9).at(0, 0.6, 0) if False else rbox((0, 0.75, 0), (1.8, 0.9, 1.0), 0.08, 0xFFD23C) + rbox((0, 0.8, -0.52), (1.5, 0.5, 0.05), 0.02, 0xE8384A) + Mesh.join([lathe([(0, -0.08), (0.32, -0.08), (0.32, 0.08), (0, 0.08)], 12, 0x2A2F40, axis='z').at(x, 0.32, -0.55) for x in (-0.55, 0.55)]) + lathe([(1.3, 2.3), (1.2, 2.5), (0, 3.0)], 12, 0xE8384A, hard=False) + tube([(0, 1.2, 0), (0, 2.9, 0)], 0.05, 0xE8E0D4, 5) + tube([(-0.5, 1.32, 0), (0.5, 1.32, 0)], 0.16, 0xF0B050, 8) + tube([(-0.6, 1.44, 0), (0.6, 1.44, 0)], 0.1, 0xD8502E, 8)


@model
def tent(): return Mesh.join([Mesh([[-1.1, 0, -1.3], [0, 1.6, -1.2], [0, 1.6, 1.2], [-1.1, 0, 1.3]], np.tile([-0.82, 0.57, 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]).col(0xFFFFFF).fix().mask(paint=1.0), Mesh([[1.1, 0, -1.3], [0, 1.6, -1.2], [0, 1.6, 1.2], [1.1, 0, 1.3]], np.tile([0.82, 0.57, 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]).col(0xE8E8E8).fix().mask(paint=1.0), Mesh([[-1.1, 0, -1.3], [1.1, 0, -1.3], [0, 1.6, -1.2]], np.tile([0, 0, -1.0], (3, 1)), [(0, 1, 2)]).col(0xFFF6E0).fix(), Mesh([[-0.45, 0, -1.33], [0.45, 0, -1.33], [0, 1.15, -1.25]], np.tile([0, 0, -1.0], (3, 1)), [(0, 1, 2)]).col(0x4A3448).fix()])


@model
def crate(): return rbox((0, 0.5, 0), (1, 1, 1), 0.04, 0xD8A060) + Mesh.join([rbox((0, 0.5, -0.51), (1.0, 0.14, 0.06), 0.02, 0xA87038).rot(0, 0, 0), rbox((0, 1.0, 0), (1.04, 0.06, 0.16), 0.02, 0xA87038), rbox((0, 1.0, 0), (0.16, 0.07, 1.04), 0.02, 0xA87038)])


@model
def vending():
    return rbox((0, 1.1, 0), (1.3, 2.2, 0.9), 0.08, 0xFFFFFF).mask(paint=1.0) + quads([(-0.15, 1.3, -0.47)], (0, 0, -1), 0.42, 0.75, 0xEAF8FF, 0xBFEAFF, glow=0.8) + Mesh.join([rbox((-0.45 + (i % 3) * 0.3, 0.8 + (i // 3) * 0.36, -0.5), (0.16, 0.24, 0.05), 0.02, [0xFF4F7A, 0x3CC8FF, 0xFFD23C, 0x7AE86A][i % 4]) for i in range(12) if i // 3 < 4]) + quads([(0.46, 1.4, -0.47)], (0, 0, -1), 0.1, 0.3, 0x24283C) + quads([(0, 0.35, -0.47)], (0, 0, -1), 0.42, 0.14, 0x24283C)


@model
def neonsign():
    """Pole sign with a glowing ring: city street dressing."""
    return tube([(0, 0, 0), (0, 3.4, 0)], 0.12, 0x2A2F4A, 6) + rbox((0, 4.6, 0), (1.5, 2.6, 0.3), 0.14, 0x1E2238) + tube([(-0.62, 3.45, -0.18), (-0.62, 5.75, -0.18), (0.62, 5.75, -0.18), (0.62, 3.45, -0.18), (-0.62, 3.45, -0.18)], 0.06, 0xFFFFFF, 5).mask(paint=1.0, glow=1.0) + slab([(0.1, 0.8), (-0.32, -0.1), (0.02, -0.05), (-0.14, -0.8), (0.36, 0.15), (0.04, 0.12)], 0.1, 0xFFFFFF).at(0, 4.6, -0.2).mask(paint=0.7, glow=1.0)


@model
def holotree():
    """Glowing city tree: glass leaves on a light trunk."""
    m = canopy([((0, 2.7, 0), (1.05, 1.0, 1.05)), ((0.7, 2.2, 0.1), 0.62), ((-0.7, 2.25, -0.1), 0.62), ((0, 3.35, 0), 0.6)], 1.1, 21).mask(glow=0.3, gloss=0.8); r = Mesh.join([tube([(math.cos(a) * r0, y, math.sin(a) * r0) for a in np.linspace(0, 2 * np.pi, 19)], 0.045, 0xFFFFFF, 5, caps=False).mask(paint=0.6, glow=1.0) for r0, y in ((0.5, 0.12), (0.34, 1.4))]); return (tube([(0, 0, 0), (0, 1.9, 0)], [0.2, 0.13], 0x3A4066, 7) + m + r + lathe([(0.75, 0), (0.7, 0.3), (0.5, 0.32)], 12, 0x2A2F4A)).ao(0.5, ground=0)


@model
def barrier(): return Mesh.join([rbox((-1.3 + 0.26 * (i + 0.5), 0.45, 0), (0.262, 0.7, 0.4), 0.02, 0x24262E if i % 2 else 0xFFC21F) for i in range(10)]) + rbox((0, 0.1, 0), (2.7, 0.2, 0.8), 0.06, 0xB8BECC)


@model
def swingset(): return Mesh.join([tube([(s * 1.7, 0, z), (s * 1.6, 2.4, 0)], 0.08, 0xFF5A5A, 6) for s in (-1, 1) for z in (-0.8, 0.8)]) + tube([(-1.7, 2.4, 0), (1.7, 2.4, 0)], 0.08, 0xFFD23C, 6) + Mesh.join([tube([(x + s * 0.25, 2.4, 0), (x + s * 0.25, 0.6, z)], 0.02, 0xD8DEE8, 4) for x, z in ((-0.75, -0.35), (0.75, 0.2)) for s in (-1, 1)]) + rbox((-0.75, 0.58, -0.35), (0.6, 0.07, 0.3), 0.02, 0x3C8AF0) + rbox((0.75, 0.58, 0.2), (0.6, 0.07, 0.3), 0.02, 0x5AD07A)


@model
def slide(): return rbox((0, 1.5, 0.9), (1.0, 0.12, 1.0), 0.03, 0xFFD23C) + Mesh.join([tube([(x, 0, z), (x, 2.3 if z > 1 else 1.5, z)], 0.07, 0xFF5A5A, 6) for x in (-0.48, 0.48) for z in (0.45, 1.35)]) + sheet(lambda u, v: np.column_stack([(u - 0.5) * 0.9, 1.5 - 1.35 * np.sin(v * 1.45) + 0.14 * np.abs(u - 0.5) * 2, 0.4 - v * 2.2]), 5, 9, 0x3C8AF0) + Mesh.join([rbox((0, 0.3 + i * 0.35, 1.45), (0.9, 0.07, 0.1), 0.02, 0xE8E0D4) for i in range(4)])


# ---- what is left when a building goes down (paint A = the wall it came from)

@model
def rubble_a():
    """A broken piece of wall, with the corner of a window in it."""
    m = slab([(-0.5, -0.42), (0.34, -0.5), (0.5, -0.1), (0.3, 0.12), (0.42, 0.4), (0.02, 0.5), (-0.12, 0.3), (-0.44, 0.44)], 0.24, 0xFFFFFF, 0.05).mask(paint=1.0)
    return m + quads([(-0.2, -0.12, -0.135)], (0, 0, -1), 0.17, 0.16, 0x8FD0F0, 0x4A7FB0) + quads([(-0.2, -0.12, 0.135)], (0, 0, 1), 0.17, 0.16, 0x8FD0F0, 0x4A7FB0)


@model
def rubble_b():
    """A lump of bricks."""
    return Mesh.join([rbox((x, y, z), (0.52, 0.26, 0.3), 0.03, c).rot(ax, ay, az) for x, y, z, c, ax, ay, az in ((-0.16, -0.14, 0.06, 0xC9654A, 4, 12, 3), (0.2, -0.1, -0.12, 0xB5573F, -6, -34, 8), (0.02, 0.14, 0.02, 0xD87A5A, 10, 48, -9))])


@model
def ruin():
    """The heap a flattened building leaves behind, one unit across; scaled to the footprint."""
    r = np.random.RandomState(5); n = 8; g = np.linspace(-0.52, 0.52, n); X, Z = np.meshgrid(g, g); d = np.maximum(np.abs(X), np.abs(Z)) / 0.52
    P = np.column_stack([X.ravel(), np.zeros(n * n), Z.ravel()]); h = (1 - smooth(0.45, 1.0, d.ravel())) * (0.10 + 0.12 * noise3(P + 3, 5.5, 4)); P[:, 1] = h - 0.012; P[:, 0] += (r.rand(n * n) - 0.5) * 0.05; P[:, 2] += (r.rand(n * n) - 0.5) * 0.05
    T = []
    for j in range(n - 1):
        for i in range(n - 1): a = j * n + i; T += [(a, a + n, a + 1), (a + 1, a + n, a + n + 1)]
    base = Mesh(P, np.tile([0, 1, 0], (n * n, 1)), T).col(0x9A8F96).renormal(); base.C[:, :3] *= (0.82 + 0.36 * noise3(P, 9, 8))[:, None]; parts = [base]
    for i in range(15):
        a = i * 2.4; q = 0.06 + 0.40 * math.sqrt((i + 0.5) / 15); s = 0.10 + 0.13 * r.rand(); c = [0xFFFFFF, 0xFFFFFF, 0xC9654A, 0xE8E0D4][i % 4]
        b = box((0, 0, 0), (s * 1.5, s * 0.34, s), c).rot(r.uniform(-38, 38), r.uniform(0, 360), r.uniform(-38, 38)).at(math.cos(a) * q, 0.05 + 0.13 * (1 - q * 1.9) + r.rand() * 0.03, math.sin(a) * q); parts.append(b.mask(paint=1.0) if c == 0xFFFFFF else b)
    parts += [tube([(-0.3, 0.02, -0.1), (-0.12, 0.3, 0.02)], 0.014, 0x6A7488, 4), tube([(0.18, 0.02, 0.2), (0.32, 0.24, 0.1), (0.36, 0.23, 0.02)], 0.012, 0x6A7488, 4)]
    return Mesh.join(parts)


TINT = {n: ([0x7ACB52, 0x4FAE5A, 0xFF9AC8, 0xFFB03C][i % 4], 0xFF9A3C) for i, n in enumerate(M)}
TINT.update(lamp_neon=(0xFF3AE0, 0), neonsign=(0x3AF0FF, 0), holotree=(0x8A5CFF, 0), vending=(0xFF4F7A, 0), parasol=(0xFF5A7A, 0), tent=(0xFF8A3C, 0), flowers=(0xFF5A7A, 0), rubble_a=(0xFFD9A0, 0), ruin=(0xFFD9A0, 0))
