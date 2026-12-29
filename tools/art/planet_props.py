"""Stage 4, a whole planet as a miniature. World units, base y = 0; everything is tiny because you are enormous."""
from kit import *

M, TINT = {}, {}


def model(f):
    M[f.__name__] = f
    return f


def cot(x, z, s, wall, roof, y=0.0, a=0):
    """Tiny house: 5 faces and a pointed roof."""
    h = 0.62 * s; b = gbox((0, h / 2, 0), (s, h, s * 0.8), wall, n=(1, 1, 1), shade=0.2); r = []
    for q in (-1, 1): r.append(Mesh([[-s * 0.6, h * 0.95, q * s * 0.5], [s * 0.6, h * 0.95, q * s * 0.5], [s * 0.6, h + s * 0.42, 0], [-s * 0.6, h + s * 0.42, 0]], np.tile(np.array([0, 0.77, q * 0.64]), (4, 1)), [(0, 1, 2), (0, 2, 3)]).col(roof).fix())
    for q in (-1, 1): r.append(Mesh([[q * s * 0.5, h, -s * 0.4], [q * s * 0.5, h, s * 0.4], [q * s * 0.5, h + s * 0.34, 0]], np.tile([q, 0, 0.0], (3, 1)), [(0, 1, 2)]).col(wall).fix())
    r.append(quads([(-s * 0.2, h * 0.5, -s * 0.41), (s * 0.2, h * 0.5, -s * 0.41)], (0, 0, -1), s * 0.09, s * 0.12, 0xFFE08A, glow=0.8)); return Mesh.join([b] + r).rot(0, a, 0).at(x, y, z)


def tinytree(x, z, s, col, y=0.0): return Mesh.join([ball((x, y + s * 0.62, z), (s * 0.42, s * 0.52, s * 0.42), col, 1).tint(0xD8FF9A, lambda p, n: smooth(0.2, 1, n[:, 1]) * 0.45), tube([(x, y, z), (x, y + s * 0.3, z)], s * 0.08, 0x8A5A3A, 4, caps=False)])


ROOFS = [0xE8503C, 0xF08A3C, 0x3C8AD8, 0xE8503C, 0xB84A8A]


@model
def village():
    P = [lathe([(3.5, 0.0), (3.3, 0.16), (0, 0.2)], 18, 0xA8D86A, hard=False)]; rs = np.random.RandomState(3)
    for i, (x, z, s) in enumerate(((-2.0, -1.7, 1.15), (-0.3, -2.3, 1.0), (1.5, -1.8, 1.2), (2.4, -0.1, 1.05), (-2.5, 0.3, 1.1), (1.7, 1.6, 1.15), (-1.3, 1.9, 1.2), (0.3, 2.4, 0.95))): P.append(cot(x, z, s, [0xFFF3DC, 0xFFE0C0, 0xF4F0FF][i % 3], ROOFS[i % 5], 0.16, rs.randint(-14, 14)))
    P += [gbox((0, 0.95, 0.1), (0.9, 1.6, 1.4), 0xFFFFFF, n=(1, 1, 1)), Mesh.join([cone((0, 1.7, -0.3), (0, 3.2, -0.3), 0.55, 0, 0x4A6AD8, 6)]), ball((0, 3.25, -0.3), 0.1, 0xFFD23C, 1), quads([(0, 1.35, -0.62)], (0, 0, -1), 0.16, 0.22, 0xFFE08A, glow=0.9)] + [tinytree(x, z, s, c, 0.14) for x, z, s, c in ((-0.9, -0.9, 0.8, 0x4FB04A), (1.1, 0.4, 0.7, 0x6CC050), (-2.9, -0.8, 0.8, 0x4FB04A), (3.0, 1.0, 0.75, 0x6CC050), (0.7, -3.0, 0.7, 0x4FB04A))]
    return Mesh.join(P).ao(0.7, 44, ground=0)


def tinytower(x, z, w, h, col, seed, y=0.0):
    rs = np.random.RandomState(seed); m = gbox((x, y + h / 2, z), (w, h, w), col, top=mix(col, 0xFFFFFF, 0.45), n=(1, 2, 1), shade=0.3); k = max(1, int(h / 0.55)); cs = [(x + (i - 0.5) * w * 0.46, y + (j + 0.6) * h / k, z - w / 2 - 0.02) for j in range(k) for i in range(2)]; L = rs.rand(len(cs)) < 0.75
    return m + quads(cs, (0, 0, -1), w * 0.17, h / k * 0.27, np.where(L[:, None], rgb(0xFFE79A), rgb(0x5A88C0)), glow=L * 0.9)


