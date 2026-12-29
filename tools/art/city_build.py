"""Kessler Metropolis: neon at night. paint = wall tint, paint2 = neon tint (glowing)."""
from kit import *
from town_build import bushy

M, TINT = {}, {}
LIT = (0xFFE08A, 0x8AF0FF, 0xFFA8E8, 0xFFF4C8)
GL = (0x5A78C8, 0x1C2450)


def model(f):
    M[f.__name__] = f
    return f


def wall(c, s, col=0xFFFFFF, top=0x3A3F66, n=(4, 6, 4), taper=1.0): return gbox(c, s, col, top=top, n=n, taper=taper, shade=0.35).mask(paint=lambda q, m: (m[:, 1] < 0.5) * 1.0)
def neon(m, k=1.0): return m.mask(paint2=1.0, glow=k)
def tubebox(w, d, y, r=0.12, cx=0, cz=0): return neon(Mesh.join([tube([(cx - w / 2, y, cz + s * d / 2), (cx + w / 2, y, cz + s * d / 2)], r, 0xFFFFFF, 5) for s in (-1, 1)] + [tube([(cx + s * w / 2, y, cz - d / 2), (cx + s * w / 2, y, cz + d / 2)], r, 0xFFFFFF, 5) for s in (-1, 1)]))
def win(*a, **k): return windows(*a, frame=k.pop('frame', None), litcols=LIT, glass=GL, glowk=1.0, **k)


def holo(c, w, h, a, b, tilt=0): return (rbox((0, 0, 0), (w + 0.4, h + 0.4, 0.3), 0.08, 0x20243C) + quads([(0, 0, -0.17)], (0, 0, -1), w / 2, h / 2, a, b, glow=0.9)).rot(tilt, 0, 0).at(*c)


@model
def walkup():
    w, d, h = 10.4, 10.4, 10.6; p = [wall((0, h / 2, 0), (w, h, d)), parapet(w + 0.3, d + 0.3, h, 0.5, 0.35, 0x5A5F8A), win(w, d, 0.6, h - 0.3, 4, 4, 4, 1.15, 1.45, 3, 0.62, span=0.94, frame=0x2A2F50), tubebox(w + 0.35, d + 0.35, h + 0.5, 0.09)]
    for j, y in enumerate((2.9, 5.45, 8.0)): p += [rbox((-1.3, y, -d / 2 - 0.55), (4.4, 0.1, 1.0), 0.02, 0x4A4F78), box((-1.3, y + 0.55, -d / 2 - 1.02), (4.4, 0.07, 0.07), 0x6A70A0), tube([(0.6 if j % 2 else -3.2, y, -d / 2 - 0.6), (-3.0 if j % 2 else 0.4, y + 2.5, -d / 2 - 0.6)], 0.07, 0x6A70A0, 4)]
    p += [rbox((w / 2 - 1.1, 6.2, -d / 2 - 0.5), (1.5, 6.4, 0.5), 0.12, 0x1E2238), Mesh.join([text(ch, (w / 2 - 1.1, 8.4 - i * 1.45, -d / 2 - 0.78), 0.26, 0xFFFFFF, glow=1.0) for i, ch in enumerate("BITE")]).mask(paint2=1.0), watertank((-3.0, h, 2.8), 1.1, 2.0, 0x6A5A8A), ac((1.4, h, 3.2), 1.0, 0x9AA4C8), ac((3.0, h, 3.2), 1.0, 0x9AA4C8), rbox((1.6, h + 0.25, -2.2), (4.6, 0.5, 3.2), 0.08, 0x4A3A6A), rbox((1.6, h + 0.45, -2.2), (4.3, 0.18, 2.9), 0.05, 0x2FA87A)] + [bushy(x, z, 0.55, c).at(0, h + 0.45, 0) for x, z, c in ((0.3, -2.6, 0x3ADB8A), (2.9, -1.8, 0x2FBFA0))] + [tube([(-3.6, h, -3.4), (-3.6, h + 3.0, -3.4)], 0.06, 0x8A90C0, 4), ball((-3.6, h + 3.05, -3.4), 0.16, 0xFF3A6A, 1).mask(glow=1.0)]
    return Mesh.join(p).ao(0.8, 44, ground=0)


