"""People, animals, vehicles and the army. Radius 0.5 = the critter's gameplay radius; +z forward; feet/wheels near y = -0.5."""
from omxart import *
from pond_life import petal, fin

M = {}
SK = (0xF6C9A4, 0xC98B5E, 0x8A5A3C, 0xFFD9B8, 0xE3A878, 0x6B4530)


def model(f):
    M[f.__name__] = f
    return f


def swing(top, bottom, ph):
    return lambda p, n: np.clip((top - p[:, 1]) / (top - bottom), 0, 1.1) * ph


def person(sk, hair, style, top=None, legs=0x3A4A78, shoes=0x2A2230, extra=None, arms=True, dress=False, face=True):
    """Big-headed toy person running with arms in the air. Clothes are paint-tinted per spawn."""
    P = []
    body = blob([E((0, -0.06, 0), (0.165, 0.19, 0.13), top or 0xFFFFFF), E((0, -0.17, 0), (0.17 if not dress else 0.23, 0.12, 0.14 if not dress else 0.2), top or 0xFFFFFF)], 0.03, 11)
    if top is None: body = body.mask(paint=1.0)
    P.append(body)
    for s in (-1, 1):
        lg = tube([(s * 0.075, -0.2, 0), (s * 0.085, -0.36, 0.01), (s * 0.085, -0.45, 0.01)], [0.06, 0.052, 0.048], sk if dress else legs, 7) + ball((s * 0.085, -0.475, 0.035), (0.06, 0.04, 0.085), shoes, 1)
        P.append(lg.w(leg=swing(-0.2, -0.48, s)))
        if arms:
            am = tube([(s * 0.15, 0.03, 0), (s * 0.27, 0.13, 0.03), (s * 0.29, 0.30, 0.05)], [0.05, 0.043, 0.036], top or 0xFFFFFF, 6)
            if top is None: am = am.mask(paint=1.0)
            am = am + ball((s * 0.292, 0.335, 0.055), 0.052, sk, 1)
            P.append(am.w(flap=0.35))
    hd = ball((0, 0.3, 0.01), (0.2, 0.2, 0.195), sk, 2)
    P.append(hd)
    if face:
        P.append(eyes((0.072, 0.315, 0.165), 0.046, look_dir=(0.1, 0.4, 1), iris=0x1A1A24, pupil=0x101018, iris_a=60, pupil_a=58, sides=8, glint=False))
        P.append(ball((0, 0.225, 0.188), (0.036, 0.04, 0.02), 0x6B1424, 1))
    if hair is not None:
        h = blob([E((0, 0.35, -0.035), (0.215, 0.185, 0.2), hair)], 0.02, 11)
        keep = ~((h.P[:, 2] > 0.075 + (h.P[:, 1] - 0.36) * 0.35) & (h.P[:, 1] < 0.44)); h.T = h.T[keep[h.T].all(1)]; P.append(h)
        if style == 'tail': P.append(tube([(0, 0.42, -0.2), (0, 0.38, -0.31), (0, 0.2, -0.34)], [0.055, 0.07, 0.02], hair, 7).w(tail=0.6))
        if style == 'bun': P.append(ball((0, 0.5, -0.13), 0.085, hair, 1))
        if style == 'long': P.append(blob([E((0, 0.24, -0.13), (0.19, 0.2, 0.1), hair)], 0.02, 8).w(tail=0.2))
        if style == 'spiky': P += [cone((x * 0.1, 0.47, z), (x * 0.17, 0.62, z - 0.03), 0.06, 0, hair, 5, caps=False) for x, z in ((0, 0.05), (-1, 0), (1, 0), (0, -0.1))]
    if extra is not None: P.append(extra)
    return Mesh.join(P).ao(0.9).mask(gloss=0.35)


@model
def person_a(): return person(SK[0], 0x5A3520, 'short')
@model
def person_b(): return person(SK[1], 0x2A1810, 'tail', dress=True)
@model
def person_c():
    cap = lathe([(0.0, 0.215), (0.13, 0.17), (0.2, 0.06), (0.215, 0.0)], 12, 0xFFFFFF, hard=False).at(0, 0.34, -0.01).mask(paint=1.0) + ball((0, 0.355, 0.2), (0.13, 0.022, 0.1), 0xFFFFFF, 1).mask(paint=1.0)
    bag = rbox((0, -0.04, -0.17), (0.24, 0.27, 0.13), 0.05, 0xFF8A2A)
    return person(SK[4], None, '', legs=0x6A8A3A, shoes=0xFFFFFF, extra=cap + bag)
@model
def person_d():
    tie = slab([(-0.03, 0.06), (0.03, 0.06), (0.035, -0.08), (0, -0.13), (-0.035, -0.08)], 0.02, 0xE8384A).at(0, 0, 0.135)
    case = rbox((0.31, 0.27, 0.06), (0.05, 0.17, 0.22), 0.02, 0x7A4A24).w(flap=0.35)
    return person(SK[3], 0x20202A, 'short', top=0x2E3550, legs=0x262C44, extra=tie + case)
@model
def person_e(): return person(SK[2], 0xD8D8E2, 'bun', dress=True, shoes=0x7A2A4A)
@model
def person_f(): return person(SK[0], 0xF2B233, 'spiky', legs=0x2A2A34)


@model
def soldier():
    hel = lathe([(0.0, 0.225), (0.14, 0.185), (0.22, 0.08), (0.235, -0.01), (0.215, -0.03)], 12, 0x5E7A3A, hard=False).at(0, 0.33, -0.01)
    vis = rbox((0, 0.33, 0.185), (0.25, 0.075, 0.05), 0.025, 0x1C2A34).mask(gloss=1.0)
    vest = rbox((0, -0.05, 0), (0.36, 0.25, 0.31), 0.06, 0x465C2C)
    gun = rbox((0.13, 0.03, 0.27), (0.055, 0.075, 0.42), 0.015, 0x2A2E38) + rbox((0.13, 0.03, 0.52), (0.03, 0.03, 0.16), 0.01, 0x15171E) + rbox((0.13, -0.04, 0.22), (0.045, 0.1, 0.06), 0.01, 0x2A2E38)
    ar = tube([(0.16, 0.03, 0.02), (0.2, -0.04, 0.14), (0.14, 0.0, 0.28)], [0.052, 0.046, 0.042], 0x5E7A3A, 6) + tube([(-0.16, 0.03, 0.02), (-0.12, -0.04, 0.18), (0.1, 0.0, 0.38)], [0.052, 0.046, 0.042], 0x5E7A3A, 6)
    st = slab([(math.sin(i * math.pi / 5) * (0.07 if i % 2 == 0 else 0.03), math.cos(i * math.pi / 5) * (0.07 if i % 2 == 0 else 0.03)) for i in range(10)], 0.02, 0xFFD23C).rot(-70, 0, 0).at(0, 0.53, 0.07)
    return person(SK[4], None, '', top=0x5E7A3A, legs=0x4A5E30, arms=False, extra=hel + vis + vest + gun + ar + st, face=False)


