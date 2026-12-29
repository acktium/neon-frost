"""NEON FROST - tile world: collision, destruction, doors, line of sight, pathfinding, layered rendering."""
import heapq
import math
import random
import pygame
import const as C
import gfx

T = C.TILE
SOLID = frozenset(C.SOLID_TILES)
TALL = frozenset(C.TALL_TILES)
DOORS = frozenset((C.T_DOOR, C.T_DOOR_LOCKED, C.T_DOOR_OPEN))
OPAQUE = frozenset((C.T_VOID, C.T_WALL, C.T_WALL_STEEL, C.T_DOOR, C.T_DOOR_LOCKED))
TILE_HP = {C.T_WALL: 70, C.T_WINDOW: 6, C.T_DOOR: 45, C.T_DOOR_LOCKED: 90}
NONBLOCK_PROPS = frozenset(('elevator', 'gift'))    # flat/soft props; thin props get small footprints in game.Prop
EPS = 1e-6


def rect_closest(x, y, rect):
    """Closest point in an axis-aligned rect (x, y, w, h) to a point."""
    rx, ry, rw, rh = rect
    return min(max(x, rx), rx + rw), min(max(y, ry), ry + rh)


def rect_dist(x, y, rect):
    cx, cy = rect_closest(x, y, rect)
    return math.hypot(x - cx, y - cy)


def circle_rect_overlap(x, y, r, rect):
    return rect_dist(x, y, rect) < r - EPS


def segment_rect_hit(x0, y0, x1, y1, rect, pad=0.0):
    """Earliest segment/rect contact as (t, nx, ny), or None.

    Grazing an edge/corner does not count as entering the rect.  A segment
    starting inside returns t=0 with the normal of the nearest face.
    """
    rx, ry, rw, rh = rect
    rx -= pad; ry -= pad
    xhi, yhi = rx + rw + pad * 2, ry + rh + pad * 2
    dx, dy = x1 - x0, y1 - y0
    t0, t1, nx, ny = 0.0, 1.0, 0.0, 0.0
    if abs(dx) < EPS:
        if x0 <= rx + EPS or x0 >= xhi - EPS:
            return None
    else:
        ta, tb, sign = (rx - x0) / dx, (xhi - x0) / dx, -1.0
        if ta > tb:
            ta, tb, sign = tb, ta, 1.0
        if ta > t0:
            t0, nx, ny = ta, sign, 0.0
        if tb < t1:
            t1 = tb
        if t0 >= t1 - EPS:
            return None
    if abs(dy) < EPS:
        if y0 <= ry + EPS or y0 >= yhi - EPS:
            return None
    else:
        ta, tb, sign = (ry - y0) / dy, (yhi - y0) / dy, -1.0
        if ta > tb:
            ta, tb, sign = tb, ta, 1.0
        if ta > t0:
            t0, nx, ny = ta, 0.0, sign
        if tb < t1:
            t1 = tb
        if t0 >= t1 - EPS:
            return None
    if t1 <= EPS or t0 >= 1.0 - EPS:
        return None
    if t0 <= EPS:
        faces = ((x0 - rx, -1.0, 0.0), (xhi - x0, 1.0, 0.0),
                 (y0 - ry, 0.0, -1.0), (yhi - y0, 0.0, 1.0))
        _d, nx, ny = min(faces)
        return 0.0, nx, ny
    return t0, nx, ny


def segment_ellipse_hit(x0, y0, x1, y1, cx, cy, rx, ry):
    """Earliest t where a segment enters an axis-aligned ellipse, or None."""
    if rx <= 0 or ry <= 0:
        return None
    ax, ay = (x0 - cx) / rx, (y0 - cy) / ry
    dx, dy = (x1 - x0) / rx, (y1 - y0) / ry
    a = dx * dx + dy * dy
    if a < EPS:
        return 0.0 if ax * ax + ay * ay < 1.0 else None
    b = 2.0 * (ax * dx + ay * dy)
    c = ax * ax + ay * ay - 1.0
    disc = b * b - 4.0 * a * c
    if disc <= EPS:
        return None
    root = math.sqrt(disc)
    t = (-b - root) / (2.0 * a)
    if t < 0.0:
        t = 0.0 if c < 0.0 else (-b + root) / (2.0 * a)
    return t if 0.0 <= t < 1.0 else None


def _segment_intersects(a, b, c, d):
    def orient(p, q, r):
        return (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])
    o1, o2, o3, o4 = orient(a, b, c), orient(a, b, d), orient(c, d, a), orient(c, d, b)
    return ((o1 > EPS) != (o2 > EPS) and (o3 > EPS) != (o4 > EPS)
            and abs(o1) > EPS and abs(o2) > EPS and abs(o3) > EPS and abs(o4) > EPS)


def sector_hits_circle(ox, oy, ang, reach, half, cx, cy, r):
    dx, dy = cx - ox, cy - oy
    d = math.hypot(dx, dy)
    if d - r > reach:
        return False
    if d <= r or d < EPS:
        return True
    da = abs((math.atan2(dy, dx) - ang + math.pi) % (2 * math.pi) - math.pi)
    return da <= half + math.asin(min(1.0, r / d))


def sector_hits_rect(ox, oy, ang, reach, half, rect):
    """Does a melee sector (arc <= 180 degrees in this game) touch a rect?"""
    rx, ry, rw, rh = rect
    if rx <= ox <= rx + rw and ry <= oy <= ry + rh:
        return True
    if rect_dist(ox, oy, rect) > reach:
        return False
    corners = ((rx, ry), (rx + rw, ry), (rx + rw, ry + rh), (rx, ry + rh))
    for cx, cy in corners:
        if sector_hits_circle(ox, oy, ang, reach, half, cx, cy, 0.0):
            return True
    cx, cy = rect_closest(ox, oy, rect)
    if sector_hits_circle(ox, oy, ang, reach, half, cx, cy, 0.0):
        return True
    edges = tuple(zip(corners, corners[1:] + corners[:1]))
    for a in (ang - half, ang + half):
        end = (ox + math.cos(a) * reach, oy + math.sin(a) * reach)
        if any(_segment_intersects((ox, oy), end, e0, e1) for e0, e1 in edges):
            return True
    for (ex0, ey0), (ex1, ey1) in edges:
        t = segment_ellipse_hit(ex0, ey0, ex1, ey1, ox, oy, reach, reach)
        if t is not None:
            px, py = ex0 + (ex1 - ex0) * t, ey0 + (ey1 - ey0) * t
            if sector_hits_circle(ox, oy, ang, reach + EPS, half, px, py, 0.0):
                return True
    return False
