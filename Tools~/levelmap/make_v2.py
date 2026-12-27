"""Builds generate_level_map_v2.py from the designer's generate_level_map_original.py:
- forest / autumn / mountain worlds get a pond (trees, bushes and rocks keep out of it),
- every lake, pond and obstacle is recorded, and clear spots for animals are written to out/map_extras.json,
- "clearings" in worlds.json are kept free of trees, rocks, ponds and animals (Sheru stands there; see "mascots").
The scenery, trail, level positions and signs are otherwise exactly the designer's."""
src = open("generate_level_map_original.py", encoding="utf-8").read()

def rep(a, b, count=1):
    global src
    assert src.count(a) == count, (src.count(a), a[:60])
    src = src.replace(a, b)

# record everything that is drawn, and keep trees out of ponds
rep("def clear(x, y, m):\n    if segdist(x, y) < m: return False\n",
    "LAKES = []; OBST = []; CURZ = [0]\n"
    "def in_lake(x, y, pad):\n"
    "    return any(((x - lx) / (rx + pad)) ** 2 + ((y - ly) / (ry + pad)) ** 2 < 1 for lx, ly, rx, ry, ice, z in LAKES)\n"
    "# clearings kept free for Sheru (worlds.json 'clearings', units up from the map bottom)\n"
    "CLEARINGS = [(c['x1'], H - c['yTop'], c['x2'], H - c['yBottom']) for c in CFG.get('clearings', [])]\n"
    "def in_clearing(x, y, pad=0):\n"
    "    if any(a1 - pad < x < a2 + pad and b1 - pad < y < b2 + pad for a1, b1, a2, b2 in CLEARINGS): return True\n"
    "    # the village roads and streams too (and the ground just below them, where a tall thing would cover them on screen)\n"
    "    # (the 3D map stands trees half their size lower down the screen, so look below the spot too)\n"
    "    return near_lane(x, y, pad + 6) or near_lane(x, y - 28, pad + 4) or near_lane(x, y + 28, pad + 6)\n"
    "def clear(x, y, m):\n    if segdist(x, y) < m: return False\n    if in_lake(x, y, 26): return False\n    if in_clearing(x, y): return False\n")
# free_x (small lakes, cacti, mesas, rocks) tries again until it is outside every clearing
rep("def free_x(y, margin=70, w=0):\n",
    "def free_x(y, margin=70, w=0):\n    for _ in range(30):\n        x = _free_x(y, margin, w)\n        if not in_clearing(x, y, w + 10): return x\n    return x\ndef _free_x(y, margin=70, w=0):\n")
rep("def tree(x, y, s):\n", "def tree(x, y, s):\n    OBST.append((x, y - s * 0.1, s * 0.45))\n")
rep("def pine(x, y, s, snow=False):\n", "def pine(x, y, s, snow=False):\n    OBST.append((x, y, s * 0.36))\n")
rep("def bush(x, y, s):\n", "def bush(x, y, s):\n    OBST.append((x, y, s * 0.7))\n")
rep("def rock(x, y, s):\n", "def rock(x, y, s):\n    if in_clearing(x, y, s): return\n    OBST.append((x, y, s))\n")
rep("def cactus(x, y, s):\n", "def cactus(x, y, s):\n    if in_clearing(x, y - s * 0.5, s * 0.5): return\n    OBST.append((x, y - s * 0.5, s * 0.45))\n")
rep("def mesa(x, y, w, h):\n", "def mesa(x, y, w, h):\n    if in_clearing(x, y - h * 0.5, w * 0.5): return\n    OBST.append((x, y - h * 0.5, w * 0.5))\n")
rep("def lake(x, y, rx, ry, ice=False):\n", "def lake(x, y, rx, ry, ice=False):\n"
    "    # a lake that would land on a clearing (a village, Sheru) moves to the nearest free spot beside the trail\n"
    "    hit = lambda x, y: any(x - rx - 6 < a2 and x + rx + 6 > a1 and y - ry - 6 < b2 and y + ry + 6 > b1 for a1, b1, a2, b2 in CLEARINGS) or near_lane(x, y, min(rx, ry) + 10) or any(near_lane(x + rx * math.cos(a), y + ry * math.sin(a), 12) for a in [i * math.pi / 8 for i in range(16)])\n"
    "    if hit(x, y):\n"
    "        spot = None\n"
    "        for dy in (0, -60, 60, -120, 120, -180, 180, -240, 240):\n"
    "            for nx in (x, W - x, 16 + rx, W - 16 - rx):\n"
    "                ny = y + dy\n"
    "                if not hit(nx, ny) and abs(nx - pathx(ny)) > rx + 34 and segdist(nx, ny) > ry + 30 and not in_lake(nx, ny, rx):\n"
    "                    spot = (nx, ny); break\n"
    "            if spot: break\n"
    "        if not spot: return\n"
    "        x, y = spot\n"
    "    LAKES.append((x, y, rx, ry, ice, CURZ[0]))\n")
