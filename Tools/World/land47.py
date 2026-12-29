"""The land of block 47: a new ground for five countries and 25 zones, made from a clean sheet (Docs/WorldDesign.md, section 2).
python land47.py                    writes out47/, about two minutes, numpy only
LAND47_CHECK=1 python land47.py     only the plan and its checks, nothing is written
out47/: height.raw, splat0.png, splat1.png, Layers.png, Ripples.png, Chart.png, woods.bytes, world.json, exits.json in the formats of world.py;
map.png for the owner and view1.png .. view5.png from the height of a man. The script ends with an error when a check fails.
One unit is a metre, x to the east, z to the north. Nothing comes from world.py, base-world.json or the old numbers of trees.
The places are [ПРОПОЗИЦІЯ], the numbers are [ТЕСТ]. The labels are drawn with land47-font.json."""
import os, json, math, zlib, struct, heapq, base64
import numpy as np

HERE = os.environ.get('WORLD_HERE') or os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('WORLD_OUT') or os.path.join(HERE, 'out47')
os.makedirs(OUT, exist_ok=True)
HALF, RIM = 400., 40.
FULL = 2 * (HALF + RIM)
QUICK = bool(os.environ.get('LAND47_CHECK'))      # only the plan and its checks, on a coarse ground
HRES, SRES = 1025 if QUICK else 2049, 2048
LOW, HIGH = -4., 28.
WATER = -.28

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
# what grows and how the ground lies, also where nobody rules
NATURE = [['Tsar', 'Tsar', 'Tsar', 'Tsar', 'Tsar'],
          ['Crown', 'Host', 'Host', 'Host', 'Host'],
          ['Crown', 'Crown', 'Host', 'Host', 'Host'],
          ['Crown', 'Host', 'Host', 'Sich', 'Sich'],
          ['Khan', 'Khan', 'Khan', 'Khan', 'Khan']]
# the small second place of every zone
SAT = ['Сторожка', 'Корчма', 'Слобідка', 'Пором', 'Вуглярня',
       'Пасіка', 'Рибальський стан', 'Лісосіка', 'Лиса Гірка', 'Кошара',
       'Фільварок', 'Млин', 'Табір', 'Крамні ряди', 'Комори',
       'Гумно', 'Звіринець', 'Криниця', 'Плавні', 'Кінний завод',
       'Копальня', 'Конопляник', 'Базар', 'Солеварня', 'Стара брама']
# the heart of a zone and its small place
HEARTS = {
 'Чорний ліс': ((-280, 360), (-360, 280)), 'Путивльський тракт': ((-200, 280), (-120, 345)),
 'Путивль': ((0, 330), (65, 262)), 'Північна переправа': ((120, 290), (110, 345)), 'Стара рудня': ((350, 350), (262, 285)),
 'Дальній бір': ((-350, 120), (-280, 190)), 'Озеро': ((-105, 222), (-150, 150)), 'Сосновий бір': ((-14, 160), (45, 190)),
 'Каменоломня й Лиса Гірка': ((127, 182), (95, 115)), 'Березові луки': ((280, 120), (265, 200)),
 'Королівський двір': ((-280, 40), (-368, -45)), 'Мостище': ((-200, -40), (-140, 35)),
 'Криничне': ((40, 40), (-35, -35)), 'Ярмарок': ((120, -40), (150, 20)), 'Проскурівський хутір': ((360, 40), (265, -30)),
 'Панські лани': ((-350, -190), (-262, -170)), 'Мисливський двір': ((-105, -125), (-140, -205)),
 'Лозовий Брід': ((-22, -170), (50, -150)), 'Січ': ((215, -160), (150, -120)), 'Січові хутори': ((280, -200), (355, -150)),
 'Княжа могила': ((-290, -290), (-360, -270)), 'Дике Поле': ((-200, -350), (-120, -290)),
 'Ор-Капи': ((0, -300), (45, -360)), 'Соляні ями': ((120, -360), (115, -262)), 'Руїни замку': ((350, -290), (262, -350)),
}
# the three great roads and the others: half width, points. Lanes to single places are found by the script itself.
ROADS = {
 'Королівський шлях': (1.8, [(-470, 20), (-400, 34), (-330, 40), (-280, 40), (-250, 40), (-238, 18), (-240, -22), (-226, -40), (-200, -40),
   (-174, -40), (-145, -28), (-122, -3), (-112, 0), (-98, 0), (-84, 0), (-50, 12), (0, 34), (40, 40), (75, 28), (105, -10), (120, -40),
   (150, -44), (196, -34), (230, -22), (280, 6), (320, 30), (360, 40), (470, 54)]),
 'Путивльський шлях': (1.8, [(0, 470), (0, 410), (0, 354), (0, 330), (0, 306), (0, 260), (-4, 210), (-14, 160), (-10, 110), (10, 72), (40, 40),
   (34, 0), (15, -50), (-5, -110), (-22, -170), (-34, -205), (-26, -245), (0, -278), (0, -300), (0, -322), (12, -345), (45, -360)]),
 'Соляний шлях': (1.6, [(120, -360), (118, -320), (135, -285), (148, -250), (158, -215), (165, -180), (166, -150), (160, -110), (145, -75), (120, -40)]),
 'Дорога на Січ': (1.2, [(165, -160), (185, -160), (200, -160), (215, -160), (230, -160), (250, -168), (280, -200)]),
 'Північний тракт': (1.6, [(0, 285), (40, 282), (80, 288), (120, 290), (150, 303), (176, 318), (205, 328), (260, 326), (320, 332), (350, 350)]),
 'Путивльський тракт': (1.5, [(0, 285), (-60, 280), (-130, 287), (-200, 280)]),
 'Східний шлях': (1.5, [(350, 350), (345, 300), (335, 250), (330, 200), (300, 150), (280, 120), (305, 80), (360, 40), (355, -30), (340, -90),
   (310, -150), (280, -200), (295, -250), (350, -290)]),
 'Західний шлях': (1.5, [(-280, 360), (-310, 310), (-335, 250), (-350, 190), (-350, 120), (-336, 75), (-330, 40), (-336, 0), (-350, -60),
   (-356, -130), (-350, -190), (-330, -240), (-290, -290)]),
 'Озерний шлях': (1.4, [(-14, 160), (-55, 190), (-95, 216), (-115, 236), (-150, 262), (-200, 280), (-245, 310), (-280, 360)]),
 'Дорога до каменоломні': (1.3, [(105, -10), (110, 40), (102, 90), (108, 135), (127, 178)]),
 'Соляна дорога': (1.4, [(45, -360), (80, -356), (120, -360), (160, -355), (212, -345), (250, -332), (300, -312), (350, -290)]),
 'Дорога до мисливців': (1.3, [(-350, -190), (-290, -170), (-240, -152), (-178, -152), (-150, -138), (-105, -125), (-60, -145), (-22, -170)]),
 'Степовий шлях': (1.4, [(-26, -245), (-70, -268), (-120, -290), (-160, -328), (-200, -350), (-250, -330), (-290, -290)]),
 'Панська дорога': (1.3, [(-240, -22), (-252, -80), (-240, -152)]),
}
# the Dnipro from the north to the south: x, z, half of its width. The Sich stands on an island below the rapids.
RIVER = [(120, 470, 7), (140, 430, 7), (165, 390, 7), (180, 350, 7), (176, 320, 7), (170, 280, 7), (172, 240, 8), (184, 210, 8),
 (204, 180, 9), (208, 140, 10), (196, 100, 10), (187, 60, 11), (190, 20, 11), (197, -20, 12), (195, -60, 12), (192, -100, 16),
 (204, -130, 27), (215, -160, 33), (218, -190, 27), (213, -225, 15), (205, -275, 12), (210, -310, 12), (218, -350, 13), (208, -395, 15),
 (195, -430, 17), (185, -470, 18)]
ISLAND = (215., -160., 22.)
RAPIDS = (193., -85., 30.)          # stones in the Dnipro above the Sich
# the border with the Crown and the willow brook of Лозовий Брід. Half widths 4 and 3 m
BORDER = [(-230, 470), (-245, 400), (-235, 330), (-250, 270), (-235, 210), (-205, 170), (-160, 120), (-136, 75), (-112, 40), (-98, 12), (-98, -12),
 (-95, -60), (-120, -100), (-165, -140), (-200, -175), (-235, -215), (-245, -280), (-255, -340), (-245, -400), (-250, -470)]
BROOK = [(-187, -162), (-140, -174), (-95, -182), (-60, -190), (-20, -198), (20, -204), (70, -210), (120, -206), (160, -200), (200, -192)]
LAKE = (-155., 190., 42., 28.)
SALT = [(150., -331., 14., 9.), (166., -380., 13., 8.)]
SEA = (60., 175., -398.)            # middle, half length and shore of the sea in the south
# four great woods: middle, half sizes, share of fir. The rest are small groves
WOODS = [('Чорний ліс', -300, 335, 95, 62, .25), ('Дальній бір', -340, 140, 58, 62, .85), ('Сосновий бір', -10, 165, 72, 52, .95), ('Мисливський ліс', -110, -150, 62, 52, .15)]
# ploughed land: middle, half sizes, 1 when the strips run to the north
FIELDS = [('Панські лани', -305, -215, 30, 22, 1), ('Панські лани', -310, -130, 24, 24, 0), ('Панські лани', -385, -150, 14, 42, 1), ('Королівські лани', -290, -15, 26, 18, 1),
 ('Проскурівські лани', 320, -10, 20, 24, 0), ('Проскурівські лани', 322, 68, 22, 18, 1), ('Криничанські лани', 0, 0, 20, 18, 1), ('Конопляні поля', -150, -285, 18, 16, 0)]
