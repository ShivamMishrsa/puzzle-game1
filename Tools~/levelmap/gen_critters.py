
"""Draws the level-map animals as small flat vector sprites (side view, facing right) in the same style as the scenery.
Writes critters/<name>.svg and critters/critters.json ({name: [width, height]} in map design units).
Render the SVGs to transparent PNGs with render_svgs.mjs, then copy them to Assets/_Project/Resources/MapCritters/."""
import json, math, os

PX = 4.5  # pixels per design unit in the PNG (the game shows the map at about 3 px per unit on a 1080-wide screen)
SPR = {}

def svg(name, w, h, body):
    pw = int(math.ceil(w * PX / 4.0) * 4); ph = int(math.ceil(h * PX / 4.0) * 4)
    SPR[name] = (w, h, pw, ph, body)

SH = 'fill="rgba(30,40,10,0.25)"'

# ---------------------------------------------------------------- deer
def deer(name, graze, body_c='#B06C3A', belly='#D9A86E', leg='#7A4524', spot='#F3E2C4', snout='#C98A55'):
    b = f'<ellipse cx="21" cy="33.6" rx="14" ry="2" {SH}/>'
    for x, y in ((9.5, 19), (13, 19.5), (26, 19), (29.5, 19.5)):
        b += f'<rect x="{x}" y="{y}" width="2" height="{33 - y}" rx="0.8" fill="{leg}"/><rect x="{x}" y="32" width="2" height="1.3" fill="#3A2416"/>'
    b += f'<ellipse cx="7.5" cy="13.5" rx="2" ry="1.4" fill="{spot}"/>'
    b += f'<ellipse cx="20" cy="17" rx="13" ry="6.5" fill="{body_c}"/><ellipse cx="20" cy="20.2" rx="10" ry="2.8" fill="{belly}"/>'
    for x, y in ((15, 13.5), (19, 12.6), (23, 13.3), (17, 15.5), (21, 15.3), (25.5, 15)):
        b += f'<circle cx="{x}" cy="{y}" r="0.8" fill="{spot}"/>'
    if not graze:
        b += f'<polygon points="27,15 30.5,6.5 35,7.8 33,17" fill="{body_c}"/>'
        hx, hy, rot = 35, 7, 0
    else:
        b += f'<polygon points="27,14 35.5,26.5 38.8,24.5 32.5,13.5" fill="{body_c}"/>'
        hx, hy, rot = 38.5, 27.5, 35
    g = f'<g transform="rotate({rot} {hx} {hy})">'
    g += f'<ellipse cx="{hx - 2.3}" cy="{hy - 3.2}" rx="1.2" ry="2.4" transform="rotate(-30 {hx - 2.3} {hy - 3.2})" fill="{leg}"/>'
    g += f'<path d="M{hx - 1.5} {hy - 3} L{hx - 3} {hy - 6.5} M{hx - 2.2} {hy - 4.8} L{hx - 4.5} {hy - 5.8} M{hx} {hy - 3} L{hx + 1.5} {hy - 6.2} M{hx + 0.8} {hy - 4.8} L{hx + 3} {hy - 5.6}" stroke="#6B4423" stroke-width="1" stroke-linecap="round" fill="none"/>'
    g += f'<ellipse cx="{hx}" cy="{hy}" rx="4.2" ry="3.2" fill="{body_c}"/><ellipse cx="{hx + 4}" cy="{hy + 1.2}" rx="2.6" ry="1.8" fill="{snout}"/>'
    g += f'<circle cx="{hx + 6.2}" cy="{hy + 0.8}" r="0.7" fill="#2A1A10"/><circle cx="{hx + 0.8}" cy="{hy - 0.8}" r="0.6" fill="#1E140C"/></g>'
    svg(name, 44, 36, b + g)

deer('deer', False); deer('deer_graze', True)

# ---------------------------------------------------------------- rabbit
def rabbit(name, hop, c='#A58B76', dark='#8C7462', belly='#E8DCCD', ear='#E9A9A0'):
    b = f'<ellipse cx="11" cy="16.6" rx="7" ry="1.1" {SH}/>'
    if not hop:
        b += f'<ellipse cx="8.5" cy="15.4" rx="4" ry="1.4" fill="{dark}"/><circle cx="3.6" cy="11" r="2" fill="#F4EEE6"/>'
        b += f'<ellipse cx="9.5" cy="11" rx="6.5" ry="5" fill="{c}"/><ellipse cx="12" cy="13" rx="3" ry="2.6" fill="{belly}"/>'
        b += f'<ellipse cx="15" cy="15.2" rx="1.6" ry="1" fill="{dark}"/>'
        hx, hy = 15.5, 7.5
    else:
        b += f'<ellipse cx="3.5" cy="13.5" rx="4.2" ry="1.3" transform="rotate(25 3.5 13.5)" fill="{dark}"/><circle cx="3.8" cy="8.5" r="2" fill="#F4EEE6"/>'
        b += f'<ellipse cx="10" cy="9.5" rx="7.4" ry="4.2" transform="rotate(-18 10 9.5)" fill="{c}"/><ellipse cx="12" cy="11.4" rx="3.4" ry="2" transform="rotate(-18 12 11.4)" fill="{belly}"/>'
        b += f'<ellipse cx="17.5" cy="11.6" rx="1.8" ry="0.9" transform="rotate(30 17.5 11.6)" fill="{dark}"/>'
        hx, hy = 16.5, 5.2
    for ex, er in ((-1.9, -12), (-0.1, 8)):
        b += f'<g transform="rotate({er} {hx + ex} {hy - 4.9})"><ellipse cx="{hx + ex}" cy="{hy - 4.9}" rx="1.1" ry="3.3" fill="{c}"/><ellipse cx="{hx + ex}" cy="{hy - 4.6}" rx="0.5" ry="2.3" fill="{ear}"/></g>'
    b += f'<circle cx="{hx}" cy="{hy}" r="3.6" fill="{c}"/><circle cx="{hx + 1.5}" cy="{hy - 0.7}" r="0.6" fill="#2A1A10"/><circle cx="{hx + 3.4}" cy="{hy + 0.7}" r="0.5" fill="#D9827A"/>'
    svg(name, 22, 18, b)

rabbit('rabbit', False); rabbit('rabbit_hop', True)
rabbit('rabbit_white', False, '#F1F3F5', '#D5DCE3', '#FFFFFF', '#E9B5B0'); rabbit('rabbit_white_hop', True, '#F1F3F5', '#D5DCE3', '#FFFFFF', '#E9B5B0')

# ---------------------------------------------------------------- fox (two walking poses)
def fox(name, pose, c='#D8662A', tip='#F7EEE4', leg='#3A2416', ear='#B8521F'):
    b = f'<ellipse cx="16" cy="20.5" rx="11" ry="1.2" {SH}/>'
    b += f'<ellipse cx="5" cy="10" rx="6" ry="3.2" transform="rotate(-25 5 10)" fill="{c}"/><ellipse cx="1.6" cy="11.6" rx="2.2" ry="1.7" fill="{tip}"/>'
    legs = 'M9.8 14 L8.6 19.6 M12.6 14 L13.8 19.6 M21.8 14 L20.6 19.6 M24.6 14 L25.8 19.6' if pose == 0 else 'M9.8 14 L11 19.6 M12.6 14 L11.4 19.6 M21.8 14 L23 19.6 M24.6 14 L23.4 19.6'
    b += f'<path d="{legs}" stroke="{leg}" stroke-width="1.6" stroke-linecap="round"/>'
    b += f'<ellipse cx="17" cy="11.5" rx="9.5" ry="4.3" fill="{c}"/><ellipse cx="21" cy="13.8" rx="5" ry="2" fill="{tip}"/>'
    b += f'<polygon points="25,6 25.6,2.2 27.4,5.4" fill="{ear}"/><polygon points="27.3,5.6 28.6,2 29.5,5.8" fill="{ear}"/>'
    b += f'<circle cx="27.5" cy="8.5" r="3.6" fill="{c}"/><polygon points="29.5,7.4 33.6,9.6 29.5,11" fill="{c}"/><polygon points="27,9.6 33.2,10 29,11.8" fill="{tip}"/>'
    b += '<circle cx="33.4" cy="9.6" r="0.6" fill="#2A1A10"/><circle cx="28.6" cy="7.8" r="0.55" fill="#1E140C"/>'
    svg(name, 34, 22, b)

fox('fox_a', 0); fox('fox_b', 1)
fox('fox_white_a', 0, '#F4F6F8', '#FFFFFF', '#9AA6B2', '#DCE3EA'); fox('fox_white_b', 1, '#F4F6F8', '#FFFFFF', '#9AA6B2', '#DCE3EA')

# ---------------------------------------------------------------- squirrel
b = f'<ellipse cx="9" cy="16.6" rx="5" ry="0.9" {SH}/>'
b += '<path d="M7.5 14 C 0.5 14.5, -0.6 5, 3.6 2.6 C 6.6 1, 8.8 3.8, 6.8 6 C 4.8 8, 4.4 11, 7.5 12.2 Z" fill="#C77735"/>'
b += '<path d="M6.4 12.4 C 2.4 11.8, 2 6, 4.4 4.2 C 5.8 3.4, 6.6 4.8, 5.6 6.2 C 4.4 8, 4.6 10.6, 6.6 11.4 Z" fill="#DD995A"/>'
b += '<ellipse cx="10" cy="11.5" rx="3.4" ry="4.2" fill="#B5652B"/><ellipse cx="11.4" cy="12.3" rx="1.7" ry="2.6" fill="#EBCB9F"/>'
b += '<ellipse cx="11" cy="15.6" rx="1.8" ry="0.8" fill="#8E4A1E"/><ellipse cx="14" cy="10.6" rx="0.9" ry="1.1" fill="#8B5A2B"/><rect x="13.1" y="9.2" width="1.8" height="0.8" rx="0.4" fill="#5E3B1E"/>'
b += '<polygon points="11,4.8 11.4,2.6 12.5,4.6" fill="#B5652B"/><circle cx="12.2" cy="6.8" r="2.6" fill="#B5652B"/><circle cx="13.2" cy="6.3" r="0.45" fill="#1E140C"/><circle cx="14.7" cy="7.2" r="0.35" fill="#2A1A10"/>'
svg('squirrel', 18, 18, b)

# ---------------------------------------------------------------- hedgehog
pts = []
for i in range(25):
    a = math.pi * i / 24; r = 1.0 if i % 2 == 0 else 1.28
    pts.append(f'{9.5 - 8 * r * math.cos(a):.2f},{11 - 6.6 * r * math.sin(a):.2f}')
b = f'<ellipse cx="11" cy="12.8" rx="8" ry="1" {SH}/><ellipse cx="7" cy="12" rx="1.3" ry="0.8" fill="#5A4030"/><ellipse cx="14" cy="12" rx="1.3" ry="0.8" fill="#5A4030"/>'
b += f'<polygon points="{" ".join(pts)}" fill="#5E3F2A"/><ellipse cx="9.5" cy="10.6" rx="7" ry="5.2" fill="#7E5B40"/>'
for i in range(9):
    a = math.pi * (i + 0.5) / 9
    b += f'<line x1="{9.5 - 4.5 * math.cos(a):.2f}" y1="{10.8 - 3.6 * math.sin(a):.2f}" x2="{9.5 - 6 * math.cos(a):.2f}" y2="{10.8 - 4.8 * math.sin(a):.2f}" stroke="#A88460" stroke-width="0.5" stroke-linecap="round"/>'
b += '<ellipse cx="16.4" cy="9.6" rx="3.6" ry="2.6" fill="#E3C9A0"/><circle cx="19.9" cy="9.5" r="0.7" fill="#2A1A10"/><circle cx="17" cy="8.7" r="0.45" fill="#1E140C"/>'
svg('hedgehog', 22, 14, b)

# ---------------------------------------------------------------- goat
b = f'<ellipse cx="17" cy="28" rx="11" ry="1.3" {SH}/>'
for x in (9, 12, 21, 24):
    b += f'<rect x="{x}" y="17" width="2" height="10.4" rx="0.7" fill="#B7AA97"/><rect x="{x}" y="26.4" width="2" height="1.2" fill="#3A2E22"/>'
b += '<ellipse cx="6.6" cy="11.8" rx="1.2" ry="2" transform="rotate(-30 6.6 11.8)" fill="#EFEAE2"/>'
b += '<ellipse cx="17" cy="15" rx="10.5" ry="5.4" fill="#EFEAE2"/><ellipse cx="17" cy="17.6" rx="9" ry="2.6" fill="#D9D1C4"/>'
b += '<polygon points="24,13 26.5,6.5 30,7.5 28,15.5" fill="#EFEAE2"/>'
b += '<path d="M28.4 5 C 27 1.4, 24.4 1.4, 23.8 4.4" stroke="#8C7B66" stroke-width="1.4" fill="none" stroke-linecap="round"/>'
b += '<ellipse cx="27.2" cy="6.6" rx="1.8" ry="0.8" transform="rotate(20 27.2 6.6)" fill="#D9D1C4"/>'
b += '<ellipse cx="29.5" cy="7.2" rx="3.6" ry="2.6" transform="rotate(15 29.5 7.2)" fill="#EFEAE2"/><ellipse cx="32.3" cy="8.8" rx="2" ry="1.6" fill="#E2DACE"/>'
b += '<polygon points="31,10 32,13.4 32.8,10" fill="#CFC6B8"/><circle cx="30" cy="6.6" r="0.5" fill="#1E140C"/><circle cx="33.6" cy="8.6" r="0.35" fill="#5A4E40"/>'
svg('goat', 36, 30, b)

