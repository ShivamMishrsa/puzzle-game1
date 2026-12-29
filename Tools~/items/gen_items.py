"""Draws the item icons of the adventure (coins, gems, keys, the 15 town treasures, experience) as flat vector art.
Writes svg/<id>.svg (128 x 128 px, drawn on a 64 x 64 grid). Render them with
    node ../levelmap/render_svgs.mjs svg png 9435
and copy png/*.png to Assets/_Project/Resources/Items/ (the game loads Items/<id>)."""
import math, os

ICONS = {}
SH = '<ellipse cx="32" cy="58" rx="20" ry="3.2" fill="rgba(40,30,10,0.22)"/>'
OUT = 'stroke="#3A2416" stroke-width="2" stroke-linejoin="round"'

def icon(name, body, shadow=True):
    ICONS[name] = (SH if shadow else '') + body

def star(cx, cy, r1, r2, n=5, rot=-90):
    pts = []
    for k in range(n * 2):
        r = r1 if k % 2 == 0 else r2
        a = math.radians(rot + k * 180 / n)
        pts.append(f'{cx + r * math.cos(a):.1f},{cy + r * math.sin(a):.1f}')
    return ' '.join(pts)

# ---------------------------------------------------------------- currencies
icon('coin', f'<circle cx="32" cy="31" r="23" fill="#E2A23A" {OUT}/><circle cx="32" cy="31" r="17" fill="#F7C94A"/>'
     f'<polygon points="{star(32, 31, 10, 4.4)}" fill="#E2A23A"/><path d="M18 22 Q 24 14 34 13" stroke="#FFF1B8" stroke-width="3" fill="none" stroke-linecap="round"/>')
icon('gem', f'<polygon points="14,24 22,12 42,12 50,24 32,52" fill="#3EC6D8" {OUT}/><polygon points="14,24 50,24 32,52" fill="#2A9EC0"/>'
     '<polygon points="22,12 28,24 36,24 42,12" fill="#8FE6F0"/><polygon points="28,24 36,24 32,52" fill="#3EC6D8"/><path d="M20 18 L24 14" stroke="#FFFFFF" stroke-width="2.4" stroke-linecap="round"/>')
icon('xp', f'<polygon points="{star(32, 30, 24, 11)}" fill="#8E5BBF" {OUT}/><polygon points="{star(32, 30, 16, 7.5)}" fill="#C7A2EF"/>'
     '<text x="32" y="36" text-anchor="middle" font-family="Arial, Helvetica, sans-serif" font-weight="900" font-size="15" fill="#FFFFFF">XP</text>')

def key(name, body, light, dark):
    b = f'<circle cx="20" cy="24" r="13" fill="{body}" {OUT}/><circle cx="20" cy="24" r="5.5" fill="#FFF7E6" stroke="#3A2416" stroke-width="1.6"/>'
    b += f'<path d="M31 30 L54 50 L50 54 L46 50 L42 54 L38 50 L41 46 L28 34 Z" fill="{body}" {OUT}/>'
    b += f'<path d="M14 15 Q 18 12 23 12" stroke="{light}" stroke-width="2.6" fill="none" stroke-linecap="round"/><path d="M34 34 L50 48" stroke="{dark}" stroke-width="2"/>'
    icon(name, b)
key('key_bronze', '#C27A3E', '#F0B47A', '#8E5226')
key('key_silver', '#B8C2CC', '#F4F8FB', '#7E8A96')
key('key_gold', '#F2B91E', '#FFF1A8', '#B8822A')

# ---------------------------------------------------------------- the 15 town treasures
icon('t_wheat', ''.join(f'<path d="M32 54 Q {32 + o} 34 {32 + o * 1.6} 16" stroke="#B8822A" stroke-width="2.2" fill="none"/>' for o in (-8, 0, 8))
     + ''.join(f'<ellipse cx="{32 + o * 1.6 + dx}" cy="{16 + k * 6}" rx="3.2" ry="5" fill="#F2C23A" stroke="#B8822A" stroke-width="1.2" transform="rotate({-25 if dx < 0 else 25} {32 + o * 1.6 + dx} {16 + k * 6})"/>'
               for o in (-8, 0, 8) for k in range(3) for dx in (-3, 3))
     + '<rect x="24" y="40" width="16" height="5" rx="2" fill="#C0503A" stroke="#3A2416" stroke-width="1.4"/>')