@model
def capsule():
    """Capsule hotel: porthole pods."""
    w, d, h = 13.2, 24.4, 17.5; p = [wall((0, h / 2, 0), (w, h, d), n=(4, 6, 6)), parapet(w + 0.3, d + 0.3, h, 0.6, 0.4, 0x6A70A8), tubebox(w + 0.4, d + 0.4, h + 0.6, 0.12), tubebox(w + 0.3, d + 0.3, 3.0, 0.1)]; rs = np.random.RandomState(4)
    for y in (4.6, 7.2, 9.8, 12.4, 15.0):
        for x in np.linspace(-w * 0.38, w * 0.38, 4): L = rs.rand() < 0.65; c = LIT[rs.randint(4)]; p += [lathe([(1.02, 0), (1.02, 0.3), (0.8, 0.38)], 12, 0xDDE4F8).rot(-90, 0, 0).at(x, y, -d / 2), disc((x, y, -d / 2 - 0.3), 0.8, c if L else 0x4A64B0, 12, (0, 0, -1), c if L else 0x222B5A).mask(glow=0.9 if L else 0.1, gloss=1)]
        for z in np.linspace(-d * 0.41, d * 0.41, 7):
            for s in (-1, 1): L = rs.rand() < 0.6; c = LIT[rs.randint(4)]; p += [disc((s * (w / 2 + 0.04), y, z), 1.0, 0xDDE4F8, 12, (s, 0, 0)), disc((s * (w / 2 + 0.08), y, z), 0.8, c if L else 0x4A64B0, 12, (s, 0, 0), c if L else 0x222B5A).mask(glow=0.9 if L else 0.1, gloss=1)]
    p += [quads([(0, 1.5, -d / 2 - 0.05)], (0, 0, -1), 5.4, 1.1, 0xFFC8F4, 0xFF7AD8, glow=0.9), door((0, 0, -d / 2 - 0.08), 2.0, 2.4, 0x24284A), rbox((0, h + 1.8, -d / 2 + 2.2), (9.0, 2.6, 0.5), 0.14, 0x1E2238).rot(0, 0, 0), text("NAP 24", (0, h + 1.8, -d / 2 + 1.9), 0.33, 0xFFFFFF, glow=1.0).mask(paint2=1.0), ac((-3.8, h, 3.0), 1.5, 0x9AA4C8), ac((-3.8, h, 5.2), 1.5, 0x9AA4C8), ac((-3.8, h, 7.4), 1.5, 0x9AA4C8), gbox((3.0, h + 1.3, 5.5), (4.0, 2.6, 5.0), 0x7A80B8, top=0x4A5088, n=(1, 1, 1)), helipad((2.6, h, -2.6), 2.8)]
    return Mesh.join(p).ao(0.8, 48, ground=0)


def cityshop(nm, w=12, d=10.8, h=6.4, seed=1): return [wall((0, h / 2, 0), (w, h, d), n=(4, 3, 3)), parapet(w + 0.3, d + 0.3, h, 0.5, 0.35, 0x6A70A8), tubebox(w + 0.35, d + 0.35, h + 0.5, 0.11), quads([(1.6, 1.5, -d / 2 - 0.05)], (0, 0, -1), 3.8, 1.2, 0xFFF0C8, 0xFFA8E0, glow=0.9), door((-4.2, 0.05, -d / 2), 1.7, 2.6, 0x24284A), rbox((0, 4.4, -d / 2 - 0.3), (w * 0.92, 1.9, 0.6), 0.16, 0x1A1E36), text(nm, (0, 4.4, -d / 2 - 0.63), 0.24, 0xFFFFFF, glow=1.0).mask(paint2=1.0), win(w, d, 0.8, h - 0.4, 0, 3, 2, 1.5, 1.4, seed, 0.6), rbox((0, 3.15, -d / 2 - 0.8), (w * 0.96, 0.16, 1.7), 0.05, 0x3A4078), neon(tube([(-w * 0.48, 3.15, -d / 2 - 1.66), (w * 0.48, 3.15, -d / 2 - 1.66)], 0.09, 0xFFFFFF, 5))]


