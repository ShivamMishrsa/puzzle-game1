#!/usr/bin/env python3
"""
Color Gate Blast - level map scenery generator.

Reads worlds.json (world names, level ranges, scenery theme, ring colour) and writes:
  out/world_XX.svg / world_XX.png  one background image per world (no buttons, no signs)
  out/level_map.json               positions of every level, every world band and every sign
  out/preview.html                 the whole map with level buttons, to compare with Unity

Coordinates: the design is 412 units wide. 1 unit = 1 UI point in a 412-wide reference
canvas. In level_map.json, y is measured UP from the bottom of the map (Unity UI style).

PNG export needs either the `rsvg-convert` command or `pip install cairosvg`.
Without either, only the SVG files are written.
Usage: python generate_level_map.py [worlds.json] [--scale 3] [--current 27]
"""
import json, math, random, sys, os, shutil, subprocess

args = sys.argv[1:]
cfg_path = next((a for a in args if a.endswith('.json')), 'worlds.json')
SCALE = int(args[args.index('--scale') + 1]) if '--scale' in args else 3
CUR = int(args[args.index('--current') + 1]) if '--current' in args else 27
CFG = json.load(open(cfg_path))
WORLDS = CFG['worlds']
NL = max(w['last'] for w in WORLDS)
W = 412; SP = CFG.get('levelSpacing', 90); H = NL * SP + 300

def pos(i):
    return (206 + 118 * math.sin((i - 1) * 0.78), H - 150 - (i - 1) * SP)
P = [pos(i) for i in range(1, NL + 1)]

def zone_y(z):
    w = WORLDS[z]
    bot = H if z == 0 else (P[w['first'] - 2][1] + P[w['first'] - 1][1]) / 2
    top = 0 if z == len(WORLDS) - 1 else (P[w['last'] - 1][1] + P[w['last']][1]) / 2
    return top, bot

def smooth(pts):
    d = f'M {pts[0][0]:.1f} {pts[0][1]:.1f}'
    for k in range(len(pts) - 1):
        p0 = pts[k - 1] if k > 0 else pts[k]; p1 = pts[k]; p2 = pts[k + 1]; p3 = pts[k + 2] if k + 2 < len(pts) else p2
        c1 = (p1[0] + (p2[0] - p0[0]) / 6, p1[1] + (p2[1] - p0[1]) / 6); c2 = (p2[0] - (p3[0] - p1[0]) / 6, p2[1] - (p3[1] - p1[1]) / 6)
        d += f' C {c1[0]:.1f} {c1[1]:.1f} {c2[0]:.1f} {c2[1]:.1f} {p2[0]:.1f} {p2[1]:.1f}'
    return d

def segdist(px, py):
    best = 1e9
    for (x1, y1), (x2, y2) in zip(P, P[1:]):
        if max(y1, y2) < py - 120 or min(y1, y2) > py + 120: continue
        dx, dy = x2 - x1, y2 - y1; t = max(0, min(1, ((px - x1) * dx + (py - y1) * dy) / (dx * dx + dy * dy)))
        best = min(best, math.hypot(px - x1 - t * dx, py - y1 - t * dy))
    return best

def pathx(y):
    for a, b in zip(P, P[1:]):
        if b[1] <= y <= a[1]:
            t = (a[1] - y) / (a[1] - b[1]); return a[0] + (b[0] - a[0]) * t
    return 206

SIGNS = []
for w in WORLDS:
    x, y = P[w['first'] - 1]; sx = 16 if x > 206 else W - 176
    SIGNS.append({'x': sx, 'y': y - 110, 'w': 160, 'h': 80, 'side': 'left' if x > 206 else 'right'})

LAKES = []; OBST = []; CURZ = [0]; PROPS = []
def in_lake(x, y, pad):
    return any(((x - lx) / (rx + pad)) ** 2 + ((y - ly) / (ry + pad)) ** 2 < 1 for lx, ly, rx, ry, ice, z in LAKES)
# clearings kept free for Sheru (worlds.json 'clearings', units up from the map bottom)
CLEARINGS = [(c['x1'], H - c['yTop'], c['x2'], H - c['yBottom']) for c in CFG.get('clearings', [])]
def in_clearing(x, y, pad=0):
    if any(a1 - pad < x < a2 + pad and b1 - pad < y < b2 + pad for a1, b1, a2, b2 in CLEARINGS): return True
    # the village roads and streams too (and the ground just below them, where a tall thing would cover them on screen)
    # (the 3D map stands trees half their size lower down the screen, so look below the spot too)
    return near_lane(x, y, pad + 6) or near_lane(x, y - 28, pad + 4) or near_lane(x, y + 28, pad + 6)
def _lot_ok(hx, yb, z):
    top, bot = zone_y(z)
    x1, x2, y1, y2 = hx - 34, hx + 34, yb - 62, yb + 16       # the yard, and the house standing up the screen
    if x1 < 4 or x2 > W - 4 or y1 < top + 30 or y2 > bot - 30: return False
    sg = SIGNS[z]
    if y1 < sg['y'] + sg['h'] + 40 and y2 > sg['y'] - 30: return False      # the sign's band (it may stand on either side)
    if any(x1 - 4 < a2 and x2 + 4 > a1 and y1 - 4 < b2 and y2 + 4 > b1 for a1, b1, a2, b2 in CLEARINGS): return False
    for L in LANES:     # nor on a road or a stream (its roof may hide a bit of one behind it, as a real house would)
        reach = 26 if L['k'] == 'creek' else 58      # a roof may hide a bit of the stream, never the road or the track
        if L['y0'] - 90 < yb < L['y1'] + 90 and any(x1 - L['hw'] - 4 < px < x2 + L['hw'] + 4 and yb - reach - L['hw'] - 4 < py < y2 + L['hw'] + 3 for px, py in L['dense']): return False
    for i, (nx, ny) in enumerate(P, start=1):
        if abs(ny - yb) > 220 or i % 10: continue
        if i % 10 == 0:
            side = -1 if nx > 206 else 1
            c1, c2 = sorted((nx + side * 34, nx + side * 104))
            if x1 < c2 + 12 and x2 > c1 - 12 and y1 - 14 < ny + 30 and y2 > ny - 30: return False
    d = segdist(hx, yb - 23)
    if d < 36: return False
    if d < 100:
        for sx in range(int(x1), int(x2) + 1, 8):
            for sy in range(int(y1), int(y2) + 1, 8):
                if segdist(sx, sy) < 36: return False
    return True

# ---- a cart road and a stream at every village
# A stream runs across the map just below the village fence and a road one level lower; a track runs from the village
# gate down to the road, over the stream on a little bridge, and the trail crosses the stream on another. Both keep
# clear of every level button and chest; where Sheru stands they stop short (the stream then ends in a pond).
LANES = []
STATION = {}
STYLE_OF = {v['world'] - 1: v.get('style', 'farm') for v in CFG.get('villages', [])}
def _pdist(x, y, pts):
    best = 1e9
    for (x1, y1), (x2, y2) in zip(pts, pts[1:]):
        dx, dy = x2 - x1, y2 - y1; LL = dx * dx + dy * dy
        t = 0 if LL == 0 else max(0, min(1, ((x - x1) * dx + (y - y1) * dy) / LL))
        best = min(best, math.hypot(x - x1 - t * dx, y - y1 - t * dy))
    return best
def near_lane(x, y, pad, kinds=('road', 'creek', 'spur')):
    for L in LANES:
        if L['k'] in kinds and L['y0'] - pad - 12 < y < L['y1'] + pad + 12 and _pdist(x, y, L['pts']) < L['hw'] + pad: return True
    return False
def _dense(pts, step=3):
    out = []
    for (x1, y1), (x2, y2) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(x2 - x1, y2 - y1) / step))
        out += [(x1 + (x2 - x1) * k / n, y1 + (y2 - y1) * k / n) for k in range(n)]
    return out + [pts[-1]]
def _add_lane(k, pts, hw, z):
    ys = [p[1] for p in pts]
    LANES.append({'k': k, 'pts': pts, 'hw': hw, 'z': z, 'y0': min(ys), 'y1': max(ys), 'dense': _dense(pts)})
    PROPS.append({'k': k, 'x': round(sum(p[0] for p in pts) / len(pts), 1), 'y': round(sum(ys) / len(ys), 1), 'w': hw, 'z': z,
                  'pts': [round(c, 1) for p in pts for c in p]})
def _side(x, y): return x - pathx(y)

def _lanes(z, lv, side):
    vb = (150 + (lv - 1) * SP) - 120                      # up from the bottom, as in village()
    x0 = 244 if side == 'right' else 8
    theme = WORLDS[z]['theme']
    sq = (x0 - 8, H - (vb + 300), x0 + 168, H - (vb + 12))   # the village square (svg)
    # Sheru's spots (not the villages): a lane that would run into one stops short of it
    sheru = [r for r in CLEARINGS if not (r[0] < sq[0] + 30 < r[2] and r[1] < sq[1] + 30 < r[3])]
    nodes = [(i, nx, ny) for i, (nx, ny) in enumerate(P, start=1) if abs(ny - (H - vb)) < 420]
    def clearance(pts, hw):
        d = 1e9
        for i, nx, ny in nodes:
            d = min(d, _pdist(nx, ny, pts))
            if i % 10 == 0:                                  # the milestone chest beside the button
                s = -1 if nx > 206 else 1
                c1, c2 = sorted((nx + s * 34, nx + s * 104))
                for px, py in _dense(pts, 6):
                    if c1 - hw - 8 < px < c2 + hw + 8 and ny - 30 - hw - 8 < py < ny + 30 + hw + 8: return -1
        return d
    # from the village's side of the map to the other
    xs = [-12 + k * 8 for k in range(55)]
    if side == 'right': xs = xs[::-1]
    def lane(up, hw, amp_max, seed):
        rnd = random.Random(seed)
        for amp in (amp_max, amp_max * 0.6, amp_max * 0.3, 0):
            for _ in range(12):
                ph = rnd.uniform(0, 6.3)
                pts = []
                for x in xs:
                    y = H - up + amp * math.sin(x / W * 5 + ph)
                    if any(a1 - hw - 10 < x < a2 + hw + 10 and b1 - hw - 10 < y < b2 + hw + 10 for a1, b1, a2, b2 in sheru): break
                    pts.append((round(x, 1), round(y, 1)))
                if len(pts) > 6 and clearance(pts, hw) >= 34: return pts, len(pts) < len(xs)
        return None, False
    # halfway between two level buttons, where the trail crosses at its farthest from both: the stream just below the
    # village fence, the road one button lower
    ups = [H - y for x, y in P]
    mids = [(ups[i] + ups[i + 1]) / 2 for i in range(len(ups) - 1)]
    m = max(v for v in mids if v < vb - 4)
    creek, cut_c = lane(m, 7, 5, 8800 + z)
    road, cut_r = lane(m - SP, 6, 3, 8900 + z)
    if not creek or not road:
        print('  world', z + 1, ': no room for a road and a stream'); return
    _add_lane('creek', creek, 7, z)
    if theme == 'snow': PROPS[-1]['ice'] = True
    if cut_c:                                             # a stream that has to stop ends in a little pond
        ex_, ey_ = creek[-1]
        LAKES.append((ex_ + (-22 if side == 'right' else 22), ey_, 28, 15, theme == 'snow', z))
    _add_lane('road', road, 6, z)
    if STYLE_OF.get(z) == 'railway': PROPS[-1]['rail'] = True
    if cut_r: PROPS[-1]['dead'] = True
    gx = x0 + 81; gy = H - (vb + 18)                          # a track from the gate down to the road, over the stream
    ry = min(road, key=lambda p: abs(p[0] - gx))[1]
    _add_lane('spur', [(gx, gy), (gx, round(ry, 1))], 4.5, z)
    if STYLE_OF.get(z) == 'railway':
        # the station: a platform beside the line at the foot of the gate track, on whichever side has room
        for sd in ((-1, 1, -1.4, 1.4, -1.8, 1.8) if gx > 206 else (1, -1, 1.4, -1.4, 1.8, -1.8)):
            sx, sy = gx + sd * 40, ry - 6 - 12
            if min(segdist(sx + dx, sy) for dx in (-28, 0, 28)) > 30 and 32 < sx < W - 32:
                STATION[z] = (round(sx, 1), round(sy, 1)); CLEARINGS.append((sx - 34, sy - 40, sx + 34, sy + 12)); break
