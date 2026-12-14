"""M48: tests for the loop finder. Run: <venv>/bin/python -m unittest tools/kit/flow/test_process_walk_videos.py"""
import os
import sys
import unittest

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from process_walk_videos import find_loop  # noqa: E402


class FindLoopTests(unittest.TestCase):
    def test_find_loop_finds_period(self):
        rng = np.random.default_rng(1)
        cycle = [rng.random((24, 24)) for _ in range(10)]
        frames = [cycle[i % 10] for i in range(30)]
        start, end, err = find_loop(frames, min_len=8, max_len=16)
        self.assertEqual(end - start, 10)
        self.assertLess(err, 1e-6)

    def test_find_loop_reports_error(self):
        rng = np.random.default_rng(2)
        frames = [rng.random((24, 24)) for _ in range(30)]
        start, end, err = find_loop(frames, min_len=8, max_len=16)
        self.assertTrue(8 <= end - start <= 16)
        self.assertGreater(err, 0)


if __name__ == "__main__":
    unittest.main()
