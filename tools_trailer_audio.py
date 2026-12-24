"""Analyse music/trailer.* : length, loudness curve, drop, tempo, beat grid -> music/trailer_analysis.json"""
import os, sys, json
os.environ['SDL_VIDEODRIVER'] = 'dummy'; os.environ['SDL_AUDIODRIVER'] = 'dummy'
import numpy as np, pygame
pygame.mixer.pre_init(44100, -16, 2, 1024); pygame.init(); pygame.mixer.init()
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'music')
path = next(os.path.join(D, 'trailer' + e) for e in ('.mp3', '.ogg', '.wav') if os.path.exists(os.path.join(D, 'trailer' + e)))
s = pygame.mixer.Sound(path)
a = pygame.sndarray.array(s).astype(np.float32) / 32768.0
m = a.mean(axis=1) if a.ndim > 1 else a
sr = 44100
hop = 441                      # 10 ms
n = len(m) // hop
fr = m[:n * hop].reshape(n, hop)
rms = np.sqrt((fr ** 2).mean(axis=1))
# half-second loudness curve
sec = np.array([rms[i:i + 50].mean() for i in range(0, n, 50)])
# onset envelope (positive loudness change of the low band emphasised signal)
env = np.maximum(0, np.diff(np.log1p(rms * 40), prepend=0))
# tempo by autocorrelation between 70 and 180 bpm
e = env - env.mean()
best = (0, 0)
for bpm10 in range(700, 1801):
    lag = 6000.0 / bpm10 * 10          # in 10ms hops
    l = int(round(lag))
    if l >= len(e): continue
    c = float((e[:-l] * e[l:]).sum()) + 0.5 * float((e[:-2 * l] * e[2 * l:]).sum()) if 2 * l < len(e) else 0
    if c > best[0]: best = (c, bpm10 / 10)
bpm = best[1]
# drop = start of the loudest sustained section: first half-second where the 4 s mean ahead exceeds 75% of the max 4 s mean
w = 8
ahead = np.array([sec[i:i + w].mean() for i in range(len(sec))])
thr = 0.75 * ahead.max()
drop = next(i for i in range(len(ahead)) if ahead[i] >= thr and sec[i] >= 0.6 * ahead.max()) * 0.5
# refine drop to the strongest onset within +-0.6 s
i0 = int(max(0, (drop - 0.6) * 100)); i1 = int((drop + 0.6) * 100)
drop = (i0 + int(np.argmax(env[i0:i1]))) / 100.0
# beat phase: maximise onset energy on the grid after the drop
period = 60.0 / bpm
best = (-1, 0)
for ph in np.arange(0, period, 0.01):
    idx = ((np.arange(drop + ph, len(m) / sr - 0.1, period)) * 100).astype(int)
    idx = idx[idx < len(env)]
    sc = float(env[idx].sum())
    if sc > best[0]: best = (sc, ph)
first = drop + best[1]
beats = [round(float(t), 3) for t in np.arange(first - int(first / period) * period, len(m) / sr, period)]
# strongest hits (big onsets) and quiet windows
hits = sorted(sorted(range(len(env)), key=lambda i: -env[i] * rms[min(len(rms) - 1, i + 5)])[:60])
hl = []
for i in hits:
    if not hl or i / 100 - hl[-1] > 0.8: hl.append(i / 100)
out = {'file': os.path.basename(path), 'seconds': round(len(m) / sr, 2), 'bpm': bpm, 'beat_period': round(period, 4),
       'drop': round(drop, 2), 'beats': beats, 'big_hits': [round(x, 2) for x in hl][:24],
       'loudness_half_seconds': [round(float(x), 3) for x in sec]}
json.dump(out, open(os.path.join(D, 'trailer_analysis.json'), 'w'), indent=1)
print('len %.1fs bpm %.1f drop %.2fs hits %s' % (out['seconds'], bpm, drop, out['big_hits']))
mx = sec.max()
print(''.join(' .:-=+*#%@'[min(9, int(x / mx * 9.99))] for x in sec))
print(''.join(str((i // 20) % 10) if i % 20 == 0 else ' ' for i in range(len(sec))), '(digit = 10 s steps)')
