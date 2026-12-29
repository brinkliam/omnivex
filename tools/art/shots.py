"""Things that fly at you or fall on you. Diameter about 1, nose along +z."""
from omxart import *
from bosses import rock, star, RK

M = {}


def model(f):
    M[f.__name__] = f
    return f


@model
def shot_spore():
    """The Matriarch's angry spiky seed."""
    m = ball((0, 0, 0), 0.34, 0xFF2F6B, 2).tint(0xFF9A5A, lambda p, n: smooth(0.05, 0.34, p[:, 1])).mask(glow=0.45)
    return (m + Mesh.join([cone(q * 0.28, q * 0.54, 0.085, 0.008, 0xFF2F6B, 6, 0xFFE58A, caps=False) for q in fib(16)]).mask(glow=0.6)).mask(gloss=1.0)


@model
def shot_acid():
    """The player's acid: a wobbling lime drop with a tail."""
    m = blob([E((0, 0, 0.12), (0.34, 0.32, 0.34), 0x9CFF3A), E((0.03, 0.05, -0.2), (0.19, 0.18, 0.22), 0x7AF02A), E((-0.05, 0.0, -0.44), (0.1, 0.1, 0.13), 0x5AD01A)], 0.1, 16)
    return (m.tint(0xE8FFB0, lambda p, n: smooth(0.14, 0.34, p[:, 1])).mask(glow=0.4) + Mesh.join([ball((x, y, z), r, 0xF4FFD8, 1).mask(glow=0.7) for x, y, z, r in ((0.17, 0.17, 0.24, 0.05), (-0.16, 0.2, 0.05, 0.035), (0.06, 0.28, 0.16, 0.03))])).mask(gloss=1.0)


@model
def shot_bullet():
    return (lathe([(0.0, -0.5), (0.16, -0.36), (0.2, 0.1), (0.13, 0.36), (0.0, 0.5)], 10, 0xFFD24A, cols=[0xFF6A1A, 0xFF9A2A, 0xFFD24A, 0xFFF3B0, 0xFFFFFF], hard=False).rot(90, 0, 0)).mask(glow=1.0)


@model
def shot_bolt():
    """Railspine slug: a bright blue dart."""
    m = lathe([(0.0, -0.4), (0.15, -0.3), (0.17, 0.05), (0.0, 0.62)], 8, 0x8AE8FF, cols=[0x3A8AFF, 0x5AC4FF, 0xBFF4FF, 0xFFFFFF]).rot(90, 0, 0)
    return m.mask(glow=1.0) + Mesh.join([slab([(0.1, -0.42), (0.36, -0.52), (0.1, -0.02)], 0.04, 0x5AC4FF, 0.2).rot(90, 0, 0).rot(0, 0, a) for a in (0, 90, 180, 270)]).mask(glow=0.8)


@model
def shot_shell():
    """A fat cartoon bomb with fins and a shark grin."""
    b = lathe([(0.0, -0.42), (0.16, -0.36), (0.31, -0.08), (0.32, 0.12), (0.2, 0.4), (0.0, 0.52)], 18, 0x3A4048, cols=[0x3A4048, 0x3A4048, 0x4A525E, 0x4A525E, 0xFF4A2A, 0xFFB03A], hard=False).rot(90, 0, 0)
    f = Mesh.join([slab([(0.1, -0.56), (0.34, -0.6), (0.32, -0.32), (0.12, -0.18)], 0.05, 0xFFC21F, 0.2).rot(90, 0, 0).rot(0, 0, a) for a in (45, 135, 225, 315)])
    band = tube([(math.cos(a) * 0.325, math.sin(a) * 0.325, 0.02) for a in np.linspace(0, 2 * np.pi, 19)], 0.035, 0xFFC21F, 6, caps=False)
    return (b + f + band).ao(0.5).mask(gloss=0.9)


@model
def shot_lava():
    return rock([E((0, 0, 0), (0.42, 0.38, 0.44), RK), E((0.14, 0.14, -0.12), (0.26, 0.26, 0.26), RK)], 0.08, 18, 21, scale=2.6, crack=0.07, amp=0.09).mask(gloss=0.4)


@model
def shot_shard():
    """A falling star-crystal."""
    P = [lathe([(0.0, -0.5), (0.2, -0.1), (0.13, 0.25), (0.0, 0.55)], 6, 0xC9B0FF, cols=[0x7A5AF0, 0x9CC8FF, 0xE8FCFF, 0xFFFFFF]).flat().rot(90, 0, 0)]
    for a in range(4): P.append(lathe([(0.0, -0.05), (0.09, 0.1), (0.0, 0.46)], 5, 0x9CF4FF, cols=[0x7A5AF0, 0x9CC8FF, 0xFFFFFF]).flat().rot(62, 0, 0).at(0, 0, 0).rot(0, 0, 45 + a * 90))
    return Mesh.join(P).mask(glow=0.55, gloss=1.0)