# ---------------------------------------------------------------- lizard
b = f'<ellipse cx="13" cy="9" rx="10" ry="0.9" {SH}/>'
b += '<path d="M12 7.5 L10.8 9 M16.5 7.5 L17.8 9 M12.5 5.2 L11.6 3.8 M16.8 5.2 L18 3.8" stroke="#7E8636" stroke-width="0.8" stroke-linecap="round"/>'
b += '<path d="M1.5 6.6 Q 7 5, 11 5.6 L 11 7.4 Q 7 7.6, 1.5 6.6 Z" fill="#B5A04A"/>'
b += '<ellipse cx="14.5" cy="6.3" rx="4.6" ry="1.8" fill="#A9B24E"/><ellipse cx="20.2" cy="5.9" rx="2.6" ry="1.5" fill="#A9B24E"/>'
b += '<circle cx="13" cy="6" r="0.5" fill="#7E8636"/><circle cx="15.6" cy="5.6" r="0.5" fill="#7E8636"/><circle cx="21" cy="5.4" r="0.35" fill="#1E140C"/>'
svg('lizard', 26, 10, b)

# ---------------------------------------------------------------- songbird (two wing poses)
def bird(name, up):
    b = '<polygon points="3.6,5.4 0.6,4 1,6.8" fill="#2F5F95"/><ellipse cx="7" cy="5.6" rx="3.6" ry="2" fill="#3E78B8"/><ellipse cx="7.6" cy="6.6" rx="2.4" ry="1" fill="#F2D59C"/>'
    b += '<circle cx="10.6" cy="4.8" r="1.6" fill="#3E78B8"/><polygon points="12,4.5 13.8,5 12,5.6" fill="#F0A030"/><circle cx="11" cy="4.4" r="0.32" fill="#101820"/>'
    b += '<polygon points="5.2,5 8.2,5 5.4,0.4" fill="#2F5F95"/>' if up else '<polygon points="5.2,5.8 8.2,5.8 5.8,9.8" fill="#2F5F95"/>'
    svg(name, 14, 10, b)
bird('bird_up', True); bird('bird_down', False)

# ---------------------------------------------------------------- eagle (soaring)
b = '<path d="M21 8 Q 30 1.5 39 3.6 L 36.5 5.4 L 38.4 6.6 L 34.5 7 L 36 8.2 Q 28 8 21 10 Z" fill="#4A2E18"/>'
b += '<path d="M19 8 Q 10 2 1 4.5 L 4 6.2 L 2 7.4 L 6 7.8 L 4.5 9 Q 12 8.4 19 10 Z" fill="#5B3A21"/>'
b += '<polygon points="16,9 12.5,8 12.5,10.8" fill="#F4F1EA"/><ellipse cx="20" cy="9" rx="4" ry="2.4" fill="#5B3A21"/>'
b += '<circle cx="24" cy="7.6" r="1.8" fill="#F4F1EA"/><polygon points="25.6,7.6 27.2,8.3 25.6,8.9" fill="#F0B030"/><circle cx="24.6" cy="7.2" r="0.3" fill="#1E140C"/>'
svg('eagle', 40, 16, b)

# ---------------------------------------------------------------- duck (sitting on the water)
b = '<ellipse cx="8.5" cy="11.2" rx="7.6" ry="0.9" fill="rgba(255,255,255,0.55)"/>'
b += '<polygon points="2.6,7.6 0.6,5.8 3.4,7" fill="#3A3630"/><ellipse cx="8.5" cy="8.6" rx="6.5" ry="3" fill="#8E8A80"/><ellipse cx="7.5" cy="7.4" rx="5" ry="1.8" fill="#6E6A62"/>'
b += '<ellipse cx="8" cy="8.2" rx="3" ry="1.3" fill="#5C5852"/><rect x="6.2" y="8.4" width="3.2" height="0.6" fill="#3D6FB5"/>'
b += '<ellipse cx="13" cy="8.8" rx="2.6" ry="2.2" fill="#7A4E34"/><rect x="12.4" y="5.8" width="2.2" height="0.7" fill="#FFFFFF"/>'
b += '<circle cx="14" cy="4" r="2.4" fill="#2E7D4F"/><circle cx="14.8" cy="3.6" r="0.35" fill="#101820"/><polygon points="15.8,4.2 18,4.8 15.8,5.7" fill="#F2C23A"/>'
svg('duck', 18, 13, b)

# ---------------------------------------------------------------- fish
def fish(name, c, belly, tail):
    b = f'<polygon points="3.4,3.5 0.4,1.1 0.4,5.9" fill="{tail}"/><ellipse cx="7.5" cy="3.5" rx="4.8" ry="2.2" fill="{c}"/>'
    b += f'<ellipse cx="7.8" cy="4.4" rx="3.6" ry="1" fill="{belly}"/><polygon points="6.4,1.6 8.6,0.3 9,1.6" fill="{tail}"/>'
    b += '<circle cx="10.4" cy="3" r="0.5" fill="#1E140C"/><circle cx="10.55" cy="2.85" r="0.15" fill="#FFFFFF"/>'
    svg(name, 14, 7, b)
fish('fish_orange', '#F08A3C', '#F8C27A', '#E06E28'); fish('fish_blue', '#6FA8D6', '#CFE6F5', '#4E88B8')

# ---------------------------------------------------------------- butterflies (top view; the game flaps them by squashing)
def butterfly(name, up, low, spot='#FFFFFF'):
    b = f'<ellipse cx="3.6" cy="3.6" rx="3.4" ry="2.8" transform="rotate(-20 3.6 3.6)" fill="{up}"/><ellipse cx="8.4" cy="3.6" rx="3.4" ry="2.8" transform="rotate(20 8.4 3.6)" fill="{up}"/>'
    b += f'<ellipse cx="4.2" cy="7" rx="2.2" ry="1.8" fill="{low}"/><ellipse cx="7.8" cy="7" rx="2.2" ry="1.8" fill="{low}"/>'
    b += f'<circle cx="3" cy="3" r="0.7" fill="{spot}"/><circle cx="9" cy="3" r="0.7" fill="{spot}"/>'
    b += '<ellipse cx="6" cy="5.2" rx="0.6" ry="3" fill="#3A2416"/><path d="M5.8 2.4 L4.8 0.4 M6.2 2.4 L7.2 0.4" stroke="#3A2416" stroke-width="0.35" stroke-linecap="round"/>'
    svg(name, 12, 10, b)
butterfly('butterfly_yellow', '#F5B342', '#E8902E'); butterfly('butterfly_purple', '#B98AE8', '#8F5FD0'); butterfly('butterfly_blue', '#6FB6F0', '#3E86D0')

# ---------------------------------------------------------------- villagers (side view, facing right, 14 x 24 units)
def person(name, tunic, skin='#F2C8A0', hair='#5A3418', legs=0, arm=None, dress=False, hat=None, tool=None, extra=''):
    b = f'<ellipse cx="7" cy="23.2" rx="4.6" ry="0.9" {SH}/>'
    # legs: 0 = standing, 1 / 2 = walking strides
    lp = {0: 'M6 16 L5.8 22.6 M8.2 16 L8.4 22.6', 1: 'M6.2 16 L4.2 22.6 M8 16 L10 22.6', 2: 'M6.4 16 L7.6 22.6 M7.8 16 L6.6 22.6'}[legs]
    b += f'<path d="{lp}" stroke="#4A3426" stroke-width="1.9" stroke-linecap="round"/>'
    if dress:
        b += f'<path d="M4.6 9.6 L9.4 9.6 L11 18.4 L3 18.4 Z" fill="{tunic}"/>'
    else:
        b += f'<rect x="4.2" y="9.2" width="5.8" height="8" rx="2.2" fill="{tunic}"/><rect x="4.2" y="15" width="5.8" height="1.4" fill="rgba(0,0,0,0.18)"/>'
    if tool == 'hoe_up':   b += '<path d="M9 11 L12.8 1.6" stroke="#8B5A2B" stroke-width="1.1" stroke-linecap="round"/><path d="M12.8 1.6 L10.4 0.6" stroke="#7E868E" stroke-width="1.6" stroke-linecap="round"/>'
    if tool == 'hoe_down': b += '<path d="M8.6 12 L13.4 21.6" stroke="#8B5A2B" stroke-width="1.1" stroke-linecap="round"/><path d="M13.4 21.6 L11 22.8" stroke="#7E868E" stroke-width="1.6" stroke-linecap="round"/>'
    if tool == 'axe_up':   b += '<path d="M8.8 10.6 L7.4 1.4" stroke="#8B5A2B" stroke-width="1.1" stroke-linecap="round"/><path d="M7.6 1 L10.6 2 L10.2 4.2 L7.4 3.4 Z" fill="#9AA2AA"/>'
    if tool == 'axe_down': b += '<path d="M8.6 11.4 L13.6 16.6" stroke="#8B5A2B" stroke-width="1.1" stroke-linecap="round"/><path d="M13.8 16.2 L13 19.4 L11.2 18.4 L12 15.8 Z" fill="#9AA2AA"/>'
    b += extra
    # arm (from the shoulder)
    if arm:
        b += f'<path d="M7.6 10.6 L{arm[0]} {arm[1]}" stroke="{skin}" stroke-width="1.6" stroke-linecap="round"/>'
    b += f'<circle cx="7.4" cy="5.8" r="3.3" fill="{skin}"/>'
    b += f'<path d="M4.1 6 Q 4 2 7.4 2.2 Q 10.4 2.2 10.6 4.6 Q 8.4 3.6 6.8 4.6 Q 5.6 5.8 5.4 7.4 Z" fill="{hair}"/>'
    b += '<circle cx="9.3" cy="5.7" r="0.55" fill="#2A1A10"/><path d="M8.6 7.6 Q 9.4 8.1 10 7.5" stroke="#9A4A3A" stroke-width="0.5" fill="none" stroke-linecap="round"/>'
    if hat == 'straw': b += '<ellipse cx="7.4" cy="3.2" rx="5.2" ry="1.2" fill="#E6C25A"/><path d="M5 3.2 Q 7.4 -0.6 9.8 3.2 Z" fill="#D9B04A"/>'
    if hat == 'cap':   b += '<path d="M4.2 4.4 Q 7.4 0.8 10.4 3.6 L 12.4 4.4 L 4.2 5 Z" fill="#3E86D0"/>'
    if hat == 'scarf': b += '<path d="M4 5.4 Q 4.4 1.6 7.4 1.6 Q 10.6 1.8 10.8 5 Q 7.4 3.4 4 5.4 Z" fill="#E5603A"/>'
    svg(name, 14, 24, b)

person('walker1_a', '#C0503A', legs=1, arm=(9.4, 15.4), hat='cap')
person('walker1_b', '#C0503A', legs=2, arm=(6.2, 15.6), hat='cap')
basket = '<path d="M9.4 13.4 L13.6 13.4 L12.8 17 L10.2 17 Z" fill="#B5823E"/><path d="M10 13.4 Q 11.5 10.8 13 13.4" stroke="#8B5A2B" stroke-width="0.6" fill="none"/><circle cx="10.8" cy="13.2" r="0.9" fill="#E5432F"/><circle cx="12.4" cy="13" r="0.9" fill="#F2B91E"/>'
person('walker2_a', '#4FA36A', skin='#D9A27A', hair='#2E1E16', legs=1, arm=(10.6, 13.6), dress=True, hat='scarf', extra=basket)
person('walker2_b', '#4FA36A', skin='#D9A27A', hair='#2E1E16', legs=2, arm=(10.6, 13.8), dress=True, hat='scarf', extra=basket)
person('farmer_a', '#7A6A3A', skin='#C68A5E', legs=0, arm=(10.4, 9), hat='straw', tool='hoe_up')
person('farmer_b', '#7A6A3A', skin='#C68A5E', legs=0, arm=(10.8, 14.6), hat='straw', tool='hoe_down')
person('wood_a', '#3F6FB0', skin='#E0B08A', hair='#8B5129', legs=0, arm=(8.6, 9.4), tool='axe_up')
person('wood_b', '#3F6FB0', skin='#E0B08A', hair='#8B5129', legs=0, arm=(11, 13.8), tool='axe_down')
person('waver_a', '#8E5BBF', skin='#F0C8A4', hair='#C87A3A', legs=0, arm=(8.4, 15.6), dress=True)
person('waver_b', '#8E5BBF', skin='#F0C8A4', hair='#C87A3A', legs=0, arm=(11.6, 3.4), dress=True)
person('waver_c', '#8E5BBF', skin='#F0C8A4', hair='#C87A3A', legs=0, arm=(9.4, 2.4), dress=True)
person('kid_a', '#F2B91E', skin='#F2C8A0', hair='#3A2416', legs=0, arm=(9.6, 14.6))
person('kid_b', '#F2B91E', skin='#F2C8A0', hair='#3A2416', legs=1, arm=(11.4, 4.4))

