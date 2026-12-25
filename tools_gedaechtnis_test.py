"""Doku-Test des Projektgedächtnisses (Größen, Pfade, Befehle, Links, Kennungen, Privatsphäre).

Aufruf vom Projektordner aus (PY = Python des Projekts, siehe AGENTS.md):
  PY tools_gedaechtnis_test.py            eine Zeile je Befund, letzte Zeile GEDAECHTNIS OK oder die Fehlerzahl
  PY tools_gedaechtnis_test.py --streng   Warnungen zählen als Fehler

Stufen: FEHLER (beheben; Exit-Code 1), WARNUNG (ansehen), HINWEIS (zur Kenntnis, z. B. eine noch fehlende Datei).
Das Werkzeug liest nur. Es ändert keine Datei, importiert kein Spielmodul und braucht weder Fenster noch Ton.

Was geprüft wird:
  1. AGENTS.md höchstens 150 Zeilen, STAND.md höchstens 60 Zeilen, CLAUDE.md enthält @AGENTS.md; Richtgrößen in Tokens.
     Fehlt eine Datei aus DARF_FEHLEN (z. B. STAND.md), gibt es eine Meldung dazu und keinen Fehler je Erwähnung.
  2. Jeder genannte Pfad (.py .md .sh .bat .json, Ordner), jedes tools_*.py und jeder Schalter (--quick ...) existiert.
  3. Namen wie `data.CALM` oder `Game.hurt` kommen im Code vor (Warnung, weil nur der Name gesucht wird).
  4. Markdown-Links lösen auf. Jede Datei in docs/gedaechtnis/ steht im Wegweiser von AGENTS.md.
  5. Jede W-Kennung steht in WUENSCHE.md (L-, P-, I-, E-Kennungen an ihrem Ort: Warnung). Entscheidungen: Nummern
     eindeutig, Status gültig, eine Ablösung zeigt auf eine vorhandene Datei.
  6. CODEKARTE.md und INDEX.md sind aktuell (Warnung; neu erzeugen mit PY tools_codekarte.py).
  7. Privatsphäre: keine E-Mail-Adresse, kein Benutzerpfad, kein Laufwerkspfad, kein Zugangsschlüssel.
  8. Der SessionStart-Hook ist gültig eingetragen und sein Skript schreibt nichts und ruft kein Netz auf.

Ausnahmen bei Pfaden (Punkt 2): Was .gitignore ausschließt, darf fehlen, weil es nicht mit dem Repository reist.
Ein Pfad, der mit Absicht nicht existiert (früherer Name, Beispiel, Datei im portablen Paket), wird nicht bemängelt,
wenn dieselbe Zeile, die Überschrift des Abschnitts oder die Zeile vor einem Codeblock das sagt (Liste
AUSNAHME_WORTE) oder wenn die Zeile den Kommentar <!-- pfad-ok --> trägt. Dateien in journal/ und entscheidungen/
sind Geschichte und werden auf Pfade nicht geprüft.
"""
import fnmatch
import getpass
import json
import os
import re
import sys
from urllib.parse import unquote

import tools_codekarte as karte

ROOT = karte.ROOT
GED = karte.GED
AGENTS = os.path.join(ROOT, 'AGENTS.md')
CLAUDE = os.path.join(ROOT, 'CLAUDE.md')
STAND = os.path.join(GED, 'STAND.md')
WUENSCHE = os.path.join(GED, 'WUENSCHE.md')

