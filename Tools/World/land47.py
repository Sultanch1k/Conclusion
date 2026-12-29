"""The land of block 47: a new ground for the five countries, made from a clean sheet.
python land47.py     (numpy only, no Unity, nothing read from world.py)
Writes out47/: height.raw (R16), splat0.png, splat1.png, Layers.png, woods.bytes, world.json,
map.png (2048, the map the owner looks at), preview.png and five views view1..view5.png.
One unit is a metre, x to the east, z to the north, the middle of the land is the middle of the map.
Every coordinate, river, road and number here is its own: nothing comes from world.py,
base-world.json or the old tree numbers. Everything is [ПРОПОЗИЦІЯ] and is changed by numbers."""
import os, json, math, zlib, struct
import numpy as np

HERE = os.environ.get('WORLD_HERE') or os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('WORLD_OUT') or os.path.join(HERE, 'out47')
os.makedirs(OUT, exist_ok=True)
HALF, RIM = 400., 40.
FULL = 2 * (HALF + RIM)
HRES, SRES = 2049, 2048
LOW, HIGH = -4., 28.
WATER = -.28
rng = np.random.default_rng(1648)

# ------------------------------------------------------------------ the plan
# The five countries of Docs/WorldDesign.md, section 2. wood, hills, dry, marsh are 0..1.
COUNTRIES = {
 'Crown': dict(name='Річ Посполита', colour='8E3B2E', wood=.34, hills=1.00, dry=.10, marsh=.00),
 'Host':  dict(name='Військо',       colour='3F6B45', wood=.26, hills=.45,  dry=.35, marsh=.06),
 'Tsar':  dict(name='Московія',      colour='6B4A2C', wood=.66, hills=.55,  dry=.00, marsh=.38),
 'Khan':  dict(name='Крим',          colour='9A8A6E', wood=.04, hills=.20,  dry=.92, marsh=.00),
 'Sich':  dict(name='Січ',           colour='2E6E8E', wood=.14, hills=.10,  dry=.30, marsh=.30),
 'Free':  dict(name='вільна земля',  colour='B4893F', wood=.18, hills=.30,  dry=.55, marsh=.00),
 'None':  dict(name='нічия',         colour='7A7A6A', wood=.40, hills=.70,  dry=.45, marsh=.10),
}
# 25 zones: five rows from the north to the south, five columns from the west to the east.
# name, what the zone gives
ZONES = [
 ('Чорний ліс', 'дуб'), ('Путивльський тракт', 'дерево'), ('Путивль', 'престол, станція'),
 ('Північна переправа', 'лазня'), ('Стара рудня', 'залізо'),
 ('Дальній бір', 'мед'), ('Озеро', 'риба'), ('Сосновий бір', 'дерево'),
 ('Каменоломня й Лиса Гірка', 'камінь'), ('Березові луки', 'пасовища'),
 ('Королівський двір', 'престол'), ('Мостище', 'місто'), ('Криничне', 'слобода й табір'),
 ('Ярмарок', 'вільна земля'), ('Проскурівський хутір', 'зерно'),
 ('Панські лани', 'зерно'), ('Мисливський двір', 'дичина'), ('Лозовий Брід', 'застава'),
 ('Січ', 'престол, рибальство'), ('Січові хутори', 'коні'),
 ('Княжа могила', 'срібло'), ('Дике Поле', 'коноплі'), ('Ор-Капи', 'престол'),
 ('Соляні ями', 'сіль, селітра'), ('Руїни замку', 'мито'),
]
# who owns the zone: west is the Crown, middle the Host, north the Tsar, south the Khan, south-east the Sich
SIDE = [['None', 'Tsar', 'Tsar', 'Tsar', 'None'],
        ['Crown', 'Host', 'Host', 'None', 'None'],
        ['Crown', 'Crown', 'Host', 'Free', 'Host'],
        ['Crown', 'None', 'None', 'Sich', 'Sich'],
        ['None', 'None', 'Khan', 'Khan', 'None']]
NOTE = {'Каменоломня й Лиса Гірка': 'спірна', 'Мисливський двір': 'спірна', 'Лозовий Брід': 'спірна',
        'Ярмарок': 'вільна земля', 'Чорний ліс': 'нічия', 'Стара рудня': 'нічия', 'Дальній бір': 'Корона',
        'Березові луки': 'нічия', 'Княжа могила': 'нічия', 'Дике Поле': 'нічия', 'Руїни замку': 'нічия'}
# the small second place of every zone, so that no place stands more than 150 m from another
SAT = ['Сторожка', 'Корчма', 'Слобідка', 'Пором', 'Вуглярня',
       'Пасіка', 'Рибальський стан', 'Лісосіка', 'Лиса Гірка', 'Кошара',
       'Фільварок', 'Млин', 'Табір', 'Крамні ряди', 'Проскурня',
       'Гумно', 'Звіринець', 'Криниця', 'Плавні', 'Кінний завод',
       'Копальня', 'Конопляник', "Кав'ярня", 'Соляні озера', 'Митниця']
