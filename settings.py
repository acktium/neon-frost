"""NEON FROST - small persisted player settings (settings.json next to the game). Never raises.
    import settings
    settings.get('zoom')            # 1.35
    settings.set('zoom', 1.5)       # stored immediately
Keys: zoom (camera zoom factor), screen ('dyn' = dynamic split, 'split' = always split, 'never' = one shared camera),
      seat ('big' = Lemar sits left / 'small' = Lian sits left: HUD panel side + half in split-screen),
      blend ('fast' | 'normal' | 'soft': how quickly the picture splits / merges), splitzoom (0 | 1 | 2 zoom steps further
      out while split), cross ('normal' | 'big' crosshair), splitdir ('lr' | 'auto': reserved for a top/bottom split).
Other modules may store their own keys with get/set - unknown keys are kept as they are."""
import math
import os

import persist

PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'settings.json')
ZOOMS = (1.0, 1.2, 1.35, 1.5, 1.7)
SCREENS = (('dyn', 'Dynamisch'), ('split', 'Immer geteilt'), ('never', 'Nie geteilt'))
SEATS = ('big', 'small')                                   # which brother sits on the LEFT
BLENDS = (('fast', 'Schnell', 0.30), ('normal', 'Normal', 0.55), ('soft', 'Sanft', 0.90))
SPLITZOOMS = ((0, 'Gleich'), (1, 'Eine Stufe weiter'), (2, 'Zwei Stufen weiter'))
CROSSES = (('normal', 'Normal'), ('big', 'Groß'))
COMFORT_LEVELS = ('Aus', 'Sanft', 'Normal')   # Bildschirmwackeln / Blitze (Komfort, nicht Grafik-Preset)
VOL_STEPS = tuple(range(11))                  # Lautstaerke 0..10 (= 0..100 %), Default 10 = bisheriges Verhalten
AIM_LEVELS = ('Aus', 'Sanft', 'Normal', 'Stark')   # Zielhilfe (Pad/Tastatur 2), Default Normal = bisher
DEADZONE_LEVELS = ('Klein', 'Normal', 'Groß')      # Stick-Deadzone, Default Normal = 0.22 wie bisher
HOLD_LEVELS = ('Halten', 'Tippen')                # Interaktion halten oder einmal tippen, Default Halten = bisher
FPS_CAPS = (60, 90, 120, 144, 180)                # Bildraten-Deckel, Default 60 = bisheriges Verhalten
CAPTION_LEVELS = ('Aus', 'Wichtig', 'Alle')       # Geraeusch-Hinweise, Default Aus = bisheriges Bild
RUMBLE_LEVELS = ('Aus', 'Sanft', 'Normal')        # Controller-Vibration, Default Normal = bisher
ASSIST_LEVELS = ('Normal', 'Sanft', 'Stark')      # Unterstuetzung, Default Normal = bisheriges Spiel
MARKER_LEVELS = ('Aus', 'Formen', 'Formen + Text')  # Feindzeichen, Default Formen: Rolle auch ohne Farbe lesbar
TEXT_LEVELS = ('Normal', 'Groß', 'Sehr groß')      # Textgroesse, Default Normal = bisheriges Bild
HUD_LEVELS = ('Normal', 'Durchsichtig', 'Minimal')  # HUD-Deckkraft, Default Normal = bisheriges Bild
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
 'graphics':_DEFAULT_GFX,'season':'dynamic','shake_level':2,'flash_level':2,'vol_master':10,'vol_music':10,'vol_sfx':10,'aim_level':2,'deadzone_level':1,'fps_level':0,'caption_level':0,'rumble_level':2,'assist_level':0,'marker_level':1,'text_level':0,'hold_level':0,'hud_level':0,'cam_tilt':0.55, **_PRESET_VALUES[_DEFAULT_GFX]}