icon('t_pearl', f'<path d="M8 40 Q 8 14 32 12 Q 56 14 56 40 Q 44 48 32 48 Q 20 48 8 40 Z" fill="#F2B6B0" {OUT}/>'
     + ''.join(f'<path d="M32 46 L{32 + 22 * math.cos(math.radians(a)):.1f} {44 - 30 * math.sin(math.radians(a)):.1f}" stroke="#D98A86" stroke-width="1.6"/>' for a in (30, 55, 80, 100, 125, 150))
     + '<circle cx="32" cy="44" r="8" fill="#F7F5F0" stroke="#9AA2AA" stroke-width="1.4"/><circle cx="29.5" cy="41.5" r="2.4" fill="#FFFFFF"/>')
def cog(cx, cy, r, teeth, fill, inner):
    pts = []
    for k in range(teeth * 4):
        a = 2 * math.pi * k / (teeth * 4)
        rr = r if (k // 2) % 2 == 0 else r - 5
        pts.append(f'{cx + rr * math.cos(a):.1f},{cy + rr * math.sin(a):.1f}')
    return f'<polygon points="{" ".join(pts)}" fill="{fill}" {OUT}/><circle cx="{cx}" cy="{cy}" r="{r * 0.38:.1f}" fill="{inner}" stroke="#3A2416" stroke-width="1.6"/>'
icon('t_cog', cog(32, 31, 23, 10, '#9C6A3A', '#F3E3C3') + '<path d="M22 20 Q 28 14 36 13" stroke="#C99A62" stroke-width="2.4" fill="none" stroke-linecap="round"/>')
icon('t_frost', f'<polygon points="32,6 44,20 44,40 32,54 20,40 20,20" fill="#BFE3F2" {OUT}/><polygon points="32,6 44,20 32,26 20,20" fill="#E8F6FB"/><polygon points="32,26 44,20 44,40 32,54" fill="#8FC8E0"/>'
     '<path d="M26 14 L30 10" stroke="#FFFFFF" stroke-width="2.4" stroke-linecap="round"/><circle cx="48" cy="12" r="2" fill="#FFFFFF"/><circle cx="14" cy="34" r="1.6" fill="#FFFFFF"/>')
icon('t_beans', ''.join(f'<g transform="rotate({r} {x} {y})"><ellipse cx="{x}" cy="{y}" rx="9" ry="12" fill="#6E3E1E" {OUT}/><path d="M{x} {y - 10} Q {x - 4} {y} {x} {y + 10}" stroke="#3A1E0C" stroke-width="2.2" fill="none"/><path d="M{x - 5} {y - 6} Q {x - 6} {y - 2} {x - 5} {y + 2}" stroke="#A8724A" stroke-width="1.6" fill="none"/></g>'
                     for x, y, r in ((22, 34, -25), (42, 30, 20), (32, 44, 80))))
icon('t_pumpkin', f'<ellipse cx="32" cy="38" rx="24" ry="17" fill="#E5803A" {OUT}/><ellipse cx="32" cy="38" rx="11" ry="17" fill="#F2A44E" stroke="#B85A1E" stroke-width="1.6"/>'
     '<path d="M20 26 Q 14 38 20 52 M44 26 Q 50 38 44 52" stroke="#B85A1E" stroke-width="1.6" fill="none"/><path d="M32 22 Q 31 14 36 10" stroke="#5E8A34" stroke-width="4" fill="none" stroke-linecap="round"/>'
     '<path d="M36 16 Q 46 10 48 18 Q 40 20 36 16 Z" fill="#7FA24E" stroke="#3A2416" stroke-width="1.2"/>')
icon('t_typekey', f'<rect x="16" y="40" width="32" height="10" rx="3" fill="#7E868E" {OUT}/><circle cx="32" cy="30" r="17" fill="#2E2E30" {OUT}/><circle cx="32" cy="30" r="13" fill="#F7F1E7"/>'
     '<text x="32" y="37" text-anchor="middle" font-family="Georgia, serif" font-weight="700" font-size="19" fill="#2E2E30">A</text><path d="M22 22 Q 26 17 31 17" stroke="#FFFFFF" stroke-width="2" fill="none"/>')
icon('t_record', f'<circle cx="32" cy="31" r="24" fill="#2B2B2E" {OUT}/>' + ''.join(f'<circle cx="32" cy="31" r="{r}" fill="none" stroke="#4A4A50" stroke-width="1"/>' for r in (20, 16, 12))
     + '<circle cx="32" cy="31" r="8" fill="#E5432F"/><circle cx="32" cy="31" r="1.8" fill="#F7F1E7"/><path d="M14 20 Q 20 11 30 9" stroke="#8A8A92" stroke-width="2.4" fill="none" stroke-linecap="round"/>')
icon('t_lens', f'<path d="M44 44 L56 56" stroke="#8B5A2B" stroke-width="7" stroke-linecap="round"/><circle cx="28" cy="28" r="19" fill="#C9A24A" {OUT}/><circle cx="28" cy="28" r="14" fill="#3E4A7A"/>'
     f'<polygon points="{star(28, 28, 8, 3.4)}" fill="#FFE59A"/><circle cx="20" cy="22" r="1.4" fill="#FFFFFF"/><circle cx="36" cy="34" r="1" fill="#FFFFFF"/><path d="M17 18 Q 21 14 26 13" stroke="#BFD8E6" stroke-width="2" fill="none" opacity="0.8"/>')
spiral = ' '.join(f'{32 + (2 + t * 0.9) * math.cos(t):.1f},{30 + (2 + t * 0.9) * math.sin(t):.1f}' for t in [i * 0.25 for i in range(0, 92)])
icon('t_spring', f'<circle cx="32" cy="30" r="25" fill="#F3E3C3" {OUT}/><polyline points="{spiral}" fill="none" stroke="#C9A24A" stroke-width="3" stroke-linecap="round"/><circle cx="32" cy="30" r="2.6" fill="#8B5A2B"/>')
icon('t_lantern', f'<path d="M32 4 L32 10" stroke="#3A2416" stroke-width="2"/><path d="M26 10 Q 32 4 38 10 Z" fill="#C9A24A" {OUT}/><path d="M20 16 Q 32 8 44 16 L42 44 Q 32 50 22 44 Z" fill="#E5803A" {OUT}/>'
     '<path d="M26 18 L26 42 M32 14 L32 46 M38 18 L38 42" stroke="#B85A1E" stroke-width="1.4"/><ellipse cx="32" cy="30" rx="6" ry="9" fill="#FFE07A" opacity="0.9"/><path d="M24 46 L40 46 L36 54 L28 54 Z" fill="#C9A24A" stroke="#3A2416" stroke-width="1.6"/>')
icon('t_robot', f'<path d="M32 8 L32 14" stroke="#7E868E" stroke-width="2"/><circle cx="32" cy="7" r="2.6" fill="#E5432F"/><rect x="18" y="14" width="28" height="22" rx="5" fill="#C8CDD2" {OUT}/>'
     '<circle cx="26" cy="24" r="4" fill="#2B2B2E"/><circle cx="38" cy="24" r="4" fill="#2B2B2E"/><circle cx="27" cy="23" r="1.2" fill="#FFFFFF"/><circle cx="39" cy="23" r="1.2" fill="#FFFFFF"/><path d="M26 31 L38 31" stroke="#2B2B2E" stroke-width="2"/>'
     f'<rect x="21" y="38" width="22" height="16" rx="3" fill="#B8BEC4" {OUT}/><rect x="27" y="42" width="10" height="6" rx="1.5" fill="#3E86D0"/><path d="M46 44 L52 40 M52 37 L52 44" stroke="#C9A24A" stroke-width="2.4" stroke-linecap="round"/>')
icon('t_pipe', ''.join(f'<rect x="{x}" y="{y}" width="9" height="{52 - y}" rx="3" fill="{c}" {OUT}/><ellipse cx="{x + 4.5}" cy="{y + 10}" rx="3" ry="1.6" fill="#3A2416"/>'
                       for x, y, c in ((10, 22, '#C9A24A'), (21, 12, '#E2B23A'), (32, 6, '#F2C23A'), (43, 16, '#E2B23A')))
     + '<rect x="8" y="50" width="46" height="6" rx="2" fill="#8B5A2B" stroke="#3A2416" stroke-width="1.6"/>')
icon('t_ticket', f'<path d="M8 18 L56 18 L56 26 Q 51 30 56 34 L56 46 L8 46 L8 34 Q 13 30 8 26 Z" fill="#F2B91E" {OUT}/><rect x="14" y="23" width="36" height="18" rx="2" fill="none" stroke="#B8822A" stroke-width="1.4" stroke-dasharray="2.4 2"/>'
     '<text x="32" y="36" text-anchor="middle" font-family="Arial, Helvetica, sans-serif" font-weight="900" font-size="10" fill="#8E3A2A">TICKET</text><circle cx="18" cy="32" r="1.6" fill="#8E3A2A"/><circle cx="46" cy="32" r="1.6" fill="#8E3A2A"/>')
icon('t_compass', f'<circle cx="32" cy="31" r="24" fill="#C9A24A" {OUT}/><circle cx="32" cy="31" r="19" fill="#F7F1E7" stroke="#8B6A42" stroke-width="1.4"/>'
     + ''.join(f'<path d="M{32 + 16 * math.cos(math.radians(a)):.1f} {31 + 16 * math.sin(math.radians(a)):.1f} L{32 + 19 * math.cos(math.radians(a)):.1f} {31 + 19 * math.sin(math.radians(a)):.1f}" stroke="#8B6A42" stroke-width="1.4"/>' for a in range(0, 360, 30))
     + '<polygon points="32,15 36,31 32,47 28,31" fill="#3E4A7A"/><polygon points="32,15 36,31 28,31" fill="#D8342A"/><circle cx="32" cy="31" r="2.4" fill="#C9A24A" stroke="#3A2416" stroke-width="1"/>')

# ---------------------------------------------------------------- chests (closed and open) and the quest scroll
def chest(name, wood, wood_dark, metal, metal_light, gem=None):
    lock = f'<rect x="28" y="30" width="8" height="10" rx="1.6" fill="{metal}" stroke="#3A2416" stroke-width="1.6"/><circle cx="32" cy="34" r="1.5" fill="#3A2416"/>'
    if gem: lock += f'<polygon points="32,22 35,25 32,28 29,25" fill="{gem}" stroke="#3A2416" stroke-width="1"/>'
    base = (f'<rect x="10" y="32" width="44" height="22" rx="3" fill="{wood}" {OUT}/>'
            f'<path d="M10 42 L54 42" stroke="{wood_dark}" stroke-width="1.6"/>'
            f'<rect x="16" y="32" width="5" height="22" fill="{metal}" stroke="#3A2416" stroke-width="1.4"/><rect x="43" y="32" width="5" height="22" fill="{metal}" stroke="#3A2416" stroke-width="1.4"/>')
    lid = (f'<path d="M10 32 L10 24 Q 10 12 32 12 Q 54 12 54 24 L54 32 Z" fill="{wood}" {OUT}/>'
           f'<path d="M16 32 L16 16 M21 32 L21 13.6" stroke="{metal}" stroke-width="5"/><path d="M43 32 L43 13.6 M48 32 L48 16" stroke="{metal}" stroke-width="5"/>'
           f'<path d="M14 20 Q 22 14 30 14" stroke="{metal_light}" stroke-width="2.2" fill="none" stroke-linecap="round"/>')
    icon(name, base + lid + lock)
    # open: the lid tipped back, light and coins inside
    open_lid = (f'<path d="M10 30 L14 8 Q 32 0 50 8 L54 30 Z" fill="{wood_dark}" {OUT}/>'
                f'<path d="M17 29 L20 7 M47 29 L44 7" stroke="{metal}" stroke-width="4.5"/>')
    glow = '<ellipse cx="32" cy="32" rx="20" ry="6" fill="#FFF3B0"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="4" fill="#F7C94A" stroke="#B8822A" stroke-width="1.2"/>' for x, y in ((24, 31), (32, 29), (40, 31), (28, 33), (36, 33)))
    rays = ''.join(f'<path d="M32 26 L{32 + 26 * math.cos(math.radians(a)):.1f} {26 - 22 * math.sin(math.radians(a)):.1f}" stroke="#FFE680" stroke-width="2.4" stroke-linecap="round" opacity="0.8"/>' for a in (30, 60, 90, 120, 150))
    icon(name + '_open', open_lid + rays + glow + base + lock.replace('y="30"', 'y="34"').replace('cy="34"', 'cy="38"'))
