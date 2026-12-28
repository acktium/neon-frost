"""NEON FROST - Eingabegeräte: Tastatur+Maus und Gamepads, als PlayerInput-Schnappschüsse.

    mgr = InputManager(to_internal)
    mgr.update(events, dt)
    mgr.devices
    inp = mgr.get('kb')
    menu = mgr.menu()
    mgr.label(dev)
    mgr.rumble(dev, strength, ms)
"""
import math
import pygame

try:
    from pygame._sdl2 import controller as _ctl
except Exception:  # pragma: no cover
    _ctl = None

DEAD = 0.22

# Freie Tastenbelegung (Tastatur+Maus): gespeichert werden Tasten-NAMEN
# ('space', 'e', 'lshift'), keine Keycodes -- settings.json bleibt lesbar.
# Maus (Schuss/Nahkampf/Kamera/Rad) und feste Alternativen (Shift=Faehigkeit,
# C=Item, Esc=Pause) bleiben immer, damit man sich nie aussperren kann.
KEY_ACTIONS = (
    ('up', 'Bewegen hoch', 'w'), ('down', 'Bewegen runter', 's'),
    ('left', 'Bewegen links', 'a'), ('right', 'Bewegen rechts', 'd'),
    ('dodge', 'Ausweichrolle', 'space'), ('interact', 'Interagieren / Aufhelfen', 'e'),
    ('ability', 'Fähigkeit', 'f'), ('melee', 'Nahkampf (Taste)', 'v'),
    ('distract', 'Ablenkung werfen', 'g'), ('sneak', 'Schleichen (halten)', 'lctrl'),
    ('switch', 'Waffe wechseln', 'q'), ('item', 'Item benutzen', 'r'),
    ('item_next', 'Item wählen', 'tab'), ('hack_next', 'Hack-Modus wechseln', 'x'),
    ('map', 'Karte', 'm'), ('pause', 'Pause', 'escape'),
    ('disguise', 'Verkleidung nehmen/ablegen', 'h'),
)
_KEY_DEFAULTS = {a: d for a, _l, d in KEY_ACTIONS}
# Anderswo fest verdrahtet (Vollbild/FPS/Screenshot, Zoom, Menue): als
# Bindung waeren sie doppelt belegt.
_KEY_RESERVED = {'f3', 'f11', 'f12', 'plus', 'minus', 'equals', 'pageup', 'pagedown',
                 'return', 'kp_enter', 'backspace'}
_KEY_LABELS = {'space': 'Leertaste', 'escape': 'Esc', 'tab': 'Tab', 'lshift': 'Shift links',
               'rshift': 'Shift rechts', 'lctrl': 'Strg links', 'rctrl': 'Strg rechts',
               'lalt': 'Alt links', 'ralt': 'Alt rechts', 'up': 'Pfeil hoch', 'down': 'Pfeil runter',
               'left': 'Pfeil links', 'right': 'Pfeil rechts', 'return': 'Enter',
               'backspace': 'Rücktaste', 'comma': ',', 'period': '.', 'slash': '/',
               'semicolon': ';', 'quote': "'", 'leftbracket': '[', 'rightbracket': ']',
               'backslash': '\\', 'minus': '−', 'equals': '=', 'plus': '+'}

# pygame.key.name() spricht anders als die Konstanten ('left shift', ',').
_KEY_ALIASES = {'left_shift': 'lshift', 'right_shift': 'rshift',
                'left_ctrl': 'lctrl', 'right_ctrl': 'rctrl',
                'left_alt': 'lalt', 'right_alt': 'ralt', 'left_meta': 'lmeta',
                'right_meta': 'rmeta', ',': 'comma', '.': 'period', '/': 'slash',
                ';': 'semicolon', "'": 'quote', '[': 'leftbracket',
                ']': 'rightbracket', '\\': 'backslash', '-': 'minus',
                '=': 'equals', 'enter': 'return', 'caps_lock': 'capslock',
                'num_lock': 'numlock', 'scroll_lock': 'scrolllock',
                'page_up': 'pageup', 'page_down': 'pagedown',
                'print_screen': 'printscreen'}

def key_code(name):
    """Tasten-Name -> pygame-Keycode oder None (unbekannt/kaputt)."""
    if not isinstance(name, str) or not name:
        return None
    for cand in (name, name.upper(), name.capitalize()):
        code = getattr(pygame, 'K_' + cand, None)
        if code is not None:
            return code
    return None

