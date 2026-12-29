"""The Omnivex itself: six body forms (cell -> hunter -> beast -> kaiju -> worldbreaker -> star eater), eyes, and mutation parts.
White areas are painted at runtime: mask A = skin colour, mask B = accent colour."""
import omxart
from omxart import *
from pond_life import petal, fin

M = {}
W = 0xFFFFFF
CREAM = 0xFFF2CF
MAW = 0x7A1034


def model(f):
    M[f.__name__] = f
    return f


def skin(m, belly=None, dark=None, freckles=None, fr=0.03, cut=MAW, back=0.8):
    """Paintable skin with a cream belly, a darker patterned back and glowing freckles."""
    p = m.P; cav = omxart.CAVITY if len(omxart.CAVITY) == len(p) else np.zeros(len(p))
    b = np.zeros(len(p)) if belly is None else np.clip(belly(p), 0, 1)
    d = np.zeros(len(p)) if dark is None else np.clip(dark(p), 0, 1)
    c = mix(W, CREAM, b); c = c * (1 - d * (1 - back))[:, None]
    m = m.copy(); m.C[:, :3] = c + (rgb(cut) - c) * cav[:, None]
    m.A[:, 0] = (1 - cav) * (1 - 0.86 * b)
    m.A[:, 1] = 0
    if freckles is not None:
        f = np.zeros(len(p))
        for q in freckles:
            for s in (-1, 1):
                dd = np.linalg.norm(p - np.array([q[0] * s, q[1], q[2]]), axis=1); rr = q[3] if len(q) > 3 else fr
                f = np.maximum(f, 1 - smooth(rr * 0.7, rr * 1.35, dd))
        f = f * (1 - cav)
        m.C[:, :3] = m.C[:, :3] + (1 - m.C[:, :3]) * f[:, None]
        m.A[:, 1] = f * 0.95; m.A[:, 0] = np.maximum(m.A[:, 0] * (1 - f), f * 0.45 * (1 - cav))
    return m


def acc(m, tip=None):
    """Accent-painted part."""
    return m.mask(paint2=1.0)


def spike(a, b, r, sides=7, bend=None, segs=3):
    m = cone(a, b, r, 0, 0xD9D9D9, sides, W, caps=False, bend=bend, segs=segs)
    return m.mask(paint2=1.0, gloss=0.75)


def claw(p, d, l, r):
    return cone(p, np.array(p, F) + np.array(d, F) * l, r, 0, 0xE8D9B8, 6, 0xFFFDF2, caps=False, bend=(0, -l * 0.25, 0), segs=2).mask(gloss=0.8)


SMILE = 0.05


def maw(x, y, z, w, h, d, smile=None):
    """The mouth hole: a wide opening whose corners turn up into a grin. The corners are shallow: the tops of the front legs sit right behind them."""
    s = SMILE if smile is None else smile
    return [E((x, y, z), (w * 0.80, h, d), 0)] + [E((x + q * w * 0.56, y + s, z + d * 0.12), (w * 0.42, h * 0.80, d * 0.62), 0) for q in (-1, 1)]


def jaw_piece(w, z0, z1, y, h, teeth, tl=0.12, res=30, lip=0.07, tongue=True, smile=None):
    """Lower jaw with an underbite: a U-shaped lip with raised corners (dropping again behind the cheeks, so its ends never show in an open mouth) and big teeth standing on it, so the bite reads from above. Rigid jaw weight 1."""
    grin = (SMILE if smile is None else smile) * 1.25
    ly = y + h * 0.35; fz = z1 - 0.04
    zb = z0 + (z1 - z0) * 0.25; rnd = lambda v: math.copysign(abs(v) ** 0.78, v); ts = np.radians(np.linspace(-90, 90, 15)); arc = [(w * 0.98 * rnd(math.sin(t)), ly + grin * 1.25 * abs(math.sin(t)) ** 2.4 * min(1, 2.4 * math.cos(t)) - lip * 0.5 * max(0, 1 - 2.4 * math.cos(t)), zb + (fz - zb) * rnd(math.cos(t))) for t in ts]; fat = [lip * (0.72 + 0.28 * min(1, 2.2 * math.cos(t))) for t in ts]
    j = blob([E((0, y - 0.01, (z0 + z1) / 2 - 0.03), (w * 0.95, h, (z1 - z0) / 2 + 0.02), W)] + [Cap(arc[i], arc[i + 1], fat[i], fat[i + 1], W) for i in range(len(arc) - 1)], 0.03, res)
    j = skin(j, belly=lambda p: 1 - smooth(y - h * 0.9, y + h * 0.2, p[:, 1]) * 0.75)
    parts = [j]
    if tongue: parts.append(ball((0, y + h * 0.72, (z0 + z1) / 2 + 0.01), (w * 0.5, h * 0.45, (z1 - z0) * 0.33), 0xFF6F93, 2).mask(gloss=0.9))
    ap = np.array(arc); seg = np.linalg.norm(np.diff(ap, axis=0), axis=1); cum = np.concatenate([[0], np.cumsum(seg)]) / seg.sum()
    for i in range(teeth):
        u = 0.14 + 0.72 * (i + 0.5) / teeth; k = min(len(arc) - 2, np.searchsorted(cum, u) - 1); q = ap[k] + (ap[k + 1] - ap[k]) * (u - cum[k]) / (cum[k + 1] - cum[k])
        big = 1.25 if i in (1, teeth - 2) else 0.85
        out = np.array([q[0] * 0.5, 0, 0.25]); L = tl * big
        parts.append(tooth(q + np.array([0, lip * 0.55, 0]), (out[0] * 0.5, 1, 0.1), L, L * 0.36, sides=6))
    return Mesh.join(parts).w(jaw=1.0)


def upper_teeth(w, y, z, n, l, curve=0.45):
    t = []
    for i in range(n):
        u = (i + 0.5) / n * 2 - 1
        t.append(tooth((u * w, y - abs(u) * 0.012, z - abs(u) ** 2 * w * curve), (u * 0.1, -1, 0.12), l * (1 - 0.25 * abs(u)), l * 0.33, sides=6))
    return Mesh.join(t)


def stub_leg(hip, foot, r, phase, claws=3, toe=0.075, col=W):
    hip, foot = np.array(hip, F), np.array(foot, F)
    m = blob([Cap(hip, foot + [0, r * 0.75, 0], r * 1.12, r * 0.85, W), E(foot + [0, r * 0.62, r * 0.28], (r * 1.02, r * 0.66, r * 1.25), W)], r * 0.4, 13)
    m = skin(m, belly=lambda p: 0 * p[:, 0], dark=lambda p: 1 - smooth(foot[1], foot[1] + r * 1.6, p[:, 1]), back=0.72)
    cl = [claw(foot + [x * r * 0.62, r * 0.34, r * 1.28], (x * 0.25, -0.1, 1), toe, toe * 0.42) for x in np.linspace(-1, 1, claws)]
    m = m + Mesh.join(cl)
    h = hip[1] - foot[1]
    return m.w(leg=lambda p, n: np.clip((hip[1] - p[:, 1]) / h, 0, 1.1) * phase * 0.9)