CITY = [0xF4F0FA, 0xC8D8F4, 0xF8DCC0, 0xA8C8E8, 0xE8C8E0, 0xB8E0D8]


@model
def citysprawl():
    P = [rbox((0, 0.08, 0), (18, 0.2, 20.5), 0.06, 0xA8A4B8)]; rs = np.random.RandomState(6)
    for i in range(6):
        for j in range(7):
            x, z = (i - 2.5) * 2.95, (j - 3) * 2.85; d = math.hypot(x, z)
            if rs.rand() < 0.12: P += [rbox((x, 0.22, z), (2.3, 0.14, 2.2), 0.04, 0x86CC5A), tinytree(x - 0.5, z, 0.9, 0x4FB04A, 0.24), tinytree(x + 0.6, z + 0.4, 0.75, 0x6CC050, 0.24)]; continue
            h = max(0.9, 5.2 - d * 0.36 + rs.rand() * 1.5); P.append(tinytower(x, z, 1.7 + rs.rand() * 0.5, h, CITY[rs.randint(6)], i * 7 + j, 0.16))
    return Mesh.join(P).ao(0.9, 44, ground=0)


@model
def megacity():
    P = [rbox((0, 0.1, 0), (28, 0.24, 28), 0.08, 0x9A96B4)] + [quads([(x, 0.24, 0)], (0, 1, 0), 0.12, 13.6, 0xFFE79A, glow=0.5, up=(0, 0, 1)) for x in (-9.0, -3.0, 3.0, 9.0)] + [quads([(0, 0.24, z)], (0, 1, 0), 13.6, 0.12, 0xFFE79A, glow=0.5, up=(0, 0, 1)) for z in (-9.0, -3.0, 3.0, 9.0)]; rs = np.random.RandomState(9)
    for i in range(8):
        for j in range(8):
            x, z = (i - 3.5) * 3.35, (j - 3.5) * 3.35; d = math.hypot(x, z)
            if d < 3.4: continue
            if rs.rand() < 0.1: P += [rbox((x, 0.3, z), (2.6, 0.16, 2.6), 0.05, 0x86CC5A)] + [tinytree(x + a, z + b, 0.95, 0x4FB04A, 0.34) for a, b in ((-0.6, 0.3), (0.6, -0.3))]; continue
            P.append(tinytower(x, z, 2.0 + rs.rand() * 0.55, max(1.4, 9.4 - d * 0.52 + rs.rand() * 1.8), CITY[rs.randint(6)], i * 9 + j + 50, 0.2))
    P += [lathe([(2.9, 0.2), (2.5, 2.0), (1.5, 5.5), (0.8, 9.0), (0.3, 12.0), (0, 15.5)], 12, 0xFFFFFF, cols=[0xF4F0FA, 0xD8E4FA, 0xBFD8F8, 0x9AC8F8, 0xFFC83A], hard=False), lathe([(1.0, 8.3), (1.9, 8.8), (1.9, 9.2), (0.9, 9.5)], 16, 0xFFC83A, hard=False), ball((0, 15.6, 0), 0.28, 0xFF3040, 1).mask(glow=1.0)]
    return Mesh.join(P).ao(0.9, 50, ground=0)


@model
def port():
    P = [rbox((0, 0.12, 1.2), (9.4, 0.3, 6.6), 0.08, 0xC8C0CC), rbox((-2.2, 0.12, -3.0), (1.3, 0.26, 3.4), 0.05, 0xB08A5A), rbox((2.6, 0.12, -3.0), (1.3, 0.26, 3.4), 0.05, 0xB08A5A)]; cs = [0xFF5A5A, 0x3AA8F0, 0xFFC21F, 0x5AD07A, 0xFF8A3C]
    P += [rbox((x, 0.27 + 0.32 + k * 0.6, z), (1.3, 0.58, 0.6), 0.03, cs[(i + k * 2) % 5]) for i, (x, z) in enumerate(((-3.6, 0.2), (-2.1, 0.2), (-3.6, 1.0), (-2.1, 1.0), (-3.6, 1.8), (0.9, 0.0), (2.4, 0.0))) for k in range(1 + (i * 3) % 3)] + [cot(2.6, 3.2, 2.0, 0xF4F0FF, 0x3C8AD8, 0.25), cot(-2.8, 3.5, 1.7, 0xFFE0C0, 0xE8503C, 0.25)]
    for x in (-0.3, 4.0): P += [rbox((x, 1.4, -0.9), (0.22, 2.4, 0.22), 0.03, 0xFFC21F), rbox((x, 2.6, -2.2), (0.24, 0.26, 3.4), 0.04, 0xFFC21F), tube([(x, 2.5, -3.6), (x, 1.5, -3.6)], 0.03, 0x2A2F4A, 3)]
    P.append(M['boat']().scale(1.1).at(0.4, -0.05, -3.4)); return Mesh.join(P).ao(0.8, 44, ground=0)


