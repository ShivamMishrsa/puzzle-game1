using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// "Rebuild": one town at a time (arrows go through the towns reached). Its picture starts grey and gets its colour
    /// back as its five landmarks are rebuilt; each landmark row shows the cost (the town's treasure and coins), the
    /// reward and a BUILD button. Landmarks are built in order. Built from code; see <see cref="Rebuild"/>.
    /// </summary>
    public sealed class TownScreen : MonoBehaviour
    {
        public bool IsOpen { get { return panel != null && panel.gameObject.activeSelf; } }

        private sealed class Row
        {
            public Image bg, icon, costIcon, btn, rewardIcon, rewardIcon2;
            public Text name, cost, coins, btnText, reward, reward2, state;
        }

        private Font font;
        private RectTransform panel, card;
        private RawImage picture;
        private Image pictureFrame;
        private Text townName, progress, haveText, doneText, coinText;
        private Image haveIcon;
        private Button prevBtn, nextBtn;
        private readonly Row[] rows = new Row[Rebuild.PerTown];
        private int town = 1;
        private int popRow = -1;
        private float popT;
        private static readonly Color Brown = new Color(0.62f, 0.38f, 0.2f);

        public void Build(RectTransform root, Font f)
        {
            font = f;
            card = UiKit.Card(root, font, "TownPanel", "REBUILD", Brown, out panel);
            Text t;
            prevBtn = UiKit.Btn(card, font, "<", 50, Brown, new Vector2(0.5f, 1f), new Vector2(-400f, -196f), new Vector2(90f, 90f), out t);
            prevBtn.onClick.AddListener(delegate { Step(-1); });
            nextBtn = UiKit.Btn(card, font, ">", 50, Brown, new Vector2(0.5f, 1f), new Vector2(400f, -196f), new Vector2(90f, 90f), out t);
            nextBtn.onClick.AddListener(delegate { Step(1); });
            townName = UiKit.Txt(card, font, 38, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -178f), new Vector2(680f, 50f), UiKit.Ink);
            townName.horizontalOverflow = HorizontalWrapMode.Wrap; townName.verticalOverflow = VerticalWrapMode.Truncate;
            townName.resizeTextForBestFit = true; townName.resizeTextMinSize = 22; townName.resizeTextMaxSize = 38;
            progress = UiKit.Txt(card, font, 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -222f), new Vector2(680f, 34f), UiKit.Soft);

            pictureFrame = UiKit.Panel(card, "Frame", new Color(0.35f, 0.24f, 0.14f), new Vector2(908f, 318f), new Vector2(0.5f, 1f), new Vector2(0f, -420f));
            RectTransform pr = UiKit.NewRect(pictureFrame.rectTransform, "Picture", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(892f, 302f));
            picture = pr.gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            Image band = UiKit.Panel(pictureFrame.rectTransform, "DoneBand", new Color(0.18f, 0.62f, 0.32f, 0.92f), new Vector2(700f, 70f), new Vector2(0.5f, 0f), new Vector2(0f, 50f));
            doneText = UiKit.Txt(band.rectTransform, font, 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(690f, 64f), Color.white);
            doneText.text = "REBUILT!  +" + Rebuild.RebuiltBonusCoins + " coins on every win here";

            Image have = UiKit.Panel(card, "Have", UiKit.Tile, new Vector2(560f, 66f), new Vector2(0.5f, 1f), new Vector2(-170f, -622f));
            haveIcon = UiKit.Img(have.rectTransform, "Icon", null, Color.white, new Vector2(54f, 54f), new Vector2(0f, 0.5f), new Vector2(40f, 0f));
            haveText = UiKit.Txt(have.rectTransform, font, 28, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(320f, 2f), new Vector2(480f, 50f), UiKit.Ink);
            coinText = UiKit.Wallet(card, font, Economy.Coin, new Vector2(300f, -622f), 300f);

            for (int k = 0; k < rows.Length; k++) rows[k] = MakeRow(k, -742f - k * 152f);

            UiKit.Btn(card, font, "CLOSE", 44, UiKit.Orange, new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(420f, 100f), out t).onClick.AddListener(Hide);
            SaveGame.Changed += delegate { if (IsOpen) Refresh(); };
            panel.gameObject.SetActive(false);
        }

        private Row MakeRow(int k, float y)
        {
            Row r = new Row();
            r.bg = UiKit.Panel(card, "Landmark" + k, UiKit.Tile, new Vector2(900f, 140f), new Vector2(0.5f, 1f), new Vector2(0f, y - 70f));
            RectTransform rt = r.bg.rectTransform;
            r.icon = UiKit.Img(rt, "Icon", null, Color.white, new Vector2(118f, 118f), new Vector2(0f, 0.5f), new Vector2(76f, 2f));
            r.name = UiKit.Txt(rt, font, 32, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(390f, -36f), new Vector2(480f, 42f), UiKit.Ink);
            r.state = UiKit.Txt(rt, font, 24, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(390f, -76f), new Vector2(480f, 32f), UiKit.Soft);
            // cost: treasure and coins
            r.costIcon = UiKit.Img(rt, "Icon", null, Color.white, new Vector2(40f, 40f), new Vector2(0f, 0f), new Vector2(172f, 32f));
            r.cost = UiKit.Txt(rt, font, 24, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(232f, 32f), new Vector2(80f, 30f), new Color(0.55f, 0.35f, 0.05f));
            UiKit.Img(rt, "Icon", Economy.Icon(Economy.Coin), Color.white, new Vector2(36f, 36f), new Vector2(0f, 0f), new Vector2(292f, 32f));
            r.coins = UiKit.Txt(rt, font, 24, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(352f, 32f), new Vector2(80f, 30f), new Color(0.55f, 0.35f, 0.05f));
            // reward
            UiKit.Txt(rt, font, 20, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(450f, 32f), new Vector2(80f, 30f), UiKit.Soft).text = "WIN:";
            r.rewardIcon = UiKit.Img(rt, "Icon", Economy.Icon("xp"), Color.white, new Vector2(38f, 38f), new Vector2(0f, 0f), new Vector2(490f, 32f));
            r.reward = UiKit.Txt(rt, font, 22, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(545f, 32f), new Vector2(70f, 30f), new Color(0.45f, 0.3f, 0.7f));
            r.rewardIcon2 = UiKit.Img(rt, "Icon", Economy.Icon(Economy.Gem), Color.white, new Vector2(36f, 36f), new Vector2(0f, 0f), new Vector2(592f, 32f));
            r.reward2 = UiKit.Txt(rt, font, 22, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(640f, 32f), new Vector2(50f, 30f), new Color(0.3f, 0.2f, 0.6f));
            Text bt;
            Button b = UiKit.Btn(rt, font, "BUILD", 30, UiKit.Green, new Vector2(1f, 0.5f), new Vector2(-100f, 0f), new Vector2(170f, 84f), out bt);
            r.btn = b.GetComponent<Image>();
            r.btnText = bt;
            int idx = k;
            b.onClick.AddListener(delegate { OnBuild(idx); });
            return r;
        }

        // ------------------------------------------------------------------ show / refresh

        /// <summary>Opens at a town (0 = the latest town reached, or the first one with a landmark ready to build).</summary>
        public void Show(int world)
        {
            int last = LatestTown();
            if (world <= 0)
            {
                world = last;
                for (int w = 1; w <= last; w++) { int k = Rebuild.Next(w); if (k >= 0 && Rebuild.CanBuild(w, k)) { world = w; break; } }
            }
            town = Mathf.Clamp(world, 1, last);
            popRow = -1;
            Refresh();
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
        }

        public void Hide() { panel.gameObject.SetActive(false); }

        private static int LatestTown() { int t = 1; for (int w = 1; w <= 15; w++) if (Quests.Reached(w)) t = w; return t; }

        private void Step(int d) { town = Mathf.Clamp(town + d, 1, LatestTown()); popRow = -1; Refresh(); }

        private void Refresh()
        {
            int last = LatestTown();
            prevBtn.interactable = town > 1;
            nextBtn.interactable = town < last;
            int built = Rebuild.BuiltCount(town);
            townName.text = "TOWN " + town + ": " + StoryData.TownName(town).ToUpper();
            progress.text = built + " / " + Rebuild.PerTown + " landmarks rebuilt";

            Sprite s = Resources.Load<Sprite>("MapWorlds/world_" + town.ToString("00"));
            Texture tex = s != null ? s.texture : null;
            picture.texture = tex;
            if (tex != null)
            {
                float h = (302f / 892f) * (tex.width / (float)tex.height);
                float v = 0.45f;
                MapScreen map = FindFirstObjectByType<MapScreen>();
                if (map != null) map.VillageHeight01(town, out v);   // centre the picture on the town's village
                picture.uvRect = new Rect(0f, Mathf.Clamp(v - h * 0.5f, 0f, 1f - Mathf.Min(1f, h)), 1f, Mathf.Min(1f, h));
            }
            // the picture's colour comes back as the town is rebuilt
            float p = built / (float)Rebuild.PerTown;
            picture.color = Color.Lerp(new Color(0.42f, 0.42f, 0.46f), Color.white, p * p);
            doneText.transform.parent.gameObject.SetActive(Rebuild.Done(town));

            string tr = Economy.Treasure(town);
            Economy.ItemDef td = Economy.Get(tr);
            haveIcon.sprite = Economy.Icon(tr);
            haveText.text = "You have " + SaveGame.Count(tr) + " " + (td != null ? td.name : "");
            coinText.text = SaveGame.Coins.ToString("N0");

            int next = Rebuild.Next(town);
            for (int k = 0; k < rows.Length; k++)
            {
                Row r = rows[k];
                bool isBuilt = Rebuild.Built(town, k), isNext = k == next;
                r.icon.sprite = Economy.Icon(Rebuild.IconId(town, k));
                r.icon.color = isBuilt ? Color.white : new Color(0.35f, 0.35f, 0.4f, isNext ? 0.75f : 0.45f);
                r.name.text = Rebuild.Name(town, k);
                r.costIcon.sprite = Economy.Icon(tr);
                r.cost.text = "x" + Rebuild.Treasures(k);
                r.coins.text = Rebuild.Coins(k).ToString();
                Economy.Reward rw = Rebuild.RewardOf(k);
                r.reward.text = "+" + rw.xp;
                int gems = rw.Of(Economy.Gem);
                r.rewardIcon2.enabled = gems > 0;
                r.reward2.text = gems > 0 ? "x" + gems : "";
                bool can = isNext && Rebuild.CanBuild(town, k);
                r.state.text = isBuilt ? "Rebuilt - looking good!" : isNext ? (can ? "Ready to build!" : "Collect more to build it") : "Build the one above first";
                r.state.color = isBuilt ? new Color(0.2f, 0.55f, 0.3f) : UiKit.Soft;
                r.btnText.text = isBuilt ? "DONE" : "BUILD";
                r.btn.color = isBuilt ? UiKit.Grey : can ? UiKit.Green : new Color(0.85f, 0.82f, 0.76f);
                r.bg.color = isBuilt ? new Color(0.88f, 0.97f, 0.86f) : can ? new Color(1f, 0.95f, 0.8f) : UiKit.Tile;
            }
        }

        private void OnBuild(int k)
        {
            string nm = Rebuild.Name(town, k);
            if (Rebuild.Built(town, k)) { UiKit.Toast(nm + " is already rebuilt."); return; }
            if (k != Rebuild.Next(town)) { UiKit.Toast("Build " + Rebuild.Name(town, Rebuild.Next(town)) + " first."); return; }
            if (!Rebuild.Affordable(town, k))
            {
                Economy.ItemDef td = Economy.Get(Economy.Treasure(town));
                UiKit.Toast("You need " + Rebuild.Treasures(k) + " " + (td != null ? td.name : "treasures") + " and " + Rebuild.Coins(k) + " coins. Win puzzles in " + StoryData.TownName(town) + "!");
                UiKit.Sound(Sfx.ErrorBuzz, 1f, 0.5f);
                return;
            }
            if (Rebuild.Build(town, k) == null) return;
            popRow = k;
            popT = 0f;
            UiKit.Sound(Sfx.Ratchet, 1f, 0.7f);
            UiKit.Sound(Sfx.Win, 1.15f, 0.6f);
            UiKit.Toast(Rebuild.Done(town) ? StoryData.TownName(town) + " is fully rebuilt! +" + Rebuild.RebuiltBonusCoins + " coins on every win here." : nm + " is rebuilt!");
            Refresh();
        }

        private void Update()
        {
            if (popRow < 0 || !IsOpen) return;
            popT += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(popT / 0.5f);
            rows[popRow].icon.rectTransform.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f));
            rows[popRow].icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(popT * 30f) * 8f * (1f - k));
            if (k >= 1f) { rows[popRow].icon.rectTransform.localScale = Vector3.one; rows[popRow].icon.rectTransform.localRotation = Quaternion.identity; popRow = -1; }
        }

        // ------------------------------------------------------------------ QA

        public string QaInfo() { return "{\"open\":" + (IsOpen ? "true" : "false") + ",\"town\":" + town + ",\"tint\":" + picture.color.r.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "}"; }

        public void QaBuild(int world) { town = Mathf.Clamp(world, 1, 15); Refresh(); int k = Rebuild.Next(town); if (k >= 0) OnBuild(k); }
    }
}