for _v in CFG.get('villages', []): _lanes(_v['world'] - 1, _v['level'], _v['side'])
print('lanes:', len(LANES))

LOTS = {}
LOT_ROUTE = {}     # (world, x, y) -> the way to the square when the straight way would wade through the stream
def _seg_clear(a, b, wet_ok=False):
    for t in range(21):
        x, y = a[0] + (b[0] - a[0]) * t / 20, a[1] + (b[1] - a[1]) * t / 20
        if segdist(x, y) < 16 or (not wet_ok and near_lane(x, y, 3, ('creek',))): return False
    return True
for _v in CFG.get('villages', []):
    _z = _v['world'] - 1; _vb = (150 + (_v['level'] - 1) * SP) - 120
    _x0 = 244 if _v['side'] == 'right' else 8
    _cx, _cy = _x0 + 80, H - (_vb + 150)
    _rnd = random.Random(8100 + _z)
    _cand = []
    for _hx in range(34, W - 33, 8):
        for _yb in range(int(H - (_vb + 500)), int(H - (_vb - 330)), 8):
            _dd = math.hypot(max(0, abs(_hx - _cx) - 80), max(0, abs(_yb - 23 - _cy) - 150))
            if _dd > 230 or not _lot_ok(_hx, _yb, _z): continue
            # the way to the village square must not cross the trail, nor wade through the stream: across the water it
            # goes up the gate track and over its bridge
            _door = (_hx, _yb - 10)
            if _seg_clear(_door, (_cx, _cy)): _route = []
            else:
                _sp = [L for L in LANES if L['z'] == _z and L['k'] == 'spur']
                if not _sp: continue
                (_gx, _gy), (_, _ry) = _sp[0]['pts']
                _route = None
                for _wy in ((_door[1], _ry) if _gy < _door[1] < _ry else (_ry,)):    # onto the track beside the house, or at its foot
                    if _seg_clear(_door, (_gx, _wy)) and _seg_clear((_gx, _wy), (_gx, _gy), True): _route = [(_gx, _wy), (_gx, _gy)]; break
                if _route is None:
                    # or down to the road and along it (it crosses the trail anyway), then up the track
                    _rd = [L for L in LANES if L['z'] == _z and L['k'] == 'road'][0]
                    _px, _py = min(_rd['pts'], key=lambda q: abs(q[0] - _hx))
                    if abs(_px - _hx) < 10 and _seg_clear(_door, (_px, _py)) and _seg_clear((_gx, _ry), (_gx, _gy), True):
                        _route = [(_px, _py), (_gx, _ry), (_gx, _gy)]
                if _route is None: continue
            LOT_ROUTE[(_z, _hx, _yb)] = _route
            _cand.append((_dd + _rnd.uniform(0, 14), _hx, _yb))
    _cand.sort()
    _got = []
    for _d, _hx, _yb in _cand:
        if len(_got) >= 8: break
        if all(abs(_hx - a) > 72 or abs(_yb - b) > 80 for a, b in _got): _got.append((_hx, _yb))
    _got.sort(key=lambda p: p[1])                              # back row first, so nearer houses draw over farther ones
    LOTS[_z] = _got
    for _hx, _yb in _got: CLEARINGS.append((_hx - 38, _yb - 66, _hx + 38, _yb + 20))
print('village lots:', {z + 1: len(v) for z, v in LOTS.items()})
def clear(x, y, m):
    if segdist(x, y) < m: return False
    if in_lake(x, y, 26): return False
    if in_clearing(x, y): return False
    for s in SIGNS:
        if s['x'] - 6 < x < s['x'] + 166 and s['y'] - 6 < y < s['y'] + 80: return False
    return True

S = []
GROUND = {'forest': '#BFDDA0', 'autumn': '#E4D6A2', 'lakes': '#C8E2C9', 'mountains': '#CFD6C6', 'snow': '#EEF3F7', 'canyon': '#F1D8B0'}
SUMMER = [('#3E7A36', '#5C9C46', '#8CC765'), ('#46833A', '#68A84E', '#9DD274'), ('#356B34', '#4F8D44', '#7FBA5C'), ('#5A8A33', '#7BAA45', '#AED36A')]
AUTUMN = [('#B5532A', '#D9763A', '#F2A65A'), ('#C27C1E', '#E0A030', '#F6CB5E'), ('#9C3F28', '#C25A34', '#E58A52'), ('#5A8A33', '#7BAA45', '#AED36A')]
LEAF = SUMMER

def tree(x, y, s):
    if in_clearing(x, y): return
    OBST.append((x, y - s * 0.1, s * 0.45))
    d, m, l = random.choice(LEAF); r = s * 0.3
    PROPS.append({'k': 'tree', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'c': [d, m, l], 'z': CURZ[0]})
    o = f'<ellipse cx="{x+s*0.08:.0f}" cy="{y+s*0.5:.0f}" rx="{s*0.5:.0f}" ry="{s*0.13:.0f}" fill="rgba(30,40,10,0.25)"/>'
    o += f'<path d="M {x-s*0.05:.0f} {y+s*0.52:.0f} L {x-s*0.03:.0f} {y+s*0.05:.0f} L {x+s*0.04:.0f} {y+s*0.05:.0f} L {x+s*0.06:.0f} {y+s*0.52:.0f} Z" fill="#6B4423"/>'
    for cx, cy, k in [(-0.22, 0.02, 0.85), (0.22, 0.0, 0.85), (0, -0.18, 1.0), (-0.1, 0.1, 0.8), (0.12, 0.12, 0.8)]:
        o += f'<circle cx="{x+cx*s:.0f}" cy="{y+cy*s:.0f}" r="{r*k:.1f}" fill="{d}"/>'
    for cx, cy, k in [(-0.16, -0.04, 0.62), (0.06, -0.24, 0.7), (0.2, -0.04, 0.55)]:
        o += f'<circle cx="{x+cx*s:.0f}" cy="{y+cy*s:.0f}" r="{r*k:.1f}" fill="{m}"/>'
    for cx, cy, k in [(-0.12, -0.12, 0.3), (0.04, -0.3, 0.32)]:
        o += f'<circle cx="{x+cx*s:.0f}" cy="{y+cy*s:.0f}" r="{r*k:.1f}" fill="{l}" opacity="0.9"/>'
    S.append(o)

def pine(x, y, s, snow=False):
    if in_clearing(x, y): return
    OBST.append((x, y, s * 0.36))
    lt, dk = ('#4C8B52', '#2D5E37') if not snow else ('#5C8C70', '#3B6550')
    PROPS.append({'k': 'pine', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'snow': snow, 'z': CURZ[0]})
    o = f'<ellipse cx="{x+s*0.1:.0f}" cy="{y+s*0.5:.0f}" rx="{s*0.36:.0f}" ry="{s*0.09:.0f}" fill="rgba(30,40,10,0.25)"/><rect x="{x-s*0.04:.0f}" y="{y+s*0.32:.0f}" width="{s*0.08:.0f}" height="{s*0.2:.0f}" fill="#5E3B1E"/>'
    for k in range(5):
        f = k / 4; w = s * (0.4 - 0.27 * f); bot = y + s * (0.38 - 0.2 * k); top = bot - s * 0.34
        o += f'<polygon points="{x-w:.1f},{bot:.1f} {x:.1f},{bot+s*0.04:.1f} {x:.1f},{top:.1f}" fill="{lt}"/><polygon points="{x:.1f},{bot+s*0.04:.1f} {x+w:.1f},{bot:.1f} {x:.1f},{top:.1f}" fill="{dk}"/>'
        if snow:
            o += f'<polygon points="{x-w*0.55:.1f},{top+s*0.17:.1f} {x-w*0.15:.1f},{top+s*0.2:.1f} {x+w*0.3:.1f},{top+s*0.16:.1f} {x:.1f},{top:.1f}" fill="#FFFFFF"/>'
    S.append(o)

def bush(x, y, s):
    if in_clearing(x, y): return
    OBST.append((x, y, s * 0.7))
    d, m, l = random.choice(LEAF)
    PROPS.append({'k': 'bush', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'c': [d, m, l], 'z': CURZ[0]})
    S.append(f'<ellipse cx="{x:.0f}" cy="{y+s*0.35:.0f}" rx="{s*0.7:.0f}" ry="{s*0.15:.0f}" fill="rgba(30,40,10,0.2)"/><circle cx="{x-s*0.35:.0f}" cy="{y+s*0.1:.0f}" r="{s*0.32:.0f}" fill="{d}"/><circle cx="{x+s*0.35:.0f}" cy="{y+s*0.1:.0f}" r="{s*0.3:.0f}" fill="{d}"/><circle cx="{x:.0f}" cy="{y-s*0.05:.0f}" r="{s*0.4:.0f}" fill="{m}"/><circle cx="{x-s*0.1:.0f}" cy="{y-s*0.18:.0f}" r="{s*0.16:.0f}" fill="{l}"/>')

def grass(x, y):
    if in_clearing(x, y): return
    PROPS.append({'k': 'grass', 'x': round(x, 1), 'y': round(y, 1), 'z': CURZ[0]})
    S.append(f'<path d="M {x-4:.0f} {y:.0f} l -2 -7 M {x:.0f} {y:.0f} l 0 -9 M {x+4:.0f} {y:.0f} l 2 -7" stroke="#4E8A3C" stroke-width="1.6" stroke-linecap="round"/>')

def lake(x, y, rx, ry, ice=False):
    # a lake that would land on a clearing (a village, Sheru) moves to the nearest free spot beside the trail
    hit = lambda x, y: any(x - rx - 6 < a2 and x + rx + 6 > a1 and y - ry - 6 < b2 and y + ry + 6 > b1 for a1, b1, a2, b2 in CLEARINGS) or near_lane(x, y, min(rx, ry) + 10) or any(near_lane(x + rx * math.cos(a), y + ry * math.sin(a), 12) for a in [i * math.pi / 8 for i in range(16)])
    if hit(x, y):
        spot = None
        for dy in (0, -60, 60, -120, 120, -180, 180, -240, 240):
            for nx in (x, W - x, 16 + rx, W - 16 - rx):
                ny = y + dy
                if not hit(nx, ny) and abs(nx - pathx(ny)) > rx + 34 and segdist(nx, ny) > ry + 30 and not in_lake(nx, ny, rx):
                    spot = (nx, ny); break
            if spot: break
        if not spot: return
        x, y = spot
    LAKES.append((x, y, rx, ry, ice, CURZ[0]))
    f = '#DCEFF7' if ice else '#93CBE0'; st = '#FFFFFF' if ice else '#C9E9F1'
    S.append(f'<ellipse cx="{x:.0f}" cy="{y:.0f}" rx="{rx:.0f}" ry="{ry:.0f}" fill="{f}" stroke="{st}" stroke-width="5"/>')
    if ice: S.append(f'<path d="M {x-rx*0.5:.0f} {y-ry*0.1:.0f} l {rx*0.3:.0f} {-ry*0.3:.0f} M {x+rx*0.05:.0f} {y+ry*0.3:.0f} l {rx*0.35:.0f} {-ry*0.4:.0f}" stroke="#FFFFFF" stroke-width="3" stroke-linecap="round"/>')
    else: S.append(f'<path d="M {x-rx*0.45:.0f} {y-ry*0.15:.0f} q 6 -5 12 0 t 12 0 M {x+rx*0.05:.0f} {y+ry*0.3:.0f} q 6 -5 12 0 t 12 0" fill="none" stroke="#E4F4F8" stroke-width="2" stroke-linecap="round"/>')

