"""Block 48, stage A: python draw48.py   (numpy, pillow and shapely) draws Docs/Images/map48.png, 2400 x 2400, from map48.json."""
import json
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from shapely.geometry import LineString

from land48 import even, noise, relief

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Docs', 'Images', 'map48.png')
SIZE, SS = 2400, 2
W = SIZE*SS
INK, PAPER = '#3b2f22', '#f6ecd2'
SIDES = {'C': ('Річ Посполита', '#b5413a'), 'T': ('Московія', '#3f6f9e'), 'H': ('Військо', '#c08a1e'), 'K': ('Крим', '#2f8a6b'),
         'S': ('Січ', '#7a4a9a'), 'F': ('Вільна земля', '#8a6a3a'), 'D': ('Спірна', '#c2622a'), 'N': ('Нічия', '#77726a')}
SOIL = {'C': '#d3cf93', 'T': '#b4c193', 'H': '#ccd092', 'K': '#e2cf93', 'S': '#cdca88', 'F': '#ded49c', 'D': '#c5c68d', 'N': '#c0c48c'}
CROP = {'жито': '#dcc067', 'пшениця': '#e6c95a', 'сад': '#a9c077', 'пар': '#b79a70', 'льон': '#a9b9c4', 'капуста': '#a3bf86', 'сінокіс': '#c3cf7e',
        'гречка': '#dbb9a6', 'баштан': '#b9b765', 'випас': '#cfcb83', 'виноград': '#a7ac6c', 'просо': '#d9bd6b', 'город': '#a8b872', 'вигін': '#cdd08a'}
LEAF = {'дуб, ялина': '#4f7443', 'ялина, сосна': '#45694c', 'липа, сосна': '#5d8449', 'сосна': '#56794a', 'дуб, береза': '#648a4b', 'береза, ялина': '#5f8652', 'береза': '#86a65c', 'верба': '#8fae6c'}


def font(size, bold=False):
    names = (['DejaVuSerif-Bold.ttf', 'georgiab.ttf', 'timesbd.ttf', 'arialbd.ttf'] if bold else ['DejaVuSerif.ttf', 'georgia.ttf', 'times.ttf', 'arial.ttf'])
    for n in names+['DejaVuSans.ttf']:
        try:
            return ImageFont.truetype(n, int(size*SS))
        except OSError:
            pass
    return ImageFont.load_default(int(size*SS))


with open(os.path.join(HERE, 'map48.json'), encoding='utf-8') as f:
    M = json.load(f)
HALF = M['half']
K = W/(2*HALF)
rng = np.random.default_rng(48)
rgb = lambda c: np.array([int(c[i:i+2], 16) for i in (1, 3, 5)], float)
px = lambda p: [((x+HALF)*K, (HALF-z)*K) for x, z in p]
spots = {p['id']: p for p in M['places']+M['villages']+M['stops']+M['exits']}


def mask(shapes):
    m = Image.new('L', (W, W))
    d = ImageDraw.Draw(m)
    for s in shapes:
        d.polygon(px(s), 255)
    return m


def stroke(d, p, half, colour):
    g = LineString(p).buffer(half)
    d.polygon(px(g.exterior.coords), colour)
    for h in g.interiors:
        d.polygon(px(h.coords), '#c9cc92')


