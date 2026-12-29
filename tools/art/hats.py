"""Collectible hats. Origin at the middle of the hat's base, base ring radius ~0.5, y up, +z forward."""
from omxart import *
from pond_life import petal

M = {}


def model(f):
    M[f.__name__] = f
    return f


def brim(r0, r1, y, t, col, sides=22, curl=0.0):
    return lathe([(r0, y), (r1, y + curl), (r1 + t * 0.5, y + curl + t * 0.5), (r1, y + curl + t), (r0, y + t)], sides, col, hard=False)


@model
def hat_party():
    c = lathe([(0.42, 0), (0.0, 1.05)], 20, 0xFF4F9A, hard=False); a = np.arctan2(c.P[:, 2], c.P[:, 0]); n = 14
    m = Mesh.join([lathe([(0.42 * (1 - i / n), 1.05 * i / n), (0.42 * (1 - (i + 1) / n), 1.05 * (i + 1) / n)], 20, [0xFF4F9A, 0xFFE24A, 0x4AD8FF][(i // 2) % 3], hard=False) for i in range(n)])
    return (m + Mesh.join([ball(q * 0.13 + [0, 1.05, 0], 0.055, 0xFFFFFF, 1) for q in fib(14)]) + ball((0, 1.05, 0), 0.12, 0xFFF1A8, 1) + tube([(math.cos(q) * 0.42, 0.02, math.sin(q) * 0.42) for q in np.linspace(0, 2 * np.pi, 21)], 0.04, 0xFFFFFF, 6, caps=False)).mask(gloss=0.6)


@model
def hat_top():
    return (brim(0.38, 0.62, 0, 0.05, 0x2A2438, 24, 0.03) + lathe([(0.4, 0.03), (0.37, 0.4), (0.44, 0.82), (0.42, 0.85), (0, 0.85)], 24, 0x342C48, hard=False) + lathe([(0.405, 0.06), (0.392, 0.22)], 24, 0xE8384A) + slab([(-0.09, -0.06), (0.09, -0.06), (0.09, 0.06), (-0.09, 0.06)], 0.05, 0xFFD23C, 0.3).at(0, 0.14, 0.4)).ao(0.4).mask(gloss=0.8)


@model
def hat_crown():
    P = [lathe([(0.42, 0), (0.45, 0.02), (0.45, 0.12), (0.42, 0.14), (0.45, 0.36)], 24, 0xFFC21F, hard=False), lathe([(0.43, 0.36), (0.4, 0.0)], 24, 0xC98A12, hard=False, inside=True), lathe([(0.4, 0.05), (0.33, 0.28), (0.0, 0.42)], 18, 0xB3204A, hard=False)]
    for i in range(7): a = i / 7 * 2 * np.pi; d = np.array([math.sin(a), 0, math.cos(a)]); P += [cone(d * 0.44 + [0, 0.3, 0], d * 0.53 + [0, 0.66, 0], 0.12, 0.02, 0xFFC21F, 7, 0xFFE98A, caps=False), ball(d * 0.53 + [0, 0.68, 0], 0.06, 0xFFF3C0, 1), ball(d * 0.46 + [0, 0.08, 0], 0.055, [0xFF3B5C, 0x3CB8FF, 0x5CE87A][i % 3], 1).mask(glow=0.3)]
    return Mesh.join(P).ao(0.4).mask(gloss=1.0)


@model
def hat_viking():
    h = cone((0.4, 0.2, 0), (0.78, 0.72, 0), 0.13, 0.015, 0xFFF0D0, 9, 0xD8B878, bend=(-0.08, 0.12, 0), segs=5)
    return (lathe([(0.5, 0.0), (0.46, 0.24), (0.3, 0.44), (0, 0.52)], 22, 0x9AA6B8, hard=False) + lathe([(0.5, -0.02), (0.53, 0.0), (0.53, 0.1), (0.49, 0.12)], 22, 0xC98A3A) + (h + ball((0.43, 0.2, 0), 0.15, 0xC98A3A, 2)).mirror() + tube([(0, 0.12, 0.5), (0, 0.38, 0.36), (0, 0.52, 0), (0, 0.38, -0.36), (0, 0.12, -0.5)], 0.045, 0xC98A3A, 6) + Mesh.join([ball((math.cos(a) * 0.53, 0.05, math.sin(a) * 0.53), 0.035, 0xFFE0A0, 1) for a in np.arange(12) * np.pi / 6])).ao(0.4).mask(gloss=0.9)


@model
def hat_propeller():
    P = []
    for i in range(6): a0, a1 = i * np.pi / 3, (i + 1) * np.pi / 3; m = lathe([(0.48, 0.0), (0.45, 0.2), (0.28, 0.38), (0, 0.44)], 24, [0xFF4A4A, 0xFFD23C, 0x3CA8FF, 0x5CD86A, 0xFF8A3C, 0xA86AFF][i], hard=False); a = np.arctan2(m.P[m.T].mean(1)[:, 2], m.P[m.T].mean(1)[:, 0]) % (2 * np.pi); m.T = m.T[(a >= a0) & (a < a1)]; P.append(m)
    pr = Mesh.join([ball((s * 0.24, 0.62, 0), (0.24, 0.025, 0.08), 0xFF4A4A if s > 0 else 0x3CA8FF, 1).rot(0, 0, s * 4) for s in (-1, 1)])
    return Mesh.join(P) + ball((0, 0.02, 0.5), (0.36, 0.04, 0.24), 0x3CA8FF, 2) + tube([(0, 0.42, 0), (0, 0.62, 0)], 0.03, 0x3A3F50, 6) + ball((0, 0.63, 0), 0.06, 0xFFD23C, 1) + pr


@model
def hat_flower():
    P = [petal((math.sin(a) * 0.12, 0.42, math.cos(a) * 0.12), (math.sin(a), 0.32, math.cos(a)), 0.44, 0.27, 0xFFFFFF, 0xFFE6F2, 0.16) for a in np.arange(9) * 2 * np.pi / 9]
    return (Mesh.join(P) + ball((0, 0.45, 0), (0.17, 0.1, 0.17), 0xFFC21F, 2) + tube([(0, -0.05, 0), (0.05, 0.2, 0), (0, 0.42, 0)], 0.045, 0x4AB84A, 6) + petal((0.03, 0.12, 0), (1, 0.5, 0.2), 0.35, 0.17, 0x4AB84A, 0x9AE87A, 0.15)).ao(0.4).mask(gloss=0.5)


@model
def hat_headphones():
    b = tube([(math.cos(a) * 0.62, math.sin(a) * 0.62 - 0.12, 0) for a in np.linspace(0.15, math.pi - 0.15, 15)], 0.055, 0x2A2A3C, 8) + tube([(math.cos(a) * 0.6, math.sin(a) * 0.6 - 0.12, 0) for a in np.linspace(0.7, math.pi - 0.7, 9)], 0.075, 0xFF4FC0, 8)
    c = lathe([(0, 0.0), (0.24, 0.0), (0.27, 0.04), (0.27, 0.12), (0.2, 0.17), (0, 0.17)], 18, 0x3A3A54, axis='x').scale(-1, 1, 1).at(0.6, -0.1, 0) + disc((0.775, -0.1, 0), 0.15, 0x5CF4FF, 16, (1, 0, 0)).mask(glow=1.0) + lathe([(0.25, 0), (0.25, 0.08), (0.16, 0.1), (0, 0.1)], 16, 0xFF4FC0, axis='x').at(0.6, -0.1, 0)
    return (b + c.mirror()).ao(0.3).mask(gloss=0.9)


@model
def hat_chef():
    return (lathe([(0.4, 0.0), (0.42, 0.02), (0.42, 0.3), (0.4, 0.32)], 22, 0xFFFFFF) + blob([E((0, 0.46, 0), (0.44, 0.28, 0.44), 0xFFFFFF)] + [E((math.cos(a) * 0.34, 0.5, math.sin(a) * 0.34), 0.2, 0xFFFFFF) for a in np.arange(7) * 2 * np.pi / 7] + [E((0, 0.72, 0), (0.3, 0.16, 0.3), 0xFFFFFF)], 0.03, 20) + lathe([(0.425, 0.1), (0.425, 0.17)], 22, 0xE8384A)).ao(0.9).mask(gloss=0.25)


@model
def hat_santa():
    t = tube([(0, 0.0, 0), (0, 0.2, -0.02), (0.02, 0.4, -0.05), (0.09, 0.57, -0.09), (0.2, 0.68, -0.115), (0.33, 0.715, -0.12), (0.45, 0.66, -0.11), (0.53, 0.54, -0.1)], [0.46, 0.41, 0.32, 0.24, 0.175, 0.125, 0.085, 0.05], 0xE8283A, 16, caps=False); f = Mesh.join([ball((math.cos(a) * 0.45, 0.03, math.sin(a) * 0.45), 0.125, 0xFFFFFF, 1) for a in np.arange(15) * 2 * np.pi / 15])
    return (t + f + ball((0.55, 0.48, -0.1), 0.14, 0xFFFFFF, 2)).ao(0.5).mask(gloss=0.3)


@model
def hat_halo(): return (tube([(math.cos(a) * 0.46, 0.52 + 0.04 * math.sin(a * 2), math.sin(a) * 0.46) for a in np.linspace(0, 2 * np.pi, 33)], 0.075, 0xFFE24A, 10, caps=False).mask(glow=1.0) + Mesh.join([petal((s * 0.5, 0.0, -0.2), (s, 0.9 - i * 0.45, -0.2), 0.5 - i * 0.08, 0.19, 0xFFFFFF, 0xEAF4FF, 0.16) for s in (-1, 1) for i in range(3)])).mask(gloss=0.8)


@model
def hat_pirate():
    a = np.linspace(0, 2 * np.pi, 37); rs, ys = [], []
    b = Mesh.join([]);
    def f(u, v): q = u * 2 * np.pi; r = 0.36 + v * (0.34 + 0.1 * np.abs(np.cos(q))); return np.column_stack([np.cos(q) * r, 0.02 + v * v * (0.52 * np.abs(np.sin(q)) ** 1.2 + 0.04), np.sin(q) * r * 0.92])
    br = sheet(f, 41, 6, 0x2A2436); ed = tube([f(np.array([u]), np.array([1.0]))[0] for u in np.linspace(0, 1, 41)], 0.028, 0xFFC83A, 5, caps=False); cr = lathe([(0.38, 0.0), (0.36, 0.26), (0.24, 0.42), (0, 0.47)], 20, 0x342C48, hard=False)
    sk = (ball((0, 0.34, 0.66), (0.12, 0.11, 0.05), 0xFFFFFF, 2) + rbox((0, 0.24, 0.665), (0.12, 0.07, 0.06), 0.02, 0xFFFFFF) + ball((0.045, 0.34, 0.71), 0.03, 0x1A1624, 1).mirror() + tube([(-0.17, 0.2, 0.64), (0.17, 0.44, 0.66)], 0.022, 0xFFFFFF, 5) + tube([(0.17, 0.2, 0.64), (-0.17, 0.44, 0.66)], 0.022, 0xFFFFFF, 5)); return (br + ed + cr + sk).mask(gloss=0.5)


@model
def hat_wizard():
    t = tube([(0, 0.02, 0), (0.0, 0.4, -0.02), (0.03, 0.75, -0.05), (0.12, 1.02, -0.02), (0.28, 1.15, 0.03)], [0.4, 0.29, 0.18, 0.1, 0.02], 0x4A3AD0, 16, caps=False); st = lambda x, y, z, s, n: slab([(math.sin(i * math.pi / 5) * (s if i % 2 == 0 else s * 0.42), math.cos(i * math.pi / 5) * (s if i % 2 == 0 else s * 0.42)) for i in range(10)], 0.03, 0xFFE24A).mat(look(n)).at(x, y, z).mask(glow=0.5)
    return (brim(0.36, 0.72, 0, 0.05, 0x3A2AB0, 26, -0.05) + t + lathe([(0.405, 0.05), (0.37, 0.16)], 22, 0xFFC83A) + st(0.05, 0.36, 0.32, 0.1, (0.1, 0.3, 1)) + st(-0.17, 0.55, 0.2, 0.07, (-0.6, 0.3, 0.8)) + st(0.2, 0.62, 0.12, 0.06, (0.8, 0.3, 0.6)) + st(0.28, 0.25, 0.27, 0.06, (0.8, 0.3, 0.8))).ao(0.4).mask(gloss=0.6)


@model
def hat_cowboy():
    def f(u, v): q = u * 2 * np.pi; r = 0.34 + v * 0.42; return np.column_stack([np.cos(q) * r * 0.95, 0.03 + v ** 1.6 * 0.26 * np.abs(np.cos(q)) ** 2 - 0.05 * v * np.abs(np.sin(q)), np.sin(q) * r * 1.05])
    cr = blob([E((0.0, 0.2, 0), (0.37, 0.24, 0.4), 0xB0713A), E((0.14, 0.4, 0), (0.2, 0.14, 0.33), 0xB0713A), E((-0.14, 0.4, 0), (0.2, 0.14, 0.33), 0xB0713A)], 0.05, 20); cr.T = cr.T[(cr.P[cr.T][:, :, 1] > -0.02).all(1)]
    return (sheet(f, 37, 6, 0xB0713A) + cr + tube([(math.cos(a) * 0.4, 0.1, math.sin(a) * 0.42) for a in np.linspace(0, 2 * np.pi, 25)], 0.035, 0x5A3418, 6, caps=False) + slab([(math.sin(i * math.pi / 5) * (0.11 if i % 2 == 0 else 0.05), math.cos(i * math.pi / 5) * (0.11 if i % 2 == 0 else 0.05)) for i in range(10)], 0.04, 0xFFD23C).at(0, 0.17, 0.44)).ao(0.4).mask(gloss=0.4)


@model
def hat_cat():
    e = cone((0.32, -0.02, 0), (0.46, 0.5, 0), 0.23, 0.03, 0x2A2A3C, 10, 0x3A3A54, caps=False).scale(1, 1, 0.55) + cone((0.325, 0.02, 0.06), (0.44, 0.4, 0.05), 0.15, 0.02, 0xFF9AC0, 9, caps=False).scale(1, 1, 0.55).at(0, 0, 0.03)
    return (e.mirror() + tube([(math.cos(a) * 0.5, math.sin(a) * 0.36 - 0.18, 0) for a in np.linspace(0.3, math.pi - 0.3, 13)], 0.04, 0xFF4FA0, 7) + ball((0.0, 0.2, 0.05), 0.08, 0xFFC83A, 2)).mask(gloss=0.6)


@model
def hat_cone():
    return (rbox((0, 0.03, 0), (0.95, 0.08, 0.95), 0.04, 0xFF6A1F) + lathe([(0.36, 0.07), (0.27, 0.32)], 20, 0xFF6A1F) + lathe([(0.27, 0.32), (0.19, 0.54)], 20, 0xFFFFFF) + lathe([(0.19, 0.54), (0.14, 0.68)], 20, 0xFF6A1F) + lathe([(0.14, 0.68), (0.095, 0.8)], 20, 0xFFFFFF) + lathe([(0.095, 0.8), (0.05, 0.94), (0, 0.95)], 20, 0xFF6A1F, hard=False)).mask(gloss=0.7)


@model
def hat_mushroom():
    c = lathe([(0.3, 0.02), (0.6, 0.0), (0.62, 0.12), (0.5, 0.38), (0.27, 0.54), (0, 0.6)], 24, 0xF0364A, hard=False); return (c + Mesh.join([ball(np.array(q) * [0.575, 0.57, 0.575] + [0, 0.02, 0], s, 0xFFFFFF, 1) for q, s in (((0, 0.98, 0.1), 0.12), ((0.7, 0.55, 0.45), 0.12), ((-0.65, 0.6, 0.45), 0.11), ((0.05, 0.5, 0.86), 0.1), ((0.6, 0.55, -0.6), 0.11), ((-0.6, 0.5, -0.62), 0.12), ((0.1, 0.6, -0.8), 0.1), ((0.97, 0.22, 0.0), 0.08), ((-0.95, 0.25, 0.05), 0.09))])).ao(0.3).mask(gloss=0.8)


@model
def hat_ufo():
    return (lathe([(0, 0.18), (0.3, 0.17), (0.6, 0.28), (0.62, 0.32), (0.54, 0.38), (0.26, 0.42)], 24, 0xB8C4D8, hard=False) + ball((0, 0.42, 0), (0.27, 0.24, 0.27), 0x7CF4FF, 2).mask(glow=0.35) + Mesh.join([ball((math.cos(a) * 0.54, 0.375, math.sin(a) * 0.54), 0.055, [0xFF5A7A, 0xFFE24A, 0x5CFF9A][i % 3], 1) for i, a in enumerate(np.arange(9) * 2 * np.pi / 9)]).mask(glow=1.0) + ball((0, 0.44, 0), (0.11, 0.13, 0.11), 0x7CFF5A, 1)).mask(gloss=1.0)
