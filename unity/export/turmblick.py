"""Setzt die Aussicht vom Turm aus den Bildern der Menüstadt zusammen und ergänzt sie in Content/sprites/sprites.json.

Aufruf im Ordner unity: python -I export/turmblick.py Content
Je Etage mit Balkon zwei Bilder, die sich seitlich wiederholen lassen: hinten Himmel und ferne Häuser, vorn die nahen.
Ihre Unterkante läuft in die Farbe der Leere aus und stößt an den Balkon. Vorhandene Einträge bleiben, wie sie sind.
"""
import json
import os
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

WIDTH, SCENE = 1280, 720
TILE = 48
VOID = (8, 10, 24)              # Grundton der Kacheln tiles/void/sky
FADE = 64

# Etage: Höhe in Kacheln (Leere nördlich des Balkons), Unterkante des Ausschnitts in der Menüstadt, Anteil heller Fenster, Brände
STAGES = {
    'lobby': (5, 660, 0.35, 2),
    'security': (6, 590, 0.30, 5),
    'panorama': (7, 505, 0.25, 9),
    'core': (6, 470, 0.20, 14),
}


def row(folder, entries, name, lit):
    """Eine Häuserreihe an ihrem Platz; ihre Stücke stehen wie im Menü nach dem Anker."""
    layer = Image.new('RGBA', (WIDTH, SCENE))
    for part, share in ((name, 1.0), (name + '_lit', lit)):
        whole = Image.new('RGBA', (WIDTH, SCENE))
        number = 0
        while 'ui/skyline_%s_%02d' % (part, number) in entries:
            entry = entries['ui/skyline_%s_%02d' % (part, number)]
            image = Image.open(os.path.join(folder, entry['id'] + '.png')).convert('RGBA')
            whole.paste(image, (int(-entry['anchorX']), int(-entry['anchorY'])))
            number += 1
        whole.putalpha(whole.getchannel('A').point(lambda a, s=share: int(a * s)))
        layer.alpha_composite(whole)
    return layer


def glow(image, spots, size, color, strength):
    light = Image.new('L', image.size)
    pen = ImageDraw.Draw(light)
    for x, y in spots:
        for shift in (-WIDTH, 0, WIDTH):    # über den Rand hinaus, damit die Naht nicht zu sehen ist
            pen.ellipse((x + shift - size, y - size * 0.6, x + shift + size, y + size * 0.6), fill=strength)
    light = light.filter(ImageFilter.GaussianBlur(size * 0.5))
    color_layer = Image.new('RGBA', image.size, color + (0,))
    color_layer.putalpha(ImageChops.multiply(light, image.getchannel('A')))
    image.alpha_composite(color_layer)


def flames(image, spots, dice):
    pen = ImageDraw.Draw(image)
    for x, y in spots:
        for k in range(5):
            left, height = x - 10 + k * 4, dice.randint(5, 15)
            pen.rectangle((left, y - height, left + 3, y), fill=(255, 120, 40, 255))
            pen.rectangle((left + 1, y - height // 2, left + 2, y), fill=(255, 220, 120, 255))


def roof(layer, x):
    """Oberkante der Häuser an dieser Stelle."""
    box = layer.getchannel('A').crop((x, 0, x + 1, SCENE)).getbbox()
    return box[1] if box else SCENE


def cut(image, bottom, height):
    part = image.crop((0, bottom - height, WIDTH, bottom))
    void = Image.new('RGBA', part.size, VOID + (255,))
    void.putalpha(part.getchannel('A'))
    mask = Image.new('L', part.size)
    pen = ImageDraw.Draw(mask)
    for y in range(FADE):
        pen.line((0, height - FADE + y, WIDTH, height - FADE + y), fill=int(255 * (y + 1) / FADE))
    return Image.composite(void, part, mask)


def collect(folder, entries):
    images = {}
    for number, (stage, (tiles, bottom, lit, fires)) in enumerate(STAGES.items()):
        dice = random.Random(40 + number)
        back = Image.open(os.path.join(folder, 'ui/skyline_sky.png')).convert('RGBA').resize((WIDTH, SCENE))
        # Der Mond wanderte beim Wiederholen mehrfach ins Bild; über dem Ausschnitt genügt der Himmel ohne ihn.
        back.paste(back.crop((300, 0, 600, 260)), (0, 0))
        far, middle, near = (row(folder, entries, name, lit) for name in ('far', 'middle', 'near'))
        glow(back, [(x, 350) for x in range(0, WIDTH, 160)], 120, (255, 80, 30), 30 + 9 * fires)
        back.alpha_composite(far)
        spots = [((i + 0.5) * WIDTH / fires + dice.randint(-30, 30)) for i in range(fires)]
        spots = [(int(x) % WIDTH, middle) for x in spots]
        burning = [(x, roof(layer, x)) for x, layer in spots]
        glow(back, burning, 60, (255, 110, 40), 190)
        flames(back, burning, dice)
        back.alpha_composite(middle)
        images['world/tower_view_%s_back' % stage] = cut(back, bottom, tiles * TILE).convert('RGB').convert('RGBA')
        images['world/tower_view_%s_front' % stage] = cut(near, bottom, tiles * TILE)
    return images


def main(content):
    folder = os.path.join(content, 'sprites')
    path = os.path.join(folder, 'sprites.json')
    with open(path, encoding='utf-8', newline='') as file:
        text = file.read()
    entries = {entry['id']: entry for entry in json.loads(text)['sprites']}
    lines = []
    os.makedirs(os.path.join(folder, 'world'), exist_ok=True)
    for key, image in collect(folder, entries).items():
        image.save(os.path.join(folder, key + '.png'), optimize=True)
        if key not in entries:
            lines.append('    {"id": "%s", "width": %d, "height": %d, "anchorX": 0, "anchorY": 0, "glow": false}'
                         % ((key,) + image.size))
    if lines:
        newline = '\r\n' if '\r\n' in text else '\n'
        end = text.rindex(newline + '  ]')
        text = text[:end] + ',' + newline + (',' + newline).join(lines) + text[end:]
        with open(path, 'w', encoding='utf-8', newline='') as file:
            file.write(text)
    print('%d Bilder ergänzt' % len(lines))


if __name__ == '__main__':
    main(sys.argv[1])
