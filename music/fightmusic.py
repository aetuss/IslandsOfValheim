# The four land fights' music (IslandsOfValheim 2.4.0): Ketill, Grimr, Ormr, Hafdis.
# Everything is made here from sine waves and noise (no samples, no outside melodies): drums, bowed strings,
# a lur horn, voices, ice bells, a lyre, wind. Each piece is written to loop seamlessly.
# Run with Blender's Python (it has numpy):  python fightmusic.py [ketill|grimr|ormr|hafdis|all]
import os
import sys
import wave
import numpy as np

SR = 44100
OUT = os.path.dirname(os.path.abspath(__file__))
TAU = 2 * np.pi

NOTE = {'C': 0, 'C#': 1, 'Db': 1, 'D': 2, 'D#': 3, 'Eb': 3, 'E': 4, 'F': 5, 'F#': 6, 'Gb': 6, 'G': 7,
        'G#': 8, 'Ab': 8, 'A': 9, 'A#': 10, 'Bb': 10, 'B': 11}


def hz(name):
    """'D2' -> frequency."""
    p, o = name[:-1], int(name[-1])
    return 440.0 * 2 ** ((12 * (o + 1) + NOTE[p] - 69) / 12)


# ---- helpers ----

def env_ar(n, attack, release, total_hold=None, curve=2.0):
    """Smooth attack, hold, release envelope over n samples (attack/release in seconds)."""
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1) ** curve
    a = 0.5 - 0.5 * np.cos(np.pi * np.clip(t / max(attack, 1e-4), 0, 1))
    hold = total_hold if total_hold is not None else n / SR - release
    r = np.clip(1 - (t - hold) / max(release, 1e-4), 0, 1)
    r = 0.5 - 0.5 * np.cos(np.pi * r)
    return a * r


def spectral(x, gain_fn):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(X * gain_fn(f), len(x))


def lowpass(x, fc, order=2):
    return spectral(x, lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * order)))


def bandpass(x, lo, hi):
    return spectral(x, lambda f: 1 / np.sqrt(1 + (lo / np.maximum(f, 1)) ** 4) / np.sqrt(1 + (f / hi) ** 4))


class Rand:
    def __init__(self, seed):
        self.r = np.random.default_rng(seed)

    def noise(self, n):
        return self.r.standard_normal(n)

    def u(self, a=0.0, b=1.0):
        return float(self.r.uniform(a, b))


R = Rand(11)


def phase_of(f, n, vib_rate=0.0, vib_depth=0.0, vib_delay=0.4, scoop=0.0):
    t = np.arange(n) / SR
    fm = 1.0 + vib_depth * np.sin(TAU * vib_rate * t + R.u(0, TAU)) * np.clip(t / max(vib_delay, 1e-3), 0, 1)
    if scoop:
        fm *= 1 - scoop * np.exp(-t / 0.07)
    return TAU * np.cumsum(f * fm) / SR


# ---- instruments (each returns a mono array) ----

def bowed(f, dur, att=0.25, rel=0.5, bright=1.0, vib=5.2, vdepth=0.004, tremolo=0.0):
    """A bowed string (tagelharpa / cello): band-limited saw with soft top, vibrato, bow noise."""
    n = int((dur + rel) * SR)
    ph = phase_of(f, n, vib, vdepth, 0.5)
    nh = max(1, min(48, int(7500 / f)))
    s = np.zeros(n)
    for k in range(1, nh + 1):
        s += (1.0 / k) * np.exp(-k * 0.09 / bright) * np.sin(k * ph + R.u(0, TAU))
    bow = bandpass(R.noise(n), f * 2, min(f * 6, 2500)) * 0.006  # (the user heard a hiss behind all four: kept dark and low)
    s = s + bow
    e = env_ar(n, att, rel, dur)
    if tremolo:
        t = np.arange(n) / SR
        e = e * (0.65 + 0.35 * np.sin(TAU * tremolo * t) ** 2)
    return s * e


def horn(f, dur, att=0.12, rel=0.35):
    """A lur / horn: brassy, brightening as it swells, a little scoop up into the note."""
    n = int((dur + rel) * SR)
    ph = phase_of(f, n, 4.6, 0.003, 0.6, scoop=0.025)
    nh = max(1, min(30, int(5200 / f)))
    t = np.arange(n) / SR
    e = env_ar(n, att, rel, dur)
    swell = np.clip(t / (att * 3 + 0.05), 0, 1) * e
    s = np.zeros(n)
    for k in range(1, nh + 1):
        dark = np.exp(-k * 0.45)
        brt = np.exp(-k * 0.16)
        s += (dark * (1 - swell * 0.8) + brt * swell * 0.8) * np.sin(k * ph + R.u(0, 0.3)) / k ** 0.3
    breath = bandpass(R.noise(n), 500, 1800) * 0.004
    return (s + breath) * e


