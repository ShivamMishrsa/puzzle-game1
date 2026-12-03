# Prompt for Claude Code: new 150-level map for Color Gate Blast

## Before you start
1. Unzip `color-gate-blast-level-map.zip` into a folder called `LevelMapDesign/` at the root of your **Unity project**, not inside `Assets/`.
2. Open Claude Code in the Unity project root.
3. Paste everything below the line.

---

I want to replace the level map in my Unity game **Color Gate Blast** with a new design. Everything you need is in `LevelMapDesign/`:

- `out/preview.html`: what the finished map should look like. Open it and match it.
- `out/world_01.png` … `out/world_15.png`: one background image per world, 10 levels each.
  - The images stack seamlessly: world 1 at the bottom, world 15 at the top.
  - The scenery is forest, lakes with a bridge, mountain ranges, snow, canyon and autumn forest.
  - The sand trail is already painted in.
  - The level buttons and world signs are **not** painted in. Build those in Unity.
- `out/level_map.json`: the data for building the map.
  - The x/y of every level, the band of each world, each world's sign position, ring colour and name.
  - Units: the design is 412 wide, the full map is 13800 tall, and y is measured up from the bottom of the map. The PNGs are 3× that size (1236 px wide).
- `worlds.json` and `generate_level_map.py`: the config and the script that made the images. If the world names or level ranges don't match the game, edit `worlds.json` and run `python generate_level_map.py worlds.json --scale 3`. That needs `rsvg-convert` or `pip install cairosvg`.

### Step 1: look before changing anything
- Find the current level map scene or prefab, the script that spawns the level buttons, how the player's progress and stars are stored, and how world names and level ranges are defined.
- Tell me what you found and which files you'll change. **Wait for my OK before editing.**
- If the game's worlds aren't 10 levels each, or have different names, tell me. Then update `worlds.json` to match and re-run the script before building anything.

### Step 2: background
- Import the 15 PNGs as Sprites: no compression artefacts (use high-quality compression or none), no mipmaps, Clamp, Bilinear.
- Inside the map's ScrollRect content, stack them bottom to top using `bandBottom` and `bandHeight` from the JSON, scaled from the 412-wide design to the content width.
- The content height is `mapHeight` × scale. Make sure there are no visible seams or gaps between worlds.
- Remove the old background, trees, lakes and old trail.

### Step 3: level buttons
Make one `LevelNode` prefab. Place one per level at its JSON x/y, with the node's centre on that point. It has three states, plus a milestone version:

- **Finished:**
  - a wooden medallion, 54 design units across, warm orange-brown wood gradient with a dark brown rim;
  - a 3-unit ring in the world's `ringColor` around the rim;
  - a white level number with a brown drop shadow;
  - 3 stars in an arc above it, earned stars gold with a dark outline and unearned stars pale.
- **Current:**
  - 76 units across, with a gold rim and the world ring;
  - a soft gold glow behind it that pulses slowly (about 1.8 s);
  - a dark "YOU" tag with a small arrow that bobs up and down above it;
  - no stars.
- **Locked:**
  - 50 units across, faded grey-brown with a light number;
  - a small dark padlock badge at the bottom right;
  - no stars and no world ring;
  - tapping it does nothing, or gives a small shake.
- **Milestone** (every 10th level, `milestone: true`):
  - slightly bigger, with a gold rim;
  - a small wooden "Chest" tag beside it on the side away from the map's centre;
  - the tag shows "✓ Chest" once the level is finished.

Tapping a finished or current level should open it exactly as it does now. Reuse the existing level-start code, don't rewrite it.

### Step 4: world signs
For each world, place a wooden signpost at its `sign` position:
- a plank showing "World N" small and the world name in bold;
- a coloured strip on its left edge in the world's ring colour;
- a short post under the plank.

Remove the old dark world banner that covered level 70.

### Step 5: behaviour
- When the map opens, scroll so the current level sits about 40% up the screen. Don't jump straight to the top or bottom. A short smooth scroll is fine.
- The map must scroll smoothly on a mid-range Android phone with 150 buttons. If needed, only enable buttons near the visible area, and keep the 15 backgrounds as separate images, not one huge texture.
- Respect a reduced-motion setting if the game has one: no pulse or bob.
- Keep the top bar (coins, stars, keys, settings), the Daily and Streak buttons, the Play Level button and the bottom navigation exactly as they are.

### Step 6: check
- Run in the editor at 1080×2400 and 720×1600 (portrait). Check:
  - the map lines up with `preview.html`;
  - nothing overlaps the top bar or the bottom navigation;
  - the scroll lands on the current level.
- Test the three states by temporarily setting progress to level 1, level 62 and level 150. Then put the real progress back.
- Make a WebGL build, check it loads, and tell me the build size before and after.
- Give me a short summary of what you changed.
- **Don't commit or push until I say so.**
