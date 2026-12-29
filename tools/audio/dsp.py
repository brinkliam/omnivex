"""Small studio in numpy: instruments, drums, buses, reverb. Everything you hear in Omnivex is generated from this."""
import math, os, wave
import numpy as np

SR = 32000
RNG = np.random.RandomState(7)
TAU = 2 * np.pi


def tt(sec): return np.arange(max(1, int(sec * SR))) / SR
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def noise(n, seed=None): return (np.random.RandomState(seed) if seed is not None else RNG).randn(n)


# ------------------------------------------------------------ filters (zero phase, in the frequency domain)

def _filt(x, mag):
    n = len(x); m = 1 << int(math.ceil(math.log2(max(2, n + 512)))); f = np.fft.rfftfreq(m, 1 / SR); X = np.fft.rfft(x, m, axis=0); H = mag(np.maximum(f, 1e-3)); X = X * (H if x.ndim == 1 else H[:, None]); return np.fft.irfft(X, m, axis=0)[:n]


def lp(x, fc, o=2): return _filt(x, lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * o)))
def hp(x, fc, o=2): return _filt(x, lambda f: 1 / np.sqrt(1 + (fc / f) ** (2 * o)))
def bp(x, fc, q=2.0): return _filt(x, lambda f: 1 / np.sqrt(1 + (q * (f / fc - fc / f)) ** 2))


