"""The app icon: your creature biting into a planet, on a bright burst. One picture for the phone, the store and the browser tab.

  python appicon.py look <out.png>     variants side by side, plus the way they read at phone size
  python appicon.py                    writes the finished set (full, Android foreground and background, Play Store, browser tab, loading page)
"""
import os, sys
import icons as I
from omxart import *

HINGE = {0: (-0.10, 0.02), 1: (-0.08, 0.05), 2: (-0.06, 0.10), 3: (0.02, 0.16), 4: (-0.04, 0.16), 5: (-0.06, 0.14)}      # same as hero.py


_fine = {}
def fine(form):
    """The game's own creature, sculpted again at twice the detail: big pictures show every facet."""
    if form not in _fine:
        import hero as H
        keep = H.blob, H.tooth, H.spike, H.eye, H.ball
        H.blob = lambda parts, k=0.05, res=24, **q: keep[0](parts, k, int(res * 2), **q); H.tooth = lambda *a, **q: keep[1](*a, **{**q, 'sides': 14}); H.spike = lambda a, b, r, sides=7, bend=None, segs=3: keep[2](a, b, r, 18, bend, segs + 4)
        H.eye = lambda *a, **q: keep[3](*a, **{**q, 'sides': 48}); H.ball = lambda c=(0, 0, 0), r=0.5, col=0xFFFFFF, sub=2: keep[4](c, r, col, sub + 2)
        try: _fine[form] = H.M[f'hero{form}'](), H.M['hero_eye'](), H.M['hero_lid']()
        finally: H.blob, H.tooth, H.spike, H.eye, H.ball = keep
    return tuple(m.copy() for m in _fine[form])


def dye(m, a, b):
    """Bake the two paint colours in, so differently painted things can share one picture."""
    m.C[:, :3] = np.clip(m.C[:, :3] * (1 + (rgb(a) - 1) * m.A[:, :1]) * (1 + (rgb(b) - 1) * m.C[:, 3:4]), 0, 1); m.A[:, 0] = 0; m.C[:, 3] = 0; return m


def gape(m, angle, hinge):
    """Open the jaw the way the shader does it."""
    t = angle * m.W[:, 3]; c, s = np.cos(t), np.sin(t)
    for q, o in ((m.P, hinge), (m.N, (0, 0))): y, z = q[:, 1] - o[0], q[:, 2] - o[1]; q[:, 1], q[:, 2] = o[0] + y * c - z * s, o[1] + y * s + z * c
    return m


def scene(form=2, jaw=0.62, planet=0.21, at=(0, 0.0, 0.66), spin=(22, 118, 12), a=I.HERO, b=I.ORANGE, eye=1.0, up=0.0, wide=0.0, to=None, lids=(-44, 20)):
    """eye: how much bigger the eyes are than in the game (small icons need big eyes); to: where they look; lids: how open, how cheeky."""
    import hero as H
    h, e, l = fine(form); c, r, d = I.EYES[form]; h = h + H.eyes(e, l, (c[0] + wide, c[1] + up, c[2]), r * eye, to or d, *lids)
    h = dye(gape(h, jaw, HINGE[form]), a, b)
    if planet: import space_props as SP; h = h + dye(SP.earth(6, clouds=False).rot(*spin).scale(planet * 2).at(*at), 0xFFFFFF, 0xFFFFFF)
    return h.fix()


def burst(n, inner=0xFF6AD0, mid=0xB03AF0, outer=0x4A1FB8, ray=0xFFD84A, rays=14, turn=0.12, cy=0.52, strength=0.34, span=1.0):
    """Colour glowing from the middle, with sun rays."""
    y, x = np.mgrid[0:n, 0:n] / (n - 1.0); dx, dy = (x - 0.5) * span, (y - 0.5) * span + 0.5 - cy; r = np.hypot(dx, dy) * 1.42; an = np.arctan2(dy, dx)
    c = rgb(inner) + (rgb(mid) - rgb(inner)) * smooth(0.10, 0.62, r)[..., None]; c = c + (rgb(outer) - c) * smooth(0.55, 1.05, r)[..., None]
    w = np.cos((an + turn) * rays); soft = np.clip(0.02 + 6.0 / (n * np.maximum(r, 0.02)), 0.02, 1) * 6; k = smooth(-soft, soft, w) * strength * (1 - 0.55 * smooth(0.2, 1.0, r)); return c + (rgb(ray) - c) * k[..., None]


