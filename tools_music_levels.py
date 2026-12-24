"""Measure loudness + length of the files in music/ and write music/levels.json (per-file gain <= 1)."""
import os, json, sys
os.environ.setdefault('SDL_VIDEODRIVER', 'dummy')
import numpy as np, pygame
pygame.mixer.pre_init(44100, -16, 2, 1024); pygame.init()
try:
    pygame.mixer.init()
except Exception:
    os.environ['SDL_AUDIODRIVER'] = 'dummy'; pygame.mixer.init()
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'music')
out = {}
for f in sorted(os.listdir(D)):
    if os.path.splitext(f)[1].lower() not in ('.mp3', '.ogg', '.wav'):
        continue
    s = pygame.mixer.Sound(os.path.join(D, f))
    a = pygame.sndarray.array(s).astype(np.float32) / 32768.0
    rms = float(np.sqrt(np.mean(a * a)))
    peak = float(np.abs(a).max())
    out[os.path.splitext(f)[0]] = {'rms': rms, 'peak': peak, 'seconds': round(s.get_length(), 1)}
    del s, a
ref = min(v['rms'] for v in out.values())
for k, v in out.items():
    v['gain'] = round(max(0.35, min(1.0, ref / v['rms'])), 3)
    print('%-12s %6.1fs rms %.3f peak %.2f gain %.2f' % (k, v['seconds'], v['rms'], v['peak'], v['gain']))
json.dump(out, open(os.path.join(D, 'levels.json'), 'w'), indent=1)
