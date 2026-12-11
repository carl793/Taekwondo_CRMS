"""
Soundtrack for the 60-second NTA Athlete CRMS ad: a trailer-style electronic bed at 120 BPM (one bar = 2 s),
synthesised from scratch (no samples), so every hit lands on the edit:
  0-4 intro (drone, taiko hits, riser) | 4 title impact | 8-44 six chapters, a drum fill and whoosh at each change
  44 breakdown for dark mode (filter sweep), 46 re-drop | 50 cloud/tiers | 54 final impact and tail.
Writes music.wav (44.1 kHz, 16-bit stereo).
"""
import numpy as np, wave, sys

SR = 44100
DUR = 60.0
N = int(SR * DUR)
BEAT = 0.5
rng = np.random.default_rng(7)
L = np.zeros(N); R = np.zeros(N)


def t_of(n):
    return np.arange(n) / SR


def place(buf, start, sig, gain=1.0):
    i = int(start * SR)
    if i >= N:
        return
    j = min(N, i + len(sig))
    buf[i:j] += sig[: j - i] * gain


def stereo(start, sig, gain=1.0, pan=0.0):
    place(L, start, sig, gain * np.cos((pan + 1) * np.pi / 4) * 1.414)
    place(R, start, sig, gain * np.sin((pan + 1) * np.pi / 4) * 1.414)


def lowpass(x, cutoff):
    """One-pole low-pass; cutoff may be an array (sweeps)."""
    cutoff = np.broadcast_to(np.asarray(cutoff, float), x.shape)
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc = (1 - a[i]) * x[i] + a[i] * acc
        y[i] = acc
    return y


def lp_fast(x, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    from scipy.signal import lfilter  # noqa
    return lfilter([1 - a], [1, -a], x)


try:
    import scipy.signal  # noqa
    HAVE_SCIPY = True
except Exception:
    HAVE_SCIPY = False


def lp(x, cutoff):
    if HAVE_SCIPY and np.isscalar(cutoff):
        return lp_fast(x, cutoff)
    return lowpass(x, cutoff)


def hp(x, cutoff):
    return x - lp(x, cutoff)


# ---- instruments ---------------------------------------------------------------------------
def kick(vel=1.0):
    n = int(0.45 * SR); t = t_of(n)
    f = 45 + 110 * np.exp(-t * 28)
    ph = 2 * np.pi * np.cumsum(f) / SR
    body = np.sin(ph) * np.exp(-t * 7.5)
    click = rng.standard_normal(n) * np.exp(-t * 400) * 0.25
    return (body + click) * vel


def clap(vel=1.0):
    n = int(0.3 * SR); t = t_of(n)
    env = np.zeros(n)
    for k, d in enumerate([0.0, 0.011, 0.022]):
        i = int(d * SR)
        env[i:] += np.exp(-(t[: n - i]) * (60 if k < 2 else 16))
    noise = rng.standard_normal(n)
    noise = hp(lp(noise, 2600), 900)
    return noise * env * 0.9 * vel


def hat(open_=False, vel=1.0):
    n = int((0.22 if open_ else 0.05) * SR); t = t_of(n)
    noise = hp(rng.standard_normal(n), 7000)
    return noise * np.exp(-t * (14 if open_ else 90)) * 0.5 * vel


def taiko(vel=1.0, base=70):
    n = int(1.2 * SR); t = t_of(n)
    f = base + 60 * np.exp(-t * 18)
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 4.2)
    skin = lp(rng.standard_normal(n), 1200) * np.exp(-t * 30) * 0.6
    return (body + skin) * vel


def tom(freq, vel=1.0):
    n = int(0.5 * SR); t = t_of(n)
    f = freq * (1 + 0.6 * np.exp(-t * 25))
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 9) * vel


def saw(freq, n, detune=0.0):
    t = t_of(n)
    ph = (t * freq * (1 + detune)) % 1.0
    return 2 * ph - 1


def note_hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def bass_note(midi, length, vel=1.0):
    n = int(length * SR); t = t_of(n)
    f = note_hz(midi)
    x = saw(f, n) * 0.6 + np.sin(2 * np.pi * f / 2 * t) * 0.7
    env = np.minimum(1, t / 0.005) * np.exp(-t * 2.2)
    return lp(x, 900) * env * vel


def pluck(midi, vel=1.0):
    n = int(0.35 * SR); t = t_of(n)
    f = note_hz(midi)
    x = np.sign(np.sin(2 * np.pi * f * t)) * 0.5 + np.sin(2 * np.pi * f * 2 * t) * 0.3
    return lp(x * np.exp(-t * 11), 5000) * vel * 1.4


def pad_chord(midis, length, vel=1.0, cutoff=1400):
    n = int(length * SR); t = t_of(n)
    x = np.zeros(n)
    for m in midis:
        for d in (-0.004, 0.0, 0.005):
            x += saw(note_hz(m), n, d)
    env = np.minimum(1, t / 0.6) * np.minimum(1, (length - t) / 0.4).clip(0, 1)
    return lp(x / (len(midis) * 3), cutoff) * env * vel


