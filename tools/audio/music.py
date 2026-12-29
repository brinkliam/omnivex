"""The Omnivex soundtrack. One hook (1 5 6 5 3 2 3) wears a different costume in every world.

    python music.py [name ...]      writes Assets/Omnivex/Resources/Music/<world>_a.wav (tune) and <world>_b.wav (drums, bass drive)

Both halves of a world share length and tempo, so the game can bring the drive in when you are hunting or being hunted.
"""
import sys
from dsp import *

OUT = os.environ.get('OMX_OUT') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Omnivex', 'Resources', 'Music')
MODES = dict(major=[0, 2, 4, 5, 7, 9, 11], minor=[0, 2, 3, 5, 7, 8, 10], dorian=[0, 2, 3, 5, 7, 9, 10], lydian=[0, 2, 4, 6, 7, 9, 11], mixo=[0, 2, 4, 5, 7, 9, 10], phryg=[0, 1, 4, 5, 7, 8, 10], harm=[0, 2, 3, 5, 7, 8, 11])

# ---- the hook, in scale degrees: (beat, degree, length)
A = [(0, 1, .75), (.75, 5, .75), (1.5, 6, .5), (2, 5, .5), (2.5, 3, .5), (3, 2, .5), (3.5, 3, .5)]
B = [(0, 4, .75), (.75, 8, .75), (1.5, 9, .5), (2, 8, .5), (2.5, 6, .5), (3, 5, .5), (3.5, 6, .5)]
C = [(0, 5, .75), (.75, 9, .75), (1.5, 10, .5), (2, 9, .5), (2.5, 7, .5), (3, 5, .5), (3.5, 7, .5)]
D = [(0, 8, .5), (.5, 6, .5), (1, 5, .5), (1.5, 3, .5), (2, 2, .25), (2.25, 3, .25), (2.5, 2, .5), (3, 1, .9)]
E = [(0, 10, 1.5), (1.5, 9, .5), (2, 8, 1), (3, 5, 1)]
F = [(0, 6, 1.5), (1.5, 8, .5), (2, 9, 1), (3, 8, 1)]
G = [(0, 10, .75), (.75, 11, .75), (1.5, 12, 1), (2.5, 10, .5), (3, 9, 1)]
H = [(0, 8, .5), (.5, 9, .5), (1, 10, .5), (1.5, 9, .5), (2, 7, .5), (2.5, 5, .5), (3, 5, 1)]


class Key:
    def __init__(k, root, mode): k.r, k.m = root, MODES[mode]
    def __call__(k, d, o=0): q, r = divmod(d - 1, 7); return k.r + 12 * (q + o) + k.m[r]
    def chord(k, d, n=3, o=0): return [k(d + 2 * i, o) for i in range(n)]


def tune(s, bus, inst, key, bars, vol=0.3, pan=0.0, o=1, start=0, stretch=1.0, **kw):
    for i, ph in enumerate(bars):
        for b, d, l in (ph or []): s.add(bus, inst(key(d, o), l * stretch * s.beat * 0.92, **kw), start + i * 4 * stretch + b * stretch, vol * (1.12 if b in (0, 1.5) else 1.0), pan)


# ================================================================ worlds

