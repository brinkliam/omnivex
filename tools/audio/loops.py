"""Give every looping file a short baked crossfade tail.

    python loops.py <in folder> <out folder> name ...

The first 62.5 ms fade in and the same samples, fading out, are added after the end. The game starts the next lap exactly one loop
length after the last one, so the two halves always add up to the original and the seam disappears, whatever the audio format pads.
"""
import sys, os, wave
import numpy as np

SEC = 0.0625


def read(p):
    w = wave.open(p, 'rb'); n, ch, sr = w.getnframes(), w.getnchannels(), w.getframerate()
    return np.frombuffer(w.readframes(n), '<i2').reshape(-1, ch).astype(np.float64), sr


def write(p, x, sr):
    w = wave.open(p, 'wb'); w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(sr); w.writeframes(np.clip(np.round(x), -32767, 32767).astype('<i2').tobytes()); w.close()


def seam(x, sr):
    f = int(round(SEC * sr)); up = np.linspace(0, 1, f, endpoint=False)[:, None]; head = x[:f].copy(); y = np.concatenate([x, head * (1 - up)]); y[:f] = head * up; return y


if __name__ == '__main__':
    src, dst = sys.argv[1:3]; os.makedirs(dst, exist_ok=True)
    for n in sys.argv[3:]:
        x, sr = read(os.path.join(src, n + '.wav')); write(os.path.join(dst, n + '.wav'), seam(x, sr), sr); print(n, '%.4f s' % (len(x) / sr), 'peak %.2f' % (np.abs(x).max() / 32767), 'rms %.3f' % (np.sqrt((x ** 2).mean()) / 32767))
