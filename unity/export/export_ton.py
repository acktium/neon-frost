# ALTBESTAND, nicht mehr ausführen: Die Quelle ist unity/Content (siehe README.md in diesem Ordner).
"""Exportiert alle Effektklänge, Schleifen und die Musikliste der Python-Vorlage nach unity/Content.

Aufruf:  python -I export_ton.py <VORLAGE> <ZIELORDNER> [--volle-rate]
  <VORLAGE>     entpackter Ordner der Python-Fassung (wird nur gelesen)
  <ZIELORDNER>  der Content-Ordner; geschrieben werden sounds/*.wav, sounds/sounds.json, music/music.json
  --volle-rate  schreibt auch die Schleifen mit 44,1 kHz (rund 50 MB, reißt die Größengrenze von 40 MB)

Es erklingt nichts: SDL läuft mit dem Dummy-Treiber, die Wellenformen kommen direkt als numpy-Felder.
Jede geschriebene WAV wird wieder eingelesen und geprüft; der erste Fehler bricht mit Rückgabewert 1 ab.
Beide Klangbauer der Vorlage nutzen je einen gemeinsamen Zufallsstrom: immer den ganzen Satz rendern.
"""
import ast
import json
import os
import statistics
import sys
import wave

os.environ['SDL_AUDIODRIVER'] = 'dummy'
os.environ['SDL_VIDEODRIVER'] = 'dummy'
sys.dont_write_bytecode = True      # die Vorlage bleibt unberührt, auch ohne __pycache__
sys.stdout.reconfigure(encoding='utf-8')

import numpy as np  # noqa: E402

LIMIT_BYTES = 40_000_000
SYNTH_MUSIC = ('xmas', 'gameover')  # Stücke ohne mp3; die übrigen Synth-Stücke sind durch Dateien ersetzt
LOOP_RATES = ((22050, -40.0), (32000, -18.0))   # kleinste Rate, deren weggelassener Anteil (dB) klein genug ist
CATEGORIES = {
    'weapon': 'shoot_pistol shoot_smg shoot_shotgun shoot_rifle shoot_rocket shoot_minigun shoot_tranq shoot_snow flame '
              'enemy_shot turret_shot melee_swing katana reload reload_done empty_click emp freeze ability_dash '
              'ability_cloak ability_charge ability_heal ability_grenade ability_gift',
    'hit': 'melee_hit hit_flesh hit_armor hit_robot kill_confirm hurt',
    'ui': 'ui_move ui_select ui_back mission_done level_done buy deny pickup credits heal powerup jingle hope hack_tick '
          'hack_done downed revive',
    'world': 'explosion explosion_big glass wall_break door_open door_locked door_bash alarm alert step_snow thunder bell '
             'robot_death boss_stomp siren_far dog_far foghorn metal_clank pa_chime toy_jingle drone_pass gull wind_gust '
             'church_bell',
    'voice': 'speech_blip boss_roar death npc_death crowd_cheer',
}
# Pflichtklänge: bereich_ton.md (MUSS). Andere Aufrufe mit min_gain gelten nur für den einen Ruf, nicht für den Klang.
MANDATORY = ('boss_roar', 'alarm', 'siren_far', 'thunder')
# Üblicher Pegel, wo der Mittelwert der Aufrufstellen in die Irre führt (Nebenwirkung oder Dauerfeuer überwiegt)
MAIN_VOLUME = {'explosion': 1.0, 'emp': 1.0, 'hit_flesh': 0.5, 'hit_armor': 0.5, 'hit_robot': 0.5, 'siren_far': 0.85,
               'boss_roar': 1.0, 'alarm': 0.9}
WEATHER_FULL = {'amb_wind': 0.8, 'amb_rain': 0.7, 'amb_storm': 0.6}     # game.py: draußen, Wetterwert 1
DISTRICT_FLOORS = 2


def fail(text):
    print('FEHLER:', text)
    sys.exit(1)


# ------------------------------------------------------------------ Aufrufe der Vorlage auswerten
def numbers(node):
    """Alle Zahlen, die ein Ausdruck aus Konstanten und wenn/sonst annehmen kann; None = berechnet."""
    if isinstance(node, ast.Constant) and isinstance(node.value, (int, float)):
        return [float(node.value)]
    if isinstance(node, ast.IfExp):
        a, b = numbers(node.body), numbers(node.orelse)
        return None if a is None or b is None else a + b
    return None