ZEILEN_MAX = {AGENTS: 150, STAND: 60}                     # harte Grenzen
ZEICHEN_JE_TOKEN = 3.3                                     # grobe Schätzung für deutschen Fließtext
TOLERANZ = 1.15                                            # die Schätzung ist ungenau, erst darüber wird gewarnt
TOKEN_RICHT = {                                            # Richtgrößen aus dem Gedächtnis-Konzept
    'AGENTS.md': 2500,
    'docs/gedaechtnis/STAND.md': 800,
    'docs/gedaechtnis/WUENSCHE.md': 6500,   # der Wortlaut der Brüder ist ihr Zweck (Projektleitung, 2026-12-25)
    'docs/gedaechtnis/LEKTIONEN.md': 4000,
    'docs/gedaechtnis/ARCHITEKTUR.md': 1500,
    'docs/gedaechtnis/CODEKARTE.md': 2500,
    'docs/gedaechtnis/journal/vorgeschichte.md': 4000,
}
TOKEN_ENTSCHEIDUNG = 300
KENNUNG_ORT = (('L', 'LEKTIONEN.md'), ('P', 'ABLAEUFE.md'), ('I', 'ARCHITEKTUR.md'))   # W und E sind eigens geregelt
GENERIERT = ('CODEKARTE.md', 'INDEX.md')                   # aus dem Code erzeugt, keine Pfadprüfung
# Dateien, die fehlen dürfen: eine Meldung je Datei statt eines Fehlers je Erwähnung
DARF_FEHLEN = (
    ('docs/gedaechtnis/STAND.md', 'WARNUNG', 'fehlt - der aktuelle Stand ist nicht festgehalten (wird am Sitzungsende geschrieben)'),
    ('docs/gedaechtnis/CODEKARTE.md', 'HINWEIS', 'fehlt - erzeugen mit PY tools_codekarte.py'),
    ('docs/gedaechtnis/entscheidungen/INDEX.md', 'HINWEIS', 'fehlt - erzeugen mit PY tools_codekarte.py'),
    ('docs/gedaechtnis/KALTSTART.md', 'HINWEIS', 'fehlt - der Kaltstart-Test ist so nicht möglich'),
    ('.claude/settings.json', 'HINWEIS', 'fehlt - der SessionStart-Hook ist nicht eingerichtet; es gilt das Sitzungsprotokoll aus AGENTS.md von Hand'),
)
PFLICHT_ENDUNG = ('py', 'md', 'sh', 'bat', 'json')         # diese Dateiarten müssen existieren, wenn sie genannt werden
KEINE_ATTRIBUTE = PFLICHT_ENDUNG + ('jsonl', 'txt', 'png', 'mp3', 'mp4', 'wav', 'ogg', 'npy', 'log', 'cfg', 'exe',
                                    'zip', 'tmp', 'bad', 'pth', 'lock')
AUSNAHME_WORTE = (
    'pfad-ok', 'existiert nicht', 'gibt es nicht', 'nicht vorhanden', 'nicht mehr', 'noch nicht', 'fehlt', 'entfernt',
    'gelöscht', 'umbenannt', 'hieß', 'früher', 'ehemals', 'abgelöst', 'verworfen', 'geplant', 'künftig', 'entsteht',
    'kein', 'nicht `', 'statt `', 'nie `', 'beispiel', 'z. b.', 'paket', 'archiv', 'auto-memory', 'benutzerprofil',
    'außerhalb des projekt',
)
PLATZHALTER = ('ausgabe', 'out', 'datei', 'thema', 'titel', 'skript', 'name', 'modul', 'beispiel', 'xyz', 'foo')
# Ersatz, falls .gitignore fehlt: dieselben Muster, die das Projekt ausschließt
STANDARD_IGNORE = ('.venv/', '__pycache__/', '.cache/', '/logs/', 'stabil_v*/', '/_next/', '_preview_*',
                   '/settings.json', '/profile.json', '/savegame.json', '*.bad', '*.tmp', 'crash.log', '*.mp4',
                   'music/*.wav', 'screenshot_*.png', '/runtime/', '/archiv/', 'CLAUDE.local.md',
                   '.claude/settings.local.json')
NICHT_DURCHSUCHEN = ('.git', '.venv', '__pycache__', '.cache', 'logs', '_next', 'runtime', 'archiv', 'node_modules')

PRIVAT = (
    ('E-Mail-Adresse', re.compile(
        r'[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.(?!(?:md|py|sh|json)\b)[A-Za-z]{2,}')),
    ('absoluter Benutzerpfad', re.compile(r'(?i)[\\/](?:Users|home|Benutzer)[\\/][^\\/\s<>*$%{}`"\']+')),
    ('Pfad mit Laufwerksbuchstaben', re.compile(r'(?<![A-Za-z0-9])[A-Za-z]:[\\/](?![\\/])')),
    ('Zugangsschlüssel', re.compile(
        r'sk-[A-Za-z0-9_-]{20,}|ghp_[A-Za-z0-9]{30,}|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY-----')),
)
# Anmeldenamen, die zugleich gewöhnliche Wörter des Projekts sind, werden nicht gesucht
NAMEN_ERLAUBT = ('user', 'admin', 'administrator', 'root', 'gast', 'guest', 'owner', 'claude', 'spiel', 'neon',
                 'frost', 'milo', 'runner', 'hacker', 'tank', 'medic', 'ghost', 'pyro', 'santa')
GIT_NUR_LESEND = ('log', 'status', 'rev-parse', 'rev-list', 'diff', 'show', 'ls-files', 'describe')
HOOK_VERBOTEN = re.compile(r'(?<![\w-])(rm|mv|cp|touch|mkdir|rmdir|tee|truncate|dd|curl|wget|ssh|scp|nc|pip|npm)(?![\w-])')

