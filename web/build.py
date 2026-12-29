"""NEON FROST (web) - builds the browser version into web/dist (static files, no server code).

    PY web/build.py            # full build (first run downloads Pyodide and renders the sounds, later runs use web/.cache)
    PY web/serve.py            # then open http://localhost:8123

Needs numpy + pygame-ce (the game's own .venv) and ffmpeg in PATH for the sounds."""
import hashlib
import io
import json
import os
import shutil
import subprocess
import sys
import tarfile
import urllib.request
import zipfile
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
DIST = os.path.join(HERE, 'dist')
CACHE = os.path.join(HERE, '.cache')
PYODIDE = '314.0.8'
CORE_URL = 'https://github.com/pyodide/pyodide/releases/download/%s/pyodide-core-%s.tar.bz2' % (PYODIDE, PYODIDE)
CORE_SHA = 'ff3e5f9d9bc8e98ff30b99515535fc24d375994f47a978c61975d653e162ca37'
CDN = 'https://cdn.jsdelivr.net/pyodide/v%s/full/' % PYODIDE
WHEELS = ('numpy', 'pygame-ce')
CORE_FILES = ('pyodide.mjs', 'pyodide.asm.mjs', 'pyodide.asm.js', 'pyodide.asm.wasm', 'python_stdlib.zip', 'pyodide-lock.json')
MODULES = ('actors', 'combat_fx', 'const', 'data', 'districts', 'events', 'events_gangs', 'fx', 'game', 'gfx', 'inputs', 'levelgen',
           'meta', 'music', 'persist', 'present', 'settings', 'soundscape', 'sprites_chars', 'sprites_world', 'stadtform', 'stadtleben', 'direktor', 'atmosphaere', 'tilt', 'ui', 'world')
SYNTH = ('xmas', 'gameover')                    # music that exists only as built-in loops (no file in music/)
# the only differences between main.py and the web version; the build stops when main.py no longer fits
MAIN_PATCH = (('def main():', 'async def main():'), ('clock.tick(settings.frame_cap())', '(await clock.tick_async(settings.frame_cap()))'),
              ('frame = pygame.Surface(', 'from web_boot import Layer; frame = Layer('),
              ('glow = pygame.Surface(', 'glow = Layer('), ('uis = pygame.Surface(', 'uis = Layer('))


def fetch(url, sha, name):
    path = os.path.join(CACHE, name)
    if not (os.path.isfile(path) and hashlib.sha256(open(path, 'rb').read()).hexdigest() == sha):
        print('Lade', name)
        data = urllib.request.urlopen(url, timeout=120).read()
        if hashlib.sha256(data).hexdigest() != sha:
            raise SystemExit('Prüfsumme falsch: ' + url)
        os.makedirs(CACHE, exist_ok=True)
        with open(path, 'wb') as f:
            f.write(data)
    return path


def build_pyodide():
    out = os.path.join(DIST, 'pyodide')
    os.makedirs(out)
    with tarfile.open(fetch(CORE_URL, CORE_SHA, 'pyodide-core-%s.tar.bz2' % PYODIDE)) as t:
        for m in t.getmembers():
            name = os.path.basename(m.name)
            if m.isfile() and name in CORE_FILES:
                with open(os.path.join(out, name), 'wb') as f:
                    f.write(t.extractfile(m).read())
    lock = json.load(open(os.path.join(out, 'pyodide-lock.json'), encoding='utf-8'))
    need, seen = list(WHEELS), set()
    while need:
        k = need.pop()
        if k in seen:
            continue
        seen.add(k)
        p = lock['packages'][k]
        need += p['depends']
        shutil.copy(fetch(CDN + p['file_name'], p['sha256'], p['file_name']), out)