@model
def boat():
    o = [(-0.55, -1.6), (0.55, -1.6), (0.7, 0.6), (0.0, 1.9), (-0.7, 0.6)]; h = slab(o, 0.55, 0xE8504A, 0.12, 0xE8504A, plane='xz').at(0, 0.28, 0).tint(0xFFFFFF, lambda p, n: (p[:, 1] > 0.5) * 1.0)
    return h + rbox((0, 0.85, -0.75), (0.8, 0.6, 0.9), 0.06, 0xFFFFFF) + quads([(0, 0.95, -1.21)], (0, 0, -1), 0.28, 0.13, 0x3C6AA8) + lathe([(0.17, 1.1), (0.17, 1.7)], 8, 0xFFC21F).at(0, 0, -0.9) + rbox((0, 0.68, 0.45), (0.7, 0.3, 0.9), 0.04, 0x3AA8F0)


@model
def elevator():
    """Space elevator: a white thread to orbit with glowing climber rings."""
    P = [lathe([(4.0, 0), (3.8, 0.7), (2.8, 1.0), (2.3, 2.6), (1.4, 3.6), (0.75, 5.0), (0.55, 40)], 20, 0xFFFFFF, cols=[0xD8DEF0, 0xD8DEF0, 0xFFFFFF, 0xD0E0FA, 0xFFFFFF, 0xF4F8FF], hard=False)] + [tube([(math.cos(a) * 1.35, y, math.sin(a) * 1.35) for a in np.linspace(0, 2 * np.pi, 21)], 0.2, 0x5CF4FF, 6, caps=False).mask(glow=1.0) for y in (8, 14, 20, 26, 32)] + [rbox((math.cos(a) * 0.95, y, math.sin(a) * 0.95), (0.7, 1.7, 0.7), 0.2, 0xFFC21F) for a, y in ((0.4, 11), (2.6, 17), (4.6, 23), (5.6, 29))] + [cone((math.cos(a) * 3.5, 0.4, math.sin(a) * 3.5), (math.cos(a) * 0.7, 7.5, math.sin(a) * 0.7), 0.3, 0.12, 0xB8C4E0, 6) for a in np.arange(4) * 1.571 + 0.785]
    P += [quads([(math.sin(a) * 2.56, 1.8, math.cos(a) * 2.56) for a in (math.pi + q,)], (math.sin(math.pi + q), 0.2, math.cos(math.pi + q)), 0.34, 0.45, 0xFFE79A, glow=0.9) for q in (-0.7, -0.23, 0.23, 0.7)]; return Mesh.join(P).ao(0.5, 44, ground=0)


# ---------------------------------------------------------------- nature

def peak(R, H, seed, sharp=1.25, res=26, crater=None):
    """Heightfield mountain on a polar grid: ridged noise, rock, grass skirt and snow cap."""
    nr, na = res, 44; P = [[0, 0, 0]]; rr = np.linspace(0, 1, nr + 1)[1:]; a = np.arange(na) * 2 * np.pi / na
    XZ = np.concatenate([[[0, 0]], np.concatenate([np.column_stack([np.cos(a) * r, np.sin(a) * r]) for r in rr])]); r = np.hypot(XZ[:, 0], XZ[:, 1]); q = np.column_stack([XZ[:, 0], np.zeros(len(XZ)), XZ[:, 1]])
    rid = 1 - np.abs(noise3(q, 3.2, seed) * 2 - 1); rid2 = 1 - np.abs(noise3(q, 6.6, seed + 3) * 2 - 1); base = np.clip(1 - r, 0, 1) ** sharp; h = base * (0.62 + 0.38 * rid) + base ** 0.6 * (rid2 - 0.5) * 0.16 * smooth(0, 0.3, r)
    edge = 1 + 0.16 * (noise3(q, 2.4, seed + 9) - 0.5) * 2; h = np.where(r > 0.985, -0.02, np.maximum(h, 0))
    if crater: h = np.where(r < crater, h - np.clip(1 - r / crater, 0, 1) ** 1.2 * 0.24, h)
    P = np.column_stack([XZ[:, 0] * R * edge, h * H, XZ[:, 1] * R * edge]); T = [(0, 1 + i, 1 + (i + 1) % na) for i in range(na)]
    for k in range(nr - 1):
        o = 1 + k * na
        for i in range(na): j = (i + 1) % na; T += [(o + i, o + na + i, o + j), (o + j, o + na + i, o + na + j)]
    m = Mesh(P, np.tile([0, 1.0, 0], (len(P), 1)), T).fix(); m = m.renormal(); return m, h, r, rid


