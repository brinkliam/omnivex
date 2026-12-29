"""Renders the interface icon sheet from the sculpted models.

    python icons.py                 everything -> Assets/Omnivex/Resources/UI/omx_icons.png + omx_icons.txt
    python icons.py look out.png name,name,...     contact sheet for checking

Models come from build.py's cache, so nothing is sculpted twice. Every icon gets the same dark sticker outline.
"""
import os, sys, pickle, gc, hashlib
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from omxart import *
from omxart import _raster
import icons_ui

OUT = os.path.join(HERE, '..', '..', 'Assets', 'Omnivex', 'Resources', 'UI')
CACHE = os.path.join(HERE, '.cache'); INK = 0x17163A
_lib = {}


def lib(name):
    """A model as it was sculpted, before any triangles were taken out."""
    if not _lib:
        for f in os.listdir(CACHE):
            if f.endswith('.raw.pkl'):
                for n, m in pickle.load(open(os.path.join(CACHE, f), 'rb'))[1]: _lib[n] = m
    P, N, C, A, W, T = _lib[name]; return Mesh(P.astype(float), N.astype(float), T.astype(int), C.astype(float), A.astype(float), W.astype(float))


def place(*parts): return Mesh.join([(lib(n).flipx() if len(r) > 1 and r[1] else lib(n)).scale(r[0] if r else 1).at(*p) for n, p, *r in parts])


EYES = [((0.165, 0.225, 0.235), 0.135, (0.10, 0.62, 1)), ((0.185, 0.225, 0.30), 0.125, (0.14, 0.62, 1)), ((0.175, 0.265, 0.33), 0.108, (0.14, 0.62, 1)), ((0.15, 0.335, 0.39), 0.088, (0.16, 0.6, 1)), ((0.17, 0.235, 0.43), 0.092, (0.16, 0.6, 1)), ((0.165, 0.2, 0.42), 0.1, (0.14, 0.6, 1))]      # same as hero.py


def cut(m, y): m.T = m.T[(m.P[m.T][:, :, 1] > y).all(1)]; return m.fix()


def heroform(i):
    import hero as H
    return lib(f'hero{i}') + H.eyes(lib('hero_eye'), lib('hero_lid'), *EYES[i])


def earth():
    """The little Earth with a face, sculpted finely enough for clean coasts."""
    import space_props as SP
    return SP.earth(6, 3, clouds=False).rot(0, 40, 0) + SP.face(0)


def boss(i):
    import bosses as B
    keep = dict(B.M)
    for n in list(B.M):
        if n in _lib or not _lib: B.M[n] = (lambda q: lambda: lib(q))(n)
    m = B.VIEW[['v1x', 'v2', 'v3', 'v4', 'v5'][i]](); B.M.update(keep); return m


HERO, ORANGE = 0x25D9C2, 0xFF7A3C
LIST = []       # (name, size, maker, yaw, pitch, tintA, tintB)


def add(name, make, yaw=14, pitch=12, a=0xFFFFFF, b=0xFFFFFF, size=128): LIST.append((name, size, make, yaw, pitch, a, b))


for n in icons_ui.M:
    if n.startswith('pow_'): continue
    big = n in ('egg', 'egg_crack', 'egg_top', 'egg_bottom', 'heart', 'trophy', 'crown', 'skull', 'gift')
    add('ui_' + n, icons_ui.M[n], *{'dice': (32, 28), 'gift': (28, 18), 'crown': (8, 14), 'shard': (0, 8), 'target': (-14, 8), 'camera': (-16, 10), 'pause': (0, 0), 'play': (0, 0), 'close': (0, 0), 'check': (0, 0), 'back': (0, 0), 'next': (0, 0), 'plus': (0, 0), 'minus': (0, 0), 'up': (0, 0), 'pointer': (0, 0), 'dash': (0, 0),
        'badge': (0, 0), 'xp': (0, 0), 'bolt': (-16, 6), 'star': (0, 0), 'star_off': (0, 0), 'alert': (0, 0), 'bite': (0, 0)}.get(n, (14, 12)), size=256 if big else 128)