_VALID = {'screen': ('dyn', 'split', 'never'), 'seat': SEATS, 'blend': ('fast', 'normal', 'soft'), 'splitzoom': (0, 1, 2),
          'cross': ('normal', 'big'), 'splitdir': ('lr', 'auto'),
          'graphics': tuple(k for k,_ in GRAPHICS_PRESETS), 'season': tuple(k for k,_ in SEASONS),
          'gfx_light':(0,1,2,3),'gfx_shadow':(0,1,2,3),'gfx_particles':(0,1,2,3),'gfx_neon':(0,1,2,3),
          'gfx_view':(0,1,2,3),'gfx_post':(0,1,2,3),'gfx_scale':GFX_SCALES,'gfx_atmosphere':(0,1,2,3),
          'gfx_depth':(0,1,2,3),'gfx_prebaked':(0,1,2,3),'shake_level':(0,1,2),'flash_level':(0,1,2),
          'vol_master':VOL_STEPS,'vol_music':VOL_STEPS,'vol_sfx':VOL_STEPS,'aim_level':(0,1,2,3),'deadzone_level':(0,1,2),
          'fps_level':tuple(range(len(FPS_CAPS))),'caption_level':(0,1,2),'rumble_level':(0,1,2),'assist_level':(0,1,2),'marker_level':(0,1,2),'text_level':(0,1,2),'hold_level':(0,1),'hud_level':(0,1,2)}
_data = None
_graphics_cache = None
_comfort_cache = None
_controls_cache = None
_frame_cap_cache = None
_access_cache = None
_assist_cache = None
_MISSING = object()


def _canonical(key, value):
    """Gueltiger Wert in kanonischer Form oder None. bool ist kein Zahlenwert
    (True == 1 wuerde sonst als Grafikstufe/Splitzoom durchgehen), NaN/Inf
    und 1.0-statt-1 werden ehrlich normalisiert statt still zu wirken."""
    if key == 'cam_tilt':
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            return None
        return min(1.0, max(0.0, float(value))) if math.isfinite(value) else None
    if key == 'zoom':
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            return None
        return min(2.0, max(1.0, float(value))) if math.isfinite(value) else None
    ok = _VALID.get(key)
    if ok is None:
        return value
    if isinstance(value, bool):
        return None
    for cand in ok:
        if value == cand and isinstance(value, type(cand)):
            return cand
        if (isinstance(value, (int, float)) and isinstance(cand, (int, float))
                and math.isfinite(value) and value == cand):
            return cand
    return None


def _load():
    global _data
    if _data is None:
        _data = dict(DEFAULTS)
        d = persist.load_dict(PATH)   # korrupt -> .bad + .bak-Stand statt Defaults
        if isinstance(d, dict):
            _data.update(d)
        for k in list(DEFAULTS):
            v = _canonical(k, _data.get(k))
            _data[k] = DEFAULTS[k] if v is None else v
    return _data


def get(key, default=None):
    return _load().get(key, DEFAULTS.get(key, default))


def set(key, value, save=True):
    global _graphics_cache, _comfort_cache, _controls_cache, _frame_cap_cache, _access_cache, _assist_cache
    _graphics_cache = None
    _comfort_cache = None
    _controls_cache = None
    _frame_cap_cache = None
    _access_cache = None
    _assist_cache = None
    if key in DEFAULTS:
        value = _canonical(key, value)
        if value is None:
            return False                # ungueltig: alter Wert bleibt, nichts kaputt
    d = _load()
    if d.get(key) == value:
        return True
    old = d.get(key, _MISSING)
    d[key] = value
    if save and not persist.write_dict(PATH, d):
        # Nicht auf Platte (z. B. NaN in fremdem Schluessel): Speicherstand
        # ehrlich zurueckrollen statt Anzeige und Datei auseinanderlaufen zu lassen.
        if old is _MISSING:
            d.pop(key, None)
        else:
            d[key] = old
        return False
    return True


def cycle_ok(key, options, d=1):
    """Naechster Wert als (Wert, gespeichert). Scheitert das Schreiben,
    bleibt der alte Wert aktiv und wird auch zurueckgegeben -- nie der
    gewuenschte Wert als angeblicher Erfolg."""
    opts = list(options)
    cur = get(key)
    i = opts.index(cur) if cur in opts else 0
    v = opts[(i + (d or 1)) % len(opts)]
    ok = set(key, v)
    return get(key), bool(ok and get(key) == v)


