# Prompt for Claude Code: add Sheru bhai to the level map

## Before you start
1. Unzip `color-gate-blast-level-map-v2.zip` into `LevelMapDesign/` at the root of your Unity project, replacing the old files.
   - The `world_XX.png` images are new: world 1 now has a clearing for Sheru.
2. Open Claude Code in the Unity project root.
3. If you haven't built the new map yet, run `LevelMapDesign/CLAUDE_CODE_PROMPT.md` first.
4. Then paste everything below the line, or type: `Read @LevelMapDesign/CLAUDE_CODE_PROMPT_SHERU.md and do what it says, starting from "Add Sheru".`

---

Add Sheru, the game's lion mascot, to the level map in **Color Gate Blast**. He stands in a forest clearing in World 1, beside levels 3 to 5, swaying and throwing money nonstop. The files are in `LevelMapDesign/`:

- `out/world_01.png` … `out/world_15.png`: **updated** map backgrounds.
  - World 1 has a tree-free clearing for Sheru.
  - Re-import all 15 over the old ones, with the same import settings as before.
- `out/sheru.png`: Sheru with a transparent background (no teacup), 420×523 px = 140×174.5 design units.
- `out/banknote.png` (22×12 units), `out/coin.png` (12×12 units), `out/bush.png` (60×48 units): sprites, all at 3× resolution.
- `out/level_map.json`, `"mascot"` block: where Sheru goes.
  - All in design units, where the map is 412 wide and y counts up from the map bottom.
  - `left` 12, `bottom` 300 (the bottom edge of the picture), `width` 140, `height` 174.5.
  - His raised hand is at `hand.x` 53, `hand.yFromTop` 50, measured inside the picture from its top-left corner.

### Step 1: look first
Find the level map built from `level_map.json`, then tell me which files you'll add or change. **Wait for my OK before editing.**

### Step 2: build the Sheru group
Inside the map's scroll content, at the mascot position and using the same 412-unit scale as the level buttons, create one `Sheru` object. List its children back to front:

1. **Shadow:** a soft brown ellipse at his feet, about 190×48 units, 35% opacity.
2. **Money rain:** 16 items, notes plus 1 coin in every 5, falling from 120 units above his head over a 210-unit-wide strip.
3. **Sheru:** the `sheru.png` image with a soft drop shadow.
   - Put a **cash fan** at his hand: 4 banknotes fanned at −38°, −20°, −4° and 12°, pivoting from their bottom-left corner.
   - The fan is a child of Sheru, so it moves with him.
4. **Bushes:** 3 `bush.png` in front of his lower body, which hides the cut-off bottom of the picture. Centre them at (+18, +162), (+66, +170) and (+120, +162) units from his top-left corner, sized at about 0.9×, 1.0× and 0.85×.
5. **Cash pile:** 11 notes and 7 coins scattered on the ground just in front of the bushes, at random angles between −30° and 40°. They don't move.
6. **Thrown money:** 30 items, notes plus 1 coin in every 4, launched from his hand.

The whole `Sheru` group must render **behind** the level buttons, stars and world signs, so the level numbers are never covered.

### Step 3: animation
Use one small script that moves pooled UI Images: no new packages, and no physics.
- **Sway:** Sheru rotates −2.5° → 0° → +2.5° → 0° around his bottom-centre, bobbing up 3 units at the 0° points. The loop takes 2.4 s and is ease-in-out.
- **Flick:** the cash fan rotates −25° → −40° → +25° → +10° → −25° every 0.6 s, like he's flicking notes out.
- **Thrown money:** each item starts at the hand at 0.6× scale and grows to 1× while fading in.
  - It flies sideways by a random −40 to +190 units, rising 50–140 units by 40% of its life, then falling to 60–150 units below the hand.
  - It spins 180–540° in a random direction and fades out at the end.
  - Each item lives 2.4 s, and items start 0.08 s apart so the stream never stops.
- **Money rain:** each item falls 300 units over 3.2–4.6 s (random per item), drifting 10–26 units sideways and back while spinning 340°. It fades in at the start and out at the end, and start times are random.
- Only animate while Sheru is on screen or close to it. When he's scrolled away, stop updating.
- If the game has a reduced-motion setting: no sway and no flick, and hide the thrown money and the rain. The pile stays.

### Step 4: check
- Play in the editor at 1080×2400 and 720×1600 and scroll to World 1. Check:
  - Sheru sits in the clearing with no trees on top of him, and the bushes cover the bottom of the picture;
  - the money flies behind the level buttons;
  - the frame rate stays smooth while scrolling past him.
- Make a WebGL build and tell me the size difference.
- Give me a short summary of what you changed.
- **Don't commit or push until I say so.**