class CallScan(ast.NodeVisitor):
    """Sammelt je Klang die Pegel und Mindestpegel aller festen Abspielaufrufe."""

    def __init__(self, names):
        self.names, self.volumes, self.floors, self.used, self.open = names, {}, {}, set(), []

    def visit_Call(self, node):
        self.generic_visit(node)
        f, a = node.func, node.args
        kind = f.attr if isinstance(f, ast.Attribute) else getattr(f, 'id', '')
        owner = getattr(getattr(f, 'value', None), 'id', '')
        if kind == 'append' and a and isinstance(a[0], ast.List) and len(a[0].elts) == 4:   # Warteschlange der Soundscape
            self.note(a[0].elts[1], a[0].elts[2], [0.0], node.lineno)
            return
        if kind == 'sfx':
            name_at, vol_at, floor_at = 0, 3, 4
        elif kind == '_sfx_min':
            name_at, vol_at, floor_at = 1, 4, 5
        elif kind == '_sfx' or (kind == 'play' and owner == 'audio'):
            name_at, vol_at, floor_at = 0, 1, 99
        else:
            return
        if len(a) <= name_at:
            return
        kw = {k.arg: k.value for k in node.keywords}
        vol = a[vol_at] if len(a) > vol_at else kw.get('vol', ast.Constant(1.0))
        low = a[floor_at] if len(a) > floor_at else kw.get('min_gain', ast.Constant(0.0))
        self.note(a[name_at], vol, numbers(low) or [0.0], node.lineno)

    def note(self, name_node, vol_node, floors, line):
        if isinstance(name_node, ast.IfExp) and isinstance(vol_node, ast.IfExp) \
                and ast.dump(name_node.test) == ast.dump(vol_node.test):
            self.note(name_node.body, vol_node.body, floors, line)
            self.note(name_node.orelse, vol_node.orelse, floors, line)
            return
        found = {n.value for n in ast.walk(name_node) if isinstance(n, ast.Constant) and n.value in self.names}
        vols = numbers(vol_node)
        for name in found:
            self.used.add(name)
            if vols is None:
                self.open.append((name, line))
            else:
                self.volumes.setdefault(name, []).extend(vols)
            if max(floors) > 0.0:
                self.floors.setdefault(name, []).append(max(floors))


def scan_calls(template, names):
    scan, trees = CallScan(names), {}
    for fn in sorted(os.listdir(template)):
        if fn.endswith('.py') and fn != 'audio.py':
            with open(os.path.join(template, fn), encoding='utf-8-sig') as f:
                trees[fn] = ast.parse(f.read())
            scan.visit(trees[fn])
    return scan, trees


def literal(tree, name):
    """Liest eine Konstante (auch aus einer Klasse), ohne game.py mit Fenster und Grafik zu laden."""
    found = [n.value for n in ast.walk(tree) if isinstance(n, ast.Assign) and name in [getattr(t, 'id', 0) for t in n.targets]]
    return ast.literal_eval(found[-1]) if found else fail('Konstante %s fehlt in der Vorlage' % name)


def add_weapon_volumes(scan, shot_sfx, weapons):
    """Schusspegel folgen in game.fire_weapon dem Lärm der Waffe; hier dieselben Stufen."""
    for key, name in shot_sfx.items():
        noise = weapons[key]['noise']
        vol = 0.38 if noise <= 60 else 0.52 if noise <= 200 else 0.85 if noise >= 500 else 0.7
        scan.volumes.setdefault(name, []).append(vol)
        scan.used.add(name)
    for key in ('pistol', 'smg'):
        noise = weapons[key]['noise']
        vol = 0.32 if noise <= 60 else 0.42 if noise <= 200 else 0.68 if noise >= 500 else 0.5
        scan.volumes.setdefault('enemy_shot', []).append(vol)
        scan.used.add('enemy_shot')


# ------------------------------------------------------------------ Wellenformen
def variant_rates(waves):
    """Erkennt, ob die Varianten nur Tonhöhenkopien einer Welle sind (0,94/1/1,07 oder 0,96/1,05)."""
    rates = {2: (0.96, 1.05), 3: (0.94, 1.0, 1.07)}.get(len(waves))
    if rates is None:
        return [1.0]
    base = waves[0]
    for other, rate in zip(waves[1:], rates[1:]):
        step = rate / rates[0]
        copy = np.interp(np.arange(len(other)) * step, np.arange(len(base)), base)
        if abs(len(base) / step - len(other)) > 3 or np.corrcoef(copy, other)[0, 1] < 0.8:
            return []
    return list(rates)