befunde = []        # (Stufe, Ort, Text)


def melde(stufe, ort, text):
    if (stufe, ort, text) not in befunde:
        befunde.append((stufe, ort, text))


def rel(pfad):
    return os.path.relpath(pfad, ROOT).replace('\\', '/')


def lies(pfad):
    return karte.lies(pfad)


def tokens(text):
    return int(len(text) / ZEICHEN_JE_TOKEN)


# ---------------------------------------------------------------------------------------------- Bestand

def projektpfade():
    """Alle Dateien und Ordner des Projekts als relative Pfade (Ordner mit / am Ende), ohne große Nebenordner."""
    pfade = set()
    for wurzel, ordner, dateien in os.walk(ROOT):
        ordner[:] = [o for o in ordner if o not in NICHT_DURCHSUCHEN and not o.startswith('stabil_v')]
        vor = '' if os.path.samefile(wurzel, ROOT) else rel(wurzel) + '/'
        pfade.update(vor + o + '/' for o in ordner)
        pfade.update(vor + d for d in dateien)
    return pfade


def ignoriermuster():
    muster = list(STANDARD_IGNORE)
    pfad = os.path.join(ROOT, '.gitignore')
    if os.path.isfile(pfad):
        for z in lies(pfad).split('\n'):
            z = z.strip()
            if z and not z.startswith('#') and not z.startswith('!') and z not in muster:
                muster.append(z)
    return muster


def ignoriert(pfad, muster):
    """Schließt .gitignore diesen Pfad aus? Vereinfachte Regeln: verankerte Muster vom Wurzelordner, sonst je Teil."""
    teile = [t for t in pfad.strip('/').split('/') if t]
    for m in muster:
        mt = m.strip('/').split('/')
        if m.startswith('/') or len(mt) > 1:
            if len(teile) >= len(mt) and all(fnmatch.fnmatchcase(a, b) for a, b in zip(teile, mt)):
                return True
        elif any(fnmatch.fnmatchcase(a, mt[0]) for a in teile):
            return True
    return False


def codenamen():
    """(Modulnamen, Klassennamen, alle im Code definierten oder zugewiesenen Namen). Namen = None, wenn etwas nicht parst."""
    import ast
    spiel, werkzeuge = karte.quellen()
    module, klassen, namen = set(f[:-3] for f in spiel + werkzeuge), set(), set()
    for f in spiel + werkzeuge:
        try:
            baum = ast.parse(lies(os.path.join(ROOT, f)))
        except Exception:
            melde('HINWEIS', f, 'nicht lesbar (Syntaxfehler, wird vermutlich gerade bearbeitet) - Namensprüfung übersprungen')
            return module, klassen, None
        for k in ast.walk(baum):
            if isinstance(k, ast.ClassDef):
                klassen.add(k.name)
                namen.add(k.name)
            elif isinstance(k, (ast.FunctionDef, ast.AsyncFunctionDef)):
                namen.add(k.name)
            elif isinstance(k, ast.Name) and isinstance(k.ctx, ast.Store):
                namen.add(k.id)
            elif isinstance(k, ast.Attribute) and isinstance(k.ctx, ast.Store):
                namen.add(k.attr)
            elif isinstance(k, ast.arg):
                namen.add(k.arg)
    return module, klassen, namen


# ---------------------------------------------------------------------------------------------- Text zerlegen

def sagt_ausnahme(zeile):
    """Nennt der Fließtext der Zeile ein Wort aus AUSNAHME_WORTE? Der Inhalt von Code-Spannen zählt nicht mit."""
    prosa = re.sub(r'`[^`\n]*`', '` `', zeile.lower())
    return any(w in prosa for w in AUSNAHME_WORTE)


def zeilen(text):
    """Liefert (Nummer, Zeile, im Codeblock, Ausnahme). Ausnahme = Zeile, Abschnitt oder Block ist als Sonderfall benannt."""
    im_block = block_frei = abschnitt_frei = False
    davor = ''
    for nr, z in enumerate(text.split('\n'), 1):
        if z.lstrip().startswith(('```', '~~~')):
            im_block = not im_block
            block_frei = im_block and (sagt_ausnahme(davor) or sagt_ausnahme(z.lstrip('`~ ')))
            continue
        if im_block:
            frei = block_frei or 'pfad-ok' in z.lower()
        else:
            if z.startswith('#'):
                abschnitt_frei = sagt_ausnahme(z)
            frei = abschnitt_frei or sagt_ausnahme(z)
        yield nr, z, im_block, frei
        if z.strip():
            davor = z


