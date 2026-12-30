"""47D: isolated offline export. Never runs the Unity scene builder."""

import math, json, argparse
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from terrain47 import masks, populate, ROOT

st = lambda a, b, t: (lambda q: q * q * (3 - 2 * q))(np.clip((t - a) / (b - a), 0, 1))


def tile(seed, cells, n=1024):
    gg = np.random.default_rng(seed)
    a = gg.random((cells, cells))
    u = (np.arange(n) + 0.5) / n * cells
    i = u.astype(int)
    t = u - i
    t = t * t * (3 - 2 * t)
    j = (i + 1) % cells
    r = a[:, i] * (1 - t) + a[:, j] * t
    return r[i] * (1 - t[:, None]) + r[j] * t[:, None]


C = lambda s: np.array([int(s[i : i + 2], 16) / 255 for i in (0, 2, 4)])
mix = lambda a, b, t: a * (1 - t[..., None]) + b * t[..., None]
full = lambda c: np.broadcast_to(C(c), (1024, 1024, 3))


def layers():
    n1, n2, n3, n4 = tile(1, 3), tile(2, 10), tile(3, 38), tile(4, 155)
    fine = (1 + 0.10 * (n3 - 0.5) + 0.10 * (n4 - 0.5))[..., None]
    grass = mix(
        mix(full("93A94E"), C("A9B45C"), st(0.35, 0.8, n1 * 0.6 + n2 * 0.4)),
        C("7E9644"),
        st(0.55, 0.85, n2 * 0.5 + n3 * 0.5) * 0.7,
    )
    yield "Meadow", grass * fine
    yield "Woods", mix(grass, C("6F8443"), np.full(n1.shape, 0.65)) * fine
    yield "Steppe", mix(
        mix(full("B4AC5E"), C("C2B46A"), st(0.35, 0.8, n1 * 0.5 + n2 * 0.5)),
        C("98A050"),
        st(0.5, 0.85, n2 * 0.4 + n3 * 0.6) * 0.8,
    ) * fine
    yield "Needles", mix(
        mix(full("7C7440"), C("8E7C4A"), st(0.3, 0.8, n2)),
        C("5F6E38"),
        st(0.5, 0.8, n3 * 0.6 + n2 * 0.4) * 0.8,
    ) * fine
    yield "Road", mix(
        mix(full("C39A62"), C("D3AD75"), st(0.3, 0.75, n2)),
        C("AD8552"),
        st(0.55, 0.9, n3) * 0.45,
    ) * (1 + 0.09 * (n4 - 0.5))[..., None]
    yield "Sand", mix(
        full("CDB57C"), C("B7A467"), st(0.4, 0.8, n2 * 0.6 + n3 * 0.4) * 0.7
    ) * (1 + 0.08 * (n4 - 0.5))[..., None]
    crack = np.abs(tile(8, 9) - 0.5) * 2
    yield "Rock", mix(
        mix(full("9C978E"), C("B0AA9E"), st(0.3, 0.8, n2)),
        C("7F7A72"),
        st(0.10, 0.0, crack) * st(0.45, 0.7, n2) * 0.45,
    ) * (1 + 0.16 * (n3 - 0.5) + 0.08 * (n4 - 0.5))[..., None]
    yield "Glade", mix(
        mix(full("A2B457"), C("B6BE66"), st(0.35, 0.8, n1 * 0.6 + n2 * 0.4)),
        C("8AA24A"),
        st(0.55, 0.85, n3) * 0.6,
    ) * fine