# ---------------------------------------------------------------- animals

def quad(body, head, legs_xz, hip, foot, r, legc, hoof, extra, res=20, k=0.05, legp=(1, -1)):
    b = blob(body + head, k, res)
    L = []
    for i, (x, z) in enumerate(legs_xz):
        for s in (-1, 1):
            ph = legp[i % 2] * s
            L.append((tube([(s * x, hip, z), (s * x * 1.05, (hip + foot) / 2, z + 0.015), (s * x * 1.05, foot + r * 0.4, z)], [r * 1.25, r, r * 0.92], legc, 7) + ball((s * x * 1.05, foot + r * 0.4, z + r * 0.25), (r * 1.1, r * 0.55, r * 1.3), hoof, 1)).w(leg=swing(hip, foot, ph)))
    return b, Mesh.join(L)


@model
def dog():
    b, L = quad([E((0, -0.05, -0.08), (0.17, 0.165, 0.27), 0xE09A4A), E((0, -0.12, 0.02), (0.13, 0.11, 0.2), 0xFFF0D8)], [E((0, 0.17, 0.23), (0.19, 0.17, 0.17), 0xE09A4A), E((0, 0.11, 0.38), (0.1, 0.085, 0.12), 0xFFF0D8)], ((0.1, 0.1), (0.1, -0.24)), -0.12, -0.48, 0.05, 0xE09A4A, 0xFFF0D8, None)
    b = b.tint(0xA8622A, lambda p, n: smooth(0.02, 0.1, p[:, 1]) * (p[:, 2] < 0.05) * 0.8)
    ear = petal((0.13, 0.27, 0.2), (0.75, -0.5, -0.15), 0.2, 0.12, 0x8A4A1E, 0xA8622A, 0.35).mirror().w(tail=0.25)
    ns = ball((0, 0.15, 0.49), (0.045, 0.035, 0.03), 0x2A1A18, 1); tg = ball((0, 0.045, 0.45), (0.045, 0.02, 0.07), 0xFF6F93, 1)
    tl = tube([(0, 0.02, -0.32), (0, 0.18, -0.42), (0.02, 0.27, -0.4)], [0.05, 0.045, 0.02], 0xE09A4A, 6).w(tail=1.0)
    col = tube([(math.cos(a) * 0.15, 0.04, 0.15 + math.sin(a) * 0.13) for a in np.linspace(0, 2 * np.pi, 13)], 0.028, 0xE8384A, 5, caps=False)
    return (b + L + ear + ns + tg + tl + col + eyes((0.085, 0.235, 0.335), 0.05, look_dir=(0.1, 0.4, 1), iris=0x2A1810, sides=9)).ao().mask(gloss=0.35)


@model
def deer():
    b, L = quad([E((0, 0.0, -0.1), (0.145, 0.155, 0.27), 0xC98544), E((0, -0.07, -0.05), (0.11, 0.1, 0.2), 0xFFF2DC), Cap((0, 0.05, 0.08), (0, 0.3, 0.24), 0.105, 0.075, 0xC98544)], [E((0, 0.35, 0.29), (0.1, 0.095, 0.125), 0xC98544), E((0, 0.31, 0.4), (0.055, 0.05, 0.07), 0xF6DDB8)], ((0.09, 0.06), (0.09, -0.27)), -0.05, -0.5, 0.034, 0xB06F34, 0x3A2418, None, 22)
    b = spots(b, [(s * x, y, z) for s in (-1, 1) for x, y, z in ((0.1, 0.12, -0.05), (0.07, 0.15, -0.16), (0.11, 0.09, -0.2), (0.08, 0.13, -0.28), (0.04, 0.16, -0.04))], 0.026, 0xFFF6E4, 0.3)
    an = Mesh.join([tube([(0.05, 0.42, 0.26), (0.13, 0.55, 0.22), (0.19, 0.68, 0.24)], [0.024, 0.02, 0.01], 0xF0DEB4, 5), tube([(0.13, 0.55, 0.22), (0.23, 0.6, 0.27)], [0.018, 0.008], 0xF0DEB4, 5), tube([(0.1, 0.5, 0.23), (0.09, 0.6, 0.31)], [0.018, 0.008], 0xF0DEB4, 5)]).mirror()
    ear = petal((0.075, 0.4, 0.24), (1, 0.35, -0.2), 0.15, 0.08, 0xC98544, 0xFFD9C0, 0.3).mirror()
    ns = ball((0, 0.325, 0.465), 0.026, 0x2A1A18, 1); tl = ball((0, 0.09, -0.37), (0.05, 0.07, 0.05), 0xFFFFFF, 1).w(tail=1.0)
    return (b + L + an + ear + ns + tl + eyes((0.07, 0.385, 0.35), 0.035, look_dir=(0.5, 0.35, 0.8), iris=0x20120A, sides=9)).ao().mask(gloss=0.35)


