"""Block 48, stage A: water, relief and the shapes both plan48.py and draw48.py use."""
import numpy as np

HALF = 1000
RIVERS = {  # name: (half width, what it falls into, points from the source down)
    'Дніпро': (27, 'море', [(335, 1010), (290, 900), (318, 800), (282, 690), (296, 590), (345, 480), (318, 360), (338, 230), (398, 130), (402, 50), (440, -60), (478, -170), (492, -280), (462, -390), (438, -480), (468, -590), (500, -700), (478, -810), (492, -960)]),
    'Козацький рукав': (13, 'Дніпро', [(476, -165), (570, -188), (668, -232), (716, -318), (694, -430), (610, -520), (468, -590)]),
    'Межова': (9, 'Дніпро', [(-412, 420), (-398, 345), (-352, 262), (-388, 170), (-378, 62), (-398, -40), (-322, -118), (-236, -168), (-168, -258), (-75, -254), (18, -292), (92, -372), (196, -368), (318, -412), (440, -478)]),
    'Чорний струмок': (4, 'Озеро', [(-1015, 962), (-930, 893), (-838, 842), (-742, 762), (-668, 702), (-560, 672), (-478, 598), (-425, 520)]),
    'Рудний струмок': (4, 'Дніпро', [(812, 905), (742, 798), (648, 722), (588, 640), (492, 592), (428, 520), (345, 480)]),
}
LAKES = {'Озеро': (-402, 462, 82, 62, 3), 'Солоне озеро': (92, -700, 92, 46, 9)}
SWAMPS = {'Плавні': (632, -118, 82, 44, 5), 'Гниле болото': (-690, 905, 90, 46, 8)}
HILLS = [(-755, 85, 150, 11), (175, 330, 75, 17), (-30, 715, 120, 8), (560, 800, 140, 12), (-30, -128, 80, 8), (-745, -585, 90, 9), (810, -650, 100, 9), (-560, 190, 120, 7), (880, 60, 190, 8), (-880, 640, 170, 9), (60, 545, 70, 5), (-520, -480, 130, 6), (190, -560, 120, 5), (830, 560, 160, 9), (60, 200, 90, 5)]


KURGANS = [(-600, -720), (-330, -560), (-205, -500), (-15, -610), (175, -520), (310, -790), (-420, -835), (-880, -470), (690, -780), (900, -520), (930, -90)]
RAPIDS = [(428, -28), (452, -98), (470, -148)]


def smooth(points, step=8.):
    """Centripetal enough: Catmull-Rom through the points, then even steps."""
    p = np.array(points, float); q = np.vstack([2*p[0]-p[1], p, 2*p[-1]-p[-2]]); out = []
    for a, b, c, d in zip(q, q[1:], q[2:], q[3:]):
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]
        out.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t**2+(3*b-a-3*c+d)*t**3))
    return even(np.vstack(out+[p[-1:]]), step)


def even(p, step):
    s = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; n = max(2, int(round(s[-1]/step))+1); t = np.linspace(0, s[-1], n)
    return np.c_[np.interp(t, s, p[:, 0]), np.interp(t, s, p[:, 1])]


def length(p): return float(np.hypot(*np.diff(np.asarray(p), axis=0).T).sum())


def far(xy, line):
    """Distance from every point to a polyline."""
    xy = np.asarray(xy, float).reshape(-1, 2); line = np.asarray(line, float); best = np.full(len(xy), 1e9)
    for a, b in zip(line, line[1:]):
        d = b-a; t = np.clip(((xy-a)@d)/max(d@d, 1e-9), 0, 1)[:, None]; best = np.minimum(best, np.hypot(*(xy-a-t*d).T))
    return best


def inside(xy, poly):
    x, y = np.asarray(xy, float).reshape(-1, 2).T; odd = np.zeros(len(x), bool); poly = np.asarray(poly, float)
    for (ax, ay), (bx, by) in zip(poly, np.roll(poly, -1, 0)):
        if ay != by: odd ^= ((ay > y) != (by > y)) & (x < (bx-ax)*(y-ay)/(by-ay)+ax)
    return odd


def blob(cx, cz, rx, rz, seed, rough=.16, n=56):
    g = np.random.default_rng(seed); a = np.linspace(0, 2*np.pi, n, endpoint=False); r = np.ones(n)
    for k in range(2, 8): r += rough*g.uniform(-1, 1)/k**.6*np.cos(k*a+g.uniform(0, 6.3))
    return np.c_[cx+rx*r*np.cos(a), cz+rz*r*np.sin(a)]


def coast():
    x = np.linspace(-HALF, HALF, 81); z = -938+16*np.sin(x/93)+9*np.sin(x/37+1)+20*np.exp(-((x-60)/70)**2)
    return np.vstack([np.c_[x, z], [(HALF, -HALF), (-HALF, -HALF)]])


def noise(x, z, seed, size):
    g = np.random.default_rng(seed); v = 0
    for k in range(7):
        a = g.uniform(0, 6.3); f = g.uniform(.6, 1.8)/size; v = v+np.sin((x*np.cos(a)+z*np.sin(a))*f*6.28+g.uniform(0, 6.3))
    return v/7


def relief(x, z, valley):
    """Metres above the water. valley is the distance to the nearest water."""
    h = 4+3.5*noise(x, z, 5, 420)+1.2*noise(x, z, 6, 130)+(z+HALF)/HALF*1.5
    for cx, cz, r, up in HILLS: h = h+up*np.exp(-((x-cx)**2+(z-cz)**2)/r**2)
    return np.maximum(h, 1.2)*np.clip(.12+valley/110, 0, 1)