def reeds(x, y):
    PROPS_REEDS.append((x, y))
    if in_clearing(x, y, 12) or not any(abs(math.hypot((x - lx) / (rx + 14), (y - ly) / (ry + 10)) - 0.92) < 0.25 for lx, ly, rx, ry, ice, z in LAKES): return
    S.append(''.join(f'<path d="M {x+d:.0f} {y:.0f} q {d/3:.0f} -10 {d/2:.0f} -18" fill="none" stroke="#5E8C4A" stroke-width="2.5" stroke-linecap="round"/>' for d in (-6, 0, 6)))

def rock(x, y, s):
    if in_clearing(x, y, s): return
    OBST.append((x, y, s))
    PROPS.append({'k': 'rock', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'z': CURZ[0]})
    S.append(f'<ellipse cx="{x:.0f}" cy="{y:.0f}" rx="{s:.0f}" ry="{s*0.65:.0f}" fill="#A3A9AF"/><ellipse cx="{x-s*0.25:.0f}" cy="{y-s*0.2:.0f}" rx="{s*0.45:.0f}" ry="{s*0.25:.0f}" fill="#C2C7CC"/>')

def cactus(x, y, s):
    if in_clearing(x, y - s * 0.5, s * 0.5): return
    OBST.append((x, y - s * 0.5, s * 0.45))
    PROPS.append({'k': 'cactus', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'z': CURZ[0]})
    S.append(f'<g fill="#5E9E58"><rect x="{x-s*0.12:.0f}" y="{y-s:.0f}" width="{s*0.24:.0f}" height="{s:.0f}" rx="{s*0.12:.0f}"/><rect x="{x-s*0.42:.0f}" y="{y-s*0.7:.0f}" width="{s*0.18:.0f}" height="{s*0.4:.0f}" rx="{s*0.09:.0f}"/><rect x="{x-s*0.42:.0f}" y="{y-s*0.38:.0f}" width="{s*0.34:.0f}" height="{s*0.14:.0f}" rx="{s*0.07:.0f}"/><rect x="{x+s*0.24:.0f}" y="{y-s*0.85:.0f}" width="{s*0.18:.0f}" height="{s*0.45:.0f}" rx="{s*0.09:.0f}"/><rect x="{x+s*0.08:.0f}" y="{y-s*0.5:.0f}" width="{s*0.34:.0f}" height="{s*0.14:.0f}" rx="{s*0.07:.0f}"/></g>')

def mesa(x, y, w, h):
    if in_clearing(x, y - h * 0.5, w * 0.5): return
    OBST.append((x, y - h * 0.5, w * 0.5))
    PROPS.append({'k': 'mesa', 'x': round(x, 1), 'y': round(y, 1), 'w': round(w, 1), 'h': round(h, 1), 'z': CURZ[0]})
    S.append(f'<polygon points="{x-w/2:.0f},{y:.0f} {x+w/2:.0f},{y:.0f} {x+w*0.36:.0f},{y-h:.0f} {x-w*0.36:.0f},{y-h:.0f}" fill="#D48A52"/><rect x="{x-w*0.4:.0f}" y="{y-h*0.6:.0f}" width="{w*0.8:.0f}" height="{h*0.12:.0f}" fill="#C0743F"/><rect x="{x-w*0.44:.0f}" y="{y-h*0.3:.0f}" width="{w*0.88:.0f}" height="{h*0.1:.0f}" fill="#C0743F"/>')

def free_x(y, margin=70, w=0):
    for _ in range(30):
        x = _free_x(y, margin, w)
        if not in_clearing(x, y, w + 10): return x
    return x
def _free_x(y, margin=70, w=0):
    px = pathx(y)
    opts = [r for r in ((16 + w, px - margin - w), (px + margin + w, W - 16 - w)) if r[1] - r[0] > 10]
    if not opts: return (16 + w) if px > 206 else (W - 16 - w)
    return random.uniform(*random.choice(opts))

def forest(t, b, step, margin, pine_share, snow=False):
    pts = []; yy = t + 20
    while yy < b:
        xx = 8 + random.uniform(0, step / 2)
        while xx < W - 4:
            x = xx + random.uniform(-step * 0.3, step * 0.3); y = yy + random.uniform(-step * 0.3, step * 0.3)
            if t < y < b and clear(x, y, margin): pts.append((y, x))
            xx += step
        yy += step * 0.62
    for y, x in sorted(pts):
        if snow or random.random() < pine_share: pine(x, y, random.uniform(40, 58), snow)
        else: tree(x, y, random.uniform(42, 58))

def ridge(base, h0, h1, light, shade, snowline):
    x = -40; peaks = []
    while x < W + 40:
        w = random.uniform(120, 190); h = random.uniform(h0, h1); peaks.append((x + w / 2, w, h)); x += w * random.uniform(0.5, 0.7)
    for cx, w, h in peaks:
        top = (cx + random.uniform(-10, 10), base - h); L = (cx - w / 2, base); R = (cx + w / 2, base)
        PROPS.append({'k': 'peak', 'x': round(top[0], 1), 'y': round(base, 1), 'w': round(w, 1), 'h': round(h, 1), 'light': light, 'shade': shade, 'snowline': snowline, 'z': CURZ[0]})
        sh1 = (cx - w * 0.2, base - h * 0.55); sh2 = (cx + w * 0.15, base - h * 0.6)
        S.append(f'<polygon points="{L[0]:.0f},{L[1]:.0f} {sh1[0]:.0f},{sh1[1]:.0f} {top[0]:.0f},{top[1]:.0f} {sh2[0]:.0f},{sh2[1]:.0f} {R[0]:.0f},{R[1]:.0f}" fill="{light}"/>')
        S.append(f'<polygon points="{top[0]:.0f},{top[1]:.0f} {top[0]+w*0.05:.0f},{base-h*0.45:.0f} {cx+w*0.02:.0f},{base:.0f} {R[0]:.0f},{R[1]:.0f} {sh2[0]:.0f},{sh2[1]:.0f}" fill="{shade}"/>')
        S.append(f'<path d="M {top[0]:.0f} {top[1]:.0f} L {top[0]-w*0.12:.0f} {base-h*0.35:.0f} M {top[0]:.0f} {top[1]:.0f} L {top[0]+w*0.2:.0f} {base-h*0.3:.0f}" stroke="rgba(255,255,255,0.18)" stroke-width="2" fill="none"/>')
        if snowline:
            sl = h * snowline; yl = top[1] + sl
            xat = lambda yv, side: top[0] + side * (yv - top[1]) / h * w * 0.5
            pts = [(xat(yl, -1), yl), (xat(yl, -1) + w * 0.06, yl - sl * 0.25), (top[0] - w * 0.04, yl + sl * 0.15), (top[0] + w * 0.03, yl - sl * 0.2), (top[0] + w * 0.09, yl + sl * 0.1), (xat(yl, 1), yl), (top[0], top[1])]
            S.append('<polygon points="' + ' '.join(f'{a:.0f},{b:.0f}' for a, b in pts) + '" fill="#F7F9FB"/>')
            S.append(f'<polygon points="{top[0]:.0f},{top[1]:.0f} {xat(yl,1):.0f},{yl:.0f} {top[0]+w*0.09:.0f},{yl+sl*0.1:.0f} {top[0]+w*0.03:.0f},{yl-sl*0.2:.0f}" fill="#D9E2EA"/>')

def treeline(base, snow=False):
    x = -6
    while x < W + 6:
        pine(x, base - 14 + random.uniform(-6, 6), random.uniform(26, 36), snow); x += random.uniform(12, 20)

def meadow(y1, y2, c1, c2, op=1):
    PROPS.append({'k': 'meadow', 'y1': round(y1, 1), 'y2': round(y2, 1), 'c1': c1, 'c2': c2, 'op': op, 'z': CURZ[0]})
    gid = f'm{len(S)}'
    S.append(f'<defs><linearGradient id="{gid}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{c1}"/><stop offset="1" stop-color="{c2}" stop-opacity="{op}"/></linearGradient></defs><rect x="0" y="{y1:.0f}" width="{W}" height="{y2-y1:.0f}" fill="url(#{gid})"/>')

BRIDGES = []
PROPS_REEDS = []
def pond(t, b, rx=58, ry=26):
    for k in range(400):
        y = random.uniform(t + 120, b - 120)
        x = random.uniform(16 + rx, W - 16 - rx)
        ok = all(segdist(x + rx * 1.1 * math.cos(a), y + ry * 1.25 * math.sin(a)) > 40 for a in [i * math.pi / 8 for i in range(16)])
        ok = ok and all(not (s['x'] - 20 < x + rx and x - rx < s['x'] + 180 and s['y'] - 20 < y + ry and y - ry < s['y'] + 100) for s in SIGNS)
        ok = ok and not in_lake(x, y, 80) and not any(x - rx - 10 < a2 and x + rx + 10 > a1 and y - ry - 10 < b2 and y + ry + 10 > b1 for a1, b1, a2, b2 in CLEARINGS)
        if ok:
            lake(x, y, rx, ry); reeds(x - rx + 4, y + 4); reeds(x + rx - 6, y - 2); return True
    return False
def theme_forest(t, b, autumn=False):
    global LEAF
    LEAF = AUTUMN if autumn else SUMMER
    pond(t, b) or pond(t, b, 46, 21)
    for _ in range(int((b - t) / 15)):
        x, y = random.uniform(10, W - 10), random.uniform(t + 20, b - 10)
        if clear(x, y, 36): grass(x, y)
    forest(t, b, 46, 62, 0.25 if autumn else 0.45)
    for _ in range(10):
        y = random.uniform(t + 30, b - 30); x = random.uniform(20, W - 20)
        if clear(x, y, 44): bush(x, y, random.uniform(16, 24))
    LEAF = SUMMER

def theme_lakes(t, b, first, last):
    mid = (first + last) // 2
    a, c = P[mid - 2], P[mid - 1]; mx, my = (a[0] + c[0]) / 2, (a[1] + c[1]) / 2
    lake(mx, my, 170, 52); BRIDGES.append((mx, my, mid - 2))
    lks = []
    for y in [t + 130, b - 170]:
        x = free_x(y, 100, 56); lake(x, y, 66, 32); reeds(x - 62, y + 4); reeds(x + 60, y - 2); lks.append((x, y))
    pts = []; yy = t + 20
    while yy < b:
        for _ in range(4):
            x = random.uniform(8, W - 8); y = yy + random.uniform(-15, 15)
            ok = not (abs(y - my) < 80 and abs(x - mx) < 200) and all(math.hypot((x - lx) / 1.4, y - ly) > 70 for lx, ly in lks)
            if ok and clear(x, y, 60): pts.append((y, x))
        yy += 34
    for y, x in sorted(pts): (pine if random.random() < 0.35 else tree)(x, y, random.uniform(40, 54))

def theme_mountains(t, b):
    h = b - t
    r1, r2, r3 = t + h * 0.22, t + h * 0.52, t + h * 0.84
    ridge(r1, 140, 210, '#B4C0CD', '#97A4B3', 0.34); meadow(r1 - 2, r2, '#9FB28C', '#8EA57A'); treeline(r1)
    ridge(r2, 130, 190, '#98A4B1', '#7B8896', 0.3); meadow(r2 - 2, r3, '#93AA7E', '#86A06F'); treeline(r2)
    ridge(r3, 110, 170, '#848F9B', '#66717D', 0.26); meadow(r3 - 2, b + 60, '#8AA472', '#8AA472', 0); treeline(r3)
    pond(r3 + 20, b + 60, 50, 22) or pond(t + 60, b, 46, 21)
    for y0, y1, n in [(r1 + 30, r2 - 60, 10), (r2 + 30, r3 - 60, 10), (r3 + 30, b - 20, 14)]:
        for _ in range(n):
            y = random.uniform(y0, y1); x = random.uniform(16, W - 16)
            if clear(x, y, 50): (rock(x, y, random.uniform(8, 12)) if random.random() < 0.35 else pine(x, y, random.uniform(32, 46)))

