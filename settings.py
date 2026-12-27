"""NEON FROST - small persisted player settings (settings.json next to the game). Never raises.
    import settings
    settings.get('zoom')            # 1.35
    settings.set('zoom', 1.5)       # stored immediately
Keys: zoom (camera zoom factor), screen ('dyn' = dynamic split, 'split' = always split, 'never' = one shared camera),
      seat ('big' = Lemar sits left / 'small' = Lian sits left: HUD panel side + half in split-screen),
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
GRAPHICS_PRESETS = (('low','Niedrig'),('medium','Mittel'),('high','Hoch'),('ultra','Ultra'),('custom','Eigene'))
SEASONS = (('dynamic','Dynamisch: Jahre vergehen'),('winter','Winter'),('spring','Frühling'),('summer','Sommer'),('autumn','Herbst'))
GFX_LEVELS = ('Aus','Niedrig','Mittel','Hoch')
GFX_SCALES = (0.5,0.75,1.0)
_PRESET_VALUES = {
 'low': dict(gfx_light=1,gfx_shadow=0,gfx_particles=1,gfx_neon=1,gfx_view=1,gfx_post=0,gfx_scale=0.5,gfx_atmosphere=1,gfx_depth=1,gfx_prebaked=1),
 'medium': dict(gfx_light=2,gfx_shadow=1,gfx_particles=2,gfx_neon=2,gfx_view=2,gfx_post=1,gfx_scale=0.75,gfx_atmosphere=2,gfx_depth=2,gfx_prebaked=2),
 'high': dict(gfx_light=3,gfx_shadow=2,gfx_particles=3,gfx_neon=3,gfx_view=3,gfx_post=2,gfx_scale=1.0,gfx_atmosphere=3,gfx_depth=3,gfx_prebaked=3),
 'ultra': dict(gfx_light=3,gfx_shadow=3,gfx_particles=3,gfx_neon=3,gfx_view=3,gfx_post=3,gfx_scale=1.0,gfx_atmosphere=3,gfx_depth=3,gfx_prebaked=3)}
_DEFAULT_GFX = 'high'
DEFAULTS = {'zoom': 1.35, 'screen': 'dyn', 'seat': 'big', 'blend': 'normal', 'splitzoom': 1, 'cross': 'normal', 'splitdir': 'lr',
 'graphics':_DEFAULT_GFX,'season':'dynamic', **_PRESET_VALUES[_DEFAULT_GFX]}
_VALID = {'screen': ('dyn', 'split', 'never'), 'seat': SEATS, 'blend': ('fast', 'normal', 'soft'), 'splitzoom': (0, 1, 2),
          'cross': ('normal', 'big'), 'splitdir': ('lr', 'auto'),
          'graphics': tuple(k for k,_ in GRAPHICS_PRESETS), 'season': tuple(k for k,_ in SEASONS),
          'gfx_light':(0,1,2,3),'gfx_shadow':(0,1,2,3),'gfx_particles':(0,1,2,3),'gfx_neon':(0,1,2,3),
          'gfx_view':(0,1,2,3),'gfx_post':(0,1,2,3),'gfx_scale':GFX_SCALES,'gfx_atmosphere':(0,1,2,3),
          'gfx_depth':(0,1,2,3),'gfx_prebaked':(0,1,2,3)}
_data = None
_graphics_cache = None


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
    global _graphics_cache
    _graphics_cache = None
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


def apply_graphics_preset(name):
    if name in _PRESET_VALUES:
        for k,v in _PRESET_VALUES[name].items(): set(k,v,save=False)
    set('graphics', name if name in dict(GRAPHICS_PRESETS) else 'custom')

def set_graphics_option(key, value):
    set(key,value,save=False); set('graphics','custom')

def graphics():
    global _graphics_cache
    if _graphics_cache is not None:
        return _graphics_cache
    d=_load(); lv=lambda k: max(0,min(3,int(d.get(k,2))))
    _graphics_cache = dict(preset=d.get('graphics','high'), light=lv('gfx_light'), shadow=lv('gfx_shadow'),
      particles=lv('gfx_particles'), neon=lv('gfx_neon'), view=lv('gfx_view'), post=lv('gfx_post'),
      atmosphere=lv('gfx_atmosphere'), depth=lv('gfx_depth'), prebaked=lv('gfx_prebaked'), scale=float(d.get('gfx_scale',1.0)),
      light_mult=(0.35,0.65,1.0,1.25)[lv('gfx_light')], shadow_mult=(0,0.45,0.8,1.0)[lv('gfx_shadow')],
      particle_mult=(0,0.35,0.7,1.15)[lv('gfx_particles')], neon_mult=(0.25,0.6,1.0,1.35)[lv('gfx_neon')],
      view_mult=(0.72,0.86,1.0,1.12)[lv('gfx_view')], post_mult=(0,0.45,0.8,1.15)[lv('gfx_post')],
      atmosphere_mult=(0,0.45,0.8,1.15)[lv('gfx_atmosphere')],
      depth_mult=(0,0.45,0.8,1.15)[lv('gfx_depth')], prebaked_mult=(0,0.45,0.85,1.2)[lv('gfx_prebaked')])
    return _graphics_cache

def graphics_name(key=None): return dict(GRAPHICS_PRESETS).get(key or get('graphics'),'Hoch')
def season_name(key=None): return dict(SEASONS).get(key or get('season'),'Dynamisch: Jahre vergehen')