def build_game():
    src = open(os.path.join(ROOT, 'main.py'), encoding='utf-8').read()
    for a, b in MAIN_PATCH:
        if src.count(a) != 1:
            raise SystemExit('main.py passt nicht mehr zum Web-Build: %r kommt %d-mal vor' % (a, src.count(a)))
        src = src.replace(a, b)
    compile(src, 'main_web.py', 'exec')
    with zipfile.ZipFile(os.path.join(DIST, 'game.zip'), 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        z.writestr('main_web.py', src)
        for m in MODULES:
            z.write(os.path.join(ROOT, m + '.py'), m + '.py')
        for f in ('web_boot.py', 'audio.py'):
            z.write(os.path.join(HERE, 'py', f), f)
        for f in ('ui.ttf', 'mono.ttf'):
            z.write(os.path.join(HERE, 'fonts', f), 'fonts/' + f)
        z.write(os.path.join(ROOT, 'music', 'levels.json'), 'music/levels.json')
        for f in tracks():
            z.writestr('music/' + f, b'')          # music.py only checks that the file exists, the browser streams the real one


def tracks():
    return sorted(f for f in os.listdir(os.path.join(ROOT, 'music')) if f.endswith('.mp3') and f != 'trailer.mp3')


def encode(arr):
    """int16 array (n,) or (n, 2) -> ogg vorbis bytes"""
    ch = 1 if arr.ndim == 1 else arr.shape[1]
    return subprocess.run(['ffmpeg', '-loglevel', 'error', '-f', 's16le', '-ar', '44100', '-ac', str(ch), '-i', 'pipe:0', '-map_metadata', '-1',
                           '-c:a', 'libvorbis', '-q:a', '3', '-f', 'ogg', 'pipe:1'], input=arr.tobytes(), stdout=subprocess.PIPE, check=True).stdout


def build_sounds():
    """all sounds of audio.py in one file; cached by the hash of audio.py"""
    key = hashlib.sha256(open(os.path.join(ROOT, 'audio.py'), 'rb').read() + repr(SYNTH).encode()).hexdigest()[:16]
    cj, cb = os.path.join(CACHE, 'sounds_%s.json' % key), os.path.join(CACHE, 'sounds_%s.bin' % key)
    if not (os.path.isfile(cj) and os.path.isfile(cb)):
        print('Klänge werden erzeugt (dauert einmalig etwas)')
        sys.path.insert(0, ROOT)
        os.environ.setdefault('PYGAME_HIDE_SUPPORT_PROMPT', '1')
        import audio
        import numpy as np

        def track(name):
            p = audio._track_path(name)
            return np.load(p) if os.path.isfile(p) else audio._to_i16(audio._render_track(name))

        jobs = []
        for table in (audio._build_sfx(), audio._build_env_sfx()):
            jobs += [(n, audio._to_i16(v)) for n, vs in table.items() for v in vs]
        jobs += [(n, track(n)) for n in audio.AMBIENCES] + [('trk_' + n, track(n)) for n in SYNTH]
        with ThreadPoolExecutor(4) as ex:
            data = list(ex.map(lambda j: encode(j[1]), jobs))
        index, blob = {}, io.BytesIO()
        for (name, _), d in zip(jobs, data):
            index.setdefault(name, []).append([blob.tell(), len(d)])
            blob.write(d)
        os.makedirs(CACHE, exist_ok=True)
        with open(cb, 'wb') as f:
            f.write(blob.getvalue())
        with open(cj, 'w', encoding='utf-8') as f:
            json.dump(index, f)
    shutil.copy(cj, os.path.join(DIST, 'sounds.json'))
    shutil.copy(cb, os.path.join(DIST, 'sounds.bin'))


def main():
    if os.path.isdir(DIST):
        shutil.rmtree(DIST)
    os.makedirs(os.path.join(DIST, 'music'))
    build_pyodide()
    build_game()
    build_sounds()
    for f in ('index.html', 'host.js', 'touch.js', 'manifest.json', 'icon.png', os.path.join('blit', 'blit.wasm')):
        shutil.copy(os.path.join(HERE, f), DIST)
    shutil.copytree(os.path.join(HERE, 'fonts'), os.path.join(DIST, 'fonts'), ignore=shutil.ignore_patterns('*.ttf'))     # licences
    for f in tracks():
        shutil.copy(os.path.join(ROOT, 'music', f), os.path.join(DIST, 'music'))
    open(os.path.join(DIST, '.nojekyll'), 'w').close()
    size = sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(DIST) for f in fs)
    print('WEB BUILD OK  %.1f MB in web/dist' % (size / 1e6))


if __name__ == '__main__':
    main()
