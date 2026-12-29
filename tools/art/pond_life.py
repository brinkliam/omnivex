"""Everything that swims in the tide pool: the germ phase, the fish phase, and the player's little allies."""
import omxart
from omxart import *

M = {}


def model(f):
    M[f.__name__] = f
    return f


# ---------------------------------------------------------------- shared bits

def petal(base, d, l, w, col, tip=None, thick=0.25, up=(0, 1, 0), sub=1, curl=0.0):
    """A plump petal / leaf / flipper: a flattened ball stretched along d."""
    R = look(d, up)
    m = ball((0, 0, 0), (0.5, 0.5, 0.5), 0xFFFFFF, sub)
    t = m.P[:, 2] + 0.5
    m.C[:, :3] = mix(col, tip if tip is not None else col, smooth(0.35, 0.95, t))
    P = m.P.copy()
    P[:, 0] *= w * (0.55 + 0.75 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.8))
    P[:, 1] = P[:, 1] * w * thick * 1.4 + curl * l * t ** 2
    P[:, 2] = t * l
    m.P = P
    m = m.renormal().mat(R)
    m.P += np.array(base, F)
    return m


def fin(pts, depth, col, edge=None, plane='yz', bevel=0.22):
    return slab(pts, depth, col, bevel, edge, plane)


def leg(a, b, c, r, col, phase, foot=None):
    """Three-point insect leg with a swing weight."""
    m = tube([a, b, c], [r, r * 0.85, r * 0.45], col, 5)
    if foot is not None: m = m + ball(c, r * 1.1, foot, 1)
    y = abs(c[1] - a[1]) + abs(c[0] - a[0]) + 1e-6
    o = np.array(a, F)
    return m.w(leg=lambda p, n: np.clip(np.linalg.norm(p - o, axis=1) / y, 0, 1) * phase)


def cheeks(m, c, r, col=0xFF7FA6):
    return spots(m, [c, (-c[0], c[1], c[2])], r, col, 0.5)


# ---------------------------------------------------------------- germ phase

@model
def driftspore():
    b = blob([E((0, 0, 0), (0.39, 0.36, 0.39), 0x8EDB4E), E((0, -0.16, 0.02), (0.3, 0.22, 0.32), 0xF1FBB5)], 0.05, 13)
    b = b.tint(0x4DB23A, lambda p, n: smooth(0.12, 0.36, p[:, 1]) * 0.75)
    b = cheeks(b, (0.25, 0.02, 0.29), 0.075)
    fl = [petal((math.cos(a) * 0.27, -0.12, math.sin(a) * 0.27), (math.cos(a), 0.15, math.sin(a)), 0.27, 0.13, 0xC9F27A, 0xFFFFFF, 0.4) for a in np.arange(9) * 2 * np.pi / 9]
    fl = Mesh.join(fl).w(flap=lambda p, n: np.clip(np.hypot(p[:, 0], p[:, 2]) * 2 - 0.55, 0, 1))
    sprout = petal((0, 0.33, -0.05), (0.75, 0.75, -0.25), 0.34, 0.2, 0x3FA63C, 0x9BEA55, 0.25) + petal((0, 0.33, -0.05), (-0.75, 0.75, -0.25), 0.30, 0.18, 0x3FA63C, 0x9BEA55, 0.25)
    sprout = sprout.w(tail=0.35)
    return (b + fl + sprout + eyes((0.145, 0.12, 0.31), 0.105, look_dir=(0.05, 0.42, 1), iris=0x215E3A)).ao().mask(gloss=0.55)


@model
def glimmermite():
    s = blob([E((0, 0.03, -0.12), (0.33, 0.27, 0.36), 0xFF4F7B)], 0.03, 12).tint(0xC4214F, lambda p, n: 1 - smooth(-0.12, 0.08, p[:, 1]))
    s = s.tint(0x8E1238, lambda p, n: (np.abs(p[:, 0]) < 0.018) * (p[:, 1] > 0.05) * 1.0)
    s = spots(s, [(0.16, 0.22, -0.02), (-0.16, 0.22, -0.02), (0.2, 0.17, -0.26), (-0.2, 0.17, -0.26), (0.0, 0.3, -0.15)], [0.075, 0.075, 0.06, 0.06, 0.05], 0xFFE8A8, 0.2, glow=0.8)
    h = blob([E((0, 0.0, 0.26), (0.24, 0.2, 0.2), 0x5A1C48)], 0.03, 9)
    legs = []
    for i, z in enumerate((0.12, -0.08, -0.28)):
        for sx in (-1, 1):
            ph = (1 if (i + (sx > 0)) % 2 else -1)
            legs.append(leg((sx * 0.2, -0.06, z), (sx * 0.42, 0.0, z + 0.03), (sx * 0.5, -0.24, z + 0.06), 0.034, 0x5A1C48, ph))
    ant = tube([(0.09, 0.14, 0.36), (0.16, 0.3, 0.46), (0.24, 0.36, 0.56)], [0.02, 0.018, 0.012], 0x5A1C48, 5) + ball((0.25, 0.37, 0.57), 0.045, 0xFFE8A8, 1).mask(glow=0.9)
    ant = ant.mirror().w(tail=0.3)
    return (s + h + Mesh.join(legs) + ant + eyes((0.12, 0.1, 0.36), 0.095, look_dir=(0.12, 0.5, 1), iris=0x9A1B4C)).ao().mask(gloss=0.75)


