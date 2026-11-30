using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// "How to play" cards: a briefing before each level (goal, moves / slots / clock, tip and a card for every mechanic the
    /// player meets for the first time), a review of the current level ("?" button) and the full Guide (settings menu).
    /// Everything is built from code on the 1080x1920 canvas, like the rest of the HUD.
    /// </summary>
    public sealed class BriefingScreen : MonoBehaviour
    {
        public event Action Closed;
        public event Action SkipAllClicked;

        public enum Mode { Level, Review, Guide }

        private struct Page
        {
            public bool overview;
            public MechanicGuide.Info[] cards;
        }

        private static readonly Color Parchment = new Color(1f, 0.97f, 0.9f);
        private static readonly Color Ink = new Color(0.24f, 0.15f, 0.08f);
        private static readonly Color Brass = new Color(0.5f, 0.3f, 0.04f);

        private RectTransform panel;
        private Font font;
        private Text titleText, pageText;
        private Button prevBtn, nextBtn, primaryBtn, skipBtn;
        private Text primaryLabel;

        private RectTransform overviewGroup;
        private Text goalText, tipText, alsoText, starsText;
        private Text[] statLabel = new Text[3], statValue = new Text[3];

        private sealed class CardSlot
        {
            public RectTransform root;
            public Image badge;
            public Text tag, name, what, how;
        }
        private CardSlot[] slots = new CardSlot[2];

        private readonly List<Page> pages = new List<Page>();
        private int pageIndex;
        private Mode mode;
        private LevelDefinition def;
        private int newMask, presentMask;

        public bool IsOpen { get { return panel != null && panel.gameObject.activeSelf; } }

        // ------------------------------------------------------------------ build

        public void Build(RectTransform root, Font f)
        {
            font = f;
            GameObject dim = new GameObject("BriefingPanel", typeof(RectTransform));
            dim.transform.SetParent(root, false);
            panel = dim.GetComponent<RectTransform>();
            panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one; panel.offsetMin = Vector2.zero; panel.offsetMax = Vector2.zero;
            Image dimImg = dim.AddComponent<Image>();
            dimImg.color = new Color(0.03f, 0.03f, 0.06f, 0.82f);
            dimImg.raycastTarget = true; // blocks the board while a card is open

            Image card = MakeImage(panel, "Card", HudSkin.Plate, new Color(0.96f, 0.9f, 0.76f), new Vector2(1000f, 1560f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f));
            card.type = Image.Type.Sliced;
            RectTransform cr = card.rectTransform;

            titleText = MakeText(cr, "Title", 58, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(920f, 130f), Ink, true);
            titleText.resizeTextMinSize = 30;

            // ---- overview (goal / stats / tip) ----
            overviewGroup = new GameObject("Overview", typeof(RectTransform)).GetComponent<RectTransform>();
            overviewGroup.SetParent(cr, false);
            overviewGroup.anchorMin = Vector2.zero; overviewGroup.anchorMax = Vector2.one; overviewGroup.offsetMin = Vector2.zero; overviewGroup.offsetMax = Vector2.zero;
            MakeText(overviewGroup, "GoalLabel", 34, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0f, -195f), new Vector2(880f, 50f), Brass, false).text = "GOAL";
            goalText = MakeText(overviewGroup, "Goal", 38, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(880f, 210f), Ink, true);
            string[] labels = { "MOVES", "SLOTS", "CLOCK" };
            for (int i = 0; i < 3; i++)
            {
                Image plate = MakeImage(overviewGroup, "Stat" + i, HudSkin.Plate, new Color(0.2f, 0.16f, 0.12f), new Vector2(280f, 140f), new Vector2(0.5f, 1f), new Vector2(-300f + 300f * i, -540f));
                plate.type = Image.Type.Sliced;
                statLabel[i] = MakeText(plate.rectTransform, "Label", 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(260f, 40f), new Color(0.95f, 0.8f, 0.45f), false);
                statLabel[i].text = labels[i];
                statValue[i] = MakeText(plate.rectTransform, "Value", 58, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(260f, 80f), new Color(1f, 0.74f, 0.25f), false);
            }
            starsText = MakeText(overviewGroup, "Stars", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -660f), new Vector2(900f, 90f), Ink, true);
            MakeText(overviewGroup, "TipLabel", 34, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0f, -745f), new Vector2(880f, 50f), Brass, false).text = "TIP";
            tipText = MakeText(overviewGroup, "Tip", 38, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -890f), new Vector2(880f, 240f), Ink, true);
            alsoText = MakeText(overviewGroup, "Also", 32, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -1160f), new Vector2(880f, 250f), Ink, true);

            // ---- two mechanic cards per page ----
            for (int s = 0; s < 2; s++)
            {
                CardSlot c = new CardSlot();
                Image plate = MakeImage(cr, "MechCard" + s, HudSkin.Plate, Parchment, new Vector2(920f, 560f), new Vector2(0.5f, 1f), new Vector2(0f, -420f - 590f * s));
                plate.type = Image.Type.Sliced;
                c.root = plate.rectTransform;
                c.badge = MakeImage(c.root, "Badge", HudSkin.Plate, Color.gray, new Vector2(250f, 78f), new Vector2(0f, 1f), new Vector2(160f, -62f));
                c.badge.type = Image.Type.Sliced;
                c.tag = MakeText(c.badge.rectTransform, "Tag", 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 70f), Color.white, false);
                c.name = MakeText(c.root, "Name", 46, TextAnchor.MiddleLeft, new Vector2(1f, 1f), new Vector2(-340f, -62f), new Vector2(560f, 80f), Ink, true);
                c.what = MakeText(c.root, "What", 40, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(860f, 140f), Brass, true);
                c.how = MakeText(c.root, "How", 38, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(860f, 250f), Ink, true);
                slots[s] = c;
            }

            pageText = MakeText(cr, "PageText", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 236f), new Vector2(400f, 40f), Brass, false);
            prevBtn = MakeButton(cr, "PrevButton", "< BACK", 34, new Color(0.45f, 0.45f, 0.5f), new Vector2(0.5f, 0f), new Vector2(-340f, 148f), new Vector2(250f, 96f), delegate { GoTo(pageIndex - 1); });
            nextBtn = MakeButton(cr, "NextButton", "NEXT >", 34, new Color(0.25f, 0.5f, 0.96f), new Vector2(0.5f, 0f), new Vector2(340f, 148f), new Vector2(250f, 96f), delegate { GoTo(pageIndex + 1); });
            primaryBtn = MakeButton(cr, "PrimaryButton", "START", 46, new Color(0.2f, 0.68f, 0.35f), new Vector2(0.5f, 0f), new Vector2(0f, 148f), new Vector2(380f, 120f), Finish);
            primaryLabel = primaryBtn.GetComponentInChildren<Text>();
            skipBtn = MakeButton(cr, "SkipButton", "TURN OFF BRIEFINGS", 26, new Color(0.55f, 0.5f, 0.45f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(420f, 52f), delegate
            {
                if (SkipAllClicked != null) SkipAllClicked();
                Finish();
            });
            panel.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ show

        /// <summary>Before a level: optional how-to pages, the overview, then a card for each mechanic the player has not met yet.</summary>
        public void ShowLevel(LevelDefinition d, int unseenMask, int allMask, bool includeHowTo)
        {
            mode = Mode.Level; def = d; newMask = unseenMask; presentMask = allMask;
            pages.Clear();
            if (includeHowTo) AddCardPages(CollectHowTo());
            Page ov = new Page(); ov.overview = true; pages.Add(ov);
            AddCardPages(CollectMask(unseenMask));
            Open();
        }

        /// <summary>The "?" button: the overview plus a card for every mechanic on this level.</summary>
        public void ShowReview(LevelDefinition d, int allMask)
        {
            mode = Mode.Review; def = d; newMask = 0; presentMask = allMask;
            pages.Clear();
            Page ov = new Page(); ov.overview = true; pages.Add(ov);
            AddCardPages(CollectMask(allMask));
            Open();
        }

        /// <summary>Settings > How to play: the basics and every mechanic in the game.</summary>
        public void ShowGuide()
        {
            mode = Mode.Guide; def = null; newMask = 0; presentMask = 0;
            pages.Clear();
            AddCardPages(CollectHowTo());
            AddCardPages(CollectMask((1 << MechanicGuide.Count) - 1));
            Open();
        }

        private static List<MechanicGuide.Info> CollectHowTo()
        {
            List<MechanicGuide.Info> l = new List<MechanicGuide.Info>();
            for (int i = 0; i < MechanicGuide.HowTo.Count; i++) l.Add(MechanicGuide.HowTo[i]);
            return l;
        }

        private static List<MechanicGuide.Info> CollectMask(int mask)
        {
            List<MechanicGuide.Info> l = new List<MechanicGuide.Info>();
            for (int i = 0; i < MechanicGuide.Count; i++)
                if ((mask & (1 << i)) != 0 && MechanicGuide.Get(i) != null) l.Add(MechanicGuide.Get(i));
            return l;
        }

        private void AddCardPages(List<MechanicGuide.Info> list)
        {
            for (int i = 0; i < list.Count; i += 2)
            {
                Page p = new Page();
                p.cards = i + 1 < list.Count ? new MechanicGuide.Info[] { list[i], list[i + 1] } : new MechanicGuide.Info[] { list[i] };
                pages.Add(p);
            }
        }

        private void Open()
        {
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            pageIndex = 0;
            GoTo(0);
        }

        private void Finish()
        {
            panel.gameObject.SetActive(false);
            if (Closed != null) Closed();
        }

        public void Close() { if (IsOpen) Finish(); }

        /// <summary>Hides the cards without raising Closed (a new level is starting).</summary>
        public void Hide() { if (panel != null) panel.gameObject.SetActive(false); }

        private void GoTo(int index)
        {
            pageIndex = Mathf.Clamp(index, 0, pages.Count - 1);
            Page p = pages[pageIndex];
            overviewGroup.gameObject.SetActive(p.overview);
            for (int s = 0; s < 2; s++) slots[s].root.gameObject.SetActive(!p.overview && p.cards != null && s < p.cards.Length);
            if (p.overview) RenderOverview();
            else
            {
                titleText.fontSize = 58;
                if (IsHowToPage(p)) titleText.text = "HOW TO PLAY";
                else if (mode == Mode.Review) titleText.text = "ON THIS LEVEL";
                else if (mode == Mode.Guide) titleText.text = "THE MECHANICS";
                else titleText.text = "NEW HERE";
                for (int s = 0; s < p.cards.Length; s++) RenderCard(slots[s], p.cards[s]);
            }
            pageText.text = pages.Count > 1 ? (pageIndex + 1) + " / " + pages.Count : "";
            prevBtn.gameObject.SetActive(pageIndex > 0);
            nextBtn.gameObject.SetActive(pageIndex < pages.Count - 1);
            primaryLabel.text = mode == Mode.Level ? "START" : (mode == Mode.Review ? "RESUME" : "CLOSE");
            skipBtn.gameObject.SetActive(mode == Mode.Level);
        }

        private static bool IsHowToPage(Page p)
        {
            return p.cards != null && p.cards.Length > 0 && p.cards[0].id >= 100;
        }

        private void RenderOverview()
        {
            bool boss = def.tier != LevelTier.Normal;
            titleText.text = (boss ? (def.tier == LevelTier.ChapterBoss ? "CHAPTER BOSS " : "MINI-BOSS ") : "") + "LEVEL " + def.levelID + "\n" + def.title.ToUpper();
            titleText.fontSize = 50;
            goalText.text = MechanicGuide.GoalText(def);
            statValue[0].text = def.moveLimit.ToString();
            statValue[1].text = def.UnlimitedTrack ? "ANY" : def.maxTrackSlots.ToString();
            statValue[2].text = def.timeLimit > 0 ? def.timeLimit + "s" : "NONE";
            int spare = def.moveLimit - def.parMoves;
            starsText.text = "3 stars: finish in " + def.parMoves + " moves or fewer" + (spare > 0 ? "  (" + spare + " spare moves allowed)" : "");
            tipText.text = !string.IsNullOrEmpty(def.tip) ? def.tip : (string.IsNullOrEmpty(def.hint) ? "Look for the block that frees the others." : def.hint);
            string also = "";
            if (newMask != 0) also += "NEW HERE: " + MechanicGuide.Names(newMask) + "  (see the next page" + (CountBits(newMask) > 2 ? "s" : "") + ")\n";
            int old = presentMask & ~newMask & ~(1 << MechanicGuide.Overdrive) & ~(1 << MechanicGuide.Mega);
            if (old != 0) also += (newMask != 0 ? "ALSO: " : "ON THIS LEVEL: ") + MechanicGuide.Names(old) + "\n";
            if (mode == Mode.Level && also.Length == 0) also = "Nothing new here - the same tools as before.\n";
            if (mode == Mode.Level) also += "Tap  ?  during the level to reread this.";
            alsoText.text = also;
        }

        private static int CountBits(int v) { int c = 0; while (v != 0) { c += v & 1; v >>= 1; } return c; }

        private void RenderCard(CardSlot c, MechanicGuide.Info m)
        {
            c.badge.color = new Color(((m.color >> 16) & 255) / 255f, ((m.color >> 8) & 255) / 255f, (m.color & 255) / 255f);
            c.tag.text = m.tag;
            c.name.text = m.name;
            c.what.text = m.what;
            c.how.text = m.how;
        }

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

        public int PageIndex { get { return pageIndex; } }
        public int PageCount { get { return pages.Count; } }

        // ------------------------------------------------------------------ small ui helpers

        private Image MakeImage(RectTransform parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 anchor, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            return img;
        }

        private Text MakeText(RectTransform parent, string name, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, Color color, bool wrap)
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

        private Button MakeButton(RectTransform parent, string name, string label, int fontSize, Color tint, Vector2 anchor, Vector2 pos, Vector2 size, Action click)
        {
            Image img = MakeImage(parent, name, HudSkin.Plate, tint, size, anchor, pos);
            img.type = Image.Type.Sliced; img.raycastTarget = true;
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            cb.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            b.colors = cb;
            b.onClick.AddListener(delegate { if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Click, 1f, 0.7f); if (click != null) click(); });
            Text t = MakeText(img.rectTransform, "Label", fontSize, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size, Color.white, false);
            t.text = label;
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.04f, 0.05f, 0.1f, 0.9f); o.effectDistance = new Vector2(2f, -2f);
            return b;
        }
    }
}