SIDE = dict(minnow=(238, 18), glowfish=(238, 18), shrimp=(242, 16), snapjaw=(215, 16), lancer=(222, 18), whale=(236, 16), airliner=(222, 32), jet=(222, 38), dog=(222, 16), cow=(226, 16), pig=(222, 16), sheep=(222, 16), chicken=(228, 14), deer=(226, 14), elephant=(218, 14), giraffe=(228, 10), balloon=(200, 4), jelly=(200, 10), driftspore=(200, 25), comet=(240, 14), police=(222, 24), truck=(222, 22), planetoid=(200, 14), asteroid=(200, 20), starseed=(180, 76), warden=(192, 8), meteor=(200, 10), drone=(210, 26), robot=(204, 12), soldier=(208, 12), townsfolk=(206, 12), toxbloom=(200, 30), kelppod=(200, 20))
ONE = dict(townsfolk='person_a', car='car_sedan', planetoid='lil_earth', asteroid='asteroid_a', warden='angry_sun', meteor='angry_meteor')
PAINT = dict(townsfolk=0xFF8A3C, car=0xFF4F5E, truck=0x3CA8FF, robot=0x5CF4FF, airliner=0x4CC8FF, balloon=0xFF6A8A, planetoid=0xFFFFFF, starseed=0xFFE05A)
COMBO = {'tank': lambda: place(('tank_hull', (0, 0, 0)), ('tank_turret', (0, 0, 0))), 'heli': lambda: place(('heli', (0, 0, 0)), ('heli_rotor', (0, 0, 0)))}
KINDS = 'driftspore glimmermite shellbit voltling toxbloom amoeba minnow shrimp jelly glowfish kelppod snapjaw lancer gulper brood townsfolk car truck dog chicken pig sheep cow deer robot elephant giraffe whale airliner balloon planetoid comet asteroid starseed police soldier heli tank drone jet warden meteor'.split()
for k in KINDS: y, p = SIDE.get(k, (208, 20)); add('k_' + k, COMBO.get(k) or (lambda q: lambda: lib(q))(ONE.get(k, k)), y, p, PAINT.get(k, 0xFFFFFF))
for h in 'party cone flower propeller mushroom chef cowboy santa headphones cat top pirate viking wizard halo ufo crown'.split(): add('h_' + h, (lambda q: lambda: lib('hat_' + q))(h), 205, 16)
MUT = dict(lashers='p_tentacle', maw='p_fang', siphons='p_siphon', eyes='p_eyestalk', plates='p_plate', spines='p_spine', bulk='p_hump', acid='p_acid', lure='p_lure', membrane='p_frill', spores='p_spore', volt='p_volt', cilia='p_cilia', gravity='p_gravity', hull='p_hull', railspine='p_rail', emp='p_emp', crusher='p_crusher', stomp='p_stomp', chameleon='p_scale', reactor='p_reactor', crown='p_crown')
POW = dict(plates='plates', maw='maw', bulk='bulk', acid='acid', membrane='mend', chameleon='hide', crusher='crush', spines='spines')
for k, v in POW.items(): MUT.pop(k); add('m_' + k, icons_ui.M['pow_' + v], 8, 10)
for k, v in MUT.items(): add('m_' + k, (lambda q: lambda: lib(q))(v), 208, 20, HERO, ORANGE)
for i in range(6): add(f'hero{i}', (lambda q: lambda: heroform(q))(i), 206, 16, HERO, ORANGE, 256)
for i in range(5): add(f'boss{i + 1}', (lambda q: lambda: boss(q))(i), 204, 14, 0xFFFFFF, 0xFF9A3C, 256)
add('w_pond', lambda: cut(place(('lilypad', (0, -0.98, 0)), ('duck', (0.05, 0.05, -0.05), 0.95)), -0.06), 215, 30, size=256)
add('w_town', lambda: lib('house_a'), 28, 22, 0xFFFFFF, 0xFFFFFF, 256)
add('w_city', lambda: place(('neotower', (0, 0, 0)), ('capsule', (-9, 0, 2)), ('capsule', (9, 0, 3))), 24, 14, 0x7A6BFF, 0xFF6AD5, 256)
add('w_planet', earth, 200, 14, size=256)
add('w_space', lambda: lib('lil_saturn'), 205, 18, 0xFFC86A, size=256)
for n, m, y, p, a in (('b_house', 'house_a', 28, 22, 0xFFFFFF), ('b_tower', 'neotower', 24, 14, 0x7A6BFF), ('b_village', 'village', 24, 34, 0xFFFFFF), ('b_moon', 'pl_moon', 200, 10, 0xFFFFFF)): add(n, (lambda q: lambda: lib(q))(m), y, p, a)


