"""Offline 47B housing and spatial load scenarios, no network traffic."""

from collections import Counter
from math import ceil
from layout47 import layout, P, REGIONS, TRIAL


class Register:
    def __init__(self, world):
        self.lots = {p["id"]: p for p in world["plots"] if p["kind"] in P["yardTypes"]}
        self.inns = {p["id"] for p in world["plots"] if p["kind"] == "inn"}
        self.rooms = {}
        self.owners = {}
        self.waiting = {r: [] for r in REGIONS}

    def arrive(self, guest, inn):
        if inn not in self.inns:
            raise ValueError(inn)
        return self.rooms.setdefault(guest, (inn, guest))

    def request(self, guest, region):
        if guest in self.owners.values() or any(
            guest in q for q in self.waiting.values()
        ):
            return
        for key, p in self.lots.items():
            if key not in self.owners and p["region"] == region:
                self.owners[key] = guest
                return
        self.waiting[region].append(guest)

    def sell(self, key, owner):
        if self.owners[key] != owner:
            raise ValueError(owner)
        queue = self.waiting[self.lots[key]["region"]]
        if queue:
            self.owners[key] = queue.pop(0)


def demand(world, online, want, skew=False):
    register = Register(world)
    total = ceil(200 / online * want)
    regions = list(REGIONS)
    for i in range(total):
        region = (
            regions[i % 5]
            if not skew
            else ("T" if i % 2 == 0 else regions[1 + (i // 2) % 4])
        )
        register.request(i, region)
    return sum(map(len, register.waiting.values()))


def load(world, points):
    # Exact co-location by technical sector, not a substitute for visibility.
    cell = world["side"] / TRIAL["cellsPerSide"]
    counts = Counter((p["x"] // cell, p["y"] // cell) for p in points)
    return max(counts.values()), sum(n * (n - 1) for n in counts.values())


if __name__ == "__main__":
    for size in (2000, 3000):
        w = layout(size)
        homes = [p for p in w["plots"] if p["kind"] in P["yardTypes"]]
        distributed = [
            p for r in REGIONS for p in [h for h in homes if h["region"] == r][:40]
        ]
        print(size, load(w, distributed), load(w, [w["zones"][13]] * 200))
        for online in TRIAL["onlineShare"]:
            print(
                online,
                [
                    (demand(w, online, f), demand(w, online, f, True))
                    for f in (0.25, 0.5, 0.75, 1)
                ],
            )
