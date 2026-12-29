"""NEON FROST - ein absturzsicherer JSON-Speicher fuer alle Spielstaende.

Profil, Spielstand, Einstellungen, Direktor, Stadtgedaechtnis und Secrets
hatten fuenf verschiedene Schreibwege: teils direkt ueberschrieben, teils
atomar ohne Backup, korrupte Dateien wurden still durch frische ersetzt.
Ein Absturz/Stromausfall mitten im Schreiben konnte so Fortschritt loeschen.

Regeln hier, fuer alle gleich:
  * Schreiben: erst .tmp + fsync, gueltigen alten Stand als .bak sichern,
    dann atomar ersetzen. NaN/Infinity wird nie geschrieben (allow_nan=False)
    und laesst den alten Stand unangetastet.
  * Lesen: Hauptdatei, sonst .bak. Korruptes (auch NaN-Literale und
    semantisch ungueltiges per validator) wird als .bad/.bad2/... aufgehoben,
    nie still ueberschrieben und nie eine aeltere .bad-Datei geloescht.
  * Loeschen entfernt Hauptdatei UND .bak, sonst ersteht ein geloeschter
    Spielstand aus dem Backup wieder auf. .bad bleibt als Diagnose liegen.
Nichts hier wirft je eine Exception ins Spiel.
"""
import json
import os


def _reject_const(_name):
    raise ValueError('kein JSON-Konstantenwert erlaubt')


def _read_one(path):
    """dict oder None; wirft bei korrupt/nicht-Dict/NaN-Literal."""
    with open(path, 'r', encoding='utf-8') as fh:
        d = json.load(fh, parse_constant=_reject_const)
    if not isinstance(d, dict):
        raise ValueError('kein dict')
    return d


def preserve_corrupt(path):
    """Korrupte Datei als .bad, .bad2, ... aufheben statt sie zu loeschen."""
    try:
        if not os.path.exists(path) or os.path.getsize(path) == 0:
            return
        dest = path + '.bad'
        n = 1
        while os.path.exists(dest):
            n += 1
            dest = '%s.bad%d' % (path, n)
        os.replace(path, dest)
    except Exception:
        pass


def load_dict(path, validator=None):
    """Gueltiges dict aus path oder path.bak, sonst None.

    validator(dict) -> bool prueft die Bedeutung (z. B. Spielstand-Form);
    schlaegt sie fehl, gilt die Datei als korrupt und das Backup zaehlt.
    """
    for cand in (path, path + '.bak'):
        try:
            d = _read_one(cand)
        except FileNotFoundError:
            continue
        except Exception:
            if cand == path:
                preserve_corrupt(path)
            continue
        try:
            ok = validator is None or bool(validator(d))
        except Exception:
            ok = False
        if ok:
            return d
        if cand == path:
            preserve_corrupt(path)
    return None


def _fsync_dir(path):
    try:
        dfd = os.open(os.path.dirname(os.path.abspath(path)), os.O_RDONLY)
        try:
            os.fsync(dfd)
        finally:
            os.close(dfd)
    except Exception:
        pass


def write_dict(path, d):
    """Atomar + Backup schreiben. True nur, wenn der neue Stand auf Platte ist."""
    if not isinstance(d, dict):
        return False
    tmp = '%s.tmp%d' % (path, os.getpid())
    try:
        parent = os.path.dirname(os.path.abspath(path))
        os.makedirs(parent, exist_ok=True)
        with open(tmp, 'w', encoding='utf-8') as fh:
            json.dump(d, fh, ensure_ascii=False, indent=1, allow_nan=False)
            fh.flush()
            os.fsync(fh.fileno())
        # Alten Stand sichern: gueltig -> .bak, korrupt -> .bad (nie still weg,
        # und ein gutes altes .bak wird von Korruptem nie ueberschrieben).
        if os.path.exists(path):
            try:
                _read_one(path)
            except Exception:
                preserve_corrupt(path)
            else:
                bak_tmp = path + '.bak.tmp%d' % os.getpid()
                with open(path, 'rb') as src, open(bak_tmp, 'wb') as dst:
                    dst.write(src.read())
                    dst.flush()
                    os.fsync(dst.fileno())
                os.replace(bak_tmp, path + '.bak')
        os.replace(tmp, path)
        _fsync_dir(path)
        return True
    except Exception:
        for junk in (tmp, path + '.bak.tmp%d' % os.getpid()):
            try:
                os.remove(junk)
            except Exception:
                pass
        return False


def delete(path):
    """Hauptdatei + Backup entfernen (kein Wiederauferstehen aus .bak)."""
    ok = True
    for cand in (path, path + '.bak'):
        try:
            os.remove(cand)
        except FileNotFoundError:
            pass
        except Exception:
            ok = False
    return ok


def stamp(path):
    """Cache-Schluessel aus Hauptdatei+Backup (mtime, Groesse) oder None."""
    parts = []
    for cand in (path, path + '.bak'):
        try:
            st = os.stat(cand)
            parts.append((st.st_mtime_ns, st.st_size))
        except Exception:
            parts.append(None)
    return tuple(parts) if any(parts) else None
