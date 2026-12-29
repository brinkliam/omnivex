"""What the slimmed versions look like: python slimshow.py <module> <out.png> <names,comma> [cell] [yaw:pitch] [bg] - one column per model, rows: sculpted, near, light "~"."""
import sys, importlib, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from omxart import *
from slim import slim
import build
mod = importlib.import_module(sys.argv[1]); names = sys.argv[3].split(',') if sys.argv[3] != 'all' else list(mod.M); cell = int(sys.argv[4]) if len(sys.argv) > 4 else 240
yaw, pitch = (float(q) for q in (sys.argv[5] if len(sys.argv) > 5 else '12:52').split(':')); bg = int(sys.argv[6], 16) if len(sys.argv) > 6 else 0xE8D2A6
near, far = build.SLIM.get(sys.argv[1], 0.004), build.SMALL.get(sys.argv[1], 0.0125); ms, rows = {}, [[], [], []]
for n in names:
    m = mod.M[n]().fix(); size = (m.P.max(0) - m.P.min(0)).max(); a = slim(m, near * size); b = slim(m, far * size, 0.7) if len(a.T) > 260 else a; print(f'{n:16s} {len(m.T):6d} -> {len(a.T):6d} -> {len(b.T):6d}', flush=True)
    for r, (k, x) in enumerate((('', m), ('.near', a), ('.far', b))): ms[n + k] = x; rows[r].append(n + k)
sheet_png(sys.argv[2], ms, sum(rows, []), cell, len(names), bg, ((yaw, pitch),), {k: getattr(mod, 'TINT', {}).get(k.split('.')[0], (0x2FE0C8, 0xFF9A3C)) for k in ms})