MINI_COL = {C.T_STREET: (40, 44, 58), C.T_SIDEWALK: (66, 70, 86), C.T_SNOW: (130, 140, 160), C.T_ICE: (110, 150, 180),
            C.T_WALL: (170, 170, 200), C.T_WALL_STEEL: (120, 130, 170), C.T_WINDOW: (120, 210, 240), C.T_DOOR: (90, 230, 120),
            C.T_DOOR_LOCKED: (240, 90, 90), C.T_DOOR_OPEN: (60, 150, 90), C.T_RUBBLE: (90, 80, 70), C.T_VOID: (18, 22, 36)}


_VOID_CACHE = {}


def _void_tile(look, x, y):
    """one of 8 cached 48x48 tiles per look ('roof', 'water', 'sky'); dark on purpose: nobody can walk there"""
    v = (x * 7 + y * 13 + (x * y) % 5) % 8
    key = (look, v)
    s = _VOID_CACHE.get(key)
    if s is not None:
        return s
    rnd = random.Random(hash(key) & 0xffff)
    s = pygame.Surface((T, T))
    if look == 'water':
        s.fill((12, 26, 46))
        for _ in range(5):
            wx, wy, wl = rnd.randrange(T), rnd.randrange(4, T - 2), rnd.randrange(5, 14)
            pygame.draw.line(s, (16, 34, 56), (wx, wy), (wx + wl, wy))
        if v in (2, 5):                                   # drifting ice floe
            cx, cy = rnd.randrange(14, 34), rnd.randrange(14, 34)
            pts = [(cx + math.cos(a) * rnd.randrange(6, 12), cy + math.sin(a) * rnd.randrange(4, 9))
                   for a in (0.0, 1.1, 2.2, 3.3, 4.4, 5.4)]
            pygame.draw.polygon(s, (58, 84, 108), pts)
            pygame.draw.polygon(s, (92, 122, 146), pts, 1)
    elif look == 'sky':
        s.fill((8, 10, 24))
        for _ in range(3):
            s.set_at((rnd.randrange(T), rnd.randrange(T)), rnd.choice(((90, 100, 140), (140, 150, 190), (60, 70, 110))))
        if v in (1, 4, 6):                                # lights of the city far below
            for _ in range(rnd.randrange(2, 5)):
                px, py = rnd.randrange(2, T - 4), rnd.randrange(2, T - 4)
                pygame.draw.rect(s, rnd.choice(((70, 40, 80), (30, 60, 90), (90, 60, 30))), (px, py, 2, 1))
    else:
        s.fill((24, 28, 42))
        pygame.draw.line(s, (38, 44, 64), (0, 0), (T - 1, 0))
        pygame.draw.line(s, (14, 16, 26), (0, T - 1), (T - 1, T - 1))
        for _ in range(4):  # lit windows of the city mass below
            pygame.draw.rect(s, rnd.choice(((150, 110, 60), (70, 130, 160), (150, 80, 120))), (rnd.randrange(3, T - 6), rnd.randrange(3, T - 5), 3, 2))
        if v in (0, 3, 6):
            pygame.draw.line(s, (38, 44, 64), (0, 0), (0, T - 1))
        if v in (1, 5):                                   # roof vent
            px, py = rnd.randrange(6, 22), rnd.randrange(6, 22)
            pygame.draw.rect(s, (40, 44, 62), (px, py, 18, 14))
            pygame.draw.rect(s, (18, 20, 32), (px + 3, py + 3, 12, 8))
        elif v == 2:                                      # snow patch
            pygame.draw.ellipse(s, (52, 60, 82), (rnd.randrange(4, 14), rnd.randrange(8, 20), 26, 12))
        elif v == 7:
            pygame.draw.line(s, (22, 22, 32), (rnd.randrange(8, 40), 0), (rnd.randrange(8, 40), T - 1))
    _VOID_CACHE[key] = s
    return s