def tailw(z0, z1, a=1.0):
    return lambda p, n: np.clip((z0 - p[:, 2]) / (z0 - z1), 0, 1) ** 1.5 * a


def fan(base, d, l, w, thick=0.2, curl=0.0):
    return petal(base, d, l, w, 0xCFCFCF, W, thick, curl=curl).mask(paint2=1.0, gloss=0.6)


# ---------------------------------------------------------------- six forms.  EYES: centre (right eye), radius, look direction

EYES = {}
PIVOT = {}      # jaw hinge (y, z)


@model
def hero0():
    EYES['hero0'] = ((0.165, 0.225, 0.235), 0.135, (0.10, 0.62, 1)); PIVOT['hero0'] = (-0.10, 0.02)
    b = blob([E((0, 0.05, -0.02), (0.38, 0.33, 0.38), W), E((0, 0.09, 0.2), (0.32, 0.22, 0.22), W), E((0, -0.13, -0.02), (0.33, 0.22, 0.32), W), Cap((0, 0.0, -0.3), (0, 0.06, -0.62), 0.14, 0.035, W)], 0.06, 38,
             cut=maw(0, -0.1, 0.4, 0.27, 0.13, 0.27), kcut=0.02, cutcol=MAW)
    b = skin(b, belly=lambda p: 1 - smooth(-0.26, -0.08, p[:, 1]), dark=lambda p: smooth(0.16, 0.36, p[:, 1]) * (p[:, 2] < 0.18) * 0.9,
             freckles=[(0.2, 0.3, -0.08, 0.035), (0.12, 0.35, -0.2, 0.028), (0.28, 0.2, -0.16, 0.03), (0.06, 0.38, -0.06, 0.022), (0.2, 0.22, -0.28, 0.022)])
    b = b.w(tail=tailw(-0.2, -0.62), jaw=lambda p, n: -0.22 * smooth(-0.05, 0.25, p[:, 2]) * smooth(-0.08, 0.05, p[:, 1]))
    j = jaw_piece(0.285, -0.02, 0.45, -0.2, 0.1, 4, 0.13)
    t = upper_teeth(0.17, -0.005, 0.395, 2, 0.085)
    sf = fan((0.33, -0.08, 0.0), (1, 0.1, -0.5), 0.3, 0.19).w(flap=0.9); sf = sf + sf.flipx()
    tf = (fan((0, 0.06, -0.55), (0.6, 0.15, -1), 0.27, 0.16) + fan((0, 0.06, -0.55), (-0.6, 0.15, -1), 0.27, 0.16)).w(tail=1.0)
    hn = spike((0.21, 0.32, 0.02), (0.31, 0.5, -0.08), 0.065); hn = hn + hn.flipx()
    df = Mesh.join([spike((0, 0.385 - i * 0.04, -0.06 - i * 0.12), (0, 0.5 - i * 0.05, -0.16 - i * 0.14), 0.05 - i * 0.006) for i in range(3)])
    return (b + j + t + sf + tf + hn + df).ao().mask(gloss=0.8)


@model
def hero1():
    EYES['hero1'] = ((0.185, 0.225, 0.30), 0.125, (0.14, 0.62, 1)); PIVOT['hero1'] = (-0.08, 0.05)
    b = blob([E((0, 0.05, 0.2), (0.35, 0.27, 0.3), W), E((0, 0.03, -0.12), (0.29, 0.27, 0.32), W), Cap((0, 0.02, -0.32), (0.0, 0.08, -0.86), 0.17, 0.04, W), E((0, -0.12, -0.02), (0.27, 0.2, 0.34), W)], 0.06, 44,
             cut=maw(0, -0.09, 0.5, 0.28, 0.125, 0.27), kcut=0.02, cutcol=MAW)
    b = skin(b, belly=lambda p: 1 - smooth(-0.24, -0.07, p[:, 1]), dark=lambda p: np.maximum(smooth(0.14, 0.3, p[:, 1]) * (p[:, 2] < 0.14) * 0.6, (np.sin(p[:, 2] * 24) > 0.45) * (p[:, 1] > 0.0) * (p[:, 2] < 0.05) * 1.0),
             freckles=[(0.23, 0.17, -0.02, 0.035), (0.24, 0.13, -0.16, 0.032), (0.19, 0.12, -0.3, 0.028), (0.13, 0.12, -0.44, 0.024), (0.09, 0.12, -0.57, 0.02), (0.1, 0.3, 0.3, 0.022)])
    b = b.w(tail=tailw(-0.1, -0.86), jaw=lambda p, n: -0.2 * smooth(0.08, 0.36, p[:, 2]) * smooth(-0.06, 0.06, p[:, 1]))
    j = jaw_piece(0.3, 0.02, 0.56, -0.18, 0.095, 6, 0.125)
    t = upper_teeth(0.21, 0.0, 0.49, 4, 0.085)
    gl = Mesh.join([fan((0.29, 0.1 + i * 0.045, 0.1 - i * 0.04), (1, 0.25 + i * 0.4, -0.55 - i * 0.15), 0.34 - i * 0.03, 0.1, 0.45, 0.05) for i in range(3)]).w(flap=0.55); gl = gl + gl.flipx()
    tf = (fan((0, 0.08, -0.72), (0.5, 0.12, -1), 0.36, 0.18) + fan((0, 0.08, -0.72), (-0.5, 0.12, -1), 0.36, 0.18) + fin([(-0.45, 0.12), (-0.62, 0.36), (-0.9, 0.42), (-0.86, 0.1)], 0.05, 0xCFCFCF, W).mask(paint2=1.0)).w(tail=1.0)
    ds = Mesh.join([spike((0, 0.28 - i * 0.012, 0.0 - i * 0.12), (0, 0.45 - i * 0.03, -0.09 - i * 0.135), 0.058 - i * 0.006) for i in range(4)])
    lg = stub_leg((0.23, -0.1, 0.1), (0.35, -0.42, 0.16), 0.095, 1) + stub_leg((0.2, -0.1, -0.24), (0.31, -0.42, -0.24), 0.09, -1)
    lg = lg + lg.flipx()
    return (b + j + t + gl + tf + ds + lg).ao().mask(gloss=0.8)


