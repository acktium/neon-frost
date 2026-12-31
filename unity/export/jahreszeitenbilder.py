"""Zeichnet die Bilder der Jahreszeiten und des Dachlebens und ergänzt sie in Content/sprites/sprites.json.

Aufruf im Ordner unity: python -I export/jahreszeitenbilder.py Content
season/mild/<kennung>    dasselbe Bild ohne Schnee und Eis, gilt außerhalb des Winters
season/<jahreszeit>/...  Bild nur für Frühling, Sommer oder Herbst; geht vor
Ergänzt nur: Vorhandene Einträge und ihre Leuchtstärken bleiben, wie sie sind. Läuft ohne Fenster.
"""
import glob
import json
import math
import os
import random
import sys

os.environ['SDL_VIDEODRIVER'] = 'dummy'
sys.dont_write_bytecode = True

import pygame

SEASONS = ('spring', 'summer', 'autumn')
CLEAR = (0, 0, 0, 0)
DARK = (22, 20, 32, 255)

# Boden, wo im Winter Schnee liegt: Grundfarbe, dunkle Halme, helle Halme, Tupfer.
GROUND = {
    'spring': ((84, 112, 74), (62, 90, 60), (112, 142, 88), ((236, 168, 200), (244, 226, 236), (222, 140, 184))),
    'summer': ((92, 110, 62), (70, 88, 52), (124, 138, 78), ((226, 196, 92), (206, 170, 84))),
    'autumn': ((98, 82, 58), (74, 62, 48), (122, 102, 66), ((206, 116, 48), (178, 74, 44), (214, 158, 62))),
}
BLOBS = {
    'spring': ((134, 74, 112), (206, 126, 166), (244, 186, 210)),
    'summer': ((34, 78, 50), (58, 118, 62), (104, 160, 78)),
    'autumn': ((128, 56, 36), (196, 98, 40), (232, 156, 62)),
}
BULBS = ((255, 206, 110), (90, 230, 255), (255, 96, 180), (140, 255, 160))


def surface(width, height, fill=CLEAR):
    image = pygame.Surface((width, height), pygame.SRCALPHA)
    image.fill(fill)
    return image


def near(color, amount, rng):
    shift = rng.randint(-amount, amount)
    return tuple(max(0, min(255, part + shift)) for part in color[:3]) + (255,)


# ---------------------------------------------------------------- Schnee entfernen

def is_snow(c):
    return c[3] > 0 and c[0] >= 196 and c[2] >= 222 and c[2] >= c[0]


def is_shade(c):
    return c[3] > 0 and c[0] >= 132 and c[2] >= 205 and c[2] - c[0] <= 90 and c[2] >= c[1]


def without_patches(image, steps=((0, 16), (16, 0), (0, -16), (-16, 0), (16, 16), (-16, -16), (0, 24), (24, 0)), depth=999):
    """Haufen auf Boden und Wandkronen: Was darunter liegt, kommt aus derselben Kachel ein Stück daneben."""
    width, height = image.get_size()
    marked = {(x, y) for x in range(width) for y in range(min(height, depth)) if is_snow(image.get_at((x, y)))}
    grown = list(marked)
    while grown:
        x, y = grown.pop()
        for at in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if at not in marked and 0 <= at[0] < width and 0 <= at[1] < min(height, depth) and is_shade(image.get_at(at)):
                marked.add(at)
                grown.append(at)
    result = image.copy()
    for x, y in marked:
        for dx, dy in steps:
            at = (x + dx, y + dy)
            if 0 <= at[0] < width and 0 <= at[1] < height and at not in marked and image.get_at(at)[3] > 0:
                result.set_at((x, y), image.get_at(at))
                break
    return result, len(marked)


