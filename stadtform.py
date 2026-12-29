"""NEON FROST - Stadtform statt Blockraster (rein, ohne pygame).

Jede Ebene bekommt eine handgesetzte Formensprache: eine diagonale
Service-Gasse, ein Ringhof, Marktachsen, Arkadenbaender, eine
Kaimauer-Kurve, Dockschienen, konzentrische Plaza-Ringe, ein
Campus-Quad, die Tower-Achse oder der Panorama-Ring. Die Formen
sind keine Deko-Tapete: levelgen setzt entlang ihrer Kanten echte
Props (Baenke, Pflanzen, Kisten, Lampen, Neon) als Deckung und
Massstab, und game.py zeichnet sie mit weichen Kanten in den Boden.
Dazu kommen Raum-Inlays je Raumart (Teppich, Tanzflaeche, Gang,
Teppichinsel, Laborring, Tresorring, Gefahrenbahn), damit
Innenraeume lesbar eine Funktion haben statt leerer Rechtecke.

Alle Koordinaten sind Kachel-Koordinaten (float, Mitte = .5).
"""
import math

# Ebene -> (Motivname, Prop-Arten an den Kanten, Farbrolle)
MOTIFS = {
    1: ('servicegasse', ('streetlamp', 'plant', 'crate', 'bench'), 'warm'),
    2: ('ringhof', ('bench', 'plant', 'streetlamp', 'crate'), 'warm'),
    3: ('marktachsen', ('neon_sign', 'bench', 'plant', 'crate'), 'neon'),
    4: ('arkaden', ('streetlamp', 'plant', 'bench', 'neon_sign'), 'cool'),
    5: ('kaimauer', ('streetlamp', 'crate', 'bench', 'plant'), 'harbor'),
    6: ('dockschienen', ('crate', 'streetlamp', 'barrel', 'bench'), 'harbor'),
    7: ('plaza-ringe', ('bench', 'plant', 'neon_sign', 'streetlamp'), 'neon'),
    8: ('campus-quad', ('plant', 'bench', 'streetlamp', 'neon_sign'), 'cool'),
    9: ('tower-achse', ('streetlamp', 'plant', 'bench', 'neon_sign'), 'tower'),
    10: ('panorama-ring', ('neon_sign', 'plant', 'bench', 'streetlamp'), 'tower'),
}

ROLE_COLORS = {
    'warm': (255, 190, 120),
    'neon': (255, 90, 200),
    'cool': (110, 200, 255),
    'harbor': (255, 170, 80),
    'tower': (255, 110, 110),
}

ROOM_INLAYS = {
    # kind -> (Form, Farbrolle, Staerke 0..1)
    'home': ('rug', 'warm', 0.55),
    'bar': ('dance', 'neon', 0.8),
    'shop': ('aisle', 'cool', 0.6),
    'office': ('carpet', 'cool', 0.45),
    'police': ('carpet', 'cool', 0.5),
    'lab': ('labring', 'cool', 0.75),
    'vault': ('vaultring', 'tower', 0.85),
    'factory': ('hazard', 'harbor', 0.7),
    'hideout': ('mat', 'warm', 0.5),
    'secret': ('vaultring', 'neon', 0.6),
    'arena': ('arenaring', 'tower', 0.9),
}


def motif(floor):
    return MOTIFS.get(int(floor), MOTIFS[1])


def _band(points, width, role, kind='band'):
    return {'kind': kind, 'points': [(float(x), float(y)) for x, y in points],
            'width': float(width), 'role': role}


def _ring(cx, cy, rx, ry, width, role):
    pts = []
    for i in range(49):
        a = i / 48.0 * math.tau
        pts.append((cx + math.cos(a) * rx, cy + math.sin(a) * ry))
    return _band(pts, width, role, 'ring')


def _arc(cx, cy, rx, ry, a0, a1, width, role):
    pts = []
    for i in range(33):
        a = a0 + (a1 - a0) * i / 32.0
        pts.append((cx + math.cos(a) * rx, cy + math.sin(a) * ry))
    return _band(pts, width, role, 'arc')


def _curve(p0, p1, p2, width, role):
    pts = []
    for i in range(33):
        t = i / 32.0
        x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0]
        y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]
        pts.append((x, y))
    return _band(pts, width, role, 'curve')