def key_name(code):
    """pygame-Keycode -> gespeicherter Name oder None."""
    try:
        n = pygame.key.name(int(code))
    except Exception:
        return None
    n = (n or '').strip().lower().replace(' ', '_')
    n = _KEY_ALIASES.get(n, n)
    return n if n and key_code(n) is not None else None

def key_label(name):
    if name in _KEY_LABELS:
        return _KEY_LABELS[name]
    return str(name).upper() if len(str(name)) == 1 else str(name).replace('_', ' ').title()

def keybinds():
    """Aktive Belegung Aktion->Name, ehrlich repariert: kaputte Werte fallen
    auf den Standard, bei doppelter Taste gewinnt die erste Aktion in
    KEY_ACTIONS-Reihenfolge und die spaetere bekommt ihren Standard zurueck
    (oder die erste freie Standard-Taste) -- nie zwei Aktionen auf einer
    Taste, nie eine Aktion ohne Taste."""
    raw = {}
    try:
        import settings
        v = settings.get('keybinds')
        if isinstance(v, dict):
            raw = v
    except Exception:
        pass
    out, used = {}, set()
    for action, _label, default in KEY_ACTIONS:
        name = raw.get(action)
        if not isinstance(name, str) or key_code(name) is None or name in _KEY_RESERVED:
            name = default
        if name in used:
            name = default if default not in used else None
        if name is None:
            name = next((d for d in _KEY_DEFAULTS.values() if d not in used), default)
        out[action] = name
        used.add(name)
    return out

def bind_key(action, name):
    """Eine Aktion neu belegen; Konflikt = Tausch mit der anderen Aktion
    (sichtbar statt still doppelt). Rueckgabe (ok, Meldung)."""
    if action not in _KEY_DEFAULTS:
        return False, 'Unbekannte Aktion.'
    if not isinstance(name, str) or key_code(name) is None:
        return False, 'Diese Taste geht nicht.'
    if name in _KEY_RESERVED:
        return False, '%s ist fest belegt (Menü/Zoom/Vollbild).' % key_label(name)
    cur = keybinds()
    if cur[action] == name:
        return True, 'Bleibt %s.' % key_label(name)
    other = next((a for a, n in cur.items() if n == name and a != action), None)
    if other is not None:
        cur[other] = cur[action]
    cur[action] = name
    try:
        import settings
        if not settings.set('keybinds', cur):
            return False, 'Nicht gespeichert, Belegung bleibt.'
    except Exception:
        return False, 'Nicht gespeichert, Belegung bleibt.'
    if other is not None:
        lab = dict((a, l) for a, l, _d in KEY_ACTIONS)[other]
        return True, 'Getauscht mit %s.' % lab
    return True, '%s belegt.' % key_label(name)

def keybind_reset_preview():
    """Exakte Vorschau fuer 'Tastenbelegung zuruecksetzen'.

    Einzige Quelle fuer Dialog und Test: nur Aktionen, deren aktive
    (reparierte) Taste wirklich vom Standard abweicht, werden genannt.
    So loescht ein versehentlicher Druck nie still eine eigene Belegung,
    und bei bereits Standard gibt es ehrlich nichts zu tun.
    """
    cur = keybinds()
    changed = tuple(
        (action, label, cur[action], default)
        for action, label, default in KEY_ACTIONS
        if cur[action] != default
    )
    if not changed:
        lines = [
            'Alle %d Tasten sind bereits Standard.' % len(KEY_ACTIONS),
            'Es wird nichts geändert.',
        ]
    else:
        lines = ['%d von %d Tasten weichen vom Standard ab:'
                 % (len(changed), len(KEY_ACTIONS))]
        lines += ['%s: %s → %s' % (label, key_label(now), key_label(default))
                  for _action, label, now, default in changed]
        lines.append('Nur diese Tasten ändern sich. Andere Einstellungen bleiben.')
        lines.append('Keine Rückgängig-Funktion. Maus, Shift, C und Esc gehen immer.')
    return {'changed': changed, 'count': len(changed),
            'total': len(KEY_ACTIONS), 'lines': lines}


def reset_keybinds():
    # Bereits Standard: nicht einmal schreiben (kein sinnloses .bak,
    # keine Behauptung, etwas sei zurueckgesetzt worden).
    if keybind_reset_preview()['count'] == 0:
        return dict(_KEY_DEFAULTS)
    try:
        import settings
        if not settings.set('keybinds', dict(_KEY_DEFAULTS)):
            return keybinds()       # alte Belegung, kein falscher Standard
    except Exception:
        return keybinds()
    return dict(_KEY_DEFAULTS)