def paintpeak(m, h, r, rid, snow=0.5, rock=(0x6A6A86, 0xC8B8B0), grass=0x7CC050):
    up = m.N[:, 1]; n = noise3(m.P, 0.9, 5); c = mix(rock[0], rock[1], np.clip(0.2 + rid * 0.55 + (n - 0.5) * 0.6, 0, 1)); g = (1 - smooth(0.1, 0.34, h + (n - 0.5) * 0.24)); c = c * (1 - g[:, None]) + mix(grass, 0xB4E070, n) * g[:, None]
    if snow < 1: s = smooth(snow - 0.06, snow + 0.06, h + (n - 0.5) * 0.22) * smooth(0.3, 0.55, up); c = c * (1 - s[:, None]) + rgb(0xFFFFFF) * s[:, None]
    m.C[:, :3] = np.clip(c, 0, 1); return m


@model
def mountain_a():
    m, h, r, rid = peak(6.4, 13.5, 3); m = paintpeak(m, h, r, rid, 0.44); return (m + Mesh.join([tinytree(math.cos(a) * d, math.sin(a) * d, 1.1, c, 0.35) for a, d, c in ((3.6, 5.3, 0x3F9A4A), (4.2, 5.7, 0x4FB04A), (4.9, 5.4, 0x3F9A4A), (5.5, 5.6, 0x4FB04A), (0.3, 5.5, 0x3F9A4A), (2.7, 5.6, 0x4FB04A))])).ao(0.8, 40, ground=0).mask(gloss=0.25)


@model
def mountain_b():
    m, h, r, rid = peak(6.0, 10.5, 14, 1.1); m = paintpeak(m, h, r, rid, 0.6, (0x7A5A58, 0xD8A888), 0x9ACB50); w = [tube([(0.4, 6.2, -1.5), (0.6, 4.0, -2.9), (0.2, 1.7, -4.4), (0.3, 0.25, -5.6)], [0.16, 0.24, 0.32, 0.5], 0x8AE4FF, 6).mask(gloss=1.0, glow=0.25)]; return (m + Mesh.join(w) + Mesh.join([tinytree(math.cos(a) * d, math.sin(a) * d, 1.0, 0x4FA84A, 0.3) for a, d in ((3.4, 5.0), (4.0, 5.2), (5.4, 5.1), (5.9, 5.3))])).ao(0.8, 40, ground=0).mask(gloss=0.25)


@model
def volcano():
    m, h, r, rid = peak(7.2, 11.5, 22, 1.0, 26, 0.17); m = paintpeak(m, h, r, rid, 1.0, (0x3E2E38, 0x8A5E58), 0x6A8A48); a = np.arctan2(m.P[:, 2], m.P[:, 0]); lava = np.maximum(1 - smooth(0.1, 0.17, r), np.maximum.reduce([(1 - smooth(0.06, 0.17, np.abs(np.angle(np.exp(1j * (a - q - 0.25 * np.sin(r * 9)))))) ) * (1 - smooth(l - 0.1, l, r)) for q, l in ((-1.5, 0.8), (-0.4, 0.55), (3.6, 0.7), (1.6, 0.5))]))
    m.C[:, :3] = m.C[:, :3] * (1 - lava[:, None]) + mix(0xFF4A0A, 0xFFD23C, np.clip(1 - r * 1.3, 0, 1)) * lava[:, None]; m.A[:, 1] = lava; sm = Mesh.join([ball((x, y, z), s, 0xF4ECF8, 2) for x, y, z, s in ((0, 10.4, 0), (0, 10.4, 0), (0.7, 11.8, 0.3))[1:]] if False else [ball((0.3, 10.9, 0.2), 1.1, 0xE8DCE8, 2), ball((1.1, 12.3, 0.7), 1.35, 0xF4ECF4, 2), ball((-0.3, 12.6, 0.2), 0.95, 0xFFF8FA, 2), ball((1.9, 13.8, 1.2), 1.0, 0xFFFFFF, 2)])
    return (m + sm.mask(gloss=0.05)).ao(0.7, 40, ground=0).mask(gloss=0.2)


