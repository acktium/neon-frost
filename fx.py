"""NEON FROST - GPU post-processing (moderngl) with a plain-pygame fallback.

    import fx
    r = fx.create(fullscreen=True, vsync=True)
    r.render(frame, glow, ui, occ, lights, ambient=..., split_x=None, time=t, ...)

All surfaces are 1280x720 (occ: 320x180). See GLRenderer.render for the parameters.
Internal convention: every texture / FBO is stored "surface style" (row 0 = top), only the
final present pass flips for the GL default framebuffer.
"""
import math
import os
import random
import warnings

import pygame

try:
    import tilt as _tilt
except Exception:  # pragma: no cover
    _tilt = None

try:
    from const import W, H
except Exception:  # pragma: no cover
    W, H = 1280, 720

MAX_LIGHTS = 48

def world_cam_offsets(views):
    """Camera offsets (internal px) so shader weather lives in the world, not on the screen.

    Returns (x0, y0, x1, y1): world_internal = offset + fragment_px, per split half.
    The right half subtracts its own width because fragment x already includes it.
    One shared view -> both halves identical. No views -> zeros (menu: screen weather).
    """
    if not views:
        return (0.0, 0.0, 0.0, 0.0)
    v = views[0]
    a = (float(v.camx) * v.z, float(v.camy) * v.z)
    if len(views) > 1:
        w = views[1]
        b = ((float(w.camx) - w.vw) * w.z, float(w.camy) * w.z)
    else:
        b = a
    return (a[0], a[1], b[0], b[1])

def soft_pool(w, h, col, strength):
    """Elliptical light pool with a true radial falloff (no stepped ellipse bands)."""
    w, h = max(8, int(w)), max(6, int(h))
    small = pygame.Surface((48, 24), pygame.SRCALPHA)
    for yy in range(24):
        for xx in range(48):
            d = math.hypot((xx - 23.5) / 24.0, (yy - 11.5) / 12.0)
            a = max(0.0, 1.0 - d)
            small.set_at((xx, yy), (255, 255, 255, int(255 * a * a * (3.0 - 2.0 * a))))
    pool = pygame.transform.smoothscale(small, (w, h))
    pool.fill((int(col[0]), int(col[1]), int(col[2]), 255), special_flags=pygame.BLEND_RGB_MULT)
    pool.set_alpha(max(0, min(255, int(255 * strength))))
    return pool

def soft_reflection(w, h, col, strength):
    """Wet-ground reflection: soft vertical smear, bright at the source, fading down.

    Replaces the old five hard horizontal lines under lamps/neon signs.
    """
    w, h = max(8, int(w)), max(12, int(h))
    small = pygame.Surface((24, 48), pygame.SRCALPHA)
    for yy in range(48):
        v = yy / 47.0
        for xx in range(24):
            u = (xx - 11.5) / 12.0
            a = math.exp(-u * u * (2.2 + 2.6 * v)) * (1.0 - v) ** 1.6
            # broken water: gentle brightness ripples along the smear, never hard stripes
            a *= 0.82 + 0.18 * math.sin(v * 21.0 + math.sin(u * 3.0) * 1.4)
            small.set_at((xx, yy), (255, 255, 255, int(255 * max(0.0, min(1.0, a)))))
    refl = pygame.transform.smoothscale(small, (w, h))
    refl.fill((int(col[0]), int(col[1]), int(col[2]), 255), special_flags=pygame.BLEND_RGB_MULT)
    refl.set_alpha(max(0, min(255, int(255 * strength))))
    return refl

def _beyond_hash(seed, bx, by):
    h = (int(seed) * 2654435761 + bx * 40503 + by * 0x9E3779B1) & 0xFFFFFFFF
    h ^= h >> 15; h = (h * 2246822519) & 0xFFFFFFFF; h ^= h >> 13
    return h

def _fade(col, fog, k):
    return tuple(int(c + (f - c) * k) for c, f in zip(col, fog))

_BEYOND_CACHE = {}