def cycle(key, options, d=1):
    """next / previous value of 'key' out of options (wraps); stores it
    and returns the value that is really active afterwards"""
    return cycle_ok(key, options, d)[0]


def zoom_step(cur, d):
    """next zoom step from 'cur' in direction d (+1 closer / -1 further); d = 0 cycles"""
    i = min(range(len(ZOOMS)), key=lambda k: abs(ZOOMS[k] - cur))
    if d == 0:
        return ZOOMS[(i + 1) % len(ZOOMS)]
    return ZOOMS[max(0, min(len(ZOOMS) - 1, i + d))]


def zoom_step_saved(cur, d):
    """Zoom-Schritt nur uebernehmen, wenn er auch gespeichert ist.
    Rueckgabe (aktiver Zoom, gespeichert); bei Schreibfehler bleibt der
    alte Zoom im Spiel und in der Datei derselbe."""
    target = zoom_step(cur, d)
    if target == cur:
        return cur, True
    ok = set('zoom', target)
    return (target if ok else cur), bool(ok)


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


# Reihenfolge wie in den Optionen (Zeilen 7..17), damit Vorschau und
# Menue dieselbe Sprache sprechen.
GFX_LABELS = (('gfx_light', 'Licht'), ('gfx_shadow', 'Schatten'),
              ('gfx_particles', 'Partikel/Wetter'),
              ('gfx_neon', 'Neon/Reflexionen'),
              ('gfx_view', 'Sichtdistanz (nur Bild)'),
              ('gfx_post', 'Nachbearbeitung'),
              ('gfx_atmosphere', 'Atmosphäre'),
              ('gfx_scale', 'Render-Skalierung'),
              ('gfx_depth', '2.5D-Tiefe'),
              ('gfx_prebaked', 'Pre-baked Licht'))


def _gfx_current(key):
    v = _canonical(key, _load().get(key))
    return DEFAULTS[key] if v is None else v


def _gfx_value_label(key, value):
    if key == 'gfx_scale':
        return '%d%%' % int(round(float(value) * 100))
    return GFX_LEVELS[int(value)]


def graphics_preset_preview(name):
    """Exakte Vorschau fuer einen Grafik-Preset-Wechsel.

    Ein Preset ueberschreibt zehn eigene Werte auf einmal; das darf nie
    still passieren. Diese Rechnung ist die einzige Quelle fuer den
    Bestaetigungsdialog -- was hier steht, wendet apply_graphics_preset
    danach auch an. Komfort, Ton, Steuerung, Bildrate, Tasten und
    Barrierefreiheit fasst ein Preset nie an."""
    cur = get('graphics')
    if name not in _PRESET_VALUES:
        return dict(ok=False, name=name, current=cur, count=0, changes=(),
                    label_change=False,
                    lines=['Unbekanntes Grafik-Preset, nichts geändert.'])
    changes = []
    unchanged = []
    for key, label in GFX_LABELS:
        now, target = _gfx_current(key), _PRESET_VALUES[name][key]
        if now == target:
            unchanged.append(label)
        else:
            changes.append((key, label, now, target))
    label_change = cur != name
    lines = ['Preset %s → %s: %d von %d Werten ändern sich.'
             % (graphics_name(cur), graphics_name(name),
                len(changes), len(GFX_LABELS))]
    if cur == 'custom' and changes:
        lines.append('Eigene Werte werden überschrieben.')
    lines += ['%s: %s → %s' % (label, _gfx_value_label(key, now),
                               _gfx_value_label(key, target))
              for key, label, now, target in changes]
    if not changes and label_change:
        lines.append('Nur der Name wechselt von Eigene auf %s.'
                     % graphics_name(name))
    elif unchanged:
        lines.append('Unverändert: %s.' % ', '.join(unchanged))
    lines.append('Komfort, Ton, Steuerung, Bildrate und Tasten bleiben.')
    lines.append('Keine Rückgängig-Funktion; eigene Werte danach neu einstellen.')
    return dict(ok=True, name=name, current=cur, count=len(changes),
                changes=tuple(changes), label_change=label_change,
                lines=lines)