@model
def hero2():
    EYES['hero2'] = ((0.175, 0.265, 0.33), 0.108, (0.14, 0.62, 1)); PIVOT['hero2'] = (-0.06, 0.10)
    b = blob([E((0, 0.06, -0.12), (0.37, 0.33, 0.4), W), E((0, 0.09, 0.25), (0.32, 0.25, 0.27), W), E((0.2, 0.02, 0.08), (0.2, 0.22, 0.22), W), E((-0.2, 0.02, 0.08), (0.2, 0.22, 0.22), W), E((0, 0.05, 0.42), (0.25, 0.14, 0.16), W),
              Cap((0, 0.03, -0.42), (0, -0.04, -0.72), 0.2, 0.12, W), Cap((0, -0.04, -0.72), (0.0, 0.05, -1.02), 0.12, 0.05, W), E((0, -0.12, -0.05), (0.31, 0.2, 0.38), W)], 0.06, 48,
             cut=maw(0, -0.075, 0.53, 0.29, 0.12, 0.27), kcut=0.02, cutcol=MAW)
    b = skin(b, belly=lambda p: 1 - smooth(-0.24, -0.08, p[:, 1]), dark=lambda p: np.maximum(smooth(0.2, 0.36, p[:, 1]) * (p[:, 2] < 0.2) * 0.8, (np.sin(p[:, 2] * 19 + np.abs(p[:, 0]) * 9) > 0.55) * (p[:, 1] > -0.02) * (p[:, 2] < 0.12)),
             freckles=[(0.31, 0.2, -0.02, 0.036), (0.33, 0.16, -0.16, 0.034), (0.29, 0.18, -0.3, 0.03), (0.2, 0.14, -0.46, 0.026), (0.13, 0.08, -0.62, 0.022)], back=0.72)
    b = b.w(tail=tailw(-0.32, -1.02), jaw=lambda p, n: -0.18 * smooth(0.12, 0.42, p[:, 2]) * smooth(-0.04, 0.08, p[:, 1]))
    j = jaw_piece(0.31, 0.08, 0.62, -0.17, 0.1, 6, 0.14)
    t = upper_teeth(0.215, 0.02, 0.535, 4, 0.09)
    hn = spike((0.2, 0.3, 0.17), (0.46, 0.56, 0.1), 0.085, bend=(0.02, 0.1, 0.12), segs=5); hn = hn + hn.flipx()
    ns = spike((0, 0.2, 0.52), (0, 0.36, 0.6), 0.055)
    ds = Mesh.join([spike((sx * 0.1, 0.37 - i * 0.035, 0.04 - i * 0.14), (sx * 0.17, 0.56 - i * 0.05, -0.05 - i * 0.155), 0.07 - i * 0.006) for i in range(4) for sx in (-1, 1)])
    ts = (spike((0.04, 0.06, -0.9), (0.2, 0.17, -1.02), 0.05) + spike((0.03, 0.05, -1.0), (0.15, 0.1, -1.2), 0.05)); ts = (ts + ts.flipx() + spike((0, 0.09, -0.98), (0, 0.27, -1.1), 0.05)).w(tail=1.0)
    lg = stub_leg((0.27, -0.03, 0.17), (0.37, -0.43, 0.23), 0.125, 1) + stub_leg((0.26, -0.04, -0.3), (0.35, -0.43, -0.3), 0.13, -1)
    lg = lg + lg.flipx()
    return (b + j + t + hn + ns + ds + ts + lg).ao().mask(gloss=0.72)


def plate_fin(c, h, w, tilt=0.0, lean=0.0):
    """Maple-leaf dorsal plate with a glowing rim (kaiju forms)."""
    o = [(-0.5, 0.0), (-0.62, 0.36), (-0.36, 0.42), (-0.4, 0.74), (-0.16, 0.7), (0.0, 1.0), (0.2, 0.62), (0.36, 0.6), (0.34, 0.32), (0.5, 0.22), (0.44, 0.0)]
    m = slab([(-x * w, y * h) for x, y in o], w * 0.2, 0xFFFFFF, 0.3, 0xFFFFFF, 'yz')
    m = m.mask(paint2=1.0, glow=lambda p, n: smooth(0.45, 1.0, p[:, 1] / h) * 0.75, gloss=0.7)
    m = m.rot(tilt, 0, lean); m.P += np.array(c, F)
    return m


@model
def hero3():
    EYES['hero3'] = ((0.15, 0.335, 0.39), 0.088, (0.16, 0.6, 1)); PIVOT['hero3'] = (0.02, 0.16)
    b = blob([E((0, 0.08, -0.12), (0.34, 0.35, 0.36), W), E((0, 0.17, 0.12), (0.33, 0.27, 0.24), W), E((0, 0.19, 0.33), (0.25, 0.2, 0.22), W), E((0, 0.15, 0.49), (0.2, 0.115, 0.15), W), E((0.13, 0.31, 0.32), (0.09, 0.06, 0.12), W), E((-0.13, 0.31, 0.32), (0.09, 0.06, 0.12), W),
              Cap((0, 0.02, -0.4), (0, -0.14, -0.75), 0.22, 0.14, W), Cap((0, -0.14, -0.75), (0.0, -0.08, -1.2), 0.14, 0.045, W), E((0, -0.1, -0.02), (0.29, 0.24, 0.32), W)], 0.055, 54,
             cut=maw(0, 0.035, 0.57, 0.235, 0.1, 0.24), kcut=0.018, cutcol=MAW)
    b = skin(b, belly=lambda p: (1 - smooth(-0.2, -0.02, p[:, 1])) * (p[:, 2] > -0.6), dark=lambda p: np.maximum(smooth(0.24, 0.42, p[:, 1]) * (p[:, 2] < 0.2) * 0.9, (np.sin(p[:, 2] * 22 + np.abs(p[:, 0]) * 14) > 0.5) * (p[:, 1] > 0.0) * (p[:, 2] < 0.2)),
             freckles=[(0.31, 0.22, 0.06, 0.032), (0.33, 0.17, -0.08, 0.032), (0.31, 0.15, -0.22, 0.03), (0.25, 0.1, -0.38, 0.028), (0.18, 0.0, -0.56, 0.025), (0.13, -0.04, -0.74, 0.022), (0.08, 0.34, 0.46, 0.018)], back=0.68)
    b = b.w(tail=tailw(-0.32, -1.2), jaw=lambda p, n: -0.2 * smooth(0.2, 0.45, p[:, 2]) * smooth(0.04, 0.16, p[:, 1]))
    j = jaw_piece(0.235, 0.12, 0.64, -0.055, 0.085, 6, 0.115, lip=0.06)
    t = upper_teeth(0.17, 0.105, 0.585, 6, 0.08)
    pl = []
    for i, (z, h) in enumerate(((0.2, 0.2), (0.06, 0.32), (-0.1, 0.42), (-0.27, 0.38), (-0.43, 0.28), (-0.6, 0.2), (-0.78, 0.14))):
        y = 0.35 - max(0, -z - 0.1) * 0.62 + (0.02 if z > 0.1 else 0.04)
        pl.append(plate_fin((0, y - 0.04, z), h, h * 0.72, -14).w(tail=tailw(-0.32, -1.2)))
        if i in (1, 2, 3, 4): s = plate_fin((0.15, y - 0.07, z - 0.07), h * 0.55, h * 0.45, -14, -28).w(tail=tailw(-0.32, -1.2)); pl += [s, s.flipx()]
    hn = spike((0.14, 0.36, 0.24), (0.24, 0.56, 0.04), 0.06, bend=(0.03, 0.04, -0.04), segs=4); hn = hn + hn.flipx() + spike((0, 0.26, 0.6), (0, 0.38, 0.65), 0.04)
    arm = blob([Cap((0.29, 0.12, 0.16), (0.42, -0.06, 0.28), 0.105, 0.085, W), Cap((0.42, -0.06, 0.28), (0.36, -0.14, 0.47), 0.085, 0.07, W)], 0.03, 16)
    arm = skin(arm, dark=lambda p: smooth(0.3, 0.5, p[:, 2]) * 0.8, back=0.75) + Mesh.join([claw((0.36 + x * 0.05, -0.15, 0.51), (x * 0.4 - 0.1, -0.2, 1), 0.12, 0.034) for x in (-1, 0, 1)])
    arm = arm.w(flap=0.5); arm = arm + arm.flipx()
    lg = stub_leg((0.24, -0.02, -0.12), (0.35, -0.44, -0.02), 0.155, 1, 3, 0.1); lg = lg + lg.flipx()
    core = ball((0, 0.02, 0.24), (0.1, 0.12, 0.08), W, 2).mask(paint2=1.0, glow=0.9)
    return (b + j + t + Mesh.join(pl) + hn + arm + lg + core).ao().mask(gloss=0.65)


