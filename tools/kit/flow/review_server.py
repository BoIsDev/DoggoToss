"""
M48 (user): the local server for the walk review page (review/index.html).

Serves review/ at /, the game's current enemy frames at /game/, and keeps the user's choices in review/approvals.json:
GET /approvals returns them, POST /approvals {code: {"status": "approved"|"redo", "note": str, "speed": float}} merges.

Run: <venv>/bin/python tools/kit/flow/review_server.py [port=8770], then open http://127.0.0.1:8770/
"""
import functools
import http.server
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REVIEW = os.path.join(HERE, "review")
GAME = os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Resources", "Kit", "Enemies")


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, review, game, **kwargs):
        self.review, self.game = review, game
        super().__init__(*args, directory=review, **kwargs)

    def approvals_path(self):
        return os.path.join(self.review, "approvals.json")

    def load(self):
        p = self.approvals_path()
        return json.load(open(p, encoding="utf-8")) if os.path.exists(p) else {}

    def reply_json(self, data):
        body = json.dumps(data, ensure_ascii=False).encode("utf-8")
        self.send_response(200)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)

    def end_headers(self):
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def translate_path(self, path):
        if path.startswith("/game/"):
            return os.path.join(self.game, os.path.basename(path.split("?")[0]))
        return super().translate_path(path)

    def do_GET(self):
        if self.path.split("?")[0] == "/approvals":
            return self.reply_json(self.load())
        return super().do_GET()

    def do_POST(self):
        if self.path != "/approvals":
            self.send_error(404)
            return
        data = self.load()
        data.update(json.loads(self.rfile.read(int(self.headers["Content-Length"])).decode("utf-8")))
        json.dump(data, open(self.approvals_path(), "w", encoding="utf-8"), ensure_ascii=False, indent=1, sort_keys=True)
        self.reply_json(data)

    def log_message(self, *args):
        pass


def make_server(port, review=REVIEW, game=GAME):
    handler = functools.partial(Handler, review=review, game=game)
    return http.server.ThreadingHTTPServer(("127.0.0.1", port), handler)


if __name__ == "__main__":
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 8770
    print("review page: http://127.0.0.1:%d/" % port, flush=True)
    make_server(port).serve_forever()
