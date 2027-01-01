"""Serve a web game on 127.0.0.1 with the headers the page needs."""
import errno
import functools
import http.server
import os
import sys

if len(sys.argv) not in (2, 3):
    sys.stderr.write("usage: serve.py <folder> [query]\n")
    sys.exit(2)
root = os.path.abspath(sys.argv[1])
query = sys.argv[2] if len(sys.argv) == 3 else ""


class Handler(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header("Cross-Origin-Opener-Policy", "same-origin")
        self.send_header("Cross-Origin-Embedder-Policy", "require-corp")
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def guess_type(self, path):
        if path.endswith(".wasm"):
            return "application/wasm"
        if path.endswith(".js"):
            return "text/javascript"
        if path.endswith(".html"):
            return "text/html"
        return super().guess_type(path)


handler = functools.partial(Handler, directory=root)
port = 8000
while True:
    try:
        server = http.server.ThreadingHTTPServer(("127.0.0.1", port), handler)
        break
    except OSError as error:
        if error.errno != errno.EADDRINUSE:
            raise
        port += 1

print(f"http://127.0.0.1:{port}/{query}", flush=True)
try:
    server.serve_forever()
except KeyboardInterrupt:
    pass
finally:
    server.server_close()