# towns, courts and camps: middle, half sizes, gates, owner, houses
TOWNS = [
 dict(name='Путивль', at=(0, 330), hx=30, hz=24, gates=[(0, 306), (0, 354)], side='Tsar', wall=True,
      houses=[(-14, 342, 'S'), (14, 342, 'S'), (-14, 318, 'N'), (14, 318, 'N')]),
 dict(name='Ор-Капи', at=(0, -300), hx=30, hz=22, gates=[(0, -278), (0, -322)], side='Khan', wall=True,
      houses=[(-15, -290, 'E'), (15, -290, 'W'), (-15, -311, 'E'), (15, -311, 'W')]),
 dict(name='Мостище', at=(-200, -40), hx=26, hz=20, gates=[(-174, -40), (-226, -40)], side='Crown', wall=True,
      houses=[(-210, -28, 'S'), (-210, -52, 'N'), (-190, -28, 'S'), (-190, -52, 'N')]),
 dict(name='Січ', at=(215, -160), hx=15, hz=12, gates=[(200, -160), (230, -160)], side='Sich', wall=True,
      houses=[(208, -168, 'N'), (222, -152, 'S')]),
 dict(name='Королівський двір', at=(-280, 40), hx=30, hz=24, gates=[(-310, 40), (-250, 40)], side='Crown', wall=True,
      houses=[(-280, 54, 'S'), (-292, 26, 'N')]),
 dict(name='Криничне', at=(40, 40), hx=26, hz=22, gates=[], side='Host', wall=False,
      houses=[(58, 56, 'S'), (40, 58, 'S'), (20, 24, 'E'), (54, 22, 'W')]),
]
# 14 places of business of the game: id of Firms.cs, place, name on the map
FIRMS = [('Banya', 135, 272), ('YamTsar', 30, 295), ('YamCrown', -255, 78), ('YamHost', 77, 48), ('YamKhan', 40, -285), ('YamSich', 140, -170),
 ('Kavyarnia', 25, -365), ('Archery', -45, -315), ('Fence', -160, -52), ('Barber', -165, -12), ('Shynok', 138, -20), ('Smoke', 175, -220),
 ('Bakery', 340, 48), ('Hunters', -90, -112)]
FIRM_NAMES = dict(Banya='лазня', YamTsar='ямський двір', YamCrown='поштова станція', YamHost='полкова станція', YamKhan='караван-сарай', YamSich='перевіз',
 Kavyarnia="кав'ярня", Archery='стрільбище', Fence='фехтувальна зала', Barber='цирульня', Shynok='шинок', Smoke='коптильня', Bakery='проскурня', Hunters='мисливці')
OUTPOSTS = [('Застава Лозовий Брід', -45, -178), ('Митниця в руїнах', 345, -270), ('Митниця на мості', -84, 10), ('Застава на тракті', -215, 295), ('Соляна застава', 128, -350)]
PROPS = [('Windmill', -330, -165), ('Windmill', 345, 75), ('Windmill', -5, 28), ('CraneWell', 48, 46), ('Cross', -60, 20), ('Cross', 20, 100)]
# where roads meet water: about where, half of the crossing along the road, what it is. The script moves it onto the road.
CROSSINGS = [(-98, 0, 6, 'bridge', 'Міст із митницею'), (196, -34, 15, 'bridge', 'Дніпровський міст'), (187, -160, 9, 'bridge', 'Січовий міст'),
 (243, -165, 9, 'bridge', 'Східний міст Січі'), (-240, 306, 7, 'bridge', 'Місток'), (-32, -200, 6, 'ford', 'Лозовий Брід'), (162, -199, 6, 'ford', 'Соляний брід'),
 (176, 318, 11, 'ford', 'Північний брід'), (-178, -152, 7, 'ford', 'Панський брід'), (216, -344, 17, 'ford', 'Нижній брід'), (-252, -329, 7, 'ford', 'Степовий брід')]
BOGS = [(-70, 250, 11, 6), (45, 225, 9, 6), (240, 372, 13, 8), (-160, 335, 10, 6), (85, 372, 10, 6)]      # pools of the northern marsh
# four plots for players by the city of every country
LANDS = [('Тернова', -216, 0), ('Острівна', -228, -80), ('Вільшана', -132, -52), ('Замостова', -272, -52),
 ('Городище', -20, 376), ('Підборна', -52, 304), ('Затинна', 56, 308), ('Кремінна', 20, 260),
 ('Кринична', 44, 84), ('Балчанська', 60, -4), ('Вербова', -12, 56), ('Дібрівна', 48, -40),
 ('Кермецька', -20, -344), ('Соляна', 16, -252), ('Курганна', -52, -288), ('Колодязна', 52, -332),
 ('Плавнева', 268, -148), ('Лугова', 260, -220), ("Кам'янська", 292, -112), ('Очеретяна', 304, -204)]
LANDS_HX, LANDS_HZ = 17., 15.
WHOSE = {'Тернова': 'Crown', 'Острівна': 'Crown', 'Вільшана': 'Crown', 'Замостова': 'Crown',
 'Городище': 'Tsar', 'Підборна': 'Tsar', 'Затинна': 'Tsar', 'Кремінна': 'Tsar',
 'Кринична': 'Host', 'Балчанська': 'Host', 'Вербова': 'Host', 'Дібрівна': 'Host',
 'Кермецька': 'Khan', 'Соляна': 'Khan', 'Курганна': 'Khan', 'Колодязна': 'Khan',
 'Плавнева': 'Sich', 'Лугова': 'Sich', "Кам'янська": 'Sich', 'Очеретяна': 'Sich'}
# [ПРОПОЗИЦІЯ] Keep the four original plots per town first. Extra lots remain meadows until settled.
RESERVE = {
    'Crown': [(-216, 36), (-272, -88), (-228, 72), (-320, -52), (-328, -88), (-360, -4), (-288, 81)],
    'Tsar': [(-20, 260), (84, 344), (-92, 328), (100, 308), (92, 268), (-104, 264), (-136, 308)],
    'Host': [(12, 124), (-32, 92), (-8, -36), (-52, 44), (-36, 128), (-64, -20), (8, 160)],
    'Khan': [(-60, -340), (-92, -304), (92, -312), (-92, -248), (-124, -340), (-136, -252), (156, -296)],
    'Sich': [(128, -96), (128, -232), (328, -168), (312, -80), (320, -236), (352, -124), (368, -88)],
}
CENTRES = dict(Crown='Мостище', Tsar='Путивль', Host='Криничне', Khan='Ор-Капи', Sich='Січ')
for country, plots in RESERVE.items():
    for number, (x, z) in enumerate(plots, 1):
        name = f'{CENTRES[country]} • {number}'
        LANDS.append((name, x, z))
        WHOSE[name] = country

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
KURGANS = [(-335, -315, 16, 4.6), (-160, -375, 14, 3.8), (-95, -350, 14, 3.6), (-370, -325, 13, 3.4), (60, -245, 14, 3.8), (-165, -262, 12, 3.2), (-60, -235, 12, 3.)]
QUARRY = (130., 190.)
# five views: file and caption, where a man stands, where he looks
VIEWS = [(('view1.png', 'Московія: Путивль із південного тракту'), (3, 272), (0, 330)), (('view2.png', 'Річ Посполита: Королівський шлях до Мостища'), (-128, -10), (-200, -40)),
 (('view3.png', 'Військо: слобода Криничне'), (6, 34), (48, 44)), (('view4.png', 'Крим: степ перед Ор-Капи'), (-62, -262), (0, -300)), (('view5.png', 'Січ на острові, з правого берега Дніпра'), (170, -142), (215, -162))]
FONT = json.load(open(os.path.join(HERE, 'land47-font.json'), encoding='utf8'))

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
SIDE_A, NATURE_A = np.array(SIDE), np.array(NATURE)
P = {k: np.vectorize(lambda c: COUNTRIES[c][k])(NATURE_A).astype(float) for k in ('wood', 'hills', 'dry', 'marsh')}
def per_zone(table, X, Z):
    """A number of the countries, flowing from zone to zone without a seam."""
    u = np.clip((X + 36 * (KIND(X * 2, Z * 2) - .5) + 320) / 160, 0, 3.999); v = np.clip((320 - Z + 36 * (KIND(X * 2 + 91, Z * 2) - .5)) / 160, 0, 3.999)
    i, j = u.astype(int), v.astype(int); u, v = st(.2, .8, u - i), st(.2, .8, v - j)
    return (table[j, i] * (1 - u) + table[j, i + 1] * u) * (1 - v) + (table[j + 1, i] * (1 - u) + table[j + 1, i + 1] * u) * v
def nature(X, Z):
    return NATURE_A[np.clip(((HALF - Z) / 160).astype(int), 0, 4), np.clip(((X + HALF) / 160).astype(int), 0, 4)]
RIV_P = curve([q[:2] for q in RIVER]); BORD_P = curve(BORDER); BRK_P = curve(BROOK)
RIV_W = np.interp(np.arange(len(RIV_P)), [np.argmin(np.hypot(*(RIV_P - q[:2]).T)) for q in RIVER], [q[2] for q in RIVER])
STREAMS = [('Дніпро', RIV_P, RIV_W), ('Межова річка', BORD_P, np.full(len(BORD_P), 4.)), ('Лозовий струмок', BRK_P, np.full(len(BRK_P), 3.))]
ROADS_P = {n: (w, curve(p)) for n, (w, p) in ROADS.items()}
def nearest_road(x, z):
    best = (1e9, x, z)
    for _, l in ROADS_P.values():
        d = np.hypot(l[:, 0] - x, l[:, 1] - z); i = int(d.argmin())
        if d[i] < best[0]: best = (float(d[i]), float(l[i, 0]), float(l[i, 1]))
    return best