chest('chest_bronze', '#A0673A', '#7A4A26', '#C27A3E', '#F0B47A')
chest('chest_silver', '#7A5A44', '#5A4030', '#B8C2CC', '#F4F8FB', '#3EC6D8')
chest('chest_gold', '#6E3E5E', '#4E2A42', '#F2B91E', '#FFF1A8', '#E5432F')
icon('quest', f'<rect x="14" y="10" width="36" height="44" rx="3" fill="#F7EBCF" {OUT}/><path d="M14 14 Q 8 14 8 10 Q 8 6 14 6 L50 6 Q 56 6 56 10 Q 56 14 50 14" fill="#E8D3A6" {OUT}/>'
     '<path d="M20 22 L44 22 M20 30 L44 30 M20 38 L36 38" stroke="#B8936A" stroke-width="2.4" stroke-linecap="round"/>'
     f'<circle cx="44" cy="46" r="9" fill="#E5432F" {OUT}/><path d="M40 46 L43 49 L48 43" stroke="#FFFFFF" stroke-width="2.6" fill="none" stroke-linecap="round" stroke-linejoin="round"/>')

os.makedirs('svg', exist_ok=True)
for name, body in ICONS.items():
    open(f'svg/{name}.svg', 'w', encoding='utf-8').write(f'<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 64 64">{body}</svg>')
print(len(ICONS), 'icons')