def pond():
    """Marimbas in warm water."""
    k = Key(53, 'major'); prog = [1, 4, 6, 5, 1, 4, 5, 1, 6, 4, 1, 5, 6, 4, 5, 5]; s = Song(112, 64); r = np.random.RandomState(3)
    for i, c in enumerate(prog):
        b = i * 4; ch = k.chord(c, 3) + [k(c + 7)]
        for j, q in enumerate((0, 2, 1, 2, 3, 2, 1, 2)): s.add('arp', marimba(ch[q] + 12, soft=0.5), b + j * 0.5, 0.17 * (1.2 if j % 4 == 0 else 1), -0.45)
        for q, (p, v) in zip((0, 1.5, 3), ((k(c, -1), 1), (k(c, -1), .8), (k(c + 4, -1), .85))): s.add('bass', bass(p, 0.42, bright=0.7), b + q, 0.42 * v)
        for n in ch[:3]: s.add('pad', pad(n, 4 * s.beat, tilt=1.8), b, 0.10)
        for j in range(16): s.add('perc', shaker(1 if j % 4 == 2 else 0), b + j * 0.25, 0.13 * (1 if j % 2 == 0 else 0.6), 0.35)
        for q, sl, n in ((0.5, 0, 60), (1.25, 1, 60), (1.75, 0, 57), (2.5, 0, 60), (3.25, 1, 60), (3.5, 0, 57)): s.add('perc', conga(n, sl), b + q, 0.17, -0.25)
        for _ in range(3): s.add('drops', drop(int(r.randint(76, 96))), b + r.randint(0, 16) * 0.25, 0.05 + 0.05 * r.rand(), r.uniform(-0.8, 0.8))
        s.kick(b, 0.5, bus='perc'); s.kick(b + 2, 0.4, bus='perc'); s.add('perc', rim(), b + 1, 0.10, 0.2); s.add('perc', rim(), b + 3, 0.10, 0.2)
    tune(s, 'lead', kalimba, k, [A, B, A, C, A, B, C, D], 0.34, 0.12); tune(s, 'lead', marimba, k, [A, B, A, C, A, B, C, D], 0.16, 0.12, o=0)
    tune(s, 'flute', flute, k, [E, F, G, H, E, F, H, D], 0.17, -0.1, start=32); tune(s, 'lead', kalimba, k, [None, None, A, None, None, None, C, D], 0.16, 0.3, start=32)
    s.echo('lead', 0.75, 0.32, 3); s.echo('drops', 0.75, 0.5, 4)
    a = s.mix(dict(lead=0.35, flute=0.45, drops=0.6, arp=0.25, pad=0.3, perc=0.12, bass=0.02), 1.6, ducked=('pad', 'arp'), depth=0.3)
    d = Song(112, 64)
    for i, c in enumerate(prog):
        b = i * 4
        for q in range(4): d.kick(b + q, 0.8)
        for q in (1, 3): d.add('drums', clap(), b + q, 0.36); d.add('drums', snare(), b + q, 0.22)
        for j in range(8): d.add('drums', hat(1 if j % 2 else 0), b + j * 0.5, 0.12 if j % 2 else 0.07, 0.2)
        for j, (n, v) in enumerate(((0, 1), (0, .6), (7, .8), (0, .9), (0, .6), (7, .8), (4, .7), (7, .9))): d.add('bass', bass(k(c + n if n != 4 else c + 4, -1 if n != 7 else -2 + 0), 0.2, bright=1.3, growl=0.4), b + j * 0.5, 0.26 * v)
        if i % 4 == 3:
            for j, n in enumerate((55, 52, 48, 43)): d.add('drums', tom(n), b + 3 + j * 0.25, 0.4, -0.4 + j * 0.25)
        for q in (0, 1.5, 2.5):
            for n in k.chord(c, 3): d.add('stab', lead(n + 12, 0.12, kind='saw', vib=0), b + q, 0.05, 0.3)
    return a, d.mix(dict(drums=0.10, bass=0.02, stab=0.4), 1.1, ducked=('bass', 'stab'), depth=0.45)


