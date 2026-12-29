"""NEON FROST - soundtrack switchboard.

Drop real music files into the folder `music/` (mp3, ogg or wav) and they replace the synthesised tracks:
    menu          title screen (also used for the campfire if there is no campfire file)
    campfire      rest scene between levels
    unterstadt    district 1 (floors 1-2)
    neonbasar     district 2 (floors 3-4)
    frosthafen    district 3 (floors 5-6)
    konzern       district 4 (floors 7-8)
    nordpol       district 5 (floors 9-10)
    boss          boss fights
    combat        (optional) fight music - if missing, the district track keeps playing during fights
    xmas          (optional) christmas tree / victory
    gameover      (optional)
Missing files fall back to the built-in procedural music.
"""
import os
import pygame

try:
    import audio
except Exception:  # pragma: no cover
    audio = None

DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'music')
DISTRICT_FILES = ('unterstadt', 'neonbasar', 'frosthafen', 'konzern', 'nordpol')
VOLUME = 0.55
_current = None        # ('file', path) or ('synth', name) or None
_duck = 1.0            # Kampf-Ducking: Musik tritt hinter SFX zurueck
_cache = {}


def _find(name):
    if name in _cache:
        return _cache[name]
    path = None
    for ext in ('.mp3', '.ogg', '.wav'):
        p = os.path.join(DIR, name + ext)
        if os.path.isfile(p):
            path = p
            break
    _cache[name] = path
    return path


def rescan():
    _cache.clear()


_levels = None


def _gain(path):
    """per-file loudness correction written by tools_music_levels.py (music/levels.json)"""
    global _levels
    if _levels is None:
        try:
            import json
            with open(os.path.join(DIR, 'levels.json'), encoding='utf-8') as f:
                _levels = json.load(f)
        except Exception:
            _levels = {}
    try:
        return float(_levels[os.path.splitext(os.path.basename(path))[0]]['gain'])
    except Exception:
        return 0.85


_resume = {}      # path -> seconds to resume at (so a district track continues after a short interruption)
_started = {}


def _remember():
    """store the playback position of the file that is playing right now"""
    try:
        if _current and _current[0] == 'file':
            path = _current[1]
            pos = pygame.mixer.music.get_pos()
            if pos >= 0:
                t = _started.get(path, 0.0) + pos / 1000.0
                _gain(path)
                length = float((_levels or {}).get(os.path.splitext(os.path.basename(path))[0], {}).get('seconds', 0) or 0)
                _resume[path] = (t % length) if length > 5 else 0.0
    except Exception:
        pass


def _vol_factor():
    """Gesamt x Musik aus den Einstellungen (100 %/100 % = bisheriger Pegel)."""
    try:
        import settings
        return settings.audio_levels()['music_file_eff']
    except Exception:
        return 1.0


def apply_volume():
    """Lautstaerke-Aenderung sofort auf die laufende Musikdatei anwenden
    (Synth-Tracks laufen ueber audio.set_volume)."""
    try:
        if _current and _current[0] == 'file':
            pygame.mixer.music.set_volume(VOLUME * _gain(_current[1]) * _vol_factor() * _duck)
    except Exception:
        pass


def duck(factor):
    """Kampf-Ducking glatt nachziehen (0.72 im Kampf, 1.0 sonst)."""
    global _duck
    target = max(0.4, min(1.0, float(factor)))
    if abs(target - _duck) < 0.005:
        return
    _duck += (target - _duck) * 0.12
    apply_volume()


def _synth(name):
    if audio is not None:
        try:
            audio.music(name)
        except Exception:
            pass


def _play(kind, value):
    global _current
    if _current == (kind, value):
        return
    try:
        if kind == 'file':
            _synth(None)
            _remember()
            pygame.mixer.music.stop()      # never start a track while another one is still fading out: SDL_mixer blocks until the fade ends (0.5-0.9 s freeze)
            pygame.mixer.music.load(value)
            pygame.mixer.music.set_volume(VOLUME * _gain(value) * _vol_factor() * _duck)
            start = _resume.get(value, 0.0)
            try:
                pygame.mixer.music.play(-1, start=start, fade_ms=1500)
            except Exception:
                pygame.mixer.music.play(-1, fade_ms=1500)
                start = 0.0
            _started[value] = start
        else:
            if _current and _current[0] == 'file':
                _remember()
                pygame.mixer.music.fadeout(900)
            _synth(value)
        _current = (kind, value)
    except Exception as e:
        print('music:', e)
        if kind == 'file':
            _cache[os.path.splitext(os.path.basename(value))[0]] = None
        _current = None


def play(key, district=0):
    """key: menu / campfire / explore / combat / boss / xmas / gameover / None"""
    global _current
    if key is None:
        try:
            _remember()
            pygame.mixer.music.fadeout(900)
        except Exception:
            pass
        _synth(None)
        _current = None
        return
    dfile = _find(DISTRICT_FILES[max(0, min(len(DISTRICT_FILES) - 1, district))])
    if key == 'explore':
        cands, fallback = [], 'explore'
        if dfile:
            return _play('file', dfile)
    elif key == 'combat':
        f = _find('combat')
        if f:
            return _play('file', f)
        if dfile:
            return _play('file', dfile)      # one track per level, like the big ones do it
        cands, fallback = [], 'combat'
    elif key == 'campfire':
        cands, fallback = ['campfire', 'menu'], 'campfire'
    else:
        cands, fallback = [key], key
    for c in cands:
        f = _find(c)
        if f:
            return _play('file', f)
    _play('synth', fallback)
