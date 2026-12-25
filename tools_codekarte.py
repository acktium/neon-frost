"""Erzeugt docs/gedaechtnis/CODEKARTE.md und entscheidungen/INDEX.md aus dem Code (nur ast, importiert kein Spielmodul).

Aufruf vom Projektordner aus (PY = Python des Projekts, siehe AGENTS.md):
  PY tools_codekarte.py            schreibt beide Dateien; eine inhaltlich unveränderte Datei bleibt unberührt
  PY tools_codekarte.py --check    schreibt nichts; Exit 1, wenn eine Datei vom Soll abweicht (die Datumszeile zählt nicht)
  PY tools_codekarte.py --stdout   gibt die Code-Karte nur aus

Die Karte bleibt unter MAX_ZEICHEN (rund 2.500 Tokens): größte Module zuerst, lange Listen werden gekürzt.
INDEX.md entsteht nur, wenn der Ordner docs/gedaechtnis/entscheidungen/ existiert.
"""
import ast
import datetime
import os
import re
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
GED = os.path.join(ROOT, 'docs', 'gedaechtnis')
KARTE = os.path.join(GED, 'CODEKARTE.md')
ENT = os.path.join(GED, 'entscheidungen')
INDEX = os.path.join(ENT, 'INDEX.md')

MAX_ZEICHEN = 7800                 # Obergrenze der Code-Karte; geteilt durch ZEICHEN_JE_TOKEN gut 2.400 Tokens
ZEICHEN_JE_TOKEN = 3.2             # grobe Schätzung: Listen aus Bezeichnern rund 3, Fließtext rund 3,5 Zeichen je Token
GROSSE_MODULE = 6                  # so viele Module (die größten) bekommen die vollen Listenlängen
GROSSE_KLASSE = 30                 # ab so vielen öffentlichen Methoden bekommt eine Klasse die doppelte Listenlänge
MIT_LISTE = 3                      # Klassen mit weniger öffentlichen Methoden erscheinen nur mit Namen
# Kürzungsstufen, von großzügig nach knapp: (Methoden je Klasse, Funktionen, Klassen, Zeichen der Docstring-Zeile)
STUFEN = [(10, 12, 5, 110), (8, 10, 4, 100), (7, 8, 4, 90), (6, 7, 3, 85), (5, 6, 3, 80), (4, 5, 2, 75), (3, 4, 2, 70),
          (2, 3, 2, 60), (2, 2, 1, 45)]
DATUM_RE = re.compile(r'^generiert am \d{4}-\d{2}-\d{2} - nicht von Hand ändern$')
DYN_IMPORT = ('__import__', 'import_module')
# gültige Anfänge der Status-Zeile einer Entscheidung (Kleinschreibung)
STATUS_OK = ('angenommen', 'abgelöst', 'abgeloest', 'offen', 'vorgeschlagen', 'verworfen')
ENT_DATEI_RE = re.compile(r'^(\d{4})-.+\.md$')


def rel(pfad):
    return os.path.relpath(pfad, ROOT).replace('\\', '/')


def lies(pfad):
    with open(pfad, 'rb') as f:
        return f.read().decode('utf-8-sig', errors='replace').replace('\r\n', '\n').replace('\r', '\n')


# ---------------------------------------------------------------------------------------------- Code lesen

def quellen():
    """Alle .py im Wurzelordner, getrennt in Spielmodule und Werkzeuge (tools_*.py)."""
    alle = sorted(f for f in os.listdir(ROOT) if f.endswith('.py') and os.path.isfile(os.path.join(ROOT, f)))
    return [f for f in alle if not f.startswith('tools_')], [f for f in alle if f.startswith('tools_')]


def _erste_zeile(baum, text):
    """Erste Zeile des Modul-Docstrings; ersatzweise die erste Kommentarzeile."""
    doc = ast.get_docstring(baum) if baum is not None else None
    if doc:
        for z in doc.strip().splitlines():
            if z.strip():
                return re.sub(r'^NEON FROST\s*[-:]\s*', '', z.strip())
    for z in text.splitlines()[:5]:
        if z.startswith('#') and not z.startswith('#!') and z.strip('# ').strip():
            return z.strip('# ').strip()
    return '(kein Docstring)'


def _dyn_arg(knoten):
    """Erstes Argument, falls der Knoten __import__(x) oder import_module(x) aufruft."""
    if isinstance(knoten, ast.Call) and knoten.args:
        f = knoten.func
        name = f.id if isinstance(f, ast.Name) else f.attr if isinstance(f, ast.Attribute) else ''
        if name in DYN_IMPORT:
            return knoten.args[0]
    return None