@model
def cow():
    b, L = quad([E((0, 0.0, -0.08), (0.225, 0.205, 0.33), 0xFFFFFF)], [E((0, 0.12, 0.33), (0.145, 0.135, 0.14), 0xFFFFFF), E((0, 0.05, 0.43), (0.12, 0.085, 0.085), 0xFFB9C2)], ((0.13, 0.12), (0.13, -0.28)), -0.1, -0.48, 0.055, 0xFFFFFF, 0x3A2E34, None, 22)
    b = spots(b, [(0.14, 0.15, -0.02), (-0.18, 0.1, -0.2), (0.05, 0.2, -0.3), (-0.12, 0.17, 0.08), (0.21, 0.0, -0.25), (0.09, 0.2, 0.3)], [0.12, 0.13, 0.1, 0.08, 0.09, 0.075], 0x2A2630, 0.12)
    hn = cone((0.09, 0.23, 0.29), (0.17, 0.33, 0.29), 0.032, 0, 0xF3E3BE, 6, caps=False).mirror(); ear = petal((0.12, 0.18, 0.28), (1, 0.05, -0.2), 0.14, 0.085, 0xFFFFFF, 0xFFB9C2, 0.3).mirror()
    nst = ball((0.045, 0.07, 0.505), 0.018, 0xB0566A, 1).mirror(); ud = ball((0, -0.17, -0.22), (0.09, 0.06, 0.09), 0xFFB9C2, 1)
    bl = ball((0, -0.07, 0.3), 0.045, 0xFFC93C, 1).mask(gloss=0.95); tl = tube([(0, 0.08, -0.39), (0.02, -0.08, -0.45), (0.0, -0.18, -0.45)], [0.022, 0.018, 0.035], 0xFFFFFF, 5).w(tail=1.0)
    return (b + L + hn + ear + nst + ud + bl + tl + eyes((0.085, 0.165, 0.425), 0.042, look_dir=(0.3, 0.45, 1), iris=0x1A1418, sides=9)).ao().mask(gloss=0.4)


@model
def pig():
    b, L = quad([E((0, -0.08, -0.05), (0.235, 0.21, 0.31), 0xFF9DB4)], [E((0, 0.04, 0.26), (0.18, 0.165, 0.16), 0xFFA9BE)], ((0.13, 0.12), (0.13, -0.22)), -0.18, -0.48, 0.058, 0xFF9DB4, 0xB85A74, None)
    sn = lathe([(0, 0.07), (0.07, 0.07), (0.082, 0.04), (0.08, -0.06)], 12, 0xFF7F9E).rot(90, 0, 0).at(0, 0.02, 0.42) + ball((0.028, 0.02, 0.487), (0.016, 0.026, 0.01), 0xA83A5A, 1).mirror()
    ear = petal((0.1, 0.17, 0.24), (0.55, 0.65, 0.35), 0.15, 0.12, 0xFF9DB4, 0xFF7F9E, 0.3).mirror()
    tl = tube([(0.05 * math.cos(a * 6), 0.0 + 0.045 * math.sin(a * 6), -0.34 - a * 0.1) for a in np.linspace(0, 1.5, 12)], 0.02, 0xFF7F9E, 5).w(tail=0.8)
    return (b + L + sn + ear + tl + eyes((0.085, 0.115, 0.375), 0.042, look_dir=(0.15, 0.4, 1), iris=0x2A1018, sides=9)).ao().mask(gloss=0.6)


@model
def sheep():
    wool = [E((0, 0.0, -0.06), (0.21, 0.18, 0.28), 0xFFFFFF)] + [E(np.array([0, 0.0, -0.06]) + d * np.array([0.21, 0.18, 0.28]), 0.085, 0xFFFFFF) for d in fib(34) if d[1] > -0.65]
    b = blob(wool, 0.02, 24); hd = blob([E((0, 0.09, 0.3), (0.105, 0.12, 0.13), 0x4A4252)], 0.02, 10); top = ball((0, 0.21, 0.24), (0.11, 0.08, 0.09), 0xFFFFFF, 2)
    _, L = quad([E((0, 0, 0), 0.05)], [], ((0.11, 0.1), (0.11, -0.22)), -0.12, -0.48, 0.04, 0x4A4252, 0x2A2430, None, 6)
    ear = petal((0.09, 0.13, 0.26), (1, -0.1, -0.1), 0.13, 0.07, 0x4A4252, 0x6A6072, 0.35).mirror()
    return (b + hd + top + L + ear + eyes((0.06, 0.135, 0.395), 0.038, look_dir=(0.2, 0.4, 1), iris=0x141018, sides=9)).ao().mask(gloss=0.15)


@model
def chicken():
    b = blob([E((0, -0.08, -0.02), (0.23, 0.22, 0.27), 0xFFFFFF), Cap((0, 0.0, 0.1), (0, 0.24, 0.17), 0.15, 0.12, 0xFFFFFF), Cap((0, 0.0, -0.2), (0, 0.2, -0.38), 0.13, 0.05, 0xFFF0DC)], 0.05, 18)
    wg = petal((0.2, -0.02, 0.06), (0.3, -0.25, -1), 0.32, 0.2, 0xF3E3D0, 0xFFFFFF, 0.3).mirror().w(flap=0.6); bk = cone((0, 0.23, 0.26), (0, 0.2, 0.42), 0.055, 0.005, 0xFFA21F, 6, caps=False)
    cm = Mesh.join([ball((0, 0.38 - abs(i) * 0.015, 0.16 - i * 0.055), (0.03, 0.05, 0.04), 0xE8283A, 1) for i in (-1, 0, 1)]) + ball((0, 0.13, 0.29), (0.025, 0.045, 0.02), 0xE8283A, 1)
    L = Mesh.join([(tube([(s * 0.08, -0.25, 0), (s * 0.08, -0.45, 0.0)], 0.022, 0xFFA21F, 5) + ball((s * 0.08, -0.475, 0.04), (0.05, 0.018, 0.075), 0xFFA21F, 1)).w(leg=swing(-0.25, -0.48, s)) for s in (-1, 1)])
    return (b + wg + bk + cm + L + eyes((0.075, 0.27, 0.235), 0.038, look_dir=(0.5, 0.35, 0.9), iris=0x1A1010, sides=9)).ao().mask(gloss=0.3)