def shapes(floor, w, h, plaza, start, exit_, snap=None):
    """Handgesetzte Formen je Ebene, an Platz/Start/Aufzug verankert.

    plaza/start/exit_ in Kachel-Koordinaten; plaza ist ein Rect oder None.
    Rueckgabe: Liste von Baendern/Ringen/Boegen/Kurven in Kacheln.
    """
    name, _props, role = motif(floor)
    if plaza:
        px, py, pw, ph = plaza
        cx, cy = px + pw / 2.0, py + ph / 2.0
        rx, ry = max(2.5, pw * 0.34), max(2.2, ph * 0.34)
    else:
        cx, cy = w / 2.0, h / 2.0
        rx, ry = w * 0.18, h * 0.18
    sx, sy = start
    ex, ey = exit_
    out = []
    if name == 'servicegasse':
        # Diagonale von Startseite zum Platz, dann zum Aufzug: die Gasse
        # bricht das Raster und ist die ruhige Route durch die Ebene.
        out.append(_curve((sx, sy), (cx - rx, cy + ry * 1.4), (cx, cy), 1.15, role))
        out.append(_curve((cx, cy), (cx + rx * 1.3, cy - ry), (ex, ey), 1.0, role))
        out.append(_ring(cx, cy, rx * 0.72, ry * 0.72, 0.55, role))
    elif name == 'ringhof':
        out.append(_ring(cx, cy, rx, ry, 0.9, role))
        out.append(_ring(cx, cy, rx * 0.58, ry * 0.58, 0.5, role))
        out.append(_band([(sx, sy), (cx - rx, cy)], 0.8, role))
        out.append(_band([(cx + rx, cy), (ex, ey)], 0.8, role))
    elif name == 'marktachsen':
        out.append(_band([(cx - rx * 1.7, cy), (cx + rx * 1.7, cy)], 1.25, role))
        out.append(_band([(cx, cy - ry * 1.7), (cx, cy + ry * 1.7)], 1.25, role))
        out.append(_ring(cx, cy, rx * 0.82, ry * 0.82, 0.55, role))
        out.append(_arc(cx, cy, rx * 1.35, ry * 1.35, -0.4, 2.4, 0.45, role))
    elif name == 'arkaden':
        for k in (-1, 0, 1):
            yy = cy + k * ry * 1.15
            out.append(_curve((max(2.0, cx - rx * 2.2), yy + (1.2 if k else -0.8)),
                              (cx, yy - 1.6), (min(w - 2.0, cx + rx * 2.2), yy + (1.2 if k else -0.8)),
                              0.85, role))
        out.append(_band([(sx, sy), (cx, cy)], 0.75, role))
    elif name == 'kaimauer':
        out.append(_curve((2.5, cy + ry * 1.8), (cx, cy - ry * 0.4),
                          (w - 2.5, cy + ry * 1.5), 1.5, role))
        out.append(_curve((2.5, cy + ry * 2.3), (cx, cy + ry * 0.2),
                          (w - 2.5, cy + ry * 2.0), 0.5, role))
        out.append(_ring(cx, cy, rx * 0.7, ry * 0.7, 0.5, role))
    elif name == 'dockschienen':
        for k in (-1, 0, 1):
            out.append(_band([(sx + k * 1.6, sy), (cx + k * 2.6, cy),
                              (ex + k * 1.6, ey)], 0.42, role, 'rail'))
        out.append(_arc(cx, cy, rx * 1.15, ry * 1.15, 0.2, 5.6, 0.6, role))
    elif name == 'plaza-ringe':
        for f, wd in ((1.25, 0.95), (0.92, 0.6), (0.6, 0.45)):
            out.append(_ring(cx, cy, rx * f, ry * f, wd, role))
        out.append(_band([(sx, sy), (cx - rx * 1.25, cy)], 0.9, role))
        out.append(_band([(cx + rx * 1.25, cy), (ex, ey)], 0.9, role))
    elif name == 'campus-quad':
        out.append(_band([(cx - rx * 1.5, cy - ry * 1.4), (cx + rx * 1.5, cy + ry * 1.4)], 1.0, role))
        out.append(_band([(cx - rx * 1.5, cy + ry * 1.4), (cx + rx * 1.5, cy - ry * 1.4)], 1.0, role))
        out.append(_ring(cx, cy, rx * 0.78, ry * 0.78, 0.55, role))
    elif name == 'tower-achse':
        out.append(_band([(sx, sy), (cx, cy), (ex, ey)], 1.35, role))
        out.append(_arc(cx, cy, rx * 1.2, ry * 1.2, 3.4, 6.0, 0.55, role))
        out.append(_arc(cx, cy, rx * 1.2, ry * 1.2, 0.3, 2.8, 0.55, role))
        out.append(_ring(cx, cy, rx * 0.55, ry * 0.55, 0.45, role))
    else:  # panorama-ring
        out.append(_ring(cx, cy, rx * 1.3, ry * 1.3, 1.0, role))
        out.append(_ring(cx, cy, rx * 0.85, ry * 0.85, 0.55, role))
        out.append(_curve((sx, sy), (cx - rx, cy + ry), (cx, cy), 0.9, role))
        out.append(_curve((cx, cy), (cx + rx, cy - ry), (ex, ey), 0.9, role))
    comp = composition(floor)
    for i, s in enumerate(out):
        _tag(s, 'motif', comp['palette'][i % 2], 0.62)
    # Motive nur lokal an der Landmarke: lange Diagonalen durch Gebaeude
    # waren Kritzelei; die echte Achse ist die Strassenroute (levelgen).
    out = [sh for sh in out if max(x for x, y in sh['points']) - min(x for x, y in sh['points']) <= 19
           and max(y for x, y in sh['points']) - min(y for x, y in sh['points']) <= 15]
    out = composition_shapes(floor, w, h, plaza, start, exit_, snap) + out
    # Alles im Karteninneren halten (Rand bleibt Stadtmasse).
    for s in out:
        s['points'] = [(min(max(x, 1.2), w - 1.2), min(max(y, 1.2), h - 1.2))
                       for x, y in s['points']]
        s['motif'] = name
    return out