# reeds only grow at the edge of a lake that is really there
rep("def reeds(x, y):\n", "def reeds(x, y):\n    if in_clearing(x, y, 12) or not any(abs(math.hypot((x - lx) / (rx + 14), (y - ly) / (ry + 10)) - 0.92) < 0.25 for lx, ly, rx, ry, ice, z in LAKES): return\n")

# a pond for worlds that have no water: placed clear of the trail, the level buttons, the signs and other water
rep("BRIDGES = []\n", '''BRIDGES = []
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
''')
rep("    LEAF = AUTUMN if autumn else SUMMER\n", "    LEAF = AUTUMN if autumn else SUMMER\n    pond(t, b) or pond(t, b, 46, 21)\n")
rep("    ridge(r3, 110, 170, '#848F9B', '#66717D', 0.26); meadow(r3 - 2, b + 60, '#8AA472', '#8AA472', 0); treeline(r3)\n",
    "    ridge(r3, 110, 170, '#848F9B', '#66717D', 0.26); meadow(r3 - 2, b + 60, '#8AA472', '#8AA472', 0); treeline(r3)\n    pond(r3 + 20, b + 60, 50, 22) or pond(t + 60, b, 46, 21)\n")
rep("    random.seed(1000 + z)\n", "    random.seed(1000 + z); CURZ[0] = z\n")

# extras: lakes and animal spots (design units, y measured UP from the map bottom, like level_map.json)
rep("json.dump(data, open('out/level_map.json', 'w'), indent=1)\n", '''json.dump(data, open('out/level_map.json', 'w'), indent=1)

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
json.dump(ex, open('out/map_extras.json', 'w'), indent=1)
print('extras:', len(ex['lakes']), 'lakes,', len(ex['spots']), 'animals,', len(ex['flyers']), 'flyers')
''')
# ---------------------------------------------------------------- villages
# nothing grows inside a clearing (Sheru's spots and the villages), not even the mountain tree lines
rep("    OBST.append((x, y - s * 0.1, s * 0.45))\n", "    if in_clearing(x, y): return\n    OBST.append((x, y - s * 0.1, s * 0.45))\n")
rep("    OBST.append((x, y, s * 0.36))\n", "    if in_clearing(x, y): return\n    OBST.append((x, y, s * 0.36))\n")
rep("    OBST.append((x, y, s * 0.7))\n", "    if in_clearing(x, y): return\n    OBST.append((x, y, s * 0.7))\n")
rep("def grass(x, y):\n", "def grass(x, y):\n    if in_clearing(x, y): return\n")

# a village: a dirt square, three cottages with chimneys, a well, a garden, a woodpile and a fence (y down in the SVG)
rep("trail = smooth(P)\n", '''VILLAGES = []
def cottage(x, yb, w, h, wall, roof, snow):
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

def village(z, lv, side, theme):
    random.seed(7000 + z)
    b = (150 + (lv - 1) * SP) - 30
    vb = b - 90
    x0 = 244 if side == 'right' else 8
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
    walls = walls + walls; roofs = roofs + roofs
    # six cottages: the upper row first (further back), then the front row
    for i, (u, v, w, h) in enumerate([(86, 250, 50, 34), (28, 236, 44, 30), (140, 230, 38, 28), (92, 128, 52, 34), (30, 118, 46, 30), (142, 104, 36, 28)]):
        cx, cy = cottage(X(u), Y(v), w, h, walls[i], roofs[(i + 2) % len(roofs)], theme == 'snow')
        chims.append({'x': round(cx, 1), 'y': round(H - cy, 1)})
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
    VILLAGES.append({'world': z + 1, 'x0': x0, 'vb': round(vb, 1), 'width': 160, 'height': 300, 'chimneys': chims, 'actors': actors})

for v in CFG.get('villages', []):
    village(v['world'] - 1, v['level'], v['side'], WORLDS[v['world'] - 1]['theme'])

trail = smooth(P)
''')
rep("ex['mascots'] = CFG.get('mascots', [])\n", "ex['mascots'] = CFG.get('mascots', [])\nex['villages'] = VILLAGES\n")

