"""Draws the story characters (6 heroes, the villain Baron Tick-Tock, 3 townsfolk) and the Grey Bomb as flat vector
portraits (front-facing, head and shoulders) in the map's style. Writes story/<name>.svg; render them to transparent PNGs
with render_svgs.mjs and copy them to Assets/_Project/Resources/Story/."""
import os

PX = 3.2  # pixels per unit (portraits are 100 x 100 units -> 320 px)
OUT = {}

def svg(name, body, w=100, h=100):
    OUT[name] = (w, h, body)

def eyes(cx=50, cy=44, gap=8.5, look=0.6, white='#FFFFFF', pupil='#2A1A10', r=3.3):
    s = ''
    for dx in (-gap, gap):
        s += f'<ellipse cx="{cx + dx}" cy="{cy}" rx="{r}" ry="{r * 1.15}" fill="{white}"/>'
        s += f'<circle cx="{cx + dx + look * 0.6}" cy="{cy + 0.4}" r="{r * 0.6}" fill="{pupil}"/>'
        s += f'<circle cx="{cx + dx + look * 0.6 + 0.8}" cy="{cy - 0.6}" r="{r * 0.2}" fill="#FFFFFF"/>'
    return s

def face(skin, shade, cy=46, smile=True, blush='#F09A8A'):
    s = f'<rect x="44" y="{cy + 14}" width="12" height="12" rx="3" fill="{shade}"/>'               # neck
    s += f'<ellipse cx="29" cy="{cy + 1}" rx="3.6" ry="4.6" fill="{shade}"/><ellipse cx="71" cy="{cy + 1}" rx="3.6" ry="4.6" fill="{shade}"/>'  # ears
    s += f'<ellipse cx="50" cy="{cy}" rx="21" ry="22.5" fill="{skin}"/>'                            # head
    s += f'<ellipse cx="38" cy="{cy + 7}" rx="3.6" ry="2.2" fill="{blush}" opacity="0.55"/><ellipse cx="62" cy="{cy + 7}" rx="3.6" ry="2.2" fill="{blush}" opacity="0.55"/>'
    s += f'<path d="M48.6 {cy + 3} Q 50 {cy + 5.6} 51.6 {cy + 3}" stroke="{shade}" stroke-width="1.4" fill="none" stroke-linecap="round"/>'  # nose
    if smile:
        s += f'<path d="M42.5 {cy + 10} Q 50 {cy + 16.5} 57.5 {cy + 10} Q 50 {cy + 13} 42.5 {cy + 10} Z" fill="#7A2E24"/>'
        s += f'<path d="M45 {cy + 11.3} Q 50 {cy + 13.4} 55 {cy + 11.3}" stroke="#FFFFFF" stroke-width="1.3" fill="none" stroke-linecap="round"/>'
    return s

def body(c1, c2, collar=None):
    s = f'<path d="M14 100 Q 16 74 36 70 L 64 70 Q 84 74 86 100 Z" fill="{c1}"/>'
    s += f'<path d="M36 70 L 50 84 L 64 70 Z" fill="{collar or c2}"/>'
    return s

def brows(cy=37, c='#3A2416', angry=False):
    if angry:
        return f'<path d="M37 {cy - 1} L 46 {cy + 2.5} M63 {cy - 1} L 54 {cy + 2.5}" stroke="{c}" stroke-width="2.4" stroke-linecap="round"/>'
    return f'<path d="M37 {cy + 0.5} Q 41.5 {cy - 2} 46 {cy + 0.5} M54 {cy + 0.5} Q 58.5 {cy - 2} 63 {cy + 0.5}" stroke="{c}" stroke-width="1.8" fill="none" stroke-linecap="round"/>'

# ---------------------------------------------------------------- heroes
# 0 Aria the inventor: goggles on the forehead, orange overalls
b = body('#E8742E', '#FFFFFF') + '<rect x="40" y="78" width="20" height="16" rx="3" fill="#F2913F"/><circle cx="43" cy="81" r="1.4" fill="#FFD37A"/><circle cx="57" cy="81" r="1.4" fill="#FFD37A"/>'
b += '<path d="M27 50 Q 24 22 50 20 Q 76 22 73 50 L 70 44 Q 66 30 50 30 Q 34 30 30 44 Z" fill="#7A4524"/>'
b += face('#F2C8A0', '#D9A57C')
b += '<path d="M29 40 Q 31 22 50 21 Q 69 22 71 40 Q 62 30 50 31 Q 38 30 29 40 Z" fill="#8B5129"/>'
b += '<rect x="28" y="28" width="44" height="5" rx="2.5" fill="#3A2E26"/><circle cx="40" cy="30" r="6" fill="#F0A030"/><circle cx="40" cy="30" r="4" fill="#8FD3F0"/><circle cx="60" cy="30" r="6" fill="#F0A030"/><circle cx="60" cy="30" r="4" fill="#8FD3F0"/><circle cx="38.6" cy="28.6" r="1.2" fill="#FFFFFF"/><circle cx="58.6" cy="28.6" r="1.2" fill="#FFFFFF"/>'
b += eyes() + brows(39, '#5A3418')
svg('hero_aria', b)

