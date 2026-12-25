#!/usr/bin/env python3
"""Offline synthesis of every sound effect and ambience loop. Everything here is original (no samples).

    python3 Tools/Audio/make_sfx.py

writes Assets/_Project/Resources/Sfx/*.wav. Variations are named <SfxKind>_2, _3 ...; Sfx.cs picks one at random.
"""
import os, wave
import numpy as np

R = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', '_Project', 'Resources', 'Sfx')


# ---------- building blocks ----------

def T(sec):
    return np.arange(int(sec * R)) / R

def noise(rng, n):
    return rng.standard_normal(n) * 0.33

def filt(x, lo=None, hi=None, order=2, circular=False):
    """Zero-phase Butterworth-shaped filter done in the frequency domain (lo = high-pass, hi = low-pass)."""
    n = len(x) if circular else len(x) * 2
    X = np.fft.rfft(x, n)
    f = np.fft.rfftfreq(n, 1 / R)
    g = np.ones_like(f)
    if hi:
        g /= np.sqrt(1 + (f / hi) ** (2 * order))
    if lo:
        g *= 1 / np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** (2 * order))
    return np.fft.irfft(X * g, n)[:len(x)]

def env(t, attack, decay):
    return np.clip(t / max(attack, 1e-5), 0, 1) * np.exp(-np.maximum(t - attack, 0) / decay)

def sweep(t, f0, f1, tau):
    """Sine whose pitch falls from f0 to f1 with time constant tau."""
    f = f1 + (f0 - f1) * np.exp(-t / tau)
    return np.sin(2 * np.pi * np.cumsum(f) / R)

def reverb(x, rng, sec, wet, bright=3000, predelay=0.02, circular=False):
    n = int(sec * R)
    t = np.arange(n) / R
    ir = filt(noise(rng, n), lo=80, hi=bright, order=1) * np.exp(-t * 6.9 / sec)
    p = int(predelay * R)
    ir = np.concatenate([np.zeros(p), ir])
    ir /= np.sqrt(np.sum(ir ** 2))
    size = len(x) if circular else len(x) + len(ir)
    wetsig = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size)
    dry = x if circular else np.concatenate([x, np.zeros(len(ir))])
    return dry + wetsig * wet

def place(dst, src, at, gain=1.0, wrap=False):
    i = int(at * R)
    if wrap:
        idx = (np.arange(len(src)) + i) % len(dst)
        np.add.at(dst, idx, src * gain)
    else:
        m = min(len(src), len(dst) - i)
        if m > 0:
            dst[i:i + m] += src[:m] * gain

def finish(x, peak=0.9, drive=1.0, fade=0.03, tail_db=-55, maxlen=None):
    x = filt(x, lo=28)
    x /= np.max(np.abs(x)) + 1e-9
    if drive > 1:
        x = np.tanh(x * drive) / np.tanh(drive)
    if maxlen:
        x = x[:int(maxlen * R)]
        fade = max(fade, maxlen * 0.25)
    else:
        loud = np.nonzero(np.abs(x) > 10 ** (tail_db / 20))[0]
        x = x[:loud[-1] + 1]
    f = min(int(fade * R), len(x))
    x[-f:] *= np.linspace(1, 0, f) ** 1.5
    x[:44] *= np.linspace(0, 1, 44)
    return x / (np.max(np.abs(x)) + 1e-9) * peak

def save(name, x, stereo=False):
    os.makedirs(OUT, exist_ok=True)
    pcm = (np.clip(x, -1, 1) * 32767).astype('<i2')
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(2 if stereo else 1)
        w.setsampwidth(2)
        w.setframerate(R)
        w.writeframes(pcm.tobytes())
    rms = 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9)
    print(f'{name:18s} {len(x) / R:6.2f}s peak {np.abs(x).max():.2f} rms {rms:6.1f} dB')


# ---------- weapons ----------

