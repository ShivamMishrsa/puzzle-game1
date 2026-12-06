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
        private float shownAt;

        public bool IsOpen { get { return panel != null && panel.gameObject.activeSelf; } }
        /// <summary>"none", "hero" (the picker) or "panel".</summary>
        public string State { get { return !IsOpen ? "none" : picking ? "hero" : "panel"; } }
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

            speakerText = Txt(card, 36, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0f, -828f), new Vector2(860f, 54f), new Color(0.93f, 0.45f, 0.1f));
            bodyText = Txt(card, 42, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -1010f), new Vector2(860f, 300f), Ink);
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
            dotsRoot.gameObject.SetActive(!on);
        }

        private void ShowPage(int i)
        {
            page = i;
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
        public void BringToFront() { if (IsOpen) panel.SetAsLastSibling(); }

        /// <summary>Test hook: closes the story without running what comes after it.</summary>
        public void QaClose() { panel.gameObject.SetActive(false); picking = false; done = null; }

        /// <summary>Skips the rest of the story (the first-time hero choice cannot be skipped).</summary>
        public void Skip()
        {
            if (!IsOpen || FirstPick) return;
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
            if (!IsOpen || picking) return;
            float t = Time.unscaledTime;
            if (bodyText.text.Length < fullText.Length)
            {
                revealT += Time.unscaledDeltaTime;
                int n = Mathf.Min(fullText.Length, Mathf.FloorToInt(revealT * 55f));
                bodyText.text = fullText.Substring(0, n);
            }
            if (faceRing.gameObject.activeSelf)
                faceRing.anchoredPosition = new Vector2(215f, 170f + Mathf.Sin(t * 2.2f) * 8f);
            for (int b = 0; b < bombs.Length; b++)
            {
                if (!bombs[b].gameObject.activeSelf) continue;
                float k = Mathf.Abs(Mathf.Sin(t * 5.5f + b * 1.3f));
                bombs[b].rectTransform.localScale = Vector3.one * (1f + 0.07f * k);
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
            Vector2 p = ScreenPoint(primaryBtn.transform);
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
