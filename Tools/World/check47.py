import json
import struct
from collections import Counter
from pathlib import Path
import numpy as np
from PIL import Image
from terrain47 import ROOT, masks


def require(result, label):
    if not result:
        raise ValueError(label)


def check(out):
    w = json.loads((ROOT / "out47/2000/layout.json").read_text())
    world = json.loads((out / "world.json").read_text())
    require(len(world["lands"]) == 290, "yards")
    expected = Counter(
        {
            k: n
            for group in json.loads((ROOT / "catalog47.json").read_text()).values()
            for k, n in group.items()
        }
    )
    positions = set()
    seen = set()
    actual = Counter()
    with (out / "placements.jsonl").open("rb") as f:
        for sector, offsets in enumerate(
            json.loads((out / "sectors.json").read_text())
        ):
            for offset in offsets:
                f.seek(offset)
                key, kind, s, z, x, y, ref = json.loads(f.readline())
                require(
                    s == sector == int((1000 - y) // 250) * 8 + int((x + 1000) // 250),
                    "sector",
                )
                require(
                    z == int((1000 - y) // 400) * 5 + int((x + 1000) // 400), "zone"
                )
                require(key not in seen and (x, y) not in positions, "duplicate")
                positions.add((x, y))
                seen.add(key)
                actual[kind] += 1
    require(actual == expected, "inventory")
    wood = (out / "woods.bytes").read_bytes()
    require(len(wood) >= 16, "truncated WOOD header")
    require(
        struct.unpack_from("<4sIIf", wood) == (b"WOOD", 77000, 2000, 2000.0)
        and len(wood) == 16 + 21 * 77000 + 4000000,
        "woods",
    )
    h = (
        np.fromfile(out / "height.raw", "<u2").reshape(2049, 2049)[::-1].astype(float)
        * 32
        / 65535
        - 4
    )
    original, bank, forest, paved, own, lakes = masks(w)
    require(abs(h - original).max() < 0.0003, "height")
    require(np.all(h[own] > 0) and not np.any(own & paved), "lots")
    require(np.max(abs(h[paved & (bank >= 0)] - 2)) < 0.001, "roads")
    for e in w["roads"]:
        a, b = [w["zones"][e[k]] for k in ("a", "b")]
        line = [
            np.rint(np.linspace(a[k], b[k], 801) * 1.024).astype(int)
            for k in ("y", "x")
        ]
        require(
            np.all(paved[tuple(line)])
            and bool(np.any(h[tuple(line)] < 0)) == bool(e["crossing"]),
            e["id"],
        )
    for lot in world["lands"]:
        require(
            paved[
                round((1000 - lot["inZ"]) * 1.024), round((lot["inX"] + 1000) * 1.024)
            ],
            lot["name"],
        )
    total = sum(np.array(Image.open(out / f"splat{i}.png")).sum(2) for i in range(2))
    require(total.shape == (2048, 2048) and np.all(total == 255), "paint")
    for name in [
        "preview",
        "map",
        "Layers",
        *[f"view{i}" for i in range(1, 6)],
        *["layer_" + n for n in world["layers"]],
    ]:
        Image.open(out / (name + ".png")).verify()
    print("PASS", len(seen), "placements", len(actual), "types")