@model
def arcade_a():
    """Roof: giant joystick console."""
    h = 6.4; p = cityshop("ARCADE", seed=2); p += [rbox((0, h + 0.7, 0.2), (7.4, 1.2, 5.4), 0.4, 0x2E3470, 2), rbox((0, h + 1.28, 0.2), (6.6, 0.12, 4.6), 0.1, 0x4A54B0), tube([(-1.7, h + 1.3, 0.3), (-1.9, h + 3.5, -0.4)], 0.32, 0xD8DEF4, 9), ball((-1.95, h + 3.9, -0.55), 1.0, 0xFF3A5A, 3).mask(gloss=1.0, glow=0.15), lathe([(0.9, 0), (0.7, 0.3), (0.35, 0.4)], 14, 0x1A1E36).at(-1.7, h + 1.3, 0.3)] + [lathe([(0.62, 0), (0.6, 0.35), (0.4, 0.46), (0, 0.5)], 14, c, hard=False).at(x, h + 1.32, z).mask(glow=0.75, gloss=1) for x, z, c in ((1.0, 1.2, 0xFFE03A), (2.4, 0.9, 0x3AF0FF), (1.1, -0.4, 0x5AFF9A), (2.5, -0.7, 0xFF7AF0))]
    return Mesh.join(p).ao(0.8, 44, ground=0)


@model
def arcade_b():
    """Roof: steaming noodle bowl."""
    h = 6.4; p = cityshop("NOODLE", seed=5); o = np.array([0, h + 0.2, 0.2]); p += [(lathe([(1.2, 0), (1.3, 0.3), (2.6, 1.3), (3.2, 2.4), (3.35, 2.4)], 26, 0xFFFFFF, hard=False).mask(paint2=0.8) + lathe([(3.35, 2.4), (3.2, 2.42), (2.9, 1.95)], 26, 0xFFFFFF, hard=False, inside=False) + lathe([(3.0, 2.05), (0, 2.05)], 26, 0xE8A04A)).at(*o)]
    for i in range(9): r = 0.5 + i * 0.27; a0 = i * 1.3; p.append(tube([(o[0] + math.cos(a0 + t) * r, o[1] + 2.15 + 0.08 * math.sin(t * 5 + i), o[2] + math.sin(a0 + t) * r) for t in np.linspace(0, 4.4, 17)], 0.16, 0xFFE08A, 5))
    p += [ball(o + [1.4, 2.3, -1.1], (0.85, 0.35, 0.7), 0xFFFFFF, 2), ball(o + [1.4, 2.5, -1.15], (0.4, 0.26, 0.36), 0xFFB01F, 2), lathe([(0.8, 0), (0.8, 0.2), (0, 0.2)], 16, 0xFF9AB4).rot(-20, 0, 10).at(*(o + [-1.4, 2.2, -1.2])), rbox(o + [-0.6, 3.0, 1.5], (0.1, 1.6, 1.4), 0.03, 0x1F4A3A).rot(0, 0, 0)] + [tube([o + [-0.5 + k * 0.6, 2.2, 0.3], o + [2.9 + k * 0.5, 5.0, 2.6]], 0.13, 0xE8384A, 6) for k in (0, 1)]
    return Mesh.join(p).ao(0.8, 44, ground=0)


@model
def neotower():
    """Round glass tower with light rings."""
    h, r = 25, 6.3; rs = np.random.RandomState(7); p = [lathe([(r + 0.6, 0), (r + 0.6, 3.0), (r, 3.2), (r, h), (0, h)], 28, 0xFFFFFF, cols=[0xD8DEF8, 0xD8DEF8, 0xFFFFFF, 0x4A5088]).mask(paint=lambda q, n: (n[:, 1] < 0.5) * 1.0)]
    for j, y in enumerate(np.arange(4.4, h - 0.8, 1.75)):
        for i in range(26): a = (i + 0.5) / 26 * 2 * np.pi; n = np.array([math.sin(a), 0, math.cos(a)]); L = rs.rand() < 0.42; c = rgb(LIT[rs.randint(4)]) if L else rgb(0x6A88E0); p.append(quads([n * (r * 0.9955) + [0, y, 0]], n, 0.62, 0.62, np.clip(c, 0, 1), c * (0.92 if L else 0.35), glow=0.95 if L else 0.05, gloss=1)) if n[2] < 0.55 else None
    p += [neon(tube([(math.cos(a) * (r + 0.3), y, math.sin(a) * (r + 0.3)) for a in np.linspace(0, 2 * np.pi, 33)], 0.2, 0xFFFFFF, 6, caps=False)) for y in (3.4, 9.7, 16.7, h + 0.15)] + [lathe([(3.9, 0), (3.7, 1.8), (2.4, 2.6), (0, 2.9)], 24, 0x5A64B0, hard=False).at(0, h, 0), helipad((0, h + 2.5, 0), 2.2), tube([(3.9, h, -3.0), (3.9, h + 5, -3.0)], [0.14, 0.05], 0xD8DEF8, 5), ball((3.9, h + 5.1, -3.0), 0.24, 0xFF3A6A, 1).mask(glow=1.0), door((0, 0, -r - 0.6), 2.4, 2.5, 0x24284A)]
    return Mesh.join(p).ao(0.7, 46, ground=0)


