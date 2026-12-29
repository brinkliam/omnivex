"""
Omnivex art kit: sculpts every model in the game from code (numpy only, no downloads, no licences to track).

Units and axes are Unity's: x right, y up, z forward, left-handed, clockwise front faces.
Every vertex carries what the Unity shaders need:
  colour rgb (sRGB albedo) + a  = paint mask B (tinted by _Color2)
  uv0 xyzw = paint mask A (tinted by _BaseColor), glow, gloss, baked ambient occlusion
  uv1 xyzw = animation weights: tail sway, leg swing (sign = phase), flap, jaw

Run through tools/art/build.py.
"""
import math, struct, zlib
import numpy as np

F = np.float64


# ------------------------------------------------------------------------------------------------ colour helpers

def rgb(h):
    if isinstance(h, np.ndarray) and h.ndim == 2:
        return h[:, :3].astype(F)          # one colour per vertex
    if isinstance(h, (tuple, list, np.ndarray)):
        return np.array(h[:3], F)
    return np.array([(h >> 16 & 255) / 255.0, (h >> 8 & 255) / 255.0, (h & 255) / 255.0], F)


def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    if np.ndim(t) == 0:
        return a * (1 - t) + b * t
    t = np.asarray(t, F)[:, None]
    return a * (1 - t) + b * t


def smooth(a, b, x):
    t = np.clip((np.asarray(x, F) - a) / (b - a + 1e-12), 0, 1)
    return t * t * (3 - 2 * t)


def rotm(ax, ay, az):
    """Unity euler order: z, then x, then y (degrees, left-handed)."""
    ax, ay, az = np.radians([ax, ay, az])
    cx, sx, cy, sy, cz, sz = math.cos(ax), math.sin(ax), math.cos(ay), math.sin(ay), math.cos(az), math.sin(az)
    X = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]], F)
    Y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]], F)
    Z = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]], F)
    return Y @ X @ Z


def look(d, up=(0, 1, 0)):
    """Rotation whose +z axis points along d."""
    z = np.array(d, F); z /= np.linalg.norm(z)
    u = np.array(up, F)
    if abs(np.dot(z, u)) > 0.98:
        u = np.array([0, 0, 1.0]) if abs(z[1]) > 0.9 else np.array([0, 1.0, 0])
    x = np.cross(u, z); x /= np.linalg.norm(x)
    y = np.cross(z, x)
    return np.stack([x, y, z], 1)


# ------------------------------------------------------------------------------------------------ value noise

_perm = np.random.RandomState(7).permutation(512)


def _hash(ix, iy, iz, s):
    p = _perm
    return p[(p[(p[(ix + s) & 511] + iy) & 511] + iz) & 511] / 511.0


def noise3(p, freq=1.0, seed=0):
    p = np.asarray(p, F) * freq + 100.0
    i = np.floor(p).astype(int); f = p - i
    u = f * f * (3 - 2 * f)
    r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (u[:, 0] if dx else 1 - u[:, 0]) * (u[:, 1] if dy else 1 - u[:, 1]) * (u[:, 2] if dz else 1 - u[:, 2])
                r = r + w * _hash(i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz, seed)
    return r


def fbm3(p, freq=1.0, octaves=4, seed=0):
    s, a, t = 0, 0.5, 0
    for o in range(octaves):
        s = s + a * noise3(p, freq * 2 ** o, seed + o * 17); t += a; a *= 0.5
    return s / t


# ------------------------------------------------------------------------------------------------ mesh

