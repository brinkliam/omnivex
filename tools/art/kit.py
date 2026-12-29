"""Building kit. Buildings use world units, base at y = 0, centred on x/z, and face -z (toward the camera).
The camera always looks north from above, so detail goes on roofs, fronts (-z) and sides; backs stay plain."""
from omxart import *


def quads(cs, n, hw, hh, top, bot=None, glow=0.0, gloss=0.35, paint=0.0, up=(0, 1, 0)):
    """Many flat rectangles facing n. cs (k,3) centres; top/bot colours (single or per quad); glow single or per quad."""
    cs = np.atleast_2d(np.array(cs, F)); k = len(cs); n = np.array(n, F); n /= np.linalg.norm(n)
    u = np.array(up, F); r = np.cross(u, n); r /= np.linalg.norm(r); u = np.cross(n, r)
    hw = np.ones(k) * np.array(hw, F); hh = np.ones(k) * np.array(hh, F)
    P = np.stack([cs - r * hw[:, None] - u * hh[:, None], cs + r * hw[:, None] - u * hh[:, None], cs + r * hw[:, None] + u * hh[:, None], cs - r * hw[:, None] + u * hh[:, None]], 1).reshape(-1, 3)
    b = np.arange(k)[:, None] * 4; T = np.concatenate([b + [0, 1, 2], b + [0, 2, 3]])
    m = Mesh(P, np.tile(n, (4 * k, 1)), T)
    t = np.array(top, F) if isinstance(top, np.ndarray) and np.ndim(top) == 2 else np.tile(rgb(top), (k, 1))
    bt = t if bot is None else (np.array(bot, F) if isinstance(bot, np.ndarray) and np.ndim(bot) == 2 else np.tile(rgb(bot), (k, 1)))
    m.C[:, :3] = np.stack([bt, bt, t, t], 1).reshape(-1, 3); m.A[:, 1] = np.repeat(np.ones(k) * np.array(glow, F), 4); m.A[:, 2] = gloss; m.A[:, 0] = paint
    return m.fix()


def gbox(c, s, col, top=None, n=(2, 3, 2), taper=1.0, shade=0.22, bottom=False):
    """Box with subdivided walls so gradients and baked shade read smoothly. Walls darken toward the ground."""
    c = np.array(c, F); s = np.array(s, F); h = s / 2; out = []
    for ax, sg in ((0, -1), (0, 1), (2, -1), (2, 1), (1, 1)) + (((1, -1),) if bottom else ()):
        u, v = {0: (2, 1), 2: (0, 1), 1: (0, 2)}[ax]; nu, nv = n[u] + 1, n[v] + 1
        U, V = np.meshgrid(np.linspace(-1, 1, nu), np.linspace(-1, 1, nv)); P = np.zeros((U.size, 3)); P[:, u] = U.ravel() * h[u]; P[:, v] = V.ravel() * h[v]; P[:, ax] = sg * h[ax]
        N = np.zeros_like(P); N[:, ax] = sg; m = Mesh(P, N, __import__('omxart')._grid_tris(nu, nv)).col(top if (ax == 1 and top is not None) else col); out.append(m)
    m = Mesh.join(out)
    if taper != 1.0: t = (m.P[:, 1] + h[1]) / s[1]; k = 1 + (taper - 1) * t; m.P[:, 0] *= k; m.P[:, 2] *= k
    if shade: t = np.clip((m.P[:, 1] + h[1]) / s[1], 0, 1); w = np.abs(m.N[:, 1]) < 0.5; m.C[w, :3] *= (1 - shade * (1 - t[w]) ** 1.5)[:, None]
    m.P += c; return m.fix()


SKY, DEEP, WARM = 0xA6DCFF, 0x2F5F92, 0xFFE08A