# the heart of a zone and its small place: the middle of the zone, moved by forty metres by a chessboard,
# so that the neighbours never lie further than 113 m apart. A few are moved by hand, away from water.
HEARTS = {
 'Путивль': ((0, 330), (60, 270)), 'Північна переправа': ((120, 280), (60, 220)),
 'Каменоломня й Лиса Гірка': ((130, 190), (95, 120)), 'Січ': ((215, -160), (150, -180)),
 'Соляні ями': ((120, -360), (140, -280)), 'Ярмарок': ((120, -40), (120, 40)),
 'Ор-Капи': ((0, -300), (40, -360)), 'Озеро': ((-110, 225), (-200, 120)),
 'Мисливський двір': ((-105, -125), (-200, -200)), 'Мостище': ((-200, -40), (-140, 40)),
 'Королівський двір': ((-280, 40), (-360, -40)), 'Криничне': ((40, 40), (-40, -40)),
 'Проскурівський хутір': ((360, 40), (280, -40)), 'Путивльський тракт': ((-200, 280), (-120, 360)),
 'Дальній бір': ((-360, 120), (-280, 200)), 'Чорний ліс': ((-280, 360), (-360, 280)),
 'Сосновий бір': ((-40, 120), (40, 200)), 'Березові луки': ((280, 120), (360, 200)),
 'Стара рудня': ((360, 360), (280, 280)), 'Панські лани': ((-360, -200), (-280, -120)),
 'Лозовий Брід': ((-55, -215), (40, -120)), 'Січові хутори': ((280, -200), (360, -120)),
 'Княжа могила': ((-280, -280), (-360, -360)), 'Дике Поле': ((-200, -360), (-120, -280)),
 'Руїни замку': ((360, -280), (280, -360)),
}
# the three great roads and the small ones: half width, points
ROADS = {
 'Королівський шлях': (1.8, [(-470, 10), (-400, 22), (-330, 38), (-280, 40), (-240, 5), (-200, -40),
   (-160, -34), (-130, -14), (-98, 0), (-70, 14), (-30, 28), (0, 32), (40, 40), (70, 26), (95, 0),
   (120, -40), (170, -32), (220, -8), (280, 14), (320, 28), (360, 40), (420, 52)]),
 'Путивльський шлях': (1.8, [(0, 470), (0, 410), (0, 354), (0, 330), (0, 306), (0, 260), (-8, 210),
   (-40, 120), (-20, 80), (40, 40), (20, -10), (-10, -80), (-25, -140), (-55, -215), (-10, -250),
   (0, -278), (0, -300), (0, -322), (0, -370), (0, -470)]),
 'Соляний шлях': (1.6, [(120, -360), (140, -330), (148, -290), (150, -250), (150, -200), (150, -160),
   (145, -120), (135, -80), (120, -40)]),
 'Дорога на Січ': (1.2, [(150, -160), (180, -160), (200, -160), (215, -160)]),
 'Північний тракт': (1.6, [(0, 330), (50, 340), (100, 332), (120, 300), (140, 285), (160, 300),
   (176, 320), (200, 332), (260, 326), (320, 320), (400, 330)]),
 'Східний шлях': (1.6, [(320, 320), (345, 265), (330, 200), (280, 120), (320, 60), (360, 40),
   (345, -30), (300, -120), (280, -200), (295, -255), (360, -280), (430, -300)]),
 'Західний шлях': (1.5, [(-300, 440), (-290, 380), (-280, 360), (-310, 270), (-360, 200), (-330, 120),
   (-280, 40), (-330, -50), (-360, -130), (-360, -200), (-330, -250), (-280, -280), (-320, -330),
   (-380, -370)]),
 'Озерний шлях': (1.4, [(40, 40), (-10, 90), (-40, 120), (-70, 160), (-90, 200), (-110, 225),
   (-150, 255), (-200, 280), (-230, 300), (-260, 330)]),
 'Дорога до каменоломні': (1.3, [(120, -40), (100, 40), (120, 90), (130, 150), (130, 190), (125, 240),
   (120, 265)]),
 'Соляна дорога': (1.5, [(0, -300), (60, -330), (120, -360), (200, -350), (280, -330), (360, -280)]),
 'Дорога до мисливців': (1.3, [(-360, -200), (-300, -180), (-240, -170), (-210, -166), (-179, -160),
   (-140, -140), (-105, -125), (-70, -160), (-55, -215)]),
 'Степовий шлях': (1.4, [(-55, -215), (-80, -260), (-120, -280), (-160, -320), (-200, -360),
   (-240, -330), (-280, -280)]),
}
# the great river Dnipro: north to south, with the width of every point. The Sich stands on its island.
RIVER = [(120, 470, 16), (140, 430, 16), (165, 390, 15), (180, 350, 14), (176, 320, 13), (168, 280, 14),
 (150, 240, 15), (165, 210, 17), (200, 180, 20), (208, 140, 22), (195, 100, 23), (180, 60, 24),
 (188, 20, 25), (196, -20, 26), (190, -60, 27), (178, -100, 29), (190, -130, 32), (215, -160, 30),
 (225, -195, 28), (215, -235, 26), (205, -275, 25), (210, -310, 24), (220, -350, 26), (210, -395, 24),
 (195, -430, 20), (185, -470, 18)]
ISLAND = (215., -160., 20.)
# the border with the Crown: a real little river, crossed by one bridge with a customs house
BORDER = [(-230, 470), (-245, 400), (-235, 330), (-250, 270), (-235, 210), (-200, 170), (-160, 120),
 (-140, 80), (-120, 30), (-100, -10), (-95, -60), (-120, -100), (-165, -140), (-200, -175),
 (-235, -215), (-245, -280), (-255, -340), (-245, -400), (-250, -470)]
# the willow brook of the south: it runs from the border river to the Dnipro through the outpost of Лозовий Брід
BROOK = [(-165, -150), (-130, -168), (-95, -180), (-60, -190), (-20, -198), (20, -204), (70, -210),
 (120, -206), (160, -200), (190, -196)]
LAKE = (-155., 190., 42., 28.)
SALT = [(95., -380., 16., 10.), (155., -395., 12., 8.)]
BRIDGE = (-98., 0.)
FORDS = [(-98., 0.), (-179., -160.), (-20., -198.), (172., 320.), (190., -160.), (200., -160.)]
# towns, courts and camps: name, middle, half sizes, gates, owner, houses
TOWNS = [
 dict(name='Путивль', at=(0, 330), hx=30, hz=24, gates=[(0, 306), (0, 354)], side='Tsar', wall=True,
      houses=[(-14, 340, 'S'), (14, 340, 'S'), (-14, 318, 'N'), (14, 318, 'N')]),
 dict(name='Ор-Капи', at=(0, -300), hx=30, hz=22, gates=[(0, -278), (0, -322)], side='Khan', wall=True,
      houses=[(-14, -290, 'N'), (14, -290, 'N'), (-14, -312, 'S'), (14, -312, 'S')]),
 dict(name='Мостище', at=(-200, -40), hx=26, hz=20, gates=[(-174, -40), (-226, -40)], side='Crown', wall=True,
      houses=[(-212, -32, 'E'), (-212, -50, 'E'), (-190, -32, 'E'), (-190, -50, 'E')]),
 dict(name='Січ', at=(215, -160), hx=15, hz=12, gates=[(200, -160)], side='Sich', wall=True,
      houses=[(210, -166, 'E'), (221, -155, 'E')]),
 dict(name='Королівський двір', at=(-280, 40), hx=30, hz=24, gates=[(-280, 16), (-280, 64)], side='Crown', wall=True,
      houses=[(-292, 50, 'S'), (-268, 30, 'N')]),
 dict(name='Криничне', at=(40, 40), hx=26, hz=22, gates=[], side='Host', wall=False,
      houses=[(30, 52, 'S'), (52, 30, 'W'), (28, 28, 'E'), (54, 52, 'W'), (40, 66, 'S')]),
]
# 14 places of business of the game, each by the road of its zone
FIRMS = [('Banya', 120, 265), ('YamTsar', 30, 300), ('YamCrown', -250, 70), ('YamHost', 65, 75),
 ('YamKhan', 30, -270), ('YamSich', 150, -230), ('Kavyarnia', 45, -330), ('Archery', -40, -320),
 ('Fence', -230, -20), ('Barber', -170, 0), ('Shynok', 145, -10), ('Smoke', 165, -215),
 ('Bakery', 340, 60), ('Hunters', -90, -140)]
