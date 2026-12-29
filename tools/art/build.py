"""Builds every sculpted model into one compact file the game loads.

    python build.py            (Blender's bundled python works: it has numpy)

Output: Assets/Omnivex/Resources/Models/omx_models.bytes   (read by Game/Render/ModelPack.cs)

Format OMX3, little endian. Header: 'OMX3', u32 count, then per model: u8 name length, name, u32 offset, u32 size.
Model blob: u32 verts, u32 indices, 6 x f32 bounds, u8 flags (1 = paint/glow/gloss/ao vary, 2 = animation weights), 3 x pad, then
byte planes that compress well: position xyz as 16-bit steps inside the bounds, normals as two octahedral bytes, colour rgb + paint 2,
paint/glow/gloss/ao, weights, indices. 16-bit planes are zig-zag deltas split into low and high bytes; 8-bit planes are plain deltas.
"""
import os, sys, struct, hashlib, importlib, pickle, time, zlib
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np

OUT = os.path.join(HERE, '..', '..', 'Assets', 'Omnivex', 'Resources', 'Models', 'omx_models.bytes')
CACHE = os.path.join(HERE, '.cache')
MODULES = ['pond_life', 'hero', 'town_life', 'bosses', 'shots', 'pond_props', 'hats', 'town_build', 'town_props', 'city_build', 'planet_props', 'space_props']
DEPS = {'shots': ['bosses', 'pond_life', 'hero'], 'town_build': ['kit'], 'town_props': ['kit', 'town_build', 'pond_props'], 'city_build': ['kit', 'town_build'], 'planet_props': ['kit', 'town_props', 'town_build', 'pond_props'],
        'space_props': ['kit', 'hero', 'pond_props'], 'bosses': ['pond_life', 'hero'], 'hero': ['pond_life'], 'hats': ['pond_life', 'hero'], 'town_life': ['pond_life'], 'pond_props': ['pond_life']}


def zz16(a):
    """16-bit values -> zig-zag deltas -> low bytes then high bytes."""
    a = a.astype(np.int64); d = np.diff(a, prepend=0); d = ((d + 32768) % 65536) - 32768; z = np.where(d >= 0, d * 2, -d * 2 - 1).astype(np.uint32); return (z & 255).astype(np.uint8).tobytes() + (z >> 8).astype(np.uint8).tobytes()


def d8(a): a = a.astype(np.int64) & 255; return (np.diff(a, prepend=0) & 255).astype(np.uint8).tobytes()


def octa(n):
    n = n / np.maximum(np.abs(n).sum(1, keepdims=True), 1e-9); x, y = n[:, 0].copy(), n[:, 1].copy(); f = n[:, 2] < 0
    ox = np.where(f, (1 - np.abs(y)) * np.where(x >= 0, 1, -1), x); oy = np.where(f, (1 - np.abs(x)) * np.where(y >= 0, 1, -1), y); return np.round(np.column_stack([ox, oy]) * 127).astype(int)


def order(m):
    """Triangles in first-use order and vertices renumbered to match: better vertex-cache use and smaller deltas."""
    T = m.T; first = np.full(len(m.P), -1, int); seq = T.reshape(-1); u, i = np.unique(seq, return_index=True); used = u[np.argsort(i)]; first[used] = np.arange(len(used)); m = m.copy(); m.P, m.N, m.C, m.A, m.W = m.P[used], m.N[used], m.C[used], m.A[used], m.W[used]; m.T = first[T]; return m


def blob(name, m):
    m = order(m.fix()); n = len(m.P); assert 0 < n < 65536, (name, n); lo, hi = m.P.min(0), m.P.max(0); span = np.maximum(hi - lo, 1e-6)
    q = np.round((m.P - lo) / span * 65535).astype(int); C = np.clip(np.round(m.C * 255), 0, 255).astype(int); A = np.clip(np.round(m.A * 255), 0, 255).astype(int); W = np.clip(np.round(m.W * 127), -127, 127).astype(int); fl = (1 if (A != A[0]).any() else 0) | (2 if W.any() else 0); O = octa(m.N)
    out = [struct.pack('<II6fB3x', n, m.T.size, *lo, *hi, fl)] + [zz16(q[:, k]) for k in range(3)] + [d8(O[:, k]) for k in range(2)] + [d8(C[:, k]) for k in range(4)]
    out.append(b''.join(d8(A[:, k]) for k in range(4)) if fl & 1 else bytes(A[0].astype(np.uint8)))
    if fl & 2: out += [d8(W[:, k]) for k in range(4)]
    out.append(zz16(m.T.reshape(-1))); return b''.join(out), n, len(m.T)