class Mesh:
    def __init__(self, P, N, T, C=None, A=None, W=None):
        self.P = np.asarray(P, F).reshape(-1, 3)
        self.N = np.asarray(N, F).reshape(-1, 3)
        self.T = np.asarray(T, int).reshape(-1, 3)
        n = len(self.P)
        self.C = np.zeros((n, 4), F) if C is None else np.asarray(C, F)
        self.A = np.tile(np.array([0, 0, 0.35, 1], F), (n, 1)) if A is None else np.asarray(A, F)
        self.W = np.zeros((n, 4), F) if W is None else np.asarray(W, F)

    # ---- assembly
    @staticmethod
    def join(ms):
        ms = [m for m in ms if m is not None and len(m.P)]
        if not ms:
            return Mesh(np.zeros((0, 3)), np.zeros((0, 3)), np.zeros((0, 3), int))
        o, T = 0, []
        for m in ms:
            T.append(m.T + o); o += len(m.P)
        return Mesh(np.concatenate([m.P for m in ms]), np.concatenate([m.N for m in ms]), np.concatenate(T),
                    np.concatenate([m.C for m in ms]), np.concatenate([m.A for m in ms]), np.concatenate([m.W for m in ms]))

    def __add__(self, o):
        return Mesh.join([self, o]) if o is not None else self

    def __radd__(self, o):
        return self if o == 0 or o is None else Mesh.join([o, self])

    def copy(self):
        return Mesh(self.P.copy(), self.N.copy(), self.T.copy(), self.C.copy(), self.A.copy(), self.W.copy())

    # ---- transforms (return self copies so calls chain)
    def at(self, x=0, y=0, z=0):
        m = self.copy(); m.P += np.array([x, y, z], F); return m

    def rot(self, ax=0, ay=0, az=0):
        R = rotm(ax, ay, az); m = self.copy(); m.P = m.P @ R.T; m.N = m.N @ R.T; return m

    def mat(self, R):
        m = self.copy(); m.P = m.P @ R.T; m.N = m.N @ R.T; return m

    def scale(self, sx, sy=None, sz=None):
        if sy is None: sy = sz = sx
        s = np.array([sx, sy, sz], F); m = self.copy(); m.P = m.P * s
        n = m.N / s; m.N = n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
        if np.prod(s) < 0: m.T = m.T[:, ::-1]
        return m

    def flipx(self):
        m = self.copy(); m.P[:, 0] *= -1; m.N[:, 0] *= -1; m.T = m.T[:, ::-1]; m.W[:, 1] *= -1; return m

    def mirror(self):
        return Mesh.join([self, self.flipx()])

    # ---- attributes
    def _v(self, f):
        return f(self.P, self.N) if callable(f) else f

    def col(self, f):
        m = self.copy(); c = m._v(f)
        c = np.asarray(c if callable(f) else rgb(c), F)
        m.C[:, :3] = c; return m

    def tint(self, f, amount=1.0):
        """Blend toward a colour; amount may be a function returning 0..1 per vertex."""
        m = self.copy(); a = m._v(amount); a = np.asarray(a, F)
        a = a[:, None] if a.ndim else a
        m.C[:, :3] = m.C[:, :3] * (1 - a) + (f(m.P, m.N) if callable(f) else rgb(f)) * a; return m

    def mask(self, paint=None, paint2=None, glow=None, gloss=None):
        m = self.copy()
        if paint is not None: m.A[:, 0] = m._v(paint)
        if glow is not None: m.A[:, 1] = m._v(glow)
        if gloss is not None: m.A[:, 2] = m._v(gloss)
        if paint2 is not None: m.C[:, 3] = m._v(paint2)
        return m

    def w(self, tail=None, leg=None, flap=None, jaw=None):
        m = self.copy()
        for i, f in enumerate((tail, leg, flap, jaw)):
            if f is not None: m.W[:, i] = m._v(f)
        return m

    def warp(self, f, normals=True):
        """Move vertices by a function; normals are rebuilt smoothly afterwards."""
        m = self.copy(); m.P = np.asarray(f(m.P), F)
        if normals: m = m.renormal()
        return m

    def renormal(self, weld=1e-4):
        m = self.copy()
        a, b, c = m.P[m.T[:, 0]], m.P[m.T[:, 1]], m.P[m.T[:, 2]]
        fn = np.cross(b - a, c - a)
        key = np.round(m.P / weld).astype(np.int64)
        # verts that share a position AND roughly the same old normal stay smooth together; hard edges stay hard
        nk = np.round(m.N * 1.2).astype(np.int64)
        _, inv = np.unique(np.concatenate([key, nk], 1), axis=0, return_inverse=True)
        inv = inv.reshape(-1)
        acc = np.zeros((inv.max() + 1, 3), F)
        for k in range(3): np.add.at(acc, inv[m.T[:, k]], fn)
        n = acc[inv]; l = np.linalg.norm(n, axis=1, keepdims=True)
        m.N = np.where(l > 1e-12, n / (l + 1e-12), m.N); return m

    def flat(self):
        """Faceted look: every triangle gets its own vertices and face normal."""
        P = self.P[self.T].reshape(-1, 3); idx = self.T.reshape(-1)
        a, b, c = P[0::3], P[1::3], P[2::3]
        n = np.cross(b - a, c - a); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
        C = self.C[idx].reshape(-1, 3, 4).mean(1).repeat(3, 0)
        return Mesh(P, n.repeat(3, 0), np.arange(len(P)).reshape(-1, 3), C, self.A[idx], self.W[idx])

    def fix(self):
        """Clockwise (Unity) winding everywhere, judged against the vertex normals; drops slivers."""
        a, b, c = self.P[self.T[:, 0]], self.P[self.T[:, 1]], self.P[self.T[:, 2]]
        g = np.cross(b - a, c - a)
        n = self.N[self.T].sum(1)
        bad = (g * n).sum(1) < 0
        T = self.T.copy(); T[bad] = T[bad][:, ::-1]
        T = T[np.linalg.norm(g, axis=1) > 1e-12]
        m = self.copy(); m.T = T; return m

    def bounds(self):
        return self.P.min(0), self.P.max(0)

    # ---- baked ambient occlusion (voxelised, blurred, sampled along the normal)
    def ao(self, strength=1.0, res=40, ground=None, spread=1.0):
        m = self.fix()
        if len(m.P) == 0: return m
        lo, hi = m.bounds(); size = (hi - lo).max(); h = size / res
        pad = 6
        dims = np.ceil((hi - lo) / h).astype(int) + 2 * pad + 1
        org = lo - pad * h
        a, b, c = m.P[m.T[:, 0]], m.P[m.T[:, 1]], m.P[m.T[:, 2]]
        area = np.linalg.norm(np.cross(b - a, c - a), axis=1) * 0.5
        k = np.clip(np.ceil(area / (h * h) * 3).astype(int), 1, 4000)
        ti = np.repeat(np.arange(len(k)), k)
        rs = np.random.RandomState(1); u = rs.rand(len(ti)); v = rs.rand(len(ti))
        s = u + v > 1; u[s], v[s] = 1 - u[s], 1 - v[s]
        pts = a[ti] + (b - a)[ti] * u[:, None] + (c - a)[ti] * v[:, None]
        q = np.clip(((pts - org) / h).astype(int), 0, dims - 1)
        shell = np.zeros(dims, bool); shell[q[:, 0], q[:, 1], q[:, 2]] = True
        # flood the outside so closed volumes count as solid
        out = np.zeros(dims, bool); out[0] = out[-1] = True; out[:, 0] = out[:, -1] = True; out[:, :, 0] = out[:, :, -1] = True
        out &= ~shell
        for _ in range(int(dims.max() * 2)):
            n = out.copy()
            n[1:] |= out[:-1]; n[:-1] |= out[1:]; n[:, 1:] |= out[:, :-1]; n[:, :-1] |= out[:, 1:]; n[:, :, 1:] |= out[:, :, :-1]; n[:, :, :-1] |= out[:, :, 1:]
            n &= ~shell
            if n.sum() == out.sum(): break
            out = n
        occ = (~out).astype(F)
        if ground is not None:
            gy = int(round((ground - org[1]) / h))
            if gy > 0: occ[:, :gy] = 1

        def blur(g, times):
            for _ in range(times):
                for ax in range(3):
                    g = (np.roll(g, 1, ax) + 2 * g + np.roll(g, -1, ax)) * 0.25
            return g
        lv1 = blur(occ, 1); lv2 = blur(lv1, 3); lv3 = blur(lv2, 8)

        def samp(g, p):
            x = np.clip((p - org) / h - 0.5, 0, np.array(dims) - 1.001); i = np.floor(x).astype(int); f = x - i
            r = 0
            for dx in (0, 1):
                for dy in (0, 1):
                    for dz in (0, 1):
                        w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
                        r = r + w * g[i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz]
            return r
        d = h * spread
        o = 0.42 * np.clip(samp(lv1, m.P + m.N * d * 1.9) - 0.04, 0, 1) + 0.34 * np.clip(samp(lv2, m.P + m.N * d * 3.6) - 0.05, 0, 1) + 0.34 * np.clip(samp(lv3, m.P + m.N * d * 6.5) - 0.06, 0, 1)
        # finely meshed sculpts: even out the voxel steps between neighbours (long edges, such as a wall's, keep their gradient)
        # twins (same place, same normal) must stay equal, or slim.py can't merge them any more
        e = np.concatenate([m.T[:, [0, 1]], m.T[:, [1, 2]], m.T[:, [2, 0]]]); e = np.concatenate([e, e[:, ::-1]]); e = e[np.linalg.norm(m.P[e[:, 0]] - m.P[e[:, 1]], axis=1) < h * 2.2]
        _, first, g = np.unique(np.round(np.column_stack([m.P * 1e5, m.N * 64])).astype(np.int64), axis=0, return_index=True, return_inverse=True); g = g.reshape(-1); v = o[first]; n = len(v)
        e = np.unique(g[e[:, 0]] * n + g[e[:, 1]]); a, b = e // n, e % n; deg = np.bincount(a, minlength=n)
        for _ in range(4): v = np.where(deg > 0, 0.4 * v + 0.6 * np.bincount(a, weights=v[b], minlength=n) / np.maximum(deg, 1), v)
        o = v[g]
        m.A[:, 3] = np.clip(1 - o * 1.55 * strength, 0.12, 1)
        return m


