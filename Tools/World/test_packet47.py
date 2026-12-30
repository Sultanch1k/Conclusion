import unittest

import packet47 as p


class Capacity(unittest.TestCase):
    def test_layout(self):
        self.assertEqual((p.PREFIX, p.PERSON, p.BEAST, p.SMALL), (35, 27, 9, 8))
        self.assertEqual(p.snapshot(8, 9, [0, 1], 2, [True, False]), (362, 2))

    def test_mask(self):
        for wild, mask in [(0, 0), (1, 1), (8, 1), (9, 2), (255, 32)]:
            self.assertEqual(p.budget(8, wild, 2), 1132 - mask - 11*27)

    def test_stages(self):
        for n in [8, 16, 32, 64, 100, 150, 200]:
            size, sent = p.snapshot(n, 31, [0, 1], 2)
            self.assertEqual((size <= 1180, sent), (n <= 32, 2 if n <= 32 else 0))

    def test_reserve(self):
        self.assertEqual(p.budget(38, 31, 2), 21)
        self.assertEqual(p.budget(39, 31, 2), -6)
        self.assertEqual(p.budget(39, 31, 2, dedicated=False), 21)
        self.assertEqual(p.snapshot(38, 31, [0, 1], 2, [False]*31), (1139, 2))

    def test_family_inner_limit_is_not_message_limit(self):
        self.assertEqual(p.snapshot(8, 0, range(40), 2), (1199, 35))

    def test_admission(self):
        for seats in (8, 16, 200):
            self.assertTrue(p.admits(seats-1, seats))
            self.assertFalse(p.admits(seats, seats))

    def test_widths(self):
        for limit in (127, 254, 255):
            self.assertEqual(p.checked(limit, limit), limit)
            with self.assertRaises(ValueError):
                p.checked(limit+1, limit)
        for args in [(256, 0, [], 0), (8, 256, [], 0), (8, 0, [255], 1)]:
            with self.assertRaises(ValueError):
                p.snapshot(*args)
