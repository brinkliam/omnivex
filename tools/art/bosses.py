"""The five stage bosses. Matriarch pieces use the critter scale (diameter 1); the walkers use boss units (1 = Radius, feet at y = 0, front +z)."""
from omxart import *
from pond_life import petal, fin
from hero import cracks

M = {}


def model(f):
    M[f.__name__] = f
    return f


def star(r, r2, d, col, edge=None, n=5):
    return slab([(math.sin(i * math.pi / n) * (r if i % 2 == 0 else r2), math.cos(i * math.pi / n) * (r if i % 2 == 0 else r2)) for i in range(2 * n)], d, col, 0.25, edge)


# ================================================================= 1. THE HOLLOW MATRIARCH: a giant jelly queen

@model
def mat_bell():
    """The dome, with a furious face low on its front. Rim pulses with the flap weight."""
    prof = [(0.44, -0.10), (0.5, -0.02), (0.505, 0.08), (0.47, 0.2), (0.39, 0.31), (0.27, 0.385), (0.13, 0.42), (0.0, 0.43)]
    m = lathe(prof, 40, 0xA035E0, hard=False); a = np.arctan2(m.P[:, 0], m.P[:, 2]); y = m.P[:, 1]
    m.C[:, :3] = mix(0xFF6AD8, 0x5A1FB8, smooth(-0.06, 0.3, y)); rib = (np.cos(a * 12) > 0.55) * smooth(0.42, 0.1, y)
    m.C[:, :3] = m.C[:, :3] * (1 - 0.28 * rib[:, None]); m = m.renormal()
    # denser dome for spots
    d = ball((0, 0.0, 0), (0.492, 0.425, 0.492), 0x7A2BD0, 3); keep = d.P[:, 1] > 0.02; d.T = d.T[keep[d.T].all(1)]
    d.C[:, :3] = mix(0xE85AE0, 0x4A1AA0, smooth(0.02, 0.34, d.P[:, 1])); d.C[:, :3] *= (1 - 0.22 * (np.cos(np.arctan2(d.P[:, 0], d.P[:, 2]) * 12) > 0.5) * smooth(0.4, 0.2, d.P[:, 1]))[:, None]
    rs = np.random.RandomState(3); c = []
    for q in fib(70):
        if q[1] > 0.25 and not (q[2] > 0.35 and q[1] < 0.75): c.append(q * np.array([0.492, 0.425, 0.492]))
    d = spots(d, c, [rs.choice([0.018, 0.026, 0.036]) for _ in c], 0xFFB8F6, 0.25, glow=0.9)
    fr = Mesh.join([ball((math.cos(q) * 0.475, -0.09 + 0.02 * math.sin(q * 5), math.sin(q) * 0.475), (0.062, 0.05, 0.062), 0xFF9BE8, 1) for q in np.arange(26) * 2 * np.pi / 26]).mask(glow=0.25)
    und = lathe([(0.47, -0.08), (0.3, 0.02), (0, 0.06)], 24, 0x3A0F6A, hard=False, inside=True)
    bell = (m + d + fr).w(flap=lambda p, n: smooth(0.12, -0.1, p[:, 1]) * 0 + (1 - smooth(-0.1, 0.16, p[:, 1])) * 0.6)
    # face
    mouth = blob([E((0, 0.045, 0.475), (0.15, 0.06, 0.05), 0x4A0630)], 0.02, 12)
    th = Mesh.join([tooth((x, 0.093 - abs(x) * 0.2, 0.505 - abs(x) * 0.22), (0, -1, 0.1), 0.062, 0.019) for x in (-0.1, -0.05, 0, 0.05, 0.1)] + [tooth((x, 0.0 + abs(x) * 0.22, 0.51 - abs(x) * 0.22), (0, 1, 0.1), 0.05, 0.017) for x in (-0.075, -0.025, 0.025, 0.075)])
    ey = eyes((0.155, 0.2, 0.395), 0.088, look_dir=(0.12, 0.5, 1), iris=0xFFD23C, pupil=0x30042A, iris_a=58, pupil_a=20, white=0xFFF3FF, sides=16)
    br = tube([(0.045, 0.265, 0.445), (0.14, 0.31, 0.41), (0.265, 0.345, 0.31)], [0.026, 0.036, 0.016], 0x3A0F6A, 8).mirror()
    return (bell + und + mouth + th + ey + br).ao(0.7).mask(gloss=0.9)