def sweep_lp(x, f0, f1, curve=1.0, blocks=48):
    """Low-pass whose cutoff glides from f0 to f1 (overlapping windows)."""
    n = len(x); hop = max(64, n // blocks); w = np.hanning(hop * 2 + 1)[:-1]; y = np.zeros(n + hop * 4); p = np.concatenate([np.zeros(hop), x, np.zeros(hop * 3)])
    for i in range(0, n + hop, hop):
        u = min(1, i / n) ** curve; fc = f0 * (f1 / f0) ** u; seg = p[i:i + hop * 2]
        if len(seg) < hop * 2: seg = np.pad(seg, (0, hop * 2 - len(seg)))
        y[i:i + hop * 2] += lp(seg * w, fc)
    return y[hop:hop + n]


def fade(x, a=0.002, r=0.01):
    x = x.copy(); na, nr = max(1, int(a * SR)), max(1, int(r * SR)); na, nr = min(na, len(x)), min(nr, len(x)); s = (slice(None),) + (None,) * (x.ndim - 1); x[:na] *= np.linspace(0, 1, na)[s]; x[-nr:] *= np.linspace(1, 0, nr)[s]; return x


def norm(x, peak=0.9): return x * (peak / max(1e-6, np.abs(x).max()))
def drive(x, k): return np.tanh(x * k) / math.tanh(k)


def tone(f, sec, amps, decays, det=0.0, phase=None):
    """Additive note: partials f * (k+1) (or explicit ratios) with their own decays."""
    t = tt(sec); y = np.zeros(len(t)); ph = np.random.RandomState(int(f * 10) % 9973).rand(len(amps)) * (TAU if phase is None else phase)
    for k, (a, d) in enumerate(zip(amps, decays)):
        r = a[1] if isinstance(a, tuple) else k + 1; g = a[0] if isinstance(a, tuple) else a; fr = f * r * (1 + det)
        if fr > SR * 0.46 or g == 0: continue
        y += g * np.sin(TAU * fr * t + ph[k]) * np.exp(-t * d)
    return y


# ------------------------------------------------------------ instruments: note(midi, seconds) -> mono array

_cache = {}
def cached(fn):
    def g(m, sec=0.5, **kw):
        k = (fn.__name__, round(m, 2), round(sec, 3), tuple(sorted(kw.items())))
        if k not in _cache: _cache[k] = fn(m, sec, **kw)
        return _cache[k]
    g.__name__ = fn.__name__; return g


@cached
def marimba(m, sec=0.5, soft=0.0):
    f = hz(m); L = 1.1; y = tone(f, L, [(1.0, 1), (0.22, 3.93), (0.07, 9.6), (0.10, 2.0)], [5.0 + f / 260, 16, 40, 9]); n = int(0.012 * SR); y[:n] += lp(noise(n, 3), 2400) * 0.25 * (1 - soft) * np.linspace(1, 0, n); return fade(y, 0.0012, 0.05)


@cached
def kalimba(m, sec=0.5):
    f = hz(m); y = tone(f, 1.6, [(1.0, 1), (0.16, 2.0), (0.18, 5.42), (0.07, 8.9)], [3.2, 5, 17, 30]); return fade(y, 0.001, 0.08)


@cached
def bell(m, sec=1.0):
    f = hz(m); t = tt(2.6); y = np.sin(TAU * f * t + 1.7 * np.exp(-t * 3.4) * np.sin(TAU * f * 3.503 * t)) * np.exp(-t * 2.1) + 0.35 * np.sin(TAU * f * 2.0 * t) * np.exp(-t * 3.2); return fade(y, 0.002, 0.2)


@cached
def glock(m, sec=1.0):
    f = hz(m); return fade(tone(f, 1.4, [(1.0, 1), (0.35, 2.76), (0.16, 5.4)], [4.0, 8, 18]), 0.001, 0.1)


@cached
def pluck(m, sec=0.5, bright=1.0):
    f = hz(m); K = 26; a = [math.sin(math.pi * (k + 1) * 0.24) / (k + 1) ** (1.25 - 0.25 * bright) for k in range(K)]; return fade(tone(f, 1.3, a, [2.4 + (k * 0.85) / bright for k in range(K)]), 0.0015, 0.08)


@cached
def bass(m, sec=0.4, bright=1.0, growl=0.0):
    f = hz(m); K = 18; y = tone(f, sec + 0.12, [1 / (k + 1) ** 0.95 for k in range(K)], [1.2 + k * 1.5 / bright for k in range(K)], phase=0.0); y += 0.6 * np.sin(TAU * f * tt(sec + 0.12)); y = drive(y * 0.7, 1.2 + growl * 2.5); return fade(y, 0.004, 0.10)


@cached
def sub(m, sec=0.5):
    f = hz(m); t = tt(sec + 0.1); return fade(np.sin(TAU * f * t) + 0.18 * np.sin(TAU * 2 * f * t), 0.01, 0.1)


def _saw(f, n, k0, tilt=1.0, seed=0):
    t = np.arange(n) / SR; y = np.zeros(n); r = np.random.RandomState(seed)
    for k in range(1, int(min(k0, SR * 0.45 / f)) + 1): y += np.sin(TAU * f * k * t + r.rand() * TAU) / k ** tilt
    return y


@cached
def pad(m, sec=2.0, tilt=1.55, air=0.0):
    """Wide and soft; returned in stereo."""
    f = hz(m); n = int((sec + 0.9) * SR); out = np.zeros((n, 2))
    for i, c in enumerate((-9, -4, 3, 8)): out[:, i % 2] += _saw(f * 2 ** (c / 1200), n, 16, tilt, i + int(m)) ; out[:, 1 - i % 2] += 0.35 * _saw(f * 2 ** ((c + 1.5) / 1200), n, 10, tilt, i + 9)
    t = np.arange(n) / SR; e = np.minimum(1, t / min(0.7, sec * 0.35)) * np.clip((sec + 0.9 - t) / 0.9, 0, 1); lfo = 1 + 0.12 * np.sin(TAU * 0.31 * t + m); return out * (e * lfo)[:, None] * 0.3


@cached
def lead(m, sec=0.4, kind='square', vib=0.006, slide=0.0):
    f = hz(m); n = int((sec + 0.12) * SR); t = np.arange(n) / SR; v = vib * np.sin(TAU * 5.6 * t) * np.clip((t - 0.14) / 0.15, 0, 1); fr = f * (1 + v) * 2 ** (-slide * np.exp(-t * 26) / 12); ph = np.cumsum(fr) / SR * TAU; y = np.zeros(n)
    for k in range(1, int(min(22, SR * 0.42 / f)) + 1):
        a = {'square': (k % 2) / k, 'saw': 1 / k, 'soft': (k % 2) / k ** 2.0, 'brass': 1 / k ** 0.9 }[kind]
        if a == 0: continue
        br = 1 if kind != 'brass' else np.clip(np.minimum(1, t * (34 / k ** 0.8)) * np.exp(-t * k * 0.22), 0, 1)
        y += a * np.sin(ph * k) * br
    e = np.minimum(1, t / (0.012 if kind != 'brass' else 0.03)) * np.clip((sec + 0.12 - t) / 0.12, 0, 1); return y * e * (0.85 + 0.15 * np.exp(-t * 6))


@cached
def flute(m, sec=0.4, breath=0.12):
    f = hz(m); n = int((sec + 0.14) * SR); t = np.arange(n) / SR; v = 0.007 * np.sin(TAU * 5.2 * t) * np.clip((t - 0.18) / 0.2, 0, 1); ph = np.cumsum(f * (1 + v)) / SR * TAU; y = np.sin(ph) + 0.22 * np.sin(2 * ph) + 0.08 * np.sin(3 * ph); y += bp(noise(n, int(m)), min(9000, f * 2.2), 1.5) * breath * (0.5 + np.exp(-t * 18)); e = np.minimum(1, t / 0.045) * np.clip((sec + 0.14 - t) / 0.13, 0, 1); return y * e


@cached
def strings(m, sec=0.22):
    f = hz(m); n = int((sec + 0.12) * SR); t = np.arange(n) / SR; y = sum(_saw(f * 2 ** (c / 1200), n, 18, 1.15, i) for i, c in enumerate((-7, 0, 6))); e = np.minimum(1, t / 0.018) * np.exp(-t * 2.2) * np.clip((sec + 0.12 - t) / 0.1, 0, 1); return lp(y, 5200, 1) * e * 0.5


def _formants(x, F): return sum(bp(x, f, q) * g for f, q, g in F)


@cached
def choir(m, sec=1.0, vowel='a'):
    f = hz(m); n = int((sec + 0.35) * SR); t = np.arange(n) / SR; y = sum(_saw(f * 2 ** (c / 1200), n, 40, 0.75, i + 3) for i, c in enumerate((-13, -4, 5, 12))); F = {'a': [(760, 5, 1.0), (1180, 7, 0.6), (2700, 8, 0.25)], 'o': [(430, 5, 1.0), (840, 7, 0.5), (2500, 9, 0.12)]}[vowel]; y = _formants(y, F); e = np.minimum(1, t / 0.12) * np.clip((sec + 0.35 - t) / 0.35, 0, 1); return norm(y * e, 1.0)


# ------------------------------------------------------------ drums

def _once(fn):
    def g(*a):
        k = (fn.__name__,) + a
        if k not in _cache: _cache[k] = fn(*a)
        return _cache[k]
    return g


@_once
def kick(p=1.0): t = tt(0.42); f = 46 * p + 135 * np.exp(-t * 34); y = np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t * 8.5); y[:120] += np.linspace(0.5, 0, 120); return fade(drive(y, 1.6), 0.0005, 0.05)
@_once
def snare(b=1.0): t = tt(0.28); y = hp(noise(len(t), 1), 1500 * b, 1) * np.exp(-t * 19) * 0.55 + np.sin(TAU * np.cumsum(185 + 120 * np.exp(-t * 60)) / SR) * np.exp(-t * 24) * 0.8; return fade(drive(y, 1.3), 0.0005, 0.03)
@_once
def clap(): t = tt(0.3); e = sum(np.exp(-np.clip(t - d, 0, 9) * 90) * (t >= d) for d in (0, 0.011, 0.022)) * 0.5 + np.exp(-np.clip(t - 0.03, 0, 9) * 17) * (t >= 0.03); return fade(bp(noise(len(t), 2), 1500, 0.9) * e * 1.6, 0.0005, 0.03)
@_once
def hat(o=0): L = 0.32 if o else 0.07; t = tt(L); return fade(hp(noise(len(t), 5), 7200, 3) * np.exp(-t * (12 if o else 62)), 0.0004, 0.02) * 0.8
@_once
def shaker(a=0): t = tt(0.10); return fade(bp(noise(len(t), 8), 6200, 0.8) * np.minimum(1, t / 0.022) * np.exp(-t * 34), 0.002, 0.02) * (1.0 if a else 0.6)
@_once
def tom(m=45): t = tt(0.5); f = hz(m) * (1 + 0.55 * np.exp(-t * 22)); return fade(np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t * 7) + lp(noise(len(t), 4), 900) * np.exp(-t * 30) * 0.4, 0.0006, 0.06)
@_once
def taiko(m=33): t = tt(1.0); f = hz(m) * (1 + 0.8 * np.exp(-t * 26)); y = np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t * 4.6) + 0.4 * np.sin(TAU * np.cumsum(f * 1.59) / SR) * np.exp(-t * 9) + lp(noise(len(t), 6), 1500) * np.exp(-t * 42) * 0.8; return fade(drive(y, 1.8), 0.0005, 0.1)
@_once
def conga(m=57, slap=0): t = tt(0.3); f = hz(m) * (1 + 0.22 * np.exp(-t * 60)); y = np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t * (30 if slap else 13)) + bp(noise(len(t), 9), 2400 if slap else 900, 1) * np.exp(-t * 70) * (0.9 if slap else 0.3); return fade(y, 0.0005, 0.03)
@_once
def rim(): t = tt(0.08); return fade((np.sin(TAU * 1720 * t) + 0.6 * np.sin(TAU * 830 * t)) * np.exp(-t * 75), 0.0003, 0.01)
@_once
def snap(): t = tt(0.14); return fade(bp(noise(len(t), 12), 2100, 2.2) * (np.exp(-t * 60) + 0.5 * np.exp(-np.clip(t - 0.012, 0, 9) * 40) * (t > 0.012)), 0.0004, 0.02) * 1.8
@_once
def crash(): t = tt(2.0); return fade(hp(noise(len(t), 14), 3800, 1) * np.exp(-t * 2.6), 0.001, 0.3) * 0.6
@_once
def ride(): t = tt(0.6); return fade(hp(noise(len(t), 15), 6000, 2) * np.exp(-t * 9) * 0.35 + sum(np.sin(TAU * f * t) for f in (3127, 4411, 5737)) * np.exp(-t * 14) * 0.12, 0.0005, 0.08)
@_once
def drop(m=84): t = tt(0.16); f = hz(m) * (1 + 1.1 * (t / 0.16) ** 1.5); return fade(np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t * 26) * np.minimum(1, t / 0.004), 0.001, 0.03)


