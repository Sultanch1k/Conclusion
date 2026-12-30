"""47B: schematic metres from NW; zone indices are independent of ownership."""

import json
from collections import Counter, deque
from math import ceil
from pathlib import Path
from statistics import median

ROOT = Path(__file__).parent
TRIAL = json.loads((ROOT / "plan47.json").read_text())["trial"]
P = TRIAL["property"]
# Name, day job, customer, night duty / contested interest.
PLACES = [
    ("Чорний ліс", "тесати дуб", 10, "стерегти лісосіку"),
    ("Путивльський тракт", "міняти коней", 2, "везти грамоти"),
    ("Путивль", "кувати сокири", 7, "скликати варту"),
    ("Північна переправа", "вантажити залізо", 2, "вести пором"),
    ("Стара рудня", "плавити руду", 3, "берегти вугілля"),
    ("Дальній бір", "качати мед", 11, "боронити пасіку"),
    ("Озеро", "ставити сіті", 11, "солити улов"),
    ("Сосновий бір", "пиляти дошки", 18, "вартувати склад"),
    ("Лиса Гірка", "тесати камінь", 17, "запалити сигнальний вогонь"),
    ("Березові луки", "косити сіно", 19, "зібрати табун"),
    ("Королівський двір", "складати привілеї", 11, "перевіряти печатки"),
    ("Мостище", "молоти збіжжя", 12, "стерегти митницю"),
    ("Криничне", "пекти хліб", 17, "збирати раду"),
    ("Ярмарок", "зважувати крам", 14, "розглядати спори"),
    ("Проскурівський хутір", "місити тісто", 13, "топити піч"),
    ("Панські лани", "жати зерно", 11, "возити снопи"),
    ("Мисливський двір", "вичиняти шкіру", 22, "перевіряти сильця"),
    ("Лозовий Брід", "лагодити переправу", 12, "змінювати заставу"),
    ("Січ", "коптити рибу", 13, "вести човни"),
    ("Січові хутори", "сідлати коней", 22, "супроводити валку"),
    ("Княжа могила", "промивати срібло", 10, "охороняти копальню"),
    ("Дике Поле", "вити линви", 18, "шукати загублений віз"),
    ("Ор-Капи", "споряджати валку", 11, "звітувати про мито"),
    ("Соляні ями", "вантажити сіль", 18, "стерегти криниці"),
    ("Руїни замку", "розбирати завали", 19, "попередити про напад"),
]
CONTROL = "NTTTNCHHDNCCHFHCDDSSNNKKN"
REGIONS = dict(
    T=(2, 1, 3), C=(11, 10, 15), H=(12, 7, 14), S=(18, 19, 19), K=(22, 23, 23)
)
TRUNKS = {
    "Королівський": [10, 11, 12, 13],
    "Путивльський": [2, 7, 12, 17, 22],
    "Соляний": [23, 18, 13],
}
# Axis, grid line, first and last segment, crossing types. Last branch encloses Sich.
WATER = [
    ("Межова", 0, 2, 0, "BFBFB"),
    ("Дніпро", 0, 4, 0, "PBPBP"),
    ("Сейм", 1, 1, 0, "FBBPF"),
    ("Степова", 1, 4, 0, "BFBBF"),
    ("Рукав", 0, 3, 3, "BB"),
]
CROSS = dict(B="bridge", F="ford", P="ferry")


def network(step):
    rivers, crossings = [], {}
    for name, axis, line, start, kinds in WATER:
        rivers.append(
            dict(
                id=name,
                axis=axis,
                at=line * step,
                start=start * step,
                end=(start + len(kinds)) * step,
            )
        )
        for i, code in enumerate(kinds, start):
            b = i * 5 + line if axis == 0 else line * 5 + i
            crossings[b - (1 if axis == 0 else 5), b] = CROSS[code]
    trunks = {
        tuple(sorted(e)): name
        for name, path in TRUNKS.items()
        for e in zip(path, path[1:])
    }
    roads = []
    for a in range(25):
        for b in (a + 1, a + 5):
            if b >= 25 or (b == a + 1 and b % 5 == 0):
                continue
            roads.append(
                dict(
                    id=f"r{a}-{b}",
                    a=a,
                    b=b,
                    crossing=crossings.get((a, b)),
                    trunk=trunks.get((a, b)),
                    stops=ceil(step / 150) - 1,
                )
            )
    return rivers, roads


def route(roads, source, target, closed=None):
    queue = deque([[source]])
    seen = {source}
    while queue:
        path = queue.popleft()
        if path[-1] == target:
            return path
        for road in roads:
            a, b = road["a"], road["b"]
            if road["id"] == closed or path[-1] not in (a, b):
                continue
            other = a + b - path[-1]
            if other not in seen:
                seen.add(other)
                queue.append(path + [other])
    raise ValueError((source, target, closed))


