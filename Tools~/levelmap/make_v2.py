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
rep("def lake(x, y, rx, ry, ice=False):\n", "def lake(x, y, rx, ry, ice=False):\n"
    "    # a lake that would land on a clearing (a village, Sheru) moves to the nearest free spot beside the trail\n"
    "    hit = lambda x, y: any(x - rx - 6 < a2 and x + rx + 6 > a1 and y - ry - 6 < b2 and y + ry + 6 > b1 for a1, b1, a2, b2 in CLEARINGS)\n"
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
    S.append(f'<ellipse cx="{X(80):.1f}" cy="{Y(84):.1f}" rx="80" ry="54" fill="{ground[0]}"/><ellipse cx="{X(80):.1f}" cy="{Y(86):.1f}" rx="70" ry="45" fill="{ground[1]}"/>')
    # garden
    S.append(f'<rect x="{X(98):.1f}" y="{Y(62):.1f}" width="52" height="32" rx="3" fill="#8B5A2B"/>' + ''.join(
        f'<rect x="{X(101):.1f}" y="{Y(58 - r * 8):.1f}" width="46" height="2.6" fill="#6E4520"/>' + ''.join(f'<circle cx="{X(104 + c * 8):.1f}" cy="{Y(57.5 - r * 8):.1f}" r="2.4" fill="{"#5EA243" if (r + c) % 3 else "#E5603A"}"/>' for c in range(6)) for r in range(4)))
    walls = ['#F3E3C3', '#E9C9A0', '#F1D7B5', '#EAD9C6']
    roofs = ['#C0503A', '#3F7FB8', '#7A9A3A', '#B5652B', '#8E5BBF']
    random.shuffle(walls); random.shuffle(roofs)
    chims = []
    for i, (u, v, w, h) in enumerate([(92, 128, 52, 34), (30, 118, 46, 30), (142, 104, 36, 28)]):
        cx, cy = cottage(X(u), Y(v), w, h, walls[i], roofs[i], theme == 'snow')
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
    P_ = lambda u, v: {'x': round(X(u), 1), 'y': round(vb + v, 1)}
    actors = [dict(kind='walker1', range=26, **P_(80, 100)), dict(kind='walker2', range=16, **P_(52, 48)),
              dict(kind='farmer', range=0, **P_(124, 44)), dict(kind='wood', range=0, flip=True, **P_(48, 80)),
              dict(kind='kid', range=8, **P_(96, 64)), dict(kind='waver', range=0, **P_(92, 120)),
              dict(kind='chicken', range=6, **P_(18, 40)), dict(kind='chicken', range=6, flip=True, **P_(34, 30))]
    VILLAGES.append({'world': z + 1, 'x0': x0, 'vb': round(vb, 1), 'width': 160, 'height': 200, 'chimneys': chims, 'actors': actors})

for v in CFG.get('villages', []):
    village(v['world'] - 1, v['level'], v['side'], WORLDS[v['world'] - 1]['theme'])

trail = smooth(P)
''')
rep("ex['mascots'] = CFG.get('mascots', [])\n", "ex['mascots'] = CFG.get('mascots', [])\nex['villages'] = VILLAGES\n")

# no preview html needed from v2 (the game is the preview); keep everything else
open("generate_level_map_v2.py", "w", encoding="utf-8", newline="\n").write(src)
print("written generate_level_map_v2.py")