# ---------------------------------------------------------------- props.json: every object drawn, for the 3D map builder
# (positions are SVG coordinates: x 0..412, y DOWN from the map top; the builder converts them)
rep("LAKES = []; OBST = []; CURZ = [0]\n", "LAKES = []; OBST = []; CURZ = [0]; PROPS = []\n")
rep("    d, m, l = random.choice(LEAF); r = s * 0.3\n", "    d, m, l = random.choice(LEAF); r = s * 0.3\n    PROPS.append({'k': 'tree', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'c': [d, m, l], 'z': CURZ[0]})\n")
rep("    lt, dk = ('#4C8B52', '#2D5E37') if not snow else ('#5C8C70', '#3B6550')\n", "    lt, dk = ('#4C8B52', '#2D5E37') if not snow else ('#5C8C70', '#3B6550')\n    PROPS.append({'k': 'pine', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'snow': snow, 'z': CURZ[0]})\n")
rep("    d, m, l = random.choice(LEAF)\n", "    d, m, l = random.choice(LEAF)\n    PROPS.append({'k': 'bush', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'c': [d, m, l], 'z': CURZ[0]})\n")
rep("def grass(x, y):\n    if in_clearing(x, y): return\n", "def grass(x, y):\n    if in_clearing(x, y): return\n    PROPS.append({'k': 'grass', 'x': round(x, 1), 'y': round(y, 1), 'z': CURZ[0]})\n")
rep("    if in_clearing(x, y, s): return\n    OBST.append((x, y, s))\n", "    if in_clearing(x, y, s): return\n    OBST.append((x, y, s))\n    PROPS.append({'k': 'rock', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'z': CURZ[0]})\n")
rep("    OBST.append((x, y - s * 0.5, s * 0.45))\n", "    OBST.append((x, y - s * 0.5, s * 0.45))\n    PROPS.append({'k': 'cactus', 'x': round(x, 1), 'y': round(y, 1), 's': round(s, 1), 'z': CURZ[0]})\n")
rep("    OBST.append((x, y - h * 0.5, w * 0.5))\n", "    OBST.append((x, y - h * 0.5, w * 0.5))\n    PROPS.append({'k': 'mesa', 'x': round(x, 1), 'y': round(y, 1), 'w': round(w, 1), 'h': round(h, 1), 'z': CURZ[0]})\n")
rep("def reeds(x, y):\n", "def reeds(x, y):\n    PROPS_REEDS.append((x, y))\n")
rep("        top = (cx + random.uniform(-10, 10), base - h); L = (cx - w / 2, base); R = (cx + w / 2, base)\n",
    "        top = (cx + random.uniform(-10, 10), base - h); L = (cx - w / 2, base); R = (cx + w / 2, base)\n"
    "        PROPS.append({'k': 'peak', 'x': round(top[0], 1), 'y': round(base, 1), 'w': round(w, 1), 'h': round(h, 1), 'light': light, 'shade': shade, 'snowline': snowline, 'z': CURZ[0]})\n")
rep("def meadow(y1, y2, c1, c2, op=1):\n", "def meadow(y1, y2, c1, c2, op=1):\n    PROPS.append({'k': 'meadow', 'y1': round(y1, 1), 'y2': round(y2, 1), 'c1': c1, 'c2': c2, 'op': op, 'z': CURZ[0]})\n")
rep("def cottage(x, yb, w, h, wall, roof, snow):\n", "def cottage(x, yb, w, h, wall, roof, snow):\n    PROPS.append({'k': 'house', 'x': round(x, 1), 'y': round(yb, 1), 'w': w, 'h': h, 'wall': wall, 'roof': roof, 'snow': snow, 'z': CURZ[0]})\n")
rep("    x0 = 244 if side == 'right' else 8\n", "    x0 = 244 if side == 'right' else 8\n    PROPS.append({'k': 'village', 'x': x0, 'y': round(H - vb, 1), 'w': 160, 'h': 300, 'theme': theme, 'z': z})\n")
rep("BODY = GRAD + ''.join(S) + TRAIL\n", '''BODY = GRAD + ''.join(S) + TRAIL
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
''')
rep("BRIDGES = []\n", "BRIDGES = []\nPROPS_REEDS = []\n")

