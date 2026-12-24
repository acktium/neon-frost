"""throwaway preview tool: renders all sprites_chars art into _preview_chars*.png"""
import os
import time

os.environ.setdefault('SDL_VIDEODRIVER', 'dummy')
import pygame

pygame.init()
import const
import sprites_chars as sc

t0 = time.perf_counter()
sc.init()
print('init time: %.3f s' % (time.perf_counter() - t0))

BG = (86, 100, 128)
HERE = os.path.dirname(os.path.abspath(__file__))
_n = [0]


def save(surf, scale=2):
    _n[0] += 1
    name = '_preview_chars%s.png' % ('' if _n[0] == 1 else _n[0])
    big = pygame.transform.scale(surf, (surf.get_width() * scale, surf.get_height() * scale))
    pygame.image.save(big, os.path.join(HERE, name))
    print('saved', name, big.get_size())


def bg(w, h):
    s = pygame.Surface((w, h))
    s.fill(BG)
    for y in range(0, h, 8):
        for x in range((y // 8 % 2) * 8, w, 16):
            s.fill((94, 108, 136), (x, y, 8, 8))
    return s


def block(sheet, getter, ox, oy):
    for r, f in enumerate(const.FACINGS):
        for fr in range(4):
            sheet.blit(getter(f, fr), (ox + fr * 56, oy + r * 64))


# 1: heroes, 3 classes each, full 4x4
sheet = bg(3 * 224 + 8, 2 * 256 + 8)
for j, bro in enumerate(('big', 'small')):
    for i, cls in enumerate(('runner', 'tank', 'santa') if j == 0 else ('hacker', 'ghost', 'pyro')):
        block(sheet, lambda f, fr, b=bro, c=cls: sc.hero(b, c, f, fr), i * 224 + 4, j * 256 + 4)
save(sheet)

# 2: all hero combos idle (down/right/up) + portraits
sheet = bg(7 * 132 + 8, 2 * 70 + 2 * 132 + 8)
for j, bro in enumerate(('big', 'small')):
    for i, cls in enumerate(const.PLAYER_CLASSES):
        sheet.blit(sc.hero(bro, cls, 'down', 0), (4 + i * 132 - 6, 4 + j * 70))
        sheet.blit(sc.hero(bro, cls, 'right', 1), (4 + i * 132 + 34, 4 + j * 70))
        sheet.blit(sc.hero(bro, cls, 'up', 0), (4 + i * 132 + 76, 4 + j * 70))
        sheet.blit(sc.hero_portrait(bro, cls), (4 + i * 132, 144 + j * 132))
save(sheet, 1)

# NPC sheets
names = [n for n in const.NPC_KINDS if n not in ('krampus', 'nikolaus')]
for p in range(0, len(names), 6):
    chunk = names[p:p + 6]
    sheet = bg(3 * 224 + 8, 2 * 256 + 8)
    for i, n in enumerate(chunk):
        block(sheet, lambda f, fr, n=n: sc.char(n, f, fr), (i % 3) * 224 + 4, (i // 3) * 256 + 4)
    save(sheet)

# bosses
sheet = bg(4 * 128 + 4 * 112 + 8, 4 * 144 + 8)
for r, f in enumerate(const.FACINGS):
    for fr in range(4):
        sheet.blit(sc.char('krampus', f, fr), (4 + fr * 112, 4 + r * 144))
        sheet.blit(sc.char('nikolaus', f, fr), (4 + 448 + fr * 128, 4 + r * 144))
save(sheet, 1)

# misc: civ variants, corpses, glow, white, weapons, icons, markers, hat
sheet = bg(760, 500)
x = 4
for i in range(sc.CIVILIAN_VARIANTS):
    sheet.blit(sc.civilian_variant(i, 'down', 0), (x, 4))
    sheet.blit(sc.civilian_variant(i, 'right', 1), (x + 40, 4))
    x += 92
x, y = 4, 72
for n in const.NPC_KINDS:
    c = sc.corpse(n)
    if x + c.get_width() > 756:
        x, y = 4, y + 66
    sheet.blit(c, (x, y))
    x += c.get_width() + 2
sheet.blit(sc.hero_corpse('big', 'runner'), (x, y + 60))
sheet.blit(sc.hero_corpse('small', 'hacker'), (x + 66, y + 60))
y += 150
x = 4
for n in ('runner', 'hacker', 'cop', 'drone', 'reindeer', 'elfbot'):
    pygame.draw.rect(sheet, (10, 10, 20), (x, y, 56, 64))
    g = sc.char_glow(n, 'down', 0)
    if g:
        sheet.blit(g, (x, y))
    sheet.blit(sc.char_white(n, 'down', 0), (x + 58, y))
    x += 118
y += 70
x = 4
for n in const.WEAPONS:
    w = sc.weapon(n)
    if x + w.get_width() > 756:
        x, y = 4, y + 22
    sheet.blit(w, (x, y + 10 - w.get_height() // 2))
    x += w.get_width() + 8
y += 24
x = 4
pygame.draw.rect(sheet, (10, 10, 20), (0, y, 760, 20))
for n in const.WEAPONS:
    w = sc.weapon_glow(n)
    ww = sc.weapon(n)
    if w:
        sheet.blit(w, (x, y + 10 - w.get_height() // 2))
    x += ww.get_width() + 8
    if x > 720:
        break
y += 24
x = 4
for n in const.WEAPONS + const.ITEMS:
    if x + 28 > 756:
        x, y = 4, y + 31
    sheet.blit(sc.icon(n), (x, y))
    x += 31
y += 34
x = 4
for n in ('p1', 'p2', 'objective', 'exit', 'downed', 'alert', 'question', 'talk', 'key_e', 'btn_a'):
    sheet.blit(sc.marker(n), (x, y))
    x += 28
sheet.blit(sc.hat_santa(), (x + 10, y))
x += 50
h = sc.hat_santa()
for n in ('cop', 'hero_small', 'hero_big', 'thug'):
    hx, hy = sc.HEAD_TOP[n]
    spr = sc.char(n, 'down', 0) if not n.startswith('hero') else sc.hero(n[5:], 'runner', 'down', 0)
    sheet.blit(spr, (x, y - 30))
    sheet.blit(h, (x + hx - h.get_width() // 2, y - 30 + hy - h.get_height() + 5))
    x += 50
save(sheet)

# logo
logo = bg(728, 420)
pygame.draw.rect(logo, (16, 14, 30), (0, 210, 728, 210))
logo.blit(sc.logo(), (4, 4))
logo.blit(sc.logo(), (4, 214))
save(logo, 2)

# API smoke test
for n in const.PLAYER_CLASSES + const.NPC_KINDS + ('bogus',):
    for f in const.FACINGS:
        for fr in range(4):
            assert sc.char(n, f, fr).get_size() == sc.char_size(n), n
            sc.char_glow(n, f, fr)
            sc.char_white(n, f, fr)
    sc.corpse(n)
for b in ('big', 'small', 'bogus'):
    for n in const.PLAYER_CLASSES + ('bogus',):
        for f in const.FACINGS:
            for fr in range(4):
                assert sc.hero(b, n, f, fr).get_size() == (56, 64)
                sc.hero_glow(b, n, f, fr)
                sc.hero_white(b, n, f, fr)
        sc.hero_corpse(b, n)
        assert sc.hero_portrait(b, n).get_size() == (128, 128)
missing = [n for n in const.WEAPONS if n != 'fist' and n not in sc._weapons_c]
missing += [n for n in const.WEAPONS + const.ITEMS if n not in sc._icons_c]
print('missing weapon/icon names:', missing)
for n in const.WEAPONS + ('bogus',):
    sc.weapon(n)
    sc.weapon_glow(n)
for n in const.WEAPONS + const.ITEMS + ('bogus',):
    assert sc.icon(n).get_size() == (28, 28), n
for n in const.PLAYER_CLASSES:
    assert sc.portrait(n).get_size() == (128, 128)
    assert n in sc.CLASS_COLOR
sc.marker('bogus')
print('glowing weapons:', [n for n in const.WEAPONS if sc.weapon_glow(n)])
print('HEAD_TOP', sc.HEAD_TOP)
print('API OK')
