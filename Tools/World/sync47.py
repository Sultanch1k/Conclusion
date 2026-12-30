"""Offline, independent latest-value samples. No sockets or changes to protocol 37."""

from collections import Counter, defaultdict
from math import ceil, dist
from random import Random
from packet47 import PACKET, RESERVE, POSE, PLAN

RECORD = POSE + 2
COUNT = (PACKET - RESERVE) // RECORD
MS = 50


def select(observer, positions, rooms, mode):
    return [
        i
        for i, pos in enumerate(positions)
        if rooms[i] == rooms[observer]
        and (mode == "full" or dist(pos, positions[observer]) <= 115)
    ]


class Stream:
    def __init__(self):
        self.sent = {}
        self.received = {}
        self.entered = {}
        self.wait = 0
        self.rejected = 0

    def tick(self, visible, high, t, mode):
        active = set(visible)
        for i in self.entered.keys() - active:
            del self.entered[i]
            self.received.pop(i, None)
            self.sent.pop(i, None)
        for i in visible:
            self.entered.setdefault(i, t)
        if mode == "priority":
            # Bounded bias: a fresh high priority record cannot starve old ones.
            visible = sorted(
                visible, key=lambda i: self.sent.get(i, -10) - (2 if i in high else 0)
            )[: COUNT * 4]
        for i in visible:
            self.wait = max(self.wait, t - self.sent.get(i, self.entered[i]))
            self.sent[i] = t
        return [visible[k : k + COUNT] for k in range(0, len(visible), COUNT)]

    def apply(self, stamp, records):
        for i in records:
            if (
                i in self.entered
                and stamp >= self.entered[i]
                and stamp > self.received.get(i, -1)
            ):
                self.received[i] = stamp
            else:
                self.rejected += 1


def simulate(n, scene, mode, ticks=80, seed=47):
    if not 1 <= n <= 200:
        raise ValueError(n)
    rng = Random(seed)
    positions = [
        (
            ((i % 20) * 95, (i // 20) * 95)
            if scene == "spread"
            else (i % 4, 0) if scene == "gate" else (0, 0)
        )
        for i in range(n)
    ] * 3
    rooms = [None] * len(positions)
    stream = Stream()
    queue = defaultdict(list)
    ages = Counter()
    stats = Counter(lost=0, duplicates=0)
    worst = defaultdict(int)
    for t in range(ticks):
        if t == ticks // 2 and scene == "spread":
            positions[1] = (9999, 0)
        if t == ticks * 3 // 4 and scene == "spread":
            positions[1] = (1, 0)
        visible = select(0, positions, rooms, mode)
        high = set(range(n)) if scene == "gate" else {0, n, 2 * n}
        for packet in stream.tick(visible, high, t, mode):
            length = RESERVE + RECORD * len(packet)
            if length > PACKET:
                raise ValueError(length)
            stats["bytes"] += length
            if rng.random() < 0.02:
                stats["lost"] += 1
                continue
            queue[t + 1 + 2 * (rng.random() < 0.05)].append((t, packet))
            if rng.random() < 0.03:
                stats["duplicates"] += 1
                queue[t + 2].append((t, packet))
        for stamp, records in queue.pop(t, []):
            stream.apply(stamp, records)
        for i in visible:
            age = t - stream.received.get(i, stream.entered[i])
            worst[i] = max(worst[i], age * MS)
            if t >= ticks // 4:
                ages[age * MS] += 1
    stats["B/s"] = round(stats.pop("bytes") * 1000 / (ticks * MS))
    stats["p95_ms"] = sorted(ages.elements())[ceil(0.95 * ages.total()) - 1]
    stats["max_ms"] = max(worst.values())
    stats["wait_ms"] = stream.wait * MS
    stats["stale_records"] = stream.rejected
    stats["missing"] = len(stream.entered.keys() - stream.received.keys())
    return dict(stats), dict(worst)


if __name__ == "__main__":
    for n in PLAN["trial"]["stages"]:
        for scene in ("spread", "market", "gate"):
            for mode in ("full", "spatial", "priority"):
                print(n, scene, mode, simulate(n, scene, mode)[0])