# an old man with a cane, a girl with pigtails, a man carrying two buckets on a yoke, a woman drawing water at the well
cane = lambda lx: f'<path d="M10.4 12.8 L{lx} 22.8" stroke="#6B4423" stroke-width="0.9" stroke-linecap="round"/>'
person('walker3_a', '#6E6A86', skin='#E8C09A', hair='#E9E6E0', legs=1, arm=(10.4, 13.4), extra=cane(11.6))
person('walker3_b', '#6E6A86', skin='#E8C09A', hair='#E9E6E0', legs=2, arm=(10.6, 13.6), extra=cane(12.4))
tails = '<circle cx="4" cy="7.8" r="1.4" fill="#2E1E16"/><circle cx="4.4" cy="9.6" r="1.2" fill="#2E1E16"/>'
person('walker4_a', '#E96A8E', skin='#D9A27A', hair='#2E1E16', legs=1, arm=(9.6, 15.2), dress=True, extra=tails)
person('walker4_b', '#E96A8E', skin='#D9A27A', hair='#2E1E16', legs=2, arm=(6.6, 15.4), dress=True, extra=tails)
def yoke(dy):
    return (f'<path d="M1 10.2 L13 10.2" stroke="#8B5A2B" stroke-width="1" stroke-linecap="round"/>'
            f'<path d="M1.6 10.4 L1.6 {14.2 + dy}" stroke="#4A3426" stroke-width="0.4"/><path d="M12.4 10.4 L12.4 {14.2 - dy}" stroke="#4A3426" stroke-width="0.4"/>'
            f'<path d="M0.2 {14.2 + dy} L3 {14.2 + dy} L2.6 {17.4 + dy} L0.6 {17.4 + dy} Z" fill="#7E868E"/><path d="M11 {14.2 - dy} L13.8 {14.2 - dy} L13.4 {17.4 - dy} L11.4 {17.4 - dy} Z" fill="#7E868E"/>'
            f'<ellipse cx="1.6" cy="{14.4 + dy}" rx="1.3" ry="0.4" fill="#6FB6F0"/><ellipse cx="12.4" cy="{14.4 - dy}" rx="1.3" ry="0.4" fill="#6FB6F0"/>')
person('carrier_a', '#5A8A33', skin='#C68A5E', hair='#2E1E16', legs=1, arm=(11.4, 10.4), hat='straw', extra=yoke(0.4))
person('carrier_b', '#5A8A33', skin='#C68A5E', hair='#2E1E16', legs=2, arm=(11.4, 10.2), hat='straw', extra=yoke(-0.4))
rope = lambda y: f'<path d="M12.4 0.6 L12.4 {y}" stroke="#8B6A42" stroke-width="0.5"/><path d="M11 {y} L13.8 {y} L13.4 {y + 3} L11.4 {y + 3} Z" fill="#8B5A2B"/>'
person('water_a', '#3E86D0', skin='#F0C8A4', hair='#8B5129', legs=0, arm=(12.4, 4.6), dress=True, hat='scarf', extra=rope(10))
person('water_b', '#3E86D0', skin='#F0C8A4', hair='#8B5129', legs=0, arm=(12.4, 9.6), dress=True, hat='scarf', extra=rope(5))

def dog(name, pose):
    b = f'<ellipse cx="10" cy="11.2" rx="7" ry="0.8" {SH}/>'
    legs = 'M5 8 L4 11 M7 8 L7.6 11 M13 8 L12.2 11 M15 8 L16 11' if pose == 0 else 'M5 8 L6 11 M7 8 L6.2 11 M13 8 L14 11 M15 8 L14.2 11'
    b += f'<path d="{legs}" stroke="#7A4A24" stroke-width="1.3" stroke-linecap="round"/>'
    b += '<path d="M3.6 6 Q 1 3.6 1.8 2.2" stroke="#A86A34" stroke-width="1.3" fill="none" stroke-linecap="round"/>'
    b += '<ellipse cx="9.6" cy="6.6" rx="6.4" ry="2.6" fill="#A86A34"/><ellipse cx="10" cy="7.8" rx="4" ry="1.2" fill="#E8D2B0"/>'
    b += '<circle cx="16.4" cy="4.8" r="2.6" fill="#A86A34"/><ellipse cx="18.8" cy="5.6" rx="1.6" ry="1.1" fill="#C68A4E"/><circle cx="19.9" cy="5.3" r="0.5" fill="#1E140C"/>'
    b += '<path d="M15 2.8 L14.2 5.6 L15.8 4.8 Z" fill="#7A4A24"/><circle cx="17.2" cy="4.2" r="0.45" fill="#1E140C"/><path d="M14.6 6.4 L17.4 7" stroke="#E5432F" stroke-width="0.8"/>'
    svg(name, 21, 12, b)
dog('dog_a', 0); dog('dog_b', 1)

def cow(name, graze):
    b = f'<ellipse cx="14" cy="17.4" rx="11" ry="1.1" {SH}/>'
    for x in (6, 9, 18, 21): b += f'<rect x="{x}" y="11" width="2.2" height="6.2" rx="0.6" fill="#EDE6DA"/><rect x="{x}" y="16.2" width="2.2" height="1" fill="#3A2E22"/>'
    b += '<path d="M3.6 7 Q 1.6 10 2.4 13" stroke="#EDE6DA" stroke-width="0.9" fill="none"/><circle cx="2.4" cy="13.2" r="0.8" fill="#3A2E22"/>'
    b += '<rect x="3.6" y="5" width="20" height="8" rx="3.6" fill="#F4EFE6"/>'
    b += '<path d="M7 5.2 Q 9.4 8.6 12.6 6.4 Q 13.4 9.6 10 11 Q 7 10.4 6 8 Z" fill="#3A2E22"/><path d="M16 9 Q 19 7.6 20.4 10.6 Q 18 12.6 16 11.4 Z" fill="#3A2E22"/>'
    b += '<ellipse cx="13" cy="12.6" rx="2.6" ry="1" fill="#F2B6B0"/>'
    hx, hy = (25.4, 11.6) if graze else (25.2, 5.4)
    b += f'<path d="M22 6 L{hx - 1.6} {hy - 0.6} L{hx - 1} {hy + 2.6} L22 10 Z" fill="#F4EFE6"/>'
    b += f'<rect x="{hx - 2.4}" y="{hy - 2.4}" width="5" height="5" rx="1.8" fill="#F4EFE6"/><rect x="{hx - 0.4}" y="{hy + 0.6}" width="3.4" height="2.6" rx="1.2" fill="#F2B6B0"/>'
    b += f'<circle cx="{hx}" cy="{hy - 0.6}" r="0.5" fill="#1E140C"/><path d="M{hx - 2.2} {hy - 2.4} L{hx - 3.4} {hy - 4} M{hx + 0.6} {hy - 2.4} L{hx + 1.4} {hy - 4}" stroke="#D9C9A8" stroke-width="0.8" stroke-linecap="round"/>'
    svg(name, 29, 19, b)
cow('cow_a', False); cow('cow_b', True)

def sheep(name, graze):
    b = f'<ellipse cx="9" cy="12.6" rx="7" ry="0.9" {SH}/>'
    for x in (5, 7.4, 11, 13.4): b += f'<rect x="{x}" y="8" width="1.3" height="4.4" fill="#3A2E22"/>'
    for cx, cy, r in ((5, 6.6, 2.6), (8, 5.4, 3), (11.4, 5.6, 2.9), (13.6, 7, 2.4), (8.6, 8, 2.8), (5.6, 8.4, 2.2), (12, 8.4, 2.4)):
        b += f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="#F7F5F0"/>'
    hx, hy = (17, 9.2) if graze else (16.6, 4.6)
    b += f'<ellipse cx="{hx}" cy="{hy}" rx="2" ry="1.7" fill="#3A2E22"/><ellipse cx="{hx - 1.2}" cy="{hy - 1.2}" rx="1.1" ry="0.6" transform="rotate(-30 {hx - 1.2} {hy - 1.2})" fill="#3A2E22"/><circle cx="{hx + 0.6}" cy="{hy - 0.4}" r="0.4" fill="#FFFFFF"/>'
    svg(name, 19, 13, b)
sheep('sheep_a', False); sheep('sheep_b', True)

def chicken(name, peck):
    b = f'<ellipse cx="5.4" cy="9.2" rx="3.6" ry="0.7" {SH}/><path d="M4.6 7.6 L4.2 9.2 M6 7.6 L6.4 9.2" stroke="#E0A030" stroke-width="0.6" stroke-linecap="round"/>'
    b += '<path d="M1 3.6 L2.6 5 L1.2 6.4 Z" fill="#E8E2D6"/><ellipse cx="5" cy="5.6" rx="3.6" ry="2.4" fill="#FFFFFF"/><ellipse cx="4.6" cy="5.6" rx="1.8" ry="1.1" fill="#ECE6DA"/>'
    hx, hy = (8.6, 6.6) if peck else (8, 3)
    b += f'<circle cx="{hx}" cy="{hy}" r="1.5" fill="#FFFFFF"/><path d="M{hx - 0.6} {hy - 1.4} L{hx} {hy - 2.4} L{hx + 0.6} {hy - 1.4} Z" fill="#E5432F"/>'
    b += f'<path d="M{hx + 1.2} {hy - 0.2} L{hx + 2.4} {hy + 0.3} L{hx + 1.2} {hy + 0.8} Z" fill="#F2B91E"/><circle cx="{hx + 0.4}" cy="{hy - 0.3}" r="0.3" fill="#2A1A10"/><ellipse cx="{hx + 0.6}" cy="{hy + 1.2}" rx="0.4" ry="0.6" fill="#E5432F"/>'
    svg(name, 11, 10, b)
chicken('chicken_a', False); chicken('chicken_b', True)

# ---------------------------------------------------------------- World 1's village folk (original characters)
# a big strongman doing squats (front view), two girls rolling laddoos at a sweet stall, twins playing catch, a monkey
def strongman(name, squat):
    skin, shorts = '#C68A5E', '#7A2E8E'
    d = 3 if squat else 0
    b = f'<ellipse cx="10" cy="25.2" rx="6.4" ry="1" {SH}/>'
    if squat: b += f'<path d="M7.4 {18 + d} L4.4 21.6 L5.8 24.8 M12.6 {18 + d} L15.6 21.6 L14.2 24.8" stroke="{skin}" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round" fill="none"/>'
    else: b += f'<path d="M7.6 18 L7.2 24.8 M12.4 18 L12.8 24.8" stroke="{skin}" stroke-width="2.6" stroke-linecap="round"/>'
    b += f'<path d="M5.4 24.6 L8.2 24.6 M11.8 24.6 L14.6 24.6" stroke="#4A3426" stroke-width="1.2" stroke-linecap="round"/>'   # feet
    b += f'<rect x="5.2" y="{15.2 + d}" width="9.6" height="4.4" rx="1.4" fill="{shorts}"/><rect x="5.2" y="{15.2 + d}" width="9.6" height="1.2" fill="#E8B83A"/>'
    b += f'<ellipse cx="10" cy="{11.4 + d}" rx="6" ry="5" fill="{skin}"/><ellipse cx="10" cy="{13 + d}" rx="3.6" ry="2.6" fill="#D49A6E"/>'
    b += f'<path d="M7.6 {9.6 + d} Q 10 {10.8 + d} 12.4 {9.6 + d}" stroke="#A86E46" stroke-width="0.5" fill="none"/>'
    if squat:   # arms held straight out in front
        b += f'<path d="M4.6 {10 + d} L0.9 {11 + d} M15.4 {10 + d} L19.1 {11 + d}" stroke="{skin}" stroke-width="2.3" stroke-linecap="round"/>'
    else:       # flexing both arms
        b += f'<path d="M4.6 9.6 L1.8 7.4 L2.4 3.4 M15.4 9.6 L18.2 7.4 L17.6 3.4" stroke="{skin}" stroke-width="2.3" stroke-linecap="round" stroke-linejoin="round" fill="none"/>'
        b += '<circle cx="2.4" cy="3.2" r="1.3" fill="#B87A50"/><circle cx="17.6" cy="3.2" r="1.3" fill="#B87A50"/>'
    hy = 4.6 + d
    b += f'<circle cx="10" cy="{hy}" r="3.1" fill="{skin}"/><path d="M6.9 {hy - 0.4} Q 7.4 {hy - 3.8} 10 {hy - 3.6} Q 12.8 {hy - 3.8} 13.1 {hy - 0.4} Q 10 {hy - 2.4} 6.9 {hy - 0.4} Z" fill="#1E140C"/>'
    b += f'<circle cx="8.8" cy="{hy + 0.1}" r="0.45" fill="#1E140C"/><circle cx="11.2" cy="{hy + 0.1}" r="0.45" fill="#1E140C"/>'
    b += f'<path d="M7.8 {hy + 1.5} Q 9 {hy + 0.9} 10 {hy + 1.4} Q 11 {hy + 0.9} 12.2 {hy + 1.5}" stroke="#1E140C" stroke-width="0.8" fill="none" stroke-linecap="round"/>'   # big moustache
    svg(name, 20, 26, b)