# ------------------------------------------------------------------------------------------------ parametric shapes

def _grid_tris(nu, nv, wrap_u=False):
    T = []
    cols = nu if wrap_u else nu - 1
    for j in range(nv - 1):
        for i in range(cols):
            a = j * nu + i; b = j * nu + (i + 1) % nu; c = a + nu; d = b + nu
            T += [(a, b, c), (b, d, c)]
    return np.array(T, int).reshape(-1, 3)


def ball(c=(0, 0, 0), r=0.5, col=0xFFFFFF, sub=2):
    """Icosphere / ellipsoid. sub 1 = 42 verts, 2 = 162, 3 = 642."""
    V, T = _ico(sub); r = np.ones(3) * np.array(r, F)
    n = V / r; n /= np.linalg.norm(n, axis=1, keepdims=True)
    return Mesh(V * r + np.array(c, F), n, T).col(col)


_ico_cache = {}


def _ico(sub):
    if sub in _ico_cache: return _ico_cache[sub]
    t = (1 + 5 ** 0.5) / 2
    V = np.array([(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)], F)
    T = np.array([(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)], int)
    V /= np.linalg.norm(V, axis=1, keepdims=True)
    for _ in range(sub):
        cache, nv, nt = {}, list(V), []

        def mid(a, b):
            k = (min(a, b), max(a, b))
            if k not in cache:
                p = nv[a] + nv[b]; nv.append(p / np.linalg.norm(p)); cache[k] = len(nv) - 1
            return cache[k]
        for a, b, c in T:
            x, y, z = mid(a, b), mid(b, c), mid(c, a)
            nt += [(a, x, z), (b, y, x), (c, z, y), (x, y, z)]
        V, T = np.array(nv), np.array(nt, int)
    _ico_cache[sub] = (V, T)
    return V, T


def tube(pts, rad, col=0xFFFFFF, sides=8, caps=True, squash=1.0, cols=None):
    """Tapered tube along a path. rad: number or list per point. cols: optional colour per point."""
    pts = np.array(pts, F); n = len(pts)
    rad = np.ones(n) * np.array(rad, F)
    tan = np.gradient(pts, axis=0)
    if n > 3 and np.linalg.norm(pts[0] - pts[-1]) < 1e-9: tan[0] = tan[-1] = (pts[1] - pts[-2]) / 2      # a closed ring: both ends must face the same way, or the seam shows
    tan /= np.linalg.norm(tan, axis=1, keepdims=True) + 1e-12
    R = look(tan[0]); P, N, C = [], [], []
    cl = [rgb(col)] * n if cols is None else [rgb(x) for x in cols]
    x, y = R[:, 0], R[:, 1]
    a = np.linspace(0, 2 * np.pi, sides + 1)
    for i in range(n):
        x = x - tan[i] * np.dot(x, tan[i]); x /= np.linalg.norm(x); y = np.cross(tan[i], x)
        rr = np.gradient(rad)[i] / (np.linalg.norm(np.gradient(pts, axis=0)[i]) + 1e-9)
        d = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y * squash
        P.append(pts[i] + d * rad[i]); nn = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y / max(squash, 1e-3) - tan[i] * rr
        N.append(nn / np.linalg.norm(nn, axis=1, keepdims=True)); C.append(np.tile(cl[i], (sides + 1, 1)))
    P = np.concatenate(P); N = np.concatenate(N); C = np.concatenate(C)
    T = _grid_tris(sides + 1, n)
    m = Mesh(P, N, T); m.C[:, :3] = C
    if caps:
        for i, s in ((0, -1), (n - 1, 1)):
            if rad[i] < 1e-4: continue
            # round cap: two rings of a hemisphere
            ring = P[i * (sides + 1):(i + 1) * (sides + 1)] - pts[i]
            prev = None; parts_p, parts_n = [], []
            for ph in (0, 45, 90):
                q = math.radians(ph)
                parts_p.append(pts[i] + ring * math.cos(q) + tan[i] * s * rad[i] * math.sin(q) * 0.9)
                nn = ring / (np.linalg.norm(ring, axis=1, keepdims=True) + 1e-9) * math.cos(q) + tan[i] * s * math.sin(q)
                parts_n.append(nn / (np.linalg.norm(nn, axis=1, keepdims=True) + 1e-9))
            m = m + Mesh(np.concatenate(parts_p), np.concatenate(parts_n), _grid_tris(sides + 1, 3)).col(cl[i])
    return m.fix()


def cone(a, b, r0, r1=0.0, col=0xFFFFFF, sides=8, tip=None, caps=True, bend=None, segs=1):
    """Straight or bent spike from a to b."""
    a, b = np.array(a, F), np.array(b, F)
    n = max(2, segs + 1); t = np.linspace(0, 1, n)
    p = a + (b - a) * t[:, None]
    if bend is not None: p = p + np.array(bend, F) * (np.sin(t * np.pi / 2) ** 2)[:, None] * 0 + np.array(bend, F) * (t ** 2)[:, None]
    r = r0 + (r1 - r0) * t
    c = [mix(col, tip if tip is not None else col, x) for x in t]
    return tube(p, np.maximum(r, 1e-5), sides=sides, cols=c, caps=caps)


