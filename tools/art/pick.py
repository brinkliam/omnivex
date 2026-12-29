"""python pick.py out.png cell yaw:pitch cols bg module.model,module.model ... - contact sheet across modules."""
import sys, os, importlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from omxart import *
out, cell, view, cols, bg, names = sys.argv[1], int(sys.argv[2]), sys.argv[3], int(sys.argv[4]), int(sys.argv[5], 16), sys.argv[6].split(',')
ms, ts = {}, {}
for n in names: mod, f = n.split('.'); mo = importlib.import_module(mod); ms[f] = mo.M[f]().fix(); ts[f] = getattr(mo, 'TINT', {}).get(f, (0x2FE0C8, 0xFF9A3C))
sheet_png(out, ms, list(ms), cell, cols, bg, (tuple(float(q) for q in view.split(':')),), ts); print('ok', out)