class World:
    def __init__(self, level):
        self.level = level
        self.w, self.h = level['w'], level['h']
        self.tiles = [list(r) for r in level['tiles']]
        self.hp = [[TILE_HP.get(t, 0) for t in row] for row in self.tiles]
        self.block = [[0] * self.w for _ in range(self.h)]      # coarse AI occupancy per tile
        self.prop_rects = {}       # cell -> [(owner, footprint rect)] for exact physics
        self.prop_blocks = {}      # id(owner) -> (owner, rect, primary cells)
        self._nav_cache = {}       # (flying, locked) -> {tile: candidate points}, locally invalidated
        self.pw, self.ph = self.w * T, self.h * T
        self.door_timer = {}          # (x, y) -> seconds until auto close
        self.door_orig = {}
        self.rooms = level.get('rooms', [])
        self.room_at = {}
        for r in self.rooms:
            x, y, w, h = r['rect']
            for yy in range(y, y + h):
                for xx in range(x, x + w):
                    self.room_at[(xx, yy)] = r
        try:                          # area D: every district has its own tile set
            gfx.set_district(level.get('district', 0))
        except Exception:
            pass
        self.floor_surf = pygame.Surface((self.pw, self.ph))
        for y in range(self.h):
            for x in range(self.w):
                self._draw_floor_tile(x, y)
        self.strips = [None] * self.h
        for y in range(self.h):
            self._build_strip(y)
        self.mini = pygame.Surface((self.w * 2, self.h * 2))
        self.mini_dirty = True
        self.changed = []             # tiles destroyed this frame (for game effects)

    # ------------------------------------------------------------ tile queries
    def tile(self, tx, ty):
        if 0 <= tx < self.w and 0 <= ty < self.h:
            return self.tiles[ty][tx]
        return C.T_VOID

    def solid(self, tx, ty):
        return self.tile(tx, ty) in SOLID

    def solid_px(self, x, y):
        return self.tile(int(x // T), int(y // T)) in SOLID

    def blocked(self, tx, ty):
        """solid tile or blocking prop"""
        if not (0 <= tx < self.w and 0 <= ty < self.h):
            return True
        return self.tiles[ty][tx] in SOLID or self.block[ty][tx] > 0

    def walk_ai(self, tx, ty):
        if not (0 <= tx < self.w and 0 <= ty < self.h):
            return False
        t = self.tiles[ty][tx]
        return (t not in SOLID or t in DOORS) and self.block[ty][tx] == 0

    def room_px(self, x, y):
        return self.room_at.get((int(x // T), int(y // T)))

    def restricted_px(self, x, y):
        r = self.room_px(x, y)
        return bool(r and r.get('restricted'))

    def outdoor_px(self, x, y):
        return self.tile(int(x // T), int(y // T)) in C.OUTDOOR_TILES

    # ------------------------------------------------------------ movement
    def add_prop_block(self, owner, rect, cells):
        """Register one exact prop footprint; `cells` stay coarse AI blockers."""
        self.remove_prop_block(owner)
        cells = tuple(c for c in cells if 0 <= c[0] < self.w and 0 <= c[1] < self.h)
        if rect is None or not cells:
            return False
        rect = tuple(float(v) for v in rect)
        self.prop_blocks[id(owner)] = (owner, rect, cells)
        self._nav_invalidate(rect[0] + rect[2] / 2, rect[1] + rect[3] / 2,
                             42.0 + math.hypot(rect[2], rect[3]) / 2)
        for tx, ty in cells:
            self.block[ty][tx] += 1
        x0, x1 = int(rect[0] // T), int((rect[0] + rect[2] - EPS) // T)
        y0, y1 = int(rect[1] // T), int((rect[1] + rect[3] - EPS) // T)
        for ty in range(max(0, y0), min(self.h - 1, y1) + 1):
            for tx in range(max(0, x0), min(self.w - 1, x1) + 1):
                self.prop_rects.setdefault((tx, ty), []).append((owner, rect))
        return True

    def remove_prop_block(self, owner):
        old = self.prop_blocks.pop(id(owner), None)
        if old is None:
            return False
        _owner, rect, cells = old
        self._nav_invalidate(rect[0] + rect[2] / 2, rect[1] + rect[3] / 2,
                             42.0 + math.hypot(rect[2], rect[3]) / 2)
        for tx, ty in cells:
            self.block[ty][tx] = max(0, self.block[ty][tx] - 1)
        x0, x1 = int(rect[0] // T), int((rect[0] + rect[2] - EPS) // T)
        y0, y1 = int(rect[1] // T), int((rect[1] + rect[3] - EPS) // T)
        for ty in range(max(0, y0), min(self.h - 1, y1) + 1):
            for tx in range(max(0, x0), min(self.w - 1, x1) + 1):
                lst = self.prop_rects.get((tx, ty))
                if lst:
                    lst[:] = [(o, r) for o, r in lst if o is not owner]
                    if not lst:
                        del self.prop_rects[(tx, ty)]
        return True

    def _prop_rects_near(self, x0, y0, x1, y1):
        seen, out = set(), []
        tx0, tx1 = int(min(x0, x1) // T), int(max(x0, x1) // T)
        ty0, ty1 = int(min(y0, y1) // T), int(max(y0, y1) // T)
        for ty in range(max(0, ty0), min(self.h - 1, ty1) + 1):
            for tx in range(max(0, tx0), min(self.w - 1, tx1) + 1):
                for owner, rect in self.prop_rects.get((tx, ty), ()):
                    if id(owner) not in seen:
                        seen.add(id(owner)); out.append((owner, rect))
        return out

    def prop_hits_segment(self, x0, y0, x1, y1, pad=0.0):
        """Sorted exact footprint contacts: [(t, owner, nx, ny), ...]."""
        out = []
        for owner, rect in self._prop_rects_near(x0 - pad, y0 - pad, x1 + pad, y1 + pad):
            hit = segment_rect_hit(x0, y0, x1, y1, rect, pad)
            if hit is not None:
                out.append((hit[0], owner, hit[1], hit[2]))
        out.sort(key=lambda h: h[0])
        return out

    def penetration(self, x, y, r, flying=False):
        """How deeply a circular actor overlaps walls/props (0 = free)."""
        pen = max(r - x, x - (self.pw - r), r - y, y - (self.ph - r), 0.0)
        x0, x1 = int((x - r) // T), int((x + r) // T)
        y0, y1 = int((y - r) // T), int((y + r) // T)
        for ty in range(y0, y1 + 1):
            for tx in range(x0, x1 + 1):
                if not (0 <= tx < self.w and 0 <= ty < self.h):
                    pen = max(pen, r)
                elif self.tiles[ty][tx] in SOLID:
                    pen = max(pen, r - rect_dist(x, y, (tx * T, ty * T, T, T)))
        if not flying:
            for _owner, rect in self._prop_rects_near(x - r, y - r, x + r, y + r):
                pen = max(pen, r - rect_dist(x, y, rect))
        return max(0.0, pen)

    def box_free(self, x, y, r, flying=False):
        # Name kept for callers; the actor is a circle, not a square.  This
        # lets shoulders slide around corners instead of catching on air.
        return self.penetration(x, y, r, flying) <= EPS

    def move(self, x, y, dx, dy, r, flying=False):
        """Axis-separated circular movement. Returns (x, y, hit_x, hit_y).

        Substeps are smaller than the actor radius, so dashes/knockback do
        not tunnel through thin footprints.  If a dynamic prop spawned on an
        actor, moves that do not deepen the overlap stay legal: the actor can
        always walk back out instead of being permanently stuck.
        """
        hx = hy = False
        step = max(3.0, min(8.0, r * 0.65))
        steps = max(1, int(math.ceil(max(abs(dx), abs(dy)) / step)))
        sx, sy = dx / steps, dy / steps
        for _ in range(steps):
            if sx:
                pen = self.penetration(x, y, r, flying)
                if self.penetration(x + sx, y, r, flying) <= max(EPS, pen + EPS):
                    x += sx
                else:
                    hx = True
            if sy:
                pen = self.penetration(x, y, r, flying)
                if self.penetration(x, y + sy, r, flying) <= max(EPS, pen + EPS):
                    y += sy
                else:
                    hy = True
        return x, y, hx, hy

    def free_spot_near(self, x, y, r=12, rng=None):
        if self.box_free(x, y, r):
            return x, y
        phase = rng.random() * math.tau if rng is not None else 0.0
        for rad in range(8, T * 8 + 1, 8):
            for i in range(24):
                a = phase + i * math.tau / 24
                nx, ny = x + math.cos(a) * rad, y + math.sin(a) * rad
                if self.box_free(nx, ny, r):
                    return nx, ny
        return x, y

    # ------------------------------------------------------------ sight
    def _segment_tiles(self, x0, y0, x1, y1):
        """Grid traversal: (tx, ty, t_enter, t_exit) for every crossed tile."""
        dx, dy = x1 - x0, y1 - y0
        tx, ty = int(x0 // T), int(y0 // T)
        step_x = 1 if dx > EPS else -1 if dx < -EPS else 0
        step_y = 1 if dy > EPS else -1 if dy < -EPS else 0
        def first_t(start, delta, tile):
            if not delta:
                return math.inf
            boundary = (tile + (1 if delta > 0 else 0)) * T
            return (boundary - start) / delta
        t_max_x, t_max_y = first_t(x0, dx, tx), first_t(y0, dy, ty)
        t_dx = abs(T / dx) if dx else math.inf
        t_dy = abs(T / dy) if dy else math.inf
        t = 0.0
        for _ in range(self.w + self.h + 4):
            t_next = min(t_max_x, t_max_y, 1.0)
            yield tx, ty, t, t_next
            if t_next >= 1.0 - EPS:
                return
            if t_max_x < t_max_y - EPS:
                tx += step_x; t = t_max_x; t_max_x += t_dx
            elif t_max_y < t_max_x - EPS:
                ty += step_y; t = t_max_y; t_max_y += t_dy
            else:
                # Exact corner: enter the diagonal tile only.  The two side
                # tiles are merely grazed and must not block sight/bullets.
                tx += step_x; ty += step_y; t = t_max_x
                t_max_x += t_dx; t_max_y += t_dy

    def segment_tile_hits(self, x0, y0, x1, y1, tiles=SOLID, pad=0.0):
        """Sorted exact tile contacts: [(t, tx, ty, tile, nx, ny), ...]."""
        out = []
        dx, dy = x1 - x0, y1 - y0
        cells = {(tx, ty) for tx, ty, _a, _b in self._segment_tiles(x0, y0, x1, y1)}
        if pad:
            cells |= {(tx + dx, ty + dy) for tx, ty in list(cells) for dx in (-1, 0, 1) for dy in (-1, 0, 1)}
        for tx, ty in cells:
            tile = self.tile(tx, ty)
            if tile not in tiles:
                continue
            hit = segment_rect_hit(x0, y0, x1, y1, (tx * T, ty * T, T, T), pad)
            if hit is not None:
                out.append((hit[0], tx, ty, tile, hit[1], hit[2]))
        out.sort(key=lambda h: h[0])
        return out

    def los(self, x0, y0, x1, y1, glass_blocks=False):
        if math.hypot(x1 - x0, y1 - y0) < 1:
            return True
        blockers = OPAQUE | ({C.T_WINDOW} if glass_blocks else frozenset())
        return not self.segment_tile_hits(x0, y0, x1, y1, blockers)

    def raycast(self, x, y, ang, maxd, step=8):
        """First solid tile hit along a ray -> (hx, hy, tx, ty or None)."""
        x1, y1 = x + math.cos(ang) * maxd, y + math.sin(ang) * maxd
        hits = self.segment_tile_hits(x, y, x1, y1, SOLID)
        if not hits:
            return x1, y1, None, None
        t, tx, ty, _tile, _nx, _ny = hits[0]
        return x + (x1 - x) * t, y + (y1 - y) * t, tx, ty

    # ------------------------------------------------------------ navigation
    # Tile A* for topology, exact circle geometry for every step.  The old
    # coarse grid treated a 10px lamp as a whole blocked tile, routed every
    # actor through locked doors, and returned nothing for a goal in a wall.

    def _door_passable(self, t, locked):
        return t in (C.T_DOOR, C.T_DOOR_OPEN) or (locked and t == C.T_DOOR_LOCKED)

    def clearance(self, x, y, cap=42.0, flying=False, locked=False):
        """Distance to the nearest wall / prop footprint, capped at `cap`.

        Doors this actor may open do not count; a locked door counts unless
        `locked` (corp/law staff).  Flying actors ignore prop footprints.
        """
        d = min(x, y, self.pw - x, self.ph - y, cap)
        if d <= 0:
            return max(0.0, d)
        d2 = cap * cap
        tx0, tx1 = int((x - cap) // T), int((x + cap) // T)
        ty0, ty1 = int((y - cap) // T), int((y + cap) // T)
        for ty in range(max(0, ty0), min(self.h - 1, ty1) + 1):
            row = self.tiles[ty]
            ry = ty * T
            dy = ry - y if y < ry else (y - ry - T if y > ry + T else 0.0)
            if dy * dy >= d2:
                continue
            for tx in range(max(0, tx0), min(self.w - 1, tx1) + 1):
                t = row[tx]
                if t in SOLID and not self._door_passable(t, locked):
                    rx = tx * T
                    dx = rx - x if x < rx else (x - rx - T if x > rx + T else 0.0)
                    dd = dx * dx + dy * dy
                    if dd < d2:
                        d2 = dd
                        if d2 <= 0:
                            return 0.0
        if not flying and self.prop_rects:
            seen = set()
            for ty in range(max(0, ty0), min(self.h - 1, ty1) + 1):
                for tx in range(max(0, tx0), min(self.w - 1, tx1) + 1):
                    for owner, rect in self.prop_rects.get((tx, ty), ()):
                        if id(owner) in seen:
                            continue
                        seen.add(id(owner))
                        rx, ry, rw, rh = rect
                        dx = rx - x if x < rx else (x - rx - rw if x > rx + rw else 0.0)
                        dy = ry - y if y < ry else (y - ry - rh if y > ry + rh else 0.0)
                        dd = dx * dx + dy * dy
                        if dd < d2:
                            d2 = dd
                            if d2 <= 0:
                                return 0.0
        return min(d, math.sqrt(d2))

    def segment_clear(self, x0, y0, x1, y1, radius, flying=False, locked=False):
        """True when a circle of `radius` swept along the segment touches
        no wall and no prop footprint.  Grazing at exactly radius is free."""
        if min(x0, x1) < radius - 0.01 or max(x0, x1) > self.pw - radius + 0.01:
            return False
        if min(y0, y1) < radius - 0.01 or max(y0, y1) > self.ph - radius + 0.01:
            return False
        if abs(x1 - x0) + abs(y1 - y0) > 160.0:
            cells = set()
            for tx, ty, _a, _b in self._segment_tiles(x0, y0, x1, y1):
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        cells.add((tx + dx, ty + dy))
        else:
            tx0 = int((min(x0, x1) - radius) // T)
            tx1 = int((max(x0, x1) + radius) // T)
            ty0 = int((min(y0, y1) - radius) // T)
            ty1 = int((max(y0, y1) + radius) // T)
            cells = [(tx, ty) for ty in range(ty0, ty1 + 1) for tx in range(tx0, tx1 + 1)]
        seen = set()
        for tx, ty in cells:
            if 0 <= tx < self.w and 0 <= ty < self.h:
                t = self.tiles[ty][tx]
                if t in SOLID and not self._door_passable(t, locked):
                    if segment_rect_hit(x0, y0, x1, y1, (tx * T, ty * T, T, T), radius):
                        return False
            if not flying:
                for owner, rect in self.prop_rects.get((tx, ty), ()):
                    if id(owner) in seen:
                        continue
                    seen.add(id(owner))
                    if segment_rect_hit(x0, y0, x1, y1, rect, radius):
                        return False
        return True

    def _nav_invalidate(self, x, y, r):
        """Forget cached candidate points near a changed tile/prop only; a
        door opening must not wipe the whole map's cache."""
        if not self._nav_cache:
            return
        tx0, tx1 = int((x - r) // T), int((x + r) // T)
        ty0, ty1 = int((y - r) // T), int((y + r) // T)
        for cache in self._nav_cache.values():
            for ty in range(ty0, ty1 + 1):
                for tx in range(tx0, tx1 + 1):
                    cache.pop((tx, ty), None)

    def _tile_candidates(self, tx, ty, flying, locked, quadrants=False, cache=None):
        """Free-standing points in a tile: centre first, then quadrants.

        A tile whose centre is covered by a prop footprint can still have a
        usable quadrant beside it -- that gap is a real route for a circle,
        even though the old coarse AI grid called the whole tile blocked.
        Entries are [points, quadrants_done]; points carry their clearance
        so any actor radius can filter them.
        """
        if cache is None:
            cache = self._nav_cache.setdefault((bool(flying), bool(locked)), {})
        ent = cache.get((tx, ty))
        if ent is None:
            cx, cy = tx * T + T / 2, ty * T + T / 2
            ent = [[(cx, cy, self.clearance(cx, cy, 42.0, flying, locked))], False]
            cache[(tx, ty)] = ent
        if quadrants and not ent[1]:
            ent[1] = True
            quad = []
            for ox, oy in ((12, 12), (36, 12), (12, 36), (36, 36),
                           (24, 10), (24, 38), (10, 24), (38, 24)):
                px, py = tx * T + ox, ty * T + oy
                quad.append((px, py, self.clearance(px, py, 42.0, flying, locked)))
            quad.sort(key=lambda p: -p[2])
            ent[0].extend(quad)
        return ent[0]

    def _smooth_path(self, pts, radius, flying, locked):
        """String-pulling: furthest reachable waypoint wins, so actors walk
        straight lines instead of tile-centre zigzags."""
        if len(pts) <= 2:
            return pts
        out = [pts[0]]
        i = 0
        while i < len(pts) - 1:
            j = min(len(pts) - 1, i + 18)
            while j > i + 1:
                dx, dy = pts[j][0] - pts[i][0], pts[j][1] - pts[i][1]
                if dx * dx + dy * dy <= 460.0 ** 2 and self.segment_clear(
                        pts[i][0], pts[i][1], pts[j][0], pts[j][1], radius, flying, locked):
                    break
                j -= 1
            out.append(pts[j])
            i = j
        return out

    def path(self, sx, sy, gx, gy, limit=900, radius=11.0, flying=False, locked=False):
        """Route for a circular actor -> smoothed [(x, y), ...] or None.

        Tile A* for topology, exact geometry for every step: a tile node is
        a point where this actor's circle fits (centre, or a quadrant beside
        a prop footprint -- tight tiles get quadrant states so a narrow gap
        can be threaded), edges are swept circles, locked doors only count
        for actors who may open them (`locked`), and the result is
        string-pulled.  An unreachable goal yields a best-effort partial
        route to the closest reachable point instead of standing still.
        """
        radius = max(1.0, float(radius))
        r_free = radius - 0.01
        start_dist = math.hypot(gx - sx, gy - sy)
        if start_dist < 1.0:
            return [(gx, gy)]
        start_clear = self.clearance(sx, sy, 42.0, flying, locked)
        goal_free = self.clearance(gx, gy, 42.0, flying, locked) >= r_free
        if goal_free and start_dist <= 640.0 and self.segment_clear(
                sx, sy, gx, gy, radius, flying, locked):
            return [(gx, gy)]
        tiles, W, H = self.tiles, self.w, self.h
        segment_clear = self.segment_clear
        cache = self._nav_cache.setdefault((bool(flying), bool(locked)), {})
        safe = math.sqrt(radius * radius + (T / 2) ** 2)   # edge cannot clip above this

        def tile_open(tx, ty):
            if not (0 <= tx < W and 0 <= ty < H):
                return False
            t = tiles[ty][tx]
            return t not in SOLID or self._door_passable(t, locked)

        def entry_point(tx, ty, fx, fy, clear_a, escape=False):
            """First candidate (x, y, clearance, index) in a tile reachable
            from (fx, fy); centre first, quadrants when centre fails."""
            pts = self._tile_candidates(tx, ty, flying, locked, cache=cache)
            has_free = False
            for stage in (0, 1):
                if stage:
                    pts = self._tile_candidates(tx, ty, flying, locked,
                                                quadrants=True, cache=cache)
                    pts = list(enumerate(pts))[1:]
                else:
                    pts = [(0, pts[0])]
                for idx, (px, py, clear_b) in pts:
                    if clear_b < r_free:
                        continue
                    has_free = True
                    if escape or min(clear_a, clear_b) >= safe or segment_clear(
                            fx, fy, px, py, radius, flying, locked):
                        return px, py, clear_b, idx
            return 'blocked' if has_free else None

        goal_tiles = set()
        if not goal_free:
            gtx, gty = int(gx // T), int(gy // T)
            for ty in range(gty - 2, gty + 3):
                for tx in range(gtx - 2, gtx + 3):
                    if tile_open(tx, ty) and any(
                            c >= r_free for _x, _y, c in
                            self._tile_candidates(tx, ty, flying, locked,
                                                  quadrants=True, cache=cache)):
                        goal_tiles.add(ty * W + tx)

        if radius > 20.0:
            limit = min(limit, 350)   # bosses: arena-direct usually; no map-wide search
        START, GOAL = -1, -2
        openh = [((abs(gx - sx) + abs(gy - sy)) * 1.15, 0.0, 0, START)]
        came = {START: None}
        cost = {START: 0.0}
        point = {START: (sx, sy, start_clear)}
        closed = set()
        centre_cost = {}           # tile -> best cost reaching its centre state
        cnt = expansions = 0
        best, best_dist = START, start_dist
        target = None
        while openh:
            _f, gcost, _c, cur = heapq.heappop(openh)
            if cur in closed or gcost > cost.get(cur, 1e18) + 1e-6:
                continue
            closed.add(cur)
            if cur == GOAL or (cur >= 0 and cur // 9 in goal_tiles):
                target = cur
                break
            expansions += 1
            if expansions > limit:
                break
            cx, cy, clear_a = point[cur]
            if cur != START:
                dgoal = math.hypot(gx - cx, gy - cy)
                if dgoal < best_dist:
                    best, best_dist = cur, dgoal
                ctx, cty = (cur // 9) % W, (cur // 9) // W
                cand_tiles = ((ctx + 1, cty), (ctx - 1, cty), (ctx, cty + 1), (ctx, cty - 1))
            else:
                stx, sty = int(sx // T), int(sy // T)
                cand_tiles = tuple((stx + dx, sty + dy)
                                   for dy in (-1, 0, 1) for dx in (-1, 0, 1))
            entry_failed = False
            for tx, ty in cand_tiles:
                if not tile_open(tx, ty):
                    continue
                tile_id = ty * W + tx
                if cur >= 0 and tile_id == cur // 9:
                    continue
                # cheap lower bound: reaching this tile's centre state
                # already costs less than any route through here can
                lb = gcost + max(0.0, math.hypot(tx * T + 24 - cx, ty * T + 24 - cy) - 34.0)
                if lb >= centre_cost.get(tile_id, 1e18):
                    continue
                got = entry_point(tx, ty, cx, cy, clear_a,
                                  escape=(cur == START and start_clear < r_free))
                if got is None or got == 'blocked':
                    entry_failed = entry_failed or got == 'blocked'
                    continue
                px, py, clear_b, idx = got
                nid = tile_id * 9 + idx
                if nid in closed:
                    continue
                pen = max(0.0, radius + 10.0 - clear_b) * 0.15
                t = tiles[ty][tx]
                if t == C.T_DOOR_LOCKED:
                    pen += 24.0
                elif t in (C.T_DOOR, C.T_DOOR_OPEN):
                    pen += 12.0
                nc = gcost + math.hypot(px - cx, py - cy) + pen
                if nc < cost.get(nid, 1e18) - 1e-6:
                    cost[nid] = nc
                    came[nid] = cur
                    point[nid] = (px, py, clear_b)
                    if idx == 0 and nc < centre_cost.get(tile_id, 1e18):
                        centre_cost[tile_id] = nc
                    cnt += 1
                    heapq.heappush(openh, (nc + 1.15 * (abs(gx - px) + abs(gy - py)),
                                           nc, cnt, nid))
            # Tight spot: reposition inside this tile first (quadrant states),
            # e.g. line up with the throat of a narrow gap before crossing.
            if cur >= 0 and entry_failed:
                ctx, cty = (cur // 9) % W, (cur // 9) // W
                pts = self._tile_candidates(ctx, cty, flying, locked,
                                            quadrants=True, cache=cache)
                for idx, (px, py, clear_b) in enumerate(pts):
                    if idx == cur % 9 or clear_b < r_free:
                        continue
                    nid = (cur // 9) * 9 + idx
                    if nid in closed:
                        continue
                    if not segment_clear(cx, cy, px, py, radius, flying, locked):
                        continue
                    nc = gcost + math.hypot(px - cx, py - cy)
                    if nc < cost.get(nid, 1e18) - 1e-6:
                        cost[nid] = nc
                        came[nid] = cur
                        point[nid] = (px, py, clear_b)
                        cnt += 1
                        heapq.heappush(openh, (nc + 1.15 * (abs(gx - px) + abs(gy - py)),
                                               nc, cnt, nid))
            if cur != START and goal_free and math.hypot(gx - cx, gy - cy) <= 80.0:
                if segment_clear(cx, cy, gx, gy, radius, flying, locked):
                    nc = gcost + math.hypot(gx - cx, gy - cy)
                    if nc < cost.get(GOAL, 1e18) - 1e-6:
                        cost[GOAL] = nc
                        came[GOAL] = cur
                        point[GOAL] = (gx, gy, radius)
                        cnt += 1
                        heapq.heappush(openh, (nc, nc, cnt, GOAL))
        if target is None:
            if GOAL in came:
                target = GOAL
            elif best != START and best_dist < start_dist - 48.0:
                target = best      # best effort: get as close as reachable
            else:
                return None
        pts = []
        cur = target
        while cur is not None and cur != START:
            px, py, _c = point[cur]
            pts.append((px, py))
            cur = came[cur]
        pts.reverse()
        pts = self._smooth_path([(sx, sy)] + pts, radius, flying, locked)
        return pts[1:] or [(gx, gy)]

    # ------------------------------------------------------------ destruction + doors
    def set_tile(self, tx, ty, t):
        if not (0 < tx < self.w - 1 and 0 < ty < self.h - 1):
            return
        if self.tiles[ty][tx] != t:
            self._nav_invalidate(tx * T + T / 2, ty * T + T / 2, 80.0)
        self.tiles[ty][tx] = t
        self.hp[ty][tx] = TILE_HP.get(t, 0)
        self._draw_floor_tile(tx, ty)
        if ty + 1 < self.h:
            self._draw_floor_tile(tx, ty + 1)       # contact shadow below may change
        for yy in (ty - 1, ty, ty + 1):
            if 0 <= yy < self.h:
                self._build_strip(yy, tx - 1, tx + 1)
        if not self.mini_dirty:
            col = MINI_COL.get(t, (52, 48, 62))
            self.mini.fill(col, (tx * 2, ty * 2, 2, 2))

    def damage_tile(self, tx, ty, dmg, tool=False):
        """returns the destroyed tile id or None. Locked doors only give way to real tools (tool=True) or heavy hits."""
        if not (0 < tx < self.w - 1 and 0 < ty < self.h - 1):
            return None
        t = self.tiles[ty][tx]
        if t not in TILE_HP:
            return None
        if t == C.T_DOOR_LOCKED and not tool and dmg < 55:
            return None             # bullets, fire and light melee bounce off a locked door
        self.hp[ty][tx] -= dmg
        if self.hp[ty][tx] > 0:
            return None
        if t in (C.T_DOOR, C.T_DOOR_LOCKED):
            self.door_orig.pop((tx, ty), None)
            self.door_timer.pop((tx, ty), None)
            self.set_tile(tx, ty, C.T_RUBBLE)
        else:
            self.set_tile(tx, ty, C.T_RUBBLE)
        self.changed.append((tx, ty, t))
        return t

    def open_door(self, tx, ty, unlock=False, hold=1.6):
        t = self.tile(tx, ty)
        if t == C.T_DOOR or (t == C.T_DOOR_LOCKED and unlock):
            self.door_orig[(tx, ty)] = C.T_DOOR      # once unlocked it stays unlocked
            self.set_tile(tx, ty, C.T_DOOR_OPEN)
            self.door_timer[(tx, ty)] = hold
            return True
        if t == C.T_DOOR_OPEN:
            self.door_timer[(tx, ty)] = max(self.door_timer.get((tx, ty), 0.0), hold)
        return False

    def close_door(self, tx, ty):
        # Tueren ehrlich: offene Tuer schliessen, Ursprung bleibt
        # (verriegelt geoeffnet wird wieder verriegelt).
        if self.tile(tx, ty) != C.T_DOOR_OPEN:
            return False
        self.door_timer.pop((tx, ty), None)
        self.set_tile(tx, ty, self.door_orig.get((tx, ty), C.T_DOOR))
        return True

    def update_doors(self, dt, actors_xy):
        # Gibt von selbst zugefallene Tueren zurueck (Knall melden).
        closed = []
        if not self.door_timer:
            return closed
        for key in list(self.door_timer):
            tx, ty = key
            cx, cy = tx * T + T / 2, ty * T + T / 2
            near = False
            for ax, ay in actors_xy:
                if abs(ax - cx) < T * 0.95 and abs(ay - cy) < T * 0.95:
                    near = True
                    break
            if near:
                self.door_timer[key] = max(self.door_timer[key], 1.2)
                continue
            self.door_timer[key] -= dt
            if self.door_timer[key] <= 0:
                del self.door_timer[key]
                if self.tile(tx, ty) == C.T_DOOR_OPEN:
                    self.set_tile(tx, ty, self.door_orig.get(key, C.T_DOOR))
                    closed.append(key)
        return closed

    def stamp(self, surf, x, y, alpha=None):
        """bake a decal into the floor layer (centre at x, y)"""
        try:
            if alpha is not None:
                surf = surf.copy()
                surf.set_alpha(alpha)
            self.floor_surf.blit(surf, (int(x - surf.get_width() / 2), int(y - surf.get_height() / 2)))
        except Exception:
            pass

    # ------------------------------------------------------------ rendering
    def _draw_floor_tile(self, x, y):
        t = self.tiles[y][x]
        if t in TALL:
            # floor under walls: draw something dark (visible only at edges)
            pygame.draw.rect(self.floor_surf, (14, 14, 22), (x * T, y * T, T, T))
        elif t == C.T_VOID and self.level.get('void_look'):
            # round 3: what lies outside the playable outline - roofs of the city mass, harbour water, night sky
            self.floor_surf.blit(_void_tile(self.level['void_look'], x, y), (x * T, y * T))
        else:
            img = None
            rects = self.level.get('indoor_rects')
            if rects and t in C.OUTDOOR_TILES and not any(rx <= x < rx + rw and ry <= y < ry + rh
                                                          for (rx, ry, rw, rh) in rects):
                try:                  # round 3, floor 9: the forecourt in front of the tower is real snowy outdoors
                    gfx.set_district(self.level.get('out_theme', 3))
                    img = gfx.floor(t, x, y)
                except Exception:
                    img = None
                gfx.set_district(self.level.get('district', 0))
            self.floor_surf.blit(img or gfx.floor(t, x, y), (x * T, y * T))
            # Pre-baked 2.5D light: soft AO where walls meet the floor, longer shadow to the south-east.
            # Baked once into floor_surf, so beauty costs nothing per frame and scales with the options below.
            ao = pygame.Surface((T, T), pygame.SRCALPHA)
            if self.tile(x, y - 1) in TALL:
                for i in range(24):
                    pygame.draw.line(ao, (2, 4, 16, int(128 * (1 - i / 24))), (0, i), (T, i))
            if self.tile(x - 1, y) in TALL:
                for i in range(16):
                    pygame.draw.line(ao, (2, 4, 16, int(92 * (1 - i / 16))), (i, 0), (i, T))
            if self.tile(x + 1, y) in TALL:
                for i in range(9):
                    pygame.draw.line(ao, (2, 4, 16, int(58 * (1 - i / 9))), (T - 1 - i, 0), (T - 1 - i, T))
            if self.tile(x, y + 1) in TALL:
                for i in range(8):
                    pygame.draw.line(ao, (2, 4, 16, int(52 * (1 - i / 8))), (0, T - 1 - i), (T, T - 1 - i))
            if self.tile(x - 1, y - 1) in TALL and self.tile(x, y - 1) not in TALL:
                pygame.draw.ellipse(ao, (2, 4, 16, 72), (-18, -10, 42, 28))
            self.floor_surf.blit(ao, (x * T, y * T))

    def _build_strip(self, ty, x0=None, x1=None):
        row = self.tiles[ty]
        s = self.strips[ty]
        if x0 is None or s is None:
            if not any(t in TALL for t in row):
                self.strips[ty] = None
                return
            s = pygame.Surface((self.pw, T + C.WALL_H), pygame.SRCALPHA)
            x0, x1 = 0, self.w - 1
        else:
            x0, x1 = max(0, x0), min(self.w - 1, x1)
            s.fill((0, 0, 0, 0), (x0 * T, 0, (x1 - x0 + 1) * T, T + C.WALL_H))
        for x in range(x0, x1 + 1):
            t = row[x]
            if t not in TALL:
                continue
            n = self.tile(x, ty - 1) in TALL
            so = self.tile(x, ty + 1) in TALL
            e = self.tile(x + 1, ty) in TALL
            w = self.tile(x - 1, ty) in TALL
            if not so:
                s.blit(gfx.wall_face(t, x, ty), (x * T, T))
            s.blit(gfx.wall_top(t, n, e, so, w, x, ty), (x * T, 0))
        # Pre-baked roof rim: bright north/west edge, dark south/east edge = readable height without 3D.
        for x in range(x0, x1 + 1):
            if row[x] not in TALL:
                continue
            n = self.tile(x, ty - 1) in TALL; so = self.tile(x, ty + 1) in TALL
            e = self.tile(x + 1, ty) in TALL; w = self.tile(x - 1, ty) in TALL
            px = x * T
            if not n:
                pygame.draw.line(s, (235, 242, 255, 150), (px, 1), (px + T - 1, 1), 2)
            if not w:
                pygame.draw.line(s, (210, 226, 255, 105), (px + 1, 0), (px + 1, T - 1), 2)
            if not so:
                pygame.draw.line(s, (8, 10, 24, 175), (px, T - 2), (px + T - 1, T - 2), 3)
                pygame.draw.line(s, (255, 214, 160, 70), (px, T + 1), (px + T - 1, T + 1), 1)
            if not e:
                pygame.draw.line(s, (8, 10, 24, 145), (px + T - 2, 0), (px + T - 2, T - 1), 3)
        self.strips[ty] = s

    def draw_floor(self, dst, camx, camy):
        dst.blit(self.floor_surf, (0, 0), (camx, camy, dst.get_width(), dst.get_height()))

    def strip_items(self, camx, camy, vw, vh):
        """(sort_y, strip, dest_y, ty) for visible wall rows"""
        out = []
        y0 = max(0, int(camy // T) - 1)
        y1 = min(self.h - 1, int((camy + vh + C.WALL_H) // T) + 1)
        for ty in range(y0, y1 + 1):
            s = self.strips[ty]
            if s is not None:
                out.append(((ty + 1) * T, s, ty * T - C.WALL_H - camy))
        return out

    def draw_occ(self, occ, camx, camy, ox, vw, vh):
        """draw light occluders for a view into the 1/4 res occlusion surface. ox = view x offset in px."""
        x0 = max(0, int(camx // T))
        x1 = min(self.w - 1, int((camx + vw) // T))
        y0 = max(0, int(camy // T))
        y1 = min(self.h - 1, int((camy + vh + C.WALL_H) // T))
        clip = pygame.Rect(ox // 4, 0, vw // 4, vh // 4)
        occ.set_clip(clip)
        tiles = self.tiles
        for ty in range(y0, y1 + 1):
            row = tiles[ty]
            run = None
            for tx in range(x0, x1 + 2):
                op = tx <= x1 and row[tx] in OPAQUE
                if op and run is None:
                    run = tx
                elif not op and run is not None:
                    px = (run * T - camx + ox) / 4
                    py = (ty * T - C.WALL_H - camy) / 4
                    pygame.draw.rect(occ, (255, 255, 255), (px, py, (tx - run) * T / 4 + 1, (T + C.WALL_H) / 4 - 1))
                    run = None
        occ.set_clip(None)

    def minimap(self):
        if self.mini_dirty:
            self.mini_dirty = False
            m = self.mini
            m.fill((8, 10, 18))
            for y in range(self.h):
                row = self.tiles[y]
                for x in range(self.w):
                    t = row[x]
                    col = MINI_COL.get(t)
                    if col is None:
                        col = (52, 48, 62)     # indoor floors
                    if t != C.T_VOID:
                        m.fill(col, (x * 2, y * 2, 2, 2))
        return self.mini