strongman('strong_a', False); strongman('strong_b', True)

def laddoo_ball(x, y): return f'<circle cx="{x}" cy="{y}" r="1.1" fill="#F2A42E"/><circle cx="{x - 0.3}" cy="{y - 0.3}" r="0.4" fill="#FFD27A"/>'
braid = '<path d="M4.4 6.4 Q 3 10 4 13.6" stroke="#1E140C" stroke-width="1.3" fill="none" stroke-linecap="round"/><circle cx="4" cy="14" r="0.8" fill="#E5432F"/>'
bun = '<circle cx="3.9" cy="4.4" r="1.7" fill="#1E140C"/><circle cx="3.6" cy="3.4" r="0.6" fill="#F7F1E7"/>'
person('laddoo1_a', '#F2B91E', skin='#D9A27A', hair='#1E140C', legs=0, arm=(11.6, 12.6), dress=True, extra=braid + laddoo_ball(12.2, 12.2))
person('laddoo1_b', '#F2B91E', skin='#D9A27A', hair='#1E140C', legs=0, arm=(12, 11.2), dress=True, extra=braid + laddoo_ball(12.6, 10.8))
person('laddoo2_a', '#2FA39A', skin='#E8B890', hair='#1E140C', legs=0, arm=(12, 11.4), dress=True, extra=bun + laddoo_ball(12.6, 11))
person('laddoo2_b', '#2FA39A', skin='#E8B890', hair='#1E140C', legs=0, arm=(11.4, 12.8), dress=True, extra=bun + laddoo_ball(12, 12.4))

def stall():
    b = f'<ellipse cx="17" cy="29.2" rx="16" ry="1.2" {SH}/>'
    b += '<rect x="2" y="7" width="1.6" height="21" fill="#7A4A24"/><rect x="30.4" y="7" width="1.6" height="21" fill="#7A4A24"/>'
    b += '<rect x="3.6" y="9" width="26.8" height="9" fill="rgba(90,50,20,0.35)"/>'          # the shady inside
    for i in range(8):                                                                       # striped awning
        b += f'<rect x="{1 + i * 4}" y="4.6" width="4" height="5" fill="{"#E96A8E" if i % 2 == 0 else "#FFF3D6"}"/>'
        b += f'<circle cx="{3 + i * 4}" cy="9.6" r="2" fill="{"#E96A8E" if i % 2 == 0 else "#FFF3D6"}"/>'
    b += '<rect x="9" y="0.4" width="16" height="4.4" rx="1" fill="#F2B91E" stroke="#B5652B" stroke-width="0.5"/>'
    b += '<text x="17" y="3.7" text-anchor="middle" font-family="Arial, Helvetica, sans-serif" font-weight="700" font-size="3.4" fill="#7A2E10">MITHAI</text>'
    b += '<rect x="1" y="17" width="32" height="2" rx="0.6" fill="#8B4A22"/><rect x="1.6" y="19" width="30.8" height="9" fill="#B5652B"/>'
    b += '<path d="M1.6 22 L32.4 22 M1.6 25 L32.4 25" stroke="#9A5426" stroke-width="0.5"/>'
    b += '<path d="M6 19.4 L6 28 M17 19.4 L17 28 M28 19.4 L28 28" stroke="#9A5426" stroke-width="0.5"/>'
    for tx in (7, 17, 27):                                                                   # three trays piled with laddoos
        b += f'<ellipse cx="{tx}" cy="16.8" rx="4.4" ry="1" fill="#D9D2C2"/>'
        for lx, ly in ((-2.2, 15.6), (0, 15.6), (2.2, 15.6), (-1.1, 13.9), (1.1, 13.9), (0, 12.2)):
            b += laddoo_ball(tx + lx, ly)
    svg('stall', 34, 30, b)
stall()

stripes = ''.join(f'<rect x="4.2" y="{9.8 + k * 1.8}" width="5.8" height="0.8" fill="#FFFFFF"/>' for k in range(3))
person('twin_a', '#E5432F', skin='#E0B08A', hair='#2E1E16', legs=0, arm=(10.6, 3.6), extra=stripes)
person('twin_b', '#E5432F', skin='#E0B08A', hair='#2E1E16', legs=1, arm=(11.8, 11), extra=stripes)
svg('ball', 4, 4, '<circle cx="2" cy="2" r="1.8" fill="#3E86D0"/><path d="M0.4 2 L3.6 2" stroke="#F2B91E" stroke-width="0.7"/>')

def monkey(name, leap):
    c, face = '#8B5A2B', '#E8C9A0'
    b = f'<ellipse cx="8" cy="12.4" rx="5" ry="0.7" {SH}/>'
    if leap:
        b += f'<path d="M3.6 7 Q 0.6 5 1.4 1.6 Q 2.4 0.4 3.2 1.8" stroke="{c}" stroke-width="0.9" fill="none" stroke-linecap="round"/>'
        b += f'<path d="M5 8 L1.8 10.4 M6.6 8.4 L3.6 11 M10.4 7.6 L14 5.4 M11.6 7.2 L15 4" stroke="{c}" stroke-width="1.2" stroke-linecap="round"/>'
        b += f'<ellipse cx="8" cy="7.2" rx="4.4" ry="2.2" fill="{c}" transform="rotate(-14 8 7.2)"/>'
        hx, hy = 12.6, 3.8
    else:
        b += f'<path d="M3 8.6 Q -0.2 7 0.8 3.4 Q 1.8 2 2.8 3.6" stroke="{c}" stroke-width="0.9" fill="none" stroke-linecap="round"/>'
        b += f'<path d="M4.6 9 L4 12 M6.6 9.4 L6.6 12 M9.6 9.4 L10 12 M11 9 L12 11.6" stroke="{c}" stroke-width="1.2" stroke-linecap="round"/>'
        b += f'<ellipse cx="7.6" cy="8.4" rx="4.4" ry="2.4" fill="{c}"/>'
        hx, hy = 12, 5.6
    b += f'<circle cx="{hx}" cy="{hy}" r="2.4" fill="{c}"/><circle cx="{hx - 1.8}" cy="{hy - 1}" r="0.9" fill="{face}"/>'
    b += f'<ellipse cx="{hx + 0.7}" cy="{hy + 0.3}" rx="1.6" ry="1.5" fill="{face}"/><circle cx="{hx + 0.9}" cy="{hy - 0.3}" r="0.35" fill="#1E140C"/>'
    b += f'<path d="M{hx + 0.4} {hy + 1} Q {hx + 1.2} {hy + 1.5} {hx + 1.9} {hy + 0.8}" stroke="#7A4A24" stroke-width="0.35" fill="none"/>'
    svg(name, 16, 13, b)
monkey('monkey_a', False); monkey('monkey_b', True)

# ---------------------------------------------------------------- the village roads and streams
def wheel(cx, cy, r, rot, rim='#3A2A1E', hub='#C9A26E', spokes=6, tyre=None):
    b = f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{tyre or rim}"/>'
    if tyre: b += f'<circle cx="{cx}" cy="{cy}" r="{r * 0.62}" fill="{hub}"/>'
    else: b += f'<circle cx="{cx}" cy="{cy}" r="{r * 0.8}" fill="none" stroke="{hub}" stroke-width="{r * 0.16}"/>'
    for k in range(spokes):
        a = math.radians(rot + k * 360 / spokes); rr = r * (0.5 if tyre else 0.8)
        b += f'<path d="M{cx} {cy} L{cx + math.cos(a) * rr:.2f} {cy + math.sin(a) * rr:.2f}" stroke="{rim if tyre else hub}" stroke-width="{r * 0.13:.2f}"/>'
    return b + f'<circle cx="{cx}" cy="{cy}" r="{r * 0.18:.2f}" fill="{rim}"/>'

def car(name, body, roof, rot):
    b = f'<ellipse cx="13" cy="13.2" rx="12" ry="0.9" {SH}/>'
    b += f'<path d="M1.4 10.6 L1.4 7.4 Q 1.6 5.8 3.4 5.6 L7 5.2 L9.6 1.8 Q 10.2 1.2 11.2 1.2 L18.2 1.2 Q 19.2 1.2 19.8 2 L22.4 5.2 L24 5.6 Q 25.4 6 25.4 7.6 L25.4 10.6 Z" fill="{body}"/>'
    b += f'<path d="M10.4 2.4 L14.2 2.4 L14.2 5.2 L8.4 5.2 Z" fill="#CFE8F4"/><path d="M15.2 2.4 L18.8 2.4 L21 5.2 L15.2 5.2 Z" fill="#CFE8F4"/>'
    b += f'<path d="M9.4 1.6 L19.6 1.6" stroke="{roof}" stroke-width="0.9" stroke-linecap="round"/>'
    b += f'<rect x="1.4" y="8.2" width="24" height="1" fill="rgba(0,0,0,0.15)"/><rect x="13.4" y="6.4" width="1.8" height="0.6" rx="0.3" fill="rgba(0,0,0,0.35)"/>'
    b += '<rect x="24.2" y="6.4" width="1.4" height="1.4" rx="0.5" fill="#FFE59A"/><rect x="1.2" y="6.6" width="1" height="1.2" rx="0.4" fill="#E5432F"/>'
    b += '<rect x="0.8" y="10" width="25.2" height="1.2" rx="0.6" fill="#5A5F66"/>'
    b += wheel(6.4, 10.8, 2.5, rot, rim='#2B2B2E', hub='#C8CDD2', spokes=4, tyre='#2B2B2E') + wheel(19.6, 10.8, 2.5, rot, rim='#2B2B2E', hub='#C8CDD2', spokes=4, tyre='#2B2B2E')
    svg(name, 26, 14, b)
car('car_a', '#E5432F', '#B8321F', 0); car('car_b', '#E5432F', '#B8321F', 45)
car('car2_a', '#3E86D0', '#2C64A0', 0); car('car2_b', '#3E86D0', '#2C64A0', 45)

def bullock(x0, y0, step, c='#EDE6DA', dark='#C9BFAE'):
    """A humped white bullock facing right, its feet at y0 + 11."""
    lg = ((2, 0.8), (4, -0.8), (11, -0.8), (13, 0.8)) if step else ((2, -0.6), (4, 0.6), (11, 0.6), (13, -0.6))
    b = ''.join(f'<path d="M{x0 + x} {y0 + 6} L{x0 + x + d} {y0 + 11}" stroke="{dark}" stroke-width="1.3" stroke-linecap="round"/>' for x, d in lg)
    b += f'<path d="M{x0 + 0.6} {y0 + 3} Q {x0 - 1.4} {y0 + 6} {x0 - 0.6} {y0 + 8.4}" stroke="{dark}" stroke-width="0.6" fill="none"/>'
    b += f'<rect x="{x0}" y="{y0 + 1.4}" width="15" height="6" rx="2.8" fill="{c}"/><ellipse cx="{x0 + 11.4}" cy="{y0 + 1}" rx="2.8" ry="2.6" fill="{c}"/><ellipse cx="{x0 + 11.8}" cy="{y0 + 0.4}" rx="1.4" ry="1.2" fill="#FFFFFF" opacity="0.5"/>'
    b += f'<path d="M{x0 + 14} {y0 + 2.4} L{x0 + 17.6} {y0 + 3.6} L{x0 + 17.2} {y0 + 6.8} L{x0 + 14} {y0 + 6} Z" fill="{c}"/>'
    b += f'<rect x="{x0 + 16.4}" y="{y0 + 5.6}" width="2.4" height="1.8" rx="0.8" fill="#E8B4A8"/><circle cx="{x0 + 16.6}" cy="{y0 + 4.2}" r="0.45" fill="#1E140C"/>'
    b += f'<path d="M{x0 + 15} {y0 + 2.8} Q {x0 + 14} {y0 + 1.4} {x0 + 14.8} {y0 + 0.2} M{x0 + 16.6} {y0 + 2.8} Q {x0 + 17.8} {y0 + 1.6} {x0 + 17.4} {y0 + 0.2}" stroke="#A8865A" stroke-width="0.8" fill="none" stroke-linecap="round"/><path d="M{x0 + 13.8} {y0 + 3.4} L{x0 + 13} {y0 + 4.6}" stroke="{dark}" stroke-width="1" stroke-linecap="round"/>'
    return b