def ist_platzhalter(tok):
    stamm = tok.rstrip('/').split('/')[-1].split('.')[0].lower()
    return (any(c in tok for c in '*<>{}$%~') or '...' in tok or '…' in tok or 'NNNN' in tok or 'JJJJ' in tok
            or 'vN' in tok or stamm in PLATZHALTER or stamm.startswith('ausgabe'))


MIT_LEERZEICHEN = sorted((n for n in os.listdir(ROOT) if ' ' in n), key=len, reverse=True)


def pfad_tokens(z, im_block):
    """Pfadartige Wörter einer Zeile: aus Code vollständig, aus Fließtext nur .py/.md/.sh."""
    gefunden = []
    spannen = [z] if im_block else re.findall(r'`+([^`\n]+)`+', z)
    for spanne in spannen:
        for name in MIT_LEERZEICHEN:        # vorhandene Dateien wie "NEON FROST starten.bat" nicht in Wörter zerlegen
            spanne = spanne.replace(name, ' ')
        for tok in re.findall(r'[^\s,;()\[\]"\'=|`:]+', spanne):
            tok = tok.rstrip('.').replace('\\', '/')
            if re.fullmatch(r'[\w.\-/äöüÄÖÜß]*[\w\-äöüÄÖÜß]\.(?:%s)' % '|'.join(PFLICHT_ENDUNG), tok):
                gefunden.append(tok)
            elif not im_block and len(tok) > 2 and re.fullmatch(r'[\w.\-/äöüÄÖÜß]*[\w\-äöüÄÖÜß]/', tok):
                gefunden.append(tok)
            elif ist_platzhalter(tok):
                continue
    if not im_block:
        prosa = re.sub(r'\]\([^)]*\)', ']', re.sub(r'`[^`\n]*`', ' ', z))
        gefunden += re.findall(r'(?<![\w/\\.@-])([\w.\-/]*[\w\-]\.(?:py|md|sh))(?!\w)', prosa)
    return [t[2:] if t.startswith('./') else t for t in gefunden]


def fehlt_erlaubt(tok):
    """Zeigt das Wort auf eine Datei aus DARF_FEHLEN, die gerade fehlt? Dann ist die Erwähnung kein Fehler."""
    return any((p == tok or p.endswith('/' + tok)) and not os.path.isfile(os.path.join(ROOT, p)) for p, _, _ in DARF_FEHLEN)


def vorhanden(tok, md_ordner, bestand):
    vor = '' if os.path.samefile(md_ordner, ROOT) else rel(md_ordner) + '/'
    if tok in bestand or vor + tok in bestand or any(p.endswith('/' + tok) for p in bestand):
        return True
    return os.path.exists(os.path.join(ROOT, tok)) or os.path.exists(os.path.join(md_ordner, tok))


# ---------------------------------------------------------------------------------------------- Prüfungen

def pruefe_groessen(dateien):
    for pfad, grenze in ZEILEN_MAX.items():
        if os.path.isfile(pfad):
            n = len(lies(pfad).splitlines())
            if n > grenze:
                melde('FEHLER', rel(pfad), '%d Zeilen, erlaubt sind höchstens %d' % (n, grenze))
    for pfad in dateien:
        r = rel(pfad)
        richt = TOKEN_RICHT.get(r)
        if richt is None and r.startswith('docs/gedaechtnis/entscheidungen/') and karte.ENT_DATEI_RE.match(os.path.basename(r)):
            richt = TOKEN_ENTSCHEIDUNG
        if richt and tokens(lies(pfad)) > richt * TOLERANZ:
            melde('WARNUNG', r, 'rund %d Tokens (geschätzt), Richtgröße %d - kürzen oder nach Thema teilen'
                  % (tokens(lies(pfad)), richt))
        if any(ord(c) > 127 or c == ' ' for c in r):
            melde('WARNUNG', r, 'Dateiname mit Umlaut, Sonderzeichen oder Leerzeichen')
    if os.path.isfile(CLAUDE):
        text = lies(CLAUDE)
        if '@AGENTS.md' not in text:
            melde('FEHLER', 'CLAUDE.md', 'enthält die Zeile @AGENTS.md nicht')
        if len(text.splitlines()) > 15:
            melde('WARNUNG', 'CLAUDE.md', '%d Zeilen; gedacht sind @AGENTS.md und höchstens 10 weitere' % len(text.splitlines()))
        for ziel in re.findall(r'(?m)(?<![\w`])@([\w./-]+\.md)\b', text):
            if not os.path.isfile(os.path.join(ROOT, ziel)):
                melde('FEHLER', 'CLAUDE.md', 'Import @%s zeigt auf keine Datei' % ziel)
    if os.path.isfile(STAND):
        kopf = '\n'.join(lies(STAND).split('\n')[:6])
        if not re.search(r'Stand:\s*\d{4}-\d{2}-\d{2}', kopf):
            melde('WARNUNG', rel(STAND), 'Kopfzeile "Stand: JJJJ-MM-TT" fehlt in den ersten Zeilen')
        if re.search(r'(?i)\bentwurf\b', kopf):
            melde('HINWEIS', rel(STAND), 'ist noch als Entwurf markiert')