def graphics_preset_candidate(d=1):
    """Naechstes Preset in Richtung d (Enter/Klick = rechts).

    Aus einem Preset geht es zyklisch weiter. Aus 'Eigene' zaehlt das
    naechstliegende Preset als Ausgangspunkt, damit links wirklich
    runter und rechts wirklich rauf geht statt beides auf Hoch."""
    opts = [k for k, _ in GRAPHICS_PRESETS if k != 'custom']
    cur = get('graphics')
    if cur in opts:
        base = opts.index(cur)
    else:
        def distance(name):
            total = 0.0
            for key, _label in GFX_LABELS:
                now, target = _gfx_current(key), _PRESET_VALUES[name][key]
                total += (abs(float(now) - float(target)) / 0.25
                          if key == 'gfx_scale' else abs(now - target))
            return total
        base = min(range(len(opts)), key=lambda i: distance(opts[i]))
    step = 1 if not d or d > 0 else -1
    return opts[(base + step) % len(opts)]


def apply_graphics_preset(name):
    """Preset atomar uebernehmen: True nur, wenn es auch auf Platte ist.

    Scheitert das Schreiben, rollt der ganze Satz zurueck statt Anzeige
    und Datei auseinanderlaufen zu lassen."""
    global _graphics_cache
    if name not in _PRESET_VALUES:
        return set('graphics', 'custom')
    d = _load()
    keys = [k for k, _ in GFX_LABELS] + ['graphics']
    snapshot = {k: d.get(k, _MISSING) for k in keys}
    for k, v in _PRESET_VALUES[name].items():
        set(k, v, save=False)
    if get('graphics') == name:
        # Nur Werte geaendert, Name gleich: trotzdem einmal schreiben.
        ok = persist.write_dict(PATH, _load())
        _graphics_cache = None
    else:
        ok = set('graphics', name)
    if not ok:
        for k, v in snapshot.items():
            if v is _MISSING:
                d.pop(k, None)
            else:
                d[k] = v
        _graphics_cache = None
        return False
    return True

def set_graphics_option(key, value):
    """Einzelnen Grafikwert + 'Eigene'-Etikett atomar speichern.

    Frueher schrieb der zweite set() nur, wenn sich das Etikett aenderte:
    war es schon 'Eigene', blieb der neue Wert nur im Speicher; scheiterte
    das Schreiben, liefen Anzeige und Datei auseinander. Jetzt ist es ein
    Schreibvorgang mit Rollback beider Werte."""
    global _graphics_cache
    if key not in dict(GFX_LABELS):
        return False
    value = _canonical(key, value)
    if value is None:
        return False
    d = _load()
    snapshot = {k: d.get(k, _MISSING) for k in (key, 'graphics')}
    if snapshot[key] == value and snapshot['graphics'] == 'custom':
        return True
    d[key] = value
    d['graphics'] = 'custom'
    _graphics_cache = None
    if not persist.write_dict(PATH, d):
        for k, v in snapshot.items():
            if v is _MISSING:
                d.pop(k, None)
            else:
                d[k] = v
        _graphics_cache = None
        return False
    return True

def graphics():
    global _graphics_cache
    if _graphics_cache is not None:
        return _graphics_cache
    d=_load(); lv=lambda k: _canonical(k, d.get(k)) if _canonical(k, d.get(k)) is not None else DEFAULTS[k]
    _graphics_cache = dict(preset=d.get('graphics','high'), light=lv('gfx_light'), shadow=lv('gfx_shadow'),
      particles=lv('gfx_particles'), neon=lv('gfx_neon'), view=lv('gfx_view'), post=lv('gfx_post'),
      atmosphere=lv('gfx_atmosphere'), depth=lv('gfx_depth'), prebaked=lv('gfx_prebaked'), scale=float(_canonical('gfx_scale', d.get('gfx_scale')) or DEFAULTS['gfx_scale']),
      light_mult=(0.35,0.65,1.0,1.25)[lv('gfx_light')], shadow_mult=(0,0.45,0.8,1.0)[lv('gfx_shadow')],
      particle_mult=(0,0.35,0.7,1.15)[lv('gfx_particles')], neon_mult=(0.25,0.6,1.0,1.35)[lv('gfx_neon')],
      view_mult=(0.72,0.86,1.0,1.12)[lv('gfx_view')], post_mult=(0,0.45,0.8,1.15)[lv('gfx_post')],
      atmosphere_mult=(0,0.45,0.8,1.15)[lv('gfx_atmosphere')],
      depth_mult=(0,0.45,0.8,1.15)[lv('gfx_depth')], prebaked_mult=(0,0.45,0.85,1.2)[lv('gfx_prebaked')])
    return _graphics_cache