def cracks(p, scale=5.0, width=0.055, seed=3):
    """Glowing cell cracks (distance between the two nearest random points)."""
    rs = np.random.RandomState(seed); pts = rs.rand(130, 3) * 2.6 - 1.3
    d = np.sort(np.linalg.norm(p[:, None, :] - pts[None], axis=2), axis=1)
    return 1 - smooth(width * 0.35, width, d[:, 1] - d[:, 0])


@model
def hero4():
    EYES['hero4'] = ((0.17, 0.235, 0.43), 0.092, (0.16, 0.6, 1)); PIVOT['hero4'] = (-0.04, 0.16)
    b = blob([E((0, 0.1, 0.32), (0.32, 0.24, 0.28), W), E((0, 0.05, 0.52), (0.26, 0.13, 0.15), W), E((0, 0.02, -0.08), (0.44, 0.3, 0.46), W), Cap((0, 0.0, -0.45), (0, -0.06, -0.92), 0.2, 0.06, W), E((0, -0.12, 0.0), (0.38, 0.2, 0.44), W)], 0.06, 48,
             cut=maw(0, -0.065, 0.62, 0.3, 0.12, 0.28), kcut=0.02, cutcol=MAW)
    b = skin(b, belly=lambda p: 1 - smooth(-0.26, -0.1, p[:, 1]), dark=lambda p: smooth(0.0, 0.2, p[:, 1]) * (p[:, 2] < 0.2), freckles=[(0.08, 0.32, 0.42, 0.024), (0.27, 0.16, 0.34, 0.024), (0.17, 0.05, -0.6, 0.026), (0.11, 0.04, -0.75, 0.022)], back=0.7)
    b = b.w(tail=tailw(-0.4, -0.92), jaw=lambda p, n: -0.16 * smooth(0.2, 0.45, p[:, 2]) * smooth(-0.02, 0.1, p[:, 1]))
    # the shell: a cracked, glowing mountain range
    sh = blob([E((0, 0.16, -0.12), (0.47, 0.32, 0.47), W), E((0, 0.3, -0.14), (0.3, 0.24, 0.32), W)], 0.06, 28, bump=lambda p: (fbm3(p, 5.0, 3, 5) - 0.5) * 0.07)
    sh = Mesh(sh.P, sh.N, sh.T).col(0x5A5266); keep = sh.P[:, 1] > 0.02 + (sh.P[:, 2] + 0.12) ** 2 * 0.3
    sh.T = sh.T[keep[sh.T].all(1)]
    cr = cracks(sh.P); sh.C[:, :3] = mix(0x6B6079, 0x453C55, smooth(0.2, 0.5, sh.P[:, 1]) * 0.6 + 0.4 * noise3(sh.P, 9)) * (1 - cr[:, None]) + cr[:, None]
    sh.C[:, 3] = cr; sh.A[:, 1] = cr * 1.0; sh.A[:, 2] = 0.35
    sp = []
    for x, z, h, r in ((0, -0.12, 0.42, 0.13), (0.2, 0.05, 0.27, 0.09), (-0.2, 0.05, 0.27, 0.09), (0.24, -0.26, 0.3, 0.1), (-0.24, -0.26, 0.3, 0.1), (0, 0.15, 0.24, 0.085), (0, -0.4, 0.27, 0.09), (0.36, -0.1, 0.2, 0.07), (-0.36, -0.1, 0.2, 0.07)):
        y = 0.5 - (x * x + (z + 0.12) ** 2) * 1.25
        sp.append(cone((x, y - 0.1, z), (x * 1.35, y + h, z - 0.08), r, 0.0, 0x5A5070, 6, W, caps=False, segs=3).mask(paint2=lambda p, n, y=y, h=h: smooth(y + h * 0.25, y + h * 0.8, p[:, 1]), glow=lambda p, n, y=y, h=h: smooth(y + h * 0.35, y + h, p[:, 1]) * 0.8))
    j = jaw_piece(0.32, 0.12, 0.73, -0.165, 0.105, 7, 0.14)
    t = upper_teeth(0.225, 0.03, 0.62, 4, 0.1)
    tk = cone((0.27, -0.08, 0.5), (0.36, 0.14, 0.78), 0.06, 0, 0xEADBB8, 7, 0xFFFDF2, caps=False, bend=(-0.06, 0.08, 0), segs=4).mask(gloss=0.85); tk = (tk + tk.flipx()).w(jaw=1.0)
    lg = stub_leg((0.32, -0.06, 0.24), (0.45, -0.44, 0.32), 0.12, 1) + stub_leg((0.36, -0.06, -0.08), (0.52, -0.44, -0.08), 0.12, -1) + stub_leg((0.3, -0.06, -0.38), (0.43, -0.44, -0.44), 0.12, 1)
    lg = lg + lg.flipx()
    tl = Mesh.join([spike((0, 0.1 - i * 0.03, -0.62 - i * 0.12), (0, 0.27 - i * 0.05, -0.74 - i * 0.13), 0.055 - i * 0.008) for i in range(3)]).w(tail=0.7)
    ey2 = ball((0.09, 0.33, 0.37), 0.032, 0xFFFFFF, 1).mask(paint2=1.0, glow=1.0); ey2 = ey2 + ey2.flipx()
    return (b + sh + Mesh.join(sp) + j + t + tk + lg + tl + ey2).ao().mask(gloss=None)