def reef():
    """The same pool with the lights turned blue: slower harmony, vibraphone, rolling toms."""
    k = Key(50, 'lydian'); prog = [1, 2, 6, 5, 1, 2, 3, 2, 6, 5, 4, 2, 6, 5, 2, 2]; s = Song(108, 64); r = np.random.RandomState(8)
    for i, c in enumerate(prog):
        b = i * 4; ch = k.chord(c, 4)
        for n in ch: s.add('pad', pad(n, 4 * s.beat, tilt=1.6), b, 0.10)
        for j, q in enumerate((0, 1, 2, 3, 2, 1, 3, 2, 0, 1, 2, 3, 2, 3, 2, 1)): s.add('arp', bell(ch[q] + 12), b + j * 0.25, 0.05 * (1.3 if j % 4 == 0 else 1), 0.5 * math.sin(j * 0.8))
        for q, v in ((0, 1), (0.75, .7), (1.5, .9), (3, .8)): s.add('bass', bass(k(c, -1), 0.45, bright=0.8), b + q, 0.42 * v)
        for j in range(8): s.add('perc', shaker(j % 2), b + j * 0.5, 0.13, 0.4)
        for q, n in ((0, 45), (1.5, 48), (2.25, 45), (3, 52), (3.5, 48)): s.add('perc', tom(n), b + q, 0.16, -0.3)
        s.add('perc', snap(), b + 1, 0.10, 0.25); s.add('perc', snap(), b + 3, 0.10, 0.25); s.kick(b, 0.5, bus='perc'); s.kick(b + 2.5, 0.35, bus='perc')
        s.add('drops', drop(int(r.randint(72, 90))), b + r.randint(0, 16) * 0.25, 0.06, r.uniform(-0.8, 0.8))
    tune(s, 'lead', marimba, k, [A, B, A, C, A, B, G, D], 0.36, 0.1); tune(s, 'flute', flute, k, [E, F, G, H, E, F, H, D], 0.19, -0.1, start=32); tune(s, 'lead', marimba, k, [A, None, A, None, A, None, C, D], 0.17, 0.3, start=32)
    s.echo('lead', 0.75, 0.35, 3); s.echo('arp', 0.75, 0.4, 3); s.echo('drops', 0.75, 0.5, 4)
    a = s.mix(dict(lead=0.35, flute=0.45, drops=0.6, arp=0.5, pad=0.35, perc=0.15, bass=0.02), 2.2, ducked=('pad',), depth=0.3)
    d = Song(108, 64)
    for i, c in enumerate(prog):
        b = i * 4
        for q in (0, 1.5, 2, 3.25): d.kick(b + q, 0.8)
        for q in (1, 3): d.add('drums', snare(), b + q, 0.4); d.add('drums', clap(), b + q, 0.2)
        for j in range(16): d.add('drums', hat(1 if j % 8 == 6 else 0), b + j * 0.25, 0.10 if j % 2 == 0 else 0.05, 0.2)
        for j in range(8): d.add('bass', bass(k(c, -1) + (12 if j % 2 else 0), 0.18, bright=1.3, growl=0.5), b + j * 0.5, 0.25)
        for j, n in enumerate((43, 47, 43, 50)): d.add('drums', taiko(n - 7), b + j, 0.22, -0.3 + 0.2 * j)
    return a, d.mix(dict(drums=0.12, bass=0.02), 1.3, ducked=('bass',), depth=0.45)