def cart(name, step, rot):
    b = f'<ellipse cx="21" cy="21.4" rx="20" ry="1" {SH}/>'
    # the second bullock, a little behind the first
    b += f'<g opacity="0.92">{bullock(21.4, 8.8, not step, "#D9D1C3", "#B5AB9A")}</g>'
    b += '<path d="M15 14.4 L24 13" stroke="#7A4A24" stroke-width="1" stroke-linecap="round"/>'                 # the pole
    b += bullock(20, 10, step)
    b += '<path d="M33 10.2 L34.6 11.6" stroke="#6B4423" stroke-width="1.1" stroke-linecap="round"/>'           # the yoke
    # the cart: a wooden bed piled with sacks of grain, one big spoked wheel
    b += '<rect x="1" y="12.4" width="16" height="2.4" fill="#8B5A2B"/><path d="M1 12.4 L1 9 M17 12.4 L17 9" stroke="#7A4A24" stroke-width="0.9"/>'
    for sx, sy, c in ((3.2, 9, '#E8D9B0'), (7.4, 8.6, '#D9C48E'), (11.6, 9, '#E8D9B0'), (5.4, 5.8, '#D9C48E'), (9.6, 5.8, '#E8D9B0')):
        b += f'<rect x="{sx}" y="{sy}" width="4.4" height="3.8" rx="1.4" fill="{c}"/><path d="M{sx + 1} {sy + 0.8} L{sx + 3.4} {sy + 0.8}" stroke="#A88A5A" stroke-width="0.4"/>'
    b += wheel(8.4, 16.2, 5, rot, rim='#5A3A1E', hub='#A0703C', spokes=8)
    # the driver, sitting up front with a stick
    b += '<rect x="14.6" y="7.6" width="4" height="5" rx="1.6" fill="#F7F1E7"/><circle cx="16.6" cy="6" r="2" fill="#B87A50"/>'
    b += '<path d="M14.6 5.4 Q 16.6 2.6 18.6 5.2 Q 16.6 4.4 14.6 5.4 Z" fill="#E5432F"/><path d="M14.4 5 Q 16.6 3.4 18.8 5" stroke="#F2B91E" stroke-width="0.5" fill="none"/>'
    b += f'<path d="M18 9.4 L{24 if step else 23.4} {3.6 if step else 4.4}" stroke="#6B4423" stroke-width="0.6" stroke-linecap="round"/><path d="M17.2 12.4 L19.2 15" stroke="#B87A50" stroke-width="1" stroke-linecap="round"/>'
    svg(name, 42, 22, b)
cart('cart_a', False, 0); cart('cart_b', True, 22.5)

def cyclist(name, ph):
    b = f'<ellipse cx="9" cy="19.6" rx="8" ry="0.8" {SH}/>'
    b += wheel(3.6, 16, 3.3, ph * 30, rim='#2B2B2E', hub='#9AA2AA', spokes=6) + wheel(14.4, 16, 3.3, ph * 30, rim='#2B2B2E', hub='#9AA2AA', spokes=6)
    b += '<path d="M3.6 16 L7.6 11.4 L13 11.4 L14.4 16 M7.6 11.4 L9 16 L13 11.4 M13 11.4 L12.6 9.4 L14.2 9.2 M7.2 10.6 L8.4 10.6" stroke="#2F9E5A" stroke-width="0.8" fill="none" stroke-linecap="round" stroke-linejoin="round"/>'
    px, py = (9 + 1.6 * math.cos(ph * 3.14), 16 + 1.6 * math.sin(ph * 3.14))
    qx, qy = (9 - 1.6 * math.cos(ph * 3.14), 16 - 1.6 * math.sin(ph * 3.14))
    b += f'<path d="M7.8 10 L{(7.8 + qx) / 2 + 1.4:.2f} {(10 + qy) / 2 - 0.6:.2f} L{qx:.2f} {qy:.2f}" stroke="#2E4A7A" stroke-width="1.3" fill="none" stroke-linecap="round" opacity="0.8"/>'
    b += '<rect x="5.6" y="3.8" width="4.4" height="6.6" rx="1.8" transform="rotate(14 7.8 7)" fill="#F2B91E"/>'
    b += f'<path d="M7.8 10 L{(7.8 + px) / 2 + 1.6:.2f} {(10 + py) / 2 - 0.8:.2f} L{px:.2f} {py:.2f}" stroke="#3A5A8E" stroke-width="1.4" fill="none" stroke-linecap="round"/>'
    b += '<path d="M9.4 5.4 L13 8.4 L13.6 9.2" stroke="#D9A27A" stroke-width="1.1" fill="none" stroke-linecap="round"/>'
    b += '<circle cx="9.6" cy="2.6" r="2.2" fill="#D9A27A"/><path d="M7.4 2.4 Q 7.8 0 10 0.4 Q 11.6 0.8 11.8 2 Q 9.6 1.4 7.4 2.4 Z" fill="#1E140C"/><circle cx="10.8" cy="2.6" r="0.4" fill="#1E140C"/>'
    svg(name, 18, 20, b)
cyclist('cycle_a', 0); cyclist('cycle_b', 1)

def fisher(name, tug):
    """A man sitting on the bank with a rod; the line hangs down into the water in front of him (below his seat)."""
    b = f'<ellipse cx="6" cy="14.2" rx="5" ry="0.7" {SH}/>'
    tip = (19, 4.4) if not tug else (18.6, 6)
    b += f'<path d="M8.6 9 L{tip[0]} {tip[1]}" stroke="#8B5A2B" stroke-width="0.6" stroke-linecap="round"/>'
    by = 20.2 if not tug else 20.8
    b += f'<path d="M{tip[0]} {tip[1]} L{tip[0]} {by}" stroke="rgba(240,240,240,0.9)" stroke-width="0.3"/><circle cx="{tip[0]}" cy="{by}" r="0.7" fill="#E5432F"/>'
    b += '<path d="M5 13.6 L9.4 13.6 L10.4 16.6" stroke="#4A6A8E" stroke-width="1.8" fill="none" stroke-linecap="round" stroke-linejoin="round"/>'   # legs over the edge
    b += '<rect x="3" y="6.6" width="5" height="7.2" rx="2" fill="#5A8A33"/><path d="M6.4 8.4 L8.8 9.2" stroke="#C68A5E" stroke-width="1.2" stroke-linecap="round"/>'
    b += '<circle cx="5.8" cy="4.4" r="2.6" fill="#C68A5E"/><ellipse cx="5.8" cy="2.6" rx="4" ry="0.9" fill="#E6C25A"/><path d="M4 2.6 Q 5.8 -0.4 7.6 2.6 Z" fill="#D9B04A"/>'
    b += '<circle cx="7.2" cy="4.4" r="0.4" fill="#2A1A10"/>'
    b += '<path d="M0.6 13.4 L3.4 13.4 L3 15 L1 15 Z" fill="#8B6A42"/>'                                            # the bait tin
    svg(name, 20, 22, b)
fisher('fisher_a', False); fisher('fisher_b', True)

def washer(name, up):
    """A woman kneeling at the water's edge, beating the washing on a flat stone."""
    b = f'<ellipse cx="8" cy="15.4" rx="7" ry="0.8" {SH}/>'
    b += '<ellipse cx="13.2" cy="14.4" rx="4.4" ry="1.4" fill="#9AA2AA"/><ellipse cx="13" cy="13.8" rx="3.8" ry="0.9" fill="#B5BCC3"/>'   # the stone
    b += '<path d="M2.6 14.6 L8.4 14.6 L8 11.6 L4 11.6 Z" fill="#C0503A"/>'                                       # kneeling
    b += '<path d="M4 6.4 L7.6 6.4 L8.6 12.2 L3.4 12.2 Z" fill="#E96A8E"/>'
    if up:
        b += '<path d="M6.8 7.4 L9.4 3.8" stroke="#D9A27A" stroke-width="1.2" stroke-linecap="round"/>'
        b += '<path d="M9 3.6 Q 12.4 1.6 14.6 4.6 Q 12.4 4 10 5.2 Z" fill="#3E86D0"/>'
    else:
        b += '<path d="M6.8 7.4 L11.2 11.4" stroke="#D9A27A" stroke-width="1.2" stroke-linecap="round"/>'
        b += '<path d="M10.6 11.6 Q 13.4 12 16.2 13.2 L 11 13.4 Z" fill="#3E86D0"/>'
        b += '<circle cx="16.8" cy="11" r="0.5" fill="#BFE3F2"/><circle cx="17.8" cy="12.4" r="0.4" fill="#BFE3F2"/><circle cx="9.8" cy="12" r="0.4" fill="#BFE3F2"/>'
    b += '<circle cx="5.8" cy="4" r="2.4" fill="#D9A27A"/><path d="M3.4 4.4 Q 3.2 1.4 5.8 1.4 Q 8.2 1.4 8.4 3.6 Q 6.6 2.6 5 3.4 Q 4.2 4.4 4 6 Z" fill="#1E140C"/>'
    b += '<path d="M3.2 4 Q 3.6 1 5.8 1 Q 8.4 1 8.6 3.6 L 8.6 2.6 Q 5.8 0 3.2 3 Z" fill="#F2B91E"/><circle cx="7.2" cy="4" r="0.4" fill="#1E140C"/>'
    b += '<path d="M0.8 15 L3 11.6 L4.2 15 Z" fill="#B5823E"/>'                                                     # a basket of washing
    svg(name, 18, 16, b)
washer('washer_a', True); washer('washer_b', False)

# ---------------------------------------------------------------- folk of the fifteen places
# pickers with baskets, cafe guests, office workers, umbrellas in the rain, net menders, skaters, a band, astronomers,
# guards, porters, sailors, robots (the automaton arcade), a balloon seller...
bask = lambda y: f'<path d="M8.6 {y} L12.8 {y} L12.2 {y + 3.4} L9.2 {y + 3.4} Z" fill="#B5823E"/><path d="M9.2 {y} Q 10.7 {y - 2.4} 12.2 {y}" stroke="#8B5A2B" stroke-width="0.5" fill="none"/>'
person('picker_a', '#C9A24A', skin='#C68A5E', hair='#1E140C', legs=0, arm=(11.2, 8.4), dress=True, hat='scarf', extra=bask(13) + '<circle cx="10" cy="13.2" r="0.6" fill="#D8342A"/><circle cx="11.2" cy="12.9" r="0.6" fill="#D8342A"/>')
person('picker_b', '#C9A24A', skin='#C68A5E', hair='#1E140C', legs=0, arm=(10.4, 12.6), dress=True, hat='scarf', extra=bask(13) + '<circle cx="10" cy="13.2" r="0.6" fill="#D8342A"/><circle cx="11.6" cy="12.8" r="0.6" fill="#D8342A"/>')

def sitter(name, sip, shirt='#3E86D0'):
    """Someone sitting on a stool (a cafe guest, a bench sitter), lifting a cup now and then."""
    b = f'<ellipse cx="7" cy="17.4" rx="4.6" ry="0.8" {SH}/><rect x="4.6" y="13" width="5" height="1.2" fill="#8B5A2B"/><path d="M5.4 14.2 L5 17.2 M9.2 14.2 L9.6 17.2" stroke="#6B4423" stroke-width="0.7"/>'
    b += '<path d="M6.6 12.6 L10.6 12.6 L10.8 16.8" stroke="#4A3426" stroke-width="1.7" fill="none" stroke-linecap="round" stroke-linejoin="round"/>'
    b += f'<rect x="4.4" y="5.6" width="5.2" height="7.4" rx="2" fill="{shirt}"/>'
    b += f'<path d="M7.4 8 L{10 if sip else 10.6} {5.8 if sip else 10}" stroke="#E0B08A" stroke-width="1.3" stroke-linecap="round"/>'
    b += f'<rect x="{9.4 if sip else 10.2}" y="{4.4 if sip else 9.2}" width="1.8" height="1.8" rx="0.4" fill="#F7F1E7"/>'
    b += '<circle cx="7.2" cy="3.2" r="2.6" fill="#E0B08A"/><path d="M4.6 3.2 Q 4.8 0.4 7.2 0.6 Q 9.6 0.8 9.8 2.6 Q 7.6 1.8 4.6 3.2 Z" fill="#3A2416"/><circle cx="8.6" cy="3.2" r="0.4" fill="#1E140C"/>'
    svg(name, 14, 18, b)
sitter('sitter_a', False); sitter('sitter_b', True)

brief = '<rect x="10.2" y="14.6" width="3.6" height="2.8" rx="0.5" fill="#5A3A1E"/><path d="M11.2 14.6 L11.2 14 L12.8 14 L12.8 14.6" stroke="#3A2416" stroke-width="0.4" fill="none"/>'
tie = '<path d="M7.2 9.4 L6.8 12 L7.4 12.8 L7.9 12 L7.6 9.4 Z" fill="#C0503A"/>'
person('suit_a', '#3A4A5E', skin='#E8C09A', hair='#2E1E16', legs=1, arm=(11.6, 15.4), extra=tie + brief)
person('suit_b', '#3A4A5E', skin='#E8C09A', hair='#2E1E16', legs=2, arm=(11.6, 15.2), extra=tie + brief)
umb = lambda c: f'<path d="M7.6 10.4 L8.4 -1.6" stroke="#3A2416" stroke-width="0.5"/><path d="M1.6 0.4 Q 8 -5.4 14.4 0.4 Q 12.8 -0.6 11.2 0.4 Q 9.6 -0.6 8 0.4 Q 6.4 -0.6 4.8 0.4 Q 3.2 -0.6 1.6 0.4 Z" fill="{c}" transform="translate(0 2.6)"/>'
person('umbrella_a', '#E96A8E', skin='#E8C09A', hair='#3A2416', legs=1, arm=(8.4, 10.6), dress=True, extra=umb('#F2B91E'))
person('umbrella_b', '#E96A8E', skin='#E8C09A', hair='#3A2416', legs=2, arm=(8.4, 10.6), dress=True, extra=umb('#F2B91E'))
def pigeon(name, peck):
    b = f'<ellipse cx="5" cy="8.4" rx="3.4" ry="0.6" {SH}/><path d="M4.4 6.8 L4.2 8.4 M5.6 6.8 L5.8 8.4" stroke="#D96A6A" stroke-width="0.5"/>'
    b += '<path d="M1 3.8 L2.6 5.2 L0.8 6 Z" fill="#6E7680"/><ellipse cx="4.8" cy="5.4" rx="3.4" ry="2" fill="#9AA2AA"/><ellipse cx="4.4" cy="5.2" rx="1.8" ry="1" fill="#7E868E"/>'
    hx, hy = (8, 6.2) if peck else (7.6, 2.8)
    b += f'<circle cx="{hx}" cy="{hy}" r="1.3" fill="#6E7680"/><path d="M{hx - 0.6} {hy + 0.8} L{hx + 0.4} {hy + 2}" stroke="#5FA88A" stroke-width="0.9"/><path d="M{hx + 1.1} {hy} L{hx + 2.1} {hy + 0.4} L{hx + 1.1} {hy + 0.7} Z" fill="#3A3A3A"/><circle cx="{hx + 0.3}" cy="{hy - 0.3}" r="0.3" fill="#E5803A"/>'
    svg(name, 10, 9, b)
