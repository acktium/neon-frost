"""Windows-ZIP bauen: aktueller Spielcode + mitgelieferte Runtime.

Die Quell-ZIP allein ist nicht startbar (kein Python). Dieses Werkzeug
nimmt die Runtime (runtime/python mit pygame/moderngl/numpy) aus einer
aelteren, geprueften Windows-ZIP und verbindet sie mit dem AKTUELLEN
Code aus diesem Ordner. Ergebnis: entpacken, 'NEON FROST starten.bat',
kein Python installieren.

Aufruf:
  PY tools_build_windows_zip.py --runtime-zip <alte-windows.zip>
      [--out NEON_FROST_Windows_neueste.zip]
"""
import argparse
import os
import sys
import zipfile

ROOT = os.path.dirname(os.path.abspath(__file__))
PREFIX = "NEON_FROST/"
# Nur Spiel-Dateien, keine Werkzeuge/Vorschauen/Gedaechtnis.
GAME_FILES = [
    f for f in sorted(os.listdir(ROOT))
    if (f.endswith(".py") and not f.startswith("tools_"))
    or f.endswith(".bat") or f == "LIESMICH.txt"
]
GAME_DIRS = ["fonts", "music"]
MUST = [
    PREFIX + "main.py",
    PREFIX + "stadtleben.py",
    PREFIX + "NEON FROST starten.bat",
    PREFIX + "runtime/python/python.exe",
    PREFIX + "runtime/python/Lib/site-packages/pygame/__init__.py",
    PREFIX + "runtime/python/Lib/site-packages/moderngl/__init__.py",
    PREFIX + "runtime/python/Lib/site-packages/numpy/__init__.py",
]
FORBIDDEN = ("android", ".apk", "keystore", "__pycache__", "_preview")


def runtime_entries(zf):
    """Runtime-Eintraege aus alter ZIP, egal ob mit/ohne NEON_FROST/-Praefix."""
    out = []
    for info in zf.infolist():
        name = info.filename.replace("\\", "/")
        idx = name.find("runtime/python/")
        if idx < 0 or name.endswith("/"):
            continue
        out.append((info, PREFIX + name[idx:]))
    return out


def build(runtime_zip, out_path):
    if not os.path.isfile(runtime_zip):
        raise SystemExit(f"Runtime-ZIP fehlt: {runtime_zip}")
    with zipfile.ZipFile(runtime_zip) as src:
        entries = runtime_entries(src)
        names = {n for _, n in entries}
        missing = [m for m in MUST[3:] if m not in names]
        if missing:
            raise SystemExit(f"Runtime unvollstaendig, fehlt: {missing}")
        with zipfile.ZipFile(out_path, "w", zipfile.ZIP_DEFLATED) as dst:
            for f in GAME_FILES:
                dst.write(os.path.join(ROOT, f), PREFIX + f)
            for d in GAME_DIRS:
                for base, _dirs, files in os.walk(os.path.join(ROOT, d)):
                    for f in sorted(files):
                        p = os.path.join(base, f)
                        rel = os.path.relpath(p, ROOT).replace(os.sep, "/")
                        dst.write(p, PREFIX + rel)
            for info, arc in entries:
                dst.writestr(arc, src.read(info.filename))
    return check(out_path)


def check(out_path):
    with zipfile.ZipFile(out_path) as zf:
        bad = zf.testzip()
        if bad:
            raise SystemExit(f"ZIP defekt bei: {bad}")
        names = zf.namelist()
        missing = [m for m in MUST if m not in names]
        if missing:
            raise SystemExit(f"In ZIP fehlt: {missing}")
        forbidden = [n for n in names
                     if any(k in n.lower() for k in FORBIDDEN)]
        if forbidden:
            raise SystemExit(f"Verbotene Dateien in ZIP: {forbidden[:5]}")
        # Aktueller Code, nicht der alte Stand aus der Runtime-ZIP:
        code = zf.read(PREFIX + "stadtleben.py").decode("utf-8", "replace")
        if "def soft_mult" not in code:
            raise SystemExit("stadtleben.py ist nicht der aktuelle Stand")
        bat = zf.read(PREFIX + "NEON FROST starten.bat").decode(
            "utf-8", "replace")
        if "runtime\\python\\python.exe" not in bat:
            raise SystemExit("Start-Batch zeigt nicht auf die Runtime")
        return len(names)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--runtime-zip", required=True)
    ap.add_argument("--out", default=os.path.join(
        ROOT, "NEON_FROST_Windows_neueste.zip"))
    a = ap.parse_args()
    n = build(a.runtime_zip, a.out)
    print(f"WINDOWS ZIP OK {a.out} dateien={n} "
          f"bytes={os.path.getsize(a.out)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
