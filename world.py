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
NONBLOCK_PROPS = frozenset(('elevator', 'gift', 'chair', 'camera', 'neon_sign', 'cell_door', 'plant',
                            'streetlamp', 'hydrant'))    # round 3: thin props never block walking (lamps, star columns)
MINI_COL = {C.T_STREET: (40, 44, 58), C.T_SIDEWALK: (66, 70, 86), C.T_SNOW: (130, 140, 160), C.T_ICE: (110, 150, 180),
            C.T_WALL: (170, 170, 200), C.T_WALL_STEEL: (120, 130, 170), C.T_WINDOW: (120, 210, 240), C.T_DOOR: (90, 230, 120),
            C.T_DOOR_LOCKED: (240, 90, 90), C.T_DOOR_OPEN: (60, 150, 90), C.T_RUBBLE: (90, 80, 70), C.T_VOID: (0, 0, 0)}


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
        s.fill((7, 16, 30))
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
        s.fill((3, 4, 12))
        for _ in range(3):
            s.set_at((rnd.randrange(T), rnd.randrange(T)), rnd.choice(((90, 100, 140), (140, 150, 190), (60, 70, 110))))
        if v in (1, 4, 6):                                # lights of the city far below
            for _ in range(rnd.randrange(2, 5)):
                px, py = rnd.randrange(2, T - 4), rnd.randrange(2, T - 4)
                pygame.draw.rect(s, rnd.choice(((70, 40, 80), (30, 60, 90), (90, 60, 30))), (px, py, 2, 1))
    else:
        s.fill((13, 13, 20))
        pygame.draw.line(s, (20, 20, 30), (0, 0), (T - 1, 0))
        pygame.draw.line(s, (8, 8, 13), (0, T - 1), (T - 1, T - 1))
        if v in (0, 3, 6):
            pygame.draw.line(s, (20, 20, 30), (0, 0), (0, T - 1))
        if v in (1, 5):                                   # roof vent
            px, py = rnd.randrange(6, 22), rnd.randrange(6, 22)
            pygame.draw.rect(s, (24, 25, 36), (px, py, 18, 14))
            pygame.draw.rect(s, (9, 9, 14), (px + 3, py + 3, 12, 8))
        elif v == 2:                                      # snow patch
            pygame.draw.ellipse(s, (30, 33, 46), (rnd.randrange(4, 14), rnd.randrange(8, 20), 26, 12))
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
        self.block = [[0] * self.w for _ in range(self.h)]      # blocking props per tile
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
    def box_free(self, x, y, r, flying=False):
        x0, x1 = int((x - r) // T), int((x + r) // T)
        y0, y1 = int((y - r) // T), int((y + r) // T)
        for ty in range(y0, y1 + 1):
            for tx in range(x0, x1 + 1):
                if not (0 <= tx < self.w and 0 <= ty < self.h):
                    return False
                if self.tiles[ty][tx] in SOLID:
                    return False
                if not flying and self.block[ty][tx] > 0:
                    return False
        return True

    def move(self, x, y, dx, dy, r, flying=False):
        """Axis separated movement of a box with half size r. Returns (x, y, hit_x, hit_y)."""
        hx = hy = False
        steps = max(1, int(max(abs(dx), abs(dy)) // 12) + 1)
        sx, sy = dx / steps, dy / steps
        for _ in range(steps):
            if sx:
                if self.box_free(x + sx, y, r, flying):
                    x += sx
                else:
                    hx = True
            if sy:
                if self.box_free(x, y + sy, r, flying):
                    y += sy
                else:
                    hy = True
        return x, y, hx, hy

    def free_spot_near(self, x, y, r=12, rng=None):
        if self.box_free(x, y, r):
            return x, y
        rng = rng or random
        for rad in range(1, 8):
            for _ in range(12):
                a = rng.random() * math.tau
                nx, ny = x + math.cos(a) * rad * 26, y + math.sin(a) * rad * 26
                if self.box_free(nx, ny, r):
                    return nx, ny
        return x, y

    # ------------------------------------------------------------ sight
    def los(self, x0, y0, x1, y1, glass_blocks=False):
        dx, dy = x1 - x0, y1 - y0
        d = math.hypot(dx, dy)
        if d < 1:
            return True
        n = int(d // 14) + 1
        sx, sy = dx / n, dy / n
        tiles = self.tiles
        x, y = x0, y0
        for _ in range(n - 1):
            x += sx
            y += sy
            tx, ty = int(x // T), int(y // T)
            if not (0 <= tx < self.w and 0 <= ty < self.h):
                return False
            t = tiles[ty][tx]
            if t in OPAQUE or (glass_blocks and t == C.T_WINDOW):
                return False
        return True

    def raycast(self, x, y, ang, maxd, step=8):
        """first solid tile hit along a ray -> (hx, hy, tx, ty or None)"""
        cx, cy = math.cos(ang) * step, math.sin(ang) * step
        d = 0
        while d < maxd:
            x += cx
            y += cy
            d += step
            tx, ty = int(x // T), int(y // T)
            if self.tile(tx, ty) in SOLID:
                return x, y, tx, ty
        return x, y, None, None

    # ------------------------------------------------------------ path finding (A*, 8 directions)
    def path(self, sx, sy, gx, gy, limit=900):
        s = (int(sx // T), int(sy // T))
        g = (int(gx // T), int(gy // T))
        if s == g:
            return [(gx, gy)]
        if not self.walk_ai(*g):
            best = None
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    n = (g[0] + dx, g[1] + dy)
                    if self.walk_ai(*n):
                        d = abs(n[0] - s[0]) + abs(n[1] - s[1])
                        if best is None or d < best[0]:
                            best = (d, n)
            if best is None:
                return None
            g = best[1]
        openh = [(0, 0, s)]
        came = {s: None}
        cost = {s: 0}
        walk = self.walk_ai
        cnt = 0
        while openh:
            _, _, cur = heapq.heappop(openh)
            if cur == g:
                break
            cnt += 1
            if cnt > limit:
                return None
            cx, cy = cur
            cc = cost[cur]
            for dx, dy, dc in ((1, 0, 10), (-1, 0, 10), (0, 1, 10), (0, -1, 10), (1, 1, 14), (1, -1, 14), (-1, 1, 14), (-1, -1, 14)):
                nx, ny = cx + dx, cy + dy
                if not walk(nx, ny):
                    continue
                if dx and dy and not (walk(cx + dx, cy) and walk(cx, cy + dy)):
                    continue
                nc = cc + dc
                n = (nx, ny)
                if nc < cost.get(n, 1 << 30):
                    cost[n] = nc
                    came[n] = cur
                    h = (abs(nx - g[0]) + abs(ny - g[1])) * 10
                    heapq.heappush(openh, (nc + h, cnt * 8 + dx + dy * 3, n))
        if g not in came:
            return None
        out = []
        cur = g
        while cur is not None and cur != s:
            out.append((cur[0] * T + T / 2, cur[1] * T + T / 2))
            cur = came[cur]
        out.reverse()
        return out

    # ------------------------------------------------------------ destruction + doors
    def set_tile(self, tx, ty, t):
        if not (0 < tx < self.w - 1 and 0 < ty < self.h - 1):
            return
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

    def open_door(self, tx, ty, unlock=False):
        t = self.tile(tx, ty)
        if t == C.T_DOOR or (t == C.T_DOOR_LOCKED and unlock):
            self.door_orig[(tx, ty)] = C.T_DOOR      # once unlocked it stays unlocked
            self.set_tile(tx, ty, C.T_DOOR_OPEN)
            self.door_timer[(tx, ty)] = 1.6
            return True
        if t == C.T_DOOR_OPEN:
            self.door_timer[(tx, ty)] = 1.6
        return False

    def update_doors(self, dt, actors_xy):
        if not self.door_timer:
            return
        for key in list(self.door_timer):
            tx, ty = key
            cx, cy = tx * T + T / 2, ty * T + T / 2
            near = False
            for ax, ay in actors_xy:
                if abs(ax - cx) < T * 0.95 and abs(ay - cy) < T * 0.95:
                    near = True
                    break
            if near:
                self.door_timer[key] = 1.2
                continue
            self.door_timer[key] -= dt
            if self.door_timer[key] <= 0:
                del self.door_timer[key]
                if self.tile(tx, ty) == C.T_DOOR_OPEN:
                    self.set_tile(tx, ty, self.door_orig.get(key, C.T_DOOR))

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