def graphics_name(key=None): return dict(GRAPHICS_PRESETS).get(key or get('graphics'),'Hoch')
def season_name(key=None): return dict(SEASONS).get(key or get('season'),'Dynamisch: Jahre vergehen')

def comfort():
    """Komfort-Skalen fuer Wackeln/Blitze. Bewusst NICHT Teil der Grafik-
    Presets: ein Preset-Wechsel darf eine Komfort-Entscheidung (z. B. Blitze
    aus) nie still zuruecksetzen. Aus heisst ehrlich 0 beim Vollbild-Blitz
    und Wackeln; lokale Lichtblitze bleiben als Spielfeedback schwach sichtbar,
    die Hurt-Vignette bleibt als Warnung reduziert statt ganz weg."""
    global _comfort_cache
    if _comfort_cache is not None:
        return _comfort_cache
    d = _load()
    lv = lambda k: _canonical(k, d.get(k)) if _canonical(k, d.get(k)) is not None else DEFAULTS[k]
    sh, fl = lv('shake_level'), lv('flash_level')
    _comfort_cache = dict(shake_level=sh, flash_level=fl,
        shake_mult=(0.0, 0.35, 1.0)[sh],
        flash_mult=(0.0, 0.3, 1.0)[fl],
        light_mult=(0.15, 0.5, 1.0)[fl],
        hurt_mult=(0.25, 0.6, 1.0)[fl])
    return _comfort_cache


def audio_levels():
    """Lautstaerke-Stufen als Faktoren. 100 % ueberall = exakt das bisherige
    Verhalten (Synth-Musik lief auf 0.6, Effekte auf 1.0, Musikdateien auf
    ihrem eigenen Pegel); Gesamt multipliziert Musik UND Effekte, 0 ist
    ehrlich stumm. Kein Grafik-Preset fasst das an."""
    d = _load()
    lv = lambda k: _canonical(k, d.get(k)) if _canonical(k, d.get(k)) is not None else DEFAULTS[k]
    master, music, sfx = lv('vol_master') / 10.0, lv('vol_music') / 10.0, lv('vol_sfx') / 10.0
    return dict(master=master, music=music, sfx=sfx,
                sfx_eff=master * sfx, music_synth_eff=0.6 * master * music,
                music_file_eff=master * music)


def apply_audio():
    """Gespeicherte Lautstaerke sofort hoerbar machen: Synth-Musik, Effekte
    und Ambience ueber audio.set_volume, Musikdateien ueber music. Nie
    werfen -- ohne Audio-Geraet bleibt die Einstellung einfach gespeichert."""
    lv = audio_levels()
    try:
        import audio
        audio.set_volume(sfx=lv['sfx_eff'], music=lv['music_synth_eff'])
    except Exception:
        pass
    try:
        import music
        music.apply_volume()
    except Exception:
        pass
    return lv


def controls():
    """Steuerungs-Skalen: Zielhilfe, Stick-Deadzone und Interaktion.
    Defaults sind exakt das bisherige Verhalten (Kegel x1, Deadzone 0.22,
    Interaktion halten); Aus heisst ehrlich keine Zielhilfe statt
    versteckter Rest, Tippen startet/bricht einen Kanal per Druck.
    Kein Grafik-Preset fasst das an."""
    global _controls_cache
    if _controls_cache is not None:
        return _controls_cache
    d = _load()
    lv = lambda k: _canonical(k, d.get(k)) if _canonical(k, d.get(k)) is not None else DEFAULTS[k]
    aim, dead, hold = lv('aim_level'), lv('deadzone_level'), lv('hold_level')
    _controls_cache = dict(aim_level=aim, deadzone_level=dead, hold_level=hold,
        aim_mult=(0.0, 0.5, 1.0, 1.6)[aim],
        deadzone=(0.12, 0.22, 0.32)[dead], hold_toggle=bool(hold))
    return _controls_cache


