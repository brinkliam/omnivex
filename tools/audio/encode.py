"""Turn rendered .wav files into good-quality .ogg files (small enough for the repository), using Blender's audio library.

    blender -b --factory-startup --python encode.py -- <in folder> <out folder> [kbit/s]
"""
import sys, os, wave
import aud

src, dst = sys.argv[sys.argv.index('--') + 1:][:2]; rest = sys.argv[sys.argv.index('--') + 3:]; rate = int(rest[0]) * 1000 if rest else 192000
os.makedirs(dst, exist_ok=True)
for f in sorted(os.listdir(src)):
    if not f.endswith('.wav'): continue
    p = os.path.join(src, f); w = wave.open(p, 'rb'); sr, ch, n = w.getframerate(), w.getnchannels(), w.getnframes(); w.close(); out = os.path.join(dst, f[:-4] + '.ogg')
    aud.Sound.file(p).write(out, sr, ch, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, rate, 1024)
    print('ENC', f, '%.4f s' % (n / sr), '%d KB' % (os.path.getsize(out) // 1024), flush=True)