VOWELS = {
    'ah': [(800, 90, 1.0), (1150, 110, 0.5), (2900, 160, 0.12), (3900, 200, 0.06)],
    'oo': [(330, 60, 1.0), (720, 90, 0.35), (2500, 160, 0.05)],
    'oh': [(500, 70, 1.0), (850, 90, 0.5), (2500, 150, 0.08)],
    'eh': [(550, 80, 1.0), (1800, 120, 0.4), (2600, 160, 0.15)],
}


def voice(f, dur, vowel='ah', att=0.35, rel=0.6, singers=3, detune=0.006, vdepth=0.006, overtone=None):
    """Voices (a choir of 'singers'): harmonics weighted by the vowel's formants. overtone: (Hz, width) for a
    throat singer's whistle."""
    n = int((dur + rel) * SR)
    forms = VOWELS[vowel]
    out = np.zeros(n)
    for v in range(singers):
        fv = f * (1 + detune * (v - (singers - 1) / 2) / max(1, singers - 1) * 2)
        ph = phase_of(fv, n, 5.3 + R.u(-0.4, 0.4), vdepth, 0.7)
        nh = max(1, int(6000 / fv))
        for k in range(1, nh + 1):
            hk = fv * k
            w = 0.02 + sum(a * np.exp(-((hk - F) / bw) ** 2) for F, bw, a in forms)
            if overtone:
                w += 1.4 * np.exp(-((hk - overtone[0]) / overtone[1]) ** 2)
            out += w * np.sin(k * ph + R.u(0, TAU)) / k ** 0.5
    breath = bandpass(R.noise(n), 900, 2500) * 0.004
    return (out / singers + breath) * env_ar(n, att, rel, dur)


def drum(f0, f1, decay, click=0.4, cdecay=0.02, drive=1.6, tone_ring=0.0):
    """A frame drum / big drum: falling pitch, a skin's noise."""
    n = int((decay * 6 + 0.1) * SR)
    t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t / 0.035)
    body = np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t / decay)
    if tone_ring:
        body += tone_ring * np.sin(TAU * np.cumsum(f * 1.6) / SR) * np.exp(-t / (decay * 0.5))
    skin = lowpass(R.noise(n), 3500) * np.exp(-t / cdecay) * click
    s = np.tanh(drive * (body + skin)) / np.tanh(drive)
    return s


def bell(f, dur=4.0, bright=1.0):
    """Ice / glass bell: inharmonic partials, long ring."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    s = np.zeros(n)
    for p, a in [(1, 1.0), (2.0, 0.5), (2.76, 0.6), (4.07, 0.35), (5.4, 0.25), (6.8, 0.15), (8.93, 0.1)]:
        if f * p > 15000:
            continue
        s += a * bright ** (p - 1) * np.sin(TAU * f * p * t + R.u(0, TAU)) * np.exp(-t / (dur * 0.35 / p ** 0.6))
    s *= np.clip(t / 0.003, 0, 1)
    return s


def pluck(f, dur=2.5):
    """A lyre / kantele string."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    nh = max(1, min(30, int(7000 / f)))
    s = np.zeros(n)
    for k in range(1, nh + 1):
        s += (1.0 / k ** 0.9) * np.sin(TAU * f * k * t * (1 + 0.0004 * k * k) + R.u(0, TAU)) * np.exp(-t * (1.2 + 0.8 * k))
    s += lowpass(R.noise(n), 5000) * np.exp(-t / 0.006) * 0.3
    return s * np.clip(t / 0.002, 0, 1)


