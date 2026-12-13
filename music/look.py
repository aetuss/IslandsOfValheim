# A look at the pieces without ears: a spectrogram picture of each (log frequency, time across), the loudness
# by bar, the balance of lows/mids/highs, and the jump at the loop point.
import sys, os, wave, zlib, struct
import numpy as np

SR = 44100


def read(path):
    with wave.open(path) as w:
        x = np.frombuffer(w.readframes(w.getnframes()), np.int16).reshape(-1, 2).astype(np.float64) / 32768
    return x


def png(path, img):
    h, w, _ = img.shape
    raw = b"".join(b"\x00" + img[y].astype(np.uint8).tobytes() for y in range(h))
    def chunk(t, d):
        c = struct.pack(">I", len(d)) + t + d
        return c + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b""))


def spectro(x, path, width=1400, height=360):
    m = x.mean(axis=1)
    hop = len(m) // width
    win = 4096
    fr = np.fft.rfftfreq(win, 1 / SR)
    edges = np.geomspace(30, 16000, height + 1)
    cols = []
    for i in range(width):
        seg = m[i * hop: i * hop + win]
        if len(seg) < win:
            seg = np.pad(seg, (0, win - len(seg)))
        S = np.abs(np.fft.rfft(seg * np.hanning(win))) ** 2
        col = [S[(fr >= edges[j]) & (fr < edges[j + 1])].mean() if np.any((fr >= edges[j]) & (fr < edges[j + 1])) else 0 for j in range(height)]
        cols.append(col)
    A = 10 * np.log10(np.array(cols).T + 1e-12)
    A = np.clip((A - (A.max() - 70)) / 70, 0, 1)[::-1]
    img = np.stack([A ** 0.7 * 255, A ** 1.5 * 255, (1 - A) * A * 4 * 255 * 0.6], axis=2)
    png(path, img)


for name in sys.argv[1:]:
    p = os.path.join(os.path.dirname(os.path.abspath(__file__)), name + ".wav")
    x = read(p)
    spectro(x, p.replace(".wav", "_spec.png"))
    m = x.mean(axis=1)
    X = np.abs(np.fft.rfft(m)) ** 2
    f = np.fft.rfftfreq(len(m), 1 / SR)
    tot = X.sum()
    bands = [(20, 120), (120, 500), (500, 2000), (2000, 6000), (6000, 20000)]
    print(name, "balance:", " ".join("%d-%d:%.0f%%" % (a, b, 100 * X[(f >= a) & (f < b)].sum() / tot) for a, b in bands))
    sec = 4.0
    print("  loudness every 4 s (dB):", " ".join("%.0f" % (20 * np.log10(np.sqrt(np.mean(m[int(i * sec * SR):int((i + 1) * sec * SR)] ** 2)) + 1e-9)) for i in range(int(len(m) / SR / sec))))
    print("  loop jump: %.3f (typical step %.3f)" % (np.abs(x[0] - x[-1]).max(), np.abs(np.diff(x[:2000], axis=0)).mean()))