pigeon('pigeon_a', False); pigeon('pigeon_b', True)

def netmender(name, pull):
    """Sitting cross-legged on the sand, mending a net spread over the knees."""
    b = f'<ellipse cx="8" cy="15.2" rx="7" ry="0.8" {SH}/>'
    b += '<path d="M3 13.6 Q 8 11.6 14.6 14.4" stroke="#4A6A8E" stroke-width="2.2" fill="none" stroke-linecap="round"/>'
    b += '<path d="M7 12 L16.6 12 L17.8 15 L8 15 Z" fill="none" stroke="#5E7A6A" stroke-width="0.4"/>' + ''.join(f'<path d="M{8 + k * 1.6} 12 L{8.6 + k * 1.6} 15" stroke="#5E7A6A" stroke-width="0.35"/>' for k in range(6)) + '<path d="M7.6 13.5 L17.2 13.5" stroke="#5E7A6A" stroke-width="0.35"/>'
    b += '<rect x="4.4" y="5.8" width="5.4" height="7" rx="2" fill="#E2B23A"/>'
    b += f'<path d="M7.6 8 L{12 if pull else 11} {11.6 if pull else 12.4}" stroke="#C68A5E" stroke-width="1.2" stroke-linecap="round"/><path d="M{12 if pull else 11} {11.6 if pull else 12.4} L{13 if pull else 11.6} {8.6 if pull else 12}" stroke="#E8E2D6" stroke-width="0.3"/>'
    b += '<circle cx="7.2" cy="3.4" r="2.6" fill="#C68A5E"/><ellipse cx="7.2" cy="1.6" rx="3.8" ry="0.8" fill="#E6C25A"/><path d="M5.4 1.6 Q 7.2 -1.2 9 1.6 Z" fill="#D9B04A"/><circle cx="8.6" cy="3.4" r="0.4" fill="#1E140C"/>'
    svg(name, 18, 16, b)
netmender('netmender_a', False); netmender('netmender_b', True)
fishes = lambda dy: f'<path d="M10.4 12 L10.4 {14.6 + dy}" stroke="#8B6A42" stroke-width="0.4"/>' + ''.join(f'<ellipse cx="{10.4 + o}" cy="{15.6 + dy + abs(o) * 0.4}" rx="0.7" ry="1.6" fill="#9AA8B2"/>' for o in (-1, 0, 1))
person('fishman_a', '#2FA39A', skin='#C68A5E', hair='#1E140C', legs=1, arm=(10.4, 12), hat='straw', extra=fishes(0))
person('fishman_b', '#2FA39A', skin='#C68A5E', hair='#1E140C', legs=2, arm=(10.4, 12.2), hat='straw', extra=fishes(0.3))

def skater(name, glide):
    b = f'<ellipse cx="7" cy="23.2" rx="4.6" ry="0.7" {SH}/>'
    lp = 'M6 15.4 L3.6 21.6 M8 15.4 L10.6 21.4' if glide else 'M6.2 15.4 L5.6 22.2 M7.8 15.4 L11.8 19.6'
    b += f'<path d="{lp}" stroke="#2E4A7A" stroke-width="1.8" stroke-linecap="round"/>'
    b += '<path d="M2.4 22.6 L5.2 22.6 M9.4 22.4 L12.2 22.2" stroke="#C8CDD2" stroke-width="0.7"/>' if glide else '<path d="M4.2 23 L7 23 M10.6 20.2 L13.2 19.2" stroke="#C8CDD2" stroke-width="0.7"/>'
    b += '<rect x="4.2" y="8.6" width="5.8" height="7.6" rx="2.2" fill="#C0503A"/><path d="M4 9.6 L10.2 9.6" stroke="#F7F1E7" stroke-width="1.2"/>'
    b += f'<path d="M5 10.6 L{1.2 if glide else 2.4} {12.4 if glide else 8}" stroke="#C0503A" stroke-width="1.4" stroke-linecap="round"/><path d="M9.4 10.6 L{13 if glide else 12} {12.6 if glide else 14}" stroke="#C0503A" stroke-width="1.4" stroke-linecap="round"/>'
    b += '<circle cx="7.4" cy="5.6" r="3.2" fill="#F2C8A0"/><path d="M4.2 5.6 Q 4 1.6 7.4 1.6 Q 10.8 1.6 10.6 5 Z" fill="#3E86D0"/><circle cx="7.4" cy="1.2" r="1.1" fill="#F7F1E7"/><circle cx="9.2" cy="5.8" r="0.5" fill="#1E140C"/>'
    b += '<path d="M5.4 8.4 L4 13.4" stroke="#F2B91E" stroke-width="1.2" stroke-linecap="round"/>'
    svg(name, 14, 24, b)
skater('skater_a', True); skater('skater_b', False)

def drummer(name, hit):
    b = f'<ellipse cx="9" cy="23.2" rx="7" ry="0.8" {SH}/>'
    b += '<path d="M6 16 L5.8 22.6 M8.2 16 L8.4 22.6" stroke="#4A3426" stroke-width="1.9" stroke-linecap="round"/>'
    b += '<rect x="4.2" y="9.2" width="5.8" height="8" rx="2.2" fill="#8E5BBF"/>'
    b += '<ellipse cx="12.4" cy="17.4" rx="4" ry="1.3" fill="#E8E2D6"/><rect x="8.4" y="17.4" width="8" height="4.6" fill="#E5432F"/><path d="M8.4 18.4 L16.4 21 M8.4 21 L16.4 18.4" stroke="#F2B91E" stroke-width="0.5"/><ellipse cx="12.4" cy="22" rx="4" ry="1" fill="#C0503A"/>'
    b += f'<path d="M7.6 10.6 L{10.4 if hit else 11.2} {15.4 if hit else 11.4}" stroke="#D9A27A" stroke-width="1.5" stroke-linecap="round"/><path d="M{10.4 if hit else 11.2} {15.4 if hit else 11.4} L{13 if hit else 14.6} {16.6 if hit else 8.6}" stroke="#E8D2A0" stroke-width="0.6"/>'
    b += '<circle cx="7.4" cy="5.8" r="3.3" fill="#D9A27A"/><path d="M4.1 6 Q 4 2 7.4 2.2 Q 10.4 2.2 10.6 4.6 Q 8.4 3.6 6.8 4.6 Q 5.6 5.8 5.4 7.4 Z" fill="#1E140C"/><circle cx="9.3" cy="5.7" r="0.55" fill="#2A1A10"/>'
    svg(name, 18, 24, b)
drummer('drummer_a', False); drummer('drummer_b', True)
guitar = lambda s: f'<ellipse cx="9" cy="14.6" rx="2.6" ry="2" fill="#B5652B" transform="rotate(-25 9 14.6)"/><circle cx="9" cy="14.6" r="0.6" fill="#3A2416"/><path d="M10.4 13.4 L15 9.6" stroke="#7A4A24" stroke-width="0.9"/><path d="M8 14 L{9.6 + s} {15.8 - s}" stroke="#D9A27A" stroke-width="1.2" stroke-linecap="round"/>'
person('guitar_a', '#2FA39A', skin='#E8C09A', hair='#8B5129', legs=0, arm=(13.4, 10.6), hat='cap', extra=guitar(0))
person('guitar_b', '#2FA39A', skin='#E8C09A', hair='#8B5129', legs=1, arm=(13.6, 11), hat='cap', extra=guitar(0.8))
mic = '<path d="M11.4 8.2 L11.4 22.8" stroke="#3A3F46" stroke-width="0.5"/><circle cx="11.4" cy="8" r="0.8" fill="#3A3F46"/>'
person('singer_a', '#F2B91E', skin='#D9A27A', hair='#1E140C', legs=0, arm=(10.6, 8.8), dress=True, extra=mic)
person('singer_b', '#F2B91E', skin='#D9A27A', hair='#1E140C', legs=0, arm=(12.4, 3.4), dress=True, extra=mic + '<circle cx="9.6" cy="7.6" r="0.6" fill="#7A2E10"/>')
person('dancer_a', '#E96A8E', skin='#E8C09A', hair='#3A2416', legs=1, arm=(11.6, 3.4), dress=True)
person('dancer_b', '#E96A8E', skin='#E8C09A', hair='#3A2416', legs=2, arm=(3.2, 4.2), dress=True)
person('gazer_a', '#6E6A86', skin='#E8C09A', hair='#2E1E16', legs=0, arm=(10.4, 14.4))
person('gazer_b', '#6E6A86', skin='#E8C09A', hair='#2E1E16', legs=0, arm=(12.8, 1.6))

def astro(name, look):
    """An astronomer at a brass telescope on a tripod."""
    b = f'<ellipse cx="9" cy="23.2" rx="8" ry="0.8" {SH}/>'
    b += '<path d="M14 14 L11.4 22.8 M14 14 L14.4 22.8 M14 14 L17 22.8" stroke="#6B4423" stroke-width="0.6"/>'
    b += '<path d="M10.6 14.6 L17.6 7.6" stroke="#C9A24A" stroke-width="2" stroke-linecap="round"/><path d="M16.8 8.4 L18.2 7" stroke="#9A7A3A" stroke-width="2.4"/>'
    b += '<path d="M5 16 L4.8 22.6 M7.2 16 L7.4 22.6" stroke="#4A3426" stroke-width="1.9" stroke-linecap="round"/>'
    b += '<path d="M3.4 9.2 L8.8 9.2 L9.6 17.6 L2.6 17.6 Z" fill="#3E4A7A"/><circle cx="5" cy="12" r="0.4" fill="#F2B91E"/><circle cx="7" cy="14.6" r="0.4" fill="#F2B91E"/>'
    hx = 7.2 if look else 6.4
    b += f'<path d="M7.4 10.8 L{10.6} {12.8}" stroke="#E8C09A" stroke-width="1.4" stroke-linecap="round"/>'
    b += f'<circle cx="{hx}" cy="{6.4 if look else 5.8}" r="3" fill="#E8C09A"/><path d="M{hx - 3} {6} Q {hx} {-0.6} {hx + 3} {6} Z" fill="#3E4A7A"/><circle cx="{hx}" cy="{1.2}" r="0.8" fill="#F2B91E"/>'
    b += f'<path d="M{hx - 2.2} {7.6 if look else 7.2} Q {hx} {11} {hx + 2.2} {7.6 if look else 7.2} Z" fill="#E9E6E0"/>'   # a white beard
    svg(name, 19, 24, b)
astro('astro_a', False); astro('astro_b', True)