@model
def forest_a():
    """Clump of firs."""
    P = []; rs = np.random.RandomState(8)
    for i in range(7):
        a = i * 2.4; d = 0.42 * math.sqrt(i) * 1.05; s = 0.95 + rs.rand() * 0.55; x, z = math.cos(a) * d, math.sin(a) * d
        P += [cone((x, 0.25 * s, z), (x, 1.35 * s, z), 0.55 * s, 0.02, 0x9A9A9A, 7, 0xC8C8C8, caps=False), cone((x, 0.85 * s, z), (x, 1.95 * s, z), 0.42 * s, 0.01, 0xC0C0C0, 7, 0xFFFFFF, caps=False)]
    return Mesh.join(P).mask(paint=1.0, gloss=0.1).ao(0.8, 36, ground=0)


@model
def forest_b():
    """Clump of round trees: every crown its own shade, light on top."""
    P = []; rs = np.random.RandomState(4)
    for i in range(12):
        a = i * 2.39996; d = 0.37 * math.sqrt(i); r = 0.36 + rs.rand() * 0.16; g = 0.7 + 0.3 * rs.rand(); c = int(g * 255)
        P.append(ball((math.cos(a) * d, r * 0.9 + 0.16 * rs.rand(), math.sin(a) * d), (r, r * 1.08, r), c << 16 | c << 8 | c, 1).tint(0xFFFFFF, lambda p, n: smooth(0.25, 0.95, n[:, 1]) * 0.6).tint(0x6A6A6A, lambda p, n: smooth(0.1, 0.9, -n[:, 1]) * 0.8))
    m = Mesh.join(P); m.T = m.T[~(m.N[m.T][:, :, 1] < -0.15).all(1)]; return m.mask(paint=1.0, gloss=0.3).ao(0.75, 36, ground=0)


@model
def farm():
    """Patchwork fields with a windmill: gulped whole."""
    P = [rbox((x, 0.08, z), (1.5, 0.16, 1.5), 0.04, c) for x, z, c in ((-0.8, -0.8, 0xF2CF4A), (0.8, -0.8, 0x8ACB4A), (-0.8, 0.8, 0x6AB84A), (0.8, 0.8, 0xE8A84A))] + [rbox((-0.8 + (k - 2) * 0.27, 0.2, -0.8), (0.12, 0.1, 1.35), 0.03, 0xFFE27A) for k in range(5)] + [cot(0.8, 0.75, 0.75, 0xE8504A, 0xF4F0FF, 0.14), lathe([(0.24, 0.1), (0.14, 1.3), (0, 1.5)], 8, 0xFFFFFF, hard=False).at(-0.8, 0.05, 0.8)] + [slab([(-0.06, 0), (0.06, 0), (0.1, 0.75), (-0.1, 0.75)], 0.03, 0xE8504A).rot(0, 0, a).at(-0.8, 1.35, 0.62) for a in (20, 110, 200, 290)]
    return Mesh.join(P).ao(0.6, 36, ground=0)


@model
def island():
    from town_props import M as TP
    P = [lathe([(2.0, -0.1), (1.8, 0.12), (1.3, 0.3), (0, 0.42)], 18, 0xFFE8B0, hard=False), lathe([(1.05, 0.3), (0.8, 0.5), (0, 0.62)], 14, 0x8ED85A, hard=False), TP['palm']().scale(0.62).at(-0.1, 0.45, 0), TP['palm']().rot(0, 150, 0).scale(0.45).at(0.3, 0.45, 0.3), ball((0.75, 0.35, -0.6), 0.22, 0xB8B0C0, 1)]; return Mesh.join(P).ao(0.5, 36)