def shot(rng, crack_hz, body_f0, body_f1, body_tau, body_gain, tail=0.12):
    """One gunshot: supersonic crack, muzzle blast noise and a falling thump."""
    t = T(0.35)
    n = len(t)
    crack = filt(noise(rng, n), lo=crack_hz, hi=9000) * env(t, 0.0003, 0.006) * 2.2
    blast = filt(noise(rng, n), lo=150, hi=2800) * env(t, 0.001, 0.035) * 1.6
    thump = sweep(t, body_f0, body_f1, 0.03) * env(t, 0.002, body_tau) * body_gain
    smoke = filt(noise(rng, n), hi=900) * env(t, 0.01, tail) * 0.5
    return crack + blast + thump + smoke

def rifle(rng):
    x = shot(rng, 1500, 260, 90, 0.04, 0.7)
    return finish(reverb(x, rng, 0.9, 0.35, 3200, 0.05), 0.8, drive=2.0, maxlen=0.8)

def machinegun(rng):
    out = np.zeros(int(0.75 * R))
    at = 0.0
    for i in range(int(rng.integers(5, 7))):
        place(out, shot(rng, 1100, 210, 80, 0.035, 0.9, 0.06), at, rng.uniform(0.75, 1.0))
        at += 0.078 * rng.uniform(0.93, 1.07)
    return finish(reverb(out, rng, 0.8, 0.25, 2800, 0.04), 0.82, drive=2.0, maxlen=1.1)

def flak(rng):
    out = np.zeros(int(1.0 * R))
    at = 0.0
    for i in range(5):
        t = T(0.35)
        ring = sum(np.sin(2 * np.pi * f * rng.uniform(0.98, 1.02) * t) for f in (690, 1130, 1810)) * env(t, 0.001, 0.025) * 0.12
        place(out, shot(rng, 700, 170, 55, 0.06, 1.5, 0.08) + ring, at, rng.uniform(0.8, 1.0))
        at += 0.125 * rng.uniform(0.95, 1.05)
    return finish(reverb(out, rng, 1.1, 0.3, 2600, 0.06), 0.85, drive=2.2, maxlen=1.45)

def big_gun(rng, f0, f1, body_tau, blast_hz, tail, rt, length):
    t = T(length)
    n = len(t)
    crack = filt(noise(rng, n), lo=900, hi=7000) * env(t, 0.0004, 0.012) * 2.0
    blast = filt(noise(rng, n), hi=blast_hz) * env(t, 0.002, 0.09) * 2.6
    thump = sweep(t, f0, f1, 0.07) * env(t, 0.004, body_tau) * 1.6
    rumble = filt(noise(rng, n), hi=240, order=3) * env(t, 0.05, tail) * 2.6
    x = crack + blast + thump + rumble
    return reverb(x, rng, rt, 0.45, 1600, 0.09)

def cannon(rng):
    return finish(big_gun(rng, 150, 48, 0.14, 2200, 0.28, 1.5, 0.9), 0.9, drive=2.4, maxlen=1.6)

def howitzer(rng):
    x = big_gun(rng, 110, 32, 0.3, 1400, 0.6, 2.4, 1.8)
    place(x, filt(noise(rng, int(0.5 * R)), hi=500) * env(T(0.5), 0.02, 0.12), 0.33 + rng.uniform(0, 0.08), 0.9)  # slap off the ground
    return finish(x, 0.95, drive=2.6, maxlen=3.0)

def rocket(rng):
    t = T(1.5)
    n = len(t)
    raw = noise(rng, n)
    # a band of noise that opens up and then drops as the rocket leaves
    a = filt(raw, lo=900, hi=5000) * env(t, 0.05, 0.22)
    b = filt(raw, lo=300, hi=1800) * env(t, 0.12, 0.45)
    c = filt(raw, lo=90, hi=600) * env(t, 0.2, 0.6)
    flutter = 1 + 0.35 * filt(noise(rng, n), hi=35) * 6
    hiss = (a * 2.0 + b * 1.6 + c * 1.4) * flutter
    ignite = filt(noise(rng, n), hi=1200) * env(t, 0.002, 0.05) * 2.0
    return finish(reverb(hiss + ignite, rng, 1.0, 0.2, 2500), 0.85, drive=1.8, maxlen=1.8)

