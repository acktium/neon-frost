"""Waerme-System: Kaelte/Wetter zehrt, Tee/Markt/Bruder/Innen waermt, Angst schliesst Tee."""
import os
os.environ.setdefault('SDL_VIDEODRIVER', 'dummy')
os.environ.setdefault('SDL_AUDIODRIVER', 'dummy')
import pygame
pygame.init(); pygame.display.set_mode((64, 64))
import stadtleben as S

class P:
    def __init__(self, x=0, y=0, waerme=80.0, name='Bruder A'):
        self.x, self.y, self.waerme, self.name = x, y, waerme, name
        self.downed = False; self.buff_wine = 0
class W:
    state = 'blizzard'
    STATES = {'blizzard': {'wind': .8, 'rain': 0, 'storm': .6, 'name': 'Blizzard', 'hint': 'kalt'}}
class Ev:
    fortresses = []
class G:
    def __init__(self, players, season='winter', indoor=False):
        self.players = players; self.season = season; self.indoor = indoor
        self.weather = W(); self.events = Ev(); self.district = 0; self.floor = 1
        self.toasts = []
    def toast(self, t, c=(255, 255, 255)): self.toasts.append(t)

def make(g):
    st = S.Stadtleben.__new__(S.Stadtleben)
    st.g = g; st.mem = S._fresh(); st.quiet_spots = []; st.markets = []
    st.waerme_told = set(); st.waerme_quelle = ''; st.season_event = S.SEASON_EVENT['winter']
    return st

# Stufen/Multiplikatoren
assert S.waerme_stufe(80) == 'warm' and S.waerme_stufe(10) == 'erfroren'
assert S.waerme_mult(80)[1] > 1 and S.waerme_mult(10)[0] < 0.9
# Winter-Blizzard zehrt, Sommer nicht
p = P(); g = G([p]); st = make(g)
for _ in range(60): st._waerme_update(g, 1.0)
assert p.waerme < 55, p.waerme
p2 = P(); g2 = G([p2], season='summer'); g2.weather.state = 'x'; g2.weather.STATES = {}
st2 = make(g2)
for _ in range(60): st2._waerme_update(g2, 1.0)
assert p2.waerme == 80.0, p2.waerme
# Tee-Ort waermt stark + Rueckmeldung beim Warmwerden
p3 = P(waerme=30.0); g3 = G([p3]); st3 = make(g3); st3.quiet_spots = [(0, 0)]
for _ in range(15): st3._waerme_update(g3, 1.0)
assert p3.waerme > 70 and any('wieder warm' in t for t in g3.toasts), (p3.waerme, g3.toasts)
# Angst-Geruecht schliesst Markt-Tee, gutes Geruecht oeffnet + verstaerkt
p4 = P(waerme=50.0); g4 = G([p4]); st4 = make(g4); st4.markets = [(0, 0, (1, 2, 3), 'Tee-Stand')]
st4.mem['viertel']['0']['geruecht'] = -4.0
st4._waerme_update(g4, 10.0); assert p4.waerme < 50, p4.waerme
p5 = P(waerme=50.0); g5 = G([p5]); st5 = make(g5); st5.markets = [(0, 0, (1, 2, 3), 'Tee-Stand')]
st5.mem['viertel']['0']['geruecht'] = 4.0
st5._waerme_update(g5, 10.0); assert p5.waerme > 80, p5.waerme
# Brudernaehe + Innen waermen, Downed kuehlt aus
a, b = P(waerme=50.0), P(x=50, waerme=50.0, name='Bruder B')
g6 = G([a, b]); st6 = make(g6); st6._waerme_update(g6, 10.0)
assert a.waerme > 50 - 0.28 * 2.44 * 10 + 8, a.waerme  # Bruder-Bonus sichtbar gegen Blizzard
p7 = P(waerme=50.0); g7 = G([p7], indoor=True); st7 = make(g7); st7._waerme_update(g7, 10.0)
assert p7.waerme > 60, p7.waerme
p8 = P(waerme=50.0); p8.downed = True; g8 = G([p8], season='summer'); g8.weather.STATES = {}
st8 = make(g8); st8._waerme_update(g8, 10.0); assert p8.waerme < 50, p8.waerme
# Kalt-Toast einmalig + News-Kaeltewarnung
p9 = P(waerme=19.0); g9 = G([p9]); st9 = make(g9)
for _ in range(30): st9._waerme_update(g9, 1.0)
assert sum('kalt' in t or 'erfroren' in t for t in g9.toasts) <= 2, g9.toasts
p9.waerme = 5.0
assert any('Kältewarnung' in l for l in st9.news_lines())
print('WAERME OK winter=%.1f tee=%.1f markt_gut=%.1f innen=%.1f' % (p.waerme, p3.waerme, p5.waerme, p7.waerme))