@model
def pyramid(): return (Mesh.join([gbox((0, 0.55 + i * 0.62, 0), (6.6 - i * 0.95, 0.64, 6.6 - i * 0.95), 0xF4CB7A if i % 2 else 0xE8B864, n=(1, 1, 1), shade=0.15) for i in range(6)]) + cone((0, 4.0, 0), (0, 4.9, 0), 0.75, 0.0, 0xFFD23C, 4).rot(0, 45, 0) + rbox((0, 0.9, -3.3), (1.2, 1.3, 0.5), 0.05, 0xD8A450) + quads([(0, 0.8, -3.58)], (0, 0, -1), 0.35, 0.5, 0x4A2A1A)).ao(0.7, 40, ground=0)


@model
def cloud():
    """Whipped cream seen from above: a heap of round puffs with soft blue creases between them."""
    puffs = [(0, 0.10, 0, 0.92), (1.08, 0.0, 0.24, 0.72), (-1.08, 0.02, -0.14, 0.76), (0.52, 0.02, -0.62, 0.62), (-0.50, 0.0, 0.62, 0.64), (0.60, -0.02, 0.70, 0.54), (-0.60, 0.0, -0.72, 0.52), (1.74, -0.10, -0.14, 0.46), (-1.78, -0.08, 0.22, 0.50), (0.32, 0.52, 0.10, 0.58), (-0.58, 0.42, -0.06, 0.54)]
    C = np.array([q[:3] for q in puffs]); R = np.array([q[3] for q in puffs])
    def crease(p, n):
        d = np.sort(np.linalg.norm((p[:, None] - C[None]) / R[None, :, None], axis=2), axis=1); return (1 - smooth(0.0, 0.17, d[:, 1] - d[:, 0])) * 0.8
    m = blob([E((x, y, z), (r, r * 0.82, r), 0xFFFFFF) for x, y, z, r in puffs], 0.03, 26)
    return m.tint(0xA9C0F4, lambda p, n: 1 - smooth(-0.45, 0.6, n[:, 1])).tint(0x9CB4F0, crease).ao(0.7, 40).mask(gloss=0.0, glow=0.06)


@model
def silo():
    """Defence silo: open hatch with a cartoon rocket."""
    P = [rbox((0, 0.3, 0), (7.6, 0.6, 7.6), 0.1, 0x9AA68A), lathe([(2.8, 0.6), (2.8, 2.0), (2.2, 2.1), (2.1, 1.2)], 20, 0xC8D0BC), lathe([(2.1, 1.2), (0, 1.2)], 20, 0x2A3038)] + [b.at(0, 0, 0) for b in (lathe([(0.0, 1.0), (0.95, 1.2), (1.15, 2.4), (1.15, 5.8), (0.8, 7.4), (0, 8.9)], 16, cols=[0x5A6480, 0xF4F6FA, 0xF4F6FA, 0xFF4A4A, 0xFF4A4A], hard=False), lathe([(1.18, 3.4), (1.18, 4.0)], 16, 0xFF4A4A), disc((0, 5.0, -1.17), 0.4, 0x5CC8FF, 12, (0, 0, -1)).mask(gloss=1))] + [slab([(1.0, 1.2), (2.0, 0.9), (1.9, 1.8), (1.05, 3.2)], 0.16, 0xFF4A4A).rot(0, a, 0) for a in (45, 135, 225, 315)] + [rbox((s * 3.1, 2.6, 0), (0.3, 3.8, 3.4), 0.1, 0xFFC21F).rot(0, 0, s * -28).at(s * 0.4, 0.2, 0) for s in (-1, 1)] + [ball((sx * 3.4, 0.95, sz * 3.4), 0.24, 0xFF3040, 1).mask(glow=1.0) for sx in (-1, 1) for sz in (-1, 1)]
    return Mesh.join(P).ao(0.8, 44, ground=0)