def frame_cap():
    """Bildraten-Deckel in FPS. 60 ist der alte Standard; hoehere Stufen
    lassen die dt-basierte Simulation in kleineren Schritten laufen,
    statt nur dieselben Bilder oefter zu zeigen. Kein Grafik-Preset
    fasst das an, ungueltige/bool-Werte fallen ehrlich auf 60 zurueck."""
    global _frame_cap_cache
    if _frame_cap_cache is not None:
        return _frame_cap_cache
    lv = _canonical('fps_level', _load().get('fps_level'))
    _frame_cap_cache = FPS_CAPS[lv if lv is not None else DEFAULTS['fps_level']]
    return _frame_cap_cache


def access():
    """Barrierefreiheit: Geraeusch-Hinweise, Vibration und Feindzeichen.
    Hinweise/Vibration bleiben wie bisher voreingestellt; Feindzeichen
    stehen auf Formen, damit feindlich/verbündet/zivil nicht nur an
    Rot/Grün hängt. Aus stellt das alte Bild wieder her, Formen + Text
    schreibt die Rolle zusätzlich darüber. Kein Grafik-Preset fasst
    das an; bool ist keine Stufe."""
    global _access_cache
    if _access_cache is not None:
        return _access_cache
    d = _load()
    lv = lambda k: _canonical(k, d.get(k)) if _canonical(k, d.get(k)) is not None else DEFAULTS[k]
    cap, rum, mark = lv('caption_level'), lv('rumble_level'), lv('marker_level')
    txt, hud = lv('text_level'), lv('hud_level')
    _access_cache = dict(caption_level=cap, rumble_level=rum, marker_level=mark,
        text_level=txt, text_mult=(1.0, 1.18, 1.36)[txt],
        hud_level=hud, hud_alpha=(1.0, 0.68, 0.42)[hud],
        rumble_mult=(0.0, 0.35, 1.0)[rum])
    return _access_cache


def assist():
    """Unterstuetzung fuer alle, die es ruhiger brauchen. Normal ist exakt
    das bisherige Spiel; Sanft/Stark senken nur erlittenen Schaden von
    Gegnern und Welt (nicht eigene Explosionen oder Friendly Fire),
    machen Aufhelfen schneller und geben beim Aufstehen mehr Leben.
    Gegner, Tempo, Kugeln, Klon-Chips und Belohnungen bleiben gleich --
    Hilfe soll denselben Lauf spielbar machen, nicht einen anderen.
    Kein Grafik-Preset fasst das an."""
    global _assist_cache
    if _assist_cache is not None:
        return _assist_cache
    lv = _canonical('assist_level', _load().get('assist_level'))
    lv = DEFAULTS['assist_level'] if lv is None else lv
    _assist_cache = dict(assist_level=lv,
        dmg_mult=(1.0, 0.8, 0.65)[lv],
        revive_hold_mult=(1.0, 0.75, 0.55)[lv],
        revive_frac=(0.4, 0.5, 0.6)[lv])
    return _assist_cache

def text_size(size):
    """Echte Schriftgroesse fuer eine Basisgroesse. Normal gibt exakt die
    Basis zurueck (bisheriges Bild); Gross/Sehr gross wachsen kleine
    HUD-/Menueschrift voll, grosse Titel nur gedaempft, damit Panels
    nicht sprengen. Kaputte/bool-Werte sind keine Stufe (siehe access)."""
    try:
        base = float(size)
    except Exception:
        return size
    if not math.isfinite(base) or base <= 0:
        return size
    mult = access()['text_mult']
    if mult == 1.0:
        return int(size) if float(size).is_integer() else size
    eff = mult if base <= 22 else 1.0 + (mult - 1.0) * 0.4
    return max(1, int(round(base * eff)))