def windows(w, d, y0, y1, nx, nz, ny, ww, wh, seed=0, lit=0.35, frame=0xFFFFFF, cx=0.0, cz=0.0, faces='fs', off=0.05, fr=0.09, sill=None, litcols=(0xFFE08A, 0xFFC86A, 0xFFF0B8), glass=(SKY, DEEP), skip=None, glowk=0.85, span=1.0):
    """Framed windows on the front (f), sides (s) and back (b)."""
    rs = np.random.RandomState(seed); out = []; ys = np.linspace(y0, y1, ny * 2 + 1)[1::2]
    def wall(cs, n):
        cs = [c for c in cs if skip is None or not skip(*c)]
        if not cs: return
        cs = np.array(cs); n = np.array(n, F); k = len(cs)
        if frame is not None: out.append(quads(cs + n * off * 0.5, n, ww / 2 + fr, wh / 2 + fr, frame))
        L = rs.rand(k) < lit; lc = np.stack([rgb(litcols[i]) for i in rs.randint(0, len(litcols), k)]); t = np.where(L[:, None], lc, rgb(glass[0]) * (0.85 + 0.2 * rs.rand(k))[:, None]); b = np.where(L[:, None], lc * 0.92, rgb(glass[1]))
        out.append(quads(cs + n * off, n, ww / 2, wh / 2, np.clip(t, 0, 1), np.clip(b, 0, 1), glow=L * glowk, gloss=0.95))
        if sill is not None: s = cs.copy(); s[:, 1] -= wh / 2 + fr; out.extend([box(q + n * off * 1.6, np.where(np.abs(n) > 0.5, off * 4, ww + fr * 3), sill) if False else box(q + n * off * 1.4, (ww + fr * 3 if abs(n[2]) > 0.5 else off * 3.2, fr * 1.3, off * 3.2 if abs(n[2]) > 0.5 else ww + fr * 3), sill) for q in s])
    xs = np.linspace(-w / 2, w / 2, nx * 2 + 1)[1::2] * span + cx if nx else []; zs = np.linspace(-d / 2, d / 2, nz * 2 + 1)[1::2] * span + cz if nz else []
    if 'f' in faces and nx: wall([(x, y, cz - d / 2) for y in ys for x in xs], (0, 0, -1))
    if 'b' in faces and nx: wall([(x, y, cz + d / 2) for y in ys for x in xs], (0, 0, 1))
    if 's' in faces and nz: wall([(cx - w / 2, y, z) for y in ys for z in zs], (-1, 0, 0)); wall([(cx + w / 2, y, z) for y in ys for z in zs], (1, 0, 0))
    return Mesh.join(out)


def bands(w, d, y0, y1, ny, h, seed=0, lit=0.4, cx=0.0, cz=0.0, off=0.05, glass=(SKY, DEEP), cells=6, litcols=(0xFFE08A, 0xFFF0B8), faces='fsb', glowk=0.8):
    """Ribbon windows for towers: a strip per floor cut into cells, some lit."""
    rs = np.random.RandomState(seed); out = []; ys = np.linspace(y0, y1, ny * 2 + 1)[1::2]
    def wall(o, r, n, L):
        n = np.array(n, F); k = cells; cw = L / k; cs = np.array([o + r * ((i + 0.5) * cw - L / 2) + np.array([0, y, 0]) + n * off for y in ys for i in range(k)]); q = len(cs); on = rs.rand(q) < lit
        lc = np.stack([rgb(litcols[i]) for i in rs.randint(0, len(litcols), q)]); g = (0.8 + 0.28 * rs.rand(q))[:, None]
        out.append(quads(cs, n, cw / 2 - 0.045, h / 2, np.clip(np.where(on[:, None], lc, rgb(glass[0]) * g), 0, 1), np.clip(np.where(on[:, None], lc * 0.9, rgb(glass[1]) * g), 0, 1), glow=on * glowk, gloss=1.0))
    c = np.array([cx, 0, cz], F)
    if 'f' in faces: wall(c + [0, 0, -d / 2], np.array([1.0, 0, 0]), (0, 0, -1), w * 0.94)
    if 'b' in faces: wall(c + [0, 0, d / 2], np.array([1.0, 0, 0]), (0, 0, 1), w * 0.94)
    if 's' in faces: wall(c + [-w / 2, 0, 0], np.array([0, 0, 1.0]), (-1, 0, 0), d * 0.94); wall(c + [w / 2, 0, 0], np.array([0, 0, 1.0]), (1, 0, 0), d * 0.94)
    return Mesh.join(out)


