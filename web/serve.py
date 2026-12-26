"""Serves web/dist on this computer only: http://localhost:8123 (stop with Ctrl+C)."""
import functools
import http.server
import os
import sys
import threading
import webbrowser

DIST = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'dist')
PORT = next((int(a) for a in sys.argv[1:] if a.isdigit()), 8123)
URL = 'http://localhost:%d' % PORT


class Handler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map, '.mjs': 'text/javascript', '.js': 'text/javascript', '.wasm': 'application/wasm'}

    def end_headers(self):
        self.send_header('Cache-Control', 'no-cache')
        super().end_headers()

    def log_message(self, *a):
        pass


if not os.path.isfile(os.path.join(DIST, 'index.html')):
    raise SystemExit('web/dist fehlt: zuerst web/build.py ausführen')
server = http.server.ThreadingHTTPServer(('127.0.0.1', PORT), functools.partial(Handler, directory=DIST))
print('NEON FROST im Browser: %s  (dieses Fenster offen lassen)' % URL, flush=True)
if '--check' in sys.argv:
    raise SystemExit(0)
if '--open' in sys.argv:
    threading.Timer(0.5, webbrowser.open, (URL,)).start()
server.serve_forever()
