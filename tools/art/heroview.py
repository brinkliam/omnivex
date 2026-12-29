"""Preview helper: hero bodies with their eyes attached."""
import hero as H
from omxart import *
M = {}
TINT = {}


def _mk(n):
    def f():
        b = H.M[n](); c, r, d = H.EYES[n]
        return b + H.eyes(H.M['hero_eye'](), H.M['hero_lid'](), c, r, d)
    return f


for _n in ('hero0', 'hero1', 'hero2', 'hero3', 'hero4', 'hero5'): M[_n] = _mk(_n); TINT[_n] = (0x25D9C2, 0xFF7A3C)