halberd = lambda y: f'<path d="M11.6 {y} L11.6 22.8" stroke="#6B4423" stroke-width="0.7"/><path d="M11.6 {y} L13.8 {y + 1.8} L11.6 {y + 3}" fill="#9AA2AA"/><path d="M10.6 {y + 0.4} L11.6 {y - 1.6} L12.6 {y + 0.4} Z" fill="#9AA2AA"/>'
plume = '<path d="M5 2.4 Q 7.4 -0.4 9.8 2.4 Z" fill="#3E4A7A"/><path d="M7.4 1 Q 6 -1.6 8.6 -2.4" stroke="#E5432F" stroke-width="1" fill="none"/>'
person('guard_a', '#8E3A2A', skin='#E8C09A', hair='#3A2416', legs=0, arm=(11.6, 12.4), extra=halberd(2.6) + '<path d="M4.2 13 L10 13" stroke="#F2B91E" stroke-width="1"/>' + plume)
person('guard_b', '#8E3A2A', skin='#E8C09A', hair='#3A2416', legs=0, arm=(11.6, 11.6), extra=halberd(1.8) + '<path d="M4.2 13 L10 13" stroke="#F2B91E" stroke-width="1"/>' + plume)
case = lambda dy: f'<rect x="9.8" y="{14 + dy}" width="4.4" height="3.6" rx="0.6" fill="#8E3A2A"/><path d="M10.8 {14 + dy} L10.8 {13.2 + dy} L13.2 {13.2 + dy} L13.2 {14 + dy}" stroke="#3A2416" stroke-width="0.4" fill="none"/>'
person('porter_a', '#3E4A7A', skin='#C68A5E', hair='#1E140C', legs=1, arm=(11.6, 13.8), hat='cap', extra=case(0))
person('porter_b', '#3E4A7A', skin='#C68A5E', hair='#1E140C', legs=2, arm=(11.6, 14), hat='cap', extra=case(0.3))
stripes2 = ''.join(f'<rect x="4.2" y="{9.8 + k * 1.8}" width="5.8" height="0.8" fill="#3E4A7A"/>' for k in range(3))
sailcap = '<path d="M4.2 4.2 Q 7.4 1.4 10.6 4.2 Z" fill="#F7F1E7"/><rect x="4" y="3.8" width="6.8" height="0.8" fill="#3E4A7A"/>'
person('sailor_a', '#F7F1E7', skin='#E8C09A', hair='#3A2416', legs=1, arm=(9.4, 15.4), extra=stripes2 + sailcap)
person('sailor_b', '#F7F1E7', skin='#E8C09A', hair='#3A2416', legs=2, arm=(6.2, 15.6), extra=stripes2 + sailcap)

def robot(name, step):
    """A clockwork automaton of the arcade: a tin body with a key in its back and a little antenna."""
    b = f'<ellipse cx="7" cy="23.2" rx="4.6" ry="0.8" {SH}/>'
    lp = 'M5.6 16.6 L4.6 22.6 M8.4 16.6 L9.6 22.6' if step else 'M5.6 16.6 L6.4 22.6 M8.4 16.6 L7.8 22.6'
    b += f'<path d="{lp}" stroke="#7E868E" stroke-width="1.8" stroke-linecap="square"/>'
    b += '<rect x="3.4" y="8.6" width="7.4" height="8.4" rx="1" fill="#B8BEC4"/><rect x="5" y="10.4" width="4.2" height="2.8" rx="0.6" fill="#3E86D0"/><circle cx="6" cy="15" r="0.6" fill="#E5432F"/><circle cx="8" cy="15" r="0.6" fill="#F2B91E"/>'
    b += '<path d="M1.6 12.8 L3.2 11.6 M1.2 11.8 L1.8 12.8" stroke="#C9A24A" stroke-width="0.9"/>'   # the winding key
    b += f'<path d="M10.8 10 L{12.6 if step else 13} {13.4 if step else 11.4}" stroke="#9AA2AA" stroke-width="1.4"/>'
    b += '<rect x="4" y="2.8" width="6.4" height="5.4" rx="1.2" fill="#C8CDD2"/><circle cx="6" cy="5.4" r="0.8" fill="#2B2B2E"/><circle cx="8.6" cy="5.4" r="0.8" fill="#2B2B2E"/><path d="M5.8 7.2 L8.8 7.2" stroke="#2B2B2E" stroke-width="0.4"/>'
    b += '<path d="M7.2 2.8 L7.2 0.8" stroke="#7E868E" stroke-width="0.5"/><circle cx="7.2" cy="0.7" r="0.6" fill="#E5432F"/>'
    svg(name, 14, 24, b)
robot('robot_a', False); robot('robot_b', True)
balloons = lambda dx: ''.join(f'<path d="M10.6 11.6 L{10 + o * 2.6 + dx} {3.6 - abs(o)}" stroke="#E8E2D6" stroke-width="0.25"/><ellipse cx="{10 + o * 2.6 + dx}" cy="{2 - abs(o)}" rx="1.6" ry="2" fill="{c}"/>' for o, c in ((-1, '#E5432F'), (0, '#3E86D0'), (1, '#F2B91E')))
def balloonman(name, sway):
    b = f'<ellipse cx="7" cy="23.2" rx="4.6" ry="0.9" {SH}/>'
    b += '<path d="M6 16 L5.8 22.6 M8.2 16 L8.4 22.6" stroke="#4A3426" stroke-width="1.9" stroke-linecap="round"/>'
    b += '<rect x="4.2" y="9.2" width="5.8" height="8" rx="2.2" fill="#5EA243"/><path d="M7.6 10.6 L10.6 11.6" stroke="#E8C09A" stroke-width="1.5" stroke-linecap="round"/>'
    b += '<circle cx="7.4" cy="5.8" r="3.3" fill="#E8C09A"/><path d="M4 4.6 L10.8 4.6 L10 2.6 Q 7.4 0.6 4.8 2.6 Z" fill="#E5432F"/><circle cx="9.3" cy="5.9" r="0.55" fill="#2A1A10"/><circle cx="10.4" cy="7" r="0.7" fill="#E5803A"/>'
    svg(name, 16, 24, '<g transform="translate(0 0)">' + b + '</g>' + f'<g transform="translate(0 3)">{balloons(sway)}</g>')
balloonman('balloonman_a', 0); balloonman('balloonman_b', 0.8)

def cat(name, sit):
    b = f'<ellipse cx="6" cy="9.2" rx="4.4" ry="0.6" {SH}/>'
    if sit:
        b += '<path d="M2 8.4 Q 0 6 1.6 4" stroke="#E5A23A" stroke-width="0.9" fill="none" stroke-linecap="round"/><ellipse cx="5" cy="6.6" rx="3" ry="2.6" fill="#E5A23A"/>'
        hx, hy = 7.4, 3.4
    else:
        b += '<path d="M3 5 Q 0.6 3 1.4 1.4" stroke="#E5A23A" stroke-width="0.9" fill="none" stroke-linecap="round"/><path d="M3.6 6.4 L3.2 9 M5 6.4 L5.4 9 M8 6.4 L7.6 9 M9 6.4 L9.4 9" stroke="#C9822A" stroke-width="0.9" stroke-linecap="round"/><ellipse cx="6.2" cy="5.6" rx="3.6" ry="1.8" fill="#E5A23A"/>'
        hx, hy = 9.6, 4
    b += f'<circle cx="{hx}" cy="{hy}" r="1.9" fill="#E5A23A"/><path d="M{hx - 1.6} {hy - 1} L{hx - 1.2} {hy - 2.8} L{hx - 0.2} {hy - 1.6} Z M{hx + 0.2} {hy - 1.6} L{hx + 1.2} {hy - 2.8} L{hx + 1.6} {hy - 1} Z" fill="#E5A23A"/>'
    b += f'<circle cx="{hx + 0.7}" cy="{hy - 0.2}" r="0.3" fill="#1E140C"/><path d="M{hx - 3.6} {hy + 2.4} L{hx - 3.6} {hy + 2.4}" stroke="#C9822A"/>'
    svg(name, 12, 10, b)
cat('cat_a', True); cat('cat_b', False)

def camel(name, step):
    b = f'<ellipse cx="14" cy="21.4" rx="11" ry="1" {SH}/>'
    lg = ((6, -1), (9, 1), (17, 1), (20, -1)) if step else ((6, 1), (9, -1), (17, -1), (20, 1))
    b += ''.join(f'<path d="M{x} 12 L{x + d} 21" stroke="#B88A4E" stroke-width="1.6" stroke-linecap="round"/>' for x, d in lg)
    b += '<path d="M4.4 8 Q 2 11 3 14" stroke="#B88A4E" stroke-width="0.7" fill="none"/>'
    b += '<path d="M4 12.6 Q 4 7.6 8 8 Q 10 3 13 7.4 Q 16 2.6 19 8 Q 22.4 8.6 22.6 12.6 Z" fill="#D9A866"/>'
    b += '<path d="M8.4 7.4 L13.6 7.2 L13.8 10 L8.4 10.2 Z" fill="#C0503A"/><path d="M8.6 8.6 L13.6 8.4" stroke="#F2B91E" stroke-width="0.5"/>'   # a saddle blanket
    b += '<path d="M21.4 10.4 Q 24 7 23.8 3.6 L26.2 3.2 Q 27.8 3.6 27.6 5 L25.4 5.6 Q 25.4 9 22.6 12.2 Z" fill="#D9A866"/>'
    b += '<circle cx="25.6" cy="3.9" r="0.45" fill="#1E140C"/><path d="M24.4 2.6 L24.2 1.6" stroke="#B88A4E" stroke-width="0.7"/>'
    svg(name, 28, 22, b)
camel('camel_a', False); camel('camel_b', True)

# gulls over the harbour and the fishing village
def gull(name, up):
    w = 'M1 6 Q 4 1 8 5 Q 12 1 15 6' if up else 'M1 3 Q 4 7 8 5 Q 12 7 15 3'
    svg(name, 16, 8, f'<path d="{w}" stroke="#F7F8FA" stroke-width="1.6" fill="none" stroke-linecap="round"/><path d="{w}" stroke="#9AA2AA" stroke-width="0.5" fill="none" transform="translate(0 0.9)"/><ellipse cx="8" cy="5.2" rx="1.8" ry="1" fill="#FFFFFF"/><path d="M9.6 5 L11 5.4 L9.6 5.8 Z" fill="#F2B91E"/>')
gull('gull_up', True); gull('gull_down', False)

# ---------------------------------------------------------------- moving parts of the landmarks
def blades():
    """The windmill's four sails (front view), turned by the game round the centre."""
    b = ''
    for k in range(4):
        b += f'<g transform="rotate({k * 90} 26 26)"><path d="M26 26 L26 2" stroke="#6B4423" stroke-width="1.4"/><path d="M26.8 4 L33 5 L32.6 22 L26.8 22 Z" fill="#F3E3C3" stroke="#8B5A2B" stroke-width="0.6"/>'
        b += ''.join(f'<path d="M26.8 {6 + i * 4} L32.8 {6.4 + i * 4}" stroke="#B5823E" stroke-width="0.4"/>' for i in range(4)) + '</g>'
    b += '<circle cx="26" cy="26" r="2.4" fill="#5A3A1E"/><circle cx="26" cy="26" r="1" fill="#C9A24A"/>'
    svg('blades', 52, 52, b)
blades()
def ferris():
    """The Ferris wheel (front view): rim, spokes and eight gondolas; the game turns the wheel."""
    cols = ['#E5432F', '#F2B91E', '#3E86D0', '#5EA243', '#E96A8E', '#8E5BBF', '#2FA39A', '#E5803A']
    b = '<circle cx="28" cy="28" r="22" fill="none" stroke="#C8CDD2" stroke-width="1.6"/><circle cx="28" cy="28" r="19" fill="none" stroke="#E8E2D6" stroke-width="0.6"/>'
    for k in range(8):
        a = math.radians(k * 45)
        b += f'<path d="M28 28 L{28 + math.cos(a) * 22:.2f} {28 + math.sin(a) * 22:.2f}" stroke="#C8CDD2" stroke-width="0.8"/>'
        b += f'<circle cx="{28 + math.cos(a) * 22:.2f}" cy="{28 + math.sin(a) * 22:.2f}" r="2.6" fill="{cols[k]}" stroke="#7E868E" stroke-width="0.4"/>'
    for k in range(16):
        a = math.radians(k * 22.5 + 11)
        b += f'<circle cx="{28 + math.cos(a) * 22:.2f}" cy="{28 + math.sin(a) * 22:.2f}" r="0.6" fill="#FFE59A"/>'
    b += '<circle cx="28" cy="28" r="2.6" fill="#5A6470"/>'
    svg('ferris', 56, 56, b)
ferris()
svg('beam', 60, 16, '<defs><linearGradient id="g" x1="0" x2="1"><stop offset="0" stop-color="#FFF6C8" stop-opacity="0.9"/><stop offset="1" stop-color="#FFF6C8" stop-opacity="0"/></linearGradient></defs><path d="M0 7 L60 0 L60 16 L0 9 Z" fill="url(#g)"/>')
def flame(name, k):
    t = [(5, 0.6, 2.6, 4), (4.6, 1.4, 3, 3.6)][k]
    b = f'<path d="M{t[0]} {t[1]} Q {t[0] + 4.4} 6 {t[0] + 2.2} 10 Q {t[0]} 11.4 {t[0] - 2.4} 10 Q {t[0] - 4} 6 {t[0]} {t[1]} Z" fill="#F2A42E"/>'
    b += f'<path d="M{t[0]} {t[2] + 1} Q {t[0] + 2.4} 7 {t[0] + 1} 10 Q {t[0]} 10.6 {t[0] - 1.2} 10 Q {t[0] - 2.2} 7 {t[0]} {t[2] + 1} Z" fill="#FFE07A"/>'
    svg(name, 10, 11, b)
flame('flame_a', 0); flame('flame_b', 1)
svg('note_a', 6, 8, '<path d="M4.4 0.6 L4.4 6" stroke="#3A2416" stroke-width="0.7"/><ellipse cx="3" cy="6.2" rx="1.8" ry="1.3" fill="#3A2416"/><path d="M4.4 0.6 Q 6 1.6 5.6 3.4" stroke="#3A2416" stroke-width="0.7" fill="none"/>')
svg('note_b', 8, 8, '<path d="M2.4 1.4 L2.4 6.4 M6.6 0.6 L6.6 5.6" stroke="#8E3A2A" stroke-width="0.7"/><path d="M2.4 1.4 L6.6 0.6 L6.6 1.8 L2.4 2.6 Z" fill="#8E3A2A"/><ellipse cx="1.4" cy="6.6" rx="1.3" ry="1" fill="#8E3A2A"/><ellipse cx="5.6" cy="5.8" rx="1.3" ry="1" fill="#8E3A2A"/>')

