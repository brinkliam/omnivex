"""Every sound effect in Omnivex, sculpted in numpy.

    python sfx.py [name ...]      writes Assets/Omnivex/Resources/Sfx/<name>.wav (variants: <name>_0, <name>_1 ...)

Tuned sounds (pop, star, coin, ding) sit on C, so the game can play melodies with them by changing the pitch.
"""
import sys
from dsp import *

OUT = os.environ.get('OMX_SFX') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Omnivex', 'Resources', 'Sfx')
S = {}
def sfx(f): S[f.__name__] = f; return f


def glide(f, wave_=np.sin): return wave_(TAU * np.cumsum(f) / SR)
def ex(t, k): return np.exp(-t * k)
def wet(x, sec=0.8, amount=0.3, tail=0.6): x = np.concatenate([x, np.zeros(int(tail * SR))]); y = np.stack([x, x], 1); r = reverb(y, sec, 0.5, circular=False).mean(1); return fade(x + r * amount * 1.6, 0.0005, 0.12)
def put(buf, x, at, v=1.0): i = int(at * SR); m = min(len(x), len(buf) - i); buf[i:i + m] += x[:m] * v; return buf
def saw(f, n=24):
    ph = np.cumsum(f) / SR * TAU; top = f.max(); return sum(np.sin(ph * k) / k for k in range(1, int(min(n, SR * 0.45 / top)) + 1))
def voice(f, F, amp): return _norm(sum(bp(saw(f, 40), a, q) * g for a, q, g in F) * amp)
def _norm(x): return x / max(1e-6, np.abs(x).max())
def grains(sec, times, maker): b = np.zeros(int(sec * SR)); [put(b, maker(i), t) for i, t in enumerate(times)]; return b


# ------------------------------------------------------------------ eating

@sfx
def pop():
    o = []
    for v in range(3):
        t = tt(0.13); f = 523.25 * (0.72 + 0.55 * np.minimum(1, t / (0.035 + v * 0.008))); y = glide(f) * ex(t, 30) * np.minimum(1, t / 0.0015) + 0.25 * glide(f * 2.02) * ex(t, 46); y[:90] += noise(90, v) * np.linspace(0.35, 0, 90); o.append(fade(y))
    return o


@sfx
def gulp():
    o = []
    for v in range(3):
        t = tt(0.30); f = (330 + 40 * v) * (1 - 0.72 * (t / 0.30) ** 0.45) * (1 + 0.07 * np.sin(TAU * 21 * t)); y = drive(glide(f) + 0.35 * glide(f * 2), 1.3) * ex(t, 10) * np.minimum(1, t / 0.008); s = sweep_lp(noise(len(t), 40 + v), 3200, 500) * ex(t, 22) * 0.5; o.append(fade(lp(y + s, 2600)))
    return o


@sfx
def crunch():
    o = []
    for v in range(3):
        r = np.random.RandomState(v + 5); ts = np.sort(r.rand(7)) * 0.11
        def g(i): t = tt(0.05); return bp(noise(len(t), 60 + i + v * 9), 1100 + 2600 * r.rand(), 1.2) * ex(t, 95) * (0.6 + 0.6 * r.rand())
        y = grains(0.24, ts, g); t = tt(0.24); y += glide(150 * ex(t, 9) + 60) * ex(t, 24) * 0.7; o.append(fade(y))
    return o


@sfx
def slurp(): t = tt(0.34); u = t / 0.34; y = bp(noise(len(t), 3), 900, 0.7) * (0.6 + 0.4 * np.sin(TAU * (18 + 30 * u) * t)) * np.sin(math.pi * u) ** 0.7; return fade(sweep_lp(y, 500, 4200) + 0.35 * glide(260 + 620 * u ** 2) * np.sin(math.pi * u))


@sfx
def morsel(): t = tt(0.10); return fade(glide(660 + 500 * t / 0.1) * ex(t, 34) * np.minimum(1, t / 0.003) + bp(noise(len(t), 6), 2500, 1) * ex(t, 60) * 0.3)


# ------------------------------------------------------------------ creatures and people that notice you

@sfx
def eek():
    o = []
    for v, (a, b) in enumerate(((620, 1180), (760, 1320), (520, 900), (840, 1480))): t = tt(0.24); u = t / 0.24; f = a + (b - a) * np.sin(math.pi * np.minimum(1, u * 1.15)) ** 0.8; f = f * (1 + 0.03 * np.sin(TAU * 31 * t)); o.append(fade(voice(f, ((950 + 90 * v, 4, 1.0), (2700, 6, 0.7), (3900, 8, 0.25)), np.minimum(1, t / 0.012) * (1 - u) ** 0.7)))
    return o