def fit(m, yaw, pitch, fov):
    """Camera target and zoom that make the silhouette fill the frame."""
    P = m.P; fwd = rotm(pitch, yaw, 0) @ np.array([0, 0, 1.0]); right = rotm(pitch, yaw, 0) @ np.array([1.0, 0, 0]); up = np.cross(fwd, right); c = (P.min(0) + P.max(0)) / 2; R = np.linalg.norm(P - c, axis=1).max(); s = math.sin(math.radians(fov / 2)); t = math.tan(math.radians(fov / 2)); zoom = 1.0
    for _ in range(14):
        q = P - (c - fwd * R / s / zoom); x, y, z = q @ right / (q @ fwd) / t, q @ up / (q @ fwd) / t, q @ fwd
        ex, ey = (x.max() + x.min()) / 2, (y.max() + y.min()) / 2; half = max(x.max() - x.min(), y.max() - y.min()) / 2; d = R / s / zoom; c = c + right * ex * t * d + up * ey * t * d; zoom = min(zoom / max(half, 1e-3), 12.0) if half > 1.0005 or half < 0.9995 else zoom
    return c, R, zoom


def blur1(a, r):
    k = np.exp(-0.5 * (np.arange(-3 * r, 3 * r + 1) / r) ** 2); k /= k.sum(); a = np.apply_along_axis(lambda v: np.convolve(v, k, 'same'), 0, a); return np.apply_along_axis(lambda v: np.convolve(v, k, 'same'), 1, a)


def grow(a, r):
    """Alpha grown outwards by r pixels with a soft edge."""
    n = int(math.ceil(r)) + 1; out = np.zeros_like(a); H, W = a.shape; pad = np.pad(a, n)
    for dy in range(-n, n + 1):
        for dx in range(-n, n + 1):
            w = min(1.0, max(0.0, r + 0.5 - math.hypot(dx, dy)))
            if w > 0: np.maximum(out, pad[n + dy:n + dy + H, n + dx:n + dx + W] * w, out)
    return out


def sticker(m, size, yaw, pitch, a, b, outline=True):
    big = 256 if size <= 128 else 384; edge = 0.036 * big; fov = 22; c, R, zoom = fit(m, yaw, pitch, fov); inner = int(big - 2 * (edge + 0.016 * big)); inner -= inner % 2
    im = render(m, inner, inner, yaw=yaw, pitch=pitch, fov=fov, zoom=zoom, center=c, radius=R, tint=a, tint2=b, ss=2, sun=(-0.35, 0.85, -0.75), sky=0xC8E0FF, ground=0x8A6A90, rim=0xE8F8FF, exposure=1.0)
    g = (im[..., :3] @ np.array([0.30, 0.59, 0.11]))[..., None]; im[..., :3] = np.clip(g + (im[..., :3] - g) * 1.32, 0, 1); im[..., :3] = im[..., :3] * (0.90 + 0.10 * im[..., :3])      # candy colours
    o = (big - inner) // 2; rgbp = np.zeros((big, big, 3)); al = np.zeros((big, big)); rgbp[o:o + inner, o:o + inner] = im[..., :3] * im[..., 3:]; al[o:o + inner, o:o + inner] = im[..., 3]
    if outline: g = grow(al, edge); rgbp = rgbp + rgb(INK) * (g * (1 - al))[..., None]; al = al + g * (1 - al)
    # shrink with premultiplied alpha
    f = big / size; n = size
    if abs(f - round(f)) < 1e-6: f = int(round(f)); rgbp = rgbp.reshape(n, f, n, f, 3).mean((1, 3)); al = al.reshape(n, f, n, f).mean((1, 3))
    else:                                                      # 384 -> 256: 2x up, then 3x box
        rgbp = np.repeat(np.repeat(rgbp, 2, 0), 2, 1).reshape(n, 3, n, 3, 3).mean((1, 3)); al = np.repeat(np.repeat(al, 2, 0), 2, 1).reshape(n, 3, n, 3).mean((1, 3))
    col = np.where(al[..., None] > 1e-4, rgbp / np.maximum(al[..., None], 1e-4), rgb(INK)); return np.concatenate([np.clip(col, 0, 1), np.clip(al, 0, 1)[..., None]], -1)


