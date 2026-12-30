"""Block 48, stage A: python plan48.py   (numpy and shapely) writes map48.json from places48.py and land48.py.
Roads look for the easy way over the relief, homesteads stand along the streets, fields and woods take the ground that is left."""
import heapq
import json
import math
import os

import numpy as np
import shapely
from shapely import affinity
from shapely.geometry import LineString, Point, Polygon
from shapely.ops import unary_union
from shapely.prepared import prep

from land48 import HALF, HILLS, KURGANS, LAKES, RAPIDS, RIVERS, SWAMPS, blob, coast, even, far, length, noise, relief, smooth
from places48 import PLACES, STOPS, VILLAGES

HERE = os.path.dirname(os.path.abspath(__file__))
rng = np.random.default_rng(1648)
WIDE = {'main': 3.6, 'road': 2.4, 'path': 1.2, 'lane': 1.8}  # half widths
# name, kind, what it runs through. 'bridge@Межова:x,z' is a crossing near that point, '>x,z' leaves the map.
ROADS = [
    ('Королівський шлях', 'main', ['>-1000,40', 'dvir', 'mostyshche', 'bridge@Межова:-380,52', 'bayrak', 'krynychne', 'oak', 'yarmarok', 'bridge', 'bridge@Дніпро:402,66', 'proskuriv']),
    ('Путивльський шлях', 'main', ['>-215,1000', 'lisova', 'trakt', 'putyvl', 'mohylka', 'sosnovy', 'pasika', 'krynychne', 'mill', 'ford@Межова:-75,-254', 'brid', 'well', 'orkapy']),
    ('Соляний шлях', 'main', ['orkapy', 'prymorsky', 'soliani', 'zastava', 'bridge@Межова:330,-414', 'pereviz', 'korchma', 'yarmarok']),
    ('Дорога на Січ', 'road', ['pereviz', 'ferry@Дніпро:491,-290', 'sich', 'bridge@Козацький рукав:704,-385', 'stan']),
    ('До Путивльського перевозу', 'road', ['putyvl', 'pereprava', 'ferry@Дніпро:284,672', 'bereh', 'rudnia']),
    ('Рудна дорога', 'road', ['bereh', 'zarichna', 'rudnia', 'bridge@Рудний струмок:590,640', 'oremill', 'luky']),
    ('Східна дорога', 'road', ['luky', 'verba', 'proskuriv', 'plavni', 'khutory', 'stan', 'ruiny', 'lower', 'ferry@Дніпро:496,-712', 'chumak', 'soliani']),
    ('На схід', 'road', ['khutory', '>1000,-240']),
    ('Панська дорога', 'road', ['mostyshche', 'lany', 'vilshanka', 'dvir']),
    ('Бортницька стежка', 'path', ['dvir', 'dalniy', 'glade', 'mostyshche']),
    ('Смолярська стежка', 'path', ['dalniy', 'tar', 'ford@Чорний струмок:-700,730', 'chorny']),
    ('Дубова дорога', 'road', ['chorny', 'trakt']),
    ('Озерна дорога', 'road', ['trakt', 'chapel', 'ozero', 'bayrak']),
    ('Рибна стежка', 'path', ['ozero', 'sosnovy']),
    ('Кам’яна дорога', 'road', ['sosnovy', 'lysa', 'oak']),
    ('Балкова дорога', 'path', ['mill', 'balka', 'korchma']),
    ('Прикордонна стежка', 'path', ['lany', 'stone', 'mohyla', 'pole']),
    ('Мисливська стежка', 'path', ['lany', 'hunters', 'brid']),
    ('Коноплянська стежка', 'path', ['hunters', 'pole', 'aul']),
    ('Степова дорога', 'road', ['aul', 'orkapy']),
    ('Чумацький об’їзд', 'path', ['chumak', 'zastava']),
]
YARDS = {  # homesteads of 18 m and of 26 m: 40 and 18 in every country
    'dvir': (10, 4), 'mostyshche': (14, 2), 'lany': (4, 6), 'vilshanka': (12, 6),
    'putyvl': (14, 4), 'trakt': (8, 4), 'lisova': (10, 5), 'zarichna': (8, 5),
    'krynychne': (14, 4), 'bayrak': (10, 4), 'proskuriv': (8, 6), 'sosnovy': (8, 4),
    'orkapy': (14, 4), 'aul': (8, 5), 'prymorsky': (10, 4), 'soliani': (8, 5),
    'sich': (14, 2), 'khutory': (6, 8), 'plavni': (10, 4), 'stan': (10, 4)}