def controls_help_kb():
    """Steuerungshilfe mit der echten Belegung statt festem Text."""
    b = keybinds()
    L = lambda a: key_label(b[a])
    return [('%s%s%s%s' % (L('up'), L('left'), L('down'), L('right')), 'Bewegen'),
            ('Maus', 'Zielen'), ('LMB', 'Schießen'),
            ('RMB / %s' % L('melee'), 'Nahkampf'), (L('distract'), 'Ablenkung werfen'),
            (L('sneak'), 'Schleichen (halten)'),
            (L('dodge'), 'Ausweichrolle'),
            (L('interact'), 'Interagieren / Aufhelfen'),
            ('%s / Shift' % L('ability'), 'Fähigkeit'), (L('switch'), 'Waffe wechseln'),
            (L('item'), 'Item benutzen'),
            ('%s/C/Rad' % L('item_next'), 'Item wählen (Rad: Richtung)'),
            ('Mittlere Maustaste', 'Kamera schwenken (halten + bewegen)'),
            (L('hack_next'), 'Hack-Modus wechseln'), (L('map'), 'Karte'),
            (L('disguise'), 'Verkleidung nehmen/ablegen'),
            ('+ / −', 'Zoom näher / weiter'), (L('pause'), 'Pause')]

def cursor_visible(state, paused=False):
    """System-Cursor in Menues/Pause (Hover+Klick lesbar), im Spiel ersetzt ihn das Fadenkreuz."""
    return state != 'play' or bool(paused)

def focus_lost(events):
    """Alt-Tab/Minimieren/Verstecken: das Spiel darf nicht ohne Spieler weiterlaufen."""
    lost={getattr(pygame,'WINDOWFOCUSLOST',-1),getattr(pygame,'WINDOWMINIMIZED',-2),
          getattr(pygame,'WINDOWHIDDEN',-3)}
    for e in events or ():
        if e.type in lost:
            return True
        if e.type==getattr(pygame,'ACTIVEEVENT',-4) and not getattr(e,'gain',1):
            return True
    return False

def focus_gained(events):
    gained={getattr(pygame,'WINDOWFOCUSGAINED',-1),getattr(pygame,'WINDOWRESTORED',-2),
            getattr(pygame,'WINDOWSHOWN',-3)}
    return any(e.type in gained for e in events or ())

def should_auto_pause(state, paused, events, pad_disconnected=(), player_devs=()):
    """Nur im laufenden Spiel und nur einmal je Ereignis: Fokus weg oder der
    Controller eines Spielers geht weg. Kein Dauer-Pause-Falle bei totem Pad:
    danach entscheidet der Spieler im Pausemenue selbst, ob er weitergeht."""
    if state!='play' or paused:
        return False
    if focus_lost(events):
        return True
    return bool(set(pad_disconnected or ()) & set(player_devs or ()))

def wheel_item_dir(wheel):
    """Mausrad: runter (y<0) = naechstes Item, rauf = vorheriges; mehrere Rasten zaehlen, gedeckelt."""
    try:
        return max(-3, min(3, -int(wheel)))
    except Exception:
        return 0

def clamp_pan(target, dx, dy, max_x, max_y):
    """Kamera-Schwenk-Ziel weich begrenzen: nie weiter als ein halbes Bild vom Bruder weg."""
    return [max(-max_x, min(max_x, target[0] + dx)), max(-max_y, min(max_y, target[1] + dy))]

class PressBuffer:
    """Eingabe-Puffer: ein Druck kurz vor Cooldown-Ende / waehrend Rolle, Stun oder
    Nachladen wird nicht verschluckt, sondern feuert, sobald er darf - und verfaellt
    ehrlich nach seinem Fenster, statt spaeter ueberraschend auszuloesen."""
    def __init__(self):
        self.t = {}
    def press(self, name, window=0.35):
        if window and window > 0:
            self.t[name] = max(self.t.get(name, 0.0), float(window))
    def tick(self, dt):
        for k in list(self.t):
            self.t[k] -= dt
            if self.t[k] <= 0:
                del self.t[k]
    def peek(self, name):
        return self.t.get(name, 0.0) > 0
    def take(self, name):
        return self.t.pop(name, 0.0) > 0
    def clear(self, name=None):
        if name is None:
            self.t.clear()
        else:
            self.t.pop(name, None)