@model
def elephant():
    c = 0x9AA6C0
    b, L = quad([E((0, 0.03, -0.08), (0.27, 0.27, 0.33), c)], [E((0, 0.18, 0.26), (0.18, 0.19, 0.17), c), Cap((0, 0.1, 0.4), (0, -0.16, 0.5), 0.075, 0.05, c), Cap((0, -0.16, 0.5), (0, -0.27, 0.6), 0.05, 0.04, c)], ((0.16, 0.12), (0.16, -0.24)), -0.1, -0.48, 0.09, 0x8A96B2, 0xE6E0F0, None, 24)
    ear = petal((0.14, 0.24, 0.2), (1, 0.05, -0.35), 0.34, 0.33, 0x8A96B2, 0xFFC0CC, 0.16).mirror().w(flap=0.7); tk = cone((0.09, 0.02, 0.4), (0.12, -0.02, 0.62), 0.035, 0.006, 0xFFF6E0, 6, caps=False, bend=(0, 0.07, 0), segs=3).mirror()
    tl = tube([(0, 0.05, -0.4), (0, -0.12, -0.46)], [0.025, 0.03], c, 5).w(tail=1.0)
    return (b + L + ear + tk + tl + eyes((0.105, 0.26, 0.38), 0.038, look_dir=(0.4, 0.4, 0.9), iris=0x1A1420, sides=9)).ao().mask(gloss=0.35)


@model
def giraffe():
    c = 0xFFC75A
    b, L = quad([E((0, -0.02, -0.12), (0.155, 0.15, 0.24), c), Cap((0, 0.05, 0.02), (0, 0.5, 0.2), 0.105, 0.06, c)], [E((0, 0.56, 0.27), (0.08, 0.075, 0.12), c), E((0, 0.53, 0.37), (0.055, 0.045, 0.055), 0xFFE9BE)], ((0.09, 0.03), (0.09, -0.26)), -0.08, -0.5, 0.036, c, 0x7A4A24, None, 28)
    rs = np.random.RandomState(5); idx = np.nonzero(b.P[:, 1] > -0.1)[0]; b = spots(b, b.P[rs.choice(idx, 46)], 0.034, 0xB8692A, 0.15)
    os = (tube([(0.035, 0.62, 0.24), (0.045, 0.7, 0.23)], [0.014, 0.014], c, 5) + ball((0.045, 0.71, 0.23), 0.025, 0x7A4A24, 1)).mirror(); ear = petal((0.06, 0.6, 0.22), (1, 0.2, -0.1), 0.1, 0.05, c, 0xFFE9BE, 0.3).mirror()
    return (b + L + os + ear + eyes((0.06, 0.59, 0.33), 0.03, look_dir=(0.5, 0.35, 0.8), iris=0x1A1010, sides=9)).ao().mask(gloss=0.35)


@model
def whale():
    c = 0x3A86E0
    b = blob([E((0, 0.0, 0.1), (0.27, 0.23, 0.4), c), Cap((0, 0.02, -0.2), (0, 0.1, -0.6), 0.17, 0.045, c), E((0, -0.1, 0.14), (0.24, 0.15, 0.36), 0xF0F8FF)], 0.05, 24)
    b = b.tint(0x235CB0, lambda p, n: smooth(0.06, 0.2, p[:, 1]) * 0.7).tint(0xBFD8F2, lambda p, n: (np.sin(p[:, 0] * 75) > 0.4) * (p[:, 1] < -0.1) * 0.8)
    fl = petal((0.0, 0.11, -0.56), (0.85, 0.1, -0.7), 0.3, 0.16, c, 0x7AC0FF, 0.2).mirror(); sf = petal((0.22, -0.08, 0.16), (1, -0.1, -0.5), 0.3, 0.14, c, 0x7AC0FF, 0.2).mirror().w(flap=0.8)
    sp = tube([(0, 0.2, 0.1), (0, 0.38, 0.1)], [0.025, 0.02], 0xEAFBFF, 6) + ball((0.06, 0.42, 0.1), 0.05, 0xEAFBFF, 1).mirror() + ball((0, 0.45, 0.1), 0.05, 0xEAFBFF, 1)
    return ((b + fl).w(tail=lambda p, n: np.clip((-0.1 - p[:, 2]) * 2, 0, 1)) + sf + sp + eyes((0.215, 0.02, 0.32), 0.04, look_dir=(1, 0.4, 0.5), iris=0x0E1A3A, sides=9)).ao().mask(gloss=0.85)


# ---------------------------------------------------------------- vehicles

def wheels(xs, zs, y, r, w, hub=0xD8DEE8):
    P = []
    for z in zs:
        for s in (-1, 1):
            P.append(lathe([(0, -w / 2), (r * 0.8, -w / 2), (r, -w * 0.28), (r, w * 0.28), (r * 0.8, w / 2), (0, w / 2)], 14, 0x24262E, axis='x').at(s * xs, y, z)); P.append(lathe([(0, 0.02), (r * 0.5, 0.015), (r * 0.58, 0)], 10, hub, axis='x').scale(-s, 1, 1).at(s * (xs + w / 2), y, z).mask(gloss=0.95))
    return Mesh.join(P)


def lamps(x, y, zf, zb, r=0.07):
    f = ball((x, y, zf), (r, r * 0.85, r * 0.5), 0xFFF6CF, 1).mask(glow=0.9).mirror(); b = ball((x, y, zb), (r, r * 0.7, r * 0.45), 0xFF3040, 1).mask(glow=0.75).mirror()
    return f + b


GL = 0x2E4A72


def glass(c, s, r, taper):
    m = rbox(c, s, r, GL, taper=taper); hi, lo = c[1] + s[1] / 2, c[1] - s[1] / 2
    return m.tint(0x9FD6FF, lambda p, n: smooth(lo, hi, p[:, 1]) * 0.45).mask(gloss=1.0)