@sfx
def honk():
    o = []
    for v, (a, b) in enumerate(((392, 494), (330, 415), (523, 659))):
        def one(L): t = tt(L); return lp(saw(np.full(len(t), a), 14) + saw(np.full(len(t), b), 14), 2100) * np.minimum(1, t / 0.008) * np.clip((L - t) / 0.03, 0, 1)
        o.append(fade(put(put(np.zeros(int(0.34 * SR)), one(0.09), 0), one(0.19), 0.13)))
    return o


@sfx
def moo(): t = tt(0.85); u = t / 0.85; f = 118 + 48 * np.sin(math.pi * np.minimum(1, u * 1.3)) - 18 * u; return fade(voice(f, ((330 + 0, 3, 1.0), (760, 5, 0.55), (2300, 8, 0.12)), np.minimum(1, t / 0.09) * (1 - u) ** 0.6))
@sfx
def baa(): t = tt(0.55); u = t / 0.55; f = 400 + 40 * np.sin(math.pi * u); return fade(voice(f, ((820, 4, 1.0), (1750, 6, 0.7), (2900, 8, 0.3)), np.minimum(1, t / 0.03) * (1 - u) ** 0.8 * (0.62 + 0.38 * np.sign(np.sin(TAU * 13 * t)))))
@sfx
def oink():
    def g(i): t = tt(0.13); return voice(210 + 150 * np.sin(math.pi * t / 0.13), ((620, 3, 1.0), (1500, 5, 0.6)), np.sin(math.pi * t / 0.13)) + bp(noise(len(t), i), 900, 1.2) * np.sin(math.pi * t / 0.13) * 0.5
    return fade(grains(0.36, (0, 0.17), g))
@sfx
def cluck():
    def g(i): t = tt(0.07); return voice(1050 - 420 * t / 0.07 + 60 * i, ((1200, 4, 1.0), (2500, 6, 0.5)), ex(t, 30) * np.minimum(1, t / 0.004))
    return fade(grains(0.42, (0, 0.10, 0.19, 0.31), g))
@sfx
def bark():
    o = []
    for v in (0, 1): t = tt(0.15); f = (430 + 140 * v) * (1 + 0.6 * ex(t, 40)) * (1 - 0.5 * t / 0.15); o.append(fade(voice(f, ((720, 3, 1.0), (1500, 5, 0.7), (2900, 7, 0.2)), np.minimum(1, t / 0.006) * ex(t, 17)) + bp(noise(len(t), v), 1400, 1) * ex(t, 40) * 0.25))
    return o
@sfx
def toot(): t = tt(0.75); u = t / 0.75; f = 300 + 330 * np.minimum(1, u * 3.2) + 30 * np.sin(TAU * 7 * t) * u - 140 * np.clip(u - 0.75, 0, 1); return fade(drive(voice(f, ((900, 2, 1.0), (1900, 3, 0.7), (3200, 5, 0.4)), np.minimum(1, t / 0.04) * np.clip((1 - u) * 5, 0, 1)), 2.0))
@sfx
def bleep():
    o = []
    for v, notes in enumerate(((84, 91, 88), (91, 86, 93), (79, 84, 84))): b = np.zeros(int(0.27 * SR)); [put(b, fade(np.sign(np.sin(TAU * hz(n) * tt(0.07))) * ex(tt(0.07), 14)), i * 0.075, 0.6) for i, n in enumerate(notes)]; o.append(lp(b, 6000))
    return o
@sfx
def whale(): t = tt(1.3); u = t / 1.3; f = 210 + 170 * np.sin(math.pi * u) ** 2 + 60 * np.sin(TAU * 1.1 * t); return wet(glide(f) * np.sin(math.pi * u) ** 0.8 + 0.25 * glide(f * 2) * np.sin(math.pi * u), 1.6, 0.5, 0.8)


# ------------------------------------------------------------------ stuff breaking

@sfx
def leaf():
    o = []
    for v in (0, 1, 2):
        r = np.random.RandomState(v + 70)
        def g(i): t = tt(0.06); return hp(noise(len(t), i + 80 + v * 7), 2600, 1) * ex(t, 60) * np.minimum(1, t / 0.004) * r.uniform(0.4, 1)
        o.append(fade(grains(0.28, np.sort(r.rand(6)) * 0.18, g) + bp(noise(int(0.28 * SR), v), 900, 0.8) * ex(tt(0.28), 26) * 0.3))
    return o