def riser(length, vel=1.0):
    n = int(length * SR); t = t_of(n)
    noise = rng.standard_normal(n)
    sweep = 300 + (t / length) ** 2 * 9000
    x = lowpass(noise, sweep) * (t / length) ** 1.6
    tone = np.sin(2 * np.pi * np.cumsum(200 + 900 * (t / length) ** 2) / SR) * (t / length) ** 2 * 0.25
    return (x * 0.7 + tone) * vel


def whoosh(length=0.5, vel=1.0, rising=True):
    n = int(length * SR); t = t_of(n)
    u = t / length
    sweep = 400 + (u if rising else 1 - u) * 6000
    env = np.sin(np.pi * u) ** 2
    return lowpass(rng.standard_normal(n), sweep) * env * vel


def impact(vel=1.0):
    n = int(3.0 * SR); t = t_of(n)
    boom = np.sin(2 * np.pi * np.cumsum(38 + 70 * np.exp(-t * 9)) / SR) * np.exp(-t * 1.6)
    crack = lp(rng.standard_normal(n), 5000) * np.exp(-t * 6) * 0.5
    return (boom * 1.1 + crack) * vel


# ---- arrangement ---------------------------------------------------------------------------
# A minor: i - VI - III - VII (Am F C G), one chord per bar.
CHORDS = [(57, 60, 64), (53, 57, 60), (48, 52, 55), (55, 59, 62)]
ROOTS = [45, 41, 36, 43]
PENTA = [57, 60, 62, 64, 67, 69, 72, 74, 76]

# Intro 0-4: drone, taiko on 1 and the "and" of 3, riser into the title.
stereo(0.0, pad_chord((45, 52, 57), 4.2, 0.45, cutoff=700))
for s in (0.0, 1.5, 2.0, 3.0, 3.25, 3.5):
    stereo(s, taiko(0.55 if s in (0.0, 2.0) else 0.35, base=62 if s < 3 else 74), pan=-0.2 if s % 1 else 0.2)
stereo(2.0, riser(2.0, 0.45))

# Title impact at 4.
stereo(4.0, impact(0.9))
stereo(4.0, pad_chord(CHORDS[0], 4.0, 0.35, cutoff=1100))
for b in range(8):   # half-time pulse under the title
    s = 4.0 + b * BEAT
    if b % 2 == 0:
        stereo(s, kick(0.7))
    stereo(s + 0.25, hat(vel=0.4), pan=0.3)
stereo(7.0, riser(1.0, 0.35))

# Main groove 8-44 with a fill and whoosh at every chapter change (every 6 s, i.e. 3 bars).
chapters = [8, 14, 20, 26, 32, 38]
groove_end = 44.0
bar = 0
s = 8.0
while s < groove_end - 1e-6:
    chord = CHORDS[bar % 4]; root = ROOTS[bar % 4]
    stereo(s, pad_chord(chord, 2.0, 0.22, cutoff=1600))
    for b in range(4):
        tb = s + b * BEAT
        stereo(tb, kick(0.95))
        if b in (1, 3):
            stereo(tb, clap(0.7), pan=0.05)
        for k in range(4):
            stereo(tb + k * BEAT / 4, hat(vel=0.55 if k % 2 else 0.3), pan=0.35)
        if b == 3:
            stereo(tb + BEAT / 2, hat(True, 0.35), pan=-0.3)
        # bass: eighths on the root (octave jump on the off-beat)
        stereo(tb + 0.02, bass_note(root, 0.22, 0.75))
        stereo(tb + BEAT / 2 + 0.02, bass_note(root + (12 if b % 2 else 0), 0.2, 0.6))
    # pluck motif: sixteenths, a figure per bar from the pentatonic scale
    figure = [0, 2, 4, 3, 5, 4, 2, 1] if bar % 2 == 0 else [2, 4, 6, 5, 4, 3, 1, 0]
    for k, idx in enumerate(figure):
        stereo(s + k * BEAT / 2 + BEAT / 4, pluck(PENTA[idx] + (0 if bar % 4 < 2 else 0), 0.22), pan=-0.45 if k % 2 else 0.45)
    bar += 1
    s += 2.0
for c in chapters[1:] + [44]:
    # tom fill in the last beat before the change, whoosh across it
    for k, f in enumerate([160, 130, 110, 90]):
        stereo(c - BEAT + k * BEAT / 4, tom(f, 0.6), pan=-0.4 + k * 0.25)
    stereo(c - 0.3, whoosh(0.6, 0.35))
for c in chapters:
    stereo(c, impact(0.35))

