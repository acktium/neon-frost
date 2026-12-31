# ALTBESTAND, nicht mehr ausführen: Die Quelle ist unity/Content (siehe README.md in diesem Ordner).
"""Exportiert Zahlen und Texte der Vorlage als JSON-Rohdaten.

Aufruf:  python -I -B export_daten.py <VORLAGE> <ZIELORDNER>

<VORLAGE> ist der Ordner der Python-Vorlage. Er wird nur gelesen. Geschrieben wird nur nach
<ZIELORDNER> (üblich: unity/export/roh/daten).

Grundsätze
- Endwerte: Die Module der Vorlage werden wirklich importiert, es gilt also die letzte Zuweisung (L-73).
- Zahlen, die nur in Funktionen stehen, liest KONSTANTEN per Muster aus dem Programmtext. Hier steht nie
  der Wert, nur die Stelle. Ein Muster ohne Treffer oder mit widersprüchlichen Treffern bricht den Lauf ab.
- Namen: Die Namen der Helden liest das Skript zur Laufzeit aus der Vorlage und ersetzt sie. Am Ende prüft es
  jede Datei auf die alten Namen, Benutzerpfade und E-Mail-Adressen und bricht bei einem Fund ab.
"""
import ast
import json
import math
import os
import random
import re
import sys
from collections import OrderedDict
from types import SimpleNamespace

os.environ['SDL_VIDEODRIVER'] = 'dummy'
os.environ['SDL_AUDIODRIVER'] = 'dummy'
os.environ['PYGAME_HIDE_SUPPORT_PROMPT'] = '1'
sys.dont_write_bytecode = True

HELDEN = {'big': 'Kai', 'small': 'Milo'}
BILDTAKT = 60
TEXTMODULE = ('actors', 'combat_fx', 'events', 'events_gangs', 'game', 'inputs', 'levelgen', 'main', 'meta',
              'settings', 'ui')