@sfx
def clank():
    o = []
    for v, f in enumerate((466, 392, 554)): o.append(fade(tone(f, 0.5, [(1, 1), (0.8, 1.47), (0.7, 2.09), (0.5, 2.56), (0.4, 3.39), (0.3, 5.1)], [9, 11, 14, 17, 22, 30]) + np.pad(noise(200, v) * np.linspace(1, 0, 200) * 0.8, (0, int(0.5 * SR) - 200))))
    return o
@sfx
def glass():
    r = np.random.RandomState(4); b = np.zeros(int(0.6 * SR))
    for i in range(16): f = r.uniform(2200, 7200); put(b, tone(f, 0.2, [(1, 1), (0.4, 1.7)], [26, 40]), 0.32 * r.rand() ** 2, r.uniform(0.3, 1))
    return fade(b + hp(noise(len(b), 3), 5000, 1) * ex(tt(0.6), 34) * 0.7)
@sfx
def splash():
    o = []
    for v in (0, 1):
        r = np.random.RandomState(v); L = 0.7; t = tt(L); y = sweep_lp(noise(len(t), v + 20), 5200, 500, 0.7) * np.minimum(1, t / 0.01) * ex(t, 8)
        for i in range(9): put(y, drop(int(r.randint(70, 92))), 0.08 + 0.45 * r.rand(), 0.25)
        o.append(fade(y))
    return o
@sfx
def zap(): t = tt(0.32); r = noise(len(t), 13); y = np.sign(np.sin(TAU * np.cumsum(120 + 50 * r * 0.3) / SR)) * 0.5 + (np.abs(r) > 1.9) * r * 0.9 + 0.5 * glide(1900 * ex(t, 12) + 300); return fade(hp(y, 260) * ex(t, 11))
@sfx
def boing(): t = tt(0.55); return fade((np.sin(TAU * np.cumsum(170 + 210 * t / 0.55 + 70 * np.sin(TAU * 15 * t) * ex(t, 3)) / SR) + 0.3 * np.sin(TAU * np.cumsum(520 + 160 * np.sin(TAU * 15 * t)) / SR)) * ex(t, 6) * np.minimum(1, t / 0.004))
@sfx
def squeak():
    """A rubber duck: squeezed, then let go."""
    def one(a, b, L, v): t = tt(L); u = t / L; f = a + (b - a) * np.sin(math.pi * 0.5 * np.minimum(1, u * 1.5)) + 26 * np.sin(TAU * 38 * t); return (bp(saw(f, 7), 2100, 1.2) + 0.7 * bp(saw(f, 7), 3900, 2.5) + 0.05 * hp(noise(len(t), 8), 2500)) * np.minimum(1, t / 0.006) * np.clip((L - t) / 0.03, 0, 1) * v
    return fade(put(put(np.zeros(int(0.34 * SR)), one(980, 1650, 0.14, 1.0), 0), one(1500, 860, 0.12, 0.55), 0.18))
@sfx
def puff(): t = tt(0.34); return fade(sweep_lp(noise(len(t), 31), 2400, 350) * np.minimum(1, t / 0.02) * ex(t, 11))
@sfx
def crack():
    o = []
    for v in (0, 1):
        r = np.random.RandomState(v + 30)
        def g(i): t = tt(0.09); return bp(noise(len(t), 90 + i + v * 11), r.uniform(500, 2600), 0.9) * ex(t, 50) * r.uniform(0.5, 1.2)
        t = tt(0.5); o.append(fade(grains(0.5, np.sort(r.rand(9)) * 0.26, g) + glide(95 * ex(t, 5) + 40) * ex(t, 11) * 0.9))
    return o
@sfx
def slam():
    o = []
    for v in (0, 1):
        r = np.random.RandomState(v + 40); t = tt(1.5)
        def g(i): q = tt(0.12); return bp(noise(len(q), 130 + i + v * 17), r.uniform(260, 1900), 0.8) * ex(q, 34) * r.uniform(0.3, 1.0)
        y = grains(1.5, np.sort(r.rand(24) ** 1.6) * 1.05, g); y += drive(glide(78 * ex(t, 3.2) + 30), 2) * ex(t, 3.6) * 1.2 + sweep_lp(noise(len(t), v), 1500, 130) * ex(t, 3.4) * 0.8; o.append(fade(y, 0.001, 0.3))
    return o