def theme_snow(t, b):
    h = b - t
    ridge(t + h * 0.21, 120, 180, '#C3CDD8', '#A6B3C1', 0.42)
    lks = []
    for y in [t + h * 0.37, b - h * 0.22]:
        x = free_x(y, 95, 56); lake(x, y, 64, 28, ice=True); lks.append((x, y))
    pts = []; yy = t + h * 0.23
    while yy < b:
        for _ in range(4):
            x = random.uniform(8, W - 8); y = yy + random.uniform(-14, 14)
            if clear(x, y, 60) and all(math.hypot((x - lx) / 1.4, y - ly) > 66 for lx, ly in lks): pts.append((y, x))
        yy += 36
    for y, x in sorted(pts): pine(x, y, random.uniform(40, 56), snow=True)

def theme_canyon(t, b):
    for k in range(4):
        y = t + 160 + k * (b - t - 240) / 3; mesa(free_x(y, 80, 50), y, random.uniform(100, 130), random.uniform(48, 62))
    for _ in range(9):
        y = random.uniform(t + 40, b - 30); cactus(free_x(y, 56, 10), y, random.uniform(26, 36))
    for _ in range(5):
        y = random.uniform(t + 40, b - 30); rock(free_x(y, 56, 8), y, random.uniform(7, 11))

# ground gradient stops (SVG, top to bottom)
stops = []
for z, w in enumerate(WORLDS):
    t, b = zone_y(z); g = GROUND[w['theme']]
    stops.append((t + 50 if z < len(WORLDS) - 1 else 0, g)); stops.append((b - 50 if z > 0 else H, g))
stops.sort()
GRAD = '<defs><linearGradient id="ground" x1="0" y1="0" x2="0" y2="1">' + ''.join(f'<stop offset="{y/H:.5f}" stop-color="{c}"/>' for y, c in stops) + '</linearGradient></defs>' + f'<rect x="0" y="0" width="{W}" height="{H}" fill="url(#ground)"/>'

for z, w in enumerate(WORLDS):
    random.seed(1000 + z); CURZ[0] = z
    t, b = zone_y(z); th = w['theme']
    if th in ('forest', 'autumn'): theme_forest(t, b, th == 'autumn')
    elif th == 'lakes': theme_lakes(t, b, w['first'], w['last'])
    elif th == 'mountains': theme_mountains(t, b)
    elif th == 'snow': theme_snow(t, b)
    elif th == 'canyon': theme_canyon(t, b)
    else: raise SystemExit(f'Unknown theme {th!r} in world {w["name"]!r}')

VILLAGES = []
def cottage(x, yb, w, h, wall, roof, snow, b='cottage'):
    PROPS.append({'k': 'house', 'x': round(x, 1), 'y': round(yb, 1), 'w': w, 'h': h, 'wall': wall, 'roof': roof, 'snow': snow, 'b': b, 'z': CURZ[0]})
    rh = h * 0.8
    o = f'<ellipse cx="{x + w * 0.1:.1f}" cy="{yb + 1.5:.1f}" rx="{w * 0.62:.1f}" ry="{w * 0.12:.1f}" fill="rgba(30,30,10,0.28)"/>'
    o += f'<rect x="{x - w / 2:.1f}" y="{yb - h:.1f}" width="{w:.1f}" height="{h:.1f}" fill="{wall}"/>'
    o += f'<rect x="{x + w * 0.18:.1f}" y="{yb - h:.1f}" width="{w * 0.32:.1f}" height="{h:.1f}" fill="rgba(0,0,0,0.08)"/>'
    cx = x + w * 0.24
    o += f'<rect x="{cx - 3:.1f}" y="{yb - h - rh * 0.95:.1f}" width="6" height="{rh * 0.7:.1f}" fill="#8A5A44"/><rect x="{cx - 3.8:.1f}" y="{yb - h - rh * 0.95:.1f}" width="7.6" height="2.4" fill="#6E4636"/>'
    o += f'<polygon points="{x - w / 2 - 4:.1f},{yb - h + 1:.1f} {x + w / 2 + 4:.1f},{yb - h + 1:.1f} {x:.1f},{yb - h - rh:.1f}" fill="{roof}"/>'
    o += f'<polygon points="{x:.1f},{yb - h - rh:.1f} {x + w / 2 + 4:.1f},{yb - h + 1:.1f} {x + w * 0.1:.1f},{yb - h + 1:.1f}" fill="rgba(0,0,0,0.12)"/>'
    if snow:
        o += f'<polygon points="{x - w * 0.3:.1f},{yb - h - rh * 0.4:.1f} {x + w * 0.3:.1f},{yb - h - rh * 0.4:.1f} {x:.1f},{yb - h - rh:.1f}" fill="#FFFFFF"/>'
    o += f'<rect x="{x - 4:.1f}" y="{yb - 12:.1f}" width="8" height="12" rx="1.5" fill="#6B4423"/><circle cx="{x + 2.2:.1f}" cy="{yb - 6:.1f}" r="0.8" fill="#F0C040"/>'
    for wx in (x - w * 0.32, x + w * 0.3):
        o += f'<rect x="{wx - 4:.1f}" y="{yb - h * 0.72:.1f}" width="8" height="7" fill="#FFE59A" stroke="#7A4A2A" stroke-width="1.1"/><line x1="{wx:.1f}" y1="{yb - h * 0.72:.1f}" x2="{wx:.1f}" y2="{yb - h * 0.72 + 7:.1f}" stroke="#7A4A2A" stroke-width="0.8"/>'
    for k in range(3):
        o += f'<circle cx="{x - w / 2 + 3 + k * 4:.1f}" cy="{yb - 1:.1f}" r="1.5" fill="{("#F5A3B0", "#F9D98A", "#C7B2EF")[k]}"/>'
    S.append(o)
    return (cx, yb - h - rh * 0.95)

PLACE = {
    # b: the six square buildings (back row left-to-right-ish, then the front row), None = left out for the landmark
    'farm':        dict(b=['cottage'] * 6, lot='cottage'),
    'fishing':     dict(b=['hut'] * 6, lot='hut', walls=['#C9A27A', '#B98E62', '#D2B48C', '#A87E56'], roofs=['#D9B45A', '#C9A24A', '#E0C070']),
    'mountain':    dict(b=['stone', 'stone', None, 'stone', 'stone', 'stone'], lot='stone', walls=['#B8B2A6', '#A9A398', '#C4BDB0', '#9E988C'], roofs=['#5A6470', '#4E5763', '#6A5048', '#3F4A55']),
    'snow':        dict(b=['cabin', 'cabin', 'cabin', 'igloo', 'igloo', 'igloo'], lot='igloo', walls=['#9C6A3A', '#8B5A2B', '#A8743F'], roofs=['#7A4A24', '#5E3B1E']),
    'coffee':      dict(b=['adobe'] * 6, lot='adobe', walls=['#E8C9A0', '#E2B88A', '#F0D6B0', '#D9A877'], roofs=['#B5652B', '#A8552B', '#9A4A26']),
    'harvest':     dict(b=['barn', 'cottage', 'cottage', 'cottage', 'cottage', 'cottage'], lot='cottage', roofs=['#8E3A2A', '#B5652B', '#7A5A3A', '#9A6A2A']),
    'city':        dict(b=['block', 'block', 'block', 'shop', 'shop', 'shop'], lot='block', walls=['#E8DCC8', '#D9C2A6', '#C9D3DD', '#E6C9B8', '#D6D9C8'], roofs=['#7A8088', '#6A7078', '#8A6A58']),
    'festival':    dict(b=['cottage', 'cottage', 'cottage', 'tent', 'tent', 'tent'], lot='tent', roofs=['#E5432F', '#3E86D0', '#F2B91E', '#2FA39A', '#8E5BBF']),
    'observatory': dict(b=['stone', 'stone', None, 'stone', 'stone', 'stone'], lot='stone', walls=['#D8D2C4', '#C9C2B2', '#E2DCCD'], roofs=['#3E5A7A', '#2E4A6A', '#4A3E6A']),
    'castle':      dict(b=['chalet', 'chalet', None, 'chalet', 'chalet', 'chalet'], lot='chalet', walls=['#F1E3C8', '#E6D2B0', '#EDE1D0'], roofs=['#8E3A2A', '#2E5A4A', '#3E4A7A']),
    'desert':      dict(b=['adobe', 'dome', None, 'dome', 'adobe', 'dome'], lot='dome', walls=['#E2C08A', '#D9B276', '#E8CC9C', '#D2A868'], roofs=['#3E86D0', '#2FA39A', '#C0503A', '#E2B23A']),
    'fair':        dict(b=['cottage', 'cottage', None, 'tent', 'tent', 'tent'], lot='cottage', roofs=['#E5432F', '#F2B91E', '#3E86D0', '#E96A8E']),
    'chapel':      dict(b=['cottage', 'cottage', None, 'cottage', 'cottage', 'cottage'], lot='cottage', walls=['#F7F3EA', '#EFE8DA', '#F3EEE2'], roofs=['#3E6FA8', '#2E5A8E', '#5A7AA8', '#7A9A3A']),
    'railway':     dict(b=['brick', 'brick', None, 'brick', 'brick', 'brick'], lot='brick', walls=['#B5583A', '#A84E34', '#C0654A', '#9E4A30'], roofs=['#4E5763', '#5A6470', '#3F4A55']),
    'harbour':     dict(b=['cabin', 'warehouse', None, 'cabin', 'cabin', 'cabin'], lot='cabin', walls=['#3E6FA8', '#C0503A', '#E2B23A', '#2FA39A'], roofs=['#4E5763', '#3F4A55']),
}