# ---------------------------------------------------------------------------------------------------------
# Zahlen, die nur im Programmtext stehen.
#   @ modul funktion | gruppe
#   schluessel[, schluessel2 ...] | einheit | muster
# Im Muster steht # für eine gelesene Zahl und ~ für beliebigen Text in derselben Zeile. Ein Schlüssel mit
# mehreren # ergibt eine Liste. Gesucht wird im normalisierten Programmtext (ast.unparse, ohne Kommentare).
# ---------------------------------------------------------------------------------------------------------
KONSTANTEN = r'''
@ actors Actor.knock | rueckstoss
hoechsttempo | px/s | if _km > #:
@ actors Actor.apply_knock | rueckstoss
abklingRate | 1/s (exp) | f = math.exp(-#
stoppUnter | px/s (Betragssumme) | if abs(self.kvx) + abs(self.kvy) < #:
wandaufprallAb | px/s | _sp > # and (not self.flying)
wandaufprallPause | s | '_slam_at', -9.0) > #:

@ actors Player.__init__ | spieler
rollePause | s | self.dodge_cd_max = #
farbeSpieler0, _g0, _b0, farbeSpieler1, _g1, _b1 | RGB | self.color = (#, #, #) if idx == 0 else (#, #, #)
@ actors Player.speed | spieler
tempoStim | Faktor | s *= #.25
@ actors Player.dmg_mult | spieler
schadenGluehwein | Faktor | m *= #.4
@ actors gun_state | nachladen
teilNachladen | Faktor der Nachladezeit bei nicht leerem Magazin | * (# if mag > 0 else 1.0)
ohneAngabe | s | w.get('reload', #)
@ actors Player.update | eingabepuffer
rolle | s | if self.dodge_cd > 0 else #)
rolleWaehrendPause | s (Höchstwert, Mindestwert, Zuschlag zur Restpause) | press('dodge', min(#, max(#, self.dodge_cd + #))
faehigkeitWaehrendPause | s (Höchstwert, Zuschlag) | press('ability', min(#, self.acd + #)
faehigkeit | s | if self.acd > 0 else #)
schuss | s (Höchstwert, Mindestwert, Zuschlag zur Wartezeit) | press('fire', min(#, max(#, _wait + #)))
waffenwechsel | s | press('switch', #)
gegenstand | s | press('item', #)
gegenstandWahl | s | press('item_next', #)
interagieren | s | press('interact', #)
nahkampf | s | self.melee_buf = #.35
@ actors Player.update | spieler
stimAbklingen | Faktor auf das Laden der Fähigkeit | cdr *= #.0
gluehweinSchwanken | (Kreisfrequenz 1/s, Ausschlag Radiant) | math.sin(g.time * # + self.idx) * #
beschleunigung | 1/s (exp): Eis bremsen, Eis, Boden bremsen, Boden | k = (# if _brake else #) if on_ice else # if _brake else #
stoppUnterQuadrat | (px/s)^2 | self.vy * self.vy < #:
gilt_als_bewegt_ab | px/s (Betragssumme) | self.moving = abs(self.vx) + abs(self.vy) > #
kollisionsradius | Faktor auf den Radius | self.x, self.y, hx, hy = g.world.move(~, self.r * #)
@ actors Player.update | rolle
tempo | px/s | self.dvx, self.dvy = (dx / ln * #, dy / ln * #)
dauer | s | self.dodge_t = #.26
unverwundbar | s | self.invuln = max(self.invuln, #.3)
sprunghiebFenster | s | self.dash_win = #.5
profilStart_px_s | px/s (Grundwert, Anteil, Bezug): (Grundwert + Anteil * Restanteil) / Bezug | _rs = (# + # * _rf) / #
schwungNachRolle | Faktor | self.dvx * _rs * #, self.dvy
@ actors Player.update | schritte
abstand | s (Mindestwert, Höchstwert, Strecke px, Mindesttempo px/s) | self.step_t = max(#, min(#, # / max(#, _spd)))
schleichen | Faktor | self.step_t *= #
@ actors Player.update | zielhilfe
kegelMaus | Radiant | self.ang = g.aim_assist(self, self.ang, #.22)
kegelNurBewegung | Radiant | math.atan2(inp.my, inp.mx), #)
kegelStick | Radiant | self.ang = g.aim_assist(self, self.ang, #.35)
@ actors Player.update | nahkampf
sprunghiebSchaden | Faktor | mm *= #.8
sprunghiebSatz | px/s | self.knock(math.cos(self.ang) * #, math.sin(self.ang) * #)
sprunghiebUnverwundbar | s | self.invuln = max(self.invuln, #.2)
ueberwaeltigenNachlauf | s | _td[1] + #
minigunAnlaufAbklingen | 1/s | self.spin - dt * #)
@ actors Player.update | drohneDesSpielers
geschossTempo | px/s | a, #, D.BAL['drone_dmg']

@ actors NPC.__init__ | gegnerGrundwerte
bossLebenJeEbene | Anteil je Ebene über 1 | scale = 1 + # * (g.floor - 1)
soloLeben | Faktor | scale *= #.85
tempoNahkaempfer, tempoSchuetze | Faktor auf NPCS.speed | self.spd *= # if ~ else #
kopfstart | s (fest, zufällig bis +1) | self.atk_cd = # + random.random()
bossErsterAngriff | s | self.b_t = #
@ actors NPC.make_psycho | cyberpsycho
leben | (Grundwert, je Ebene, Faktor solo) | = (# + # * g.floor) * (# if g.n_players == 1 else 1)
tempo | Faktor | self.spd *= #
schaden | Faktor | self.dmg *= #
sicht | px | self.sight = #
hackkonterChance | Anteil (nur guard, gunner) | random.random() < #:
ersterSpezialangriff | s (von, bis) | self.psycho_cd = random.uniform(#, #)
@ actors NPC.on_hit | gegnerReaktion
psychoSpezialSperreNachTreffer | s | self.psycho_cd = max(self.psycho_cd, #)
mindestReaktion | s | self.react_t = max(self.react_t, #)
mindestAngriffspause | s | self.atk_cd = max(self.atk_cd, #)
@ actors NPC.think | gegnerReaktion
reaktionPsycho, reaktionFest, reaktionZufall | s | self.react_t = # if self.psycho else # + random.random() * #
alarmzeichen | s | self.alert_mark = #
verfolgungOhneSicht | s | self.search_t = #5.0
zivilistenFluchtVorPsycho | (Reichweite px) | math.hypot(o.x - self.x, o.y - self.y) < #)
@ actors NPC.update | gegnerBewegung
denktakt | s (fest, zufällig) | self.think_dt = # + random.random() * #
bedraengtUnter | px | if see and d < #:
zielSperre | s vor dem Schlag | (mel or self.windup <= #)
nahkampfSchritt | (s vor dem Schlag) | (not self.stepped) and (self.windup <= #)
nahkampfSchrittTempo | px/s | self.knock(math.cos(self.ang) * #, math.sin(self.ang) * #)
warteringAussen | px (ohne Angriffsmarke) | if not see or d > #:
warteringInnen | px | elif d < #:
warteringTempo | Faktor heran | sp *= #.8
warteringTempoZurueck | Faktor zurück | sp *= #.55
warteringTempoSeitlich | Faktor seitlich | sp *= #.3
schlagreichweite | Anteil von reach | elif d > reach * # or not see:
flankenVersatz | px | dy / d * self.strafe * #
sprungTempoNahkampf | px/s | self.knock(dx / d * #, dy / d * #)
zweiteAnsageWarten | s | self.atk_cd = #.24
ansageTempo | Faktor | sp *= #.35
flankierPause | s (fest, zufällig) | self.flank_t = # + random.random() * #
wunschabstandHeavy, wunschabstandFlanker, wunschabstandAnker, wunschabstandSonst | px | pref = # if self.kind == 'heavy' else # if self.role == 'flanker' else # if self.role == 'anker' else #
heranrueckenAb | Faktor auf den Wunschabstand | if not see or d > pref * #:
rueckzug | (Tempo, unter Anteil des Wunschabstands, Vorrücken darüber) | back = # if d < pref * # else # if d > pref else 0
seitlichFlanker, seitlichAnker, seitlichSonst | Anteil Tempo | k = 0.0 if ~ else # if self.role == 'flanker' else # if self.role == 'anker' else #
sprungTempoSchuetze | px/s | py * 0.85) * #)
salveSmg | Schuss je Angriff | self.burst = # if self.weapon == 'smg' else 1
salvenabstand | s | self.windup + # * (self.burst - 1)
ohneMarkeErneut | s (fest, zufällig) | self.atk_cd = # + random.random() * #
glaettungKampf, glaettungRuhig | 1/s (exp) | _k = # if st == 'combat' else #
glaettungBremsen | Faktor | _k *= #
kollisionsradius | Faktor auf den Radius | mvy * sp * dt, self.r * #, self.flying)
drehenBeiVerdacht | Radiant/s | self.ang += max(-# * dt, min(# * dt, ang_diff
@ actors NPC.update | cyberpsycho
berserkerUnter | Anteil Leben | self.hp <= self.maxhp * #:
berserkerSchild | Schildpunkte | self.shield = max(self.shield, #)
berserkerSchaden | Faktor | self.dmg *= #
@ actors NPC.psycho_special | cyberpsycho
pauseMantis, pauseSandevistan, pauseSchockwelle, pauseHackkonter | s | self.psycho_cd = {'mantis': #, 'sandevistan': #, 'schockwelle': #, 'hackkonter': #}
mantisSprung | px/s | self.knock(dx / d * #, dy / d * #)
sandevistanSatz | px/s | self.knock(-dy / d * side * #
sandevistanDauer | s | self.psycho_dodge_t = #
schockwelleRadius | px | if d < # and g.world.los
schockwelleSchaden | Schaden (mal Gegnerfaktor) | g.hurt(a, # * self.dmg, 'shock'
schockwelleRueckstoss | px/s | dx / (d or 1) * #
hackkonterFaehigkeit | s | t.acd = max(t.acd, #)
hackkonterFeuer | s | t.fire_cd = max(t.fire_cd, #)
@ actors NPC.psycho_try_special | cyberpsycho
reichweiteMantis | px (von, bis) | kind == 'mantis' and # < d < #
reichweiteSandevistan | px (von, bis) | (# < d < #)) or (kind == 'schockwelle'
reichweiteSchockwelle | px (bis) | kind == 'schockwelle' and d < #
reichweiteHackkonter | px (bis) | kind == 'hackkonter' ~d < #
ansageMantis, ansageSandevistan, ansageSchockwelle, ansageHackkonter | s | self.psycho_tell = {'mantis': #, 'sandevistan': #, 'schockwelle': #, 'hackkonter': #}
@ actors NPC.token_free | angriffsmarken
spaetAbEbene | Ebene | ATK_TOKEN_GLOBAL_LATE if g.floor >= #
@ actors NPC.update_press | angriffsmarken
bedraengerJeZiel | Nahkämpfer zugleich | if c < # or self.psycho:
bedraengerVerliertNach | s ohne Nähe | g.time - self.press_seen > #
@ actors NPC.do_attack | gegnerAngriff
pauseNahkampf | s (Mindestwert, Zähler durch Waffenrate) | self.atk_cd = max(#, # / w['rate'])
pauseSchuss | s (fest, zufällig, Faktor Schrotflinte) | self.atk_cd = (# + random.random() * #) * rate_mult * (# if self.weapon
@ actors NPC.calm_move | gegnerRuhig
tempoUmhergehen, tempoPsycho | Faktor | mv[1], sp * (# if not self.psycho else #))
tempoZurueckZumPosten | Faktor | mv[1], sp * #.6)

@ actors NPC.boss_update | boss
erwachtUnter | px mit Sichtlinie | if bd < # and g.world.los
beruehrungSchaden | Schaden | g.hurt(p, # * dm, 'blunt', self, (p.x - self.x) * 12
beruehrungPause | s | 'boss_touch_t', -9.0) > #)
beruehrungAbstand | px über beide Radien | < self.r + p.r + #) and
phase3Ruhe | s | self.b_rest = max(self.b_rest, #.0)
phase3WachenAbstand | px | g.world.free_spot_near(self.x + math.cos(a) * #
phase3WachenBetaeubt | s (fest, je Nummer) | q.stun = # + # * i
phase3WachenLeben | Faktor | q.maxhp = q.hp = q.maxhp * #
beschwoerungHoechstensHelferDa | Anzahl | if adds <= #:
beschwoerungRuhe | s | self.b_rest = max(self.b_rest, #.5)
naehertSichAb | px | if d > #:
nahangriffUnter | px | if d < #190:
mittelangriffUnter | px | elif d < #:
moerserEinschlag | (Radius px, Schaden) | g.explode(m[0], m[1], #, # * dm
@ actors NPC.boss_update | bossAnsturm
zieltBis | s | if self.b_timer < #0.65:
ansageBis | s | elif self.b_timer < #.95:
laufBis | s | elif self.b_timer < #1.65:
tempo | px/s | sp = #
trefferZuschlag | px über Bossradius | < self.r + # and (g.time
schadenKrampus, schadenNikolaus | Schaden | g.hurt(p, (# if kr else #) * dm
rueckstoss | px/s | math.cos(self.b_ang) * #, math.sin(self.b_ang) * #)
@ actors NPC.boss_update | bossKette
zieltBis | s | if self.b_timer < #.7:
ansageBis | s | elif self.b_timer >= #:
laenge | px | L = #
halbeBreite | px | abs(-qx * sa + qy * ca) < #
schaden | Schaden | g.hurt(p, # * dm, 'blade'
@ actors NPC.boss_update | bossTeppich
start | s | if self.b_timer > # and self.b_n == 0:
reiheAbstand | px (erste, je weitere) | fwd = # + row * #
spaltenAbstand | px (Abstand, Versatz jeder zweiten Reihe, Grundversatz) | lat = (k_ - 1) * # + row % 2 * # - #
zuender | s (erste Reihe, je weitere) | self.b_marks.append([x, y, # + row * #, 'gift'
@ actors NPC.boss_update | bossStampfstoss
ansageBis | s | if self.b_timer >= #.85:
radius | px | if not p.downed and pd < #:
schaden | Schaden | g.hurt(p, # * dm, 'blunt', self, (p.x - self.x) / (pd
rueckstoss | px/s | (p.x - self.x) / (pd or 1) * #
@ actors NPC.boss_update | bossKugelring
ringeRaserei, ringe | Anzahl | rings = # if rage else #
takt | s (erster Ring, je weiterer) | self.b_timer >= #0.9 + #.75 * self.b_n:
kugelnKrampus, kugelnNikolaus | je Ring | cnt = # if kr else #
kugel | (Tempo px/s, Schaden) | a, #, # * dm, 'fire' if kr
kugelLebenRadius | (s, px) | (255, 80, 80), life=#, r=#)
@ actors NPC.boss_update | bossSpirale
start | s | if self.b_timer >= #.8:
drehung | Radiant/s | self.b_ang += dt * #.5
armeRaserei, arme | Anzahl | arms = # if rage else #
schuesse | (Anzahl, erster s, Abstand s) | if self.b_n < # and self.b_timer >= #.8 + # * self.b_n:
kugel | (Tempo px/s, Schaden) | k * TAU / arms, #, # * dm
@ actors NPC.boss_update | bossMoerser
start | s | if self.b_timer > # and (not self.b_marks):
streuung | px (fest, zufällig) | rr = # + random.random() * # if i else 0
zuender | s (erste Marke, je weitere) | math.sin(a) * rr, # + i * #])
@ actors NPC.boss_update | bossLaser
zieltBis | s | if self.b_timer < #0.65:
startwinkel | Radiant neben dem Ziel | self.b_ang = math.atan2(dy, dx) - #
drehung | Radiant/s | self.b_ang += dt * #.75
schuesse | (Anzahl, erster s, Abstand s) | if self.b_n < # and self.b_timer >= #.9 + # * self.b_n:
kugel | (Tempo px/s, Schaden) | self.b_ang, #, # * dm
kugelLebenRadius | (s, px) | (120, 255, 255), life=#, r=#)
@ actors NPC.end_mode | boss
ruheNachAngriff | s (Mindestwert, Höchstwert) | self.b_rest = max(#, min(#, pause))
naechsterAngriff | s nach der Ruhe | self.b_t = #

@ game Game.fire_weapon | schuss
muendung | px vor dem Körper | ox, oy = (owner.x + math.cos(ang) * #
gegnerStreuung | Grad Zuschlag | spread += #
gegnerSchrotStreuung | Faktor bei mehreren Kugeln in Gegnerhand | spread *= #
prallgranate | (Radius px, Lebenszeit s) | D.BAL['bounce_nade_bounces'], #, #)
schrotTempo | Faktor (von, bis) | speed * (random.uniform(#, #)
railgunRueckstoss | px/s | math.cos(ang) * #, math.sin(ang) * #, cause=cause
railgunTrefferbreite | px um den Strahl | a.y - 14, a.r + #, a.r + #)
kettenblitzKegel | Radiant (erstes Ziel) | cur_ang)) < # + body_ang) and self.world.los
rumble | (Stärke, ms) | self.mgr.rumble(owner.dev, #, #)
@ game Game.melee_attack | nahkampf
sprunghiebReichweite | Faktor | reach *= #
schwungDauer | s | owner.swing = #
sprunghiebRueckstoss | (Faktor, Zuschlag px/s) | (# if lunge else 1) + (# if lunge else 0)
kachelschadenHammer, kachelschadenSaege, kachelschadenBrecher | Schaden | {'demolish': #, 'saw': #, 'breach': #}
verschlosseneTuer | (Mindestwert, Anteil Waffenschaden) | self.world.damage_tile(tx, ty, max(#, w['dmg'] * #), True)
verschlosseneTuerLaerm | px | self.noise(px, py, #20, owner)
kachel | Anteil Waffenschaden | max(tile_dmg, w['dmg'] * #)
@ game Game.melee_attack | spaeter_nahkampfCombo
zeitfenster | s | getattr(owner, 'combo_t', -99) > #:
schaden | Faktor beim dritten Treffer | combo_mult = #.6
partnerNaehe | px | math.hypot(other.x - owner.x, other.y - owner.y) < #)
@ game Game.hurt | schaden
gegenBruder | Faktor | dmg *= #.25
spielerRueckstoss | Faktor | t.knock(kx * #, ky * #)
psychoGegenZivilisten | Faktor | dmg *= #.85
psychoAusweichen | Faktor im Sandevistan | dmg *= #.35
rueckstossFleisch, rueckstossPanzer, rueckstossRoboter | Faktor | kq = # if n.body == 'flesh' else # if n.body == 'armor' else #
rueckstossNachSchaden | (Mindestwert, Höchstwert, Bezugsschaden, Faktor Nahkampf) | kf = max(#, min(#, total_dmg / #)) * (# if melee
trefferzahlStark, trefferzahlSchwach | Multiplikator | if display_mult > # else (150, 150, 160) if display_mult < # else
@ game Game.kill | beute
credits | Faktor | cr = int(cr * #)
psychoCredits | Credits | cr += #0
psychoImplantatChance | Anteil | if random.random() < #:
munition | Anteil | if early else #.22
munitionBisGegenstand | Anteil Zuschlag | elif r < am + #:
waffeFrueh, waffe | Anteil Zuschlag | elif r < am + (# if early else #)
eliteWaffeUnter | Zufallswert | elif n.affixes and r < #:
eliteImplantatUeber | Zufallswert | elif n.affixes and r > #:
@ game Game.random_weapon | beute
waffenwurf | (je Ebene, je Bonus) | random.random() + self.floor * # + bonus * #
stufe3Ab | Wurf | if r > #.0:
stufe2Ab | Wurf | elif r > #:
@ game Game.add_pickup | beute
heilungAlsMunition | Anteil der gestrichenen Heilung | if random.random() < #:
heilungAlsCredits | Credits (fest, je Ebene) | kind, thin_val = ('credits', # + # * getattr(self, 'floor', 1))
implantatErsatzUeber | Zufallswert | elif random.random() > #:
implantatErsatzCredits | Credits (fest, je Ebene) | kind, val = ('credits', # + # * getattr
@ game Game.hurt_prop | props
safeSprengtAb | Schaden in einem Treffer | (not p.used) and (dmg >= #)
fassExplosion | (Radius Fass px, Radius sonst px, Schaden) | p.base - 14, # if k == 'barrel' else #, #, src
kisteCredits | (Anteil, von, bis) | self.drop_credits(p.x, p.y, random.randint(#, #))
@ game Game.explode | explosion
laerm | px | self.noise(x, y, #, src)
kacheln | Schaden (fest, Anteil nach Abstand, Randzuschlag px) | w.damage_tile(tx, ty, # + # * (1 - d / (radius + #)), True)
props | (Radiuszuschlag px, Faktor) | 1 - d / (radius + #)) * #, src
abfall | Anteil bis zum Rand | f = 1 - # * d / radius
eigenbeschuss | Faktor am Spieler | (srcp and a is not src) else #
rueckstoss | px/s | (a.x - x) / (dc or 1) * #
fassZuender | s (fest, zufällig) | self.zones.append([p.x, p.y, 0, # + random.random() * #, src, 'fuse'
@ game Game.emp | emp
betaeubungBoss, betaeubung | s | # if n.boss else #)
schaden | Schaden Schock an Robotern | self.hurt(n, #, 'shock'
tuerenRadius | px | self.unlock_doors(x, y, #)
@ game Game.charge_step | faehigkeiten
rammeFuehler | px voraus | nx, ny = (p.x + math.cos(a) * #
rammePropSchaden | Schaden | self.hurt_prop(pr, #, p
rammeNachlauf | px/s | p.vx, p.vy = (math.cos(a) * #, math.sin(a) * #)
rammeTrefferabstand | px über Gegnerradius | math.hypot(n.x - p.x, n.y - p.y) < # + n.r
rammeRueckstoss | px/s | 'blunt', p, math.cos(a) * #, math.sin(a) * #
@ game Game.use_ability | faehigkeiten
bossPrallt | px/s | p.knock(-math.cos(a) * #, -math.sin(a) * #)
dashTrefferbreite | px um die Linie | - n.y) < # and (not
laerm | px | self.noise(p.x, p.y, #, p)
tarnungSuchzeit | s | n.search_t = #
prallgranate | (Tempo px/s, Lebenszeit s, Radius px, Abpraller) | a, #, D.BAL['pyro_nade_damage'], 'explosive', 'player', (255, 200, 80), #, #, 'nade', #)
geschenke | (Fächer Radiant, Tempo px/s) | a + (i - 2) * #, #, D.BAL['santa_gift_damage']
geschenkeLeben | s | (255, 80, 80), #, 7, 'gift'
@ game Game.use_item | gegenstaende
wurf | (Tempo px/s, Schaden) | p.ang, #, #, 'explosive'
wurfLebenRadius | (s, px) | 'player', col, #, #, {'grenade'
wurfAbpraller | Anzahl | 'molotov': 'molotov'}[key], #)
@ game Game.do_revive | aufhelfen
leben | Anteil | def do_revive(self, o, frac=#)
unverwundbar | s | o.invuln = #
@ game Game.interact | interaktion
reichweiteAufhelfen | px | (math.hypot(o.x - p.x, o.y - p.y) < #)
reichweiteFund | px | bd = #6
reichweiteProp | px bis zur Kante | if d < # and (best is None
reichweitePerson | px | if n.dead or abs(n.x - p.x) > # or
reichweiteTuer | px | if abs(cx - p.x) >= # or
@ game Game.prop_action | interaktion
halteSafe | s | ('Safe knacken (laut!)', #)
halteMainframe | s | ('Mainframe hacken', D.BAL['hacker_mainframe_hold'] if p.cls == 'hacker' else #)
halteTerminal | s | D.BAL['hacker_terminal_hold'] if p.cls == 'hacker' else #)
halteGeldautomat | s | ('Geldautomat aufbrechen (Verbrechen!)', #)
@ game Game.setback | niederlage
kartenVersatz | Zufallsstart | self.seed += # * self.setbacks
leben | Anteil | p.hp = p.maxhp * #
unverwundbar | s | p.invuln = #
@ game Game.__init__ | niederlage
chipsSolo | Anzahl | self.chips_max = # if self.solo
@ game Game.update | klonchip
warten | s nach dem Niedergang beider | if self.revive_all_t > #:
leben | Anteil | self.do_revive(p, #)
unverwundbar | s | p.invuln = #
wegstossen | (Reichweite px, Betäubung s) | if d < # and (not n.boss):
betaeubung | s | getattr(n, 'stun', 0.0)), #)
stoss | px/s | n.knock((n.x - p.x) / (d or 1) * #
@ game Game.update | welt
aktivBereich | px (halbe Breite, halbe Höhe) | if abs(n.x - p.x) < # and abs(n.y - p.y) < #:
figurenAbstand | px | if d < #:
laermWandbruch | px | self.noise(cx, cy, #)
@ game Game.load_floor | ebene
auftragszielLeben | Faktor | n_.maxhp *= #
eliteChance | Anteil (fest, je Ebene) | random.random() < # + # * n)
psychoAbEbene, psychoZweiAbEbene | Ebene | n_psy = 0 if n < # or n in C.BOSS_FLOORS else 1 if n < # else 2
psychoEbene2Entfaellt | Anteil | if n == 2 and random.random() < #:
psychoAbstandStart | px | math.hypot(q.x - sx, q.y - sy) > #)
lebenMindestens | Anteil | p.hp = max(p.maxhp * #
unverwundbar | s | p.invuln = #
creditsFund | Credits (fest, je Ebene) | pk_['val'] = # + # * self.floor
@ game Game.open_doors_near | tueren
oeffnenAb | Kacheln | if abs(a.x - cx) < T * #
offenGegner | s | getattr(a, 'is_player', False) else #):
@ world World.update_doors | tueren
schliesstNichtUnter | Kacheln | if abs(ax - cx) < T * #
nachlauf | s | max(self.door_timer[key], #)
@ world World.damage_tile | tueren
verschlossenMindestschaden | Schaden ohne Werkzeug | (not tool) and (dmg < #)
@ game Game.aim_assist | zielhilfe
reichweite | px | if d - n.r > # or d < 4:
abstandsgewicht | px je Radiant | - body_ang) + d / #
@ game Game.update_props | geschuetz
streuung | Radiant | random.uniform(-#, #), D.BAL['turret_speed_ally']
ohneAlarmAbEbene | Ebene | or self.floor >= #):
@ game Game.update_bullets | geschosse
gegnerKugelnDurchFigurenhoehe | px | a.y - 18, a.r + b.r + #, a.r + b.r + #)
abwehrTempo | Faktor | b.vx, b.vy = (-b.vx * #, -b.vy * #)
abwehrLeben | s | b.life = #.0
flammeAbfall | (Mindestwert, Faktor, Lebenszeit s) | fall = min(1.0, # + # * b.life / #)
propSchaden | Faktor | self.hurt_prop(pr, b.dmg * #, b.owner
kachelSchrot, kachelSaege, kachelKinetisch, kachelSonst | Schaden | {'breach': #, 'rocket': 0, 'saw': #}.get(b.special, # if b.dtype == 'kinetic' else #)
molotowZone | (Radius px, Dauer s) | self.zones.append([b.x, b.y + 16, #, #, b.owner, 'fire'
@ game Game.spawn_bullet | geschosse
hoechstzahl | Stück | if len(self.bullets) > #:
@ game Game.update_pickups | funde
aufnehmenUnter | px | pk['y']) >= #:
magnetAb | s nach dem Fallen | if pk['t'] > #:
magnetTempo | px/s | / d * # * dt
@ game turret_damage | geschuetz
ebeneGrenzen | Ebene | f = max(#, min(#, f))
@ game atm_quickhack_credits | spaeter_quickhack
geldautomat | Credits (fest, je Ebene) | return # + # * max(1
@ game generator_divert_credits | spaeter_quickhack
generator | Credits (fest, je Ebene) | return # + # * max(1
@ game Game.quickhack_candidates | spaeter_quickhack
reichweite | px | HR = #
kostenBoss, kostenPsycho, kostenPanzer, kostenSonst | RAM | c = # if getattr(obj, 'boss', False) else # if ~ else # if ~ else #

@ game Game.shake | wackeln
haupt | (Höchstwert px, Faktor) | min(#, max(self.shake_v, v * # * m))
stoss | (Höchstwert px, Faktor) | k = min(#, v * #) * m
@ game Game.update | wackeln
abklingen | px/s (fest, je Stärke) | self.shake_v - (# + self.shake_v * #) * dt
stossAbklingen | 1/s (exp) | _kd = math.exp(-# * dt)
blitzAbklingen | 1/s | self.flash_v - # * dt
@ game Game.float_text | schwebetext
buendelnWortX, buendelnZahlX, buendelnWortY, buendelnZahlY | px | (# if _word else #) and (abs(f[1] - y) < (# if _word else #))
stapelHoechstens | Anzahl | if _stack >= # and
stapelAbstand | px | y - _stack * #
@ game Game.update | schwebetext
steigen | px/s | f[1] -= # * dt
dauer | s | f[4] < #]
@ game Game.boss_summon | bossHelfer
abstand | px (fest, je Versuch) | rr = # + # * _try
abstandSpieler | px | p.y - y) > # for p
betaeubt | s (fest, je Nummer) | q.stun = # + # * i
@ game Game.boss_dead | beute
bossCredits | Credits | self.drop_credits(b.x, b.y, #)

@ game Game.compute_views | kamera
zoomTempoSchnell, zoomTempo | 1/s | rate = # if cs['fast'] > 0 else #
zoomTempoGemeinsam | 1/s | rate = #.6
zoomSchnellDauer | s nach Zoomwechsel | cs['fast'] = #.45
gemeinsamPasstIn | Anteil Bild (Breite, Höhe) | zfit = min(W * # / max(1.0, dx), H * # / max(1.0, dy))
rasterHaelfte | px (Mindestbreite Bild) | LW = max(#, min(W
randOben, randUnten, randSeite | px | mt, mb, mxx = (# / zf, # / zf, # / zf)
folgen | Restanteil je Bild bei 60 Hz | f = 1.0 - # ** (dt * 60.0)
folgenSplitSchnell, _gs, folgenSplitNormal, _gn, folgenSplitWeich | Restanteil je Bild bei 60 Hz (Grenzen: Blendzeit s) | f2 = 1.0 - (# if bt < # else # if bt < # else #) ** (dt * 60.0)
vorausX | (Höchstwert px, Faktor s) | cx += max(-#, min(~, ~ / len(alive) * #))
vorausY | (Höchstwert px, Faktor s) | cy += max(-#, min(~, ~ / len(alive) * #))
mitteHoehe | px über den Füßen | cy = sum((p.y for p in alive)) / len(alive) - #
sanftesAnhalten | (Mindestanteil, Abstand px) | _ff = f * min(1.0, max(#, _cd / #))
@ game Game.compute_views | split
teilenGewolltAb | Anteil Bild (Breite, Höhe) | want = bool(want and (dx > # * LW0 or dy > # * LH0))
zusammenNachBoss, zusammenNach, zusammenBreite, zusammenHoehe | s, s, Anteil Bild | if since > (# if bossf else #) and dx < # * VW and (dy < # * VH):
teilenNach, teilenBreite, teilenHoehe, sofortBreite, sofortHoehe | s, dann Anteil Bild | elif since > # and (dx > # * VW or dy > # * VH) or dx > # * VW or dy > # * VH:
seitenwechselAb | (Anteil Breite, Verhältnis zur Höhe) | if abs(a.x - b.x) > # * LW0 and dx > dy * #:

@ combat_fx attach | trefferstopp
zeitlupe | Faktor auf dt | dt *= #
@ combat_fx stop | trefferstopp
hoechstdauer | s | t = min(#, max(0.0, t))
abstand | s | g.time - g._hitstop_at > #
@ combat_fx on_hit | trefferstopp
kritisch | s | stop(g, #.045)
nahkampfStark, nahkampfAb, nahkampf | s, Schaden, s | stop(g, # if dmg >= # else #)
schuss40 | s | stop(g, #.05)
schuss24 | s | stop(g, #.03)
schuss17 | s | stop(g, #.018)
@ combat_fx on_hit | trefferzahlen
buendeln | s | getattr(n, '_dn_at', -9.0) > # or n.hp <= 0:
@ combat_fx on_hit | taumeln
abstand | s | getattr(n, 'stag_at', -9.0) > #:
dauer | s (fest, Höchstanteil, Faktor Schadensanteil, Nahkampf, Höchstwert Rückstoß, Teiler) | dur = # + min(#, dmg / max(1.0, n.maxhp) * #) + (# if melee else 0.0) + min(#, k / #)
@ combat_fx pre_kill | toeten
wurf | (ab Rückstoß px/s, Höchstwert px, Faktor s) | d = min(#, k * #)
stoppSchwer, stopp | s | stop(g, # if melee or ~ else #)
stoppSonst | s | stop(g, #.025)
@ combat_fx on_fire | rueckschlag
wackelnSchwerst, wackelnSchwer | Stärke | g.shake(# if key in ('rocket', 'railgun') else #
eigenerStoss, eigenerStossRailgun | px/s | owner.knock(-math.cos(ang) * (# if key != 'railgun' else #)
@ combat_fx _floor | elite
panzerplatten | Faktor Leben | n.maxhp = n.hp = n.maxhp * #
spaetAbEbene | Ebene | elif g.floor >= # and (not n.affixes)
@ combat_fx _early_weapon | beute
fruehwaffeAbstand | px (Reihenfolge) | for d in (#, #, #):
@ combat_fx _update | beute
lautlosBonus | Credits je leise erledigtem Auftrag (fest, je Ebene) | bonus = (# + # * g.floor)

@ events Events.on_crime | fahndung
punkteToter, punkteDiebstahl, punkteTreffer | Hitzepunkte | pts = # if dead else # if victim is None else #
polizistTot, polizistTreffer | Zuschlag Hitzepunkte | pts += # if dead else #
tatWiederholung | s | [0] < # if
abzugWiederholungPolizist, abzugWiederholung | Hitzepunkte | pts - (# if law_victim else #)
verfolgung | s (fest, je Stern) | g.wanted = max(g.wanted, # + # * self.stars)
@ events Events.update_wanted | fahndung
hitzeVerfliegtNach | s ohne Tat (ohne Stern) | g.time - self.last_crime_t > #:
hitzeVerfliegt | Punkte/s ohne Stern | self.heat - dt * #.03)
hitzeVerfliegtMitStern | Punkte/s ungesehen | self.heat - dt * #.012)
ungesehenNach | s ohne Tat | g.time - self.last_crime_t > #)
naechsterStern | s (fest, je Stern) | g.wanted = # + # * self.stars
@ events Events.cop_price | fahndung
schmiergeldPotenz | Sterne hoch | max(1, self.stars) ** #
@ events Events.cost | preise
rundung | Credits | / #) * 5
@ events Events.update_vehicles | fahrzeuge
wunschtempo | px/s (fest, je px Restweg) | want = min(top, # + rem * #)
bremsen | px/s^2 | max(-# * dt, min(VEH_ACCEL
haltVorFigur | px (hinten, vorn, seitlich) | if -# < ax < # and lat < #:
@ events Events.update_tanks | labor
zombieBenommen | s | zb.stun = #
@ events Events.update_weather | wetter
blitzAbstandKampf, _bk, blitzAbstand, _bn | px (von, bis) | random.uniform(#, #) if g.combat_t > 0 else random.uniform(#, #)
blitzRadius | px | math.hypot(a.x - x, a.y - y) < #)
blitzSchaden | Schaden (fest, je Ebene) | g.hurt(a, # + # * g.floor, 'shock'
blitzBetaeubungSpieler, blitzBetaeubung | s | # if a.is_player else #)
@ events Events.can_start | vorfaelle
hoechstensFigurenNah | Anzahl | return near <= # and
@ events Events.update_incident | vorfaelle
haendlerGerettetPreis | Faktor | self.shop_factor = #.7
haendlerVerlorenPreis | Faktor | self.shop_factor = #.2
@ events_gangs Gangs.hangout_spots | gangs
abstandStart | px | avoid = [(sx, sy, #)]
abstandAusgang | px | avoid.append((ex[0], ex[1], #))
abstandBaum | px | g.tree.y, #))
abstandHaendler | px | avoid.append((n.x, n.y, #))
abstandReviere | px | c[1] - o[1]) > # for o
@ events_gangs Gangs.toll | gangs
wegzoll | Credits (fest, je Ebene) | self.ev.cost(#, #)
@ events_gangs Gangs.war_reward | gangs
kriegslohn | Credits (fest, je Ebene) | return # + # * self.g.floor
@ events_gangs Gangs.tick | gangs
revierbeute | Credits (fest, je Ebene) | gang['y'] + 40, # + # * g.floor)
warnenWiederNach | s | gang['cool'] = g.time + #
@ events_gangs Gangs.start_war | gangs
kriegerJeSeite | Anzahl (fest, +1 ab Ebene 3, +1 ab Ebene 7) | k = # + (# if g.floor >= 3 else 0) + (# if g.floor >= 7 else 0)
@ events_gangs Gangs.war_result | gangs
kriegsbeute | Credits (fest, je Ebene) | g.drop_credits(x, y, # + # * g.floor)

@ levelgen _Gen.populate | bevoelkerung
figurenZiel | Anzahl (fest, je Ebene) | target = int(# + # * fl
feindeZuZweit, _zj, feindeSolo, _sj | Anzahl (fest, je Ebene) | _budget = int(# + # * fl if self.np >= 2 else # + # * fl)
figurenMindestens | Anzahl | while len(self.npcs) < #:
schluesselkarteWache | Anteil | kind in ('guard', 'cop') and rng.random() < #
schluesselkarteForscher | Anteil | 'keycard' if rng.random() < #.15 else None
@ levelgen _Gen.guard_kind | bevoelkerung
wacheGangSchlaeger | Anteil | return 'thug' if rng.random() < #
wacheAbEbene9 | Anteil | if fl >= 9 and q < #:
wacheAbEbene6 | Anteil | if fl >= 6 and q < #:
wacheAbEbene6Ninja | Anteil | return 'ninja' if rng.random() < #
wacheAbEbene3 | Anteil (fest, je Ebene) | if fl >= 3 and q < # + # * fl:
@ levelgen _Gen.loot | bevoelkerung
raumbeuteBoss, raumbeuteGesperrt, raumbeute | Anteil | p = (# if self.boss else #) if r['restricted'] else #

@ inputs _Repeat.pulse | eingabe
menueErsteWiederholung | s | self.t[key] = #.35
menueWiederholung | s | self.t[key] = #.13
@ inputs InputManager._poll_pad | eingabe
stickVollausschlag | Rand vor 1 | (1 - dead - #)
schleichenBisWaehrend, schleichenBis | Ausschlag | <= (# if _was else #)
zielenAb | Zuschlag auf die Totzone | has_aim = la > dead + #
ausloeserAb | Druck | fire=rt > #
@ inputs InputManager.rumble | eingabe
tiefeFrequenz | Faktor | p.rumble(strength * #
@ inputs PressBuffer.press | eingabepuffer
standard | s | def press(self, name, window=#)
'''