@sfx
def boom(): t = tt(1.6); y = drive(glide(105 * ex(t, 5) + 28), 2.4) * ex(t, 3.0) + sweep_lp(noise(len(t), 50), 5200, 160, 0.5) * ex(t, 4.2) * 1.1; y[:300] += noise(300, 2) * np.linspace(1, 0, 300); return fade(drive(y, 1.4), 0.0005, 0.4)


# ------------------------------------------------------------------ fighting

@sfx
def dash(): t = tt(0.40); u = t / 0.40; y = np.zeros(len(t)); n = noise(len(t), 5); y = sweep_lp(n, 700, 5200, 0.5) * np.sin(math.pi * u ** 0.6) ** 1.4; return fade(hp(y, 250) + 0.25 * glide(240 + 380 * u) * np.sin(math.pi * u))
@sfx
def bite():
    o = []
    for v in (0, 1): t = tt(0.20); y = np.zeros(len(t)); put(y, clapper(v), 0.0, 0.9); put(y, clapper(v + 3), 0.045, 1.1); y += glide(130 * ex(t, 12) + 55) * ex(t, 20) * 0.9; o.append(fade(y))
    return o
def clapper(s): t = tt(0.05); return bp(noise(len(t), s + 200), 2300, 0.8) * ex(t, 110) + tone(1450 + 90 * s, 0.05, [(0.5, 1), (0.3, 2.3)], [90, 120])
@sfx
def hurt(): t = tt(0.34); return fade(drive(glide(230 * ex(t, 9) + 60), 2) * ex(t, 9) + bp(noise(len(t), 9), 700, 0.8) * ex(t, 24) * 0.7)
@sfx
def spit(): t = tt(0.17); return fade(glide(980 * ex(t, 11) + 200) * ex(t, 22) + bp(noise(len(t), 17), 1800, 0.8) * ex(t, 34) * 0.7)
@sfx
def gun(): t = tt(0.22); return fade(bp(noise(len(t), 43), 1700, 0.5) * ex(t, 42) + glide(170 * ex(t, 20) + 50) * ex(t, 22) * 0.9)
@sfx
def missile(): t = tt(0.8); u = t / 0.8; return fade(sweep_lp(noise(len(t), 18), 600, 4200) * np.sin(math.pi * u ** 0.5) + 0.2 * glide(500 + 700 * u) * (1 - u))
@sfx
def charge(): t = tt(1.1); u = t / 1.1; f = 110 + 560 * u ** 2; return fade((saw(f, 8) * 0.5 + glide(f * 1.5)) * (0.65 + 0.35 * np.sin(TAU * np.cumsum(8 + 22 * u) / SR)) * np.minimum(1, t / 0.12) * (0.35 + 0.65 * u), 0.002, 0.03)
@sfx
def laser(): t = tt(0.9); return fade(lp(saw(92 + 3 * np.sin(TAU * 6 * t), 30) + saw(np.full(len(t), 138.6), 24) * 0.7, 3800) * (0.8 + 0.2 * np.sin(TAU * 27 * t)) * np.clip((0.9 - t) / 0.2, 0, 1) + hp(noise(len(t), 7), 3000, 1) * 0.12)
@sfx
def vent(): t = tt(0.9); return fade(bp(noise(len(t), 37), 3200, 0.5) * np.minimum(1, t / 0.03) * ex(t, 3.4))
@sfx
def clang(): t = tt(1.0); return fade(tone(196, 1.0, [(1, 1), (0.8, 1.51), (0.8, 2.27), (0.6, 2.93), (0.4, 4.1), (0.3, 5.6)], [4, 5, 6, 8, 11, 16]) + np.pad(noise(260, 1) * np.linspace(1.4, 0, 260), (0, len(t) - 260)))


def beast(sec, base, form, rough, seed, sub_=0.6):
    t = tt(sec); u = t / sec; f = base * (0.8 + 0.7 * np.sin(math.pi * u ** 0.6)) * (1 + 0.05 * np.sin(TAU * 11 * t) + 0.02 * lp(noise(len(t), seed), 60) * 6); y = saw(f, 40) * (1 + rough * np.sin(TAU * (31 + 9 * np.sin(TAU * 2.1 * t)) * t)); y = sum(bp(y, a, q) * g for a, q, g in form) + sub_ * glide(f * 0.5) + bp(noise(len(t), seed + 1), form[0][0] * 1.4, 0.7) * 0.35; e = np.minimum(1, t / 0.12) * (1 - u) ** 0.9; return wet(drive(_norm(y) * e, 2.4), 1.8, 0.35, 0.9)