@model
def hero5():
    EYES['hero5'] = ((0.165, 0.2, 0.42), 0.1, (0.14, 0.6, 1)); PIVOT['hero5'] = (-0.06, 0.14)

    def wing_flap(p, n): return np.clip(np.abs(p[:, 0]) * 1.35 - 0.36, 0, 1.2)
    b = blob([E((0, 0.06, 0.3), (0.31, 0.24, 0.29), W), E((0, 0.02, 0.5), (0.24, 0.13, 0.15), W), E((0, 0.03, -0.05), (0.33, 0.24, 0.42), W), Cap((0, 0.02, -0.38), (0, 0.06, -0.95), 0.18, 0.07, W), Cap((0, 0.06, -0.95), (0, 0.12, -1.45), 0.07, 0.02, W),
              E((0.44, 0.04, -0.04), (0.36, 0.06, 0.24), W, (0, 24, 6)), E((-0.44, 0.04, -0.04), (0.36, 0.06, 0.24), W, (0, -24, -6)), E((0.78, 0.07, -0.24), (0.27, 0.04, 0.12), W, (0, 40, 8)), E((-0.78, 0.07, -0.24), (0.27, 0.04, 0.12), W, (0, -40, -8))], 0.055, 62,
             cut=maw(0, -0.075, 0.6, 0.27, 0.12, 0.27), kcut=0.02, cutcol=0x2A0838)
    rs = np.random.RandomState(4); st = []
    top = np.nonzero((b.N[:, 1] > 0.35) & (b.P[:, 2] < 0.3))[0]
    for i in rs.choice(top, 46, replace=False): q = b.P[i]; st.append((abs(q[0]), q[1], q[2], rs.choice([0.014, 0.018, 0.026, 0.034])))
    b = skin(b, belly=lambda p: (1 - smooth(-0.2, -0.05, p[:, 1])) * (np.abs(p[:, 0]) < 0.3), dark=lambda p: smooth(-0.02, 0.12, p[:, 1]) * (0.55 + 0.45 * (fbm3(p, 4.5, 3, 2) > 0.5)), freckles=st, cut=0x2A0838, back=0.5)
    edge = smooth(0.0, 0.03, np.abs(b.P[:, 0]) - 0.42) * (1 - smooth(-0.40, -0.18, b.P[:, 2] + np.abs(b.P[:, 0]) * 0.1)) * 0.9
    b.C[:, 3] = np.maximum(b.C[:, 3], edge); b.A[:, 0] *= 1 - edge; b.A[:, 1] = np.maximum(b.A[:, 1], edge * 0.6)
    b = b.w(tail=tailw(-0.3, -1.45), flap=wing_flap, jaw=lambda p, n: -0.18 * smooth(0.18, 0.44, p[:, 2]) * smooth(-0.03, 0.08, p[:, 1]))
    j = jaw_piece(0.285, 0.1, 0.69, -0.165, 0.09, 7, 0.125)
    t = upper_teeth(0.21, 0.02, 0.605, 6, 0.085)
    cr = Mesh.join([spike((x * 0.5, 0.25 - abs(x) * 0.12, 0.2 - abs(x) * 0.08), (x * 0.95, 0.56 - abs(x) * 0.45, 0.02 - abs(x) * 0.1), 0.05, segs=3).mask(glow=lambda p, n: smooth(0.35, 0.55, p[:, 1]) * 0.8) for x in (-0.44, -0.22, 0, 0.22, 0.44)])
    ds = Mesh.join([spike((0, 0.24 - i * 0.018, -0.04 - i * 0.15), (0, 0.42 - i * 0.03, -0.16 - i * 0.165), 0.05 - i * 0.005).mask(glow=0.4) for i in range(5)]).w(tail=tailw(-0.3, -1.45))
    tf = Mesh.join([fan((0, 0.11, -1.3), (x, 0.1, -1), 0.42 - abs(x) * 0.12, 0.13) for x in (-0.8, 0, 0.8)]).mask(glow=0.5).w(tail=1.0)
    wt = Mesh.join([spike((0.6 + i * 0.13, 0.06, -0.24 - i * 0.05), (0.68 + i * 0.16, 0.08, -0.5 - i * 0.05), 0.035) for i in range(3)]).w(flap=wing_flap); wt = wt + wt.flipx()
    return (b + j + t + cr + ds + tf + wt).ao().mask(gloss=0.85)


# ---------------------------------------------------------------- eyes (looked around and blinked from code). Unit radius, +z forward

@model
def hero_eye():
    m = eye((0, 0, 0), 1.0, (0, 0, 1), iris=0xFFFFFF, sides=18, iris_a=50, pupil_a=31, glint=False)
    ir = (np.abs(m.C[:, :3] - rgb(0xFFFFFF)).sum(1) < 0.01) & (np.degrees(np.arccos(np.clip(m.P[:, 2], -1, 1))) < 50.5) & (np.degrees(np.arccos(np.clip(m.P[:, 2], -1, 1))) > 30)
    m.C[ir, 3] = 1.0; m.A[ir, 1] = 0.35
    d = np.array([-0.3, 0.42, 0.86]); d /= np.linalg.norm(d); e = np.array([0.34, -0.3, 0.88]); e /= np.linalg.norm(e)
    g = ball(d * 0.95, 0.2, 0xFFFFFF, 2).mask(glow=1.0) + ball(e * 0.96, 0.1, 0xFFFFFF, 1).mask(glow=0.8)
    return (m + g).mask(gloss=1.0)


@model
def hero_lid():
    """Upper eyelid shell; rotate around x to blink."""
    t = np.radians(np.linspace(0, 88, 6)); m = lathe([(math.sin(x) * 1.12, math.cos(x) * 1.12) for x in t], 18, 0xFFFFFF, hard=False)
    r = Mesh.join([ball((math.cos(a) * 1.12, 0.02, math.sin(a) * 1.12), 0.09, 0xD0D0D0, 1) for a in np.linspace(0, 2 * np.pi, 16, endpoint=False)])
    return (m + tube([(math.cos(a) * 1.11, 0.03, math.sin(a) * 1.11) for a in np.linspace(0, 2 * np.pi, 19)], 0.07, 0xCFCFCF, 6, caps=False)).mask(paint=1.0, gloss=0.8)