def pruefe_pfade(pfad, bestand, muster, module, klassen, namen):
    """Pfade, Werkzeug-Schalter und Code-Namen in einer Gedächtnisdatei."""
    r, ordner = rel(pfad), os.path.dirname(pfad)
    quelltext = {}
    for nr, z, im_block, frei in zeilen(lies(pfad)):
        ort = '%s:%d' % (r, nr)
        for tok in pfad_tokens(z, im_block):
            if ist_platzhalter(tok) or tok.startswith(('http', '/', '..', '-')) or '://' in tok:
                continue
            if vorhanden(tok, ordner, bestand) or ignoriert(tok, muster) or frei or fehlt_erlaubt(tok):
                continue
            if tok.endswith('/'):
                melde('HINWEIS', ort, 'Ordner `%s` existiert (noch) nicht' % tok)
            else:
                melde('FEHLER', ort, 'Pfad `%s` existiert nicht (Absicht? dann in der Zeile sagen oder <!-- pfad-ok -->)' % tok)
        for spanne in ([z] if im_block else re.findall(r'`+([^`\n]+)`+', z)):
            for m in re.finditer(r'(?<![\w/\\.-])((?:tools_\w+|main)\.py)\b([^|;&\n]*)', spanne):
                skript, rest = m.group(1), re.split(r'\b\w+\.py\b', m.group(2))[0]
                if not os.path.isfile(os.path.join(ROOT, skript)):
                    continue
                if skript not in quelltext:
                    quelltext[skript] = lies(os.path.join(ROOT, skript))
                for schalter in re.findall(r'(?<![\w-])(--[a-z][\w-]*)', rest):
                    if not re.search(r'[\'"]%s(?![\w-])' % re.escape(schalter), quelltext[skript]) and not frei:
                        melde('FEHLER', ort, 'Schalter `%s` kommt in %s nicht vor' % (schalter, skript))
            if namen is None or frei:
                continue
            for m in re.finditer(r'(?<![\w.\\/-])([A-Za-z_]\w*)\.([A-Za-z_]\w*)', spanne):
                links, rechts = m.groups()
                if (links in module or links in klassen) and rechts not in KEINE_ATTRIBUTE and rechts not in namen:
                    melde('WARNUNG', ort, '`%s.%s`: der Name %s kommt im Code nicht vor (Code gewinnt)' % (links, rechts, rechts))


def pruefe_links(pfad, muster):
    r, ordner = rel(pfad), os.path.dirname(pfad)
    for nr, z, im_block, _ in zeilen(lies(pfad)):
        if im_block:
            continue
        for ziel in re.findall(r'\[[^\]\n]*\]\(\s*<?([^)\s>]+)>?(?:\s+"[^"]*")?\s*\)', re.sub(r'`[^`\n]*`', ' ', z)):
            if re.match(r'[A-Za-z][A-Za-z0-9+.-]*:', ziel) or ziel.startswith('#'):
                continue
            weg = unquote(ziel.split('#')[0].split('?')[0])
            if not weg:
                continue
            voll = os.path.join(ROOT, weg.lstrip('/')) if weg.startswith('/') else os.path.join(ordner, weg)
            if os.path.exists(voll):
                continue
            ort = '%s:%d' % (r, nr)
            if os.path.exists(os.path.join(ROOT, weg)):
                melde('FEHLER', ort, 'Link (%s) stimmt nur vom Projektordner aus; relativ zu dieser Datei schreiben' % ziel)
            elif fehlt_erlaubt(rel(os.path.normpath(voll))):
                continue
            elif ignoriert(rel(os.path.normpath(voll)), muster):
                melde('WARNUNG', ort, 'Link (%s) zeigt auf eine Datei, die .gitignore ausschließt' % ziel)
            else:
                melde('FEHLER', ort, 'Link (%s) zeigt auf keine Datei' % ziel)


