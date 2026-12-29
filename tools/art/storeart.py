"""Pictures around the game: the logo, the Play Store banner, the link preview and the phone's start-up picture.

  powershell -NoProfile -ExecutionPolicy Bypass -File logo.ps1      (once: draws the letters with the title font)
  python storeart.py look <out.png> [feature|share|splash|logo]     try one
  python storeart.py                                                write them all
"""
import os, sys
import icons as I
import appicon as A
from omxart import *

BY = {e[0]: e for e in I.LIST}


def raw():
    d = os.path.join(I.CACHE, 'letters'); r = {}
    for l in open(os.path.join(d, 'sizes.txt')).read().split('\n'):
        if l.strip(): n, w, h = l.split(); q = np.fromfile(os.path.join(d, n + '.bgra'), np.uint8).reshape(int(h), int(w), 4) / 255.0; r[n] = q[..., [2, 1, 0, 3]]
    return r


def turn(im, deg, k=1.0):
    """Rotate and scale a cut-out picture; the canvas grows as needed."""
    h, w = im.shape[:2]
    while k < 0.5: h2, w2 = h // 2 * 2, w // 2 * 2; q = im[:h2, :w2].copy(); q[..., :3] *= q[..., 3:]; q = q.reshape(h2 // 2, 2, w2 // 2, 2, 4).mean((1, 3)); q[..., :3] /= np.maximum(q[..., 3:], 1e-6); im = q; h, w = im.shape[:2]; k *= 2
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); W, H = int(math.ceil((abs(w * c) + abs(h * s)) * k)) + 2, int(math.ceil((abs(w * s) + abs(h * c)) * k)) + 2
    y, x = np.mgrid[0:H, 0:W]; x = (x + 0.5 - W / 2) / k; y = (y + 0.5 - H / 2) / k; u, v = x * c + y * s + w / 2 - 0.5, -x * s + y * c + h / 2 - 0.5
    P = np.pad(np.concatenate([im[..., :3] * im[..., 3:], im[..., 3:]], -1), ((2, 2), (2, 2), (0, 0))); u, v = np.clip(u + 2, 0, w + 2.99), np.clip(v + 2, 0, h + 2.99); i, j = u.astype(int), v.astype(int); u, v = (u - i)[..., None], (v - j)[..., None]
    i1, j1 = np.minimum(i + 1, w + 3), np.minimum(j + 1, h + 3); q = (P[j, i] * (1 - u) + P[j, i1] * u) * (1 - v) + (P[j1, i] * (1 - u) + P[j1, i1] * u) * v; q[..., :3] /= np.maximum(q[..., 3:], 1e-6); return np.clip(q, 0, 1)


def put(bg, im, cx, cy, shade=0.0, drop=8):
    """Lay a cut-out on a picture (or on a transparent sheet), centred here."""
    x, y = int(round(cx - im.shape[1] / 2)), int(round(cy - im.shape[0] / 2))
    if shade: s = im.copy(); s[..., :3] = rgb(0x1E0A60); put(bg, s, cx, cy + drop, 0) if shade >= 1 else lay(bg, s, x, y + drop, shade)
    lay(bg, im, x, y); return bg


def lay(bg, im, x, y, k=1.0):
    h, w = im.shape[:2]; H, W = bg.shape[:2]; x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    if x1 <= x0 or y1 <= y0: return
    s = im[y0 - y:y1 - y, x0 - x:x1 - x]; a = s[..., 3:] * k; d = bg[y0:y1, x0:x1]
    if bg.shape[2] == 3: d[:] = d * (1 - a) + s[..., :3] * a
    else: b = d[..., 3:] * (1 - a); o = a + b; d[..., :3] = np.where(o > 1e-6, (s[..., :3] * a + d[..., :3] * b) / np.maximum(o, 1e-6), 0); d[..., 3:] = o


_logo = None
def logo():
    """OMNIVEX as on the home screen: the O is a hungry mouth. About 1500 x 440, transparent."""
    global _logo
    if _logo is None:
        L = raw(); H = 440; out = np.zeros((H + 60, 2400, 4)); n, size, make, yaw, pitch, a, b = BY['ui_bite']; o = I.sticker(make().fix(), 384, yaw, pitch, a, b); tilt = [-8, 5, -4, 3, -5, 4, 7]; dy = [6, -10, 8, -6, 10, -8, 4]; x = 20
        for i in range(7): im = turn(o if i == 0 else L[f'l{i - 1}'], tilt[i], 1.10 if i == 0 else 0.92); put(out, im, x + im.shape[1] / 2, (H + 60) / 2 + dy[i]); x += im.shape[1] - (52 if i == 0 else 84)
        a = out[..., 3] > 0.02; r, c = np.where(a.any(1))[0], np.where(a.any(0))[0]; _logo = out[r[0]:r[-1] + 1, c[0]:c[-1] + 1]
    return _logo.copy()


