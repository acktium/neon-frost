"""NEON FROST (web) - drop-in replacement for audio.py: same public functions, sound comes from WebAudio (web/host.js).

The sounds themselves are rendered once at build time by the desktop audio.py (web/build.py)."""
import random
import time

from js import NF

TRACKS = ("menu", "explore", "combat", "boss", "xmas", "gameover", "campfire")
_SFX_ALIAS = {"church_bell": "bell"}
_MUSIC_GAIN = 0.75
_AMB_GAIN = 0.8
_ok = False
_variants = {}
_last = {}
_amb = {}
_vol_sfx = 1.0
_vol_music = 0.6
_cur = None


def pre_init():
    pass


def init():
    global _ok, _variants
    try:
        _variants = NF.audio.variants().to_py()
        _ok = True
    except Exception as e:
        print('audio off:', e)


def play(name, volume=1.0, pan=0.0):
    try:
        if not _ok:
            return
        n = _variants.get(name)
        if not n:
            name = _SFX_ALIAS.get(name)
            n = _variants.get(name)
            if not n:
                return
        now = time.perf_counter()
        if now - _last.get(name, -1.0) < 0.03:
            return
        _last[name] = now
        v = max(0.0, min(1.0, float(volume))) * _vol_sfx
        if v <= 0.001:
            return
        pan = max(-1.0, min(1.0, float(pan)))
        NF.audio.sfx(name, random.randrange(n), v * (1.0 - max(0.0, pan) * 0.85), v * (1.0 + min(0.0, pan) * 0.85))
    except Exception:
        pass


def music(name):
    global _cur
    try:
        if (name is not None and name not in TRACKS) or name == _cur:
            return
        _cur = name
        NF.audio.synth(name or '', _vol_music * _MUSIC_GAIN)
    except Exception:
        pass


def ambience(name, volume):
    try:
        v = max(0.0, min(1.0, float(volume)))
        old = _amb.get(name, 0.0)
        if v == old or (v > 0.0 and abs(v - old) < 0.004):
            return
        _amb[name] = v
        NF.audio.ambience(name, v * _vol_sfx * _AMB_GAIN)
    except Exception:
        pass


def set_volume(sfx=None, music=None):
    global _vol_sfx, _vol_music
    try:
        if sfx is not None:
            _vol_sfx = max(0.0, min(1.0, float(sfx)))
            for name, v in _amb.items():
                NF.audio.ambience(name, v * _vol_sfx * _AMB_GAIN)
        if music is not None:
            _vol_music = max(0.0, min(1.0, float(music)))
            if _cur:
                NF.audio.synth(_cur, _vol_music * _MUSIC_GAIN)
    except Exception:
        pass


def update(dt):
    pass