def without_icicles(image):
    """Eiszapfen hängen schmal von der Oberkante, Schnee liegt am Wandfuß."""
    width, height = image.get_size()
    result = image.copy()
    marked = set()
    for x in range(width):
        for y in range(height // 2):
            if not (is_snow(image.get_at((x, y))) or is_shade(image.get_at((x, y)))):
                if y > 0:
                    break
                continue
            left, right = x, x
            while left > 0 and (is_snow(image.get_at((left - 1, y))) or is_shade(image.get_at((left - 1, y)))):
                left -= 1
            while right < width - 1 and (is_snow(image.get_at((right + 1, y))) or is_shade(image.get_at((right + 1, y)))):
                right += 1
            if right - left > 4:
                break
            marked.add((x, y))
        for y in range(height - 1, height - 9, -1):
            if not (is_snow(image.get_at((x, y))) or (is_shade(image.get_at((x, y))) and image.get_at((x, y))[0] >= 160)):
                break
            marked.add((x, y))
    for x, y in sorted(marked, key=lambda at: at[1]):
        if y > height // 2:
            source = next(((x, up) for up in range(y - 1, -1, -1) if (x, up) not in marked), None)
        else:
            source = next(((x + d, y) for d in (-1, 1, -2, 2, -3, 3, -4, 4, -5, 5)
                           if 0 <= x + d < width and (x + d, y) not in marked), None)
        if source:
            result.set_at((x, y), result.get_at(source))
    return result, len(marked)


def without_cap(image):
    """Schneehaube auf einem Ding: weg damit, der Umriss rückt auf die Oberkante darunter."""
    width, height = image.get_size()
    result = image.copy()
    count = 0
    for x in range(width):
        top = next((y for y in range(height) if image.get_at((x, y))[3] > 0), height)
        edge = image.get_at((x, top)) if top < height else CLEAR
        y = top
        while y < height and y < top + 4 and not is_snow(image.get_at((x, y))) and sum(image.get_at((x, y))[:3]) < 200:
            y += 1
        end = y
        while end < height and (is_snow(image.get_at((x, end))) or is_shade(image.get_at((x, end)))):
            end += 1
        if end == y or end >= height or end - y > 12:
            continue
        for row in range(top, end):
            keep = end - max(1, y - top) <= row and sum(edge[:3]) < 200
            result.set_at((x, row), edge if keep else CLEAR)
        if sum(edge[:3]) >= 200:
            result.set_at((x, end - 1), DARK)
        count += end - y
    return result, count


def without_specks(image):
    """Einzelne weiße Punkte auf dem Blech."""
    result = image.copy()
    for x in range(1, image.get_width() - 1):
        for y in range(1, image.get_height() - 1):
            if is_snow(image.get_at((x, y))):
                around = [image.get_at((x + dx, y + dy)) for dx in (-1, 0, 1) for dy in (-1, 0, 1)]
                if sum(is_snow(c) for c in around) <= 2:
                    result.set_at((x, y), image.get_at((x, y - 1)))
    return result


# ---------------------------------------------------------------- Boden

def grass(season, number, size=48):
    base, dark, light, dots = GROUND[season]
    rng = random.Random(season + str(number))
    image = surface(size, size)
    for x in range(0, size, 2):
        for y in range(0, size, 2):
            wave = math.sin(2 * math.pi * (x * 2 + y) / size) + math.sin(2 * math.pi * (y * 2 - x) / size)
            image.fill(near(tuple(part + int(wave * 3) for part in base), 4, rng), (x, y, 2, 2))
    for _ in range(34):
        x, y = rng.randrange(0, size, 2), rng.randrange(0, size - 4, 2)
        image.fill(near(dark if rng.random() < 0.6 else light, 5, rng), (x, y, 2, rng.choice((2, 4))))
    # Die Fassungen 0 bis 3 sind ruhig, 4 und 5 tragen ein Büschel.
    for _ in range({'spring': 5, 'summer': 1, 'autumn': 8}[season] + (9 if number >= 4 else 0)):
        x, y = rng.randrange(4, size - 6, 2), rng.randrange(4, size - 6, 2)
        color = rng.choice(dots)
        image.fill(near(color, 8, rng), (x, y, 4 if season == 'autumn' else 2, 2))
        if season == 'autumn' and rng.random() < 0.5:
            image.fill(near(color, 8, rng), (x + 2, y + 2, 2, 2))
    return image


def masked(texture, mask, strength=1.0):
    """Nimmt die Farben der Kachel und die Deckung des Schneebilds."""
    image = surface(*mask.get_size())
    for x in range(mask.get_width()):
        for y in range(mask.get_height()):
            alpha = mask.get_at((x, y))[3]
            if alpha:
                color = texture.get_at((x % texture.get_width(), y % texture.get_height()))
                image.set_at((x, y), (color[0], color[1], color[2], int(alpha * strength)))
    return image


def slick(number, size=48):
    """Ölfilm mit schwachen Farbschlieren, hell genug, um auch ohne Lampe kein schwarzes Loch zu sein.
    So rutschig wie das Eis, an dessen Stelle er liegt."""
    rng = random.Random(number)
    image = surface(size, size)
    for x in range(0, size, 2):
        for y in range(0, size, 2):
            turn = 2 * math.pi / size
            flow = math.sin(turn * (x + y)) + 0.7 * math.sin(turn * (2 * x - y)) + 0.5 * math.sin(turn * (x * 2 + y * 3))
            band = 0.5 + 0.5 * math.sin(flow * 1.6)
            color = (int(98 + 20 * band), int(112 + 18 * (1 - band)), int(142 + 14 * math.sin(flow) ** 2))
            image.fill(near(color, 3, rng), (x, y, 2, 2))
    for _ in range(1 if number % 3 == 0 else 0):
        x, y = rng.randrange(6, size - 16, 2), rng.randrange(6, size - 6, 2)
        image.fill((156, 176, 206, 255), (x, y, 8, 2))
    return image


def tinted(image, color, strength):
    result = surface(*image.get_size())
    for x in range(image.get_width()):
        for y in range(image.get_height()):
            alpha = image.get_at((x, y))[3]
            if alpha:
                result.set_at((x, y), color + (int(alpha * strength),))
    return result


# ---------------------------------------------------------------- Pflanzen statt Schneemann, Baum

def outlined(image):
    result = image.copy()
    width, height = image.get_size()
    for x in range(width):
        for y in range(height):
            if image.get_at((x, y))[3] == 0:
                around = ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
                if any(0 <= a < width and 0 <= b < height and image.get_at((a, b))[3] > 0 for a, b in around):
                    result.set_at((x, y), DARK)
    return result


def disc(image, x, y, radius, color):
    pygame.draw.circle(image, color[:3] + (255,), (x, y), radius)


def blob(image, x, y, radius, colors):
    disc(image, x, y, radius, colors[0])
    disc(image, x - 1, y - 2, max(1, radius - 2), colors[1])
    disc(image, x - max(1, radius // 3), y - max(2, radius // 2), max(1, radius // 3), colors[2])


def tub(image, y=40):
    image.fill((116, 62, 48, 255), (9, y, 22, 15))
    image.fill((156, 88, 62, 255), (7, y - 2, 26, 5))
    image.fill((186, 112, 78, 255), (7, y - 2, 26, 2))
    image.fill((84, 46, 40, 255), (25, y + 3, 6, 12))


def planter(season, number, is_broken):
    rng = random.Random(season + 'k' + str(number))
    image = surface(40, 56)
    if is_broken:
        for _ in range(9):
            x, y = rng.randrange(5, 32), rng.randrange(46, 53)
            image.fill(near((132, 74, 56), 14, rng), (x, y, 4, 2))
        for _ in range(10):
            image.fill(near(rng.choice(GROUND[season][3]), 10, rng), (rng.randrange(4, 34), rng.randrange(44, 53), 3, 2))
        return outlined(image)
    if season == 'autumn':
        for y, radius in ((44, 11), (28, 9), (15, 7)):
            pygame.draw.ellipse(image, (150, 72, 34, 255), (20 - radius - 2, y - radius, radius * 2 + 4, radius * 2))
            pygame.draw.ellipse(image, (214, 116, 44, 255), (20 - radius, y - radius, radius * 2 - 1, radius * 2 - 3))
            for x in (-radius // 2, radius // 2):
                image.fill((178, 88, 36, 255), (20 + x, y - radius + 3, 1, radius * 2 - 6))
        for x in (16, 22):
            image.fill((255, 226, 120, 255), (x, 13, 3, 3))
        image.fill((255, 226, 120, 255), (17, 18, 7, 2))
        image.fill((58, 84, 52, 255), (18, 4, 4, 5))
        if number:
            image.fill((70, 110, 60, 255), (22, 5, 7, 3))
        return outlined(image)
    tub(image)
    leaf = ((36, 78, 48), (58, 112, 62), (92, 146, 78))
    for x, y, radius in ((12, 34, 7), (28, 34, 7), (20, 30, 9)):
        blob(image, x, y, radius, leaf)
    if season == 'summer':
        for x, y in ((11, 20), (21, 12), (30, 21)):
            image.fill((58, 112, 62, 255), (x, y, 2, 16))
            disc(image, x + 1, y, 5, (232, 178, 58))
            disc(image, x + 1, y, 2, (104, 62, 40))
    else:
        for _ in range(16):
            x, y = rng.randrange(7, 32), rng.randrange(21, 38)
            image.fill(rng.choice(GROUND['spring'][3] if number == 0 else ((250, 220, 120), (240, 236, 250))) + (255,), (x, y, 3, 3))
    return outlined(image)


def tree(season, number, winter, winter_glow):
    """Laubbaum an der Stelle des Weihnachtsbaums: derselbe Kübel, dieselben Geschenke, eine Kette aus bunten Birnen."""
    rng = random.Random(season + 'b' + str(number))
    image, glow = surface(64, 96), surface(64, 96)
    image.fill((86, 58, 46, 255), (29, 46, 6, 38))
    image.fill((116, 80, 58, 255), (29, 46, 2, 38))
    for x, y, radius in ((18, 50, 12), (46, 50, 12), (32, 52, 13), (12, 36, 11), (52, 36, 11), (22, 24, 13), (43, 24, 13), (32, 36, 15),
                         (32, 15, 11)):
        blob(image, x, y, radius, BLOBS[season])
    for _ in range(60):
        x, y = rng.randrange(4, 60), rng.randrange(6, 62)
        if image.get_at((x, y))[3] > 0:
            image.fill(rng.choice(BLOBS[season]) + (255,), (x, y, 2, 2))
    image = outlined(image)
    for row in range(3):
        for i in range(6):
            t = i / 5
            x, y = int(10 + 44 * t), int(24 + row * 13 + 7 * math.sin(math.pi * t))
            if image.get_at((x, y))[3] > 0:
                color = BULBS[(i + row + number) % len(BULBS)]
                image.fill(color + (255,), (x, y, 3, 3))
                glow.fill(color + (255,), (x, y, 3, 3))
    foot = (0, 82, 64, 14)
    image.fill(CLEAR, foot)
    image.blit(winter, (0, 82), foot)
    glow.blit(winter_glow, (0, 82), foot)
    for x, width in ((0, 4), (57, 7)):
        image.fill(CLEAR, (x, 82, width, 14))
    return image, glow


def leaf(season, number):
    if season == 'summer':
        image = surface(4, 4)
        image.fill((236, 236, 214, 200), (1, 1, 2, 2))
        return image
    dots = GROUND[season][3]
    color = dots[number % len(dots)]
    image = surface(8, 6)
    image.fill(color + (255,), (2, 1, 4, 3))
    image.fill(color + (255,), (1, 2, 6, 2) if season == 'autumn' else (3, 1, 3, 4))
    image.fill(tuple(int(part * 0.7) for part in color) + (255,), (3, 3, 3, 1))
    return image


# ---------------------------------------------------------------- Dachleben

def shadowed(width, height):
    image = surface(width, height)
    image.fill((8, 8, 18, 110), (6, 6, width - 6, height - 6))
    return image


def terrace():
    image, glow = shadowed(148, 96), surface(148, 96)
    rng = random.Random(3)
    for y in range(0, 88, 8):
        image.fill(near((132, 98, 76), 5, rng), (0, y, 142, 8))
        image.fill((92, 68, 58, 255), (0, y + 7, 142, 1))
    pygame.draw.rect(image, (74, 78, 98, 255), (0, 0, 142, 88), 3)
    pygame.draw.rect(image, (150, 156, 180, 255), (0, 0, 142, 88), 1)
    for x in (10, 104):
        image.fill((92, 58, 50, 255), (x, 8, 28, 10))
        for i in range(4):
            blob(image, x + 4 + i * 7, 10, 5, BLOBS['summer'])
    pygame.draw.ellipse(image, (104, 74, 62, 255), (56, 36, 32, 22))
    pygame.draw.ellipse(image, (170, 130, 98, 255), (56, 34, 32, 20))
    for x in (44, 92):
        image.fill((70, 92, 122, 255), (x, 40, 9, 11))
        image.fill((96, 124, 160, 255), (x, 40, 9, 3))
    for i in range(12):
        x, y = 8 + i * 11, int(66 + 8 * math.sin(math.pi * i / 11))
        color = (255, 206, 138, 255)
        image.fill(color, (x, y, 3, 3))
        glow.fill(color, (x, y, 3, 3))
    return image, glow


def solar():
    image = shadowed(148, 96)
    for row in range(2):
        for column in range(3):
            x, y = column * 48, row * 44
            image.fill((150, 160, 184, 255), (x, y, 44, 36))
            image.fill((34, 52, 92, 255), (x + 2, y + 2, 40, 32))
            for line in range(1, 4):
                image.fill((66, 92, 140, 255), (x + 2 + line * 10, y + 2, 1, 32))
            image.fill((66, 92, 140, 255), (x + 2, y + 17, 40, 1))
            for i in range(12):
                image.fill((78, 108, 158, 255), (x + 8 + i, y + 14 - i, 2, 1))
    return image


def chimneys():
    image = shadowed(148, 96)
    image.fill(CLEAR)
    for x, y, height in ((14, 24, 40), (54, 8, 46), (104, 34, 38)):
        image.fill((8, 8, 18, 110), (x + 8, y + 8, 26, height))
        image.fill((112, 74, 66, 255), (x, y, 26, height))
        for line in range(6, height, 6):
            image.fill((86, 56, 54, 255), (x, y + line, 26, 1))
        image.fill((158, 150, 156, 255), (x - 2, y, 30, 5))
        image.fill((30, 26, 34, 255), (x + 5, y + 7, 16, 9))
    image.fill((8, 8, 18, 110), (18, 76, 112, 8))
    image.fill((104, 112, 134, 255), (14, 72, 112, 6))
    image.fill((150, 160, 184, 255), (14, 72, 112, 2))
    return image


# ---------------------------------------------------------------- Sammeln und eintragen

def collect(folder, entries):
    images = {}

    def load(key):
        return pygame.image.load(os.path.join(folder, key + '.png'))

    def names(pattern):
        found = sorted(glob.glob(os.path.join(folder, pattern + '.png')))
        return [os.path.relpath(path, folder)[:-4].replace(os.sep, '/') for path in found if not path.endswith('_glow.png')]

    def mild(key, image, count, least=4):
        if count >= least:
            images['season/mild/' + key] = (image, load(key + '_glow') if entries[key]['glow'] else None, entries[key])

    for district in ('undercity', 'neon_bazaar', 'frost_harbor', 'corporate'):
        for kind in ('street_?', 'sidewalk_?', 'wall_top_*'):
            for key in names('tiles/' + district + '/' + kind):
                mild(key, *without_patches(load(key)))
        for key in names('tiles/' + district + '/wall_face_*'):
            mild(key, *without_icicles(load(key)))
    for kind in ('wall_steel_top_*', 'window_top_*'):
        for key in names('tiles/common/' + kind):
            mild(key, *without_patches(load(key)))
    for kind in ('wall_steel_face_*', 'window_face_*', 'door_face_*', 'door_locked_face_*'):
        for key in names('tiles/common/' + kind):
            mild(key, *without_icicles(load(key)), 2)
    for key in ('tiles/roof/house', 'tiles/roof/vent'):
        mild(key, *without_patches(load(key), ((0, 9), (0, 18), (0, 27), (12, 0), (24, 0)), 19))

    # Eisschollen im Hafenwasser.
    plain = load('tiles/void/water_0')
    for key in ('tiles/void/water_2', 'tiles/void/water_5'):
        mild(key, plain, 4)
    for kind in ('car_?', 'car_?_destroyed', 'bench_?', 'dumpster_?', 'crate_?', 'vending_?', 'hydrant_?', 'neon_sign_?', 'streetlamp_?',
                 'streetlamp_neon_bazaar_?', 'streetlamp_frost_harbor_?', 'streetlamp_corporate_?'):
        for key in names('props/' + kind):
            image, count = without_cap(load(key))
            mild(key, without_specks(image) if '/car_' in key else image, count)

    # Glühwein gibt es nur im Winter: Das Schild wirbt sonst für Ramen.
    images['season/mild/props/neon_sign_5'] = (images.get('season/mild/props/neon_sign_1', (load('props/neon_sign_1'),))[0],
                                               load('props/neon_sign_1_glow'), entries['props/neon_sign_5'])
    for i in range(6):
        images['season/mild/tiles/common/ice_%d' % i] = (slick(i), None, entries['tiles/common/ice_%d' % i])
    for side in 'nesw':
        key = 'tiles/overlay/ice_edge_' + side
        images['season/mild/' + key] = (tinted(load(key), (128, 108, 168), 0.45), None, entries[key])

    for season in SEASONS:
        start = 'season/' + season + '/'
        for i in range(6):
            images[start + 'tiles/common/snow_%d' % i] = (grass(season, i), None, entries['tiles/common/snow_%d' % i])
        for key in names('tiles/common/snow_spill_*'):
            images[start + key] = (masked(grass(season, 0), load(key)), None, entries[key])
        for i in range(3):
            key = 'tiles/roof/snow_patch_%d' % i
            image = tinted(load(key), (20, 18, 26), 0.22) if season == 'summer' else masked(grass(season, 4), load(key), 0.8)
            images[start + key] = (image, None, entries[key])
            picture = leaf(season, i)
            images[start + 'fx/leaf_%d' % i] = (picture, None, centered(picture))
        for i in range(2):
            whole, broken = 'props/snowman_%d' % i, 'props/snowman_%d_destroyed' % i
            images[start + whole] = (planter(season, i, False), None, footed(40, 56))
            images[start + broken] = (planter(season, i, True), None, footed(40, 56))
            key = 'props/xmas_tree_%d' % i
            images[start + key] = tree(season, i, load(key), load(key + '_glow')) + (entries[key],)

    picture, light = terrace()
    images['tiles/roof/terrace'] = (picture, light, centered(picture))
    images['tiles/roof/solar'] = (solar(), None, centered(picture))
    images['tiles/roof/chimneys'] = (chimneys(), None, centered(picture))
    return images


def centered(image):
    return {'width': image.get_width(), 'height': image.get_height(), 'anchorX': image.get_width() // 2, 'anchorY': image.get_height() // 2}


def footed(width, height):
    return {'width': width, 'height': height, 'anchorX': width // 2, 'anchorY': height}


def main(content):
    folder = os.path.join(content, 'sprites')
    path = os.path.join(folder, 'sprites.json')
    with open(path, encoding='utf-8', newline='') as file:
        text = file.read()
    entries = {entry['id']: entry for entry in json.loads(text)['sprites']}
    lines = []
    images = collect(folder, entries)
    for key, (image, glow, like) in images.items():
        os.makedirs(os.path.dirname(os.path.join(folder, key)), exist_ok=True)
        pygame.image.save(image, os.path.join(folder, key + '.png'))
        if glow:
            pygame.image.save(glow, os.path.join(folder, key + '_glow.png'))
        if key not in entries:
            lines.append('    {"id": "%s", "width": %d, "height": %d, "anchorX": %g, "anchorY": %g, "glow": %s}'
                         % (key, image.get_width(), image.get_height(), like['anchorX'], like['anchorY'], 'true' if glow else 'false'))
    if lines:
        newline = '\r\n' if '\r\n' in text else '\n'
        end = text.rindex(newline + '  ]')
        text = text[:end] + ',' + newline + (',' + newline).join(lines) + text[end:]
        with open(path, 'w', encoding='utf-8', newline='') as file:
            file.write(text)
    print('%d Bilder gezeichnet, %d Einträge ergänzt' % (len(images), len(lines)))


if __name__ == '__main__':
    main(sys.argv[1])