EINHEITEN = ('Längen px (48 px = 1 Kachel), Zeiten s, Tempo px/s, Winkel wie angegeben, y zeigt nach unten, '
             'Farben RGB 0-255, Anteile 0-1')

BAL_WEG = re.compile(r'(track|blood)_|sneak_track_|(door|window|lamp)_(trace_s|sight|detect_s|search_s|decay_s)$|'
                     r'window_shard_|disguise_blood_|hide_calm_unused')
BAL_SPAETER = ('light', 'dyn', 'cover', 'body', 'down', 'drag', 'hide', 'distract', 'disguise', 'window', 'bind',
               'interrogate', 'surrender', 'stash', 'radio', 'lamp', 'neon')
BAL_THEMEN = OrderedDict((
    ('heilungUndSchild', 'shield regen medic vamp lifesteal killheal heal revive'),
    ('schadensgrenzen', 'dr dmg'),
    ('skalierung', 'mod elite boss early'),
    ('verbuendete', 'ally hack rudi'),
    ('waffen', 'rail saw chain spinup rocket nade gift bounce shock chill tranq burn fire'),
    ('implantate', 'hp crit armor brother ammo cool ricochet boom frost second magnet credit berserk drone thorns '
                   'dodge melee speed'),
    ('klassen', 'runner dash hacker tank charge cloak ambush unaware sleep frozen pyro santa'),
    ('affixe', 'affix'),
    ('wahrnehmung', 'sight detect suspicion sneak noise camera search patrol guard door lockpick takedown'),
    ('geschuetz', 'turret'),
    ('alarmUndPolizei', 'witness crime police alarm reinf'),
))