def whisper(dur):
    """A shade's whisper: breathy noise through shifting vowels."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    x = R.noise(n)
    a = bandpass(x, 1800, 4200)
    b = bandpass(x, 700, 1400)
    syll = 0.5 + 0.5 * np.sin(TAU * R.u(3, 6) * t + R.u(0, TAU)) ** 2
    return (a * 0.8 + b * 0.5 * (1 - syll)) * syll * env_ar(n, 0.15, 0.4)


def wind(seconds, lo, hi, speed=0.07, depth=0.6):
    n = int(seconds * SR)
    t = np.arange(n) / SR
    x = bandpass(R.noise(n), lo, hi)
    m = 1 - depth + depth * (0.5 + 0.5 * np.sin(TAU * speed * t + R.u(0, TAU)) * np.sin(TAU * speed * 0.37 * t + 1.3))
    return x * m


# ---- the score ----

class Piece:
    # how loud each group sits, in dB against the lead (by a rough loudness that counts the deep lows less)
    MIX = {'lead': 0.0, 'drums': -1.5, 'horn': -2.0, 'mid': -5.0, 'choir': -7.0, 'bells': -8.0, 'low': -9.0, 'air2': -12.0, 'air': -15.0}

    # a rough ear: deep lows count less, the presence region a little more
    WEIGHT = staticmethod(lambda f: (f / 70) ** 2 / (1 + (f / 70) ** 2) * (1 + 0.5 * (f > 1500)))

    def __init__(self, bpm, bars, beats=4, tail=6.0, mix=None):
        self.beat = 60.0 / bpm
        self.beats = beats
        self.length = bars * beats * self.beat
        self.n = int(round(self.length * SR))
        self.total = self.n + int(tail * SR)
        self.mix = dict(Piece.MIX, **(mix or {}))
        self.stems = {}
        self.stem = 'mid'

    def _bufs(self):
        if self.stem not in self.stems:
            self.stems[self.stem] = (np.zeros((2, self.total), np.float32), np.zeros((2, self.total), np.float32))
        return self.stems[self.stem]

    def at(self, bar, beat=0.0):
        return ((bar - 1) * self.beats + beat) * self.beat

    def add(self, t, sig, gain=1.0, pan=0.0, rev=0.3):
        i = int(round(t * SR))
        if i < 0:
            i += self.n  # (before the start: at the end, so it comes round into the start as the piece loops)
        if i >= self.total:
            return
        dry, wet = self._bufs()
        m = min(len(sig), self.total - i)
        l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
        s = sig[:m] * gain
        dry[0, i:i + m] += s * l * (1 - rev * 0.5)
        dry[1, i:i + m] += s * r * (1 - rev * 0.5)
        wet[0, i:i + m] += s * l * rev
        wet[1, i:i + m] += s * r * rev

    def add_full(self, sig, gain=1.0, pan=0.0, rev=0.2):
        """A layer the whole length (wind), wrapped so it loops."""
        self.add(0.0, sig[:self.total], gain, pan, rev)

    def render(self, name, room=2.6, target_rms=0.11):
        # reverb: a decaying, darkening stereo noise tail
        ir_n = int(room * 1.4 * SR)
        t = np.arange(ir_n) / SR
        ir = []
        for c in range(2):
            x = R.noise(ir_n) * np.exp(-t / (room / 6.9) * 1.0)
            x = lowpass(x, 5200)
            x[: int(0.012 * SR)] = 0  # pre-delay
            ir.append(x / np.sqrt(np.sum(x ** 2)))
        size = 1
        while size < self.total + ir_n:
            size *= 2
        # each group brought to its place in the mix
        out = np.zeros((2, self.total))
        wet = np.zeros((2, self.total))
        levels = {}
        for group, (d, w) in self.stems.items():
            mono = (d[0] + d[1] + w[0] + w[1]).astype(np.float64)[: self.n]
            weighted = spectral(mono, Piece.WEIGHT)
            frames = weighted[: len(weighted) // SR * SR].reshape(-1, SR // 2) if len(weighted) >= SR else weighted.reshape(1, -1)
            fr = np.sqrt(np.mean(frames ** 2, axis=1))
            loud = np.sqrt(np.mean(fr[fr > fr.max() * 0.1] ** 2)) + 1e-9  # (only where it plays)
            g = 10 ** (self.mix.get(group, -6.0) / 20) / loud
            levels[group] = g
            out += d * g
            wet += w * g
        for c in range(2):
            W = np.fft.rfft(wet[c], size) * np.fft.rfft(ir[c], size)
            out[c] += np.fft.irfft(W, size)[: self.total] * 0.9
        # loop: what rings on past the end comes back in at the start
        tail = self.total - self.n
        out[:, :tail] += out[:, self.n:]
        out = out[:, : self.n]
        # nothing under the hearing of most speakers; then loud enough by the ear, not by the lows
        for c in range(2):
            out[c] = spectral(out[c], lambda f: (f / 38) ** 4 / (1 + (f / 38) ** 4))
        ear = np.sqrt(np.mean(spectral(out.mean(axis=0), Piece.WEIGHT) ** 2))
        out *= target_rms / max(ear, 1e-9)
        out = np.tanh(out * 1.2) / np.tanh(1.2)  # soft limit
        print("  groups: " + ", ".join("%s %+.1f dB" % (k, self.mix.get(k, -6.0)) for k in levels))
        peak = np.max(np.abs(out))
        if peak > 0.97:
            out *= 0.97 / peak
        path = os.path.join(OUT, name + ".wav")
        data = (out.T * 32767).astype(np.int16)
        with wave.open(path, "wb") as w:
            w.setnchannels(2)
            w.setsampwidth(2)
            w.setframerate(SR)
            w.writeframes(data.tobytes())
        print("%s: %.1f s, peak %.2f, rms %.3f -> %s" % (name, self.length, np.max(np.abs(out)), np.sqrt(np.mean(out ** 2)), path))
        return out


def chord_notes(names):
    return [hz(x) for x in names.split()]


# ---- Ketill: the cursed captain, the storm over his islet (D minor, heavy and slow) ----

def ketill():
    p = Piece(bpm=84, bars=32)
    b = p.beat
    p.stem = 'air'
    # wind and sea-storm the whole way
    p.add_full(wind(p.length + 6, 150, 600, 0.05, 0.7), 0.05, 0.0, 0.2)
    p.stem = 'low'
    # the drone: D and A, low strings, in long overlapping bows
    for bar in range(1, 33, 4):
        for f, pan in ((hz('D2'), -0.2), (hz('A2'), 0.2), (hz('D3'), 0.0)):
            p.add(p.at(bar) - 0.3, bowed(f, 4 * 4 * b + 0.6, att=1.6, rel=1.6, bright=0.7, vdepth=0.002), 0.11, pan, 0.25)
    p.stem = 'drums'
    # drums
    big = lambda: drum(100, 54, 0.5, 0.55, 0.03, 1.8)
    mid = lambda: drum(150, 88, 0.28, 0.6, 0.02, 1.5)
    hi = lambda: drum(320, 210, 0.09, 0.7, 0.01, 1.3)
    for bar in range(1, 33):
        if bar >= 31:  # (the soft turn back to the start: one hit, then only the drone and voices)
            if bar == 31:
                p.add(p.at(bar), big(), 0.7, -0.05, 0.4)
            continue
        if bar <= 4:
            p.add(p.at(bar), big(), 0.9, -0.05, 0.35)
            if bar % 2 == 0:
                p.add(p.at(bar, 3), mid(), 0.5, 0.15, 0.35)
            continue
        p.add(p.at(bar, 0), big(), 0.9, -0.05, 0.35)
        p.add(p.at(bar, 1.5), mid(), 0.45, 0.2, 0.3)
        p.add(p.at(bar, 2), big(), 0.75, 0.05, 0.35)
        p.add(p.at(bar, 3), mid(), 0.55, -0.2, 0.3)
        if bar % 4 == 0:
            for k, x in enumerate((3.5, 3.75)):
                p.add(p.at(bar, x), mid(), 0.4 + 0.1 * k, 0.1, 0.3)
        if bar >= 9:
            for x in (0.5, 1.0, 2.5, 3.5):
                p.add(p.at(bar, x), hi(), 0.18, 0.4, 0.25)
    p.stem = 'mid'
    # the cello's ostinato, from bar 5
    figs = [['D3', 'D3', 'F3', 'D3', 'E3', 'D3', 'C3', 'A2'],
            ['D3', 'D3', 'F3', 'D3', 'E3', 'D3', 'C3', 'A2'],
            ['D3', 'D3', 'F3', 'D3', 'E3', 'D3', 'C3', 'A2'],
            ['D3', 'D3', 'F3', 'G3', 'A3', 'G3', 'F3', 'E3']]
    for bar in range(5, 31):
        fig = figs[(bar - 5) % 4]
        for i, nm in enumerate(fig):
            acc = 1.0 if i % 2 == 0 else 0.75
            p.add(p.at(bar, i * 0.5), bowed(hz(nm), b * 0.42, att=0.025, rel=0.18, bright=1.2, vdepth=0.0), 0.16 * acc, -0.35, 0.25)
            p.add(p.at(bar, i * 0.5), bowed(hz(nm) / 2, b * 0.42, att=0.03, rel=0.2, bright=0.8, vdepth=0.0), 0.09 * acc, -0.1, 0.2)
    p.stem = 'lead'
    # the lur's call: bars 9-16 and 25-32
    call = [('A3', 2), ('D4', 2), ('C4', 1), ('Bb3', 1), ('A3', 2), ('G3', 1.5), ('F3', 0.5), ('E3', 1), ('F3', 1), ('D3', 4),
            ('A3', 2), ('C4', 2), ('D4', 1), ('E4', 1), ('F4', 2), ('E4', 1), ('D4', 1), ('C4', 1), ('A3', 1), ('D4', 4)]
    for start in (9, 25):
        t = p.at(start)
        for nm, d in call:
            p.add(t, horn(hz(nm), d * b * 0.95), 0.2, 0.25, 0.4)
            t += d * b
    p.stem = 'choir'
    # the drowned crew's voices: low 'oo' chords from bar 17, opening to 'ah' at 25
    prog = ['D3 F3 A3', 'Bb2 D3 F3', 'C3 E3 G3', 'A2 C3 E3']
    for i, bar in enumerate(range(17, 33, 2)):
        vow = 'oo' if bar < 25 else 'ah'
        for f in chord_notes(prog[i % 4]):
            p.add(p.at(bar), voice(f, 2 * 4 * b, vow, 0.6, 0.9, singers=3), 0.05, R.u(-0.4, 0.4), 0.5)
        p.add(p.at(bar), voice(hz('D2'), 2 * 4 * b, 'oo', 0.6, 0.9, singers=2), 0.05, 0.0, 0.4)
    p.render('ketill_fight')


# ---- the family on the hidden islet: Grimr the son, Ormr the father, Hafdis the mother ----
# One tune of theirs runs through all three fights, as the player meets them one after the other: the son plays
# it plainly, as a child sings what his mother taught him; in the father it is bent and broken by the curse and
# his crew's voices; the mother sings it whole, the first and only time it is heard entire. The three pieces
# rise in pace from the son to the mother. Keys: Hafdis A minor, Grimr E minor, Ormr D minor (the same family).

FAMILY = [('A3', 1), ('C4', 1), ('E4', 1.5), ('D4', 0.5), ('C4', 1), ('B3', 1), ('A3', 2),
          ('G3', 1), ('A3', 1), ('C4', 1.5), ('B3', 0.5), ('A3', 1), ('G3', 1), ('E3', 2),
          ('A3', 1), ('C4', 1), ('E4', 1.5), ('G4', 0.5), ('F4', 1), ('E4', 1), ('D4', 2),
          ('C4', 1), ('B3', 1), ('G3', 2), ('A3', 4)]  # 32 beats, 8 bars of 4


def midi_of(name):
    p, o = name[:-1], int(name[-1])
    return 12 * (o + 1) + NOTE[p]


def fhz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def tune(notes, shift=0):
    """(frequency, beats) for a list of (name, beats), moved by shift half steps."""
    return [(fhz(midi_of(nm) + shift), d) for nm, d in notes]


def play(p, start_bar, notes, make, gain, pan, rev, legato=0.96, start_beat=0.0, upto=None):
    """Lay (frequency, beats) notes from a bar on, each made by make(f, seconds)."""
    t = p.at(start_bar, start_beat)
    used = 0.0
    for f, d in notes:
        if upto is not None and used >= upto:
            break
        if f > 0:
            p.add(t, make(f, d * p.beat * legato), gain, pan, rev)
        t += d * p.beat
        used += d
    return t


def grimr():
    """The son: a giant's cold and weight, and under it his mother's tune, kept as long as he could."""
    p = Piece(bpm=72, bars=24)
    b = p.beat
    E = -5  # the family tune in E minor
    p.stem = 'air'
    p.add_full(wind(p.length + 6, 90, 400, 0.03, 0.5), 0.05, 0.1, 0.2)
    p.stem = 'low'
    # the throat singers' drone on E (his giant's blood), its whistle wandering a little each four bars
    whistles = [1320, 1480, 1240, 1650, 1320, 1240]
    for i, bar in enumerate(range(1, 25, 4)):
        p.add(p.at(bar) - 0.4, voice(hz('E2'), 16 * b + 0.8, 'oo', 1.4, 1.6, singers=2, detune=0.003, vdepth=0.002,
                                     overtone=(whistles[i], 70)), 0.13, -0.15, 0.4)
        p.add(p.at(bar) - 0.4, bowed(hz('E2'), 16 * b + 0.8, att=1.8, rel=1.8, bright=0.6, vdepth=0.001), 0.12, 0.15, 0.3)
        p.add(p.at(bar) - 0.4, bowed(hz('B2'), 16 * b + 0.8, att=1.8, rel=1.8, bright=0.6, vdepth=0.001), 0.07, 0.25, 0.3)
    # his footfalls: half time and heavy; thinning to nothing over the last two bars (the loop's soft turn)
    p.stem = 'drums'
    foot = lambda: drum(80, 47, 0.8, 0.5, 0.04, 2.0)
    for bar in range(1, 25):
        if bar == 24:
            continue
        p.add(p.at(bar, 0), foot(), 1.0 if bar < 23 else 0.6, 0.0, 0.45)
        if 2 < bar < 23:
            p.add(p.at(bar, 2), foot(), 0.8, 0.0, 0.45)
        if 9 <= bar < 23 and bar % 2 == 0:
            p.add(p.at(bar, 3.5), drum(130, 75, 0.3, 0.5, 0.02, 1.5), 0.3, -0.2, 0.4)
    # ice bells, sparse: the cold he stands in
    p.stem = 'bells'
    figs = [['E5', 'B5'], ['G5', 'F#5'], ['E5', 'C6'], ['B5', 'G5']]
    for bar in range(3, 23):
        for i, nm in enumerate(figs[(bar - 3) % 4]):
            p.add(p.at(bar, i * 2), bell(hz(nm), 4.5, 0.7), 0.06, -0.4 + i * 0.8, 0.6)
    # his mother's tune: plainly, on one string, bars 9-16; again from 17 with the low horn under it, to its
    # last long note, which is the piece's soft turn back to its start
    p.stem = 'lead'
    fam = tune(FAMILY, E)
    play(p, 9, fam, lambda f, s: bowed(f, s, att=0.18, rel=0.6, bright=0.85, vdepth=0.005), 0.2, -0.15, 0.45)
    play(p, 17, fam, lambda f, s: bowed(f, s, att=0.18, rel=0.9, bright=0.85, vdepth=0.005), 0.2, -0.15, 0.45)
    play(p, 17, [(f / 2, d) for f, d in fam], lambda f, s: bowed(f, s, att=0.25, rel=0.9, bright=0.7, vdepth=0.004), 0.1, 0.2, 0.4)
    p.stem = 'mid'
    t = p.at(17)
    for nm, d in [('E2', 8), ('C2', 8), ('A1', 8), ('B1', 4), ('E2', 4)]:
        p.add(t, horn(hz(nm), d * b * 0.97, 0.5, 0.8), 0.16, 0.25, 0.45)
        t += d * b
    p.render('grimr_fight', room=3.4)


def ormr():
    """The father: the boldest of them, cursed, his dead crew never quiet in his head; the family tune bent and
    broken under it, still there."""
    p = Piece(bpm=96, bars=32)
    b = p.beat
    D = 5  # the family tune moved to D minor ...
    p.stem = 'air'
    p.add_full(wind(p.length + 6, 300, 900, 0.11, 0.8), 0.04, 0.0, 0.3)
    p.stem = 'drums'
    low = lambda: drum(120, 55, 0.35, 0.5, 0.02, 1.7)
    frame = lambda: drum(260, 170, 0.12, 0.8, 0.012, 1.3, tone_ring=0.3)
    ghosts = np.random.default_rng(5).uniform(size=(33, 16))
    for bar in range(1, 33):
        if bar == 32:
            break  # (the last bar: no drums, only the curse's hum and a whisper, back into the start)
        for x in (0, 0.75, 1.5, 2.5, 3.0):
            if (bar <= 2 or bar == 31) and x not in (0, 2.5):
                continue
            p.add(p.at(bar, x), low(), 0.75 if x == 0 else 0.55, R.u(-0.15, 0.15), 0.3)
        if 3 <= bar <= 30:
            for k in range(16):
                accent = k % 4 == 2
                if accent or ghosts[bar, k] > 0.45:
                    p.add(p.at(bar, k * 0.25), frame(), 0.22 if accent else 0.08, 0.35 if k % 2 else -0.35, 0.25)
    # the curse: D against E flat, close and swelling, and A flat below, the tritone
    p.stem = 'low'
    for bar in range(1, 33, 2):
        for nm, pan in (('D3', -0.3), ('Eb3', 0.3)):
            p.add(p.at(bar), bowed(hz(nm), 8 * b, att=1.2, rel=0.8, bright=0.9, vdepth=0.002, tremolo=9.0), 0.07, pan, 0.4)
        p.add(p.at(bar), bowed(hz('Ab2'), 8 * b, att=1.0, rel=0.8, bright=0.8, vdepth=0.001), 0.07, 0.0, 0.3)
        p.add(p.at(bar), bowed(hz('D2'), 8 * b, att=1.0, rel=0.8, bright=0.8, vdepth=0.001), 0.09, 0.0, 0.3)
    # his crew's whispers
    p.stem = 'air2'
    wr = np.random.default_rng(9)
    for bar in range(3, 33):
        if wr.uniform() < 0.6 or bar == 32:
            p.add(p.at(bar, float(wr.uniform(0, 3))), whisper(float(wr.uniform(0.8, 1.8))), 0.05, float(wr.uniform(-0.9, 0.9)), 0.7)
    # his own line, sliding down by half steps (bars 9-16)
    p.stem = 'lead'
    mel = [('D4', 1), ('Eb4', 1), ('D4', 1), ('C4', 1), ('Bb3', 1.5), ('A3', 0.5), ('Ab3', 1), ('A3', 1),
           ('D4', 1), ('F4', 1), ('Eb4', 1), ('D4', 1), ('Ab4', 2), ('G4', 1), ('F4', 1), ('D4', 4)]
    for start in (9, 13):
        play(p, start, tune(mel), lambda f, s: bowed(f, s, att=0.05, rel=0.25, bright=1.3, vdepth=0.005), 0.15, -0.2, 0.35, 0.9)
    # ... and the family tune, bent: some notes fallen a half step, its phrases broken off (bars 17-24 on a high
    # string; 25-30 on the horn, an octave down, the curse winning)
    bent = []
    for i, (nm, d) in enumerate(FAMILY):
        m = midi_of(nm) + D - (1 if i % 3 == 2 else 0)
        bent.append((fhz(m), d))
    broken = bent[:7] + [(0, 2)] + bent[7:11] + [(0, 3)] + bent[14:21] + [(0, 2)]
    play(p, 17, broken, lambda f, s: bowed(f, s, att=0.08, rel=0.35, bright=1.1, vdepth=0.009), 0.16, 0.15, 0.45, 0.9, upto=32)
    play(p, 25, [(f / 2, d) for f, d in broken], lambda f, s: horn(f, s, 0.08, 0.3), 0.15, -0.1, 0.4, 0.9, upto=24)
    p.stem = 'mid'
    for bar in (17, 25):
        p.add(p.at(bar), horn(hz('D2'), 8 * b, 0.3, 0.6), 0.15, -0.1, 0.4)
        p.add(p.at(bar, 8), horn(hz('Ab2'), 8 * b, 0.3, 0.6), 0.14, 0.1, 0.4)
    p.stem = 'choir'
    for bar in range(25, 33, 2):
        for nm in ('D4', 'Eb4', 'A3'):
            p.add(p.at(bar), voice(hz(nm), 8 * b, 'oh', 0.5, 0.9, singers=3), 0.035, R.u(-0.5, 0.5), 0.55)
    p.render('ormr_fight')


def hafdis():
    """The mother: the first to carry the curse, the sea's guardian, a shield-maiden still. Her family's tune
    whole at last, sung by the valkyries; the sea's swell under it; the fastest and widest of the three."""
    p = Piece(bpm=104, bars=32)
    b = p.beat
    p.stem = 'air'
    # the sea's swell, low (no hiss): slow waves
    n = int((p.length + 6) * SR)
    tt = np.arange(n) / SR
    swell = bandpass(R.noise(n), 70, 420) * (0.25 + 0.75 * (0.5 + 0.5 * np.sin(TAU * tt / (p.beat * 8)) ) ** 2)
    p.add_full(swell, 0.08, 0.0, 0.3)
    chords = {'Am': ['A2', 'E3', 'A3', 'C4', 'E4'], 'F': ['F2', 'C3', 'F3', 'A3', 'C4'],
              'C': ['C3', 'G3', 'C4', 'E4', 'G4'], 'G': ['G2', 'D3', 'G3', 'B3', 'D4'],
              'Em': ['E2', 'B2', 'E3', 'G3', 'B3'], 'Dm': ['D3', 'A3', 'D4', 'F4', 'A4']}
    # the chords under the family tune, a bar each
    prog = ['Am', 'Am', 'C', 'Em', 'Am', 'F', 'Dm', 'Em', 'Am', 'F', 'C', 'G', 'F', 'G', 'Em', 'Am']
    p.stem = 'mid'
    order = [0, 2, 3, 4, 3, 2, 1, 2]
    for bar in range(1, 33):
        notes = chords[prog[(bar - 1) % 16]]
        for i, k in enumerate(order):
            if bar == 32 and i >= 4:
                break  # (the last half bar: the lyre lets go, back into the start)
            p.add(p.at(bar, i * 0.5), pluck(hz(notes[k]), 2.4), 0.12 if i % 2 == 0 else 0.09, -0.35 + 0.1 * (i % 3), 0.35)
    p.stem = 'drums'
    big = lambda: drum(105, 54, 0.42, 0.55, 0.025, 1.7)
    mid = lambda: drum(170, 100, 0.22, 0.6, 0.015, 1.4)
    hi = lambda: drum(340, 230, 0.08, 0.7, 0.01, 1.3)
    for bar in range(5, 32):
        last = bar == 31
        for x, g in ((0, 0.85), (2.5, 0.6), (3, 0.7)):
            if last and x:
                continue
            p.add(p.at(bar, x), big(), g, 0.0, 0.35)
        if last:
            continue
        for x in (1, 3.5):
            p.add(p.at(bar, x), mid(), 0.45, 0.2, 0.3)
        if bar >= 9:
            for k in range(8):
                p.add(p.at(bar, k * 0.5), hi(), 0.14 if k % 2 else 0.08, -0.3, 0.25)
        if bar % 8 == 0:
            for k, x in enumerate((2, 2.5, 3, 3.25, 3.5, 3.75)):
                p.add(p.at(bar, x), mid(), 0.35 + 0.05 * k, 0.1, 0.3)
    p.stem = 'low'
    for bar in range(9, 33):
        notes = chords[prog[(bar - 1) % 16]]
        p.add(p.at(bar), bowed(hz(notes[0]), 4 * b * 0.99, att=0.4, rel=0.7, bright=0.8, vdepth=0.003), 0.1, -0.1, 0.35)
        p.add(p.at(bar), bowed(hz(notes[2]), 4 * b * 0.99, att=0.4, rel=0.7, bright=0.8, vdepth=0.003), 0.07, 0.2, 0.35)
    # the family tune, whole: the valkyries sing it (bars 9-16), then again with the men an octave down and the
    # horn above (25-32), its last long A the turn back to the start
    p.stem = 'lead'
    fam = tune(FAMILY, 12)  # (an octave up: her voice)
    sing = lambda f, s: voice(f, s, 'ah', 0.1, 0.5, singers=4, detune=0.008, vdepth=0.007)
    play(p, 9, fam, sing, 0.08, 0.15, 0.5, 0.97)
    play(p, 25, fam, sing, 0.08, 0.15, 0.5, 0.97)
    play(p, 25, tune(FAMILY), lambda f, s: voice(f, s, 'oh', 0.12, 0.5, singers=3), 0.055, -0.15, 0.5, 0.97)
    # the horn's answer between them (bars 17-24), and its harmony over the last time through
    p.stem = 'horn'
    answer = [('E4', 4), ('C4', 4), ('D4', 2), ('E4', 2), ('B3', 4), ('C4', 4), ('A3', 4), ('B3', 2), ('D4', 2), ('E4', 4)]
    play(p, 17, tune(answer), lambda f, s: horn(f, s), 0.18, 0.3, 0.4, 0.95)
    over = [('E4', 4), ('G4', 4), ('E4', 4), ('B3', 4), ('C4', 4), ('A3', 4), ('B3', 4), ('C4', 2), ('E4', 2)]
    play(p, 25, tune(over), lambda f, s: horn(f, s, 0.2, 0.5), 0.1, 0.35, 0.45, 0.97)
    p.render('hafdis_fight')


if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    for name, fn in (("ketill", ketill), ("grimr", grimr), ("ormr", ormr), ("hafdis", hafdis)):
        if which in ("all", name):
            fn()