@model
def megatower():
    """Corporate giant: setbacks, a face-high LED screen, light spines and a glowing crown."""
    p = []; y = 0
    for i, (w, hh) in enumerate(((15.4, 4.2), (14.0, 17.0), (10.6, 9.5), (6.8, 5.0))):
        p += [wall((0, y + hh / 2, 0), (w, hh, w)), tubebox(w + 0.2, w + 0.2, y + hh, 0.13), rbox((0, y + hh, 0), (w + 0.1, 0.24, w + 0.1), 0.06, 0x5A60A0)] + ([bands(w, w, y + 0.5, y + hh - 0.4, max(2, int(hh / 1.8)), 1.15, 30 + i, 0.42, cells=max(4, int(w / 1.9)), litcols=LIT, glass=GL, glowk=1.0)] if i else [win(w, w, 0.5, 3.8, 5, 5, 1, 2.0, 2.4, 8, 0.9, span=0.95, skip=lambda x, yy, z: abs(x) < 1.6 and z < -7)]) + [neon(rbox((sx * w / 2, y + hh / 2, sz * w / 2), (0.34, hh, 0.34), 0.08, 0xFFFFFF)) for sx in (-1, 1) for sz in (-1, 1)]; y += hh
    p += [holo((0, 13.2, -7.35), 8.6, 9.6, 0xFF5AD8, 0x5A3AF0)] + [slab(starpts(2.6), 0.1, 0xFFF27A).at(0, 14.0, -7.62).mask(glow=1.0), text("OMNI", (0, 10.0, -7.62), 0.4, 0xFFFFFF, glow=1.0)] + [neon(tube([(math.cos(a) * 2.6, y + 0.4 + k * 0.9, math.sin(a) * 2.6) for a in np.linspace(0, 2 * np.pi, 25)], 0.17, 0xFFFFFF, 6, caps=False)) for k in range(3)] + [tube([(0, y, 0), (0, y + 7.5, 0)], [0.6, 0.1], 0xD8DEF8, 8), ball((0, y + 7.7, 0), 0.5, 0xFFFFFF, 2).mask(paint2=1.0, glow=1.0), door((0, 0, -7.7), 2.8, 2.9, 0x24284A), ac((-5.2, 21.2, -4.6 - 1.6), 1.1, 0x9AA4C8), ac((5.2, 21.2, -6.2), 1.1, 0x9AA4C8)]
    return Mesh.join(p).ao(0.7, 52, ground=0)


@model
def arcology():
    """A green mountain of a building: terraces of trees around a light well."""
    p = []; y = 0; rs = np.random.RandomState(3)
    for i, (w, hh) in enumerate(((23.6, 8), (19.4, 8.5), (15.2, 8.5), (11.0, 8), (6.8, 6.5))):
        p += [wall((0, y + hh / 2, 0), (w, hh, w), top=0x3FB07A, taper=0.97), bands(w * 0.985, w * 0.985, y + 0.6, y + hh - 1.0, 4, 1.05, 50 + i, 0.5, cells=max(4, int(w / 2.0)), litcols=LIT, glass=GL, off=0.22, glowk=1.0), tubebox(w * 0.985, w * 0.985, y + hh + 0.1, 0.16), parapet(w * 0.985, w * 0.985, y + hh, 0.6, 0.4, 0x6A70B8)]; y += hh; nx = int(w / 2.6)
        if i < 4:
            for k in range(nx): x = (k + 0.5) / nx * w - w / 2; p.append(blob([E((0, 0.8, 0), (0.85, 0.95, 0.85), 0x43D08A)], 0.1, 6).tint(0xB4FFC8, lambda q, n: smooth(0.2, 1, n[:, 1]) * 0.7).at(x, y, -w / 2 + 1.15)); [p.append(ball((s * (w / 2 - 1.1), y + 0.75, x), (0.8, 0.95, 0.8), 0x35B87A, 1)) for s in (-1, 1)]
    p += [neon(ball((0, y + 2.2, 0), 2.0, 0xFFFFFF, 3), 0.9), neon(tube([(math.cos(a) * 3.0, y + 2.2, math.sin(a) * 3.0) for a in np.linspace(0, 2 * np.pi, 29)], 0.18, 0xFFFFFF, 6, caps=False)), quads([(0, 2.6, -11.75)], (0, 0, -1), 4.2, 2.2, 0xFFF0C8, 0xFFB8F0, glow=0.9)] + [tube([(0.6 * s, y, 0.6 * q), (2.0 * s, y + 1.6, 2.0 * q)], 0.2, 0xD8DEF8, 6) for s in (-1, 1) for q in (-1, 1)]
    return Mesh.join(p).ao(0.7, 52, ground=0)