@model
def car_sedan():
    b = rbox((0, -0.13, 0), (0.78, 0.27, 1.7), 0.11, 0xFFFFFF, 2).mask(paint=1.0); hood = rbox((0, -0.02, 0.56), (0.7, 0.13, 0.5), 0.06, 0xFFFFFF).mask(paint=1.0); tr = rbox((0, -0.02, -0.64), (0.7, 0.14, 0.36), 0.06, 0xFFFFFF).mask(paint=1.0)
    cab = glass((0, 0.12, -0.08), (0.68, 0.27, 0.9), 0.08, (0.8, 0.66)); rf = rbox((0, 0.255, -0.08), (0.57, 0.06, 0.6), 0.03, 0xFFFFFF).mask(paint=1.0)
    bp = rbox((0, -0.22, 0.83), (0.74, 0.1, 0.1), 0.04, 0xC9D0DC) + rbox((0, -0.22, -0.83), (0.74, 0.1, 0.1), 0.04, 0xC9D0DC); gr = rbox((0, -0.12, 0.855), (0.36, 0.08, 0.03), 0.01, 0x24262E); mi = rbox((0.42, 0.05, 0.28), (0.1, 0.07, 0.06), 0.02, 0xFFFFFF).mask(paint=1.0).mirror()
    return (b + hood + tr + cab + rf + bp + gr + mi + wheels(0.35, (0.53, -0.53), -0.3, 0.165, 0.14) + lamps(0.28, -0.1, 0.85, -0.85)).ao(ground=-0.47).mask(gloss=0.92)


@model
def car_mini():
    b = blob([Bx((0, -0.12, 0), (0.78, 0.3, 1.3), 0.14, 0xFFFFFF), Bx((0, 0.05, 0.42), (0.62, 0.16, 0.42), 0.08, 0xFFFFFF)], 0.05, 18).mask(paint=1.0); cab = glass((0, 0.14, -0.1), (0.68, 0.32, 0.88), 0.1, (0.8, 0.72)); rf = rbox((0, 0.305, -0.1), (0.57, 0.06, 0.66), 0.03, 0xFFFFFF, top=0xFFF6E0)
    st = rbox((0, -0.0, 0.42), (0.2, 0.26, 0.44), 0.03, 0xFFF6E0)
    return (b + cab + rf + st + wheels(0.35, (0.42, -0.42), -0.3, 0.17, 0.15) + lamps(0.25, -0.06, 0.64, -0.65, 0.085) + rbox((0, -0.23, 0.65), (0.7, 0.09, 0.08), 0.03, 0xC9D0DC)).ao(ground=-0.47).mask(gloss=0.92)


@model
def car_pickup():
    b = rbox((0, -0.13, 0), (0.8, 0.27, 1.76), 0.08, 0xFFFFFF).mask(paint=1.0); hood = rbox((0, 0.01, 0.62), (0.72, 0.14, 0.44), 0.06, 0xFFFFFF).mask(paint=1.0); cab = glass((0, 0.14, 0.17), (0.7, 0.32, 0.56), 0.07, (0.84, 0.72)); rf = rbox((0, 0.31, 0.17), (0.6, 0.06, 0.42), 0.03, 0xFFFFFF).mask(paint=1.0)
    bed = rbox((0, 0.03, -0.5), (0.62, 0.03, 0.66), 0.01, 0x3A3E4A) + Mesh.join([rbox((s * 0.36, 0.08, -0.5), (0.08, 0.18, 0.74), 0.03, 0xFFFFFF).mask(paint=1.0) for s in (-1, 1)]) + rbox((0, 0.08, -0.85), (0.78, 0.18, 0.07), 0.03, 0xFFFFFF).mask(paint=1.0)
    cr = rbox((0.1, 0.13, -0.62), (0.26, 0.2, 0.26), 0.02, 0xC98544) + rbox((-0.15, 0.1, -0.4), (0.2, 0.15, 0.22), 0.02, 0xE0A860)
    return (b + hood + cab + rf + bed + cr + wheels(0.36, (0.56, -0.55), -0.29, 0.18, 0.16) + lamps(0.29, -0.08, 0.88, -0.89) + rbox((0, -0.21, 0.87), (0.78, 0.11, 0.1), 0.04, 0xC9D0DC)).ao(ground=-0.47).mask(gloss=0.9)


@model
def car_van():
    b = rbox((0, 0.06, -0.08), (0.8, 0.66, 1.5), 0.12, 0xFFFFFF, 2).mask(paint=1.0); fr = rbox((0, -0.1, 0.7), (0.76, 0.32, 0.34), 0.1, 0xFFFFFF).mask(paint=1.0); ws = glass((0, 0.2, 0.6), (0.7, 0.26, 0.26), 0.05, (0.9, 0.5)); sw = glass((0, 0.19, 0.3), (0.82, 0.2, 0.32), 0.03, (1, 1))
    st = rbox((0, 0.0, -0.28), (0.815, 0.12, 0.92), 0.01, 0xFFD23C); rk = Mesh.join([rbox((x, 0.41, -0.2), (0.05, 0.05, 1.0), 0.02, 0xC9D0DC) for x in (-0.26, 0.26)] + [rbox((0, 0.42, z), (0.6, 0.04, 0.05), 0.015, 0xC9D0DC) for z in (-0.6, -0.2, 0.2)])
    return (b + fr + ws + sw + st + rk + wheels(0.36, (0.52, -0.52), -0.3, 0.17, 0.15) + lamps(0.28, -0.1, 0.87, -0.84) + rbox((0, -0.22, 0.86), (0.76, 0.1, 0.08), 0.03, 0xC9D0DC)).ao(ground=-0.47).mask(gloss=0.88)


@model
def car_taxi():
    m = M['car_sedan'](); pt = m.A[:, 0] > 0.5; m.C[pt, :3] = rgb(0xFFC81F); m.A[pt, 0] = 0
    ck = Mesh.join([rbox((s * 0.395, -0.07, z), (0.02, 0.055, 0.075), 0, 0x1C1C24 if (i % 2) else 0xFFFFFF) for i, z in enumerate(np.arange(-0.6, 0.62, 0.085)) for s in (-1, 1)]); sg = rbox((0, 0.33, -0.08), (0.3, 0.1, 0.12), 0.03, 0xFFF6CF).mask(glow=0.7)
    return m + ck + sg


@model
def police():
    m = M['car_sedan'](); pt = m.A[:, 0] > 0.5; doors = (np.abs(m.P[:, 2]) < 0.42) & (np.abs(m.P[:, 0]) > 0.3)
    m.C[pt, :3] = rgb(0x20283E); m.C[pt & doors, :3] = rgb(0xF6F8FF); m.C[pt & (m.P[:, 1] > 0.2), :3] = rgb(0xF6F8FF); m.A[pt, 0] = 0
    return m + rbox((0, 0.3, -0.08), (0.5, 0.05, 0.14), 0.02, 0x30343E) + rbox((0, -0.2, 0.93), (0.5, 0.2, 0.05), 0.02, 0x30343E)