def place_square(style, z, x0, vb, X, Y, P_, path, theme, chims):
    """The square of a non-farm village: its features (for the 3D map) and its people."""
    def feat(f, u, v, w=0, h=0, **kw):
        PROPS.append(dict({'k': 'feat', 'f': f, 'x': round(X(u), 1), 'y': round(Y(v), 1), 'w': w, 'h': h, 'style': style, 'z': z}, **kw))
    A = []
    def act(kind, u, v, rng=0, flip=False, **kw): A.append(dict({'kind': kind, 'range': rng, 'flip': flip}, **P_(u, v), **kw))
    def walk(kind, *pts): A.append({'kind': kind, 'range': 0, 'path': path(*pts), **P_(*pts[0])})
    def smoke(u, v): chims.append({'x': round(X(u), 1), 'y': round(vb + v, 1)})
    def oval(cu, cv, ru, rv, n=8): return [(round(cu + ru * math.cos(k * 2 * math.pi / n), 1), round(cv + rv * math.sin(k * 2 * math.pi / n), 1)) for k in range(n)]
    # everyone strolls about the square
    walk('walker1', (50, 100), (78, 140), (70, 205), (46, 214), (56, 150))
    walk('walker2', (110, 96), (84, 150), (92, 214), (120, 150))
    walk('walker4', (30, 206), (62, 216), (76, 184), (40, 168))
    s = style
    if s == 'fishing':
        feat('nets', 26, 62, 30); feat('fishrack', 124, 46, 50); feat('boat', 114, 184, 30); feat('boat', 142, 202, 26, flip=True); feat('barrels', 28, 196)
        act('netmender', 40, 60); act('netmender', 14, 64, flip=True)
        walk('fishman', (124, 30), (100, 90), (70, 150), (100, 120))
        act('wood', 100, 182, flip=False); act('kid', 70, 100, 10); act('cat', 60, 70, 6); act('cat', 130, 30, 5, flip=True)
        act('gulls', 80, 240, 50)
    elif s == 'mountain':
        feat('windmill', 140, 236); A.append({'kind': 'blades', 'range': 26, **P_(140, 236 + 19)})
        feat('terraces', 124, 46, 56, 40); feat('pen', 128, 185, 56, 46); feat('woodpile', 14, 80); feat('haystack', 20, 196); feat('haystack', 40, 204)
        act('farmer', 112, 40); act('farmer', 140, 52, flip=True); act('wood', 48, 80, flip=True)
        act('goat', 116, 178, 10); act('goat', 140, 194, 8, flip=True); act('goat', 126, 200, 6)
        walk('walker3', (60, 150), (90, 146), (84, 180), (56, 176)); walk('carrier', (84, 62), (104, 38), (126, 38), (100, 56))
        act('flock', 80, 250, 46)
    elif s == 'snow':
        feat('rink', 126, 186, 60, 44); feat('snowman', 28, 64); feat('sled', 50, 82); feat('firepit', 78, 62); feat('woodpile', 20, 196)
        smoke(78, 64); A.append({'kind': 'flame', 'range': 0, **P_(78, 63)})
        for k in range(3):
            lp = oval(126, 186, 22, 13)
            lp = lp[k * 3:] + lp[:k * 3]
            walk('skater', *lp)
        act('kid', 40, 86, 12); act('kid', 62, 96, 10); act('waver', 90, 66, flip=True); act('wood', 34, 196, flip=True)
        act('dog', 56, 120, 0); act('flock', 80, 250, 40)
    elif s == 'coffee':
        feat('coffee', 124, 46, 56, 40); feat('patio', 128, 186, 58, 44); feat('cafe', 26, 60); feat('cafe', 52, 78); feat('sacks', 26, 198)
        act('picker', 110, 40); act('picker', 140, 54, flip=True); act('farmer', 112, 182); act('farmer', 144, 196, flip=True)
        act('sitter', 18, 60); act('sitter', 60, 78, flip=True)
        walk('carrier', (40, 196), (70, 150), (100, 120), (80, 170))
        act('chicken', 90, 40, 6); act('dog', 70, 110, 0); act('flock', 80, 240, 46)
    elif s == 'harvest':
        feat('pumpkins', 124, 46, 56, 40); feat('scarecrow', 140, 50); feat('orchard', 128, 186, 56, 44); feat('well', 70, 66); feat('leafpile', 30, 62)
        feat('haystack', 20, 196); feat('haystack', 40, 204)
        act('picker', 110, 182); act('picker', 146, 196, flip=True); act('farmer', 112, 40); act('farmer', 40, 72, flip=True)
        act('kid', 28, 66, 6); act('chicken', 60, 40, 6); act('chicken', 80, 30, 5, flip=True)
        act('crows', 90, 240, 46)
    elif s == 'city':
        feat('fountain', 70, 64); A.append({'kind': 'jet', 'range': 0, **P_(70, 68)})
        feat('park', 124, 46, 56, 40); feat('market', 128, 186, 58, 44)
        for u, v in ((16, 96), (152, 92), (58, 154), (112, 154), (18, 30)): feat('lamp', u, v)
        walk('suit', (20, 100), (60, 160), (110, 210), (70, 140)); walk('suit', (150, 140), (90, 100), (40, 160), (90, 200))
        walk('umbrella', (100, 96), (60, 120), (40, 200), (80, 180)); walk('umbrella', (30, 150), (90, 130), (120, 214), (70, 220))
        act('sitter', 112, 40); act('sitter', 136, 40, flip=True); act('waver', 110, 172); act('waver', 146, 190, flip=True)
        for u, v in ((56, 52), (84, 50), (62, 84), (90, 80)): act('pigeon', u, v, 6, flip=u > 70)
        act('kid', 70, 92, 8)
    elif s == 'festival':
        feat('stage', 128, 192, 58, 36); feat('picnic', 124, 46, 56, 40); feat('foodstall', 28, 62); feat('gramophone', 72, 62)
        feat('bunting', 80, 150, 140)
        act('drummer', 118, 200); act('guitar', 134, 200); act('singer', 148, 198, flip=True)
        A.append({'kind': 'notes', 'range': 0, **P_(134, 214)}); A.append({'kind': 'notes', 'range': 0, **P_(72, 76)})
        for k, (u, v) in enumerate(((104, 166), (122, 160), (140, 164), (156, 158))): act('dancer', u, v, 3, flip=k % 2 == 1)
        act('waver', 40, 60, flip=True); act('balloonman', 90, 110); act('kid', 112, 40, 8); act('kid', 136, 50, 8)
        act('flock', 80, 250, 40)
    elif s == 'observatory':
        feat('observatory', 140, 236); feat('telescope', 30, 64); feat('orrery', 72, 64); feat('stones', 128, 186, 52, 40); feat('garden', 124, 46, 52, 32)
        act('astro', 22, 64); act('gazer', 120, 176); act('gazer', 140, 198, flip=True); act('farmer', 112, 42); act('kid', 70, 96, 8)
        walk('walker3', (60, 150), (90, 146), (84, 180), (56, 176))
        act('flock', 80, 250, 40)
    elif s == 'castle':
        feat('tower', 140, 236); feat('market', 124, 46, 56, 40); feat('firepit', 72, 62); feat('sled', 30, 72); feat('snowfort', 128, 184, 52, 36)
        smoke(72, 64); A.append({'kind': 'flame', 'range': 0, **P_(72, 63)})
        act('guard', 128, 212); act('guard', 154, 212, flip=True); act('waver', 112, 40); act('waver', 140, 50, flip=True)
        act('kid', 116, 184, 10); act('kid', 140, 190, 10); act('kid', 34, 80, 6); act('waver', 86, 64, flip=True)
        act('flock', 80, 250, 40)
    elif s == 'desert':
        feat('clocktower', 140, 236); feat('market', 124, 46, 56, 40); feat('oasis', 128, 186, 56, 44); feat('well', 70, 66); feat('palm', 22, 60); feat('palm', 52, 210)
        walk('camel', (30, 140), (90, 150), (96, 214), (40, 206)); walk('camel', (90, 100), (40, 120), (30, 180), (80, 170))
        act('waver', 112, 40); act('waver', 140, 50, flip=True); act('sitter', 30, 64); act('kid', 112, 176, 8)
        walk('carrier', (84, 62), (110, 170), (126, 172), (100, 120)); act('flock', 80, 250, 40)
    elif s == 'fair':
        feat('ferris', 140, 236); A.append({'kind': 'ferris', 'range': 24, **P_(140, 236 + 17)})
        feat('carousel', 124, 46, 44); feat('market', 128, 186, 56, 44); feat('bunting', 80, 150, 140)
        walk('robot', (30, 150), (90, 160), (86, 212), (50, 206)); walk('robot', (100, 96), (60, 110), (40, 150), (80, 130))
        act('balloonman', 66, 70); act('waver', 112, 178); act('waver', 144, 192, flip=True)
        act('kid', 40, 90, 10); act('kid', 90, 110, 10); act('kid', 110, 30, 8)
        act('flock', 80, 250, 40)
    elif s == 'chapel':
        feat('chapel', 140, 234); feat('flowers', 124, 46, 56, 40); feat('bench', 24, 62); feat('bench', 54, 78); feat('hedges', 128, 186, 54, 40); feat('well', 76, 70)
        for k, u in enumerate((118, 132, 146)): act('singer', u, 214 - k % 2 * 2, flip=k == 2)
        A.append({'kind': 'notes', 'range': 0, **P_(140, 268)})
        act('farmer', 112, 40); act('sitter', 20, 64); act('sitter', 58, 80, flip=True); act('kid', 70, 100, 8)
        walk('walker3', (60, 150), (90, 146), (84, 180), (56, 176)); act('flock', 80, 250, 40)
    elif s == 'railway':
        feat('watertower', 140, 236); feat('crates', 26, 62); feat('coal', 72, 60); feat('wagon', 124, 46, 50); feat('crates', 128, 186); feat('crates', 146, 200)
        walk('porter', (84, 30), (84, 100), (60, 150), (90, 200)); walk('porter', (100, 120), (50, 130), (40, 200), (90, 180))
        act('wood', 86, 62, flip=True); act('guard', 112, 40); act('carrier', 140, 192, 0)
        act('kid', 60, 96, 8); act('flock', 80, 250, 40)
    elif s == 'harbour':
        feat('lighthouse', 140, 238); A.append({'kind': 'beam', 'range': 0, **P_(140, 238 + 28)})
        feat('crane', 124, 46); feat('crates', 26, 62); feat('anchor', 72, 62); feat('boat', 114, 186, 30); feat('boat', 142, 202, 26, flip=True); feat('nets', 40, 196, 26)
        walk('sailor', (20, 100), (60, 160), (110, 210), (70, 140)); walk('sailor', (150, 140), (90, 100), (40, 160), (90, 200))
        walk('porter', (30, 60), (100, 40), (124, 60), (60, 90)); act('netmender', 52, 192); act('kid', 70, 96, 8)
        act('gulls', 80, 250, 50)
    return A

# (half width, below the base, above the base) of each landmark's patch of the picture, in map units
FEAT_BOX = {'windmill': (14, 13, 34), 'tower': (27, 3, 72), 'clocktower': (13, 3, 58), 'observatory': (22, 21, 38), 'chapel': (26, 3, 54),
            'lighthouse': (11, 10, 42), 'watertower': (11, 10, 32), 'ferris': (28, 7, 48), 'carousel': (20, 19, 30), 'crane': (24, 6, 20),
            'fountain': (12, 12, 12), 'foodstall': (9, 4, 11), 'cafe': (10, 5, 10), 'gramophone': (8, 5, 12), 'wagon': (24, 6, 9), 'boat': (15, 7, 6)}
EXEMPT = {'blades', 'ferris', 'beam', 'flame', 'jet', 'notes', 'flock', 'gulls', 'crows', 'ballgame', 'stall', 'laddoo1', 'laddoo2', 'strong',
          'drummer', 'guitar', 'singer', 'sub', 'fisher', 'washer', 'cart', 'car', 'car2', 'cycle', 'bus', 'sleigh', 'camelcart', 'train', 'skater'}

def building_boxes(props):
    boxes = []   # (x1, x2, y1, y2) in up coordinates
    for q in props:
        if q['k'] == 'house':
            x, base, w, h, b = q['x'], H - q['y'], q['w'], q['h'], q.get('b', 'cottage')
            tall = {'block': 46, 'shop': 26, 'barn': 1.45 * h, 'tent': 1.1 * h + 5, 'igloo': 0.4 * w, 'hut': 1.62 * h, 'adobe': h + 4, 'dome': h + 5 + 0.3 * w, 'warehouse': 0.8 * h + 4}.get(b, 1.42 * h)
            half = w * (0.62 if b == 'warehouse' else 0.5) + 5
            boxes.append((x - half, x + half, base - 3, base + 0.66 * w + 0.5 * tall + 3))
        elif q['k'] == 'feat':
            x, base, w, d = q['x'], H - q['y'], q.get('w', 0), q.get('h', 0)
            f = q['f']
            if f in FEAT_BOX:
                hw, lo, hi = FEAT_BOX[f]
                if f == 'boat': hw = (w or 28) * 0.5 + 2
                boxes.append((x - hw, x + hw, base - lo, base + hi))
            elif f == 'market':
                boxes.append((x - w * 0.5 - 2, x + w * 0.5 + 2, base - d * 0.15 - 4, base + d * 0.13 + 13))
            elif f in ('stage', 'station'):
                boxes.append((x - w * 0.5 - 2, x + w * 0.5 + 2, base - d * 0.5 - 2, base + d * 0.5 + 12))
    return boxes