@model
def shellbit():
    n = 30; t = np.linspace(0, 1, n); a = t * 2 * np.pi * 2.35 + 0.6
    rr = 0.03 + 0.25 * t ** 1.25
    pts = np.stack([np.cos(a) * rr * 0.98, 0.3 - 0.28 * t ** 1.1, np.sin(a) * rr * 0.98], 1)
    cols = [mix(0xEAFBFF, 0x4FB4F2, smooth(0, 0.75, np.array([x]))[0]) for x in t]
    cols = [mix(c, 0x2A6FC4, 0.55) if (i // 2) % 3 == 0 else c for i, c in enumerate(cols)]
    sh = tube(pts, 0.035 + 0.135 * t ** 1.1, sides=8, cols=cols).rot(-24, 0, 0).at(0, 0.02, -0.08).mask(gloss=0.95)
    ft = blob([E((0, -0.17, 0.02), (0.27, 0.11, 0.42), 0xFFE3C2), E((0, -0.08, 0.3), (0.17, 0.15, 0.16), 0xFFD3A6)], 0.05, 12)
    ft = cheeks(ft, (0.11, -0.05, 0.42), 0.04).w(tail=lambda p, n: smooth(0.05, 0.4, -p[:, 2]) * 0.3)
    st = tube([(0.07, 0.02, 0.34), (0.1, 0.14, 0.39)], [0.035, 0.03], 0xFFD3A6, 6).mirror()
    return (sh + ft + st + eyes((0.105, 0.19, 0.4), 0.075, look_dir=(0.1, 0.35, 1), iris=0x1C4E86)).ao().mask(gloss=0.85)


@model
def voltling():
    b = blob([E((0, 0, 0), 0.3, 0xFFE04A)], 0.03, 11).tint(0xFFF6B0, lambda p, n: smooth(0.0, 0.3, p[:, 1])).tint(0xFF9A1F, lambda p, n: 1 - smooth(-0.3, 0.0, p[:, 1]))
    sp = []
    for d in fib(16):
        if d[2] > 0.45 and -0.3 < d[1] < 0.75: continue
        sp.append(cone(d * 0.24, d * 0.52, 0.075, 0.0, 0xFFC21F, 5, 0xFFFBD0, caps=False))
    sp = Mesh.join(sp).mask(glow=lambda p, n: smooth(0.32, 0.5, np.linalg.norm(p, axis=1)) * 0.9)
    bolt = slab([(-0.03, 0), (0.05, 0.02), (0.02, 0.1), (0.09, 0.1), (-0.02, 0.27), (0.0, 0.15), (-0.07, 0.15)], 0.05, 0xFFFFFF, 0.1, 0xFFD21F).at(0, 0.26, 0).rot(-15, 0, 0).mask(glow=0.9)
    br = tube([(0.06, 0.17, 0.29), (0.2, 0.235, 0.24)], [0.028, 0.02], 0xB85A00, 5).mirror()
    return (b + sp + bolt + br + eyes((0.115, 0.08, 0.235), 0.095, look_dir=(0.05, 0.35, 1), iris=0xC24D00)).ao(0.7).mask(gloss=0.7, glow=lambda p, n: 0.18)


@model
def toxbloom():
    pet = []
    for ring, (n, l, w, el, c0, c1) in enumerate(((8, 0.42, 0.2, 0.12, 0x7A2FD0, 0xE06BFF), (7, 0.32, 0.17, 0.75, 0x9A3BE8, 0xFF9BF2))):
        for i in range(n):
            a = (i + ring * 0.5) / n * 2 * np.pi
            pet.append(petal((math.cos(a) * 0.1, -0.12 + ring * 0.05, math.sin(a) * 0.1), (math.cos(a), el, math.sin(a)), l, w, c0, c1, 0.35, curl=0.12))
    pet = Mesh.join(pet).w(flap=lambda p, n: np.clip(np.hypot(p[:, 0], p[:, 2]) * 2.2 - 0.3, 0, 1))
    core = blob([E((0, 0.05, 0), (0.17, 0.14, 0.17), 0xB8FF3C)], 0.02, 9).mask(glow=0.45)
    bub = Mesh.join([ball(p, r, 0xE4FF8A, 1).mask(glow=0.7) for p, r in (((0.08, 0.17, 0.05), 0.06), ((-0.07, 0.18, -0.03), 0.07), ((0.0, 0.2, -0.09), 0.045), ((0.01, 0.17, 0.1), 0.04))])
    base = blob([E((0, -0.26, 0), (0.24, 0.13, 0.24), 0x4B2A78)], 0.03, 8)
    return (base + pet + core + bub).ao().mask(gloss=0.6)


@model
def amoeba():
    gel = [E((0, 0, -0.02), (0.36, 0.27, 0.36), 0xF0408A), E((0, -0.1, 0.16), (0.3, 0.17, 0.26), 0xFF6FA6)]
    for a, l in ((50, 0.42), (-50, 0.42), (105, 0.46), (-105, 0.46), (152, 0.44), (-152, 0.44), (180, 0.48)):
        r = math.radians(a); d = np.array([math.sin(r), -0.12, math.cos(r)])
        gel.append(Cap(d * 0.2, d * l, 0.13, 0.075, 0xC92A78))
    m = blob(gel, 0.06, 38, cut=[E((0, -0.07, 0.42), (0.2, 0.085, 0.15), 0)], kcut=0.03, cutcol=0x5A0A34)
    m = m.tint(0xFF8FC0, lambda p, n: smooth(0.12, 0.28, p[:, 1]) * 0.6)
    m = spots(m, [(0.2, 0.2, -0.1), (-0.22, 0.17, -0.08), (0.05, 0.27, -0.2), (-0.08, 0.24, 0.02), (0.3, 0.08, 0.05), (-0.18, 0.12, -0.28), (0.2, 0.1, -0.3)], [0.05, 0.06, 0.05, 0.035, 0.035, 0.04, 0.045], 0xB31266, 0.3)
    m = m.w(flap=lambda p, n: smooth(0.28, 0.5, np.hypot(p[:, 0], p[:, 2])))
    nuc = ball((0, 0.22, -0.12), (0.13, 0.1, 0.13), 0xFFC23A, 2).mask(glow=0.7)
    th = Mesh.join([tooth((x, -0.012 - abs(x) * 0.12, 0.415 - abs(x) * 0.35), (0, -1, 0.15), 0.075, 0.024) for x in (-0.13, -0.065, 0, 0.065, 0.13)] + [tooth((x, -0.135 + abs(x) * 0.12, 0.4 - abs(x) * 0.35), (0, 1, 0.15), 0.06, 0.02) for x in (-0.1, -0.035, 0.035, 0.1)])
    br = tube([(0.05, 0.215, 0.3), (0.13, 0.26, 0.28), (0.24, 0.30, 0.2)], [0.03, 0.034, 0.02], 0x8E0F50, 6).mirror()
    return (m + nuc + th + br + eyes((0.13, 0.15, 0.27), 0.092, look_dir=(0.0, 0.45, 1), iris=0xFFC21F, pupil=0x3A0420, iris_a=52, pupil_a=24)).ao().mask(gloss=0.9)


# ---------------------------------------------------------------- fish phase

def fish_body(top, side, belly, w, h, l, res=16, k=0.05, nose=0.0, extra=()):
    b = blob([E((0, 0, 0.02), (w, h, l), side), Cap((0, 0.0, -l * 0.6), (0, 0.0, -l * 1.18), w * 0.55, w * 0.22, side), E((0, nose, l * 0.55), (w * 0.75, h * 0.7, l * 0.42), side)] + list(extra), k, res)
    b = b.tint(belly, lambda p, n: (1 - smooth(-h * 0.55, -h * 0.05, p[:, 1])))
    return b.tint(top, lambda p, n: smooth(h * 0.15, h * 0.75, p[:, 1]))


def tailw(z0, z1, amt=1.0):
    return lambda p, n: smooth(-z0, -z1, -p[:, 2]) * 0 + np.clip((z0 - p[:, 2]) / (z0 - z1), 0, 1) ** 1.4 * amt


@model
def minnow():
    b = fish_body(0x1F7FD6, 0x5FD0F5, 0xF7FDFF, 0.2, 0.22, 0.36, 17)
    b = b.tint(0xFFB13B, lambda p, n: smooth(0.028, 0.012, np.abs(p[:, 1] - 0.03)) * (p[:, 2] < 0.22) * 0.9)
    tl = fin([(-0.36, 0.0), (-0.47, 0.15), (-0.62, 0.23), (-0.545, 0.0), (-0.62, -0.21), (-0.47, -0.13)], 0.045, 0xFF8A2A, 0xFFC05A)
    tl = tl + petal((0.02, 0.0, -0.38), (0.55, 0.15, -1), 0.25, 0.13, 0xFF8A2A, 0xFFD27A, 0.18) + petal((-0.02, 0.0, -0.38), (-0.55, 0.15, -1), 0.25, 0.13, 0xFF8A2A, 0xFFD27A, 0.18)
    df = fin([(0.12, 0.17), (0.0, 0.36), (-0.12, 0.33), (-0.2, 0.15)], 0.045, 0xFF8A2A, 0xFFC05A)
    sf = petal((0.17, -0.05, 0.1), (1, -0.15, -0.55), 0.24, 0.13, 0xFF8A2A, 0xFFD27A, 0.18); sf = sf.w(flap=0.8); sf = sf + sf.flipx()
    m = (b + tl + df).w(tail=tailw(0.12, -0.6)) + sf
    return (m + eyes((0.145, 0.09, 0.3), 0.088, look_dir=(0.75, 0.5, 0.75), iris=0x123A66)).ao().mask(gloss=0.9)


@model
def shrimp():
    parts = []; z, y = 0.3, 0.0
    for i in range(6):
        s = 1 - i * 0.115; c = 0xFF7A4F if i % 2 == 0 else 0xFFD9C0
        parts.append(ball((0, y, z), (0.2 * s, 0.185 * s, 0.13), c, 2)); z -= 0.125; y += 0.028 - i * 0.016
    b = Mesh.join(parts)
    head = blob([E((0, 0.0, 0.34), (0.2, 0.19, 0.2), 0xFF6A3E), Cap((0, 0.09, 0.42), (0, 0.17, 0.66), 0.06, 0.012, 0xFF9A6A)], 0.04, 12)
    fan = Mesh.join([petal((0, y, z + 0.08), (x, 0.1, -1), 0.26, 0.13, 0xFF7A4F, 0xFFD9C0, 0.2) for x in (-0.85, -0.3, 0.3, 0.85)])
    legs = []
    for i, zz in enumerate((0.34, 0.2, 0.06, -0.08)):
        for sx in (-1, 1): legs.append(leg((sx * 0.1, -0.1, zz), (sx * 0.24, -0.16, zz + 0.02), (sx * 0.27, -0.32, zz - 0.02), 0.026, 0xFFB08A, 1 if (i + (sx > 0)) % 2 else -1))
    ant = tube([(0.07, 0.07, 0.5), (0.26, 0.2, 0.68), (0.42, 0.16, 0.4), (0.5, 0.12, 0.05)], [0.018, 0.015, 0.012, 0.006], 0xFF5A36, 5).mirror().w(tail=0.3)
    claw = (tube([(0.13, -0.05, 0.42), (0.27, -0.06, 0.55)], [0.035, 0.03], 0xFF6A3E, 6) + ball((0.3, -0.05, 0.62), (0.07, 0.055, 0.12), 0xFF4F2E, 1)).mirror()
    m = (b + fan).w(tail=tailw(0.1, -0.6, 0.7)) + head + Mesh.join(legs) + ant + claw
    return (m + eyes((0.15, 0.13, 0.42), 0.078, look_dir=(0.45, 0.5, 0.8), iris=0x3A1420)).ao().mask(gloss=0.85)


@model
def jelly():
    prof = [(0.0, 0.40), (0.14, 0.385), (0.27, 0.33), (0.37, 0.235), (0.43, 0.11), (0.45, 0.0), (0.42, -0.06)]
    bell = lathe(prof, 20, 0xD07BFF, hard=False)
    bell.C[:, :3] = mix(0xFFB6F3, 0xA24BF0, 1 - smooth(0.0, 0.36, bell.P[:, 1]))
    a = np.arctan2(bell.P[:, 2], bell.P[:, 0]); bell.C[:, :3] *= (1 - 0.13 * (np.cos(a * 10) > 0.35) * (bell.P[:, 1] < 0.3))[:, None]
    fr = Mesh.join([ball((math.cos(q) * 0.42, -0.06, math.sin(q) * 0.42), (0.085, 0.06, 0.085), 0xFFC9F7, 1) for q in np.arange(14) * 2 * np.pi / 14])
    bell = (bell + fr).w(flap=lambda p, n: smooth(0.3, 0.45, np.hypot(p[:, 0], p[:, 2])) * 0.8)
    under = lathe([(0.42, -0.06), (0.2, 0.05), (0, 0.08)], 16, 0x7A2FC0, hard=False, inside=True)
    arms = []
    for i in range(7):
        q = i / 7 * 2 * np.pi + 0.3; r = 0.24; x, z = math.cos(q) * r, math.sin(q) * r
        pts = [(x, -0.02, z), (x * 1.15 + 0.03 * math.sin(i), -0.22, z * 1.15 - 0.03), (x * 0.95, -0.42, z * 0.95 - 0.09), (x * 1.2, -0.62, z * 1.2 - 0.18)]
        arms.append(tube(pts, [0.045, 0.036, 0.028, 0.01], cols=[0xE79BFF, 0xF3B8FF, 0xFFD6FA, 0xFFFFFF], sides=6))
    arms = Mesh.join(arms).w(tail=lambda p, n: np.clip(-p[:, 1] * 1.7, 0, 1))
    m = bell + under + arms
    m = spots(m, [(0.18, 0.33, -0.12), (-0.2, 0.32, -0.08), (0.02, 0.38, -0.22), (0.3, 0.22, -0.2), (-0.3, 0.22, -0.22)], [0.05, 0.06, 0.045, 0.035, 0.035], 0xFFF2FF, 0.25, glow=0.6)
    m = cheeks(m, (0.27, 0.12, 0.33), 0.06, 0xFF6FB8)
    sm = tube([(-0.05, 0.1, 0.425), (0, 0.075, 0.435), (0.05, 0.1, 0.425)], 0.014, 0x5A1C8A, 5)
    return (m + sm + eyes((0.13, 0.19, 0.36), 0.075, look_dir=(0.1, 0.4, 1), iris=0x4A1C86)).at(0, 0.08, 0).ao().mask(gloss=0.85, glow=None)


@model
def glowfish():
    b = fish_body(0x22358C, 0x3A62D8, 0xA9E8FF, 0.31, 0.3, 0.34, 18, 0.05)
    b = spots(b, [(0.27, 0.05, 0.05), (-0.27, 0.05, 0.05), (0.24, 0.06, -0.12), (-0.24, 0.06, -0.12), (0.13, 0.26, -0.05), (-0.13, 0.26, -0.05), (0.0, 0.28, -0.18), (0.15, 0.17, -0.25), (-0.15, 0.17, -0.25)], [0.05, 0.05, 0.04, 0.04, 0.045, 0.045, 0.04, 0.03, 0.03], 0xFFF07A, 0.2, glow=1.0)
    tl = petal((0.02, 0, -0.38), (0.6, 0.1, -1), 0.26, 0.15, 0x4A7BFF, 0x9FE6FF, 0.2) + petal((-0.02, 0, -0.38), (-0.6, 0.1, -1), 0.26, 0.15, 0x4A7BFF, 0x9FE6FF, 0.2)
    sf = petal((0.27, -0.03, 0.02), (1, 0.05, -0.4), 0.24, 0.16, 0x4A7BFF, 0x9FE6FF, 0.2).w(flap=0.9); sf = sf + sf.flipx()
    st = tube([(0, 0.27, 0.12), (0, 0.46, 0.2), (0, 0.5, 0.38), (0, 0.42, 0.5)], [0.026, 0.02, 0.016, 0.014], 0x3A62D8, 6) + ball((0, 0.39, 0.53), 0.075, 0xFFF9C4, 2).mask(glow=1.0)
    lip = blob([Cap((-0.13, -0.1, 0.33), (0.13, -0.1, 0.33), 0.05, 0.05, 0x5F8CF0)], 0.02, 9)
    th = Mesh.join([tooth((x, -0.075, 0.355), (0, 1, 0.1), 0.075, 0.024) for x in (-0.09, 0.09)])
    m = (b + tl).w(tail=tailw(0.0, -0.6)) + sf + st.w(tail=0.25) + lip + th
    return (m + eyes((0.17, 0.12, 0.28), 0.105, look_dir=(0.3, 0.45, 1), iris=0x14235E)).ao().mask(gloss=0.85)


@model
def kelppod():
    b = blob([E((0, 0, 0.08), (0.24, 0.21, 0.27), 0x7FD04A), E((0, 0.0, -0.16), (0.19, 0.17, 0.22), 0x5DB83C), E((0, 0.01, -0.36), (0.12, 0.11, 0.14), 0x46A236)], 0.045, 16)
    b = b.tint(0xE6F79A, lambda p, n: 1 - smooth(-0.16, -0.02, p[:, 1]))
    lv = Mesh.join([petal((x * 0.1, 0.1, z), (x * 1.0, 0.45, -0.55), l, 0.17, 0x2E8E3C, 0xB4F06A, 0.22, curl=-0.1) for x, z, l in ((1, 0.0, 0.42), (-1, 0.0, 0.42), (0.8, -0.24, 0.36), (-0.8, -0.24, 0.36))]) + petal((0, 0.12, -0.36), (0, 0.5, -1), 0.34, 0.15, 0x2E8E3C, 0xB4F06A, 0.22)
    lv = lv.w(tail=lambda p, n: np.clip(np.linalg.norm(p - np.array([0, 0.1, -0.1]), axis=1) * 1.8 - 0.2, 0, 1) * 0.7)
    bb = Mesh.join([ball(c, r, 0xF9FFD2, 1).mask(glow=0.35) for c, r in (((0.17, 0.15, 0.0), 0.055), ((-0.16, 0.17, -0.08), 0.065), ((0.08, 0.17, -0.27), 0.05))])
    b = cheeks(b, (0.18, 0.0, 0.27), 0.055)
    return (b + lv + bb + eyes((0.11, 0.1, 0.27), 0.08, look_dir=(0.08, 0.42, 1), iris=0x1F5A2A)).ao().mask(gloss=0.7)


def hunter(top, side, belly, finc, fint, eye_c, res=36, brow=None, spikes=5, w=0.3, stripes=None):
    """Snapjaw family: a chunky toothy ambush fish. Lower jaw carries the jaw weight."""
    mouth = E((0, -0.045, 0.43), (0.25, 0.1, 0.2), 0)
    up = blob([E((0, 0.06, -0.02), (w, 0.25, 0.36), side), E((0, 0.08, 0.24), (w * 0.86, 0.17, 0.23), side), Cap((0, 0.03, -0.24), (0, 0.04, -0.46), 0.17, 0.07, side)], 0.05, res, cut=[mouth], kcut=0.015, cutcol=0x5E0B1E)
    up = up.tint(belly, lambda p, n: 1 - smooth(-0.14, 0.0, p[:, 1])).tint(top, lambda p, n: smooth(0.12, 0.24, p[:, 1]))
    if stripes: up = up.tint(stripes, lambda p, n: (np.sin(p[:, 2] * 26 + 0.6) > 0.55) * (p[:, 1] > 0.06) * (p[:, 2] < 0.1) * 0.85)
    lip = [(math.sin(t) * 0.215, -0.165, 0.21 + math.cos(t) * 0.23) for t in np.radians(np.linspace(-80, 80, 9))]
    jaw = blob([E((0, -0.18, 0.2), (w * 0.84, 0.08, 0.28), belly)] + [Cap(lip[i], lip[i + 1], 0.054, 0.054, side) for i in range(8)], 0.035, 26)
    th = []
    for a, l in ((-66, 0.1), (-40, 0.15), (-13, 0.115), (13, 0.115), (40, 0.15), (66, 0.1)): t = math.radians(a); th.append(tooth((math.sin(t) * 0.215, -0.135, 0.21 + math.cos(t) * 0.235), (math.sin(t) * 0.12, 1, 0.12), l, 0.036))
    jaw = (jaw + Mesh.join(th)).w(jaw=lambda p, n: smooth(-0.1, 0.3, p[:, 2]))
    ut = Mesh.join([tooth((x, -0.0 - abs(x) * 0.1, 0.415 - abs(x) * 0.5), (0, -1, 0.15), 0.09, 0.028) for x in (-0.155, -0.078, 0, 0.078, 0.155)])
    tl = fin([(-0.42, 0.04), (-0.52, 0.22), (-0.7, 0.3), (-0.61, 0.04), (-0.7, -0.2), (-0.52, -0.1)], 0.055, finc, fint) + petal((0.02, 0.04, -0.42), (0.5, 0.1, -1), 0.27, 0.14, finc, fint, 0.2) + petal((-0.02, 0.04, -0.42), (-0.5, 0.1, -1), 0.27, 0.14, finc, fint, 0.2)
    ds = Mesh.join([cone((0, 0.24 - i * 0.02, 0.14 - i * 0.125), (0, 0.43 - i * 0.035, 0.03 - i * 0.135), 0.06 - i * 0.004, 0, finc, 6, fint, caps=False) for i in range(spikes)])
    sf = petal((w * 0.85, -0.03, 0.04), (1, 0.05, -0.65), 0.32, 0.18, finc, fint, 0.2).w(flap=0.8); sf = sf + sf.flipx()
    br = tube([(0.05, 0.235, 0.36), (0.13, 0.285, 0.32), (0.25, 0.315, 0.2)], [0.032, 0.042, 0.02], brow or top, 6).mirror()
    m = (up + tl + ds).w(tail=tailw(0.0, -0.68)) + ut + jaw + sf + br
    return (m + eyes((0.155, 0.185, 0.29), 0.095, look_dir=(0.18, 0.5, 1), iris=eye_c, pupil=0x1A0508, iris_a=56, pupil_a=22, white=0xFFF6DC)).ao().mask(gloss=0.8)


@model
def snapjaw():
    return hunter(0xA3122E, 0xE8384A, 0xFFD9B0, 0xFF8A1F, 0xFFD45A, 0xFFB31F, stripes=0x7A0A24)


@model
def brood():
    m = hunter(0x3A1A86, 0x7A3FF0, 0xD9B8FF, 0xFF4FC8, 0xFFB0F0, 0xFF3BC0, 32, spikes=4)
    return spots(m, [(0.17, 0.24, -0.05), (-0.17, 0.24, -0.05), (0.12, 0.2, -0.24), (-0.12, 0.2, -0.24)], [0.045, 0.045, 0.035, 0.035], 0xFF8CF0, 0.25, glow=1.0)


@model
def lancer():
    b = blob([E((0, 0.02, 0.0), (0.25, 0.22, 0.42), 0x2A2F78), E((0, 0.05, 0.2), (0.2, 0.17, 0.24), 0x343C9A)], 0.05, 30, cut=[E((0, -0.07, 0.42), (0.17, 0.045, 0.16), 0)], kcut=0.012, cutcol=0x4A0A2A)
    b = b.tint(0xFFE04A, lambda p, n: (np.sin(p[:, 2] * 19 + 1.2) > 0.72) * (p[:, 1] > -0.02) * 1.0).tint(0xF6F0C8, lambda p, n: 1 - smooth(-0.15, -0.04, p[:, 1]))
    b = b.mask(glow=lambda p, n: (np.sin(p[:, 2] * 19 + 1.2) > 0.72) * (p[:, 1] > -0.02) * 0.9)
    sword = cone((0, 0.05, 0.38), (0, 0.08, 1.0), 0.07, 0.004, 0xFFD21F, 7, 0xFFFFFF).mask(glow=lambda p, n: smooth(0.5, 1.0, p[:, 2]) * 0.8)
    df = fin([(0.12, 0.18), (0.02, 0.42), (-0.12, 0.46), (-0.26, 0.17)], 0.05, 0xFFC21F, 0xFFF0A0)
    sf = petal((0.2, -0.02, 0.06), (1, 0.1, -0.7), 0.34, 0.16, 0xFFC21F, 0xFFF0A0, 0.2).w(flap=0.8); sf = sf + sf.flipx()
    br = tube([(0.05, 0.215, 0.3), (0.12, 0.25, 0.26), (0.21, 0.27, 0.16)], [0.026, 0.034, 0.018], 0x1A1E58, 6).mirror()
    return (b + sword + df + sf + br + eyes((0.13, 0.155, 0.24), 0.08, look_dir=(0.2, 0.5, 1), iris=0xFFE04A, pupil=0x140A30, iris_a=56, pupil_a=22)).ao().mask(gloss=0.85)


@model
def lancer_seg():
    b = ball((0, 0, 0), (0.42, 0.38, 0.6), 0x2A2F78, 2)
    b = b.tint(0xFFE04A, lambda p, n: smooth(0.13, 0.08, np.abs(p[:, 2] - 0.1))).mask(glow=lambda p, n: smooth(0.13, 0.08, np.abs(p[:, 2] - 0.1)) * 0.9)
    b = b.tint(0xF6F0C8, lambda p, n: 1 - smooth(-0.3, -0.12, p[:, 1]))
    df = fin([(0.3, 0.3), (-0.05, 0.62), (-0.4, 0.3)], 0.08, 0xFFC21F, 0xFFF0A0)
    return (b + df).ao().mask(gloss=0.85)


@model
def gulper():
    mouth = E((0, 0.0, 0.42), (0.3, 0.15, 0.24), 0)
    b = blob([E((0, 0.02, 0.05), (0.38, 0.33, 0.4), 0x5B2FC9), Cap((0, 0.02, -0.25), (0, 0.05, -0.6), 0.2, 0.05, 0x4A22A8), E((0, -0.16, 0.16), (0.36, 0.19, 0.34), 0xC7A4FF)], 0.06, 40, cut=[mouth], kcut=0.05, cutcol=0x2A0A4E)
    b = b.tint(0x3A1590, lambda p, n: smooth(0.1, 0.32, p[:, 1]) * 0.8)
    b = spots(b, [(0.2, 0.3, 0.0), (-0.24, 0.27, -0.04), (0.02, 0.35, -0.12), (0.3, 0.14, -0.08), (-0.32, 0.12, 0.04), (0.12, 0.24, -0.28), (-0.12, 0.25, -0.25), (0.02, 0.17, -0.42)], [0.055, 0.05, 0.06, 0.05, 0.05, 0.045, 0.04, 0.035], 0xFFD75A, 0.2, glow=0.9)
    star = [(math.sin(i * math.pi / 5) * (0.13 if i % 2 == 0 else 0.058), math.cos(i * math.pi / 5) * (0.13 if i % 2 == 0 else 0.058)) for i in range(10)]
    st = slab(star, 0.06, 0xFFF1A8, 0.25, 0xFFB31F).rot(-55, 0, 0).at(0, 0.38, 0.14).mask(glow=0.8)
    glowball = ball((0, 0.0, 0.33), (0.15, 0.09, 0.1), 0xFFF3B0, 2).mask(glow=1.0)
    tl = petal((0.02, 0.05, -0.55), (0.75, 0.2, -1), 0.3, 0.16, 0xA06BFF, 0xFFD6FF, 0.2) + petal((-0.02, 0.05, -0.55), (-0.75, 0.2, -1), 0.3, 0.16, 0xA06BFF, 0xFFD6FF, 0.2)
    sf = petal((0.34, 0.0, 0.0), (1, 0.15, -0.5), 0.34, 0.2, 0xA06BFF, 0xFFD6FF, 0.2).w(flap=0.9); sf = sf + sf.flipx()
    m = (b + tl).w(tail=tailw(-0.05, -0.8)) + sf + st + glowball
    return (m + eyes((0.23, 0.24, 0.27), 0.092, look_dir=(0.3, 0.5, 1), iris=0x2A1266)).ao().mask(gloss=0.85)


# ---------------------------------------------------------------- allies and pickups

@model
def spawnling():
    mouth = E((0, -0.02, 0.4), (0.21, 0.085, 0.17), 0)
    b = blob([E((0, 0.02, 0.0), (0.36, 0.33, 0.36), 0xFFFFFF), E((0, -0.15, 0.06), (0.32, 0.18, 0.32), 0xFFFFFF)], 0.05, 32, cut=[mouth], kcut=0.03, cutcol=0x6A1030)
    lip = 1 - omxart.CAVITY
    b = b.mask(paint=lambda p, n: lip).tint(0xD8D8D8, lambda p, n: (1 - smooth(-0.25, 0.05, p[:, 1])) * lip)
    th = Mesh.join([tooth((x, -0.085, 0.375 - abs(x) * 0.3), (0, 1, 0.15), 0.09, 0.03) for x in (-0.12, -0.04, 0.04, 0.12)])
    hn = cone((0.15, 0.29, 0.02), (0.24, 0.5, -0.04), 0.065, 0, 0xFFFFFF, 6, caps=False).mirror().mask(paint2=1.0)
    tl = cone((0, -0.05, -0.28), (0, 0.16, -0.62), 0.12, 0.01, 0xFFFFFF, 7, bend=(0, 0.06, 0)).mask(paint=1.0).w(tail=lambda p, n: np.clip((-0.28 - p[:, 2]) * 2.6, 0, 1))
    return (b + th + hn + tl + eyes((0.14, 0.17, 0.27), 0.105, look_dir=(0.05, 0.45, 1), iris=0x0F4C5C)).ao().mask(gloss=0.8)


@model
def crumb():
    """Plankton in a string (Crumbs.cs): the size of a pea on the screen, so a dozen facets and one highlight are plenty."""
    b = lathe([(0, -0.40), (0.30, -0.27), (0.41, 0.02), (0.28, 0.28), (0, 0.42)], 9, 0xFFFFFF, hard=False).tint(0xBFBFBF, lambda p, n: 1 - smooth(-0.35, 0.05, p[:, 1])).mask(paint=1.0, glow=0.45)
    return (b + disc((-0.13, 0.30, 0.16), 0.10, 0xFFFFFF, 6, (-0.35, 0.8, 0.48)).mask(glow=0.9)).mask(gloss=1.0)


@model
def morsel():
    """A juicy drop of ichor: tinted by its victim's DNA."""
    b = blob([E((0, -0.04, 0), (0.36, 0.33, 0.36), 0xFFFFFF), Cap((0, 0.15, 0), (0, 0.42, 0), 0.2, 0.05, 0xFFFFFF)], 0.07, 11)
    b = b.tint(0xBFBFBF, lambda p, n: 1 - smooth(-0.35, 0.0, p[:, 1])).mask(paint=1.0, glow=0.32)
    hl = ball((-0.15, 0.13, 0.26), (0.06, 0.09, 0.03), 0xFFFFFF, 1).mask(glow=0.8) + ball((-0.05, 0.03, 0.33), (0.03, 0.035, 0.02), 0xFFFFFF, 1).mask(glow=0.8)
    return (b + hl).ao(0.5).mask(gloss=1.0)