WOODS = [  # name, blobs (x, z, rx, rz), trees, glades
    ('Чорний ліс', [(-560, 850, 210, 110), (-380, 880, 130, 90), (-440, 770, 120, 60)], 'дуб, ялина', [(-505, 885, 30, 20), (-395, 830, 24, 18)]),
    ('Московська пуща', [(-20, 930, 190, 66), (150, 860, 110, 90), (90, 790, 60, 55)], 'ялина, сосна', [(110, 900, 26, 18)]),
    ('Дальній бір', [(-810, 430, 150, 130), (-800, 590, 130, 95), (-650, 480, 90, 100), (-900, 300, 80, 80)], 'липа, сосна', [(-845, 480, 28, 22), (-690, 540, 24, 18)]),
    ('Сосновий бір', [(-90, 440, 100, 75), (55, 400, 90, 80), (-150, 340, 90, 55), (-10, 320, 100, 40)], 'сосна', [(48, 430, 22, 16)]),
    ('Мисливський ліс', [(-420, -400, 140, 110), (-270, -350, 90, 75), (-520, -330, 80, 80), (-350, -500, 100, 60)], 'дуб, береза', [(-460, -440, 30, 20), (-290, -415, 24, 18)]),
    ('Рудний ліс', [(660, 850, 110, 80), (520, 900, 90, 50), (720, 640, 90, 60)], 'береза, ялина', [(650, 875, 22, 16)]),
    ('Березовий гай', [(780, 440, 70, 50), (860, 330, 60, 70)], 'береза', []),
    ('Лоза й верби', [(590, -200, 70, 26), (650, -470, 45, 26), (240, -335, 80, 20), (380, 280, 26, 60)], 'верба', []),
]
SOWN = {'C': ['жито', 'пшениця', 'жито', 'сад', 'пар'], 'T': ['жито', 'льон', 'капуста', 'сінокіс'],
        'H': ['пшениця', 'гречка', 'сад', 'баштан', 'сінокіс'], 'K': ['баштан', 'випас', 'виноград', 'випас'],
        'S': ['випас', 'просо', 'город', 'випас'], 'N': ['сінокіс'], 'D': ['сінокіс'], 'F': ['вигін', 'город', 'сад']}

spots = {k: (v[2], v[3]) for k, v in (PLACES | VILLAGES).items()} | {k: (v[1], v[2]) for k, v in STOPS.items()}
radius = {k: v[4] for k, v in PLACES.items()} | {k: 13 for k in VILLAGES} | {k: 6 for k in STOPS}
side = {k: v[1] for k, v in (PLACES | VILLAGES).items()}
rivers = {k: smooth(v[2]) for k, v in RIVERS.items()}
sea = coast()
lakes = {k: blob(*v) for k, v in LAKES.items()}
swamps = {k: blob(*v, rough=.22) for k, v in SWAMPS.items()}
wet = unary_union([LineString(p).buffer(RIVERS[k][0]) for k, p in rivers.items()]
                  + [Polygon(v).buffer(0) for v in lakes.values()] + [Polygon(sea).buffer(0)])
marsh = unary_union([Polygon(v).buffer(0) for v in swamps.values()])