def eyes(eye_, lid, c, r, d, open_=-40, tilt=20):
    """Both eyes in place, lids drawn together the way the game does it (CreatureBody.Eyes). c, r, d: centre of the right one, radius, look direction."""
    o = []
    for s in (1, -1): R = look((d[0] * s, d[1], d[2])); q = (c[0] * s, c[1], c[2]); o += [eye_.scale(r).mat(R).at(*q), lid.mat(rotm(0, 0, tilt * s) @ rotm(open_, 0, 0)).scale(r * 1.03).mat(R).at(*q)]
    return Mesh.join(o)


# ---------------------------------------------------------------- mutation parts: base at the origin, growing along +z (away from the body), +y towards the back's top

@model
def p_tentacle():
    n = 11; t = np.linspace(0, 1, n)
    pts = np.stack([0 * t, 0.06 * np.sin(t * 4.2) - 0.1 * t, t], 1); r = 0.085 * (1 - t) ** 0.8 + 0.012
    m = tube(pts, r, sides=8, cols=[mix(0xFFFFFF, 0xC4C4C4, x) for x in t]).mask(paint=1.0)
    su = Mesh.join([ball(pts[i] + np.array([sx * r[i] * 0.42, -r[i] * 0.78, 0]), r[i] * 0.36, 0xFFE3EE, 1) for i in range(1, 9) for sx in (-1, 1)])
    tip = ball(pts[-1], 0.034, W, 1).mask(paint2=1.0, glow=0.9)
    return (m + su + tip).w(tail=lambda p, n: np.clip(p[:, 2], 0, 1) ** 1.3).ao(0.8).mask(gloss=0.85)


@model
def p_spine():
    return (spike((0, 0, -0.06), (0, 0.08, 1.0), 0.2, 8, bend=(0, -0.22, 0), segs=5) + lathe([(0.27, -0.06), (0.25, 0.04), (0.16, 0.1)], 10, 0xBDBDBD).rot(90, 0, 0).mask(paint=1.0)).ao().mask(gloss=0.8)


@model
def p_plate():
    m = blob([E((0, 0, 0), (0.5, 0.42, 0.17), W), E((0, 0.05, 0.1), (0.3, 0.24, 0.13), W)], 0.05, 16)
    m = m.tint(0xBFBFBF, lambda p, n: smooth(0.36, 0.5, np.hypot(p[:, 0], p[:, 1] * 1.15))).mask(paint2=1.0)
    st = Mesh.join([ball((x, y, 0.19 - 0.25 * (x * x + y * y)), 0.04, W, 1).mask(paint2=1.0, glow=0.6) for x, y in ((0, 0.12), (0.17, 0.0), (-0.17, 0.0), (0, -0.14))])
    return (m + st).ao().mask(gloss=0.85)


@model
def p_siphon():
    prof = [(0.26, -0.05), (0.24, 0.25), (0.2, 0.55), (0.27, 0.8), (0.33, 0.95), (0.28, 0.98), (0.17, 0.7)]
    m = lathe(prof, 14, W, hard=False).rot(90, 0, 0).mask(paint=1.0)
    rg = Mesh.join([tube([(math.cos(a) * r, math.sin(a) * r, z) for a in np.linspace(0, 2 * np.pi, 15)], 0.035, 0xD0D0D0, 6, caps=False).mask(paint2=1.0) for r, z in ((0.255, 0.18), (0.235, 0.4))])
    gl = disc((0, 0, 0.72), 0.19, W, 14, (0, 0, 1)).mask(paint2=1.0, glow=1.0)
    return (m + rg + gl).ao().mask(gloss=0.8, glow=None)


@model
def p_lure():
    st = tube([(0, 0, -0.05), (0, 0.12, 0.4), (0, 0.1, 0.75), (0, -0.05, 0.98)], [0.075, 0.055, 0.042, 0.035], W, 7).mask(paint=1.0)
    bl = ball((0, -0.12, 1.06), 0.17, 0xFFFBE0, 2).mask(glow=1.0) + Mesh.join([petal((0, -0.05, 0.96), (math.cos(a), 0.2, math.sin(a) * 0.6 + 0.3), 0.2, 0.1, 0xDADADA, W, 0.3).mask(paint2=1.0) for a in np.arange(5) * 2 * np.pi / 5])
    return (st + bl).w(tail=lambda p, n: np.clip(p[:, 2], 0, 1) * 0.5).ao(0.6).mask(gloss=0.9)


@model
def p_eyestalk():
    st = tube([(0, 0, -0.05), (0, 0.06, 0.4), (0, 0.0, 0.8)], [0.13, 0.085, 0.1], W, 8).mask(paint=1.0)
    e = eye((0, 0.0, 0.95), 0.25, (0, 0.55, 1), iris=0xFFC83A, pupil=0x140A20, iris_a=56, pupil_a=20)
    cup = lathe([(0.0, -0.25), (0.2, -0.2), (0.28, -0.04), (0.27, 0.02)], 12, 0xD8D8D8, hard=False).rot(60, 0, 0).at(0, 0, 0.95).mask(paint=1.0)
    return (st + cup + e).w(tail=lambda p, n: np.clip(p[:, 2], 0, 1) * 0.35).ao(0.7).mask(gloss=0.9)


@model
def p_fang():
    """A big sabre tusk for the maw; base at origin, curving forward and up."""
    m = cone((0, 0, -0.05), (0, 0.55, 0.62), 0.16, 0.0, 0xF0E0BC, 9, 0xFFFFFF, caps=False, bend=(0, 0.25, -0.05), segs=6)
    return (m + tube([(math.cos(a) * 0.17, math.sin(a) * 0.17, 0.0) for a in np.linspace(0, 2 * np.pi, 13)], 0.05, 0xD03A62, 6, caps=False)).ao(0.7).mask(gloss=0.95)


@model
def p_hump():
    m = blob([E((0, 0, 0.0), (0.5, 0.52, 0.34), W), E((0, 0.05, 0.18), (0.34, 0.36, 0.26), W)], 0.06, 18, bump=lambda p: 0.012 * np.sin(p[:, 1] * 26))
    m = m.tint(0xB9B9B9, lambda p, n: (np.sin(p[:, 1] * 26) < -0.2) * 0.8).mask(paint=1.0)
    k = Mesh.join([ball((x, y, 0.38 - (x * x + y * y) * 0.9), (0.075, 0.075, 0.05), W, 1).mask(paint2=1.0) for x, y in ((0, 0.0), (0.2, 0.12), (-0.2, 0.12), (0.18, -0.16), (-0.18, -0.16))])
    return (m + k).ao().mask(gloss=0.7)


