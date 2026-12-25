#!/usr/bin/env python3
"""Turns the downloaded CC0 originals into Assets/_Project/Resources/Music/*.ogg at matched loudness.

    python3 Tools/Audio/make_music.py <folder with the downloads>

Sources and licences are listed in Resources/Music/CREDITS.txt. Needs numpy, soundfile and ffmpeg.
"""
import os, re, subprocess, sys
import numpy as np
import soundfile as sf

R = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'Resources', 'Music')
CEILING = 10 ** (-1.5 / 20)

# output name, downloaded file, target loudness (LUFS), is a seamless loop (keep every sample)
TRACKS = [
    ('Menu_LamentOfTheWar', 'lament.mp3', -18, False),
]

def loudness(path):
    log = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', path, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr
    return float(re.findall(r'I:\s+(-?[\d.]+) LUFS', log)[-1])

def limit(x):
    """Look-ahead peak limiter: a smooth gain dip around anything over the ceiling."""
    block = 512
    n = (len(x) + block - 1) // block
    peak = np.array([np.abs(x[i * block:(i + 1) * block]).max() for i in range(n)])
    gain = np.minimum(1.0, CEILING / (peak + 1e-9))
    wide = np.array([gain[max(0, i - 4):i + 5].min() for i in range(n)])
    smooth = np.convolve(np.pad(wide, 3, mode='edge'), np.ones(7) / 7, 'valid')
    g = np.interp(np.arange(len(x)), np.arange(n) * block + block / 2, smooth)
    return np.clip(x * g[:, None], -CEILING, CEILING)

def main(src):
    os.makedirs(OUT, exist_ok=True)
    for name, file, target, loop in TRACKS:
        path = os.path.join(src, file)
        if not os.path.exists(path):
            print('missing', path)
            continue
        raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', '2', '-ar', str(R), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
        x = np.frombuffer(raw, np.float32).reshape(-1, 2).astype(np.float64)
        if not loop:
            loud = np.nonzero(np.abs(x).max(1) > 10 ** (-55 / 20))[0]
            x = x[loud[0]:loud[-1] + 1].copy()
        x = x * 10 ** ((target - loudness(path)) / 20)
        x = limit(x).astype(np.float32)
        dst = os.path.join(OUT, name + '.ogg')
        with sf.SoundFile(dst, 'w', R, 2, format='OGG', subtype='VORBIS') as f:
            for i in range(0, len(x), 4096):   # libvorbis can crash on one very large write
                f.write(x[i:i + 4096])
        y, _ = sf.read(dst)
        print(f'{name}: {len(y) / R:.1f}s {loudness(dst):.1f} LUFS peak {np.abs(y).max():.2f} '
              f'{os.path.getsize(dst) / 1e6:.1f} MB (source samples {len(x)}, decoded {len(y)})')

if __name__ == '__main__':
    main(sys.argv[1])