# ---------------------------------------------------------------- Handdesign
# Jede Ebene ist eine feste, handgesetzte Komposition: Skelett (Maske,
# Blockbreiten/-hoehen, Gassen) ist immer gleich, keine Spiegelung, kein
# Zufalls-Layout. Variiert nur Innenleben: Raumarten, Moebel, Missionen,
# Gegner, Details. Palette = (Haupt, Akzent, Ruhe, Landmarke).
# landmark/quiet/discovery = relative Kartenpunkte (Blickziel, ruhige Zone,
# Entdeckungsraum), bend = Knick der Hauptachse Start->Landmarke->Aufzug.
COMPOSITIONS = {
 1: dict(title='Die Gasse', season='winter', mask=('S##.','..#.','.###'),
         cw=(11,10,12,10), rh=(8,9,8), vgaps=(3,4,3), hgaps=(3,3),
         palette=((255,190,120),(110,220,255),(70,90,140),(255,240,200)),
         landmark=(0.58,0.46), bend=(0.34,0.72), quiet=(0.22,0.24), discovery=(0.82,0.78)),
 2: dict(title='Der Block', season='spring', mask=('####','#MM#','####'),
         cw=(10,12,10,11), rh=(8,9,8), vgaps=(3,3,3), hgaps=(5,3),
         palette=((70,235,165),(255,120,205),(35,95,90),(255,245,210)),
         landmark=(0.50,0.50), bend=(0.30,0.30), quiet=(0.16,0.82), discovery=(0.86,0.18)),
 3: dict(title='Der Markt', season='summer', mask=('####','#MM#','###.'),
         cw=(11,10,12,10), rh=(8,13,8), vgaps=(3,4,3), hgaps=(3,5), stalls=True,
         palette=((255,90,200),(255,210,90),(90,70,140),(255,255,235)),
         landmark=(0.50,0.50), bend=(0.24,0.76), quiet=(0.84,0.84), discovery=(0.14,0.16)),
 4: dict(title='Die Arkaden', season='autumn', mask=('#####','#####','.####'),
         cw=(10,11,10,11,10), rh=(8,9,8), vgaps=(3,3,3,3), hgaps=(4,4),
         palette=((110,200,255),(255,150,80),(70,80,130),(230,245,255)),
         landmark=(0.52,0.48), bend=(0.28,0.24), quiet=(0.18,0.80), discovery=(0.86,0.76)),
 5: dict(title='Die Kais', season='spring', mask=('####','#~#~','#~#~'), void='water',
         cw=(12,11,12,11), rh=(9,10,9), vgaps=(5,5,5), hgaps=(5,5),
         palette=((255,185,70),(60,220,235),(25,75,105),(255,240,210)),
         landmark=(0.50,0.42), bend=(0.26,0.70), quiet=(0.14,0.18), discovery=(0.88,0.82)),
 6: dict(title='Das Trockendock', season='summer', mask=('S###','~~#~','~AA~'), void='water',
         cw=(12,13,12,13), rh=(9,10,14), vgaps=(5,5,5), hgaps=(5,5),
         palette=((255,105,55),(95,225,255),(45,55,85),(255,235,200)),
         landmark=(0.62,0.72), bend=(0.36,0.36), quiet=(0.16,0.84), discovery=(0.86,0.16)),
 7: dict(title='Die Plaza', season='autumn', mask=('S##.','#MM#','.###'),
         cw=(13,12,13,12), rh=(9,12,9), vgaps=(5,5,5), hgaps=(5,5),
         palette=((255,110,190),(255,190,90),(80,70,130),(255,250,230)),
         landmark=(0.52,0.50), bend=(0.28,0.28), quiet=(0.84,0.16), discovery=(0.16,0.84)),
 8: dict(title='Der Campus', season='winter', mask=('#.##','#M##','###.'),
         cw=(14,13,15,13), rh=(10,11,10), vgaps=(3,4,3), hgaps=(3,5),
         palette=((140,220,255),(255,200,130),(70,95,140),(240,250,255)),
         landmark=(0.42,0.50), bend=(0.24,0.76), quiet=(0.84,0.82), discovery=(0.86,0.16)),
 9: dict(title='Der Eingang', season='winter', mask=('##','##','##','##','FF'),
         cw=(14,13), rh=(9,10,9,10,15), vgaps=(3,), hgaps=(3,3,3,5),
         palette=((255,110,110),(255,215,160),(80,80,120),(255,245,235)),
         landmark=(0.50,0.78), bend=(0.50,0.58), quiet=(0.16,0.88), discovery=(0.86,0.30)),
 10: dict(title='Die Spitze', season='winter', mask=('.AA.','####','S##.'), void='sky',
          cw=(13,14,13,14), rh=(17,10,9), vgaps=(5,5,5), hgaps=(5,5),
          arena_w=28, panorama=True,
          palette=((255,90,110),(150,230,255),(70,70,115),(255,250,240)),
          landmark=(0.50,0.30), bend=(0.30,0.66), quiet=(0.86,0.84), discovery=(0.14,0.66)),
}