# ---------------------------------------------------------------- roads
STEP = 5.
N = int(2*HALF/STEP)+1
axis = np.linspace(-HALF, HALF, N)
X, Z = np.meshgrid(axis, axis)
valley = shapely.distance(wet, shapely.points(X, Z))
H = relief(X, Z, valley)
closed = valley < 11
ground = (1+1.1*(noise(X, Z, 21, 150)+1)+6*shapely.contains_xy(marsh.buffer(8), X, Z)
          + 1.5*np.clip((26-valley)/26, 0, 1))
trod = np.ones(X.shape)
MOVES = [(a, b, math.hypot(a, b)) for a in range(-3, 4) for b in range(-3, 4) if math.gcd(a, b) == 1]


def cell(p):
    return int(round((p[1]+HALF)/STEP)), int(round((p[0]+HALF)/STEP))


def way(a, b, keep):
    """A*: slopes and marsh are dear, a trodden road is cheap."""
    start, goal = cell(a), cell(b)
    best, back, heap, done = {start: 0.}, {}, [(0., start)], set()
    while heap:
        _, c = heapq.heappop(heap)
        if c == goal:
            break
        if c in done:
            continue
        done.add(c)
        for dj, di, d in MOVES:
            q = (c[0]+dj, c[1]+di)
            if not (0 <= q[0] < N and 0 <= q[1] < N) or q in done:
                continue
            if (closed[q] or keep[q]) and min(math.dist(q, start), math.dist(q, goal)) > 4.5:
                continue
            slope = abs(H[q]-H[c])/(d*STEP)
            cost = best[c]+d*ground[q]*trod[q]*(1+(slope/.07)**2)
            if cost < best.get(q, 1e18):
                best[q], back[q] = cost, c
                heapq.heappush(heap, (cost+.55*math.dist(q, goal), q))
    if goal != start and goal not in back:
        raise ValueError('no way %s %s' % (a, b))
    path = [goal]
    while path[-1] != start:
        path.append(back[path[-1]])
    p = np.array([(axis[i], axis[j]) for j, i in path[::-1]])
    p[0], p[-1] = a, b
    p = even(p, 5.)
    for _ in range(14):
        p[1:-1] = .25*p[:-2]+.5*p[1:-1]+.25*p[2:]
    d = p[-1]-p[0]
    long = np.hypot(*d)
    if long > 90:  # flat open ground gives a ruler line, people and carts never do
        n = np.array([-d[1], d[0]])/long
        if np.abs((p-p[0])@n).max() < 6:
            t = np.linspace(0, 1, len(p))
            s = 1 if int(abs(a[0])+abs(b[1])) % 2 else -1
            p = p+np.outer(s*long*(.05*np.sin(math.pi*t)+.022*np.sin(2*math.pi*t)), n)
    return p


def crossing(text):
    kind, rest = text.split('@')
    name, at = rest.split(':')
    at, line = np.array([float(v) for v in at.split(',')]), rivers[name]
    i = int(np.clip(np.argmin(np.hypot(*(line-at).T)), 1, len(line)-2))
    t = line[i+1]-line[i-1]
    t /= np.hypot(*t)
    return kind, name, line[i], np.array([-t[1], t[0]]), RIVERS[name][0]+11


roads, crossings = [], []


def add(name, kind, a, b, pts, water=None):
    p = np.asarray(pts)
    roads.append(dict(name=name, kind=kind, half=WIDE[kind], a=a, b=b, cross=water,
                      points=[[round(float(x), 1), round(float(z), 1)] for x, z in p]))
    if kind != 'lane':
        j = np.clip(np.rint((p+HALF)/STEP).astype(int), 0, N-1)
        trod[j[:, 1], j[:, 0]] = .55


