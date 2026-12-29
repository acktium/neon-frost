"""NEON FROST - schwenkbare Kamera: Draufsicht -> leicht 3D (Pitch).

Echte Lochkamera-Projektion der Bodenebene, keine Zoom-Attrappe:
Die Kamera steht ueber einem Fokuspunkt der Welt und senkt ihren Blick
von fast senkrecht (tilt=0, bisherige Draufsicht) auf etwa 52 Grad
(tilt=1, Blick in die Ferne). Ferne Bodenpunkte ruecken zusammen und
werden schmaler, nahe werden groesser, oben entsteht ein Horizont mit
Skyline, und Hoehe (Gebaeude, Props) schiebt Punkte sichtbar nach oben.
Gameplay, Kollision und Weltkoordinaten bleiben unveraendert; nur das
Bild wird projiziert. Dieselbe Mathematik laeuft im GLSL-Composite
(fx.py) und hier fuer Eingabe, UI-Anker und den Software-Renderer.

Koordinaten: "view px" = logische Weltpixel relativ zur Kameraecke
(0..vw, 0..vh), wie sie draw_view zeichnet. project() macht daraus
Bildschirm-logische Pixel derselben View-Groesse, unproject() umgekehrt.
"""
import math

TILT_MIN = 0.0
TILT_MAX = 1.0
TILT_DEFAULT = 0.55
TILT_STEPS = (0.0, 0.3, 0.55, 0.8, 1.0)
TILT_NAMES = ('Draufsicht', 'Leicht', 'Normal', 'Stark', 'Fernsicht')
FOCUS_Y = 0.56          # Fokuspunkt als Anteil der View-Hoehe
_DIST = 0.95            # horizontaler Kameraabstand zum Fokus, in View-Hoehen


def clamp_tilt(t):
    try:
        t = float(t)
    except Exception:
        return TILT_DEFAULT
    if not math.isfinite(t):
        return TILT_DEFAULT
    return max(TILT_MIN, min(TILT_MAX, t))


def tilt_name(t):
    t = clamp_tilt(t)
    i = min(range(len(TILT_STEPS)), key=lambda k: abs(TILT_STEPS[k] - t))
    return TILT_NAMES[i]


def tilt_step(t, d):
    """Naechste benannte Stufe in Richtung d (+1 ferner / -1 Draufsicht)."""
    t = clamp_tilt(t)
    if d > 0:
        for s in TILT_STEPS:
            if s > t + 0.01:
                return s
        return TILT_MAX
    if d < 0:
        for s in reversed(TILT_STEPS):
            if s < t - 0.01:
                return s
        return TILT_MIN
    return TILT_DEFAULT


def _cam(vh, tilt):
    """(L, H, R, cosA, sinA, fy): Kamera-Geometrie fuer diese Neigung."""
    q = clamp_tilt(tilt)
    alpha = math.radians(88.5 - 36.5 * (q ** 1.3))   # 88.5 Grad -> 52 Grad
    L = _DIST * vh
    H = L * math.tan(alpha)
    R = math.hypot(L, H)
    return L, H, R, math.cos(alpha), math.sin(alpha), FOCUS_Y * vh


def scale_at(y, vh, tilt):
    """Bildmassstab der Bodenebene in View-Zeile y (1.0 am Fokus)."""
    if clamp_tilt(tilt) <= 0.001 or vh <= 0:
        return 1.0
    L, H, R, ca, sa, fy = _cam(vh, tilt)
    depth = (L + (fy - y)) * ca + H * sa
    return R / max(1.0, depth)


def project(x, y, vw, vh, tilt, height=0.0):
    """View-Punkt (x, y) mit Hoehe height px -> Bildschirm-View-Punkt."""
    if clamp_tilt(tilt) <= 0.001 or vw <= 0 or vh <= 0:
        return float(x), float(y - height)
    L, H, R, ca, sa, fy = _cam(vh, tilt)
    u = L + (fy - y)
    depth = u * ca + (H - height) * sa
    if depth < 1.0:
        depth = 1.0
    scale = R / depth
    perp = -u * sa + (H - height) * ca
    return vw / 2.0 + (x - vw / 2.0) * scale, fy + perp * scale


def unproject(sx, sy, vw, vh, tilt):
    """Bildschirm-View-Punkt -> Bodenpunkt in View-Koordinaten.

    Zeilen ueber dem Horizont liefern y < 0 (ferne Stadt/Skyline);
    Aufrufer entscheiden, was sie damit tun (Zielen klemmt, Shader malt
    Skyline statt schwarzer Leere).
    """
    if clamp_tilt(tilt) <= 0.001 or vw <= 0 or vh <= 0:
        return float(sx), float(sy)
    L, H, R, ca, sa, fy = _cam(vh, tilt)
    r = (sy - fy) / R
    den = sa + r * ca
    if den < 0.02:
        den = 0.02
    u = H * (ca - r * sa) / den
    y = fy - (u - L)
    depth = u * ca + H * sa
    scale = R / max(1.0, depth)
    return vw / 2.0 + (sx - vw / 2.0) / max(0.05, scale), y


def horizon_y(vh, tilt):
    """Bildzeile, ab der der Boden beginnt (darueber: Skyline)."""
    if clamp_tilt(tilt) <= 0.001:
        return 0.0
    return project(0.0, 0.0, 100.0, vh, tilt)[1]


