"""M48: tests for the loop finder. Run: <venv>/bin/python -m unittest tools/kit/flow/test_process_walk_videos.py"""
import os
import sys
import unittest

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from process_walk_videos import find_loop, split_grid  # noqa: E402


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


class SplitGridTests(unittest.TestCase):
    def test_split_grid_reads_cells_in_order(self):
        # A 4x4 sheet whose cell k is filled with grey level k: cells come back left to right, top to bottom.
        sheet = np.zeros((80, 120, 3), np.float32)
        for k in range(16):
            r, c = divmod(k, 4)
            sheet[r * 20:(r + 1) * 20, c * 30:(c + 1) * 30] = k
        cells = split_grid(sheet, 4, 4)
        self.assertEqual(len(cells), 16)
        for k, cell in enumerate(cells):
            self.assertEqual(cell.shape[:2], (20, 30))
            self.assertTrue(np.all(cell == k), k)


if __name__ == "__main__":
    unittest.main()