def inventory():
    for kind, n in zip(P["yardTypes"], P["normal"]):
        yield kind, n
    yield "apartments", P["apartmentsPerRegion"]
    yield "inn", P["innsPerRegion"]
    for kind in P["businessesPerRegion"] + ["station"]:
        yield kind, 1
    yield "field", TRIAL["extraPerRegion"]
    yield "common", P["commonFieldsPerRegion"]


def layout(side):
    step = side // 5
    rivers, roads = network(step)
    zones = [
        dict(
            id=i,
            name=name,
            x=(i % 5 + 0.5) * step,
            y=(i // 5 + 0.5) * step,
            day=day,
            night=night,
            delivery=route(roads, i, buyer),
        )
        for i, (name, day, buyer, night) in enumerate(PLACES)
    ]
    for edge in roads:
        a, b = (zones[edge[k]] for k in ("a", "b"))
        count = edge.pop("stops")
        edge["stops"] = []
        for i in range(1, count + 1):
            middle = 2 * i == count + 1
            use = (
                (edge["crossing"] or "dispatch")
                if middle
                else ("guard" if i == 1 else "rest")
            )
            point = {k: a[k] + (b[k] - a[k]) * i / (count + 1) for k in ("x", "y")}
            edge["stops"].append(dict(id=f"{edge['id']}/{i}", use=use, **point))
    plots, rooms = [], []
    used = Counter()
    # Fixed metre blocks; east-west lanes feed the north-south centre street.
    slots = [
        (sx * (22 + 32 * c), sy * (22 + 32 * r))
        for r in range(4)
        for c in range(4)
        for sx, sy in [(1, 1), (-1, -1), (1, -1), (-1, 1)]
    ]
    for region, (town, branch, farm) in REGIONS.items():
        for kind, n in inventory():
            for j in range(n):
                zone = town
                if kind in ("field", "farmstead"):
                    zone = farm if j % 2 else branch
                elif kind in ("cottage", "inn", "common", "apartments") and j % 2:
                    zone = branch
                elif kind in ("huntingLodge", "archeryRange", "smokehouse"):
                    zone = branch
                key = f"{region}-{kind}-{j}"
                dx, dy = slots[used[zone]]
                used[zone] += 1
                width = 26 if kind in ("field", "common", "manor", "farmstead") else 18
                plots.append(
                    dict(
                        id=key,
                        kind=kind,
                        region=region,
                        zone=zone,
                        width=width,
                        x=zones[zone]["x"] + dx,
                        y=zones[zone]["y"] + dy,
                        lane=zones[zone]["y"] + dy + (16 if dy < 0 else -16),
                    )
                )
                if kind == "apartments":
                    rooms.extend(
                        f"{key}/{unit}" for unit in range(P["unitsPerBuilding"])
                    )
    return dict(
        side=side,
        zones=zones,
        control=list(CONTROL),
        roads=roads,
        rivers=rivers,
        plots=plots,
        apartments=rooms,
    )


def metrics(world):
    step = world["side"] // 5
    plots = world["plots"]
    journeys = {i: route(world["roads"], i, 13) for i in range(25)}
    walks = []
    for p in plots:
        if p["kind"] in P["yardTypes"]:
            z = world["zones"][p["zone"]]
            walks.append(
                abs(z["x"] - p["x"])
                + abs(z["y"] - p["y"])
                + (len(journeys[z["id"]]) - 1) * step
            )
    # 2 m raster, exclude water and street reservations (including lanes).
    from PIL import Image, ImageDraw

    mask = Image.new("L", (world["side"] // 2,) * 2)
    d = ImageDraw.Draw(mask)

    def strip(a, b, w):
        d.line([tuple(int(q / 2) for q in pair) for pair in (a, b)], 255, w // 2)

    for r in world["rivers"]:
        a, b = [
            (r["at"], i)[:: 1 if not r["axis"] else -1] for i in (r["start"], r["end"])
        ]
        strip(a, b, 40 if r["id"] == "Дніпро" else 16)
    for edge in world["roads"]:
        a, b = (world["zones"][edge[k]] for k in ("a", "b"))
        strip((a["x"], a["y"]), (b["x"], b["y"]), 8)
    for p in plots:
        z = world["zones"][p["zone"]]
        strip((z["x"], z["y"]), (z["x"], p["lane"]), 8)
    for p in plots:
        strip((world["zones"][p["zone"]]["x"], p["lane"]), (p["x"], p["lane"]), 4)
    dry = mask.histogram()[0] * 4
    return dict(
        median=median(walks),
        p95=sorted(walks)[ceil(0.95 * len(walks)) - 1],
        usable=dry,
        reserved=sum(p["width"] ** 2 for p in plots),
        traffic=Counter(i for path in journeys.values() for i in path[1:-1]),
    )


if __name__ == "__main__":
    from draw47 import draw

    for size in [2000, TRIAL["sideMeters"]]:
        world = layout(size)
        out = ROOT / "out47" / str(size)
        out.mkdir(exist_ok=True, parents=True)
        (out / "layout.json").write_text(
            json.dumps(world, ensure_ascii=False), encoding="utf8"
        )
        draw(world, out / "map.png")
        print(size, metrics(world))