def base():
    n = 600
    a = (np.arange(n)+.5)/n*2*HALF-HALF
    x, z = np.meshgrid(a, a[::-1])
    towns = [p for p in M['places']+M['villages']]
    bend = 60*noise(x, z, 31, 260)
    d = np.stack([np.hypot(x+bend-p['x'], z-bend-p['z']) for p in towns])
    w = np.exp(-d/70)
    w /= w.sum(0)
    img = np.tensordot(w, np.array([rgb(SOIL[p['side']]) for p in towns]), (0, 0))
    water = Image.new('L', (n, n))
    wd = ImageDraw.Draw(water)
    s = n/(2*HALF)
    for r in M['rivers']:
        wd.line([((u+HALF)*s, (HALF-v)*s) for u, v in r['points']], 255, max(1, round(2*r['half']*s)))
    for q in M['lakes']:
        wd.polygon([((u+HALF)*s, (HALF-v)*s) for u, v in q['points']], 255)
    wd.polygon([((u+HALF)*s, (HALF-v)*s) for u, v in M['sea']], 255)
    near = np.asarray(water.filter(ImageFilter.GaussianBlur(9)), float)/255
    h = relief(x, z, np.clip(1-near*2.2, 0, 1)*110)
    gz, gx = np.gradient(h, 2*HALF/n)
    img *= np.clip(1+1.5*(-gx*.7-gz*.7), .78, 1.18)[..., None]
    img = img*(1+.035*noise(x, z, 41, 60))[..., None]
    img = Image.fromarray(np.clip(img, 0, 255).astype('uint8')).resize((W, W), Image.Resampling.BICUBIC)
    for level in (8, 12, 16, 20):
        edge = Image.fromarray(((h > level)*255).astype('uint8')).resize((W, W), Image.Resampling.BICUBIC).filter(ImageFilter.GaussianBlur(5)).point(lambda v: 255 if 112 < v < 144 else 0)
        img.paste('#a99866', mask=edge.point(lambda v: v*70//255))
    return img


img = base()
draw = ImageDraw.Draw(img)

# grass in clumps where nobody ploughs, meadows without a hard edge
SOFT = ('випас', 'сінокіс', 'вигін')
owner = {p['id']: p['side'] for p in M['places']+M['villages']}
haze = []

# fields: a tint and furrows along the field
for f in M['fields']:
    p = px(f['points'])
    if f['kind'] in SOFT:
        g = Image.new('L', (W//4, W//4))
        ImageDraw.Draw(g).polygon([(x/4, y/4) for x, y in p], 110)
        haze.append(g)
        continue
    draw.polygon(p, CROP[f['kind']])
    xs, ys = [q[0] for q in p], [q[1] for q in p]
    box = (int(min(xs)), int(min(ys)), int(max(xs))+2, int(max(ys))+2)
    size = (box[2]-box[0], box[3]-box[1])
    if min(size) < 4:
        continue
    tile, cut = Image.new('L', size), Image.new('L', size)
    ImageDraw.Draw(cut).polygon([(x-box[0], y-box[1]) for x, y in p], 255)
    td, a, r = ImageDraw.Draw(tile), math.radians(f['turn']), max(size)
    c, u, v = (size[0]/2, size[1]/2), (math.cos(a), -math.sin(a)), (math.sin(a), math.cos(a))
    dots = f['kind'] in ('сад', 'виноград', 'баштан', 'капуста')
    for k in range(-int(r/11), int(r/11)+1):
        o = (c[0]+v[0]*k*11, c[1]+v[1]*k*11)
        if owner[f['village']] == 'C' and k % 8 < 4:
            td.line((o[0]-u[0]*r, o[1]-u[1]*r, o[0]+u[0]*r, o[1]+u[1]*r), 38, 12)
        if dots:
            for j in range(-int(r/13), int(r/13)+1):
                x, y = o[0]+u[0]*j*13, o[1]+u[1]*j*13
                td.ellipse((x-3, y-3, x+3, y+3), 120)
        else:
            td.line((o[0]-u[0]*r, o[1]-u[1]*r, o[0]+u[0]*r, o[1]+u[1]*r), 60, 2)
    img.paste('#6d6a35' if dots else '#8a6f35', box[:2], Image.composite(tile, Image.new('L', size), cut))
    draw.line(p+p[:1], '#9b8b50', 2)

if haze:
    g = Image.fromarray(np.max([np.asarray(q) for q in haze], 0)).filter(ImageFilter.GaussianBlur(5)).resize((W, W), Image.Resampling.BICUBIC)
    img.paste('#c6d184', mask=g)
gx, gz = rng.uniform(-HALF, HALF, (2, 15000))
wild = noise(gx, gz, 61, 90)+.4*noise(gx, gz, 62, 25) > .12
sown = Image.new('L', (W//4, W//4))
for f in M['fields']:
    if f['kind'] not in SOFT:
        ImageDraw.Draw(sown).polygon([(x/4, y/4) for x, y in px(f['points'])], 255)
for x, z in zip(gx[wild], gz[wild]):
    a, b = px([(x, z)])[0]
    if not sown.getpixel((min(int(a/4), W//4-1), min(int(b/4), W//4-1))):
        for k in (-5, 0, 5):
            draw.line((a+k*.5, b, a+k, b-9), '#9aa65e' if z > -480 else '#b5a662', 2)
for x, z in M['kurgans']:
    a, b = px([(x, z)])[0]
    draw.pieslice((a-34, b-26, a+34, b+30), 180, 360, '#c2b878', '#7d7446', 4)
    for k in (-20, -7, 7, 20):
        draw.line((a+k*.5, b-15, a+k, b-2), '#7d7446', 2)

# marsh, water
for s in M['swamps']:
    draw.polygon(px(s['points']), '#a3b88c')
for ring_ in [M['sea']]+[q['points'] for q in M['lakes']]:
    draw.line(px(ring_)+px(ring_)[:1], '#8f8a5c', 14)
for r in M['rivers']:
    stroke(draw, r['points'], r['half']+1.6, '#8f8a5c')
for r in M['rivers']:
    stroke(draw, r['points'], r['half'], '#6f9fb4')
for r in M['rivers']:
    if r['half'] > 8:
        stroke(draw, r['points'], r['half']*.55, '#7eacbf')
for q in M['lakes']:
    draw.polygon(px(q['points']), '#6f9fb4' if q['name'] == 'Озеро' else '#a9bdbb')
draw.polygon(px(M['sea']), '#6f9fb4')
for x, z in M['rapids']:
    for u, v in rng.uniform((-19, -7), (19, 7), (9, 2)):
        a, b = px([(x+u, z+v)])[0]
        draw.ellipse((a-8, b-6, a+8, b+6), '#8b8678', '#e9f2f2', 3)
for s in M['swamps']:
    x0, z0 = np.min(s['points'], 0)
    x1, z1 = np.max(s['points'], 0)
    m = mask([s['points']])
    for x, z in rng.uniform((x0, z0), (x1, z1), (170, 2)):
        a, b = px([(x, z)])[0]
        if 0 < a < W and 0 < b < W and m.getpixel((int(a), int(b))):
            draw.line((a-9, b, a+9, b), '#5f8ea0', 2)
            for k in (-4, 0, 4):
                draw.line((a+k, b, a+k*1.6, b-13), '#5d7a4a', 2)

# roads: the wide ones last, so they stay whole
ROAD = {'main': '#efdcae', 'road': '#ead6a6', 'lane': '#e6d3a4', 'path': '#d9bf8b'}
order = sorted(M['roads'], key=lambda r: r['half'])
for r in order:
    stroke(draw, r['points'], r['half']+1.1, '#94794c')
for r in order:
    stroke(draw, r['points'], r['half'], ROAD[r['kind']])
for p in M['places']+M['villages']:
    draw.polygon(px(p['square']), '#ead7a8')
    draw.line(px(p['square'])+px(p['square'])[:1], '#94794c', 3)
for c in M['crossings']:
    a = math.radians(c['turn'])
    d, n, half = np.array([math.sin(a), math.cos(a)]), np.array([math.cos(a), -math.sin(a)]), c['length']/2
    m = np.array([c['x'], c['z']])
    if c['kind'] == 'bridge':
        q = [m-d*half-n*5, m+d*half-n*5, m+d*half+n*5, m-d*half+n*5]
        draw.polygon(px(q), '#9c7448', INK, 4)
        for t in np.arange(-half, half, 4):
            draw.line(px([m+d*t-n*5, m+d*t+n*5]), '#6d4f30', 2)
    elif c['kind'] == 'ferry':
        stroke(draw, [m-d*half, m+d*half], .5, INK)
        draw.polygon(px([m-d*8-n*5, m+d*8-n*5, m+d*8+n*5, m-d*8+n*5]), '#b98a55', INK, 4)
    else:
        for t in np.arange(-half, half+1, 5):
            for s in (-3, 3):
                x, y = px([m+d*t+n*s])[0]
                draw.ellipse((x-5, y-5, x+5, y+5), '#e8dcc0', '#7b7360')

# homesteads: the yard, its fence with a gate, the house looks at the street
for p in M['plots']:
    a, s = math.radians(p['turn']), p['size']/2
    f, r, c = np.array([math.sin(a), math.cos(a)]), np.array([math.cos(a), -math.sin(a)]), np.array([p['x'], p['z']])
    at = lambda u, v: c+f*u+r*v
    draw.polygon(px([at(-s, -s), at(s, -s), at(s, s), at(-s, s)]), '#d8c993', '#7d6842', 3)
    draw.polygon(px([at(-s+2, -s+2), at(-1, -s+2), at(-1, s-2), at(-s+2, s-2)]), '#a9b46c')
    w = s*.52
    draw.polygon(px([at(s*.2, -w), at(s*.75, -w), at(s*.75, w), at(s*.2, w)]), SIDES[p['side']][1], INK, 3)
    draw.line(px([at(s*.47, -w), at(s*.47, w)]), '#f3e2bd', 3)
    draw.line(px([at(s, -2), at(s, 2)]), '#ead7a8', 5)

# woods: a floor and crowns
for w in M['woods']:
    leaf = rgb(LEAF[w['trees']])
    m = Image.new('L', (W, W))
    d = ImageDraw.Draw(m)
    for part in w['parts']:
        d.polygon(px(part['outer']), 255)
        for h in part['holes']:
            d.polygon(px(h), 0)
    img.paste(tuple(int(v) for v in leaf*.86), mask=m)
    inner = np.asarray(m.filter(ImageFilter.MinFilter(7)))
    gx, gy = np.meshgrid(np.arange(8, W-8, 19), np.arange(8, W-8, 19))
    gx, gy = np.clip(gx+rng.integers(-7, 8, gx.shape), 0, W-1), np.clip(gy+rng.integers(-7, 8, gy.shape), 0, W-1)
    on = inner[gy, gx] > 0
    fir = 'ялина' in w['trees'] or 'сосна' in w['trees']
    for x, y, t, q in zip(gx[on], gy[on], rng.uniform(.82, 1.2, on.sum()), rng.random(on.sum())):
        c, r = tuple(int(min(255, v*t)) for v in leaf), 9+3*q
        if fir and q > .4:
            draw.polygon([(x, y-r*1.5), (x+r*.8, y+r*.6), (x-r*.8, y+r*.6)], c, '#2f4a2f')
        else:
            draw.ellipse((x-r, y-r, x+r, y+r), c, '#3a5533')

# signs of the places
def house(x, y, r, c):
    draw.polygon([(x-r, y), (x, y-r), (x+r, y), (x+r*.75, y), (x+r*.75, y+r*.8), (x-r*.75, y+r*.8), (x-r*.75, y)], c, INK, 4)


def sign(p):
    (x, y), c = px([(p['x'], p['z'])])[0], SIDES[p['side']][1]
    kind = p['kind']
    if kind == 'capital':
        r = p['r']*K*.62
        draw.rectangle((x-r, y-r*.5, x+r, y+r*.6), PAPER, INK, 5)
        for k in (-1, 0, 1):
            t = r*(.95 if k == 0 else .72)
            draw.rectangle((x+k*r*.8-r*.22, y-t, x+k*r*.8+r*.22, y+r*.6), PAPER, INK, 4)
            draw.polygon([(x+k*r*.8-r*.3, y-t), (x+k*r*.8, y-t-r*.42), (x+k*r*.8+r*.3, y-t)], c, INK, 4)
    elif kind == 'market':
        for i in range(12):
            a = i/12*2*math.pi+.26
            u, v = x+math.cos(a)*p['r']*K*.68, y+math.sin(a)*p['r']*K*.55
            draw.rectangle((u-15, v-8, u+15, v+13), PAPER, INK, 3)
            draw.polygon([(u-19, v-7), (u-11, v-20), (u+11, v-20), (u+19, v-7)], ['#b5413a', '#c08a1e', '#3f6f9e', '#2f8a6b'][i % 4], INK, 3)
        house(x, y+6, 34, c)
    elif kind == 'town':
        house(x-26, y+10, 26, c)
        house(x+28, y+14, 24, c)
        draw.rectangle((x-9, y-46, x+9, y+30), PAPER, INK, 4)
        draw.polygon([(x-15, y-46), (x, y-80), (x+15, y-46)], c, INK, 4)
    elif kind == 'wood':
        for u in (-15, 15):
            draw.line((x-28*(u > 0 or -1), y+20, x+28*(u > 0 or -1), y-20), '#7a5230', 9)
        house(x, y+4, 20, c)
    elif kind in ('mine', 'quarry', 'salt'):
        fill = {'mine': '#6b6258', 'quarry': '#b9b3a6', 'salt': '#fbf8ee'}[kind]
        for u, r in ((-20, 20), (20, 17), (0, 28)):
            draw.polygon([(x+u-r, y+20), (x+u, y+20-r*1.5), (x+u+r, y+20)], fill, INK, 4)
    elif kind in ('ferry', 'fish'):
        draw.chord((x-34, y-30, x+34, y+22), 0, 180, '#9c7448', INK, 4)
        draw.polygon([(x, y-48), (x, y-8), (x+26, y-10)], PAPER, INK, 4)
    elif kind in ('farm', 'pasture'):
        house(x-8, y+4, 26, c)
        draw.pieslice((x+10, y-8, x+50, y+44), 180, 360, '#e6c95a', INK, 4)
    elif kind == 'ruin':
        q = [(-44, 26), (-44, -30), (-30, -18), (-22, -40), (-10, -6), (6, -2), (14, -34), (28, -22), (44, -44), (44, 26)]
        draw.polygon([(x+u, y+v) for u, v in q], '#c9c2b2', INK, 5)
    else:  # station, hunt, guard, camp
        draw.polygon([(x-28, y+22), (x, y-28), (x+28, y+22)], PAPER, INK, 5)
        draw.line((x, y-28, x, y-58), INK, 5)
        draw.polygon([(x, y-58), (x+26, y-48), (x, y-38)], c, INK, 3)


for s in M['stops']:
    x, y = px([(s['x'], s['z'])])[0]
    draw.ellipse((x-15, y-15, x+15, y+15), PAPER, INK, 5)
    draw.ellipse((x-6, y-6, x+6, y+6), INK)
for p in M['villages']:
    x, y = px([(p['x'], p['z'])])[0]
    house(x, y+4, 24, SIDES[p['side']][1])
for p in M['places']:
    sign(p)

# ---------------------------------------------------------------- names: each looks for a free spot round its place
used = [(90, W-660, 1440, W-90)]  # the legend
guard = []
for p in M['places']+M['villages']+M['crossings']:
    x, y = px([(p['x'], p['z'])])[0]
    guard.append((x-(p.get('r', 14)+6)*K, y-(p.get('r', 14)+6)*K, x+(p.get('r', 14)+6)*K, y+(p.get('r', 14)+6)*K))
solid = np.zeros((W//8, W//8))
def heavy(p, r, v):
    x, y = (p[0]+HALF)*K/8, (HALF-p[1])*K/8
    r = r*K/8
    solid[max(0, int(y-r)):int(y+r)+1, max(0, int(x-r)):int(x+r)+1] += v
for p in M['plots']:
    heavy((p['x'], p['z']), p['size']/2, 1.)
for r in M['roads']:
    for q in even(np.array(r['points']), 8.):
        heavy(q, 3, .5 if r['kind'] != 'path' else .3)
for p in M['places']+M['villages']+M['stops']:
    heavy((p['x'], p['z']), p['r'], 4.)


def label(text, x, z, reach, size, bold=False, colour=INK, plate=None, sub=None):
    f, g = font(size, bold), font(size*.66)
    w = max(draw.textlength(text, f), draw.textlength(sub, g) if sub else 0)+(34 if plate else 14)
    h = size*SS*1.35+(size*SS*.9 if sub else 0)
    cx, cy = px([(x, z)])[0]
    best = None
    for ring_ in (1, 1.35, 1.8, 2.4):
        for i in range(24):
            a = i/24*2*math.pi+math.pi/2
            u = cx+math.cos(a)*(reach*K*ring_+w/2)
            v = cy+math.sin(a)*(reach*K*ring_+h/2)
            b = (u-w/2, v-h/2, u+w/2, v+h/2)
            if b[0] < 90 or b[1] < 90 or b[2] > W-90 or b[3] > W-90:
                continue
            hit = sum(max(0, min(b[2], o[2])-max(b[0], o[0])+8)*max(0, min(b[3], o[3])-max(b[1], o[1])+8) for o in used if b[0] < o[2]+8 and b[2] > o[0]-8 and b[1] < o[3]+8 and b[3] > o[1]-8)
            under = solid[int(b[1]/8):int(b[3]/8)+1, int(b[0]/8):int(b[2]/8)+1].mean()
            score = hit*50+under*900+(ring_-1)*260
            if best is None or score < best[0]:
                best = (score, b, u, v)
    _, b, u, v = best
    used.append(b)
    if plate:
        draw.rounded_rectangle(b, 12, PAPER, plate, 5)
    edge = dict(stroke_width=0 if plate else 5, stroke_fill=PAPER)
    draw.text((u, v-(size*SS*.42 if sub else 0)), text, colour, f, 'mm', **edge)
    if sub:
        draw.text((u, v+size*SS*.55), sub, '#6b5a44', g, 'mm', **edge)


def along(text, line, size, colour, shift=0., at=.5, edge=None, roam=False):
    """A name that follows its river or road, letter by letter."""
    f, p = font(size), even(np.array(line, float), 2.)
    if p[int(len(p)*at)-6, 0] > p[min(len(p)-1, int(len(p)*at)+6), 0]:
        p, at = p[::-1], 1-at
    widths = [draw.textlength(ch, f)/K+size*.12 for ch in text]
    if roam:
        q = px(p)
        def crowd(t):
            i = int(np.clip(t*len(p), 0, len(p)-1))
            half = int(sum(widths)/4)+6
            if i-half < 6 or i+half > len(p)-7:
                return 1e9
            bend = abs(np.unwrap(np.arctan2(*np.diff(p[i-half:i+half:4], axis=0).T[::-1]))).std()
            return bend*400+sum(max(0, 40-max(o[0]-x, x-o[2], o[1]-y, y-o[3])) for x, y in q[i-half:i+half:6] for o in used+guard)
        at = min(np.linspace(.05, .95, 46), key=crowd)
        if crowd(at) > 4000:
            return
    s = at*2.*len(p)-sum(widths)/2
    for ch, w in zip(text, widths):
        i = int(np.clip((s+w/2)/2., 6, len(p)-7))
        t = p[i+6]-p[i-6]
        a = math.atan2(t[1], t[0])
        x, y = px([p[i]+np.array([-math.sin(a), math.cos(a)])*shift])[0]
        g = Image.new('L', (int(size*SS*2.4),)*2)
        ImageDraw.Draw(g).text((g.width/2, g.height/2), ch, 255, f, 'mm', stroke_width=4 if edge else 0)
        g0 = Image.new('L', g.size)
        ImageDraw.Draw(g0).text((g.width/2, g.height/2), ch, 255, f, 'mm')
        g, g0 = [q.rotate(math.degrees(a), Image.Resampling.BICUBIC) for q in (g, g0)]
        corner = (int(x-g.width/2), int(y-g.height/2))
        used.append((x-22, y-22, x+22, y+22))
        if edge:
            img.paste(edge, corner, g)
        img.paste(colour, corner, g0)
        s += w


WATER = '#24526a'
for r in M['rivers']:
    if r['name'] == 'Дніпро':
        for at in (.1, .33, .78):
            along('Дніпро', r['points'], 26, WATER, -7, at)
    elif r['half'] > 8:
        along(r['name'], r['points'], 15, WATER, r['half']+5, .3 if r['name'] == 'Межова' else .3, '#dcd6a4')
    else:
        along(r['name'], r['points'], 12, WATER, 8, .4, '#c7cc98')
for p in M['places']:
    big = p['kind'] in ('capital', 'market', 'town')
    label(p['name'], p['x'], p['z'], p['r']+4, 21 if big else 17, True, INK, SIDES[p['side']][1], 'дає: '+', '.join(p['gives'][:2]))
for p in M['villages']:
    label(p['name'], p['x'], p['z'], 16, 15, True, SIDES[p['side']][1])
for s in M['stops']:
    label(s['name'], s['x'], s['z'], 9, 12.5)
for w in M['woods'][:7]:
    if w['name'] in {p['name'] for p in M['places']}:
        continue
    big = max(w['parts'], key=lambda q: abs(sum(a[0]*b[1]-b[0]*a[1] for a, b in zip(q['outer'], q['outer'][1:]+q['outer'][:1]))))
    c = np.mean(big['outer'], 0)
    label(w['name'], c[0], c[1], 2, 17, True, '#24401f')
for q in M['lakes'][1:]+M['swamps']:
    c = np.mean(q['points'], 0)
    label(q['name'], c[0], c[1], 1, 14, False, '#2d5b70')
for name in ('Королівський шлях', 'Путивльський шлях', 'Соляний шлях'):
    legs = [np.array(r['points']) for r in M['roads'] if r['name'] == name]
    along(name, np.vstack(legs), 13, '#6a3f1c', 9, .5, '#ead9ae', True)
x, z = M['rapids'][1]
label('Пороги', x, z, 24, 13, False, WATER)

# ---------------------------------------------------------------- frame, scale, legend
draw.rectangle((0, 0, W-1, W-1), None, PAPER, 60)
draw.rectangle((60, 60, W-61, W-61), None, INK, 7)
draw.rectangle((74, 74, W-75, W-75), None, INK, 2)
x, y = 110, W-640
draw.rounded_rectangle((x, y, x+1310, W-110), 16, PAPER, INK, 5)
draw.text((x+655, y+52), 'ЗЕМЛІ 1648', INK, font(27, True), 'mm')
draw.text((x+655, y+102), 'ескіз, блок 48, етап А', '#6b5a44', font(14), 'mm')
y += 150
for i, (name, c) in enumerate(SIDES.values()):
    v = y+42*i
    draw.rectangle((x+40, v, x+74, v+28), c, INK, 3)
    draw.text((x+92, v+14), name, INK, font(14), 'lm')
u = x+420
for i, (k, name) in enumerate([('main', 'головний шлях'), ('road', 'дорога'), ('path', 'стежка')]):
    h = next(r['half'] for r in M['roads'] if r['kind'] == k)
    for e, c in ((1.1, '#94794c'), (0, ROAD[k])):
        draw.line((u, y+14+i*48, u+90, y+14+i*48), c, round(2*(h+e)*K))
    draw.text((u+110, y+14+i*48), name, INK, font(14), 'lm')
draw.rectangle((u+27, y+144, u+63, y+180), '#d8c993', '#7d6842', 3)
draw.text((u+110, y+162), 'двір 18 або 26 м', INK, font(14), 'lm')
draw.ellipse((u+30, y+199, u+60, y+229), PAPER, INK, 5)
draw.text((u+110, y+214), 'зупинка при дорозі', INK, font(14), 'lm')
for i in range(4):
    draw.rectangle((u+i*50*K, y+275, u+(i+1)*50*K, y+291), INK if i % 2 == 0 else PAPER, INK, 3)
draw.text((u, y+318), '0', INK, font(13), 'mm')
draw.text((u+200*K, y+318), '200 м = 50 с пішки', INK, font(13), 'mm')
u = x+900
draw.rectangle((u, y+4, u+60, y+24), '#9c7448', INK, 4)
draw.text((u+80, y+14), 'міст', INK, font(14), 'lm')
draw.line((u, y+62, u+60, y+62), INK, 4)
draw.rectangle((u+18, y+52, u+42, y+72), '#b98a55', INK, 4)
draw.text((u+80, y+62), 'пором', INK, font(14), 'lm')
for k in range(5):
    draw.ellipse((u+k*13, y+106, u+k*13+9, y+115), '#e8dcc0', '#7b7360')
draw.text((u+80, y+110), 'брід', INK, font(14), 'lm')
draw.pieslice((u, y+140, u+60, y+190), 180, 360, '#c2b878', '#7d7446', 4)
draw.text((u+80, y+162), 'курган', INK, font(14), 'lm')
draw.polygon([(W-190, 150), (W-160, 260), (W-190, 235), (W-220, 260)], INK)
draw.text((W-190, 290), 'Пн', INK, font(18, True), 'mm')
os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.resize((SIZE, SIZE), Image.Resampling.LANCZOS).save(OUT, optimize=True)
print('drawn', os.path.normpath(OUT))