def lathe(prof, sides=16, col=0xFFFFFF, cols=None, axis='y', hard=True, inside=False):
    """Spin a profile [(radius, height), ...] around y. Corners sharper than ~35 degrees stay hard. Faces point away from the axis unless inside."""
    prof = [tuple(p) for p in prof]; n = len(prof)
    a = np.linspace(0, 2 * np.pi, sides + 1); P, N, C, T = [], [], [], []
    seg = []
    for i in range(n - 1):
        (r0, y0), (r1, y1) = prof[i], prof[i + 1]
        d = np.array([y1 - y0, -(r1 - r0)], F); l = np.linalg.norm(d); seg.append(d / l if l > 1e-9 else np.array([0, 1.0]))
    cl = [rgb(col)] * (n - 1) if cols is None else [rgb(c) for c in cols]
    # which way is out: judged by the volume the profile encloses
    vol = sum((prof[i][0] + prof[i + 1][0]) ** 2 * (prof[i + 1][1] - prof[i][1]) for i in range(n - 1))
    if (vol < 0) != inside: seg = [-q for q in seg]
    o = 0
    for i in range(n - 1):
        if abs(prof[i][0] - prof[i + 1][0]) < 1e-9 and abs(prof[i][1] - prof[i + 1][1]) < 1e-9: continue
        for e in (0, 1):
            nn = seg[i]
            j = i - 1 if e == 0 else i + 1
            if 0 <= j < n - 1 and (not hard or np.dot(seg[i], seg[j]) > 0.8): nn = seg[i] + seg[j]; nn = nn / np.linalg.norm(nn)
            r, y = prof[i + e]
            P.append(np.stack([np.cos(a) * r, np.full_like(a, y), np.sin(a) * r], 1))
            N.append(np.stack([np.cos(a) * nn[0], np.full_like(a, nn[1]), np.sin(a) * nn[0]], 1))
            C.append(np.tile(cl[i], (sides + 1, 1)))
        T.append(_grid_tris(sides + 1, 2) + o); o += 2 * (sides + 1)
    m = Mesh(np.concatenate(P), np.concatenate(N), np.concatenate(T)); m.C[:, :3] = np.concatenate(C)
    if axis == 'x': m = m.rot(0, 0, 90)
    if axis == 'z': m = m.rot(90, 0, 0)
    return m.fix()


def rbox(c=(0, 0, 0), s=(1, 1, 1), r=0.08, col=0xFFFFFF, seg=1, taper=(1, 1), top=None):
    """Rounded box. taper scales x,z at the top (car cabins, tapering towers). top: optional top-face colour."""
    s = np.array(s, F); half = s / 2; r = min(r, half.min() * 0.98)
    if r < 1e-4:
        lines = [np.array([-1, 1.0]) * h for h in half]
    else:
        bev = np.sin(np.linspace(0, np.pi / 2, seg + 1))[:-1]
        lines = []
        for h in half:
            q = [-(h - r) - r * math.cos(t) for t in np.linspace(0, math.pi / 2, seg + 1)]
            lines.append(np.array(q + [-x for x in q[::-1]], F))
    P, T, N = [], [], []; o = 0
    for ax in range(3):
        u, v = (ax + 1) % 3, (ax + 2) % 3
        for sg in (-1, 1):
            U, V = np.meshgrid(lines[u], lines[v]); p = np.zeros((U.size, 3), F)
            p[:, u] = U.ravel(); p[:, v] = V.ravel(); p[:, ax] = sg * half[ax]
            if r >= 1e-4:
                inner = np.clip(p, -(half - r), half - r); d = p - inner
                l = np.linalg.norm(d, axis=1, keepdims=True); nn = d / (l + 1e-12); p = inner + nn * r
            else:
                nn = np.zeros_like(p); nn[:, ax] = sg
            P.append(p); N.append(nn); T.append(_grid_tris(len(lines[u]), len(lines[v])) + o); o += len(p)
    P = np.concatenate(P); N = np.concatenate(N)
    m = Mesh(P, N, np.concatenate(T)).col(col)
    if top is not None: m.C[:, :3] = np.where((N[:, 1] > 0.7)[:, None], rgb(top), m.C[:, :3])
    if taper != (1, 1):
        t = (m.P[:, 1] + half[1]) / (2 * half[1])
        m.P[:, 0] *= 1 + (taper[0] - 1) * t; m.P[:, 2] *= 1 + (taper[1] - 1) * t
        m = m.fix(); m = m.renormal() if r < 1e-4 else m
    m.P += np.array(c, F)
    return m.fix()


def box(c=(0, 0, 0), s=(1, 1, 1), col=0xFFFFFF, top=None, taper=(1, 1)):
    return rbox(c, s, 0, col, top=top, taper=taper)


def slab(outline, depth=0.1, col=0xFFFFFF, bevel=0.0, edge=None, plane='xy'):
    """Extruded 2D outline (fins, stars, wings, signs). Outline counter-clockwise or not, convex-ish or star-shaped about its centroid."""
    o = np.array(outline, F); n = len(o); c = o.mean(0)
    parts = []
    for s in (-1, 1):
        inner = c + (o - c) * (1 - bevel)
        P = np.concatenate([[[c[0], c[1], s * depth / 2]], np.column_stack([inner, np.full(n, s * depth / 2)])])
        N = np.tile([0, 0, float(s)], (n + 1, 1))
        T = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)]
        parts.append(Mesh(P, N, T).col(col))
    d = np.roll(o, -1, 0) - o; en = np.column_stack([d[:, 1], -d[:, 0]]); en /= np.linalg.norm(en, axis=1, keepdims=True) + 1e-12
    if ((o + en * 1e-3 - c) ** 2).sum() < ((o - c) ** 2).sum(): en = -en
    ec = rgb(edge if edge is not None else col)
    for i in range(n):
        j = (i + 1) % n
        z = depth / 2 * (1 if bevel == 0 else 0.55)
        P = np.array([[*o[i], -z], [*o[j], -z], [*o[j], z], [*o[i], z]], F)
        parts.append(Mesh(P, np.tile([*en[i], 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]).col(ec))
        if bevel:
            for s in (-1, 1):
                ii = c + (o - c) * (1 - bevel)
                P = np.array([[*o[i], s * z], [*o[j], s * z], [*ii[j], s * depth / 2], [*ii[i], s * depth / 2]], F)
                nn = np.array([en[i][0], en[i][1], s * 1.0]); nn /= np.linalg.norm(nn)
                parts.append(Mesh(P, np.tile(nn, (4, 1)), [(0, 1, 2), (0, 2, 3)]).col(ec))
    m = Mesh.join(parts)
    if plane == 'yz': m = m.mat(np.array([[0, 0, 1], [0, 1, 0], [1, 0, 0]], F))     # outline (z,y) standing in the yz plane
    if plane == 'xz': m = m.mat(np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]], F))     # outline (x,z) lying flat
    return m.fix()