def pruefe_wegweiser():
    """Jede Datei direkt in docs/gedaechtnis/ muss im Abschnitt Wegweiser von AGENTS.md stehen."""
    if not os.path.isfile(AGENTS) or not os.path.isdir(GED):
        return
    z = lies(AGENTS).split('\n')
    start = next((i for i, t in enumerate(z) if t.startswith('#') and 'wegweiser' in t.lower()), None)
    if start is None:
        start = next((i for i, t in enumerate(z) if 'wegweiser' in t.lower() and t.strip().strip('*_: ').lower() == 'wegweiser'), None)
    if start is None:
        melde('FEHLER', 'AGENTS.md', 'kein Abschnitt "Wegweiser" gefunden (Überschrift mit diesem Wort)')
        return
    tiefe = len(z[start]) - len(z[start].lstrip('#')) or 6
    ende = next((i for i in range(start + 1, len(z))
                 if z[i].startswith('#') and len(z[i]) - len(z[i].lstrip('#')) <= tiefe), len(z))
    abschnitt = '\n'.join(z[start:ende])
    for name in sorted(os.listdir(GED)):
        voll = os.path.join(GED, name)
        if os.path.isfile(voll) and name not in abschnitt:
            melde('FEHLER', 'AGENTS.md:%d' % (start + 1), 'Wegweiser nennt docs/gedaechtnis/%s nicht' % name)
        elif os.path.isdir(voll) and name + '/' not in abschnitt:
            melde('WARNUNG', 'AGENTS.md:%d' % (start + 1), 'Wegweiser nennt den Ordner docs/gedaechtnis/%s/ nicht' % name)


def _definiert(datei, buchstabe):
    """Kennungen, die eine Datei vergibt: am Anfang einer Überschrift oder fett. None, wenn die Datei fehlt."""
    pfad = os.path.join(GED, datei)
    if not os.path.isfile(pfad):
        return None
    text = lies(pfad)
    fest = set(re.findall(r'(?m)(?:^#+\s*|\*\*)(%s-\d{2,3})\b' % buchstabe, text))
    return fest or set(re.findall(r'\b%s-\d{2,3}\b' % buchstabe, text))


def pruefe_kennungen(pruefdateien):
    """W-Kennungen müssen in WUENSCHE.md stehen (in AGENTS.md ein Fehler), L-, P-, I- und E-Kennungen an ihrem Ort."""
    bekannt = _definiert('WUENSCHE.md', 'W')
    andere = [(b, d, _definiert(d, b)) for b, d in KENNUNG_ORT]
    nummern = set(e['nr'] for e in karte.entscheidungen())
    for pfad in pruefdateien:
        r = rel(pfad)
        if os.path.basename(pfad) in GENERIERT:
            continue
        text = lies(pfad)
        benutzt = sorted(set(re.findall(r'\bW-\d{2,3}\b', text)))
        if benutzt and bekannt is None:
            melde('FEHLER' if pfad == AGENTS else 'WARNUNG', r,
                  'nennt W-Kennungen, aber docs/gedaechtnis/WUENSCHE.md fehlt')
        elif bekannt is not None:
            for k in benutzt:
                if k not in bekannt:
                    melde('FEHLER' if pfad == AGENTS else 'WARNUNG', r, 'Kennung %s steht nicht in WUENSCHE.md' % k)
        for buchstabe, datei, vergeben in andere:
            fehlt = sorted(set(k for k in re.findall(r'(?<![\w-])%s-\d{2,3}\b' % buchstabe, text) if k not in vergeben)) \
                if vergeben is not None else []
            if fehlt:
                melde('WARNUNG', r, 'Kennungen ohne Eintrag in %s: %s' % (datei, ', '.join(fehlt[:12])))
        fehlend = sorted(set(n for n in re.findall(r'\bE-(\d{4})\b', text) if n not in nummern))
        if fehlend:
            melde('WARNUNG', r, 'verweist auf Entscheidungen ohne Datei in entscheidungen/: %s'
                  % ', '.join('E-' + n for n in fehlend[:12]) + (' ...' if len(fehlend) > 12 else ''))