def gable(c, w, d, h, over=0.5, col=0xD8543C, rows=6, wall=0xFFFFFF, along='x', trim=0xFFFFFF, thick=0.16, paint=0.0):
    """Tiled gable roof. Ridge runs along x (slopes face front and back) or z. c = middle of the wall top."""
    L, D = (w, d) if along == 'x' else (d, w); run = D / 2 + over; ang = math.degrees(math.atan2(h, D / 2)); sl = math.hypot(run, h * run / (D / 2)); P = []
    for s in (-1, 1):
        for i in range(rows):
            t = (i + 0.5) / rows; shade = 0.93 + 0.1 * ((i * 7) % 3) / 2; b = rbox((0, 0, 0), (L + over * 2, thick, sl / rows * 1.16), min(0.05, thick * 0.4), np.clip(rgb(col) * shade, 0, 1)).rot(s * (ang - 3), 0, 0)
            P.append(b.at(0, h - h * run / (D / 2) * t + 0.06, s * run * t).mask(paint=paint))
    P.append(tube([(-L / 2 - over, h + 0.12, 0), (L / 2 + over, h + 0.12, 0)], 0.17, np.clip(rgb(col) * 1.12, 0, 1), 7).mask(paint=paint))
    for s in (-1, 1):
        tri = np.array([[s * L / 2, 0, -D / 2], [s * L / 2, 0, D / 2], [s * L / 2, h, 0]]); P.append(Mesh(tri, np.tile([s, 0, 0.0], (3, 1)), [(0, 1, 2)]).col(wall).fix())
        for q in (-1, 1): P.append(tube([(s * (L / 2 + over), h * (1 - run / (D / 2)) - 0.02, q * run), (s * (L / 2 + over), h + 0.02, 0)], 0.09, trim, 5, caps=False))
    m = Mesh.join(P)
    if along != 'x': m = m.rot(0, 90, 0)
    return m.at(*c)


def hip(c, w, d, h, over=0.5, col=0xD8543C, rows=5, ridge=0.35, paint=0.0):
    """Four-sided stepped roof (pagoda-like rows of tiles)."""
    P = []; r0 = rgb(col)
    for i in range(rows):
        t0 = i / rows; t = (i + 0.5) / rows; k = 1 - t0 * (1 - ridge); a, b = (w + 2 * over) * k, (d + 2 * over) * max(k - ridge * 0.6 * t0, 0.06)
        P.append(rbox((0, h * t, 0), (a, h / rows * 1.05, b), 0.05, np.clip(r0 * (0.92 + 0.1 * (i % 2)), 0, 1), taper=(1 - (1 - ridge) / rows * 0.85 / k, 1 - 1.1 / rows / max(k, 0.2))).mask(paint=paint))
    return Mesh.join(P).at(*c)


def door(c, w=1.0, h=1.9, col=0xE8503A, frame=0xFFFFFF, knob=0xFFD23C, glass=True, n=(0, 0, -1)):
    c = np.array(c, F); n = np.array(n, F); m = quads([c + [0, h / 2 + 0.05, 0] + n * 0.03], n, w / 2 + 0.13, h / 2 + 0.1, frame) + quads([c + [0, h / 2, 0] + n * 0.06], n, w / 2, h / 2, col, mix(col, 0x000000, 0.18))
    if glass: m = m + quads([c + [0, h * 0.74, 0] + n * 0.09], n, w * 0.3, h * 0.14, SKY, DEEP, gloss=1.0)
    r = np.cross([0, 1, 0], n); return m + ball(c + r * w * 0.34 + [0, h * 0.46, 0] + n * 0.1, 0.06, knob, 1)


def awning(c, w, dep, h, a, b, n=7, sg=-1):
    """Striped shop awning; c = middle of its top edge on the front wall."""
    P = []; c = np.array(c, F)
    for i in range(n):
        x = (i + 0.5) / n * w - w / 2; P.append(Mesh([[x - w / n / 2, 0, 0], [x + w / n / 2, 0, 0], [x + w / n / 2, -h, sg * dep], [x - w / n / 2, -h, sg * dep]], np.tile(np.array([0, dep, sg * h]) / math.hypot(dep, h), (4, 1)), [(0, 1, 2), (0, 2, 3)]).col(a if i % 2 == 0 else b).fix())
        P.append(ball((x, -h, sg * dep), (w / n / 2, 0.16, 0.06), a if i % 2 == 0 else b, 1))
    for s in (-1, 1): P.append(Mesh([[s * w / 2, 0, 0], [s * w / 2, -h, sg * dep], [s * w / 2, -h, 0]], np.tile([s, 0, 0.0], (3, 1)), [(0, 1, 2)]).col(a).fix())
    return Mesh.join(P).at(*c)


def chimney(c, h=1.6, col=0xB5573F, s=0.75): c = np.array(c, F); return gbox(c + [0, h / 2, 0], (s, h, s), col, n=(1, 1, 1), shade=0.1) + rbox(c + [0, h, 0], (s * 1.3, 0.22, s * 1.3), 0.04, 0xE8DCCB) + box(c + [0, h + 0.13, 0], (s * 0.65, 0.08, s * 0.65), 0x3A2A30)


