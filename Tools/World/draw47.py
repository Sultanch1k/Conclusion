from PIL import Image, ImageDraw, ImageFont
from functools import lru_cache


@lru_cache(None)
def font(n):
    return ImageFont.truetype("DejaVuSans-Bold.ttf", n)


def draw(w, path):
    ink = "#243336"
    paper = "#fff5db"
    palette = dict(
        N="#dad8c2",
        T="#b2cfde",
        C="#ecc1ac",
        H="#b2d5b4",
        K="#edd396",
        S="#96cfc6",
        D="#cbbcd6",
        F="#fff1c6",
    )
    img = Image.new("RGB", (2048, 2048), ink)
    d = ImageDraw.Draw(img)

    def text(x, y, s, n=20, col=ink):
        d.text((x, y), s, font=font(n), anchor="mm", fill=col)

    text(
        1024,
        48,
        f'ЗЕМЛІ • 1648     /     {w["side"]//1000} × {w["side"]//1000} км     /     ЕСКІЗ 47B     ↑ Пн',
        34,
        paper,
    )
    scale = 1800 / w["side"]

    def xy(x, y):
        return 124 + x * scale, 96 + y * scale

    pts = [xy(z["x"], z["y"]) for z in w["zones"]]
    for (x, y), k in zip(pts, w["control"]):
        d.rectangle((x - 180, y - 180, x + 180, y + 180), palette[k], outline="#9f957b")
    for r in w["rivers"]:
        ends = [
            xy(r["at"], v) if not r["axis"] else xy(v, r["at"])
            for v in (r["start"], r["end"])
        ]
        d.line(ends, "#367a96", int(scale * (40 if r["id"] == "Дніпро" else 16)))
    for edge in w["roads"]:
        a, b = [pts[edge[i]] for i in ("a", "b")]
        d.line(
            (a, b), "#8d4323" if edge["trunk"] else "#996e51", 9 if edge["trunk"] else 4
        )
        x, y = [(u + v) / 2 for u, v in zip(a, b)]
        for stop in edge["stops"]:
            u, v = xy(stop["x"], stop["y"])
            d.ellipse((u - 5, v - 5, u + 5, v + 5), paper, ink)
        if edge["crossing"]:
            d.ellipse((x - 14, y - 14, x + 14, y + 14), paper, ink, 2)
            text(x, y, dict(ferry="П", bridge="М", ford="Б")[edge["crossing"]], 17)
    for p in w["plots"]:
        x, y = xy(p["x"], p["y"])
        a = p["width"] * scale / 2
        d.line((pts[p["zone"]], (pts[p["zone"]][0], xy(0, p["lane"])[1])), "#996e51", 3)
        d.line(
            (pts[p["zone"]][0], xy(0, p["lane"])[1], x, xy(0, p["lane"])[1]),
            "#a28b73",
            2,
        )
        color = {
            "inn": "#d22a45",
            "field": "#e3ae32",
            "common": "#e3ae32",
            "station": "#283989",
            "apartments": "#245373",
        }.get(
            p["kind"],
            (
                "#fffbef"
                if p["kind"] in ("cottage", "townhouse", "farmstead", "manor")
                else "#734370"
            ),
        )
        d.rectangle((x - a, y - a, x + a, y + a), color, ink)
    for z, (x, y) in zip(w["zones"], pts):
        d.ellipse((x - 6, y - 6, x + 6, y + 6), ink)
        for offset, label, n in [(-142, z["name"], 23), (142, z["day"], 19)]:
            a = font(n).getlength(label) / 2 + 9
            d.rounded_rectangle(
                (x - a, y + offset - 17, x + a, y + offset + 17), 7, paper
            )
            text(x, y + offset, label, n)
        if z["id"] in (0, 5, 6, 8, 9, 13, 16, 17, 20, 21, 24, 4):
            text(x, y - 55, z["night"], 17)
            text(x, y + 55, "→ " + w["zones"][z["delivery"][-1]]["name"], 17)
    for i, (c, title) in enumerate(
        zip(
            palette,
            [
                "Нічия",
                "Московія",
                "Корона",
                "Військо",
                "Крим",
                "Січ",
                "Спірна",
                "Вільна",
            ],
        )
    ):
        x = 210 + i * 230
        d.rectangle((x - 96, 1920, x + 96, 1958), palette[c])
        text(x, 1939, title, 19)
    text(
        1024,
        1986,
        "М  міст    Б  брід    П  пором     •     Дніпро праворуч     •     червоні — заїзди, фіолетові — заклади, золоті — поля, білі — двори",
        20,
        paper,
    )
    text(
        1024,
        2022,
        "Залізо → лісорубам    •    Борошно → пекарям    •    Дошки → човнярам    •    Сіль → рибалкам    •    Коні → візникам",
        21,
        paper,
    )
    img.save(path)