def loop_rate(x, sr):
    """Kleinste Abtastrate, bei der nur ein unbedeutender Höhenanteil wegfällt."""
    power = np.sum(np.abs(np.fft.rfft(x, axis=0)) ** 2, axis=1)
    freq = np.fft.rfftfreq(len(x), 1.0 / sr)
    for rate, limit in LOOP_RATES:
        lost = 10.0 * np.log10(power[freq >= rate / 2].sum() / power.sum() + 1e-20)
        if lost < limit and len(x) * rate % sr == 0:
            return rate, lost
    return sr, -200.0


def resample_loop(x, sr, rate):
    """Zirkuläre Umrechnung über die FFT: Länge geht glatt auf, die Schleifennaht bleibt nahtlos."""
    n, m = len(x), len(x) * rate // sr
    spec = np.fft.rfft(x, axis=0)[:m // 2 + 1]
    spec[-1] = 0.0
    return np.fft.irfft(spec, m, axis=0) * (m / n)


def write_wav(path, data, rate):
    with wave.open(path, 'wb') as w:
        w.setnchannels(1 if data.ndim == 1 else data.shape[1])
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(data.astype('<i2').tobytes())


def read_wav(path):
    with wave.open(path, 'rb') as w:
        if w.getsampwidth() != 2:
            fail('%s: nicht 16 Bit' % os.path.basename(path))
        return np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()) / 32768.0, w.getframerate()


# ------------------------------------------------------------------ Prüfung
def longest_flat_top(x):
    """Längste Folge gleicher Werte am Spitzenpegel (Zeichen für abgeschnittene Wellen)."""
    best = 0
    for ch in x.T:
        top = np.abs(ch) >= np.abs(ch).max() - 1e-9
        edges = np.flatnonzero(np.diff(np.concatenate(([0], top.view(np.int8), [0]))))
        best = max(best, int((edges[1::2] - edges[::2]).max()))
    return best


def check_wave(name, x, rate, group):
    """Wirft ValueError, wenn eine Welle still, übersteuert, unplausibel lang oder nicht nahtlos ist."""
    peak, rms, seconds = float(np.abs(x).max()), float(np.sqrt(np.mean(x * x))), len(x) / rate
    lo, hi = {'sfx': (0.015, 4.3), 'env': (0.2, 9.0), 'ambience': (9.9, 20.1), 'music': (10.0, 60.0)}[group]
    if not lo <= seconds <= hi:
        raise ValueError('%s: Länge %.3f s außerhalb %.3f bis %.1f' % (name, seconds, lo, hi))
    if peak < 0.1 or rms < 0.005:
        raise ValueError('%s: (fast) still, Spitze %.4f, Effektivwert %.4f' % (name, peak, rms))
    if peak > 0.93 or np.mean(np.abs(x) > 0.9) > 0.001 or longest_flat_top(x) > 8:
        raise ValueError('%s: übersteuert, Spitze %.3f, Plateau %d' % (name, peak, longest_flat_top(x)))
    if group in ('sfx', 'env'):
        if max(np.abs(x[0]).max(), np.abs(x[-1]).max()) > 0.02:
            raise ValueError('%s: Randklick' % name)
        return peak, rms, seconds
    step = float(np.percentile(np.abs(np.diff(x, axis=0)), 99.9))
    seam = float(np.abs(x[0] - x[-1]).max())
    bend = np.abs(np.diff(np.concatenate((x[-3:], x[:3])), n=2, axis=0)).max()
    bend_ok = float(np.percentile(np.abs(np.diff(x, n=2, axis=0)), 99.9))
    if seam > max(1.5 * step, 0.01) or bend > max(1.5 * bend_ok, 0.01):
        raise ValueError('%s: Naht hörbar, Sprung %.4f (üblich %.4f), Knick %.4f (üblich %.4f)' % (name, seam, step, bend, bend_ok))
    if group == 'ambience':
        parts = [float(np.sqrt(np.mean(p * p))) for p in np.array_split(x, 8)]
        if min(parts) < 0.25 * rms:
            raise ValueError('%s: Loch in der Schleife' % name)
    return peak, rms, seconds


