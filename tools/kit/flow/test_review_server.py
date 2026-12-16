"""M48: tests for the review page server. Run: <venv>/bin/python -m unittest tools/kit/flow/test_review_server.py"""
import json
import os
import sys
import tempfile
import threading
import unittest
import urllib.request

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import review_server  # noqa: E402


class ReviewServerTests(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp()
        self.server = review_server.make_server(0, self.dir, self.dir)
        threading.Thread(target=self.server.serve_forever, daemon=True).start()
        self.url = "http://127.0.0.1:%d" % self.server.server_address[1]

    def tearDown(self):
        self.server.shutdown()

    def post(self, body):
        req = urllib.request.Request(self.url + "/approvals", json.dumps(body).encode(), method="POST",
                                     headers={"Content-Type": "application/json"})
        return json.load(urllib.request.urlopen(req))

    def test_post_merges_codes(self):
        self.post({"M": {"status": "approved", "note": ""}})
        out = self.post({"C": {"status": "redo", "note": "chân trượt"}})
        saved = json.load(open(os.path.join(self.dir, "approvals.json")))
        self.assertEqual(saved, out)
        self.assertEqual(saved["M"]["status"], "approved")
        self.assertEqual(saved["C"], {"status": "redo", "note": "chân trượt"})

    def test_get_approvals_starts_empty(self):
        self.assertEqual(json.load(urllib.request.urlopen(self.url + "/approvals")), {})


if __name__ == "__main__":
    unittest.main()