@model
def mat_crown():
    """Golden coral crown (spins slowly)."""
    b = tube([(math.cos(a) * 0.23, 0.37, math.sin(a) * 0.23) for a in np.linspace(0, 2 * np.pi, 33)], 0.03, 0xFFB81F, 8, caps=False); sp = []
    for i in range(9):
        a = i / 9 * 2 * np.pi; d = np.array([math.cos(a), 0, math.sin(a)]); h = 0.64 if i % 3 == 0 else 0.55
        sp.append(cone(d * 0.23 + [0, 0.36, 0], d * 0.34 + [0, h, 0], 0.036, 0.004, 0xFFB81F, 7, 0xFFF0A0, bend=d * 0.03, segs=3))
        if i % 3 == 0: sp.append(ball(d * 0.255 + [0, 0.385, 0], 0.034, [0xFF3B7B, 0x3CE0FF, 0x8CFF5A][i // 3], 1).mask(glow=0.6))
    return (b + Mesh.join(sp)).ao(0.6).mask(gloss=1.0)


@model
def mat_core():
    """Her glowing heart: rises out of the bell when she is exhausted."""
    h = blob([E((0.13, 0.12, 0), (0.26, 0.26, 0.24), 0x5CFFE0), E((-0.13, 0.12, 0), (0.26, 0.26, 0.24), 0x5CFFE0), Cap((0, 0.0, 0), (0, -0.3, 0), 0.3, 0.09, 0x2BE0C0)], 0.07, 18)
    h = h.tint(0xE8FFF8, lambda p, n: smooth(0.15, 0.36, p[:, 1]) * 0.8)
    v = Mesh.join([tube([(x * 0.1, 0.3, 0.05), (x * 0.18, 0.47, 0.02), (x * 0.3, 0.52, -0.04)], [0.06, 0.05, 0.03], 0xFF6AD8, 7) for x in (-1, 1)])
    return (h.mask(glow=0.55) + v).ao(0.4).mask(gloss=1.0)


@model
def mat_seg():
    m = lathe([(0.5 * math.sin(q), -0.5 * math.cos(q)) for q in np.linspace(0, math.pi, 8)], 12, 0xC95AF0, hard=False).tint(0xFFB0F0, lambda p, n: smooth(0.1, 0.45, p[:, 1])).tint(0x6A25B8, lambda p, n: 1 - smooth(-0.45, -0.1, p[:, 1]))
    s = Mesh.join([ball((math.cos(a) * 0.4, -0.1, math.sin(a) * 0.4), 0.13, 0xFFE0FA, 0).mask(glow=0.5) for a in (0.6, 2.7, 4.8)])
    return (m + s).mask(gloss=0.9)


# ================================================================= 2. THE BASTION: Fort Harrow's crab-tank

OL, OLD, OLL, HAZ, STEEL, DK = 0x8FA654, 0x5F7336, 0xB6CB78, 0xFFC21F, 0x8A95A8, 0x2C3038


def hazard(m, lo, hi, axis=0, k=9.0):
    """Black and yellow stripes on whatever lies between lo and hi (y)."""
    def f(p, n): return ((p[:, 1] > lo) & (p[:, 1] < hi)) * 1.0
    m = m.tint(HAZ, f); return m.tint(DK, lambda p, n: f(p, n) * (np.sin((p[:, 0] + p[:, 1] * 1.2 + p[:, 2]) * k) > 0.0))


def rivets(pts, r=0.022, col=0xE6ECF4):
    return Mesh.join([ball(p, r, col, 1) for p in pts])


@model
def b2_hull():
    h = blob([Bx((0, 0.93, 0.0), (1.28, 0.5, 1.6), 0.2, OL), Bx((0, 1.12, -0.12), (0.92, 0.36, 0.95), 0.14, OLL), E((0, 0.86, 0.78), (0.5, 0.27, 0.22), OL)], 0.06, 34)
    h = h.tint(OLD, lambda p, n: 1 - smooth(0.68, 0.85, p[:, 1]))
    P = [h]
    P.append(hazard(rbox((0, 0.8, 0.0), (1.33, 0.13, 1.66), 0.05, HAZ, 2), 0.7, 0.9, k=16))
    # shark-tank face: headlight eyes, brows, a grille mouth full of teeth
    P.append(eyes((0.3, 1.09, 0.83), 0.155, look_dir=(0.05, 0.35, 1), iris=0xFF5A1F, pupil=0x2A0800, white=0xFFF6D0, iris_a=55, pupil_a=24, sides=16))
    P.append(tube([(0.1, 1.17, 0.95), (0.3, 1.27, 0.93), (0.5, 1.31, 0.8)], [0.05, 0.062, 0.035], OLD, 8).mirror())
    P.append(rbox((0, 0.79, 0.97), (0.78, 0.23, 0.1), 0.06, 0x3A1018)); P.append(Mesh.join([cone((x, 0.9, 1.02), (x, 0.77, 1.04), 0.05, 0.004, 0xFFFFFF, 6, caps=False) for x in np.linspace(-0.3, 0.3, 6)] + [cone((x, 0.68, 1.02), (x, 0.8, 1.04), 0.05, 0.004, 0xFFFFFF, 6, caps=False) for x in np.linspace(-0.25, 0.25, 5)]))
    st = star(0.2, 0.085, 0.04, 0xFFFFFF).rot(-90, 0, 0); P.append(st.at(0.42, 1.2, -0.5)); P.append(rivets([(s * 0.57, 1.13, z) for s in (-1, 1) for z in np.linspace(-0.6, 0.6, 7)]))
    for s in (-1, 1): P.append(lathe([(0.1, 0), (0.1, 0.3), (0.13, 0.32), (0.13, 0.4), (0.08, 0.4)], 12, STEEL).at(s * 0.5, 1.12, -0.62)); P.append(rbox((s * 0.7, 1.02, 0.0), (0.16, 0.26, 0.7), 0.05, OLD))
    ds = lathe([(0.0, 0.0), (0.12, 0.02), (0.22, 0.09), (0.25, 0.14)], 16, 0xE6ECF4, hard=False, inside=True); ds = ds + lathe([(0.0, -0.02), (0.12, 0.0), (0.23, 0.08), (0.25, 0.14)], 16, STEEL, hard=False); P.append((ds + tube([(0, 0, 0), (0, 0.18, 0)], 0.015, DK, 5) + ball((0, 0.2, 0), 0.03, 0xFF3040, 1).mask(glow=1.0)).rot(-35, 40, 0).at(-0.42, 1.44, -0.45)); P.append(tube([(-0.42, 1.2, -0.45), (-0.42, 1.44, -0.45)], 0.035, DK, 6))
    return Mesh.join(P).ao(1.0, 44).mask(gloss=0.6)


@model
def b2_turret():
    """Origin at the turret ring; aims along +z."""
    t = blob([Bx((0, 0.02, 0.0), (0.72, 0.32, 0.78), 0.14, OL), E((0, 0.14, -0.05), (0.3, 0.16, 0.3), OLL)], 0.05, 20); P = [t, lathe([(0.36, -0.2), (0.36, -0.1)], 18, DK)]
    for x in (-0.17, 0.17): P += [tube([(x, 0.02, 0.35), (x, 0.02, 1.35)], [0.085, 0.07], OLD, 12), rbox((x, 0.02, 1.38), (0.23, 0.21, 0.2), 0.06, DK), tube([(x, 0.02, 0.55), (x, 0.02, 0.78)], 0.11, HAZ, 12), disc((x, 0.02, 1.485), 0.055, 0x0A0A0E, 10, (0, 0, 1))]
    P.append(lathe([(0.13, 0), (0.12, 0.07), (0.0, 0.09)], 14, OLD).at(-0.14, 0.26, -0.12)); P.append(tube([(0.25, 0.2, -0.28), (0.29, 0.72, -0.36)], [0.018, 0.008], DK, 5).w(tail=0.4)); P.append(ball((0.29, 0.73, -0.36), 0.035, 0xFF3040, 1).mask(glow=1.0))
    return Mesh.join(P).ao(0.9).mask(gloss=0.6)


@model
def b2_leg():
    """Right leg, origin at the hip; crab-like with a clawed foot. Foot at y = -0.86."""
    P = [ball((0.02, 0.0, 0), 0.19, STEEL, 2), blob([Cap((0.04, 0.0, 0), (0.36, 0.17, 0.02), 0.15, 0.13, OL), Cap((0.36, 0.17, 0.02), (0.42, -0.62, 0.04), 0.13, 0.095, OLD)], 0.04, 20), ball((0.38, 0.17, 0.02), 0.155, HAZ, 2), hazard(tube([(0.41, -0.28, 0.03), (0.415, -0.45, 0.035)], [0.13, 0.125], HAZ, 12), -0.6, -0.2, k=24)]
    ft = blob([E((0.42, -0.76, 0.06), (0.21, 0.11, 0.24), DK)], 0.03, 12); P.append(ft); P += [cone((0.42 + x * 0.12, -0.76, 0.22), (0.42 + x * 0.2, -0.85, 0.46), 0.07, 0.005, 0xD8DEE8, 7, 0xFFFFFF) for x in (-1, 0, 1)]
    return Mesh.join(P).ao(0.9).mask(gloss=0.65)


@model
def b2_plate():
    """Right half of the reactor shutter (faces -z)."""
    m = hazard(rbox((0, 0, 0), (0.32, 0.52, 0.12), 0.05, HAZ), -0.3, 0.3, k=18); return (m + rbox((-0.08, 0, -0.07), (0.05, 0.3, 0.05), 0.02, STEEL)).ao(0.6).mask(gloss=0.7)


@model
def b_core():
    """Generic reactor heart: a bright ball in a ring. Diameter 1."""
    return (ball((0, 0, 0), 0.42, 0xFFFFFF, 3).mask(paint=1.0, glow=0.9) + Mesh.join([tube([(math.cos(a) * 0.47, math.sin(a) * 0.47, 0) for a in np.linspace(0, 2 * np.pi, 21)], 0.05, 0x3A3F50, 6, caps=False).rot(rx, ry, 0) for rx, ry in ((0, 0), (90, 0), (0, 90))])).mask(gloss=1.0)


# ================================================================= 3. THE AEGIS MECH: Kessler's neon giant

WH, NV, NVL, CY, MG = 0xEEF3FC, 0x2A3566, 0x4A5AA8, 0x5CF4FF, 0xFF4FC0


@model
def b3_torso():
    P = [blob([Bx((0, 1.78, 0.0), (1.12, 0.66, 0.66), 0.16, WH), Bx((0, 1.42, 0.0), (0.74, 0.46, 0.5), 0.14, NV), E((0.4, 1.9, 0.12), (0.28, 0.24, 0.3), WH), E((-0.4, 1.9, 0.12), (0.28, 0.24, 0.3), WH)], 0.05, 32), rbox((0, 1.18, 0), (0.56, 0.2, 0.42), 0.06, NVL)]
    P += [rbox((s * 0.31, 1.62, 0.33), (0.05, 0.42, 0.05), 0.02, CY).mask(glow=1.0) for s in (-1, 1)] + [rbox((0, 2.08, -0.1), (0.95, 0.06, 0.3), 0.03, MG).mask(glow=0.8)]
    P += [blob([Cap((s * 0.24, 1.75, -0.36), (s * 0.24, 1.35, -0.4), 0.13, 0.1, NV)], 0.02, 10) for s in (-1, 1)] + [disc((s * 0.24, 1.24, -0.4), 0.09, CY, 12, (0, -1, -0.2)).mask(glow=1.0) for s in (-1, 1)]
    # head
    P += [blob([Bx((0, 2.38, 0.08), (0.42, 0.34, 0.4), 0.12, WH), E((0, 2.5, 0.02), (0.18, 0.12, 0.2), WH)], 0.03, 16), rbox((0, 2.38, 0.27), (0.36, 0.15, 0.08), 0.04, 0x141A38), tube([(0, 2.2, 0.06), (0, 2.12, 0.04)], 0.13, NVL, 12)]
    P += [slab([(0.03, -0.045), (0.16, -0.01), (0.16, 0.035), (0.03, -0.0)], 0.03, MG).at(0, 2.385, 0.315).mask(glow=1.0).mirror()] + [slab([(0, 0), (0.07, 0.0), (0.2, 0.4), (0.13, 0.36)], 0.05, HAZ, 0.15).at(0.08, 2.5, 0.12).mirror(), rbox((0, 2.6, 0.12), (0.07, 0.22, 0.24), 0.03, MG)]
    P += [rbox((0.07 * i, 2.26, 0.29), (0.04, 0.07, 0.04), 0.01, NVL) for i in (-2, -1, 0, 1, 2)]
    return Mesh.join(P).ao(1.0, 44).mask(gloss=0.95)


@model
def b3_pods():
    P = []
    for s in (-1, 1):
        P += [rbox((s * 0.66, 0.03, -0.02), (0.4, 0.36, 0.6), 0.1, NV, 2), rbox((s * 0.66, 0.2, -0.02), (0.3, 0.05, 0.46), 0.02, CY).mask(glow=0.9), tube([(s * 0.66, 0.02, 0.25), (s * 0.66, 0.02, 0.98)], [0.1, 0.08], WH, 12), lathe([(0.08, 0), (0.13, 0.02), (0.13, 0.16), (0.09, 0.18)], 12, MG).rot(90, 0, 0).at(s * 0.66, 0.02, 0.9), disc((s * 0.66, 0.02, 1.07), 0.075, 0xFFFFFF, 12, (0, 0, 1)).mask(glow=1.0)]
        P += [disc((s * 0.66 + x, 0.03 + y, 0.285), 0.05, 0xFF4040, 8, (0, 0, 1)).mask(glow=0.8) for x in (-0.13, 0.13) for y in (-0.1, 0.1)]
    return Mesh.join(P).ao(0.9).mask(gloss=0.9)


@model
def b3_leg():
    """Right leg, origin at the hip, foot sole at -1.1."""
    P = [ball((0, 0, 0), 0.2, NVL, 2), blob([Cap((0, -0.05, 0), (0.02, -0.42, 0.04), 0.17, 0.15, WH), Cap((0.02, -0.5, 0.02), (0.02, -0.92, -0.03), 0.15, 0.2, WH)], 0.03, 18), ball((0.02, -0.47, 0.05), 0.17, NV, 2), rbox((0.02, -0.72, 0.17), (0.06, 0.32, 0.05), 0.02, CY).mask(glow=1.0), rbox((0.02, -1.02, 0.08), (0.42, 0.16, 0.68), 0.07, NV), rbox((0.02, -0.97, 0.3), (0.36, 0.13, 0.26), 0.05, WH), rbox((0.02, -1.08, 0.08), (0.44, 0.04, 0.7), 0.02, MG).mask(glow=0.8)]
    return Mesh.join(P).ao(0.9).mask(gloss=0.95)


@model
def b3_arm():
    """Right arm, origin at the shoulder, big fist."""
    P = [ball((0.04, 0, 0), 0.22, WH, 2), blob([Cap((0.08, -0.08, 0), (0.12, -0.36, 0.02), 0.13, 0.12, NV), Cap((0.12, -0.42, 0.04), (0.1, -0.66, 0.12), 0.14, 0.17, WH)], 0.03, 16), rbox((0.24, -0.52, 0.08), (0.05, 0.26, 0.09), 0.02, CY).mask(glow=1.0)]
    f = blob([Bx((0.09, -0.86, 0.17), (0.34, 0.28, 0.34), 0.1, NVL)] + [Cap((0.09 + x * 0.1, -0.84, 0.33), (0.09 + x * 0.1, -0.95, 0.33), 0.055, 0.05, WH) for x in (-1, 0, 1)], 0.02, 16); P.append(f)
    return Mesh.join(P).ao(0.9).mask(gloss=0.95)


@model
def b3_plate(): return (rbox((0, 0, 0), (0.29, 0.5, 0.13), 0.06, WH) + rbox((-0.02, 0.0, 0.07), (0.16, 0.05, 0.03), 0.01, CY).mask(glow=1.0)).ao(0.5).mask(gloss=0.95)


# ================================================================= 4. THE MAGMA TITAN: a volcano that woke up

RK, RKD, RKL, LV = 0x5A4650, 0x33262E, 0x8A6E74, 0xFF7A1F


def rock(parts, k, res, seed=1, scale=4.0, crack=0.04, amp=0.07, moss=True):
    m = blob(parts, k, res, bump=lambda p: (fbm3(p, 3.2, 3, seed) - 0.5) * amp * 2); c = cracks(m.P / 1.4, scale, crack, seed)
    m.C[:, :3] = mix(RKD, RKL, np.clip(0.55 * noise3(m.P, 5, seed) + 0.5 * smooth(-0.3, 0.9, m.N[:, 1]), 0, 1)); m.C[:, :3] = m.C[:, :3] * (1 - c[:, None]) + mix(0xFF5A0A, 0xFFD85A, c) * c[:, None]; m.A[:, 1] = c * 1.0; m.A[:, 2] = 0.25
    return m


@model
def b4_body():
    P = [rock([E((0, 1.2, -0.08), (0.82, 0.62, 0.88), RK), E((0.52, 1.5, 0.35), (0.44, 0.4, 0.42), RK), E((-0.52, 1.5, 0.35), (0.44, 0.4, 0.42), RK), E((0, 1.66, 0.52), (0.42, 0.36, 0.4), RK)], 0.08, 38, 5)]
    P.append(blob([E((0, 1.47, 0.9), (0.3, 0.1, 0.12), 0xFFD85A)], 0.02, 12).mask(glow=1.0)); P += [cone((x, 1.58, 0.97), (x, 1.43, 1.02), 0.055, 0.004, RKL, 5, 0xE8D8D0, caps=False) for x in (-0.2, -0.07, 0.07, 0.2)] + [cone((x, 1.36, 0.97), (x, 1.5, 1.02), 0.05, 0.004, RKL, 5, 0xE8D8D0, caps=False) for x in (-0.135, 0, 0.135)]
    P.append(Mesh.join([ball((s * 0.19, 1.78, 0.86), (0.1, 0.075, 0.07), 0xFFF0A0, 2).mask(glow=1.0) for s in (-1, 1)])); P.append(blob(sym([Cap((0.05, 1.84, 0.92), (0.36, 1.98, 0.78), 0.075, 0.06, RKD)]), 0.02, 16))
    P.append(cone((0.36, 1.92, 0.45), (0.68, 2.36, 0.42), 0.13, 0.01, RKD, 7, LV, bend=(-0.05, 0.12, 0.12), segs=5).mask(glow=lambda p, n: smooth(2.1, 2.36, p[:, 1])).mirror())
    P += [cone((x, 1.72 - k * 0.12, -0.42 - k * 0.2), (x * 1.3, 2.12 - k * 0.16, -0.66 - k * 0.24), 0.15 - k * 0.015, 0.005, RKD, 6, LV, segs=3).mask(glow=lambda p, n, k=k: smooth(1.98 - k * 0.16, 2.12 - k * 0.16, p[:, 1])) for k in range(3) for x in (-0.36, 0.36)]
    return Mesh.join(P).ao(1.0, 44).mask(gloss=0.3)


@model
def b4_crater():
    """Volcano on its back; origin at the turret joint."""
    m = rock([E((0, -0.06, 0), (0.6, 0.26, 0.6), RK), E((0, 0.18, 0), (0.4, 0.3, 0.4), RK)], 0.08, 24, 9); P = [m]; keep = m.P[:, 1] < 0.4; m.T = m.T[keep[m.T].all(1)]
    P.append(tube([(math.cos(a) * 0.27, 0.39 + 0.03 * math.sin(a * 3), math.sin(a) * 0.27) for a in np.linspace(0, 2 * np.pi, 21)], 0.075, RKD, 7, caps=False)); P.append(disc((0, 0.38, 0), 0.27, 0xFFE98A, 20, (0, 1, 0), LV).mask(glow=1.0)); P.append(Mesh.join([ball((math.cos(a) * r, 0.4, math.sin(a) * r), s, 0xFFC23C, 1) for a, r, s in ((0.4, 0.12, 0.07), (2.5, 0.15, 0.055), (4.4, 0.1, 0.08))]).mask(glow=1.0))
    for a, l in ((0.5, 0.62), (2.2, 0.56), (3.9, 0.66), (5.3, 0.55)): P.append(tube([(math.cos(a) * r, y, math.sin(a) * r) for r, y in ((0.27, 0.43), (0.36, 0.34), (0.45, 0.16), (l, 0.0))], [0.06, 0.07, 0.065, 0.03], 0xFFA02A, 7).mask(glow=0.95))
    return Mesh.join(P).ao(0.7).mask(gloss=0.4)


@model
def b4_leg():
    """Front/back right leg; origin at the shoulder, sole at -1.0."""
    P = [rock([Cap((0, 0.05, 0), (0.1, -0.5, 0.02), 0.27, 0.23, RK), E((0.12, -0.8, 0.06), (0.36, 0.24, 0.38), RK)], 0.07, 24, 3)]
    P += [cone((0.12 + x * 0.2, -0.88, 0.32), (0.12 + x * 0.26, -0.96, 0.56), 0.095, 0.01, RKD, 6, 0xE8D8D0) for x in (-1, 0, 1)]; P.append(tube([(0.1 + math.cos(a) * 0.27, -0.56, 0.03 + math.sin(a) * 0.27) for a in np.linspace(0, 2 * np.pi, 17)], 0.045, LV, 6, caps=False).mask(glow=1.0))
    return Mesh.join(P).ao(0.9).mask(gloss=0.3)


@model
def b4_plate():
    """One half of the shutter over the fire in its chest: three stone fangs that close like ribs, with the glow of the lava behind them."""
    P = []
    for y, s, a in ((0.225, 0.92, -9), (0.0, 1.06, 0), (-0.225, 0.88, 9)):
        o = [(-0.215 * s, 0.0), (-0.07, 0.112), (0.20 * s, 0.10), (0.27 * s, 0.03), (0.25 * s, -0.08), (-0.05, -0.108)]
        P.append(slab(o, 0.17, RK, 0.035, RK).tint(0x2A1A18, lambda p, n: (1 - smooth(-0.11, 0.0, p[:, 1])) * 0.55).tint(0xB08A78, lambda p, n: smooth(0.5, 1.0, n[:, 1]) * 0.5).rot(0, 0, a).at(0, y, 0))
    back = slab([(-0.17, 0.27), (0.17, 0.30), (0.24, 0.0), (0.16, -0.29), (-0.17, -0.26)], 0.05, 0xFF7A1E, 0, 0xFF7A1E).at(0, 0, -0.07).mask(glow=0.55)
    return (Mesh.join(P).mask(gloss=0.3) + back).ao(0.5)


# ================================================================= 5. THE CHOIR: a singing star-god

IV, GD, VI, PK = 0xF6EEFF, 0xFFC84A, 0x5A2FC8, 0xFF7AE8


@model
def b5_shell():
    P = []; body = blob([E((0, 1.32, -0.02), (0.72, 0.62, 0.66), IV), E((0, 1.72, -0.12), (0.46, 0.36, 0.44), IV), E((0, 0.86, -0.05), (0.4, 0.36, 0.38), 0xCDB8FF)], 0.08, 34, cut=[E((0, 1.35, 0.72), (0.42, 0.42, 0.32), 0)], kcut=0.03, cutcol=0x2A0E5A)
    body = body.tint(0xB79CFF, lambda p, n: 1 - smooth(0.8, 1.25, p[:, 1])); P.append(body); P.append(tube([(math.cos(a) * 0.41, 1.35 + math.sin(a) * 0.41, 0.6) for a in np.linspace(0, 2 * np.pi, 33)], 0.055, GD, 8, caps=False))
    for s in (-1, 1):   # smaller singing faces on the cheeks, eyes closed in song
        c = np.array([s * 0.58, 1.12, 0.38]); f = ball(c, (0.2, 0.24, 0.15), 0xFFF9F0, 2).mat(np.eye(3)); P += [f, ball(c + [s * 0.05, -0.08, 0.125], (0.05, 0.075, 0.03), 0x3A1266, 2), tube([c + [s * 0.05 - 0.1, 0.06, 0.135], c + [s * 0.05 - 0.06, 0.035, 0.145], c + [s * 0.05 - 0.02, 0.06, 0.145]], 0.014, 0x3A1266, 5), tube([c + [s * 0.05 + 0.03, 0.06, 0.145], c + [s * 0.05 + 0.07, 0.035, 0.135], c + [s * 0.05 + 0.1, 0.06, 0.12]], 0.014, 0x3A1266, 5)]
    # six wings with eyes
    for s in (-1, 1):
        for el, l, zz in ((0.62, 1.05, -0.2), (0.12, 1.2, -0.28), (-0.4, 0.95, -0.2)):
            w = petal((s * 0.45, 1.35 + el * 0.35, zz), (s, el, -0.28), l, 0.4, 0xE9DCFF, 0xFFFFFF, 0.16, sub=2); w = w.tint(PK, lambda p, n: smooth(l * 0.62, l * 1.0, np.linalg.norm(p - np.array([s * 0.45, 1.35, zz]), axis=1))).w(flap=lambda p, n: np.clip((np.abs(p[:, 0]) - 0.45) * 1.0, 0, 1.2)); P.append(w)
            q = np.array([s * 0.45, 1.35 + el * 0.35, zz]) + np.array([s, el, -0.28]) / math.sqrt(1 + el * el + 0.08) * l * 0.55; P.append(eye(q + [0, 0.05, 0.06], 0.085, (0, 0.5, 1), iris=GD, pupil=0x1A0838, sides=12, glint=False).w(flap=max(0, abs(q[0]) - 0.45)))
    rs = np.random.RandomState(2); top = np.nonzero((body.N[:, 1] > 0.1) & (body.P[:, 2] < 0.45))[0]; P[0] = spots(P[0], body.P[rs.choice(top, 40, replace=False)], rs.choice([0.02, 0.03, 0.045], 40), 0x9CF4FF, 0.2, glow=0.9)
    return Mesh.join(P).ao(0.9, 44).mask(gloss=0.9)


@model
def b5_eye():
    """The great eye (diameter 1, looks along +z)."""
    m = eye((0, 0, 0), 0.5, (0, 0.05, 1), iris=0x38E8D8, pupil=0x12022A, white=0xFFFFFF, iris_a=52, pupil_a=24, sides=28); ir = (np.abs(m.C[:, :3] - rgb(0x38E8D8)).sum(1) < 0.02); m.A[ir, 1] = 0.8
    return m.mask(gloss=1.0)


@model
def b5_crown():
    P = [tube([(math.sin(a) * 0.5, 0.0, math.cos(a) * 0.5) for a in np.linspace(0, 2 * np.pi, 33)], 0.05, GD, 8, caps=False)]
    for k in range(7):
        a = k / 7 * 2 * np.pi; d = np.array([math.sin(a), 0, math.cos(a)]); h = 0.95 if k == 0 else 0.62; c = lathe([(0, 0), (0.1, 0.16), (0.075, h * 0.7), (0, h)], 6, 0xA9F2FF, cols=[0x6A4AE8, 0x7AD8FF, 0xF0FCFF]).flat().mat(look(d * 0.35 + np.array([0, 1, 0]), (0, 0, 1)) @ rotm(90, 0, 0)); c = c.at(*(d * 0.5)); P.append(c.mask(glow=0.45))
    return Mesh.join(P).mask(gloss=1.0)


@model
def b5_ring():
    """Ophanim wheel, spun from code. Radius 1.2 around y."""
    t = np.linspace(0, 2 * np.pi, 49); r = tube([(math.cos(a) * 1.2, 0, math.sin(a) * 1.2) for a in t], 0.045, GD, 7, caps=False)
    e = Mesh.join([eye((math.cos(a) * 1.2, 0.0, math.sin(a) * 1.2), 0.09, (math.cos(a), 0.6, math.sin(a)), iris=PK, pupil=0x1A0838, sides=10, glint=False) for a in np.arange(8) * np.pi / 4]); g = Mesh.join([ball((math.cos(a) * 1.2, 0, math.sin(a) * 1.2), 0.06, 0x9CF4FF, 1).mask(glow=1.0) for a in np.arange(8) * np.pi / 4 + np.pi / 8])
    return (r + e + g).mask(gloss=1.0)


@model
def b5_tendril():
    c = lathe([(0, 0.05), (0.15, -0.1), (0.11, -0.7), (0, -1.15)], 7, IV, cols=[GD, 0xC9B0FF, 0x7AE8FF]).flat(); return (c.mask(glow=lambda p, n: smooth(-0.5, -1.1, p[:, 1]) * 0 + (1 - smooth(-1.1, -0.5, p[:, 1])) * 0.7) + ball((0, 0.02, 0), 0.13, GD, 2)).mask(gloss=1.0)


@model
def b5_lid(): return (blob([E((0.0, 0, 0), (0.22, 0.42, 0.13), IV)], 0.03, 14).tint(0xB79CFF, lambda p, n: (np.sin(p[:, 1] * 30) > 0.5) * 0.6) + tube([(-0.17, -0.3, 0.05), (-0.215, 0, 0.06), (-0.17, 0.3, 0.05)], 0.035, GD, 6)).ao(0.4).mask(gloss=0.9)


# ---------------------------------------------------------------- whole-body previews (sheet only, not packed)

VIEW = {}


def _v(n, parts):
    def f():
        o = []
        for name, pos, sc, flip in parts:
            m = M[name]().scale(sc) if np.ndim(sc) == 0 else M[name]().scale(*sc)
            o.append((m.flipx() if flip else m).at(*pos))
        return Mesh.join(o)
    VIEW[n] = f


_v('v1', [('mat_bell', (0, 0.1, 0), 1, 0), ('mat_crown', (0, 0.1, 0), 1, 0)] + [('mat_seg', (math.cos(a) * (0.42 + s * 0.04), -0.05 - s * 0.1, math.sin(a) * (0.42 + s * 0.04)), 0.13 - s * 0.011, 0) for a in np.arange(12) * np.pi / 6 for s in range(6)])
_v('v1x', [('mat_bell', (0, 0.1, 0), 1, 0), ('mat_crown', (0, 0.1, 0), 1, 0), ('mat_core', (0, 0.62, 0), 0.6, 0)])
_v('v2', [('b2_hull', (0, 0, 0), 1, 0), ('b2_turret', (0, 1.45, 0.05), 1, 0), ('b_core', (0, 1.1, -0.85), 0.45, 0)] + [('b2_leg', (0.62 * (1 - 2 * f), 0.86, z), 1, f) for f in (0, 1) for z in (0.55, -0.55)] + [('b2_plate', (0.16, 1.1, -0.95), 1, 0), ('b2_plate', (-0.16, 1.1, -0.95), 1, 1)])
_v('v3', [('b3_torso', (0, 0, 0), 1, 0), ('b3_pods', (0, 2.3, -0.1), 1, 0), ('b_core', (0, 1.8, 0.28), 0.42, 0), ('b3_plate', (0.145, 1.8, 0.42), 1, 0), ('b3_plate', (-0.145, 1.8, 0.42), 1, 1)] + [(n, (x * (1 - 2 * f), y, 0), 1, f) for f in (0, 1) for n, x, y in (('b3_leg', 0.32, 1.1), ('b3_arm', 0.72, 1.95))])
_v('v4', [('b4_body', (0, 0, 0), 1, 0), ('b4_crater', (0, 1.8, -0.3), 1, 0), ('b_core', (0, 1.1, 0.82), 0.5, 0), ('b4_plate', (0.2, 1.1, 1.0), 1, 0), ('b4_plate', (-0.2, 1.1, 1.0), 1, 1)] + [('b4_leg', (0.8 * (1 - 2 * f), 1.0, z), 1, f) for f in (0, 1) for z in (0.62, -0.6)])
_v('v5', [('b5_shell', (0, 0, 0), 1, 0), ('b5_eye', (0, 1.35, 0.5), 0.74, 0), ('b5_crown', (0, 2.05, -0.1), 1, 0), ('b5_ring', (0, 1.3, 0), 1, 0)] + [('b5_tendril', (0.3 * (1 - 2 * f), 0.75, z), 1, f) for f in (0, 1) for z in (0.25, -0.35)])