def town():
    """A monster tiptoes down Main Street: swinging pizzicato, clarinet, finger snaps."""
    k = Key(48, 'dorian'); prog = [1, 1, 4, 1, 5, 4, 1, 5, 6, 3, 4, 1, 6, 4, 5, 5]; s = Song(126, 64, swing=0.12)
    walk = {1: (1, 3, 4, 5), 4: (4, 6, 8, 6), 5: (5, 7, 9, 7), 6: (6, 8, 10, 8), 3: (3, 5, 7, 5)}
    for i, c in enumerate(prog):
        b = i * 4; ch = [k(c), k(c + 2), k(c + 4), k(c + 6)]
        for j, dg in enumerate(walk[c]): s.add('bass', pluck(k(dg, -1), bright=0.8), b + j, 0.62); s.add('bass', sub(k(dg, -1), 0.22), b + j, 0.16)
        for q in (1.5, 3.5):
            for n in ch: s.add('pizz', pluck(n + 12), b + q, 0.15, -0.4)
        for q in (1, 3): s.add('perc', snap(), b + q, 0.30, 0.3)
        for j in range(4): s.add('perc', ride(), b + j, 0.12, 0.4);
        for q in (1.5, 3.5): s.add('perc', ride(), b + q, 0.08, 0.4)
        s.kick(b, 0.45, bus='perc'); s.kick(b + 2.5, 0.35, bus='perc')
        if i % 2: s.add('glock', glock(k(c + 4, 2)), b + 3.5, 0.10, 0.5); s.add('glock', glock(k(c + 7, 2)), b + 3, 0.10, 0.5)
    tune(s, 'lead', lead, k, [A, None, B, A, C, B, A, D], 0.24, 0.05, kind='soft', slide=0.7); tune(s, 'brass', lead, k, [None, H, None, None, None, None, None, None], 0.09, 0.35, kind='brass', slide=0.5)
    tune(s, 'brass', lead, k, [E, F, G, H, E, F, H, D], 0.14, -0.15, start=32, kind='brass', slide=0.6); tune(s, 'lead', lead, k, [None, A, None, A, None, A, None, D], 0.13, 0.2, start=32, kind='soft', slide=0.7)
    a = s.mix(dict(lead=0.3, brass=0.35, pizz=0.35, glock=0.5, perc=0.18, bass=0.04), 1.2)
    d = Song(126, 64, swing=0.12)
    for i, c in enumerate(prog):
        b = i * 4
        for q in (0, 1, 2, 2.5, 3): d.kick(b + q, 0.7 if q in (0, 2) else 0.5)
        for q in (1, 3): d.add('drums', snare(1.1), b + q, 0.42); d.add('drums', clap(), b + q, 0.18)
        for j in range(4): d.add('drums', hat(0), b + j, 0.13, 0.25); d.add('drums', hat(1 if j == 3 else 0), b + j + 0.5, 0.09, 0.25)
        for q, dg in ((0, c), (0.5, c), (1.5, c + 2), (2, c + 3), (3, c + 4), (3.5, c + 2)): d.add('sax', lead(k(dg, -1), 0.2, kind='saw', slide=1.0), b + q, 0.15, -0.15); d.add('sax', bass(k(dg, -1), 0.2, growl=1.0), b + q, 0.22)
        for q in (1.5, 3):
            for n in (k(c), k(c + 2), k(c + 4), k(c + 7)): d.add('brass', lead(n + 12, 0.14, kind='brass', slide=0.4), b + q, 0.07, 0.3)
        if i % 4 == 3:
            for j in range(4): d.add('drums', snare(1.2), b + 3 + j * 0.25, 0.2 + 0.07 * j)
        if i % 8 == 0: d.add('drums', crash(), b, 0.20)
    return a, d.mix(dict(drums=0.14, sax=0.1, brass=0.35), 1.1)


def city():
    """Neon night drive: arpeggios, gated snare, a singing saw lead."""
    k = Key(45, 'minor'); prog = [1, 1, 6, 6, 3, 3, 7, 7, 1, 1, 6, 6, 4, 4, 5, 7]; s = Song(118, 64)
    for i, c in enumerate(prog):
        b = i * 4; ch = k.chord(c, 3) + [k(c + 7)]
        for n in ch[:3]: s.add('pad', pad(n + (0 if n > 48 else 12), 4 * s.beat, tilt=1.25), b, 0.10)
        for j in range(16): q = (0, 1, 2, 3, 2, 1, 2, 3, 0, 1, 2, 3, 1, 3, 2, 1)[j]; s.add('arp', lead(ch[q] + 24, 0.09, kind='saw', vib=0), b + j * 0.25, 0.055 * (1.35 if j % 4 == 0 else 1), 0.45 * (-1) ** j)
        for j in range(8): s.add('bass', bass(k(c, -1) + (12 if j % 2 else 0) - 0, 0.2, bright=1.1), b + j * 0.5, 0.36)
        s.kick(b, 0.6, bus='perc'); s.kick(b + 2, 0.6, bus='perc'); s.add('perc', snap(), b + 1, 0.16, 0.1); s.add('perc', snap(), b + 3, 0.16, 0.1)
        for j in range(8): s.add('perc', hat(0), b + j * 0.5, 0.05, 0.3)
    tune(s, 'lead', lead, k, [A, None, B, None, A, None, C, D], 0.15, 0.0, o=2, kind='saw', slide=0.5, vib=0.009); tune(s, 'bell', bell, k, [None, A, None, B, None, A, None, None], 0.07, 0.4, o=2)
    tune(s, 'lead', lead, k, [E, F, G, H, E, F, H, D], 0.17, 0.0, start=32, o=1, kind='saw', slide=0.5, vib=0.010); tune(s, 'bell', bell, k, [A, A, B, B, A, A, C, D], 0.045, -0.4, start=32, o=2)
    s.echo('lead', 0.75, 0.38, 4); s.echo('arp', 0.75, 0.35, 3)
    a = s.mix(dict(lead=0.35, arp=0.3, pad=0.3, bell=0.4, perc=0.15, bass=0.02), 2.0, ducked=('pad', 'arp', 'bass'), depth=0.45)
    d = Song(118, 64)
    for i, c in enumerate(prog):
        b = i * 4
        for q in range(4): d.kick(b + q, 0.95)
        for q in (1, 3): d.add('gate', snare(0.9), b + q, 0.55); d.add('gate', clap(), b + q, 0.35)
        for j in range(16): d.add('drums', hat(1 if j % 4 == 2 else 0), b + j * 0.25, 0.13 if j % 4 == 2 else 0.07, 0.25)
        for j in range(16): d.add('bass', bass(k(c, -1), 0.11, bright=1.6, growl=0.8), b + j * 0.25, 0.20 if j % 4 else 0.10)
        if i % 4 == 3:
            for j, n in enumerate((57, 57, 52, 52, 48, 48)): d.add('drums', tom(n), b + 2.5 + j * 0.25, 0.42, -0.5 + j * 0.2)
        if i % 8 == 0: d.add('drums', crash(), b, 0.22)
    return a, d.mix(dict(drums=0.08, gate=0.6, bass=0.02), 0.7, ducked=('bass',), depth=0.7)


