using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// The story on screen: comic-style panels (a picture of the town with a character, ticking Grey Bombs or confetti,
    /// a title and a few lines that type themselves out) and the "Choose your hero" picker. Built from code on the HUD canvas,
    /// on top of everything else. A tap on the big button first finishes the text, then turns the page.
    /// </summary>
    public sealed class StoryScreen : MonoBehaviour
    {
        private RectTransform root, panel, card, art, faceRing, confettiRoot, heroGrid, dotsRoot;
        private Font font;
        private Image header, backdropVeil, faceImg, faceDisc;
        private RawImage backdrop;
        private Text titleText, speakerText, bodyText, primaryLabel, subtitleText;
        private Button primaryBtn, skipBtn;
        private readonly Image[] bombs = new Image[3];
        private readonly RectTransform[] confetti = new RectTransform[28];
        private readonly Vector3[] confettiState = new Vector3[28]; // x, y, speed
        private readonly Image[] heroCards = new Image[6], heroRings = new Image[6];
        private readonly List<Image> dots = new List<Image>();

        private List<StoryPanel> panels;
        private int page = -1;
        private Action done;
        private string fullText = "";
        private float revealT;
        private bool picking, pickingChange;
        private int picked = -1;
        private float shownAt, pageAt;
        private Image bubble, bubbleTail;

        // the town celebration
        private RectTransform celeb, celebArt, celebReveal, celebSweep, celebBanner, celebMedal, celebHero, celebFolk, celebRays, celebContinue;
        private RawImage celebGrey, celebColour;
        private Text celebTown, celebMedalText, celebReward;
        private Image celebHeroFace, celebHeroDisc, celebFolkFace;
        private readonly Image[] celebPips = new Image[10];
        private readonly RectTransform[] sparks = new RectTransform[150];
        private readonly Image[] sparkImg = new Image[150];
        private readonly Vector4[] sparkState = new Vector4[150]; // x, y, vx, vy
        private readonly float[] sparkLife = new float[150];
        private float celebAt, nextBurst;
        private int celebWorld, celebSounds;
        private Action celebDone;

        public bool IsOpen { get { return (panel != null && panel.gameObject.activeSelf) || Celebrating; } }
        public bool Celebrating { get { return celeb != null && celeb.gameObject.activeSelf; } }
        /// <summary>"none", "hero" (the picker), "celebrate" (a town saved) or "panel".</summary>
        public string State { get { return !IsOpen ? "none" : Celebrating ? "celebrate" : picking ? "hero" : "panel"; } }
        public int Page { get { return page; } }
        public int PageCount { get { return panels == null ? 0 : panels.Count; } }
        public string Title { get { return titleText != null ? titleText.text : ""; } }
        /// <summary>True when the first-time picker is open (it cannot be skipped).</summary>
        public bool FirstPick { get { return picking && !pickingChange; } }

        private static readonly Color Ink = new Color(0.13f, 0.16f, 0.27f);
        private static readonly Color CardBg = new Color(1f, 0.99f, 0.96f);
        private static readonly Color Green = new Color(0.18f, 0.74f, 0.38f);
        private static readonly Color VillainPurple = new Color(0.42f, 0.22f, 0.62f);
        private static readonly Color SavedGreen = new Color(0.2f, 0.66f, 0.36f);
        private static readonly Color TownBlue = new Color(0.27f, 0.5f, 0.86f);

        // ------------------------------------------------------------------ build

        public void Build(RectTransform canvasRoot, Font f)
        {
            root = canvasRoot;
            font = f;
            GameObject go = new GameObject("StoryPanel", typeof(RectTransform));
            go.transform.SetParent(root, false);
            panel = go.GetComponent<RectTransform>();
            Stretch(panel);
            Image dim = go.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.07f, 0.13f, 0.84f);
            dim.raycastTarget = true; // nothing underneath can be touched while the story is open

            Image c = Img(panel, "Card", Round(), CardBg, new Vector2(940f, 1500f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f));
            c.type = Image.Type.Sliced;
            card = c.rectTransform;
            header = Img(card, "Header", Round(), TownBlue, new Vector2(940f, 130f), new Vector2(0.5f, 1f), new Vector2(0f, -65f));
            header.type = Image.Type.Sliced;
            Img(card, "HeaderFill", null, Color.white, new Vector2(940f, 40f), new Vector2(0.5f, 1f), new Vector2(0f, -110f)).raycastTarget = false;
            titleText = Txt(card, 48, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(-20f, -66f), new Vector2(760f, 110f), Color.white);
            titleText.resizeTextForBestFit = true; titleText.resizeTextMinSize = 26; titleText.resizeTextMaxSize = 48;

            skipBtn = Btn(card, "SKIP", 30, new Color(1f, 1f, 1f, 0.28f), new Vector2(1f, 1f), new Vector2(-80f, -66f), new Vector2(130f, 70f), Skip);
            skipBtn.GetComponentInChildren<Text>().color = Color.white;

            // the picture: town art, a grey veil, the character, bombs and confetti (clipped to the frame)
            GameObject a = new GameObject("Art", typeof(RectTransform));
            a.transform.SetParent(card, false);
            art = a.GetComponent<RectTransform>();
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 1f);
            art.sizeDelta = new Vector2(880f, 640f);
            art.anchoredPosition = new Vector2(0f, -470f);
            a.AddComponent<RectMask2D>();
            Image frame = a.AddComponent<Image>();
            frame.color = new Color(0.85f, 0.88f, 0.9f);
            frame.raycastTarget = false;
            GameObject bd = new GameObject("Backdrop", typeof(RectTransform));
            bd.transform.SetParent(art, false);
            backdrop = bd.AddComponent<RawImage>();
            backdrop.raycastTarget = false;
            Stretch(backdrop.rectTransform);
            backdropVeil = Img(art, "GreyVeil", null, new Color(0.32f, 0.34f, 0.4f, 0.42f), Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero);
            Stretch(backdropVeil.rectTransform);
            faceDisc = Img(art, "FaceDisc", Disc(), Color.white, new Vector2(400f, 400f), new Vector2(0f, 0f), new Vector2(215f, 170f));
            faceRing = faceDisc.rectTransform;
            faceImg = Img(faceRing, "Face", null, Color.white, new Vector2(380f, 380f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f));
            for (int i = 0; i < bombs.Length; i++)
            {
                bombs[i] = Img(art, "Bomb" + i, Art("bomb"), Color.white, Vector2.one * (i == 1 ? 190f : 150f), new Vector2(1f, 0f), new Vector2(-110f - i * 150f + (i == 2 ? 20f : 0f), 105f + (i == 1 ? 30f : 0f)));
            }
            GameObject cf = new GameObject("Confetti", typeof(RectTransform));
            cf.transform.SetParent(art, false);
            confettiRoot = cf.GetComponent<RectTransform>();
            Stretch(confettiRoot);
            Color[] cc = { new Color(0.95f, 0.3f, 0.25f), new Color(1f, 0.8f, 0.2f), new Color(0.3f, 0.6f, 1f), new Color(0.35f, 0.8f, 0.45f), new Color(0.75f, 0.45f, 0.95f), new Color(0.3f, 0.85f, 0.95f) };
            for (int i = 0; i < confetti.Length; i++)
            {
                Image p = Img(confettiRoot, "Piece" + i, null, cc[i % cc.Length], new Vector2(16f, 26f), new Vector2(0.5f, 0.5f), Vector2.zero);
                confetti[i] = p.rectTransform;
            }

            // a speech bubble under the picture, its tail pointing up at the speaker
            bubbleTail = Img(card, "BubbleTail", null, new Color(1f, 0.95f, 0.84f), new Vector2(46f, 46f), new Vector2(0.5f, 1f), new Vector2(-225f, -798f));
            bubbleTail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            bubble = Img(card, "Bubble", Round(), new Color(1f, 0.95f, 0.84f), new Vector2(880f, 470f), new Vector2(0.5f, 1f), new Vector2(0f, -1035f));
            bubble.type = Image.Type.Sliced;
            speakerText = Txt(card, 36, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0f, -838f), new Vector2(820f, 54f), new Color(0.93f, 0.45f, 0.1f));
            bodyText = Txt(card, 42, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -1030f), new Vector2(820f, 330f), Ink);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Truncate;
            bodyText.fontStyle = FontStyle.Normal;
            bodyText.lineSpacing = 1.1f;

            GameObject dr = new GameObject("Dots", typeof(RectTransform));
            dr.transform.SetParent(card, false);
            dotsRoot = dr.GetComponent<RectTransform>();
            dotsRoot.anchorMin = dotsRoot.anchorMax = new Vector2(0.5f, 0f);
            dotsRoot.anchoredPosition = new Vector2(0f, 205f);

            primaryBtn = Btn(card, "NEXT", 46, Green, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(620f, 124f), OnPrimary);
            primaryLabel = primaryBtn.GetComponentInChildren<Text>();

            // hero picker (shares the card)
            subtitleText = Txt(card, 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(860f, 110f), Ink);
            subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            subtitleText.fontStyle = FontStyle.Normal;
            GameObject hg = new GameObject("Heroes", typeof(RectTransform));
            hg.transform.SetParent(card, false);
            heroGrid = hg.GetComponent<RectTransform>();
            heroGrid.anchorMin = heroGrid.anchorMax = new Vector2(0.5f, 0.5f);
            heroGrid.anchoredPosition = new Vector2(0f, -30f);
            for (int i = 0; i < StoryData.Heroes.Length && i < heroCards.Length; i++) BuildHeroCard(i);

            panel.gameObject.SetActive(false);
            BuildCelebration();
        }

        private void BuildCelebration()
        {
            GameObject go = new GameObject("TownCelebration", typeof(RectTransform));
            go.transform.SetParent(root, false);
            celeb = go.GetComponent<RectTransform>();
            Stretch(celeb);
            Image dim = go.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.05f, 0.13f, 0.94f);
            dim.raycastTarget = true;
            // a tap anywhere: early on it jumps to the end of the show, after that it carries on
            Button anywhere = go.AddComponent<Button>();
            anywhere.transition = Selectable.Transition.None;
            anywhere.onClick.AddListener(FinishCelebration);
            celebRays = Img(celeb, "Rays", RaysSprite(), new Color(1f, 0.85f, 0.35f, 0.2f), new Vector2(1900f, 1900f), new Vector2(0.5f, 0.5f), new Vector2(0f, 180f)).rectTransform;

            // the town: grey, then its colour washes back from the bottom up
            GameObject a = new GameObject("TownArt", typeof(RectTransform));
            a.transform.SetParent(celeb, false);
            celebArt = a.GetComponent<RectTransform>();
            celebArt.anchorMin = celebArt.anchorMax = new Vector2(0.5f, 0.5f);
            celebArt.sizeDelta = new Vector2(900f, 860f);
            celebArt.anchoredPosition = new Vector2(0f, 120f);
            a.AddComponent<RectMask2D>();
            Image frame = a.AddComponent<Image>();
            frame.color = new Color(0.5f, 0.52f, 0.56f);
            celebGrey = NewRaw(celebArt, "Grey");
            celebGrey.color = new Color(0.55f, 0.57f, 0.6f);
            GameObject rv = new GameObject("Reveal", typeof(RectTransform));
            rv.transform.SetParent(celebArt, false);
            celebReveal = rv.GetComponent<RectTransform>();
            celebReveal.anchorMin = new Vector2(0f, 0f); celebReveal.anchorMax = new Vector2(1f, 0f);
            celebReveal.pivot = new Vector2(0.5f, 0f);
            celebReveal.sizeDelta = new Vector2(0f, 0f);
            celebReveal.anchoredPosition = Vector2.zero;
            rv.AddComponent<RectMask2D>();
            celebColour = NewRaw(celebReveal, "Colour");
            celebColour.rectTransform.anchorMin = celebColour.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            celebColour.rectTransform.pivot = new Vector2(0.5f, 0f);
            celebColour.rectTransform.sizeDelta = new Vector2(900f, 860f);
            celebColour.rectTransform.anchoredPosition = Vector2.zero;
            celebSweep = Img(celebArt, "Sweep", null, new Color(1f, 1f, 0.85f, 0.75f), new Vector2(900f, 16f), new Vector2(0.5f, 0f), Vector2.zero).rectTransform;

            // banner and the town's name
            celebBanner = NewRectIn(celeb, "Banner", new Vector2(0f, 700f), new Vector2(860f, 170f));
            Image tl = Img(celebBanner, "TailL", null, new Color(0.75f, 0.45f, 0.05f), new Vector2(120f, 110f), new Vector2(0f, 0.5f), new Vector2(-30f, -30f));
            tl.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Image tr = Img(celebBanner, "TailR", null, new Color(0.75f, 0.45f, 0.05f), new Vector2(120f, 110f), new Vector2(1f, 0.5f), new Vector2(30f, -30f));
            tr.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Image band = Img(celebBanner, "Band", Round(), new Color(1f, 0.72f, 0.15f), new Vector2(860f, 170f), new Vector2(0.5f, 0.5f), Vector2.zero);
            band.type = Image.Type.Sliced;
            Text bt = Txt(celebBanner, 92, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(840f, 160f), Color.white);
            bt.text = "TOWN SAVED!";
            Shadow bs = bt.gameObject.AddComponent<Shadow>(); bs.effectColor = new Color(0.55f, 0.3f, 0f, 0.7f); bs.effectDistance = new Vector2(0f, -6f);
            Image plate = Img(celebBanner, "Plate", Round(), new Color(0.12f, 0.15f, 0.26f, 0.95f), new Vector2(660f, 74f), new Vector2(0.5f, 0f), new Vector2(0f, -58f));
            plate.type = Image.Type.Sliced;
            celebTown = Txt(plate.rectTransform, 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 70f), new Color(1f, 0.9f, 0.6f));

            // the medal: "town 3 of 15"
            celebMedal = NewRectIn(celeb, "Medal", new Vector2(300f, 430f), new Vector2(230f, 230f));
            Img(celebMedal, "RibbonL", null, new Color(0.85f, 0.2f, 0.25f), new Vector2(60f, 120f), new Vector2(0.5f, 0.5f), new Vector2(-40f, -110f)).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            Img(celebMedal, "RibbonR", null, new Color(0.2f, 0.45f, 0.9f), new Vector2(60f, 120f), new Vector2(0.5f, 0.5f), new Vector2(40f, -110f)).rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            Img(celebMedal, "Rim", Disc(), new Color(0.85f, 0.6f, 0.1f), new Vector2(230f, 230f), new Vector2(0.5f, 0.5f), Vector2.zero);
            Img(celebMedal, "Face", Disc(), new Color(1f, 0.82f, 0.3f), new Vector2(196f, 196f), new Vector2(0.5f, 0.5f), Vector2.zero);
            celebMedalText = Txt(celebMedal, 64, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(200f, 80f), new Color(0.55f, 0.3f, 0.02f));
            Txt(celebMedal, 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(200f, 40f), new Color(0.55f, 0.3f, 0.02f)).text = "TOWNS SAVED";

            // the 10 bombs, all defused
            for (int i = 0; i < celebPips.Length; i++)
            {
                celebPips[i] = Img(celeb, "Pip" + i, Disc(), new Color(0.35f, 0.38f, 0.45f), new Vector2(62f, 62f), new Vector2(0.5f, 0.5f), new Vector2((i - 4.5f) * 78f, -380f));
                Img(celebPips[i].rectTransform, "Bomb", Art("bomb"), Color.white, new Vector2(46f, 46f), new Vector2(0.5f, 0.5f), new Vector2(0f, -2f));
            }

            // the hero and the townsperson, jumping for joy
            celebHero = NewRectIn(celeb, "Hero", new Vector2(-260f, -590f), new Vector2(260f, 260f));
            celebHeroDisc = Img(celebHero, "Disc", Disc(), Color.white, new Vector2(260f, 260f), new Vector2(0.5f, 0.5f), Vector2.zero);
            celebHeroFace = Img(celebHero, "Face", null, Color.white, new Vector2(250f, 250f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f));
            celebFolk = NewRectIn(celeb, "Folk", new Vector2(260f, -590f), new Vector2(260f, 260f));
            Img(celebFolk, "Disc", Disc(), new Color(1f, 0.93f, 0.78f), new Vector2(260f, 260f), new Vector2(0.5f, 0.5f), Vector2.zero);
            celebFolkFace = Img(celebFolk, "Face", null, Color.white, new Vector2(250f, 250f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f));
            celebReward = Txt(celeb, 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -770f), new Vector2(900f, 60f), new Color(1f, 0.85f, 0.35f));

            // fireworks
            Color[] fc = { new Color(1f, 0.35f, 0.3f), new Color(1f, 0.85f, 0.25f), new Color(0.35f, 0.7f, 1f), new Color(0.45f, 0.95f, 0.5f), new Color(0.85f, 0.5f, 1f), new Color(1f, 1f, 1f) };
            for (int i = 0; i < sparks.Length; i++)
            {
                sparkImg[i] = Img(celeb, "Spark" + i, Disc(), fc[i % fc.Length], new Vector2(16f, 16f), new Vector2(0.5f, 0.5f), Vector2.zero);
                sparks[i] = sparkImg[i].rectTransform;
                sparks[i].gameObject.SetActive(false);
            }

            Button cont = Btn(celeb, "CONTINUE", 50, new Color(0.18f, 0.74f, 0.38f), new Vector2(0.5f, 0.5f), new Vector2(0f, -880f), new Vector2(560f, 120f), FinishCelebration);
            celebContinue = cont.GetComponent<RectTransform>();
            celeb.gameObject.SetActive(false);
        }

        private RawImage NewRaw(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RawImage r = go.AddComponent<RawImage>();
            r.raycastTarget = false;
            Stretch(r.rectTransform);
            return r;
        }

        private static RectTransform NewRectIn(RectTransform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        // ------------------------------------------------------------------ the town celebration

        /// <summary>
        /// A town is saved: its colour washes back over the grey picture, fireworks burst, the banner drops, the medal flips in,
        /// all 10 bombs light up and the hero and the townsperson jump for joy. CONTINUE (or a tap after a moment) goes on.
        /// </summary>
        public void Celebrate(int world, StoryFace folk, Action whenDone)
        {
            celebWorld = Mathf.Clamp(world, 1, 15);
            celebDone = whenDone;
            Sprite s = Resources.Load<Sprite>("MapWorlds/world_" + celebWorld.ToString("00"));
            Texture tex = s != null ? s.texture : null;
            celebGrey.texture = tex; celebColour.texture = tex;
            if (tex != null)
            {
                float h = (860f / 900f) * (tex.width / (float)tex.height);
                Rect uv = new Rect(0f, Mathf.Clamp01(0.45f - h * 0.5f), 1f, Mathf.Min(1f, h));
                celebGrey.uvRect = uv; celebColour.uvRect = uv;
            }
            celebTown.text = StoryData.TownName(celebWorld).ToUpper();
            int saved = 0;
            for (int w = 1; w <= 15; w++) if (StoryData.TownSaved(w)) saved++;
            celebMedalText.text = Mathf.Max(1, saved) + "/15";
            celebReward.text = "+50 COINS   +   CHAPTER TROPHY";
            celebHeroFace.sprite = Art(StoryData.CurrentHero.sprite);
            celebHeroDisc.color = StoryData.CurrentHero.colour;
            string fs = StoryData.FaceSprite(folk);
            celebFolkFace.sprite = Art(fs ?? "folk_elder");
            for (int i = 0; i < sparks.Length; i++) { sparkLife[i] = 0f; sparks[i].gameObject.SetActive(false); }
            celebAt = Time.unscaledTime;
            nextBurst = 0.9f;
            celebSounds = 0;
            celeb.gameObject.SetActive(true);
            celeb.SetAsLastSibling();
            AnimateCelebration(0f);
            if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Win, 1f, 0.8f);
        }

        private void FinishCelebration()
        {
            if (!Celebrating) return;
            if (Time.unscaledTime - celebAt < 1.2f) { celebAt -= 3.4f; return; } // an early tap jumps to the end of the show
            celeb.gameObject.SetActive(false);
            Action d = celebDone;
            celebDone = null;
            if (d != null) d();
        }

        private static float Back(float u) { u = Mathf.Clamp01(u); float k = 1.9f; u -= 1f; return u * u * ((k + 1f) * u + k) + 1f; }

        private void AnimateCelebration(float t)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            celebRays.localRotation = Quaternion.Euler(0f, 0f, t * 10f);
            // colour sweep from the bottom
            float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.5f) / 1.6f));
            celebReveal.sizeDelta = new Vector2(0f, 860f * reveal);
            celebSweep.anchoredPosition = new Vector2(0f, 860f * reveal - 8f);
            celebSweep.gameObject.SetActive(reveal > 0f && reveal < 1f);
            celebArt.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, Back(t / 0.4f));
            // banner drops, medal flips in
            celebBanner.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(1300f, 700f, Back((t - 0.2f) / 0.5f)));
            float mt = Mathf.Clamp01((t - 2.2f) / 0.5f);
            celebMedal.localScale = new Vector3(Mathf.Abs(Mathf.Cos((1f - mt) * Mathf.PI * 1.5f)) * mt, mt, 1f) * (1f + 0.04f * Mathf.Sin(t * 3f));
            if (mt > 0f && celebSounds < 1) { celebSounds = 1; if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.Ding, 1.2f, 0.8f); }
            // the bombs light up one after another
            for (int i = 0; i < celebPips.Length; i++)
            {
                float pt = t - (2.5f + i * 0.09f);
                celebPips[i].color = pt > 0f ? new Color(0.2f, 0.75f, 0.4f) : new Color(0.35f, 0.38f, 0.45f);
                celebPips[i].rectTransform.localScale = Vector3.one * (pt > 0f ? Mathf.LerpUnclamped(1.7f, 1f, Back(pt / 0.3f)) : 1f);
            }
            // the characters jump for joy
            float j1 = Mathf.Abs(Mathf.Sin(t * 4.6f)) * 40f, j2 = Mathf.Abs(Mathf.Sin(t * 4.6f + 1.2f)) * 40f;
            celebHero.anchoredPosition = new Vector2(-260f, -590f + j1);
            celebFolk.anchoredPosition = new Vector2(260f, -590f + j2);
            celebHero.localScale = celebFolk.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, Back((t - 1.2f) / 0.45f));
            celebHero.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3.5f) * 7f);
            celebFolk.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(t * 3.5f) * 7f);
            celebReward.color = new Color(1f, 0.85f, 0.35f, Mathf.Clamp01((t - 3f) / 0.4f));
            celebContinue.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, Back((t - 3.4f) / 0.4f)) * (1f + 0.03f * Mathf.Sin(t * 5f));
            // fireworks: a burst every half second or so
            if (t > nextBurst)
            {
                nextBurst = t + (t < 5f ? UnityEngine.Random.Range(0.35f, 0.6f) : UnityEngine.Random.Range(0.8f, 1.3f));
                Vector2 c = new Vector2(UnityEngine.Random.Range(-380f, 380f), UnityEngine.Random.Range(150f, 700f));
                int made = 0;
                for (int i = 0; i < sparks.Length && made < 26; i++)
                {
                    if (sparkLife[i] > 0f) continue;
                    float a = made * Mathf.PI * 2f / 26f + UnityEngine.Random.Range(-0.1f, 0.1f);
                    float sp = UnityEngine.Random.Range(260f, 420f);
                    sparkState[i] = new Vector4(c.x, c.y, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp);
                    sparkLife[i] = 1.1f;
                    sparks[i].gameObject.SetActive(true);
                    made++;
                }
                if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.PlasticPop, UnityEngine.Random.Range(0.8f, 1.2f), 0.5f);
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparkLife[i] <= 0f) continue;
                sparkLife[i] -= dt;
                Vector4 st = sparkState[i];
                st.x += st.z * dt; st.y += st.w * dt; st.w -= 420f * dt; st.z *= 0.985f;
                sparkState[i] = st;
                sparks[i].anchoredPosition = new Vector2(st.x, st.y);
                float life = Mathf.Clamp01(sparkLife[i] / 1.1f);
                sparks[i].localScale = Vector3.one * (0.4f + life);
                Color col = sparkImg[i].color; col.a = life; sparkImg[i].color = col;
                if (sparkLife[i] <= 0f) sparks[i].gameObject.SetActive(false);
            }
        }

        private static Sprite raysSprite;
        private static Sprite RaysSprite()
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
                    float wedge = Mathf.Clamp01(Mathf.Cos(Mathf.Atan2(dy, dx) * 14f) * 2.2f - 0.6f);
                    px[y * S + x] = new Color(1f, 1f, 1f, wedge * Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 6f));
                }
            t.SetPixels32(px);
            t.Apply();
            raysSprite = UnityEngine.Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return raysSprite;
        }

        private void BuildHeroCard(int i)
        {
            StoryData.Hero h = StoryData.Heroes[i];
            Vector2 pos = new Vector2(i % 2 == 0 ? -218f : 218f, 340f - (i / 2) * 345f);
            heroRings[i] = Img(heroGrid, "Ring" + i, Round(), new Color(1f, 0.75f, 0.15f), new Vector2(432f, 338f), new Vector2(0.5f, 0.5f), pos);
            heroRings[i].type = Image.Type.Sliced;
            Image cardImg = Img(heroGrid, "HeroCard" + i, Round(), new Color(0.94f, 0.95f, 0.98f), new Vector2(416f, 322f), new Vector2(0.5f, 0.5f), pos);
            cardImg.type = Image.Type.Sliced;
            cardImg.raycastTarget = true;
            Button b = cardImg.gameObject.AddComponent<Button>();
            b.targetGraphic = cardImg;
            int idx = i;
            b.onClick.AddListener(delegate { Pick(idx); });
            heroCards[i] = cardImg;
            Img(cardImg.rectTransform, "Disc", Disc(), h.colour, new Vector2(190f, 190f), new Vector2(0.5f, 1f), new Vector2(0f, -112f));
            Img(cardImg.rectTransform, "Face", Art(h.sprite), Color.white, new Vector2(196f, 196f), new Vector2(0.5f, 1f), new Vector2(0f, -114f));
            Txt(cardImg.rectTransform, 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(400f, 52f), Ink).text = h.name;
            Text t = Txt(cardImg.rectTransform, 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(392f, 60f), new Color(0.35f, 0.4f, 0.52f));
            t.text = h.tagline;
            t.fontStyle = FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        // ------------------------------------------------------------------ show

        /// <summary>"Choose your hero". First time: no way out until a hero is picked. Changing: the current hero is pre-selected.</summary>
        public void ShowHeroPicker(bool changing, Action whenDone)
        {
            done = whenDone;
            picking = true;
            pickingChange = changing;
            picked = changing && StoryData.HasHero ? StoryData.HeroIndex : -1;
            card.localScale = Vector3.one;
            SetPickerVisible(true);
            header.color = new Color(0.96f, 0.6f, 0.15f);
            titleText.text = changing ? "CHANGE YOUR HERO" : "CHOOSE YOUR HERO";
            subtitleText.text = "Baron Tick-Tock has hidden ticking Grey Bombs in all 15 towns. Who will stop him?";
            skipBtn.gameObject.SetActive(changing);
            skipBtn.GetComponentInChildren<Text>().text = "CLOSE";
            UpdatePickerLook();
            Open();
        }

        /// <summary>Plays a list of story panels, then calls <paramref name="whenDone"/>.</summary>
        public void Play(List<StoryPanel> list, Action whenDone)
        {
            if (list == null || list.Count == 0) { if (whenDone != null) whenDone(); return; }
            done = whenDone;
            picking = false;
            panels = list;
            SetPickerVisible(false);
            skipBtn.GetComponentInChildren<Text>().text = "SKIP";
            BuildDots(list.Count);
            ShowPage(0);
            Open();
        }

        private void Open()
        {
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            shownAt = Time.unscaledTime;
        }

        private void SetPickerVisible(bool on)
        {
            heroGrid.gameObject.SetActive(on);
            subtitleText.gameObject.SetActive(on);
            art.gameObject.SetActive(!on);
            speakerText.gameObject.SetActive(!on);
            bodyText.gameObject.SetActive(!on);
            bubble.gameObject.SetActive(!on);
            bubbleTail.gameObject.SetActive(!on);
            dotsRoot.gameObject.SetActive(!on);
        }

        private void ShowPage(int i)
        {
            page = i;
            pageAt = Time.unscaledTime;
            StoryPanel p = panels[i];
            titleText.text = p.title;
            header.color = p.party ? SavedGreen : (p.face == StoryFace.Villain ? VillainPurple : (p.face == StoryFace.Hero ? HeroColour() : TownBlue));
            speakerText.text = string.IsNullOrEmpty(p.speaker) ? "" : p.speaker.ToUpper() + ":";
            fullText = p.text;
            revealT = 0f;
            bodyText.text = "";
            primaryLabel.text = p.button;
            skipBtn.gameObject.SetActive(panels.Count > 1 && i < panels.Count - 1);

            // picture
            Texture tex = null;
            if (p.world >= 1)
            {
                Sprite s = Resources.Load<Sprite>("MapWorlds/world_" + p.world.ToString("00"));
                if (s != null) tex = s.texture;
            }
            backdrop.texture = tex;
            backdrop.color = tex == null ? new Color(0.72f, 0.82f, 0.9f) : (p.grey ? new Color(0.62f, 0.64f, 0.68f) : Color.white);
            if (tex != null)
            {
                float h = (640f / 880f) * (tex.width / (float)tex.height);
                backdrop.uvRect = new Rect(0f, Mathf.Clamp01(0.45f - h * 0.5f), 1f, Mathf.Min(1f, h));
            }
            backdropVeil.enabled = p.grey;
            string fs = StoryData.FaceSprite(p.face);
            faceRing.gameObject.SetActive(fs != null);
            if (fs != null)
            {
                faceImg.sprite = Art(fs);
                faceDisc.color = p.face == StoryFace.Villain ? new Color(0.62f, 0.5f, 0.75f, 0.95f) : (p.face == StoryFace.Hero ? HeroColour() : new Color(1f, 0.93f, 0.78f, 0.95f));
            }
            for (int b = 0; b < bombs.Length; b++) bombs[b].gameObject.SetActive(p.bombs);
            confettiRoot.gameObject.SetActive(p.party);
            if (p.party)
                for (int k = 0; k < confetti.Length; k++)
                    confettiState[k] = new Vector3(UnityEngine.Random.Range(-430f, 430f), UnityEngine.Random.Range(-320f, 380f), UnityEngine.Random.Range(90f, 190f));
            for (int d = 0; d < dots.Count; d++) dots[d].color = d == i ? new Color(0.95f, 0.55f, 0.1f) : new Color(0.8f, 0.82f, 0.86f);

            if (SoundSynth.Instance != null)
            {
                if (p.party) SoundSynth.Instance.Play(Sfx.Win, 1f, 0.6f);
                else if (p.bombs) SoundSynth.Instance.Play(Sfx.TickTock, 1f, 0.7f);
                else SoundSynth.Instance.Play(Sfx.Click, 1f, 0.5f);
            }
        }

        private Color HeroColour() { return StoryData.HasHero ? StoryData.CurrentHero.colour : TownBlue; }

        private void BuildDots(int n)
        {
            foreach (Image d in dots) Destroy(d.gameObject);
            dots.Clear();
            if (n < 2) return;
            for (int i = 0; i < n; i++)
                dots.Add(Img(dotsRoot, "Dot" + i, Disc(), Color.white, new Vector2(22f, 22f), new Vector2(0.5f, 0.5f), new Vector2((i - (n - 1) * 0.5f) * 40f, 0f)));
        }

        // ------------------------------------------------------------------ input

        private void Pick(int i)
        {
            picked = i;
            UpdatePickerLook();
            if (SoundSynth.Instance != null) SoundSynth.Instance.Play(Sfx.BlockSnap, 1.1f, 0.6f);
        }

        private void UpdatePickerLook()
        {
            for (int i = 0; i < heroCards.Length; i++)
            {
                if (heroCards[i] == null) continue;
                bool on = i == picked;
                heroRings[i].enabled = on;
                heroCards[i].rectTransform.localScale = Vector3.one * (on ? 1.04f : 1f);
                heroRings[i].rectTransform.localScale = heroCards[i].rectTransform.localScale;
            }
            primaryLabel.text = picked < 0 ? "PICK A HERO" : (pickingChange ? "PLAY AS " + StoryData.Heroes[picked].name.ToUpper() : "START AS " + StoryData.Heroes[picked].name.ToUpper());
            primaryBtn.interactable = picked >= 0;
            primaryBtn.GetComponent<Image>().color = picked >= 0 ? Green : new Color(0.7f, 0.72f, 0.76f);
        }

        private void OnPrimary()
        {
            if (Time.unscaledTime - shownAt < 0.25f) return; // a tap that opened the screen must not also press its button
            if (picking)
            {
                if (picked < 0) return;
                StoryData.SetHero(picked);
                Finish();
                return;
            }
            if (bodyText.text.Length < fullText.Length) { revealT = 999f; bodyText.text = fullText; return; } // finish the text first
            if (page < panels.Count - 1) ShowPage(page + 1);
            else Finish();
        }

        /// <summary>Keeps the story above a screen that has just opened underneath it (e.g. the map).</summary>
        public void BringToFront() { if (panel.gameObject.activeSelf) panel.SetAsLastSibling(); if (Celebrating) celeb.SetAsLastSibling(); }

        /// <summary>Test hook: closes the story without running what comes after it.</summary>
        public void QaClose() { panel.gameObject.SetActive(false); celeb.gameObject.SetActive(false); picking = false; done = null; celebDone = null; }

        /// <summary>Skips the rest of the story (the first-time hero choice cannot be skipped).</summary>
        public void Skip()
        {
            if (!IsOpen || FirstPick) return;
            if (Celebrating) { celebAt -= 10f; FinishCelebration(); return; }
            Finish();
        }

        private void Finish()
        {
            panel.gameObject.SetActive(false);
            picking = false;
            Action d = done;
            done = null;
            if (d != null) d();
        }

        // ------------------------------------------------------------------ motion

        private void Update()
        {
            if (Celebrating) { AnimateCelebration(Time.unscaledTime - celebAt); return; }
            if (!IsOpen || picking) return;
            float t = Time.unscaledTime;
            float pt = t - pageAt;
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.93f, 1f, Back(pt / 0.3f));
            if (bodyText.text.Length < fullText.Length)
            {
                revealT += Time.unscaledDeltaTime;
                int n = Mathf.Min(fullText.Length, Mathf.FloorToInt(revealT * 55f));
                bodyText.text = fullText.Substring(0, n);
            }
            if (faceRing.gameObject.activeSelf)
                faceRing.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-260f, 215f, Back(pt / 0.45f)), 170f + Mathf.Sin(t * 2.2f) * 8f);
            for (int b = 0; b < bombs.Length; b++)
            {
                if (!bombs[b].gameObject.activeSelf) continue;
                float k = Mathf.Abs(Mathf.Sin(t * 5.5f + b * 1.3f));
                bombs[b].rectTransform.localScale = Vector3.one * (1f + 0.07f * k) * Mathf.Clamp01(Back((pt - 0.25f - b * 0.1f) / 0.35f));
                bombs[b].rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 11f + b) * 4f);
            }
            if (confettiRoot.gameObject.activeSelf)
            {
                for (int k = 0; k < confetti.Length; k++)
                {
                    Vector3 s = confettiState[k];
                    s.y -= s.z * Time.unscaledDeltaTime;
                    if (s.y < -340f) { s.y = 340f; s.x = UnityEngine.Random.Range(-430f, 430f); }
                    confettiState[k] = s;
                    confetti[k].anchoredPosition = new Vector2(s.x + Mathf.Sin(t * 2f + k) * 14f, s.y);
                    confetti[k].localRotation = Quaternion.Euler(0f, 0f, t * (90f + k * 9f));
                }
            }
        }

        // ------------------------------------------------------------------ test hooks

        private static Vector2 ScreenPoint(Transform tr)
        {
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, tr.position);
            return new Vector2(sp.x, Screen.height - sp.y);
        }

        /// <summary>Test hook: the big button and every hero card on screen (pixels, origin top-left).</summary>
        public string QaInfo()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            Vector2 p = ScreenPoint(Celebrating ? celebContinue.transform : primaryBtn.transform);
            sb.Append("{\"state\":\"" + State + "\",\"page\":" + page + ",\"pages\":" + PageCount + ",\"title\":\"" + Title.Replace("\"", "'") + "\",\"bx\":" + Mathf.RoundToInt(p.x) + ",\"by\":" + Mathf.RoundToInt(p.y));
            Vector2 s = ScreenPoint(skipBtn.transform);
            sb.Append(",\"skip\":" + (skipBtn.gameObject.activeInHierarchy ? 1 : 0) + ",\"sx\":" + Mathf.RoundToInt(s.x) + ",\"sy\":" + Mathf.RoundToInt(s.y) + ",\"cards\":[");
            for (int i = 0; i < heroCards.Length; i++)
            {
                if (heroCards[i] == null) continue;
                Vector2 c = ScreenPoint(heroCards[i].transform);
                sb.Append((i > 0 ? "," : "") + "[" + Mathf.RoundToInt(c.x) + "," + Mathf.RoundToInt(c.y) + "]");
            }
            sb.Append("],\"hero\":" + (StoryData.HasHero ? StoryData.HeroIndex : -1) + "}");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ small ui helpers

        private static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; }

        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static Sprite Art(string name)
        {
            Sprite s;
            if (!sprites.TryGetValue(name, out s) || s == null) { s = Resources.Load<Sprite>("Story/" + name); sprites[name] = s; }
            return s;
        }

        private static Image Img(RectTransform parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 anchor, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            Image im = go.AddComponent<Image>();
            im.sprite = sprite;
            im.color = color;
            im.raycastTarget = false;
            return im;
        }

        private Text Txt(RectTransform parent, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, Color color)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = box;
            rt.anchoredPosition = pos;
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.alignment = align; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private Button Btn(RectTransform parent, string label, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, Action click)
        {
            Image im = Img(parent, label + "Button", Round(), color, box, anchor, pos);
            im.type = Image.Type.Sliced;
            im.raycastTarget = true;
            Button b = im.gameObject.AddComponent<Button>();
            b.targetGraphic = im;
            b.onClick.AddListener(delegate { if (click != null) click(); });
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
            round = UnityEngine.Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
            return round;
        }

        private static Sprite Disc()
        {
            if (disc != null) return disc;
            const int S = 128;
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
            disc = UnityEngine.Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return disc;
        }
    }
}