def composition(floor):
    return COMPOSITIONS.get(int(floor), COMPOSITIONS[1])

def _tag(shape, layer, color, alpha=1.0):
    shape['layer'] = layer
    shape['color'] = color
    shape['alpha'] = alpha
    return shape

def composition_shapes(floor, w, h, plaza, start, exit_, snap=None):
    """Meisterhafte Komposition: Hauptachse mit Knick, Schleife um die
    Landmarke, Gegen-Schleife, Ruhezone, Entdeckungs-Spirale, Blick-
    Strahlen und Deckungs-Rhythmus (Bogenstuecke mit Luecken)."""
    c = composition(floor)
    main, accent, quiet_c, land_c = c['palette']
    if plaza:
        px, py, pw, ph = plaza
        lx, ly = px + pw / 2.0, py + ph / 2.0
        rx, ry = min(6.2, max(3.0, pw * 0.30)), min(5.0, max(2.6, ph * 0.30))
    else:
        lx, ly = c['landmark'][0] * w, c['landmark'][1] * h
        rx, ry = w * 0.17, h * 0.17
    bx, by = c['bend'][0] * w, c['bend'][1] * h
    qx, qy = c['quiet'][0] * w, c['quiet'][1] * h
    dx, dy = c['discovery'][0] * w, c['discovery'][1] * h
    if snap:
        bx, by = snap(bx, by); qx, qy = snap(qx, qy); dx, dy = snap(dx, dy)
    sx, sy = start; ex, ey = exit_
    out = []
    # Weniger, dafuer lesbar: ein Medaillon um die Landmarke statt
    # Ring-Spam. Negativraum ist nur eine ruhige dunkle Fassung.
    out.append(_tag(_ring(lx, ly, rx * 1.28, ry * 1.28, 1.5, 'quiet'), 'negative', quiet_c, 0.30))
    out.append(_tag(_ring(lx, ly, rx, ry, 0.62, 'loop'), 'loop', main, 0.95))
    out.append(_tag(_ring(lx, ly, rx * 0.58, ry * 0.58, 0.34, 'loop'), 'loop', land_c, 0.8))
    # Hauptachse (levelgen ersetzt sie durch die echte Strassenroute).
    out.append(_tag(_curve((sx, sy), (bx, by), (lx, ly), 1.05, 'axis'), 'axis', accent, 1.0))
    out.append(_tag(_curve((lx, ly), ((lx + ex) / 2, (ly + ey) / 2 - ry), (ex, ey), 0.95, 'axis'), 'axis', accent, 0.9))
    # Vier Deckungsboegen mit grossen Luecken: Rhythmus, keine Mauer.
    for k in range(4):
        a0 = k * math.tau / 4.0 + 0.42
        out.append(_tag(_arc(lx, ly, rx * 1.16, ry * 1.16, a0, a0 + 0.72, 0.5, 'cover'), 'cover', main, 0.75))
    # Blick-Marken: kurze Ticks statt Strahlen durch die halbe Karte.
    for ang in (0.0, math.pi / 2, math.pi, 3 * math.pi / 2):
        out.append(_tag(_band([(lx + math.cos(ang) * rx * 1.34, ly + math.sin(ang) * ry * 1.34),
                               (lx + math.cos(ang) * rx * 1.58, ly + math.sin(ang) * ry * 1.58)],
                              0.30, 'sight'), 'sight', land_c, 0.8))
    # Ruhe = Hain-Kreis, Entdeckung = kleine Raute. Sofort unterscheidbar.
    out.append(_tag(_ring(qx, qy, 2.5, 2.1, 0.5, 'quiet'), 'quiet', quiet_c, 0.95))
    out.append(_tag(_ring(qx, qy, 1.35, 1.1, 0.32, 'quiet'), 'quiet', main, 0.65))
    dia = [(dx, dy - 2.5), (dx + 2.1, dy), (dx, dy + 2.5), (dx - 2.1, dy), (dx, dy - 2.5)]
    out.append(_tag(_band(dia, 0.48, 'discovery'), 'discovery', accent, 0.95))
    out.append(_tag(_band([(dx - 0.9, dy), (dx + 0.9, dy)], 0.3, 'discovery'), 'discovery', land_c, 0.8))
    for s in out:
        s['points'] = [(min(max(x, 1.2), w - 1.2), min(max(y, 1.2), h - 1.2)) for x, y in s['points']]
        s['motif'] = motif(floor)[0]
    return out

