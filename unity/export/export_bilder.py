# ALTBESTAND, nicht mehr ausführen: Die Quelle ist unity/Content (siehe README.md in diesem Ordner).
"""Exportiert alle Bilder der Python-Vorlage als PNG und schreibt sprites.json.

Aufruf: python -I export_bilder.py <VORLAGE> <ZIELORDNER>
Läuft ohne Fenster und ohne Ton, schreibt nur in den Zielordner und bricht ab, wenn ein Bild leer ist
oder den Magenta-Platzhalter der Vorlage enthält.
"""
import json
import math
import os
import re
import sys
import time
import zlib

os.environ['SDL_VIDEODRIVER'] = 'dummy'
os.environ['SDL_AUDIODRIVER'] = 'dummy'
sys.dont_write_bytecode = True

import numpy as np
import pygame

TILE, WALL_H = 48, 30
DISTRICTS = ('undercity', 'neon_bazaar', 'frost_harbor', 'corporate', 'north_tower')
FACINGS = ('down', 'up', 'left', 'right')
WHITE = (255, 255, 255)
FLOOR_NAMES = {0: 'void', 1: 'street', 2: 'sidewalk', 3: 'snow', 4: 'ice', 5: 'floor_home', 6: 'floor_bar', 7: 'floor_shop',
               8: 'floor_office', 9: 'floor_lab', 10: 'floor_vault', 11: 'floor_factory', 12: 'rubble', 25: 'door_open'}
WALL_NAMES = {20: 'wall', 21: 'wall_steel', 22: 'window', 23: 'door', 24: 'door_locked'}
SIDES = {'n': (0, -1), 'e': (1, 0), 's': (0, 1), 'w': (-1, 0)}
HUMAN_REACH_RADIUS = 13     # Körperradius einer Figur in der Vorlage
HALO = ((4, 0.9), (14, 0.6))        # Weichzeichner-Radius und Stärke: Ersatz für den Bloom der Vorlage
STRIP_WIDTH = 20            # so breit höchstens ist ein Randstreifen einer Häuserreihe
TOWER_AT, TOWER_CUT = (1046, 96), 54    # Platz des Turms im Titel; am Feuer steht er 150 px höher und die Spitze fällt weg


class ExportError(Exception):
    """Bricht den Export ab und nennt das fehlerhafte Bild."""