# 1 Kabir the racer: red cap, racing jacket
b = body('#D63A33', '#FFFFFF') + '<path d="M36 70 L 40 100 M64 70 L 60 100" stroke="#FFFFFF" stroke-width="3"/>'
b += face('#C68A5E', '#A46E46')
b += '<path d="M29 40 Q 30 22 50 21 Q 70 22 71 40 L 67 36 L 63 39 L 58 35 L 52 38 L 47 34 L 41 38 L 36 34 L 32 38 Z" fill="#1E1A1A"/>'
b += '<path d="M28 33 Q 30 15 50 15 Q 70 15 72 33 Z" fill="#E0443A"/><path d="M50 33 Q 70 30 84 36 Q 72 39 50 36 Z" fill="#B8302A"/><circle cx="50" cy="16" r="2.4" fill="#B8302A"/>'
b += '<circle cx="50" cy="26" r="4.2" fill="#FFFFFF"/><path d="M48 24 L 52 26 L 48 28 Z" fill="#E0443A"/>'
b += eyes() + brows(38, '#1E1A1A')
svg('hero_kabir', b)

# 2 Zoya the detective: purple beret, teal coat, long hair
b = '<path d="M26 46 Q 22 74 30 82 L 70 82 Q 78 74 74 46 Z" fill="#2E2230"/>'
b += body('#2B9C9A', '#F3E2C4', '#EFE3C9') + '<circle cx="66" cy="84" r="5" fill="none" stroke="#F0B030" stroke-width="1.8"/><line x1="69.5" y1="87.5" x2="74" y2="92" stroke="#F0B030" stroke-width="2" stroke-linecap="round"/>'
b += face('#E0B08A', '#C08E68')
b += '<path d="M28 46 Q 26 22 50 21 Q 74 22 72 46 Q 70 34 58 30 Q 48 36 32 38 Z" fill="#3A2A36"/>'
b += '<ellipse cx="46" cy="22" rx="24" ry="8" transform="rotate(-8 46 22)" fill="#8A4FCF"/><circle cx="46" cy="14" r="2.4" fill="#6F3AAE"/>'
b += eyes() + brows(38, '#3A2A36')
svg('hero_zoya', b)

# 3 Bolt the robot: rounded steel head, antenna, LED eyes, screen mouth
b = '<path d="M14 100 Q 16 76 34 72 L 66 72 Q 84 76 86 100 Z" fill="#3E86D0"/><rect x="40" y="78" width="20" height="14" rx="3" fill="#2A5E96"/><circle cx="45" cy="85" r="2" fill="#7CF0A0"/><circle cx="55" cy="85" r="2" fill="#F07C7C"/>'
b += '<rect x="44" y="62" width="12" height="12" rx="2" fill="#7E868E"/>'
b += '<line x1="50" y1="22" x2="50" y2="11" stroke="#7E868E" stroke-width="2.4"/><circle cx="50" cy="9" r="4" fill="#F5C431"/>'
b += '<rect x="24" y="36" width="6" height="14" rx="2" fill="#9AA2AA"/><rect x="70" y="36" width="6" height="14" rx="2" fill="#9AA2AA"/>'
b += '<rect x="28" y="22" width="44" height="42" rx="12" fill="#C9D0D6"/><rect x="28" y="22" width="44" height="10" rx="5" fill="#E3E8EC"/>'
b += '<rect x="34" y="35" width="32" height="14" rx="6" fill="#1E2630"/><circle cx="43" cy="42" r="3.6" fill="#4FD6F5"/><circle cx="57" cy="42" r="3.6" fill="#4FD6F5"/><circle cx="44" cy="41" r="1.2" fill="#FFFFFF"/><circle cx="58" cy="41" r="1.2" fill="#FFFFFF"/>'
b += '<path d="M42 55 Q 50 60 58 55" stroke="#1E2630" stroke-width="2.4" fill="none" stroke-linecap="round"/><circle cx="33" cy="57" r="2" fill="#F09A8A" opacity="0.7"/><circle cx="67" cy="57" r="2" fill="#F09A8A" opacity="0.7"/>'
svg('hero_bolt', b)