@model
def greenhouse():
    a = np.linspace(0, np.pi, 13); w, d, h = 15.6, 9.4, 5.6; f = lambda t: (math.cos(t) * d / 2, math.sin(t) * h)
    p = [rbox((0, 0.3, 0), (w + 0.6, 0.6, d + 0.6), 0.08, 0x5A64A0), rbox((0, 0.6, 0), (w, 0.2, d), 0.05, 0x3A7A4A)]
    for i in range(12): (z0, y0), (z1, y1) = f(a[i]), f(a[i + 1]); n = np.array([0, (y0 + y1) / 2 / h, (z0 + z1) / d]); c = [mix(0x6AF0D8, 0xE8FFFF, 0.3 + 0.5 * ((i + k) % 2)) for k in range(6)]; p += [quads([((k - 2.5) * w / 6, (y0 + y1) / 2 + 0.6, (z0 + z1) / 2) for k in range(6)], n, w / 12 - 0.1, math.hypot(z1 - z0, y1 - y0) / 2 - 0.05, np.array(c), glow=0.22, gloss=1.0, up=(0, z0 - z1 if z0 > z1 else z0 - z1, y1 - y0))]
    p += [tube([((k - 3) * w / 6, f(t)[1] + 0.62, f(t)[0]) for t in a], 0.12, 0xEAF4FF, 5) for k in range(7)] + [neon(tube([(-w / 2, h + 0.7, 0), (w / 2, h + 0.7, 0)], 0.16, 0xFFFFFF, 6)), door((0, 0.6, -d / 2 - 0.05), 1.8, 2.3, 0x24584A)] + [slab([(math.cos(t) * d / 2, math.sin(t) * h) for t in a], 0.06, 0x9AF0DC, plane='yz').at(s * w / 2, 0.6, 0).mask(glow=0.2, gloss=1) for s in (-1, 1)]
    return Mesh.join(p).ao(0.5, 40, ground=0)


@model
def crane():
    p = [rbox((0, 0.6, 0), (5.6, 1.2, 5.6), 0.12, 0x5A64A0)]; H = 19
    for sx in (-1, 1):
        for sz in (-1, 1): p.append(rbox((sx * 1.1, H / 2, sz * 1.1), (0.34, H, 0.34), 0.05, 0xFFC21F))
    for i in range(8): y = 1.5 + i * 2.2; s = 1 if i % 2 else -1; p += [tube([(-1.1 * s, y, -1.1), (1.1 * s, y + 2.2, -1.1)], 0.1, 0xFFC21F, 4), tube([(-1.1, y, -1.1 * s), (-1.1, y + 2.2, 1.1 * s)], 0.1, 0xE8A81A, 4), tube([(1.1, y, 1.1 * s), (1.1, y + 2.2, -1.1 * s)], 0.1, 0xE8A81A, 4)]
    p += [rbox((0, H + 0.7, 0), (3.0, 1.8, 3.0), 0.2, 0xE8504A), quads([(0, H + 0.9, -1.55)], (0, 0, -1), 1.1, 0.5, 0xBFF4FF, 0x5AA8E0, glow=0.5, gloss=1), rbox((0, H + 1.9, -4.6), (0.8, 0.7, 12.5), 0.08, 0xFFC21F), rbox((0, H + 1.9, 3.6), (0.9, 0.9, 4.6), 0.1, 0xFFC21F), rbox((0, H + 1.3, 5.2), (2.0, 1.8, 1.4), 0.12, 0x5A6480), tube([(0, H + 4.2, 0), (0, H + 2.2, -9.4)], 0.07, 0xD8DEF8, 4), tube([(0, H + 4.2, 0), (0, H + 2.2, 5.0)], 0.07, 0xD8DEF8, 4), rbox((0, H + 3.0, 0), (0.5, 2.6, 0.5), 0.08, 0xFFC21F), tube([(0, H + 1.6, -8.8), (0, 9.4, -8.8)], 0.05, 0x2A2F4A, 4), rbox((0, 8.4, -8.8), (2.4, 1.9, 4.2), 0.06, 0x3AB8E8), ball((0, H + 4.4, 0), 0.26, 0xFF3A6A, 1).mask(glow=1.0)] + [neon(rbox((0, H + 2.32, -2.0 - i * 2.2), (0.5, 0.08, 0.7), 0.02, 0xFFFFFF)) for i in range(4)]
    return Mesh.join(p).ao(0.6, 48, ground=0)