class PlayerInput:
    __slots__ = ('mx', 'my', 'ax', 'ay', 'has_aim', 'mouse', 'fire', 'fire_p', 'melee', 'melee_p', 'dodge_p',
                 'interact', 'interact_p', 'ability_p', 'distract_p', 'disguise_p', 'sneak', 'switch_p', 'item_p', 'item_next_p', 'hack_next_p', 'pause_p',
                 'up_p', 'down_p', 'left_p', 'right_p', 'confirm_p', 'back_p', 'map_p', 'any_p', 'zoom_p',
                 'item_dir', 'cam_pan', 'cam_dx', 'cam_dy', 'key_p', 'tilt_up', 'tilt_down', 'tilt_reset_p')

    def __init__(self):
        self.mx = self.my = 0.0          # move vector, length <= 1
        self.ax = self.ay = 0.0          # aim direction (unit) - valid if has_aim
        self.has_aim = False
        self.mouse = None                # internal-resolution mouse position (keyboard device only)
        self.fire = self.fire_p = False  # held / pressed this frame
        self.melee = self.melee_p = False
        self.sneak = False
        self.dodge_p = False
        self.interact = self.interact_p = False
        self.ability_p = self.distract_p = self.disguise_p = self.switch_p = self.item_p = self.item_next_p = self.hack_next_p = self.pause_p = False
        self.up_p = self.down_p = self.left_p = self.right_p = False   # menu navigation (with auto-repeat)
        self.confirm_p = self.back_p = self.map_p = False
        self.any_p = False
        self.zoom_p = False              # gamepad: right stick click = next zoom step
        self.item_dir = 0                # +1 naechstes Item, -1 vorheriges (Mausrad-Richtung bleibt erhalten)
        self.cam_pan = False             # mittlere Maustaste gehalten: Kamera schwenken statt zielen
        self.cam_dx = self.cam_dy = 0.0  # Mausbewegung in internen Pixeln, nur waehrend cam_pan
        self.key_p = None                # zuletzt gedrueckte Taste (Name), nur Menue/Tastenbelegung
        self.tilt_up = self.tilt_down = False   # Bild hoch/runter gehalten: Kamera neigen
        self.tilt_reset_p = False        # Pos1: Neigung auf Normal zurueck


NEUTRAL = PlayerInput()


class _Repeat:
    """Turns a held direction into pressed pulses (initial delay, then repeat)."""

    def __init__(self):
        self.t = {}

    def pulse(self, key, held, dt):
        if not held:
            self.t.pop(key, None)
            return False
        if key not in self.t:
            self.t[key] = 0.35
            return True
        self.t[key] -= dt
        if self.t[key] <= 0:
            self.t[key] = 0.13
            return True
        return False


