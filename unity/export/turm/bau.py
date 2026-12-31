"""Zeichenbrett für die Karten der Turm-Etagen (Ebene 10): Räume, Türen, Möbel und Figuren in Kacheln setzen, JSON schreiben.

Liest nur eigene Dateien (Content/props) und führt keinen fremden Code aus. Was jedes Feld bedeutet: docs/levelformat.md.
Lichter, Stationen, Kameras und Geschütze entstehen aus den Möbeln, damit sie nie auseinanderlaufen.
"""
import json
from pathlib import Path

KACHEL = 48
LEGENDE = {
    "_": "void", "=": "street", ".": "sidewalk", "*": "snow", "h": "floor_home", "b": "floor_bar", "s": "floor_shop",
    "o": "floor_office", "l": "floor_lab", "v": "floor_vault", "f": "floor_factory", "#": "wall", "X": "wall_steel",
    "W": "window", "D": "door", "L": "door_locked",
}
WAND = "#XWDL"
LAMPENFARBE = "#ffd696"
START_RUHE_PX = 576

# Bildvarianten der Neonreklame.
NEON_BAR, NEON_OFFEN, NEON_GLUEHWEIN, NEON_ZEICHEN = 0, 2, 5, 6


def mitte(x, y):
    """Mitte einer Kachel in Pixeln."""
    return x * KACHEL + KACHEL // 2, y * KACHEL + KACHEL // 2