@model
def containers():
    p = []; cs = [0xFF5A5A, 0x3AA8F0, 0xFFC21F, 0x5AD07A, 0xB06CFF, 0xFF8A3C, 0xF0F4FF]
    def one(x, y, z, c, L=5.6): return Mesh.join([rbox((x, y + 1.15, z), (L, 2.2, 2.3), 0.05, c)] + [quads([(x - L / 2 + 0.35 + i * 0.45, y + 1.15, z - 1.18) for i in range(int(L / 0.45))], (0, 0, -1), 0.09, 0.95, mix(c, 0x000000, 0.25))] + [quads([(x - L / 2 + 0.35 + i * 0.45, y + 2.27, z) for i in range(int(L / 0.45))], (0, 1, 0), 0.09, 0.95, mix(c, 0x000000, 0.18), up=(0, 0, 1))])
    for i, (x, y, z) in enumerate(((-3.0, 0, -2.5), (3.0, 0, -2.5), (-3.0, 0, 0), (3.0, 0, 0), (-3.0, 0, 2.5), (3.0, 0, 2.5), (-2.7, 2.3, 0.1), (3.2, 2.3, 2.4), (-2.9, 2.3, 2.5), (2.8, 2.3, -0.1), (-2.5, 4.6, 1.5))): p.append(one(x, y, z, cs[i % 7]))
    return Mesh.join(p).ao(0.8, 44, ground=0)


@model
def fusion():
    """Power plant: glowing ring reactor between two cooling towers."""
    p = [rbox((0, 0.5, 0), (22, 1.0, 12), 0.12, 0x4A5290), gbox((0, 2.6, 2.6), (15, 3.4, 5.6), 0x6A74B8, top=0x4A5290, n=(4, 2, 2)), win(15, 0, 1.4, 4.0, 7, 0, 1, 1.3, 1.3, 4, 0.8, cz=-0.2)] + [lathe([(2.5, 0), (2.0, 3.0), (1.75, 6.0), (2.05, 8.2), (1.8, 8.2), (1.5, 6.6)], 20, 0xD8DEF8, hard=False).at(s * 8.2, 1.0, 1.0) for s in (-1, 1)] + [neon(tube([(s * 8.2 + math.cos(a) * 2.1, 9.2, 1.0 + math.sin(a) * 2.1) for a in np.linspace(0, 2 * np.pi, 21)], 0.16, 0xFFFFFF, 5, caps=False)) for s in (-1, 1)]
    R = tube([(math.cos(a) * 3.9, 6.0 + math.sin(a) * 3.9 * 0.72, -2.2 + math.sin(a) * 3.9 * 0.7) for a in np.linspace(0, 2 * np.pi, 41)], 0.85, 0x8A94D8, 10, caps=False); G = neon(tube([(math.cos(a) * 3.05, 6.0 + math.sin(a) * 3.05 * 0.72, -2.2 + math.sin(a) * 3.05 * 0.7) for a in np.linspace(0, 2 * np.pi, 33)], 0.24, 0xFFFFFF, 6, caps=False)); co = [neon(rbox((math.cos(a) * 3.9, 6.0 + math.sin(a) * 2.8, -2.2 + math.sin(a) * 2.73), (0.5, 1.95, 1.95), 0.1, 0xFFFFFF), 0.8) for a in np.arange(6) * np.pi / 3 + 0.5]
    p += [R, G] + co + [neon(ball((0, 6.0, -2.2), 1.5, 0xFFFFFF, 3))] + [tube([(s * 2.6, 1.0, -3.4), (s * 3.2, 4.4, -3.6)], 0.45, 0x5A64A8, 8) for s in (-1, 1)] + [tube([(s * 6.2, 2.0, -4.0), (s * 4.0, 2.0, -4.4), (s * 3.0, 3.6, -4.0)], 0.3, 0xFFC21F, 7) for s in (-1, 1)]
    return Mesh.join(p).ao(0.7, 48, ground=0)