def view(path, eye, to, TOP, COL, trees, FULL, w=1280, h=720, wide=66.0, tall=1.7):
    ex, ez = eye
    dx, dz = to[0] - ex, to[1] - ez
    k = math.hypot(dx, dz)
    dx, dz = dx / k, dz / k
    ey = (
        TOP[int((ez / FULL + 0.5) * len(TOP)), int((ex / FULL + 0.5) * len(TOP))] + tall
    )
    zoom = w / 2 / math.tan(math.radians(wide / 2))
    mid = h * 0.46
    fog = C("D6E2E4")
    n = len(TOP)
    y = np.arange(h)[:, None]
    img = fog + (C("86B3D3") - fog) * st(mid, 0, y.astype(float))[..., None] * np.ones(
        (1, w, 1)
    )
    u = (np.arange(w) + 0.5 - w / 2) / zoom
    grey = lambda d: 1 - math.exp(-((max(0, d - 40) / 420) ** 1.1))
    steps = [1.0]
    while steps[-1] < 620:
        steps.append(steps[-1] * 1.004 + 0.05)
    items = []
    for t, (kind, x, z, ty, size, r) in enumerate(trees):
        d = (x - ex) * dx + (z - ez) * dz
        s = (x - ex) * dz - (z - ez) * dx
        if 2.5 < d < 600 and abs(s) < d * w / 2 / zoom + 5:
            items.append((d, s, kind, ty, size, t))
    items.sort(reverse=True)
    i = 0
    tint = {
        0: "4C6B42",
        1: "557548",
        2: "6E8A42",
        3: "86A04E",
        4: "9DB463",
        5: "748F48",
        6: "9A968C",
        7: "7A5B38",
        8: "A3A299",
    }
    TALL = {0: 9.5, 1: 7.5, 2: 8.5, 3: 8.0, 4: 8.5, 5: 1.4, 6: 1.1, 7: 0.5, 8: 0.5}

    def sprite(d, s, kind, ty, size, t):
        kind = int(kind)
        tall_ = TALL[kind] * size
        k = zoom / d
        cx = w / 2 + s * k
        foot = mid + (ey - ty) * k
        H_ = tall_ * k
        W_ = (
            H_
            * {
                0: 0.42,
                1: 0.5,
                2: 0.8,
                3: 0.72,
                4: 0.5,
                5: 1.3,
                6: 1.5,
                7: 1.0,
                8: 1.6,
            }[kind]
            / 2
        )
        x0, x1 = max(0, int(cx - W_) - 1), min(w, int(cx + W_) + 2)
        y0, y1 = max(0, int(foot - H_) - 1), min(h, int(foot) + 2)
        if x0 >= x1 or y0 >= y1:
            return
        X = (np.arange(x0, x1) + 0.5 - cx) / max(W_, 0.5)
        Y = (foot - np.arange(y0, y1) - 0.5)[:, None] / max(H_, 0.5)
        part = img[y0:y1, x0:x1]
        c = C(tint[kind]) * (0.9 + 0.2 * (t * 7919 % 97) / 97)
        g = grey(d)
        if kind < 5:
            trunk = (np.abs(X) < 0.09) & (Y > 0) & (Y < 0.4)
            part[trunk] = (C("D8D4C8") if kind == 4 else C("6B4E33")) * (
                1 - g
            ) + fog * g
        on = (
            (Y > 0.12)
            & (Y < 1)
            & (np.abs(X) < (1 - Y) * 1.05 * (0.72 + 0.28 * np.mod(-Y * 4, 1)))
            if kind < 2
            else (
                X**2 + ((Y - 0.64) / 0.37) ** 2
                < 1 + 0.12 * np.sin(X * 9 + t) * np.sin(Y * 23)
                if kind < 5
                else (X**2 + ((Y - 0.3) / 0.68) ** 2 < 1) & (Y > 0)
            )
        )
        light = (1 + 0.20 * (Y - 0.55) - 0.16 * X)[..., None] * np.ones(on.shape + (1,))
        part[on] = (np.clip(c * light, 0, 1) * (1 - g) + fog * g)[on]

    for d in reversed(steps):
        while i < len(items) and items[i][0] >= d:
            sprite(*items[i])
            i += 1
        X, Z = ex + dx * d + dz * u * d, ez + dz * d - dx * u * d
        a, b = ((X + FULL / 2) / FULL * n).astype(int), (
            (Z + FULL / 2) / FULL * n
        ).astype(int)
        ok = (a >= 0) & (a < n) & (b >= 0) & (b < n)
        a, b = np.clip(a, 0, n - 1), np.clip(b, 0, n - 1)
        line = np.where(ok, mid + (ey - TOP[b, a]) * zoom / d, h + 1)
        g = grey(d)
        c = COL[b, a] * (1 - g) + fog * g
        lo = max(0, int(line.min()))
        hi = min(h, int(line.max() + zoom * 9 / d) + 4) if d > 3 else h
        if lo < h:
            on = y[lo:hi] >= line
            img[lo:hi][on] = np.broadcast_to(c, (max(hi - lo, 0), w, 3))[on]
    Image.fromarray(np.clip(img * 255, 0, 255).astype("uint8")).save(path)