@sfx
def roar(): return beast(1.9, 82, ((420, 2, 1.0), (900, 3, 0.6), (2400, 5, 0.2)), 0.5, 1)
@sfx
def roar_1(): y = beast(2.2, 95, ((360, 2, 1.0), (820, 3, 0.7), (1900, 5, 0.25)), 0.35, 11); r = np.random.RandomState(3); [put(y, drop(int(r.randint(52, 74))), r.uniform(0.1, 1.9), 0.35) for _ in range(26)]; return y
@sfx
def roar_2():
    """A steam whistle and a shipyard horn in one."""
    t = tt(1.9); u = t / 1.9; e = np.minimum(1, t / 0.05) * np.clip((1 - u) * 4, 0, 1); y = lp(sum(saw(np.full(len(t), f) * (1 - 0.03 * ex(t, 9)), 26) for f in (73.4, 110, 116.5, 146.8)), 1700) * e; return wet(drive(_norm(y) * 0.9, 2) + bp(noise(len(t), 3), 2600, 0.8) * ex(t, 3) * 0.2, 1.8, 0.4, 0.9)
@sfx
def roar_3():
    t = tt(2.0); u = t / 2.0; f = 55 * (1 + 0.5 * np.minimum(1, u * 6)) * (1 + 0.5 * (u > 0.45)); y = saw(f, 40) + saw(f * 1.007, 40) + 0.6 * saw(f * 1.5, 26); y = sweep_lp(y, 400, 3600, 0.6) * np.minimum(1, t / 0.03) * np.clip((1 - u) * 3, 0, 1) * (0.75 + 0.25 * np.sign(np.sin(TAU * 12 * t))); return wet(drive(_norm(y), 2), 1.6, 0.35, 0.8)
@sfx
def roar_4(): y = beast(2.6, 48, ((210, 1.6, 1.0), (520, 2, 0.8), (1300, 4, 0.25)), 0.6, 21, 1.0); t = tt(len(y) / SR)[:len(y)]; return fade(_norm(y) + lp(noise(len(y), 5), 160) * 2.0 * np.minimum(1, t / 0.3) * ex(t, 1.0), 0.002, 0.3)
@sfx
def roar_5():
    t = tt(2.8); u = t / 2.8; y = sum(voice(np.full(len(t), f) * (1 + 0.05 * u * (i % 2 * 2 - 1)), ((520, 3, 1.0), (1000, 5, 0.6), (2700, 8, 0.3)), np.minimum(1, t / 0.3) * (1 - u) ** 0.7) for i, f in enumerate((65.4, 98, 103.8, 155.6, 233))); return wet(_norm(y) + 0.6 * glide(46 - 10 * u) * (1 - u), 2.6, 0.7, 1.2)


# ------------------------------------------------------------------ rewards: all in C, bright and short

def seq(notes, step, inst, sec=0.5, tail=1.0, vols=None):
    b = np.zeros(int((step * len(notes) + tail) * SR))
    for i, n in enumerate(notes):
        for m in (n if isinstance(n, (tuple, list)) else (n,)): put(b, inst(m, sec), i * step, (vols[i] if vols else 1.0))
    return b


@sfx
def ding(): b = bell(84)[:len(glock(84))]; return fade(b * 0.7 + glock(84), 0.0005, 0.2)
@sfx
def star(): return wet(seq((84, 91), 0.05, glock, vols=(0.7, 1.0), tail=0.8), 0.9, 0.3, 0.3)
@sfx
def coin(): return fade(seq((88, 95), 0.055, glock, tail=0.35, vols=(0.7, 1)))
@sfx
def coins():
    r = np.random.RandomState(8); b = np.zeros(int(1.2 * SR)); [put(b, glock(int(r.choice((84, 88, 91, 95, 96)))), i * 0.055 + 0.01 * r.rand(), 0.5 + 0.4 * r.rand()) for i in range(13)]; return fade(b, 0.001, 0.2)
@sfx
def yum(): return fade(seq(((72, 76), (79, 84)), 0.075, marimba, tail=0.5))
@sfx
def callout():
    """Behind the big words: a bouncy brass stab with sparkle."""
    b = np.zeros(int(0.9 * SR))
    for n in (60, 67, 72, 76): put(b, lead(n, 0.16, kind='brass', slide=1.5), 0, 0.4)
    for i, n in enumerate((84, 88, 91)): put(b, glock(n), 0.03 + i * 0.045, 0.45)
    put(b, clap(), 0, 0.5); return wet(b, 0.7, 0.25, 0.2)