@model
def command():
    P = [rbox((0, 0.35, 0), (15.6, 0.7, 7.8), 0.15, 0x9AA68A), blob([E((0, 0.6, 0.3), (4.6, 3.2, 3.2), 0xC8D0BC), Bx((-5.0, 1.3, 0.2), (4.2, 1.7, 5.0), 0.4, 0xB4C0A4), Bx((5.0, 1.3, 0.2), (4.2, 1.7, 5.0), 0.4, 0xB4C0A4)], 0.25, 26)] + [quads([(x, 1.9, -2.62 - 0.06 * (3 - abs(x)))], (0, 0.25, -1), 0.5, 0.26, 0xFFE79A, glow=0.9) for x in (-1.3, 0, 1.3)] + [(lathe([(0, 0), (0.9, 0.25), (1.7, 0.95)], 18, 0xF4F8FF, hard=False, inside=True) + lathe([(0, -0.06), (0.9, 0.17), (1.7, 0.95)], 18, 0xB8C4D8, hard=False) + tube([(0, 0, 0), (0, 1.2, 0)], 0.07, 0x5A6480, 5) + ball((0, 1.25, 0), 0.18, 0xFF3040, 1).mask(glow=1.0)).rot(-38, 25, 0).at(-5.0, 3.2, 0.2), tube([(-5.0, 2.0, 0.2), (-5.0, 3.3, 0.2)], 0.3, 0x5A6480, 8), slab(starpts(1.2), 0.1, 0xFFFFFF).mat(look((0, 0.9, -0.42), (0, 0.42, 0.9))).at(0, 3.55, -0.8), rbox((5.0, 2.4, 0), (1.6, 0.6, 1.6), 0.1, 0x7A8A6A), tube([(4.7, 2.7, -0.3), (4.7, 3.5, -2.0)], 0.2, 0x5A6480, 7), tube([(5.3, 2.7, -0.3), (5.3, 3.5, -2.0)], 0.2, 0x5A6480, 7)]
    return Mesh.join(P).ao(0.8, 44, ground=0)


TINT = {n: (0x5AB04E, 0xFF9A3C) for n in M}


# ------------------------------------------------------------------ far away
# The same blocks, villages and woods with a tenth of the triangles, for a creature that has outgrown them (build.py, FAR; Town.cs swaps them).
FAR = {}


def far(f): FAR[f.__name__[:-4]] = f; return f


def hut(x, z, s, wall, roof, a=0):
    h = 0.62 * s; w, d = s * 0.5, s * 0.4; m = box((0, h * 0.5, 0), (s, h, s * 0.8), wall); m.T = m.T[(m.N[m.T][:, :, 1].mean(1) > -0.5) & (m.N[m.T][:, :, 1].mean(1) < 0.5)]
    r = [Mesh([[-w * 1.2, h * 0.95, q * d * 1.25], [w * 1.2, h * 0.95, q * d * 1.25], [w * 1.2, h + s * 0.42, 0], [-w * 1.2, h + s * 0.42, 0]], np.tile(np.array([0, 0.77, q * 0.64]), (4, 1)), [(0, 1, 2), (0, 2, 3)]).col(roof).fix() for q in (-1, 1)]
    return Mesh.join([m] + r).rot(0, a, 0).at(x, 0.14, z)


def stump(x, z, w, h, col, y=0.0):
    """A tower a dozen pixels wide: four walls that darken toward the street, and a light roof. The windows are one stripe of light."""
    m = box((x, y + h / 2, z), (w, h, w), col, top=mix(col, 0xFFFFFF, 0.45)); m.T = m.T[m.N[m.T][:, :, 1].mean(1) > -0.5]
    return m.tint(0x5A6A90, lambda p, n: (1 - smooth(y, y + h * 0.7, p[:, 1])) * 0.45 * (np.abs(n[:, 1]) < 0.5)) + quads([(x, y + h * 0.55, z - w / 2 - 0.02)], (0, 0, -1), w * 0.30, h * 0.34, mix(col, 0x4A78B0, 0.6))


@far
def megacity_far():
    P = [rbox((0, 0.1, 0), (28, 0.24, 28), 0, 0x9A96B4)]; rs = np.random.RandomState(9)
    for i in range(8):
        for j in range(8):
            x, z = (i - 3.5) * 3.35, (j - 3.5) * 3.35; d = math.hypot(x, z)
            if d < 3.4: continue
            if rs.rand() < 0.1: P.append(quads([(x, 0.26, z)], (0, 1, 0), 1.3, 1.3, 0x6CBC50, up=(0, 0, 1))); continue
            P.append(stump(x, z, 2.0 + rs.rand() * 0.55, max(1.4, 9.4 - d * 0.52 + rs.rand() * 1.8), CITY[rs.randint(6)], 0.2))
    P += [lathe([(2.9, 0.2), (2.0, 3.6), (0.8, 9.0), (0, 15.5)], 7, 0xFFFFFF, cols=[0xF4F0FA, 0xD8E4FA, 0x9AC8F8, 0xFFC83A], hard=False), lathe([(1.0, 8.3), (1.9, 9.0), (0.9, 9.5)], 8, 0xFFC83A, hard=False)]
    return Mesh.join(P).ao(0.9, 50, ground=0)