def generate(out, seed):
    out.mkdir(parents=True, exist_ok=True)
    w = json.loads((ROOT / "out47/2000/layout.json").read_text(encoding="utf8"))
    m = masks(w)
    h, bank, forest, paved, own, _ = m
    world, trees = populate(w, m, out, np.random.default_rng(seed))
    np.rint((h[::-1] + 4) * 65535 / 32).astype("<u2").tofile(out / "height.raw")
    textures = []
    world["layers"] = []
    for name, data in layers():
        world["layers"].append(name)
        tile_img = np.clip(data * 255, 0, 255).astype("uint8")
        textures.append(tile_img)
        Image.fromarray(tile_img).save(out / f"layer_{name}.png")
    Image.fromarray(np.concatenate(textures[::-1])).save(out / "Layers.png")
    (out / "world.json").write_text(
        json.dumps(world, ensure_ascii=False), encoding="utf8"
    )
    index = np.select(
        [bank < 2, paved, own, forest > 0, h > 10, np.arange(2049)[:, None] > 1450],
        [5, 4, 7, 1, 6, 2],
        0,
    )
    for i in range(2):
        Image.fromarray(
            (index[:-1, :-1, None] == np.arange(i * 4, i * 4 + 4)).astype("uint8") * 255
        ).save(out / f"splat{i}.png")
    color = np.array(
        [
            C(c)
            for c in [
                "92aa54",
                "487749",
                "baae69",
                "967742",
                "d3ae76",
                "c6ba91",
                "918773",
                "b4be68",
            ]
        ]
    )[index]
    color *= np.clip(1 + 0.35 * np.gradient(h, axis=1), 0.7, 1.2)[..., None]
    color[h <= 0] = C("498baa")
    color[(h <= 0) & paved] = C("aa825a")
    image = Image.fromarray((color[:-1, :-1] * 255).astype("uint8"))
    image.resize((1024, 1024)).save(out / "preview.png")
    draw = ImageDraw.Draw(image)
    font = ImageFont.truetype("DejaVuSans-Bold.ttf", 22)
    for z in w["zones"]:
        draw.text(
            (z["x"] * 1.024, z["y"] * 1.024),
            z["name"],
            font=font,
            fill="white",
            stroke_width=2,
            stroke_fill="#363f2d",
            anchor="mm",
        )
    image.save(out / "map.png")
    for i, (eye, to) in enumerate(
        [
            ((-800, 800), (-680, 890)),
            ((-300, 500), (-400, 500)),
            ((0, 400), (0, 0)),
            ((555, -400), (610, -450)),
            ((300, -800), (400, -730)),
        ],
        1,
    ):
        view(
            out / f"view{i}.png",
            eye,
            to,
            np.maximum(h[::-1], 0),
            color[::-1],
            trees,
            w["side"],
        )


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=ROOT / "out47")
    parser.add_argument("--seed", type=int, default=47)
    args = parser.parse_args()
    generate(args.out, args.seed)