def sheet(fn, nu, nv, col=0xFFFFFF, two=True, wrap=False):
    """Parametric surface fn(u, v) -> (n,3) for u,v in 0..1 grids (leaves, petals, cloth)."""
    u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv)); P = np.asarray(fn(u.ravel(), v.ravel()), F)
    T = _grid_tris(nu, nv); a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; fnn = np.cross(b - a, c - a); N = np.zeros_like(P)
    for k in range(3): np.add.at(N, T[:, k], fnn)
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    m = Mesh(P, N, T)
    m.uv = np.column_stack([u.ravel(), v.ravel()])
    if callable(col): m.C[:, :3] = col(u.ravel(), v.ravel())
    else: m = m.col(col)
    if two:
        b = m.copy(); b.N = -b.N; b.T = b.T[:, ::-1]; m = Mesh.join([m, b])
    return m


def disc(c=(0, 0, 0), r=0.5, col=0xFFFFFF, sides=16, n=(0, 1, 0), col2=None):
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False); r = np.ones(2) * np.array(r, F)
    P = np.concatenate([[[0, 0, 0]], np.column_stack([np.cos(a) * r[0], np.sin(a) * r[1], np.zeros(sides)])])
    m = Mesh(P, np.tile([0, 0, 1.0], (sides + 1, 1)), [(0, 1 + i, 1 + (i + 1) % sides) for i in range(sides)]).col(col)
    if col2 is not None: m.C[1:, :3] = rgb(col2)
    m = m.mat(look(n)); m.P += np.array(c, F); return m.fix()


# ------------------------------------------------------------------------------------------------ sculpting with distance fields

class E:
    """Ellipsoid. c centre, r radii, rot euler degrees."""
    def __init__(self, c, r, col=0xFFFFFF, rot=None, k=None):
        self.c = np.array(c, F); self.r = np.ones(3) * np.array(r, F); self.col = rgb(col); self.R = None if rot is None else rotm(*rot)

    def d(self, p):
        q = p - self.c
        if self.R is not None: q = q @ self.R
        a = np.linalg.norm(q / self.r, axis=1); b = np.linalg.norm(q / self.r ** 2, axis=1)
        return a * (a - 1) / (b + 1e-9)

    def box(self):
        m = self.r.max() if self.R is not None else self.r
        return self.c - m, self.c + m


class Cap:
    """Tapered capsule from a to b."""
    def __init__(self, a, b, ra, rb=None, col=0xFFFFFF):
        self.a, self.b = np.array(a, F), np.array(b, F); self.ra, self.rb = ra, ra if rb is None else rb; self.col = rgb(col)

    def d(self, p):
        ab = self.b - self.a; t = np.clip(((p - self.a) @ ab) / (ab @ ab + 1e-12), 0, 1)
        return np.linalg.norm(p - self.a - t[:, None] * ab, axis=1) - (self.ra + (self.rb - self.ra) * t)

    def box(self):
        r = max(self.ra, self.rb); return np.minimum(self.a, self.b) - r, np.maximum(self.a, self.b) + r


class Bx:
    """Rounded box."""
    def __init__(self, c, s, r=0.05, col=0xFFFFFF, rot=None):
        self.c = np.array(c, F); self.h = np.array(s, F) / 2; self.r = min(r, self.h.min() * 0.95); self.col = rgb(col); self.R = None if rot is None else rotm(*rot)

    def d(self, p):
        q = p - self.c
        if self.R is not None: q = q @ self.R
        q = np.abs(q) - (self.h - self.r)
        return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - self.r

    def box(self):
        m = np.linalg.norm(self.h) if self.R is not None else self.h
        return self.c - m, self.c + m


class Tor:
    """Torus around y."""
    def __init__(self, c, R, r, col=0xFFFFFF, rot=None):
        self.c = np.array(c, F); self.Rr, self.r = R, r; self.col = rgb(col); self.M = None if rot is None else rotm(*rot)

    def d(self, p):
        q = p - self.c
        if self.M is not None: q = q @ self.M
        return np.hypot(np.hypot(q[:, 0], q[:, 2]) - self.Rr, q[:, 1]) - self.r

    def box(self):
        m = self.Rr + self.r; return self.c - m, self.c + m


def sym(parts):
    """Mirror a list of distance shapes across x."""
    import copy
    out = list(parts)
    for p in parts:
        q = copy.copy(p)
        for a in ('c', 'a', 'b'):
            if hasattr(q, a): v = getattr(q, a).copy(); v[0] *= -1; setattr(q, a, v)
        for a in ('R', 'M'):
            if getattr(q, a, None) is not None: S = np.diag([-1.0, 1, 1]); setattr(q, a, S @ getattr(q, a) @ S)
        out.append(q)
    return out


CAVITY = np.zeros(0)


def blob(parts, k=0.05, res=24, cut=(), kcut=0.02, kc=None, bump=None, cutcol=None):
    """
    Melt distance shapes together (smooth union), carve `cut` shapes out, and mesh the result: a clay-like sculpt with
    true smooth normals and colours that blend where the pieces meet. res = cells along the longest side.
    bump(p) adds surface relief (positive = outward).
    """
    kc = kc or k * 0.7
    lo = np.min([p.box()[0] for p in parts], 0) - k * 2; hi = np.max([p.box()[1] for p in parts], 0) + k * 2
    cols = np.stack([p.col for p in parts])

    def f(p):
        D = np.stack([q.d(p) for q in parts])
        m = D.min(0); v = m - k * np.log(np.exp(-(D - m) / k).sum(0))
        for q in cut:
            c = -q.d(p); a = np.maximum(v, c); v = a + kcut * np.log(np.exp((v - a) / kcut) + np.exp((c - a) / kcut))
        if bump is not None: v = v - bump(p)
        return v
    h = (hi - lo).max() / res
    n = np.ceil((hi - lo) / h).astype(int) + 3
    ax = [lo[i] - h + np.arange(n[i]) * h for i in range(3)]
    G = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)
    V = np.concatenate([f(G[i:i + 60000]) for i in range(0, len(G), 60000)]).reshape(n)
    P, T = _nets(V, np.array([a[0] for a in ax]), h)
    e = h * 0.05

    def grad(p):
        g = np.zeros_like(p)
        for i in range(3):
            d = np.zeros(3); d[i] = e; g[:, i] = (f(p + d) - f(p - d)) / (2 * e)
        return g
    for _ in range(4):
        g = grad(P); l2 = (g * g).sum(1) + 1e-9
        step = np.clip(f(P) / l2, -h, h); P = P - g * step[:, None]
    g = grad(P); N = g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-12)
    D = np.stack([q.d(P) for q in parts]); w = np.exp(-(D - D.min(0)) / kc); w /= w.sum(0)
    m = Mesh(P, N, T); m.C[:, :3] = w.T @ cols
    global CAVITY; CAVITY = np.zeros(len(P))
    if cutcol is not None and len(cut):
        # the hole darkens with depth, starting behind the lip: the lip itself keeps its skin and its clean edge (hero.skin reads CAVITY too)
        dm = D.min(0); deep = k * np.log(np.exp(-(D - dm) / k).sum(0)) - dm
        CAVITY = smooth(kcut * 1.5, kcut * 1.5 + h * 1.9, deep); m.C[:, :3] += (rgb(cutcol) - m.C[:, :3]) * CAVITY[:, None]
    return m.fix()