@sfx
def feast_on():
    b = np.zeros(int(1.9 * SR)); t = tt(0.55); u = t / 0.55; put(b, sweep_lp(noise(len(t), 2), 400, 7000) * u ** 1.5 * 0.6 + glide(200 + 900 * u ** 2) * u * 0.4, 0)
    for n in (48, 60, 64, 67, 72, 79): put(b, lead(n, 0.55, kind='brass', slide=0.8), 0.55, 0.32)
    put(b, kick(0.8), 0.55, 1.2); put(b, crash(), 0.55, 0.5); [put(b, glock(n), 0.60 + i * 0.05, 0.4) for i, n in enumerate((84, 88, 91, 96, 100))]; return wet(b, 1.2, 0.3, 0.3)
@sfx
def feast_off(): t = tt(0.6); u = t / 0.6; return fade(lp(saw(520 * (1 - 0.72 * u), 12), 1800) * (1 - u) * 0.7)
@sfx
def tier():
    """You just got bigger: a rush of air, a thump and a run up the scale."""
    b = np.zeros(int(1.5 * SR)); t = tt(0.3); put(b, sweep_lp(noise(len(t), 12), 500, 6000) * (t / 0.3) ** 2 * 0.5, 0); put(b, kick(0.75), 0.28, 1.1)
    for i, n in enumerate((60, 64, 67, 72, 76, 79, 84)): put(b, kalimba(n + 12), 0.28 + i * 0.045, 0.55); put(b, marimba(n), 0.28 + i * 0.045, 0.35)
    for n in (60, 67, 76): put(b, lead(n, 0.5, kind='brass', slide=1.0), 0.28, 0.20)
    return wet(b, 1.2, 0.35, 0.3)
@sfx
def evolve():
    b = np.zeros(int(2.8 * SR)); n = int(2.2 * SR); t = np.arange(n) / SR; u = t / 2.2
    for i, m in enumerate((48, 55, 60, 64, 71, 74)): f = hz(m) * 2 ** (u * 0 + (-0.12 * np.exp(-t * 3))); put(b, (glide(f) + 0.4 * glide(f * 2.003) + 0.2 * glide(f * 3)) * np.minimum(1, t / (0.15 + i * 0.05)) * np.clip((2.2 - t) / 1.2, 0, 1), i * 0.05, 0.25)
    for i, m in enumerate((72, 76, 79, 83, 86, 91, 95, 98)): put(b, bell(m), 0.25 + i * 0.085, 0.22)
    put(b, sweep_lp(noise(int(0.8 * SR), 9), 600, 8000) * np.linspace(0, 1, int(0.8 * SR)) ** 2 * 0.25, 0); put(b, kick(0.7), 0.02, 0.8); return wet(b, 2.2, 0.5, 0.4)
@sfx
def hunt(): b = seq((67, 72, 76, (79, 84)), 0.085, marimba, tail=0.9, vols=(0.8, 0.8, 0.9, 1.1)); [put(b, glock(n), 0.26 + i * 0.05, 0.4) for i, n in enumerate((91, 96, 100))]; [put(b, lead(n, 0.35, kind='brass'), 0.255, 0.16) for n in (60, 67, 76)]; return wet(b, 1.0, 0.3, 0.2)
@sfx
def win():
    b = np.zeros(int(3.6 * SR)); T = (0, 0.16, 0.32, 0.48, 0.80, 0.96, 1.28)
    for tm, ch in zip(T, ((60, 64, 67), (60, 64, 67), (60, 64, 67), (65, 69, 72), (67, 71, 74), (65, 69, 72), (72, 76, 79, 84))):
        L = 1.4 if tm > 1.2 else 0.13
        for n in ch: put(b, lead(n, L, kind='brass', slide=0.5), tm, 0.26)
        put(b, kick(), tm, 0.7); put(b, snare(), tm, 0.25)
    put(b, crash(), 1.28, 0.6); [put(b, glock(n), 1.30 + i * 0.07, 0.35) for i, n in enumerate((84, 88, 91, 96, 100, 103))]; put(b, bass(36, 1.2), 1.28, 0.5); return wet(b, 1.6, 0.35, 0.2)