# outposts: the outpost of Лозовий Брід, the customs at the ruins, the customs at the bridge
OUTPOSTS = [('Застава Лозовий Брід', -25, -190), ('Митниця в руїнах', 350, -275),
            ('Митниця на мості', -98, 12)]
# four plots for players by the city of every country
LANDS = [('Тернова', -235, 30), ('Острівна', -165, -100), ('Вільшана', -240, -105), ('Замостова', -150, 45),
 ('Городище', -55, 300), ('Підборна', 55, 295), ('Затинна', -50, 370), ('Кремінна', 55, 370),
 ('Кринична', 90, 110), ('Балчанська', -10, -50), ('Вербова', 85, -55), ('Дібрівна', -5, 150),
 ('Кермецька', -60, -270), ('Соляна', 60, -280), ('Курганна', -55, -350), ('Колодязна', 60, -355),
 ('Плавнева', 130, -135), ('Лугова', 130, -200), ("Кам'янська", 265, -140), ('Очеретяна', 275, -215)]
LANDS_HX, LANDS_HZ = 17., 15.
WHOSE = {'Тернова': 'Crown', 'Острівна': 'Crown', 'Вільшана': 'Crown', 'Замостова': 'Crown',
 'Городище': 'Tsar', 'Підборна': 'Tsar', 'Затинна': 'Tsar', 'Кремінна': 'Tsar',
 'Кринична': 'Host', 'Балчанська': 'Host', 'Вербова': 'Host', 'Дібрівна': 'Host',
 'Кермецька': 'Khan', 'Соляна': 'Khan', 'Курганна': 'Khan', 'Колодязна': 'Khan',
 'Плавнева': 'Sich', 'Лугова': 'Sich', "Кам'янська": 'Sich', 'Очеретяна': 'Sich'}
# work far from home: kind, how many, middle, radius
WORK = [('Timber', 8, (-280, 360), 40), ('Timber', 6, (-360, 120), 34), ('Timber', 6, (-40, 120), 34),
 ('Timber', 5, (320, 320), 30), ('Timber', 4, (280, 120), 24), ('Timber', 4, (-200, 280), 30),
 ('Timber', 3, (-260, 330), 22), ('Timber', 3, (360, 360), 24),
 ('Berry', 5, (-280, 360), 38), ('Berry', 4, (-360, 120), 30), ('Berry', 4, (-40, 120), 30),
 ('Berry', 3, (95, 120), 18), ('Berry', 3, (-200, 280), 26),
 ('Stone', 6, (130, 190), 24), ('Stone', 3, (-280, -280), 22), ('Stone', 3, (360, 360), 22),
 ('Ore', 5, (360, 360), 24), ('Ore', 4, (-280, -280), 22), ('Ore', 3, (130, 190), 20),
 ('Coal', 4, (360, 360), 22), ('Sulfur', 3, (120, -360), 22), ('Saltpeter', 4, (120, -360), 26),
 ('Snare', 4, (-200, -360), 30), ('Snare', 3, (-105, -125), 22), ('Snare', 3, (280, -200), 22),
 ('Snare', 3, (-280, -280), 22)]
BEASTS = [('Boar', 3, (-280, 360)), ('Boar', 3, (-360, 120)), ('Boar', 2, (-40, 120)),
 ('Boar', 2, (-105, -125)), ('Boar', 2, (-200, 280)), ('Wolf', 4, (-280, 360)),
 ('Wolf', 3, (-360, 120)), ('Wolf', 3, (320, 320)), ('Wolf', 3, (-200, -360)),
 ('Wolf', 3, (-280, -280)), ('Bear', 1, (-280, 360)), ('Bear', 1, (-360, 120)), ('Bear', 1, (-40, 120))]
KURGANS = [(-120, -280, 15, 4.2), (-200, -360, 14, 3.8), (-280, -280, 16, 4.4), (-60, -360, 14, 3.6),
 (60, -380, 15, 4.0), (-320, -320, 13, 3.4), (140, -300, 13, 3.6), (-160, -320, 12, 3.2)]
QUARRY = (130., 190.)

# ------------------------------------------------------------------ tools
st = lambda a, b, t: (lambda q: q * q * (3 - 2 * q))(np.clip((t - a) / (b - a), 0, 1))
def curve(p, step=2.):
    p = np.array(p, float); q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(q) - 2):
        a, b, c, d = q[i - 1:i + 3]; n = max(2, int(np.linalg.norm(c - b) / step))
        for t in np.arange(n) / n:
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [p[-1]])
class Noise:
    def __init__(s, seed, size):
        g = np.random.default_rng(seed); s.a = g.random((257, 257)); s.size = size
        s.a[-1] = s.a[0]; s.a[:, -1] = s.a[:, 0]
    def __call__(s, x, z):
        u = np.mod(x / s.size + 77.3, 256); v = np.mod(z / s.size + 31.7, 256)
        i, j = u.astype(int), v.astype(int); u, v = u - i, v - j
        u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v); a = s.a
        return (a[j, i] * (1 - u) + a[j, i + 1] * u) * (1 - v) + (a[j + 1, i] * (1 - u) + a[j + 1, i + 1] * u) * v
def fbm(seed, size, oct=3):
    n = [Noise(seed + i, size / 2 ** i) for i in range(oct)]; w = [.5 ** i for i in range(oct)]
    return lambda x, z: sum(a * b(x, z) for a, b in zip(w, n)) / sum(w)