class Karte:
    """Eine Etage im Bau. Alle Orte sind Kacheln, gezählt ab 0; Rechtecke sind (x, y, Breite, Höhe)."""

    def __init__(self, kennung, etage, name, breite, hoehe, inhalte):
        self.kennung, self.etage, self.name = kennung, etage, name
        self.breite, self.hoehe = breite, hoehe
        self.props_def = {p.stem: json.loads(p.read_text("utf-8")) for p in (inhalte / "props").glob("*.json")}
        self.feld = [["_"] * breite for _ in range(hoehe)]
        self.raeume, self.haeuser, self.tueren, self.zonen = [], {}, [], []
        self.dinge_, self.figuren, self.funde, self.auftraege = [], [], [], []
        self.start = self.aufzug_ = self.orte = None
        self.balkon_ = None

    # --- Grundriss -------------------------------------------------------------------------------------------------
    def boden(self, zeichen, *rechtecke):
        for x, y, w, h in rechtecke:
            for j in range(y, y + h):
                for i in range(x, x + w):
                    self.feld[j][i] = zeichen

    def huelle(self, muster="XWW"):
        """Zieht die Außenwand um alles, was bisher Boden ist; das Muster wiederholt sich entlang der Wand."""
        rand = [(x, y) for y in range(self.hoehe) for x in range(self.breite)
                if self.feld[y][x] == "_" and self._grenzt_an_boden(x, y)]
        for x, y in rand:
            seiten = [self._ist_boden(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
            self.feld[y][x] = muster[(x + y) % len(muster)] if any(seiten) else "X"

    def _ist_boden(self, x, y):
        return 0 <= x < self.breite and 0 <= y < self.hoehe and self.feld[y][x] not in "_" + WAND

    def _grenzt_an_boden(self, x, y):
        return any(self._ist_boden(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1))

    def wand(self, zeichen, *rechtecke):
        self.boden(zeichen, *rechtecke)

    def raum(self, art, rechteck, boden, besitzer="corp", gesperrt=None, nutzung=None, haus=None, wand="#"):
        """Legt einen Raum an und zieht Wände, wo noch keine stehen. Räume mit demselben haus bilden ein Gebäude mit
        einem Dach. Räume mit Glaswänden (wand="W") bekommen keines: In Glasbar und Serverkern sieht man hinein."""
        x, y, w, h = rechteck
        nummer = len(self.raeume)
        gesperrt = besitzer == "corp" if gesperrt is None else gesperrt
        for j in range(y - 1, y + h + 1):
            for i in range(x - 1, x + w + 1):
                innen = x <= i < x + w and y <= j < y + h
                if innen:
                    self.feld[j][i] = boden
                elif self.feld[j][i] not in WAND or (art == "secret" and self.feld[j][i] == "W"):
                    self.feld[j][i] = wand
        raum = {"id": nummer, "kind": art, "tileRect": [x, y, w, h], "owner": besitzer, "restricted": gesperrt}
        if nutzung:
            raum["use"] = nutzung
        self.raeume.append(raum)
        if wand != "W":
            self.haeuser.setdefault(haus or nummer, []).append(nummer)
        if nutzung in ("shop", "bar", "club", "clinic", "weaponShop"):
            self._zone("safe", rechteck, nummer)
        if art == "secret":
            self._zone("secret", rechteck, nummer)
        return nummer

    def _zone(self, art, rechteck, raum=None):
        x, y, w, h = (KACHEL * n for n in rechteck)
        zone = {"kind": art, "xPx": x, "yPx": y, "widthPx": w, "heightPx": h}
        if raum is not None:
            zone["room"] = raum
        self.zonen.append(zone)

    def balkon(self, rechteck):
        """Benennt die Aussicht: Diese Fläche liegt im Freien, alles südlich davon unter dem Dach."""
        self.balkon_ = rechteck
        self._zone("balcony", rechteck)

    def tuer(self, x, y, verriegelt=False, fuehrt=None, vorne=True):
        waagerecht = self.feld[y][x - 1] in WAND and self.feld[y][x + 1] in WAND
        senkrecht = self.feld[y - 1][x] in WAND and self.feld[y + 1][x] in WAND
        assert waagerecht or senkrecht, f"{self.kennung}: Tür {x},{y} sitzt in keiner Wand"
        seiten = [(x, y - 1), (x, y + 1)] if waagerecht else [(x - 1, y), (x + 1, y)]
        for seite in seiten:
            self._frei("Tür zu einer Wand", *seite)
        self.feld[y][x] = "L" if verriegelt else "D"
        raeume = [self.raum_bei(*s) for s in seiten]
        tuer = {"id": f"d{len(self.tueren) + 1}", "tileX": x, "tileY": y, "wall": "horizontal" if waagerecht else "vertical",
                "locked": verriegelt, "rooms": [r for r in raeume if r is not None]}
        if None in raeume and raeume != [None, None]:
            tuer["outsideTile"] = list(seiten[raeume.index(None)])
            tuer["front"] = vorne
        if fuehrt:
            tuer["leadsTo"] = fuehrt
        self.tueren.append(tuer)

    def raum_bei(self, x, y):
        for raum in self.raeume:
            rx, ry, w, h = raum["tileRect"]
            if rx <= x < rx + w and ry <= y < ry + h:
                return raum["id"]
        return None

    # --- Inhalt ----------------------------------------------------------------------------------------------------
    def _frei(self, was, x, y):
        assert self._ist_boden(x, y), f"{self.kennung}: {was} bei {x},{y} steht auf '{self.feld[y][x]}'"

    def dinge(self, art, *orte, variante=None, marke=None):
        """Stellt Möbel auf und gibt ihre Kennungen zurück; die Bildvariante wechselt von selbst."""
        kennungen = []
        breit = self.props_def[art]["footprintTilesX"]
        for x, y in orte:
            for i in range(breit):
                self._frei(art, x + i, y)
                belegt = [d for d in self.dinge_ if d["_kachel"] == (x + i, y)]
                assert not belegt, f"{self.kennung}: {art} und {belegt} bei {x + i},{y}"
            px, py = mitte(x, y)
            ding = {"id": f"p{len(self.dinge_) + 1}", "kind": art, "xPx": px + (breit - 1) * KACHEL // 2, "yPx": py,
                    "rotationDeg": 0, "variant": self._variante(art, x, y) if variante is None else variante}
            raum = self.raum_bei(x, y)
            if raum is not None:
                ding["room"] = raum
            if marke:
                ding["tag"] = marke
            ding["_kachel"] = (x, y)
            self.dinge_.append(ding)
            kennungen.append(ding["id"])
        return kennungen

    def _variante(self, art, x, y):
        return (x * 7 + y * 13) // 3 % len(self.props_def[art]["sprites"])

    def aufzug(self, x, y):
        """Der Aufzug belegt zwei mal zwei Kacheln; x, y ist die Kachel links oben."""
        for i, j in ((0, 0), (1, 0), (0, 1), (1, 1)):
            self._frei("Aufzug", x + i, y + j)
        px, py = (x + 1) * KACHEL, (y + 1) * KACHEL
        kennung = f"p{len(self.dinge_) + 1}"
        self.dinge_.append({"id": kennung, "kind": "elevator", "xPx": px, "yPx": py, "rotationDeg": 0, "variant": 0,
                            "_kachel": (x, y)})
        self.aufzug_ = {"xPx": px, "yPx": py, "tileRect": [x, y, 2, 2], "prop": kennung}

    def ankunft(self, x, y):
        """Beide Brüder stehen nebeneinander auf dieser Kachel und der rechts daneben."""
        px, py = mitte(x, y)
        self.start = [{"player": "big", "xPx": px + 8, "yPx": py}, {"player": "small", "xPx": px + 40, "yPx": py}]
        self.zonen.insert(0, {"kind": "start", "xPx": px + 24, "yPx": py, "radiusPx": START_RUHE_PX})

    def figur(self, art, ort, seite="corp", verhalten="guard", weg=None, **mehr):
        """Stellt eine Figur auf. weg: Wachroute in Kacheln; mehr: role, tag, affixes, drops, armorPlates."""
        self._frei(art, *ort)
        x, y = mitte(*ort)
        figur = {"id": f"n{len(self.figuren) + 1}", "kind": art, "xPx": x, "yPx": y, "faction": seite,
                 "behavior": "patrol" if weg else verhalten}
        raum = self.raum_bei(*ort)
        if raum is not None:
            figur["room"] = raum
        figur.update(mehr)
        if weg:
            figur["patrolPx"] = [list(mitte(*p)) for p in weg]
        self.figuren.append(figur)
        return figur["id"]

    def fund(self, was, ort, preis=0):
        self._frei(was, *ort)
        x, y = mitte(*ort)
        self.funde.append({"item": was, "xPx": x, "yPx": y, **({"priceCredits": preis} if preis else {})})

    def auftrag(self, art, raum, dinge=(), figuren=(), ziel=None):
        self.auftraege.append({"type": art, "tag": "m0", "room": raum, **({"target": ziel} if ziel else {}),
                               "props": list(dinge), "spawns": list(figuren)})

    def besondere_orte(self, wahrzeichen, ruhe, entdeckung):
        self.orte = {"mainPx": list(mitte(*wahrzeichen)), "quietPx": list(mitte(*ruhe)), "discoveryPx": list(mitte(*entdeckung))}

    # --- Ableiten und Schreiben ------------------------------------------------------------------------------------
    def _stationen(self):
        stationen = []
        for figur in self.figuren:
            if figur["kind"] == "merchant":
                stationen.append({"kind": "shop", "spawn": figur["id"], "xPx": figur["xPx"], "yPx": figur["yPx"], "room": figur["room"]})
        for ding in self.dinge_:
            if ding["kind"] in ("vending", "atm", "terminal"):
                raum = {"room": ding["room"]} if "room" in ding else {}
                stationen.append({"kind": ding["kind"], "prop": ding["id"], "xPx": ding["xPx"], "yPx": ding["yPx"], **raum})
        return stationen

    def _lichter(self):
        lichter = []
        for ding in self.dinge_:
            licht = self.props_def[ding["kind"]].get("light")
            if licht:
                farben = licht["colors"]
                ist_laterne = ding["kind"] == "streetlamp"
                lichter.append({
                    "prop": ding["id"], "xPx": ding["xPx"] + licht["xPx"], "yPx": round(ding["yPx"] + licht["yPx"], 1),
                    "radiusPx": licht["radiusPx"], "color": LAMPENFARBE if ist_laterne else farben[ding["variant"] % len(farben)],
                    "intensity": 1 if ist_laterne else licht["intensity"]})
        return lichter

    def _haeuser(self):
        haeuser = []
        for nummern in self.haeuser.values():
            erster = self.raeume[nummern[0]]
            # Ein alleinstehender Geheimraum sieht von außen aus wie ein Lagerraum; sonst verriete ihn das fehlende Dach.
            art = "vault" if erster["kind"] == "secret" else erster["kind"]
            aussen = [[x - 1, y - 1, w + 2, h + 2] for x, y, w, h in (self.raeume[n]["tileRect"] for n in nummern)]
            haeuser.append({"kind": art, "owner": erster["owner"], "restricted": erster["restricted"],
                            "rooms": nummern, "outerTileRects": aussen})
        return haeuser

    def daten(self):
        zeilen = ["".join(z) for z in self.feld]
        benutzt = set("".join(zeilen))
        dach = self.balkon_[1] + self.balkon_[3]
        sicherheit = [{"kind": d["kind"], "prop": d["id"], "xPx": d["xPx"], "yPx": d["yPx"], "facingDeg": 90}
                      for d in self.dinge_ if d["kind"] in ("camera", "turret")]
        return {
            "formatVersion": 1, "floor": 10, "stage": self.etage, "name": self.name, "district": 5, "theme": "north_tower",
            "widthTiles": self.breite, "heightTiles": self.hoehe, "tileSizePx": KACHEL, "surroundings": "sky",
            "weather": {"outdoor": True, "roofedTileRects": [[0, dach, self.breite, self.hoehe - dach]]},
            "startPoints": self.start, "elevator": self.aufzug_, "landmarks": self.orte,
            "legend": {z: art for z, art in LEGENDE.items() if z in benutzt}, "tiles": zeilen,
            "objectives": self.auftraege, "rooms": self.raeume, "buildings": self._haeuser(), "cutCorners": [],
            "zones": self.zonen, "doors": self.tueren, "stations": self._stationen(), "security": sicherheit,
            "spawns": self.figuren, "pickups": self.funde,
            "props": [{k: v for k, v in d.items() if k != "_kachel"} for d in self.dinge_], "lights": self._lichter(),
        }

    def schreiben(self, ordner):
        """Ein Eintrag je Zeile, damit man im Vergleich zweier Stände sieht, was sich geändert hat."""
        teile = []
        for name, wert in self.daten().items():
            if isinstance(wert, list) and wert:
                innen = ",\n".join("    " + json.dumps(e, ensure_ascii=False) for e in wert)
                teile.append(f'  "{name}": [\n{innen}\n  ]')
            else:
                teile.append(f'  "{name}": {json.dumps(wert, ensure_ascii=False)}')
        Path(ordner, self.kennung + ".json").write_text("{\n" + ",\n".join(teile) + "\n}\n", "utf-8", newline="\n")