class Sheet:
    """Sammelt und prüft Bilder, bevor irgendetwas geschrieben wird."""

    def __init__(self):
        self.images, self.entries = {}, []

    def add(self, key, surf, glow=None, anchor=None, additive=False):
        if surf is None:
            raise ExportError('%s: kein Bild' % key)
        w, h = surf.get_size()
        entry = {'id': key, 'width': w, 'height': h, 'anchorX': w // 2, 'anchorY': h // 2, 'glow': glow is not None}
        if anchor is not None:
            entry['anchorX'], entry['anchorY'] = int(anchor[0]), int(anchor[1])
        if additive:
            entry['additive'] = True
        self._store(key, surf)
        if glow is not None:
            if glow.get_size() != (w, h):
                raise ExportError('%s: Leuchtebene hat eine andere Größe' % key)
            self._store(key + '_glow', glow)
        self.entries.append(entry)

    def _store(self, key, surf):
        if key in self.images:
            raise ExportError('%s: Kennung doppelt' % key)
        if key != key.lower() or not key.replace('/', '').replace('_', '').isalnum() or not key.isascii():
            raise ExportError('%s: ungültige Kennung' % key)
        out = canvas(*surf.get_size())
        out.blit(surf, (0, 0))
        alpha = pygame.surfarray.array_alpha(out) > 0
        if not alpha.any():
            raise ExportError('%s: Bild ist leer (voll transparent)' % key)
        rgb = pygame.surfarray.array3d(out)
        if (alpha & (rgb == (255, 0, 255)).all(axis=2)).any():
            raise ExportError('%s: Magenta-Platzhalter gefunden' % key)
        self.images[key] = out


def canvas(w, h):
    return pygame.Surface((w, h), pygame.SRCALPHA)


def load_template(folder):
    """Lädt die Zeichenmodule der Vorlage (Ordner hinten im Suchpfad, damit er nichts überdeckt)."""
    folder = os.path.abspath(folder)
    if not os.path.isfile(os.path.join(folder, 'sprites_chars.py')):
        raise ExportError('Der Vorlage-Ordner enthält keine sprites_chars.py')
    sys.path.append(folder)
    pygame.init()
    import const, data, districts, events, events_gangs, fx, game, gfx, sprites_chars, sprites_world, ui, world
    gfx.init()
    world.hash = lambda key: zlib.crc32(repr(key).encode('utf-8'))    # hash() auf Text wäre je Start anders
    return dict(C=const, D=data, districts=districts, events=events, gangs=events_gangs, fx=fx, game=game,
                SC=sprites_chars, SW=sprites_world, ui=ui, world=world)


# ------------------------------------------------------------------ Figuren
def tint(surf, color):
    out = surf.copy()
    out.fill((*color, 255), special_flags=pygame.BLEND_RGBA_MULT)
    return out


def add_character(sheet, info, name, frames, head, corpse, flying=False):
    """frames: (Richtung, Bild) -> (Farbe, Leuchten). Fußpunkt: Mitte, 4 px über der Unterkante."""
    for facing in FACINGS:
        for frame in range(4):
            surf, glow = frames(facing, frame)
            w, h = surf.get_size()
            sheet.add('chars/%s/%s_%d' % (name, facing, frame), surf, glow, (w // 2, h - 4))
    mirrored = all(pygame.image.tobytes(frames('left', f)[0], 'RGBA') ==
                   pygame.image.tobytes(pygame.transform.flip(frames('right', f)[0], True, False), 'RGBA') for f in range(4))
    info[name] = {'directions': list(FACINGS), 'idleFrames': 1, 'walkFrames': 4, 'leftMirrorsRight': mirrored,
                  'headX': head[0], 'headY': head[1], 'handX': w // 2, 'handY': h - 4 - 22,
                  'corpse': corpse, 'flying': flying}


def export_chars(sheet, t):
    SC, C, info = t['SC'], t['C'], {}
    for brother in SC.BROTHERS:
        for cls in C.PLAYER_CLASSES:
            name = 'hero_%s_%s' % (brother, cls)
            # Am Boden liegende Helden zeichnet die Vorlage 4 px höher als die Bildmitte.
            sheet.add('chars/%s/corpse' % name, SC._hero_corpses[(brother, cls)], anchor=(32, 36))
            add_character(sheet, info, name, lambda f, i, k=(brother, cls): (SC._heroes[(*k, f, i)], SC._hero_glows[(*k, f, i)]),
                          SC.HEAD_TOP['hero_' + brother], 'chars/%s/corpse' % name)
    for kind in C.NPC_KINDS:
        sheet.add('chars/%s/corpse' % kind, SC._corpses[kind])
        add_character(sheet, info, kind, lambda f, i, k=kind: (SC._chars[(k, f, i)], SC._glows[(k, f, i)]),
                      SC.HEAD_TOP[kind], 'chars/%s/corpse' % kind, kind == 'drone')
    for kind, (source, color) in SC._ALIASES_E.items():
        def frames(f, i, k=kind, src=source, col=color):
            glow = SC._glows[(src, f, i)]       # die Vorlage vergisst die Leuchtebene; hier getönt ergänzt
            return SC._chars[(k, f, i)], tint(glow, col) if glow else None
        add_character(sheet, info, kind, frames, SC.HEAD_TOP[kind], 'chars/%s/corpse' % source)
    for variant in range(1, SC.CIVILIAN_VARIANTS):          # Variante 0 ist "civilian"
        add_character(sheet, info, 'civilian_%d' % variant, lambda f, i, v=variant: (SC._civs[(v, f, i)], None),
                      SC.HEAD_TOP['civilian'], 'chars/civilian/corpse')
    return info


# ------------------------------------------------------------------ Kacheln
def export_tiles(sheet, t):
    SW, W = t['SW'], t['world']
    corner = (0, 0)
    for tid, name in FLOOR_NAMES.items():
        if tid in (1, 2):       # jedes Viertel ersetzt Straße und Gehweg
            continue
        for v, surf in enumerate(SW._floors[tid]):
            sheet.add('tiles/common/%s_%d' % (name, v), surf, anchor=corner)
    for tid, name in WALL_NAMES.items():
        for code in range(16) if tid != 20 else ():
            sides = [bool(code & bit) for bit in (8, 4, 2, 1)]
            sheet.add('tiles/common/%s_top_%02d' % (name, code), SW._tops[(tid, *sides)], anchor=corner)
        folder = 'undercity' if tid == 20 else 'common'
        for v, surf in enumerate(SW._faces[tid]):
            sheet.add('tiles/%s/%s_face_%d' % (folder, name, v), surf, anchor=corner)
    for d, district in enumerate(DISTRICTS):
        for tid in SW._THEMED_FLOORS[d]:
            for v in range(6):
                sheet.add('tiles/%s/%s_%d' % (district, FLOOR_NAMES[tid], v), SW._mk_tfloor(d, tid, v), anchor=corner)
        for color in range(len(SW._TOPCOL[d])):
            for code in range(16):
                sides = [bool(code & bit) for bit in (8, 4, 2, 1)]
                sheet.add('tiles/%s/wall_top_%02d_c%d' % (district, code, color), SW._mk_ttop(d, *sides, color), anchor=corner)
            for v in range(6) if d else ():
                sheet.add('tiles/%s/wall_face_%d_c%d' % (district, v, color), SW._mk_tface(d, v, color), anchor=corner)
    for look in ('roof', 'water', 'sky'):
        for v in range(8):
            x, y = next((x, y) for x in range(8) for y in range(8) if (x * 7 + y * 13 + (x * y) % 5) % 8 == v)
            sheet.add('tiles/void/%s_%d' % (look, v), W._void_tile(look, x, y), anchor=corner)
    export_overlays(sheet, W)


class OverlayWorld:
    """Winzige Ersatzwelt: lässt die Vorlage genau eine Bodenkante auf eine leere Fläche zeichnen."""

    def __init__(self, tile, neighbours, room=None):
        # Kachel ohne Zufallsdetails und ohne Fugen
        self.cell = next((x, y) for x in range(1, 8) for y in range(1, 8)
                         if x % 4 and y % 4 and y % 3 and (x + y) % 2 and hash_free(x, y))
        self.around = {(self.cell[0] + SIDES[s][0], self.cell[1] + SIDES[s][1]): tid for s, tid in neighbours.items()}
        self.base = tile
        self.floor_surf = canvas(8 * TILE, 8 * TILE)
        self.room_at = {self.cell: room(*self.cell)} if room else {}

    def tile(self, x, y):
        return self.around.get((x, y), self.base)

    def paint(self, W):
        x, y = self.cell
        W.World._bake_floor_detail(self, x, y, self.base)
        out = canvas(TILE, TILE)
        out.blit(self.floor_surf, (0, 0), (x * TILE, y * TILE, TILE, TILE))
        return out


def hash_free(x, y):
    h = (x * 73856093 ^ y * 19349663) & 0xFFFFFFFF
    h ^= h >> 13
    h = (h * 0x5BD1E995) & 0xFFFFFFFF
    h ^= h >> 15
    return h % 9 and h % 7 and h % 3


def export_overlays(sheet, W):
    def add(name, *args):
        sheet.add('tiles/overlay/' + name, OverlayWorld(*args).paint(W), anchor=(0, 0))
    room_floor = 8
    for s in SIDES:
        add('wall_base_' + s, room_floor, {s: 20})
        add('threshold_' + s, room_floor, {s: 23})
        add('street_curb_' + s, 1, {s: 2})
        add('sidewalk_edge_' + s, 2, {s: 1})
        add('snow_edge_' + s, 3, {s: 2})
        add('ice_edge_' + s, 4, {s: 3})
        for kind in W.ROOM_INLAY:
            def room(x, y, side=s, k=kind):     # 20 x 20 Kacheln, die Zelle liegt mitten auf der Kante "side"
                left = {'w': x, 'e': x - 19}.get(side, x - 7)
                top = {'n': y, 's': y - 19}.get(side, y - 7)
                return {'rect': (left, top, 20, 20), 'kind': k}
            add('inlay_%s_%s' % (kind, s), room_floor, {}, room)
    add('door_sill', 25, dict.fromkeys(SIDES, room_floor))
    # Raumecken-Schatten: Zahlen aus World (Farbe 2,4,16; Tiefe und Stärke je Seite)
    for s, depth, strength in (('n', 24, 128), ('w', 16, 92), ('e', 9, 58), ('s', 8, 52)):
        ao = canvas(TILE, TILE)
        for i in range(depth):
            col, far = (2, 4, 16, int(strength * (1 - i / depth))), TILE - 1 - i
            line = {'n': ((0, i), (TILE, i)), 's': ((0, far), (TILE, far)), 'w': ((i, 0), (i, TILE)), 'e': ((far, 0), (far, TILE))}[s]
            pygame.draw.line(ao, col, *line)
        sheet.add('tiles/overlay/ao_' + s, ao, anchor=(0, 0))
    ao = canvas(TILE, TILE)
    pygame.draw.ellipse(ao, (2, 4, 16, 72), (-18, -10, 42, 28))
    sheet.add('tiles/overlay/ao_nw', ao, anchor=(0, 0))


# ------------------------------------------------------------------ Props
def export_props(sheet, t):
    SW, hp, info = t['SW'], t['game'].PROP_HP, {}
    debris = {}

    def destroyed(kind, v, key):
        if hp.get(kind, 1e9) >= 1e9:
            return None
        if kind in SW._WRECKABLE:
            surf, name = SW._mk_wreck(kind, v), key + '_destroyed'
        else:
            surf = SW._mk_wreck(kind, v)
            raw = pygame.image.tobytes(surf, 'RGBA')
            if raw in debris:
                return debris[raw]
            name = debris[raw] = 'props/debris_%d' % len(debris)
        sheet.add(name, surf, anchor=(surf.get_width() // 2, surf.get_height()))
        return name

    def add(kind, v, key, surf, glow, variants, district=None):
        w, h = surf.get_size()
        flat = kind == 'elevator'
        sheet.add(key, surf, glow, (w // 2, h // 2 if flat else h))
        info[key] = {'kind': kind, 'variant': v, 'variants': variants, 'flat': flat, 'destroyed': destroyed(kind, v, key)}
        if district:
            info[key]['district'] = district

    SW.set_theme(0)
    for kind, definition in SW._PROP_DEF.items():
        for v in range(definition[3]):
            add(kind, v, 'props/%s_%d' % (kind, v), SW._props[(kind, v)], SW._glows[(kind, v)], definition[3])
    for (d, kind) in SW._THEME_PROPS:
        SW.set_theme(d)
        for v in range(SW._PROP_DEF[kind][3]):
            surf, glow = SW._themed_prop(kind, v)
            add(kind, v, 'props/%s_%s_%d' % (kind, DISTRICTS[d], v), surf, glow, SW._PROP_DEF[kind][3], DISTRICTS[d])
    SW.set_theme(0)
    for kind in ('police', 'ambulance', 'fire', 'van'):
        surf = t['events']._vehicle(kind)[(1, 0)]
        sheet.add('props/vehicle_' + kind, surf, anchor=(surf.get_width() // 2, surf.get_height() // 2 + 6))
    for d, gangs in t['gangs'].GANGS.items():
        for i, (_, color) in enumerate(gangs):
            sheet.add('props/gang_flag_%s_%d' % (DISTRICTS[d], i), t['gangs']._flag(color), anchor=(5, 74))
    for state, color in (('hostile', (255, 60, 60)), ('ally', (120, 255, 200)), ('off', (80, 80, 80))):
        surf, glow = canvas(28, 8), canvas(28, 8)
        pygame.draw.line(surf, (30, 30, 40), (4, 4), (24, 4), 6)
        pygame.draw.line(glow, color, (18, 4), (24, 4), 3)
        sheet.add('props/turret_barrel_' + state, surf, glow, (4, 4))
    for name, color in (('first', (80, 230, 255)), ('second', (255, 90, 220))):
        surf, glow = t['game']._drone_sprite(color)
        sheet.add('props/companion_drone_' + name, surf, glow, (11, 7))
    sheet.add('props/hat_santa', t['SC']._misc['hat'], anchor=(11, t['SC']._misc['hat'].get_height() - 5))
    return info


# ------------------------------------------------------------------ Waffen, Symbole, Oberfläche
def export_weapons_and_icons(sheet, t):
    SC, D, game = t['SC'], t['D'], t['game']
    for name, surf in SC._weapons_c.items():
        if name != 'fist':      # die Faust hat kein Waffenbild (4 x 4 leer)
            sheet.add('weapons/' + name, surf, SC._weapon_glow.get(name), (0, surf.get_height() // 2))
    for name, surf in SC._icons_c.items():
        sheet.add('icons/' + name, surf)
    for key, mod in D.MODS.items():
        sheet.add('icons/mod_' + key, tint(SC._icons_c['mod'], mod['color']))
    for name, surf in SC._markers_c.items():
        if name not in ('key_e', 'btn_a'):      # eingebrannte Tasten wären nach Umbelegung falsch (W-19)
            sheet.add('icons/marker_' + name, surf)
    for kind in game.ACTOR_MARKER_LABELS:
        surf = canvas(33, 33)
        if game.draw_actor_marker(surf, 16, 16, kind) is None:
            raise ExportError('Figurenzeichen %s unbekannt' % kind)
        sheet.add('icons/actor_' + kind, surf, anchor=(16, 16))
    for filled, name in ((True, 'on'), (False, 'off')):
        sheet.add('icons/wanted_star_' + name, t['events']._star(filled))
    star = canvas(21, 21)
    t['ui']._star(star, 10, 10, 9, (255, 214, 110))
    sheet.add('icons/star_gold', star, anchor=(10, 10))


def export_ui(sheet, t):
    SC, ui, corner = t['SC'], t['ui'], (0, 0)
    for (brother, cls), surf in SC._portraits.items():
        sheet.add('ui/portrait_%s_%s' % (brother, cls), surf, anchor=corner)
    sheet.add('ui/logo', SC._misc['logo'], SC._misc['logo_glow'])
    for name, color in (('first', (80, 230, 255)), ('second', (255, 90, 220))):
        for big in (False, True):
            for pad in (False, True):
                key = 'ui/crosshair_%s_%s%s' % ('gamepad' if pad else 'mouse', name, '_big' if big else '')
                sheet.add(key, t['game']._cross_sprite(color, big, pad))
    for suffix, lit in (('', 0.32), ('_lit', 1.0)):
        sky = ui.Skyline(7, lit)
        for name, layer in zip(('far', 'middle', 'near'), sky.layers):
            add_row(sheet, 'ui/skyline_%s%s' % (name, suffix), layer)
    add_row(sheet, 'ui/skyline_front', sky.fg)
    tower = with_halo(sky.tower, sky.tower_g)
    width, height = tower.get_size()
    sheet.add('ui/skyline_tower_top', tower.subsurface((0, 0, width, TOWER_CUT)), anchor=(-TOWER_AT[0], -TOWER_AT[1]))
    sheet.add('ui/skyline_tower', tower.subsurface((0, TOWER_CUT, width, height - TOWER_CUT)),
              anchor=(-TOWER_AT[0], -TOWER_AT[1] - TOWER_CUT))
    sheet.add('ui/skyline_sky', sky.sky, anchor=corner)
    sheet.add('ui/skyline_dawn', sky.dawn, anchor=corner)
    sheet.add('ui/skyline_dawn_light', sky.dawn_glow, anchor=corner, additive=True)


def with_halo(surf, glow):
    """Farbbild samt weichem Schein der hellen Fenster und Schilder: Menüs haben weder Leuchtebene noch Bloom."""
    light = pygame.Surface(glow.get_size(), 0, 32)
    light.blit(glow, (0, 0))
    halo = sum(pygame.surfarray.array3d(pygame.transform.gaussian_blur(light, radius)) * strength for radius, strength in HALO)
    alpha = pygame.surfarray.array_alpha(surf)[..., None] / 255.0
    color = np.clip(pygame.surfarray.array3d(surf) * alpha + halo, 0, 255)
    cover = np.maximum(alpha * 255, color.max(axis=2, keepdims=True))
    out = canvas(*surf.get_size())
    rgb = np.rint(np.divide(color * 255, cover, out=np.zeros_like(color), where=cover > 0)).astype(np.uint8)
    rgb[(rgb == (255, 0, 255)).all(axis=2)] = (254, 0, 254)     # Schein eines rosa Schildes, kein Platzhalter
    pygame.surfarray.blit_array(out, rgb)
    pixels = pygame.surfarray.pixels_alpha(out)
    pixels[:] = np.rint(cover[..., 0]).astype(np.uint8)
    del pixels
    return out


def add_row(sheet, key, layer):
    """Häuserreihe in Stücken: Der Rand, der beim Wandern aus dem Bild gleitet, ist in schmale Streifen geteilt.

    Der Anker nennt den Platz im Bild ohne Verschiebung (negativ, von der linken oberen Bildecke)."""
    surf = with_halo(layer.fs, layer.gs)
    width, height = surf.get_size()
    edge = 2 * layer.margin
    strips = math.ceil(edge / STRIP_WIDTH)
    left = [round(i * edge / strips) for i in range(strips)]
    cuts = left + [edge] + [width - x for x in reversed(left)]
    for i, (start, end) in enumerate(zip(cuts, cuts[1:])):
        sheet.add('%s_%02d' % (key, i), surf.subsurface((start, 0, end - start, height)), anchor=(layer.margin - start, -layer.y0))


def export_campfire(sheet, t):
    """Boden, Flammen und Sprechblasen-Zipfel der Lagerfeuerszene."""
    rest = t['ui'].RestScreen(1, [], [], [], {})
    sheet.add('ui/campfire_ground', rest.ground, anchor=(0, -rest.GROUND_Y))
    for name, color in (('red', (255, 110, 30)), ('orange', (255, 170, 50)), ('yellow', (255, 225, 120))):
        for lean, tip in (('left', 3), ('up', 7), ('right', 11)):
            flame = canvas(15, 40)
            pygame.draw.polygon(flame, color, [(2, 39), (12, 39), (tip, 0)])
            sheet.add('ui/flame_%s_%s' % (name, lean), flame, anchor=(7, 40))
    tail = canvas(19, 15)       # Rand weiß, wird eingefärbt; Füllung wie die Blase
    pygame.draw.polygon(tail, (12, 14, 26), [(0, 0), (18, 0), (9, 14)])
    pygame.draw.lines(tail, WHITE, False, [(0, 0), (9, 14), (18, 0)])
    sheet.add('ui/bubble_tail', tail, anchor=(9, 0))


# ------------------------------------------------------------------ Effekte
def export_fx(sheet, t):
    SW, D = t['SW'], t['D']
    for name in ('blood', 'scorch', 'oil', 'snow_footprint', 'shell', 'glass_shards', 'robot_parts'):
        for v in range(3 if name == 'blood' else 1):
            sheet.add('fx/decal_%s_%d' % (name, v), SW.decal(name, v))
    for i in range(3):
        sheet.add('fx/gang_tag_%d' % i, t['gangs']._tag(WHITE, i))
    sheet.add('fx/shadow', SW.shadow(128, 64))
    sheet.add('fx/light_pool', t['fx']._soft_base('pool'), additive=True)
    sheet.add('fx/light_reflection', t['fx']._soft_base('reflection'), anchor=(24, 0), additive=True)
    axis = (np.arange(256) - 127.5) / 128.0
    falloff = np.clip(1.0 - (axis[:, None] ** 2 + axis[None, :] ** 2), 0.0, 1.0) ** 2
    light = canvas(256, 256)
    light.fill((255, 255, 255, 0))
    alpha = pygame.surfarray.pixels_alpha(light)
    alpha[:] = np.rint(falloff * 255).astype(np.uint8)
    del alpha
    sheet.add('fx/light_radial', light, additive=True)
    # Geschosse: weiß zum Einfärben, Bild zeigt nach rechts, Anker = Spitze; Länge 17 px gilt für 900 px/s
    for name, width in (('small', 2), ('large', 3)):
        surf, glow = canvas(24, 8), canvas(24, 8)
        pygame.draw.line(glow, WHITE, (20, 4), (3, 4), width)
        pygame.draw.line(surf, WHITE, (20, 4), (11.5, 4), 2)
        sheet.add('fx/bullet_' + name, surf, glow, (20, 4))
    for name, radius in (('round', 6), ('saw', 6)):
        surf, glow = canvas(17, 17), canvas(17, 17)
        pygame.draw.circle(surf, (40, 40, 50), (8, 8), radius)
        pygame.draw.circle(glow, WHITE, (8, 8), radius - 2)
        if name == 'saw':
            pygame.draw.circle(surf, (210, 220, 230), (8, 8), radius, 2)
        sheet.add('fx/projectile_' + name, surf, glow, (8, 8))
    flame, ring = canvas(25, 25), canvas(129, 129)
    pygame.draw.circle(flame, (200, 120, 20), (12, 12), 12)
    pygame.draw.circle(ring, WHITE, (64, 64), 62, 4)
    sheet.add('fx/flame_puff', flame, anchor=(12, 12), additive=True)
    sheet.add('fx/ring', ring, anchor=(64, 64), additive=True)
    for size in (2, 3):
        spark = canvas(size, size)
        spark.fill(WHITE)
        sheet.add('fx/spark_%d' % size, spark, anchor=(size // 2, size // 2))
    for i, r in enumerate((9, 13, 17)):
        puff = canvas(r * 2, r * 2)
        pygame.draw.circle(puff, (220, 226, 240, 20), (r, r), r)
        pygame.draw.circle(puff, (230, 236, 248, 24), (r - 2, r - 2), int(r * 0.6))
        sheet.add('fx/steam_%d' % i, puff)
    ice, glow = canvas(32, 54), canvas(32, 54)
    pygame.draw.rect(ice, (200, 235, 255), (0, 0, 32, 54), 2, 6)
    pygame.draw.rect(glow, (50, 90, 130), (0, 0, 32, 54), 0, 6)
    sheet.add('fx/ice_block', ice, glow, (16, 52))
    for key in t['C'].MELEE_WEAPONS:        # Schwungbogen nach rechts, Anker = Drehpunkt 18 px über dem Fußpunkt
        weapon = D.WEAPONS[key]
        reach, half = weapon['reach'] + HUMAN_REACH_RADIUS, math.radians(weapon['arc']) / 2
        size = int(reach) * 2 + 9
        mid, arc = size // 2, canvas(size, size)
        points = [(mid + math.cos(a) * reach, mid + math.sin(a) * reach * 0.9) for a in (-half + i / 6 * 2 * half for i in range(7))]
        pygame.draw.lines(arc, weapon['color'], False, points, 4)
        sheet.add('fx/swing_' + key, arc, anchor=(mid, mid), additive=True)


# ------------------------------------------------------------------ Schreiben
def check_names(text, t):
    words = set(re.findall('[a-zäöüß]+', text.lower()))      # ganze Wörter, sonst schlüge "civilian" an
    for brother in t['D'].BROTHERS.values():
        if brother['name'].lower() in words:
            raise ExportError('Ein echter Vorname der Vorlage steht in Kennungen oder JSON (W-29)')


def write(sheet, target, characters, props):
    """Schreibt PNG und JSON; entfernt nur Bilder, die ein früherer Lauf dieses Skripts selbst eingetragen hat."""
    target = os.path.abspath(target)
    index = os.path.join(target, 'sprites.json')
    if os.path.isfile(index):
        with open(index, encoding='utf-8') as f:
            for old in json.load(f)['sprites']:
                for key in (old['id'], old['id'] + '_glow') if old['glow'] else (old['id'],):
                    path = os.path.join(target, *key.split('/')) + '.png'
                    if key not in sheet.images and os.path.isfile(path):
                        os.remove(path)
    for key, surf in sheet.images.items():
        path = os.path.join(target, *key.split('/')) + '.png'
        os.makedirs(os.path.dirname(path), exist_ok=True)
        pygame.image.save(surf, path)
    meta = {'pixelsPerTile': TILE, 'wallHeightPx': WALL_H, 'wallTopOffsetY': -WALL_H, 'wallFaceOffsetY': TILE - WALL_H,
            'wallTopBits': {'north': 8, 'east': 4, 'south': 2, 'west': 1}, 'districts': list(DISTRICTS)}

    def lines(items):
        return ',\n'.join('    ' + item for item in items)
    dump = lambda value: json.dumps(value, ensure_ascii=False)
    text = '{\n  "tiles": %s,\n  "characters": {\n%s\n  },\n  "props": {\n%s\n  },\n  "sprites": [\n%s\n  ]\n}\n' % (
        dump(meta), lines('%s: %s' % (dump(k), dump(v)) for k, v in characters.items()),
        lines('%s: %s' % (dump(k), dump(v)) for k, v in props.items()),
        lines(dump(e) for e in sorted(sheet.entries, key=lambda e: e['id'])))
    json.loads(text)
    with open(index, 'w', encoding='utf-8', newline='\n') as f:
        f.write(text)
    return text


def verify(target, sheet):
    """Vergleicht Platte und Index: jedes PNG genau einmal, jede Größe wie eingetragen."""
    found, total = set(), 0
    for folder, _, files in os.walk(target):
        for name in files:
            if name.endswith('.png'):
                path = os.path.join(folder, name)
                found.add(os.path.relpath(path, target).replace(os.sep, '/')[:-4])
                total += os.path.getsize(path)
    with open(os.path.join(target, 'sprites.json'), encoding='utf-8') as f:
        sprites = json.load(f)['sprites']
    listed = [k for e in sprites for k in ((e['id'], e['id'] + '_glow') if e['glow'] else (e['id'],))]
    if len(listed) != len(set(listed)) or set(listed) != found:
        raise ExportError('Index und PNG passen nicht zusammen: %s' % sorted(set(listed) ^ found)[:5])
    for e in sprites:
        if pygame.image.load(os.path.join(target, e['id'] + '.png')).get_size() != (e['width'], e['height']):
            raise ExportError('%s: Größe auf der Platte falsch' % e['id'])
    return total


def main():
    if len(sys.argv) != 3:
        raise ExportError('Aufruf: python -I export_bilder.py <VORLAGE> <ZIELORDNER>')
    start = time.time()
    t = load_template(sys.argv[1])
    sheet = Sheet()
    characters = export_chars(sheet, t)
    export_tiles(sheet, t)
    props = export_props(sheet, t)
    export_weapons_and_icons(sheet, t)
    export_ui(sheet, t)
    export_campfire(sheet, t)
    export_fx(sheet, t)
    check_names('\n'.join(sheet.images) + json.dumps([characters, props]), t)
    write(sheet, sys.argv[2], characters, props)
    total = verify(os.path.abspath(sys.argv[2]), sheet)
    groups = {}
    for key in sheet.images:
        row = groups.setdefault(key.split('/')[0], [0, 0])
        row[key.endswith('_glow')] += 1
    for name, (plain, glow) in sorted(groups.items()):
        print('%-8s %5d Bilder + %4d Leuchtebenen' % (name, plain, glow))
    print('BILDER OK: %d PNG, %.2f MB, %.1f s' % (len(sheet.images), total / 1e6, time.time() - start))


if __name__ == '__main__':
    try:
        main()
    except ExportError as error:
        print('ABBRUCH:', error)
        sys.exit(1)
