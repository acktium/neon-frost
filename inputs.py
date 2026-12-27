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

class PlayerInput:
    __slots__ = ('mx', 'my', 'ax', 'ay', 'has_aim', 'mouse', 'fire', 'fire_p', 'melee', 'melee_p', 'dodge_p',
                 'interact', 'interact_p', 'ability_p', 'switch_p', 'item_p', 'item_next_p', 'hack_next_p', 'pause_p',
                 'up_p', 'down_p', 'left_p', 'right_p', 'confirm_p', 'back_p', 'map_p', 'any_p', 'zoom_p')

    def __init__(self):
        self.mx = self.my = 0.0          # move vector, length <= 1
        self.ax = self.ay = 0.0          # aim direction (unit) - valid if has_aim
        self.has_aim = False
        self.mouse = None                # internal-resolution mouse position (keyboard device only)
        self.fire = self.fire_p = False  # held / pressed this frame
        self.melee = self.melee_p = False
        self.dodge_p = False
        self.interact = self.interact_p = False
        self.ability_p = self.switch_p = self.item_p = self.item_next_p = self.hack_next_p = self.pause_p = False
        self.up_p = self.down_p = self.left_p = self.right_p = False   # menu navigation (with auto-repeat)
        self.confirm_p = self.back_p = self.map_p = False
        self.any_p = False
        self.zoom_p = False              # gamepad: right stick click = next zoom step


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
        for e in events:
            if e.type in (getattr(pygame, 'CONTROLLERDEVICEADDED', -1), getattr(pygame, 'CONTROLLERDEVICEREMOVED', -2),
                          pygame.JOYDEVICEADDED, pygame.JOYDEVICEREMOVED):
                rescan = True
            elif e.type == pygame.MOUSEWHEEL:
                wheel += e.y
        if rescan:
            self._scan()
        new = {'kb': self._poll_kb(wheel), 'kb2': self._poll_kb2()}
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
            for k in ('fire', 'melee', 'dodge', 'interact', 'ability', 'switch', 'item', 'item_next', 'hack_next', 'pause', 'confirm', 'back', 'map'):
                setattr(st, k + '_p', bool(raw[k]) and not prev.get(k, False))
            if raw.get('item_next_pulse'):
                st.item_next_p = True
            st.zoom_p = bool(raw.get('zoom')) and not prev.get('zoom', False)
            for k in ('up', 'down', 'left', 'right'):
                setattr(st, k + '_p', rep.pulse(k, raw[k], dt) or bool(raw.get(k + '_pulse')))
            st.any_p = st.confirm_p or st.fire_p or st.interact_p or st.pause_p or st.dodge_p
            self.state[dev] = st
            self.prev[dev] = raw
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
        return m

    def _poll_kb(self, wheel):
        k = pygame.key.get_pressed()
        mb = pygame.mouse.get_pressed(3)
        mx = (1 if k[pygame.K_d] else 0) - (1 if k[pygame.K_a] else 0)
        my = (1 if k[pygame.K_s] else 0) - (1 if k[pygame.K_w] else 0)
        ln = math.hypot(mx, my)
        if ln > 1:
            mx, my = mx / ln, my / ln
        try:
            mouse = self.to_internal(pygame.mouse.get_pos())
        except Exception:
            mouse = (640, 360)
        return dict(
            mx=mx, my=my, ax=0.0, ay=0.0, has_aim=False, mouse=mouse,
            fire=mb[0], melee=mb[2] or k[pygame.K_v], dodge=k[pygame.K_SPACE], interact=k[pygame.K_e],
            ability=k[pygame.K_f] or k[pygame.K_LSHIFT], switch=k[pygame.K_q], item=k[pygame.K_r], item_next=k[pygame.K_TAB] or k[pygame.K_c], hack_next=k[pygame.K_x],
            item_next_pulse=wheel != 0,
            pause=k[pygame.K_ESCAPE], map=k[pygame.K_m],
            up=k[pygame.K_w] or k[pygame.K_UP], down=k[pygame.K_s] or k[pygame.K_DOWN],
            left=k[pygame.K_a] or k[pygame.K_LEFT], right=k[pygame.K_d] or k[pygame.K_RIGHT],
            confirm=k[pygame.K_RETURN] or k[pygame.K_SPACE] or k[pygame.K_e] or k[pygame.K_KP_ENTER],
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
            ability=k[pygame.K_SEMICOLON], switch=k[pygame.K_QUOTE], item=k[pygame.K_LEFTBRACKET],
            item_next=k[pygame.K_RIGHTBRACKET], hack_next=k[pygame.K_BACKSLASH], item_next_pulse=False,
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
            hx, hy = p.get_hat(0) if p.get_numhats() else (0, 0)
            du, dd, dl, dr = hy > 0, hy < 0, hx < 0, hx > 0
        ln = math.hypot(lx, ly)
        if ln < DEAD:
            mx = my = 0.0
        else:
            s = min(1.0, (ln - DEAD) / (1 - DEAD - 0.05)) / ln
            mx, my = lx * s, ly * s
        la = math.hypot(rx, ry)
        has_aim = la > 0.35
        aimx, aimy = (rx / la, ry / la) if has_aim else (0.0, 0.0)
        return dict(
            mx=mx, my=my, ax=aimx, ay=aimy, has_aim=has_aim, mouse=None,
            fire=rt > 0.35, melee=RB or X, dodge=B, interact=A, ability=lt > 0.35, switch=Y,
            item=LB, item_next=dr or dl, hack_next=du or dd, item_next_pulse=False, pause=start, map=back, zoom=rs,
            up=du or ly < -0.6, down=dd or ly > 0.6, left=dl or lx < -0.6, right=dr or lx > 0.6,
            confirm=A, back=B,
        )


CONTROLS_HELP = {
    'kb': [('WASD', 'Bewegen'), ('Maus', 'Zielen'), ('LMB', 'Schießen'), ('RMB / V', 'Nahkampf'), ('Leertaste', 'Ausweichrolle'),
           ('E', 'Interagieren / Aufhelfen'), ('F / Shift', 'Fähigkeit'), ('Q', 'Waffe wechseln'),
           ('R', 'Item benutzen'), ('Tab/C/Rad', 'Item wählen'), ('X', 'Hack-Modus wechseln'), ('M', 'Karte'), ('+ / −', 'Zoom näher / weiter'), ('Esc', 'Pause')],
    'kb2': [('Pfeile', 'Bewegen / Zielen'), (',', 'Schießen'), ('/', 'Nahkampf'), ('Rechte Shift', 'Ausweichrolle'), ('.', 'Interagieren / Beitreten'), (';', 'Fähigkeit'), ("'", 'Waffe wechseln'), ('[', 'Item benutzen'), (']', 'Item wählen')],
    'pad': [('L-Stick', 'Bewegen'), ('R-Stick', 'Zielen'), ('RT', 'Schießen'), ('RB / X', 'Nahkampf'), ('B', 'Ausweichrolle'),
            ('A', 'Interagieren / Aufhelfen'), ('LT', 'Fähigkeit'), ('Y', 'Waffe wechseln'),
            ('LB', 'Item benutzen'), ('Steuerkreuz ←→', 'Item wählen'), ('Steuerkreuz ↑↓', 'Hack-Modus wechseln'), ('Back', 'Karte'), ('R-Stick drücken', 'Zoom wechseln'), ('Start', 'Pause')],
}