# ---------------------------------------------------------------- bigger villages
# more cottages around every village, wherever the ground beside it is free: clear of the trail and its level buttons,
# the YOU pin, the milestone chests, the world's sign, Sheru and the world edges. Each one becomes a clearing too, so
# no tree, pond or animal lands on it. (svg coordinates: y down)
rep("def clear(x, y, m):\n", '''def _lot_ok(hx, yb, z):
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
''')
# the extra cottages and their people (inside village(), after the square's own actors)
rep("    VILLAGES.append({'world': z + 1, 'x0': x0, 'vb': round(vb, 1), 'width': 160, 'height': 300, 'chimneys': chims, 'actors': actors})\n",
    """    sq = (X(80), vb + 150)
    for j, (hx, yb) in enumerate(LOTS.get(z, [])):
        S.append(f'<ellipse cx="{hx:.1f}" cy="{yb - 12:.1f}" rx="36" ry="30" fill="{ground[0]}"/><ellipse cx="{hx:.1f}" cy="{yb - 12:.1f}" rx="30" ry="25" fill="{ground[1]}"/>')
        PROPS.append({'k': 'yard', 'x': round(hx - 34, 1), 'y': round(yb + 16, 1), 'w': 68, 'h': 78, 'theme': theme, 'style': style, 'z': z})
        cx, cy = cottage(hx, yb, 40 + (j * 7) % 12, 28 + (j * 5) % 6, walls[(j + 3) % len(walls)], roofs[(j + 1) % len(roofs)], theme == 'snow')
        chims.append({'x': round(cx, 1), 'y': round(H - cy, 1)})
        door = (round(hx + 2, 1), round(H - yb - 6, 1))
        # someone walks between this house and the square (a point on the square's edge, towards the house)
        ang = math.atan2(door[1] - sq[1], door[0] - sq[0])
        edge = (round(sq[0] + math.cos(ang) * 50, 1), round(sq[1] + math.sin(ang) * 80, 1))
        mid = (round((door[0] + edge[0]) / 2 + (8 if j % 2 else -8), 1), round((door[1] + edge[1]) / 2, 1))
        kind = ('walker1', 'walker2', 'walker4', 'carrier', 'walker3', 'walker1', 'walker4')[j % 7]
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
            actors.append({'kind': 'chicken', 'range': 6, 'x': hx2, 'y': hy2})
            actors.append({'kind': 'chicken', 'range': 5, 'flip': True, 'x': round(hx + 22, 1), 'y': round(hy2 + 2, 1)})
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
        for kind in ('cart', 'car2' if z % 2 else 'car', 'cycle'):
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
        for kind, (x, y) in zip(kinds, spots):
            actors.append({'kind': kind, 'range': 0, 'flip': x > X(80), 'x': round(x, 1), 'y': round(H - y + L['hw'] + 1.5, 1)})
    if z == 0:
        # World 1's square: twins playing catch, and a cheeky monkey with a kid chasing it round and round
        actors.append({'kind': 'ballgame', 'range': 18, **P_(62, 176)})
        loop = [(35, 150), (90, 160), (86, 212), (50, 206)]
        actors.append({'kind': 'monkey', 'range': 0, 'path': path(*loop), **P_(*loop[0])})
        actors.append({'kind': 'chaser', 'range': 0, 'path': path(*(loop[2:] + loop[:2])), **P_(*loop[2])})
    VILLAGES.append({'world': z + 1, 'x0': x0, 'vb': round(vb, 1), 'width': 160, 'height': 300, 'chimneys': chims, 'actors': actors})
""")

# ---------------------------------------------------------------- fifteen different places
# Every village has a style (worlds.json "style"): its buildings, its landmark, what stands in the square, who works
# there and what drives along its road. The farm village is the original one. Square coordinates (u, v): u across from
# the village's left edge, v up from its front. Features are written to props.json for the 3D map builder.
rep("def cottage(x, yb, w, h, wall, roof, snow):\n", "def cottage(x, yb, w, h, wall, roof, snow, b='cottage'):\n")
rep("'wall': wall, 'roof': roof, 'snow': snow, 'z': CURZ[0]})\n", "'wall': wall, 'roof': roof, 'snow': snow, 'b': b, 'z': CURZ[0]})\n")
rep("def village(z, lv, side, theme):\n", '''PLACE = {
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
STYLE_OF = {v['world'] - 1: v.get('style', 'farm') for v in CFG.get('villages', [])}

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

def village(z, lv, side, theme):
''')
rep("    village(v['world'] - 1, v['level'], v['side'], WORLDS[v['world'] - 1]['theme'])\n",
    "    village(v['world'] - 1, v['level'], v['side'], WORLDS[v['world'] - 1]['theme'])\n")