# ------------------------------------------------------------------ Verzeichnisse
def sound_entry(name, waves, audio, scan, gaps, category):
    radius, wall, priority = audio.acoustic_profile(name)
    vols = scan.volumes.get(name) or [1.0]
    volume = MAIN_VOLUME.get(name, round(statistics.median(vols), 3))
    if volume not in vols and name in MAIN_VOLUME:
        fail('%s: Pegel %.2f kommt in der Vorlage nicht vor' % (name, volume))
    files = [name + '.wav'] if len(waves) == 1 else ['%s_%d.wav' % (name, i) for i in range(len(waves))]
    entry = {
        'category': category, 'files': files, 'loop': False,
        'volume': volume, 'volumeMin': min(vols), 'volumeMax': max(vols),
        'pitchJitter': 0.0, 'variantRates': variant_rates(waves),
        'minGapSeconds': gaps.get(name, 0.03),
        'priority': priority, 'mandatory': name in MANDATORY,
        'radiusPx': radius, 'wallKeep': wall,
    }
    if name in MANDATORY:
        if name not in scan.floors:
            fail('%s: Pflichtklang ohne Mindestpegel in der Vorlage' % name)
        entry['minGain'] = max(scan.floors[name])
    return entry


def loop_entry(name, audio, scape):
    entry = {'category': 'loop', 'files': [name + '.wav'], 'loop': True}
    if name in SYNTH_MUSIC:
        entry.update(group='music', volume=round(0.6 * audio._MUSIC_GAIN * audio._SYNTH_TRIM[name], 3))
    elif name in WEATHER_FULL:
        entry.update(group='weather', volume=WEATHER_FULL[name])
    elif name in scape.EMITTERS:
        kinds, vol = scape.EMITTERS[name]
        entry.update(group='emitter', volume=vol, radiusPx=scape.HEAR, propKinds=list(kinds))
    elif name in scape.BEDS:
        entry.update(group='bed', volume=scape.BED_VOL[scape.BEDS.index(name)], district=scape.BEDS.index(name))
    else:
        entry.update(group='indoor', volume=scape.INDOOR_VOL)
    if name not in SYNTH_MUSIC:
        entry['glidePerSecond'] = round(audio._AMB_RATE.get(name, 1.0 / audio._AMB_FADE), 3)
    return entry


def build_music(template, music):
    """Baut die Musikliste und misst Länge und Lautheit der mp3 (Dekodieren über den stummen Dummy-Mixer)."""
    import pygame
    folder = os.path.join(template, 'music')
    with open(os.path.join(folder, 'levels.json'), encoding='utf-8') as f:
        levels = json.load(f)
    pygame.mixer.init(44100, -16, 2)
    if pygame.mixer.get_driver() != 'dummy':
        fail('Tonausgabe ist nicht stumm')
    tracks = {}
    for name in ('menu',) + music.DISTRICT_FILES + ('boss',):
        path = os.path.join(folder, name + '.mp3')
        if not os.path.isfile(path) or name not in levels:
            fail('Musikstück %s fehlt' % name)
        x = pygame.sndarray.array(pygame.mixer.Sound(path)).astype(np.float32) / 32768.0
        seconds, rms = len(x) / 44100.0, float(np.sqrt(np.mean(x * x)))
        if abs(seconds - levels[name]['seconds']) > 0.5 or abs(rms / levels[name]['rms'] - 1.0) > 0.05:
            fail('%s: levels.json passt nicht zur Datei (%.1f s, %.3f)' % (name, seconds, rms))
        gain = levels[name]['gain']
        tracks[name] = {'file': name + '.mp3', 'lengthSeconds': round(seconds, 2), 'gain': gain}
    pygame.mixer.quit()
    states = {}
    for state, track in (('menu', 'menu'), ('campfire', 'menu'), ('explore', None), ('combat', None), ('boss', 'boss'),
                         ('xmas', 'xmas'), ('gameover', 'gameover')):
        states[state] = {
            'source': 'district' if track is None else 'sound' if track in SYNTH_MUSIC else 'track',
            'fadeOutSeconds': music._FADE_OUT.get(state, 0.6),
            'fadeInSeconds': music._FADE_IN_MS.get(state, 1300) / 1000.0,
        }
        if track is not None:
            states[state]['id'] = track
    return {
        'baseVolume': music.VOLUME, 'maxVolume': 0.92, 'cancelFadeSeconds': 0.5, 'resumePosition': True,
        'tracks': tracks,
        'districts': [{'floors': [i * DISTRICT_FLOORS + 1, i * DISTRICT_FLOORS + 2], 'track': t}
                      for i, t in enumerate(music.DISTRICT_FILES)],
        'states': states,
        # game.py update() und music.duck(): im Kampf max(floor, base - perAttacker*n - perWindup*m)
        'duck': {'boss': 0.84, 'combatBase': 0.90, 'combatPerAttacker': 0.045, 'maxAttackers': 4,
                 'combatPerWindup': 0.03, 'maxWindups': 3, 'combatFloor': 0.66,
                 'attackSeconds': 0.09, 'releaseSeconds': 0.85},
        'treeRadiusPx': 230, 'treeReleasePx': 320,
    }