_corner = np.array([(0, 0, 0), (1, 0, 0), (0, 1, 0), (1, 1, 0), (0, 0, 1), (1, 0, 1), (0, 1, 1), (1, 1, 1)], int)
_edges = [(0, 1), (2, 3), (4, 5), (6, 7), (0, 2), (1, 3), (4, 6), (5, 7), (0, 4), (1, 5), (2, 6), (3, 7)]


def _nets(V, org, h):
    s = V < 0; nx, ny, nz = V.shape
    cnt = sum(s[i:nx - 1 + i, j:ny - 1 + j, k:nz - 1 + k].astype(int) for i, j, k in _corner)
    act = (cnt > 0) & (cnt < 8); cells = np.argwhere(act)
    idx = -np.ones(act.shape, int); idx[act] = np.arange(len(cells))
    acc = np.zeros((len(cells), 3)); w = np.zeros(len(cells))
    cv = [V[cells[:, 0] + o[0], cells[:, 1] + o[1], cells[:, 2] + o[2]] for o in _corner]
    for a, b in _edges:
        fa, fb = cv[a], cv[b]; x = (fa < 0) != (fb < 0); t = np.where(x, fa / (fa - fb + 1e-30), 0)
        acc += np.where(x[:, None], _corner[a] + t[:, None] * (_corner[b] - _corner[a]), 0); w += x
    P = org + h * (cells + acc / w[:, None]); T = []
    for ax in range(3):
        u, v = (ax + 1) % 3, (ax + 2) % 3
        lo = [slice(None)] * 3; hi = [slice(None)] * 3; lo[ax] = slice(0, -1); hi[ax] = slice(1, None)
        cr = s[tuple(lo)] != s[tuple(hi)]; e = np.argwhere(cr)
        ok = (e[:, u] > 0) & (e[:, v] > 0) & (e[:, u] < V.shape[u] - 1) & (e[:, v] < V.shape[v] - 1); e = e[ok]
        q = []
        for du, dv in ((0, 0), (-1, 0), (-1, -1), (0, -1)):
            c = e.copy(); c[:, u] += du; c[:, v] += dv; q.append(idx[c[:, 0], c[:, 1], c[:, 2]])
        q = np.stack(q, 1); q = q[(q >= 0).all(1)]
        # split each quad along its shorter diagonal
        d1 = np.linalg.norm(P[q[:, 0]] - P[q[:, 2]], axis=1); d2 = np.linalg.norm(P[q[:, 1]] - P[q[:, 3]], axis=1); m = d1 <= d2
        T += [q[m][:, [0, 1, 2]], q[m][:, [0, 2, 3]], q[~m][:, [0, 1, 3]], q[~m][:, [1, 2, 3]]]
    return P, np.concatenate(T)


# ------------------------------------------------------------------------------------------------ character helpers

def eye(c, r, look_dir=(0, 0.35, 1), iris=0x22313F, pupil=0x0B0E14, white=0xFFFFFF, iris_a=44, pupil_a=27, glint=True, glow=0.0, sides=16, lid=None, lid_a=62):
    """Cartoon eyeball with crisp rings: white, iris, pupil and a highlight. lid = optional upper-lid colour (sleepy or angry)."""
    def ring(a0, a1, col, n=2, lift=1.0):
        t = np.radians(np.linspace(a0, a1, n + 1)); prof = [(math.sin(x) * lift, math.cos(x) * lift) for x in t]
        return lathe(prof, sides, col, hard=False)
    parts = [ring(0.0, pupil_a, pupil, 2), ring(pupil_a, iris_a, iris, 1), ring(iris_a, 180, white, 5)]
    m = Mesh.join(parts); m.N = m.P / (np.linalg.norm(m.P, axis=1, keepdims=True) + 1e-9)
    m = m.rot(90, 0, 0)            # y axis -> z axis
    m = m.mat(look(look_dir)).scale(r)
    if glint:
        up = np.array([0.0, 1, 0]); d = np.array(look_dir, F); d /= np.linalg.norm(d)
        side = np.cross(up, d); side /= np.linalg.norm(side) + 1e-9; v = np.cross(d, side)
        g = d * 0.86 + v * 0.40 - side * 0.30; g /= np.linalg.norm(g)
        m = m + ball(g * r * 0.93, r * 0.2, 0xFFFFFF, 1).mask(glow=0.8)
    m.P += np.array(c, F)
    m = m.mask(gloss=0.95)
    if glow: m.A[:, 1] = np.maximum(m.A[:, 1], glow)
    if lid is not None:
        t = np.radians(np.linspace(0, lid_a, 4)); lm = lathe([(math.sin(x) * 1.1, math.cos(x) * 1.1) for x in t], sides, lid, hard=False)
        lm = lm.rot(-18, 0, 0).scale(r); lm.P += np.array(c, F); m = m + lm
    return m.fix()


def eyes(c, r, **kw):
    """A mirrored pair; c is the right eye."""
    d = np.array(kw.pop('look_dir', (0.15, 0.35, 1)), F)
    a = eye(c, r, look_dir=d, **kw); b = eye((-c[0], c[1], c[2]), r, look_dir=(-d[0], d[1], d[2]), **kw)
    return a + b