def pruefe_entscheidungen():
    if not os.path.isdir(karte.ENT):
        melde('HINWEIS', rel(karte.ENT) + '/', 'Ordner fehlt - Prüfung der Entscheidungen übersprungen')
        return
    for name in sorted(os.listdir(karte.ENT)):
        if os.path.isfile(os.path.join(karte.ENT, name)) and name != 'INDEX.md' and not re.match(r'^\d{4}-[a-z0-9-]+\.md$', name):
            melde('WARNUNG', rel(os.path.join(karte.ENT, name)), 'Dateiname passt nicht zum Muster NNNN-titel.md (klein, ohne Umlaute)')
    eintraege = karte.entscheidungen()
    je_nummer = {}
    for e in eintraege:
        je_nummer.setdefault(e['nr'], []).append(e['datei'])
    for nr, dateien in sorted(je_nummer.items()):
        if len(dateien) > 1:
            melde('FEHLER', rel(karte.ENT) + '/', 'Nummer %s ist doppelt vergeben: %s' % (nr, ', '.join(dateien)))
    for e in eintraege:
        ort = rel(os.path.join(karte.ENT, e['datei']))
        status = e['status'].lower()
        if not status:
            melde('FEHLER', ort, 'Zeile "Status: ..." fehlt')
        elif not status.startswith(karte.STATUS_OK):
            melde('FEHLER', ort, 'Status "%s" ist ungültig (erlaubt: angenommen, abgelöst durch NNNN, offen, vorgeschlagen, verworfen)' % e['status'])
        elif status.startswith(('abgelöst', 'abgeloest')):
            ziele = re.findall(r'\d{4}', status)
            if not ziele:
                melde('WARNUNG', ort, 'Status "abgelöst" nennt nicht, durch welche Nummer')
            for zl in ziele:
                if zl not in je_nummer:
                    melde('FEHLER', ort, 'abgelöst durch %s, aber diese Entscheidung gibt es nicht' % zl)
        if not re.fullmatch(r'\d{4}-\d{2}-\d{2}', e['datum']):
            melde('WARNUNG', ort, 'Zeile "Datum: JJJJ-MM-TT" fehlt oder ist nicht lesbar')


def pruefe_generiert():
    if not os.path.isfile(karte.KARTE):
        return                  # gemeldet über DARF_FEHLEN
    try:
        for p in karte.pruefe():
            melde('WARNUNG', p, 'ist nicht aktuell - neu erzeugen mit PY tools_codekarte.py')
    except Exception as e:      # der Code wird vielleicht gerade bearbeitet
        melde('WARNUNG', rel(karte.KARTE), 'Aktualität nicht prüfbar: %r' % (e,))


def pruefe_privat(dateien):
    suche = list(PRIVAT)
    try:
        nutzer = getpass.getuser()
    except Exception:
        nutzer = ''
    if len(nutzer) >= 4 and nutzer.lower() not in NAMEN_ERLAUBT:
        suche.append(('Anmeldename dieses Rechners', re.compile(r'(?i)(?<![A-Za-z0-9])%s(?![A-Za-z0-9])' % re.escape(nutzer))))
    for pfad in dateien:
        for nr, z in enumerate(lies(pfad).split('\n'), 1):
            for was, muster in suche:
                if muster.search(z):
                    melde('FEHLER', '%s:%d' % (rel(pfad), nr), 'Privatsphäre: %s' % was)


def pruefe_hook():
    pfad = os.path.join(ROOT, '.claude', 'settings.json')
    if os.path.isfile(pfad):    # fehlt sie, ist das über DARF_FEHLEN gemeldet
        try:
            daten = json.loads(lies(pfad))
        except ValueError as e:
            melde('FEHLER', '.claude/settings.json', 'kein gültiges JSON: %s' % e)
            daten = {}
        gruppen = (daten.get('hooks') or {}).get('SessionStart') or [] if isinstance(daten, dict) else []
        befehle = [h.get('command', '') for g in gruppen if isinstance(g, dict)
                   for h in (g.get('hooks') or []) if isinstance(h, dict)]
        if not befehle and daten:
            melde('WARNUNG', '.claude/settings.json', 'kein SessionStart-Hook eingetragen')
        for befehl in befehle:
            for skript in re.findall(r'([\w.\-/]+\.sh)', befehl):
                if not os.path.isfile(os.path.join(ROOT, skript.lstrip('/'))):
                    melde('FEHLER', '.claude/settings.json', 'Hook ruft %s auf, die Datei fehlt' % skript.lstrip('/'))
    ordner = os.path.join(ROOT, '.claude', 'hooks')
    for name in sorted(os.listdir(ordner)) if os.path.isdir(ordner) else ():
        voll = os.path.join(ordner, name)
        if b'\r\n' in open(voll, 'rb').read():
            melde('FEHLER', rel(voll), 'hat Windows-Zeilenenden (CRLF); bash braucht LF')
        for nr, z in enumerate(lies(voll).split('\n'), 1):
            code = z.split(' #')[0] if not z.lstrip().startswith('#') else ''
            ort = '%s:%d' % (rel(voll), nr)
            for ziel in re.findall(r'>{1,2}\s*([^\s;|)]+)', code):
                if not ziel.startswith(('/dev/null', '&')):
                    melde('FEHLER', ort, 'Hook soll nur lesen, schreibt aber offenbar in eine Datei (> %s)' % ziel)
            for m in HOOK_VERBOTEN.finditer(code):
                melde('FEHLER', ort, 'Hook soll nur lesen und kein Netz nutzen, enthält aber den Befehl %s' % m.group(1))
            for sub in re.findall(r'\bgit\s+(?:-[cC]\s+\S+\s+|-{1,2}[\w=./-]+\s+)*([a-z][a-z-]+)', code):
                if sub not in GIT_NUR_LESEND:
                    melde('FEHLER', ort, 'Hook soll nur lesen, ruft aber git %s auf' % sub)