def whistle(rng):
    dur = 1.2
    t = T(dur)
    p = t / dur
    f = 1750 * (620 / 1750) ** (p ** 1.3) * (1 + 0.006 * np.sin(2 * np.pi * 11 * t))
    ph = 2 * np.pi * np.cumsum(f) / R
    tone = np.sin(ph) + 0.22 * np.sin(2 * ph) + 0.06 * np.sin(3 * ph)
    air = filt(noise(rng, len(t)), lo=1200, hi=4500) * 0.5 + filt(noise(rng, len(t)), lo=300, hi=1100) * p * 0.6
    amp = (0.12 + 0.88 * p ** 1.6) * np.clip(t / 0.08, 0, 1) * np.clip((dur - t) / 0.04, 0, 1)
    x = (tone * 0.55 + air) * amp
    return finish(x, 0.6, maxlen=None, fade=0.02)


# ---------- explosions ----------

def debris(rng, x, start, spread, count, gain):
    for _ in range(count):
        d = rng.uniform(0.004, 0.02)
        t = T(d * 4)
        lo = rng.uniform(400, 2500)
        g = filt(noise(rng, len(t)), lo=lo, hi=lo * 3) * env(t, 0.0005, d)
        at = start + rng.exponential(spread)
        place(x, g, at, gain * rng.uniform(0.2, 1.0) * np.exp(-(at - start) / (spread * 3)))

def explosion_small(rng):
    t = T(1.3)
    n = len(t)
    x = (filt(noise(rng, n), lo=700, hi=6000) * env(t, 0.0005, 0.018) * 1.8
         + filt(noise(rng, n), hi=1500) * env(t, 0.003, 0.14) * 2.4
         + sweep(t, 130, 45, 0.06) * env(t, 0.003, 0.12) * 1.2
         + filt(noise(rng, n), hi=300, order=3) * env(t, 0.04, 0.3) * 2.0)
    debris(rng, x, 0.08, 0.22, 45, 0.9)
    return finish(reverb(x, rng, 1.2, 0.35, 2200, 0.05), 0.9, drive=2.2, maxlen=1.8)

def explosion_big(rng):
    t = T(2.6)
    n = len(t)
    x = (filt(noise(rng, n), lo=500, hi=5000) * env(t, 0.0005, 0.03) * 1.8
         + filt(noise(rng, n), hi=900) * env(t, 0.004, 0.3) * 2.8
         + sweep(t, 90, 28, 0.15) * env(t, 0.006, 0.35) * 1.8
         + filt(noise(rng, n), hi=180, order=3) * env(t, 0.08, 0.75) * 3.4)
    for _ in range(3):  # secondary thuds as it collapses
        place(x, filt(noise(rng, int(0.5 * R)), hi=rng.uniform(350, 800)) * env(T(0.5), 0.004, 0.09), rng.uniform(0.12, 0.6), rng.uniform(0.7, 1.3))
    debris(rng, x, 0.18, 0.45, 110, 0.9)
    return finish(reverb(x, rng, 2.2, 0.4, 1800, 0.08), 0.95, drive=2.4, maxlen=3.4)


# ---------- interface ----------

def bell(freq, dur, tau, partials=((1, 1), (2, 0.35), (3, 0.15), (4.2, 0.06))):
    t = T(dur)
    return sum(a * np.sin(2 * np.pi * freq * m * t) * np.exp(-t * m ** 0.5 / tau) for m, a in partials) * np.clip(t / 0.004, 0, 1)

def click(rng):
    t = T(0.09)
    x = filt(noise(rng, len(t)), lo=1800, hi=6500) * env(t, 0.0002, 0.004) * 1.5 + np.sin(2 * np.pi * 620 * t) * env(t, 0.0005, 0.012) * 0.6
    return finish(x, 0.45, fade=0.01)

def build_done(rng):
    x = np.zeros(int(1.6 * R))
    for at, f in ((0.0, 392.0), (0.11, 523.25), (0.22, 783.99)):
        place(x, bell(f, 1.1, 0.35), at, 0.8)
    return finish(reverb(x, rng, 1.2, 0.25, 4000), 0.55, maxlen=1.6)