def tooth(p, d, l, r, col=0xFFF6E0, sides=5):
    p = np.array(p, F); d = np.array(d, F); d /= np.linalg.norm(d)
    return cone(p, p + d * l, r, r * 0.08, col, sides, caps=False).mask(gloss=0.7)


def spots(m, centres, r, col, soft=0.25, glow=None):
    """Paint round spots on an existing mesh."""
    m = m.copy(); r = np.ones(len(centres)) * np.array(r, F)
    for c, rr in zip(np.array(centres, F), r):
        d = np.linalg.norm(m.P - c, axis=1); a = 1 - smooth(rr * (1 - soft), rr * (1 + soft), d)
        m.C[:, :3] = m.C[:, :3] * (1 - a[:, None]) + rgb(col) * a[:, None]
        if glow is not None: m.A[:, 1] = np.maximum(m.A[:, 1], a * glow)
    return m


def fib(n, i=None):
    i = np.arange(n) if i is None else np.asarray(i)
    y = 1 - (i + 0.5) / n * 2; r = np.sqrt(np.maximum(0, 1 - y * y)); a = i * 2.399963
    return np.stack([np.cos(a) * r, y, np.sin(a) * r], -1)


# ------------------------------------------------------------------------------------------------ files

def png(path, img):
    img = np.asarray(img)
    if img.dtype != np.uint8: img = (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)
    h, w = img.shape[:2]; ch = 1 if img.ndim == 2 else img.shape[2]
    raw = np.zeros((h, 1 + w * ch), np.uint8); raw[:, 1:] = img.reshape(h, w * ch)

    def chunk(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    ct = {1: 0, 2: 4, 3: 2, 4: 6}[ch]
    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, ct, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw.tobytes(), 6)) + chunk(b'IEND', b''))


def pack(models, path):
    """Interleaved vertex data the game uploads straight to the GPU (28 bytes a vertex)."""
    out = [b'OMXP', struct.pack('<II', 2, len(models))]
    dt = np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('a', 'u1', 4), ('w', 'i1', 4)])
    tv = tt = 0
    for name, m in models.items():
        m = m.fix(); n = len(m.P)
        assert n < 65536, name
        v = np.zeros(n, dt); v['p'] = m.P
        v['n'][:, :3] = np.clip(np.round(m.N * 127), -127, 127)
        v['c'] = np.clip(np.round(m.C * 255), 0, 255); v['a'] = np.clip(np.round(m.A * 255), 0, 255); v['w'] = np.clip(np.round(m.W * 127), -127, 127)
        idx = m.T.reshape(-1).astype('<u2'); b = name.encode()
        lo, hi = m.bounds()
        blk = struct.pack('<B', len(b)) + b + struct.pack('<II6f', n, len(idx), *lo, *hi)
        out.append(blk); out.append(v.tobytes()); out.append(idx.tobytes()); tv += n; tt += len(idx) // 3
    data = b''.join(out)
    with open(path, 'wb') as f: f.write(data)
    return tv, tt, len(data)


# ------------------------------------------------------------------------------------------------ preview renderer (same lighting idea as the Unity shader)

def lin(c): return np.asarray(c, F) ** 2.2


def _raster(X, Y, Z, W, H):
    """Vectorised z-buffer with perspective-correct depth. Returns covered pixel ids, barycentric weights and triangle ids."""
    area = (X[:, 1] - X[:, 0]) * (Y[:, 2] - Y[:, 0]) - (X[:, 2] - X[:, 0]) * (Y[:, 1] - Y[:, 0])
    x0 = np.clip(np.floor(X.min(1)).astype(int), 0, W - 1); x1 = np.clip(np.ceil(X.max(1)).astype(int), 0, W - 1)
    y0 = np.clip(np.floor(Y.min(1)).astype(int), 0, H - 1); y1 = np.clip(np.ceil(Y.max(1)).astype(int), 0, H - 1)
    size = np.maximum(x1 - x0, y1 - y0) + 1
    ok = (area > 1e-9) & (Z.min(1) > 1e-3) & (X.max(1) > 0) & (X.min(1) < W) & (Y.max(1) > 0) & (Y.min(1) < H)      # clockwise front faces only, like the game
    I = 1.0 / np.maximum(Z, 1e-6); zb = np.zeros(W * H); tb = -np.ones(W * H, int); wb = np.zeros((W * H, 3)); prev = 0
    for s in (3, 6, 12, 24):
        sel = np.nonzero(ok & (size > prev) & (size <= s))[0]; prev = s
        if not len(sel): continue
        gx, gy = np.meshgrid(np.arange(s), np.arange(s)); gx = gx.ravel(); gy = gy.ravel(); step = max(1, 1200000 // (s * s))
        for i in range(0, len(sel), step):
            t = sel[i:i + step]; px = x0[t][:, None] + gx[None]; py = y0[t][:, None] + gy[None]; cx, cy = px + 0.5, py + 0.5; q = area[t][:, None]
            w0 = ((X[t, 1:2] - cx) * (Y[t, 2:3] - cy) - (X[t, 2:3] - cx) * (Y[t, 1:2] - cy)) / q; w1 = ((X[t, 2:3] - cx) * (Y[t, 0:1] - cy) - (X[t, 0:1] - cx) * (Y[t, 2:3] - cy)) / q; w2 = 1 - w0 - w1
            r, c = np.nonzero((w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6) & (px < W) & (py < H))
            ww = np.stack([w0[r, c], w1[r, c], w2[r, c]], 1); tt = t[r]; pp = py[r, c] * W + px[r, c]; iz = (ww * I[tt]).sum(1)
            o = np.argsort(iz, kind='stable'); pp, iz, tt, ww = pp[o], iz[o], tt[o], ww[o]; k = iz > zb[pp]; pp, iz, tt, ww = pp[k], iz[k], tt[k], ww[k]
            zb[pp] = iz; tb[pp] = tt; wb[pp] = ww       # nearest written last
    zb = zb.reshape(H, W); tb = tb.reshape(H, W); wb = wb.reshape(H, W, 3)
    for t in np.nonzero(ok & (size > 24))[0]:
        cx = np.arange(x0[t], x1[t] + 1)[None] + 0.5; cy = np.arange(y0[t], y1[t] + 1)[:, None] + 0.5; q = area[t]; xa, xb, xc = X[t]; ya, yb, yc = Y[t]
        w0 = ((xb - cx) * (yc - cy) - (xc - cx) * (yb - cy)) / q; w1 = ((xc - cx) * (ya - cy) - (xa - cx) * (yc - cy)) / q; w2 = 1 - w0 - w1; iz = w0 * I[t, 0] + w1 * I[t, 1] + w2 * I[t, 2]
        sl = (slice(y0[t], y1[t] + 1), slice(x0[t], x1[t] + 1)); k = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6) & (iz > zb[sl])
        if k.any(): zb[sl][k] = iz[k]; tb[sl][k] = t; wb[sl][k] = np.stack([w0[k], w1[k], w2[k]], 1)
    p = np.nonzero(tb.ravel() >= 0)[0]; t = tb.ravel()[p]; w = wb.reshape(-1, 3)[p] * I[t]; return p, w / w.sum(1, keepdims=True), t