WOOD, ROLL, KIND, FINE, DRY0, HILL = fbm(111, 62, 3), fbm(121, 46, 3), fbm(131, 85, 2), fbm(141, 5, 3), fbm(151, 48, 3), fbm(161, 120, 3)
def along(line, X, Z, reach=46.):
    """Distance to a line and the place on it, only near the line."""
    d = np.full(X.shape, 1e3); t = np.zeros(X.shape); flat = X.ndim == 1
    for i in range(len(line) - 1):
        a, b = line[i], line[i + 1]
        if flat:
            s = (np.abs(X - (a[0] + b[0]) / 2) < reach + 3) & (np.abs(Z - (a[1] + b[1]) / 2) < reach + 3); x, z = X[s], Z[s]
        else:
            c0, c1 = np.searchsorted(X[0], [min(a[0], b[0]) - reach, max(a[0], b[0]) + reach])
            r0, r1 = np.searchsorted(Z[:, 0], [min(a[1], b[1]) - reach, max(a[1], b[1]) + reach])
            s = np.s_[r0:r1, c0:c1]; x, z = X[s], Z[s]
        if x.size == 0: continue
        e = b - a; q = np.clip(((x - a[0]) * e[0] + (z - a[1]) * e[1]) / (e @ e), 0, 1)
        k = np.hypot(x - a[0] - q * e[0], z - a[1] - q * e[1]); near = k < d[s]
        w = d[s]; w[near] = k[near]; d[s] = w; w = t[s]; w[near] = (i + q[near]) / (len(line) - 1); t[s] = w
    return d, t
def inside(poly, X, Z):
    """Metres outside of a ring of points, less than nought within."""
    d = np.full(X.shape, 1e3); on = np.zeros(X.shape, bool)
    for (ax, az), (bx, bz) in zip(poly, poly[1:] + poly[:1]):
        ex, ez = bx - ax, bz - az; q = np.clip(((X - ax) * ex + (Z - az) * ez) / (ex * ex + ez * ez), 0, 1)
        d = np.minimum(d, np.hypot(X - ax - q * ex, Z - az - q * ez))
        on ^= ((az > Z) != (bz > Z)) & (X < (bx - ax) * (Z - az) / (bz - az + 1e-9) + ax)
    return np.where(on, -d, d)
boxed = lambda X, Z, x, z, hx, hz: np.hypot(np.maximum(np.abs(X - x) - hx, 0), np.maximum(np.abs(Z - z) - hz, 0)) + np.minimum(np.maximum(np.abs(X - x) - hx, np.abs(Z - z) - hz), 0)
def png(path, a):
    a = np.clip(a, 0, 255).astype(np.uint8); h, w, c = a.shape; raw = np.zeros((h, w * c + 1), np.uint8); raw[:, 1:] = a[::-1].reshape(h, -1)
    ch = lambda t, b: struct.pack('>I', len(b)) + t + b + struct.pack('>I', zlib.crc32(t + b))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, {3: 2, 4: 6, 1: 0}[c], 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw.tobytes(), 7)) + ch(b'IEND', b''))

# ------------------------------------------------------------------ the plan in arrays
rows = [ZONES[i * 5:i * 5 + 5] for i in range(5)]
SIDE_A = np.array(SIDE)
def table_of(key):
    return np.vectorize(lambda s: COUNTRIES[s][key])(SIDE_A)
P = {k: table_of(k) for k in ('wood', 'hills', 'dry', 'marsh')}
def zone_idx(X, Z):
    u = (np.asarray(X) + 40 * (FINE(X * .5, Z * .5) - .5) + HALF) / 160.
    v = (HALF - np.asarray(Z) + 40 * (FINE(X * .5 + 31, Z * .5) - .5)) / 160.
    return np.clip(v.astype(int), 0, 4), np.clip(u.astype(int), 0, 4)
def per_zone(table, X, Z):
    r, c = zone_idx(X, Z); return table[r, c]
RIV_P = curve([(x, z) for x, z, w in RIVER]); RIV_W = np.array([w for x, z, w in RIVER], float)
BORD_P = curve([(x, z) for x, z in BORDER]); BRK_P = curve([(x, z) for x, z in BROOK])
ROADS_P = {n: (w, curve(p)) for n, (w, p) in ROADS.items()}
def riv_half(t):
    return np.interp(t, np.linspace(0, 1, len(RIV_W)), RIV_W)