@model
def p_acid():
    m = ball((0, 0, 0.32), (0.42, 0.42, 0.44), 0x9BFF3C, 3).mask(glow=0.42)
    m = m.tint(0xE9FF9A, lambda p, n: smooth(0.4, 0.75, p[:, 2])).tint(0x3FA81E, lambda p, n: 1 - smooth(0.0, 0.25, p[:, 2]))
    bb = Mesh.join([ball(np.array([0, 0, 0.32]) + d * 0.4, 0.07, 0xF6FFC8, 1).mask(glow=0.9) for d in fib(26)[2:22:3]])
    cu = lathe([(0.3, -0.08), (0.36, 0.05), (0.4, 0.14), (0.34, 0.16)], 12, W, hard=False).rot(90, 0, 0).mask(paint=1.0)
    dr = ball((0, -0.36, 0.42), (0.05, 0.1, 0.05), 0xC8FF5A, 1).mask(glow=0.8)
    return (m + bb + cu + dr).ao(0.6).mask(gloss=1.0)


@model
def p_frill():
    """A webbed sail: ribs and membrane fanning out along +z."""
    ribs, web = [], []; n = 6
    an = np.radians(np.linspace(-58, 58, n)); L = [0.72, 0.92, 1.0, 1.0, 0.92, 0.72]
    tips = [np.array([math.sin(a) * l, 0.10 * (1 - abs(i - 2.5) / 2.5), math.cos(a) * l]) for i, (a, l) in enumerate(zip(an, L))]
    for t in tips: ribs.append(tube([(0, 0, 0), t * 0.5 + np.array([0, 0.03, 0]), t], [0.05, 0.035, 0.012], W, 6).mask(paint2=1.0))
    for i in range(n - 1):
        def fn(u, v, a=tips[i], b=tips[i + 1]):
            p = (a[None] * (1 - u[:, None]) + b[None] * u[:, None]) * v[:, None]; return p * (1 - 0.16 * np.sin(np.pi * u) * v)[:, None]
        web.append(sheet(fn, 4, 5, 0xFFFFFF).mask(paint=1.0, glow=lambda p, n: smooth(0.5, 1.0, np.linalg.norm(p, axis=1)) * 0.35))
    return (Mesh.join(ribs) + Mesh.join(web)).w(flap=lambda p, n: np.clip(p[:, 2], 0, 1)).mask(gloss=0.6)


@model
def p_volt():
    o = ball((0, 0, 0.42), 0.27, 0xFFF27A, 2).mask(glow=1.0)
    cu = lathe([(0.3, -0.06), (0.24, 0.08), (0.2, 0.18)], 12, W).rot(90, 0, 0).mask(paint=1.0)
    c = [cone((math.cos(a) * 0.2, math.sin(a) * 0.2, 0.06), (math.cos(a) * 0.3, math.sin(a) * 0.3, 0.98), 0.06, 0.012, 0xC9C9C9, 6, W, bend=(math.cos(a) * 0.18, math.sin(a) * 0.18, -0.15), segs=5).mask(paint2=1.0) for a in np.arange(4) * np.pi / 2 + 0.4]
    b = [slab([(-0.05, 0), (0.05, 0.03), (0.0, 0.13), (0.08, 0.13), (-0.03, 0.34), (0.0, 0.19), (-0.09, 0.19)], 0.05, 0xFFFBD0, 0.1, 0xFFD21F).rot(0, 0, i * 120).at(0, 0, 0.45).mask(glow=1.0) for i in range(3)]
    return (o + cu + Mesh.join(c) + Mesh.join(b)).ao(0.5).mask(gloss=0.9)


@model
def p_cilia():
    """A skirt of paddles around the waist (centred on the body, unit radius 0.5)."""
    m = Mesh.join([petal((math.cos(a) * 0.36, -0.08, math.sin(a) * 0.36), (math.cos(a), -0.25, math.sin(a)), 0.27, 0.085, 0xBEBEBE, W, 0.35).mask(paint2=1.0) for a in np.arange(20) * 2 * np.pi / 20])
    return m.w(flap=lambda p, n: np.clip(np.hypot(p[:, 0], p[:, 2]) * 3 - 1, 0, 1)).mask(gloss=0.6)


@model
def p_spore():
    o = []
    for x, y, h, r in ((0, 0, 0.62, 0.3), (0.24, 0.12, 0.42, 0.2), (-0.2, 0.17, 0.36, 0.18), (0.05, -0.26, 0.34, 0.17)):
        o.append(tube([(x * 0.7, y * 0.7, -0.05), (x, y, h * 0.7)], [r * 0.4, r * 0.3], 0xF3E4FF, 7))
        cap = lathe([(0, 1.0), (0.5, 0.86), (0.88, 0.5), (1.0, 0.1), (0.8, 0.0), (0.0, 0.08)], 12, 0xB44BFF, hard=False).scale(r, r * 0.8, r).rot(90, 0, 0).at(x, y, h * 0.62)
        cap = spots(cap, [(x + r * 0.45 * math.cos(q), y + r * 0.45 * math.sin(q), h * 0.62 + r * 0.66) for q in (0.3, 2.4, 4.5)], r * 0.2, 0xFFE9FF, 0.3, glow=0.8); o.append(cap)
    return Mesh.join(o).ao().mask(gloss=0.6)


@model
def p_gravity():
    o = ball((0, 0, 0.45), 0.27, 0x1A0838, 2).tint(0x6A2BE8, lambda p, n: smooth(0.55, 0.72, p[:, 2]))
    def ring(R, r, rx, ry, c): return tube([(math.cos(a) * R, math.sin(a) * R, 0) for a in np.linspace(0, 2 * np.pi, 25)], r, c, 6, caps=False).rot(rx, ry, 0).at(0, 0, 0.45).mask(glow=1.0)
    return (o + ring(0.43, 0.035, 70, 0, 0xB98CFF) + ring(0.52, 0.022, 50, 40, 0xFF9CF2) + lathe([(0.22, -0.06), (0.17, 0.1), (0.1, 0.2)], 10, W).rot(90, 0, 0).mask(paint=1.0)).mask(gloss=1.0)