def planet():
    """The whole world dances: hand drums, harp, flute, strings like a sunrise."""
    k = Key(50, 'mixo'); prog = [1, 7, 4, 1, 1, 7, 4, 5, 4, 1, 7, 4, 2, 4, 5, 5]; s = Song(124, 64)
    for i, c in enumerate(prog):
        b = i * 4; ch = k.chord(c, 3)
        for n in ch + [ch[0] + 12]: s.add('strings', pad(n, 4 * s.beat, tilt=1.35), b, 0.10)
        up = [ch[0], ch[1], ch[2], ch[0] + 12, ch[1] + 12, ch[2] + 12, ch[1] + 12, ch[0] + 12]
        for j, n in enumerate(up): s.add('harp', pluck(n + 12), b + j * 0.5, 0.24, -0.5 + j * 0.12)
        for q in (0, 1.5, 2.5): s.add('bass', bass(k(c, -1), 0.4, bright=0.8), b + q, 0.42)
        for q, sl, n in ((0, 0, 55), (0.75, 1, 60), (1, 0, 60), (1.5, 0, 55), (2, 1, 60), (2.5, 0, 57), (2.75, 0, 57), (3.25, 1, 60), (3.5, 0, 55)): s.add('perc', conga(n, sl), b + q, 0.22, -0.2)
        for j in range(16): s.add('perc', shaker(1 if j % 4 == 0 else 0), b + j * 0.25, 0.12, 0.35)
        s.kick(b, 0.55, bus='perc'); s.kick(b + 2.5, 0.4, bus='perc'); s.add('perc', clap(), b + 3, 0.12, 0.2)
    tune(s, 'lead', flute, k, [A, B, A, D, A, B, C, D], 0.26, 0.05); tune(s, 'mar', marimba, k, [A, B, A, D, A, B, C, D], 0.14, 0.4, o=0)
    tune(s, 'horn', lead, k, [E, F, G, H, E, F, H, D], 0.16, -0.1, o=0, start=32, kind='brass'); tune(s, 'lead', flute, k, [None, None, A, B, None, None, C, D], 0.16, 0.25, start=32)
    s.echo('lead', 0.75, 0.25, 2)
    a = s.mix(dict(lead=0.4, horn=0.45, strings=0.35, harp=0.35, mar=0.3, perc=0.18, bass=0.03), 2.0, ducked=('strings',), depth=0.25)
    d = Song(124, 64)
    for i, c in enumerate(prog):
        b = i * 4
        for q, v in ((0, 1), (0.75, .7), (1.5, .9), (2, .6), (2.5, 1), (3.25, .7), (3.5, .8)): d.add('drums', taiko(33), b + q, 0.42 * v, -0.15)
        for q in range(4): d.kick(b + q, 0.7)
        for q in (1, 3): d.add('drums', clap(), b + q, 0.42); d.add('drums', snare(), b + q, 0.28)
        for j in range(8): d.add('drums', hat(j % 2), b + j * 0.5, 0.09, 0.3)
        for n in (k(c, -1), k(c + 4, -1)): d.add('horn', lead(n, 3.4 * d.beat, kind='brass'), b, 0.11, 0.1)
        for q in (0, 0.5, 1.5, 2.5, 3):
            for n in k.chord(c, 3): d.add('str', strings(n + 12, 0.14), b + q, 0.10, 0.3)
        if i % 4 == 3:
            for j in range(8): d.add('drums', tom((55, 55, 50, 50, 46, 46, 43, 43)[j]), b + 2 + j * 0.25, 0.34, -0.5 + j * 0.13)
        if i % 8 == 0: d.add('drums', crash(), b, 0.22)
    return a, d.mix(dict(drums=0.16, horn=0.3, str=0.35), 1.5, ducked=('horn',), depth=0.3)


