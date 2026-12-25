"""NEON FROST - small persisted player settings (settings.json next to the game). Never raises.
    import settings
    settings.get('zoom')            # 1.35
    settings.set('zoom', 1.5)       # stored immediately
Keys: zoom (camera zoom factor), screen ('dyn' = dynamic split, 'split' = always split, 'never' = one shared camera),
      seat ('big' = Kai sits left / 'small' = Milo sits left: HUD panel side + half in split-screen),
      blend ('fast' | 'normal' | 'soft': how quickly the picture splits / merges), splitzoom (0 | 1 | 2 zoom steps further
      out while split), cross ('normal' | 'big' crosshair), splitdir ('lr' | 'auto': reserved for a top/bottom split).
Other modules may store their own keys with get/set - unknown keys are kept as they are."""
import json
import os

PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'settings.json')
ZOOMS = (1.0, 1.2, 1.35, 1.5, 1.7)
SCREENS = (('dyn', 'Dynamisch'), ('split', 'Immer geteilt'), ('never', 'Nie geteilt'))
SEATS = ('big', 'small')                                   # which brother sits on the LEFT
BLENDS = (('fast', 'Schnell', 0.30), ('normal', 'Normal', 0.55), ('soft', 'Sanft', 0.90))
SPLITZOOMS = ((0, 'Gleich'), (1, 'Eine Stufe weiter'), (2, 'Zwei Stufen weiter'))
CROSSES = (('normal', 'Normal'), ('big', 'Groß'))
DEFAULTS = {'zoom': 1.35, 'screen': 'dyn', 'seat': 'big', 'blend': 'normal', 'splitzoom': 1, 'cross': 'normal', 'splitdir': 'lr'}
_VALID = {'screen': ('dyn', 'split', 'never'), 'seat': SEATS, 'blend': ('fast', 'normal', 'soft'), 'splitzoom': (0, 1, 2),
          'cross': ('normal', 'big'), 'splitdir': ('lr', 'auto')}
_data = None


def _load():
    global _data
    if _data is None:
        _data = dict(DEFAULTS)
        try:
            with open(PATH, 'r', encoding='utf-8') as f:
                d = json.load(f)
            if isinstance(d, dict):
                _data.update(d)
        except Exception:
            pass
        try:
            _data['zoom'] = min(2.0, max(1.0, float(_data.get('zoom', 1.35))))
        except Exception:
            _data['zoom'] = 1.35
        for k, ok in _VALID.items():
            try:
                if _data.get(k) not in ok:
                    _data[k] = DEFAULTS[k]
            except Exception:
                _data[k] = DEFAULTS[k]
    return _data


def get(key, default=None):
    return _load().get(key, DEFAULTS.get(key, default))


def set(key, value, save=True):
    d = _load()
    if d.get(key) == value:
        return
    d[key] = value
    if save:
        try:
            with open(PATH + '.tmp', 'w', encoding='utf-8') as f:
                json.dump(d, f, indent=1)
            os.replace(PATH + '.tmp', PATH)
        except Exception:
            pass


def cycle(key, options, d=1):
    """next / previous value of 'key' out of options (wraps); stores it and returns it"""
    opts = list(options)
    cur = get(key)
    i = opts.index(cur) if cur in opts else 0
    v = opts[(i + (d or 1)) % len(opts)]
    set(key, v)
    return v


def zoom_step(cur, d):
    """next zoom step from 'cur' in direction d (+1 closer / -1 further); d = 0 cycles"""
    i = min(range(len(ZOOMS)), key=lambda k: abs(ZOOMS[k] - cur))
    if d == 0:
        return ZOOMS[(i + 1) % len(ZOOMS)]
    return ZOOMS[max(0, min(len(ZOOMS) - 1, i + d))]


def zoom_out(cur, steps):
    """the zoom 'steps' steps further out than cur (never below the widest step, never closer than cur)"""
    if steps <= 0:
        return cur
    i = min(range(len(ZOOMS)), key=lambda k: abs(ZOOMS[k] - cur))
    return min(cur, ZOOMS[max(0, i - int(steps))])


def screen_name(key=None):
    key = key or get('screen')
    return dict(SCREENS).get(key, 'Dynamisch')


def blend_time():
    """seconds the picture takes to split / merge"""
    return {k: t for k, _, t in BLENDS}.get(get('blend'), 0.55)