# 4 Ravi the mechanic: curly hair, headband, blue work shirt, wrench
b = body('#2F6FB0', '#24578C') + '<rect x="58" y="80" width="12" height="9" rx="2" fill="#F5C431"/><path d="M61 84.5 L 67 84.5" stroke="#2F6FB0" stroke-width="1.5"/>'
b += face('#B57A50', '#94603C')
for cx, cy, r in ((34, 30, 7), (42, 24, 7.5), (51, 22, 7.5), (60, 24, 7.5), (67, 31, 6.5), (30, 38, 5), (70, 39, 5)):
    b += f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="#231A16"/>'
b += '<path d="M29 36 Q 50 29 71 36 L 71 40 Q 50 33 29 40 Z" fill="#F0A030"/>'
b += eyes() + brows(39, '#231A16')
b += '<path d="M40 55 Q 50 60 60 55" stroke="#231A16" stroke-width="0" fill="none"/>'
svg('hero_ravi', b)

# 5 Luna the astronaut: glass helmet, white suit
b = '<path d="M12 100 Q 14 72 34 68 L 66 68 Q 86 72 88 100 Z" fill="#EEF2F5"/><rect x="36" y="80" width="12" height="9" rx="2" fill="#3E86D0"/><rect x="52" y="80" width="12" height="9" rx="2" fill="#E5432F"/>'
b += '<rect x="34" y="64" width="32" height="8" rx="4" fill="#C9D0D6"/>'
b += face('#F5D2B5', '#D9AE8E')
b += '<path d="M29 42 Q 28 22 50 21 Q 72 22 71 42 Q 64 30 50 31 Q 38 31 29 42 Z" fill="#E8C24A"/>'
b += eyes() + brows(38, '#B08A2E')
b += '<circle cx="50" cy="44" r="30" fill="#BFE6FA" opacity="0.28" stroke="#FFFFFF" stroke-width="3"/><path d="M32 30 Q 38 20 48 18" stroke="#FFFFFF" stroke-width="2.6" fill="none" stroke-linecap="round" opacity="0.9"/>'
svg('hero_luna', b)

# ---------------------------------------------------------------- villain: Baron Tick-Tock
b = '<path d="M10 100 Q 12 72 34 68 L 66 68 Q 88 72 90 100 Z" fill="#5B2C83"/><path d="M34 68 L 50 92 L 66 68 Z" fill="#EDE6F2"/><path d="M44 74 L 50 82 L 56 74 Z" fill="#B8302A"/>'
for y in (84, 92):
    b += f'<circle cx="38" cy="{y}" r="1.8" fill="#F0C040"/><circle cx="62" cy="{y}" r="1.8" fill="#F0C040"/>'
b += face('#B9C2B0', '#97A08E', 48, smile=False, blush='#8E9A86')
b += '<path d="M41 59 Q 50 65 59 59 Q 50 61 41 59 Z" fill="#3A1E2E"/><path d="M43 59.6 L 45 61.6 L 47 60.4 L 49 62 L 51 60.4 L 53 62 L 55 60.4 L 57 61.6" stroke="#FFFFFF" stroke-width="0.9" fill="none"/>'
b += '<path d="M50 54.6 Q 40 51 33 56 Q 30 51.5 35 50.4 Q 34 54 38 53.4 Q 44 51.6 50 52.8 Q 56 51.6 62 53.4 Q 66 54 65 50.4 Q 70 51.5 67 56 Q 60 51 50 54.6 Z" fill="#2E2A2C"/>'
b += eyes(50, 45, 8.5, 0.0, '#FFF6C8', '#3A1E2E', 3.0) + brows(39, '#2E2A2C', angry=True)
b += '<circle cx="58.5" cy="45" r="5.4" fill="none" stroke="#F0C040" stroke-width="1.6"/><path d="M63.5 47 Q 70 56 66 66" stroke="#F0C040" stroke-width="0.9" fill="none"/>'
b += '<rect x="26" y="26" width="48" height="5" rx="2" fill="#1E1A22"/><rect x="33" y="2" width="34" height="26" rx="2" fill="#2A2430"/><rect x="33" y="19" width="34" height="5" fill="#8E2C2C"/>'
b += '<circle cx="50" cy="12" r="6.5" fill="#F4EEDC" stroke="#C9A040" stroke-width="1.4"/><path d="M50 12 L 50 7.6 M50 12 L 53.4 13.6" stroke="#2A2430" stroke-width="1.1" stroke-linecap="round"/>'
svg('villain', b)