def keep_off_buildings(actors, props):
    boxes = building_boxes(props)
    if not boxes: return actors
    spur = [L for L in LANES if L['k'] == 'spur']
    def in_box(x, y, pad=4):
        return any(x1 - pad < x < x2 + pad and y1 < y < y2 for x1, x2, y1, y2 in boxes)
    def wet(x, y):   # in the stream, unless on a bridge of the gate track
        if not near_lane(x, H - y, 2, ('creek',)): return False
        return not any(_pdist(x, H - y, L['pts']) < 6 for L in spur)
    def blocked(x, y, trail=True): return in_box(x, y) or x < 4 or x > W - 4 or (trail and segdist(x, H - y) < 13) or wet(x, y)
    def seg_hits(a, b, test):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / 2))
        return any(test(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n + 1))
    def nearest_free(x, y):
        if not blocked(x, y): return (x, y)
        for r in range(3, 64, 3):
            for k in range(16):
                a = k * math.pi / 8
                px, py = x + math.cos(a) * r, y + math.sin(a) * r * 0.8
                if not blocked(px, py): return (round(px, 1), round(py, 1))
        return (x, y)
    def plan(a, b):
        # A* on a 6-unit grid round the buildings, then pulled straight wherever the way is clear (a walk that already
        # crossed the trail, along the road, may still cross it)
        crosses = seg_hits(a, b, lambda x, y: segdist(x, H - y) < 13)
        blk = lambda x, y: blocked(x, y, not crosses)
        S = 6.0
        xs0, ys0 = min(a[0], b[0]) - 150, min(a[1], b[1]) - 150
        nx, ny = int((abs(a[0] - b[0]) + 300) / S) + 1, int((abs(a[1] - b[1]) + 300) / S) + 1
        P_ = lambda i, j: (xs0 + i * S, ys0 + j * S)
        free = {}
        def ok(i, j):
            if (i, j) not in free: free[(i, j)] = 0 <= i < nx and 0 <= j < ny and not blk(*P_(i, j))
            return free[(i, j)]
        si, sj = round((a[0] - xs0) / S), round((a[1] - ys0) / S)
        gi, gj = round((b[0] - xs0) / S), round((b[1] - ys0) / S)
        import heapq
        openh = [(0, si, sj)]; came = {(si, sj): None}; g = {(si, sj): 0}
        while openh:
            _, i, j = heapq.heappop(openh)
            if (i, j) == (gi, gj): break
            for di in (-1, 0, 1):
                for dj in (-1, 0, 1):
                    if not di and not dj: continue
                    q = (i + di, j + dj)
                    if q != (gi, gj) and not ok(*q): continue
                    if di and dj and not (ok(i + di, j) and ok(i, j + dj)): continue
                    ng = g[(i, j)] + math.hypot(di, dj)
                    if ng < g.get(q, 1e9):
                        g[q] = ng; came[q] = (i, j)
                        heapq.heappush(openh, (ng + math.hypot(gi - q[0], gj - q[1]), q[0], q[1]))
        if (gi, gj) not in came: return None
        cells = []; c = (gi, gj)
        while c: cells.append(P_(*c)); c = came[c]
        pts = [a] + cells[::-1][1:-1] + [b]
        out = [pts[0]]; k = 0
        while k < len(pts) - 1:
            m = len(pts) - 1
            while m > k + 1 and seg_hits(pts[k], pts[m], blk): m -= 1
            out.append(pts[m]); k = m
        return [(round(x, 1), round(y, 1)) for x, y in out]
    fixed = []
    for a in actors:
        if a['kind'] in EXEMPT: fixed.append(a); continue
        if a.get('path'):
            pts = [(a['path'][i], a['path'][i + 1]) for i in range(0, len(a['path']), 2)]
            pts = [nearest_free(*p) if in_box(*p) else p for p in pts]
            loop = pts + [pts[0]]
            route = [pts[0]]
            for p0, p1 in zip(loop, loop[1:]):
                if seg_hits(p0, p1, in_box):
                    r = plan(p0, p1)
                    route += (r[1:] if r else [p1])
                else: route.append(p1)
            route = route[:-1]            # the walk loops back to its start by itself
            if any(seg_hits(p0, p1, lambda x, y: in_box(x, y, 0)) for p0, p1 in zip(route, route[1:] + route[:1])):
                continue                  # no way round: this one stays at home
            a = dict(a, path=[c for p in route for c in p], x=route[0][0], y=route[0][1])
        else:
            rng = a.get('range', 0) or 0
            if any(in_box(a['x'] + dx, a['y']) for dx in (-rng, 0, rng)):
                nx_, ny_ = nearest_free(a['x'], a['y'])
                for _ in range(10):
                    if not any(in_box(nx_ + dx, ny_) for dx in (-rng, 0, rng)): break
                    nx_, ny_ = nearest_free(nx_, ny_ - 6)
                a = dict(a, x=nx_, y=ny_)
        fixed.append(a)
    return fixed