@model
def siren_r(): return rbox((0, 0, 0), (0.22, 0.12, 0.14), 0.04, 0xFF2A3C).mask(glow=1.0, gloss=1.0)
@model
def siren_b(): return rbox((0, 0, 0), (0.22, 0.12, 0.14), 0.04, 0x2A7AFF).mask(glow=1.0, gloss=1.0)


@model
def hovercar():
    b = blob([E((0, -0.02, 0.05), (0.38, 0.17, 0.86), 0xFFFFFF), E((0, 0.0, -0.45), (0.42, 0.16, 0.4), 0xFFFFFF)], 0.06, 20).mask(paint=1.0); cn = ball((0, 0.12, 0.12), (0.25, 0.17, 0.42), GL, 2).tint(0xA9E8FF, lambda p, n: smooth(0.1, 0.3, p[:, 1]) * 0.6).mask(gloss=1.0)
    und = rbox((0, -0.2, 0), (0.5, 0.05, 1.2), 0.02, 0x7AF6FF).mask(glow=1.0); fn = fin([(-0.5, 0.05), (-0.85, 0.36), (-0.95, 0.34), (-0.82, 0.02)], 0.05, 0x3A4260).at(0.32, 0, 0).mirror(); en = lathe([(0.0, 0.0), (0.09, 0.0), (0.11, 0.1), (0.09, 0.2)], 10, 0x4A5270).rot(90, 0, 0).at(0.22, 0.0, -0.98).mirror() + disc((0.22, 0.0, -0.985), 0.075, 0xFF7AE0, 10, (0, 0, -1)).mirror().mask(glow=1.0)
    return (b + cn + und + fn + en + lamps(0.24, 0.0, 0.76, -0.8, 0.06)).ao(0.8).mask(gloss=1.0)


@model
def robot():
    b = rbox((0, -0.08, 0), (0.34, 0.36, 0.26), 0.08, 0xFFFFFF).mask(paint=1.0); hd = rbox((0, 0.27, 0.0), (0.38, 0.3, 0.32), 0.1, 0xE6EEF8); fc = rbox((0, 0.27, 0.155), (0.3, 0.19, 0.04), 0.02, 0x18203A); ey = rbox((0.07, 0.28, 0.178), (0.055, 0.09, 0.02), 0.01, 0x6AF6FF).mask(glow=1.0).mirror()
    an = tube([(0, 0.42, 0), (0, 0.53, 0)], 0.018, 0x7A88A6, 5) + ball((0, 0.55, 0), 0.045, 0xFF5AD0, 1).mask(glow=1.0); ch = disc((0, -0.04, 0.135), 0.06, 0xFFD23C, 10, (0, 0, 1)).mask(glow=0.9)
    L = Mesh.join([(tube([(s * 0.09, -0.25, 0), (s * 0.09, -0.43, 0)], 0.045, 0x7A88A6, 7) + rbox((s * 0.09, -0.465, 0.03), (0.13, 0.07, 0.19), 0.03, 0x4A5270)).w(leg=swing(-0.25, -0.48, s)) for s in (-1, 1)]); A = Mesh.join([(tube([(s * 0.18, 0.03, 0), (s * 0.29, 0.1, 0.05), (s * 0.3, 0.26, 0.08)], [0.045, 0.04, 0.035], 0x7A88A6, 6) + ball((s * 0.3, 0.3, 0.09), 0.055, 0xFF5AD0, 1)).w(flap=0.35) for s in (-1, 1)])
    return (b + hd + fc + ey + an + ch + L + A).ao().mask(gloss=0.95)


@model
def balloon():
    env = lathe([(0.0, 0.62), (0.16, 0.6), (0.31, 0.5), (0.39, 0.33), (0.38, 0.16), (0.28, -0.02), (0.15, -0.14), (0.12, -0.17)], 24, 0xFFFFFF, hard=False); a = np.arctan2(env.P[:, 2], env.P[:, 0]); st = (np.floor((a + np.pi) / (2 * np.pi) * 12 + 0.5) % 2 == 0)
    env.C[:, :3] = np.where(st[:, None], rgb(0xFFFFFF), rgb(0xFFF1D6)); env.A[:, 0] = st * 1.0; bs = rbox((0, -0.4, 0), (0.2, 0.15, 0.2), 0.04, 0xB8743A, top=0x5A3418)
    rp = Mesh.join([tube([(sx * 0.085, -0.34, sz * 0.085), (sx * 0.1, -0.16, sz * 0.1)], 0.009, 0x7A5230, 4) for sx in (-1, 1) for sz in (-1, 1)]); fl = cone((0, -0.28, 0), (0, -0.12, 0), 0.05, 0, 0xFFB43C, 6, 0xFFF3B0).mask(glow=1.0)
    return (env + bs + rp + fl).ao(0.8).mask(gloss=0.6)


@model
def airliner():
    b = blob([Cap((0, 0, 0.62), (0, 0, -0.45), 0.13, 0.12, 0xFFFFFF), Cap((0, 0.0, -0.45), (0, 0.06, -0.85), 0.12, 0.035, 0xFFFFFF)], 0.04, 26).tint(0xD4DCEA, lambda p, n: 1 - smooth(-0.11, -0.03, p[:, 1])); pr = (np.abs(b.P[:, 1] + 0.005) < 0.03); b.C[pr, :3] = rgb(0xFFFFFF); b.A[pr, 0] = 1.0
    wg = slab([(0.08, 0.2), (0.86, -0.28), (0.86, -0.4), (0.08, -0.14)], 0.045, 0xE6ECF6, 0.15, plane='xz').at(0, -0.04, 0).mirror(); tw = slab([(0.03, -0.62), (0.32, -0.84), (0.32, -0.92), (0.03, -0.8)], 0.03, 0xE6ECF6, 0.15, plane='xz').at(0, 0.05, 0).mirror()
    tf = fin([(-0.58, 0.08), (-0.82, 0.36), (-0.94, 0.36), (-0.84, 0.06)], 0.04, 0xFFFFFF).mask(paint=1.0); en = (lathe([(0.03, 0.16), (0.07, 0.14), (0.075, 0.0), (0.05, -0.12)], 10, 0xFFFFFF).rot(90, 0, 0).mask(paint=1.0)).at(0.36, -0.1, 0.0).mirror()
    ck = ball((0, 0.06, 0.62), (0.09, 0.05, 0.09), 0x20304E, 1); wn = Mesh.join([ball((0.122, 0.035, z), (0.012, 0.018, 0.02), 0x20304E, 0) for z in np.arange(-0.35, 0.5, 0.09)]).mirror()
    return (b + wg + tw + tf + en + ck + wn).ao(0.8).mask(gloss=0.95)