# Texte: Funktionen, deren Texte nicht oder nur als "später" übernommen werden (Muster auf "modul:funktion").
TEXT_WEG = re.compile(
    r'track|blood|_trace|validate|toast_priority|_label_price|_sanitize|interact_desc|resolve_boss|apply_choice|Season|season|journey|restart_|bind_plan|apply_bind|bound|'
    r'interrogat|surrender|intel|stash|lamp|radio|_imm|immersion|_news|raid|waerme|warmth|draw_stadtform|'
    r'settings:(_gfx|graphics|set_graphics|apply_graphics)|_hook_err|main:(snd|hush)|meta:(_read|_write)', re.I)
TEXT_SPAETER = re.compile(
    r'disguis|hide|hideout|distract|drag|quickhack|_hack|hack_|terminal_|slot_|bless|fortress|prisoner|'
    r'ambulance|cover_|window_|trace_|kb2|fixer|preview|captions?$|_draw_stats|SelectScreen._extras|draw_trace|'
    r'edge_marker|actor_marker|marker_', re.I)
# Wörter, die auf später eingeplante oder weggelassene Mechaniken deuten: Der Text bekommt "pruefen": wahr.
TEXT_PRUEFEN = re.compile(
    r'fessel|verh[öo]r|ergib|ergeb|verkleid|uniform|versteck|k[öo]rper|leiche|bewusstlos|fenster|flasche|blutet|combo|'
    r'\bdeal\b|vertrieben|jahreszeit|\bjahr\b|stadtged|neigung|umsehen|hell|dunkel|lampe|neonreklame|licht aus|wrack|'
    r'hack-modus|tastatur 2|glücksautomat|gl[üu]ck$|segen|spendenbox|knast|maxtac|terminator|söldnerin|geheimklasse|'
    r'goldspur|heiligabend-modus|software|pre-baked|2\.5d|schatten|atmosph|render-|partner vermisst|ablenk', re.I)
KEIN_TEXT_AUFRUF = {'sfx', '_sfx', '_sfx_min', 'print', 'getattr', 'hasattr', 'setattr', 'get', 'pop', 'setdefault',
                    'open', 'join', 'startswith', 'endswith', 'strftime', 'strptime', 'split', 'replace', 'isinstance',
                    'say', 'play', 'rumble', 'take', 'peek', 'press', 'icon', '_icon', 'has', 'SysFont', 'Font',
                    'encode', 'decode', 'write', 'dump', 'dumps', 'remove', 'RuntimeError', 'ValueError', 'track'}
SENKEN = {'toast': 'Meldung', 'float_text': 'Schwebetext', 'caption': 'Untertitel', 'text': 'Oberfläche',
          'text_surf': 'Oberfläche', '_render': 'Oberfläche', '_render_fit': 'Oberfläche',
          '_glow_text': 'Oberfläche', 'prompt_lines': 'Hinweis'}


class Abbruch(Exception):
    pass


# ------------------------------------------------------------------------------------------------ Werkzeug
def runden(v):
    """Rundet Rechenreste weg (0.30000000000000004), ändert echte Werte nicht."""
    if isinstance(v, float):
        if not math.isfinite(v):
            raise Abbruch('Unendlicher Wert in den Daten')
        r = round(v, 6)
        return int(r) if r == int(r) and abs(r) < 1e9 and '.' not in repr(v).rstrip('0').rstrip('.') else r
    return v


def ohne_angabe(satz):
    """Ersetzt den einen Satz am Lagerfeuer, der eine persönliche Angabe nennt (W-29). Erkannt wird er am Ende."""
    ende = 'und du rennst mir trotzdem davon.'
    return 'So viel Vorsprung, ' + ende if satz.endswith(ende) else satz