def snap(x, z):
    """The point of a road nearest to the middle of a stream, by the place that was asked for."""
    best = (1e9, x, z)
    for _, l in ROADS_P.values():
        l = l[np.hypot(l[:, 0] - x, l[:, 1] - z) < 14]
        for _, r, w in STREAMS if len(l) else []:
            d = np.hypot(l[:, None, 0] - r[None, :, 0], l[:, None, 1] - r[None, :, 1]).min(1); i = int(d.argmin())
            if d[i] < best[0]: best = (d[i], l[i, 0], l[i, 1])
    return round(float(best[1]), 2), round(float(best[2]), 2)
CROSS = [((x, z) if 'Січ' in n else snap(x, z)) + (r, k, n) for x, z, r, k, n in CROSSINGS]
PLACES = [dict(name=n, x=HEARTS[n][0][0], z=HEARTS[n][0][1], r=9., kind='zone', res=res, side=SIDE[i // 5][i % 5]) for i, (n, res) in enumerate(ZONES)]
PLACES += [dict(name=SAT[i], x=HEARTS[n][1][0], z=HEARTS[n][1][1], r=5., kind='sat', res='', side=SIDE[i // 5][i % 5]) for i, (n, _) in enumerate(ZONES)]
PLACES += [dict(name=n, x=x, z=z, r=5., kind='firm', res='', side='') for n, x, z in FIRMS]
PLACES += [dict(name=n, x=x, z=z, r=5., kind='outpost', res='', side='') for n, x, z in OUTPOSTS]
PLACES += [dict(name=T['name'], x=T['at'][0], z=T['at'][1], r=float(max(T['hx'], T['hz'])), kind='town', res='', side=T['side']) for T in TOWNS]
PLACES += [dict(name=n, x=x, z=z, r=LANDS_HX, kind='land', res='', side=WHOSE[n]) for n, x, z in LANDS]
SMALL = [p for p in PLACES if p['kind'] in ('sat', 'firm', 'outpost')]
LOTS = []                                       # name, x, z, gate, way in
for n, x, z in LANDS:
    _, px, pz = nearest_road(x, z)
    gate, way = min((((x - a * LANDS_HX, z - b * LANDS_HZ), (float(a), float(b))) for a, b in ((0, 1), (0, -1), (1, 0), (-1, 0))), key=lambda q: math.hypot(q[0][0] - px, q[0][1] - pz))
    if (x, z) == (-288, 81):  # face the western road, not the courtyard wall
        gate, way = (x - LANDS_HX, z), (1., 0.)
    LOTS.append((n, x, z, gate, way))
# even ground: x, z, half sizes
FLATS = [(*T['at'], T['hx'], T['hz']) for T in TOWNS] + [(x, z, LANDS_HX, LANDS_HZ) for _, x, z in LANDS] + [(p['x'], p['z'], 5., 5.) for p in SMALL]
def near_boxes(X, Z, boxes):
    d = np.full(X.shape, 1e3)
    for q in boxes: d = np.minimum(d, boxed(X, Z, *q[:4]))
    return d
def water_of(X, Z):
    d = np.full(X.shape, 1e3)
    for _, l, w in STREAMS:
        a, t = along(l, X, Z, 60.); d = np.minimum(d, a - np.interp(t, np.linspace(0, 1, len(w)), w))
    d = d + 1.4 * (FINE(X * .5, Z * .5) - .5)
    for x, z, rx, rz in [LAKE] + SALT + BOGS: d = np.minimum(d, (np.hypot((X - x) / rx, (Z - z) / rz) - 1 + .2 * (ROLL(X * 1.7, Z * 1.7) - .5)) * min(rx, rz))
    d = np.minimum(d, np.maximum(Z - SEA[2] - 9 * (ROLL(X * 1.2, Z * .2) - .5), np.abs(X - SEA[0]) - SEA[1]))
    isle = ISLAND[2] - np.hypot(X - ISLAND[0], Z - ISLAND[1]); return np.where(isle > -20, np.maximum(d, isle), d)
def make_lanes():
    """Ways to everything that stands off the roads: one search from all the roads outwards, on a net of three metres."""
    g = 3.; n = int(2 * HALF / g) + 1; a = np.arange(n) * g - HALF; X, Z = np.meshgrid(a, a); line = np.full(X.shape, 1e3)
    for w, l in ROADS_P.values(): line = np.minimum(line, along(l, X, Z)[0])
    walls = near_boxes(X, Z, [f for f in FLATS if f[2] > 6]); huts = near_boxes(X, Z, [(p['x'], p['z'], 4.5, 4.5) for p in SMALL]); wet = water_of(X, Z)
    shut = (wet < 2.5) | (walls < 1.6) | (huts < 1.) | (np.hypot(X - QUARRY[0] - 6, Z - QUARRY[1] - 4) < 31)
    cost = 1 + 2. * (near_boxes(X, Z, [q[1:] for q in FIELDS]) < 1) + .5 * FINE(X, Z); far = np.full(X.shape, 1e9); back = {}
    heap = [(0., int(j), int(i)) for j, i in zip(*np.nonzero((line < 2.2) & (wet > 2)))]
    for _, j, i in heap: far[j, i] = 0
    while heap:
        d, j, i = heapq.heappop(heap)
        if d > far[j, i]: continue
        for b, c in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            q, r = j + b, i + c
            if 0 <= q < n and 0 <= r < n and not shut[q, r]:
                e = d + math.hypot(b, c) * cost[q, r]
                if e < far[q, r]: far[q, r] = e; back[q, r] = (j, i); heapq.heappush(heap, (e, q, r))
    goals = [(m, gx - 3 * wx, gz - 3 * wz, (gx + 4 * wx, gz + 4 * wz), 4.5) for m, x, z, (gx, gz), (wx, wz) in LOTS]
    goals += [(p['name'], p['x'], p['z'], None, 9.) for p in SMALL]
    for name, x, z, end, reach in goals:
        q = np.where(np.hypot(X - x, Z - z) < reach, far, 1e9); j, i = np.unravel_index(int(q.argmin()), q.shape)
        if q[j, i] > 1e8: print('no lane to', name); continue
        way = [(j, i)]
        while way[-1] in back: way.append(back[way[-1]])
        pts = [(float(a[c]), float(a[b])) for b, c in way][::-1]; pts[0] = nearest_road(*pts[0])[1:]
        if len(pts) > 2: pts = [pts[0]] + pts[2:-1:3] + [pts[-1]]
        if end: pts.extend([(x, z), end])
        if len(pts) > 1: ROADS_P['до: ' + name] = (.9, curve(pts))
make_lanes()

# ------------------------------------------------------------------ the ground
SITES = []
def fields(X, Z):
    f = {}; road = np.full(X.shape, 1e3)
    for w, l in ROADS_P.values(): road = np.minimum(road, along(l, X, Z, 26.)[0] - w)
    f['road'] = road + .35 * (FINE(X, Z) - .5); f['water'] = water_of(X, Z)
    f['flat'] = near_boxes(X, Z, FLATS); f['land'] = near_boxes(X, Z, [(x, z, LANDS_HX, LANDS_HZ) for _, x, z in LANDS])
    f['field'] = np.full(X.shape, 1e3)
    for _, x, z, a, b, _ in FIELDS: f['field'] = np.minimum(f['field'], boxed(X, Z, x, z, a, b))
    site = np.full(X.shape, 1e3)
    for k in SITES: site = np.minimum(site, np.hypot(X - k[1], Z - k[2]))
    f['site'] = site; f['edge'] = np.maximum(np.abs(X), np.abs(Z)) - HALF
    r = np.hypot(X - QUARRY[0] - 6, (Z - QUARRY[1] - 4) * 1.1); o = np.hypot(X - QUARRY[0] + 3, (Z - QUARRY[1] + 8) * 1.05)
    f['rock'] = np.maximum(r - 26, 16 - o) + 2.6 * (FINE(X * .7, Z * .7) - .5); f['pit'] = o - 16
    f['cross'] = np.minimum.reduce([np.hypot(X - c[0], Z - c[1]) - c[2] for c in CROSS])
    f['ford'] = np.minimum.reduce([np.hypot(X - c[0], Z - c[1]) - c[2] for c in CROSS if c[3] == 'ford'])
    return f
def swell(X, Z, water):
    """The broad hills that roads and towns lie on."""
    return 7.5 * per_zone(P['hills'], X, Z) * st(.25, .85, HILL(X, Z)) * st(5, 60, water) * st(16, 60, np.hypot(X - QUARRY[0], Z - QUARRY[1]))
def height(X, Z, f):
    # Roads and building pads share a datum. Let hills rise gradually outside them.
    h = swell(X, Z, f['water']) * st(2, 32, f['road']) * st(2, 30, f['flat'])
    calm = st(2, 16, f['road']) * st(2, 20, f['water']) * st(2, 16, f['flat']) * st(3, 12, f['site']) * st(-2, 12, f['field'])
    h = h + calm * (.3 + .8 * per_zone(P['hills'], X, Z)) * np.maximum(0, ROLL(X, Z) - .42) * 12
    for x, z, r, t in KURGANS: h = h + t * st(1, 0, np.hypot(X - x, Z - z) / r) * st(1.5, 5, f['road']) * st(1, 6, f['flat'])
    far = np.maximum(0, f['edge'] - 3); h = h + st(0, 38, far) * (9 + 16 * ROLL(X * .8, Z * .8)) * (1 - .94 * st(44, 2, f['road'])) * st(4, 44, f['water'])
    h = h * np.where(f['pit'] < 0, 1 - st(0, -3, f['pit']), 1) + 7.5 * st(0, -3.4, f['rock']) * (.8 + .5 * FINE(X * .5, Z * .5))
    bed = -.6 - 1.6 * st(0, -9, f['water']); ford = st(5., 2.5, f['road']) * (f['ford'] < 4); bed = bed * (1 - ford) - .38 * ford
    k = st(.6, -3., f['water']); return h * (1 - k) + bed * k
def wood(X, Z, f):
    w = st(.60, .72, WOOD(X, Z) + .16 * (per_zone(P['wood'], X, Z) - .3)) * st(.03, .2, per_zone(P['wood'], X, Z)) * .8
    for _, x, z, a, b, _ in WOODS: w = np.maximum(w, st(1.08, .82, np.hypot((X - x) / a, (Z - z) / b) + .5 * (WOOD(X * 1.3, Z * 1.3) - .5)))
    return w * st(1.2, 5, f['road']) * st(1.5, 4.5, f['water']) * st(.5, 5, f['flat']) * st(1, 5, f['field']) * st(2.4, 5, f['site']) * ((f['pit'] > 1) & (f['rock'] > 1.5))
def yards(X, Z):
    """Trodden ground: squares of the towns and the yards of single places."""
    d = np.full(X.shape, 1e3)
    for T in TOWNS:
        d = np.minimum(d, np.hypot((X - T['at'][0]) / 1.25, Z - T['at'][1]) - .52 * T['hz'])
        for hx, hz, to in T['houses']: d = np.minimum(d, boxed(X, Z, hx, hz, 4.5, 4.))
    for p in SMALL: d = np.minimum(d, np.hypot(X - p['x'], Z - p['z']) - 6.)
    return d + 1.8 * (FINE(X * .8, Z * .8) - .5)
def paint(X, Z, f, slope):
    """grass, forest grass, dry steppe, forest floor | trodden earth, sand, rock, cut meadow"""
    w = wood(X, Z, f); g = np.zeros(X.shape + (8,)); n = FINE(X * 1.4, Z * 1.4); g[..., 0] = 1
    def lay(i, a):
        a = np.clip(a, 0, 1); g[:] = g * (1 - a[..., None]); g[..., i] += a
    lay(2, st(.35, .75, per_zone(P['dry'], X, Z) + .5 * (DRY0(X, Z) - .5)) * .92)
    lay(1, np.maximum(st(.15, .6, w), .75 * per_zone(P['wood'], X, Z) * st(.4, .6, DRY0(X + 50, Z))))
    lay(3, st(.55, .95, w) * st(.35, .7, n) * .75); lay(7, st(1, -1, f['land']) * .85)
    for _, x, z, a, b, up in FIELDS:        # strips, every one with its own crop
        d = boxed(X, Z, x, z, a, b); t = ((X - x if up else Z - z) + 220) / 5.5; i = t.astype(int); on = st(.6, -.4, d); crop = (i * 7 + int(abs(x))) % 3; edge = st(.5, .42, np.abs(t - i - .5))
        for c, l in ((0, 2), (1, 4), (2, 7)): lay(l, on * (crop == c) * edge * .9)
    lay(6, st(.75, 1.1, slope) * st(-1, 1, f['water'])); lay(4, st(.5, -1.5, f['pit']) * .75 * (f['rock'] > -1)); lay(6, st(.6, -.6, f['rock']))
    lay(5, st(2.2, .6, f['water'] + 1.2 * (n - .5))); lay(4, st(.35, -.35, np.minimum(f['road'], yards(X, Z)) + .5 * (n - .5)) * st(-4.2, -2.4, f['water']))
    return g

# ------------------------------------------------------------------ work places first, the ground makes room for them
g = np.random.default_rng(47)
for kind, n, (cx, cz), r in WORK:
    made = tries = 0
    while made < n and tries < 2000:
        a = g.uniform(0, 6.283, 50); d = r * np.sqrt(g.random(50)); x, z = cx + d * np.cos(a), cz + d * np.sin(a); f = fields(x, z); tries += 50
        ok = np.minimum.reduce([f['road'] - 1.8, f['water'] - 3, f['rock'] - 1.6, f['flat'] - 2, f['field'] - 1, -4 - f['edge']]) > 0
        for u, v in zip(x[ok], z[ok]):
            if made < n and all(math.hypot(u - k[1], v - k[2]) >= (4.6 if kind == 'Timber' else 3.4) for k in SITES): SITES.append((kind, round(float(u), 2), round(float(v), 2))); made += 1
    if made < n: print('only', made, 'of', n, kind, cx, cz)
def grid(n, mid):
    a = (np.arange(n) + .5) / n * FULL - FULL / 2 if mid else np.arange(n) / (n - 1) * FULL - FULL / 2
    return np.meshgrid(a, a)
X, Z = grid(HRES, False); F = fields(X, Z); H = height(X, Z, F)
if not QUICK: np.clip((H - LOW) / (HIGH - LOW) * 65535 + .5, 0, 65535).astype('<u2').tofile(os.path.join(OUT, 'height.raw'))
gy, gx = np.gradient(H, FULL / (HRES - 1)); S0 = np.hypot(gx, gy)
sample = lambda A, x, z: A[np.clip(((z + FULL / 2) / FULL * (HRES - 1) + .5).astype(int), 0, HRES - 1), np.clip(((x + FULL / 2) / FULL * (HRES - 1) + .5).astype(int), 0, HRES - 1)]
def exact(x, z, A=None):
    A = H if A is None else A; u = np.clip((np.asarray(x) + FULL / 2) / FULL * (HRES - 1), 0, HRES - 1.001); v = np.clip((np.asarray(z) + FULL / 2) / FULL * (HRES - 1), 0, HRES - 1.001)
    i, j = u.astype(int), v.astype(int); u, v = u - i, v - j
    return (A[j, i] * (1 - u) + A[j, i + 1] * u) * (1 - v) + (A[j + 1, i] * (1 - u) + A[j + 1, i + 1] * u) * v

# ------------------------------------------------------------------ the checks of the plan. LAND47_CHECK=1 stops after them
FAILS = []
def check(name, bad, note=''):
    print(('FAIL ' if bad else 'ok   ') + name, note)
    for b in bad[:14]: print('      ', b)
    FAILS.extend((name, b) for b in bad)
def at(p, key):
    return float(fields(np.array([float(p[0])]), np.array([float(p[1])]))[key][0])
def flood(mask, seed):
    on = np.zeros(mask.shape, bool); on[seed] = True; stack = [seed]; h, w = mask.shape
    while stack:
        j, i = stack.pop()
        for a, b in ((j + 1, i), (j - 1, i), (j, i + 1), (j, i - 1)):
            if 0 <= a < h and 0 <= b < w and mask[a, b] and not on[a, b]: on[a, b] = True; stack.append((a, b))
    return on
def check_plan():
    a = np.arange(-HALF, HALF + .5, 1.); x, z = np.meshgrid(a, a); q = fields(x, z)
    way = (q['road'] < .3) & ((q['water'] > 0) | (q['cross'] < 3))
    ys, xs = np.nonzero(way); s = int(np.argmin(np.hypot(xs - HALF, ys - HALF - 330)))
    net = flood(way, (ys[s], xs[s]))
    ny, nx = np.nonzero(net)
    far = [(p['name'], p['kind'], round(float(np.hypot(nx - HALF - p['x'], ny - HALF - p['z']).min()), 1)) for p in PLACES]
    check('zones: by road from every one to every one', [f for f in far if f[1] == 'zone' and f[2] > 12])
    check('other places: a road or a lane to every one', [f for f in far if f[1] != 'zone' and f[2] > (17 if f[1] in ('land', 'town') else 10)])
    steep, wet = [], []
    for n, (w, l) in ROADS_P.items():
        l = l[np.abs(l).max(1) < HALF]; y = exact(l[:, 0], l[:, 1]); deck = np.min([np.hypot(l[:, 0] - c[0], l[:, 1] - c[1]) - c[2] - 3 for c in CROSS if c[3] == 'bridge'], 0) < 0; y = np.where(deck, np.maximum(0, y), y); run = np.hypot(*np.diff(l, axis=0).T)
        ang = np.degrees(np.arctan(np.abs(np.diff(y)) / np.maximum(run, 1e-6))); i = int(ang.argmax())
        if ang[i] > 12: steep.append((n, round(float(ang[i]), 1), l[i].round().tolist()))
        f = fields(l[:, 0], l[:, 1]); b = (f['water'] < 0) & (f['cross'] >= 3)
        if b.any(): wet.append((n, int(b.sum()), l[b][0].round().tolist(), l[b][-1].round().tolist()))
    check('roads: no steeper than 12 degrees', steep); check('roads: cross water only at a bridge or a ford', wet)
    boxes = [(n, bx, bz, LANDS_HX, LANDS_HZ, 'land') for n, bx, bz in LANDS] + [(T['name'], *T['at'], T['hx'], T['hz'], 'town') for T in TOWNS]
    rough, wet, onroad, cross = [], [], [], []
    for n, bx, bz, hx, hz, kind in boxes:
        gx, gz = np.meshgrid(np.linspace(bx - hx, bx + hx, 25), np.linspace(bz - hz, bz + hz, 25)); y = exact(gx, gz); f = fields(gx, gz)
        if y.max() - y.min() > .6: rough.append((n, round(float(y.max() - y.min()), 2)))
        if f['water'].min() < 1: wet.append((n, round(float(f['water'].min()), 1)))
        inner = (np.abs(gx - bx) < hx - 5) & (np.abs(gz - bz) < hz - 5)       # the drive ends just behind the gate
        if kind == 'land' and f['road'][inner].min() < .3: onroad.append((n, round(float(f['road'].min()), 1)))
    for i, p in enumerate(boxes):
        cross += [(p[0], r[0]) for r in boxes[i + 1:] if abs(p[1] - r[1]) < p[3] + r[3] + 2 and abs(p[2] - r[2]) < p[4] + r[4] + 2]
        cross += [(p[0], n) for n, fx, fz in FIRMS + OUTPOSTS if abs(fx - p[1]) < p[3] + 5 and abs(fz - p[2]) < p[4] + 5]
        cross += [(p[0], d[0]) for d in FIELDS if abs(d[1] - p[1]) < p[3] + d[3] and abs(d[2] - p[2]) < p[4] + d[4]]
    check('towns and lots: even ground', rough); check('towns and lots: not in water', wet)
    check('lots: not on a road', onroad); check('towns, lots, firms: not on each other', cross)
    bad = []
    for n, px, pz, r in [(n, a, b, 5.) for n, a, b in FIRMS + OUTPOSTS] + [('house of ' + T['name'], h[0], h[1], 4.5) for T in TOWNS for h in T['houses']]:
        w, d = at((px, pz), 'water'), at((px, pz), 'road')
        if w < r or d < r - 2.2: bad.append((n, px, pz, 'water %.1f road %.1f' % (w, d)))
    check('buildings: not in water, not on a road', bad)
    check('zones and small places: not in water', [(p['name'], round(at((p['x'], p['z']), 'water'), 1)) for p in PLACES if p['kind'] in ('zone', 'sat') and at((p['x'], p['z']), 'water') < 2])
    gap = []
    for i in range(25):
        for j in [i + 5] * (i < 20) + [i + 1] * (i % 5 < 4):
            A, B = ZONES[i][0], ZONES[j][0]; d = min(math.dist(p, q) for p in HEARTS[A] for q in HEARTS[B])
            if d > 150: gap.append((A, B, round(d)))
    check('neighbour zones: places no further than 150 m', gap)
    left = [(p['x'], p['z']) for p in PLACES]; seen = [left.pop()]; worst = 0
    while left:
        d, i = min((min(math.dist(p, s) for s in seen), i) for i, p in enumerate(left)); worst = max(worst, d); seen.append(left.pop(i))
    check('chain of all places: no step over 150 m', [worst] if worst > 150 else [], '(longest %.0f m)' % worst)
    check('hearts: each inside its own square', [ZONES[i][0] for i in range(25) if max(abs(HEARTS[ZONES[i][0]][0][0] + 320 - 160 * (i % 5)), abs(HEARTS[ZONES[i][0]][0][1] - 320 + 160 * (i // 5))) > 80])
    check('unique plots', [] if len(WHOSE) == len(LANDS) else ['duplicate name'])
    for players in (1, 5, 50):
        demand = players if players <= 5 else math.ceil(players / len(CENTRES))  # solo or group together; full server split across five countries
        missing = []
        for country, town in CENTRES.items():
            nearby = [name for name, x, z, gate, _ in LOTS if WHOSE[name] == country
                      and math.dist((x, z), HEARTS[town][0]) <= 150
                      and net[round(gate[1] + HALF), round(gate[0] + HALF)]]
            if len(nearby) < demand:
                missing.append((country, len(nearby), demand))
        check(f'{players} players: reachable plots near towns', missing)

check_plan()
if QUICK or FAILS: raise SystemExit(1 if FAILS else 0)

# ------------------------------------------------------------------ the paint
x, z = grid(SRES, True); f = fields(x, z); Pp = paint(x, z, f, sample(S0, x, z)); FP = f; W = wood(x, z, f)
p8 = np.round(Pp * 255); png(os.path.join(OUT, 'splat0.png'), p8[..., :4]); png(os.path.join(OUT, 'splat1.png'), p8[..., 4:])

# ------------------------------------------------------------------ trees and stones
KINDS = ['Fir_A', 'Fir_B', 'Tree_Oak', 'Tree_Linden', 'Tree_Birch', 'Bush', 'Outcrop', 'Stump', 'RiverStone']
def species(x, z, f, g):
    """The great woods have their own trees, the rest follow the country."""
    side = nature(x, z); fir = np.select([side == 'Tsar', side == 'Crown', side == 'Host'], [.6, .2, .12], 0.); birch = np.select([side == 'Tsar', side == 'Host', side == 'Sich'], [.3, .3, .35], .08); oak = np.full(x.size, .55)
    for n, cx, cz, a, b, share in WOODS: on = np.hypot((x - cx) / a, (z - cz) / b) < 1.15; fir[on] = share; birch[on] = .04; oak[on] = .85
    wet = f['water'] < 12; birch[wet] = .7; r = g.random(x.size); q = g.random(x.size)
    return np.where(r < fir, np.where(q < .6, 0, 1), np.where(r < fir + (1 - fir) * birch, 4, np.where(q < oak, 2, 3)))
def one(kind): return lambda x, z, f, g: np.full(x.size, kind)
def grow(step, chance, pick, size, seed):
    g = np.random.default_rng(seed); n = int(FULL / step); a = np.arange(n) * step - FULL / 2 + step / 2; x, z = np.meshgrid(a, a)
    x = x.ravel() + g.uniform(-.42, .42, n * n) * step; z = z.ravel() + g.uniform(-.42, .42, n * n) * step; k = (np.abs(x) < HALF + RIM - 2) & (np.abs(z) < HALF + RIM - 2); x, z = x[k], z[k]
    f = fields(x, z); k = g.random(x.size) < chance(x, z, f); x, z = x[k], z[k]; f = {n: v[k] for n, v in f.items()}
    return list(zip(pick(x, z, f, g), x, z, exact(x, z), g.uniform(*size, x.size), g.uniform(0, 360, x.size)))
def free(f, m): return (f['road'] > m) & (f['water'] > m) & (f['flat'] > m) & (f['field'] > m) & (f['site'] > m) & (f['pit'] > 3) & (f['rock'] > 2.6)
trees = []
for n, (w, l) in ROADS_P.items():       # the roads of the Commonwealth are planted with lindens on both sides
    if n.startswith('до: '): continue
    run = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(l, axis=0).T))]); at_ = np.arange(4, run[-1] - 4, 9.); q = np.stack([np.interp(at_, run, l[:, i]) for i in (0, 1)], 1); e = np.stack([np.interp(at_ + 1, run, l[:, i]) for i in (0, 1)], 1) - q; e /= np.hypot(*e.T)[:, None]
    for turn in (-1, 1):
        x, z = q[:, 0] - turn * e[:, 1] * (w + 2.6), q[:, 1] + turn * e[:, 0] * (w + 2.6); f = fields(x, z); k = (nature(x, z) == 'Crown') & free(f, 1.6) & (f['edge'] < 0)
        trees += [(3, a, b, float(exact(a, b)), 1.05, (a * 37 + b * 91) % 360) for a, b in zip(x[k], z[k])]
trees += grow(3.6, lambda x, z, f: wood(x, z, f) * np.where(f['edge'] > 4, .36, .60), species, (.86, 1.34), 471)
trees += grow(4.6, lambda x, z, f: (lambda w: st(.02, .3, w) * st(.95, .5, w))(wood(x, z, f)) * .42 * (f['edge'] < 0), one(5), (.8, 1.35), 472)
trees += grow(13., lambda x, z, f: .16 * free(f, 4) * (f['edge'] < 2) * (nature(x, z) != 'Khan'), species, (1., 1.4), 473)       # lone trees
trees += grow(6., lambda x, z, f: .10 * free(f, 3) * (f['edge'] < 2) * st(.4, .6, KIND(x * 3, z * 3)), one(5), (.7, 1.2), 477)      # bushes of the open land
trees += grow(6., lambda x, z, f: .5 * free(f, 1.5) * (f['water'] < 9) * (f['edge'] < 2) * (nature(x, z) != 'Khan'), one(4), (.8, 1.2), 478)      # willows and birches by the water
trees += grow(9., lambda x, z, f: .06 * free(f, 3) * (f['edge'] < 4), lambda x, z, f, g: np.where((g.random(x.size) < .4) | (nature(x, z) == 'Khan'), 6, 7), (.7, 1.25), 474)
trees += grow(3.4, lambda x, z, f: .8 * (f['rock'] < 2.4) * (f['rock'] > .5) * (f['pit'] > -2) * (f['road'] > 1.5), one(6), (.9, 1.9), 475)
trees += grow(2.6, lambda x, z, f: .30 * (f['water'] < .5) * (f['water'] > -1.6) * (f['cross'] > 3) * (f['edge'] < 6), one(8), (.6, 1.7), 476)
trees += grow(3.2, lambda x, z, f: .55 * (f['water'] < -1) * (np.hypot(x - RAPIDS[0], z - RAPIDS[1]) < RAPIDS[2]) * (f['cross'] > 5), one(8), (2.2, 4.2), 479)       # the rapids
kept = []; cell = {}
for t in trees:  # nothing grows into another thing
    k, tx, tz = t[:3]; r = {5: .7, 6: 1.1, 7: .5, 8: .3}.get(int(k), 1.05); c = (int(tx // 4), int(tz // 4))
    if any(math.hypot(tx - ox, tz - oz) < r + o for i in (-1, 0, 1) for j in (-1, 0, 1) for o, ox, oz in cell.get((c[0] + i, c[1] + j), ())): continue
    cell.setdefault(c, []).append((r, tx, tz)); kept.append(t)
trees = kept; tx, tz, tk = (np.array([float(t[i]) for t in trees]) for i in (1, 2, 0)); f = fields(tx, tz); dry = tk < 8
check('trees: none in water', [(int(k), round(a), round(b)) for k, a, b in zip(tk[dry & (f['water'] < .5)], tx[dry & (f['water'] < .5)], tz[dry & (f['water'] < .5)])])
check('trees: none on a road, in a town, on a lot or a field', [(int(k), round(a), round(b)) for k, a, b, m in zip(tk, tx, tz, np.minimum(np.minimum(f['road'], f['flat']), f['field'])) if m < 0 and k < 8])
# grass on every metre: 0 none, 1 meadow, 2 dry steppe, 3 forest, 4 reeds
n = int(FULL); a = np.arange(n) + .5 - FULL / 2; x, z = np.meshgrid(a, a); f = fields(x, z); w = wood(x, z, f); sort = np.ones(x.shape, np.uint8)
sort[per_zone(P['dry'], x, z) + .5 * (DRY0(x, z) - .5) > .55] = 2; sort[w > .45] = 3
sort[(yards(x, z) < .35) | (f['road'] < .45) | (f['water'] < 1.1) | (f['rock'] < .8) | (f['pit'] < .5) | (f['edge'] > 14) | (f['field'] < 0)] = 0
marsh = per_zone(P['marsh'], x, z); sort[(f['water'] < .9 + 5 * marsh) & (f['water'] > -1.3 - 2 * marsh) & (FINE(x * .35, z * .35) > .50 - .2 * marsh) & (f['cross'] > 4) & (f['edge'] < 4) & (f['road'] > 1) & (f['flat'] > 1)] = 4
with open(os.path.join(OUT, 'woods.bytes'), 'wb') as o:
    o.write(struct.pack('<4sIIf', b'WOOD', len(trees), n, FULL))
    for k, tx, tz, ty, q, r in trees: o.write(struct.pack('<Bfffff', int(k), tx, ty, tz, q, r))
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
def blocks(step=4.):
    """Bodies people cannot enter: rows of deep water, open at every bridge and ford."""
    out = []; a = np.arange(-HALF - 8, HALF + 8, .5)
    for z in np.arange(-HALF - 8, HALF + 8, step) + step / 2:
        x = a; f = {key: exact(x, z, F[key]) for key in ('water', 'cross')}; on = np.concatenate([[False], (f['water'] < -1.6) & (f['cross'] > 1.5), [False]]); e = np.flatnonzero(on[1:] != on[:-1])
        for i, j in zip(e[::2], e[1::2]):
            if j - i > 2: out.append(dict(x=round(float(x[i] + x[j - 1]) / 2, 2), z=round(float(z), 2), wide=round((j - i) * .5, 2), long=step + .1, turn=0.))
    return out
beasts = []
for breed, n, (cx, cz) in BEASTS:
    first = len(beasts); g = np.random.default_rng(abs(int(cx * 31 + cz)))
    while len(beasts) < first + n:
        x, z = cx + g.uniform(-4, 4), cz + g.uniform(-4, 4); f = fields(np.array([x]), np.array([z]))
        if min(f['water'][0], f['road'][0], f['flat'][0], f['field'][0]) < 3: cx += g.uniform(-2, 2); cz += g.uniform(-2, 2); continue
        beasts.append(dict(breed=breed, x=round(x, 2), z=round(z, 2), group=first))
GAME = {'Sich': 'Free', 'None': ''}       # Side of the game has no Sich: its people are Free (Folk/Sides.cs)
side = lambda q: GAME.get(q, q)
P2 = lambda l: [[round(float(u), 2) for u in q] for q in l]
flow = lambda l, w: [dict(x=round(float(p[0]), 2), z=round(float(p[1]), 2), half=round(float(h), 2)) for p, h in zip(l, w)]
by = {k: next(c for c in CROSS if c[4] == n) for k, n in (('bridge', 'Дніпровський міст'), ('ford', 'Лозовий Брід'))}
around = lambda *p: float(fields(np.array([float(p[0])]), np.array([float(p[1])]))['road'][0])
world = dict(half=HALF, rim=RIM, low=LOW, high=HIGH, water=WATER, heightSize=HRES, paintSize=SRES, layers=list(TILES), kinds=KINDS,
 river=flow(RIV_P, RIV_W), lake=dict(x=LAKE[0], z=LAKE[1], rx=LAKE[2] + 4, rz=LAKE[3] + 4), bridge=dict(x=by['bridge'][0], z=by['bridge'][1]), ford=dict(x=by['ford'][0], z=by['ford'][1]), blocks=blocks(),
 lands=[dict(name=n, x=x, z=z, hx=LANDS_HX, hz=LANDS_HZ, gateX=float(q[0]), gateZ=float(q[1]), inX=w[0], inZ=w[1], crown=WHOSE[n] == 'Crown', side=side(WHOSE[n])) for n, x, z, q, w in LOTS],
 wide=[dict(name=T['name'], side=side(T['side']), x=T['at'][0], z=T['at'][1], hx=T['hx'], hz=T['hz'], gate=list(T['gates'][0]) if T['gates'] else None, houses=[['House%d' % i, *h] for i, h in enumerate(T['houses'])]) for T in TOWNS],
 oldSites=0, oldBeasts=0, sites=[dict(kind=k, x=x, z=z, y=round(float(exact(x, z)), 3)) for k, x, z in SITES], beasts=beasts,
 places=[dict(name=FIRM_NAMES.get(p['name'], p['name']), x=p['x'], z=p['z'], r=p['r'], chart=p['kind'] in ('zone', 'town'), side=side(p['side']), kind=p['kind']) for p in PLACES if p['kind'] != 'land'],
 props=[dict(name=n, x=x, z=z) for n, x, z in PROPS], kurgans=[dict(x=x, z=z, r=r) for x, z, r, _ in KURGANS], quarry=dict(x=QUARRY[0], z=QUARRY[1]),
 # new in block 47
 streams=[dict(name=n, line=flow(l, w)) for n, l, w in STREAMS[1:]], salt=[dict(x=x, z=z, rx=a, rz=b) for x, z, a, b in SALT], bogs=[dict(x=x, z=z, rx=a, rz=b) for x, z, a, b in BOGS], sea=dict(x=SEA[0], half=SEA[1], z=SEA[2]),
 island=dict(x=ISLAND[0], z=ISLAND[1], r=ISLAND[2]), crossings=[dict(name=n, x=x, z=z, half=r, kind=k) for x, z, r, k, n in CROSS],
 zones=[dict(name=n, gives=res, side=side(SIDE[i // 5][i % 5]), nature=NATURE[i // 5][i % 5], note=NOTE.get(n, ''), x=-320 + 160 * (i % 5), z=320 - 160 * (i // 5), half=80, heart=HEARTS[n][0], small=HEARTS[n][1]) for i, (n, res) in enumerate(ZONES)],
 towns=[dict(name=T['name'], gates=T['gates'], wall=T['wall']) for T in TOWNS], firms=[dict(id=n, x=x, z=z) for n, x, z in FIRMS], outposts=[dict(name=n, x=x, z=z) for n, x, z in OUTPOSTS],
 fields=[dict(name=n, x=x, z=z, hx=a, hz=b, north=bool(u)) for n, x, z, a, b, u in FIELDS], woods=[dict(name=n, x=x, z=z, rx=a, rz=b) for n, x, z, a, b, _ in WOODS],
 roads=[dict(name=n, half=w, line=P2(l)) for n, (w, l) in ROADS_P.items()])
check('windmills, wells and crosses: not in water, not on a road', [q for q in PROPS if at(q[1:], 'water') < 3 or around(*q[1:]) < .8])
json.dump(world, open(os.path.join(OUT, 'world.json'), 'w', encoding='utf8'), ensure_ascii=False, indent=0)
json.dump([dict(w=w, line=P2([p for p in l if max(abs(p[0]) - 34, abs(p[1]) - 32) < 0])) for w, l in ROADS_P.values() if any(max(abs(p[0]) - 32, abs(p[1]) - 30) < 0 for p in l)], open(os.path.join(OUT, 'exits.json'), 'w'))
def ripples(n=512):
    h = np.zeros((n, n)); g = np.random.default_rng(4); t = np.arange(n) / n * 2 * np.pi; x, z = np.meshgrid(t, t)
    for i in range(26):
        a, b = g.integers(-9, 10, 2)
        if a or b: h += np.sin(a * x + b * z + g.uniform(0, 6.3)) / (3 + math.hypot(a, b))
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 7; dz = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 7; k = 1 / np.sqrt(1 + dx * dx + dz * dz); return np.stack([-dx * k * .5 + .5, -dz * k * .5 + .5, k * .5 + .5], -1)
png(os.path.join(OUT, 'Ripples.png'), ripples() * 255)

# ------------------------------------------------------------------ the map: Chart.png for the game, map.png with zones and names for the owner
bits = np.unpackbits(np.frombuffer(zlib.decompress(base64.b64decode(FONT['bits'])), np.uint8))[:FONT['high'] * sum(FONT['wide'])].reshape(FONT['high'], -1).astype(float)
GLYPH = {c: bits[:, a:a + w] for c, a, w in zip(FONT['chars'], np.cumsum([0] + FONT['wide']), FONT['wide'])}
def word(text, size):
    """Letters as a mask, first row on top."""
    m = np.concatenate([GLYPH.get(c, GLYPH[' ']) for c in text], 1); k = size / 36; h, w = max(1, int(m.shape[0] * k)), max(1, int(m.shape[1] * k)); s = 4
    y = np.minimum(((np.arange(h * s) + .5) / s / k).astype(int), m.shape[0] - 1); x = np.minimum(((np.arange(w * s) + .5) / s / k).astype(int), m.shape[1] - 1); return m[y][:, x].reshape(h, s, w, s).mean((1, 3))
INK = '3A2A1C'; SHADE = {'Crown': 'C0392B', 'Host': '3E8E4F', 'Tsar': '7A4FA3', 'Khan': 'D8902A', 'Sich': '2C7FB8', 'Free': 'E0C341', 'None': '8A8A84'}
class Map:
    def __init__(m, n=2048):
        m.n = n; m.k = n / (2 * HALF); a = (np.arange(n) + .5) / m.k - HALF; m.X, m.Z = np.meshgrid(a, a); m.boxes = []
        i = np.clip(((a + FULL / 2) / FULL * SRES).astype(int), 0, SRES - 1); m.f = {k: v[i][:, i] for k, v in FP.items()}; m.w = W[i][:, i]; m.h = exact(m.X, m.Z); m.dry = per_zone(P['dry'], m.X, m.Z)
    def px(m, x, z): return int((x + HALF) * m.k), int((z + HALF) * m.k)
    def rect(m, x0, x1, z0, z1, fill, line=INK):
        (a, b), (c, d) = m.px(x0, z0), m.px(x1, z1); m.c[max(b, 0):d, max(a, 0):c] = C(line); m.c[max(b, 0) + 2:d - 2, max(a, 0) + 2:c - 2] = C(fill)
    def text(m, x, z, t, size, ink=INK, halo='F6EBCB', move=True):
        """Written round a point; steps aside when the place is taken."""
        q = word(t, size); h, w = q.shape; u, v = m.px(x, z); best = None
        for dy in (0, 14, -14, 26, -26, 40, -40, 56, -56) if move else (0,):
            for dx in (0, 30, -30, 60, -60, 90, -90) if move else (0,):
                a = min(max(u - w // 2 + dx, 6), m.n - w - 6); b = min(max(v - h // 2 + dy, 6), m.n - h - 6); over = sum(max(0, min(a + w, r[2]) - max(a, r[0])) * max(0, min(b + h, r[3]) - max(b, r[1])) for r in m.boxes); cost = over * 10 + abs(dx) + abs(dy)
                if best is None or cost < best[0]: best = (cost, a, b)
        _, a, b = best; m.boxes.append((a, b, a + w, b + h)); q = np.pad(q[::-1], 3); r = q.copy()
        for i in range(-3, 4):
            for j in range(-3, 4):
                if i * i + j * j < 11: r = np.maximum(r, np.roll(np.roll(q, i, 0), j, 1))
        s = m.c[b - 3:b + h + 3, a - 3:a + w + 3]; s[:] = mix(mix(s, C(halo), r * .85), C(ink), q)
    def ground(m):
        X, Z, f = m.X, m.Z, m.f; c = np.broadcast_to(C('E9D9AE'), X.shape + (3,)).copy(); c = mix(c, C('DCC27E'), st(.4, .8, m.dry) * .8); c = mix(c, C('BCC88E'), st(.35, .1, m.dry) * .7); c = mix(c, C('9DB071'), st(.1, .7, m.w) * .85)
        for _, x, z, a, b, up in FIELDS: d = boxed(X, Z, x, z, a, b); t = np.mod(X if up else Z, 7); c = mix(c, C('D9A93F'), (d < 0) * .75); c = mix(c, C('A8743A'), (d < 0) * (t < 1.6) * .8)
        gz, gx = np.gradient(m.h, 1 / m.k); c = c * (1 - np.clip(gx * .6 - gz * .6, -.18, .32))[..., None]; c = mix(c, C('A9A294'), st(.8, -.8, f['rock'])); w = f['water']
        c = mix(c, C('7FB0BD'), st(.7, -.3, w)); c = mix(c, C('5F98AD'), st(-3, -12, w) * .8); c = mix(c, C('3F6670'), st(1.1, .2, np.abs(w + .1)) * .9)
        for x, z, a, b in SALT: c = mix(c, C('F4F1EA'), (np.hypot((X - x) / (a + 4), (Z - z) / (b + 4)) < 1.3) * (w < .6) * .75)
        big = np.full(X.shape, 1e3)
        for n in ('Королівський шлях', 'Путивльський шлях', 'Соляний шлях'): big = np.minimum(big, along(ROADS_P[n][1], X, Z, 9.)[0] - 2.2)
        r = np.minimum(f['road'], big); dry = w > -.4; c = mix(c, C('7A5530'), st(1., .3, r) * dry); c = mix(c, C('E8CB93'), st(-.1, -.5, r) * dry); m.c = c
    def things(m):
        yy, xx = np.mgrid[-6:7, -6:7]
        for i, (k, x, z, *_ ) in enumerate(sorted((t for t in trees if t[0] < 5 and max(abs(t[1]), abs(t[2])) < HALF - 4), key=lambda t: -t[2])):
            if i * 7919 % 100 > 55: continue
            u, v = m.px(x, z); on = (np.abs(xx) < (5 - yy) * .55) & (yy > -4) & (yy < 5) if k < 2 else xx ** 2 + (yy - 1) ** 2 < 14; s = m.c[v - 6:v + 7, u - 6:u + 7]
            if s.shape[:2] == on.shape: rim = on & ~(np.roll(on, 1, 0) & np.roll(on, -1, 0) & np.roll(on, 1, 1) & np.roll(on, -1, 1)); s[on] = C('4F7350' if k < 2 else '7E9A55' if k < 4 else 'A9BE78'); s[rim] = C('3B4C30')
        for x, z, r, kind, _ in CROSS:
            if kind == 'bridge': l = min((l for _, l in ROADS_P.values()), key=lambda l: np.hypot(l[:, 0] - x, l[:, 1] - z).min()); l = l[np.hypot(l[:, 0] - x, l[:, 1] - z) < r + 2]; d = along(l, m.X, m.Z, 6.)[0]; m.c = mix(mix(m.c, C(INK), st(3.4, 3., d)), C('C08A4C'), st(2.6, 2.2, d))
            else: on = (np.hypot(m.X - x, m.Z - z) < r) * (m.f['water'] < .4) * (m.f['road'] < 2.5) * (np.mod(m.X + m.Z, 3) < 1.3); m.c = mix(m.c, C('F0E3BC'), on * .9)
        for x, z, r, _ in KURGANS: d = np.hypot(m.X - x, m.Z - z); m.c = mix(m.c, C('8C6739'), ((np.abs(d - r * .6) < .6) & (np.mod(np.arctan2(m.Z - z, m.X - x) * 8, 1.) < .6)) * .9)
        for T in TOWNS:
            (x, z), a, b = T['at'], T['hx'], T['hz']
            if T['wall']: d = np.abs(np.maximum(np.abs(m.X - x) - a, np.abs(m.Z - z) - b)); d = np.where(np.min([np.hypot(m.X - p, m.Z - q) for p, q in T['gates']], 0) < 4, 9, d); m.c = mix(m.c, C(INK), st(1.5, 1., d)); m.c = mix(m.c, C(SHADE[T['side']]), st(.8, .4, d))
            for hx, hz, to in T['houses']: m.rect(hx - 4.5, hx + 4.5, hz - 3.6, hz + 3.6, 'B4693F')
        for _, x, z in LANDS: q = np.maximum(np.abs(m.X - x) - LANDS_HX, np.abs(m.Z - z) - LANDS_HZ); m.c[(np.abs(q) < .5) & (np.mod(m.X + m.Z, 5) < 3.2)] = C('A32A22')
        for p in SMALL: u = {'sat': '8E6A44', 'firm': '9A5FB8', 'outpost': 'C9352B'}[p['kind']]; m.rect(p['x'] - 3.4, p['x'] + 3.4, p['z'] - 2.8, p['z'] + 2.8, u)
m = Map(); m.ground(); m.things(); png(os.path.join(OUT, 'Chart.png'), m.c * 255)
own = np.array([[C(SHADE[s]) for s in r] for r in SIDE]); j, i = np.clip(((HALF - m.Z) / 160).astype(int), 0, 4), np.clip(((m.X + HALF) / 160).astype(int), 0, 4)
rim = np.minimum(np.abs(np.mod(m.X + HALF + 80, 160) - 80), np.abs(np.mod(m.Z + HALF + 80, 160) - 80)); t = own[j, i]; k = (.17 + .45 * st(6, 0, rim))[..., None]; m.c = m.c * (1 - k) + t * k; m.c[rim < .5] = C(INK)
for q, (n, res) in enumerate(ZONES):
    s = SIDE[q // 5][q % 5]; x, z = -320 + 160 * (q % 5), 320 - 160 * (q // 5); who = COUNTRIES[s]['name'] + (', спірна' if NOTE.get(n) == 'спірна' and s != 'None' else ''); who = 'спірна' if NOTE.get(n) == 'спірна' and s == 'None' else who
    m.text(x, z + 71, n, 26 if len(n) > 20 else 31, move=False); m.text(x, z + 59, who + ': ' + res, 18, ink='5A2D1C', move=False)
for T in TOWNS: m.text(T['at'][0], T['at'][1], T['name'], 24, ink='7A1712')
for n, x, z in LANDS: m.text(x, z, n, 16, ink='8E2018')
for p in SMALL: m.text(p['x'], p['z'] - 7, FIRM_NAMES.get(p['name'], p['name']), 17, ink={'sat': INK, 'firm': '5E2C7D', 'outpost': '9A1C14'}[p['kind']])
for x, z, r, kind, n in CROSS: m.text(x, z - 6, n, 16, ink='1E4A57')
for t, x, z in (('ДНІПРО', 196, 80), ('ДНІПРО', 212, -300), ('Межова річка', -240, 225), ('Лозовий струмок', 90, -208), ('МОРЕ', 60, -396), ('Королівський шлях', -60, 8), ('Путивльський шлях', 5, 225), ('Соляний шлях', 152, -240)): m.text(x, z, t, 19, ink='1E4A57' if 'шлях' not in t else '6B4218')
png(os.path.join(OUT, 'map.png'), m.c * 255)

# ------------------------------------------------------------------ five views from the height of a man: a sketch of the land, not the picture of the game
def scenery():
    """Heights and colours of the ground with simple houses, walls and bridges on it."""
    n = 4096; a = (np.arange(n) + .5) / n * FULL - FULL / 2; k = np.repeat(np.arange(SRES), 2); cols = np.array([t.mean((0, 1)) for t in TILES.values()]); col = np.einsum('ijk,kl->ijl', Pp, cols).astype(np.float32)[k][:, k]
    top = np.empty((n, n), np.float32)
    for i in range(0, n, 256): top[i:i + 256] = exact(*np.meshgrid(a, a[i:i + 256]))
    gz, gx = np.gradient(top, FULL / n); col *= np.clip(1 - .8 * gx + .5 * gz, .6, 1.25)[..., None]; col *= np.random.default_rng(5).uniform(.94, 1.06, (n, n, 1)).astype(np.float32)
    wet = top < WATER; col[wet] = C('6FA3B5') * np.clip(1 + (top[wet] - WATER) * .12, .75, 1)[:, None]; top[wet] = WATER
    def part(x, z, r): i, j = [np.clip(((q + FULL / 2) / FULL * n), 0, n - 1).astype(int) for q in (np.array([x - r, x + r]), np.array([z - r, z + r]))]; s = np.s_[j[0]:j[1], i[0]:i[1]]; return s, *np.meshgrid(a[s[1]], a[s[0]])
    def house(x, z, hx, hz, wall, roof, high=2.6, up=2.6):
        s, X, Z = part(x, z, max(hx, hz) + 2); d = boxed(X, Z, x, z, hx, hz); y = float(exact(x, z)); across, w = (np.abs(Z - z), hz) if hx > hz else (np.abs(X - x), hx); on = d < 0; t = y + high + up * (1 - across / w)
        top[s] = np.where(on, t, top[s]); c = np.where((d > -.45)[..., None], C(wall), C(roof) * (.86 + .28 * (Z > z))[..., None]); c = np.where(((d > -.45) & (np.mod(X + Z, 3.) < .7))[..., None], C(wall) * .55, c); col[s] = np.where(on[..., None], c, col[s])
    LOOK = {'Tsar': ('8A6238', '6B4A2C'), 'Khan': ('D9C8A0', 'B5764A'), 'Crown': ('B9775A', '9C3F2C'), 'Host': ('EFE8D6', 'B99A55'), 'Sich': ('9A7A4C', 'A08A50')}
    for T in TOWNS:
        (x, z), wall = T['at'], LOOK[T['side']]
        for hx, hz, to in T['houses']: house(hx, hz, *((4.6, 3.6) if to in 'NS' else (3.6, 4.6)), *wall, high=3. if T['wall'] else 2.4)
        if T['wall']:
            s, X, Z = part(x, z, T['hx'] + 5); d = np.abs(np.maximum(np.abs(X - x) - T['hx'], np.abs(Z - z) - T['hz'])); g = np.min([np.hypot(X - p, Z - q) for p, q in T['gates']], 0); on = (d < .6) & (g > 3.2); tower = (g > 3.2) & (g < 5.6) & (d < 1.4); y = float(exact(x, z)); c = C({'Khan': 'CDBB92', 'Crown': 'A8A094'}.get(T['side'], '7A5A36'))
            top[s] = np.where(tower, y + 5.4, np.where(on, y + 3.2 + .3 * (np.mod(X + Z, 1.2) < .6), top[s])); col[s] = np.where((on | tower)[..., None], c * (.85 + .2 * (np.mod(X + Z, 1.2) < .6))[..., None], col[s])
    for p in SMALL: i = nature(np.array([p['x']]), np.array([p['z']]))[0]; house(p['x'], p['z'], 3.6, 2.9, *LOOK[i], high=2.2, up=2.2)
    for x, z, r, kind, _ in CROSS:
        if kind == 'bridge':
            l = min((l for _, l in ROADS_P.values()), key=lambda l: np.hypot(l[:, 0] - x, l[:, 1] - z).min()); l = l[np.hypot(l[:, 0] - x, l[:, 1] - z) < r + 3]; s, X, Z = part(x, z, r + 6); d = along(l, X, Z, 6.)[0]; y = np.maximum(top[s], .55); rail = (d > 1.9) & (d < 2.2)
            top[s] = np.where(d < 2.2, y + .9 * rail, top[s]); col[s] = np.where((d < 2.2)[..., None], C('9A6E3E') * (.85 + .2 * (np.mod(X * 2, 1.) < .5))[..., None], col[s])
    for n_, x, z in PROPS:
        if n_ == 'Windmill': house(x, z, 2., 2., '8E6A44', '6B4A2C', 6., 2.)
    return top, col
TOP, COL = scenery()
def view(path, eye, to, w=1280, h=720, wide=66., tall=1.7):
    ex, ez = eye; dx, dz = to[0] - ex, to[1] - ez; k = math.hypot(dx, dz); dx, dz = dx / k, dz / k; ey = max(float(exact(ex, ez)), WATER) + tall; zoom = w / 2 / math.tan(math.radians(wide / 2)); mid = h * .46; fog = C('D6E2E4'); n = len(TOP)
    y = np.arange(h)[:, None]; img = fog + (C('86B3D3') - fog) * st(mid, 0, y.astype(float))[..., None] * np.ones((1, w, 1)); u = (np.arange(w) + .5 - w / 2) / zoom
    grey = lambda d: 1 - math.exp(-(max(0, d - 40) / 420) ** 1.1)
    steps = [1.]
    while steps[-1] < 620: steps.append(steps[-1] * 1.004 + .05)
    items = []
    for t, (kind, x, z, ty, size, r) in enumerate(trees):
        d = (x - ex) * dx + (z - ez) * dz; s = (x - ex) * dz - (z - ez) * dx
        if 2.5 < d < 600 and abs(s) < d * w / 2 / zoom + 5: items.append((d, s, kind, ty, size, t))
    items.sort(reverse=True); i = 0; tint = {0: '4C6B42', 1: '557548', 2: '6E8A42', 3: '86A04E', 4: '9DB463', 5: '748F48', 6: '9A968C', 7: '7A5B38', 8: 'A3A299'}; TALL = {0: 9.5, 1: 7.5, 2: 8.5, 3: 8., 4: 8.5, 5: 1.4, 6: 1.1, 7: .5, 8: .5}
    def sprite(d, s, kind, ty, size, t):
        kind = int(kind); tall_ = TALL[kind] * size; k = zoom / d; cx = w / 2 + s * k; foot = mid + (ey - ty) * k; H_ = tall_ * k; W_ = H_ * {0: .42, 1: .5, 2: .8, 3: .72, 4: .5, 5: 1.3, 6: 1.5, 7: 1., 8: 1.6}[kind] / 2; x0, x1 = max(0, int(cx - W_) - 1), min(w, int(cx + W_) + 2); y0, y1 = max(0, int(foot - H_) - 1), min(h, int(foot) + 2)
        if x0 >= x1 or y0 >= y1: return
        X = (np.arange(x0, x1) + .5 - cx) / max(W_, .5); Y = (foot - np.arange(y0, y1) - .5)[:, None] / max(H_, .5); part = img[y0:y1, x0:x1]; c = C(tint[kind]) * (.9 + .2 * (t * 7919 % 97) / 97); g = grey(d)
        if kind < 5: trunk = (np.abs(X) < .09) & (Y > 0) & (Y < .4); part[trunk] = (C('D8D4C8') if kind == 4 else C('6B4E33')) * (1 - g) + fog * g
        on = (Y > .12) & (Y < 1) & (np.abs(X) < (1 - Y) * 1.05 * (.72 + .28 * np.mod(-Y * 4, 1))) if kind < 2 else X ** 2 + ((Y - .64) / .37) ** 2 < 1 + .12 * np.sin(X * 9 + t) * np.sin(Y * 23) if kind < 5 else (X ** 2 + ((Y - .3) / .68) ** 2 < 1) & (Y > 0)
        light = (1 + .20 * (Y - .55) - .16 * X)[..., None] * np.ones(on.shape + (1,)); part[on] = (np.clip(c * light, 0, 1) * (1 - g) + fog * g)[on]
    for d in reversed(steps):
        while i < len(items) and items[i][0] >= d: sprite(*items[i]); i += 1
        X, Z = ex + dx * d + dz * u * d, ez + dz * d - dx * u * d; a, b = ((X + FULL / 2) / FULL * n).astype(int), ((Z + FULL / 2) / FULL * n).astype(int); ok = (a >= 0) & (a < n) & (b >= 0) & (b < n); a, b = np.clip(a, 0, n - 1), np.clip(b, 0, n - 1); line = np.where(ok, mid + (ey - TOP[b, a]) * zoom / d, h + 1); g = grey(d); c = COL[b, a] * (1 - g) + fog * g
        lo = max(0, int(line.min())); hi = min(h, int(line.max() + zoom * 9 / d) + 4) if d > 3 else h
        if lo < h: on = y[lo:hi] >= line; img[lo:hi][on] = np.broadcast_to(c, (max(hi - lo, 0), w, 3))[on]
    q = word(path[1], 24); s = img[h - 16 - q.shape[0]:h - 16, 16:16 + q.shape[1]]; s[:] = mix(s * .55, C('FFF6DC'), q); png(os.path.join(OUT, path[0]), img[::-1] * 255)
for path, eye, to in VIEWS: view(path, eye, to)
print('trees', len(trees), {KINDS[k]: sum(int(t[0]) == k for t in trees) for k in range(9)}, 'sites', len(SITES), 'beasts', len(beasts), 'blocks', len(world['blocks']), 'height %.1f..%.1f' % (H.min(), H.max()))
print('all checks passed' if not FAILS else '%d FAILED' % len(FAILS)); raise SystemExit(1 if FAILS else 0)