@sfx
def lose(): b = np.zeros(int(2.4 * SR)); [put(b, lead(n, 0.42 if i < 3 else 1.1, kind='soft', slide=-0.6, vib=0.012), i * 0.34, 0.6) for i, n in enumerate((67, 66, 65, 60))]; [put(b, pluck(n), i * 0.34, 0.5) for i, n in enumerate((48, 47, 46, 41))]; return wet(b, 1.4, 0.35, 0.2)
@sfx
def revive(): t = tt(0.9); u = t / 0.9; b = np.zeros(int(2.4 * SR)); put(b, (sweep_lp(noise(len(t), 3), 300, 6500) * 0.5 + glide(110 + 440 * u ** 2) * 0.4) * u ** 2, 0); [put(b, bell(n), 0.9 + i * 0.03, 0.35) for i, n in enumerate((60, 67, 72, 76, 84))]; put(b, kick(0.8), 0.9, 1.0); return wet(b, 1.8, 0.45, 0.2)
@sfx
def sting(): b = np.zeros(int(2.8 * SR)); [put(b, lead(n, 1.3, kind='brass', slide=0.3), 0.02 * i, 0.22) for i, n in enumerate((36, 48, 55, 60, 63, 67))]; put(b, taiko(31), 0, 1.0); put(b, crash(), 0, 0.5); [put(b, bell(n), 0.12 + i * 0.09, 0.2) for i, n in enumerate((72, 75, 79, 84))]; return wet(b, 2.0, 0.45, 0.3)
@sfx
def warn():
    b = np.zeros(int(1.5 * SR))
    for i in range(3): t = tt(0.42); put(b, fade(lp(saw(np.where(t < 0.21, 392.0, 311.1), 12), 2200) * 0.7, 0.01, 0.04), i * 0.46)
    return wet(b, 1.2, 0.25, 0.3)
@sfx
def heart(): b = np.zeros(int(0.5 * SR)); [put(b, fade(glide(62 * ex(tt(0.2), 6) + 34) * ex(tt(0.2), 17)), a, v) for a, v in ((0, 1), (0.17, 0.75))]; return b


# ------------------------------------------------------------------ interface

@sfx
def tap(): t = tt(0.06); return fade(glide(720 + 260 * t / 0.06) * ex(t, 60) + bp(noise(len(t), 2), 3000, 1) * ex(t, 160) * 0.4)
@sfx
def back(): t = tt(0.07); return fade(glide(640 - 240 * t / 0.07) * ex(t, 48))
@sfx
def swish(): t = tt(0.20); u = t / 0.20; return fade(sweep_lp(noise(len(t), 6), 900, 5200) * np.sin(math.pi * u) * 0.8)
@sfx
def card(): b = np.zeros(int(0.26 * SR)); put(b, swish(), 0, 0.7); put(b, marimba(76), 0.07, 0.5); return b
@sfx
def pick(): return wet(seq((72, 79, 84), 0.055, kalimba, tail=0.7, vols=(0.8, 0.9, 1.0)) + seq((60, 67, 72), 0.055, marimba, tail=0.7), 0.9, 0.3, 0.2)
@sfx
def buy(): b = np.zeros(int(0.9 * SR)); put(b, rim(), 0, 0.7); put(b, rim(), 0.06, 0.7); [put(b, bell(n), 0.10, 0.4) for n in (79, 84, 88)]; [put(b, glock(n), 0.13 + i * 0.05, 0.4) for i, n in enumerate((91, 96, 100))]; return wet(b, 0.8, 0.25, 0.2)
@sfx
def error(): return fade(seq((55, 51), 0.10, lambda m, s: lp(lead(m, 0.09, kind='square'), 1500), tail=0.15))
@sfx
def shake():
    o = []
    for v in (0, 1): r = np.random.RandomState(v); o.append(fade(grains(0.30, np.sort(r.rand(6)) * 0.22, lambda i: tone(500 + 700 * r.rand(), 0.08, [(1, 1), (0.5, 2.4)], [50, 70]) * r.uniform(0.4, 1))))
    return o
@sfx
def hatch():
    b = np.zeros(int(1.6 * SR)); put(b, crack()[0], 0, 0.8); put(b, pop()[1], 0.12, 1.0); put(b, slurp(), 0.10, 0.5); [put(b, bell(n), 0.20 + i * 0.05, 0.28) for i, n in enumerate((72, 76, 79, 84, 88, 91))]; put(b, kick(0.8), 0.18, 0.8); return wet(b, 1.4, 0.35, 0.3)
@sfx
def rare():
    b = np.zeros(int(2.4 * SR)); [put(b, lead(n, 0.9, kind='brass', slide=0.6), 0.0, 0.22) for n in (60, 64, 67, 71)]; [put(b, lead(n, 1.0, kind='brass', slide=0.6), 0.30, 0.24) for n in (62, 67, 71, 74, 79)]; [put(b, glock(n), 0.32 + i * 0.05, 0.4) for i, n in enumerate((86, 91, 95, 98, 103))]; put(b, crash(), 0.30, 0.5); put(b, kick(0.8), 0.30, 1); return wet(b, 1.8, 0.4, 0.2)


