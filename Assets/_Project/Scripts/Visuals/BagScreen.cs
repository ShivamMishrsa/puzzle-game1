using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// "My Bag": everything the player owns. The explorer's level and experience bar, coins and gems, the bronze, silver
    /// and gold keys, and the treasures of the 15 towns (one not found yet shows as "???"). A tap on anything tells what
    /// it is and where it comes from. Opened from the map (the Bag button or a tap on the coins). Built from code.
    /// </summary>
    public sealed class BagScreen : MonoBehaviour
    {
        public bool IsOpen { get { return panel != null && panel.gameObject.activeSelf; } }

        private Font font;
        private RectTransform panel, card, xpFill;
        private Text levelText, xpText, infoText, coinText, gemText;
        private Image heroFace, heroDisc;
        private readonly Dictionary<string, Text> counts = new Dictionary<string, Text>();
        private readonly Dictionary<string, Image> icons = new Dictionary<string, Image>();
        private readonly Dictionary<string, Text> names = new Dictionary<string, Text>();
        private string selected;

        private static readonly Color Ink = new Color(0.13f, 0.16f, 0.27f);
        private static readonly Color Soft = new Color(0.4f, 0.45f, 0.58f);
        private static readonly Color Tile = new Color(0.95f, 0.91f, 0.82f);
        private static readonly Color Teal = new Color(0.2f, 0.62f, 0.55f);
        private const float XpBarWidth = 560f;

        // ------------------------------------------------------------------ build

        public void Build(RectTransform root, Font f)
        {
            font = f;
            panel = NewRect(root, "BagPanel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one; panel.offsetMin = Vector2.zero; panel.offsetMax = Vector2.zero;
            Image dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.06f, 0.15f, 0.86f);
            dim.raycastTarget = true;

            Image c = Img(panel, "Card", Round(), new Color(1f, 0.99f, 0.96f), new Vector2(980f, 1660f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f));
            c.type = Image.Type.Sliced;
            card = c.rectTransform;

            Image band = Img(card, "Ribbon", Round(), Teal, new Vector2(700f, 116f), new Vector2(0.5f, 1f), new Vector2(0f, -10f));
            band.type = Image.Type.Sliced;
            Text title = Txt(band.rectTransform, 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(680f, 110f), Color.white);
            title.text = "MY BAG";
            Shadow ts = title.gameObject.AddComponent<Shadow>(); ts.effectColor = new Color(0f, 0.2f, 0.15f, 0.6f); ts.effectDistance = new Vector2(0f, -4f);

            // the explorer: hero, level and experience
            heroDisc = Img(card, "HeroDisc", Disc(), Teal, new Vector2(128f, 128f), new Vector2(0.5f, 1f), new Vector2(-370f, -205f));
            heroFace = Img(heroDisc.rectTransform, "Face", null, Color.white, new Vector2(124f, 124f), new Vector2(0.5f, 0.5f), Vector2.zero);
            levelText = Txt(card, 44, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-10f, -172f), new Vector2(560f, 56f), Ink);
            Image track = Img(card, "XpTrack", Round(), new Color(0.86f, 0.84f, 0.8f), new Vector2(XpBarWidth, 34f), new Vector2(0.5f, 1f), new Vector2(-10f, -226f));
            track.type = Image.Type.Sliced;
            Image fill = Img(track.rectTransform, "XpFill", Round(), new Color(0.35f, 0.75f, 0.4f), new Vector2(XpBarWidth, 34f), new Vector2(0f, 0.5f), Vector2.zero);
            fill.type = Image.Type.Sliced;
            xpFill = fill.rectTransform;
            xpFill.pivot = new Vector2(0f, 0.5f);
            xpText = Txt(card, 26, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-10f, -270f), new Vector2(560f, 36f), Soft);

            // coins and gems
            Section("COINS & GEMS", -330f);
            coinText = BigTile(Economy.Coin, new Vector2(-235f, -420f));
            gemText = BigTile(Economy.Gem, new Vector2(235f, -420f));

            // keys
            Section("KEYS", -515f);
            string[] keys = { Economy.KeyBronze, Economy.KeySilver, Economy.KeyGold };
            for (int i = 0; i < keys.Length; i++) SmallTile(keys[i], new Vector2((i - 1) * 300f, -615f), new Vector2(280f, 150f), 76f);

            // the treasures of the 15 towns
            Section("TOWN TREASURES", -725f);
            int k = 0;
            foreach (Economy.ItemDef d in Economy.Items)
            {
                if (d.kind != Economy.Kind.Treasure) continue;
                int col = k % 5, row = k / 5;
                SmallTile(d.id, new Vector2((col - 2) * 184f, -830f - row * 190f), new Vector2(172f, 178f), 84f);
                k++;
            }

            infoText = Txt(card, 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -1430f), new Vector2(900f, 110f), Ink);
            infoText.horizontalOverflow = HorizontalWrapMode.Wrap; infoText.fontStyle = FontStyle.Normal;

            Button close = Btn(card, "CLOSE", 44, new Color(0.96f, 0.62f, 0.16f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(420f, 112f));
            close.onClick.AddListener(Hide);

            SaveGame.Changed += delegate { if (IsOpen) Refresh(); };
            panel.gameObject.SetActive(false);
        }

        private void Section(string label, float y)
        {
            Text t = Txt(card, 30, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-30f, y), new Vector2(860f, 40f), Teal);
            t.text = label;
            Img(card, "Rule", null, new Color(0.2f, 0.62f, 0.55f, 0.25f), new Vector2(880f, 3f), new Vector2(0.5f, 1f), new Vector2(0f, y - 24f));
        }

        private Text BigTile(string id, Vector2 pos)
        {
            Image bg = Img(card, "Tile_" + id, Round(), Tile, new Vector2(440f, 130f), new Vector2(0.5f, 1f), pos);
            bg.type = Image.Type.Sliced;
            Tap(bg, id);
            Image ic = Img(bg.rectTransform, "Icon", Economy.Icon(id), Color.white, new Vector2(96f, 96f), new Vector2(0f, 0.5f), new Vector2(70f, 0f));
            icons[id] = ic;
            Text n = Txt(bg.rectTransform, 56, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(270f, 4f), new Vector2(240f, 70f), new Color(0.55f, 0.35f, 0.05f));
            counts[id] = n;
            return n;
        }

        private void SmallTile(string id, Vector2 pos, Vector2 size, float icon)
        {
            Image bg = Img(card, "Tile_" + id, Round(), Tile, size, new Vector2(0.5f, 1f), pos);
            bg.type = Image.Type.Sliced;
            Tap(bg, id);
            icons[id] = Img(bg.rectTransform, "Icon", Economy.Icon(id), Color.white, new Vector2(icon, icon), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f));
            Image badge = Img(bg.rectTransform, "Badge", Round(), new Color(0.85f, 0.45f, 0.1f), new Vector2(70f, 42f), new Vector2(1f, 1f), new Vector2(-30f, -20f));
            badge.type = Image.Type.Sliced;
            counts[id] = Txt(badge.rectTransform, 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 42f), Color.white);
            Text nm = Txt(bg.rectTransform, 21, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(size.x - 10f, 44f), Ink);
            nm.horizontalOverflow = HorizontalWrapMode.Wrap; nm.verticalOverflow = VerticalWrapMode.Truncate;
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 15; nm.resizeTextMaxSize = 21;
            names[id] = nm;
        }

        private void Tap(Image bg, string id)
        {
            bg.raycastTarget = true;
            Button b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.onClick.AddListener(delegate { selected = id; Refresh(); if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Tick, 1.2f, 0.4f); });
        }

        // ------------------------------------------------------------------ show

        public void Show()
        {
            selected = null;
            Refresh();
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
        }

        public void Hide() { panel.gameObject.SetActive(false); }

        /// <summary>Has the player reached this town yet (its first level is open)?</summary>
        private static bool Reached(int world) { return world <= 1 || MapScreen.GetStars((world - 1) * 10) > 0 || MapScreen.UnlockAll; }

        private void Refresh()
        {
            int lv = SaveGame.PlayerLevel, xp = SaveGame.Xp;
            int lo = SaveGame.XpForLevel(lv), hi = SaveGame.XpForLevel(lv + 1);
            levelText.text = "EXPLORER LEVEL " + lv;
            xpText.text = (xp - lo) + " / " + (hi - lo) + " XP to level " + (lv + 1);
            xpFill.sizeDelta = new Vector2(Mathf.Max(34f, XpBarWidth * Mathf.Clamp01((xp - lo) / (float)Mathf.Max(1, hi - lo))), 34f);
            bool hero = StoryData.HasHero;
            heroFace.sprite = hero ? Resources.Load<Sprite>("Story/" + StoryData.CurrentHero.sprite) : null;
            heroFace.enabled = heroFace.sprite != null;
            heroDisc.color = hero ? StoryData.CurrentHero.colour : Teal;

            foreach (Economy.ItemDef d in Economy.Items)
            {
                int n = SaveGame.Count(d.id);
                Text t;
                if (counts.TryGetValue(d.id, out t)) t.text = d.kind == Economy.Kind.Currency ? n.ToString("N0") : "x" + n;
                bool known = d.kind != Economy.Kind.Treasure || n > 0 || Reached(d.world);
                Image ic;
                if (icons.TryGetValue(d.id, out ic)) ic.color = known ? (n > 0 || d.kind == Economy.Kind.Currency ? Color.white : new Color(1f, 1f, 1f, 0.45f)) : new Color(0.15f, 0.15f, 0.2f, 0.35f);
                Text nm;
                if (names.TryGetValue(d.id, out nm)) nm.text = known ? d.name : "???";
            }

            Economy.ItemDef s = selected != null ? Economy.Get(selected) : null;
            if (s == null) infoText.text = "Win puzzles to fill your bag. Tap anything to learn more.";
            else if (s.kind == Economy.Kind.Treasure && SaveGame.Count(s.id) == 0 && !Reached(s.world))
                infoText.text = "??? - a treasure of World " + s.world + ". Reach that town to find it!";
            else infoText.text = s.name.ToUpper() + ": " + s.desc + (s.kind == Economy.Kind.Key ? " Open chests with it in Quests > Chests." : s.kind == Economy.Kind.Treasure ? " Rebuild its town with it (Town on the map), or bring it to the townsfolk (Quests > Towns)." : "");
        }

        /// <summary>QA hook: what the bag shows.</summary>
        public string QaInfo()
        {
            return "{\"open\":" + (IsOpen ? "true" : "false") + ",\"level\":\"" + levelText.text + "\",\"xp\":\"" + xpText.text + "\",\"coins\":\"" + coinText.text + "\",\"gems\":\"" + gemText.text + "\"}";
        }

        // ------------------------------------------------------------------ helpers

        private static RectTransform NewRect(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        private static Image Img(RectTransform parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 anchor, Vector2 pos)
        {
            RectTransform r = NewRect(parent, name, anchor, pos, size);
            Image im = r.gameObject.AddComponent<Image>();
            im.sprite = sprite; im.color = color; im.raycastTarget = false;
            im.preserveAspect = sprite != null && name == "Icon";
            return im;
        }

        private Text Txt(RectTransform parent, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, Color color)
        {
            RectTransform r = NewRect(parent, "Text", anchor, pos, box);
            Text t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.alignment = align; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private Button Btn(RectTransform parent, string label, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            Image im = Img(parent, label + "Button", Round(), color, box, anchor, pos);
            im.type = Image.Type.Sliced;
            im.raycastTarget = true;
            Button b = im.gameObject.AddComponent<Button>();
            b.targetGraphic = im;
            Text t = Txt(im.rectTransform, size, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, box, Color.white);
            t.text = label;
            Shadow sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.25f);
            sh.effectDistance = new Vector2(0f, -3f);
            return b;
        }

        private static Sprite round, disc;

        private static Sprite Round()
        {
            if (round != null) return round;
            const int S = 72, R = 28;
            Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(R - d + 0.5f));
                }
            t.SetPixels32(px);
            t.Apply();
            round = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
            return round;
        }

        private static Sprite Disc()
        {
            if (disc != null) return disc;
            const int S = 96;
            Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[S * S];
            float c = S * 0.5f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                    px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(c - 1f - d + 0.5f));
                }
            t.SetPixels32(px);
            t.Apply();
            disc = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return disc;
        }
    }
}