class Ausgabe:
    """Schreibt Tabellen, ersetzt dabei die Namen und merkt sich die Dateien."""

    def __init__(self, ziel, brueder):
        self.ziel = ziel
        self.dateien = OrderedDict()
        self.ersetzt = 0
        self.namen = [(b['name'], HELDEN[k]) for k, b in brueder.items()]
        if len(self.namen) != 2 or any(not n for n, _ in self.namen):
            raise Abbruch('Heldentabelle der Vorlage nicht wie erwartet')
        # Wortanfang genügt: So wird auch der Genitiv ersetzt, Wörter mit dem Namen im Inneren bleiben heil.
        self.regeln = [(re.compile(r'(?<![^\W\d_])' + re.escape(n), re.I), n, neu) for n, neu in self.namen]

    def sauber(self, s):
        for muster, alt, neu in self.regeln:
            def tausch(m):
                self.ersetzt += 1
                t = m.group(0)
                return neu.upper() if t.isupper() else neu.lower() if t.islower() else neu
            s = muster.sub(tausch, s)
        return s

    def wandeln(self, v):
        if v is None or isinstance(v, bool):
            return v
        if isinstance(v, str):
            return self.sauber(v)
        if isinstance(v, (int, float)):
            return runden(v)
        if isinstance(v, dict):
            return OrderedDict((self.sauber(str(k)), self.wandeln(w)) for k, w in v.items())
        if isinstance(v, (set, frozenset)):
            return [self.wandeln(w) for w in sorted(v, key=str)]
        if isinstance(v, (list, tuple)):
            return [self.wandeln(w) for w in v]
        raise Abbruch('Unerwarteter Typ in den Daten: %s' % type(v).__name__)

    def schreibe(self, name, daten, herkunft, hinweis='', einheiten=EINHEITEN):
        kopf = OrderedDict(tabelle=name, herkunft=herkunft, einheiten=einheiten)
        if hinweis:
            kopf['hinweis'] = hinweis
        kopf['anzahl'] = len(daten)
        inhalt = self.wandeln(OrderedDict(_kopf=kopf, daten=daten))
        text = re.sub(r'\[\s+((?:-?[\d.e+-]+,\s+)*-?[\d.e+-]+)\s+\]',
                      lambda m: '[' + re.sub(r'\s+', ' ', m.group(1)) + ']',
                      json.dumps(inhalt, ensure_ascii=False, indent=2, allow_nan=False)) + '\n'
        pfad = os.path.join(self.ziel, name + '.json')
        with open(pfad, 'w', encoding='utf-8', newline='\n') as f:
            f.write(text)
        self.dateien[name] = len(daten)


def pruefe_dateien(aus):
    """Liest jede Ausgabedatei neu: gültiges UTF-8-JSON, keine echten Namen, keine persönlichen Pfade."""
    fehler = []
    for name in sorted(f for f in os.listdir(aus.ziel) if f.endswith('.json')):
        with open(os.path.join(aus.ziel, name), 'rb') as f:
            roh = f.read()
        text = roh.decode('utf-8')
        json.loads(text)
        if roh[:3] == b'\xef\xbb\xbf' or b'\r' in roh:
            fehler.append('%s: BOM oder CR' % name)
        for i, (muster, alt, _) in enumerate(aus.regeln):
            if muster.search(text) or alt in text or alt.upper() in text:
                fehler.append('%s: echter Name Nummer %d' % (name, i + 1))
        if re.search(r'[A-Za-z]:[\\/]+Users|/home/|[\w.+-]+@[\w-]+\.[a-z]{2,}', text):
            fehler.append('%s: Benutzerpfad oder E-Mail-Adresse' % name)
    if fehler:
        raise Abbruch('Schlussprüfung: ' + '; '.join(fehler))


# ----------------------------------------------------------------------------------------- Programmtext lesen
def lies_module(vorlage, namen):
    return {n: ast.parse(open(os.path.join(vorlage, n + '.py'), encoding='utf-8').read()) for n in namen}


def funktionen(baum):
    """Alle Funktionen eines Moduls als Name -> Knoten (Methoden als Klasse.Methode)."""
    raus = OrderedDict()

    def geh(koerper, vor):
        for k in koerper:
            if isinstance(k, ast.ClassDef):
                geh(k.body, vor + k.name + '.')
            elif isinstance(k, ast.FunctionDef):
                raus[vor + k.name] = k
    geh(baum.body, '')
    return raus


ZAHL = r'(?<![\w.])(-?\d+(?:\.\d+)?(?:e-?\d+)?)(?![\d.])'


def muster_zu_regex(muster):
    """# = Zahl, ~ = beliebig. Steht hinter # noch ".25" oder "0", ist das ein Anker:
    Er wählt unter ähnlichen Zeilen aus und schlägt Alarm, wenn sich die Vorlage ändert."""
    teile = re.split(r'(#(?:\d*\.\d+|\d+)?|~)', muster)
    raus = ''
    for t in teile:
        if t == '~':
            raus += '.*?'
        elif t.startswith('#'):
            raus += ZAHL if t == '#' else r'(?<![\w.])(-?\d*%s)(?![\d.])' % re.escape(t[1:])
        else:
            raus += re.escape(t)
    return re.compile(raus)


def lies_konstanten(baeume):
    fn = {m: funktionen(b) for m, b in baeume.items()}
    texte, daten, fehler, gruppe, quelle, zeilen = {}, OrderedDict(), [], None, None, []
    for roh in KONSTANTEN.strip().splitlines():
        if not roh.strip():
            continue
        if roh.startswith('@'):
            kopf, gruppe = [x.strip() for x in roh[1:].split(' | ')]
            modul, name = kopf.split()
            if name not in fn[modul]:
                raise Abbruch('Funktion fehlt: %s:%s' % (modul, name))
            quelle = '%s.py:%s' % (modul, name)
            if quelle not in texte:
                texte[quelle] = [z.strip() for z in ast.unparse(fn[modul][name]).splitlines()]
            zeilen = texte[quelle]
            daten.setdefault(gruppe, OrderedDict())
            continue
        schluessel, einheit, muster = [x.strip() for x in roh.split(' | ', 2)]
        regex = muster_zu_regex(muster)
        funde = {m.groups() for z in zeilen for m in regex.finditer(z)}
        if len(funde) != 1:
            fehler.append('%s %s.%s: %d verschiedene Treffer %s' % (quelle, gruppe, schluessel, len(funde),
                                                                    sorted(funde)[:4]))
            continue
        werte = [float(w) if '.' in w or 'e' in w else int(w) for w in funde.pop()]
        namen = [s.strip() for s in schluessel.split(',')]
        if len(namen) == 1:
            # x- und y-Anteil derselben Zeile nennen dieselbe Zahl doppelt: ein Wert genügt
            paare = [(namen[0], werte[0] if len(set(werte)) == 1 else werte)]
        elif len(namen) == len(werte):
            paare, letzter = [], None
            for n, w in zip(namen, werte):
                if n.startswith('_'):          # gehört als weiterer Teil zum Wert davor
                    alt = paare[-1][1]
                    paare[-1] = (letzter, (alt if isinstance(alt, list) else [alt]) + [w])
                else:
                    paare.append((n, w))
                    letzter = n
        else:
            fehler.append('%s %s.%s: %d Namen, %d Zahlen' % (quelle, gruppe, schluessel, len(namen), len(werte)))
            continue
        for n, w in paare:
            if n in daten[gruppe]:
                fehler.append('%s.%s doppelt' % (gruppe, n))
            daten[gruppe][n] = OrderedDict(wert=w, einheit=einheit, quelle=quelle)
    if fehler:
        raise Abbruch('Konstanten:\n  ' + '\n  '.join(fehler))
    return daten


def ist_text(s):
    """Sortiert Kennungen, Formate und Dateinamen aus; übrig bleibt, was ein Mensch im Spiel liest."""
    k = re.sub(r'%[-+ 0-9.]*[a-zA-Z%]|\{[^}]*\}', ' ', s)
    if not re.search(r'[A-Za-zÄÖÜäöüß]{2}', k) or re.search(r'\.(ogg|wav|png|json|py|ttf|mp3)\b', s):
        return False
    if re.fullmatch(r'[a-zA-Z0-9_./:+-]*', s.strip()):
        return bool(re.fullmatch(r'[A-ZÄÖÜ]([a-zäöüß]{2,}|[A-ZÄÖÜ]{2,})[.:!]*', s.strip()))
    return bool(re.search(r'[A-ZÄÖÜäöüß ]', s))


def vorlagentext(knoten):
    """Zeichenkette eines Knotens; f-Zeichenketten werden zur Vorlage mit {Ausdruck}."""
    if isinstance(knoten, ast.Constant) and isinstance(knoten.value, str):
        return knoten.value
    if isinstance(knoten, ast.JoinedStr):
        return ''.join(t.value if isinstance(t, ast.Constant) else '{%s}' % ast.unparse(t.value)
                       for t in knoten.values)
    return None


def farbe_aus(aufruf):
    for a in aufruf.args[1:]:
        if isinstance(a, ast.Tuple) and len(a.elts) == 3 and all(
                isinstance(e, ast.Constant) and isinstance(e.value, int) for e in a.elts):
            return [e.value for e in a.elts]
    return None


def lies_texte(baeume, schon):
    """Sammelt die Spieltexte je Modul. Rückgabe: (muss, spaeter, Zahl der weggelassenen Texte)."""
    muss, spaeter, weg = OrderedDict(), OrderedDict(), 0
    for modul in TEXTMODULE:
        for name, knoten in funktionen(baeume[modul]).items():
            ort = '%s:%s' % (modul, name)
            funde = []

            def geh(k, art, farbe):
                if isinstance(k, ast.Call):
                    f = k.func
                    ruf = f.attr if isinstance(f, ast.Attribute) else f.id if isinstance(f, ast.Name) else ''
                    if ruf in KEIN_TEXT_AUFRUF:
                        geh(f, art, farbe)
                        return
                    if ruf in SENKEN:
                        art, farbe = SENKEN[ruf], farbe_aus(k)
                elif isinstance(k, (ast.Raise, ast.Compare)):
                    if isinstance(k, ast.Raise):
                        return
                elif isinstance(k, ast.Assign) and any('season' in ast.unparse(z) for z in k.targets):
                    return                                      # Jahreszeiten entfallen (Triage)
                elif isinstance(k, ast.Assign) and any('bark' in ast.unparse(z) for z in k.targets):
                    art = 'Sprechblase'
                elif isinstance(k, ast.Subscript):
                    geh(k.value, art, farbe)
                    return
                t = vorlagentext(k)
                if t is not None:
                    if ist_text(t):
                        funde.append((t, art, farbe))
                    return
                for i, kind in enumerate(ast.iter_child_nodes(k)):
                    if isinstance(k, ast.FunctionDef) and i <= 1 and isinstance(kind, ast.Expr) \
                            and vorlagentext(kind.value) is not None:
                        continue
                    if isinstance(kind, ast.Expr) and vorlagentext(kind.value) is not None:
                        continue
                    geh(kind, art, farbe)
            geh(knoten, 'Text', None)
            if not funde:
                continue
            if TEXT_WEG.search(ort):
                weg += len(funde)
                continue
            ziel = spaeter if TEXT_SPAETER.search(ort) else muss
            liste = ziel.setdefault(modul, OrderedDict())
            for t, art, farbe in funde:
                if t in schon:
                    continue
                e = liste.setdefault(t, OrderedDict(text=t, art=art, quellen=[]))
                if TEXT_PRUEFEN.search(t):
                    e['pruefen'] = True
                if farbe and 'farbe' not in e:
                    e['farbe'] = farbe
                if ort not in e['quellen']:
                    e['quellen'].append(ort)
    for z in (muss, spaeter):
        for m in z:
            z[m] = list(z[m].values())
    return muss, spaeter, weg