def brass(freq, dur, bright=1.0):
    t = T(dur)
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.25) * 3, 0, 1)
    ph = 2 * np.pi * np.cumsum(freq * vib) / R
    e = np.clip(t / 0.05, 0, 1) * np.clip((dur - t) / 0.12, 0, 1) * (0.8 + 0.2 * np.exp(-t * 4))
    x = np.zeros_like(t)
    for k in range(1, 16):
        if freq * k > 7000:
            break
        ramp = np.clip(t / (0.015 * k + 0.01), 0, 1)  # upper partials speak later, like a real horn
        x += np.sin(k * ph) / k ** (1.35 / bright) * ramp / (1 + (freq * k / 2600) ** 2)
    return x * e

def timpani(rng, freq, dur=1.6):
    t = T(dur)
    x = sum(a * np.sin(2 * np.pi * freq * m * t) * np.exp(-t / d) for m, a, d in ((1, 1, 0.6), (1.5, 0.5, 0.35), (1.99, 0.25, 0.25)))
    x += filt(noise(rng, len(t)), hi=700) * env(t, 0.001, 0.03) * 1.5
    return x * np.clip(t / 0.004, 0, 1)

def win(rng):
    x = np.zeros(int(3.6 * R))
    for at, dur, notes in ((0.0, 0.24, (392.0, 493.88)), (0.26, 0.24, (392.0, 493.88)), (0.52, 0.34, (523.25, 659.25)),
                           (0.9, 2.0, (261.63, 392.0, 523.25, 659.25, 783.99))):
        for f in notes:
            place(x, brass(f, dur, 1.15), at, 0.5)
    for at, f in ((0.0, 98.0), (0.52, 98.0), (0.9, 130.8)):
        place(x, timpani(rng, f), at, 1.2)
    return finish(reverb(x, rng, 1.8, 0.3, 3500), 0.75, maxlen=4.0)

def lose(rng):
    x = np.zeros(int(4.0 * R))
    for at, dur, notes in ((0.0, 0.7, (220.0, 261.63, 329.63)), (0.75, 0.7, (207.65, 261.63, 311.13)), (1.5, 2.2, (110.0, 164.81, 220.0, 261.63))):
        for f in notes:
            place(x, brass(f, dur, 0.8), at, 0.5)
    for at, f in ((0.0, 73.4), (1.5, 55.0)):
        place(x, timpani(rng, f), at, 1.4)
    return finish(reverb(x, rng, 2.2, 0.35, 2000), 0.7, maxlen=4.5)


# ---------- ambience (all seamless loops: circular filtering and wrap-around placement) ----------

def lfo(rng, n, hz):
    """Slow random curve 0..1 that wraps cleanly."""
    x = filt(noise(rng, n), hi=hz, order=2, circular=True)
    x -= x.min()
    return x / (x.max() + 1e-9)

def level(x, rms_db):
    x = x - x.mean()
    x *= 10 ** (rms_db / 20) / np.sqrt(np.mean(x ** 2))
    peak = np.abs(x).max()
    return x if peak < 0.95 else x * 0.95 / peak

def wind(rng, sec=36):
    n = int(sec * R)
    chans = []
    swell = lfo(rng, n, 0.12)
    for _ in range(2):
        low = filt(noise(rng, n), lo=60, hi=380, circular=True) * (0.55 + 0.9 * swell)
        mid = filt(noise(rng, n), lo=350, hi=900, circular=True) * lfo(rng, n, 0.25) ** 2 * 0.55
        leaves = filt(noise(rng, n), lo=2500, hi=6500, circular=True) * lfo(rng, n, 0.4) ** 4 * 0.12
        chans.append(low + mid + leaves)
    return level(np.stack(chans, 1), -24)