def fitw(im, w): return turn(im, 0, w / im.shape[1])


def back(W, H, cx, cy, reach=1.0, **q):
    """The burst for any shape of picture, centred where the creature sits."""
    n = 2 * int(max(cx, W - cx, cy, H - cy)) + 2; b = A.burst(n, cy=0.5, span=n / (reach * 2 * max(H, W * 0.5)) , **{**A.VIOLET, **q}); x, y = n // 2 - int(cx), n // 2 - int(cy); return b[y:y + H, x:x + W].copy()


def snack(name, px, deg=0):
    n, size, make, yaw, pitch, a, b = BY[name]; return turn(I.sticker(make().fix(), 192 if px <= 192 else 384, yaw, pitch, a, b), deg, px / (192 if px <= 192 else 384))


def bits(im, spots):
    """Little four-pointed sparkles."""
    H, W = im.shape[:2]; y, x = np.mgrid[0:H, 0:W]
    for cx, cy, r in spots:
        dx, dy = np.abs(x - cx) / r, np.abs(y - cy) / r; k = np.clip(1.15 - (np.sqrt(dx) + np.sqrt(dy)), 0, 1) ** 1.2; im += (1 - im) * np.clip(k * 1.6, 0, 1)[..., None]
    return im


def banner(W, H):
    """Creature on the right with its mouth full, the logo on the left, and dinner flying in between."""
    s = H / 500.0; cx, cy = W - 236 * s, 268 * s; im = back(W, H, cx, cy); pic, yaw, pitch, k, dx, dy, _ = A.VIEWS['icon']; L = W - 486 * s
    food = [('k_snapjaw', 0.075, 0.845, 84, 8), ('k_cow', 0.24, 0.80, 98, -10), ('k_car', 0.415, 0.85, 112, 9), ('b_house', 0.61, 0.80, 128, -8), ('k_whale', 0.815, 0.845, 122, 10)]
    for n, fx, fy, px, deg in food: put(im, snack(n, int(px * s), deg), 20 * s + fx * L, fy * H, 0.4, int(7 * s))
    lg = fitw(logo(), int(L * 0.97)); put(im, lg, 22 * s + L / 2, 150 * s, 0.45, int(10 * s)); t = fitw(raw()['tag'], int(L * 0.86)); put(im, t, 22 * s + L / 2, 286 * s, 0.4, int(4 * s))
    m = int(560 * s); m -= m % 2; put(im, A.cutout(A.scene(**pic), m, 192, 2), cx, cy + 24 * s, 0.45, int(14 * s)); return bits(im, [(0.045 * W, 0.09 * H, 20 * s), (0.50 * W, 0.10 * H, 24 * s), (0.525 * W, 0.66 * H, 15 * s), (0.03 * W, 0.64 * H, 14 * s), (0.975 * W, 0.40 * H, 18 * s)])


def splash(W=1600, H=1600):
    """Phone start-up: everything that matters sits in the middle, because every screen cuts off something else."""
    im = back(W, H, W / 2, H * 0.47, 0.8); pic, yaw, pitch, k, dx, dy, _ = A.VIEWS['icon']; put(im, A.cutout(A.scene(**pic), 560, yaw, pitch), W / 2, H * 0.455, 0.45, 16); put(im, fitw(logo(), 600), W / 2, H * 0.455 + 372, 0.45, 12); return im


def on(im, bg=0x5A5AC8): return im[..., :3] * im[..., 3:] + rgb(bg) * (1 - im[..., 3:])


if __name__ == '__main__':
    if len(sys.argv) > 2 and sys.argv[1] == 'look':
        w = sys.argv[3] if len(sys.argv) > 3 else 'feature'; png(sys.argv[2], on(logo()) if w == 'logo' else banner(1024, 500) if w == 'feature' else banner(1200, 630) if w == 'share' else splash())
    else:
        root = os.path.join(I.HERE, '..', '..'); T = os.path.join(root, 'Assets', 'WebGLTemplates', 'Omnivex')
        A.save(banner(1024, 500), os.path.join(root, 'docs', 'store', 'feature_1024x500.png')); A.save(banner(1200, 630), os.path.join(T, 'share.png')); A.save(splash(), os.path.join(root, 'Assets', 'Omnivex', 'Branding', 'splash.png'))
