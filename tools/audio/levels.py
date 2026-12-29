import sys, glob, os, wave, numpy as np
rows = []
for p in sorted(glob.glob(os.path.join(sys.argv[1], '*.wav'))):
    w = wave.open(p, 'rb'); sr = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()).astype(np.float64).mean(1) / 32767
    k = int(sr * 0.05); m = max(1, len(x) // k); r = np.array([np.sqrt((x[i * k:(i + 1) * k] ** 2).mean()) for i in range(m)]) if len(x) >= k else np.array([np.sqrt((x ** 2).mean())])
    X = np.abs(np.fft.rfft(x * np.hanning(len(x)))) ** 2; f = np.fft.rfftfreq(len(x), 1 / sr); c = (X * f).sum() / max(1e-9, X.sum()); lead = np.argmax(np.abs(x) > 0.05 * np.abs(x).max()) / sr * 1000
    rows.append('%-10s %5.2fs loud %.2f peak %.2f centre %5.0fHz start %3.0fms' % (os.path.basename(p)[:-4], len(x) / sr, r.max(), np.abs(x).max(), c, lead))
h = (len(rows) + 1) // 2
for i in range(h): print(rows[i].ljust(70), rows[i + h] if i + h < len(rows) else '')