rep("    PROPS.append({'k': 'village', 'x': x0, 'y': round(H - vb, 1), 'w': 160, 'h': 300, 'theme': theme, 'z': z})\n",
    "    style = STYLE_OF.get(z, 'farm'); PL = PLACE[style]\n"
    "    PROPS.append({'k': 'village', 'x': x0, 'y': round(H - vb, 1), 'w': 160, 'h': 300, 'theme': theme, 'style': style, 'z': z})\n")
rep("    walls = walls + walls; roofs = roofs + roofs\n",
    "    if 'walls' in PL: walls = list(PL['walls']); random.shuffle(walls)\n"
    "    if 'roofs' in PL: roofs = list(PL['roofs']); random.shuffle(roofs)\n"
    "    walls = walls * 3; roofs = roofs * 3\n")
rep("""        cx, cy = cottage(X(u), Y(v), w, h, walls[i], roofs[(i + 2) % len(roofs)], theme == 'snow')
        chims.append({'x': round(cx, 1), 'y': round(H - cy, 1)})""",
"""        bt = PL['b'][i]
        if bt is None: continue                                  # this corner is the landmark's
        if bt == 'barn': w, h = w * 1.25, h * 1.2
        cx, cy = cottage(X(u), Y(v), w, h, walls[i], roofs[(i + 2) % len(roofs)], theme == 'snow', bt)
        if bt not in ('igloo', 'tent', 'warehouse', 'barn'): chims.append({'x': round(cx, 1), 'y': round(H - cy, 1)})""")
rep("    ]\n    sq = (X(80), vb + 150)\n",
    "    ]\n    if style != 'farm': actors = place_square(style, z, x0, vb, X, Y, P_, path, theme, chims)\n    sq = (X(80), vb + 150)\n")
rep("""        cx, cy = cottage(hx, yb, 40 + (j * 7) % 12, 28 + (j * 5) % 6, walls[(j + 3) % len(walls)], roofs[(j + 1) % len(roofs)], theme == 'snow')
        chims.append({'x': round(cx, 1), 'y': round(H - cy, 1)})""",
"""        cx, cy = cottage(hx, yb, 40 + (j * 7) % 12, 28 + (j * 5) % 6, walls[(j + 3) % len(walls)], roofs[(j + 1) % len(roofs)], theme == 'snow', PL['lot'])
        if PL['lot'] not in ('igloo', 'tent'): chims.append({'x': round(cx, 1), 'y': round(H - cy, 1)})""")
rep("""        kind = ('walker1', 'walker2', 'walker4', 'carrier', 'walker3', 'walker1', 'walker4')[j % 7]""",
"""        kind = ('walker1', 'walker2', 'walker4', 'carrier', 'walker3', 'walker1', 'walker4')[j % 7]
        kind = {'city': ('suit', 'umbrella', 'walker2', 'suit'), 'harbour': ('sailor', 'porter', 'walker2'), 'railway': ('porter', 'walker1', 'walker2'),
                'fair': ('robot', 'walker2', 'walker4'), 'desert': ('walker1', 'camel', 'walker2'), 'fishing': ('fishman', 'walker2', 'walker4')}.get(style, (kind,))[j % {'city': 4}.get(style, 3 if style in ('harbour', 'railway', 'fair', 'desert', 'fishing') else 1)]""")
rep("""            actors.append({'kind': 'chicken', 'range': 6, 'x': hx2, 'y': hy2})
            actors.append({'kind': 'chicken', 'range': 5, 'flip': True, 'x': round(hx + 22, 1), 'y': round(hy2 + 2, 1)})""",
"""            hen = {'city': 'pigeon', 'harbour': 'pigeon', 'railway': 'pigeon', 'snow': 'dog', 'castle': 'dog', 'mountain': 'goat', 'fishing': 'cat'}.get(style, 'chicken')
            actors.append({'kind': hen, 'range': 6, 'x': hx2, 'y': hy2})
            if hen in ('chicken', 'pigeon'): actors.append({'kind': hen, 'range': 5, 'flip': True, 'x': round(hx + 22, 1), 'y': round(hy2 + 2, 1)})""")
