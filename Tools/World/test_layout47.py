import unittest
from collections import Counter
from copy import deepcopy
from itertools import combinations
from math import dist
from layout47 import layout, inventory, REGIONS, route, metrics
from trial47 import Register, demand, load


class TestPlan(unittest.TestCase):
    def test_addresses(self):
        for size in (2000, 3000):
            w = layout(size)
            self.assertEqual(len({p["id"] for p in w["plots"]}), 490)
            self.assertEqual(len(set(w["apartments"])), 200)
            self.assertEqual(len(w["control"]), 25)
            for r in REGIONS:
                self.assertEqual(
                    Counter(p["kind"] for p in w["plots"] if p["region"] == r),
                    dict(inventory()),
                )
                self.assertTrue(
                    all(
                        w["control"][p["zone"]] == r
                        for p in w["plots"]
                        if p["region"] == r
                    )
                )
            self.assertGreater(metrics(w)["usable"], metrics(w)["reserved"])

    def test_clearance(self):
        for size in (2000, 3000):
            w = layout(size)
            for a, b in combinations(w["plots"], 2):
                self.assertGreater(
                    max(abs(a[k] - b[k]) for k in "xy"), (a["width"] + b["width"]) / 2
                )
            for p in w["plots"]:
                z = w["zones"][p["zone"]]
                for k in "xy":
                    delta = abs(p[k] - z[k])
                    self.assertGreater(delta, p["width"] / 2 + 4)
                    self.assertLess(delta + p["width"] / 2, size / 10 - 20)
                for lane in w["plots"]:
                    if p["zone"] == lane["zone"]:
                        self.assertGreater(
                            abs(p["y"] - lane["lane"]), p["width"] / 2 + 2
                        )

    def test_routes(self):
        for size in (2000, 3000):
            w = layout(size)
            roads = w["roads"]
            self.assertEqual(
                Counter(e["crossing"] for e in roads if e["crossing"]),
                dict(bridge=12, ford=6, ferry=4),
            )
            for a, b in combinations(range(25), 2):
                route(roads, a, b)
            for e in roads:
                detour = route(roads, e["a"], e["b"], e["id"])
                self.assertEqual(len(detour), 4)
                chain = [w["zones"][e["a"]], *e["stops"], w["zones"][e["b"]]]
                for a, b in zip(chain, chain[1:]):
                    self.assertLessEqual(
                        dist((a["x"], a["y"]), (b["x"], b["y"])), 150.01
                    )

    def test_return_and_transfer(self):
        for size in (2000, 3000):
            w = layout(size)
            reg = Register(w)
            for i in range(200):
                reg.arrive(i, "T-inn-0")
            self.assertEqual(len(set(reg.rooms.values())), 200)
            for i, p in enumerate(reg.lots.values()):
                reg.request(i, p["region"])
            self.assertEqual(len(reg.owners), 290)
            original = deepcopy((w["plots"], reg.owners))
            w["control"][2] = "K"
            reg.request(300, "T")
            self.assertEqual((w["plots"], reg.owners), original)
            key = next(iter(reg.owners))
            reg.sell(key, 0)
            self.assertEqual(reg.owners[key], 300)
            self.assertEqual(reg.arrive(0, "T-inn-0"), ("T-inn-0", 0))
            reg.request(0, "T")
            self.assertEqual(reg.waiting["T"], [0])
            self.assertEqual(len(reg.owners), 290)

    def test_demand(self):
        w = layout(2000)
        self.assertEqual([demand(w, f, 1) for f in (1, 0.5, 0.25)], [0, 110, 510])
        self.assertEqual(demand(w, 1, 1, True), 42)
        self.assertEqual(load(w, [w["zones"][13]] * 200), (200, 39800))
