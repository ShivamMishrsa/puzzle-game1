using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// "Heroes": the six heroes and their powers. Each tile shows the hero, their power level or the coins to unlock them;
    /// a tap shows the hero's power now and at the next level. Buttons: play as the hero, power them up (coins and, at the
    /// higher levels, gems) or unlock them (coins). Opened from the map (the Heroes button, a tap on the avatar, or
    /// Settings > Change hero). Built from code.
    /// </summary>
    public sealed class HeroScreen : MonoBehaviour
    {
        public bool IsOpen { get { return panel != null && panel.gameObject.activeSelf; } }

        private Font font;
        private RectTransform panel, card;
        private Text coinText, gemText, nameText, tagText, powerText, nowText, nextText, actionLabel, upLabel;
        private Image bigDisc, bigFace;
        private Button actionBtn, upBtn;
        private Image actionImg, upImg;
        private readonly Image[] tiles = new Image[6], rings = new Image[6], faces = new Image[6], discs = new Image[6];
        private readonly Text[] tileInfo = new Text[6];
        private readonly GameObject[] activeTags = new GameObject[6];
        private readonly Image[] pips = new Image[Heroes.MaxLevel];
        private int selected;

        private static readonly Color Ink = new Color(0.13f, 0.16f, 0.27f);
        private static readonly Color Soft = new Color(0.4f, 0.45f, 0.58f);
        private static readonly Color Tile = new Color(0.95f, 0.91f, 0.82f);
        private static readonly Color Orange = new Color(0.95f, 0.55f, 0.2f);
        private static readonly Color Green = new Color(0.3f, 0.72f, 0.36f);
        private static readonly Color Purple = new Color(0.5f, 0.38f, 0.85f);
        private static readonly Color Grey = new Color(0.68f, 0.7f, 0.74f);

        // ------------------------------------------------------------------ build

        public void Build(RectTransform root, Font f)
        {
            font = f;
            panel = NewRect(root, "HeroPanel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one; panel.offsetMin = Vector2.zero; panel.offsetMax = Vector2.zero;
            Image dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.06f, 0.15f, 0.86f);
            dim.raycastTarget = true;

            Image c = Img(panel, "Card", Round(), new Color(1f, 0.99f, 0.96f), new Vector2(980f, 1660f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f));
            c.type = Image.Type.Sliced;
            card = c.rectTransform;

            Image band = Img(card, "Ribbon", Round(), Orange, new Vector2(700f, 116f), new Vector2(0.5f, 1f), new Vector2(0f, -10f));
            band.type = Image.Type.Sliced;
            Text title = Txt(band.rectTransform, 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(680f, 110f), Color.white);
            title.text = "HEROES";
            Shadow ts = title.gameObject.AddComponent<Shadow>(); ts.effectColor = new Color(0.35f, 0.15f, 0f, 0.6f); ts.effectDistance = new Vector2(0f, -4f);

            // wallet
            Image cw = Img(card, "CoinWallet", Round(), Tile, new Vector2(300f, 76f), new Vector2(0.5f, 1f), new Vector2(-170f, -178f));
            cw.type = Image.Type.Sliced;
            Img(cw.rectTransform, "Icon", Economy.Icon(Economy.Coin), Color.white, new Vector2(60f, 60f), new Vector2(0f, 0.5f), new Vector2(46f, 0f));
            coinText = Txt(cw.rectTransform, 40, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(190f, 2f), new Vector2(200f, 60f), new Color(0.55f, 0.35f, 0.05f));
            Image gw = Img(card, "GemWallet", Round(), Tile, new Vector2(240f, 76f), new Vector2(0.5f, 1f), new Vector2(150f, -178f));
            gw.type = Image.Type.Sliced;
            Img(gw.rectTransform, "Icon", Economy.Icon(Economy.Gem), Color.white, new Vector2(60f, 60f), new Vector2(0f, 0.5f), new Vector2(46f, 0f));
            gemText = Txt(gw.rectTransform, 40, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(160f, 2f), new Vector2(160f, 60f), new Color(0.3f, 0.2f, 0.6f));

            for (int i = 0; i < Heroes.Count && i < tiles.Length; i++) BuildTile(i);

            // the selected hero
            Img(card, "Rule", null, new Color(0.95f, 0.55f, 0.2f, 0.3f), new Vector2(880f, 3f), new Vector2(0.5f, 1f), new Vector2(0f, -898f));
            bigDisc = Img(card, "BigDisc", Disc(), Orange, new Vector2(210f, 210f), new Vector2(0.5f, 1f), new Vector2(-335f, -1030f));
            bigFace = Img(bigDisc.rectTransform, "Icon", null, Color.white, new Vector2(214f, 214f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f));
            nameText = Txt(card, 52, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(110f, -950f), new Vector2(640f, 64f), Ink);
            tagText = Txt(card, 26, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(110f, -1012f), new Vector2(640f, 70f), Soft);
            tagText.fontStyle = FontStyle.Normal; tagText.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (int p = 0; p < pips.Length; p++)
                pips[p] = Img(card, "Pip" + p, Disc(), Grey, new Vector2(34f, 34f), new Vector2(0.5f, 1f), new Vector2(-190f + p * 44f, -1100f));
            powerText = Txt(card, 34, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(250f, -1100f), new Vector2(440f, 50f), Orange);
            nowText = Txt(card, 30, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -1205f), new Vector2(860f, 90f), Ink);
            nowText.fontStyle = FontStyle.Normal; nowText.horizontalOverflow = HorizontalWrapMode.Wrap;
            nextText = Txt(card, 28, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -1295f), new Vector2(860f, 90f), Soft);
            nextText.fontStyle = FontStyle.Normal; nextText.horizontalOverflow = HorizontalWrapMode.Wrap;

            actionBtn = Btn(card, "USE", 38, Green, new Vector2(0.5f, 0f), new Vector2(-215f, 222f), new Vector2(410f, 112f), out actionLabel);
            actionImg = actionBtn.GetComponent<Image>();
            actionBtn.onClick.AddListener(OnAction);
            upBtn = Btn(card, "POWER UP", 34, Purple, new Vector2(0.5f, 0f), new Vector2(215f, 222f), new Vector2(410f, 112f), out upLabel);
            upImg = upBtn.GetComponent<Image>();
            upBtn.onClick.AddListener(OnUpgrade);
            Text closeLabel;
            Button close = Btn(card, "CLOSE", 44, new Color(0.96f, 0.62f, 0.16f), new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(420f, 100f), out closeLabel);
            close.onClick.AddListener(Hide);

            SaveGame.Changed += delegate { if (IsOpen) Refresh(); };
            panel.gameObject.SetActive(false);
        }

        private void BuildTile(int i)
        {
            StoryData.Hero h = StoryData.Heroes[i];
            Vector2 pos = new Vector2(((i % 3) - 1) * 300f, -400f - (i / 3) * 330f);
            rings[i] = Img(card, "Ring" + i, Round(), new Color(1f, 0.72f, 0.15f), new Vector2(290f, 318f), new Vector2(0.5f, 1f), pos);
            rings[i].type = Image.Type.Sliced;
            Image t = Img(card, "Hero" + i, Round(), Tile, new Vector2(274f, 302f), new Vector2(0.5f, 1f), pos);
            t.type = Image.Type.Sliced;
            t.raycastTarget = true;
            Button b = t.gameObject.AddComponent<Button>();
            b.targetGraphic = t;
            int idx = i;
            b.onClick.AddListener(delegate { selected = idx; Refresh(); if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Tick, 1.2f, 0.4f); });
            tiles[i] = t;
            discs[i] = Img(t.rectTransform, "Disc", Disc(), h.colour, new Vector2(170f, 170f), new Vector2(0.5f, 1f), new Vector2(0f, -100f));
            faces[i] = Img(discs[i].rectTransform, "Icon", Resources.Load<Sprite>("Story/" + h.sprite), Color.white, new Vector2(176f, 176f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f));
            Txt(t.rectTransform, 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 86f), new Vector2(260f, 46f), Ink).text = h.name;
            tileInfo[i] = Txt(t.rectTransform, 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(260f, 40f), Soft);
            Image tag = Img(t.rectTransform, "Active", Round(), Green, new Vector2(150f, 40f), new Vector2(0.5f, 1f), new Vector2(0f, -4f));
            tag.type = Image.Type.Sliced;
            Txt(tag.rectTransform, 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 40f), Color.white).text = "PLAYING";
            activeTags[i] = tag.gameObject;
        }

        // ------------------------------------------------------------------ show

        public void Show()
        {
            selected = Mathf.Max(0, Heroes.Current);
            Refresh();
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
        }

        public void Hide() { panel.gameObject.SetActive(false); }

        private void Refresh()
        {
            coinText.text = SaveGame.Coins.ToString("N0");
            gemText.text = SaveGame.Gems.ToString("N0");
            int current = Heroes.Current;
            for (int i = 0; i < Heroes.Count && i < tiles.Length; i++)
            {
                int lv = Heroes.Level(i);
                bool owned = lv > 0;
                rings[i].enabled = i == selected;
                activeTags[i].SetActive(i == current);
                faces[i].color = owned ? Color.white : new Color(0.25f, 0.25f, 0.3f, 0.55f);
                discs[i].color = owned ? StoryData.Heroes[i].colour : Grey;
                tileInfo[i].text = owned ? "POWER LV " + lv : "LOCKED - " + Heroes.UnlockCost + " coins";
                tileInfo[i].color = owned ? Soft : new Color(0.7f, 0.35f, 0.1f);
            }

            StoryData.Hero h = StoryData.Heroes[selected];
            int level = Heroes.Level(selected);
            bool have = level > 0;
            bigDisc.color = have ? h.colour : Grey;
            bigFace.sprite = Resources.Load<Sprite>("Story/" + h.sprite);
            bigFace.color = have ? Color.white : new Color(0.25f, 0.25f, 0.3f, 0.6f);
            nameText.text = h.name.ToUpper();
            tagText.text = h.tagline + "  \"" + h.catchphrase + "\"";
            powerText.text = Heroes.PowerName(selected).ToUpper();
            for (int p = 0; p < pips.Length; p++) pips[p].color = p < level ? Orange : Grey;
            nowText.text = have ? "NOW: " + Heroes.Describe(selected, level) + "." : "POWER: " + Heroes.Describe(selected, 1) + ".";
            if (!have) nextText.text = "Unlock " + h.name + " to play with this power.";
            else if (level >= Heroes.MaxLevel) nextText.text = "MAX LEVEL! " + h.name + "'s power is as strong as it gets.";
            else nextText.text = "LEVEL " + (level + 1) + ": " + Heroes.Describe(selected, level + 1) + ".";

            // buttons
            if (!have)
            {
                bool can = Heroes.CanUnlock(selected);
                actionLabel.text = "UNLOCK - " + Heroes.UnlockCost;
                actionImg.color = can ? Orange : Grey;
                upBtn.gameObject.SetActive(false);
                actionBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 222f);
                actionBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 112f);
            }
            else
            {
                bool playing = selected == current;
                actionLabel.text = playing ? "PLAYING" : "PLAY AS " + h.name.ToUpper();
                actionImg.color = playing ? Grey : Green;
                actionBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-215f, 222f);
                actionBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(410f, 112f);
                upBtn.gameObject.SetActive(true);
                if (level >= Heroes.MaxLevel) { upLabel.text = "MAX LEVEL"; upImg.color = Grey; }
                else
                {
                    int gems = Heroes.UpgradeGems(level);
                    upLabel.text = "POWER UP\n" + Heroes.UpgradeCoins(level) + " coins" + (gems > 0 ? " + " + gems + " gems" : "");
                    upImg.color = Heroes.CanUpgrade(selected) ? Purple : Grey;
                }
            }
            actionLabel.rectTransform.sizeDelta = actionBtn.GetComponent<RectTransform>().sizeDelta;
        }

        private void OnAction()
        {
            int level = Heroes.Level(selected);
            string n = StoryData.Heroes[selected].name;
            if (level <= 0)
            {
                if (Heroes.Unlock(selected))
                {
                    Heroes.Select(selected);
                    Say(n + " joins the team!");
                    if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Unlock, 1f, 0.8f);
                }
                else Say("Not enough coins yet: " + Heroes.UnlockCost + " needed. Win puzzles to earn more!");
            }
            else if (selected != Heroes.Current)
            {
                Heroes.Select(selected);
                Say("Now playing as " + n + "! " + StoryData.Heroes[selected].catchphrase);
                if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Ding, 1f, 0.7f);
            }
            Refresh();
        }

        private void OnUpgrade()
        {
            int level = Heroes.Level(selected);
            if (level <= 0 || level >= Heroes.MaxLevel) return;
            if (Heroes.Upgrade(selected))
            {
                Say(Heroes.PowerName(selected) + " is now level " + (level + 1) + "!");
                if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Win, 1.2f, 0.6f);
            }
            else
            {
                int gems = Heroes.UpgradeGems(level);
                Say("You need " + Heroes.UpgradeCoins(level) + " coins" + (gems > 0 ? " and " + gems + " gems" : "") + " for this. Win puzzles to earn more!");
            }
            Refresh();
        }

        private void Say(string msg)
        {
            UIManager ui = GetComponentInParent<UIManager>();
            if (ui == null) ui = FindFirstObjectByType<UIManager>();
            if (ui != null) ui.ShowToast(msg);
        }

        /// <summary>QA hook: what the screen shows.</summary>
        public string QaInfo()
        {
            return "{\"open\":" + (IsOpen ? "true" : "false") + ",\"selected\":" + selected + ",\"action\":\"" + actionLabel.text.Replace("\n", " ") + "\",\"up\":\"" + upLabel.text.Replace("\n", " ") + "\",\"now\":\"" + nowText.text.Replace("\"", "'") + "\"}";
        }

        /// <summary>QA hook: tap a hero tile, then the action ("use"/"unlock") or power-up button.</summary>
        public void QaTap(int hero, string button)
        {
            selected = Mathf.Clamp(hero, 0, Heroes.Count - 1);
            Refresh();
            if (button == "action") OnAction();
            else if (button == "up") OnUpgrade();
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
            t.lineSpacing = 0.9f;
            Shadow sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.25f);
            sh.effectDistance = new Vector2(0f, -3f);
            text = t;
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
