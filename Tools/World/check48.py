"""Block 48, stage A: python check48.py [map.json]   (numpy and shapely) checks the plan by its own geometry, not by how it was made.
Exit code 1 when anything fails."""
import json
import math
import os
import sys
from collections import Counter, defaultdict

import numpy as np
import shapely
from shapely.geometry import LineString, Point, Polygon
from shapely.ops import unary_union

HERE = os.path.dirname(os.path.abspath(__file__))
LIMIT = 90*4.      # metres in 90 s on foot
EMPTY = 200.       # widest empty circle in lived-in land
LIVED = 250.       # land this near to a village is lived in
AXIS = 2.          # degrees from an axis that still count as exactly along it
SIDES = 'CTHKS'


def turned(p):
    a, s = math.radians(p['turn']), p['size']/2
    f, r = np.array([math.sin(a), math.cos(a)]), np.array([math.cos(a), -math.sin(a)])
    return Polygon([np.array([p['x'], p['z']])+f*u+r*v for u, v in ((-s, -s), (s, -s), (s, s), (-s, s))])


def check(m):
    bad = []

    def test(name, faults, note=''):
        faults = list(faults)
        print('%-4s %s%s' % ('FAIL' if faults else 'PASS', name, '  ['+note+']' if note else ''))
        for f in faults[:6]:
            print('       ', f)
        bad.extend(faults)

    at = {p['id']: p for p in m['places']+m['villages']+m['stops']+m['exits']}
    place = {p['id']: p for p in m['places']}
    gap = lambda a, b: math.dist((at[a]['x'], at[a]['z']), (at[b]['x'], at[b]['z']))
    lines = [LineString(r['points']) for r in m['roads']]
    paved = [g.buffer(r['half']) for g, r in zip(lines, m['roads'])]
    water = {r['name']: LineString(r['points']).buffer(r['half']) for r in m['rivers']}
    water |= {q['name']: Polygon(q['points']).buffer(0) for q in m['lakes']}
    water['море'] = Polygon(m['sea']).buffer(0)
    wet, marsh = unary_union(list(water.values())), unary_union([Polygon(q['points']).buffer(0) for q in m['swamps']])
    yards = [turned(p) for p in m['plots']]
    squares = {p['id']: Polygon(p['square']) for p in m['places']+m['villages']}
    woods = [Polygon(q['outer'], q['holes']) for w in m['woods'] for q in w['parts']]

    # 1
    test('1  tributaries fall into their water', [r['name'] for r in m['rivers'] if water[r['into']].distance(Point(r['points'][-1])) > 1])
    # 2
    crown = ('dvir', 'mostyshche', 'lany')
    pairs = [(a, b, round(gap(a, b))) for i, a in enumerate(crown) for b in crown[i+1:]]
    test('2  Crown: court, Mostyshche and the fields within 350 m', [p for p in pairs if p[2] > 350], ', '.join(str(p[2]) for p in pairs))
    where = {'C': lambda x, z: x < -350, 'T': lambda x, z: z > 550, 'K': lambda x, z: z < -550, 'S': lambda x, z: x > 450 and z < 0}
    test('2  every country in its own part of the map', [p['name'] for p in m['places']+m['villages'] if p['side'] in where and not where[p['side']](p['x'], p['z'])])
    test('2  Sich by the water, the Fair is free', [n for n, ok in (('sich', squares['sich'].distance(wet) < 130), ('yarmarok', place['yarmarok']['side'] == 'F' and gap('yarmarok', 'krynychne') < 350)) if not ok])
    # 3
    test('3  25 places, each with a reason', [p['id'] for p in m['places'] if len(p['why']) < 20]+([] if len(place) == 25 else [len(place)]))
    xs, zs = [sorted(p[k] for p in m['places']) for k in 'xz']
    same = [max(sum(abs(v-c) < 12 for v in vs) for c in vs) for vs in (xs, zs)]
    test('3  the places are not a grid', [s for s in same if s > 4], 'at most %d in one column, %d in one row' % tuple(same))
    # 4
    half = {k: {r['half'] for r in m['roads'] if r['kind'] == k} for k in ('main', 'road', 'path')}
    test('4  main roads wide, paths narrow', [] if min(half['main']) > max(half['road']) > max(half['path']) else [half])
    straight = []
    for g, r in zip(lines, m['roads']):
        a, b = np.array(g.coords[0]), np.array(g.coords[-1])
        if g.length > 120 and max(LineString([a, b]).distance(Point(p)) for p in g.coords) < 3:
            straight.append((r['name'], r['a'], r['b'], round(g.length)))
    test('4  no ruler-straight road longer than 120 m', straight)
    wrong, left = [], [dict(c, used=0) for c in m['crossings']]
    for g, r in zip(lines, m['roads']):
        cut = g.intersection(wet)
        for q in (cut.geoms if hasattr(cut, 'geoms') else [cut]):
            if not q.is_empty:
                near = [c for c in left if q.distance(Point(c['x'], c['z'])) < 3 and water[c['water']].intersects(q)]
                for c in near:
                    c['used'] += 1
                if len(near) != 1:
                    wrong.append((r['name'], r['a'], r['b'], [round(v) for v in q.centroid.coords[0]]))
    test('4  a crossing where a road meets water and only there', wrong+[c['road'] for c in left if c['used'] != 1], ', '.join('%s %d' % k for k in Counter(c['kind'] for c in left).items()))
    # connected: by the drawn lines, not by the names of their ends
    size, seen, todo = len(lines), {0}, [0]
    while todo:
        i = todo.pop()
        for j in range(size):
            if j not in seen and paved[i].intersects(paved[j]):
                seen.add(j)
                todo.append(j)
    net = unary_union(lines)
    test('4  all roads are one net and reach every place', [m['roads'][j]['name'] for j in range(size) if j not in seen]+[k for k, p in at.items() if net.distance(Point(p['x'], p['z'])) > 1])
    # 5
    legs = [(r['a'], r['b'], round(g.length)) for g, r in zip(lines, m['roads']) if r['b'] and 'exit' not in r['a']+r['b']]
    test('5  every leg between two stops takes at most 90 s', [q for q in legs if q[2] > LIMIT], 'longest %d m, %d s' % (max(q[2] for q in legs), max(q[2] for q in legs)/4))
    hard = [Polygon(f['points']).buffer(0) for f in m['fields'] if f['kind'] not in ('випас', 'сінокіс', 'вигін')]
    busy = unary_union(yards+woods+hard+paved+list(squares.values())+[wet, marsh]+[Point(s['x'], s['z']).buffer(s['r']) for s in m['stops']])
    x, z = [v.ravel() for v in np.meshgrid(np.arange(-990, 991, 10.), np.arange(-990, 991, 10.))]
    towns = np.array([(p['x'], p['z']) for p in at.values() if p['id'] in {q['village'] for q in m['plots']}])
    lived = np.min(np.hypot(x[:, None]-towns[:, 0], z[:, None]-towns[:, 1]), 1) < LIVED
    room = np.minimum(shapely.distance(busy, shapely.points(x, z)), 1000-np.maximum(abs(x), abs(z)))*2
    i = int(np.argmax(np.where(lived, room, 0)))
    test('5  no empty circle over 200 m in lived-in land', [(round(room[i]), x[i], z[i])] if room[i] > EMPTY else [], 'widest %d m at %d,%d; meadows count as empty' % (room[i], x[i], z[i]))
    # 6
    count, sizes = Counter(p['side'] for p in m['plots']), Counter(p['size'] for p in m['plots'])
    test('6  290 homesteads, 58 in a country, 200 small and 90 big', [q for q in ((count, {s: 58 for s in SIDES}), (sizes, {18: 200, 26: 90})) if dict(q[0]) != q[1]], str(dict(count)))
    group = defaultdict(list)
    for p in m['plots']:
        group[p['village']].append(p)
    test('6  groups of 6 to 20', [(k, len(v)) for k, v in group.items() if not 6 <= len(v) <= 20], '%d villages' % len(group))
    away = [(p['id'], round(d)) for p in m['plots'] if (d := math.dist((p['x'], p['z']), (at[p['village']]['x'], at[p['village']]['z']))) > 260]
    test('6  a homestead stands by its village', away)
    blind = []
    for p in m['plots']:
        a, g = math.radians(p['turn']), np.array(p['gate'])
        look = LineString([g, g+12*np.array([math.sin(a), math.cos(a)])])
        if not any(look.intersects(r) for r in lines):
            blind.append(p['id'])
    test('6  the gate looks at a street within 12 m', blind)
    row = max(max(Counter(round(p['turn']) % 90 for p in v).values())/len(v) for v in group.values())
    test('6  not in even rows', [row] if row > .5 else [], 'at most %d %% of a village share an angle' % (100*row))
    tree = shapely.STRtree(yards)
    test('6  homesteads do not overlap', [(m['plots'][i]['id'], m['plots'][j]['id']) for i, j in tree.query(yards, 'intersects').T if i < j])
    road = unary_union(paved)
    test('6  homesteads clear of water, marsh, roads, squares', [p['id'] for p, y in zip(m['plots'], yards) if y.intersects(wet) or y.intersects(marsh) or y.intersects(road) or any(y.intersects(s) for s in squares.values())])
    fields = [Polygon(f['points']).buffer(0) for f in m['fields']]
    solid = unary_union(yards+[wet, road]+list(squares.values()))
    test('6  fields clear of homesteads, water, roads, squares', [(m['fields'][i]['village'], round(f.intersection(solid).area)) for i, f in enumerate(fields) if f.intersection(solid).area > 1])
    # 7
    forest = unary_union(woods)
    test('7  no wood on a road, homestead, square, field or water', [(n, round(forest.intersection(g).area)) for n, g in (('road', road), ('homestead', unary_union(yards)), ('square', unary_union(list(squares.values()))), ('field', unary_union(fields)), ('water', wet)) if forest.intersection(g).area > 1])
    test('7  woods have names and shape, the four great ones glades', [w['name'] for w in m['woods'] if not w['name'] or not w['parts']]+[w for w in ('Чорний ліс', 'Дальній бір', 'Сосновий бір', 'Мисливський ліс') if not any(q['name'] == w and q['glades'] for q in m['woods'])])
    test('7  glades are open', [g for w in m['woods'] for g in w['glades'] if forest.intersects(Point(g).buffer(5))])
    # 8
    test('8  every place has day, together, gives, needs', [(p['id'], k) for p in m['places'] for k in ('day', 'together', 'gives', 'needs') if not p[k]])
    test('8  every need is given by another place', [(p['name'], n) for p in m['places'] for n in p['needs'] if not any(n in q['gives'] for q in m['places'] if q is not p)])

    share = {}
    for limit in (AXIS, 5.):
        along = total = 0.
        for g, r in zip(lines, m['roads']):
            p = np.array(g.coords)
            d = np.diff(p, axis=0)
            size_, a = np.hypot(*d.T), np.degrees(np.arctan2(d[:, 1], d[:, 0])) % 90
            total += size_.sum()
            along += size_[np.minimum(a, 90-a) < limit].sum()
        share[limit] = 100*along/total
    test('   roads along the axes under 15 %', [share] if share[AXIS] >= 15 else [], '%.1f %% within 2 degrees, %.1f %% within 5; random directions give 4.4 and 11.1' % tuple(share.values()))
    print('roads %.1f km, fields %d, woods %.1f ha' % (sum(g.length for g in lines)/1000, len(fields), forest.area/1e4))
    print('ALL PASSED' if not bad else '%d FAULTS' % len(bad))
    return bad


if __name__ == '__main__':
    if hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8')
    with open(sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, 'map48.json'), encoding='utf-8') as f:
        raise SystemExit(1 if check(json.load(f)) else 0)
