import unittest
from sync47 import COUNT, PACKET, RESERVE, RECORD, Stream, select, simulate


class Sync(unittest.TestCase):
    def test_rooms(self):
        for n in (2, 200):
            for mode in ("full", "spatial", "priority"):
                for i in range(n):
                    self.assertEqual(select(i, [(1, 1)] * n, list(range(n)), mode), [i])

    def test_leave_and_late(self):
        s = Stream()
        s.tick([1], set(), 1, "full")
        s.apply(1, [1])
        s.tick([], set(), 2, "full")
        self.assertFalse(s.received)
        s.tick([1], set(), 3, "full")
        s.apply(1, [1])
        self.assertFalse(s.received)
        s.apply(5, [1])
        s.apply(4, [1])
        s.apply(5, [1])
        self.assertEqual(s.received, {1: 5})

    def test_reconnect(self):
        for s in [Stream() for _ in range(20)]:
            for t in range(30, 42):
                for p in s.tick(range(600), set(range(200)), t, "priority"):
                    self.assertLessEqual(len(p) * RECORD + RESERVE, PACKET)
                    if t != 31:
                        s.apply(t, p)
            self.assertEqual(len(s.received), 600)
        with self.assertRaises(ValueError):
            simulate(201, "gate", "full")

    def test_load(self):
        self.assertGreater((COUNT + 1) * RECORD + RESERVE, PACKET)
        for scene in ("market", "gate", "spread"):
            stats, age = simulate(200, scene, "priority", ticks=500)
            self.assertEqual(stats["missing"], 0)
            self.assertLessEqual(stats["wait_ms"], 400)
            self.assertLess(max(age.values()), 1000)
            self.assertGreater(stats["lost"], 0)
            self.assertGreater(stats["duplicates"], 0)