def _text(knoten):
    return knoten.value if isinstance(knoten, ast.Constant) and isinstance(knoten.value, str) else None


def _dynamisch(baum):
    """Modulnamen, die zur Laufzeit geladen werden: direkt, über eine Schleife oder über eine kleine Hüllfunktion."""
    namen, huellen = set(), {}
    for k in ast.walk(baum):
        if _text(_dyn_arg(k)):
            namen.add(_text(_dyn_arg(k)).split('.')[0])
        if isinstance(k, ast.For) and isinstance(k.target, ast.Name) and isinstance(k.iter, (ast.Tuple, ast.List)):
            args = [_dyn_arg(u) for u in ast.walk(k)]
            if any(isinstance(a, ast.Name) and a.id == k.target.id for a in args):
                namen.update(_text(e) for e in k.iter.elts if _text(e))
        elif isinstance(k, (ast.FunctionDef, ast.AsyncFunctionDef)):
            params = [a.arg for a in k.args.args]
            for u in ast.walk(k):
                a = _dyn_arg(u)
                if isinstance(a, ast.Name) and a.id in params:
                    huellen[k.name] = params.index(a.id)
    for k in ast.walk(baum) if huellen else ():
        if isinstance(k, ast.Call) and isinstance(k.func, ast.Name) and k.func.id in huellen:
            i = huellen[k.func.id]
            if len(k.args) > i and _text(k.args[i]):
                namen.add(_text(k.args[i]))
    return namen


def _laenge(knoten):
    return (getattr(knoten, 'end_lineno', None) or knoten.lineno) - knoten.lineno + 1


def lies_modul(datei, stems):
    """Liest ein Modul mit ast. Ein Modul, das sich nicht parsen lässt, kommt als lesbar=False zurück."""
    text = lies(os.path.join(ROOT, datei))
    m = dict(datei=datei, zeilen=len(text.splitlines()), lesbar=True, doc='', klassen=[], funktionen=[], intern=0,
             nutzt=[], dyn=[])
    try:
        baum = ast.parse(text)
    except Exception:
        m['lesbar'] = False
        m['doc'] = _erste_zeile(None, text)
        return m
    m['doc'] = _erste_zeile(baum, text)
    selbst = datei[:-3]
    fest = set()
    for k in ast.walk(baum):
        if isinstance(k, ast.Import):
            fest.update(a.name.split('.')[0] for a in k.names)
        elif isinstance(k, ast.ImportFrom) and not k.level and k.module:
            fest.add(k.module.split('.')[0])
    m['nutzt'] = sorted(n for n in fest if n in stems and n != selbst)
    m['dyn'] = sorted(n for n in _dynamisch(baum) if n in stems and n != selbst and n not in fest)
    fn = (ast.FunctionDef, ast.AsyncFunctionDef)
    for k in baum.body:
        if isinstance(k, ast.ClassDef):
            basen = [b.id for b in k.bases if isinstance(b, ast.Name) and b.id != 'object']
            methoden = [(u.name, _laenge(u)) for u in k.body if isinstance(u, fn) and not u.name.startswith('_')]
            m['klassen'].append(dict(name=k.name, basen=basen, methoden=methoden, laenge=_laenge(k)))
        elif isinstance(k, fn):
            if k.name.startswith('_'):
                m['intern'] += 1
            else:
                m['funktionen'].append((k.name, _laenge(k)))
    return m


# ---------------------------------------------------------------------------------------------- Karte schreiben

def _auswahl(eintraege, grenze):
    """eintraege = [(name, groesse)]. Bei Überlänge bleiben die größten, in Quellreihenfolge; dazu die Zahl der übrigen."""
    eintraege = [e for i, e in enumerate(eintraege) if e[0] not in [v[0] for v in eintraege[:i]]]
    if len(eintraege) <= grenze:
        return [n for n, _ in eintraege], 0
    behalten = sorted(sorted(range(len(eintraege)), key=lambda i: (-eintraege[i][1], i))[:grenze])
    return [eintraege[i][0] for i in behalten], len(eintraege) - grenze


def _kurz(text, n):
    text = ' '.join(text.split())
    return text if len(text) <= n else text[:n - 1].rstrip() + '…'


def _groesse(zeilen):
    """Zeilenzahl auf zwei Stellen gerundet, damit kleine Änderungen die Karte nicht veralten lassen."""
    if zeilen < 100:
        return '%d Z.' % zeilen
    stufe = 10 ** (len(str(zeilen)) - 2)
    return '~%d Z.' % (int(zeilen / stufe + 0.5) * stufe)


def _liste(namen, rest):
    return ', '.join(namen) + (' (+%d)' % rest if rest else '')


