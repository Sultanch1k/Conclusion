"""Geometry in layout metres, NW origin. Export only uses centred x,z."""

import json
import struct
from collections import defaultdict
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from layout47 import P

ROOT = Path(__file__).parent
KINDS = [
    "Fir_A",
    "Fir_B",
    "Tree_Oak",
    "Tree_Linden",
    "Tree_Birch",
    "Bush",
    "Outcrop",
    "Stump",
    "RiverStone",
]
SIDES = dict(T="Tsar", C="Crown", H="Host", K="Khan", S="Free")


def masks(w):
    length = w["side"]
    step = length // 5
    y, x = np.ogrid[:2049, :2049]
    x = x.astype("f") * length / 2048
    y = y.astype("f") * length / 2048
    dx = np.abs(x % step - step / 2)
    dy = np.abs(y % step - step / 2)
    road = np.minimum(
        np.maximum(dx, np.maximum(step / 2 - y, y - length + step / 2)),
        np.maximum(dy, np.maximum(step / 2 - x, x - length + step / 2)),
    )
    bank = np.full(road.shape, length, dtype="f")
    for r in w["rivers"]:
        u, v = (y, x) if r["axis"] else (x, y)
        bend = 22 * np.cos(v * np.pi / step) ** 2 * np.sin(v / 79)
        bank = np.minimum(
            bank,
            np.maximum(
                abs(u - r["at"] - bend) - (20 if r["id"] == "Дніпро" else 8),
                np.maximum(r["start"] - v, v - r["end"]),
            ),
        )
    lakes = []
    for i in (6, 9, 16, 21):
        a, b = (i % 5 + 0.25) * step, (i // 5 + 0.25) * step
        lakes.append((a, b))
        bank = np.minimum(bank, np.hypot(x - a, (y - b) * 1.3) - 62)
    blocks = Image.new("L", road.shape)
    lanes = blocks.copy()
    bd = ImageDraw.Draw(blocks)
    ld = ImageDraw.Draw(lanes)
    for p in w["plots"]:
        z = w["zones"][p["zone"]]
        a, b = p["x"], p["y"]
        d = p["width"] / 2
        bd.rectangle(
            tuple(round(t * 2048 / length) for t in (a - d, b - d, a + d, b + d)), 1
        )
        ld.line(
            [
                (round(u * 2048 / length), round(v * 2048 / length))
                for u, v in [(a, p["lane"]), (z["x"], p["lane"]), (z["x"], z["y"])]
            ],
            1,
            4,
        )
    own = np.asarray(blocks) > 0
    paved = (road <= 4) | (np.asarray(lanes) > 0)
    flat = np.clip((np.maximum(dx, dy) - 136) / 40, 0, 1) * np.clip(
        (road - 7) / 40, 0, 1
    )
    relief = flat * (6 + 2 * np.sin(x / 27 + y / 32) + 3 * np.cos(x / 52 - y / 44))
    h = np.minimum(
        2 + relief, 2 + np.minimum(bank, 0) * 0.8 + np.maximum(bank, 0) * 0.42
    ).clip(-3, 25)
    if np.any(own & (paved | (h != 2))):
        raise ValueError("plot collision")
    woods = np.zeros_like(h)
    for i in (0, 4, 5, 16):
        z = w["zones"][i]
        woods += np.hypot(x - z["x"], y - z["y"]) < step * 0.43 + 20 * np.sin(
            x / 27 + y / 17
        )
    return h, bank, woods, paved, own, lakes


def populate(w, m, out, rng):
    h, bank, forest, paved, own, lakes = m
    length = w["side"]
    half = length / 2
    catalog = json.loads((ROOT / "catalog47.json").read_text())
    places = defaultdict(list)
    types = (
        P["yardTypes"]
        + ["apartments", "inn"]
        + P["businessesPerRegion"]
        + ["station", "field", "common"]
    )
    localized = dict(
        zip(
            types,
            [k for group in list(catalog.values())[:3] for k in group],
            strict=True,
        )
    )
    lots = []
    fields = []
    for p in w["plots"]:
        a, b = p["x"], p["y"]
        places[localized[p["kind"]]].append((a, b, p["id"]))
        size = p["width"] / 2
        lot = dict(name=p["id"], x=a - half, z=half - b, hx=size, hz=size)
        if p["kind"] in P["yardTypes"]:
            gate = half - b + np.sign(b - p["lane"]) * size
            lots.append(
                dict(
                    **lot,
                    gateX=a - half,
                    gateZ=float(gate),
                    inX=a - half,
                    inZ=half - p["lane"],
                    side=SIDES[p["region"]],
                    crown=p["region"] == "C",
                )
            )
        elif p["kind"] in ("field", "common"):
            fields.append(dict(**lot, north=True))
    for e in w["roads"]:
        if e["crossing"]:
            a, b = (w["zones"][e[k]] for k in ("a", "b"))
            key = {"bridge": "Міст", "ford": "Брід", "ferry": "Пором"}[e["crossing"]]
            places[key].append(((a["x"] + b["x"]) / 2, (a["y"] + b["y"]) / 2, e["id"]))
    places["Озеро"] = [(a, b, "") for a, b in lakes]
    for i in range(64):
        places["Сектор завантаження"].append(
            ((i % 8 + 0.5) * length / 8, (i // 8 + 0.5) * length / 8, "")
        )
    dry = (bank > 4) & ~paved & ~own
    dry[:5] = dry[-5:] = False
    dry[:, :5] = dry[:, -5:] = False

    def pool(mask, stride=4):
        pixels = np.argwhere(mask[:-1:stride, :-1:stride]) * stride
        rng.shuffle(pixels)
        return iter(pixels)

    dense = pool(dry & (forest > 0), 3)
    openland = pool(dry & (forest == 0))
    shore = pool((bank > 0) & (bank <= 4) & ~paved, 2)
    reserved = {(a, b) for points in places.values() for a, b, _ in points}
    occupied = set()
    trees = []
    index = [[] for _ in range(64)]
    sites = []
    beasts = []
    with (out / "placements.jsonl").open("w", encoding="utf8", newline="\n") as f:
        for g, group in enumerate(catalog.values(), 1):
            for t, (kind, n) in enumerate(group.items(), 1):
                for j in range(n):
                    key = f"G{g:02}-T{t:02}-{j+1:05}"
                    ref = ""
                    if kind in places:
                        a, b, ref = places[kind][j]
                    else:
                        candidate = (
                            shore
                            if kind
                            in ("Група очерету", "Річковий камінь", "Рибне місце")
                            else dense if g == 9 and t < 6 and j % 2 == 0 else openland
                        )
                        while True:
                            v, u = next(candidate)
                            a, b = round(float(u) * length / 2048, 3), round(
                                float(v) * length / 2048, 3
                            )
                            if (a, b) not in occupied and (a, b) not in reserved:
                                break
                    if (a, b) in occupied:
                        raise ValueError(key)
                    occupied.add((a, b))
                    sector = int(b * 8 / length) * 8 + int(a * 8 / length)
                    zone = int(b * 5 / length) * 5 + int(a * 5 / length)
                    x, z = a - half, half - b
                    index[sector].append(f.tell())
                    f.write(
                        json.dumps(
                            [key, kind, sector, zone, x, z, ref], ensure_ascii=False
                        )
                        + "\n"
                    )
                    if g == 9 and t <= 6 or g == 8 and t >= 12:
                        k = (
                            t - 1
                            if g == 9
                            else {"Валун": 6, "Пень": 7, "Річковий камінь": 8}[kind]
                        )
                        trees.append(
                            (
                                k,
                                x,
                                z,
                                h[round(b * 2048 / length), round(a * 2048 / length)],
                                rng.uniform(0.75, 1.2),
                                rng.uniform(0, 6.28),
                            )
                        )
                    if g == 10:
                        sites.append(dict(name=key, kind=kind, x=x, z=z))
                    if g == 12:
                        beasts.append(dict(breed=t - 1, x=x, z=z, group=j))
    (out / "sectors.json").write_text(json.dumps(index))
    grass = np.where(dry, 1 + 2 * forest, 0).astype("uint8")
    with (out / "woods.bytes").open("wb") as f:
        f.write(struct.pack("<4sIIf", b"WOOD", len(trees), length, length))
        for k, x, z, y, s, r in trees:
            f.write(struct.pack("<Bfffff", k, x, y, z, s, r))
        f.write(
            Image.fromarray(grass[::-1])
            .resize((length, length), Image.Resampling.NEAREST)
            .tobytes()
        )

    def cross(name):
        x, y, _ = places[name][0]
        return dict(x=x - half, z=half - y)

    world = dict(
        half=half,
        rim=0,
        low=-4,
        high=28,
        water=0,
        heightSize=2049,
        paintSize=2048,
        kinds=KINDS,
        lands=lots,
        fields=fields,
        beasts=beasts,
        sites=sites,
        bridge=cross("Міст"),
        ford=cross("Брід"),
        lake=dict(x=lakes[0][0] - half, z=half - lakes[0][1], rx=62, rz=48),
        river=[
            dict(
                x=round(
                    float(
                        0.3 * length
                        + 22 * np.cos(v * np.pi * 5 / length) ** 2 * np.sin(v / 79)
                    ),
                    3,
                ),
                z=half - v,
                half=20,
            )
            for v in range(0, length + 1, 10)
        ],
        blocks=[],
        wide=[],
        oldSites=0,
        oldBeasts=0,
        roads=w["roads"],
        zones=w["zones"],
    )
    return world, trees