def lay_roads():
    exits = 0
    for name, kind, through in ROADS:
        here = gate = None
        for item in through:
            if '@' in item:
                gate = item
                continue
            key = item
            if item[0] == '>':
                exits += 1
                key = 'exit%d' % exits
                spots[key], radius[key] = tuple(float(v) for v in item[1:].split(',')), 4
            if here:
                keep = np.zeros(X.shape, bool)
                for k, (x, z) in spots.items():
                    if k not in (here, key):
                        keep |= np.hypot(X-x, Z-z) < radius[k]*.7
                a, b = np.array(spots[here]), np.array(spots[key])
                if gate:
                    how, water, mid, n, reach = crossing(gate)
                    s = 1 if (a-mid)@n > 0 else -1
                    p, q = mid+s*n*reach, mid-s*n*reach
                    add(name, kind, here, key, np.vstack([way(a, p, keep), even(np.array([p, q]), 6.)[1:-1], way(q, b, keep)]), water)
                    crossings.append(dict(kind=how, water=water, road=name, x=round(float(mid[0]), 1), z=round(float(mid[1]), 1),
                                          turn=round(math.degrees(math.atan2(n[0], n[1])) % 180, 1), length=round(2*reach-14, 1)))
                    gate = None
                else:
                    add(name, kind, here, key, way(a, b, keep))
            here = key


lay_roads()

# ---------------------------------------------------------------- streets and homesteads
squares = {k: Polygon(blob(*spots[k], radius[k], radius[k]*rng.uniform(.8, .95), 300+i, .07, 28)).buffer(0) for i, k in enumerate(side)}
squares |= {k: Point(spots[k]).buffer(6) for k in STOPS}
plots, shapes = [], []


def lanes(key, many, reach):
    """Side streets leave the square where no road does yet and bend one way."""
    c, made = np.array(spots[key]), 0
    network = unary_union([LineString(r['points']) for r in roads]).difference(squares[key].buffer(20))
    busy = []
    for r in roads:
        if key in (r['a'], r['b']):
            p = r['points'] if r['a'] == key else r['points'][::-1]
            d = np.array(p[min(len(p)-1, 12)])-c
            busy.append(math.atan2(d[1], d[0]))
    for _ in range(80):
        if made == many:
            return
        off = lambda t: min([abs((t-b+math.pi) % (2*math.pi)-math.pi) for b in busy] or [9])
        turn = t = max(rng.uniform(-math.pi, math.pi, 12), key=off)
        bend, p = rng.choice([-1, 1])*rng.uniform(.5, .95), [c]
        for _ in range(int(reach/9)):
            p.append(p[-1]+9*np.array([math.cos(t), math.sin(t)]))
            t += bend*9/reach*rng.uniform(.6, 1.5)
        while len(p) > 2 and (LineString(p).intersects(no_street) or np.abs(p[-1]).max() > 955):
            p.pop()
        line = LineString(p)
        if line.length < 60 or any(line.distance(squares[k]) < 4 for k in squares if k != key):
            continue
        if line.difference(squares[key].buffer(22)).distance(network) < 30:
            continue
        add('Вулиця', 'lane', key, None, even(np.array(line.coords), 6.))
        busy.append(turn)
        made += 1


no_street = unary_union([wet, marsh]).buffer(16)
for key in YARDS:
    lanes(key, 3 if radius[key] >= 28 else 2, 150 if sum(YARDS[key]) > 14 else 125)
paved = unary_union([LineString(r['points']).buffer(r['half']+1.5) for r in roads])
stay = prep(unary_union([paved, wet.buffer(9), marsh.buffer(4)]+[s.buffer(3) for s in squares.values()]))