def train(name, rot):
    """A little steam engine pulling two carriages, facing right."""
    b = f'<ellipse cx="40" cy="17.4" rx="39" ry="0.9" {SH}/>'
    for cx, col in ((2, '#3E86D0'), (26, '#2FA39A')):
        b += f'<rect x="{cx}" y="4.4" width="22" height="9" rx="1.4" fill="{col}"/><rect x="{cx - 0.6}" y="3.4" width="23.2" height="1.6" rx="0.6" fill="#3A3F46"/>'
        b += ''.join(f'<rect x="{cx + 2 + k * 5}" y="6.2" width="3.4" height="3.2" rx="0.4" fill="#FFE59A"/>' for k in range(4))
        b += f'<rect x="{cx}" y="12" width="22" height="1" fill="rgba(0,0,0,0.25)"/>'
        b += wheel(cx + 5, 15, 2.2, rot, rim='#2B2B2E', hub='#9AA2AA', spokes=4, tyre='#2B2B2E') + wheel(cx + 17, 15, 2.2, rot, rim='#2B2B2E', hub='#9AA2AA', spokes=4, tyre='#2B2B2E')
        b += f'<path d="M{cx + 22} 11 L{cx + 24} 11" stroke="#3A3F46" stroke-width="0.9"/>'
    e = 50
    b += f'<rect x="{e}" y="2" width="9" height="11.4" rx="1" fill="#C0503A"/><rect x="{e + 1.4}" y="3.6" width="5" height="4" rx="0.6" fill="#FFE59A"/><rect x="{e - 0.8}" y="1" width="10.6" height="1.6" rx="0.6" fill="#2B2B2E"/>'
    b += f'<rect x="{e + 8.6}" y="5.8" width="17" height="7.6" rx="3.6" fill="#2E2E30"/><rect x="{e + 12}" y="5.4" width="1.2" height="8" fill="#C9A24A"/><rect x="{e + 18}" y="5.4" width="1.2" height="8" fill="#C9A24A"/>'
    b += f'<rect x="{e + 20}" y="0.6" width="3" height="5.6" fill="#2B2B2E"/><rect x="{e + 19.4}" y="0" width="4.2" height="1.2" fill="#3A3F46"/>'
    b += f'<circle cx="{e + 25.4}" cy="9.6" r="1.4" fill="#FFE59A"/><path d="M{e + 24} 13.4 L{e + 28.6} 16.6 L{e + 24} 16.6 Z" fill="#C0503A"/>'
    b += wheel(e + 4, 14.2, 3, rot, rim='#2B2B2E', hub='#C0503A', spokes=6) + wheel(e + 12, 14.2, 3, rot, rim='#2B2B2E', hub='#C0503A', spokes=6) + wheel(e + 20, 15, 2.2, rot, rim='#2B2B2E', hub='#C0503A', spokes=6)
    b += f'<path d="M{e + 4} 14.2 L{e + 12 + math.cos(math.radians(rot)) * 1.6:.2f} {14.2 + math.sin(math.radians(rot)) * 1.6:.2f}" stroke="#C8CDD2" stroke-width="0.8"/>'
    svg(name, 80, 18, b)
train('train_a', 0); train('train_b', 30)
def sub(name, up):
    """A friendly yellow submarine, its tower above the water."""
    y = 0 if up else 2.4
    b = f'<path d="M2 {9 + y} Q 2 {5 + y} 9 {5 + y} L22 {5 + y} Q 28 {5 + y} 28 {9 + y} Q 28 {12 + y} 22 {12 + y} L8 {12 + y} Q 2 {12 + y} 2 {9 + y} Z" fill="#F2B91E"/>'
    b += f'<rect x="11" y="{1 + y}" width="8" height="5" rx="1.6" fill="#E2A23A"/><path d="M15 {1 + y} L15 {-1.6 + y} L18 {-1.6 + y}" stroke="#7E868E" stroke-width="0.8" fill="none"/>'
    b += ''.join(f'<circle cx="{8 + k * 5}" cy="{8.6 + y}" r="1.3" fill="#BFE3F2" stroke="#C9822A" stroke-width="0.5"/>' for k in range(4))
    b += f'<path d="M1.2 {8 + y} L-0.4 {6.4 + y} L-0.4 {11.6 + y} L1.2 {10 + y} Z" fill="#E2A23A"/>'
    b += f'<path d="M0 {12.6} Q 15 {11.4} 30 {12.6}" stroke="#D9EEF2" stroke-width="0.9" fill="none" opacity="0.9"/>'
    svg(name, 30, 14, b)
sub('sub_a', True); sub('sub_b', False)

def bus(name, rot):
    b = f'<ellipse cx="17" cy="15.2" rx="16" ry="0.9" {SH}/>'
    b += '<rect x="1" y="1.4" width="32" height="11" rx="2.4" fill="#F2B91E"/><rect x="1" y="9" width="32" height="1.2" fill="#C9822A"/>'
    b += ''.join(f'<rect x="{3 + k * 5.4}" y="3.2" width="4.2" height="4" rx="0.6" fill="#CFE8F4"/>' for k in range(5))
    b += '<rect x="30.2" y="3.2" width="2.2" height="5" rx="0.6" fill="#CFE8F4"/><rect x="31.6" y="9.6" width="1.4" height="1.4" fill="#FFE59A"/>'
    b += wheel(7, 12.6, 2.4, rot, rim='#2B2B2E', hub='#C8CDD2', spokes=4, tyre='#2B2B2E') + wheel(26, 12.6, 2.4, rot, rim='#2B2B2E', hub='#C8CDD2', spokes=4, tyre='#2B2B2E')
    svg(name, 34, 16, b)
bus('bus_a', 0); bus('bus_b', 45)
def sleigh(name, step):
    b = f'<ellipse cx="22" cy="19.4" rx="20" ry="0.9" {SH}/>'
    lg = ((25, -1.2), (27, 1.2), (34, 1.2), (36, -1.2)) if step else ((25, 1.2), (27, -1.2), (34, -1.2), (36, 1.2))
    b += ''.join(f'<path d="M{x} 12 L{x + d} 18.6" stroke="#5A3A1E" stroke-width="1.3" stroke-linecap="round"/>' for x, d in lg)
    b += '<rect x="23" y="7.4" width="15" height="6" rx="2.8" fill="#8B5A2B"/><path d="M37 8.6 L40.6 4 L42.6 5.6 L40 10.4 Z" fill="#8B5A2B"/><path d="M38.6 4.6 L38.4 2.4" stroke="#5A3A1E" stroke-width="0.8"/><circle cx="41" cy="5.2" r="0.4" fill="#1E140C"/>'
    b += '<path d="M22.6 8 Q 20 10 21 13" stroke="#5A3A1E" stroke-width="0.8" fill="none"/><path d="M30 8 L30 7" stroke="#E5432F" stroke-width="2"/>'
    b += '<path d="M24 11 L14 12.6" stroke="#6B4423" stroke-width="0.8"/>'
    b += '<path d="M1 16.6 Q 2 18.4 5 18.4 L18 18.4 Q 20 18.4 20.6 16" stroke="#C9A24A" stroke-width="0.9" fill="none"/>'
    b += '<path d="M3 16.6 L3 9.6 Q 3 7 6 7 L17 7 L18 16.6 Z" fill="#C0503A"/><path d="M3 9.6 L18 9.6" stroke="#F2B91E" stroke-width="0.7"/>'
    b += '<rect x="9" y="3" width="5" height="5" rx="1.6" fill="#3E6FA8"/><circle cx="11.6" cy="1.8" r="1.8" fill="#E8C09A"/><path d="M9.8 1.4 Q 11.6 -0.8 13.4 1.4 Z" fill="#E5432F"/>'
    svg(name, 44, 20, b)
sleigh('sleigh_a', False); sleigh('sleigh_b', True)
def camelcart(name, step, rot):
    b = f'<ellipse cx="24" cy="21.4" rx="23" ry="1" {SH}/>'
    b += '<rect x="1" y="11" width="16" height="2.6" fill="#8B5A2B"/>' + ''.join(f'<rect x="{2 + k * 4.6}" y="{7.4 - (k % 2)}" width="4" height="3.8" rx="1.3" fill="{c}"/>' for k, c in enumerate(('#E5803A', '#5EA243', '#E5432F')))
    b += wheel(8, 15.6, 4.6, rot, rim='#5A3A1E', hub='#A0703C', spokes=8) + '<path d="M16 12.6 L22 13" stroke="#7A4A24" stroke-width="0.9"/>'
    b += '<rect x="13.4" y="5.6" width="4" height="5" rx="1.6" fill="#F7F1E7"/><circle cx="15.4" cy="4" r="2" fill="#C68A5E"/><path d="M13.4 3.6 Q 15.4 0.8 17.4 3.6 Z" fill="#F7F1E7"/>'
    b += f'<g transform="translate(19 0)">{camel_body(step)}</g>'
    svg(name, 48, 22, b)
def camel_body(step):
    lg = ((6, -1), (9, 1), (17, 1), (20, -1)) if step else ((6, 1), (9, -1), (17, -1), (20, 1))
    b = ''.join(f'<path d="M{x} 12 L{x + d} 21" stroke="#B88A4E" stroke-width="1.6" stroke-linecap="round"/>' for x, d in lg)
    b += '<path d="M4 12.6 Q 4 7.6 8 8 Q 10 3 13 7.4 Q 16 2.6 19 8 Q 22.4 8.6 22.6 12.6 Z" fill="#D9A866"/>'
    b += '<path d="M21.4 10.4 Q 24 7 23.8 3.6 L26.2 3.2 Q 27.8 3.6 27.6 5 L25.4 5.6 Q 25.4 9 22.6 12.2 Z" fill="#D9A866"/><circle cx="25.6" cy="3.9" r="0.45" fill="#1E140C"/>'
    return b
camelcart('camelcart_a', False, 0); camelcart('camelcart_b', True, 22.5)

# ---------------------------------------------------------------- weather
svg('flake', 6, 6, '<path d="M3 0.4 L3 5.6 M0.7 1.7 L5.3 4.3 M0.7 4.3 L5.3 1.7" stroke="#FFFFFF" stroke-width="0.8" stroke-linecap="round"/><circle cx="3" cy="3" r="0.9" fill="#FFFFFF"/>')
svg('drop', 3, 10, '<defs><linearGradient id="r" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#DDEBF5" stop-opacity="0"/><stop offset="1" stop-color="#EAF3FA" stop-opacity="0.9"/></linearGradient></defs><rect x="1" y="0" width="1" height="10" rx="0.5" fill="url(#r)"/>')
for i, (c, d) in enumerate((('#D8662A', '#A84A1E'), ('#E5A23A', '#B8822A'), ('#B8401E', '#8A2E14'))):
    svg(f'leaf_{"abc"[i]}', 8, 6, f'<path d="M0.6 3 Q 3 -0.6 7.4 3 Q 3 6.6 0.6 3 Z" fill="{c}"/><path d="M0.6 3 L7.4 3" stroke="{d}" stroke-width="0.4"/>')
svg('dust', 6, 6, '<circle cx="3" cy="3" r="2.4" fill="#F2DEB4" opacity="0.7"/><circle cx="3" cy="3" r="1.2" fill="#FFF1D0" opacity="0.8"/>')
for i, c in enumerate(('#E5432F', '#3E86D0', '#F2B91E', '#8E5BBF')):
    svg(f'balloon_{"abcd"[i]}', 8, 14, f'<path d="M4 9.6 Q 3 11.6 4.4 14" stroke="#E8E2D6" stroke-width="0.4" fill="none"/><ellipse cx="4" cy="4.6" rx="3.4" ry="4.2" fill="{c}"/><path d="M3 9 L5 9 L4 9.8 Z" fill="{c}"/><ellipse cx="2.8" cy="3" rx="0.9" ry="1.4" fill="#FFFFFF" opacity="0.5"/>')
for i, c in enumerate(('#E5432F', '#F2B91E', '#3E86D0', '#5EA243', '#E96A8E')):
    svg(f'confetti_{i}', 3, 2, f'<rect x="0" y="0" width="3" height="2" fill="{c}"/>')

os.makedirs('critters', exist_ok=True)
meta = {}
for name, (w, h, pw, ph, body) in SPR.items():
    open(f'critters/{name}.svg', 'w', encoding='utf-8').write(
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{pw}" height="{ph}" viewBox="0 0 {w} {h}" preserveAspectRatio="none">{body}</svg>')
    meta[name] = [w, h]
json.dump({'items': [{'name': k, 'w': v[0], 'h': v[1]} for k, v in meta.items()]}, open('critters/critters.json', 'w'), indent=1)
print(len(SPR), 'sprites')