# ------------------------------------------------------------------ places (10 s loops)

def loop(x): n = int(0.8 * SR); y = x[n:].copy(); w = np.linspace(0, 1, n); y[-n:] = y[-n:] * np.cos(w * math.pi / 2) + x[:n] * np.sin(w * math.pi / 2); return y


@sfx
def amb_pond():
    L = 10.8; t = tt(L); r = np.random.RandomState(1); y = lp(noise(len(t), 1), 260) * (2.2 + 0.7 * np.sin(TAU * 0.2 * t)); [put(y, drop(int(r.randint(60, 88))), r.uniform(0.9, L - 1), r.uniform(0.05, 0.22)) for _ in range(46)]; return loop(y)
@sfx
def amb_town():
    L = 10.8; t = tt(L); r = np.random.RandomState(2); y = bp(noise(len(t), 2), 420, 0.5) * (0.35 + 0.1 * np.sin(TAU * 0.3 * t))
    for k in range(7):
        at, f = r.uniform(0.9, L - 1.4), r.uniform(2300, 3800)
        for j in range(r.randint(2, 6)): q = tt(0.09); put(y, glide(f * (1 + 0.28 * np.sin(math.pi * q / 0.09) * r.choice((-1, 1)))) * np.sin(math.pi * q / 0.09), at + j * 0.13, r.uniform(0.03, 0.09))
    return loop(y)
@sfx
def amb_city():
    L = 10.8; t = tt(L); r = np.random.RandomState(3); y = lp(noise(len(t), 3), 320) * 1.6 + 0.10 * np.sin(TAU * 55 * t) + 0.05 * np.sin(TAU * 110.5 * t) * (1 + np.sin(TAU * 0.4 * t))
    for k in range(3): q = tt(2.4); u = q / 2.4; put(y, bp(noise(len(q), k + 60), 500 + 400 * r.rand(), 1) * np.sin(math.pi * u) ** 2, r.uniform(0.9, L - 3.3), 0.8)
    return loop(y)
@sfx
def amb_planet():
    L = 10.8; t = tt(L); r = np.random.RandomState(4); y = bp(noise(len(t), 4), 380, 0.6) * (0.7 + 0.4 * np.sin(TAU * 0.2 * t) + 0.2 * np.sin(TAU * 0.5 * t))
    for k in range(4): q = tt(0.5); u = q / 0.5; put(y, voice(1500 - 500 * u, ((1500, 3, 1), (2900, 5, 0.5)), np.sin(math.pi * u)), r.uniform(0.9, L - 1.4), 0.10)
    return loop(y)
@sfx
def amb_space():
    L = 10.8; t = tt(L); y = lp(noise(len(t), 5), 120) * 2.5 + sum(0.09 * np.sin(TAU * f * t + i) * (1 + 0.6 * np.sin(TAU * (0.1 * (1 + i % 3)) * t + i)) for i, f in enumerate((55, 82.5, 110, 165, 220, 330))); r = np.random.RandomState(6)
    for k in range(5): put(y, bell(int(r.choice((79, 82, 86, 91, 94)))), r.uniform(0.9, L - 3), 0.05)
    return loop(y)


# Phone speakers play almost nothing below 300 Hz: these get overtones up there, so the thump is heard as well as felt.
PHONE = ('boom', 'heart', 'roar_4', 'hurt', 'gulp', 'slam', 'sting', 'charge')
def phone(x): return x * 0.68 + hp(drive(x / max(1e-6, np.abs(x).max()), 4.5), 300) * 0.55

LOUD = dict(amb_pond=0.5, amb_town=0.45, amb_city=0.5, amb_planet=0.5, amb_space=0.5, tap=0.6, back=0.5, swish=0.5, card=0.6, morsel=0.6, leaf=0.6, heart=0.9)

if __name__ == '__main__':
    import time; T = time.time(); n = 0; total = 0
    for name in (sys.argv[1:] or S):
        r = S[name](); v = r if isinstance(r, list) else [r]
        if name in PHONE: v = [phone(x) for x in v]
        for i, x in enumerate(v): save(os.path.join(OUT, name + ('_%d' % i if len(v) > 1 else '') + '.wav'), norm(x - x.mean(), LOUD.get(name, 0.9))); n += 1; total += len(x) / SR
    print('%d sounds, %.1f s of audio, %.0f s' % (n, total, time.time() - T))
