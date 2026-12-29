"""Contact sheet: python show.py <module> <out.png> [names,comma] [cell] [views] - for looking at models while sculpting."""
import sys, time, importlib, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from omxart import *
mod = importlib.import_module(sys.argv[1]); out = sys.argv[2]
names = sys.argv[3].split(',') if len(sys.argv) > 3 and sys.argv[3] not in ('', 'all') else list(mod.M)
cell = int(sys.argv[4]) if len(sys.argv) > 4 else 200
views = ((205, 42), (25, 58)) if len(sys.argv) <= 5 else tuple(tuple(float(q) for q in v.split(':')) for v in sys.argv[5].split(','))
cols = int(sys.argv[6]) if len(sys.argv) > 6 else 7
bg = int(sys.argv[7], 16) if len(sys.argv) > 7 else 0x3FA7B0
t0 = time.time(); ms = {}
for n in names:
    t = time.time(); m = mod.M[n](); ms[n] = m.fix(); print(f'{n:16s} v {len(m.P):6d}  t {len(m.T):6d}  {time.time() - t:.1f}s', flush=True)
print('built', round(time.time() - t0, 1), 's  verts', sum(len(m.P) for m in ms.values()))
tint = getattr(mod, 'TINT', {})
sheet_png(out, ms, names, cell, cols, bg, views, {n: tint.get(n, (0x2FE0C8, 0xFF9A3C)) for n in names})
print('done', round(time.time() - t0, 1), 's')
