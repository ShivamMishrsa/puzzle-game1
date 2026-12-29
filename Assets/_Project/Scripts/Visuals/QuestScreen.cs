using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// "Quests": three tabs. DAILY - today's three missions and the bonus for all three. TOWNS - each town's four side
    /// quests from its townsperson (arrows go through the towns reached). CHESTS - open bronze, silver and gold chests
    /// with keys; opening plays a little show (the chest shakes, bursts open, the loot pops out). Built from code.
    /// </summary>
    public sealed class QuestScreen : MonoBehaviour
    {
        public bool IsOpen { get { return panel != null && panel.gameObject.activeSelf; } }

        private sealed class Row
        {
            public RectTransform root;
            public Image bg, icon, barFill, btnImg;
            public Text title, desc, barText, btnText;
            public Button btn;
            public Image[] chipIcon = new Image[4];
            public Text[] chipText = new Text[4];
            public Quests.Quest quest;
        }

        private sealed class ChestCard
        {
            public Image icon, btnImg;
            public Text keys, btnText;
            public Quests.Chest kind;
        }

        private Font font;
        private RectTransform panel, card, dailyPage, townPage, chestPage, show;
        private readonly Image[] tabImg = new Image[3];
        private readonly Text[] tabText = new Text[3];
        private readonly List<Row> dailyRows = new List<Row>(), townRows = new List<Row>();
        private readonly List<ChestCard> chests = new List<ChestCard>();
        private Text townName, townWho, townNote, dailyClock, coinText, gemText, showTitle, showNote;
        private Image townFace, townDisc, showChest, showRays;
        private Button prevBtn, nextBtn;
        private readonly Image[] showChipIcon = new Image[6];
        private readonly Text[] showChipText = new Text[6];
        private int tab, town = 1;
        private float showT = -1f;
        private Quests.Chest showKind;
        private Economy.Reward showReward;

        private static readonly Color Ink = new Color(0.13f, 0.16f, 0.27f);
        private static readonly Color Soft = new Color(0.4f, 0.45f, 0.58f);
        private static readonly Color Tile = new Color(0.95f, 0.91f, 0.82f);
        private static readonly Color Blue = new Color(0.27f, 0.47f, 0.88f);
        private static readonly Color Green = new Color(0.3f, 0.72f, 0.36f);
        private static readonly Color Grey = new Color(0.68f, 0.7f, 0.74f);
        private static readonly Color Orange = new Color(0.96f, 0.62f, 0.16f);

        // ------------------------------------------------------------------ build

        public void Build(RectTransform root, Font f)
        {
            font = f;
            panel = NewRect(root, "QuestPanel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(panel);
            Image dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.06f, 0.15f, 0.86f);
            dim.raycastTarget = true;

            Image c = Img(panel, "Card", Round(), new Color(1f, 0.99f, 0.96f), new Vector2(980f, 1660f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f));
            c.type = Image.Type.Sliced;
            card = c.rectTransform;
            Image band = Img(card, "Ribbon", Round(), Blue, new Vector2(700f, 116f), new Vector2(0.5f, 1f), new Vector2(0f, -10f));
            band.type = Image.Type.Sliced;
            Text title = Txt(band.rectTransform, 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(680f, 110f), Color.white);
            title.text = "QUESTS";
            Shadow ts = title.gameObject.AddComponent<Shadow>(); ts.effectColor = new Color(0f, 0.1f, 0.3f, 0.6f); ts.effectDistance = new Vector2(0f, -4f);

            string[] names = { "DAILY", "TOWNS", "CHESTS" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                Text lbl;
                Button b = Btn(card, names[i], 36, Blue, new Vector2(0.5f, 1f), new Vector2((i - 1) * 300f, -185f), new Vector2(284f, 84f), out lbl);
                b.onClick.AddListener(delegate { tab = k; Refresh(); });
                tabImg[i] = b.GetComponent<Image>();
                tabText[i] = lbl;
            }

            dailyPage = Page("Daily");
            townPage = Page("Towns");
            chestPage = Page("Chests");
            BuildDaily();
            BuildTowns();
            BuildChests();
            BuildShow();

            Text cl;
            Button close = Btn(card, "CLOSE", 44, Orange, new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(420f, 100f), out cl);
            close.onClick.AddListener(Hide);

            SaveGame.Changed += delegate { if (IsOpen) Refresh(); };
            panel.gameObject.SetActive(false);
        }

        private RectTransform Page(string name)
        {
            RectTransform p = NewRect(card, name, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(980f, 10f));
            p.pivot = new Vector2(0.5f, 1f);
            return p;
        }

        private Row MakeRow(RectTransform parent, float y, float h)
        {
            Row r = new Row();
            r.bg = Img(parent, "Row", Round(), Tile, new Vector2(900f, h), new Vector2(0.5f, 1f), new Vector2(0f, y - h * 0.5f));
            r.bg.type = Image.Type.Sliced;
            r.root = r.bg.rectTransform;
            r.icon = Img(r.root, "Icon", Economy.Icon("quest"), Color.white, new Vector2(96f, 96f), new Vector2(0f, 0.5f), new Vector2(70f, 10f));
            r.title = Txt(r.root, 34, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(390f, -34f), new Vector2(520f, 44f), Ink);
            r.desc = Txt(r.root, 23, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(390f, -88f), new Vector2(520f, 64f), Soft);
            r.desc.fontStyle = FontStyle.Normal; r.desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            Image track = Img(r.root, "Bar", Round(), new Color(0.84f, 0.81f, 0.75f), new Vector2(330f, 30f), new Vector2(0f, 0f), new Vector2(295f, 34f));
            track.type = Image.Type.Sliced;
            r.barFill = Img(track.rectTransform, "Fill", Round(), Green, new Vector2(330f, 30f), new Vector2(0f, 0.5f), Vector2.zero);
            r.barFill.type = Image.Type.Sliced;
            r.barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            r.barText = Txt(track.rectTransform, 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(330f, 30f), Ink);
            for (int i = 0; i < 4; i++)
            {
                r.chipIcon[i] = Img(r.root, "Icon", null, Color.white, new Vector2(40f, 40f), new Vector2(0f, 0f), new Vector2(492f + i * 58f, 52f));
                r.chipText[i] = Txt(r.root, 20, TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(492f + i * 58f, 20f), new Vector2(60f, 26f), new Color(0.55f, 0.35f, 0.05f));
            }
            Text bt;
            r.btn = Btn(r.root, "CLAIM", 30, Green, new Vector2(1f, 0.5f), new Vector2(-95f, 0f), new Vector2(160f, 84f), out bt);
            r.btnText = bt;
            r.btnImg = r.btn.GetComponent<Image>();
            Row me = r;
            r.btn.onClick.AddListener(delegate { OnClaim(me); });
            return r;
        }

        private void BuildDaily()
        {
            Txt(dailyPage, 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(880f, 40f), Soft).text = "Three new missions every day!";
            for (int i = 0; i < 4; i++) dailyRows.Add(MakeRow(dailyPage, -300f - i * 262f, 240f));
            dailyClock = Txt(dailyPage, 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -1362f), new Vector2(880f, 40f), Soft);
        }

        private void BuildTowns()
        {
            Text t;
            prevBtn = Btn(townPage, "<", 50, Blue, new Vector2(0.5f, 1f), new Vector2(-400f, -330f), new Vector2(90f, 90f), out t);
            prevBtn.onClick.AddListener(delegate { Step(-1); });
            nextBtn = Btn(townPage, ">", 50, Blue, new Vector2(0.5f, 1f), new Vector2(400f, -330f), new Vector2(90f, 90f), out t);
            nextBtn.onClick.AddListener(delegate { Step(1); });
            townDisc = Img(townPage, "Disc", Disc(), new Color(1f, 0.9f, 0.7f), new Vector2(120f, 120f), new Vector2(0.5f, 1f), new Vector2(-270f, -330f));
            townFace = Img(townDisc.rectTransform, "Icon", null, Color.white, new Vector2(124f, 124f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f));
            townName = Txt(townPage, 38, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(50f, -308f), new Vector2(500f, 50f), Ink);
            townName.horizontalOverflow = HorizontalWrapMode.Wrap; townName.verticalOverflow = VerticalWrapMode.Truncate;
            townName.resizeTextForBestFit = true; townName.resizeTextMinSize = 22; townName.resizeTextMaxSize = 38;
            townWho = Txt(townPage, 26, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(60f, -356f), new Vector2(520f, 36f), Soft);
            for (int i = 0; i < 4; i++) townRows.Add(MakeRow(townPage, -410f - i * 236f, 220f));
            townNote = Txt(townPage, 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -760f), new Vector2(860f, 200f), Soft);
            townNote.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void BuildChests()
        {
            Quests.Chest[] kinds = { Quests.Chest.Bronze, Quests.Chest.Silver, Quests.Chest.Gold };
            for (int i = 0; i < 3; i++)
            {
                ChestCard cc = new ChestCard { kind = kinds[i] };
                float y = -270f - i * 360f;
                Image bg = Img(chestPage, "Chest", Round(), Tile, new Vector2(900f, 330f), new Vector2(0.5f, 1f), new Vector2(0f, y - 165f));
                bg.type = Image.Type.Sliced;
                RectTransform r = bg.rectTransform;
                cc.icon = Img(r, "Icon", Economy.Icon(Quests.ChestIcon(kinds[i], false)), Color.white, new Vector2(230f, 230f), new Vector2(0f, 0.5f), new Vector2(150f, 0f));
                Txt(r, 42, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(560f, -60f), new Vector2(560f, 56f), Ink).text = Quests.ChestName(kinds[i]).ToUpper();
                Text h = Txt(r, 24, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(560f, -128f), new Vector2(560f, 70f), Soft);
                h.text = "Inside: " + Quests.ChestHint(kinds[i]) + ".";
                h.fontStyle = FontStyle.Normal; h.horizontalOverflow = HorizontalWrapMode.Wrap;
                Img(r, "Icon", Economy.Icon(Quests.KeyFor(kinds[i])), Color.white, new Vector2(60f, 60f), new Vector2(0f, 0f), new Vector2(320f, 70f));
                cc.keys = Txt(r, 30, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(470f, 70f), new Vector2(240f, 50f), Ink);
                Text bt;
                Button b = Btn(r, "OPEN", 38, Green, new Vector2(1f, 0f), new Vector2(-130f, 70f), new Vector2(220f, 90f), out bt);
                cc.btnText = bt;
                cc.btnImg = b.GetComponent<Image>();
                ChestCard me = cc;
                b.onClick.AddListener(delegate { OnOpen(me); });
                chests.Add(cc);
            }
            Image cw = Img(chestPage, "CoinWallet", Round(), Tile, new Vector2(300f, 70f), new Vector2(0.5f, 1f), new Vector2(-170f, -1370f));
            cw.type = Image.Type.Sliced;
            Img(cw.rectTransform, "Icon", Economy.Icon(Economy.Coin), Color.white, new Vector2(56f, 56f), new Vector2(0f, 0.5f), new Vector2(46f, 0f));
            coinText = Txt(cw.rectTransform, 36, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(190f, 2f), new Vector2(200f, 60f), new Color(0.55f, 0.35f, 0.05f));
            Image gw = Img(chestPage, "GemWallet", Round(), Tile, new Vector2(240f, 70f), new Vector2(0.5f, 1f), new Vector2(150f, -1370f));
            gw.type = Image.Type.Sliced;
            Img(gw.rectTransform, "Icon", Economy.Icon(Economy.Gem), Color.white, new Vector2(56f, 56f), new Vector2(0f, 0.5f), new Vector2(46f, 0f));
            gemText = Txt(gw.rectTransform, 36, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(160f, 2f), new Vector2(160f, 60f), new Color(0.3f, 0.2f, 0.6f));
        }

        /// <summary>The chest-opening show: on top of the card, a tap closes it once the loot is out.</summary>
        private void BuildShow()
        {
            show = NewRect(panel, "ChestShow", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(show);
            Image dim = show.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.04f, 0.12f, 0.96f);
            dim.raycastTarget = true;
            Button b = show.gameObject.AddComponent<Button>();
            b.targetGraphic = dim;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(delegate { if (showT > 1.6f) { show.gameObject.SetActive(false); showT = -1f; Refresh(); } });
            showRays = Img(show, "Rays", Rays(), new Color(1f, 0.9f, 0.45f, 0f), new Vector2(900f, 900f), new Vector2(0.5f, 0.5f), new Vector2(0f, 180f));
            showChest = Img(show, "Icon", null, Color.white, new Vector2(460f, 460f), new Vector2(0.5f, 0.5f), new Vector2(0f, 180f));
            showTitle = Txt(show, 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 520f), new Vector2(900f, 80f), Color.white);
            for (int i = 0; i < showChipIcon.Length; i++)
            {
                float x = (i % 3 - 1) * 260f, y = -170f - (i / 3) * 170f;
                showChipIcon[i] = Img(show, "Icon", null, Color.white, new Vector2(110f, 110f), new Vector2(0.5f, 0.5f), new Vector2(x - 50f, y));
                showChipText[i] = Txt(show, 44, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(x + 70f, y), new Vector2(160f, 60f), new Color(1f, 0.9f, 0.55f));
            }
            showNote = Txt(show, 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -560f), new Vector2(900f, 50f), new Color(0.8f, 0.85f, 1f));
            show.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ show / refresh

        public void Show() { Show(-1); }

        /// <summary>Opens on a tab (0 daily, 1 towns, 2 chests; -1 = the tab with something to claim, else daily).</summary>
        public void Show(int startTab)
        {
            town = LatestTown();
            for (int w = 1; w <= 15; w++) if (Quests.Reached(w) && Quests.TownReady(w) > 0) { town = w; break; }
            if (startTab < 0)
            {
                bool dailyReady = Quests.DailyBonus.Ready;
                foreach (Quests.Quest q in Quests.Daily()) if (q.Ready) dailyReady = true;
                startTab = dailyReady ? 0 : Quests.TownReady(town) > 0 ? 1 : 0;
            }
            tab = startTab;
            show.gameObject.SetActive(false);
            showT = -1f;
            Refresh();
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
        }

        public void Hide() { panel.gameObject.SetActive(false); show.gameObject.SetActive(false); showT = -1f; }

        private static int LatestTown() { int t = 1; for (int w = 1; w <= 15; w++) if (Quests.Reached(w)) t = w; return t; }

        private void Step(int d)
        {
            int last = LatestTown();
            town = Mathf.Clamp(town + d, 1, last);
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < 3; i++)
            {
                tabImg[i].color = i == tab ? Blue : new Color(0.82f, 0.85f, 0.93f);
                tabText[i].color = i == tab ? Color.white : Blue;
            }
            int dReady = Quests.DailyBonus.Ready ? 1 : 0;
            foreach (Quests.Quest q in Quests.Daily()) if (q.Ready) dReady++;
            int tReady = 0;
            for (int w = 1; w <= 15; w++) if (Quests.Reached(w)) tReady += Quests.TownReady(w);
            int keys = SaveGame.Count(Economy.KeyBronze) + SaveGame.Count(Economy.KeySilver) + SaveGame.Count(Economy.KeyGold);
            tabText[0].text = "DAILY" + (dReady > 0 ? " (" + dReady + ")" : "");
            tabText[1].text = "TOWNS" + (tReady > 0 ? " (" + tReady + ")" : "");
            tabText[2].text = "CHESTS" + (keys > 0 ? " (" + keys + ")" : "");
            dailyPage.gameObject.SetActive(tab == 0);
            townPage.gameObject.SetActive(tab == 1);
            chestPage.gameObject.SetActive(tab == 2);
            if (tab == 0) RefreshDaily();
            else if (tab == 1) RefreshTown();
            else RefreshChests();
        }

        private void FillRow(Row r, Quests.Quest q)
        {
            r.quest = q;
            r.root.gameObject.SetActive(q != null);
            if (q == null) return;
            r.title.text = q.title;
            r.desc.text = q.desc;
            int p = q.Progress;
            r.barFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(30f, 330f * p / Mathf.Max(1, q.goal)), 30f);
            r.barText.text = q.deliver != null ? p + " / " + q.goal + " in your bag" : p + " / " + q.goal;
            int k = 0;
            foreach (ItemStack s in q.reward.items) if (k < 4) { Chip(r, k++, s.id, s.n); }
            if (q.reward.xp > 0 && k < 4) Chip(r, k++, "xp", q.reward.xp);
            for (; k < 4; k++) { r.chipIcon[k].enabled = false; r.chipText[k].text = ""; }
            bool claimed = q.Claimed, ready = q.Ready;
            r.btn.gameObject.SetActive(true);
            r.btnText.text = claimed ? "DONE" : ready ? (q.deliver != null ? "GIVE" : "CLAIM") : "...";
            r.btnImg.color = claimed ? Grey : ready ? Green : new Color(0.85f, 0.82f, 0.76f);
            r.bg.color = ready ? new Color(0.88f, 0.97f, 0.86f) : claimed ? new Color(0.92f, 0.92f, 0.9f) : Tile;
            r.icon.sprite = Economy.Icon(claimed ? "quest" : q.reward.items.Count > 0 ? q.reward.items[q.reward.items.Count - 1].id : "quest");
            r.icon.color = claimed ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
        }

        private static void Chip(Row r, int k, string id, int n)
        {
            r.chipIcon[k].sprite = Economy.Icon(id);
            r.chipIcon[k].enabled = r.chipIcon[k].sprite != null;
            r.chipText[k].text = "x" + n;
        }

        private void RefreshDaily()
        {
            List<Quests.Quest> d = Quests.Daily();
            for (int i = 0; i < 3; i++) FillRow(dailyRows[i], i < d.Count ? d[i] : null);
            FillRow(dailyRows[3], Quests.DailyBonus);
            System.DateTime now = System.DateTime.Now;
            System.TimeSpan left = now.Date.AddDays(1) - now;
            dailyClock.text = "New missions in " + left.Hours + "h " + left.Minutes + "m";
        }

        private void RefreshTown()
        {
            int last = LatestTown();
            town = Mathf.Clamp(town, 1, last);
            prevBtn.interactable = town > 1;
            nextBtn.interactable = town < last;
            townName.text = "TOWN " + town + ": " + StoryData.TownName(town).ToUpper();
            townWho.text = "Quests from " + StoryData.TownSpeaker(town);
            string fs = StoryData.FaceSprite(StoryData.TownFace(town));
            townFace.sprite = fs != null ? Resources.Load<Sprite>("Story/" + fs) : null;
            townFace.enabled = townFace.sprite != null;
            List<Quests.Quest> l = Quests.Town(town);
            for (int i = 0; i < townRows.Count; i++) FillRow(townRows[i], i < l.Count ? l[i] : null);
            townNote.text = "";
        }

        private void RefreshChests()
        {
            coinText.text = SaveGame.Coins.ToString("N0");
            gemText.text = SaveGame.Gems.ToString("N0");
            foreach (ChestCard cc in chests)
            {
                int n = SaveGame.Count(Quests.KeyFor(cc.kind));
                Economy.ItemDef kd = Economy.Get(Quests.KeyFor(cc.kind));
                cc.keys.text = "x" + n + "  " + (kd != null ? kd.name : "");
                cc.btnImg.color = n > 0 ? Green : Grey;
                cc.btnText.text = n > 0 ? "OPEN" : "NO KEY";
            }
        }

        // ------------------------------------------------------------------ actions

        private void OnClaim(Row r)
        {
            Quests.Quest q = r.quest;
            if (q == null) return;
            if (q.Claimed) { Say("Already done - great work!"); return; }
            if (!q.Ready)
            {
                Say(q.deliver != null ? "Collect " + (q.goal - q.Progress) + " more first. Win puzzles in this town to find them!" : "Not finished yet: " + q.Progress + " / " + q.goal + ".");
                return;
            }
            if (Quests.Claim(q))
            {
                Say("Quest complete! " + q.title + " - reward collected.");
                if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Win, 1.1f, 0.6f);
            }
            Refresh();
        }

        private void OnOpen(ChestCard cc)
        {
            if (showT >= 0f) return;
            if (SaveGame.Count(Quests.KeyFor(cc.kind)) <= 0)
            {
                Say("You need a " + Economy.Get(Quests.KeyFor(cc.kind)).name + ". " + (cc.kind == Quests.Chest.Bronze ? "Every new puzzle won gives one!" : cc.kind == Quests.Chest.Silver ? "Win each town's 5th puzzle, or finish quests." : "Beat a town's master bomb (its 10th puzzle)."));
                return;
            }
            Economy.Reward r = Quests.Open(cc.kind);
            if (r == null) return;
            showKind = cc.kind;
            showReward = r;
            showT = 0f;
            showTitle.text = Quests.ChestName(cc.kind).ToUpper();
            showChest.sprite = Economy.Icon(Quests.ChestIcon(cc.kind, false));
            showNote.text = "";
            int k = 0;
            foreach (ItemStack s in r.items) if (k < showChipIcon.Length) { showChipIcon[k].sprite = Economy.Icon(s.id); showChipText[k].text = "x" + s.n; k++; }
            if (r.xp > 0 && k < showChipIcon.Length) { showChipIcon[k].sprite = Economy.Icon("xp"); showChipText[k].text = "+" + r.xp; k++; }
            for (int i = 0; i < showChipIcon.Length; i++) { showChipIcon[i].gameObject.SetActive(false); showChipText[i].gameObject.SetActive(false); showChipIcon[i].name = i < k ? "Used" : "Icon"; }
            show.gameObject.SetActive(true);
            show.SetAsLastSibling();
            if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Ratchet, 1f, 0.7f);
        }

        private bool popped;

        private void Update()
        {
            if (showT < 0f || show == null || !show.gameObject.activeSelf) return;
            float before = showT;
            showT += Time.unscaledDeltaTime;
            RectTransform cr = showChest.rectTransform;
            if (showT < 0.8f)
            {
                // the chest shakes harder and harder
                float a = showT / 0.8f;
                cr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(showT * 46f) * 9f * a);
                cr.localScale = Vector3.one * (0.85f + 0.1f * a);
                popped = false;
            }
            else
            {
                if (!popped)
                {
                    popped = true;
                    showChest.sprite = Economy.Icon(Quests.ChestIcon(showKind, true));
                    if (SoundSynth.Instance != null) { SoundSynth.Instance.Play(Sfx.Unlock, 1f, 0.9f); SoundSynth.Instance.Play(Sfx.Ding, 1.2f, 0.6f); }
                }
                float p = Mathf.Clamp01((showT - 0.8f) / 0.25f);
                cr.localRotation = Quaternion.identity;
                cr.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(p * Mathf.PI));
                showRays.color = new Color(1f, 0.9f, 0.45f, 0.55f * Mathf.Clamp01((showT - 0.8f) * 3f));
                showRays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, showT * 20f);
                for (int i = 0; i < showChipIcon.Length; i++)
                {
                    if (showChipIcon[i].name != "Used") continue;
                    float at = 1.0f + i * 0.12f;
                    if (showT >= at && before < at)
                    {
                        showChipIcon[i].gameObject.SetActive(true);
                        showChipText[i].gameObject.SetActive(true);
                        if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Tick, 1.3f + i * 0.08f, 0.5f);
                    }
                    float q = Mathf.Clamp01((showT - at) / 0.2f);
                    showChipIcon[i].rectTransform.localScale = Vector3.one * (q < 1f ? q * 1.2f : 1f);
                }
                if (showT > 1.6f) showNote.text = "Tap to continue";
            }
        }

        private void Say(string msg)
        {
            UIManager ui = FindFirstObjectByType<UIManager>();
            if (ui != null) ui.ShowToast(msg);
        }

        // ------------------------------------------------------------------ QA

        public string QaInfo()
        {
            return "{\"open\":" + (IsOpen ? "true" : "false") + ",\"tab\":" + tab + ",\"town\":" + town + ",\"showing\":" + (show != null && show.gameObject.activeSelf ? "true" : "false")
                + ",\"lastChest\":\"" + (showReward != null ? RewardText(showReward) : "") + "\"}";
        }

        private static string RewardText(Economy.Reward r)
        {
            string s = "";
            foreach (ItemStack i in r.items) s += i.id + "x" + i.n + " ";
            return s + "xp" + r.xp;
        }

        /// <summary>QA: "tab,N", "town,N", "claim,id", "open,bronze|silver|gold", "skip" (end the chest show).</summary>
        public void QaDo(string cmd, string arg)
        {
            int n;
            if (cmd == "tab" && int.TryParse(arg, out n)) { tab = n; Refresh(); }
            else if (cmd == "town" && int.TryParse(arg, out n)) { town = n; tab = 1; Refresh(); }
            else if (cmd == "claim")
            {
                Quests.Quest q = Quests.Find(arg);
                Row r = new Row { quest = q };
                if (q != null) OnClaim(r);
            }
            else if (cmd == "open")
            {
                foreach (ChestCard cc in chests) if (cc.kind.ToString().ToLower() == arg) { OnOpen(cc); break; }
            }
            else if (cmd == "skip") { show.gameObject.SetActive(false); showT = -1f; Refresh(); }
        }

        // ------------------------------------------------------------------ helpers

        private static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; }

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
            im.preserveAspect = name == "Icon";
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

        private Button Btn(RectTransform parent, string label, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, out Text text)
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
            text = t;
            return b;
        }

        private static Sprite round, disc, rays;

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

        private static Sprite Rays()
        {
            if (rays != null) return rays;
            const int S = 256;
            Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[S * S];
            float c = S * 0.5f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / c;
                    float wedge = Mathf.Clamp01(Mathf.Cos(Mathf.Atan2(dy, dx) * 12f) * 2.2f - 0.6f);
                    px[y * S + x] = new Color(1f, 1f, 1f, wedge * Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 5f));
                }
            t.SetPixels32(px);
            t.Apply();
            rays = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return rays;
        }
    }
}