def render(m, w=256, h=256, yaw=205, pitch=32, fov=26, zoom=1.0, bg=None, tint=0xFFFFFF, tint2=0xFFFFFF, sun=(0.45, 0.8, -0.35), sky=0x9FC8FF, ground=0x6A5A78, sunc=0xFFF1DC,
           rim=0xBFE6FF, ss=2, shadow=True, center=None, radius=None, exposure=1.0, anim=None):
    """Software render for contact sheets and UI icons. Returns RGBA floats."""
    W, H = w * ss, h * ss
    P = m.P.copy(); lo, hi = P.min(0), P.max(0)
    c = (lo + hi) / 2 if center is None else np.array(center, F)
    R = np.linalg.norm(P - c, axis=1).max() if radius is None else radius
    dist = R / math.sin(math.radians(fov / 2)) / zoom
    fwd = rotm(pitch, yaw, 0) @ np.array([0, 0, 1.0]); right = rotm(pitch, yaw, 0) @ np.array([1.0, 0, 0]); up = np.cross(fwd, right)
    eyep = c - fwd * dist
    q = P - eyep; x, y, z = q @ right, q @ up, q @ fwd; f = 1 / math.tan(math.radians(fov / 2))
    sx = (x / z * f * (H / W) * 0.5 + 0.5) * W; sy = (0.5 - y / z * f * 0.5) * H
    T = m.T; X, Y, Z = sx[T], sy[T], z[T]
    pix, wts, tri = _raster(X, Y, Z, W, H)
    hit = np.zeros(H * W, bool); hit[pix] = True; hit = hit.reshape(H, W)
    order = np.argsort(pix); pix, wts, tri = pix[order], wts[order], tri[order]
    ii = T[tri]

    def interp(a): return (a[ii] * wts[..., None]).sum(1)
    img_n, img_p, img_c, img_a = interp(m.N), interp(P), interp(m.C), interp(m.A)
    n = img_n; n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9; pp = img_p; col = img_c; att = img_a
    alb = col[:, :3] * (1 + (rgb(tint) - 1) * att[:, :1]) * (1 + (rgb(tint2) - 1) * col[:, 3:4]); alb = lin(alb)
    L = np.array(sun, F); L /= np.linalg.norm(L); L = L[0] * right + L[1] * np.array([0, 1.0, 0]) + L[2] * fwd * 1.0
    L /= np.linalg.norm(L)
    V = eyep - pp; V /= np.linalg.norm(V, axis=1, keepdims=True); Hh = L + V; Hh /= np.linalg.norm(Hh, axis=1, keepdims=True)
    ndl = n @ L; ao = att[:, 3]; sh = np.ones(len(n))
    wrap = smooth(-0.42, 0.85, ndl) * sh
    amb = lin(rgb(ground)) * (1 - (n[:, 1:2] * 0.5 + 0.5)) + lin(rgb(sky)) * (n[:, 1:2] * 0.5 + 0.5)
    out = alb * (lin(rgb(sunc)) * 1.55 * (wrap * (0.55 + 0.45 * ao))[:, None] + amb * 0.62 * ao[:, None])
    sss = np.clip(1 - np.abs(ndl) * 1.6, 0, 1) * 0.22; out += alb ** 1.6 * lin(rgb(sunc)) * sss[:, None] * 1.4
    ndh = np.clip((n * Hh).sum(1), 0, 1); g = att[:, 2]
    out += (np.power(ndh, 90) * 1.5 * g * g + np.power(ndh, 14) * 0.16 * g)[:, None] * (ndl > -0.1)[:, None]
    fr = np.power(1 - np.clip((n * V).sum(1), 0, 1), 3); out += lin(rgb(rim)) * (fr * (0.35 + 0.65 * np.clip(n[:, 1] * 0.5 + 0.6, 0, 1)) * 0.55 * ao)[:, None]
    out += alb * (att[:, 1] * 2.6)[:, None]
    out *= exposure
    out = out * (2.51 * out + 0.03) / (out * (2.43 * out + 0.59) + 0.14) * 0.35 + (1 - np.exp(-out * 1.25)) * 0.65    # soft shoulder, colours stay rich
    out = np.clip(out, 0, 1) ** (1 / 2.2)
    img = np.zeros((H, W, 4)); img[hit, :3] = out; img[hit, 3] = 1
    # downsample with premultiplied alpha
    pm = img.copy(); pm[..., :3] *= pm[..., 3:]
    pm = pm.reshape(h, ss, w, ss, 4).mean((1, 3)); a = pm[..., 3:]
    res = np.concatenate([np.where(a > 0, pm[..., :3] / np.maximum(a, 1e-6), 0), a], -1)
    if bg is not None:
        b = rgb(bg); res[..., :3] = res[..., :3] * res[..., 3:] + b * (1 - res[..., 3:]); res[..., 3] = 1
    return res


def sheet_png(path, models, names=None, cell=200, cols=6, bg=0x2F7F8C, views=((205, 34),), tint=None):
    """Contact sheet: one row block per view."""
    names = names or list(models); rows = math.ceil(len(names) / cols) * len(views)
    img = np.zeros((rows * cell, min(cols, len(names)) * cell, 4)); img[..., :3] = rgb(bg); img[..., 3] = 1
    for vi, (yaw, pitch) in enumerate(views):
        for i, n in enumerate(names):
            r, c = (i // cols) * len(views) + vi, i % cols
            t = (tint or {}).get(n, (0xFFFFFF, 0xFFFFFF))
            img[r * cell:(r + 1) * cell, c * cell:(c + 1) * cell] = render(models[n], cell, cell, yaw=yaw, pitch=pitch, bg=bg, tint=t[0], tint2=t[1])
    png(path, img[..., :3])