def settle(key, count, size, room):
    c, found = np.array(spots[key]), []
    for r in roads:
        p = even(np.array(r['points']), 2.)
        for i in range(3, len(p)-3):
            if math.dist(p[i], c) > 250:
                continue
            t = p[min(i+4, len(p)-1)]-p[max(i-4, 0)]
            t /= np.hypot(*t)
            for s in (-1, 1):
                found.append((math.dist(p[i], c)*(1.25 if r['kind'] == 'main' else 1)+rng.uniform(0, 26), len(found), p[i], np.array([-t[1], t[0]])*s, r['half']))
    for _, _, p, n, half in sorted(found, key=lambda f: f[:2]):
        if not count:
            return
        mid = p+n*(half+rng.uniform(3, 7.5)+size/2)
        turn = math.atan2(n[1], n[0])+rng.normal(0, .06)
        s = size/2
        shape = affinity.translate(affinity.rotate(Polygon([(-s, -s), (s, -s), (s, s), (-s, s)]), turn, origin=(0, 0), use_radians=True), *mid)
        if stay.intersects(shape) or np.abs(mid).max() > 965 or any(shape.distance(o) < room for o in shapes):
            continue
        door = mid-np.array([math.cos(turn), math.sin(turn)])*s
        shapes.append(shape)
        count -= 1
        plots.append(dict(id='%s-%02d' % (key, 1+sum(q['village'] == key for q in plots)), village=key, side=side[key], size=size,
                          x=round(float(mid[0]), 2), z=round(float(mid[1]), 2),
                          turn=round(math.degrees(math.atan2(door[0]-mid[0], door[1]-mid[1])) % 360, 1), gate=[round(float(v), 2) for v in door]))
    if count:
        print('NO ROOM', key, size, count)


for key, (small, big) in YARDS.items():
    settle(key, big, 26, 4.)
    settle(key, small, 18, 3.)

# ---------------------------------------------------------------- fields, then woods on the ground that is left
homes, square = unary_union(shapes), unary_union(list(squares.values()))
taken = unary_union([homes.buffer(3), paved.buffer(2), square.buffer(4), wet.buffer(8), marsh.buffer(2)])
glades = {n: [Polygon(blob(*g, 700+i, .2)).buffer(0) for i, g in enumerate(gl)] for n, _, _, gl in WOODS}
rough = {n: unary_union([Polygon(blob(*b, 500+7*i+len(n), .2)).buffer(0) for i, b in enumerate(bl)]) for n, bl, _, _ in WOODS}
allwood = unary_union(list(rough.values()))
taken = unary_union([taken, allwood.buffer(4)]+[Point(k).buffer(17) for k in KURGANS])


def parts(g, least):
    return [q for q in (g.geoms if hasattr(g, 'geoms') else [g]) if q.geom_type == 'Polygon' and q.area >= least]


def ring(c):
    return [[round(x, 1), round(z, 1)] for x, z in list(c.coords)[:-1]]


fields = []


def sow():
    """The emptiest lived-in ground first, each field along its nearest road."""
    global taken
    near = {k: spots[k] for k in list(YARDS)+['yarmarok', 'luky', 'ozero']}
    gx, gz = [v.ravel() for v in np.meshgrid(np.arange(-980, 981, 20.), np.arange(-920, 981, 20.))]
    grid = shapely.points(gx, gz)
    dist = np.stack([np.hypot(gx-x, gz-z) for x, z in near.values()])
    who, lived = np.array(list(near))[dist.argmin(0)], dist.min(0) < 270
    gap = shapely.distance(unary_union([homes, square, wet, marsh, allwood]), grid)
    tight, dead = shapely.distance(taken, grid), np.zeros(len(gx), bool)
    lines = [np.array(r['points']) for r in roads]
    while True:
        score = np.where(lived & ~dead & (gap > 26) & (tight > 14), gap, -1)
        i = int(score.argmax())
        if score[i] < 0:
            return
        dead[i], key, at = True, who[i], np.array([gx[i], gz[i]])
        line = min(lines, key=lambda q: np.hypot(*(q-at).T).min())
        j = int(np.argmin(np.hypot(*(line-at).T)))
        t = line[min(j+2, len(line)-1)]-line[max(j-2, 0)]
        a, big = math.atan2(t[1], t[0])+rng.normal(0, .12), rng.uniform(.8, 1.25)
        w, d = rng.uniform(38, 58)*big, rng.uniform(26, 40)*big
        q = np.array([(-w, -d), (0, -d), (w, -d), (w, 0), (w, d), (0, d), (-w, d), (-w, 0)])*rng.uniform(.86, 1.1, (8, 2))
        shape = affinity.translate(affinity.rotate(Polygon(q), a, origin=(0, 0), use_radians=True), *at)
        shape = shape.intersection(shapely.box(-990, -990, 990, 990)).difference(taken.buffer(1)).buffer(-5).buffer(4)
        for g in parts(shape, 500):
            solid = Polygon(g.simplify(.7).exterior)
            fields.append(dict(kind=str(rng.choice(SOWN[side[key]])), village=str(key), turn=round(math.degrees(a) % 180, 1), points=ring(solid.exterior)))
            taken = taken.union(solid.buffer(3))
            gap = np.minimum(gap, shapely.distance(solid, grid))
            tight = np.minimum(tight, shapely.distance(solid.buffer(3), grid))


