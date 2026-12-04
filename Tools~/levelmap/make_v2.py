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
    "    return any(a1 - pad < x < a2 + pad and b1 - pad < y < b2 + pad for a1, b1, a2, b2 in CLEARINGS)\n"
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
rep("def lake(x, y, rx, ry, ice=False):\n", "def lake(x, y, rx, ry, ice=False):\n    LAKES.append((x, y, rx, ry, ice, CURZ[0]))\n")

# a pond for worlds that have no water: placed clear of the trail, the level buttons, the signs and other water
rep("BRIDGES = []\n", '''BRIDGES = []
def pond(t, b, rx=58, ry=26):
    for k in range(60):
        y = random.uniform(t + 120, b - 120)
        x = random.uniform(16 + rx, W - 16 - rx)
        ok = all(segdist(x + rx * 1.1 * math.cos(a), y + ry * 1.25 * math.sin(a)) > 40 for a in [i * math.pi / 8 for i in range(16)])
        ok = ok and all(not (s['x'] - 20 < x + rx and x - rx < s['x'] + 180 and s['y'] - 20 < y + ry and y - ry < s['y'] + 100) for s in SIGNS)
        ok = ok and not in_lake(x, y, 80) and not in_clearing(x, y, rx + 20)
        if ok:
            lake(x, y, rx, ry); reeds(x - rx + 4, y + 4); reeds(x + rx - 6, y - 2); return True
    return False
''')
rep("    LEAF = AUTUMN if autumn else SUMMER\n", "    LEAF = AUTUMN if autumn else SUMMER\n    pond(t, b)\n")
rep("    ridge(r3, 110, 170, '#848F9B', '#66717D', 0.26); meadow(r3 - 2, b + 60, '#8AA472', '#8AA472', 0); treeline(r3)\n",
    "    ridge(r3, 110, 170, '#848F9B', '#66717D', 0.26); meadow(r3 - 2, b + 60, '#8AA472', '#8AA472', 0); treeline(r3)\n    pond(r3 + 20, b + 60, 50, 22)\n")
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
# no preview html needed from v2 (the game is the preview); keep everything else
open("generate_level_map_v2.py", "w", encoding="utf-8", newline="\n").write(src)
print("written generate_level_map_v2.py")