class InputManager:
    def __init__(self, to_internal=None):
        self.to_internal = to_internal or (lambda p: p)
        self.pads = {}          # instance id -> controller object
        self.pad_order = []     # instance ids in connection order
        self.state = {'kb': PlayerInput(), 'kb2': PlayerInput()}
        self.prev = {}
        self.rep = {}
        self._prev_mouse = None
        self.focused = True
        self.pad_disconnected = []   # Geraetenamen, nur im Frame des Abzugs
        self.last_key = None         # Tasten-Name des letzten KEYDOWN, nur dieser Frame
        self.use_ctl = False
        if _ctl is not None:
            try:
                _ctl.init()
                _ctl.set_eventstate(True)
                self.use_ctl = True
            except Exception:
                self.use_ctl = False
        if not self.use_ctl:
            pygame.joystick.init()
        self._scan()

    # ------------------------------------------------------------ devices
    def _scan(self):
        try:
            if self.use_ctl:
                seen = set()
                for i in range(_ctl.get_count()):
                    if not _ctl.is_controller(i):
                        continue
                    try:
                        c = _ctl.Controller(i)
                    except Exception:
                        continue
                    iid = c.as_joystick().get_instance_id()
                    seen.add(iid)
                    if iid not in self.pads:
                        self._add_pad(iid, c)
            else:
                seen = set()
                for i in range(pygame.joystick.get_count()):
                    j = pygame.joystick.Joystick(i)
                    iid = j.get_instance_id()
                    seen.add(iid)
                    if iid not in self.pads:
                        self._add_pad(iid, j)
            for iid in list(self.pads):
                if iid not in seen:
                    self.pads.pop(iid, None)
                    # keep the slot in pad_order so 'pad0' stays 'pad0' for the others
        except Exception:
            pass

    def _add_pad(self, iid, obj):
        # a reconnected pad takes over the first dead slot so 'pad0' stays 'pad0'
        dead = [n for n, o in enumerate(self.pad_order) if o not in self.pads]
        self.pads[iid] = obj
        if dead:
            self.pad_order[dead[0]] = iid
        else:
            self.pad_order.append(iid)

    @property
    def devices(self):
        out = ['kb', 'kb2']
        for n, iid in enumerate(self.pad_order):
            if iid in self.pads:
                out.append('pad%d' % n)
        return out

    def connected(self, dev):
        return dev in self.devices

    def label(self, dev):
        if dev == 'kb':
            return 'Tastatur + Maus'
        if dev == 'kb2':
            return 'Tastatur 2 (Pfeile + , . /)'
        try:
            return 'Controller %d' % (int(dev[3:]) + 1)
        except Exception:
            return 'Controller'

    def rumble(self, dev, strength=0.5, ms=150):
        if dev in ('kb', 'kb2'):
            return
        try:
            import settings as _st
            strength = strength * _st.access()['rumble_mult']  # Aus = ehrlich 0
        except Exception:
            pass
        if strength <= 0:
            return
        try:
            iid = self.pad_order[int(dev[3:])]
            p = self.pads.get(iid)
            if p is not None:
                p.rumble(strength * 0.6, strength, ms)
        except Exception:
            pass

    # ------------------------------------------------------------ polling
    def update(self, events, dt):
        rescan = False
        wheel = 0
        self.pad_disconnected = []
        self.last_key = None
        for e in events:
            if e.type == pygame.KEYDOWN:
                self.last_key = key_name(getattr(e, 'key', None))
        if focus_lost(events):
            self.focused = False
        elif focus_gained(events):
            self.focused = True
        for e in events:
            if e.type in (getattr(pygame, 'CONTROLLERDEVICEADDED', -1), getattr(pygame, 'CONTROLLERDEVICEREMOVED', -2),
                          pygame.JOYDEVICEADDED, pygame.JOYDEVICEREMOVED):
                rescan = True
                if e.type in (getattr(pygame, 'CONTROLLERDEVICEREMOVED', -2), pygame.JOYDEVICEREMOVED):
                    iid = getattr(e, 'instance_id', None)
                    if iid in self.pad_order:
                        self.pad_disconnected.append('pad%d' % self.pad_order.index(iid))
            elif e.type == pygame.MOUSEWHEEL:
                wheel += e.y
        if rescan:
            self._scan()
        new = {'kb': self._poll_kb(wheel), 'kb2': self._poll_kb2()}
        held = {}
        if not self.focused:
            # Ohne Fokus liefern get_pressed/get_pos gern den alten gehaltenen
            # Zustand: Tastatur/Maus neutral melden (kein Weiterlaufen, kein
            # Menue-Scrollen), aber den gehaltenen Stand als prev merken, damit
            # eine beim Zurueckkommen noch gehaltene Taste keine neue Kante
            # (Dodge/Schuss/Pause) ausloest. Controller bleiben absichtlich an.
            for dev in ('kb', 'kb2'):
                held[dev] = new[dev]
                neutral = {k: (False if isinstance(v, bool) else 0.0 if isinstance(v, float) else v)
                           for k, v in new[dev].items()}
                neutral.update(mx=0.0, my=0.0, ax=0.0, ay=0.0, has_aim=False,
                               item_next_pulse=False, item_dir=1, cam_pan=False)
                new[dev] = neutral
            self._prev_mouse = None
        for n, iid in enumerate(self.pad_order):
            if iid in self.pads:
                try:
                    new['pad%d' % n] = self._poll_pad(self.pads[iid])
                except Exception:
                    self.pads.pop(iid, None)
        # edge detection + menu repeat
        for dev, raw in new.items():
            prev = self.prev.get(dev, {})
            rep = self.rep.setdefault(dev, _Repeat())
            st = PlayerInput()
            st.mx, st.my, st.ax, st.ay, st.has_aim, st.mouse = raw['mx'], raw['my'], raw['ax'], raw['ay'], raw['has_aim'], raw.get('mouse')
            st.fire, st.melee, st.interact = raw['fire'], raw['melee'], raw['interact']
            st.sneak = bool(raw.get('sneak'))
            for k in ('fire', 'melee', 'dodge', 'interact', 'ability', 'distract', 'disguise', 'switch', 'item', 'item_next', 'hack_next', 'pause', 'confirm', 'back', 'map'):
                setattr(st, k + '_p', bool(raw.get(k)) and not prev.get(k, False))
            if raw.get('item_next_pulse'):
                st.item_next_p = True
            if st.item_next_p:
                st.item_dir = int(raw.get('item_dir') or 1)
            st.cam_pan = bool(raw.get('cam_pan'))
            if dev == 'kb' and st.mouse is not None:
                if st.cam_pan and self._prev_mouse is not None:
                    st.cam_dx = max(-140.0, min(140.0, st.mouse[0] - self._prev_mouse[0]))
                    st.cam_dy = max(-140.0, min(140.0, st.mouse[1] - self._prev_mouse[1]))
                self._prev_mouse = st.mouse
            st.zoom_p = bool(raw.get('zoom')) and not prev.get('zoom', False)
            st.tilt_up = bool(raw.get('tilt_up')); st.tilt_down = bool(raw.get('tilt_down'))
            st.tilt_reset_p = bool(raw.get('tilt_reset')) and not prev.get('tilt_reset', False)
            for k in ('up', 'down', 'left', 'right'):
                setattr(st, k + '_p', rep.pulse(k, raw[k], dt) or bool(raw.get(k + '_pulse')))
            st.any_p = st.confirm_p or st.fire_p or st.interact_p or st.pause_p or st.dodge_p or st.disguise_p
            self.state[dev] = st
            self.prev[dev] = held.get(dev, raw)
        for dev in list(self.state):
            if dev not in new:
                self.state[dev] = PlayerInput()
                self.prev.pop(dev, None)

    def get(self, dev):
        return self.state.get(dev, NEUTRAL)

    def menu(self):
        m = PlayerInput()
        for st in self.state.values():
            for k in ('up_p', 'down_p', 'left_p', 'right_p', 'confirm_p', 'back_p', 'pause_p', 'any_p', 'hack_next_p', 'item_next_p'):
                if getattr(st, k):
                    setattr(m, k, True)
        kb = self.state.get('kb')
        if kb is not None:      # Maus-Hover + Klick in Menues: Position und Linksklick-Kante mitgeben
            m.mouse = kb.mouse
            m.fire_p = bool(kb.fire_p)
            m.item_dir = kb.item_dir
        m.key_p = getattr(self, 'last_key', None) if getattr(self, 'focused', True) else None
        return m

    def _poll_kb(self, wheel):
        k = pygame.key.get_pressed()
        mb = pygame.mouse.get_pressed(5)
        b = keybinds()
        B = lambda a: bool(k[key_code(b[a])])
        mx = (1 if B('right') else 0) - (1 if B('left') else 0)
        my = (1 if B('down') else 0) - (1 if B('up') else 0)
        ln = math.hypot(mx, my)
        if ln > 1:
            mx, my = mx / ln, my / ln
        try:
            mouse = self.to_internal(pygame.mouse.get_pos())
        except Exception:
            mouse = (640, 360)
        # Feste Alternativen bleiben immer (Shift/C/Esc/Maus), damit eine
        # verstellte Belegung nie aussperrt; Menue-Navigation geht zusaetzlich
        # immer mit den Pfeilen, Bestaetigen immer mit Enter/Leertaste.
        return dict(
            mx=mx, my=my, ax=0.0, ay=0.0, has_aim=False, mouse=mouse,
            fire=mb[0], melee=mb[2] or B('melee'), dodge=B('dodge'), interact=B('interact'),
            ability=B('ability') or k[pygame.K_LSHIFT], distract=B('distract'), disguise=B('disguise'), sneak=B('sneak') or k[pygame.K_RCTRL], switch=B('switch'), item=B('item'),
            item_next=B('item_next') or k[pygame.K_c], hack_next=B('hack_next'),
            item_next_pulse=wheel != 0, item_dir=wheel_item_dir(wheel) if wheel else 1,
            cam_pan=bool(len(mb) > 1 and mb[1]),
            tilt_up=bool(k[pygame.K_PAGEUP]), tilt_down=bool(k[pygame.K_PAGEDOWN]),
            tilt_reset=bool(k[pygame.K_HOME]),
            pause=B('pause') or k[pygame.K_ESCAPE], map=B('map'),
            up=B('up') or k[pygame.K_UP], down=B('down') or k[pygame.K_DOWN],
            left=B('left') or k[pygame.K_LEFT], right=B('right') or k[pygame.K_RIGHT],
            confirm=k[pygame.K_RETURN] or k[pygame.K_SPACE] or B('interact') or k[pygame.K_KP_ENTER],
            back=k[pygame.K_ESCAPE] or k[pygame.K_BACKSPACE],
        )

    def _poll_kb2(self):
        """Zweiter Spieler an derselben Tastatur: Pfeile bewegen/zielen, , . / Aktionen.
        Bewusst keine Enter-Taste, damit Spieler 1 Menues nicht doppelt ausloest."""
        k = pygame.key.get_pressed()
        mx = (1 if k[pygame.K_RIGHT] else 0) - (1 if k[pygame.K_LEFT] else 0)
        my = (1 if k[pygame.K_DOWN] else 0) - (1 if k[pygame.K_UP] else 0)
        ln = math.hypot(mx, my)
        if ln > 1:
            mx, my = mx / ln, my / ln
        return dict(
            mx=mx, my=my, ax=mx, ay=my, has_aim=bool(mx or my), mouse=None,
            fire=k[pygame.K_COMMA] or k[pygame.K_KP1], melee=k[pygame.K_SLASH] or k[pygame.K_KP3],
            dodge=k[pygame.K_RSHIFT] or k[pygame.K_KP0], interact=k[pygame.K_PERIOD] or k[pygame.K_KP2],
            ability=k[pygame.K_SEMICOLON], distract=k[pygame.K_n] or k[pygame.K_KP4], disguise=k[pygame.K_l] or k[pygame.K_KP6], sneak=k[pygame.K_RCTRL] or k[pygame.K_KP5], switch=k[pygame.K_QUOTE], item=k[pygame.K_LEFTBRACKET],
            item_next=k[pygame.K_RIGHTBRACKET], hack_next=k[pygame.K_BACKSLASH], item_next_pulse=False, item_dir=1,
            pause=False, map=False,
            up=k[pygame.K_UP], down=k[pygame.K_DOWN], left=k[pygame.K_LEFT], right=k[pygame.K_RIGHT],
            confirm=k[pygame.K_PERIOD] or k[pygame.K_KP2], back=k[pygame.K_SLASH] or k[pygame.K_KP3],
        )

    def _poll_pad(self, p):
        if self.use_ctl:
            ax = lambda a: p.get_axis(a) / 32767.0
            bt = lambda b: bool(p.get_button(b))
            lx, ly = ax(pygame.CONTROLLER_AXIS_LEFTX), ax(pygame.CONTROLLER_AXIS_LEFTY)
            rx, ry = ax(pygame.CONTROLLER_AXIS_RIGHTX), ax(pygame.CONTROLLER_AXIS_RIGHTY)
            lt, rt = ax(pygame.CONTROLLER_AXIS_TRIGGERLEFT), ax(pygame.CONTROLLER_AXIS_TRIGGERRIGHT)
            A, B, X, Y = (bt(pygame.CONTROLLER_BUTTON_A), bt(pygame.CONTROLLER_BUTTON_B),
                          bt(pygame.CONTROLLER_BUTTON_X), bt(pygame.CONTROLLER_BUTTON_Y))
            LB, RB = bt(pygame.CONTROLLER_BUTTON_LEFTSHOULDER), bt(pygame.CONTROLLER_BUTTON_RIGHTSHOULDER)
            start, back = bt(pygame.CONTROLLER_BUTTON_START), bt(pygame.CONTROLLER_BUTTON_BACK)
            du, dd = bt(pygame.CONTROLLER_BUTTON_DPAD_UP), bt(pygame.CONTROLLER_BUTTON_DPAD_DOWN)
            dl, dr = bt(pygame.CONTROLLER_BUTTON_DPAD_LEFT), bt(pygame.CONTROLLER_BUTTON_DPAD_RIGHT)
            rs = bt(pygame.CONTROLLER_BUTTON_RIGHTSTICK)
            ls = bt(pygame.CONTROLLER_BUTTON_LEFTSTICK)
        else:
            na = p.get_numaxes()
            ax = lambda a: p.get_axis(a) if a < na else 0.0
            nb = p.get_numbuttons()
            bt = lambda b: bool(p.get_button(b)) if b < nb else False
            lx, ly, rx, ry = ax(0), ax(1), ax(2), ax(3)
            lt, rt = ((ax(4) + 1) / 2 if na > 4 else 0.0), ((ax(5) + 1) / 2 if na > 5 else 0.0)
            seen = self.__dict__.setdefault('_trig_rest', {})
            for key, v in ((('l', id(p)), lt), (('r', id(p)), rt)):
                if v < 0.2:
                    seen[key] = True
            if not seen.get(('l', id(p))):
                lt = 0.0
            if not seen.get(('r', id(p))):
                rt = 0.0
            A, B, X, Y, LB, RB, back, start = bt(0), bt(1), bt(2), bt(3), bt(4), bt(5), bt(6), bt(7)
            rs = bt(9)
            ls = bt(8)
            hx, hy = p.get_hat(0) if p.get_numhats() else (0, 0)
            du, dd, dl, dr = hy > 0, hy < 0, hx < 0, hx > 0
        try:
            import settings as _settings
            dead = _settings.controls()['deadzone']
        except Exception:
            dead = DEAD
        ln = math.hypot(lx, ly)
        if ln < dead:
            mx = my = 0.0
        else:
            s = min(1.0, (ln - dead) / (1 - dead - 0.05)) / ln
            mx, my = lx * s, ly * s
        # Schleichen ehrlich: halber L-Stick = geduckt schleichen,
        # voller Ausschlag = normal laufen (kein freier Knopf noetig).
        sneak = dead < ln <= 0.62
        la = math.hypot(rx, ry)
        has_aim = la > dead + 0.13          # Normal: 0.35 wie bisher
        aimx, aimy = (rx / la, ry / la) if has_aim else (0.0, 0.0)
        return dict(
            mx=mx, my=my, ax=aimx, ay=aimy, has_aim=has_aim, mouse=None,
            fire=rt > 0.35, melee=RB or X, dodge=B, interact=A and not LB, ability=lt > 0.35, distract=ls, disguise=LB and A, sneak=sneak, switch=Y,
            item=LB and not A, item_next=dr or dl, hack_next=du or dd, item_next_pulse=False, item_dir=(1 if dr else -1 if dl else 0), pause=start, map=back, zoom=rs,
            up=du or ly < -0.6, down=dd or ly > 0.6, left=dl or lx < -0.6, right=dr or lx > 0.6,
            confirm=A, back=B,
        )