sow()
woods, done = [], Polygon()
sown = unary_union([Polygon(f['points']).buffer(5) for f in fields])
for name, _, trees, _ in WOODS:
    free = rough[name].intersection(shapely.box(-998, -998, 998, 998)).difference(unary_union(
        [homes.buffer(8), paved.buffer(2.5), square.buffer(10), wet.buffer(4), marsh.buffer(1), sown, done.buffer(12)]+glades[name]))
    got = [g.simplify(.8) for g in parts(free.buffer(-4).buffer(3), 350)]
    done = unary_union(got+[done])
    woods.append(dict(name=name, trees=trees, glades=[[round(g.centroid.x, 1), round(g.centroid.y, 1)] for g in glades[name]],
                      parts=[dict(outer=ring(g.exterior), holes=[ring(h) for h in g.interiors]) for g in got]))

pairs = lambda v: np.round(v, 1).tolist()
out = dict(
    note='Block 48 stage A [ПРОПОЗИЦІЯ]. Metres, x east, z north. turn is degrees from north to the east, a homestead looks there.',
    half=HALF, walk=4., sea=pairs(sea),
    rivers=[dict(name=k, half=RIVERS[k][0], into=RIVERS[k][1], points=pairs(v)) for k, v in rivers.items()],
    lakes=[dict(name=k, points=pairs(v)) for k, v in lakes.items()], swamps=[dict(name=k, points=pairs(v)) for k, v in swamps.items()],
    kurgans=[list(k) for k in KURGANS], rapids=[list(k) for k in RAPIDS],
    hills=[dict(x=x, z=z, r=r, up=u) for x, z, r, u in HILLS],
    places=[dict(id=k, name=v[0], side=v[1], x=v[2], z=v[3], r=v[4], kind=v[5], why=v[6], day=v[7], together=v[8], gives=v[9], needs=v[10], square=ring(squares[k].exterior)) for k, v in PLACES.items()],
    villages=[dict(id=k, name=v[0], side=v[1], x=v[2], z=v[3], r=13, why=v[4], square=ring(squares[k].exterior)) for k, v in VILLAGES.items()],
    stops=[dict(id=k, name=v[0], x=v[1], z=v[2], r=6, why=v[3]) for k, v in STOPS.items()],
    exits=[dict(id=k, x=v[0], z=v[1]) for k, v in spots.items() if k.startswith('exit')],
    roads=roads, crossings=crossings, plots=plots, fields=fields, woods=woods)


def dump(v):
    if isinstance(v, list) and v and isinstance(v[0], dict):
        return '[\n'+',\n'.join(json.dumps(i, ensure_ascii=False) for i in v)+'\n]'
    return json.dumps(v, ensure_ascii=False)


with open(os.path.join(HERE, 'map48.json'), 'w', encoding='utf-8', newline='\n') as f:
    f.write('{\n'+',\n'.join(json.dumps(k)+': '+dump(v) for k, v in out.items())+'\n}\n')
print(len(roads), 'roads', len(plots), 'homesteads', len(fields), 'fields', len(crossings), 'crossings')
for r in roads:
    if r['kind'] != 'lane' and length(r['points']) > 350:
        print('long', r['a'], r['b'], round(length(r['points'])))