@far
def citysprawl_far():
    P = [rbox((0, 0.08, 0), (18, 0.2, 20.5), 0, 0xA8A4B8)]; rs = np.random.RandomState(6)
    for i in range(6):
        for j in range(7):
            x, z = (i - 2.5) * 2.95, (j - 3) * 2.85; d = math.hypot(x, z)
            if rs.rand() < 0.12: P.append(quads([(x, 0.24, z)], (0, 1, 0), 1.15, 1.1, 0x6CBC50, up=(0, 0, 1))); continue
            h = max(0.9, 5.2 - d * 0.36 + rs.rand() * 1.5); P.append(stump(x, z, 1.7 + rs.rand() * 0.5, h, CITY[rs.randint(6)], 0.16))
    return Mesh.join(P).ao(0.9, 44, ground=0)


@far
def village_far():
    P = [lathe([(3.5, 0.0), (3.3, 0.16), (0, 0.2)], 11, 0xA8D86A, hard=False)]; rs = np.random.RandomState(3)
    for i, (x, z, s) in enumerate(((-2.0, -1.7, 1.15), (-0.3, -2.3, 1.0), (1.5, -1.8, 1.2), (2.4, -0.1, 1.05), (-2.5, 0.3, 1.1), (1.7, 1.6, 1.15), (-1.3, 1.9, 1.2), (0.3, 2.4, 0.95))): P.append(hut(x, z, s, [0xFFF3DC, 0xFFE0C0, 0xF4F0FF][i % 3], ROOFS[i % 5], rs.randint(-14, 14)))
    return Mesh.join(P + [box((0, 0.95, 0.1), (0.9, 1.6, 1.4), 0xFFFFFF), cone((0, 1.7, -0.3), (0, 3.2, -0.3), 0.55, 0, 0x4A6AD8, 5, caps=False)]).ao(0.7, 44, ground=0)


@far
def farm_far():
    P = [quads([(x, 0.14, z)], (0, 1, 0), 0.75, 0.75, c, up=(0, 0, 1)) for x, z, c in ((-0.8, -0.8, 0xFFDC5E), (0.8, -0.8, 0x8ACB4A), (-0.8, 0.8, 0x6AB84A), (0.8, 0.8, 0xE8A84A))]
    P += [hut(0.8, 0.75, 0.8, 0xE8504A, 0xF4F0FF), cone((-0.75, 0.1, 0.75), (-0.75, 1.0, 0.75), 0.24, 0.13, 0xFFF3DC, 5, caps=False), quads([(-0.75, 1.0, 0.52)], (0, 0.25, -1), 0.62, 0.07, 0xE04A48, up=(1, 1, 0)), quads([(-0.75, 1.0, 0.51)], (0, 0.25, -1), 0.62, 0.07, 0xE04A48, up=(-1, 1, 0))]
    return Mesh.join(P).ao(0.6, 36, ground=0)


@far
def forest_a_far():
    P = []; rs = np.random.RandomState(8)
    for i in range(7):
        a = i * 2.4; d = 0.42 * math.sqrt(i) * 1.05; s = 0.95 + rs.rand() * 0.55; x, z = math.cos(a) * d, math.sin(a) * d; P.append(cone((x, 0.25 * s, z), (x, 1.95 * s, z), 0.56 * s, 0.01, 0x9A9A9A, 5, 0xF4F4F4, caps=False))
    return Mesh.join(P).mask(paint=1.0, gloss=0.1).ao(0.8, 36, ground=0)


@far
def forest_b_far():
    P = []; rs = np.random.RandomState(4)
    for i in range(12):
        a = i * 2.39996; d = 0.37 * math.sqrt(i); r = 0.36 + rs.rand() * 0.16; g = 0.7 + 0.3 * rs.rand(); c = int(g * 255)
        P.append(ball((math.cos(a) * d, r * 0.9 + 0.16 * rs.rand(), math.sin(a) * d), (r * 1.08, r * 1.14, r * 1.08), c << 16 | c << 8 | c, 0).tint(0xFFFFFF, lambda p, n: smooth(0.25, 0.95, n[:, 1]) * 0.6).tint(0x6A6A6A, lambda p, n: smooth(0.1, 0.9, -n[:, 1]) * 0.8))
    m = Mesh.join(P); m.T = m.T[~(m.N[m.T][:, :, 1] < -0.15).all(1)]; return m.mask(paint=1.0, gloss=0.3).ao(0.75, 36, ground=0)