def village(z, lv, side, theme):
    random.seed(7000 + z)
    b = (150 + (lv - 1) * SP) - 30
    vb = b - 90
    x0 = 244 if side == 'right' else 8
    style = STYLE_OF.get(z, 'farm'); PL = PLACE[style]
    PROPS.append({'k': 'village', 'x': x0, 'y': round(H - vb, 1), 'w': 160, 'h': 300, 'theme': theme, 'style': style, 'z': z})
    p_start = len(PROPS)
    X = lambda u: x0 + u
    Y = lambda v: H - (vb + v)
    ground = {'snow': ('#D5DDE6', '#E3E9F0'), 'canyon': ('#E2BE88', '#ECCD9C')}.get(theme, ('#CFB27A', '#DDC38E'))
    S.append(f'<ellipse cx="{X(80):.1f}" cy="{Y(150):.1f}" rx="82" ry="128" fill="{ground[0]}"/><ellipse cx="{X(80):.1f}" cy="{Y(150):.1f}" rx="72" ry="118" fill="{ground[1]}"/>')
    # garden
    S.append(f'<rect x="{X(98):.1f}" y="{Y(62):.1f}" width="52" height="32" rx="3" fill="#8B5A2B"/>' + ''.join(
        f'<rect x="{X(101):.1f}" y="{Y(58 - r * 8):.1f}" width="46" height="2.6" fill="#6E4520"/>' + ''.join(f'<circle cx="{X(104 + c * 8):.1f}" cy="{Y(57.5 - r * 8):.1f}" r="2.4" fill="{"#5EA243" if (r + c) % 3 else "#E5603A"}"/>' for c in range(6)) for r in range(4)))
    walls = ['#F3E3C3', '#E9C9A0', '#F1D7B5', '#EAD9C6']
    roofs = ['#C0503A', '#3F7FB8', '#7A9A3A', '#B5652B', '#8E5BBF']
    random.shuffle(walls); random.shuffle(roofs)
    chims = []
    if 'walls' in PL: walls = list(PL['walls']); random.shuffle(walls)
    if 'roofs' in PL: roofs = list(PL['roofs']); random.shuffle(roofs)
    walls = walls * 3; roofs = roofs * 3
    # six cottages: the upper row first (further back), then the front row
    for i, (u, v, w, h) in enumerate([(86, 250, 50, 34), (28, 236, 44, 30), (140, 230, 38, 28), (92, 128, 52, 34), (30, 118, 46, 30), (142, 104, 36, 28)]):
        bt = PL['b'][i]
        if bt is None: continue                                  # this corner is the landmark's
        if bt == 'barn': w, h = w * 1.25, h * 1.2
        cx, cy = cottage(X(u), Y(v), w, h, walls[i], roofs[(i + 2) % len(roofs)], theme == 'snow', bt)
        if bt not in ('igloo', 'tent', 'warehouse', 'barn'): chims.append({'x': round(cx, 1), 'y': round(H - cy, 1)})
    # well
    wx, wy = X(70), Y(66)
    S.append(f'<ellipse cx="{wx + 1:.1f}" cy="{wy + 1:.1f}" rx="11" ry="3" fill="rgba(30,30,10,0.25)"/><rect x="{wx - 9:.1f}" y="{wy - 9:.1f}" width="18" height="10" rx="2" fill="#9AA2AA"/><ellipse cx="{wx:.1f}" cy="{wy - 9:.1f}" rx="9" ry="3" fill="#5A6B78"/>'
             f'<rect x="{wx - 9:.1f}" y="{wy - 25:.1f}" width="2" height="16" fill="#6B4423"/><rect x="{wx + 7:.1f}" y="{wy - 25:.1f}" width="2" height="16" fill="#6B4423"/><polygon points="{wx - 12:.1f},{wy - 24:.1f} {wx + 12:.1f},{wy - 24:.1f} {wx:.1f},{wy - 32:.1f}" fill="#B5652B"/>'
             f'<line x1="{wx:.1f}" y1="{wy - 24:.1f}" x2="{wx:.1f}" y2="{wy - 14:.1f}" stroke="#4A3A2A" stroke-width="0.8"/><rect x="{wx - 2.5:.1f}" y="{wy - 15:.1f}" width="5" height="4" fill="#8B5A2B"/>')
    # woodpile and the chopping stump
    lx, ly = X(14), Y(80)
    S.append(''.join(f'<rect x="{lx - 8:.1f}" y="{ly - 4 - r * 4:.1f}" width="16" height="4" rx="2" fill="#9C6A3A"/><circle cx="{lx - 8:.1f}" cy="{ly - 2 - r * 4:.1f}" r="2" fill="#D9A86E"/>' for r in range(3)))
    sx, sy = X(36), Y(80)
    S.append(f'<ellipse cx="{sx:.1f}" cy="{sy:.1f}" rx="6" ry="2.6" fill="#7A4A24"/><rect x="{sx - 6:.1f}" y="{sy - 5:.1f}" width="12" height="5" fill="#8B5A2B"/><ellipse cx="{sx:.1f}" cy="{sy - 5:.1f}" rx="6" ry="2.2" fill="#D9A86E"/>')
    # fence along the front, with a gap for the gate
    o = ''
    for u in range(6, 158, 12):
        if 70 < u < 92: continue
        o += f'<rect x="{X(u) - 1.2:.1f}" y="{Y(22):.1f}" width="2.4" height="10" fill="#8B5A2B"/>'
    for v in (20, 15):
        o += f'<line x1="{X(4):.1f}" y1="{Y(v):.1f}" x2="{X(70):.1f}" y2="{Y(v):.1f}" stroke="#A0703C" stroke-width="1.6"/><line x1="{X(92):.1f}" y1="{Y(v):.1f}" x2="{X(158):.1f}" y2="{Y(v):.1f}" stroke="#A0703C" stroke-width="1.6"/>'
    S.append(o)
    # the animal pen (cows and sheep) and two haystacks
    o = ''
    for u in range(100, 158, 9):
        for v in (162, 208): o += f'<rect x="{X(u) - 1.1:.1f}" y="{Y(v + 8):.1f}" width="2.2" height="9" fill="#8B5A2B"/>'
    for v in range(162, 210, 9):
        for u in (100, 156): o += f'<rect x="{X(u) - 1.1:.1f}" y="{Y(v + 8):.1f}" width="2.2" height="9" fill="#8B5A2B"/>'
    for hx, hy in ((20, 192), (40, 200)):
        o += f'<ellipse cx="{X(hx):.1f}" cy="{Y(hy):.1f}" rx="9" ry="7" fill="#E2C25A"/>'
    S.append(o)
    P_ = lambda u, v: {'x': round(X(u), 1), 'y': round(vb + v, 1)}
    def path(*pts): return [round(X(u), 1) if k % 2 == 0 else round(vb + u, 1) for p in pts for k, u in enumerate(p)]
    actors = [
        # people strolling between the houses, the well and the garden
        dict(kind='walker1', range=0, path=path((50, 100), (78, 140), (70, 205), (46, 214), (56, 150)), **P_(50, 100)),
        dict(kind='walker2', range=0, path=path((110, 96), (84, 150), (92, 214), (120, 150)), **P_(110, 96)),
        dict(kind='walker3', range=0, path=path((60, 140), (90, 146), (84, 180), (56, 176)), **P_(60, 140)),
        dict(kind='walker4', range=0, path=path((30, 206), (62, 216), (76, 184), (40, 168)), **P_(30, 206)),
        dict(kind='carrier', range=0, path=path((84, 62), (104, 38), (126, 38), (100, 56)), **P_(84, 62)),
        # work
        dict(kind='water', range=0, flip=True, **P_(84, 66)),
        dict(kind='farmer', range=0, **P_(124, 44)), dict(kind='farmer', range=0, flip=True, **P_(144, 52)),
        dict(kind='wood', range=0, flip=True, **P_(48, 80)),
        dict(kind='waver', range=0, **P_(92, 120)), dict(kind='waver', range=0, **P_(86, 242)),
        # kids at play
        dict(kind='kid', range=8, **P_(100, 70)), dict(kind='kid', range=12, **P_(64, 186)),
        # animals
        dict(kind='dog', range=0, path=path((40, 120), (112, 118), (120, 190), (40, 196)), **P_(40, 120)),
        dict(kind='cow', range=10, **P_(116, 176)), dict(kind='cow', range=8, flip=True, **P_(142, 194)),
        dict(kind='sheep', range=8, **P_(128, 170)), dict(kind='sheep', range=8, flip=True, **P_(148, 182)), dict(kind='sheep', range=6, **P_(110, 198)),
        dict(kind='chicken', range=6, **P_(18, 40)), dict(kind='chicken', range=6, flip=True, **P_(34, 30)),
        dict(kind='chicken', range=6, **P_(58, 34)), dict(kind='chicken', range=5, flip=True, **P_(46, 50)),
        # a flock of birds circling over the village
        dict(kind='flock', range=46, **P_(80, 240)),
    ]
    if style != 'farm': actors = place_square(style, z, x0, vb, X, Y, P_, path, theme, chims)
    if z in STATION:
        sx, sy = STATION[z]
        PROPS.append({'k': 'feat', 'f': 'station', 'x': sx, 'y': sy, 'w': 56, 'h': 18, 'style': style, 'z': z})
        actors.append({'kind': 'guard', 'range': 0, 'x': round(sx - 14, 1), 'y': round(H - sy + 4, 1)})
        actors.append({'kind': 'porter', 'range': 0, 'path': [round(sx + 18, 1), round(H - sy + 4, 1), round(X(81) + 6, 1), round(H - sy + 4, 1), round(X(81) + 6, 1), round(vb + 30, 1), round(X(81) + 6, 1), round(H - sy + 4, 1)], 'x': round(sx + 18, 1), 'y': round(H - sy + 4, 1)})
    sq = (X(80), vb + 150)
    for j, (hx, yb) in enumerate(LOTS.get(z, [])):
        S.append(f'<ellipse cx="{hx:.1f}" cy="{yb - 12:.1f}" rx="36" ry="30" fill="{ground[0]}"/><ellipse cx="{hx:.1f}" cy="{yb - 12:.1f}" rx="30" ry="25" fill="{ground[1]}"/>')
        PROPS.append({'k': 'yard', 'x': round(hx - 34, 1), 'y': round(yb + 16, 1), 'w': 68, 'h': 78, 'theme': theme, 'style': style, 'z': z})
        cx, cy = cottage(hx, yb, 40 + (j * 7) % 12, 28 + (j * 5) % 6, walls[(j + 3) % len(walls)], roofs[(j + 1) % len(roofs)], theme == 'snow', PL['lot'])
        if PL['lot'] not in ('igloo', 'tent'): chims.append({'x': round(cx, 1), 'y': round(H - cy, 1)})
        door = (round(hx + 2, 1), round(H - yb - 6, 1))
        # someone walks between this house and the square (a point on the square's edge, towards the house)
        ang = math.atan2(door[1] - sq[1], door[0] - sq[0])
        edge = (round(sq[0] + math.cos(ang) * 50, 1), round(sq[1] + math.sin(ang) * 80, 1))
        mid = (round((door[0] + edge[0]) / 2 + (8 if j % 2 else -8), 1), round((door[1] + edge[1]) / 2, 1))
        kind = ('walker1', 'walker2', 'walker4', 'carrier', 'walker3', 'walker1', 'walker4')[j % 7]
        kind = {'city': ('suit', 'umbrella', 'walker2', 'suit'), 'harbour': ('sailor', 'porter', 'walker2'), 'railway': ('porter', 'walker1', 'walker2'),
                'fair': ('robot', 'walker2', 'walker4'), 'desert': ('walker1', 'camel', 'walker2'), 'fishing': ('fishman', 'walker2', 'walker4')}.get(style, (kind,))[j % {'city': 4}.get(style, 3 if style in ('harbour', 'railway', 'fair', 'desert', 'fishing') else 1)]
        route = [(round(rx_, 1), round(H - ry_, 1)) for rx_, ry_ in LOT_ROUTE.get((z, hx, yb), [])]
        if route:   # over the bridge on the gate track, and back the same way
            wp = [door] + route + [(round(X(81), 1), round(vb + 40, 1))] + route[::-1]
            actors.append({'kind': kind, 'range': 0, 'path': [c for p_ in wp for c in p_], 'x': door[0], 'y': door[1]})
        else:
            actors.append({'kind': kind, 'range': 0, 'path': [door[0], door[1], mid[0], mid[1], edge[0], edge[1], mid[0] + 6, mid[1] - 6], 'x': door[0], 'y': door[1]})
        # and someone (or something) at home
        hx2, hy2 = round(hx - 18, 1), round(H - yb - 10, 1)
        extra = j % 4
        nl = len(LOTS.get(z, []))
        if z == 0 and j == nl - 1:
            # World 1: the sweet shop in front of the nearest cottage, a girl rolling laddoos on each side of it
            sy = round(H - yb - 14, 1)
            actors.append({'kind': 'stall', 'range': 0, 'x': round(hx, 1), 'y': sy})
            actors.append({'kind': 'laddoo1', 'range': 0, 'x': round(hx - 28, 1), 'y': round(sy - 1, 1)})
            actors.append({'kind': 'laddoo2', 'range': 0, 'flip': True, 'x': round(hx + 28, 1), 'y': round(sy - 1, 1)})
            continue
        if z == 0 and j == nl - 2:
            # World 1: the village strongman doing his squats in the yard
            actors.append({'kind': 'strong', 'range': 0, 'x': round(hx + 24, 1), 'y': round(H - yb - 8, 1)})
            continue
        if extra == 0: actors.append({'kind': 'waver', 'range': 0, 'x': hx2, 'y': hy2})
        elif extra == 1:
            hen = {'city': 'pigeon', 'harbour': 'pigeon', 'railway': 'pigeon', 'snow': 'dog', 'castle': 'dog', 'mountain': 'goat', 'fishing': 'cat'}.get(style, 'chicken')
            actors.append({'kind': hen, 'range': 6, 'x': hx2, 'y': hy2})
            if hen in ('chicken', 'pigeon'): actors.append({'kind': hen, 'range': 5, 'flip': True, 'x': round(hx + 22, 1), 'y': round(hy2 + 2, 1)})
        elif extra == 2: actors.append({'kind': 'kid', 'range': 9, 'x': hx2, 'y': hy2})
        else: actors.append({'kind': 'wood', 'range': 0, 'flip': True, 'x': round(hx + 24, 1), 'y': hy2})
    # traffic on the road: a bullock cart, a car and a cyclist, each driving off one side and coming back later
    up = lambda pts: [(x, round(H - y, 1)) for x, y in pts]
    for L in LANES:
        if L['z'] != z or L['k'] != 'road': continue
        rp = up(L['pts'])
        ext = [(rp[0][0] + (30 if rp[0][0] > 206 else -30), rp[0][1])] + rp
        dead = len(L['pts']) < 50
        if not dead: ext = ext + [(rp[-1][0] + (30 if rp[-1][0] > 206 else -30), rp[-1][1])]
        flat = [round(c, 1) for p in ext for c in p]
        traffic = {'railway': ('train',), 'city': ('car', 'car2', 'bus', 'cycle'), 'snow': ('sleigh', 'cycle'), 'castle': ('sleigh', 'cart'),
                   'harbour': ('car', 'cart', 'cycle'), 'desert': ('camelcart', 'car', 'cycle'), 'fair': ('cart', 'car', 'bus')}.get(style, ('cart', 'car2' if z % 2 else 'car', 'cycle'))
        for kind in traffic:
            actors.append({'kind': kind, 'range': 1 if dead else 0, 'path': flat, 'x': ext[0][0], 'y': ext[0][1]})
    # by the stream: a woman washing clothes on a flat stone and a man fishing (on the far bank, the water in front)
    for L in LANES:
        if L['z'] != z or L['k'] != 'creek': continue
        gx = X(81)
        spots = []
        for x, y in sorted(L['pts'], key=lambda p: abs(p[0] - X(80))):
            if not (16 < x < W - 16) or abs(x - gx) < 22 or segdist(x, y) < 34: continue
            if any(math.hypot(x - nx, y - ny) < 40 for nx, ny in P): continue
            if any(hx - 40 < x < hx + 40 and yb - 70 < y - L['hw'] < yb + 24 for hx, yb in LOTS.get(z, [])): continue
            if all(abs(x - sx) > 40 for sx, sy in spots): spots.append((x, y))
            if len(spots) == 2: break
        kinds = ['fisher'] if theme == 'snow' else ['washer', 'fisher']
        if style == 'harbour': kinds = ['sub', 'fisher']
        if style == 'fishing': kinds = ['fisher', 'fisher']
        for kind, (x, y) in zip(kinds, spots):
            actors.append({'kind': kind, 'range': 0, 'flip': x > X(80), 'x': round(x, 1), 'y': round(H - y + L['hw'] + 1.5, 1)})
    if z == 0:
        # World 1's square: twins playing catch, and a cheeky monkey with a kid chasing it round and round
        actors.append({'kind': 'ballgame', 'range': 18, **P_(62, 176)})
        loop = [(35, 150), (90, 160), (86, 212), (50, 206)]
        actors.append({'kind': 'monkey', 'range': 0, 'path': path(*loop), **P_(*loop[0])})
        actors.append({'kind': 'chaser', 'range': 0, 'path': path(*(loop[2:] + loop[:2])), **P_(*loop[2])})
    actors = keep_off_buildings(actors, PROPS[p_start:])
    VILLAGES.append({'world': z + 1, 'x0': x0, 'vb': round(vb, 1), 'width': 160, 'height': 300, 'chimneys': chims, 'actors': actors})

for v in CFG.get('villages', []):
    village(v['world'] - 1, v['level'], v['side'], WORLDS[v['world'] - 1]['theme'])

trail = smooth(P)
TRAIL = f'<path d="{trail}" fill="none" stroke="#C99A5E" stroke-width="20" stroke-linecap="round"/><path d="{trail}" fill="none" stroke="#F1D9A8" stroke-width="13" stroke-linecap="round"/><path d="{trail}" fill="none" stroke="#B57E3C" stroke-width="3" stroke-dasharray="3 9" stroke-linecap="round"/>'
for k, (mx, my, i0) in enumerate(BRIDGES):
    seg = smooth(P[max(0, i0 - 2):i0 + 4])
    TRAIL += f'<defs><clipPath id="lake{k}"><ellipse cx="{mx:.0f}" cy="{my:.0f}" rx="172" ry="56"/></clipPath></defs><g clip-path="url(#lake{k})"><path d="{seg}" fill="none" stroke="rgba(30,60,80,0.25)" stroke-width="34" transform="translate(3 6)"/><path d="{seg}" fill="none" stroke="#6A3E17" stroke-width="32"/><path d="{seg}" fill="none" stroke="#B27A42" stroke-width="25" stroke-dasharray="7 3"/></g>'

BODY = GRAD + ''.join(S) + TRAIL
# reeds that were really drawn (beside a lake that exists)
for rx_, ry_ in PROPS_REEDS:
    if any(abs(math.hypot((rx_ - lx) / (rx + 14), (ry_ - ly) / (ry + 10)) - 0.92) < 0.25 for lx, ly, rx, ry, ice, z in LAKES) and not in_clearing(rx_, ry_, 12):
        PROPS.append({'k': 'reeds', 'x': round(rx_, 1), 'y': round(ry_, 1)})
for lx, ly, rx, ry, ice, z in LAKES:
    PROPS.append({'k': 'lake', 'x': round(lx, 1), 'y': round(ly, 1), 'rx': rx, 'ry': ry, 'ice': ice, 'z': z})
for mx, my, i0 in BRIDGES:
    PROPS.append({'k': 'bridge', 'x': round(mx, 1), 'y': round(my, 1), 'i0': i0})
json.dump({'H': H, 'W': W, 'ground': [{'y': round(y, 1), 'c': c} for y, c in stops], 'trail': [{'x': round(x, 2), 'y': round(y, 2)} for x, y in P],
           'props': PROPS}, open('out/props.json', 'w'))
print('props:', len(PROPS))
os.makedirs('out', exist_ok=True)

def to_png(svg_path, png_path):
    if shutil.which('rsvg-convert'):
        subprocess.run(['rsvg-convert', svg_path, '-o', png_path], check=True); return True
    try:
        import cairosvg; cairosvg.svg2png(url=svg_path, write_to=png_path); return True
    except Exception:
        return False