# ------------------------------------------------------------------------------------------- Tabellen
def ist_rate(rate):
    """Schuss je Sekunde bei festem Takt: Die Pause wird je Bild um 1/60 s kleiner, gefeuert wird ab <= 0."""
    dt, rest, bilder = 1.0 / BILDTAKT, 1.0 / rate, 0
    while rest > 0:
        rest -= dt
        bilder += 1
    return bilder, BILDTAKT / bilder


def tabelle_waffen(D, C, F, G, A):
    schuss, nah = OrderedDict(), OrderedDict()
    for key, w in D.WEAPONS.items():
        bilder, rate = ist_rate(w['rate'])
        e = OrderedDict((k, v) for k, v in w.items())
        e['rateIst60Hz'], e['pauseBilder60Hz'] = round(rate, 4), bilder
        e['schadenJeSekunde'] = round(w['dmg'] * w['pellets'] * rate, 2)
        if w['melee']:
            for k in ('ammo', 'range', 'speed', 'pellets', 'spread', 'mag', 'reload'):
                e.pop(k, None)
            nah[key] = e
            continue
        for k in ('arc', 'reach'):
            e.pop(k, None)
        e['schwer'], e['dauerfeuer'], e['huelse'] = key in F.HEAVY, key in F.RAPID, key in F.CASING
        e['klang'] = G.SHOT_SFX.get(key)
        # Gegner schießen dieselbe Waffe langsamer und mit fester Reichweite (game.Game.spawn_bullet)
        tempo = min(w['speed'] * D.CALM['proj_mult'], D.CALM['proj_cap'])
        e['gegnerGeschossTempo'] = round(tempo, 3) if tempo else None     # 0 = Strahl oder Blitz ohne Geschoss
        e['gegnerGeschossLeben'] = round(D.CALM['proj_range'] / tempo, 4) if tempo else None
        e['gegnerKugeln'] = (w['pellets'] + 1) // 2
        schuss[key] = e
    return schuss, nah


def tabelle_klassen(D):
    raus = OrderedDict()
    for key, c in D.CLASSES.items():
        e = OrderedDict(c)
        e['kurzhinweis'] = D.ABILITY_HINT.get(key)
        e['reihenfolge'] = D.CLASS_ORDER.index(key) if key in D.CLASS_ORDER else None
        e['spielbar'] = key in D.CLASS_ORDER
        raus[key] = e
    return raus


def tabelle_gegner(D, A):
    raus, boss = OrderedDict(), OrderedDict()
    for key, n in D.NPCS.items():
        e = OrderedDict(n)
        w = D.WEAPONS.get(n['weapon']) if n['weapon'] else None
        e['kampfart'] = key in A.COMBAT_KINDS
        if w:
            nahkampf = w['melee']
            e['nahkampf'] = nahkampf
            e['ansage'] = (A.WINDUP_MELEE_FAST if key == 'ninja' else A.WINDUP_MELEE) if nahkampf else (
                A.WINDUP_RANGED_HEAVY if key == 'heavy' else A.WINDUP_RANGED)
        if key in ('krampus', 'nikolaus'):
            boss[key] = e
        raus[key] = e
    return raus, boss


def tabelle_skaliert(D, A):
    """Leben, Schaden und Tempo je Art und Ebene, gerechnet vom echten NPC der Vorlage (ohne Implantate)."""
    raus = OrderedDict()
    stand = random.getstate()
    for key in list(A.COMBAT_KINDS) and [k for k in D.NPCS if k in A.COMBAT_KINDS or k in ('krampus', 'nikolaus')]:
        zeile = OrderedDict()
        for spieler in (1, 2):
            for ebene in range(1, 11):
                g = SimpleNamespace(floor=ebene, n_players=spieler, players=[], time=0.0)
                n = A.NPC(g, dict(kind=key, x=1.0, y=1.0))
                zeile.setdefault('leben%dSpieler' % spieler, []).append(round(n.maxhp, 2))
                if spieler == 2:
                    zeile.setdefault('schadenFaktor', []).append(round(n.dmg, 4))
                    zeile['tempo'] = round(n.spd, 2)
        raus[key] = zeile
    random.setstate(stand)
    return raus


def tabelle_ebenen(C, L, SF, M):
    raus = []
    for ebene in range(1, C.TOTAL_FLOORS + 1):
        d = (ebene - 1) // C.FLOORS_PER_DISTRICT
        arch = OrderedDict((k, v) for k, v in L.ARCH[ebene].items() if k != 'name')
        form = OrderedDict((k, v) for k, v in SF.COMPOSITIONS[ebene].items() if k not in ('season', 'title'))
        raus.append(OrderedDict(ebene=ebene, name=L.ARCH[ebene]['name'], viertel=d, boss=C.BOSS_FLOORS.get(ebene),
                                musik='boss' if ebene in C.BOSS_FLOORS else M.DISTRICT_FILES[d],
                                grundriss=arch, stadtform=form))
    return raus


def miss_bevoelkerung(L, C, A, laeufe):
    """Erzeugt echte Ebenen der Vorlage und zählt, was darin steht."""
    raus = []
    for ebene in range(1, C.TOTAL_FLOORS + 1):
        art, zahl, kampf, auftraege, funde = {}, [], [], {}, {}
        for lauf in range(laeufe):
            lv = L.generate(ebene, 1000 + lauf, 2)
            zahl.append(len(lv['npcs']))
            kampf.append(sum(1 for n in lv['npcs'] if n['kind'] in A.COMBAT_KINDS))
            for n in lv['npcs']:
                art[n['kind']] = art.get(n['kind'], 0) + 1
            for m in lv['missions']:
                auftraege[m['type']] = auftraege.get(m['type'], 0) + 1
            for i in lv['items']:
                funde[i['kind']] = funde.get(i['kind'], 0) + 1

        def mittel(z):
            return OrderedDict((k, round(v / laeufe, 2)) for k, v in sorted(z.items(), key=lambda p: -p[1]))
        raus.append(OrderedDict(ebene=ebene, figurenMittel=round(sum(zahl) / laeufe, 2),
                                figurenSpanne=[min(zahl), max(zahl)], kampfgegnerMittel=round(sum(kampf) / laeufe, 2),
                                kampfgegnerSpanne=[min(kampf), max(kampf)], jeArt=mittel(art),
                                auftraege=mittel(auftraege), funde=mittel(funde)))
    return raus


def tabelle_balance(D):
    muss, spaeter, weg, rest = OrderedDict(), OrderedDict(), [], []
    wohin = {p: t for t, ps in BAL_THEMEN.items() for p in ps.split()}
    for k, v in D.BAL.items():
        vorne = k.split('_')[0]
        if BAL_WEG.match(k):
            weg.append(k)
        elif vorne in BAL_SPAETER:
            spaeter.setdefault(vorne, OrderedDict())[k] = v
        elif vorne in wohin:
            muss.setdefault(wohin[vorne], OrderedDict())[k] = v
        else:
            rest.append(k)
    if rest:
        raise Abbruch('BAL-Werte ohne Zuordnung: ' + ', '.join(rest))
    return muss, spaeter, weg


# Nummern der Optionszeilen in ui.PauseMenu: übernommen / später. Alles andere entfällt (Triage Oberfläche).
OPT_MUSS = (52, 53, 0, 1, 2, 3, 4, 5, 6, 18, 19, 20, 21, 22, 23, 24, 45)
OPT_SPAETER = (25, 56, 51, 54, 14, 15, 46, 47, 48, 50, 55, 44, 49)
STUFEN = ('ZOOMS', 'SCREENS', 'SEATS', 'BLENDS', 'SPLITZOOMS', 'CROSSES', 'COMFORT_LEVELS', 'VOL_STEPS', 'AIM_LEVELS',
          'RESOLUTIONS', 'DISPLAY_MODES', 'RUMBLE_LEVELS')
STUFEN_SPAETER = ('DEADZONE_LEVELS', 'HOLD_LEVELS', 'FPS_CAPS', 'FPS_SHOW_LEVELS', 'UI_LEVELS', 'CAPTION_LEVELS',
                  'ASSIST_LEVELS', 'MARKER_LEVELS', 'TEXT_LEVELS', 'HUD_LEVELS')
VORGABE_SPAETER = ('deadzone_level', 'fps_level', 'fps_show_level', 'ui_level', 'caption_level', 'assist_level',
                   'marker_level', 'text_level', 'hold_level', 'hud_level')
VORGABE_WEG = re.compile(r'gfx_|graphics|season|splitdir|cam_|keys')


def tabelle_optionen(S, U):
    vorgabe, spaeter = OrderedDict(), OrderedDict()
    for k, v in S.DEFAULTS.items():
        if not VORGABE_WEG.match(k):
            (spaeter if k in VORGABE_SPAETER else vorgabe)[k] = OrderedDict(vorgabe=v, erlaubt=S._VALID.get(k))
    wirkung = OrderedDict()
    alt = {k: S.get(k) for k in ('shake_level', 'flash_level', 'aim_level', 'blend')}
    for k in alt:
        S.set(k, S.DEFAULTS[k], save=False)
    for schalter, funktion in (('shake_level', S.comfort), ('flash_level', S.comfort), ('aim_level', S.controls),
                               ('blend', S.blend_time)):
        ergebnisse = []
        for stufe in S._VALID[schalter]:
            S.set(schalter, stufe, save=False)
            e = funktion()
            ergebnisse.append(dict(e) if isinstance(e, dict) else {'dauer': e})
        S.set(schalter, S.DEFAULTS[schalter], save=False)
        for feld in ergebnisse[0]:
            werte = [e[feld] for e in ergebnisse]
            if feld != schalter and len(set(werte)) > 1:
                wirkung['%s.%s' % (schalter, feld)] = OrderedDict(zip(map(str, S._VALID[schalter]), werte))
    for k, v in alt.items():
        S.set(k, v, save=False)
    hilfe = U.PauseMenu.OPT_HELP
    kategorie = {n: t for t, ns in U.PauseMenu.OPT_CATEGORIES for n in ns}

    def zeilen(nummern):
        return [OrderedDict(zeile=n, gruppe=kategorie.get(n), hilfe=hilfe.get(n)) for n in nummern]
    a = OrderedDict(vorgaben=vorgabe, stufen=OrderedDict((n, getattr(S, n)) for n in STUFEN), wirkung=wirkung,
                    zeilen=zeilen(OPT_MUSS))
    b = OrderedDict(vorgaben=spaeter, stufen=OrderedDict((n, getattr(S, n)) for n in STUFEN_SPAETER),
                    zeilen=zeilen(OPT_SPAETER))
    return a, b


def hole(modul, *namen):
    return OrderedDict((n, getattr(modul, n)) for n in namen)