# ---------------------------------------------------------------- townsfolk
# elder: white hair and moustache, green coat, small hat
b = body('#3F7F4F', '#EFE6D2', '#EFE6D2') + '<path d="M44 74 L 50 80 L 56 74" stroke="#B8302A" stroke-width="3" fill="none"/>'
b += face('#EEC7A3', '#CFA27E')
b += '<ellipse cx="31" cy="38" rx="6" ry="8" fill="#F2F2F0"/><ellipse cx="69" cy="38" rx="6" ry="8" fill="#F2F2F0"/>'
b += '<path d="M40 55 Q 50 50 60 55 Q 55 57.5 50 55.5 Q 45 57.5 40 55 Z" fill="#F2F2F0"/>'
b += '<rect x="34" y="16" width="32" height="12" rx="3" fill="#2F4A35"/><rect x="28" y="26" width="44" height="4" rx="2" fill="#2F4A35"/><rect x="34" y="23" width="32" height="3" fill="#C9A040"/>'
b += eyes(50, 44, 8.5, 0.4, '#FFFFFF', '#2A1A10', 2.8) + brows(38, '#DCDCDC')
svg('folk_elder', b)
# shopkeeper: hair bun, apron
b = body('#E0A93A', '#FFFFFF') + '<path d="M38 74 L 62 74 L 64 100 L 36 100 Z" fill="#FFFFFF"/><rect x="45" y="84" width="10" height="7" rx="2" fill="#F5B5B0"/>'
b += face('#D9A27A', '#B98058')
b += '<circle cx="50" cy="16" r="8" fill="#5A3020"/><path d="M28 44 Q 27 22 50 22 Q 73 22 72 44 Q 68 30 50 30 Q 32 30 28 44 Z" fill="#6B3A24"/>'
b += '<circle cx="62" cy="22" r="3" fill="#E5432F"/>'
b += eyes() + brows(38, '#5A3020')
svg('folk_shop', b)
# kid: cap, striped shirt
b = '<path d="M14 100 Q 16 74 36 70 L 64 70 Q 84 74 86 100 Z" fill="#4FB0E0"/>'
for y in (78, 86, 94):
    b += f'<rect x="18" y="{y}" width="64" height="3.2" fill="#FFFFFF" opacity="0.85"/>'
b += face('#F0C8A4', '#D3A682')
b += '<path d="M29 42 Q 29 24 50 23 Q 71 24 71 42 Q 66 32 50 33 Q 34 32 29 42 Z" fill="#C87A3A"/>'
b += '<path d="M29 34 Q 30 18 50 18 Q 70 18 71 34 Z" fill="#3FA35A"/><path d="M29 34 Q 18 33 12 38 Q 22 39 32 37 Z" fill="#2F8048"/>'
b += eyes(50, 45, 8.5, -0.6) + brows(39, '#8A5226')
svg('folk_kid', b)

# ---------------------------------------------------------------- the Grey Bomb
b = '<ellipse cx="50" cy="94" rx="26" ry="4" fill="rgba(0,0,0,0.25)"/>'
b += '<path d="M60 26 Q 66 12 78 12" stroke="#8C7B66" stroke-width="4" fill="none" stroke-linecap="round"/>'
b += '<rect x="50" y="22" width="16" height="12" rx="3" transform="rotate(30 58 28)" fill="#4A4E54"/>'
b += '<circle cx="50" cy="60" r="33" fill="#3A3F46"/><circle cx="50" cy="60" r="33" fill="none" stroke="#2A2E33" stroke-width="2"/>'
b += '<ellipse cx="38" cy="45" rx="9" ry="6" transform="rotate(-35 38 45)" fill="#FFFFFF" opacity="0.18"/>'
b += '<circle cx="50" cy="62" r="15" fill="#E9EDF0" stroke="#9AA2AA" stroke-width="2"/>'
for k in range(12):
    import math
    a = k * math.pi / 6
    b += f'<line x1="{50 + 12.5 * math.sin(a):.2f}" y1="{62 - 12.5 * math.cos(a):.2f}" x2="{50 + 14 * math.sin(a):.2f}" y2="{62 - 14 * math.cos(a):.2f}" stroke="#7E868E" stroke-width="1.2"/>'
b += '<path d="M50 62 L 50 52 M50 62 L 57 65" stroke="#2A2E33" stroke-width="2" stroke-linecap="round"/><circle cx="50" cy="62" r="1.8" fill="#E5432F"/>'
b += '<path d="M78 4 L 80.5 9.5 L 86 10 L 81.5 13.5 L 83 19 L 78 16 L 73 19 L 74.5 13.5 L 70 10 L 75.5 9.5 Z" fill="#FFD84A"/><circle cx="78" cy="12" r="2.4" fill="#FF8A2A"/>'
svg('bomb', b)

os.makedirs('story', exist_ok=True)
for name, (w, h, body_) in OUT.items():
    pw, ph = int(round(w * PX / 4) * 4), int(round(h * PX / 4) * 4)
    open(f'story/{name}.svg', 'w', encoding='utf-8').write(
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{pw}" height="{ph}" viewBox="0 0 {w} {h}">{body_}</svg>')
print(len(OUT), 'story images')