@model
def truck():
    cab = rbox((0, 0.03, 0.62), (0.6, 0.5, 0.42), 0.09, 0xFFFFFF).mask(paint=1.0); ws = glass((0, 0.13, 0.74), (0.54, 0.2, 0.22), 0.04, (0.95, 0.8)); box_ = rbox((0, 0.12, -0.18), (0.68, 0.7, 1.1), 0.05, 0xF4F6FA, top=0xFFFFFF); st = rbox((0, 0.12, -0.18), (0.69, 0.14, 1.11), 0.01, 0xFFFFFF).mask(paint=1.0)
    return (cab + ws + box_ + st + rbox((0, -0.25, 0), (0.5, 0.08, 1.6), 0.02, 0x30343E) + wheels(0.29, (0.6, -0.25, -0.56), -0.32, 0.15, 0.13) + lamps(0.22, -0.12, 0.83, -0.74, 0.055)).ao(ground=-0.47).mask(gloss=0.85)


# ---------------------------------------------------------------- the army

OL, OLD, OLL = 0x7F9A4A, 0x566B30, 0xA3BC66


@model
def tank_hull():
    b = rbox((0, -0.13, 0), (0.7, 0.24, 1.02), 0.07, OL, top=OLL, taper=(0.86, 0.9)); tr = []
    for s in (-1, 1):
        tr.append(rbox((s * 0.4, -0.26, 0), (0.21, 0.3, 1.12), 0.12, 0x2E3038)); tr.append(rbox((s * 0.4, -0.1, 0), (0.24, 0.05, 1.06), 0.02, OLD))
        tr += [lathe([(0, 0.02), (0.07, 0.015), (0.09, 0)], 10, 0x8A92A0, axis='x').scale(-s, 1, 1).at(s * 0.51, -0.29, z) for z in (-0.38, -0.13, 0.13, 0.38)]; tr += [rbox((s * 0.4, -0.115, z), (0.215, 0.03, 0.05), 0, 0x44464F) for z in np.arange(-0.5, 0.52, 0.1)]
    st = slab([(math.sin(i * math.pi / 5) * (0.1 if i % 2 == 0 else 0.042), math.cos(i * math.pi / 5) * (0.1 if i % 2 == 0 else 0.042)) for i in range(10)], 0.02, 0xFFFFFF).rot(-90, 0, 0).at(0, 0.0, -0.36)
    return (b + Mesh.join(tr) + st + lamps(0.24, -0.1, 0.5, -0.5, 0.045) + rbox((0, -0.02, -0.46), (0.4, 0.09, 0.09), 0.03, OLD)).ao(ground=-0.47).mask(gloss=0.5)


@model
def tank_turret():
    t = blob([Bx((0, 0.02, -0.03), (0.5, 0.2, 0.54), 0.09, OL), E((0, 0.1, -0.03), (0.2, 0.09, 0.22), OLL)], 0.04, 18); br = tube([(0, 0.02, 0.2), (0, 0.02, 0.82)], [0.06, 0.05], OLD, 9) + rbox((0, 0.02, 0.84), (0.15, 0.14, 0.13), 0.04, 0x30343E); ht = lathe([(0, 0.06), (0.09, 0.055), (0.11, 0)], 12, OLD).at(-0.09, 0.17, -0.08); ant = tube([(0.17, 0.12, -0.2), (0.19, 0.44, -0.24)], [0.012, 0.007], 0x24262E, 4).w(tail=0.4)
    br2 = tube([(0.06, 0.14, 0.22), (0.19, 0.17, 0.18)], [0.028, 0.02], 0x2E3A1A, 5).mirror(); ey = eyes((0.12, 0.075, 0.235), 0.055, look_dir=(0.0, 0.35, 1), iris=0xFF3A2A, pupil=0x2A0404, white=0xFFF3C0, sides=9)
    return (t + br + ht + ant + br2 + ey).ao(0.8).mask(gloss=0.55)


@model
def heli():
    b = blob([E((0, 0, 0.12), (0.26, 0.24, 0.4), OL), Cap((0, 0.06, -0.2), (0, 0.1, -0.98), 0.11, 0.045, OL)], 0.06, 22).tint(OLL, lambda p, n: smooth(0.05, 0.2, p[:, 1]) * 0.7); cn = ball((0, 0.04, 0.32), (0.2, 0.17, 0.23), GL, 2).tint(0xA9E8FF, lambda p, n: smooth(0.05, 0.2, p[:, 1]) * 0.6).mask(gloss=1.0)
    tf = fin([(-0.86, 0.1), (-1.0, 0.38), (-1.12, 0.38), (-1.04, 0.06)], 0.05, OLD) + rbox((0, 0.12, -0.9), (0.42, 0.03, 0.12), 0.01, OLD); wg = rbox((0, -0.05, 0.02), (0.84, 0.05, 0.2), 0.02, OLD); pod = lathe([(0, 0.2), (0.06, 0.14), (0.07, -0.14), (0.05, -0.16)], 10, 0x30343E).rot(90, 0, 0).at(0.38, -0.1, 0.04).mirror()
    sk = Mesh.join([tube([(s * 0.2, -0.36, -0.28), (s * 0.2, -0.36, 0.36), (s * 0.2, -0.3, 0.46)], 0.022, 0x30343E, 5) for s in (-1, 1)] + [tube([(s * 0.12, -0.18, z), (s * 0.2, -0.36, z)], 0.018, 0x30343E, 5) for s in (-1, 1) for z in (-0.12, 0.22)]); ms = tube([(0, 0.2, 0.02), (0, 0.36, 0.02)], 0.04, 0x30343E, 7); gl = ball((0, -0.25, 0.25), 0.05, 0xFF3040, 1).mask(glow=1.0)
    th = slab([(-0.16, -0.02), (0.16, -0.02), (0.1, -0.09), (0.05, -0.03), (0, -0.1), (-0.05, -0.03), (-0.1, -0.09)], 0.02, 0xFFFFFF).at(0, -0.09, 0.5)
    return (b + cn + tf + wg + pod + sk + ms + gl + th).ao(0.8).mask(gloss=0.65)