# -------------------------------------------------------------------------------------------------- Ablauf
def ausfuehren(vorlage, ziel):
    sys.path.insert(0, vorlage)
    import actors as A
    import combat_fx as F
    import const as C
    import data as D
    import districts as DI
    import events as E
    import events_gangs as EG
    import game as G
    import inputs as I
    import levelgen as L
    import meta as MT
    import music as M
    import settings as S
    import stadtform as SF
    import stadtleben as SL
    import direktor as DR
    import ui as U
    import world as W

    # Prüfwerte zuerst: Stimmen sie nicht, liegt eine andere Fassung der Vorlage vor.
    pruef = OrderedDict((
        ('Schaden Raketenwerfer', (D.WEAPONS['rocket']['dmg'], 88)), ('Schaden Katana', (D.WEAPONS['katana']['dmg'], 27)),
        ('Leben Krampus', (D.NPCS['krampus']['hp'], 2500)), ('Leben Nikolaus', (D.NPCS['nikolaus']['hp'], 3100)),
        ('Waffen', (len(D.WEAPONS), 22)), ('Schusswaffen', (len(D.GUNS), 14)), ('Nahkampfwaffen', (len(D.MELEES), 8)),
        ('Gegner', (len(D.NPCS), 31)), ('Mods', (len(D.MODS), 20)), ('Klassen', (len(D.CLASSES), 7)),
        ('Items', (len(D.ITEMS), 9)), ('Affixe', (len(D.AFFIXES), 7)), ('Spruchgruppen', (len(D.BARKS), 34)),
        ('Tipps', (len(D.TIPS), 60)), ('BAL-Werte', (len(D.BAL), 473)), ('CALM-Werte', (len(D.CALM), 12))))
    falsch = ['%s %s statt %s' % (k, a, b) for k, (a, b) in pruef.items() if a != b]
    if falsch:
        raise Abbruch('Prüfwerte: ' + ', '.join(falsch))

    os.makedirs(ziel, exist_ok=True)
    for alt in os.listdir(ziel):
        if alt.endswith('.json'):
            os.remove(os.path.join(ziel, alt))
    aus = Ausgabe(ziel, D.BROTHERS)
    raus = aus.schreibe
    baeume = lies_module(vorlage, TEXTMODULE + ('world',))

    # --- Waffen, Klassen, Gegner
    schuss, nah = tabelle_waffen(D, C, F, G, A)
    raus('waffen', schuss, 'data.WEAPONS (melee = falsch), combat_fx.HEAVY/RAPID/CASING, game.SHOT_SFX, data.CALM',
         'dmg je Kugel; rate Schuss/s laut Tabelle, rateIst60Hz so wie das Spiel bei 60 Bildern/s wirklich feuert; '
         'spread Grad; range px; noise px; ammo null = unbegrenzt; mag Schuss; reload s; kb px/s Rückstoß; tier 0-3. '
         'gegnerGeschoss*: Tempo, Lebenszeit und '
         'gegnerKugeln: Kugelzahl derselben Waffe bei allen außer den Spielern; prallende Granaten: schuss.prallgranate.')
    raus('nahkampf', nah, 'data.WEAPONS (melee = wahr)',
         'arc Grad voller Bogen; reach px; rate Hiebe/s; Felder der Schusswaffen ohne Wirkung sind weggelassen.')
    raus('schadensmatrix', OrderedDict(
        koerper=D.BODY_ORDER if hasattr(D, 'BODY_ORDER') else sorted(D.BODY, key=D.BODY.get),
        koerperNamen=D.BODY_NAME, matrix=D.DTYPES, namen=D.DTYPE_NAME, farben=D.DTYPE_COLOR),
        'data.BODY, data.BODY_NAME, data.DTYPES, data.DTYPE_NAME, data.DTYPE_COLOR',
        'matrix: Faktor je Schadensart in der Reihenfolge der Körperarten')
    raus('klassen', tabelle_klassen(D), 'data.CLASSES, data.CLASS_ORDER, data.ABILITY_HINT',
         'hp Leben; speed px/s; cd s; spielbar = falsch: Geheimklasse (Triage: später). Zahlen der Fähigkeiten: balance.klassen')
    raus('helden', OrderedDict((k, OrderedDict(name=HELDEN[k], kennung=k)) for k in D.BROTHERS),
         'data.BROTHERS (nur die Kennungen)', 'Namen fest vergeben. Die Farbe hängt an der Spielernummer: '
         'konstanten_aus_code, spieler.farbeSpieler0/1')
    raus('mods', D.MODS, 'data.MODS', 'Wirkung als Zahl: balance.implantate, heilungUndSchild, skalierung')
    raus('items', OrderedDict(taschenitems=D.ITEMS, benutzbar=D.USABLE, fundarten=C.ITEMS,
                              beuteliste=G.LOOT_ITEMS, wirkung=hole(
        G, 'ITEM_WINE_SECONDS', 'ITEM_STIM_SECONDS', 'ITEM_BUFF_MIN_GAIN', 'EMP_RADIUS', 'EMP_PROP_RADIUS',
        'EMP_DISABLE_SECONDS', 'EMP_GENERATOR_DAMAGE', 'TREE_HEAL', 'HOBO_PRICE', 'HOBO_HEAL')),
         'data.ITEMS, data.USABLE, const.ITEMS, game.LOOT_ITEMS, game.ITEM_*/EMP_*/TREE_HEAL/HOBO_*',
         'price: Grundpreis in Credits aus data.ITEMS; Ladenpreise stehen in preise.json')
    gegner, bosse = tabelle_gegner(D, A)
    raus('gegner', gegner, 'data.NPCS, actors.COMBAT_KINDS, actors.WINDUP_*',
         'hp vor Skalierung; speed vor den Faktoren gegnerGrundwerte.tempo*; dmg Faktor auf den Waffenschaden; '
         'credits von-bis; ansage s Vorwarnung. Elite-Schützen: angriffsregeln.WINDUP_RANGED_ELITE')
    raus('gegner_skaliert', tabelle_skaliert(D, A), 'actors.NPC.__init__ (echte Objekte der Vorlage erzeugt)',
         'Liste je Ebene 1-10, ohne Implantate der Spieler, ohne Affix und Auftragsziel. tempo px/s im Kampf.')
    raus('angriffsregeln', hole(A, 'ATK_TOKEN_PER_TARGET', 'ATK_TOKEN_GLOBAL', 'ATK_TOKEN_GLOBAL_LATE',
                                'ATK_TOKEN_SOLO', 'TOKEN_PAUSE', 'WINDUP_RANGED', 'WINDUP_RANGED_ELITE',
                                'WINDUP_RANGED_HEAVY', 'WINDUP_MELEE', 'WINDUP_MELEE_FAST', 'BARK_BUDGET',
                                'BARK_WINDOW', 'RELOAD_IDLE_S'),
         'actors.<Name>', 'Angriffsmarken: Schützen zugleich je Ziel, insgesamt, ab Ebene 7, allein. Zeiten s.')
    raus('bosse', OrderedDict(bosse=bosse, ebenen=OrderedDict((v, k) for k, v in C.BOSS_FLOORS.items()),
                              angriffe=OrderedDict((k, OrderedDict(name=v[0], ansage=v[1]))
                                                   for k, v in A.BOSS_ATTACKS.items()),
                              raserei=hole(A, 'BOSS_RAGE_FRAC', 'BOSS_RAGE_DMG'),
                              beschwoerung=boss_beschwoerung(A)),
         'data.NPCS, const.BOSS_FLOORS, actors.BOSS_ATTACKS, actors.BOSS_RAGE_*, actors.boss_summon_plan/_threshold',
         'Schaden, Maße und Takte der Angriffe: konstanten_aus_code, Gruppen boss*. Weitere Werte: balance.skalierung')
    raus('affixe', D.AFFIXES, 'data.AFFIXES', 'Zahlen: balance.affixe. "schnell" ist nicht enthalten (W-10).'
         if 'schnell' not in D.AFFIXES else 'Zahlen: balance.affixe')
    raus('skalierung', D.CALM, 'data.CALM',
         'Leben je Ebene = hp_base + hp_floor * (Ebene - 1); Schaden ebenso; proj_*: Gegnergeschosse; turret_*: Geschütze')
    muss, spaeter, bal_weg = tabelle_balance(D)
    raus('balance', muss, 'data.BAL (Endwerte nach allen Nachträgen)', 'Schlüssel wie in der Vorlage, nach Thema')
    raus('spaeter_balance', spaeter, 'data.BAL', 'Nur für Mechaniken der Triage "später" oder strittig')
    raus('lauf', hole(D, 'CHIPS_MAX', 'START_CREDITS', 'SETBACKS_MAX', 'CHIP_PRICE'), 'data.<Name>',
         'Klon-Chips, Startgeld, Rückschläge je Lauf')

    # --- Welt
    raus('viertel', [OrderedDict(name=n, umgebungslicht=amb, akzent=akz, musik=M.DISTRICT_FILES[i],
                                 ebenen=[i * C.FLOORS_PER_DISTRICT + 1 + j for j in range(C.FLOORS_PER_DISTRICT)])
                     for i, (n, amb, akz) in enumerate(C.DISTRICTS)],
         'const.DISTRICTS, const.FLOORS_PER_DISTRICT, music.DISTRICT_FILES', 'umgebungslicht RGB 0-1')
    raus('ebenen', tabelle_ebenen(C, L, SF, M), 'levelgen.ARCH, const.BOSS_FLOORS, stadtform.COMPOSITIONS',
         'Maße in Kacheln. grundriss = Raster des Generators, stadtform = Handform (Anteile 0-1).')
    raus('ebenen_gemessen', miss_bevoelkerung(L, C, A, 8), 'levelgen.generate, je Ebene 8 Läufe, 2 Spieler',
         'Mittelwerte je Ebene vor Affixen, Cyberpsychos, Gangs und Polizei. Nur ein Vergleich.')
    raus('kacheln', OrderedDict(leben=W.TILE_HP), 'world.TILE_HP', 'Leben je zerstörbarer Kachelart')
    raus('props', OrderedDict(leben=G.PROP_HP, haeltKugelnAuf=G.BULLET_STOP, standflaeche=G.PROP_FOOTPRINT,
                              licht=G.PROP_LIGHT, neonfarben=G.NEON_COLORS, deckungNiedrig=D.COVER_LOW,
                              deckungHoch=D.COVER_HIGH, ruheraeume=G.CALM_ROOMS),
         'game.PROP_HP/BULLET_STOP/PROP_FOOTPRINT/PROP_LIGHT/NEON_COLORS/CALM_ROOMS, data.COVER_*',
         'licht: Versatz x, y, Radius px, Farbe, Stärke. leben 1e9 und mehr = unzerstörbar')
    raus('viertel_details', OrderedDict((n.lower(), getattr(DI, n)) for n in (
        'LAMP', 'BULBS', 'WINDOW', 'STEAM_KINDS', 'COVER_KINDS', 'DOOR_COL') if hasattr(DI, n)), 'districts.<Name>')
    zustaende, zustaende_spaeter = OrderedDict(), OrderedDict()
    for k, v in G.Weather.STATES.items():
        (zustaende_spaeter if k in ('nebel', 'fruehling', 'sommer', 'herbst') else zustaende)[k] = v
    raus('wetter', OrderedDict(zustaende=zustaende, folge=OrderedDict((k, G.Weather.NEXT[k]) for k in zustaende),
                               boe=OrderedDict((k, getattr(G.Weather, k)) for k in vars(G.Weather)
                                               if k.startswith('GUST'))),
         'game.Weather.STATES/NEXT/GUST_*', 'dur s von-bis; Anteile 0-1. Folge kann mehrfach nennen = wahrscheinlicher.')
    raus('spaeter_wetter', zustaende_spaeter, 'game.Weather.STATES', 'nebel ist später, die Jahreszeiten entfallen eigentlich')
    raus('dichte', G.DENSITY, 'game.DENSITY', 'Obergrenzen für Teilchen und Wirkungen')
    raus('farben_oberflaeche', hole(U, 'CYAN', 'MAGENTA', 'AMBER', 'WHITE', 'DIM', 'RED', 'GREEN', 'PANEL'),
         'ui.<Name>')
    raus('musik', OrderedDict(viertel=M.DISTRICT_FILES, lautstaerke=M.VOLUME,
                              weitere=sorted({k.args[0].value for m in ('main', 'game') for k in ast.walk(baeume[m])
                                              if isinstance(k, ast.Call) and ast.unparse(k.func) == 'music.play'
                                              and isinstance(k.args[0], ast.Constant)})),
         'music.DISTRICT_FILES, music.VOLUME, Aufrufe music.play in main und game')

    # --- Aufträge, Beute, Preise
    raus('auftraege', OrderedDict(
        texte=OrderedDict((k, OrderedDict(titel=v[0], beschreibung=v[1])) for k, v in L.MTEXT.items()),
        wege=OrderedDict((k, v if k != 'boss' else v[:1]) for k, v in L.MISSION_WAYS.items()),
        zielnamen=L.TARGETS, strassen=L.STREETS, grundlohn=G.MISSION_BASE_REWARD,
        ausgang=hole(G, 'EXIT_RADIUS', 'EXIT_HOLD_SECONDS'), alarm=hole(
            G, 'ALARM_SECONDS', 'ALARM_ALERT_RADIUS', 'SAFE_CRACK_NOISE_RADIUS')),
        'levelgen.MTEXT/MISSION_WAYS/TARGETS/STREETS, game.MISSION_BASE_REWARD, game.EXIT_*, game.ALARM_*',
        '{n} = Name des Ziels. Lohn = grundlohn, dazu Lautlos-Bonus (konstanten_aus_code beute.lautlosBonus). '
        'Boss-Wege Handel und Vertreiben sind weggelassen.')
    raus('spaeter_auftragslohn', G.MISSION_APPROACH_BONUS, 'game.MISSION_APPROACH_BONUS',
         'Zuschlag Credits je Lösungsweg zum Grundlohn')
    raus('preise', OrderedDict(
        dienste=OrderedDict((k, OrderedDict(grund=v[0], jeEbene=v[1])) for k, v in E.PRICE.items() if k != 'bless'),
        laden=L.PRICES, klonchip=D.CHIP_PRICE, automat=hole(G, 'VENDING_PRICE', 'VENDING_EMPTY_CHANCE', 'VENDING_POOL')),
        'events.PRICE, levelgen.PRICES, data.CHIP_PRICE, game.VENDING_*',
        'Dienst kostet (grund + jeEbene * Ebene) * Ladenfaktor * Wetterfaktor, abgerundet auf 5 (events.Events.cost)')
    raus('beute', OrderedDict(
        geldautomat=G.ATM_CREDITS, safe=G.SAFE_CREDITS, terminal=G.TERMINAL_CREDITS,
        maschineZerstoert=G.MACHINE_DESTRUCTION_CREDITS, fundarten=G.LOOT_ITEMS,
        waffenJeStufe=OrderedDict((str(t), [k for k, w in D.WEAPONS.items() if w['tier'] == t]) for t in range(4))),
        'game.ATM_CREDITS/SAFE_CREDITS/TERMINAL_CREDITS/MACHINE_DESTRUCTION_CREDITS/LOOT_ITEMS, data.WEAPONS.tier',
        'Credits von-bis. Wahrscheinlichkeiten beim Töten: konstanten_aus_code, Gruppe beute')

    # --- Fahndung, Gangs, Vorfälle
    raus('fahndung', hole(E, 'STAR_HEAT', 'STAR_NAMES', 'MAX_EVENT_COPS', 'PATROL_WARN', 'PATROL_RUN', 'PATROL_FIRST',
                          'PATROL_EVERY', 'COLUMN_GAP', 'LEAVE_TIMEOUT', 'LANE_REACH', 'VEH_SPEED', 'VEH_SPEED_OUT',
                          'VEH_ACCEL'),
         'events.<Name>', 'STAR_HEAT: Hitzepunkte je Stern. Sterne 4-6 sind laut Triage später.')
    raus('vorfaelle', hole(E, 'INCIDENT_FIRST', 'INCIDENT_EVERY', 'QUIET_AFTER_FIGHT', 'MAX_ZOMBIES', 'MAX_INFECTIONS',
                           'TANK_HATCH', 'TANK_CHAIN', 'STRIKE_EVERY', 'STRIKE_WARN', 'SERVICE', 'PLATES_SHIELD',
                           'PLATES_CAP', 'WINE_HEAL', 'WINE_SECONDS', 'WINE_DMG_MULT', 'SINGER_PRICE', 'SINGER_HEAL'),
         'events.<Name>', 'Zeiten s (von, bis). SERVICE: Figuren, die Dienste anbieten. SINGER_*: Straßensänger')
    raus('gangs', OrderedDict(werte=hole(EG, 'TERRITORY', 'WARN_TIME', 'WAR_CHANCE', 'WAR_FIGHT_MAX', 'WAR_DMG', 'WAR_HP',
                                         'WAR_POLICE_STAY'),
                              gangs=EG.GANGS, strassen=EG.STREETS, sprueche=EG.LINES), 'events_gangs.<Name>',
         'gangs: je Viertel (0-3) Name und Farbe. TERRITORY px, Zeiten s, übrige Faktoren')
    raus('spaeter_vorfaelle', OrderedDict((k, getattr(E, k)) for k in vars(E) if k.isupper() and re.match(
        r'SLOT_|BLESS_|HACK_|TRACE_|AMBIENT_', k)), 'events.<Name>', 'Glücksautomat, Segen, Terminal-Hack, Hintergrundstreife')
    raus('spaeter_quickhack', OrderedDict(modi=D.QUICKHACKS, terminal=G.TERMINAL_QUICKHACK_CREDITS,
                                          generatorAus=G.GENERATOR_DIVERT_SECONDS, generator=G.GENERATOR_QUICKHACK_DAMAGE,
                                          verkleidungen=D.DISGUISE_NAME, verstecke=G.HIDEOUT_NAME),
         'data.QUICKHACKS, data.DISGUISE_NAME, game.*')
    raus('spaeter_bewohner', OrderedDict(bewohner=SL.RESIDENTS, psychos=SL.PSYCHO_PEOPLE), 'stadtleben.RESIDENTS/PSYCHO_PEOPLE',
         'Benannte Figuren je Viertel: Name, Satz, Farbe')
    raus('spaeter_rastentscheidungen', [OrderedDict(
        [(k, v) for k, v in c.items()] + [('folge' + 'AB'[i], OrderedDict(
            (k, v) for k, v in e.items() if k in ('heal', 'credits', 'credits_cost'))) for i, e in
            enumerate(DR.CHOICE_EFFECTS[c['id']])]) for c in DR.CHOICES], 'direktor.CHOICES, direktor.CHOICE_EFFECTS',
        'Nur Heilung (Anteil) und Credits; Folgen für das weggelassene Stadtsystem sind nicht enthalten')

    # --- Bedienung
    opt, opt_spaeter = tabelle_optionen(S, U)
    raus('optionen', opt, 'settings.DEFAULTS/_VALID/<Stufentabellen>, ui.PauseMenu.OPT_HELP/OPT_CATEGORIES',
         'wirkung: Zahl je Stufe, durch Aufruf von settings.comfort/controls/blend_time ermittelt')
    raus('spaeter_optionen', opt_spaeter, 'wie optionen')
    raus('tasten', OrderedDict(aktionen=[OrderedDict(kennung=a, name=n, taste=t, spaeter=a in (
        'distract', 'hack_next', 'disguise')) for a, n, t in I.KEY_ACTIONS], gesperrt=I._KEY_RESERVED,
        tastennamen=I._KEY_LABELS, hilfe=OrderedDict((k, v) for k, v in I.CONTROLS_HELP.items() if k != 'kb2'),
        totzone=I.DEAD), 'inputs.KEY_ACTIONS/_KEY_RESERVED/_KEY_LABELS/CONTROLS_HELP/DEAD',
        'Die Hilfe nennt auch weggelassene Dinge (Verkleidung, Neigung); beim Übernehmen streichen')
    raus('meldungen', OrderedDict(dauer=G.TOAST_DUR, figurenzeichen=G.ACTOR_MARKER_LABELS, kartenzeichen=G._MAP_ICONS),
         'game.TOAST_DUR/ACTOR_MARKER_LABELS/_MAP_ICONS', 'dauer s je Art')
    raus('heiligabendmodus', hole(MT, 'HEAT_MAX', 'HEAT_HP', 'PX_PER_M'), 'meta.<Name>',
         'Stufen nach Siegen; HEAT_HP: Leben je Stufe. Freischaltungen sind laut Triage später.')

    # --- Zahlen aus dem Programmtext
    konst = lies_konstanten(baeume)
    raus('konstanten_aus_code', OrderedDict((g, w) for g, w in konst.items() if not g.startswith('spaeter_')),
         'Muster KONSTANTEN in export_daten.py', 'wert, einheit, quelle je Eintrag. Mehrteilige Werte als Liste.')
    raus('spaeter_konstanten_aus_code', OrderedDict((g[8:], w) for g, w in konst.items() if g.startswith('spaeter_')),
         'Muster KONSTANTEN in export_daten.py')

    # --- Texte
    raus('texte_sprueche', D.BARKS, 'data.BARKS', 'Sprechblasen je Gruppe')
    raus('texte_dialoge', OrderedDict(intro=D.INTRO, outro=D.OUTRO, lagerfeuer=[[OrderedDict(
        wer=HELDEN[w], kennung=w, text=ohne_angabe(t)) for w, t in szene] for szene in D.CAMPFIRE]),
        'data.INTRO, data.OUTRO, data.CAMPFIRE')
    raus('texte_tipps', D.TIPS, 'data.TIPS',
         'Ungeprüft: einzelne Tipps nennen weggelassene Mechaniken oder überholte Zahlen (W-19)')
    schon = set()
    for t in (D.BARKS, D.INTRO, D.OUTRO, D.CAMPFIRE, D.TIPS):
        schon.update(x for x in flach(t) if isinstance(x, str))
    t_muss, t_spaeter, t_weg = lies_texte(baeume, schon)
    for modul, liste in t_muss.items():
        raus('texte_code_' + modul, liste, 'Zeichenketten in %s.py' % modul,
             '%s/%d = eingesetzter Wert, {...} = Ausdruck der Vorlage. farbe RGB, wenn fest angegeben. '
             'pruefen: nennt wohl eine spätere oder weggelassene Mechanik. Bruchstücke möglich.')
    raus('spaeter_texte_code', t_spaeter, 'Zeichenketten der Funktionen für spätere Mechaniken')

    pruefe_dateien(aus)
    print('Prüfwerte: ' + ', '.join('%s %s' % (k, a) for k, (a, b) in pruef.items()))
    print('BAL: %d übernommen, %d später, %d weggelassen' % (
        sum(map(len, muss.values())), sum(map(len, spaeter.values())), len(bal_weg)))
    print('Konstanten aus dem Code: %d' % sum(map(len, konst.values())))
    print('Texte aus dem Code: %d übernommen, %d später, %d weggelassen' % (
        sum(map(len, t_muss.values())), sum(map(len, t_spaeter.values())), t_weg))
    print('Namensersetzungen: %d' % aus.ersetzt)
    for n, a in aus.dateien.items():
        print('  %-34s %5d' % (n, a))
    print('EXPORT OK: %d Dateien, Namensprüfung grün' % len(aus.dateien))


def flach(v):
    if isinstance(v, dict):
        v = v.values()
    if isinstance(v, (str, int, float)) or v is None:
        yield v
        return
    for x in v:
        yield from flach(x)


def boss_beschwoerung(A):
    raus = OrderedDict()
    for art in ('krampus', 'nikolaus'):
        mal, helfer = A.boss_summon_plan(art)
        raus[art] = OrderedDict(beschwoerungen=mal, helfer=helfer, helferZuZweit=helfer + 1,
                                beiLebensanteil=[round(A.boss_summon_threshold(art, i), 4) for i in range(mal)])
    return raus


def main():
    for strom in (sys.stdout, sys.stderr):
        strom.reconfigure(encoding='utf-8')
    if len(sys.argv) != 3 or not os.path.isfile(os.path.join(sys.argv[1], 'data.py')):
        print('Aufruf: python -I -B export_daten.py <VORLAGE> <ZIELORDNER>')
        return 2
    try:
        ausfuehren(os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]))
    except Abbruch as e:
        print('ABBRUCH: %s' % e)
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main())
