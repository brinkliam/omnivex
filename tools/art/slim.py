"""Takes triangles out of a mesh where nobody can see it: vertices slide into a neighbour, cheapest first, as long as the surface stays within
`err` of where it was and no colour, glow or animation weight is lost. Hard edges and open borders stay exactly as they are.

    slim(mesh, err, details)    err in model units; details: how much a lost colour step counts (bigger = more careful)
"""
from omxart import *


def _weld(m):
    """Vertices that are equal in every respect become one."""
    k = np.round(np.column_stack([m.P * 1e5, m.N * 64, m.C * 128, m.A * 128, m.W * 64])).astype(np.int64)
    _, first, inv = np.unique(k, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1); r = m.copy()
    r.P, r.N, r.C, r.A, r.W = m.P[first], m.N[first], m.C[first], m.A[first], m.W[first]; r.T = inv[m.T]
    t = r.T; r.T = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]; return r


def slim(m, err, details=1.0, rounds=40, least=60):
    m = _weld(m.fix()); P, N, T = m.P, m.N, m.T.copy(); n = len(P); X = np.column_stack([m.C[:, :3] * 1.0, m.C[:, 3:4] * 0.5, m.A[:, :1] * 0.7, m.A[:, 1:2] * 0.8, m.A[:, 2:3] * 0.25, m.A[:, 3:4] * 0.5, m.W * 0.5])
    # vertices that share their place with another one sit on a hard edge or a colour seam
    _, inv, cnt = np.unique(np.round(P * 1e5).astype(np.int64), axis=0, return_inverse=True, return_counts=True); lock = cnt[inv.reshape(-1)] > 1

    def planes(T):
        a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; g = np.cross(b - a, c - a); l = np.linalg.norm(g, axis=1); g = g / np.maximum(l, 1e-15)[:, None]; return g, l * 0.5, -(g * a).sum(1)
    g, ar, d = planes(T); pl = np.column_stack([g, d]); q = (pl[:, :, None] * pl[:, None, :]) * ar[:, None, None]; Q = np.zeros((n, 4, 4)); W = np.zeros(n)
    for k in range(3): np.add.at(Q, T[:, k], q); np.add.at(W, T[:, k], ar)
    e2 = err * err; seen = np.zeros(n)
    for _ in range(rounds):
        if len(T) <= least: break
        E = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); key = np.sort(E, 1); key = key[:, 0] * n + key[:, 1]; uk, uc = np.unique(key, return_counts=True)
        hold = lock.copy(); odd = uk[uc != 2]; hold[odd // n] = True; hold[odd % n] = True
        he = np.concatenate([np.column_stack([uk // n, uk % n]), np.column_stack([uk % n, uk // n])]); v, u = he[:, 0], he[:, 1]
        # what would be lost with v: its own difference from the ring around it
        deg = np.bincount(v, minlength=n); ring = np.zeros_like(X); np.add.at(ring, v, X[u]); ring /= np.maximum(deg, 1)[:, None]; own = np.abs(X - ring).max(1); step = np.abs(X[v] - X[u]).max(1)
        h = np.column_stack([P[u], np.ones(len(u))]); geo = np.einsum('ij,ijk,ik->i', h, Q[v], h) / np.maximum(W[v], 1e-12); L = np.linalg.norm(P[u] - P[v], axis=1)
        cost = geo + (details * (own[v] + seen[v]) * 0.5 * L) ** 2 + (details * step * 0.10 * L) ** 2 + e2 * 0.002 * L / (L.mean() + 1e-12)
        ok = ~hold[v] & (cost < e2); v, u, cost = v[ok], u[ok], cost[ok]
        if len(v) == 0: break
        o = np.lexsort((cost, v)); v, u, cost = v[o], u[o], cost[o]; start = np.r_[0, np.nonzero(np.diff(v))[0] + 1]; vs = v[start]; num = np.diff(np.r_[start, len(v)])
        to = np.full(n, -1); price = np.full(n, np.inf); fn, _, _ = planes(T); hv, hu = he[:, 0], he[:, 1]
        for k in range(4):
            has = num > k; cv = vs[has]; cu = u[start[has] + k]; cc = cost[start[has] + k]; free = to[cv] < 0; cv, cu, cc = cv[free], cu[free], cc[free]
            if len(cv) == 0: continue
            aim = np.full(n, -1); aim[cv] = cu
            # exactly two shared neighbours, or the surface would pinch
            s = aim[hv] >= 0; a, b = hu[s], aim[hv[s]]; kk = np.minimum(a, b) * n + np.maximum(a, b); at = np.minimum(np.searchsorted(uk, kk), len(uk) - 1); hit = (uk[at] == kk) & (a != b); com = np.bincount(hv[s][hit], minlength=n); bad = com != 2
            # no triangle may turn over or become a splinter
            for c in range(3):
                w = T[:, c]; s = np.nonzero(aim[w] >= 0)[0]; w = w[s]; x, y, z = P[aim[w]], P[T[s, (c + 1) % 3]], P[T[s, (c + 2) % 3]]; gone = (T[s, (c + 1) % 3] == aim[w]) | (T[s, (c + 2) % 3] == aim[w])
                nn = np.cross(y - x, z - x); l = np.linalg.norm(nn, axis=1); big = np.maximum(np.maximum(((y - x) ** 2).sum(1), ((z - x) ** 2).sum(1)), ((z - y) ** 2).sum(1)); turn = (nn * fn[s]).sum(1) < 0.55 * l; thin = l < 0.09 * big; bad[w[(turn | thin) & ~gone]] = True
            good = ~bad[cv]; to[cv[good]] = cu[good]; price[cv[good]] = cc[good]
        if (to < 0).all(): break
        # only one change per triangle at a time
        tp = price[T] + np.arange(n)[T] * 1e-18; low = tp.min(1); win = np.zeros(n, bool); win[to >= 0] = True; lose = tp > low[:, None]
        for c in range(3): win[T[:, c][lose[:, c]]] = False
        w = np.nonzero(win)[0]
        if len(w) == 0: break
        np.add.at(Q, to[w], Q[w]); np.add.at(W, to[w], W[w]); np.maximum.at(seen, to[w], (own[w] + seen[w]) * 0.35)
        mp = np.arange(n); mp[w] = to[w]; T = mp[T]; T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
    used = np.unique(T); mp = np.zeros(n, int); mp[used] = np.arange(len(used)); r = m.copy(); r.P, r.N, r.C, r.A, r.W = m.P[used], m.N[used], m.C[used], m.A[used], m.W[used]; r.T = mp[T]; return r


if __name__ == '__main__':
    # python slim.py <out.png> <cell> <yaw:pitch> <err,err,...> module.model ...: the original next to every slimmer version
    import sys, time, importlib
    from omxart import *
    import omxart
    out, cell, view, errs = sys.argv[1], int(sys.argv[2]), sys.argv[3], [float(x) for x in sys.argv[4].split(',')]; yaw, pitch = [float(x) for x in view.split(':')]; rows = []
    for a in sys.argv[5:]:
        mod, name = a.split('.'); m = importlib.import_module(mod).M[name](); size = (m.P.max(0) - m.P.min(0)).max(); row = [m]; note = [len(m.T)]
        for e in errs: t = time.time(); s = slim(m, e * size); row.append(s); note.append(f'{len(s.T)} ({time.time() - t:.1f}s)')
        rows += row; print(name, *note, flush=True)
    ms = {f"{i}": r for i, r in enumerate(rows)}; sheet_png(out, ms, list(ms), cell, len(errs) + 1, 0x3FA7B0, ((yaw, pitch),), {k: (0x2FE0C8, 0xFF9A3C) for k in ms})
