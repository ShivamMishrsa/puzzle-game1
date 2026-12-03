using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// The "How to play" screen that opens before EVERY level (and from the "?" button):
    ///   page 1 "In this level": a drawn icon for every block type / feature on the level, each with its name and one short line
    ///          (NEW badge on the ones the player meets for the first time) plus moves / slots / time chips;
    ///   page 2 "Your first moves": up to four little pictures of the real level board, each showing which block to drag and where.
    /// Settings > HOW TO PLAY shows the same picture tiles for every mechanic in the game.
    /// Everything is built from code on the 1080x1920 canvas, like the rest of the HUD.
    /// </summary>
    public sealed class BriefingScreen : MonoBehaviour
    {
        public event Action Closed;
        /// <summary>The "&lt; MAP" button on a level's card: leave the level and go back to the map.</summary>
        public event Action BackToMapClicked;
#pragma warning disable 0067
        public event Action SkipAllClicked; // kept for API compatibility: the screen can no longer be switched off
#pragma warning restore 0067

        public enum Mode { Level, Review, Guide }

        private sealed class Page
        {
            public bool moves;          // the "first moves" picture page
            public List<int> tiles;     // mechanic ids (MechanicGuide ids, Basics, or 100..103 for the basics in the guide)
            public bool first;          // first tile page: shows the moves / slots / time chips
        }

        private static readonly Color Ink = new Color(0.12f, 0.16f, 0.32f);       // dark navy text
        private static readonly Color Brass = new Color(0.33f, 0.4f, 0.56f);      // soft slate for secondary text
        private static readonly Color BrassLight = new Color(1f, 0.6f, 0.15f);   // bright orange accents
        private static readonly Color Dark = new Color(0.16f, 0.18f, 0.28f);
        private static readonly Color Header = new Color(0.27f, 0.56f, 0.98f);
        private static readonly Color BossHeader = new Color(0.95f, 0.38f, 0.32f);
        private static readonly Color CardBg = new Color(1f, 0.99f, 0.96f);

        private RectTransform panel, card, content;
        private Image headerBand, headerFill;
        private Font font;
        private Text titleText, pageText;
        private Button prevBtn, nextBtn, primaryBtn, mapBtn;
        private Text primaryLabel;

        private readonly List<Page> pages = new List<Page>();
        private int pageIndex;
        private Mode mode;
        private LevelDefinition def;
        private int newMask;

        public bool IsOpen { get { return panel != null && panel.gameObject.activeSelf; } }
        public int PageIndex { get { return pageIndex; } }
        public int PageCount { get { return pages.Count; } }

        // ------------------------------------------------------------------ build

        public void Build(RectTransform root, Font f)
        {
            font = f;
            GameObject dim = new GameObject("BriefingPanel", typeof(RectTransform));
            dim.transform.SetParent(root, false);
            panel = dim.GetComponent<RectTransform>();
            panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one; panel.offsetMin = Vector2.zero; panel.offsetMax = Vector2.zero;
            Image dimImg = dim.AddComponent<Image>();
            dimImg.color = new Color(0.12f, 0.16f, 0.28f, 0.55f);
            dimImg.raycastTarget = true; // blocks the board while the screen is open

            Image c = Img(panel, "Card", Round(), CardBg, new Vector2(1000f, 1560f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f));
            c.type = Image.Type.Sliced;
            card = c.rectTransform;

            headerBand = Img(card, "Header", Round(), Header, new Vector2(1000f, 150f), new Vector2(0.5f, 1f), new Vector2(0f, -75f));
            headerBand.type = Image.Type.Sliced;
            Img(card, "HeaderFill", null, Header, new Vector2(1000f, 40f), new Vector2(0.5f, 1f), new Vector2(0f, -130f)).raycastTarget = false;
            headerFill = card.Find("HeaderFill").GetComponent<Image>();
            titleText = Txt(card, "Title", 54, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(60f, -74f), new Vector2(760f, 110f), Color.white, true);
            titleText.resizeTextMinSize = 28;

            GameObject cg = new GameObject("Content", typeof(RectTransform));
            cg.transform.SetParent(card, false);
            content = cg.GetComponent<RectTransform>();
            content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one; content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;

            pageText = Txt(card, "PageText", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 226f), new Vector2(400f, 40f), Brass, false);
            prevBtn = Btn(card, "PrevButton", "< BACK", 34, new Color(0.6f, 0.65f, 0.76f), new Vector2(0.5f, 0f), new Vector2(-340f, 130f), new Vector2(250f, 100f), delegate { GoTo(pageIndex - 1); });
            nextBtn = Btn(card, "NextButton", "NEXT >", 34, new Color(0.27f, 0.56f, 0.98f), new Vector2(0.5f, 0f), new Vector2(340f, 130f), new Vector2(250f, 100f), delegate { GoTo(pageIndex + 1); });
            primaryBtn = Btn(card, "PrimaryButton", "START", 48, new Color(0.18f, 0.78f, 0.4f), new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(380f, 124f), Finish);
            primaryLabel = primaryBtn.GetComponentInChildren<Text>();
            mapBtn = Btn(card, "MapButton", "< MAP", 32, new Color(0.1f, 0.2f, 0.45f, 0.35f), new Vector2(0f, 1f), new Vector2(105f, -75f), new Vector2(160f, 84f), delegate
            {
                panel.gameObject.SetActive(false);
                if (BackToMapClicked != null) BackToMapClicked();
            });
            panel.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ show

        /// <summary>Before every level: the picture tiles of everything on the level, then the first moves on the real board.</summary>
        public void ShowLevel(LevelDefinition d, int unseenMask, int allMask, bool firstEver, bool movesUnlocked, bool startOnMoves)
        {
            mode = Mode.Level; def = d; newMask = unseenMask;
            BuildLevelPages(allMask, firstEver, movesUnlocked);
            Open(startOnMoves && movesUnlocked ? pages.Count - 1 : 0);
        }

        /// <summary>The "?" button: the same two pages for the level being played.</summary>
        public void ShowReview(LevelDefinition d, int allMask, bool movesUnlocked)
        {
            mode = Mode.Review; def = d; newMask = 0;
            BuildLevelPages(allMask, false, movesUnlocked);
            Open(0);
        }

        /// <summary>Settings > How to play: the basics and every mechanic in the game, as picture tiles.</summary>
        public void ShowGuide()
        {
            mode = Mode.Guide; def = null; newMask = 0;
            pages.Clear();
            List<int> all = new List<int> { 100, 101, 102, 103 };
            for (int i = 0; i < MechanicGuide.Count; i++) all.Add(i);
            AddTilePages(all, false);
            Open(0);
        }

        private void BuildLevelPages(int allMask, bool firstEver, bool movesUnlocked)
        {
            pages.Clear();
            List<int> tiles = new List<int>();
            if (firstEver) { tiles.Add(100); tiles.Add(101); tiles.Add(102); tiles.Add(103); }
            else tiles.Add(MechanicGuide.Basics);
            // new mechanics first (with a NEW badge), then the rest; overdrive / mega only while they are new
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < MechanicGuide.Count; i++)
                {
                    if ((allMask & (1 << i)) == 0) continue;
                    bool isNew = (newMask & (1 << i)) != 0;
                    if (pass == 0 != isNew) continue;
                    if (!isNew && (i == MechanicGuide.Overdrive || i == MechanicGuide.Mega)) continue;
                    tiles.Add(i);
                }
            AddTilePages(tiles, true);
            movesLocked = !movesUnlocked;
            // the first-moves pictures stay hidden until the player has tried (and failed) the level once
            if (movesUnlocked && def != null && def.solution != null && def.solution.Length > 0) { Page m = new Page(); m.moves = true; pages.Add(m); }
        }

        private void AddTilePages(List<int> tiles, bool withChips)
        {
            int per = withChips ? 8 : 10;
            for (int i = 0; i < tiles.Count; i += per)
            {
                Page p = new Page();
                p.tiles = tiles.GetRange(i, Math.Min(per, tiles.Count - i));
                p.first = withChips && i == 0;
                pages.Add(p);
            }
        }

        private bool movesLocked;

        private void Open(int startPage)
        {
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            GoTo(startPage);
        }

        private void Finish()
        {
            panel.gameObject.SetActive(false);
            if (Closed != null) Closed();
        }

        public void Close() { if (IsOpen) Finish(); }

        /// <summary>Hides the screen without raising Closed (a new level is starting).</summary>
        public void Hide() { if (panel != null) panel.gameObject.SetActive(false); }

        private void GoTo(int index)
        {
            pageIndex = Mathf.Clamp(index, 0, pages.Count - 1);
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            Page p = pages[pageIndex];
            Color hc = def != null && def.tier != LevelTier.Normal ? BossHeader : Header;
            headerBand.color = hc; headerFill.color = hc;
            if (p.moves) RenderMoves();
            else RenderTiles(p);
            pageText.text = pages.Count > 1 ? (pageIndex + 1) + " / " + pages.Count : "";
            prevBtn.gameObject.SetActive(pageIndex > 0);
            nextBtn.gameObject.SetActive(pageIndex < pages.Count - 1);
            primaryLabel.text = mode == Mode.Level ? "START" : (mode == Mode.Review ? "RESUME" : "CLOSE");
            mapBtn.gameObject.SetActive(mode == Mode.Level);
            titleText.rectTransform.anchoredPosition = new Vector2(mode == Mode.Level ? 60f : 0f, -74f);
            titleText.rectTransform.sizeDelta = new Vector2(mode == Mode.Level ? 760f : 930f, 110f);
        }

        /// <summary>Test hook: presses the "&lt; MAP" button.</summary>
        public void QaPressMap() { if (IsOpen && mapBtn.gameObject.activeSelf) mapBtn.onClick.Invoke(); }

        private string LevelTitle()
        {
            string boss = def.tier == LevelTier.ChapterBoss ? "BOSS  " : (def.tier == LevelTier.MiniBoss ? "MINI-BOSS  " : "");
            return boss + "LEVEL " + def.levelID + "  -  " + def.title.ToUpper();
        }

        // ------------------------------------------------------------------ page 1: picture tiles

        private void RenderTiles(Page p)
        {
            float top = -185f; // below the coloured header band
            if (mode == Mode.Guide) titleText.text = "HOW TO PLAY";
            else titleText.text = LevelTitle();

            if (p.first && def != null)
            {
                string time = def.timeLimit > 0 ? (def.timeLimit / 60) + ":" + (def.timeLimit % 60).ToString("00") : "-";
                Chip(new Vector2(-305f, top - 40f), "MOVES", def.moveLimit.ToString());
                Chip(new Vector2(0f, top - 40f), "SLOTS", def.UnlimitedTrack ? "ANY" : def.maxTrackSlots.ToString());
                Chip(new Vector2(305f, top - 40f), "TIME", time);
                top -= 120f;
            }
            Text sec = Txt(content, "Section", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, top - 30f), new Vector2(900f, 50f), new Color(1f, 0.5f, 0.15f), false);
            sec.text = mode == Mode.Guide ? "THE BASICS AND EVERY BLOCK" : "IN THIS LEVEL";
            top -= 70f;

            float tileH = 190f, gap = 14f;
            for (int i = 0; i < p.tiles.Count; i++)
            {
                int col = i % 2, row = i / 2;
                Vector2 pos = new Vector2(col == 0 ? -232f : 232f, top - tileH * 0.5f - row * (tileH + gap));
                Tile(pos, new Vector2(452f, tileH), p.tiles[i]);
            }
            bool lastTilePage = pageIndex == pages.Count - 1 || pages[pageIndex + 1].moves;
            if (mode != Mode.Guide && movesLocked && lastTilePage)
            {
                Image strip = Img(content, "Locked", Round(), new Color(1f, 0.95f, 0.72f), new Vector2(920f, 96f), new Vector2(0.5f, 0f), new Vector2(0f, 300f));
                strip.type = Image.Type.Sliced;
                Img(strip.rectTransform, "Lock", HudSkin.Padlock, new Color(1f, 0.55f, 0.1f), new Vector2(58f, 58f), new Vector2(0f, 0.5f), new Vector2(56f, 0f));
                Text lt = Txt(strip.rectTransform, "T", 30, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(480f, 0f), new Vector2(780f, 80f), new Color(0.45f, 0.3f, 0.1f), true);
                lt.text = "Stuck? The first moves unlock after your first try.";
            }
        }

        private void Chip(Vector2 pos, string label, string value)
        {
            Color cc = label == "MOVES" ? new Color(1f, 0.58f, 0.2f) : (label == "SLOTS" ? new Color(0.6f, 0.44f, 0.95f) : new Color(0.13f, 0.74f, 0.68f));
            Image c = Img(content, "Chip" + label, Round(), cc, new Vector2(285f, 96f), new Vector2(0.5f, 1f), pos);
            c.type = Image.Type.Sliced;
            Txt(c.rectTransform, "L", 24, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(80f, 0f), new Vector2(130f, 40f), new Color(1f, 1f, 1f, 0.9f), false).text = label;
            Txt(c.rectTransform, "V", 44, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-80f, 0f), new Vector2(140f, 60f), Color.white, false).text = value;
        }

        private void Tile(Vector2 pos, Vector2 size, int id)
        {
            Img(content, "Shadow", Round(), new Color(0.15f, 0.25f, 0.45f, 0.12f), size, new Vector2(0.5f, 1f), pos + new Vector2(0f, -6f)).type = Image.Type.Sliced;
            Image t = Img(content, "Tile" + id, Round(), Color.white, size, new Vector2(0.5f, 1f), pos);
            t.type = Image.Type.Sliced;
            RectTransform tr = t.rectTransform;
            // icon well
            Image well = Img(tr, "Well", Round(), WellColor(id), new Vector2(140f, 140f), new Vector2(0f, 0.5f), new Vector2(84f, 0f));
            well.type = Image.Type.Sliced;
            GameObject ig = new GameObject("Icon", typeof(RectTransform));
            ig.transform.SetParent(well.rectTransform, false);
            RectTransform ir = ig.GetComponent<RectTransform>();
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f); ir.sizeDelta = new Vector2(120f, 120f);
            DrawIcon(ir, id);

            string name = id >= 100 ? GuideBasicName(id) : MechanicGuide.ShortName(id);
            string line = id >= 100 ? GuideBasicLine(id) : MechanicGuide.Short(id);
            Text n = Txt(tr, "Name", 32, TextAnchor.LowerLeft, new Vector2(0f, 0.5f), new Vector2(305f, 40f), new Vector2(280f, 56f), Ink, true);
            n.resizeTextMinSize = 20; n.text = name;
            Text l = Txt(tr, "Line", 28, TextAnchor.UpperLeft, new Vector2(0f, 0.5f), new Vector2(305f, -30f), new Vector2(280f, 100f), Brass, true);
            l.resizeTextMinSize = 18; l.text = line;
            if (id < MechanicGuide.Count && (newMask & (1 << id)) != 0)
            {
                Image nb = Img(tr, "New", Round(), new Color(1f, 0.3f, 0.42f), new Vector2(96f, 42f), new Vector2(1f, 1f), new Vector2(-50f, -6f));
                nb.type = Image.Type.Sliced;
                Txt(nb.rectTransform, "T", 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 42f), Color.white, false).text = "NEW";
            }
        }

        /// <summary>A light pastel of the mechanic's own colour behind its icon.</summary>
        private static Color WellColor(int id)
        {
            MechanicGuide.Info m = id < MechanicGuide.Count ? MechanicGuide.Get(id) : null;
            Color c = m != null ? new Color(((m.color >> 16) & 255) / 255f, ((m.color >> 8) & 255) / 255f, (m.color & 255) / 255f) : new Color(0.27f, 0.56f, 0.98f);
            return Color.Lerp(c, Color.white, 0.78f);
        }

        private static string GuideBasicName(int id)
        {
            switch (id) { case 100: return "SLIDE"; case 101: return "SHOOT"; case 102: return "TRACK SLOTS"; default: return "WIN"; }
        }

        private static string GuideBasicLine(int id)
        {
            switch (id)
            {
                case 100: return "Drag a block into the gate of its colour";
                case 101: return "Each exit fires a turret at the machine";
                case 102: return "Turrets wait in slots - don't fill them all";
                default: return "Destroy it all before moves or time run out";
            }
        }

        // ------------------------------------------------------------------ page 2: first moves on the real board

        private void RenderMoves()
        {
            titleText.text = "YOUR FIRST MOVES";
            Text sub = Txt(content, "Sub", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(900f, 50f), new Color(1f, 0.5f, 0.15f), false);
            sub.text = "Follow the arrows - then keep going!";

            PuzzleState st = new PuzzleState(def);
            int n = Math.Min(4, def.solution.Length);
            for (int k = 0; k < n; k++)
            {
                Move mv = LevelSolver.Unpack(def.solution[k]);
                int col = k % 2, row = k / 2;
                Vector2 pos = new Vector2(col == 0 ? -232f : 232f, -495f - row * 556f);
                Image pnl = Img(content, "Step" + k, Round(), new Color(0.91f, 0.95f, 1f), new Vector2(452f, 540f), new Vector2(0.5f, 1f), pos);
                pnl.type = Image.Type.Sliced;
                GameObject bg = new GameObject("Board", typeof(RectTransform));
                bg.transform.SetParent(pnl.rectTransform, false);
                RectTransform br = bg.GetComponent<RectTransform>();
                br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f); br.pivot = new Vector2(0.5f, 1f);
                br.anchoredPosition = new Vector2(0f, -14f); br.sizeDelta = new Vector2(424f, 424f);
                DrawBoard(br, st, mv);

                // caption: step number, a colour dot, the direction and OUT for an exit
                BlockColor c = st.Board.ColorOf(mv.block);
                Image num = Img(pnl.rectTransform, "Num", HudSkin.Disc, BrassLight, new Vector2(64f, 64f), new Vector2(0f, 0f), new Vector2(52f, 52f));
                Txt(num.rectTransform, "N", 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f), Color.white, false).text = (k + 1).ToString();
                Img(pnl.rectTransform, "Dot", Round(), ColorOf(c), new Vector2(54f, 54f), new Vector2(0f, 0f), new Vector2(124f, 52f)).type = Image.Type.Sliced;
                Int2 dd = Dirs.Of(mv.dir);
                Vector2 ac = new Vector2(196f, 52f);
                Arrow(pnl.rectTransform, ac - new Vector2(dd.x, dd.y) * 22f, ac + new Vector2(dd.x, dd.y) * 22f, 8f, new Color(1f, 0.5f, 0.05f));
                Text cap = Txt(pnl.rectTransform, "Cap", 36, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(340f, 52f), new Vector2(240f, 60f), Color.white, false);
                cap.text = mv.exit ? "OUT" : "MOVE";
                cap.color = mv.exit ? new Color(0.1f, 0.6f, 0.3f) : Header;
                st.Apply(mv);
            }
        }

        private static string DirArrow(GateDirection d)
        {
            switch (d) { case GateDirection.Up: return "↑"; case GateDirection.Down: return "↓"; case GateDirection.Left: return "←"; default: return "→"; }
        }

        private void DrawBoard(RectTransform br, PuzzleState st, Move mv)
        {
            int w = def.GridWidth, h = def.GridHeight;
            float size = br.sizeDelta.x;
            float cell = size / (Math.Max(w, h) + 1.3f);
            float ox = (size - w * cell) * 0.5f, oy = (size - h * cell) * 0.5f;
            Func<float, float, Vector2> P = delegate (float gx, float gy) { return new Vector2(ox + gx * cell, oy + gy * cell); };

            Image tray = Img(br, "Tray", Round(), new Color(0.7f, 0.76f, 0.87f), new Vector2(w * cell + cell * 0.3f, h * cell + cell * 0.3f), Vector2.zero, P(w * 0.5f, h * 0.5f));
            tray.type = Image.Type.Sliced;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    Img(br, "c", null, new Color(0.95f, 0.97f, 1f), new Vector2(cell * 0.9f, cell * 0.9f), Vector2.zero, P(x + 0.5f, y + 0.5f));

            // gates on the border
            for (int g = 0; g < def.gates.Count; g++)
            {
                GateSpec gs = def.gates[g];
                float t = Math.Max(4f, cell * 0.28f);
                Vector2 c, s;
                if (gs.direction == GateDirection.Up) { c = P(gs.start + gs.length * 0.5f, h + 0.2f); s = new Vector2(gs.length * cell - 4f, t); }
                else if (gs.direction == GateDirection.Down) { c = P(gs.start + gs.length * 0.5f, -0.2f); s = new Vector2(gs.length * cell - 4f, t); }
                else if (gs.direction == GateDirection.Left) { c = P(-0.2f, gs.start + gs.length * 0.5f); s = new Vector2(t, gs.length * cell - 4f); }
                else { c = P(w + 0.2f, gs.start + gs.length * 0.5f); s = new Vector2(t, gs.length * cell - 4f); }
                Image gi = Img(br, "Gate", Round(), ColorOf(gs.color), s, Vector2.zero, c);
                gi.type = Image.Type.Sliced;
                if (gs.isPadlocked && (st.Board.UnlockedMask & (1 << gs.lockId)) == 0)
                    Img(br, "Lock", HudSkin.Padlock, new Color(1f, 0.82f, 0.35f), new Vector2(cell * 0.7f, cell * 0.7f), Vector2.zero, c);
            }
            // portal pads
            for (int k = 0; k < def.portals.Count; k++)
            {
                PortalSpec ps = def.portals[k];
                Color pc = ps.pair == 0 ? new Color(0.3f, 0.85f, 1f) : new Color(0.75f, 0.45f, 1f);
                Img(br, "Pad", HudSkin.Ring, pc, new Vector2(cell * 0.85f, cell * 0.85f), Vector2.zero, P(ps.a.x + 0.5f, ps.a.y + 0.5f));
                Img(br, "Pad", HudSkin.Ring, pc, new Vector2(cell * 0.85f, cell * 0.85f), Vector2.zero, P(ps.b.x + 0.5f, ps.b.y + 0.5f));
            }

            BoardModel b = st.Board;
            // glow under the block to move
            Vector2 centre = Vector2.zero;
            {
                BlockInfo bi = b.Blocks[mv.block];
                for (int q = 0; q < bi.cells.Length; q++) centre += P(b.Pos[mv.block].x + bi.cells[q].x + 0.5f, b.Pos[mv.block].y + bi.cells[q].y + 0.5f);
                centre /= bi.cells.Length;
                DrawBlockShape(br, bi, b.Pos[mv.block], P, cell, new Color(1f, 0.85f, 0.2f), cell * 0.22f);
            }
            // blocks
            for (int i = 0; i < b.BlockCount; i++)
            {
                if (b.Exited[i] || b.Dormant[i]) continue;
                BlockInfo bi = b.Blocks[i];
                Color col = bi.IsObstacle ? new Color(0.5f, 0.53f, 0.6f) : ColorOf(b.ColorOf(i));
                if (b.Crated[i]) col = new Color(0.62f, 0.42f, 0.2f);
                DrawBlockShape(br, bi, b.Pos[i], P, cell, col, -cell * 0.06f);
                if (b.Ice[i] > 0) DrawBlockShape(br, bi, b.Pos[i], P, cell, new Color(0.85f, 0.97f, 1f, 0.55f), -cell * 0.06f);
            }

            // the move: arrows along the path (split at portal warps), ending past the gate for an exit
            Int2 dv = Dirs.Of(mv.dir);
            Int2 cur = b.Pos[mv.block];
            Vector2 offset = centre - P(cur.x, cur.y);
            Vector2 segStart = P(cur.x, cur.y) + offset;
            Color arrowCol = new Color(1f, 0.5f, 0.05f);
            float thick = Math.Max(6f, cell * 0.22f);
            for (int guard = 0; guard < 64; guard++)
            {
                if (!mv.exit && cur.x == mv.to.x && cur.y == mv.to.y) break;
                StepResult r = b.Probe(mv.block, cur, dv);
                if (r == StepResult.Exit) { cur = new Int2(cur.x + dv.x, cur.y + dv.y); break; } // just past the gate, inside the picture
                if (r != StepResult.Moved) break;
                Int2 land = b.Land(mv.block, cur, dv);
                if (land.x != cur.x + dv.x || land.y != cur.y + dv.y)
                {
                    Vector2 entry = P(cur.x + dv.x, cur.y + dv.y) + offset, exitPad = P(land.x, land.y) + offset;
                    Arrow(br, segStart, entry, thick, arrowCol);
                    // dotted teleport line from the entry pad to the exit pad
                    for (int k = 1; k < 8; k++) Img(br, "Warp", HudSkin.Disc, new Color(0.35f, 0.9f, 1f), new Vector2(thick * 0.9f, thick * 0.9f), Vector2.zero, Vector2.Lerp(entry, exitPad, k / 8f));
                    segStart = exitPad;
                }
                cur = land;
            }
            Vector2 end = P(cur.x, cur.y) + offset;
            if ((end - segStart).sqrMagnitude < 1f) end = segStart + new Vector2(dv.x, dv.y) * cell * 0.6f;
            Arrow(br, segStart, end, thick, arrowCol);
        }

        /// <summary>One solid piece for a rectangular block (one tile per cell for L shapes); <paramref name="grow"/> widens it (glow) or insets it.</summary>
        private void DrawBlockShape(RectTransform br, BlockInfo bi, Int2 pos, Func<float, float, Vector2> P, float cell, Color col, float grow)
        {
            int ex = bi.ExtentX(), ey = bi.ExtentY();
            if (bi.cells.Length == ex * ey)
            {
                Vector2 c = P(pos.x + ex * 0.5f, pos.y + ey * 0.5f);
                Img(br, "B", Round(), col, new Vector2(ex * cell + grow * 2f, ey * cell + grow * 2f), Vector2.zero, c).type = Image.Type.Sliced;
                return;
            }
            for (int q = 0; q < bi.cells.Length; q++)
            {
                Vector2 c = P(pos.x + bi.cells[q].x + 0.5f, pos.y + bi.cells[q].y + 0.5f);
                Img(br, "B", Round(), col, new Vector2(cell + grow * 2f, cell + grow * 2f), Vector2.zero, c).type = Image.Type.Sliced;
            }
        }

        /// <summary>A drawn arrow (shaft + chevron head made of two bars): the game font has no arrow characters.</summary>
        private void Arrow(RectTransform parent, Vector2 from, Vector2 to, float thick, Color col, bool outline = true)
        {
            Vector2 d = to - from;
            float len = d.magnitude;
            if (len < 1f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float head = Math.Max(thick * 2.4f, 10f);
            for (int pass = outline ? 0 : 1; pass < 2; pass++)
            {
                float extra = pass == 0 ? 5f : 0f;
                Color c = pass == 0 ? new Color(1f, 1f, 1f, 0.95f) : col;
                Image s = Img(parent, "Shaft", null, c, new Vector2(Math.Max(1f, len - thick * 0.4f) + extra, thick + extra), Vector2.zero, from);
                s.rectTransform.pivot = new Vector2(0f, 0.5f);
                s.rectTransform.anchoredPosition = from;
                s.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
                for (int side = -1; side <= 1; side += 2)
                {
                    Image h = Img(parent, "Head", null, c, new Vector2(head + extra, thick + extra), Vector2.zero, to);
                    h.rectTransform.pivot = new Vector2(1f, 0.5f);
                    h.rectTransform.anchoredPosition = to;
                    h.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang + side * 38f);
                }
            }
        }

        /// <summary>Arrow inside an icon (icon coordinates are centred, the arrow helper works from the bottom-left).</summary>
        private void IconArrow(RectTransform p, float x1, float y1, float x2, float y2, float thick, Color c)
        {
            Vector2 o = new Vector2(60f, 60f);
            Arrow(p, new Vector2(x1, y1) + o, new Vector2(x2, y2) + o, thick, c, false);
        }

        // ------------------------------------------------------------------ icons

        private static Color ColorOf(BlockColor c)
        {
            switch (c)
            {
                case BlockColor.Red: return new Color(0.86f, 0.27f, 0.22f);
                case BlockColor.Blue: return new Color(0.25f, 0.48f, 0.9f);
                case BlockColor.Yellow: return new Color(0.96f, 0.78f, 0.2f);
                case BlockColor.Green: return new Color(0.2f, 0.66f, 0.4f);
                case BlockColor.Purple: return new Color(0.56f, 0.37f, 0.86f);
                case BlockColor.Orange: return new Color(0.9f, 0.5f, 0.18f);
                case BlockColor.Cyan: return new Color(0.22f, 0.74f, 0.86f);
                default: return new Color(0.42f, 0.43f, 0.47f);
            }
        }

        private static readonly Color CRed = ColorOf(BlockColor.Red), CBlue = ColorOf(BlockColor.Blue), CYellow = ColorOf(BlockColor.Yellow),
            CGreen = ColorOf(BlockColor.Green), CPurple = ColorOf(BlockColor.Purple), CCyan = ColorOf(BlockColor.Cyan), CGray = ColorOf(BlockColor.Gray);

        private Image R(RectTransform p, float x, float y, float w, float h, Color c, float rot = 0f, Sprite s = null)
        {
            Image i = Img(p, "r", s ?? Round(), c, new Vector2(w, h), new Vector2(0.5f, 0.5f), new Vector2(x, y));
            if ((s ?? Round()) == Round()) i.type = Image.Type.Sliced;
            if (rot != 0f) i.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
            return i;
        }

        private Image Flat(RectTransform p, float x, float y, float w, float h, Color c, float rot = 0f)
        {
            Image i = Img(p, "f", null, c, new Vector2(w, h), new Vector2(0.5f, 0.5f), new Vector2(x, y));
            if (rot != 0f) i.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
            return i;
        }

        private void D(RectTransform p, float x, float y, float d, Color c) { Img(p, "d", HudSkin.Disc, c, new Vector2(d, d), new Vector2(0.5f, 0.5f), new Vector2(x, y)); }
        private void Ring(RectTransform p, float x, float y, float d, Color c) { Img(p, "o", HudSkin.Ring, c, new Vector2(d, d), new Vector2(0.5f, 0.5f), new Vector2(x, y)); }

        private void G(RectTransform p, float x, float y, string s, int size, Color c, float rot = 0f)
        {
            Text t = Txt(p, "g", size, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(size * 3f, size * 1.6f), c, false);
            t.text = s;
            if (rot != 0f) t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        /// <summary>A game block: a rounded tile with a lighter inset, like the blocks on the tray.</summary>
        private void Block(RectTransform p, float x, float y, float s, Color c)
        {
            R(p, x, y - s * 0.05f, s, s, c * 0.7f + new Color(0f, 0f, 0f, 0.3f));
            R(p, x, y, s, s * 0.94f, c);
            R(p, x, y + s * 0.04f, s * 0.5f, s * 0.42f, new Color(1f, 1f, 1f, 0.28f));
        }

        private void DrawIcon(RectTransform p, int id)
        {
            Color brass = new Color(0.86f, 0.66f, 0.28f), cream = new Color(1f, 0.96f, 0.86f), dark = Dark;
            switch (id)
            {
                case 100:
                case MechanicGuide.Basics:
                    Block(p, -30f, 0f, 46f, CBlue); IconArrow(p, -2f, 0f, 34f, 0f, 7f, dark); R(p, 50f, 0f, 12f, 66f, CBlue); break;
                case 101:
                    D(p, -32f, -26f, 38f, CRed); Flat(p, 0f, 0f, 80f, 6f, new Color(1f, 0.6f, 0.3f), 40f);
                    Img(p, "gear", HudSkin.Gear, brass, new Vector2(52f, 52f), new Vector2(0.5f, 0.5f), new Vector2(30f, 26f)); break;
                case 102:
                    D(p, -38f, 0f, 30f, new Color(1f, 0.6f, 0.1f)); D(p, 0f, 0f, 30f, new Color(1f, 0.6f, 0.1f)); D(p, 38f, 0f, 30f, new Color(0.6f, 0.64f, 0.72f)); break;
                case 103:
                    Img(p, "star", HudSkin.Star, new Color(1f, 0.82f, 0.25f), new Vector2(84f, 84f), new Vector2(0.5f, 0.5f), Vector2.zero); break;
                case MechanicGuide.Scrap:
                    R(p, 0f, 0f, 80f, 80f, CGray);
                    for (int k = -1; k <= 1; k++) Flat(p, k * 22f, 0f, 8f, 96f, new Color(0.3f, 0.31f, 0.34f), 45f);
                    D(p, -28f, 28f, 10f, cream); D(p, 28f, 28f, 10f, cream); D(p, -28f, -28f, 10f, cream); D(p, 28f, -28f, 10f, cream); break;
                case MechanicGuide.Big:
                    Block(p, 0f, 0f, 88f, CBlue); Flat(p, 0f, 0f, 3f, 80f, new Color(0f, 0f, 0f, 0.35f)); Flat(p, 0f, 0f, 80f, 3f, new Color(0f, 0f, 0f, 0.35f)); break;
                case MechanicGuide.Arrow:
                    Block(p, 0f, 0f, 80f, CYellow); IconArrow(p, 0f, 0f, 30f, 0f, 7f, dark); IconArrow(p, 0f, 0f, -30f, 0f, 7f, dark); break;
                case MechanicGuide.Tnt:
                    R(p, -4f, -8f, 72f, 56f, CRed); G(p, -4f, -8f, "TNT", 22, Color.white); Flat(p, 26f, 30f, 5f, 22f, new Color(0.4f, 0.25f, 0.1f), -30f);
                    D(p, 34f, 42f, 18f, new Color(1f, 0.85f, 0.3f)); break;
                case MechanicGuide.Layers:
                    R(p, 0f, 0f, 100f, 100f, brass); R(p, 0f, 0f, 72f, 72f, CGray); R(p, 0f, 0f, 44f, 44f, CRed); break;
                case MechanicGuide.Screw:
                    D(p, 0f, 0f, 78f, brass); D(p, 0f, 0f, 60f, new Color(0.95f, 0.78f, 0.4f)); Flat(p, 0f, 0f, 54f, 10f, dark, 45f); break;
                case MechanicGuide.Chain:
                    Flat(p, 0f, 0f, 50f, 8f, dark);
                    D(p, -28f, 0f, 48f, brass); Flat(p, -28f, 0f, 32f, 7f, dark, 45f); D(p, 28f, 0f, 48f, brass); Flat(p, 28f, 0f, 32f, 7f, dark, 45f); break;
                case MechanicGuide.Ice:
                    Block(p, 0f, 0f, 76f, CBlue); R(p, 0f, 0f, 90f, 90f, new Color(0.85f, 0.97f, 1f, 0.6f)); G(p, 0f, -4f, "*", 56, Color.white); break;
                case MechanicGuide.Crate:
                    R(p, 0f, 0f, 82f, 82f, new Color(0.62f, 0.42f, 0.2f)); Flat(p, 0f, 0f, 100f, 7f, new Color(0.4f, 0.26f, 0.12f), 45f);
                    Flat(p, 0f, 0f, 100f, 7f, new Color(0.4f, 0.26f, 0.12f), -45f); G(p, 0f, 0f, "?", 36, cream); break;
                case MechanicGuide.Prism:
                    Block(p, -21f, 21f, 38f, CRed); Block(p, 21f, 21f, 38f, CBlue); Block(p, -21f, -21f, 38f, CYellow); Block(p, 21f, -21f, 38f, CGreen); break;
                case MechanicGuide.Key:
                    Block(p, -22f, 4f, 64f, CYellow); Ring(p, -22f, 14f, 26f, dark); Flat(p, -22f, -6f, 6f, 22f, dark);
                    Img(p, "lock", HudSkin.Padlock, new Color(1f, 0.82f, 0.35f), new Vector2(50f, 50f), new Vector2(0.5f, 0.5f), new Vector2(32f, -22f)); break;
                case MechanicGuide.Shutter:
                    R(p, 0f, -14f, 96f, 18f, new Color(0.35f, 0.36f, 0.4f)); D(p, -24f, 20f, 26f, new Color(0.3f, 0.9f, 0.4f)); D(p, 24f, 20f, 26f, new Color(1f, 0.6f, 0.15f)); break;
                case MechanicGuide.Pierce:
                    R(p, 4f, 0f, 30f, 84f, CGray); R(p, 32f, 0f, 30f, 84f, brass); IconArrow(p, -50f, 0f, 52f, 0f, 8f, new Color(1f, 0.55f, 0.2f)); break;
                case MechanicGuide.Steam:
                    Ring(p, 0f, 4f, 86f, brass); Flat(p, 8f, 14f, 6f, 34f, CRed, -35f); G(p, 0f, -24f, "+2", 24, new Color(0.85f, 0.4f, 0.05f)); break;
                case MechanicGuide.Weld:
                    Block(p, -24f, 0f, 46f, CRed); Block(p, 24f, 0f, 46f, CBlue); D(p, 0f, 0f, 22f, brass); D(p, 0f, 0f, 10f, dark); break;
                case MechanicGuide.Peel:
                    Block(p, 0f, 0f, 82f, CYellow); Block(p, 0f, 0f, 34f, CBlue); break;
                case MechanicGuide.Portal:
                    Ring(p, -28f, -12f, 50f, new Color(0.3f, 0.85f, 1f)); Ring(p, 28f, 18f, 50f, new Color(0.3f, 0.85f, 1f));
                    Block(p, -28f, -12f, 22f, CRed); IconArrow(p, -10f, -4f, 12f, 8f, 5f, dark); break;
                case MechanicGuide.Magnet:
                    R(p, -22f, 6f, 18f, 62f, CRed); R(p, 22f, 6f, 18f, 62f, CRed); R(p, 0f, -24f, 62f, 18f, CRed);
                    R(p, -22f, 38f, 18f, 14f, new Color(0.85f, 0.86f, 0.9f)); R(p, 22f, 38f, 18f, 14f, new Color(0.85f, 0.86f, 0.9f)); break;
                case MechanicGuide.Carriage:
                    Flat(p, 0f, -8f, 108f, 6f, brass); Block(p, -36f, 14f, 30f, CPurple); Block(p, 0f, 14f, 30f, CBlue); Block(p, 36f, 14f, 30f, CGreen);
                    IconArrow(p, -30f, -32f, 30f, -32f, 6f, dark); break;
                case MechanicGuide.Ratchet:
                    R(p, 0f, 0f, 84f, 84f, new Color(0.22f, 0.22f, 0.25f)); IconArrow(p, 0f, -30f, 0f, 30f, 10f, new Color(1f, 0.85f, 0.3f)); break;
                case MechanicGuide.Repulsor:
                    Ring(p, 0f, 0f, 96f, new Color(0.95f, 0.35f, 0.3f, 0.7f)); D(p, 0f, 0f, 36f, CRed); IconArrow(p, 22f, 0f, 50f, 0f, 6f, dark); IconArrow(p, -22f, 0f, -50f, 0f, 6f, dark); break;
                case MechanicGuide.Coil:
                    D(p, -18f, 0f, 48f, CBlue); D(p, 18f, 0f, 48f, CRed); Ring(p, 0f, 0f, 100f, brass); IconArrow(p, -6f, -34f, 30f, -34f, 5f, dark); IconArrow(p, 6f, 34f, -30f, 34f, 5f, dark); break;
                case MechanicGuide.Mega:
                    D(p, -36f, -10f, 28f, CRed); D(p, -10f, -10f, 28f, CRed); G(p, 12f, -10f, "=", 26, dark); D(p, 38f, -10f, 40f, CRed); Ring(p, 38f, -10f, 52f, new Color(1f, 0.8f, 0.4f));
                    Flat(p, 38f, 26f, 6f, 36f, new Color(1f, 0.55f, 0.3f)); break;
                case MechanicGuide.Overdrive:
                    Block(p, -34f, 8f, 30f, CGreen); Block(p, 0f, 8f, 30f, CGreen); Block(p, 34f, 8f, 30f, CGreen); G(p, 0f, -30f, "x3", 26, new Color(0.85f, 0.4f, 0.05f)); break;
                default:
                    Block(p, 0f, 0f, 70f, CGray); break;
            }
        }

        // ------------------------------------------------------------------ test hooks

        /// <summary>Test hook: screen position (pixels, origin top-left) of the START / RESUME / CLOSE button.</summary>
        public bool PrimaryButtonPoint(out Vector2 p)
        {
            p = Vector2.zero;
            if (!IsOpen) return false;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, primaryBtn.transform.position);
            p = new Vector2(sp.x, Screen.height - sp.y);
            return true;
        }

        /// <summary>Test hook: screen position of the NEXT button (false when there is no next page).</summary>
        public bool NextButtonPoint(out Vector2 p)
        {
            p = Vector2.zero;
            if (!IsOpen || !nextBtn.gameObject.activeSelf) return false;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, nextBtn.transform.position);
            p = new Vector2(sp.x, Screen.height - sp.y);
            return true;
        }

        // ------------------------------------------------------------------ small ui helpers

        private static Sprite round;

        /// <summary>A plain white rounded rectangle (9-sliced) so every panel can take a clean bright colour.</summary>
        private static Sprite Round()
        {
            if (round != null) return round;
            const int n = 64; const float r = 18f;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255f);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            t.SetPixels32(px); t.Apply();
            round = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return round;
        }

        private Image Img(RectTransform parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 anchor, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            if (sprite != null && sprite == round) img.pixelsPerUnitMultiplier = Mathf.Max(1f, 44f / Mathf.Max(1f, Mathf.Min(size.x, size.y)));
            return img;
        }

        private Text Txt(RectTransform parent, string name, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, Color color, bool wrap)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.alignment = align; t.color = color; t.raycastTarget = false;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = wrap ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            if (wrap) { t.resizeTextForBestFit = true; t.resizeTextMaxSize = size; t.resizeTextMinSize = Mathf.Max(18, size - 18); }
            return t;
        }

        private Button Btn(RectTransform parent, string name, string label, int fontSize, Color tint, Vector2 anchor, Vector2 pos, Vector2 size, Action click)
        {
            Image img = Img(parent, name, Round(), tint, size, anchor, pos);
            img.type = Image.Type.Sliced; img.raycastTarget = true;
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            cb.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            b.colors = cb;
            b.onClick.AddListener(delegate { if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Click, 1f, 0.7f); if (click != null) click(); });
            Text t = Txt(img.rectTransform, "Label", fontSize, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size, Color.white, false);
            t.text = label;
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.05f, 0.1f, 0.25f, 0.45f); o.effectDistance = new Vector2(1.5f, -1.5f);
            return b;
        }
    }
}
