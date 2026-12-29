using System;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// "Level clear!": a bright card with golden rays turning behind it and confetti falling. A ribbon drops in, the three
    /// stars pop in one by one (with sparkles and rising chimes), the bomb's fuse fizzles out and a DEFUSED stamp slams on,
    /// the town's 10-bomb row lights up the new one, the coins count up, and the player's hero cheers. Built from code.
    /// </summary>
    public sealed class WinScreen : MonoBehaviour
    {
        public RectTransform Panel { get; private set; }
        public Button NextButton { get; private set; }
        public Button ReplayButton { get; private set; }
        public Button MapButton { get; private set; }

        private Font font;
        private RectTransform card, rays, ribbon, heroRoot, stamp, bomb, spark;
        private Text ribbonText, levelLine, bombTitle, bombSub, coinText, extraText;
        private Image heroFace, heroDisc, bombImg;
        private readonly Image[] starSlot = new Image[3], star = new Image[3];
        private readonly RectTransform[][] starBits = new RectTransform[3][];
        private readonly Image[] pips = new Image[10];
        private readonly RectTransform[] confetti = new RectTransform[44];
        private readonly Vector4[] confettiState = new Vector4[44]; // x, y, fall speed, spin
        private float t0 = -1f;
        private int stars, coins, defused;
        private bool boss;
        private int lastStarSound = -1;
        private bool stamped, coinsSounded;
        // the reward row: coins first, then keys, gems, the town's treasure and experience
        private const int Chips = 6;
        private readonly RectTransform[] chip = new RectTransform[Chips];
        private readonly Image[] chipIcon = new Image[Chips];
        private readonly Text[] chipText = new Text[Chips];
        private int chipCount;

        private static readonly Color Ink = new Color(0.13f, 0.16f, 0.27f);
        private static readonly Color Gold = new Color(1f, 0.8f, 0.22f);
        private static readonly Color Green = new Color(0.18f, 0.74f, 0.38f);
        private static readonly Vector2[] StarPos = { new Vector2(-205f, 610f), new Vector2(0f, 665f), new Vector2(205f, 610f) };

        // ------------------------------------------------------------------ build

        public void Build(RectTransform root, Font f)
        {
            font = f;
            GameObject go = new GameObject("WinPanel", typeof(RectTransform));
            go.transform.SetParent(root, false);
            Panel = go.GetComponent<RectTransform>();
            Stretch(Panel);
            Image dim = go.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.06f, 0.15f, 0.88f);
            dim.raycastTarget = true;

            rays = Img(Panel, "Rays", Rays(), new Color(1f, 0.82f, 0.3f, 0.22f), new Vector2(1700f, 1700f), new Vector2(0.5f, 0.5f), new Vector2(0f, 560f)).rectTransform;
            GameObject cf = new GameObject("Confetti", typeof(RectTransform));
            cf.transform.SetParent(Panel, false);
            RectTransform cr = cf.GetComponent<RectTransform>();
            Stretch(cr);
            Color[] cc = { new Color(0.95f, 0.3f, 0.25f), new Color(1f, 0.8f, 0.2f), new Color(0.3f, 0.6f, 1f), new Color(0.35f, 0.8f, 0.45f), new Color(0.75f, 0.45f, 0.95f), new Color(0.3f, 0.85f, 0.95f) };
            for (int i = 0; i < confetti.Length; i++)
                confetti[i] = Img(cr, "C" + i, null, cc[i % cc.Length], new Vector2(18f, 30f), new Vector2(0.5f, 0.5f), Vector2.zero).rectTransform;

            Image c = Img(Panel, "Card", Round(), new Color(1f, 0.99f, 0.96f), new Vector2(900f, 1060f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f));
            c.type = Image.Type.Sliced;
            card = c.rectTransform;

            // the ribbon across the top of the card, with folded tails
            ribbon = NewRect(card, "Ribbon", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(780f, 132f));
            Img(ribbon, "TailL", null, new Color(0.11f, 0.5f, 0.27f), new Vector2(110f, 96f), new Vector2(0f, 0.5f), new Vector2(-24f, -26f)).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Img(ribbon, "TailR", null, new Color(0.11f, 0.5f, 0.27f), new Vector2(110f, 96f), new Vector2(1f, 0.5f), new Vector2(24f, -26f)).rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Image band = Img(ribbon, "Band", Round(), Green, new Vector2(780f, 132f), new Vector2(0.5f, 0.5f), Vector2.zero);
            band.type = Image.Type.Sliced;
            ribbonText = Txt(ribbon, 64, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(740f, 120f), Color.white);
            ribbonText.resizeTextForBestFit = true; ribbonText.resizeTextMinSize = 30; ribbonText.resizeTextMaxSize = 64;
            Shadow rs = ribbonText.gameObject.AddComponent<Shadow>(); rs.effectColor = new Color(0f, 0.25f, 0.1f, 0.6f); rs.effectDistance = new Vector2(0f, -4f);

            // three stars above the card
            for (int i = 0; i < 3; i++)
            {
                float size = i == 1 ? 250f : 205f;
                starSlot[i] = Img(Panel, "Slot" + i, HudSkin.Star, new Color(0.25f, 0.28f, 0.38f, 0.9f), Vector2.one * size, new Vector2(0.5f, 0.5f), StarPos[i]);
                star[i] = Img(Panel, "Star" + i, HudSkin.Star, Gold, Vector2.one * size, new Vector2(0.5f, 0.5f), StarPos[i]);
                starBits[i] = new RectTransform[8];
                for (int k = 0; k < 8; k++)
                    starBits[i][k] = Img(Panel, "Spark" + i + k, Disc(), new Color(1f, 0.92f, 0.5f), new Vector2(22f, 22f), new Vector2(0.5f, 0.5f), StarPos[i]).rectTransform;
            }

            levelLine = Txt(card, 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(820f, 50f), new Color(0.4f, 0.45f, 0.58f));

            // the bomb: fuse fizzles, then the DEFUSED stamp
            bomb = NewRect(card, "BombRoot", new Vector2(0.5f, 1f), new Vector2(-280f, -300f), new Vector2(170f, 170f));
            bombImg = Img(bomb, "Bomb", Resources.Load<Sprite>("Story/bomb"), Color.white, new Vector2(170f, 170f), new Vector2(0.5f, 0.5f), Vector2.zero);
            spark = Img(bomb, "Spark", Disc(), new Color(1f, 0.75f, 0.2f), new Vector2(36f, 36f), new Vector2(0.5f, 0.5f), new Vector2(48f, 76f)).rectTransform;
            bombTitle = Txt(card, 48, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(110f, -272f), new Vector2(520f, 60f), Green);
            bombSub = Txt(card, 32, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(110f, -330f), new Vector2(520f, 50f), Ink);
            bombSub.fontStyle = FontStyle.Normal;
            stamp = NewRect(card, "Stamp", new Vector2(0.5f, 1f), new Vector2(-280f, -300f), new Vector2(250f, 84f));
            Image sb = Img(stamp, "Border", Round(), new Color(0.85f, 0.15f, 0.15f, 0.92f), new Vector2(250f, 84f), new Vector2(0.5f, 0.5f), Vector2.zero);
            sb.type = Image.Type.Sliced;
            Image si = Img(stamp, "Inner", Round(), new Color(1f, 0.98f, 0.95f, 0.95f), new Vector2(234f, 68f), new Vector2(0.5f, 0.5f), Vector2.zero);
            si.type = Image.Type.Sliced;
            Txt(stamp, 42, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 70f), new Color(0.85f, 0.15f, 0.15f)).text = "DEFUSED";
            stamp.localRotation = Quaternion.Euler(0f, 0f, 12f);

            // the town's 10 bombs
            for (int i = 0; i < pips.Length; i++)
                pips[i] = Img(card, "Pip" + i, Disc(), new Color(0.8f, 0.82f, 0.86f), new Vector2(54f, 54f), new Vector2(0.5f, 1f), new Vector2((i - 4.5f) * 68f, -455f));

            // what the puzzle paid (coins count up, then the other rewards pop in) and any extra news
            for (int i = 0; i < Chips; i++)
            {
                chip[i] = NewRect(card, "Reward" + i, new Vector2(0.5f, 1f), new Vector2(0f, -560f), new Vector2(136f, 104f));
                Image bg = Img(chip[i], "Bg", Round(), new Color(0.95f, 0.91f, 0.82f), new Vector2(136f, 104f), new Vector2(0.5f, 0.5f), Vector2.zero);
                bg.type = Image.Type.Sliced;
                chipIcon[i] = Img(chip[i], "Icon", null, Color.white, new Vector2(64f, 64f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f));
                chipText[i] = Txt(chip[i], 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(136f, 36f), new Color(0.55f, 0.35f, 0.05f));
            }
            coinText = chipText[0];
            extraText = Txt(card, 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -650f), new Vector2(820f, 100f), new Color(0.4f, 0.45f, 0.58f));
            extraText.horizontalOverflow = HorizontalWrapMode.Wrap; extraText.verticalOverflow = VerticalWrapMode.Truncate;
            extraText.resizeTextForBestFit = true; extraText.resizeTextMinSize = 20; extraText.resizeTextMaxSize = 28;
            extraText.fontStyle = FontStyle.Normal;

            NextButton = Btn(card, "NEXT LEVEL", 50, Green, new Vector2(0.5f, 0f), new Vector2(0f, 215f), new Vector2(600f, 128f));
            ReplayButton = Btn(card, "REPLAY", 38, new Color(0.42f, 0.47f, 0.6f), new Vector2(0.5f, 0f), new Vector2(-160f, 80f), new Vector2(290f, 96f));
            MapButton = Btn(card, "MAP", 38, new Color(0.96f, 0.62f, 0.16f), new Vector2(0.5f, 0f), new Vector2(160f, 80f), new Vector2(290f, 96f));

            // the hero, cheering from the corner of the card
            heroRoot = NewRect(Panel, "Hero", new Vector2(0.5f, 0.5f), new Vector2(-400f, 600f), new Vector2(160f, 160f));
            heroDisc = Img(heroRoot, "Disc", Disc(), Color.white, new Vector2(160f, 160f), new Vector2(0.5f, 0.5f), Vector2.zero);
            heroFace = Img(heroRoot, "Face", null, Color.white, new Vector2(156f, 156f), new Vector2(0.5f, 0.5f), new Vector2(0f, -2f));

            Panel.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ show

        public void Show(int starsWon, int movesUsed, int par, bool hasNext, string extra, int level, bool isBoss, Economy.Reward paid = null)
        {
            stars = Mathf.Clamp(starsWon, 0, 3);
            boss = isBoss;
            int town = StoryData.WorldOf(Mathf.Max(1, level));
            defused = StoryData.BombsDefused(town);
            coins = paid != null ? paid.Of(Economy.Coin) : stars * 10 + (isBoss ? 50 : 0);
            LayoutRewards(paid);
            ribbonText.text = isBoss ? "MASTER BOMB DEFUSED!" : "LEVEL CLEAR!";
            levelLine.text = "Level " + level + "      Moves " + movesUsed + "  /  Par " + par;
            bombTitle.text = isBoss ? "TOWN SAVED!" : "BOMB DEFUSED!";
            bombSub.text = (isBoss ? "All 10 bombs in " : defused + " of 10 bombs in ") + StoryData.TownName(town);
            extraText.text = string.IsNullOrEmpty(extra) ? "" : extra.Replace("\n", "   ");
            coinText.text = "+0";
            NextButton.gameObject.SetActive(hasNext);
            bool hero = StoryData.HasHero;
            heroRoot.gameObject.SetActive(hero);
            if (hero)
            {
                heroFace.sprite = Resources.Load<Sprite>("Story/" + StoryData.CurrentHero.sprite);
                heroDisc.color = StoryData.CurrentHero.colour;
            }
            for (int i = 0; i < confetti.Length; i++)
                confettiState[i] = new Vector4(UnityEngine.Random.Range(-560f, 560f), UnityEngine.Random.Range(1000f, 1900f), UnityEngine.Random.Range(260f, 520f), UnityEngine.Random.Range(-360f, 360f));
            t0 = Time.unscaledTime;
            lastStarSound = -1; stamped = false; coinsSounded = false;
            Panel.gameObject.SetActive(true);
            Panel.SetAsLastSibling();
            Animate(0f);
        }

        public void Hide() { Panel.gameObject.SetActive(false); }

        /// <summary>Lines up the reward chips in the middle of the card: coins, keys, gems, the treasure, experience.</summary>
        private void LayoutRewards(Economy.Reward paid)
        {
            var list = new System.Collections.Generic.List<KeyValuePair>();
            list.Add(new KeyValuePair(Economy.Coin, coins));
            if (paid != null)
            {
                foreach (string id in new[] { Economy.KeyGold, Economy.KeySilver, Economy.KeyBronze, Economy.Gem })
                    if (paid.Of(id) > 0) list.Add(new KeyValuePair(id, paid.Of(id)));
                foreach (ItemStack st in paid.items)
                {
                    Economy.ItemDef d = Economy.Get(st.id);
                    if (d != null && d.kind == Economy.Kind.Treasure) list.Add(new KeyValuePair(st.id, st.n));
                }
                if (paid.xp > 0) list.Add(new KeyValuePair("xp", paid.xp));
            }
            chipCount = Mathf.Min(Chips, list.Count);
            const float step = 148f;
            for (int i = 0; i < Chips; i++)
            {
                bool on = i < chipCount;
                chip[i].gameObject.SetActive(on);
                if (!on) continue;
                chip[i].anchoredPosition = new Vector2((i - (chipCount - 1) * 0.5f) * step, -560f);
                chipIcon[i].sprite = Economy.Icon(list[i].id);
                chipIcon[i].enabled = chipIcon[i].sprite != null;
                chipText[i].text = list[i].id == "xp" ? "+" + list[i].n + " XP" : "+" + list[i].n;
                chip[i].localScale = Vector3.zero;
            }
        }

        private struct KeyValuePair { public string id; public int n; public KeyValuePair(string id, int n) { this.id = id; this.n = n; } }

        // ------------------------------------------------------------------ animation

        private void Update()
        {
            if (t0 < 0f || !Panel.gameObject.activeSelf) return;
            Animate(Time.unscaledTime - t0);
        }

        private static float Back(float u) { u = Mathf.Clamp01(u); float s = 1.9f; u -= 1f; return u * u * ((s + 1f) * u + s) + 1f; } // ease-out with overshoot

        private void Animate(float t)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            rays.localRotation = Quaternion.Euler(0f, 0f, -t * 14f);
            rays.localScale = Vector3.one * (0.9f + 0.1f * Mathf.Sin(t * 1.6f));

            // card pops in, ribbon drops
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Back(t / 0.35f));
            ribbon.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, Back((t - 0.15f) / 0.35f));

            // stars, one by one
            for (int i = 0; i < 3; i++)
            {
                bool earned = i < stars;
                float st = t - (0.55f + i * 0.33f);
                star[i].gameObject.SetActive(earned && st > 0f);
                if (earned && st > 0f)
                {
                    float k = Back(st / 0.4f);
                    star[i].rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(2.6f, 1f, k);
                    star[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(-40f, 0f, k) + (st > 0.5f ? Mathf.Sin(t * 2f + i) * 3f : 0f));
                    if (lastStarSound < i && SoundSynth.Instance != null) { lastStarSound = i; SoundSynth.Instance.Play(Sfx.Ding, 1f + i * 0.18f, 0.7f); }
                }
                for (int k = 0; k < 8; k++)
                {
                    RectTransform b = starBits[i][k];
                    bool show = earned && st > 0.25f && st < 1f;
                    b.gameObject.SetActive(show);
                    if (!show) continue;
                    float u = (st - 0.25f) / 0.75f;
                    float a = k * Mathf.PI / 4f + i;
                    b.anchoredPosition = StarPos[i] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (60f + 160f * u);
                    b.localScale = Vector3.one * (1f - u);
                }
            }

            // the bomb: fuse spark flickers, then the stamp slams on and the bomb shakes
            float stampT = t - 1.75f;
            spark.gameObject.SetActive(stampT < 0f);
            if (stampT < 0f) spark.localScale = Vector3.one * (0.7f + 0.5f * Mathf.Abs(Mathf.Sin(t * 30f)));
            bomb.anchoredPosition = new Vector2(-280f + (stampT > 0f && stampT < 0.35f ? Mathf.Sin(stampT * 90f) * 10f * (1f - stampT / 0.35f) : 0f), -300f);
            bombImg.color = stampT > 0f ? new Color(0.75f, 0.85f, 0.78f) : Color.white;
            stamp.gameObject.SetActive(stampT > 0f);
            if (stampT > 0f) stamp.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, Mathf.Clamp01(stampT / 0.18f));
            if (stampT > 0f && !stamped) { stamped = true; if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.MagnetClunk, 1f, 0.8f); }
            bombTitle.color = new Color(Green.r, Green.g, Green.b, Mathf.Clamp01((t - 1.6f) / 0.3f));
            bombSub.color = new Color(Ink.r, Ink.g, Ink.b, Mathf.Clamp01((t - 1.7f) / 0.3f));

            // the 10-bomb row: earlier ones already green, the new one pops
            for (int i = 0; i < pips.Length; i++)
            {
                bool on = i < defused;
                bool isNew = boss ? on : i == defused - 1;
                float pt = t - (boss ? 1.9f + i * 0.08f : 1.95f);
                bool lit = on && (!isNew || pt > 0f);
                pips[i].color = lit ? Green : new Color(0.8f, 0.82f, 0.86f);
                pips[i].rectTransform.localScale = Vector3.one * (isNew && pt > 0f ? Mathf.LerpUnclamped(1.8f, 1f, Back(pt / 0.35f)) : 1f);
            }

            // coins count up
            float ct = Mathf.Clamp01((t - 2.15f) / 0.6f);
            coinText.text = "+" + Mathf.RoundToInt(coins * ct);
            if (ct > 0f && !coinsSounded) { coinsSounded = true; if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Tick, 1.4f, 0.5f); }
            for (int i = 0; i < chipCount; i++)
            {
                float pt = t - (i == 0 ? 2.05f : 2.75f + (i - 1) * 0.16f);
                chip[i].localScale = Vector3.one * (pt <= 0f ? 0f : Mathf.LerpUnclamped(0f, 1f, Back(pt / 0.3f)));
            }

            // the hero jumps for joy
            if (heroRoot.gameObject.activeSelf)
            {
                float hj = Mathf.Abs(Mathf.Sin(t * 5f)) * (t < 3f ? 26f : 10f);
                heroRoot.anchoredPosition = new Vector2(-400f, 600f + hj);
                heroRoot.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, Back((t - 0.4f) / 0.4f));
                heroRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 4f) * 6f);
            }

            // confetti: a burst from the top, then a gentle shower
            for (int i = 0; i < confetti.Length; i++)
            {
                Vector4 s = confettiState[i];
                s.y -= s.z * dt;
                if (s.y < -1100f) { s.y = 1050f; s.x = UnityEngine.Random.Range(-560f, 560f); s.z = UnityEngine.Random.Range(140f, 260f); }
                confettiState[i] = s;
                confetti[i].anchoredPosition = new Vector2(s.x + Mathf.Sin(t * 2f + i) * 20f, s.y);
                confetti[i].localRotation = Quaternion.Euler(0f, 0f, t * s.w);
            }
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

        private static Sprite round, disc, raysSprite;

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

        /// <summary>Soft sun rays (16 wedges fading outwards).</summary>
        private static Sprite Rays()
        {
            if (raysSprite != null) return raysSprite;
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
                    float a = Mathf.Atan2(dy, dx);
                    float wedge = Mathf.Clamp01(Mathf.Cos(a * 16f) * 2.2f - 0.6f);
                    float fade = Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 6f);
                    px[y * S + x] = new Color(1f, 1f, 1f, wedge * fade);
                }
            t.SetPixels32(px);
            t.Apply();
            raysSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return raysSprite;
        }
    }
}