# ---------------------------------------------------------------------------------------------- Ablauf

def gedaechtnis_dateien():
    """(alle Gedächtnisdateien, davon die auf Pfade und Links geprüften)."""
    alle, geprueft = [], []
    for p in (AGENTS, CLAUDE):
        if os.path.isfile(p):
            alle.append(p)
            geprueft.append(p)
        else:
            melde('FEHLER', rel(p), 'fehlt (Einstieg des Projektgedächtnisses)')
    if os.path.isdir(GED):
        for wurzel, _, dateien in os.walk(GED):
            for d in sorted(dateien):
                p = os.path.join(wurzel, d)
                alle.append(p)
                if os.path.samefile(wurzel, GED) and d.endswith('.md') and d not in GENERIERT:
                    geprueft.append(p)
    else:
        melde('FEHLER', 'docs/gedaechtnis/', 'Ordner fehlt')
    for p, stufe, text in DARF_FEHLEN:
        if not os.path.isfile(os.path.join(ROOT, p)) and os.path.isdir(os.path.dirname(os.path.join(ROOT, p))):
            melde(stufe, p, text)
    skills = os.path.join(ROOT, '.claude', 'skills')
    for wurzel, _, dateien in os.walk(skills) if os.path.isdir(skills) else ():
        for d in sorted(dateien):
            alle.append(os.path.join(wurzel, d))
            if d.endswith('.md'):
                geprueft.append(os.path.join(wurzel, d))
    for p in (os.path.join(ROOT, '.claude', 'settings.json'), os.path.join(ROOT, '.gitignore'),
              os.path.join(ROOT, '.gitattributes')):
        if os.path.isfile(p):
            alle.append(p)
    hooks = os.path.join(ROOT, '.claude', 'hooks')
    if os.path.isdir(hooks):
        alle += [os.path.join(hooks, d) for d in sorted(os.listdir(hooks))]
    return alle, geprueft


def main(argv):
    try:
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    except Exception:
        pass
    alle, geprueft = gedaechtnis_dateien()
    bestand, muster = projektpfade(), ignoriermuster()
    module, klassen, namen = codenamen()
    pruefe_groessen(alle)
    for p in geprueft:
        pruefe_pfade(p, bestand, muster, module, klassen, namen)
        pruefe_links(p, muster)
    if os.path.isfile(karte.INDEX):
        pruefe_links(karte.INDEX, muster)
    pruefe_wegweiser()
    pruefe_kennungen(geprueft)
    pruefe_entscheidungen()
    pruefe_generiert()
    pruefe_privat(alle)
    pruefe_hook()

    def schluessel(b):
        ort = re.match(r'^(.*?)(?::(\d+))?$', b[1])
        return ('FEHLER', 'WARNUNG', 'HINWEIS').index(b[0]), ort.group(1), int(ort.group(2) or 0)
    for stufe, ort, text in sorted(befunde, key=schluessel):
        print('%-8s %s  %s' % (stufe, ort, text))
    zahl = dict((s, sum(1 for b in befunde if b[0] == s)) for s in ('FEHLER', 'WARNUNG', 'HINWEIS'))
    fehler = zahl['FEHLER'] + (zahl['WARNUNG'] if '--streng' in argv else 0)
    rest = '%d Warnungen, %d Hinweise, %d Dateien geprüft' % (zahl['WARNUNG'], zahl['HINWEIS'], len(alle))
    if fehler:
        print('GEDAECHTNIS: %d Fehler (%s)' % (fehler, rest))
        return 1
    print('GEDAECHTNIS OK (%s)' % rest)
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