def draw_city_beyond(surf, camx, camy, map_w, map_h, seed=1, indoor=False):
    """The city continues past the playable map: world-anchored rooftops, streets
    and neon, dimmer and foggier with distance so the playable ground still pops.
    Replaces the old black void with diagonal stripes and a hard rectangle border.
    Indoor (tower) floors get the same city far below: tiny lights, no rooftops.
    Drawn under the floor surface, which covers the playable area. Blocks are
    cached surfaces; per frame this is a handful of blits."""
    vw, vh = surf.get_size()
    surf.fill((13, 17, 28) if not indoor else (7, 10, 19))
    if len(_BEYOND_CACHE) > 400:
        _BEYOND_CACHE.clear()
    if indoor:
        cell = 96
        for gy in range(int(camy // cell) - 1, int((camy + vh) // cell) + 2):
            for gx in range(int(camx // cell) - 1, int((camx + vw) // cell) + 2):
                key = ('in', seed, gx, gy)
                blk = _BEYOND_CACHE.get(key)
                if blk is None:
                    blk = _BEYOND_CACHE[key] = _beyond_cell_indoor(seed, gx, gy, cell)
                surf.blit(blk, (gx * cell - camx, gy * cell - camy))
        return
    pitch_x, pitch_y = 288, 240
    for by in range(int(camy // pitch_y) - 1, int((camy + vh) // pitch_y) + 2):
        for bx in range(int(camx // pitch_x) - 1, int((camx + vw) // pitch_x) + 2):
            wx, wy = bx * pitch_x + pitch_x // 2, by * pitch_y + pitch_y // 2
            dx = max(0, -wx, wx - map_w); dy = max(0, -wy, wy - map_h)
            k = round(min(0.72, math.hypot(dx, dy) / 900.0), 2)
            key = ('out', seed, bx, by, k)
            blk = _BEYOND_CACHE.get(key)
            if blk is None:
                blk = _BEYOND_CACHE[key] = _beyond_block(seed, bx, by, k, pitch_x, pitch_y)
            surf.blit(blk, (bx * pitch_x - camx, by * pitch_y - camy))

def _beyond_cell_indoor(seed, gx, gy, cell):
    """City far below the tower glass: tiny lights and a dim street grid."""
    blk = pygame.Surface((cell, cell))
    blk.fill((7, 10, 19))
    rng = random.Random(_beyond_hash(seed, gx, gy))
    cx0, cy0 = rng.randrange(cell), rng.randrange(cell)
    for _ in range(30):
        if rng.random() < 0.55:      # lights cluster around a block centre
            lx = max(0, min(cell - 1, cx0 + rng.randrange(-34, 35)))
            ly = max(0, min(cell - 1, cy0 + rng.randrange(-34, 35)))
        else:
            lx, ly = rng.randrange(cell), rng.randrange(cell)
        warm = rng.random() < 0.72
        b = rng.randrange(60, 170)
        col = (b, int(b * 0.72), int(b * 0.38)) if warm else (int(b * 0.45), int(b * 0.8), b)
        blk.set_at((lx, ly), col)
        if rng.random() < 0.25 and lx + 1 < cell:
            blk.set_at((lx + 1, ly), col)
    return blk

def _beyond_block(seed, bx, by, k, pitch_x, pitch_y):
    street = 46
    fog = (9, 13, 24)
    blk = pygame.Surface((pitch_x, pitch_y))
    blk.fill(_fade((13, 17, 28), fog, k))
    rng = random.Random(_beyond_hash(seed, bx, by))
    neon_cols = [(0, 190, 220), (255, 70, 160), (255, 170, 60), (90, 255, 170), (150, 110, 255)]
    roof_cols = [(26, 32, 48), (30, 34, 50), (24, 36, 46), (34, 32, 48), (28, 38, 44)]
    dash = _fade((70, 78, 92), fog, k)
    for d in range(0, pitch_x, 36):
        pygame.draw.rect(blk, dash, (d + 6, street // 2 - 1, 16, 2))
    for d in range(0, pitch_y, 36):
        pygame.draw.rect(blk, dash, (street // 2 - 1, d + 6, 2, 16))
    lamp = _fade((255, 196, 110), fog, k)
    for lx, ly in ((street - 4, 8), (8, street - 4), (pitch_x - 10, street - 4), (street - 4, pitch_y - 10)):
        pygame.draw.circle(blk, _fade((58, 48, 30), fog, k), (lx, ly), 9)
        pygame.draw.circle(blk, lamp, (lx, ly), 2)
    for _ in range(rng.randrange(0, 3)):
        horiz = rng.random() < 0.5
        cxp = rng.randrange(60, pitch_x - 60) if horiz else rng.choice((8, street - 22))
        cyp = rng.choice((6, street - 20)) if horiz else rng.randrange(60, pitch_y - 60)
        car = _fade(rng.choice([(38, 44, 62), (52, 40, 44), (34, 50, 52), (56, 52, 40)]), fog, k)
        pygame.draw.rect(blk, car, (cxp, cyp, 34 if horiz else 14, 14 if horiz else 34), border_radius=4)
        pygame.draw.rect(blk, _fade((16, 22, 34), fog, k),
                         (cxp + (9 if horiz else 2), cyp + (2 if horiz else 9),
                          14 if horiz else 10, 10 if horiz else 14), border_radius=3)
    n = 2 if rng.random() < 0.4 else 1
    for i in range(n):
        if n == 1:
            rx, ry = street + rng.randrange(0, 26), street + rng.randrange(0, 22)
            rw = pitch_x - street - (rx - street) - rng.randrange(4, 30)
            rh = pitch_y - street - (ry - street) - rng.randrange(4, 26)
        elif i == 0:
            rx, ry = street + rng.randrange(0, 18), street + rng.randrange(0, 16)
            rw, rh = rng.randrange(96, 140), pitch_y - street - rng.randrange(16, 40)
        else:
            rx, ry = street + rng.randrange(150, 176), street + rng.randrange(0, 16)
            rw, rh = pitch_x - rx - rng.randrange(4, 24), pitch_y - street - rng.randrange(16, 40)
        roof = _fade(rng.choice(roof_cols), fog, k)
        pygame.draw.rect(blk, _fade((8, 10, 18), fog, k), (rx + 7, ry + 10, rw, rh), border_radius=3)
        pygame.draw.rect(blk, roof, (rx, ry, rw, rh), border_radius=3)
        edge = _fade(tuple(min(255, c + 34) for c in roof), fog, k * 0.5)
        pygame.draw.rect(blk, edge, (rx, ry, rw, rh), 2, border_radius=3)
        pygame.draw.rect(blk, _fade(tuple(max(0, c - 7) for c in roof), fog, k),
                         (rx + 10, ry + 10, max(8, rw - 20), max(8, rh - 20)), border_radius=2)
        # south facade below the roof edge: a darker band with lit windows = height
        pygame.draw.rect(blk, _fade(tuple(max(0, c - 13) for c in roof), fog, k), (rx + 2, ry + rh, rw - 4, 13))
        for wx_ in range(rx + 8, rx + rw - 10, 16):
            if rng.random() < 0.55:
                pygame.draw.rect(blk, _fade((255, 205, 130) if rng.random() < 0.8 else (140, 220, 255), fog, k),
                                 (wx_, ry + rh + 4, 7, 5))
        for _ in range(rng.randrange(2, 6)):
            ax = rx + rng.randrange(12, max(14, rw - 34)); ay = ry + rng.randrange(12, max(14, rh - 30))
            aw, ah = rng.randrange(14, 34), rng.randrange(10, 24)
            pygame.draw.rect(blk, _fade((44, 52, 70), fog, k), (ax, ay, aw, ah))
            pygame.draw.rect(blk, _fade((24, 30, 44), fog, k), (ax, ay, aw, 3))
        for _ in range(rng.randrange(0, 4)):
            sx = rx + rng.randrange(14, max(16, rw - 30)); sy = ry + rng.randrange(14, max(16, rh - 26))
            lit = rng.random() < 0.65
            pygame.draw.rect(blk, _fade((255, 205, 130) if lit else (40, 54, 74), fog, k), (sx, sy, 12, 8))
        if rng.random() < 0.45:
            ax, ay = rx + rng.randrange(20, max(22, rw - 20)), ry + rng.randrange(18, max(20, rh - 18))
            pygame.draw.line(blk, _fade((90, 100, 120), fog, k), (ax, ay), (ax, ay - 16), 2)
            pygame.draw.circle(blk, _fade((255, 70, 70), fog, k), (ax, ay - 18), 2)
        if rng.random() < 0.62:
            ncol = rng.choice(neon_cols)
            if rng.random() < 0.5:
                sy = ry + rng.randrange(8, max(10, rh - 70))
                pygame.draw.rect(blk, _fade(tuple(c // 4 for c in ncol), fog, k), (rx - 9, sy, 7, 62))
                pygame.draw.rect(blk, _fade(ncol, fog, k * 0.55), (rx - 3, sy, 3, 62))
            else:
                sx = rx + rng.randrange(8, max(10, rw - 84))
                pygame.draw.rect(blk, _fade(tuple(c // 4 for c in ncol), fog, k), (sx, ry - 9, 76, 7))
                pygame.draw.rect(blk, _fade(ncol, fog, k * 0.55), (sx, ry - 3, 76, 3))
    return blk


CAPTION = "NEON FROST"

# ====================================================================== shaders
_VS = """
#version 330 core
in vec2 in_pos;
out vec2 v_uv;
void main() {
    v_uv = in_pos * 0.5 + 0.5;
    gl_Position = vec4(in_pos, 0.0, 1.0);
}
"""

# ---- light accumulation (half res) -------------------------------------------------
_FS_LIGHT = """
#version 330 core
#define MAXL 48
#define STEPS 10
in vec2 v_uv;
out vec4 f_col;
uniform sampler2D u_occ;
uniform vec2 u_res;            // size the occluder texture stands for, in logical px (1280,720)
uniform vec2 u_view;           // logical view size (1280,720)/zoom: the part of the layers that is shown
uniform int u_nl;
uniform vec4 u_lpos[MAXL];     // x, y, radius, view
uniform vec4 u_lcol[MAXL];     // rgb * intensity
uniform float u_split;         // < 0 : no split
uniform float u_shadow;

float ign(vec2 fc) { return fract(52.9829189 * fract(dot(fc, vec2(0.06711056, 0.00583715)))); }

void main() {
    vec2 p = v_uv * u_view;
    vec2 inv = 1.0 / u_res;
    float jit = ign(gl_FragCoord.xy);
    float selfocc = step(0.5, texture(u_occ, p * inv).r);
    float pside = (u_split >= 0.0 && p.x >= u_split) ? 1.0 : 0.0;
    vec3 acc = vec3(0.0);
    for (int i = 0; i < MAXL; i++) {
        if (i >= u_nl) break;
        vec4 lp = u_lpos[i];
        vec2 d = lp.xy - p;
        float r2 = lp.z * lp.z;
        float d2 = dot(d, d);
        if (d2 >= r2) continue;
        if (u_split >= 0.0) {
            float lv = lp.w;
            if (lv < -0.5) lv = (lp.x >= u_split) ? 1.0 : 0.0;
            if (abs(lv - pside) > 0.5) continue;
        }
        float a = 1.0 - d2 / r2;
        a = a * a;
        float dist = sqrt(d2);
        // ---- shadow ray: fragment -> light
        float vis = 1.0;
        float inside = selfocc;
        float tmax = 1.0 - min(0.9, 26.0 / max(dist, 1.0));   // ignore occluders right at the lamp
        for (int s = 0; s < STEPS; s++) {
            float t = (float(s) + jit) / float(STEPS);
            if (t > tmax) break;
            vec2 q = p + d * t;
            if (q.x < 0.0 || q.y < 0.0 || q.x > u_view.x || q.y > u_view.y) break;
            if (u_split >= 0.0 && ((q.x >= u_split) != (pside > 0.5))) break;
            float o = texture(u_occ, q * inv).r;
            if (inside > 0.5) {
                if (o < 0.5) inside = 0.0;
            } else {
                vis = min(vis, 1.0 - smoothstep(0.25, 0.75, o));
                if (vis < 0.02) break;
            }
        }
        acc += u_lcol[i].rgb * (a * mix(1.0, vis, clamp(u_shadow,0.0,1.0)));
    }
    f_col = vec4(acc, 1.0);
}
"""

# ---- shared lit-colour code ---------------------------------------------------------
_LIT_COMMON = """
uniform sampler2D u_frame;
uniform sampler2D u_glow;
uniform sampler2D u_light;
uniform vec3 u_ambient;
uniform float u_lighting;
uniform vec2 u_res;
uniform vec2 u_view;      // logical view size: frame / glow only use their top-left u_view px

vec3 softL(vec3 L) {
    vec3 hi = 1.0 + (1.0 - exp(-(max(L, 1.0) - 1.0) / 0.7)) * 0.7;
    return mix(L, hi, step(1.0, L));
}
// bright surfaces under strong light (snow next to a lamp) roll off softly instead of clipping to flat white
vec3 shoulder(vec3 c) {
    float m = max(c.r, max(c.g, c.b));
    if (m <= 0.66) return c;
    return c * ((0.66 + (m - 0.66) / (1.0 + (m - 0.66) * 2.4)) / m);
}
vec3 lightAt(vec2 uv) {
    vec2 px = 1.0 / vec2(400.0, 225.0);
    vec3 l = texture(u_light, uv).rgb * 0.36;
    l += texture(u_light, uv + px * vec2( 1.0,  0.6)).rgb * 0.16;
    l += texture(u_light, uv + px * vec2(-1.0, -0.6)).rgb * 0.16;
    l += texture(u_light, uv + px * vec2( 0.6, -1.0)).rgb * 0.16;
    l += texture(u_light, uv + px * vec2(-0.6,  1.0)).rgb * 0.16;
    return l;
}
"""

# ---- bright pass (half res) ----------------------------------------------------------
_FS_BRIGHT = """
#version 330 core
in vec2 v_uv;
out vec4 f_col;
""" + _LIT_COMMON + """
void main() {
    vec2 fuv = v_uv * u_view / u_res;
    vec3 alb = texture(u_frame, fuv).rgb;
    vec3 g = texture(u_glow, fuv).rgb;
    vec3 L = (u_lighting < 0.5) ? vec3(1.0) : softL(u_ambient + texture(u_light, v_uv).rgb);
    vec3 lit = shoulder(alb * L);
    float thr = (u_lighting < 0.5) ? 0.92 : 0.78;
    vec3 b = max(lit - thr, 0.0) * 1.6 + g;
    f_col = vec4(b, 1.0);
}
"""

_FS_DOWN = """
#version 330 core
in vec2 v_uv;
out vec4 f_col;
uniform sampler2D u_tex;
uniform vec2 u_texel;     // source texel size
void main() {
    vec3 c = texture(u_tex, v_uv + u_texel * vec2(-0.5, -0.5)).rgb;
    c += texture(u_tex, v_uv + u_texel * vec2( 0.5, -0.5)).rgb;
    c += texture(u_tex, v_uv + u_texel * vec2(-0.5,  0.5)).rgb;
    c += texture(u_tex, v_uv + u_texel * vec2( 0.5,  0.5)).rgb;
    f_col = vec4(c * 0.25, 1.0);
}
"""

_FS_BLUR = """
#version 330 core
in vec2 v_uv;
out vec4 f_col;
uniform sampler2D u_tex;
uniform vec2 u_dir;       // texel size * direction
void main() {
    vec3 c = texture(u_tex, v_uv).rgb * 0.2270270270;
    c += texture(u_tex, v_uv + u_dir * 1.3846153846).rgb * 0.3162162162;
    c += texture(u_tex, v_uv - u_dir * 1.3846153846).rgb * 0.3162162162;
    c += texture(u_tex, v_uv + u_dir * 3.2307692308).rgb * 0.0702702703;
    c += texture(u_tex, v_uv - u_dir * 3.2307692308).rgb * 0.0702702703;
    f_col = vec4(c, 1.0);
}
"""

# ---- composite (internal res) --------------------------------------------------------
_FS_COMP = """
#version 330 core
in vec2 v_uv;
out vec4 f_col;
""" + _LIT_COMMON + """
uniform sampler2D u_bloom4;
uniform sampler2D u_bloom8;
uniform float u_time;
uniform vec2 u_shake;
uniform float u_flash;
uniform vec3 u_flash_col;
uniform float u_hurt;
uniform float u_snow;
uniform float u_aberr;
uniform float u_desat;
uniform float u_split;
uniform float u_split_a;   // 0..1 strength of the divider (grows in softly)
uniform float u_split_o;   // 0..1 height (y down) the divider grows out from
uniform float u_split_w;   // 0..1 progress of that wipe (1 = the whole line is there)
uniform float u_rain;
uniform float u_storm;
uniform float u_fog;
uniform float u_clouds;
uniform float u_sun;
uniform float u_slant;     // rain slant (x per y), from wind + storm
uniform vec4 u_ph;         // CPU-integrated phases: fall, drift, mist, cloud
uniform float u_depth;     // 2.5D depth grade (pre-baked look, option-scaled)
uniform float u_prebaked;  // pre-baked light mood: neon reflections, split tone, light pools
uniform float u_post;
uniform float u_neon;
uniform vec4 u_cam;        // world offset (internal px) per split half: weather is world-anchored
uniform float u_tilt;      // Kamera-Neigung 0=Draufsicht 1=Fernsicht (tilt.py)

// Inverse Lochkamera-Projektion der Bodenebene (gleiche Mathematik wie
// tilt.py): Bildschirm-View-Punkt -> Quell-View-Punkt. Ferne rueckt
// zusammen, Nahe waechst, oben entsteht Horizont statt schwarzer Leere.
vec2 tiltUnproject(vec2 sp, float vw, float vh, float tilt) {
    if (tilt <= 0.001) return sp;
    float alpha = radians(88.5 - 36.5 * pow(tilt, 1.3));
    float L = 0.95 * vh;
    float Hh = L * tan(alpha);
    float R = sqrt(L * L + Hh * Hh);
    float ca = cos(alpha), sa = sin(alpha);
    float fy = 0.56 * vh;
    float r = (sp.y - fy) / R;
    float den = max(0.02, sa + r * ca);
    float u = Hh * (ca - r * sa) / den;
    float y = fy - (u - L);
    float depth = u * ca + Hh * sa;
    float scale = R / max(1.0, depth);
    return vec2(vw * 0.5 + (sp.x - vw * 0.5) / max(0.05, scale), y);
}
float tiltHorizon(float vh, float tilt) {
    if (tilt <= 0.001) return 0.0;
    float alpha = radians(88.5 - 36.5 * pow(tilt, 1.3));
    float L = 0.95 * vh;
    float Hh = L * tan(alpha);
    float R = sqrt(L * L + Hh * Hh);
    float fy = 0.56 * vh;
    float u = L + fy;
    float depth = u * cos(alpha) + Hh * sin(alpha);
    float perp = -u * sin(alpha) + Hh * cos(alpha);
    return fy + perp * (R / max(1.0, depth));
}

vec2 hash2(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.xx + p3.yz) * p3.zy);
}
float hash1(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
float vnoise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash1(i), hash1(i + vec2(1.0, 0.0)), f.x),
               mix(hash1(i + vec2(0.0, 1.0)), hash1(i + vec2(1.0, 1.0)), f.x), f.y);
}
float fbm(vec2 p) { return vnoise(p) * 0.64 + vnoise(p * 2.17 + 7.3) * 0.36; }

// zoomed world layers: sharp-bilinear lookup (crisp pixels, smooth edges) into the used part of frame / glow
vec2 layerUV(vec2 wuv) {
    vec2 t = clamp(wuv, 0.0, 1.0) * u_view;
    float z = u_res.x / u_view.x;
    if (z > 1.001) {
        vec2 ti = floor(t);
        vec2 ce = fract(t) - 0.5;
        float region = 0.5 - 0.5 / z;
        t = ti + (ce - clamp(ce, -region, region)) * z + 0.5;
    }
    return clamp(t, vec2(0.5), u_view - 0.5) / u_res;
}

float snowLayer(vec2 p, float cell, float speed, float size, float seed, float dens) {
    vec2 q = p / cell;
    q.y -= u_ph.x * speed / cell;
    q.x -= u_ph.y * speed * 1.4 / cell;
    q.x += sin(q.y * 0.9 + seed * 3.1) * 0.22;
    vec2 id = floor(q);
    vec2 f = fract(q);
    vec2 h = hash2(id + seed * 17.13);
    vec2 h2 = hash2(id.yx + seed * 5.71 + 9.2);
    float exist = step(h2.x, dens);
    vec2 c = 0.5 + 0.56 * (h - 0.5);
    c.x += sin(u_time * (0.8 + h2.y * 1.4) + h.x * 6.283) * 0.08;
    float d = length((f - c) * cell);
    float r = size * (0.65 + 0.7 * h2.y);
    return exist * smoothstep(r, r * 0.15, d) * (0.55 + 0.45 * h.y);
}
float rainLayer(vec2 p, float cw, float ch, float speed, float wd, float seed, float dens) {
    vec2 q = vec2(p.x - p.y * u_slant, p.y - u_ph.x * speed);
    float cx = q.x / cw;
    float ci = floor(cx);
    float hc = hash1(vec2(ci, seed * 13.7));
    float yy = q.y / ch + hc * 17.0;
    float row = floor(yy);
    float fy = fract(yy);
    vec2 h = hash2(vec2(ci, row) + seed * 31.1);
    float ex = step(h.x, dens);
    float dx = abs(fract(cx) - (0.2 + 0.6 * h.y)) * cw;
    float len = 0.22 + 0.30 * h.y;
    return ex * smoothstep(wd, 0.0, dx) * smoothstep(1.0 - len, 1.0, fy);
}

void main() {
    vec2 p = v_uv * u_res;                 // internal px, y down
    vec2 wp = p - u_shake;                 // world layers (shaken)
    vec2 cam = (u_split >= 0.0 && p.x >= u_split) ? u_cam.zw : u_cam.xy;
    vec2 wpw = wp + cam;                   // world px (wird unten mit Neigung korrigiert)
    vec2 wuv = wp / u_res;
    // Kamera-Neigung: Quellpunkt dieser Bildschirmstelle in der Welt.
    float _hw = (u_split >= 0.0) ? u_view.x * 0.5 : u_view.x;
    float _oxl = (u_split >= 0.0 && p.x >= u_split) ? _hw : 0.0;
    vec2 _sp = vec2(wp.x / u_res.x * u_view.x - _oxl, wp.y / u_res.y * u_view.y);
    vec2 _src = tiltUnproject(_sp, _hw, u_view.y, u_tilt);
    vec2 srcWuv = vec2((_src.x + _oxl) / u_view.x, _src.y / u_view.y);
    float _horizon = tiltHorizon(u_view.y, u_tilt);
    wpw = cam + vec2(_src.x + _oxl, _src.y) * (u_res.x / u_view.x);
    vec2 c = v_uv - 0.5;
    float r2 = dot(c, c);

    // --- albedo + glow with chromatic aberration
    vec2 ca = c * r2 * 0.007 * u_aberr;
    vec2 fuv = layerUV(srcWuv);
    vec2 fca = ca * u_view / u_res;
    vec2 fmax = (u_view - 0.5) / u_res;
    vec3 alb, g;
    alb.r = texture(u_frame, min(fuv + fca, fmax)).r;
    alb.g = texture(u_frame, fuv).g;
    alb.b = texture(u_frame, min(fuv - fca, fmax)).b;
    g.r = texture(u_glow, min(fuv + fca, fmax)).r;
    g.g = texture(u_glow, fuv).g;
    g.b = texture(u_glow, min(fuv - fca, fmax)).b;

    vec3 Ld = vec3(0.0);
    vec3 L = vec3(1.0);
    if (u_lighting > 0.5) { Ld = lightAt(srcWuv); L = softL(u_ambient + Ld); }
    float lum = dot(L, vec3(0.3, 0.5, 0.2));
    float albl = dot(alb, vec3(0.299, 0.587, 0.114));
    vec3 world = shoulder(alb * L);

    // --- cloud shadows
    float gap = 1.0;
    if (u_clouds > 0.001) {
        float n = fbm((wp + cam * 0.35) / 430.0 + u_ph.w * vec2(0.9, 0.33));
        gap = smoothstep(0.30, 0.70, n);
        world *= mix(1.0, 0.74 + 0.26 * gap, u_clouds);
        gap = mix(1.0, gap, u_clouds);
    }

    // --- wet look + ripples
    if (u_rain > 0.001) {
        world *= 1.0 - 0.16 * u_rain;
        world += Ld * (0.06 + 0.22 * albl) * 0.5 * u_rain;
        vec2 rc = wpw / 26.0;
        vec2 rid = floor(rc);
        vec2 rh = hash2(rid + 3.7);
        float tt = u_time * (1.3 + rh.x) + rh.y * 7.0;
        float ph = fract(tt);
        vec2 rr = hash2(rid + floor(tt) * 1.7 + 0.3);
        float ex = step(1.0 - u_rain * 0.75, rr.x);
        vec2 rcen = 0.5 + 0.4 * (hash2(rid.yx + floor(tt) * 2.3) - 0.5);
        float dd = length((fract(rc) - rcen) * 26.0 * vec2(1.0, 1.6));
        float ring = smoothstep(1.4, 0.0, abs(dd - ph * 7.5)) * (1.0 - ph);
        world += (0.20 + lum * 0.5) * vec3(0.7, 0.8, 1.0) * ring * ex * 0.32 * u_rain;
    }

    // --- sun: warm lift, sparkle
    vec3 rays = vec3(0.0);
    vec3 warm = vec3(1.0, 0.85, 0.58);
    if (u_sun > 0.001) {
        world += alb * warm * (0.36 * u_sun * (0.40 + 0.60 * gap));
        world *= mix(vec3(1.0), vec3(1.06, 1.0, 0.90), u_sun);
        float sp = step(0.9972, hash1(floor(wpw / 2.0) + floor(u_time * 5.0) * 17.0));
        world += warm * sp * smoothstep(0.55, 0.85, albl) * u_sun * 0.8 * gap;
        float s = dot(p, vec2(0.866, -0.5));      // across the shafts
        float a = dot(p, vec2(0.5, 0.866));       // along the shafts
        float ry = vnoise(vec2(s / 95.0 + u_time * 0.035, 1.7)) * 0.62
                 + vnoise(vec2(s / 34.0 - u_time * 0.05, 8.3)) * 0.38;
        ry = smoothstep(0.40, 0.85, ry);
        ry *= 0.55 + 0.45 * vnoise(vec2(s / 150.0 + 3.0, a / 280.0 - u_time * 0.07));
        ry *= smoothstep(1500.0, 60.0, a);
        rays = warm * ry * u_sun * 0.34 * (0.45 + 0.55 * gap);
    }

    vec3 bloom = texture(u_bloom4, srcWuv).rgb * 0.55 + texture(u_bloom8, srcWuv).rgb * 0.60;
    vec3 col = world + g + bloom * 0.8 * clamp(u_post,0.0,1.2);
    // Pre-baked mood (no raytracing): vertical neon reflection streaks sampled from the glow layer,
    // warm highlights / cool shadows, and a gentle depth grade. Cheap, stable, option-scaled.
    if (u_prebaked > 0.001) {
        vec3 refl = vec3(0.0);
        refl += texture(u_glow, layerUV(srcWuv + vec2(0.0, -18.0 / u_res.y))).rgb * 0.20;
        refl += texture(u_glow, layerUV(srcWuv + vec2(0.0, -38.0 / u_res.y))).rgb * 0.13;
        refl += texture(u_glow, layerUV(srcWuv + vec2(0.0, -62.0 / u_res.y))).rgb * 0.07;
        float wet = clamp(u_rain + u_fog, 0.0, 1.0);
        col += refl * wet * u_prebaked * clamp(u_neon,0.0,1.5);
        float l0 = dot(col, vec3(0.299, 0.587, 0.114));
        col = mix(col, col * vec3(0.96, 1.0, 1.10), (1.0 - smoothstep(0.0, 0.45, l0)) * 0.35 * u_prebaked);
        col = mix(col, col * vec3(1.07, 1.0, 0.92), smoothstep(0.45, 0.95, l0) * 0.30 * u_prebaked);
    }
    if (u_depth > 0.001) {
        float fg = smoothstep(0.55, 1.0, v_uv.y);          // foreground settles darker, like a tilted camera
        col *= 1.0 - 0.10 * fg * u_depth;
        col = mix(col, col * vec3(0.94, 0.98, 1.08), smoothstep(0.35, 0.0, v_uv.y) * 0.22 * u_depth);
    }
    col += rays * (1.0 - clamp(col, 0.0, 1.0) * 0.6);

    // --- ground fog / haze
    vec3 amb = (u_lighting > 0.5) ? u_ambient : vec3(0.42, 0.46, 0.56);
    if (u_fog > 0.001) {
        float f = fbm(wpw / 300.0 + u_ph.w * vec2(1.7, 0.5) + 11.0);
        float am = u_fog * (0.20 + 0.62 * f);
        vec3 fc = amb * 1.15 + 0.06 + Ld * 0.35 + bloom * 0.9 + warm * u_sun * 0.12;
        col = mix(col, fc, clamp(am, 0.0, 0.85));
    }

    // --- storm: fast gusty mist bands
    if (u_storm > 0.001) {
        vec2 sp2 = wp + cam * 0.6;
        float m = vnoise(vec2(sp2.x / 420.0 - u_ph.z, sp2.y / 85.0 + u_ph.z * 0.13))
                * vnoise(vec2(sp2.x / 1100.0 - u_ph.z * 0.45, sp2.y / 260.0 + 4.0));
        m = smoothstep(0.10, 0.60, m);
        vec3 mc = mix(amb * 1.3 + 0.08, vec3(0.75, 0.82, 0.95), 0.30 + 0.45 * u_snow)
                  * (0.35 + 0.6 * clamp(lum, 0.0, 1.2)) + bloom * 0.5;
        col = mix(col, mc, m * u_storm * 0.65);
    }

    // --- rain streaks
    if (u_rain > 0.001) {
        float dn = u_rain * (1.0 + 0.5 * u_storm);
        float rr = 0.0;
        rr += rainLayer(wp + cam * 0.55, 13.0, 170.0,  950.0, 0.9, 1.0, min(0.95, 0.60 * dn)) * 0.36;
        rr += rainLayer(wp + cam * 0.8, 21.0, 250.0, 1400.0, 1.2, 2.0, min(0.95, 0.55 * dn)) * 0.34;
        rr += rainLayer(wpw, 38.0, 370.0, 1900.0, 1.8, 3.0, min(0.95, 0.50 * dn)) * 0.28;
        vec3 rcol = vec3(0.60, 0.70, 0.86) * (0.22 + 0.55 * clamp(lum, 0.0, 1.3)) + bloom * 0.6 + Ld * 0.15;
        col += rcol * rr;
        col = mix(col, amb * 1.1 + 0.05 + bloom * 0.5, smoothstep(0.5, 1.0, u_rain) * 0.14);
        col = mix(col, col * col * (3.0 - 2.0 * col), 0.25 * u_rain);     // contrast
    }

    // --- snow (3 parallax layers), tinted by the local light
    if (u_snow > 0.001) {
        vec3 tint = vec3(0.81, 0.86, 0.96) * (0.44 + 0.50 * clamp(lum, 0.0, 1.3));
        tint += bloom * 0.6 + L * 0.10 + warm * u_sun * 0.35;
        float dn = u_snow * (1.0 + 0.7 * u_storm);
        float s = 0.0;
        s += snowLayer(wp + cam * 0.45, 30.0,  55.0, 1.7, 1.0, min(0.95, 0.50 * dn)) * 0.75;
        s += snowLayer(wp + cam * 0.7, 52.0, 100.0, 2.6, 2.0, min(0.95, 0.42 * dn)) * 0.90;
        s += snowLayer(wpw, 110.0, 185.0, 4.8, 3.0, min(0.95, 0.30 * dn)) * 0.60;
        col = mix(col, max(col, tint), clamp(s, 0.0, 1.0) * 0.85);
        col += vec3(0.010, 0.014, 0.022) * u_snow;   // faint haze
    }

    // --- soft clip + cool grade (warmer in sunlight)
    col = mix(col, 0.82 + (1.0 - exp(-(max(col, 0.82) - 0.82) / 0.18)) * 0.18, step(0.82, col));
    float luma = dot(col, vec3(0.299, 0.587, 0.114));
    col = mix(col, col * vec3(0.94, 1.0, 1.08) + vec3(0.0, 0.004, 0.014), 0.6 * (1.0 - 0.8 * u_sun));
    col = mix(vec3(luma), col, 1.05);
    col = mix(col, col*col*(3.0-2.0*col), 0.16*clamp(u_post,0.0,1.0)); // filmic S-curve, no crushed blacks
    col = mix(col, vec3(luma) * vec3(0.92, 0.98, 1.08), clamp(u_desat, 0.0, 1.0));

    // --- Horizont: ferne Stadt statt schwarzer Leere ueber dem Boden
    if (u_tilt > 0.02 && _sp.y < _horizon) {
        float f = clamp(_sp.y / max(1.0, _horizon), 0.0, 1.0);
        vec3 sky = mix(vec3(0.03, 0.05, 0.11), vec3(0.10, 0.14, 0.24), f);
        sky += amb * 0.25 * f;
        float wxw = _src.x + cam.x / max(0.5, u_res.x / u_view.x);
        for (int layer = 0; layer < 2; layer++) {
            float bw = layer == 0 ? 54.0 : 34.0;
            float bid = floor(wxw / bw + float(layer) * 17.0);
            float bh = (26.0 + hash1(vec2(bid, float(layer) * 3.1)) * 86.0) * u_tilt
                       * (layer == 0 ? 1.0 : 0.62);
            float top = _horizon - bh;
            if (_sp.y > top) {
                vec3 bcol = layer == 0 ? vec3(0.07, 0.09, 0.16) : vec3(0.04, 0.05, 0.10);
                sky = bcol + amb * 0.18;
                vec2 cell = vec2(floor(wxw / 9.0), floor(_sp.y / 11.0));
                float lit = step(0.58, hash1(cell + float(layer) * 7.0));
                vec2 cf = vec2(fract(wxw / 9.0), fract(_sp.y / 11.0));
                float win = lit * step(cf.x, 0.45) * step(cf.y, 0.5);
                sky += win * (hash1(cell.yx) > 0.25 ? vec3(0.55, 0.42, 0.22) : vec3(0.25, 0.45, 0.60));
                if (hash1(vec2(bid, 9.0)) > 0.72 && abs(fract(wxw / bw) - 0.08) < 0.03)
                    sky += vec3(0.0, 0.35, 0.45) * u_neon;
            }
        }
        float edge = 1.0 - smoothstep(_horizon - 26.0, _horizon, _sp.y);
        col = mix(col, sky, max(edge, step(_sp.y, _horizon - 2.0)));
    }
    // Ferne Seitenraender: Quelle endet, Nebel statt gestreckter Pixel.
    if (u_tilt > 0.02) {
        float excess = max(max(-_src.x, _src.x - _hw), 0.0);
        if (excess > 0.0) {
            vec3 fogc = amb * 0.9 + vec3(0.02, 0.03, 0.06) + bloom * 0.4;
            col = mix(col, fogc, clamp(excess / 90.0, 0.0, 0.82));
        }
    }

    // --- vignette
    float vig = smoothstep(0.95, 0.25, sqrt(r2) * 1.25);
    col *= mix(0.72, 1.0, vig);

    // --- split-screen divider
    if (u_split >= 0.0) {
        float dx = abs(p.x - u_split);
        vec3 neon = mix(vec3(0.1, 0.9, 1.0), vec3(1.0, 0.2, 0.8), v_uv.y);
        float reach = u_split_w * 1.18;                       // the line wipes in from the height u_split_o
        float sa = u_split_a * (1.0 - smoothstep(reach - 0.16, reach, abs(p.y / u_res.y - u_split_o)));
        col += neon * exp(-dx * 0.55) * 0.35 * sa;
        col *= mix(1.0, smoothstep(0.6, 1.6, dx), sa);
    }

    // --- hurt vignette
    if (u_hurt > 0.001) {
        float e = smoothstep(0.34, 0.80, length(c * vec2(1.0, 1.15)));
        float pulse = 0.72 + 0.28 * sin(u_time * 9.0);
        float k = e * clamp(u_hurt, 0.0, 1.0) * pulse;
        col = mix(col, vec3(0.75, 0.02, 0.06), k * 0.6);
        col += vec3(0.35, 0.0, 0.02) * k;
    }

    col += u_flash_col * u_flash;

    // --- grain + scanlines
    float n = hash1(p + fract(u_time * 7.31) * 311.7);
    col += (n - 0.5) * 0.014;
    col *= 1.0 - 0.010 * step(1.0, mod(p.y, 2.0));
    f_col = vec4(clamp(col, 0.0, 1.0), 1.0);
}
"""

# ---- present (window res) -----------------------------------------------------------
_FS_PRESENT = """
#version 330 core
in vec2 v_uv;
out vec4 f_col;
uniform sampler2D u_scene;
uniform sampler2D u_ui;
uniform vec2 u_res;
uniform float u_scale;    // window px per internal px

vec2 sharp(vec2 uv) {
    if (u_scale <= 1.0) return uv;
    vec2 t = uv * u_res;
    vec2 ti = floor(t);
    vec2 ce = fract(t) - 0.5;
    float region = 0.5 - 0.5 / u_scale;
    vec2 f = (ce - clamp(ce, -region, region)) * u_scale + 0.5;
    return (ti + f) / u_res;
}
void main() {
    vec2 uv = sharp(vec2(v_uv.x, 1.0 - v_uv.y));
    vec3 col = texture(u_scene, uv).rgb;
    vec4 ui = texture(u_ui, uv);
    f_col = vec4(mix(col, ui.rgb, ui.a), 1.0);
}
"""


# ====================================================================== helpers
def _letterbox(win):
    ww, wh = max(1, int(win[0])), max(1, int(win[1]))
    scale = min(ww / W, wh / H)
    vw, vh = max(1, int(round(W * scale))), max(1, int(round(H * scale)))
    return (ww - vw) // 2, (wh - vh) // 2, vw, vh, scale


def _sdl_window():
    try:
        with warnings.catch_warnings():
            warnings.simplefilter("ignore")
            from pygame._sdl2.video import Window
            return Window.from_display_module()
    except Exception:
        return None


class _Base:
    is_gl = False

    def __init__(self):
        self.window_size = pygame.display.get_window_size()
        self.fullscreen = False

    def _refresh_size(self):
        try:
            self.window_size = pygame.display.get_window_size()
        except Exception:
            pass

    def handle_resize(self, event=None):
        self._refresh_size()

    def to_internal(self, pos):
        ox, oy, vw, vh, scale = _letterbox(self.window_size)
        x = (pos[0] - ox) / scale
        y = (pos[1] - oy) / scale
        return (min(max(x, 0.0), W - 1.0), min(max(y, 0.0), H - 1.0))

    def screenshot(self, path):
        return False


# ====================================================================== GL renderer
class GLRenderer(_Base):
    is_gl = True

    def __init__(self, fullscreen=True, vsync=True):
        import moderngl
        import numpy as np
        self._np = np
        self._mgl = moderngl
        pygame.display.gl_set_attribute(pygame.GL_CONTEXT_MAJOR_VERSION, 3)
        pygame.display.gl_set_attribute(pygame.GL_CONTEXT_MINOR_VERSION, 3)
        pygame.display.gl_set_attribute(pygame.GL_CONTEXT_PROFILE_MASK, pygame.GL_CONTEXT_PROFILE_CORE)
        pygame.display.gl_set_attribute(pygame.GL_CONTEXT_FORWARD_COMPATIBLE_FLAG, 1)
        pygame.display.gl_set_attribute(pygame.GL_DEPTH_SIZE, 0)
        flags = pygame.OPENGL | pygame.DOUBLEBUF
        self._vsync = 1 if vsync else 0
        self.fullscreen = bool(fullscreen)
        if fullscreen:
            size = pygame.display.get_desktop_sizes()[0]
            flags |= pygame.FULLSCREEN
        else:
            size = (W, H)
            flags |= pygame.RESIZABLE
        try:
            pygame.display.set_mode(size, flags, vsync=self._vsync)
        except pygame.error:
            pygame.display.set_mode(size, flags)
        pygame.display.set_caption(CAPTION)
        self.window_size = pygame.display.get_window_size()

        ctx = self.ctx = moderngl.create_context(require=330)
        self.gpu = "%s / %s" % (ctx.info.get("GL_RENDERER", "?"), ctx.info.get("GL_VERSION", "?"))
        ctx.disable(moderngl.BLEND)
        ctx.disable(moderngl.DEPTH_TEST)
        ctx.disable(moderngl.CULL_FACE)

        self._vbo = ctx.buffer(np.array([-1, -1, 3, -1, -1, 3], dtype="f4").tobytes())

        def prog(fs):
            p = ctx.program(vertex_shader=_VS, fragment_shader=fs)
            return p, ctx.vertex_array(p, [(self._vbo, "2f", "in_pos")])

        self.p_light, self.v_light = prog(_FS_LIGHT)
        self.p_bright, self.v_bright = prog(_FS_BRIGHT)
        self.p_down, self.v_down = prog(_FS_DOWN)
        self.p_blur, self.v_blur = prog(_FS_BLUR)
        self.p_comp, self.v_comp = prog(_FS_COMP)
        self.p_pres, self.v_pres = prog(_FS_PRESENT)

        def target(size, dtype="f1", comps=4):
            t = ctx.texture(size, comps, dtype=dtype)
            t.filter = (moderngl.LINEAR, moderngl.LINEAR)
            t.repeat_x = False
            t.repeat_y = False
            return t, ctx.framebuffer(color_attachments=[t])

        try:
            self.t_light, self.f_light = target((400, 225), "f2")
            self.t_b2, self.f_b2 = target((W // 2, H // 2), "f2")
            self.t_b4a, self.f_b4a = target((W // 4, H // 4), "f2")
            self.t_b4b, self.f_b4b = target((W // 4, H // 4), "f2")
            self.t_b8a, self.f_b8a = target((W // 8, H // 8), "f2")
            self.t_b8b, self.f_b8b = target((W // 8, H // 8), "f2")
        except Exception:
            self.t_light, self.f_light = target((400, 225))
            self.t_b2, self.f_b2 = target((W // 2, H // 2))
            self.t_b4a, self.f_b4a = target((W // 4, H // 4))
            self.t_b4b, self.f_b4b = target((W // 4, H // 4))
            self.t_b8a, self.f_b8a = target((W // 8, H // 8))
            self.t_b8b, self.f_b8b = target((W // 8, H // 8))
        self.t_scene, self.f_scene = target((W, H))

        # source textures (created lazily per surface format)
        self._tex = {}
        self._texkey = {}

        # static uniforms / sampler units: 0 frame, 1 glow, 2 ui, 3 occ, 4 light, 5.. bloom/scene
        self._set(self.p_light, "u_occ", 3)
        self._set(self.p_light, "u_res", (float(W), float(H)))
        self._set(self.p_light, "u_view", (float(W), float(H)))
        self._set(self.p_comp, "u_split_a", 1.0)
        self._set(self.p_comp, "u_split_o", 0.5)
        self._set(self.p_comp, "u_split_w", 1.0)
        self._view = (W, H)
        for p in (self.p_bright, self.p_comp):
            self._set(p, "u_view", (float(W), float(H)))
            self._set(p, "u_frame", 0)
            self._set(p, "u_glow", 1)
            self._set(p, "u_light", 4)
            self._set(p, "u_res", (float(W), float(H)))
        self._set(self.p_comp, "u_bloom4", 5)
        self._set(self.p_comp, "u_bloom8", 6)
        self._set(self.p_down, "u_tex", 7)
        self._set(self.p_blur, "u_tex", 7)
        self._set(self.p_pres, "u_scene", 5)
        self._set(self.p_pres, "u_ui", 2)
        self._set(self.p_pres, "u_res", (float(W), float(H)))

        self._lpos = np.zeros((MAX_LIGHTS, 4), dtype="f4")
        self._lcol = np.zeros((MAX_LIGHTS, 4), dtype="f4")
        self._u_lpos = self.p_light["u_lpos"]
        self._u_lcol = self.p_light["u_lcol"]
        self._have_frame = False
        self._last_time = None
        self._ph = [0.0, 0.0, 0.0, 0.0]      # fall, drift, mist, cloud
        ctx.screen.use()
        ctx.clear(0.0, 0.0, 0.0, 1.0)
        pygame.display.flip()

    # ------------------------------------------------------------------ utils
    @staticmethod
    def _set(prog, name, value):
        u = prog.get(name, None)
        if u is not None:
            u.value = value

    def _upload(self, slot, surf, unit):
        """Upload a pygame surface into the texture of `slot` and bind it to `unit`."""
        size = surf.get_size()
        bs = surf.get_bytesize()
        masks = surf.get_masks()
        rmask = masks[0]
        direct = bs in (3, 4) and surf.get_pitch() == size[0] * bs and rmask in (0xFF, 0xFF0000)
        key = (size, bs, rmask, masks[3], direct)
        tex = self._tex.get(slot)
        if tex is None or self._texkey.get(slot) != key:
            if tex is not None:
                tex.release()
            comps = bs if direct else 4
            tex = self.ctx.texture(size, comps)
            tex.filter = (self._mgl.LINEAR, self._mgl.LINEAR)
            tex.repeat_x = False
            tex.repeat_y = False
            if direct:
                alpha = "A" if (bs == 4 and masks[3]) else "1"
                tex.swizzle = ("BGR" if rmask == 0xFF0000 else "RGB") + alpha
            self._tex[slot] = tex
            self._texkey[slot] = key
        if direct:
            try:
                buf = surf.get_buffer()
                tex.write(buf)
                del buf
            except Exception:
                tex.write(surf.get_buffer().raw)
        else:
            tex.write(pygame.image.tobytes(surf, "RGBA"))
        tex.use(unit)
        return tex

    def _pack_lights(self, lights, W=W, H=H):
        lp, lc = self._lpos, self._lcol
        cand = []
        for l in lights:
            x, y, r = l[0], l[1], l[2]
            if r <= 1.0 or l[4] <= 0.0:
                continue
            if x + r < 0 or y + r < 0 or x - r > W or y - r > H:
                continue
            cand.append(l)
        if len(cand) > MAX_LIGHTS:
            cand.sort(key=lambda l: -(l[4] * l[2]))
            cand = cand[:MAX_LIGHTS]
        n = 0
        for l in cand:
            col = l[3]
            k = l[4] / 255.0
            lp[n, 0] = l[0]
            lp[n, 1] = l[1]
            lp[n, 2] = l[2]
            lp[n, 3] = l[5] if len(l) > 5 else -1
            lc[n, 0] = col[0] * k
            lc[n, 1] = col[1] * k
            lc[n, 2] = col[2] * k
            n += 1
        return n

    # ------------------------------------------------------------------ window
    def toggle_fullscreen(self):
        win = _sdl_window()
        try:
            if win is not None:
                if self.fullscreen:
                    win.set_windowed()
                    desk = pygame.display.get_desktop_sizes()[0]
                    if win.size[0] >= desk[0] or win.size[1] >= desk[1]:
                        win.size = (W, H)
                        win.position = ((desk[0] - W) // 2, max(30, (desk[1] - H) // 2))
                else:
                    win.set_fullscreen(True)
            else:
                pygame.display.toggle_fullscreen()
            self.fullscreen = not self.fullscreen
        except Exception:
            try:
                pygame.display.toggle_fullscreen()
                self.fullscreen = not self.fullscreen
            except Exception:
                pass
        self._refresh_size()

    # ------------------------------------------------------------------ render
    def render(self, frame, glow, ui, occ, lights, *, ambient=(0.3, 0.32, 0.46), split_x=None,
               time=0.0, shake=(0.0, 0.0), flash=0.0, flash_color=(1, 1, 1), hurt=0.0, snow=1.0,
               wind=0.3, aberration=1.0, desaturate=0.0, lighting=True,
               rain=0.0, storm=0.0, fog=0.0, clouds=0.0, sun=0.0, view=None, split_a=1.0, split_o=0.5, split_w=1.0,
               **kwargs):
        # view = (lw, lh): logical size of the world view. The game draws the world into the top-left lw x lh px of
        # frame / glow (occ: lw/4 x lh/4) and it is scaled up to the whole picture here (camera zoom = W / lw).
        # lights and split_x are in logical px; ui stays 1:1.
        setu = self._set
        TRI = self._mgl.TRIANGLES
        lw, lh = (W, H) if not view else (max(64, min(W, int(view[0]))), max(36, min(H, int(view[1]))))
        if (lw, lh) != self._view:
            self._view = (lw, lh)
            for p in (self.p_light, self.p_bright, self.p_comp):
                setu(p, "u_view", (float(lw), float(lh)))
        rs=float(kwargs.get('render_scale',1.0) or 1.0)
        if rs<0.99:
            frame=pygame.transform.scale(frame.subsurface((0,0,lw,lh)),(max(64,int(lw*rs)),max(36,int(lh*rs))))
            frame=pygame.transform.scale(frame,(lw,lh)); glow=pygame.transform.scale(glow.subsurface((0,0,lw,lh)),(max(64,int(lw*rs)),max(36,int(lh*rs)))); glow=pygame.transform.scale(glow,(lw,lh))
        self._upload("frame", frame, 0)
        self._upload("glow", glow, 1)
        self._upload("ui", ui, 2)
        self._upload("occ", occ, 3)
        split = float(split_x) if split_x is not None else -1.0
        lit = 1.0 if lighting else 0.0

        # weather phases are integrated here so that cross-fading wind/storm never makes
        # the particle fields jump
        dt = 0.0 if self._last_time is None else time - self._last_time
        if dt < 0.0 or dt > 0.25:
            dt = 1.0 / 60.0
        self._last_time = time
        storm = min(max(float(storm), 0.0), 1.0)
        weff = float(wind) * (1.0 + 1.5 * storm)
        ph = self._ph
        ph[0] = (ph[0] + dt * (1.0 + 1.2 * storm)) % 1000.0
        ph[1] = (ph[1] + dt * weff * (1.0 + 1.2 * storm)) % 1000.0
        ph[2] = (ph[2] + dt * ((0.9 if wind >= 0 else -0.9) + 2.2 * weff)) % 1000.0
        ph[3] = (ph[3] + dt * (0.035 + 0.06 * weff)) % 1000.0
        slant = max(-1.3, min(1.3, weff * (0.30 + 0.5 * storm)))

        # 1) light accumulation
        if lighting:
            n = self._pack_lights(lights, lw, lh)
            self.f_light.use()
            if n:
                self._u_lpos.write(self._lpos)
                self._u_lcol.write(self._lcol)
            setu(self.p_light, "u_nl", n)
            setu(self.p_light, "u_split", split)
            self.v_light.render(TRI, 3)
        self.t_light.use(4)

        # 2) bloom chain
        amb = (float(ambient[0]), float(ambient[1]), float(ambient[2]))
        self.f_b2.use()
        setu(self.p_bright, "u_ambient", amb)
        setu(self.p_bright, "u_lighting", lit)
        self.v_bright.render(TRI, 3)
        self._down(self.t_b2, self.f_b4a, W // 2, H // 2)
        self._blur(self.t_b4a, self.f_b4a, self.t_b4b, self.f_b4b, W // 4, H // 4)
        self._down(self.t_b4a, self.f_b8a, W // 4, H // 4)
        self._blur(self.t_b8a, self.f_b8a, self.t_b8b, self.f_b8b, W // 8, H // 8)

        # 3) composite at internal resolution
        self.f_scene.use()
        self.t_b4a.use(5)
        self.t_b8a.use(6)
        p = self.p_comp
        setu(p, "u_ambient", amb)
        setu(p, "u_lighting", lit)
        setu(p, "u_time", float(time) % 3600.0)
        setu(p, "u_shake", (float(shake[0]), float(shake[1])))
        setu(p, "u_flash", float(flash))
        fc = flash_color
        if max(fc) > 1.0:
            fc = (fc[0] / 255.0, fc[1] / 255.0, fc[2] / 255.0)
        setu(p, "u_flash_col", (float(fc[0]), float(fc[1]), float(fc[2])))
        setu(p, "u_hurt", float(hurt))
        setu(p, "u_snow", min(max(float(snow), 0.0), 1.0))
        setu(p, "u_aberr", float(aberration))
        setu(p, "u_desat", float(desaturate))
        setu(p, "u_split", split * W / lw if split >= 0.0 else -1.0)
        setu(p, "u_split_a", min(max(float(split_a), 0.0), 1.0))
        setu(p, "u_split_o", min(max(float(split_o), 0.0), 1.0))
        setu(p, "u_split_w", min(max(float(split_w), 0.0), 1.0))
        setu(p, "u_rain", min(max(float(rain), 0.0), 1.0))
        setu(p, "u_storm", storm)
        setu(p, "u_fog", min(max(float(fog), 0.0), 1.0))
        setu(p, "u_clouds", min(max(float(clouds), 0.0), 1.0))
        setu(p, "u_sun", min(max(float(sun), 0.0), 1.0))
        setu(p, "u_slant", slant)
        setu(p, "u_ph", (ph[0], ph[1], ph[2], ph[3]))
        setu(p, "u_depth", float(kwargs.get('depth', 0.8) or 0.0))
        setu(p, "u_prebaked", float(kwargs.get('prebaked', 0.85) or 0.0))
        setu(self.p_light, "u_shadow", float(kwargs.get('shadow', 0.8) or 0.0))
        setu(p, "u_post", float(kwargs.get('post', 0.8) if kwargs.get('post') is not None else 0.8))
        setu(p, "u_neon", float(kwargs.get('neon', 1.0) or 0.0))
        _cam = kwargs.get('cam') or (0.0, 0.0, 0.0, 0.0)
        setu(p, "u_cam", tuple(float(_cam[i]) for i in range(4)))
        setu(p, "u_tilt", max(0.0, min(1.0, float(kwargs.get('tilt', 0.55) or 0.0))))
        self.v_comp.render(TRI, 3)

        # 4) present
        self._have_frame = True
        self._present()
        pygame.display.flip()

    def _down(self, src, dst, sw, sh):
        dst.use()
        src.use(7)
        self._set(self.p_down, "u_texel", (1.0 / sw, 1.0 / sh))
        self.v_down.render(self._mgl.TRIANGLES, 3)

    def _blur(self, ta, fa, tb, fb, w, h):
        fb.use()
        ta.use(7)
        self._set(self.p_blur, "u_dir", (1.0 / w, 0.0))
        self.v_blur.render(self._mgl.TRIANGLES, 3)
        fa.use()
        tb.use(7)
        self._set(self.p_blur, "u_dir", (0.0, 1.0 / h))
        self.v_blur.render(self._mgl.TRIANGLES, 3)

    def _present(self):
        ctx = self.ctx
        self.window_size = ws = pygame.display.get_window_size()
        ox, oy, vw, vh, scale = _letterbox(ws)
        ctx.screen.use()
        ctx.viewport = (0, 0, ws[0], ws[1])
        ctx.clear(0.0, 0.0, 0.0, 1.0)
        ctx.viewport = (ox, oy, vw, vh)
        self.t_scene.use(5)
        if "ui" in self._tex:
            self._tex["ui"].use(2)
        self._set(self.p_pres, "u_scale", float(scale))
        self.v_pres.render(self._mgl.TRIANGLES, 3)

    def screenshot(self, path):
        """Save the last presented window image as PNG."""
        if not self._have_frame:
            return False
        self._present()               # redraw into the back buffer (no flip) and read it
        ws = self.window_size
        self.ctx.finish()
        data = self.ctx.screen.read(viewport=(0, 0, ws[0], ws[1]), components=3, alignment=1)
        img = pygame.image.frombytes(data, (ws[0], ws[1]), "RGB", True)
        pygame.image.save(img, path)
        return True


# ====================================================================== software fallback
class SoftRenderer(_Base):
    is_gl = False
    gpu = "software (pygame)"

    def __init__(self, fullscreen=True, vsync=True):
        self._vsync = 1 if vsync else 0
        self.fullscreen = bool(fullscreen)
        self._open()
        pygame.display.set_caption(CAPTION)
        self._lm = pygame.Surface((W // 4, H // 4))
        self._lm_big = pygame.Surface((W, H))
        self._gl_small = pygame.Surface((W // 4, H // 4))
        self._gl_big = pygame.Surface((W, H))
        self._tmp = pygame.Surface((W, H))
        self._spr_cache = {}
        self._base = self._radial(64)
        rnd = random.Random(7)
        self._flakes = [(rnd.random() * W, rnd.random() * H, rnd.choice((1, 1, 2, 2, 3)), 40 + rnd.random() * 120,
                         rnd.random() * 6.28) for _ in range(260)]
        self._hurt = None

    def _open(self):
        flags = pygame.SCALED | (pygame.FULLSCREEN if self.fullscreen else pygame.RESIZABLE)
        try:
            self.screen = pygame.display.set_mode((W, H), flags, vsync=self._vsync)
        except pygame.error:
            try:
                self.screen = pygame.display.set_mode((W, H), flags)
            except pygame.error:
                self.screen = pygame.display.set_mode((W, H))
        self.window_size = pygame.display.get_window_size()

    @staticmethod
    def _radial(rad):
        s = pygame.Surface((rad * 2, rad * 2))
        for i in range(rad, 0, -1):
            a = 1.0 - (i / rad) ** 2
            v = int(255 * a * a)
            pygame.draw.circle(s, (v, v, v), (rad, rad), i)
        return s

    def to_internal(self, pos):           # pygame.SCALED already reports internal coordinates
        return (min(max(float(pos[0]), 0.0), W - 1.0), min(max(float(pos[1]), 0.0), H - 1.0))

    def toggle_fullscreen(self):
        try:
            pygame.display.toggle_fullscreen()
            self.fullscreen = not self.fullscreen
        except Exception:
            pass
        self._refresh_size()

    def _light_sprite(self, r, col, inten):
        d = max(4, int(r / 2) // 4 * 4)       # diameter at 1/4 res, bucketed
        c = (min(255, int(col[0] * inten) // 16 * 16), min(255, int(col[1] * inten) // 16 * 16),
             min(255, int(col[2] * inten) // 16 * 16))
        key = (d, c)
        s = self._spr_cache.get(key)
        if s is None:
            if len(self._spr_cache) > 400:
                self._spr_cache.clear()
            s = pygame.transform.smoothscale(self._base, (d, d))
            s.fill(c, special_flags=pygame.BLEND_RGB_MULT)
            self._spr_cache[key] = s
        return s

    def render(self, frame, glow, ui, occ, lights, *, ambient=(0.3, 0.32, 0.46), split_x=None,
               time=0.0, shake=(0.0, 0.0), flash=0.0, flash_color=(1, 1, 1), hurt=0.0, snow=1.0,
               wind=0.3, aberration=1.0, desaturate=0.0, lighting=True,
               rain=0.0, storm=0.0, fog=0.0, clouds=0.0, sun=0.0, view=None, split_a=1.0, **kwargs):
        scr = self.screen
        if view and int(view[0]) < W:            # camera zoom: scale the used part of the world layers up
            try:
                lw, lh = max(64, int(view[0])), max(36, int(view[1]))
                z = W / lw
                if not hasattr(self, '_zf'):
                    self._zf = pygame.Surface((W, H))
                    self._zg = pygame.Surface((W, H))
                frame = pygame.transform.scale(frame.subsurface((0, 0, lw, lh)), (W, H), self._zf)
                glow = pygame.transform.scale(glow.subsurface((0, 0, lw, lh)), (W, H), self._zg)
                lights = [(l[0] * z, l[1] * z, l[2] * z) + tuple(l[3:]) for l in lights]
                if split_x is not None:
                    split_x = split_x * z
            except Exception:
                pass
        # Kamera-Neigung auch ohne GPU: echte Projektion der Weltflaeche.
        _tiltv = max(0.0, min(1.0, float(kwargs.get('tilt', 0.55) or 0.0)))
        if _tilt is not None and _tiltv > 0.001:
            if not hasattr(self, '_twf'):
                self._twf = pygame.Surface((W, H)); self._twg = pygame.Surface((W, H))
            _sx = int(split_x) if split_x is not None else None
            frame = _tilt.warp_surface(frame, self._twf, _tiltv, _sx)
            glow = _tilt.warp_surface(glow, self._twg, _tiltv, _sx)
            _nl = []
            for l in lights:
                _hw = (int(split_x) if split_x is not None else W)
                _ox = _hw if (split_x is not None and l[0] >= split_x) else 0
                _px, _py = _tilt.project(l[0] - _ox, l[1], _hw, H, _tiltv)
                _sc = _tilt.scale_at(l[1], H, _tiltv)
                _nl.append((_px + _ox, _py, l[2] * _sc) + tuple(l[3:]))
            lights = _nl
        off = (int(shake[0]), int(shake[1]))
        if off != (0, 0):
            scr.fill((0, 0, 0))
        scr.blit(frame, off)
        if lighting:
            lm = self._lm
            k = 255.0 * (1.0 - 0.2 * clouds) * (1.0 + 0.5 * sun)
            lm.fill((min(255, int(ambient[0] * k * (1.0 + 0.25 * sun))), min(255, int(ambient[1] * k)),
                     min(255, int(ambient[2] * k * (1.0 - 0.2 * sun)))))
            for l in lights[:MAX_LIGHTS * 2]:
                x, y, r, col, inten = l[0], l[1], l[2], l[3], l[4]
                view = l[5] if len(l) > 5 else -1
                if r <= 2 or x + r < 0 or y + r < 0 or x - r > W or y - r > H:
                    continue
                spr = self._light_sprite(r, col, inten)
                hw = spr.get_width() // 2
                clip = None
                if split_x is not None:
                    side = view if view >= 0 else (1 if x >= split_x else 0)
                    sx = int(split_x) // 4
                    clip = pygame.Rect(0, 0, sx, H // 4) if side == 0 else pygame.Rect(sx, 0, W // 4 - sx, H // 4)
                lm.set_clip(clip)
                lm.blit(spr, (int(x / 4) - hw, int(y / 4) - hw), special_flags=pygame.BLEND_RGB_ADD)
            lm.set_clip(None)
            pygame.transform.smoothscale(lm, (W, H), self._lm_big)
            scr.blit(self._lm_big, off, special_flags=pygame.BLEND_RGB_MULT)
        scr.blit(glow, off, special_flags=pygame.BLEND_RGB_ADD)
        # cheap bloom, scaled by post option (im Menue ohne Lighting: kein Bloom,
        # das war ein Vollbild-smoothscale + ADD pro Frame fuer fast nichts)
        _post=float(kwargs.get('post',0.8) if kwargs.get('post') is not None else 0.8)
        if not lighting:
            _post = 0.0
        if _post>0.01:
            pygame.transform.scale(glow, (W // 4, H // 4), self._gl_small)
            pygame.transform.smoothscale(self._gl_small, (W, H), self._gl_big)
            self._gl_big.set_alpha(int(255*min(1.0,_post)))
            scr.blit(self._gl_big, off, special_flags=pygame.BLEND_RGB_ADD)
            self._gl_big.set_alpha(None)
        if fog > 0.02:
            self._tmp.fill((int(ambient[0] * 200), int(ambient[1] * 200), int(ambient[2] * 200)))
            self._tmp.set_alpha(int(110 * min(1.0, fog)))
            scr.blit(self._tmp, (0, 0))
            self._tmp.set_alpha(None)
        weff = wind * (1.0 + 1.5 * storm)
        # weather lives in the world (same cam offsets as the GL path), per split half:
        # moving the camera must move flakes with the world, never stick them to the screen.
        _cam = kwargs.get('cam') or (0.0, 0.0, 0.0, 0.0)
        _halves = [(0, W, _cam[0], _cam[1])]
        if split_x is not None:
            _sx = int(split_x)
            _halves = [(0, _sx, _cam[0], _cam[1]), (_sx, W, _cam[2], _cam[3])]
        for _x0, _x1, _cx, _cy in _halves:
            _hw = max(1, _x1 - _x0)
            scr.set_clip((_x0, 0, _hw, H))
            if rain > 0.01:
                n = int(len(self._flakes) * min(1.0, rain * (1.0 + 0.5 * storm)))
                sl = weff * (0.3 + 0.5 * storm)
                for i in range(n):
                    fx_, fy, sz, sp, ph = self._flakes[i]
                    par = 0.55 + 0.15 * sz          # far drops parallax less than near ones
                    y = (fy - _cy * par + time * (900 + sp * 6) * (1.0 + storm)) % (H + 40) - 20
                    x = _x0 + (fx_ * 1.3 - _cx * par + y * sl) % _hw
                    ln = 10 + sz * 6
                    pygame.draw.line(scr, (110, 125, 150), (int(x), int(y)), (int(x - sl * ln), int(y - ln)))
            if snow > 0.01:
                n = int(len(self._flakes) * min(1.0, snow))
                for i in range(n):
                    fx_, fy, sz, sp, ph = self._flakes[i]
                    par = 0.45 + 0.18 * sz
                    x = _x0 + (fx_ - _cx * par + time * sp * weff * 1.4 + math.sin(time * 1.3 + ph) * 8) % _hw
                    y = (fy - _cy * par + time * sp * (1.0 + storm)) % H
                    v = 120 + sz * 30
                    if sz <= 1:
                        if _x0 <= int(x) < _x1 and 0 <= int(y) < H:
                            scr.set_at((int(x), int(y)), (v, v, v + 20))
                    else:
                        pygame.draw.circle(scr, (v, v, min(255, v + 20)), (int(x), int(y)), sz - 1)
        scr.set_clip(None)
        if desaturate > 0.02 and hasattr(pygame.transform, "grayscale"):
            try:
                g = pygame.transform.grayscale(scr, self._tmp)
                g.set_alpha(int(255 * min(1.0, desaturate)))
                scr.blit(g, (0, 0))
                g.set_alpha(None)
            except Exception:
                pass
        if split_x is not None:
            pygame.draw.line(scr, (30, 180, 220), (int(split_x) - 2, 0), (int(split_x) - 2, H))
            pygame.draw.line(scr, (220, 50, 180), (int(split_x) + 1, 0), (int(split_x) + 1, H))
            pygame.draw.line(scr, (5, 5, 10), (int(split_x) - 1, 0), (int(split_x) - 1, H), 2)
        if hurt > 0.01:
            if self._hurt is None:
                small = pygame.Surface((64, 36), pygame.SRCALPHA)
                for yy in range(36):
                    for xx in range(64):
                        d = math.hypot((xx - 31.5) / 32.0, (yy - 17.5) / 18.0)
                        a = max(0.0, min(1.0, (d - 0.55) / 0.6))
                        small.set_at((xx, yy), (200, 10, 20, int(200 * a)))
                self._hurt = pygame.transform.smoothscale(small, (W, H))
            self._hurt.set_alpha(int(255 * min(1.0, hurt) * (0.72 + 0.28 * math.sin(time * 9.0))))
            scr.blit(self._hurt, (0, 0))
        if flash > 0.01:
            fc = flash_color
            m = 255.0 if max(fc) <= 1.0 else 1.0
            self._tmp.fill((min(255, int(fc[0] * m * flash)), min(255, int(fc[1] * m * flash)),
                            min(255, int(fc[2] * m * flash))))
            scr.blit(self._tmp, (0, 0), special_flags=pygame.BLEND_RGB_ADD)
        scr.blit(ui, (0, 0))
        pygame.display.flip()

    def screenshot(self, path):
        try:
            pygame.image.save(self.screen, path)
            return True
        except Exception:
            return False


# ====================================================================== factory
def create(fullscreen=True, vsync=True):
    """Open the game window and return a renderer (GLRenderer, or SoftRenderer as fallback)."""
    if not pygame.get_init():
        pygame.init()
    if not pygame.display.get_init():
        pygame.display.init()
    if not os.environ.get("NEONFROST_SOFT"):
        try:
            return GLRenderer(fullscreen, vsync)
        except Exception as exc:  # no moderngl / no GL 3.3 / shader error -> software path
            print("[fx] OpenGL renderer unavailable (%s: %s) - using software fallback"
                  % (type(exc).__name__, exc))
            try:
                pygame.display.quit()
            except Exception:
                pass
            pygame.display.init()
    return SoftRenderer(fullscreen, vsync)