@model
def p_crown():
    g = lambda m: m.mask(gloss=1.0)
    pts = [(0.5 * math.cos(a), 0, 0.5 * math.sin(a)) for a in np.linspace(0, 2 * np.pi, 29)]
    b = lathe([(0.44, 0), (0.52, 0.0), (0.54, 0.1), (0.52, 0.2), (0.44, 0.2)], 24, 0xFFC21F, hard=True)
    sp = []
    for i in range(7):
        a = i / 7 * 2 * np.pi + np.pi / 2; d = np.array([math.cos(a), 0, math.sin(a)]); h = 0.62 if i == 0 else 0.5
        sp.append(cone(d * 0.49 + [0, 0.12, 0], d * 0.6 + [0, h, 0], 0.13, 0.02, 0xFFC21F, 7, 0xFFE98A)); sp.append(ball(d * 0.61 + [0, h + 0.03, 0], 0.055, 0xFFF4C0, 1).mask(glow=0.7))
        sp.append(ball(d * 0.54 + [0, 0.1, 0], 0.06, [0xFF3B6B, 0x3CC8FF, 0x7CFF5A][i % 3], 1).mask(glow=0.5))
    return g(b + Mesh.join(sp)).ao(0.8)


@model
def p_hull():
    m = rbox((0, 0, 0.02), (0.92, 0.72, 0.2), 0.07, 0x9AA6B8, top=0xB4C0D2)
    st = rbox((0, 0, 0.13), (0.94, 0.16, 0.05), 0.02, 0xFFC21F)
    rv = Mesh.join([ball((x * 0.36, y * 0.26, 0.125), 0.045, 0xE6EEF8, 1) for x in (-1, 0, 1) for y in (-1, 1)])
    return (m + st + rv).ao().mask(gloss=0.9)


@model
def p_rail():
    """Back-mounted railgun, lying along +z (forward), base below."""
    b = rbox((0, 0.02, -0.1), (0.3, 0.2, 0.5), 0.05, 0x707C92); r = rbox((0.09, 0.14, 0.12), (0.075, 0.1, 1.15), 0.025, 0x98A6BE); r = r + r.flipx()
    g = rbox((0, 0.14, 0.12), (0.075, 0.06, 1.05), 0.02, 0x7AF6FF).mask(glow=1.0)
    c = Mesh.join([rbox((0, 0.14, z), (0.31, 0.19, 0.075), 0.03, 0xFF8A2A) for z in (-0.28, -0.02, 0.24, 0.5)])
    return (b + r + g + c).ao(0.8).mask(gloss=0.9)


@model
def p_emp():
    b = lathe([(0.36, -0.06), (0.33, 0.08), (0.2, 0.16), (0.12, 0.3)], 12, 0x7C889E).rot(90, 0, 0)
    c = Mesh.join([tube([(math.cos(a) * r, math.sin(a) * r, z) for a in np.linspace(0, 2 * np.pi, 15)], 0.032, 0xFF9A3C, 6, caps=False) for r, z in ((0.17, 0.27), (0.145, 0.37), (0.12, 0.47))])
    return (b + c + tube([(0, 0, 0.2), (0, 0, 0.62)], 0.07, 0x98A6BE, 8) + ball((0, 0, 0.74), 0.17, 0x8AF4FF, 2).mask(glow=1.0)).ao(0.7).mask(gloss=0.9)


@model
def p_crusher():
    """One steel mandible, curving inwards (mirror for the other side)."""
    m = blob([Cap((0, 0, -0.08), (0.2, 0, 0.36), 0.15, 0.13, 0x8E9AB0), Cap((0.2, 0, 0.36), (0.06, 0, 0.86), 0.13, 0.045, 0xC2CEE0)], 0.05, 18)
    t = Mesh.join([cone((0.1 - i * 0.012, 0, 0.36 + i * 0.13), (-0.03, 0, 0.42 + i * 0.13), 0.055, 0, 0xEAF2FF, 6, caps=False) for i in range(4)])
    return (m + t + ball((0, 0, -0.04), 0.17, 0xFF8A2A, 2)).ao().mask(gloss=0.95)


@model
def p_stomp():
    """A stone-booted foot; sole at y = 0, toes to +z."""
    m = blob([E((0, 0.2, 0.0), (0.32, 0.24, 0.36), 0x8B8398), E((0, 0.12, 0.2), (0.34, 0.15, 0.24), 0x9C94AA)], 0.05, 16, bump=lambda p: (noise3(p, 7) - 0.5) * 0.04)
    cl = Mesh.join([claw((x * 0.2, 0.09, 0.4), (x * 0.2, 0, 1), 0.2, 0.075) for x in (-1, 0, 1)])
    bd = tube([(math.cos(a) * 0.29, 0.33, math.sin(a) * 0.31 - 0.02) for a in np.linspace(0, 2 * np.pi, 17)], 0.055, W, 6, caps=False).mask(paint2=1.0, glow=0.4)
    return (m + cl + bd).ao(ground=0).mask(gloss=0.5)


@model
def p_scale():
    cs = (0x5AF0FF, 0xFF7AE0, 0xB8FF6A, 0xFFD75A, 0x8A7AFF); o = []
    for i, (x, y) in enumerate(((0, 0.22), (0.2, 0.05), (-0.2, 0.05), (0.1, -0.16), (-0.1, -0.16))): o.append(ball((x, y, 0.05 + i * 0.004), (0.2, 0.22, 0.075), cs[i], 2).tint(W, lambda p, n: smooth(0.6, 1.0, n[:, 1]) * 0.6))
    return Mesh.join(o).mask(gloss=1.0, glow=0.2)


@model
def p_reactor():
    b = lathe([(0.42, -0.08), (0.42, 0.1), (0.36, 0.16), (0.36, 0.52), (0.42, 0.58), (0.4, 0.68), (0.26, 0.7)], 14, 0x7E8AA0, cols=[0x5A6478, 0x8E9AB0, 0x3A3F50, 0x8E9AB0, 0xA8B4CA, 0x8E9AB0]).rot(90, 0, 0)
    c = ball((0, 0, 0.64), (0.27, 0.27, 0.14), 0xFFB43C, 2).mask(glow=1.0)
    w = Mesh.join([rbox((math.cos(a) * 0.365, math.sin(a) * 0.365, 0.34), (0.1, 0.1, 0.3), 0.02, 0xFF8A2A).mask(glow=0.9) for a in np.arange(6) * np.pi / 3])
    return (b + c + w).ao(0.8).mask(gloss=0.85)


@model
def p_star():
    """Star-shaped badge used by crowns, pickups and rare drops."""
    o = [(math.sin(i * math.pi / 5) * (0.5 if i % 2 == 0 else 0.23), math.cos(i * math.pi / 5) * (0.5 if i % 2 == 0 else 0.23)) for i in range(10)]
    return slab(o, 0.24, 0xFFE27A, 0.3, 0xFFB31F).mask(gloss=1.0, glow=0.35)