# traffic by place: a steam train on the railway, more cars in the city, a sleigh in the snow
rep("""        for kind in ('cart', 'car2' if z % 2 else 'car', 'cycle'):""",
"""        traffic = {'railway': ('train',), 'city': ('car', 'car2', 'bus', 'cycle'), 'snow': ('sleigh', 'cycle'), 'castle': ('sleigh', 'cart'),
                   'harbour': ('car', 'cart', 'cycle'), 'desert': ('camelcart', 'car', 'cycle'), 'fair': ('cart', 'car', 'bus')}.get(style, ('cart', 'car2' if z % 2 else 'car', 'cycle'))
        for kind in traffic:""")
rep("""        kinds = ['fisher'] if theme == 'snow' else ['washer', 'fisher']""",
"""        kinds = ['fisher'] if theme == 'snow' else ['washer', 'fisher']
        if style == 'harbour': kinds = ['sub', 'fisher']
        if style == 'fishing': kinds = ['fisher', 'fisher']""")
rep("    _add_lane('road', road, 6, z)\n", "    _add_lane('road', road, 6, z)\n    if STYLE_OF.get(z) == 'railway': PROPS[-1]['rail'] = True\n")
rep("STYLE_OF = {v['world'] - 1: v.get('style', 'farm') for v in CFG.get('villages', [])}\n", "")
rep("LANES = []\ndef _pdist(", "LANES = []\nSTATION = {}\nSTYLE_OF = {v['world'] - 1: v.get('style', 'farm') for v in CFG.get('villages', [])}\ndef _pdist(")
# the railway station beside the line
rep("    if style != 'farm': actors = place_square(style, z, x0, vb, X, Y, P_, path, theme, chims)\n", """    if style != 'farm': actors = place_square(style, z, x0, vb, X, Y, P_, path, theme, chims)
    if z in STATION:
        sx, sy = STATION[z]
        PROPS.append({'k': 'feat', 'f': 'station', 'x': sx, 'y': sy, 'w': 56, 'h': 18, 'style': style, 'z': z})
        actors.append({'kind': 'guard', 'range': 0, 'x': round(sx - 14, 1), 'y': round(H - sy + 4, 1)})
        actors.append({'kind': 'porter', 'range': 0, 'path': [round(sx + 18, 1), round(H - sy + 4, 1), round(X(81) + 6, 1), round(H - sy + 4, 1), round(X(81) + 6, 1), round(vb + 30, 1), round(X(81) + 6, 1), round(H - sy + 4, 1)], 'x': round(sx + 18, 1), 'y': round(H - sy + 4, 1)})
""")
# ---------------------------------------------------------------- nobody walks over a house
# Every building and tall landmark covers a patch of the picture: its footprint and, up the screen, its walls and roof
# (the 3D map shows a height h about h/2 further up). No villager may stand inside one (it would look as if standing on
# the roof); a walk that would cross one goes round it on a grid path, still keeping off the trail and out of the stream.
rep("    PROPS.append({'k': 'village', 'x': x0, 'y': round(H - vb, 1), 'w': 160, 'h': 300, 'theme': theme, 'style': style, 'z': z})\n",
    "    PROPS.append({'k': 'village', 'x': x0, 'y': round(H - vb, 1), 'w': 160, 'h': 300, 'theme': theme, 'style': style, 'z': z})\n    p_start = len(PROPS)\n")
rep("    VILLAGES.append({'world': z + 1, 'x0': x0, 'vb': round(vb, 1), 'width': 160, 'height': 300, 'chimneys': chims, 'actors': actors})\n",
    "    actors = keep_off_buildings(actors, PROPS[p_start:])\n    VILLAGES.append({'world': z + 1, 'x0': x0, 'vb': round(vb, 1), 'width': 160, 'height': 300, 'chimneys': chims, 'actors': actors})\n")
rep("def village(z, lv, side, theme):\n", """# (half width, below the base, above the base) of each landmark's patch of the picture, in map units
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
""")
# the weather of every world (shown over the map by the game)
rep("ex['villages'] = VILLAGES\n", "ex['villages'] = VILLAGES\nex['weather'] = [{'world': v['world'], 'kind': v.get('weather', 'sunny')} for v in CFG.get('villages', [])]\n")

# no preview html needed from v2 (the game is the preview); keep everything else
open("generate_level_map_v2.py", "w", encoding="utf-8", newline="\n").write(src)
print("written generate_level_map_v2.py")