data = {'designWidth': W, 'mapHeight': H, 'levelSpacing': SP, 'pngScale': SCALE, 'yAxis': 'up from map bottom', 'worlds': [], 'levels': []}
pngs = True
for z, w in enumerate(WORLDS):
    t, b = zone_y(z); hgt = b - t
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{W*SCALE}" height="{hgt*SCALE:.0f}" viewBox="0 {t:.1f} {W} {hgt:.1f}">{BODY}</svg>'
    name = f'world_{z+1:02d}'
    open(f'out/{name}.svg', 'w').write(svg)
    pngs = to_png(f'out/{name}.svg', f'out/{name}.png') and pngs
    s = SIGNS[z]
    data['worlds'].append({'index': z + 1, 'name': w['name'], 'subtitle': w.get('subtitle', f'World {z+1}'), 'theme': w['theme'], 'ringColor': w['ring'],
                           'firstLevel': w['first'], 'lastLevel': w['last'], 'image': name + '.png',
                           'bandBottom': round(H - b, 1), 'bandHeight': round(hgt, 1),
                           'sign': {'x': s['x'], 'y': round(H - s['y'] - s['h'], 1), 'width': s['w'], 'height': s['h'], 'side': s['side']}})
for i, (x, y) in enumerate(P, start=1):
    z = next(k for k, w in enumerate(WORLDS) if w['first'] <= i <= w['last'])
    data['levels'].append({'level': i, 'x': round(x, 1), 'y': round(H - y, 1), 'world': z + 1, 'milestone': i % 10 == 0})
json.dump(data, open('out/level_map.json', 'w'), indent=1)

KINDS = {'forest': ['deer', 'rabbit', 'fox', 'squirrel', 'butterfly', 'butterfly', 'rabbit'],
         'autumn': ['deer', 'fox', 'hedgehog', 'squirrel', 'butterfly', 'hedgehog'],
         'lakes': ['deer', 'rabbit', 'butterfly', 'butterfly', 'fox'],
         'mountains': ['goat', 'goat', 'rabbit', 'goat'],
         'snow': ['deer', 'fox_white', 'rabbit_white', 'rabbit_white'],
         'canyon': ['lizard', 'lizard', 'rabbit', 'lizard']}
SIZE = {'deer': 36, 'fox': 28, 'fox_white': 28, 'goat': 30, 'rabbit': 16, 'rabbit_white': 16, 'squirrel': 14, 'hedgehog': 16, 'lizard': 18, 'butterfly': 8}
FLYERS = {'forest': ['bird', 'bird'], 'autumn': ['bird', 'bird'], 'lakes': ['bird', 'bird'], 'mountains': ['eagle', 'bird'], 'snow': ['bird'], 'canyon': ['eagle', 'bird']}
ex = {'lakes': [], 'spots': [], 'flyers': []}
bridge_c = [(round(mx), round(my)) for mx, my, _ in BRIDGES]
for lx, ly, rx, ry, ice, z in LAKES:
    ex['lakes'].append({'x': round(lx, 1), 'y': round(H - ly, 1), 'rx': rx, 'ry': ry, 'ice': ice, 'world': z + 1, 'bridge': (round(lx), round(ly)) in bridge_c})
def room(x, y):
    if in_clearing(x, y, 30): return -1
    d = segdist(x, y) - 44
    for ox, oy, r in OBST: d = min(d, math.hypot(x - ox, y - oy) - r)
    for lx, ly, rx, ry, ice, z in LAKES:
        k = math.hypot((x - lx) / rx, (y - ly) / ry)
        if k < 1.2: return -1
        d = min(d, (k - 1) * min(rx, ry))
    for s in SIGNS:
        if s['y'] - 30 < y < s['y'] + 110: return -1   # either side of the map: the game may put the sign on the other side
    return min(d, x - 14, W - 14 - x)
for z, w in enumerate(WORLDS):
    random.seed(5000 + z)
    t, b = zone_y(z); used = []
    for kind in KINDS[w['theme']]:
        best = None
        for k in range(400):
            x, y = random.uniform(20, W - 20), random.uniform(t + 40, b - 30)
            if any(math.hypot(x - ux, y - uy) < 70 for ux, uy in used): continue
            r = room(x, y)
            if r > SIZE[kind] * 0.75 and (best is None or r > best[2]): best = (x, y, r)
            if best and best[2] > SIZE[kind] * 1.6: break
        if best:
            x, y, r = best; used.append((x, y))
            ex['spots'].append({'kind': kind, 'x': round(x, 1), 'y': round(H - y, 1), 'world': z + 1, 'range': round(max(0, min(r - SIZE[kind] * 0.6, 30)), 1), 'flip': random.random() < 0.5})
    for i, kind in enumerate(FLYERS[w['theme']]):
        ex['flyers'].append({'kind': kind, 'world': z + 1, 'y': round(H - random.uniform(t + 80, b - 80), 1), 'seed': z * 10 + i})
ex['mascots'] = CFG.get('mascots', [])
ex['villages'] = VILLAGES
ex['weather'] = [{'world': v['world'], 'kind': v.get('weather', 'sunny')} for v in CFG.get('villages', [])]
json.dump(ex, open('out/map_extras.json', 'w'), indent=1)
print('extras:', len(ex['lakes']), 'lakes,', len(ex['spots']), 'animals,', len(ex['flyers']), 'flyers')

# preview with buttons, for comparing against Unity
STARS = [3, 2, 3, 1, 3, 2, 3, 3, 2, 1]
LOCK = '<svg width="11" height="11" viewBox="0 0 24 24" fill="none" stroke="#FFFFFF" stroke-width="3" stroke-linecap="round"><rect x="5" y="11" width="14" height="10" rx="2"></rect><path d="M8 11V8a4 4 0 0 1 8 0v3"></path></svg>'
def stars(n, x, y, r):
    return ''.join(f'<div class="st" style="left:{x+dx-9:.0f}px;top:{y+dy-13:.0f}px;transform:rotate({rot}deg);color:{"#FFC93C" if i<n else "#EFE6D6"};-webkit-text-stroke:1.3px {"#9A5A12" if i<n else "#B9A88F"}">★</div>' for i, (dx, dy, rot) in enumerate([(-21, -r + 3, -22), (0, -r - 4, 0), (21, -r + 3, 22)]))
N = ''
for i in range(1, NL + 1):
    x, y = P[i - 1]; z = next(k for k, w in enumerate(WORLDS) if w['first'] <= i <= w['last']); ring = WORLDS[z]['ring']; mile = i % 10 == 0
    if i < CUR:
        r = 33 if mile else 27
        N += f'<div class="n" style="left:{x-r:.0f}px;top:{y-r:.0f}px;width:{2*r}px;height:{2*r}px;border:4px solid {"#F2C14E" if mile else "#7A4A1E"};background:radial-gradient(circle at 40% 32%,#E9A85A,#B8732E 75%);box-shadow:0 0 0 3px {ring},0 4px 0 #6A3E17;font-size:{22 if mile else 19}px;color:#fff;text-shadow:0 2px 0 #7A4416">{i}</div>' + stars(STARS[(i - 1) % 10], x, y, r)
    elif i == CUR:
        r = 38
        N += f'<div class="halo" style="left:{x-r-14:.0f}px;top:{y-r-14:.0f}px;width:{2*r+28}px;height:{2*r+28}px"></div><div class="pin" style="left:{x-24:.0f}px;top:{y-r-50:.0f}px"><b>YOU</b><i></i></div><div class="n" style="left:{x-r:.0f}px;top:{y-r:.0f}px;width:{2*r}px;height:{2*r}px;border:5px solid #FFD27A;background:radial-gradient(circle at 40% 32%,#F2B35E,#C77A2E 75%);box-shadow:0 0 0 3px {ring},0 5px 0 #7A4A1E,0 8px 18px rgba(255,170,50,.6);font-size:28px;color:#fff;text-shadow:0 2px 0 #8A4E18">{i}</div>'
    else:
        r = 30 if mile else 25
        N += f'<div class="n" style="left:{x-r:.0f}px;top:{y-r:.0f}px;width:{2*r}px;height:{2*r}px;border:4px solid {"#C9B27A" if mile else "#9C8C78"};background:radial-gradient(circle at 40% 35%,#DCD0BF,#B5A48D);box-shadow:0 4px 0 #85765F;font-size:{19 if mile else 17}px;color:#F7F1E7">{i}</div><div class="lk" style="left:{x+r-15:.0f}px;top:{y+r-17:.0f}px">{LOCK}</div>'
    if mile:
        side = -1 if x > 206 else 1
        N += f'<div class="chest" style="left:{x+side*(r+12)-(56 if side<0 else 0):.0f}px;top:{y-14:.0f}px">{"✓ Chest" if i < CUR else "Chest"}</div>'
for z, w in enumerate(WORLDS):
    s = SIGNS[z]
    N += f'<div class="sign" style="left:{s["x"]}px;top:{s["y"]:.0f}px;align-items:{"flex-start" if s["side"]=="left" else "flex-end"}"><div class="plank" style="border-left:5px solid {w["ring"]}"><small>{w.get("subtitle", f"World {z+1}")}</small><span>{w["name"]}</span></div><div class="post"></div></div>'
html = f'''<!doctype html><html><head><meta charset="utf-8"><title>Level map preview</title>
<link href="https://fonts.googleapis.com/css2?family=Russo+One&family=Rubik:wght@500;600;700&display=swap" rel="stylesheet">
<style>body{{margin:0;background:#333;display:flex;justify-content:center;font-family:Rubik,sans-serif}}
#map{{position:relative;width:{W}px;height:{H}px;overflow:hidden}}#map>*{{position:absolute}}
.n{{box-sizing:border-box;border-radius:50%;display:flex;align-items:center;justify-content:center;font-family:'Russo One',sans-serif}}
.st{{width:18px;text-align:center;font-size:17px;line-height:18px}}
.lk{{width:20px;height:20px;border-radius:50%;background:#6E6253;border:2px solid #F4EDE2;display:flex;align-items:center;justify-content:center}}
.chest{{width:56px;height:28px;border-radius:6px;background:linear-gradient(#C4843F,#93561F);box-shadow:inset 0 2px 0 rgba(255,255,255,.3),0 3px 0 #5E3613;display:flex;align-items:center;justify-content:center;font-size:11px;font-weight:700;color:#FFE7B0}}
.halo{{border-radius:50%;background:radial-gradient(circle,rgba(255,200,90,.8) 40%,rgba(255,200,90,0) 70%);animation:halo 1.8s ease-in-out infinite}}
.pin{{width:48px;display:flex;flex-direction:column;align-items:center;animation:bob 1.8s ease-in-out infinite}}.pin b{{padding:3px 9px;border-radius:10px;background:#2B3036;color:#FFB23E;font:12px 'Russo One'}}.pin i{{border-left:6px solid transparent;border-right:6px solid transparent;border-top:7px solid #2B3036}}
.sign{{width:160px;display:flex;flex-direction:column}}.plank{{padding:7px 12px;border-radius:8px;background:linear-gradient(#B8793A,#8E5525);box-shadow:inset 0 2px 0 rgba(255,255,255,.25),0 3px 0 #5E3613;color:#FFF3DF}}.plank small{{display:block;font-size:11px;font-weight:600;opacity:.85}}.plank span{{font:15px 'Russo One';white-space:nowrap}}.post{{margin:0 24px;width:6px;height:24px;background:#6A3E17}}
@keyframes halo{{0%,100%{{opacity:.55;transform:scale(.94)}}50%{{opacity:1;transform:scale(1.06)}}}}@keyframes bob{{0%,100%{{transform:translateY(0)}}50%{{transform:translateY(-5px)}}}}
@media (prefers-reduced-motion:reduce){{*{{animation:none!important}}}}</style></head>
<body><div id="map"><svg width="{W}" height="{H}" style="left:0;top:0">{BODY}</svg>{N}</div></body></html>'''
open('out/preview.html', 'w').write(html)
print(f'{len(WORLDS)} worlds, {NL} levels, map {W}x{H}. PNGs: {"written" if pngs else "NOT written (install rsvg-convert or cairosvg)"}')