# 44-46 dark-mode breakdown: drums drop out, filtered pad sweep and a heartbeat kick; 46 re-drop.
n = int(2.0 * SR)
sweep = 250 + (np.arange(n) / n) ** 2 * 3500
brk = pad_chord((45, 52, 57, 60), 2.0, 0.5, cutoff=4000)
stereo(44.0, lowpass(brk, sweep) * 0.9)
stereo(44.0, kick(0.6)); stereo(44.75, kick(0.45)); stereo(45.0, kick(0.6)); stereo(45.75, kick(0.45))
stereo(45.0, riser(1.0, 0.4))
s = 46.0
bar = 0
while s < 54.0 - 1e-6:
    chord = CHORDS[bar % 4]; root = ROOTS[bar % 4]
    stereo(s, pad_chord(chord, 2.0, 0.25, cutoff=2000))
    for b in range(4):
        tb = s + b * BEAT
        stereo(tb, kick(1.0))
        if b in (1, 3):
            stereo(tb, clap(0.75))
        for k in range(4):
            stereo(tb + k * BEAT / 4, hat(vel=0.6 if k % 2 else 0.32), pan=0.35)
        stereo(tb + 0.02, bass_note(root, 0.22, 0.8))
        stereo(tb + BEAT / 2 + 0.02, bass_note(root + 12, 0.2, 0.6))
    for k, idx in enumerate([4, 6, 7, 6, 4, 5, 3, 2]):
        stereo(s + k * BEAT / 2 + BEAT / 4, pluck(PENTA[idx], 0.25), pan=-0.45 if k % 2 else 0.45)
    bar += 1
    s += 2.0
stereo(46.0, impact(0.6))
stereo(50.0, impact(0.4))
for k, f in enumerate([170, 140, 120, 100, 85, 70]):
    stereo(53.25 + k * 0.125, tom(f, 0.7), pan=-0.5 + k * 0.2)
stereo(53.2, whoosh(0.8, 0.4))

# Final 54-60: impact, taiko pair, held chord, tail.
stereo(54.0, impact(1.0))
stereo(54.0, pad_chord((45, 52, 57, 60, 64), 5.6, 0.45, cutoff=2200))
stereo(54.0, taiko(0.8, 60)); stereo(55.0, taiko(0.5, 66)); stereo(56.0, taiko(0.7, 58))
stereo(56.5, pluck(69, 0.3)); stereo(56.75, pluck(72, 0.28)); stereo(57.0, pluck(76, 0.3))

# ---- sidechain duck (pad, bass and plucks dip under each groove kick) --------------------------
# (applied lightly to the whole mix: simple and effective for a trailer bed)
duck = np.ones(N)
for start, end in ((8.0, 44.0), (46.0, 54.0)):
    k = start
    while k < end:
        i = int(k * SR); m = int(0.22 * SR)
        duck[i:i + m] *= 1 - 0.28 * np.exp(-np.arange(min(m, N - i)) / SR * 18)
        k += BEAT
L *= duck; R *= duck

# ---- reverb (FFT convolution with a decaying noise impulse) ------------------------------------
def reverb(x, seconds=1.8, mix=0.18, seed=1):
    n = int(seconds * SR)
    g = np.random.default_rng(seed)
    ir = g.standard_normal(n) * np.exp(-np.arange(n) / SR * (6.9 / seconds))
    ir = lp(ir, 5000)
    ir /= np.sqrt(np.sum(ir ** 2))
    size = 1 << int(np.ceil(np.log2(len(x) + n)))
    wet = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size)[: len(x)]
    return x * (1 - mix) + wet * mix * 1.0

L = reverb(L, seed=1); R = reverb(R, seed=2)

# ---- master: gentle low cut, fade-in/out, soft clip, normalise -----------------------------------
L = hp(L, 30); R = hp(R, 30)
# Tone: less sub-bass, more presence and air (a trailer bed that also reads on laptop speakers).
def tone(x):
    x = x - lp(x, 110) * 0.55        # about -7 dB below 110 Hz
    x = x + hp(x, 2500) * 1.6         # about +8 dB above 2.5 kHz
    return x
L = tone(L); R = tone(R)
fade = np.ones(N)
fade[: int(0.05 * SR)] = np.linspace(0, 1, int(0.05 * SR))
tail = int(1.5 * SR)
fade[-tail:] = np.linspace(1, 0, tail) ** 1.5
L *= fade; R *= fade
peak = max(np.abs(L).max(), np.abs(R).max())
L = np.tanh(L / peak * 1.6) / np.tanh(1.6); R = np.tanh(R / peak * 1.6) / np.tanh(1.6)
L *= 0.89; R *= 0.89
out = np.stack([L, R], axis=1)
pcm = (out * 32767).astype(np.int16)
with wave.open(sys.argv[1] if len(sys.argv) > 1 else 'music.wav', 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes(pcm.tobytes())
print('ok', 'scipy' if HAVE_SCIPY else 'no scipy')