def write_json(path, data):
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write('\n')


# ------------------------------------------------------------------ Ablauf
def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    full_rate = '--volle-rate' in sys.argv
    if len(args) != 2 or not os.path.isfile(os.path.join(args[0], 'audio.py')):
        fail('Aufruf: python -I export_ton.py <VORLAGE> <ZIELORDNER> [--volle-rate]')
    template, target = args
    sys.path.insert(0, template)
    import audio
    import data
    import music
    import soundscape
    out = os.path.join(target, 'sounds')
    os.makedirs(out, exist_ok=True)
    os.makedirs(os.path.join(target, 'music'), exist_ok=True)

    core, env = audio._build_sfx(), audio._build_env_sfx()
    names = set(core) | set(env)
    if set(core) != set(audio.SFX_NAMES) or set(env) != set(audio.ENV_SFX_NAMES):
        fail('Klangliste und gerenderte Klänge stimmen nicht überein')
    category = {n: c for c, text in CATEGORIES.items() for n in text.split()}
    if set(category) != names:
        fail('Kategorie fehlt oder ist zu viel: %s' % sorted(set(category) ^ names))
    scan, trees = scan_calls(template, names)
    add_weapon_volumes(scan, literal(trees['game.py'], 'SHOT_SFX'), data.WEAPONS)
    tables = soundscape.ONESHOTS + soundscape.HOPE_SHOTS + tuple(soundscape.SEASON_SHOTS.values())
    for name, _weight, vol in (s for t in tables for s in t):
        scan.volumes.setdefault(name, []).append(vol)
        scan.used.add(name)
    gaps = literal(trees['game.py'], '_SFX_GAP')

    entries, written, size = {}, set(), 0
    todo = [(n, core[n], 'sfx') for n in audio.SFX_NAMES] + [(n, env[n], 'env') for n in audio.ENV_SFX_NAMES]
    todo += [(n, None, 'ambience') for n in audio.AMBIENCES] + [(n, None, 'music') for n in SYNTH_MUSIC]
    for name, waves, group in todo:
        rate, note = audio.SR, ''
        if waves is None:
            x = audio._render_track(name)
            entries[name] = loop_entry(name, audio, soundscape)
            if not full_rate:
                rate, lost = loop_rate(x, audio.SR)
                if rate != audio.SR:
                    x, note = resample_loop(x, audio.SR, rate), ', weggelassen %.0f dB' % lost
            waves = [x]
        else:
            entries[name] = sound_entry(name, waves, audio, scan, gaps, category[name])
        stats = []
        for fn, x in zip(entries[name]['files'], waves):
            path = os.path.join(out, fn)
            write_wav(path, audio._to_i16(x), rate)
            back, back_rate = read_wav(path)
            try:
                stats.append(check_wave(fn, back, back_rate, group))
            except ValueError as e:
                fail(str(e))
            if fn in written:
                fail('%s doppelt' % fn)
            written.add(fn)
            size += os.path.getsize(path)
        entries[name]['lengthSeconds'] = round(max(s[2] for s in stats), 3)
        print('%-16s %d  %6.2f s  Spitze %.2f  RMS %.3f  %d Hz%s' % (
            name, len(stats), max(s[2] for s in stats), max(s[0] for s in stats), max(s[1] for s in stats), rate, note))

    stale = {f for f in os.listdir(out) if f.lower().endswith('.wav')} ^ written
    if stale:
        fail('WAV ohne Eintrag (von Hand entfernen): %s' % sorted(stale))
    if size > LIMIT_BYTES and not full_rate:
        fail('Gesamtgröße %.1f MB über der Grenze' % (size / 1e6))
    write_json(os.path.join(out, 'sounds.json'), {'sounds': entries})
    write_json(os.path.join(target, 'music', 'music.json'), build_music(template, music))
    print('Nie abgespielt in der Vorlage:', sorted(names - scan.used))
    print('Berechnete Pegel (nicht ausgewertet):', sorted(set(scan.open)))
    print('Mindestpegel je Aufruf:', {k: sorted(set(v)) for k, v in sorted(scan.floors.items())})
    print('TON OK: %d Klänge, %d Dateien, %.2f MB' % (len(entries), len(written), size / 1e6))


if __name__ == '__main__':
    main()
