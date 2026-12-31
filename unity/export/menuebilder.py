"""Zeichnet die Schmuckbilder von HUD und Menüs und ergänzt sie in Content/sprites/sprites.json.

Aufruf im Ordner unity: python -I export/menuebilder.py Content
Ergänzt nur: Vorhandene Einträge und ihre Leuchtstärken bleiben, wie sie sind. Läuft ohne Fenster.
"""
import json
import math
import os
import sys

os.environ['SDL_VIDEODRIVER'] = 'dummy'
sys.dont_write_bytecode = True

import pygame

BEAMS = 13                      # so viele Stellungen je Scheinwerfer; das Spiel blendet dazwischen über
BEAM_SCALE = 4                  # im Spiel viermal so groß: Der Strahl ist weich, der Atlas klein
BEAM_SIZE = (112, 160)
BEAM_FOOT = (8, 160)            # Fuß des Strahls im Bild
BEAM_LENGTH = 155
BEAM_FROM, BEAM_TO = -1.59, -0.91
FACE = 60


def white(width, height, alpha):
    image = pygame.Surface((width, height), pygame.SRCALPHA)
    for y in range(height):
        for x in range(width):
            image.set_at((x, y), (255, 255, 255, max(0, min(255, int(alpha(x, y) + 0.5)))))
    return image


def smooth(value):
    value = max(0.0, min(1.0, value))
    return value * value * (3 - 2 * value)


def beam(angle):
    along = (math.cos(angle), math.sin(angle))

    def alpha(x, y):
        dx, dy = x + 0.5 - BEAM_FOOT[0], y + 0.5 - BEAM_FOOT[1]
        far = dx * along[0] + dy * along[1]
        side = abs(dx * along[1] - dy * along[0])
        if far <= 0:
            return 0
        half = 1.5 + 9.5 * far / BEAM_LENGTH
        return 255 * smooth(1.25 - side / half) * smooth((BEAM_LENGTH - far) / 60)

    return white(BEAM_SIZE[0], BEAM_SIZE[1], alpha)


def arrow():
    big = pygame.Surface((112, 128), pygame.SRCALPHA)
    big.fill((255, 255, 255, 0))
    pygame.draw.polygon(big, (255, 255, 255, 255), ((4, 4), (108, 64), (4, 124)))
    return pygame.transform.smoothscale(big, (28, 32))


def lock():
    big = pygame.Surface((112, 128), pygame.SRCALPHA)
    big.fill((255, 255, 255, 0))
    pygame.draw.circle(big, (255, 255, 255, 255), (56, 44), 34, 13, True, True)
    pygame.draw.rect(big, (255, 255, 255, 255), (22, 42, 13, 20))
    pygame.draw.rect(big, (255, 255, 255, 255), (77, 42, 13, 20))
    pygame.draw.rect(big, (255, 255, 255, 255), (8, 58, 96, 64), border_radius=10)
    return pygame.transform.smoothscale(big, (28, 32))


def band(x, y):
    edge = smooth(min(x + 0.5, 255.5 - x) / 90)
    return 255 * edge * max(0.0, 1 - abs((y + 0.5) / 32 - 0.5) * 1.15)


def collect(folder):
    images = {
        'ui/shine_top': white(4, 64, lambda x, y: 255 * (1 - (y + 0.5) / 64)),
        'ui/band': white(256, 32, band),
        'ui/arrow_right': arrow(),
        'ui/arrow_left': pygame.transform.flip(arrow(), True, False),
        'ui/lock': lock(),
    }
    for i in range(BEAMS):
        image = beam(BEAM_FROM + (BEAM_TO - BEAM_FROM) * i / (BEAMS - 1))
        images['ui/beam_right_%02d' % i] = image
        images['ui/beam_left_%02d' % i] = pygame.transform.flip(image, True, False)
    for name in sorted(os.listdir(os.path.join(folder, 'ui'))):
        if name.startswith('portrait_'):
            face = pygame.image.load(os.path.join(folder, 'ui', name))
            images['ui/face_' + name[len('portrait_'):-4]] = pygame.transform.smoothscale(face, (FACE, FACE))
    return images


def main(content):
    folder = os.path.join(content, 'sprites')
    path = os.path.join(folder, 'sprites.json')
    with open(path, encoding='utf-8', newline='') as file:
        text = file.read()
    known = {entry['id'] for entry in json.loads(text)['sprites']}
    lines = []
    for key, image in collect(folder).items():
        pygame.image.save(image, os.path.join(folder, key + '.png'))
        if key not in known:
            lines.append('    {"id": "%s", "width": %d, "height": %d, "anchorX": 0, "anchorY": 0, "glow": false}'
                         % ((key,) + image.get_size()))
    if lines:
        newline = '\r\n' if '\r\n' in text else '\n'
        end = text.rindex(newline + '  ]')
        text = text[:end] + ',' + newline + (',' + newline).join(lines) + text[end:]
        with open(path, 'w', encoding='utf-8', newline='') as file:
            file.write(text)
    print('%d Bilder ergänzt' % len(lines))


if __name__ == '__main__':
    main(sys.argv[1])