# ------------------------------------------------------------ mixing: everything wraps round the end, so loops have no seam

class Song:
    def __init__(s, bpm, beats, swing=0.0):
        s.beat = 60 / bpm; s.beats = beats; s.n = int(round(beats * s.beat * SR)); s.bus = {}; s.kicks = []; s.swing = swing

    def at(s, b):
        w = b % 1.0      # swing pushes the off-beats back
        if s.swing and abs(w - 0.5) < 0.01: b += s.swing
        elif s.swing and abs(w - 0.25) < 0.01: b += s.swing * 0.5
        elif s.swing and abs(w - 0.75) < 0.01: b += s.swing * 0.5
        return int(round(b * s.beat * SR)) % s.n

    def add(s, bus, x, b, vol=1.0, pan=0.0):
        B = s.bus.setdefault(bus, np.zeros((s.n, 2))); i = s.at(b); L, R = math.cos((pan + 1) * math.pi / 4) * 1.414 * vol, math.sin((pan + 1) * math.pi / 4) * 1.414 * vol; k = 0
        while k < len(x):
            m = min(len(x) - k, s.n - i); seg = x[k:k + m]
            if x.ndim == 1: B[i:i + m, 0] += seg * L; B[i:i + m, 1] += seg * R
            else: B[i:i + m, 0] += seg[:, 0] * L; B[i:i + m, 1] += seg[:, 1] * R
            k += m; i = 0

    def kick(s, b, vol=1.0, p=1.0, bus='drums'): s.kicks.append(b); s.add(bus, kick(p), b, vol)

    def duck(s, depth=0.55, rel=0.22):
        g = np.ones(s.n); r = int(rel * SR); c = 1 - depth * (1 - np.linspace(0, 1, r)) ** 1.6
        for b in s.kicks:
            i = s.at(b); k = 0
            while k < r: m = min(r - k, s.n - i); g[i:i + m] = np.minimum(g[i:i + m], c[k:k + m]); k += m; i = 0
        return g[:, None]

    def echo(s, bus, beats=0.75, fb=0.4, times=4, cut=3600):
        B = s.bus[bus]; y = B.copy(); d = int(beats * s.beat * SR); w = B
        for k in range(1, times + 1): w = lpc(w, cut) * fb; e = np.roll(w, d * k, axis=0); y += e[:, ::-1] if k % 2 else e
        s.bus[bus] = y

    def mix(s, sends=None, room=1.7, damp=0.45, ducked=(), depth=0.5, wet=0.55):
        sends = sends or {}; g = s.duck(depth) if s.kicks and ducked else None; out = np.zeros((s.n, 2)); w = np.zeros((s.n, 2))
        for k, B in s.bus.items():
            if g is not None and k in ducked: B = B * g
            out += B; w += B * sends.get(k, 0.12)
        return out + reverb(w, room, damp) * wet