@model
def heli_rotor():
    return (Mesh.join([slab([(0.05, -0.055), (1.25, -0.065), (1.28, 0.0), (1.25, 0.065), (0.05, 0.055)], 0.02, 0x3A3E4A, plane='xz').tint(0xFFC81F, lambda p, n: (np.hypot(p[:, 0], p[:, 2]) > 1.12) * 1.0).rot(0, a, 0) for a in (0, 90, 180, 270)]) + ball((0, 0, 0), (0.09, 0.05, 0.09), 0x24262E, 1)).mask(gloss=0.4)


@model
def drone():
    b = blob([E((0, 0, 0), (0.24, 0.12, 0.26), 0x3A3F55)] + [Cap((sx * 0.1, 0.02, sz * 0.1), (sx * 0.34, 0.04, sz * 0.34), 0.05, 0.04, 0x5A617C) for sx in (-1, 1) for sz in (-1, 1)], 0.03, 20); ey = lathe([(0, 0.07), (0.07, 0.06), (0.1, 0.0)], 12, 0xFF3040).rot(75, 0, 0).at(0, 0.02, 0.23).mask(glow=1.0); rg = Mesh.join([tube([(sx * 0.35 + math.cos(a) * 0.155, 0.08, sz * 0.35 + math.sin(a) * 0.155) for a in np.linspace(0, 2 * np.pi, 13)], 0.022, 0xFFC81F, 5, caps=False) for sx in (-1, 1) for sz in (-1, 1)])
    dk = Mesh.join([disc((sx * 0.35, 0.085, sz * 0.35), 0.13, 0xAEB8D4, 12) for sx in (-1, 1) for sz in (-1, 1)]); gn = tube([(0.1, -0.08, 0.1), (0.1, -0.08, 0.34)], 0.025, 0x24262E, 6).mirror()
    return (b + ey + rg + dk + gn).ao(0.8).mask(gloss=0.8)


@model
def jet():
    """Interceptor for the planet stage."""
    b = blob([Cap((0, 0, 0.75), (0, 0.0, 0.1), 0.035, 0.13, 0xB8C4D8), Cap((0, 0, 0.1), (0, 0, -0.7), 0.14, 0.11, 0xB8C4D8)], 0.05, 26); cn = ball((0, 0.1, 0.25), (0.08, 0.075, 0.2), 0xFFB43C, 2).mask(gloss=1.0); wg = slab([(0.08, 0.18), (0.78, -0.42), (0.78, -0.56), (0.08, -0.46)], 0.04, 0x8A98B2, 0.15, plane='xz').tint(0xFF3A4A, lambda p, n: (np.abs(p[:, 0]) > 0.62) * 1.0).mirror()
    tf = fin([(-0.36, 0.08), (-0.66, 0.4), (-0.8, 0.4), (-0.72, 0.05)], 0.035, 0x8A98B2).rot(0, 0, -16).at(0.09, 0, 0).mirror(); en = disc((0, 0, -0.82), 0.09, 0xFFB43C, 12, (0, 0, -1)).mask(glow=1.0) + lathe([(0.12, 0), (0.1, -0.14)], 12, 0x4A5270).rot(90, 0, 0).at(0, 0, -0.68); ms = tube([(0.44, -0.05, 0.02), (0.44, -0.05, -0.36)], [0.02, 0.035], 0xFFFFFF, 6).mirror()
    return (b + cn + wg + tf + en + ms).ao(0.8).mask(gloss=0.85)


@model
def rocket():
    b = lathe([(0, 0.6), (0.1, 0.42), (0.15, 0.2), (0.15, -0.4), (0.11, -0.48), (0, -0.48)], 12, 0xF4F6FA, cols=[0xFF3A4A, 0xFF3A4A, 0xF4F6FA, 0x5A617C, 0x5A617C], hard=False).rot(90, 0, 0); f = Mesh.join([fin([(-0.2, 0.12), (-0.5, 0.33), (-0.56, 0.3), (-0.46, 0.08)], 0.03, 0xFF3A4A).rot(0, 0, a) for a in (0, 90, 180, 270)]); fl = cone((0, 0, -0.46), (0, 0, -0.95), 0.1, 0, 0xFFC23C, 8, 0xFFF6C0).mask(glow=1.0)
    return (b + f + fl).mask(gloss=0.8)


@model
def warden():
    """Star-warden saucer (space stage)."""
    b = lathe([(0, -0.12), (0.2, -0.11), (0.46, -0.02), (0.5, 0.03), (0.44, 0.08), (0.24, 0.12)], 22, 0x8E7AE8, cols=[0x4A3A9A, 0x5E4CB8, 0xC9B8FF, 0x8E7AE8, 0x7A66D8], hard=False); cn = ball((0, 0.12, 0), (0.22, 0.17, 0.22), 0x9CF4FF, 2).mask(gloss=1.0, glow=0.35); lt = Mesh.join([ball((math.cos(a) * 0.42, 0.055, math.sin(a) * 0.42), 0.038, 0xFFF27A, 1) for a in np.arange(10) * np.pi / 5]).mask(glow=1.0)
    al = ball((0, 0.13, 0.02), (0.1, 0.1, 0.1), 0x7CFF5A, 1); g = tube([(0, -0.05, 0.4), (0, -0.05, 0.62)], [0.04, 0.03], 0x3A2E7A, 7)
    return (b + cn + lt + al + g).ao(0.6).mask(gloss=0.9)


TINT = {n: ([0xFF5A5A, 0x4AA8FF, 0xFFD23C, 0x5AD07A, 0xFF8AD0, 0x9A7AFF][i % 6], 0xFF9A3C) for i, n in enumerate(M)}