# every named place: name, x, z, radius, what it is
PLACES = []
for i, (name, res) in enumerate(ZONES):
    hx, hz = HEARTS[name][0]; sx, sz = HEARTS[name][1]
    PLACES.append(dict(name=name, x=hx, z=hz, r=10., kind='zone', res=res, side=SIDE[i // 5][i % 5]))
    PLACES.append(dict(name=SAT[i], x=sx, z=sz, r=6., kind='sat', res='', side=SIDE[i // 5][i % 5]))
for n, x, z in FIRMS: PLACES.append(dict(name=n, x=x, z=z, r=6., kind='firm', res='', side=''))
for n, x, z in OUTPOSTS: PLACES.append(dict(name=n, x=x, z=z, r=8., kind='outpost', res='', side=''))
for T in TOWNS:
    PLACES.append(dict(name=T['name'], x=T['at'][0], z=T['at'][1], r=max(T['hx'], T['hz']), kind='town', res='', side=T['side']))
for n, x, z in LANDS: PLACES.append(dict(name=n, x=x, z=z, r=LANDS_HX, kind='land', res='', side=WHOSE[n]))
def place_d(X, Z):
    d = np.full(X.shape, 1e3)
    for p in PLACES: d = np.minimum(d, np.hypot(X - p['x'], Z - p['z']) - p['r'])
    return d
def land_d(X, Z):
    d = np.full(X.shape, 1e3)
    for n, x, z in LANDS: d = np.minimum(d, boxed(X, Z, x, z, LANDS_HX, LANDS_HZ))
    return d
def town_d(X, Z):
    d = np.full(X.shape, 1e3)
    for T in TOWNS: d = np.minimum(d, boxed(X, Z, T['at'][0], T['at'][1], T['hx'], T['hz']))
    return d

# ------------------------------------------------------------------ the ground
SITES = []
def fields(X, Z):
    f = {}
    wob = .5 * (FINE(X, Z) - .5) + .35 * np.sin(X * .31 + Z * .17) * np.sin(Z * .27 - X * .11)
    road = np.full(X.shape, 1e3)
    for w, l in ROADS_P.values(): road = np.minimum(road, along(l, X, Z)[0] - w)
    f['road'] = road + wob * .7
    d, t = along(RIV_P, X, Z); f['river'] = d - riv_half(t)
    f['border'] = along(BORD_P, X, Z)[0] - 4.
    f['brook'] = along(BRK_P, X, Z)[0] - 3.
    f['lake'] = (np.hypot((X - LAKE[0]) / LAKE[2], (Z - LAKE[1]) / LAKE[3]) - 1) * 26
    salt = np.full(X.shape, 1e3)
    for x, z, rx, rz in SALT: salt = np.minimum(salt, (np.hypot((X - x) / rx, (Z - z) / rz) - 1) * 16)
    f['salt'] = salt
    w = np.minimum.reduce([f['river'], f['border'], f['brook'], f['lake'], f['salt']])
    f['water'] = np.maximum(w, ISLAND[2] - np.hypot(X - ISLAND[0], Z - ISLAND[1]))
    f['land'] = land_d(X, Z) + 2.4 * (FINE(X * .6, Z * .6) - .5)
    f['place'] = place_d(X, Z) + 1.2 * (FINE(X * .8, Z * .8) - .5)
    f['town'] = town_d(X, Z)
    site = np.full(X.shape, 1e3)
    for s in SITES: site = np.minimum(site, np.hypot(X - s[1], Z - s[2]))
    f['site'] = site
    f['edge'] = np.maximum(np.abs(X), np.abs(Z)) - HALF
    r = np.hypot(X - QUARRY[0] - 6, (Z - QUARRY[1] - 4) * 1.1); o = np.hypot(X - QUARRY[0] + 3, (Z - QUARRY[1] + 8) * 1.05)
    f['rock'] = np.maximum(r - 26, 16 - o) + 2.6 * (FINE(X * .7, Z * .7) - .5); f['pit'] = o - 16
    f['ford'] = np.minimum.reduce([np.hypot(X - a, Z - b) for a, b in FORDS]); f['bridge'] = np.hypot(X - BRIDGE[0], Z - BRIDGE[1])
    return f
def height(X, Z, f):
    calm = st(3, 20, f['road']) * st(2, 24, f['water']) * st(3, 22, f['land']) * st(3, 30, f['place']) * st(4, 14, f['site']) * st(4, 20, f['town'])
    hills = per_zone(P['hills'], X, Z)
    h = calm * (.35 + .9 * hills) * np.maximum(0, ROLL(X, Z) - .40) * 13
    h = h + calm * hills * np.maximum(0, HILL(X, Z) - .52) * 10
    for x, z, r, t in KURGANS:
        h = np.maximum(h, t * st(1, 0, np.hypot(X - x, Z - z) / r) * st(1.5, 5, f['road']))
    e = f['edge'] - 3; far = np.maximum(0, e)
    notch = (1 - .94 * st(44, 2, f['road'])) * (1 - .94 * st(40, 3, f['water']))
    h = h + st(0, 38, far) * (9 + 16 * ROLL(X * .8, Z * .8)) * notch
    h = h + 7.5 * st(0, -3.4, f['rock']) * (.8 + .5 * FINE(X * .5, Z * .5))
    bed = -.55 - 1.6 * st(0, -9, f['water'])
    ford = np.maximum.reduce([st(9, 4.5, np.hypot(X - a, Z - b)) * (np.hypot(X - a, Z - b) < 16) for a, b in FORDS])
    bed = bed * (1 - ford) + (-.34) * ford
    k = st(.4, -3., f['water'])
    return h * (1 - k) + bed * k
def level(H, X, Z, f):
    even = st(9, .5, f['place'])
    return H * (1 - even)
def wood(X, Z, f):
    base = per_zone(P['wood'], X, Z)
    w = np.clip(base * (.45 + 1.0 * WOOD(X, Z)) + .10 * (FINE(X * .3, Z * .3) - .5), 0, 1)
    return w * st(1.2, 5, f['road']) * st(1.5, 4.5, f['water']) * st(.5, 5, f['land']) * st(2.4, 5, f['place']) * np.where((f['pit'] < 1) | (f['rock'] < 1.5), 0, 1)
def paint(X, Z, f, slope):
    """grass, forest grass, steppe, forest floor | trodden earth, sand, rock, cut meadow"""
    w = wood(X, Z, f); g = np.zeros(X.shape + (8,)); n = FINE(X * 1.4, Z * 1.4)
    dark = st(.15, .6, w)
    dry = np.clip(per_zone(P['dry'], X, Z) * st(.30, .72, DRY0(X, Z) + .2 * (FINE(X * .2, Z * .2) - .5)), 0, 1) * (1 - dark)
    near = st(26, 2, np.maximum(f['place'], 0)); dark = np.maximum(dark * (1 - near), near)
    marsh = per_zone(P['marsh'], X, Z) * st(7, .5, np.abs(f['water'] + 2)) * st(.35, .6, FINE(X * .25, Z * .25))
    g[..., 0] = 1
    def lay(i, a):
        a = np.clip(a, 0, 1)[..., None]; g[:] = g * (1 - a); g[..., i] += a[..., 0]
    lay(2, dry * .85 * (1 - near)); lay(1, dark)
    lay(3, st(.55, .95, w) * st(.35, .7, n) * .75 * (1 - near)); lay(7, st(2, -2, f['land']) * .8)
    lay(6, st(.75, 1.1, slope) * (1 - st(1, -1, f['water']))); lay(4, st(.5, -1.5, f['pit']) * .75 * (f['rock'] > -1)); lay(6, st(.6, -.6, f['rock']))
    lay(5, st(2.2, .6, f['water'] + 1.2 * (n - .5))); lay(4, st(.35, -.35, f['road'] + .5 * (n - .5)) * st(-4.2, -2.4, f['water']))
    lay(1, marsh * .7)
    return g
def sloboda(X, Z):
    d = np.full(X.shape, 1e3)
    for T in TOWNS:
        d = np.minimum(d, boxed(X, Z, T['at'][0], T['at'][1], T['hx'] - 2, T['hz'] - 2) - .5)
        for hx, hz, to in T['houses']: d = np.minimum(d, np.hypot(X - hx, Z - hz) - 6.)
    for p in PLACES:
        if p['kind'] in ('zone', 'sat', 'firm', 'outpost'): d = np.minimum(d, np.hypot(X - p['x'], Z - p['z']) - p['r'] * .7)
    return d + .9 * (FINE(X * 1.2, Z * 1.2) - .5)

# ------------------------------------------------------------------ work places first, the ground makes room for them
g = np.random.default_rng(47)
for kind, n, (cx, cz), r in WORK:
    made = 0; tries = 0
    while made < n and tries < 4000:
        tries += 1; a = g.uniform(0, 6.283); dd = r * math.sqrt(g.random()); x, z = cx + dd * math.cos(a), cz + dd * math.sin(a)
        if any(math.hypot(x - s[1], z - s[2]) < (4.6 if kind == 'Timber' else 3.4) for s in SITES): continue
        f = fields(np.array([x]), np.array([z]))
        if min(f['road'][0] - 1.8, f['water'][0] - 3, f['land'][0] - 2, f['rock'][0] - 1.6, f['place'][0] - 1.5, f['town'][0] - 1.5) < 0: continue
        SITES.append((kind, round(x, 2), round(z, 2))); made += 1
    if made < n: print('only', made, 'of', n, kind, cx, cz)

def grid(n, mid):
    a = (np.arange(n) + .5) / n * FULL - FULL / 2 if mid else np.arange(n) / (n - 1) * FULL - FULL / 2
    return np.meshgrid(a, a)
X, Z = grid(HRES, False)
F = fields(X, Z)
H = level(height(X, Z, F), X, Z, F)
np.clip((H - LOW) / (HIGH - LOW) * 65535 + .5, 0, 65535).astype('<u2').tofile(os.path.join(OUT, 'height.raw'))
gy, gx = np.gradient(H, FULL / (HRES - 1)); S0 = np.hypot(gx, gy)
def exact(x, z):
    u = (np.asarray(x) + FULL / 2) / FULL * (HRES - 1); v = (np.asarray(z) + FULL / 2) / FULL * (HRES - 1)
    i = np.clip(u.astype(int), 0, HRES - 2); j = np.clip(v.astype(int), 0, HRES - 2); u, v = u - i, v - j
    return (H[j, i] * (1 - u) + H[j, i + 1] * u) * (1 - v) + (H[j + 1, i] * (1 - u) + H[j + 1, i + 1] * u) * v
sample = lambda A, x, z: A[np.clip(((np.asarray(z) + FULL / 2) / FULL * (HRES - 1) + .5).astype(int), 0, HRES - 1), np.clip(((np.asarray(x) + FULL / 2) / FULL * (HRES - 1) + .5).astype(int), 0, HRES - 1)]

# ------------------------------------------------------------------ the paint
x, z = grid(SRES, True); f = fields(x, z); Pp = paint(x, z, f, sample(S0, x, z)); W = wood(x, z, f)
a = st(.35, -.35, sloboda(x, z) + .5 * (FINE(x * 1.4, z * 1.4) - .5))[..., None]; Pp = Pp * (1 - a); Pp[..., 4] += a[..., 0]
p8 = np.round(Pp * 255)
png(os.path.join(OUT, 'splat0.png'), p8[..., :4]); png(os.path.join(OUT, 'splat1.png'), p8[..., 4:])

# ------------------------------------------------------------------ trees and stones
KINDS = ['Fir_A', 'Fir_B', 'Tree_Oak', 'Tree_Linden', 'Tree_Birch', 'Bush', 'Outcrop', 'Stump', 'RiverStone']
def species(x, z, gg):
    r, c = zone_idx(x, z); side = SIDE_A[r, c]
    q = gg.random(x.size); p = gg.random(x.size)
    k = np.where(q < .45, 2, 3)
    k = np.where(p < .42, np.where(q < .62, 0, 1), k)
    k = np.where(side == 'Khan', 5, k)
    k = np.where((side == 'Sich') & (q < .65), 4, k)
    k = np.where((side == 'Crown') & (q < .30), 4, k)
    return k
def grow(step, chance, pick, size, seed):
    gg = np.random.default_rng(seed); n = int(FULL / step)
    a = np.arange(n) * step - FULL / 2 + step / 2
    x, z = np.meshgrid(a, a); x = x.ravel() + gg.uniform(-.42, .42, n * n) * step; z = z.ravel() + gg.uniform(-.42, .42, n * n) * step
    s = (np.abs(x) < HALF + RIM - 2) & (np.abs(z) < HALF + RIM - 2); x, z = x[s], z[s]
    f = fields(x, z); keep = gg.random(x.size) < chance(x, z, f)
    x, z = x[keep], z[keep]; f = {k: v[keep] for k, v in f.items()}
    k = pick(x, z, gg); lo, hi = size
    return list(zip(k, x, z, exact(x, z), gg.uniform(lo, hi, x.size), gg.uniform(0, 360, x.size)))
trees = []
trees += grow(3.6, lambda x, z, f: wood(x, z, f) * np.where(f['edge'] > 4, .34, .52), species, (.86, 1.34), 471)
trees += grow(4.6, lambda x, z, f: (lambda w: st(.02, .3, w) * st(.95, .5, w))(wood(x, z, f)) * .40 * (f['edge'] < 0), lambda x, z, gg: np.full(x.size, 5), (.8, 1.35), 472)
trees += grow(13., lambda x, z, f: .09 * (f['road'] > 4) * (f['water'] > 4) * (f['land'] > 3) * (f['place'] > 4) * (f['site'] > 6) * (f['edge'] < 2) * (f['pit'] > 3) * (per_zone(P['dry'], x, z) > .5), lambda x, z, gg: np.where(gg.random(x.size) < .6, 3, 2), (1., 1.4), 473)
trees += grow(9., lambda x, z, f: .09 * (f['road'] > 2.2) * (f['water'] > 3) * (f['land'] > 2) * (f['place'] > 3) * (f['site'] > 3) * (f['edge'] < 4) * (f['pit'] > 1), lambda x, z, gg: np.where(gg.random(x.size) < .35, 6, 7), (.7, 1.25), 474)
trees += grow(3.4, lambda x, z, f: .8 * (f['rock'] < 2.4) * (f['rock'] > .5) * (f['pit'] > -2), lambda x, z, gg: np.full(x.size, 6), (.9, 1.9), 475)
trees += grow(2.6, lambda x, z, f: .30 * (f['water'] < .5) * (f['water'] > -1.6) * (f['ford'] > 7) * (f['edge'] < 6) * (f['bridge'] > 5), lambda x, z, gg: np.full(x.size, 8), (.6, 1.7), 476)
kept = []; cell = {}
for t in trees:  # nothing grows into another thing
    k, tx, tz = t[0], t[1], t[2]; r = {5: .7, 6: 1.1, 7: .5, 8: .3}.get(int(k), 1.05); c = (int(tx // 4), int(tz // 4)); bad = False
    for i in range(-1, 2):
        for j in range(-1, 2):
            for o, ox, oz in cell.get((c[0] + i, c[1] + j), ()): bad |= math.hypot(tx - ox, tz - oz) < r + o
    if bad: continue
    cell.setdefault(c, []).append((r, tx, tz)); kept.append(t)
trees = kept
# grass: how much grows on every metre and of what sort. 0 none, 1 meadow, 2 dry steppe, 3 forest, 4 reeds
n = int(FULL); a = np.arange(n) + .5 - FULL / 2; x, z = np.meshgrid(a, a); f = fields(x, z); w = wood(x, z, f)
sort = np.ones(x.shape, np.uint8); sort[per_zone(P['dry'], x, z) * st(.35, .7, DRY0(x, z)) > .45] = 2; sort[w > .45] = 3
lane = sloboda(x, z)
bare = (lane < .35) | (f['road'] < .45) | (f['water'] < 1.1) | (f['rock'] < .8) | (f['pit'] < .5) | (f['edge'] > 14) | (f['place'] < .4)
sort[bare] = 0
reed = (f['water'] < .9) & (f['water'] > -1.3) & (FINE(x * .35, z * .35) > .50) & (f['ford'] > 9) & (f['bridge'] > 7) & (f['edge'] < 4)
reed |= (per_zone(P['marsh'], x, z) > .2) & (f['water'] < 4) & (f['water'] > -1.2)
sort[reed] = 4
with open(os.path.join(OUT, 'woods.bytes'), 'wb') as o:
    o.write(struct.pack('<4sIIf', b'WOOD', len(trees), n, FULL))
    for k, tx, tz, ty, s, r in trees: o.write(struct.pack('<Bfffff', int(k), tx, ty, tz, s, r))
    o.write(sort.tobytes())

# ------------------------------------------------------------------ the textures of the ground, 16 m wide and without seams
def tile(seed, cells, n=1024):
    gg = np.random.default_rng(seed); a = gg.random((cells, cells)); u = (np.arange(n) + .5) / n * cells; i = u.astype(int); t = u - i; t = t * t * (3 - 2 * t); j = (i + 1) % cells
    r = a[:, i] * (1 - t) + a[:, j] * t; return r[i] * (1 - t[:, None]) + r[j] * t[:, None]
C = lambda s: np.array([int(s[i:i + 2], 16) / 255 for i in (0, 2, 4)])
mix = lambda a, b, t: a * (1 - t[..., None]) + b * t[..., None]
full = lambda c: np.broadcast_to(C(c), (1024, 1024, 3))
def layers():
    n1, n2, n3, n4 = tile(1, 3), tile(2, 10), tile(3, 38), tile(4, 155); fine = (1 + .10 * (n3 - .5) + .10 * (n4 - .5))[..., None]
    grass = mix(mix(full('93A94E'), C('A9B45C'), st(.35, .8, n1 * .6 + n2 * .4)), C('7E9644'), st(.55, .85, n2 * .5 + n3 * .5) * .7)
    yield 'Meadow', grass * fine
    yield 'Woods', mix(grass, C('6F8443'), np.full(n1.shape, .65)) * fine
    yield 'Steppe', mix(mix(full('B4AC5E'), C('C2B46A'), st(.35, .8, n1 * .5 + n2 * .5)), C('98A050'), st(.5, .85, n2 * .4 + n3 * .6) * .8) * fine
    yield 'Needles', mix(mix(full('7C7440'), C('8E7C4A'), st(.3, .8, n2)), C('5F6E38'), st(.5, .8, n3 * .6 + n2 * .4) * .8) * fine
    yield 'Road', mix(mix(full('C39A62'), C('D3AD75'), st(.3, .75, n2)), C('AD8552'), st(.55, .9, n3) * .45) * (1 + .09 * (n4 - .5))[..., None]
    yield 'Sand', mix(full('CDB57C'), C('B7A467'), st(.4, .8, n2 * .6 + n3 * .4) * .7) * (1 + .08 * (n4 - .5))[..., None]
    crack = np.abs(tile(8, 9) - .5) * 2
    yield 'Rock', mix(mix(full('9C978E'), C('B0AA9E'), st(.3, .8, n2)), C('7F7A72'), st(.10, .0, crack) * st(.45, .7, n2) * .45) * (1 + .16 * (n3 - .5) + .08 * (n4 - .5))[..., None]
    yield 'Glade', mix(mix(full('A2B457'), C('B6BE66'), st(.35, .8, n1 * .6 + n2 * .4)), C('8AA24A'), st(.55, .85, n3) * .6) * fine
TILES = dict(layers())
png(os.path.join(OUT, 'Layers.png'), np.concatenate([TILES[nm] for nm in reversed(list(TILES))]) * 255)

# ------------------------------------------------------------------ the numbers of the world, in the format of world.py
def blocks():
    out = []; dist = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(RIV_P, axis=0).T))]); s = 0; step = 5.
    while s < dist[-1] - step:
        a = np.array([np.interp(s, dist, RIV_P[:, i]) for i in (0, 1)]); b = np.array([np.interp(s + step, dist, RIV_P[:, i]) for i in (0, 1)]); c = (a + b) / 2; s += step
        if max(abs(c)) > HALF + 8 or min(math.hypot(c[0] - u, c[1] - v) for u, v in FORDS) < 14.: continue
        i = np.argmin(np.hypot(*(RIV_P - c).T)); half = float(riv_half(np.array([i / (len(RIV_P) - 1)]))[0]) - 1.0
        out.append((round(float(c[0]), 2), round(float(c[1]), 2), round(2 * half, 2), round(step + 1.0, 2), round(math.degrees(math.atan2(b[0] - a[0], b[1] - a[1])), 1)))
    for zz in np.arange(LAKE[1] - LAKE[3] - 6, LAKE[1] + LAKE[3] + 6, 3.):
        xs = np.arange(LAKE[0] - LAKE[2] - 8, LAKE[0] + LAKE[2] + 8, .5); q = fields(xs, np.full(xs.shape, zz + 1.5))['lake'] < -1.1
        if q.any(): aa, bb = xs[q].min(), xs[q].max(); out.append((round(float(aa + bb) / 2, 2), round(float(zz) + 1.5, 2), round(float(bb - aa), 2), 3.05, 0.))
    for sx, sz, rx, rz in SALT:
        for zz in np.arange(sz - rz - 4, sz + rz + 4, 3.):
            xs = np.arange(sx - rx - 5, sx + rx + 5, .5); q = fields(xs, np.full(xs.shape, zz + 1.5))['salt'] < -1.1
            if q.any(): aa, bb = xs[q].min(), xs[q].max(); out.append((round(float(aa + bb) / 2, 2), round(float(zz) + 1.5, 2), round(float(bb - aa), 2), 3.05, 0.))
    return out
beasts = []
for breed, cnt, (cx, cz) in BEASTS:
    k = 0; gg = np.random.default_rng(abs(int(cx * 31 + cz)))
    while k < cnt:
        px, pz = cx + gg.uniform(-4, 4), cz + gg.uniform(-4, 4); q = fields(np.array([px]), np.array([pz]))
        if min(q['water'][0] - 3, q['road'][0] - 3, q['land'][0] - 3, q['place'][0] - 3) < 0: cx += gg.uniform(-2, 2); cz += gg.uniform(-2, 2); continue
        beasts.append(dict(breed=breed, x=round(px, 2), z=round(pz, 2), group=k)); k += 1
def nearest_road(x, z):
    best = (1e9, 0., 0.)
    for w, l in ROADS_P.values():
        d = np.hypot(l[:, 0] - x, l[:, 1] - z); i = int(np.argmin(d))
        if d[i] < best[0]: best = (float(d[i]), float(l[i, 0]), float(l[i, 1]))
    return best
lands = []
for nm, lx, lz in LANDS:
    _, px, pz = nearest_road(lx, lz)
    if abs(px - lx) > abs(pz - lz): gx, gz = lx + math.copysign(LANDS_HX, px - lx), lz
    else: gx, gz = lx, lz + math.copysign(LANDS_HZ, pz - lz)
    lands.append(dict(name=nm, x=lx, z=lz, hx=LANDS_HX, hz=LANDS_HZ, gateX=round(gx, 2), gateZ=round(gz, 2), inX=round(px, 2), inZ=round(pz, 2), crown=WHOSE[nm] == 'Crown', side=WHOSE[nm]))
world = dict(half=HALF, rim=RIM, low=LOW, high=HIGH, water=WATER, heightSize=HRES, paintSize=SRES, layers=list(TILES), kinds=KINDS,
 river=[dict(x=round(float(p[0]), 2), z=round(float(p[1]), 2), half=round(float(h), 2)) for p, h in zip(RIV_P, riv_half(np.linspace(0, 1, len(RIV_P))))],
 lake=dict(x=LAKE[0], z=LAKE[1], rx=LAKE[2] + 4, rz=LAKE[3] + 4), bridge=dict(x=BRIDGE[0], z=BRIDGE[1]), ford=dict(x=FORDS[0][0], z=FORDS[0][1]),
 fords=[dict(x=a, z=b) for a, b in FORDS], blocks=[dict(x=a, z=b, wide=c, long=d, turn=e) for a, b, c, d, e in blocks()],
 lands=lands, wide=[], oldSites=0, oldBeasts=0,
 town=dict(wall=[[TOWNS[0]['at'][0] - TOWNS[0]['hx'], TOWNS[0]['at'][1] - TOWNS[0]['hz']], [TOWNS[0]['at'][0] + TOWNS[0]['hx'], TOWNS[0]['at'][1] - TOWNS[0]['hz']],
   [TOWNS[0]['at'][0] + TOWNS[0]['hx'], TOWNS[0]['at'][1] + TOWNS[0]['hz']], [TOWNS[0]['at'][0] - TOWNS[0]['hx'], TOWNS[0]['at'][1] + TOWNS[0]['hz']]],
   mound=None, houses=[list(h) for h in TOWNS[0]['houses']]),
 towns=[dict(name=T['name'], x=T['at'][0], z=T['at'][1], hx=T['hx'], hz=T['hz'], gates=[list(g) for g in T['gates']], side=T['side'], wall=T['wall'], houses=[list(h) for h in T['houses']]) for T in TOWNS],
 zones=[dict(name=nm, res=res, side=SIDE[i // 5][i % 5], note=NOTE.get(nm, COUNTRIES[SIDE[i // 5][i % 5]]['name']), x=HEARTS[nm][0][0], z=HEARTS[nm][0][1], col=i % 5, row=i // 5) for i, (nm, res) in enumerate(ZONES)],
 countries=[dict(key=k, name=v['name'], colour=v['colour']) for k, v in COUNTRIES.items() if k in ('Crown', 'Host', 'Tsar', 'Khan', 'Sich')],
 firms=[dict(name=n, x=x, z=z) for n, x, z in FIRMS], outposts=[dict(name=n, x=x, z=z) for n, x, z in OUTPOSTS],
 sites=[dict(kind=k, x=x, z=z, y=round(float(exact(x, z)), 3)) for k, x, z in SITES], beasts=beasts,
 places=[dict(name=p['name'], x=p['x'], z=p['z'], r=p['r'], chart=p['kind'] != 'sat', kind=p['kind'], side=p['side'], res=p['res']) for p in PLACES],
 props=[], kurgans=[dict(x=x, z=z, r=r) for x, z, r, t in KURGANS], quarry=dict(x=QUARRY[0], z=QUARRY[1]), pits=[], adit=None)
json.dump(world, open(os.path.join(OUT, 'world.json'), 'w', encoding='utf8'), ensure_ascii=False, indent=0)
print('trees', len(trees), {KINDS[k]: sum(1 for t in trees if int(t[0]) == k) for k in range(9)}, 'sites', len(SITES), 'beasts', len(beasts),
      'places', len(PLACES), 'height %.1f..%.1f' % (H.min(), H.max()))