def space():
    """Weightless: wide chords, glass bells, a choir very far away."""
    k = Key(51, 'lydian'); prog = [1, 1, 2, 2, 6, 6, 5, 5, 4, 4, 1, 1, 2, 2, 5, 5]; s = Song(100, 64)
    for i, c in enumerate(prog):
        b = i * 4
        if i % 2 == 0:
            for n in (k(c), k(c + 4), k(c + 6), k(c + 8)): s.add('pad', pad(n, 8 * s.beat, tilt=1.3), b, 0.13)
            for n in (k(c, 1), k(c + 2, 1), k(c + 4, 1)): s.add('choir', choir(n, 7 * s.beat, vowel='o'), b, 0.035, 0.0)
        ch = [k(c, 1), k(c + 2, 1), k(c + 4, 1), k(c + 6, 1), k(c + 8, 1)]
        for j, q in enumerate((0, 2, 4, 1, 3, 2, 4, 3)): s.add('arp', bell(ch[q]), b + j * 0.5, 0.085, 0.7 * math.sin(j * 1.7 + i))
        s.add('bass', sub(k(c, -2) if k(c, -2) > 30 else k(c, -1), 1.6 * s.beat), b, 0.42); s.add('bass', sub(k(c, -1), 0.7 * s.beat), b + 2.5, 0.26)
        s.kick(b, 0.5, 0.9, bus='perc'); s.kick(b + 0.5, 0.22, 0.9, bus='perc'); s.add('perc', snap(), b + 2, 0.12, 0.2)
        for j in range(4): s.add('perc', shaker(0), b + j + 0.5, 0.08, 0.4)
    for st, ph in ((0, A), (8, B), (16, A), (24, D), (32, E), (40, F), (48, G), (56, D)): tune(s, 'lead', lead, k, [ph], 0.16, 0.0, o=1, start=st, stretch=2.0, kind='soft', slide=0.8, vib=0.012)
    s.echo('arp', 0.75, 0.5, 5); s.echo('lead', 1.5, 0.35, 3)
    a = s.mix(dict(lead=0.5, arp=0.5, pad=0.4, choir=0.8, perc=0.3, bass=0.02), 3.2, damp=0.6, ducked=('pad',), depth=0.35)
    d = Song(100, 64)
    for i, c in enumerate(prog):
        b = i * 4
        for q in (0, 0.75, 2.5): d.kick(b + q, 0.95, 0.85)
        d.add('gate', snare(0.8), b + 2, 0.5); d.add('gate', clap(), b + 2, 0.45)
        for j in range(16): d.add('drums', hat(1 if j == 14 else 0), b + j * 0.25, 0.11 if j % 2 == 0 else 0.06, 0.35 * (-1) ** j)
        for j in range(16): d.add('bass', bass(k(c, -1), 0.12, bright=1.2, growl=0.6), b + j * 0.25, 0.20 if j % 4 else 0.09)
        for q in (0, 1.5, 3):
            for n in (k(c), k(c + 4), k(c + 8)): d.add('stab', lead(n + 12, 0.2, kind='saw', vib=0), b + q, 0.05, 0.4)
    d.echo('stab', 0.75, 0.45, 4)
    return a, d.mix(dict(drums=0.15, gate=0.7, stab=0.5, bass=0.02), 1.8, ducked=('bass', 'stab'), depth=0.65)