def handdesign_meta(floor, w, h, plaza, snap=None):
    c = composition(floor)
    if plaza:
        px, py, pw, ph = plaza
        lm = (px + pw / 2.0, py + ph / 2.0)
    else:
        lm = (c['landmark'][0] * w, c['landmark'][1] * h)
    return {'title': c['title'], 'season': c['season'], 'palette': c['palette'],
            'landmark': lm,
            'quiet': snap(c['quiet'][0] * w, c['quiet'][1] * h) if snap else (c['quiet'][0] * w, c['quiet'][1] * h),
            'discovery': snap(c['discovery'][0] * w, c['discovery'][1] * h) if snap else (c['discovery'][0] * w, c['discovery'][1] * h),
            'fixed': 'Skelett/Maske/Gassen/Landmarke/Achse/Schleifen/Palette',
            'varied': 'Raumarten/Moebel/Missionen/Gegner/Details'}

def edge_cells(shape, step=2.6):
    """Kachel-Zellen entlang einer Form (fuer Props an der Kante)."""
    pts = shape['points']
    cells, acc, last = [], 0.0, None
    for a, b in zip(pts, pts[1:]):
        seg = math.hypot(b[0] - a[0], b[1] - a[1])
        t = 0.0
        while t <= seg:
            acc += step if last is not None else 0.0
            x = a[0] + (b[0] - a[0]) * (t / seg if seg else 0.0)
            y = a[1] + (b[1] - a[1]) * (t / seg if seg else 0.0)
            cell = (int(x), int(y))
            if cell != last:
                cells.append(cell)
                last = cell
            t += step
    return cells


def room_inlay(room):
    """Inlay-Spezifikation fuer einen Raum (Rect in Kacheln)."""
    kind = room.get('kind', 'home')
    form, role, strength = ROOM_INLAYS.get(kind, ROOM_INLAYS['home'])
    x, y, w, h = room['rect']
    return {'kind': form, 'role': role, 'strength': strength,
            'rect': (x + 0.35, y + 0.35, max(0.6, w - 0.7), max(0.6, h - 0.7)),
            'cx': x + w / 2.0, 'cy': y + h / 2.0,
            'rx': max(0.8, w * 0.32), 'ry': max(0.8, h * 0.32)}