@model
def mechhangar():
    w, d, h = 23.6, 13.4, 10.5; p = [gbox((0, h / 2, 0), (w, h, d), 0x5A6AA0, top=0x39457A, n=(6, 4, 4), taper=0.94), tubebox(w * 0.95, d * 0.95, h + 0.12, 0.14), rbox((0, 4.1, -d / 2 - 0.05), (15, 8.2, 0.5), 0.1, 0x2A3360)] + [Mesh.join([rbox((x, 3.9, -d / 2 - 0.36), (3.4, 7.6, 0.3), 0.06, 0x7A88C8 if i % 2 else 0x6A78B8) for i, x in enumerate((-5.4, -1.8, 1.8, 5.4))])]
    p += [quads([(x, 8.75, -d / 2 - 0.35) for x in np.arange(-7, 7.1, 1.4)], (0, 0, -1), 0.7, 0.42, np.array([rgb(0xFFC21F) if i % 2 else rgb(0x20243C) for i in range(11)])), slab([(-1.9, 1.7), (1.9, 1.7), (1.9, -0.3), (0, -2.1), (-1.9, -0.3)], 0.2, 0x5CF4FF).at(0, 4.6, -d / 2 - 0.6).mask(glow=0.8), slab(starpts(1.0), 0.22, 0xFFFFFF).at(0, 4.9, -d / 2 - 0.72)]
    p += [rbox((s * 7.4, h + 0.9, 1.0), (3.6, 1.8, 6.0), 0.2, 0x6A78B8) for s in (-1, 1)] + [helipad((0, h, 0.8), 4.0)] + [tube([(s * 10.4, h, -5.0), (s * 10.4, h + 3.6, -5.0)], 0.12, 0xD8DEF8, 5) for s in (-1, 1)] + [ball((s * 10.4, h + 3.7, -5.0), 0.28, 0xFF3A6A, 1).mask(glow=1.0) for s in (-1, 1)] + [neon(rbox((s * 9.6, 4.5, -d / 2 + 0.05), (0.4, 7.0, 0.5), 0.1, 0xFFFFFF)) for s in (-1, 1)]
    return Mesh.join(p).ao(0.8, 48, ground=0)


@model
def pylon():
    p = [lathe([(2.4, 0), (2.4, 0.8), (1.7, 1.6), (1.1, 2.0), (0.8, 15.0), (1.3, 15.6), (1.3, 16.4), (0.6, 16.8)], 14, 0x5A6AB0, hard=False)] + [neon(tube([(math.cos(a) * r, y, math.sin(a) * r) for a in np.linspace(0, 2 * np.pi, 25)], 0.2, 0xFFFFFF, 6, caps=False)) for y, r in ((3.4, 2.3), (6.4, 2.1), (9.4, 1.9), (12.4, 1.7))] + [tube([(0, y, 0), (math.cos(a) * r, y, math.sin(a) * r)], 0.1, 0xD8DEF8, 4) for y, r in ((3.4, 2.3), (6.4, 2.1), (9.4, 1.9), (12.4, 1.7)) for a in np.arange(3) * 2.094] + [neon(ball((0, 18.2, 0), 1.5, 0xFFFFFF, 3))] + [cone((math.cos(a) * 1.2, 16.2, math.sin(a) * 1.2), (math.cos(a) * 1.9, 19.4, math.sin(a) * 1.9), 0.26, 0.05, 0xD8DEF8, 6, bend=(math.cos(a) * -0.5, 0, math.sin(a) * -0.5), segs=3) for a in np.arange(4) * 1.571]
    return Mesh.join(p).ao(0.5, 44, ground=0)


NE = [0xFF3AE0, 0x3AF0FF, 0xFFE03A, 0x8A5AFF, 0x3AFF9A]
TINT = {n: ([0x4A3F7A, 0x2F5A8A, 0x6A3A6E, 0x35406E][i % 4], NE[i % 5]) for i, n in enumerate(M)}