def boss():
    """Teeth out: galloping low strings, taikos, brass and a choir that is not on your side."""
    k = Key(50, 'phryg'); m = Key(50, 'harm'); s = Song(150, 64); prog = [1, 1, 2, 1, 1, 1, 2, 7, 4, 4, 1, 1, 2, 2, 5, 5]
    for i, c in enumerate(prog):
        b = i * 4; K = m if c in (4, 5) else k; root = K(c, -1)
        for j in range(16):
            if j % 4 != 1: s.add('gallop', strings(root + (12 if j in (6, 14) else 0), 0.10), b + j * 0.25, 0.42 if j % 4 == 0 else 0.26, -0.25)
        for j in range(8): s.add('bass', bass(root - 12 if root > 40 else root, 0.17, bright=1.4, growl=1.6), b + j * 0.5, 0.34)
        for q, v in ((0, 1), (1.5, .85), (2, .7), (3, 1), (3.5, .8)): s.add('drums', taiko(31), b + q, 0.5 * v)
        for q in (0, 2): s.kick(b + q, 0.95)
        for q in (1, 3): s.add('drums', snare(0.95), b + q, 0.5)
        for j in range(8): s.add('drums', hat(0), b + j * 0.5, 0.12, 0.25)
        for q in ((0, 1.5, 3) if i % 2 == 0 else (0, 2)):
            for n in K.chord(c, 3, 0) + [K(c, -1)]: s.add('brass', lead(n, 0.32, kind='brass', slide=0.3), b + q, 0.10, 0.2)
        if i % 4 == 0:
            for n in K.chord(c, 3, 1): s.add('choir', choir(n, 3.6 * s.beat), b, 0.075)
        if i % 4 == 3:
            for j in range(8): s.add('drums', tom((52, 52, 48, 48, 45, 45, 41, 41)[j]), b + 2 + j * 0.25, 0.42, -0.5 + j * 0.13);
        if i % 8 == 0: s.add('drums', crash(), b, 0.30)
    tune(s, 'lead', lead, k, [A, None, B, None, A, None, C, D], 0.17, 0.0, kind='brass', slide=0.5); tune(s, 'hi', strings, k, [A, A, B, A, A, A, B, C], 0.13, 0.4, o=2)
    tune(s, 'lead', lead, m, [E, F, G, H, E, F, H, D], 0.19, 0.0, start=32, kind='brass', slide=0.5); tune(s, 'choir2', choir, m, [E, F, G, H, E, F, H, D], 0.05, 0.0, start=32)
    return s.mix(dict(lead=0.35, brass=0.3, choir=0.6, choir2=0.6, drums=0.16, gallop=0.18, hi=0.3, bass=0.02), 1.6, ducked=('gallop', 'bass'), depth=0.35), None


SONGS = dict(pond=pond, reef=reef, town=town, city=city, planet=planet, space=space, boss=boss)

if __name__ == '__main__':
    import time
    for n in (sys.argv[1:] or SONGS):
        t = time.time(); a, b = SONGS[n]()
        if b is None: save(os.path.join(OUT, n + '.wav'), master(a, 0.20))
        else: save(os.path.join(OUT, n + '_a.wav'), master(a, 0.155)); save(os.path.join(OUT, n + '_b.wav'), master(b, 0.15))
        print(n, '%.1f s of music in %.0f s' % (len(a) / SR, time.time() - t), flush=True)