def lpc(x, fc, o=1):
    """Low-pass around the loop (circular)."""
    f = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(np.fft.rfft(x, axis=0) / np.sqrt(1 + (f / fc) ** (2 * o))[:, None], len(x), axis=0)


def reverb(x, sec=1.7, damp=0.45, pre=0.018, circular=True):
    n = len(x); m = int((sec + pre) * SR); t = np.arange(m) / SR; r = np.random.RandomState(99); H = []
    for c in (0, 1):
        a = r.randn(m); lo = lp(a, 1800, 1); hi = a - lo; ir = lo * np.exp(-t * 6.9 / sec) + hi * np.exp(-t * 6.9 / (sec * damp)); ir = np.concatenate([np.zeros(int(pre * SR)), ir])[:m]; ir *= 1 / math.sqrt((ir ** 2).sum()); H.append(ir)
    if circular:
        out = np.zeros_like(x)
        for c in (0, 1):
            ir = np.zeros(n); q = H[c]
            for k in range(0, len(q), n): s = q[k:k + n]; ir[:len(s)] += s
            out[:, c] = np.fft.irfft(np.fft.rfft(x[:, c] * 0.8 + x[:, 1 - c] * 0.2) * np.fft.rfft(ir), n)
        return out
    L = 1 << int(math.ceil(math.log2(n + m))); return np.stack([np.fft.irfft(np.fft.rfft(x[:, c], L) * np.fft.rfft(H[c], L), L)[:n] for c in (0, 1)], 1)


def master(x, loud=0.17, peak=0.92):
    """Even loudness for every track, soft ceiling."""
    x = x - x.mean(0); f = np.fft.rfftfreq(len(x), 1 / SR); X = np.fft.rfft(x, axis=0) * (1 / np.sqrt(1 + (32 / np.maximum(f, 1e-3)) ** 4))[:, None]; x = np.fft.irfft(X, len(x), axis=0); rms = math.sqrt((x ** 2).mean()); x = x * (loud / max(1e-6, rms)); return np.tanh(x * 1.05) * min(1.0, peak / np.abs(np.tanh(x * 1.05)).max())


def save(path, x, sr=SR):
    os.makedirs(os.path.dirname(path), exist_ok=True); d = np.clip(x, -1, 1); d = (d * 32767).astype('<i2'); ch = 1 if d.ndim == 1 else d.shape[1]
    with wave.open(path, 'wb') as w: w.setnchannels(ch); w.setsampwidth(2); w.setframerate(sr); w.writeframes(d.tobytes())