def ac(c, s=1.0, col=0xDDE4EC): c = np.array(c, F); return rbox(c + [0, 0.35 * s, 0], (1.3 * s, 0.7 * s, 1.0 * s), 0.06, col) + disc(c + [0, 0.71 * s, 0], 0.4 * s, 0x5A6478, 12) + Mesh.join([box(c + [0, 0.73 * s, 0], (0.74 * s, 0.02, 0.09 * s), 0xB8C2D0).at(0, 0, 0) for _ in (0,)]) + quads([c + [0, 0.35 * s, -0.52 * s]], (0, 0, -1), 0.5 * s, 0.2 * s, 0x8A96A8)


def parapet(w, d, y, h=0.5, t=0.3, col=0xE8E2D8, cx=0.0, cz=0.0): return Mesh.join([rbox((cx, y + h / 2, cz + s * (d / 2 - t / 2)), (w, h, t), 0.05, col) for s in (-1, 1)] + [rbox((cx + s * (w / 2 - t / 2), y + h / 2, cz), (t, h, d - 2 * t), 0.05, col) for s in (-1, 1)])


def watertank(c, r=1.0, h=1.8, col=0xB8743A): c = np.array(c, F); return Mesh.join([tube([c + [sx * r * 0.65, 0, sz * r * 0.65], c + [sx * r * 0.6, h * 0.5, sz * r * 0.6]], 0.07, 0x4A4452, 5) for sx in (-1, 1) for sz in (-1, 1)]) + lathe([(0, 0), (r, 0), (r, h), (r * 1.12, h), (0, h * 1.45)], 14, cols=[col, col, 0x8A5228, 0xD8543C]).tint(0x8A5228, lambda p, n: (np.abs(np.sin(p[:, 1] * 5)) > 0.93) * 0.6).at(*(c + [0, h * 0.45, 0]))


def helipad(c, r=2.2): c = np.array(c, F); return lathe([(r, 0), (r, 0.14), (0, 0.14)], 26, 0x59627A).at(*c) + lathe([(r * 0.86, 0.17), (r * 0.74, 0.17)], 26, 0xFFFFFF).at(*c) + Mesh.join([box(c + [x * r * 0.27, 0.17, 0], (r * 0.13, 0.03, r * 0.8), 0xFFD23C) for x in (-1, 1)] + [box(c + [0, 0.17, 0], (r * 0.5, 0.03, r * 0.13), 0xFFD23C)])


def starpts(r, k=0.42, n=5): return [(math.sin(i * math.pi / n) * (r if i % 2 == 0 else r * k), math.cos(i * math.pi / n) * (r if i % 2 == 0 else r * k)) for i in range(2 * n)]


def lit_sign(c, w, h, col, glow=0.9, border=0xFFFFFF, tilt=0): return (rbox((0, 0, 0), (w, h, 0.25), 0.08, border) + rbox((0, 0, -0.06), (w - 0.25, h - 0.25, 0.25), 0.06, col).mask(glow=glow)).rot(tilt, 0, 0).at(*c)


FONT = {'A': "010101111101101", 'B': "110101110101110", 'C': "011100100100011", 'D': "110101101101110", 'E': "111100110100111", 'F': "111100110100100", 'G': "011100101101011", 'H': "101101111101101", 'I': "111010010010111", 'K': "101101110101101", 'L': "100100100100111", 'M': "101111111101101", 'N': "110101101101101", 'O': "010101101101010", 'P': "110101110100100", 'R': "110101110101101", 'S': "011100010001110", 'T': "111010010010010", 'U': "101101101101111", 'V': "101101101101010", 'X': "101101010101101", 'Y': "101101010010010", 'Z': "111001010100111", ' ': "0" * 15, '!': "010010010000010", '4': "101101111001001", '7': "111001010010010", '2': "110001010100111"}


def text(s, c, px, col, n=(0, 0, -1), up=(0, 1, 0), glow=0.8, off=0.0):
    """Chunky pixel lettering made of small squares, centred on c."""
    n = np.array(n, F); n /= np.linalg.norm(n); u = np.array(up, F); r = np.cross(u, n); r /= np.linalg.norm(r); u = np.cross(n, r); cs = []; W = len(s) * 4 - 1
    # letters read left to right as seen by someone looking at the face
    for i, ch in enumerate(s):
        g = FONT[ch]
        for j, b in enumerate(g):
            if b == '1': x = i * 4 + j % 3 - (W - 1) / 2; y = 2 - j // 3; cs.append(np.array(c, F) - r * x * px + u * y * px + n * off)
    return quads(cs, n, px * 0.5, px * 0.5, col, glow=glow, up=up)
