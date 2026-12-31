"""Baut die Karten der vier unteren Turm-Etagen von Ebene 10. Aufruf im Ordner unity:

    PY -I export/turm/turm_karten.py Content [Zielordner]

Ohne Zielordner landen sie in Content/levels und ersetzen dort die vier Turm-Karten samt Handarbeit daran.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))

from oben import kern, panorama  # noqa: E402
from unten import lobby, sicherheit  # noqa: E402


def main():
    inhalte = Path(sys.argv[1])
    ziel = Path(sys.argv[2]) if len(sys.argv) > 2 else inhalte / "levels"
    for bauen in (lobby, sicherheit, panorama, kern):
        karte = bauen(inhalte)
        karte.schreiben(ziel)
        print(f"{karte.kennung}: {karte.breite} x {karte.hoehe}, {len(karte.dinge_)} Möbel, {len(karte.figuren)} Figuren")


if __name__ == "__main__":
    main()