def distant_battle(rng, sec=48):
    n = int(sec * R)
    chans = np.zeros((n, 2))
    events = []
    at = 1.0
    while at < sec:
        events.append((at, rng.choice(['boom', 'boom', 'volley', 'mg'], p=[0.35, 0.3, 0.15, 0.2])))
        at += rng.uniform(1.5, 5.5)
    for at, kind in events:
        buf = np.zeros(int(4 * R))
        if kind == 'mg':
            step = rng.uniform(0.07, 0.11)
            for i in range(int(rng.integers(5, 16))):
                t = T(0.08)
                place(buf, filt(noise(rng, len(t)), lo=200, hi=900) * env(t, 0.001, 0.018), i * step, rng.uniform(0.3, 0.55))
        else:
            for i in range(1 if kind == 'boom' else int(rng.integers(3, 6))):
                t = T(2.0)
                thud = filt(noise(rng, len(t)), hi=rng.uniform(110, 260), order=2) * env(t, 0.02, rng.uniform(0.18, 0.55))
                place(buf, thud, i * rng.uniform(0.18, 0.4), rng.uniform(0.6, 1.2))
        buf = reverb(buf, rng, 2.5, 0.8, 700, 0.12)
        pan = rng.uniform(0.15, 0.85)
        gain = rng.uniform(0.4, 1.0)
        place(chans[:, 0], buf, at, gain * np.cos(pan * np.pi / 2), wrap=True)
        place(chans[:, 1], buf, at, gain * np.sin(pan * np.pi / 2), wrap=True)
    return level(chans, -28)

def chirp(rng, f0, f1, dur, trill=0.0):
    t = T(dur)
    f = f0 + (f1 - f0) * t / dur + trill * np.sin(2 * np.pi * rng.uniform(25, 45) * t)
    ph = 2 * np.pi * np.cumsum(f) / R
    return (np.sin(ph) + 0.15 * np.sin(2 * ph)) * np.sin(np.pi * t / dur) ** 2

def birds(rng, sec=41):
    n = int(sec * R)
    chans = np.zeros((n, 2))
    # three "individuals", each with its own song, plus the odd crow
    for who in range(3):
        base = rng.uniform(2600, 4800)
        song = [(base * rng.uniform(0.8, 1.25), base * rng.uniform(0.8, 1.25), rng.uniform(0.05, 0.14), rng.uniform(0, 250), rng.uniform(0.02, 0.09))
                for _ in range(int(rng.integers(3, 7)))]
        pan = (0.2, 0.75, 0.5)[who]
        at = rng.uniform(0, 6)
        while at < sec:
            buf = np.zeros(int(1.5 * R))
            o = 0.0
            for f0, f1, d, tr, gap in song:
                place(buf, chirp(rng, f0, f1, d, tr), o)
                o += d + gap
            buf = reverb(buf, rng, 0.9, 0.5, 6000, 0.03)
            gain = rng.uniform(0.35, 1.0)
            place(chans[:, 0], buf, at, gain * np.cos(pan * np.pi / 2), wrap=True)
            place(chans[:, 1], buf, at, gain * np.sin(pan * np.pi / 2), wrap=True)
            at += rng.uniform(5, 13)
    for at in (11.3, 30.8):
        buf = np.zeros(int(2 * R))
        for i in range(3):
            t = T(0.28)
            ph = 2 * np.pi * np.cumsum(520 - 120 * t / 0.28) / R
            caw = sum(np.sin(k * ph) / k ** 0.6 for k in range(1, 7)) * (1 + 3 * filt(noise(rng, len(t)), hi=90)) * np.sin(np.pi * t / 0.28)
            place(buf, filt(caw, lo=700, hi=2600), i * 0.42)
        buf = reverb(buf, rng, 1.6, 0.9, 2500, 0.08)
        place(chans[:, 0], buf, at, 0.35, wrap=True)
        place(chans[:, 1], buf, at, 0.6, wrap=True)
    return level(chans, -34)


def main():
    for i, (name, make, count) in enumerate((
            ('Rifle', rifle, 4), ('MachineGun', machinegun, 3), ('Cannon', cannon, 3), ('Howitzer', howitzer, 3),
            ('Flak', flak, 3), ('Rocket', rocket, 2), ('Whistle', whistle, 2), ('ExplosionSmall', explosion_small, 4),
            ('ExplosionBig', explosion_big, 3), ('Click', click, 1), ('BuildDone', build_done, 1), ('Win', win, 1), ('Lose', lose, 1))):
        for v in range(count):
            rng = np.random.default_rng(1000 * i + v + 7)
            save(name if v == 0 else f'{name}_{v + 1}', make(rng))
    for name, make, seed in (('AmbienceWind', wind, 11), ('AmbienceBattle', distant_battle, 23), ('AmbienceBirds', birds, 5)):
        x = make(np.random.default_rng(seed))
        save(name, x, stereo=True)


if __name__ == '__main__':
    main()