def _modul_text(m, gross, stufe):
    n_meth, n_fn, n_kl, n_doc = stufe if gross else (max(3, stufe[0] * 7 // 10), max(4, stufe[1] * 7 // 10),
                                                     max(2, stufe[2] * 7 // 10), stufe[3] - 10)
    kopf = '### %s · %s' % (m['datei'], _groesse(m['zeilen']))
    if not m['lesbar']:
        return kopf + ' · nicht lesbar (Syntaxfehler, Datei wird vermutlich gerade bearbeitet)\n'
    z = [kopf, _kurz(m['doc'], n_doc)]
    if m['nutzt'] or m['dyn']:
        z.append('- nutzt: ' + ', '.join(m['nutzt'] + [n + '*' for n in m['dyn']]))
    # Klassen mit eigener Methodenliste: öffentlich und mit mindestens MIT_LISTE Methoden; die größten zuerst gewählt
    voll = [k for k in m['klassen'] if len(k['methoden']) >= MIT_LISTE and not k['name'].startswith('_')]
    gezeigt, _ = _auswahl([(k['name'], k['laenge']) for k in voll], n_kl)
    nur_name = []
    for k in m['klassen']:
        if k in voll and k['name'] in gezeigt:
            grenze = n_meth * 2 if len(k['methoden']) >= GROSSE_KLASSE else n_meth
            namen, rest = _auswahl(k['methoden'], grenze)
            basis = '(%s)' % ', '.join(k['basen']) if k['basen'] else ''
            z.append('- class %s%s: %s' % (k['name'], basis, _liste(namen, rest)))
        else:
            nur_name.append((k['name'] + ('(%d)' % len(k['methoden']) if len(k['methoden']) >= MIT_LISTE else ''),
                             k['laenge']))
    if nur_name:
        namen, rest = _auswahl(nur_name, n_kl + 4)
        z.append('- weitere Klassen: ' + _liste(namen, rest))
    if m['funktionen'] or m['intern']:
        namen, rest = _auswahl(m['funktionen'], n_fn)
        intern = '%d interne' % m['intern'] if m['intern'] else ''
        z.append('- Funktionen: ' + '; '.join(t for t in (_liste(namen, rest), intern) if t))
    return '\n'.join(z) + '\n'


def karte_text(datum=None):
    """Der vollständige Text der Code-Karte. Wählt die großzügigste Kürzungsstufe, die unter MAX_ZEICHEN bleibt."""
    datum = datum or datetime.date.today().isoformat()
    spiel, werkzeuge = quellen()
    stems = set(f[:-3] for f in spiel + werkzeuge)
    module = sorted((lies_modul(f, stems) for f in spiel), key=lambda m: (-m['zeilen'], m['datei']))
    tabelle = ['| Werkzeug | Erste Docstring-Zeile |', '|---|---|']
    for f in werkzeuge:
        w = lies_modul(f, stems)
        tabelle.append('| %s | %s |' % (f, _kurz(w['doc'] if w['lesbar'] else 'nicht lesbar', 72).replace('|', '/')))
    kopf = [
        '# CODEKARTE',
        '',
        'generiert am %s - nicht von Hand ändern' % datum,
        '',
        'Erzeugt von `tools_codekarte.py` aus dem Code im Wurzelordner (Python `ast`); maßgeblich bleibt der Code.',
        'Größte Module zuerst. Lange Listen sind gekürzt: die längsten Methoden und Funktionen bleiben, `(+N)` zählt',
        'den Rest. Öffentliche Namen; `Klasse(N)` = N Methoden ohne Liste; `*` = erst zur Laufzeit geladen; `Z.` = Zeilen.',
        '',
        '## Spielmodule (%d)' % len(module),
        '',
        '',
    ]
    text = ''
    for stufe in STUFEN:
        teile = [_modul_text(m, i < GROSSE_MODULE, stufe) for i, m in enumerate(module)]
        text = '\n'.join(kopf) + '\n'.join(teile) + '\n## Werkzeuge (%d)\n\n' % len(werkzeuge) + '\n'.join(tabelle) + '\n'
        if len(text) <= MAX_ZEICHEN:
            break
    return text


# ---------------------------------------------------------------------------------------------- Entscheidungen

def _wert(text, wort):
    """Sucht 'Wort: wert' (auch fett, als Listenpunkt, im Frontmatter oder als Überschrift mit dem Wert darunter)."""
    m = re.search(r'(?im)^[\s>*-]*(?:\*\*|__)?%s(?:\*\*|__)?\s*:\s*(?:\*\*|__)?\s*([^\n|·]+)' % wort, text)
    if not m:
        m = re.search(r'(?i)\b%s\b(?:\*\*|__)?\s*:\s*(?:\*\*|__)?\s*([^\n|·]+)' % wort, text)
    if not m:
        m = re.search(r'(?im)^#+\s*%s\s*\n+\s*([^\n#]+)' % wort, text)
    return m.group(1).strip().strip('*_ ').rstrip('.').strip() if m else ''


def lies_entscheidung(pfad):
    """Nummer, Titel, Status und Datum einer Entscheidungsdatei NNNN-titel.md. Fehlendes bleibt leer."""
    name = os.path.basename(pfad)
    text = lies(pfad)
    titel = ''
    for z in text.splitlines():
        if z.startswith('#'):
            titel = re.sub(r'^(?:E-)?\d{4}\s*[-:.·—–]*\s*', '', z.lstrip('#').strip())
            break
    datum = _wert(text, 'Datum')
    iso = re.search(r'\d{4}-\d{2}-\d{2}', datum)
    deutsch = re.search(r'\b(\d{1,2})\.(\d{1,2})\.(\d{4})\b', datum)
    if iso:
        datum = iso.group(0)
    elif deutsch:
        datum = '%s-%02d-%02d' % (deutsch.group(3), int(deutsch.group(2)), int(deutsch.group(1)))
    return dict(datei=name, nr=ENT_DATEI_RE.match(name).group(1) if ENT_DATEI_RE.match(name) else '',
                titel=titel or name[:-3], status=_wert(text, 'Status'), datum=datum)


def entscheidungen():
    """Alle Entscheidungsdateien (NNNN-*.md) des Ordners, nach Nummer sortiert. Leer, wenn der Ordner fehlt."""
    if not os.path.isdir(ENT):
        return []
    dateien = sorted(f for f in os.listdir(ENT) if ENT_DATEI_RE.match(f))
    return [lies_entscheidung(os.path.join(ENT, f)) for f in dateien]


def index_text(datum=None):
    datum = datum or datetime.date.today().isoformat()
    z = ['# Entscheidungen - Index', '', 'generiert am %s - nicht von Hand ändern' % datum, '',
         'Erzeugt von `tools_codekarte.py` aus Titel, Status und Datum der Dateien in diesem Ordner. Angenommene',
         'Entscheidungen werden nie geändert, sondern durch eine neue abgelöst.', '',
         '| Nr. | Entscheidung | Status | Datum |', '|---|---|---|---|']
    for e in entscheidungen():
        z.append('| %s | [%s](%s) | %s | %s |' % (e['nr'], e['titel'].replace('|', '/'), e['datei'],
                                                 (e['status'] or '(fehlt)').replace('|', '/'), e['datum'] or '-'))
    return '\n'.join(z) + '\n'


# ---------------------------------------------------------------------------------------------- Soll und Ist

def ohne_datum(text):
    zeilen = text.replace('\r\n', '\n').split('\n')
    return '\n'.join(z.rstrip() for z in zeilen if not DATUM_RE.match(z.strip())).strip()


def soll():
    """{Pfad: Text} der Dateien, die dieses Werkzeug erzeugt."""
    ziel = {KARTE: karte_text()}
    if os.path.isdir(ENT):
        ziel[INDEX] = index_text()
    return ziel


def pruefe():
    """Liste der erzeugten Dateien (relative Pfade), die fehlen oder vom Soll abweichen. Schreibt nichts."""
    return [rel(p) for p, text in sorted(soll().items())
            if not os.path.isfile(p) or ohne_datum(lies(p)) != ohne_datum(text)]


def schreibe():
    """Schreibt, was sich geändert hat. Liefert [(relativer Pfad, 'geschrieben' | 'unverändert')]."""
    bericht = []
    for p, text in sorted(soll().items()):
        if os.path.isfile(p) and ohne_datum(lies(p)) == ohne_datum(text):
            bericht.append((rel(p), 'unverändert'))
            continue
        os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, 'w', encoding='utf-8', newline='\n') as f:
            f.write(text)
        bericht.append((rel(p), 'geschrieben'))
    return bericht


def main(argv):
    try:
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    except Exception:
        pass
    if '--stdout' in argv:
        sys.stdout.write(karte_text())
        return 0
    if '--check' in argv:
        abweichend = pruefe()
        for p in abweichend:
            print('VERALTET %s (neu erzeugen: PY tools_codekarte.py)' % p)
        print('CODEKARTE VERALTET' if abweichend else 'CODEKARTE AKTUELL')
        return 1 if abweichend else 0
    for p, was in schreibe():
        print('%s %s' % (was, p))
    n = len(karte_text())
    print('CODEKARTE OK  %d Zeichen, rund %d Tokens (Grenze %d Zeichen)' % (n, n / ZEICHEN_JE_TOKEN, MAX_ZEICHEN))
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
