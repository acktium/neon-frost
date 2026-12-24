"""NEON FROST - small persisted player settings (settings.json next to the game). Never raises.
    import settings
    settings.get('zoom')            # 1.35
    settings.set('zoom', 1.5)       # stored immediately
Keys: zoom (camera zoom factor), screen ('dyn' = dynamic split, 'split' = always split, 'never' = one shared camera)."""
import json
import os

PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'settings.json')
ZOOMS = (1.0, 1.2, 1.35, 1.5, 1.7)
SCREENS = (('dyn', 'Dynamisch'), ('split', 'Immer geteilt'), ('never', 'Nie geteilt'))
DEFAULTS = {'zoom': 1.35, 'screen': 'dyn'}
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
        if _data.get('screen') not in ('dyn', 'split', 'never'):
            _data['screen'] = 'dyn'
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


def zoom_step(cur, d):
    """next zoom step from 'cur' in direction d (+1 closer / -1 further); d = 0 cycles"""
    i = min(range(len(ZOOMS)), key=lambda k: abs(ZOOMS[k] - cur))
    if d == 0:
        return ZOOMS[(i + 1) % len(ZOOMS)]
    return ZOOMS[max(0, min(len(ZOOMS) - 1, i + d))]


def screen_name(key=None):
    key = key or get('screen')
    return dict(SCREENS).get(key, 'Dynamisch')