def nth(i): return i, one(LIST[i])


def one(e):
    name, size, make, yaw, pitch, a, b = e; m = make().fix(); r = sticker(m, size, yaw, pitch, a, b); del m; gc.collect(); return (np.clip(r, 0, 1) * 255 + 0.5).astype(np.uint8)


if __name__ == '__main__':
    import time
    t0 = time.time(); by = {e[0]: e for e in LIST}
    if len(sys.argv) > 1 and sys.argv[1] == 'look':
        names = [n for q in sys.argv[3].split(',') for n in ([q] if q in by else [k for k in by if k.startswith(q)])]; cell = 160; cols = min(10, len(names)); rows = -(-len(names) // cols); sh = np.zeros((rows * cell, cols * cell, 3)); sh[:] = rgb(0x3E4C9E)
        for i, n in enumerate(names):
            im = one(by[n]) / 255.0; s = min(im.shape[0], cell); im = im if im.shape[0] <= cell else im.reshape(128, 2, 128, 2, 4).mean((1, 3)); s = im.shape[0]; y, x = i // cols * cell + (cell - s) // 2, i % cols * cell + (cell - s) // 2; sh[y:y + s, x:x + s] = sh[y:y + s, x:x + s] * (1 - im[..., 3:]) + im[..., :3] * im[..., 3:]
        png(sys.argv[2], sh); print(len(names), 'icons', round(time.time() - t0, 1), 's'); sys.exit()
    # full sheet: big icons first, then small ones; anything unchanged comes from the cache
    path = os.path.join(CACHE, 'icons.pkl'); old = pickle.load(open(path, 'rb')) if os.path.exists(path) else {}
    lib('hero0'); base = hashlib.sha1(open(os.path.join(HERE, 'omxart.py'), 'rb').read() + open(__file__, 'rb').read()).hexdigest(); ui = hashlib.sha1(open(os.path.join(HERE, 'icons_ui.py'), 'rb').read()).hexdigest(); packs = hashlib.sha1(b''.join(x.tobytes() for k in sorted(_lib) for x in _lib[k])).hexdigest(); done = {}
    from multiprocessing import Pool
    key = {e[0]: base + (ui if e[0].startswith('ui_') or e[0][2:] in POW else packs) for e in LIST}; todo = [i for i, e in enumerate(LIST) if e[0] not in old or old[e[0]][0] != key[e[0]]]; done = {e[0]: old[e[0]] for i, e in enumerate(LIST) if i not in set(todo)}
    if todo:
        with Pool(2) as p:
            for k, (i, im) in enumerate(p.imap_unordered(nth, todo, chunksize=2)):
                done[LIST[i][0]] = (key[LIST[i][0]], im)
                if k % 20 == 19: print(k + 1, 'of', len(todo), round(time.time() - t0), 's', flush=True); pickle.dump({**old, **done}, open(path, 'wb'))
    pickle.dump(done, open(path, 'wb')); S = 2048; atlas = np.zeros((S, S, 4), np.uint8); atlas[..., :3] = [0x17, 0x16, 0x3A]; x = y = 0; lines = []; free = []
    for e in sorted(LIST, key=lambda q: -q[1]):
        s = e[1]
        if s == 128 and free: px, py = free.pop(0)
        else:
            if x + s > S: x = 0; y += 256
            px, py = x, y; x += 256 if s == 128 else s
            if s == 128: free += [(px + 128, py), (px, py + 128), (px + 128, py + 128)]
        atlas[py:py + s, px:px + s] = done[e[0]][1]; lines.append(f'{e[0]} {px} {py} {s}')
    assert y + 256 <= S, 'icon sheet is full'
    os.makedirs(OUT, exist_ok=True); png(os.path.join(OUT, 'omx_icons.png'), atlas / 255.0); open(os.path.join(OUT, 'omx_icons.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n'); print(len(LIST), 'icons', round(time.time() - t0), 's, rows used', y + 256)