# How far (part of the model's size) a surface may move when triangles are taken out: half a pixel or so where the model is seen largest.
SLIM = {'hero': 0.002, 'bosses': 0.0028, 'hats': 0.003, 'town_build': 0.002, 'city_build': 0.0018, 'planet_props': 0.007}
# These come a second time as "name~", far lighter, for everything that is small on the screen (Game/Render/Life.cs).
SMALL = {'shots': 0.0125, 'pond_life': 0.0125, 'town_life': 0.0125, 'pond_props': 0.0125, 'town_props': 0.0125, 'space_props': 0.0125, 'planet_props': 0.0125}
# And a third time as "name~~", for scenery seen by a grown creature, a few dozen pixels tall (Game/Render/Scenery.cs). A module's own FAR sculpts win.
FARTHEST = {'shots': 0.03, 'pond_life': 0.03, 'town_life': 0.03, 'pond_props': 0.03, 'town_props': 0.03, 'space_props': 0.03, 'planet_props': 0.03}


def digest(files, *extra):
    h = hashlib.sha1(repr(extra).encode())
    for f in files: h.update(open(os.path.join(HERE, f + '.py'), 'rb').read())
    return h.hexdigest()


def cached(name, key, make):
    path = os.path.join(CACHE, name + '.pkl')
    if os.path.exists(path):
        k, r = pickle.load(open(path, 'rb'))
        if k == key: return r
    r = make(); os.makedirs(CACHE, exist_ok=True); pickle.dump((key, r), open(path, 'wb')); return r


def sculpt(mod):
    """Every model of a module as it was sculpted, kept apart so that slimming can be tuned without sculpting again."""
    def make(): return [(n, [np.asarray(x, np.float32) for x in (m.P, m.N, m.C, m.A, m.W)] + [m.T.astype(np.int32)]) for n, m in ((n, f()) for n, f in list(importlib.import_module(mod).M.items()))]
    return cached(mod + '.raw', digest(['omxart', mod] + DEPS.get(mod, []), 'raw1'), make)


def work(mod):
    t = time.time(); near, far = SLIM.get(mod, 0.004), SMALL.get(mod)
    def make():
        from omxart import Mesh; from slim import slim; out = []
        for n, (P, N, C, A, W, T) in sculpt(mod):
            m = Mesh(P.astype(float), N.astype(float), T.astype(int), C.astype(float), A.astype(float), W.astype(float)); size = (P.max(0) - P.min(0)).max(); full = len(T); a = slim(m, near * size); out.append((n, *blob(n, a), full))
            b = slim(m, far * size, 0.7) if far and len(a.T) > 260 else a; own = getattr(importlib.import_module(mod), 'FAR', {}).get(n) if mod in FARTHEST else None; own = own() if own else None
            if own and mod == 'planet_props': b = own   # everything is tiny on the planet: no step in between
            if len(b.T) < len(a.T) * 0.8: out.append((n + '~', *blob(n + '~', b), 0))
            if mod in FARTHEST:
                c = own if own else slim(m, FARTHEST[mod] * size, 0.4, least=40) if len(b.T) > 150 else b
                if len(c.T) < min(len(b.T), len(a.T)) * 0.8: out.append((n + '~~', *blob(n + '~~', c), 0))
        return out
    return mod, cached(mod, digest(['build', 'slim', 'omxart', mod] + DEPS.get(mod, [])), make), time.time() - t


if __name__ == '__main__':
    from multiprocessing import Pool
    t0 = time.time(); only = sys.argv[1:]; res = {}
    with Pool(3) as p:
        for mod, r, dt in p.imap_unordered(work, only or MODULES, chunksize=1):
            res[mod] = r; print(f'{mod:14s} {len(r):3d} models {sum(x[2] for x in r):7d} verts {sum(x[4] for x in r):7d} -> {sum(x[3] for x in r):7d} tris {sum(len(x[1]) for x in r) / 1024:7.0f} KB  {dt:.0f}s', flush=True)
    if only: sys.exit()
    allm = [x for m in MODULES for x in res[m]]; names = [x[0] for x in allm]; assert len(set(names)) == len(names), [n for n in names if names.count(n) > 1]
    head = 8 + sum(1 + len(n) + 8 for n in names); off = head; d = [b'OMX3', struct.pack('<I', len(allm))]
    for n, b, *_ in allm: d.append(struct.pack('<B', len(n)) + n.encode() + struct.pack('<II', off, len(b))); off += len(b)
    data = b''.join(d) + b''.join(x[1] for x in allm); os.makedirs(os.path.dirname(OUT), exist_ok=True); open(OUT, 'wb').write(data)
    print(f'{len(allm)} models, {sum(x[2] for x in allm)} verts, {sum(x[3] for x in allm)} tris: {len(data) / 1048576:.2f} MB, about {len(zlib.compress(data, 9)) / 1048576:.2f} MB to download  ({time.time() - t0:.0f} s)')