def facade_extra(building_h, tilt):
    """Zusaetzliche Fassadenhoehe in Quellpixeln fuer diese Neigung.

    Bei Draufsicht 0 (bisheriges Bild), bei Fernsicht die volle
    Gebaeudehoehe: Die Suedfassade waechst mit dem Schwenken, statt
    dass nur das fertige Bild verzerrt wird.
    """
    return max(0.0, float(building_h)) * 0.85 * math.sqrt(clamp_tilt(tilt))  # gedaempft: Fassade darf Gehweg/Interieur nicht fressen


def building_height(tx, ty, run_len=1):
    """Deterministische Gebaeudehoehe (Quell-px) fuer eine Wandzeile.

    Lange Reihen = groessere Haeuser; Hash streut 55..150 px, damit
    Hochhaeuser neben flachen Bauten stehen statt Einheitsbloecke.
    Fenster (11x15) und Figuren (~52 px) bleiben der Massstab.
    """
    h = (int(tx) * 2654435761 + int(ty) * 40503 + int(run_len) * 97) & 0xFFFFFFFF
    h ^= h >> 15
    h = (h * 2246822519) & 0xFFFFFFFF
    h ^= h >> 13
    base = 55 + (h % 70)
    return base + min(45, max(0, int(run_len) - 4) * 5)


def ease(current, target, dt, rate=7.0):
    """Sanftes Nachziehen ohne Ueberschwingen; dt<=0 = stehen bleiben."""
    current, target = clamp_tilt(current), clamp_tilt(target)
    if dt <= 0 or current == target:
        return current
    f = 1.0 - math.exp(-rate * min(0.1, dt))
    out = current + (target - current) * f
    return target if abs(target - out) < 0.0015 else out


def warp_surface(src, dst, tilt, split_x=None, seed=1):
    """Software-Projektion einer fertigen Weltflaeche (Fallback-Renderer).

    Zeilenstreifen werden aus der inversen Projektion geholt und in der
    Breite skaliert; ueber dem Horizont malt eine Skyline statt Schwarz.
    split_x: linke Kante der rechten Haelfte oder None.
    """
    import pygame
    w, h = dst.get_size()
    if clamp_tilt(tilt) <= 0.001:
        dst.blit(src, (0, 0))
        return dst
    halves = [(0, w)] if not split_x else [(0, int(split_x)), (int(split_x), w)]
    dst.fill((10, 14, 26))
    strip = 3
    for x0, x1 in halves:
        hw = max(1, x1 - x0)
        hy = int(horizon_y(h, tilt))
        if hy > 0:
            _skyline(dst, x0, x1, hy, seed + x0)
        for sy in range(max(0, hy), h, strip):
            _sx, src_y = unproject(hw / 2.0, sy + strip / 2.0, hw, h, tilt)
            if src_y >= h:
                continue
            src_y = max(0.0, src_y)
            scale = scale_at(src_y, h, tilt)
            sw = max(1, int(round(hw / max(0.05, scale))))
            # Quellstreifen mittig holen; Raender klemmen (Ferne wird
            # zusaetzlich im Shader/Soft-Licht abgedunkelt, kein Schwarz).
            cx = x0 + hw // 2
            rx = max(0, min(w - 1, cx - sw // 2))
            rw = max(1, min(sw, w - rx))
            row = src.subsurface((rx, int(src_y), rw, min(strip, h - int(src_y))))
            if rw != hw or row.get_height() != strip:
                row = pygame.transform.scale(row, (hw, strip))
            dst.blit(row, (x0, sy))
    return dst


def _skyline(dst, x0, x1, hy, seed):
    """Ferne Stadt ueber dem Horizont: Silhouetten, Fenster, Neon."""
    import pygame
    w = x1 - x0
    for i in range(hy):
        f = i / max(1, hy)
        col = (int(8 + 14 * f), int(12 + 16 * f), int(26 + 26 * f))
        dst.fill(col, (x0, i, w, 1))
    rng_state = (int(seed) * 2654435761) & 0xFFFFFFFF

    def rnd(n):
        nonlocal rng_state
        rng_state ^= (rng_state << 13) & 0xFFFFFFFF
        rng_state ^= rng_state >> 17
        rng_state ^= (rng_state << 5) & 0xFFFFFFFF
        return rng_state % max(1, n)

    neon = [(0, 190, 220), (255, 70, 160), (255, 170, 60), (90, 255, 170)]
    for layer, (dark, hmin, hmax) in enumerate(((26, 30, 78), (16, 18, 52))):
        x = x0 - rnd(30)
        while x < x1:
            bw = 26 + rnd(54)
            bh = hmin + rnd(max(2, hmax - hmin))
            top = hy - bh
            col = (dark, dark + 6, dark + 18)
            dst.fill(col, (x, top, bw, bh))
            if rnd(3) == 0:
                dst.fill(neon[rnd(len(neon))], (x + 3, top + 4, 3, max(6, bh - 14)))
            for wy in range(top + 6, hy - 5, 9):
                for wx in range(x + 5, x + bw - 5, 9):
                    if rnd(100) < 42:
                        c = (255, 205, 130) if rnd(4) else (140, 220, 255)
                        dst.fill(tuple(v // (2 + layer) for v in c), (wx, wy, 4, 5))
            x += bw + 2 + rnd(10)