def over(bg, im, x=0, y=0, k=1.0):
    h, w = im.shape[:2]; H, W = bg.shape[:2]; x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h); s = im[y0 - y:y1 - y, x0 - x:x1 - x]; al = s[..., 3:] * k; bg[y0:y1, x0:x1] = bg[y0:y1, x0:x1] * (1 - al) + s[..., :3] * al; return bg


def shrink(im, n):
    """Area average to n x n."""
    f = im.shape[0] / n
    if abs(f - round(f)) > 1e-6: m = int(np.lcm(im.shape[0], n)); im = np.repeat(np.repeat(im, m // im.shape[0], 0), m // im.shape[1], 1); f = m / n
    f = int(round(f)); return im.reshape(n, f, n, f, -1).mean((1, 3))


def cutout(m, n, yaw, pitch, edge=0.022, fov=26):
    """The creature with its ink edge, filling an n x n picture."""
    e = edge * n; c, R, zoom = I.fit(m, yaw, pitch, fov); inner = int(n - 2 * (e + 0.008 * n)); inner -= inner % 2
    im = render(m, inner, inner, yaw=yaw, pitch=pitch, fov=fov, zoom=zoom, center=c, radius=R, ss=2, sun=(-0.35, 0.85, -0.75), sky=0xC8E0FF, ground=0x8A6A90, rim=0xF0F8FF)
    g = (im[..., :3] @ np.array([0.30, 0.59, 0.11]))[..., None]; im[..., :3] = np.clip(g + (im[..., :3] - g) * 1.32, 0, 1); im[..., :3] *= 0.90 + 0.10 * im[..., :3]
    o = (n - inner) // 2; P = np.zeros((n, n, 3)); A = np.zeros((n, n)); P[o:o + inner, o:o + inner] = im[..., :3] * im[..., 3:]; A[o:o + inner, o:o + inner] = im[..., 3]
    g = I.grow(A, e) if e < 14 else shrink_grow(A, e); P += rgb(I.INK) * (g * (1 - A))[..., None]; A = A + g * (1 - A)
    return np.concatenate([np.where(A[..., None] > 1e-4, P / np.maximum(A[..., None], 1e-4), rgb(I.INK)), A[..., None]], -1)


def shrink_grow(a, r):
    """The same edge for big pictures: grown at quarter size, smoothed back up."""
    n = a.shape[0]; f = 4; m = -(-n // f) * f; q = np.pad(a, ((0, m - n), (0, m - n))).reshape(m // f, f, m // f, f).max((1, 3)); g = I.grow(q, r / f - 0.5); i = (np.arange(n) + 0.5) / f - 0.5; j = np.clip(np.floor(i).astype(int), 0, m // f - 2); t = np.clip(i - j, 0, 1)
    row = g[j] * (1 - t)[:, None] + g[j + 1] * t[:, None]; g = row[:, j] * (1 - t) + row[:, j + 1] * t; return np.clip((g - 0.5) * 3 + 0.5, 0, 1)


VIOLET = dict(inner=0xFF7AE0, mid=0xA63CF0, outer=0x4322B8, ray=0xFFC0F4, strength=0.42)
SUNNY = dict(inner=0xFFF48A, mid=0xFFC936, outer=0xFF8A22, ray=0xFFFFFF, strength=0.42)
FACE = dict(form=2, jaw=0.50, planet=0.15, at=(0.0, -0.035, 0.66), eye=1.28, up=0.015, wide=0.012, to=(0.05, 0.35, 1))
HELLO = dict(form=2, jaw=0.10, planet=0, eye=1.14, up=0.005, wide=0.005, to=(0.08, 0.40, 1))      # waiting on the web page's loading screen
VIEWS = {      # name: (scene, yaw, pitch, size of the creature in the picture, moved right, moved down, background)
    'icon': (FACE, 188, 4, 1.16, 0.0, 0.05, VIOLET),
    'sunny': (FACE, 188, 4, 1.16, 0.0, 0.05, SUNNY),
}


def picture(v, n):
    s, yaw, pitch, k, dx, dy, back = VIEWS[v]; bg = burst(n, **back); m = int(k * n); m -= m % 2; c = cutout(scene(**s), m, yaw, pitch); x, y = int((n - m) / 2 + dx * n), int((n - m) / 2 + dy * n)
    sh = c.copy(); sh[..., :3] = rgb(0x2A0F78); over(bg, sh, x, y + int(0.03 * n), 0.45); return over(bg, c, x, y)


def save(im, path):
    os.makedirs(os.path.dirname(path), exist_ok=True); png(path, im); print(os.path.relpath(path, I.HERE), im.shape)


def ico(path, pics):
    """A Windows icon file with a PNG for every size."""
    import struct
    blobs = []
    for im in pics: tmp = path + '.tmp.png'; png(tmp, im); blobs.append(open(tmp, 'rb').read()); os.remove(tmp)
    at = 6 + 16 * len(pics); head = struct.pack('<3H', 0, 1, len(pics))
    for im, b in zip(pics, blobs): n = im.shape[0]; head += struct.pack('<4B2H2I', n % 256, n % 256, 0, 0, 1, 32, len(b), at); at += len(b)
    open(path, 'wb').write(head + b''.join(blobs)); print(os.path.relpath(path, I.HERE), [im.shape[0] for im in pics])


def finish(v='icon'):
    root = os.path.join(I.HERE, '..', '..'); brand = os.path.join(root, 'Assets', 'Omnivex', 'Branding'); page = os.path.join(root, 'Assets', 'WebGLTemplates', 'Omnivex')
    full = picture(v, 512); save(full, os.path.join(brand, 'icon_full.png')); save(full, os.path.join(root, 'docs', 'store', 'play_icon_512.png'))
    # Android draws the middle two thirds of a 432 px layer and slides the two layers against each other
    s, yaw, pitch, k, dx, dy, back = VIEWS[v]; n = 432; save(burst(n, span=1.5, **back), os.path.join(brand, 'icon_adaptive_bg.png'))
    m = int(k * n / 1.5); m -= m % 2; c = cutout(scene(**s), m, yaw, pitch); x, y = int((n - m) / 2 + dx * n / 1.5), int((n - m) / 2 + dy * n / 1.5); fg = np.zeros((n, n, 4)); fg[..., :3] = rgb(I.INK)
    a = c[..., 3]; sh = np.zeros((n, n)); sh[y + 9:y + 9 + m, x:x + m] = a[:min(m, n - y - 9)] * 0.45; A = np.zeros((n, n)); A[y:y + m, x:x + m] = a; P = np.zeros((n, n, 3)); P[y:y + m, x:x + m] = c[..., :3] * a[..., None]
    al = A + sh * (1 - A); P += rgb(0x2A0F78) * (sh * (1 - A))[..., None]; fg[..., 3] = al; fg[..., :3] = np.where(al[..., None] > 1e-4, P / np.maximum(al[..., None], 1e-4), rgb(I.INK)); save(fg, os.path.join(brand, 'icon_adaptive_fg.png'))
    save(cutout(scene(**HELLO), 384, 202, 10), os.path.join(page, 'hero.png'))
    save(shrink(picture(v, 540), 180), os.path.join(page, 'touch.png')); r = [shrink(full, 32), shrink(picture(v, 480), 48), shrink(full, 16)]
    ico(os.path.join(page, 'favicon.ico'), [rounded(r[2]), rounded(r[0]), rounded(r[1])])


def rounded(im, k=0.22):
    n = im.shape[0]; q = (np.arange(n) + 0.5) / n - 0.5; X, Y = np.meshgrid(np.abs(q), np.abs(q)); d = np.hypot(np.maximum(X - (0.5 - k), 0), np.maximum(Y - (0.5 - k), 0)) - k; return np.concatenate([im, np.clip(0.5 - d * n, 0, 1)[..., None]], -1)


if __name__ == '__main__' and len(sys.argv) == 1: finish()
if __name__ == '__main__' and len(sys.argv) > 2 and sys.argv[1] == 'look':
    names = sys.argv[3].split(',') if len(sys.argv) > 3 else list(VIEWS); n = 336; W = n * min(3, len(names)); rows = -(-len(names) // 3); out = np.zeros((rows * (n + 110), W, 3)) + 0.92
    for i, v in enumerate(names):
        p = picture(v, n); x, y = i % 3 * n, i // 3 * (n + 110); out[y + 4:y + n - 4, x + 4:x + n - 4] = p[4:-4, 4:-4]
        for k, q in enumerate((96, 48)): s = shrink(p, q); out[y + n + 6:y + n + 6 + q, x + 10 + k * 110:x + 10 + k * 110 + q] = s
    png(sys.argv[2], out)