CONTROLS_HELP = {
    'kb': [('WASD', 'Bewegen'), ('Maus', 'Zielen'), ('LMB', 'Schießen'), ('RMB / V', 'Nahkampf'), ('Leertaste', 'Ausweichrolle'),
           ('E', 'Interagieren / Aufhelfen'), ('F / Shift', 'Fähigkeit'), ('G', 'Ablenkung werfen'), ('Strg', 'Schleichen (halten)'), ('Q', 'Waffe wechseln'),
           ('R', 'Item benutzen'), ('Tab/C/Rad', 'Item wählen (Rad: Richtung)'), ('Mittlere Maustaste', 'Kamera schwenken (halten + bewegen)'), ('X', 'Hack-Modus wechseln'), ('M', 'Karte'), ('H', 'Verkleidung nehmen/ablegen'), ('+ / −', 'Zoom näher / weiter'), ('Esc', 'Pause')],
    'kb2': [('Pfeile', 'Bewegen / Zielen'), (',', 'Schießen'), ('/', 'Nahkampf'), ('Rechte Shift', 'Ausweichrolle'), ('.', 'Interagieren / Beitreten'), (';', 'Fähigkeit'), ('N', 'Ablenkung werfen'), ('L', 'Verkleidung nehmen/ablegen'), ('Strg rechts', 'Schleichen (halten)'), ("'", 'Waffe wechseln'), ('[', 'Item benutzen'), (']', 'Item wählen')],
    'pad': [('L-Stick', 'Bewegen'), ('R-Stick', 'Zielen'), ('RT', 'Schießen'), ('RB / X', 'Nahkampf'), ('B', 'Ausweichrolle'),
            ('A', 'Interagieren / Aufhelfen'), ('LT', 'Fähigkeit'), ('L-Stick drücken', 'Ablenkung werfen'), ('L-Stick halb', 'Schleichen'), ('Y', 'Waffe wechseln'),
            ('LB', 'Item benutzen'), ('LB+A', 'Verkleidung nehmen/ablegen'), ('Steuerkreuz ←→', 'Item wählen'), ('Steuerkreuz ↑↓', 'Hack-Modus wechseln'), ('Back', 'Karte'), ('R-Stick drücken', 'Zoom wechseln'), ('Start', 'Pause')],
}
