# The fight pieces' last step (2.4.3): fightmusic.py's wavs -> models/music/<name>.ogg, which the bundle takes.
#   - where a piece wraps, its first drum came in on a bare step of up to 0.3 of full scale: a small tick once each time
#     round. The first 3 ms are led in from where the end leaves off.
#   - Grimr: the one tone that stood out from the rest for half the piece (B5, 988 Hz: his ice bells over the drone) taken
#     down a little.
#   blender --background --factory-startup -noaudio --python music/finish.py -- <folder of wavs> <folder for the oggs>
import aud, os, sys
import numpy as np
src, dst = sys.argv[sys.argv.index("--") + 1:][:2]
DIP = {"grimr": ((988.0, 60.0, -4.0),)}  # (Hz, half its width, dB)
for f in ("ketill", "grimr", "ormr", "hafdis"):
    s = aud.Sound(os.path.join(src, f + "_fight.wav"))
    a = np.array(s.data(), dtype=np.float64)
    sr = int(s.specs[0])
    n = len(a)
    if n % 2048:  # (a last block not full comes back a little off: made to end on a whole one, a hundredth of a percent slower)
        n2 = int(round(n / 2048.0)) * 2048
        at = np.arange(n2) * (n / n2)
        i = np.floor(at).astype(int)
        q = (at - i)[:, None]
        p0, p1, p2, p3 = a[(i - 1) % n], a[i % n], a[(i + 1) % n], a[(i + 2) % n]
        a = p1 + 0.5 * q * (p2 - p0 + q * (2 * p0 - 5 * p1 + 4 * p2 - p3 + q * (3 * (p1 - p2) + p3 - p0)))
        n = n2
    for hz, half, db in DIP.get(f, ()):
        fr = np.fft.rfftfreq(n, 1 / sr)
        g = 10 ** (db / 20 * np.exp(-((fr - hz) / half) ** 2))
        for c in range(a.shape[1]):
            a[:, c] = np.fft.irfft(np.fft.rfft(a[:, c]) * g, n)  # (round and round: the wrap stays whole)
    k = int(sr * 0.003)
    t = np.linspace(0.0, 1.0, k)
    w = (0.5 - 0.5 * np.cos(np.pi * t))[:, None]
    a[:k] = a[-1] * (1 - w) + a[:k] * w
    a *= min(1.0, 0.97 / np.abs(a).max())
    out = os.path.join(dst, f + "_fight.ogg")
    aud.Sound.buffer(a.astype(np.float32), sr).write(out, sr, a.shape[1], aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 160000, 4096)
    b = np.asarray(aud.Sound(out).data(), dtype=np.float64)
    m = b.mean(axis=1)
    z = np.abs(np.diff(np.concatenate([m[-2000:], m[:2000]]), 2))
    print("IoV %s: %d samples (made %d), peak %.2f, %d KB; at the wrap a jump of %.3f, its sharpest edge %.3f (the piece's own 99.99%%: %.3f)" % (f, len(b), n, np.abs(b).max(), os.path.getsize(out) // 1024, abs(m[0] - m[-1]), z[1990:2010].max(), np.percentile(np.abs(np.diff(m, 2)), 99.99)))