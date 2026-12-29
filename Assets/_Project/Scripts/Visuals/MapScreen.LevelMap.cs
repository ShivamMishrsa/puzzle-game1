using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// The 150-level map: 15 painted world backgrounds (Resources/MapWorlds/world_XX.png, trail already painted in) stacked
    /// bottom to top, one wooden level medallion per level at the positions in Resources/MapWorlds/level_map.json, and a
    /// signpost per world. Design units: the map is 412 wide; everything is built at 3x (the art's resolution) inside one
    /// layer that is scaled to the scroll view's width. Only the worlds near the visible area are switched on, and only
    /// their background textures are loaded.
    /// </summary>
    public sealed partial class MapScreen
    {
        // ------------------------------------------------------------------ data (level_map.json)
        [Serializable] private class MapSign { public float x, y, width, height; public string side; }
        [Serializable] private class MapWorld { public int index; public string name, subtitle, theme, ringColor, image; public int firstLevel, lastLevel; public float bandBottom, bandHeight; public MapSign sign; }
        [Serializable] private class MapLevel { public int level, world; public float x, y; public bool milestone; }
        [Serializable] private class MapData { public float designWidth, mapHeight; public MapWorld[] worlds; public MapLevel[] levels; }

        private sealed class LevelNode
        {
            public RectTransform root, chest, check;
            public Image halo, shadow, ring, rim, fill, lockRim, lockBody, lockIcon, chestShadow;
            public Image[] star = new Image[3], starEdge = new Image[3];
            public Text label, chestText;
            public Shadow labelShadow;
            public Vector2 pos;      // design units, y up from the map bottom
            public bool milestone;
            public int world;        // 0-based
            public float radius = 27f, shakeUntil;
        }

        private const float U = 3f;                    // layer units per design unit (the art is 3x)
        private const float NodeScale = 0.8f;          // level buttons drawn a little smaller than their design size
        private const float MapAnimPeriod = 1.8f;      // glow pulse / YOU tag bob
        private MapData mapData;
        private RectTransform mapLayer, bgLayer, nodeLayer, topLayer, youPin;
        private GameObject youPill;
        private Image youFaceRing, youFaceBg, youFace;
        private Image[] worldBg;
        private RectTransform[] worldGroup;
        private Color[] worldRing;
        private readonly LevelNode[] mapNodes = new LevelNode[TotalLevels + 1];
        private float layerScale = 1f, lastViewWidth = -1f;
        private Coroutine focusRoutine;
        private Image[] signBadge, signBadgeBomb, signBuild;
        private Text[] signBuildText;
        private RectTransform[] signPlank;
        private Text[] signBadgeText;
        /// <summary>Towns still under the Baron's grey spell (not reached yet) get a grey haze that fades in at their lower edge.</summary>
        private static readonly Color GreyHaze = new Color(0.36f, 0.38f, 0.44f, 0.42f);
        private Image[] worldHaze;
        private static Sprite hazeSprite;

        private static Sprite HazeSprite()
        {
            if (hazeSprite != null) return hazeSprite;
            Texture2D t = MapTex(4, 128);
            Color32[] px = new Color32[4 * 128];
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 4; x++)
                    px[y * 4 + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((y + 0.5f) / 128f / 0.12f)));
            t.SetPixels32(px);
            t.Apply();
            hazeSprite = Sprite.Create(t, new Rect(0, 0, 4, 128), new Vector2(0.5f, 0.5f), 100f);
            return hazeSprite;
        }

        private static Sprite flatDisc, woodDone, woodCurrent, woodLocked, glowSprite, plankSprite, chestSprite, pillSprite, arrowSprite;

        private static Color Hex(string h) { Color c; return ColorUtility.TryParseHtmlString(h, out c) ? c : Color.white; }

        // ------------------------------------------------------------------ build

        private void BuildLevelMap()
        {
            TextAsset ta = Resources.Load<TextAsset>("MapWorlds/level_map");
            mapData = JsonUtility.FromJson<MapData>(ta.text);
            float w = mapData.designWidth * U, h = mapData.mapHeight * U;

            mapLayer = NewRect(content, "MapLayer");
            mapLayer.anchorMin = mapLayer.anchorMax = Vector2.zero;
            mapLayer.pivot = Vector2.zero;
            mapLayer.sizeDelta = new Vector2(w, h);
            mapLayer.anchoredPosition = Vector2.zero;
            bgLayer = Stretch(NewRect(mapLayer, "Backgrounds"));
            nodeLayer = Stretch(NewRect(mapLayer, "Levels"));
            topLayer = Stretch(NewRect(mapLayer, "Top"));

            int nw = mapData.worlds.Length;
            signBuild = new Image[nw]; signBuildText = new Text[nw];
            signBadge = new Image[nw]; signBadgeBomb = new Image[nw]; signBadgeText = new Text[nw]; signPlank = new RectTransform[nw];
            worldBg = new Image[nw];
            worldGroup = new RectTransform[nw];
            worldRing = new Color[nw];
            for (int i = 0; i < nw; i++)
            {
                MapWorld mw = mapData.worlds[i];
                worldRing[i] = Hex(mw.ringColor);
                // background band: +2 units of overlap so no hairline seam shows between two worlds
                Image bg = Img(bgLayer, "World" + mw.index, null, MapShade, new Vector2(w, mw.bandHeight * U + 2f), Vector2.zero, new Vector2(w * 0.5f, (mw.bandBottom + mw.bandHeight * 0.5f) * U));
                bg.enabled = false;
                worldBg[i] = bg;
                worldGroup[i] = Stretch(NewRect(nodeLayer, "World" + mw.index + "Levels"));
            }
            LoadExtras();                                // Sheru's places: the signposts keep clear of them
            worldHaze = new Image[nw];
            for (int i = 0; i < nw; i++)
            {
                MapWorld mw = mapData.worlds[i];
                worldHaze[i] = Img(bgLayer, "GreyHaze" + mw.index, HazeSprite(), GreyHaze, new Vector2(w, mw.bandHeight * U + 2f), Vector2.zero, new Vector2(w * 0.5f, (mw.bandBottom + mw.bandHeight * 0.5f) * U));
                worldHaze[i].enabled = false;
            }
            for (int i = 0; i < nw; i++) BuildSign(i);   // signs first: the level buttons of a world are drawn over its sign
            foreach (MapLevel ml in mapData.levels)
                if (ml.level >= 1 && ml.level <= TotalLevels) mapNodes[ml.level] = BuildNode(ml);
            BuildYouPin();
            BuildWildlifeLayers();
            BuildWildlife();
        }

        private static RectTransform NewRect(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            return r;
        }

        private static Image MapImg(RectTransform parent, string name, Sprite s, Color c, Vector2 size, Vector2 pos)
        {
            return Img(parent, name, s, c, size, Vector2.zero, pos);
        }

        private Text MapText(RectTransform parent, string text, int size, Color color, Vector2 pos, Vector2 box, TextAnchor align)
        {
            Text t = Label(parent, text, size, color, Vector2.zero, pos, box, false);
            t.alignment = align;
            return t;
        }

        private void BuildSign(int wi)
        {
            MapWorld mw = mapData.worlds[wi];
            RectTransform g = worldGroup[wi];
            Color ink = Hex("#FFF3DF");
            // measure the plank: "World N" small, the world name bold (padding 7 x 12, a 5-unit colour strip on the left)
            Text small = MapText(g, mw.subtitle, 33, new Color(ink.r, ink.g, ink.b, 0.85f), Vector2.zero, new Vector2(10f, 10f), TextAnchor.MiddleLeft);
            Text big = MapText(g, mw.name, 45, ink, Vector2.zero, new Vector2(10f, 10f), TextAnchor.MiddleLeft);
            float textW = Mathf.Max(small.preferredWidth, big.preferredWidth) / U;
            float pw = textW + 24f + 5f, ph = 45f;
            float top = mw.sign.y + mw.sign.height;

            // the design puts the sign just above the world's first level, which can cover its second level:
            // use whichever side (left / right edge) stays clearer of the world's first three levels
            float leftX = 16f, rightX = mapData.designWidth - 16f - pw;
            float designX = mw.sign.side == "left" ? leftX : rightX;
            float otherX = designX == leftX ? rightX : leftX;
            float cOther = (SignHitsMascot(otherX, pw, top, ph) || SignHitsVillage(otherX, pw, top, ph)) ? -1000f : SignClearance(mw, otherX, pw, top, ph);
            float cDesign = (SignHitsMascot(designX, pw, top, ph) || SignHitsVillage(designX, pw, top, ph)) ? -1000f : SignClearance(mw, designX, pw, top, ph);
            float x0 = cOther > cDesign + 4f ? otherX : designX;
            bool alignLeft = x0 == leftX;

            Image shadow = MapImg(g, "SignShadow" + mw.index, PlankSprite(), Hex("#5E3613"), new Vector2(pw, ph) * U, new Vector2(x0 + pw * 0.5f, top - ph * 0.5f - 3f) * U);
            shadow.type = Image.Type.Sliced;
            Image post = MapImg(g, "SignPost" + mw.index, null, Hex("#6A3E17"), new Vector2(6f, 24f) * U, new Vector2(alignLeft ? x0 + 27f : x0 + pw - 27f, top - ph - 12f) * U);
            Image plank = MapImg(g, "Sign" + mw.index, PlankSprite(), Color.white, new Vector2(pw, ph) * U, new Vector2(x0 + pw * 0.5f, top - ph * 0.5f) * U);
            plank.type = Image.Type.Sliced;
            Image strip = Img(plank.rectTransform, "Strip", null, worldRing[wi], new Vector2(5f * U, ph * U - 10f), new Vector2(0f, 0.5f), new Vector2(2.5f * U + 2f, 0f));
            small.rectTransform.SetParent(plank.rectTransform, false);
            big.rectTransform.SetParent(plank.rectTransform, false);
            foreach (Text t in new[] { small, big })
            {
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0f, 1f);
                t.rectTransform.pivot = new Vector2(0f, 0.5f);
                t.rectTransform.sizeDelta = new Vector2(textW * U + 4f, t == small ? 13f * U : 18f * U);
            }
            small.rectTransform.anchoredPosition = new Vector2(17f * U, -(7f + 6.5f) * U);
            big.rectTransform.anchoredPosition = new Vector2(17f * U, -(7f + 13f + 9f) * U);
            post.raycastTarget = false; strip.raycastTarget = false;
            plank.raycastTarget = true;
            Button story = plank.gameObject.AddComponent<Button>();
            story.targetGraphic = plank;
            int town = mw.index;
            story.onClick.AddListener(delegate { if (TownStoryRequested != null) TownStoryRequested(town); });
            // the story: how many of this town's 10 bombs are defused (or SAVED)
            float bx = alignLeft ? x0 + pw - 34f : x0 + 34f;
            Image badge = MapImg(g, "BombBadge" + mw.index, PillSprite(), Hex("#2B3036"), new Vector2(64f, 22f) * U, new Vector2(bx, top - ph - 9f) * U);
            badge.type = Image.Type.Sliced;
            Image bomb = Img(badge.rectTransform, "Bomb", Resources.Load<Sprite>("Story/bomb"), Color.white, new Vector2(20f, 20f) * U, new Vector2(0f, 0.5f), new Vector2(12f * U, 1f * U));
            Text count = Label(badge.rectTransform, "0/10", 39, Color.white, new Vector2(0.5f, 0.5f), new Vector2(9f * U, 0f), new Vector2(46f, 22f) * U, false);
            signBadge[wi] = badge; signBadgeBomb[wi] = bomb; signBadgeText[wi] = count;
            // rebuilding: how many of the town's 5 landmarks stand again (a tap opens the Rebuild screen)
            Image pill = MapImg(g, "BuildBadge" + mw.index, PillSprite(), Hex("#7A4A26"), new Vector2(64f, 22f) * U, new Vector2(bx, top - ph - 35f) * U);   // under the bomb counter
            pill.type = Image.Type.Sliced;
            pill.raycastTarget = true;
            Button pb = pill.gameObject.AddComponent<Button>();
            pb.targetGraphic = pill;
            pb.onClick.AddListener(delegate { if (TownRequested != null) TownRequested(town); });
            Image ham = Img(pill.rectTransform, "Hammer", Resources.Load<Sprite>("Items/hammer"), Color.white, new Vector2(20f, 20f) * U, new Vector2(0f, 0.5f), new Vector2(12f * U, 1f * U));
            ham.raycastTarget = false;
            Text bt = Label(pill.rectTransform, "0/5", 39, Color.white, new Vector2(0.5f, 0.5f), new Vector2(9f * U, 0f), new Vector2(46f, 22f) * U, false);
            bt.raycastTarget = false;
            signBuild[wi] = pill; signBuildText[wi] = bt;
            signPlank[wi] = plank.rectTransform;
        }

        /// <summary>Smallest gap (design units) between a sign rectangle and the medallions (with their stars) of the world's first levels.</summary>
        private float SignClearance(MapWorld mw, float x0, float pw, float top, float ph)
        {
            float best = float.MaxValue;
            float bottom = top - ph - 24f; // plank plus post
            foreach (MapLevel ml in mapData.levels)
            {
                if (ml.level < mw.firstLevel - 1 || ml.level > mw.firstLevel + 2) continue;
                float dx = Mathf.Max(x0 - ml.x, 0f, ml.x - (x0 + pw));
                float dy = Mathf.Max(bottom - ml.y, 0f, ml.y - top);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy) - 40f); // medallion + star arc
            }
            return best;
        }

        private LevelNode BuildNode(MapLevel ml)
        {
            LevelNode n = new LevelNode();
            n.pos = new Vector2(ml.x, ml.y);
            n.milestone = ml.milestone;
            n.world = Mathf.Clamp(ml.world - 1, 0, worldGroup.Length - 1);
            RectTransform g = worldGroup[n.world];
            n.root = NewRect(g, "Level" + ml.level);
            n.root.anchorMin = n.root.anchorMax = Vector2.zero;
            n.root.sizeDelta = Vector2.zero;
            n.root.anchoredPosition = n.pos * U;

            n.halo = MapImg(n.root, "Glow", GlowSprite(), new Color(1f, 0.78f, 0.35f, 0.8f), Vector2.one * 104f * U, Vector2.zero);
            n.shadow = MapImg(n.root, "Shadow", FlatDisc(), Color.black, Vector2.one, Vector2.zero);
            n.ring = MapImg(n.root, "Ring", FlatDisc(), Color.white, Vector2.one, Vector2.zero);
            n.rim = MapImg(n.root, "Rim", FlatDisc(), Color.white, Vector2.one, Vector2.zero);
            n.fill = MapImg(n.root, "Wood", WoodDone(), Color.white, Vector2.one, Vector2.zero);
            n.rim.raycastTarget = true;
            int level = ml.level;
            Button b = n.rim.gameObject.AddComponent<Button>();
            b.targetGraphic = n.fill;
            b.transition = Selectable.Transition.ColorTint;
            b.onClick.AddListener(delegate { OnMapNode(level); });
            n.label = MapText(n.root, level.ToString(), 57, Color.white, Vector2.zero, new Vector2(120f, 30f) * U, TextAnchor.MiddleCenter);
            n.labelShadow = n.label.gameObject.AddComponent<Shadow>();
            n.labelShadow.effectDistance = new Vector2(0f, -2f * U);
            for (int s = 0; s < 3; s++)
            {
                n.starEdge[s] = MapImg(n.root, "StarEdge" + s, HudSkin.Star, Color.white, Vector2.one * 21f * U, Vector2.zero);
                n.star[s] = MapImg(n.root, "Star" + s, HudSkin.Star, Color.white, Vector2.one * 17f * U, Vector2.zero);
            }
            n.lockRim = MapImg(n.root, "LockRim", FlatDisc(), Hex("#F4EDE2"), Vector2.one * 20f * U, Vector2.zero);
            n.lockBody = MapImg(n.lockRim.rectTransform, "LockBody", FlatDisc(), Hex("#6E6253"), Vector2.one * 16f * U, Vector2.zero);
            n.lockBody.rectTransform.anchorMin = n.lockBody.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            n.lockIcon = MapImg(n.lockRim.rectTransform, "Padlock", HudSkin.Padlock, Color.white, Vector2.one * 12f * U, Vector2.zero);
            n.lockIcon.rectTransform.anchorMin = n.lockIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            if (n.milestone)
            {
                n.chest = NewRect(n.root, "Chest");
                n.chest.anchorMin = n.chest.anchorMax = Vector2.zero;
                n.chest.sizeDelta = new Vector2(56f, 28f) * U;
                n.chestShadow = Img(n.chest, "ChestShadow", ChestSprite(), Hex("#5E3613"), n.chest.sizeDelta, new Vector2(0.5f, 0.5f), new Vector2(0f, -3f * U));
                n.chestShadow.type = Image.Type.Sliced;
                Image body = Img(n.chest, "ChestTag", ChestSprite(), Color.white, n.chest.sizeDelta, new Vector2(0.5f, 0.5f), Vector2.zero);
                body.type = Image.Type.Sliced;
                body.raycastTarget = true;   // a tap opens the chests (Quests > Chests)
                Button cb = n.chest.gameObject.AddComponent<Button>();   // on the tag itself, so a tap on its text counts too
                cb.targetGraphic = body;
                cb.onClick.AddListener(delegate { if (ChestsRequested != null) ChestsRequested(); });
                n.chestText = Label(n.chest, "Chest", 33, Hex("#FFE7B0"), new Vector2(0.5f, 0.5f), Vector2.zero, n.chest.sizeDelta, false);
                // a drawn tick (the UI font has no check-mark glyph)
                n.check = NewRect(n.chest, "Tick");
                n.check.anchorMin = n.check.anchorMax = new Vector2(0.5f, 0.5f);
                n.check.anchoredPosition = new Vector2(-17f * U, 0f);
                Image a = Img(n.check, "TickShort", null, Hex("#FFE7B0"), new Vector2(2.2f, 5.5f) * U, new Vector2(0.5f, 0.5f), new Vector2(-2.2f, -1f) * U);
                a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 40f);
                Image c = Img(n.check, "TickLong", null, Hex("#FFE7B0"), new Vector2(2.2f, 10f) * U, new Vector2(0.5f, 0.5f), new Vector2(1.6f, 1f) * U);
                c.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            }
            return n;
        }

        private void BuildYouPin()
        {
            youPin = NewRect(topLayer, "YouTag");
            youPin.anchorMin = youPin.anchorMax = Vector2.zero;
            youPin.sizeDelta = new Vector2(48f, 30f) * U;
            youPin.localScale = Vector3.one * NodeScale;
            Image arrow = Img(youPin, "Arrow", ArrowSprite(), Hex("#2B3036"), new Vector2(12f, 7f) * U, new Vector2(0.5f, 0.5f), new Vector2(0f, -10.5f * U));
            Image pill = Img(youPin, "Pill", PillSprite(), Hex("#2B3036"), new Vector2(46f, 21f) * U, new Vector2(0.5f, 0.5f), new Vector2(0f, 3.5f * U));
            pill.type = Image.Type.Sliced;
            Text t = Label(pill.rectTransform, "YOU", 36, Hex("#FFB23E"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 21f) * U, false);
            arrow.raycastTarget = false; pill.raycastTarget = false; t.raycastTarget = false;
            youPill = pill.gameObject;
            // with a hero: their face in a round bubble instead of the YOU tag
            youFaceRing = Img(youPin, "FaceRing", FlatDisc(), Color.white, new Vector2(46f, 46f) * U, new Vector2(0.5f, 0.5f), new Vector2(0f, 14f * U));
            youFaceBg = Img(youFaceRing.rectTransform, "FaceBg", FlatDisc(), Color.white, new Vector2(41f, 41f) * U, new Vector2(0.5f, 0.5f), Vector2.zero);
            youFace = Img(youFaceRing.rectTransform, "Face", null, Color.white, new Vector2(42f, 42f) * U, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f * U));
            youFaceRing.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ state

        private void OnMapNode(int level)
        {
            LevelNode n = mapNodes[level];
            if (n != null && (level > available || !Reachable(level))) n.shakeUntil = Time.unscaledTime + 0.35f;
            OnNode(level); // the existing level-start code (and its "finish level N first" message for locked ones)
        }

        private void RefreshLevelMap()
        {
            for (int i = 1; i <= TotalLevels; i++)
            {
                LevelNode n = mapNodes[i];
                if (n == null) continue;
                int st = GetStars(i);
                bool isCurrent = i == current && i <= available;
                bool done = !isCurrent && Reachable(i);
                bool locked = !isCurrent && !done;
                float r = isCurrent ? 38f : done ? (n.milestone ? 33f : 27f) : (n.milestone ? 30f : 25f);
                float border = isCurrent ? 5f : 4f;
                n.radius = r * NodeScale;
                n.root.localScale = Vector3.one * NodeScale;

                Color rimCol = isCurrent ? Hex("#FFD27A") : done ? (n.milestone ? Hex("#F2C14E") : Hex("#7A4A1E")) : (n.milestone ? Hex("#C9B27A") : Hex("#9C8C78"));
                Color shCol = isCurrent ? Hex("#7A4A1E") : done ? Hex("#6A3E17") : Hex("#85765F");
                float shOff = isCurrent ? 5f : 4f;
                SetDisc(n.shadow, 2f * r, new Vector2(0f, -shOff), shCol);
                n.ring.gameObject.SetActive(!locked);
                SetDisc(n.ring, 2f * r + 6f, Vector2.zero, worldRing[n.world]);
                SetDisc(n.rim, 2f * r, Vector2.zero, rimCol);
                SetDisc(n.fill, 2f * r - 2f * border, Vector2.zero, Color.white);
                n.fill.sprite = isCurrent ? WoodCurrent() : done ? WoodDone() : WoodLocked();
                n.halo.gameObject.SetActive(isCurrent);

                n.label.fontSize = isCurrent ? 84 : done ? (n.milestone ? 66 : 57) : (n.milestone ? 57 : 51);
                n.label.color = locked ? Hex("#F7F1E7") : Color.white;
                n.labelShadow.enabled = !locked;
                n.labelShadow.effectColor = isCurrent ? Hex("#8A4E18") : Hex("#7A4416");

                // three stars in an arc above finished levels
                Vector2[] sp = { new Vector2(-21f, r + 1f), new Vector2(0f, r + 8f), new Vector2(21f, r + 1f) };
                float[] rot = { 22f, 0f, -22f };
                for (int s = 0; s < 3; s++)
                {
                    bool earned = s < st;
                    n.star[s].gameObject.SetActive(done);
                    n.starEdge[s].gameObject.SetActive(done);
                    n.star[s].rectTransform.anchoredPosition = sp[s] * U;
                    n.starEdge[s].rectTransform.anchoredPosition = sp[s] * U;
                    n.star[s].rectTransform.localRotation = n.starEdge[s].rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot[s]);
                    n.star[s].color = earned ? Hex("#FFC93C") : Hex("#EFE6D6");
                    n.starEdge[s].color = earned ? Hex("#9A5A12") : Hex("#B9A88F");
                }

                n.lockRim.gameObject.SetActive(locked);
                n.lockRim.rectTransform.anchoredPosition = new Vector2(r - 5f, -(r - 7f)) * U;

                if (n.chest != null)
                {
                    float side = n.pos.x > mapData.designWidth * 0.5f ? -1f : 1f; // away from the map's centre line
                    n.chest.anchoredPosition = new Vector2(side * (r + 12f + 28f), 0f) * U;
                    bool opened = st > 0;
                    n.check.gameObject.SetActive(opened);
                    n.chestText.rectTransform.anchoredPosition = new Vector2(opened ? 5f * U : 0f, 0f);
                }
            }
            int curTown = StoryData.WorldOf(Mathf.Clamp(current, 1, TotalLevels));
            for (int w = 0; w < worldBg.Length; w++)
            {
                int town = w + 1;
                bool saved = StoryData.TownSaved(town);
                worldHaze[w].enabled = town > curTown && !saved;
                // the haze fades in only where it meets a clear world below; over another hazy world it carries straight on
                worldHaze[w].sprite = w > 0 && worldHaze[w - 1].enabled ? null : HazeSprite();
                if (signBadge[w] == null) continue;
                int n = StoryData.BombsDefused(town);
                signBadgeText[w].text = saved ? "SAVED" : n + "/10";
                signBadgeText[w].fontSize = saved ? 33 : 39;
                signBadgeBomb[w].gameObject.SetActive(!saved);
                signBadgeText[w].rectTransform.anchoredPosition = new Vector2(saved ? 0f : 9f * U, 0f);
                signBadge[w].color = saved ? Hex("#2E9E52") : Hex("#2B3036");
                if (signBuild[w] != null)
                {
                    bool reached = Quests.Reached(town);
                    signBuild[w].gameObject.SetActive(reached);
                    int b = Rebuild.BuiltCount(town);
                    signBuildText[w].text = b + "/" + Rebuild.PerTown;
                    bool canBuild = Rebuild.Next(town) >= 0 && Rebuild.CanBuild(town, Rebuild.Next(town));
                    signBuild[w].color = b >= Rebuild.PerTown ? Hex("#2E9E52") : canBuild ? Hex("#D9822B") : Hex("#7A4A26");
                }
            }
            PlaceYouPin(0f);
        }

        private static void SetDisc(Image im, float diameter, Vector2 offset, Color c)
        {
            im.rectTransform.sizeDelta = Vector2.one * diameter * U;
            im.rectTransform.anchoredPosition = offset * U;
            im.color = c;
        }

        private void PlaceYouPin(float bob)
        {
            LevelNode n = current >= 1 && current <= TotalLevels ? mapNodes[current] : null;
            bool show = n != null && current <= available;
            youPin.gameObject.SetActive(show);
            if (!show) return;
            // like the design: drawn just after the current level, so the next level (and its number) stays on top of the tag
            if (youPin.parent != n.root.parent || youPin.GetSiblingIndex() != n.root.GetSiblingIndex() + 1)
            {
                youPin.SetParent(n.root.parent, false);
                youPin.SetAsLastSibling();                               // take it out of the way first, then read the node's index
                youPin.SetSiblingIndex(n.root.GetSiblingIndex() + 1);
            }
            bool hero = StoryData.HasHero;
            if (hero && youFace.sprite == null || hero && youFace.sprite.name != StoryData.CurrentHero.sprite)
            {
                youFace.sprite = Resources.Load<Sprite>("Story/" + StoryData.CurrentHero.sprite);
                youFaceBg.color = StoryData.CurrentHero.colour;
            }
            youFaceRing.gameObject.SetActive(hero && youFace.sprite != null);
            youPill.SetActive(!youFaceRing.gameObject.activeSelf);
            youPin.anchoredPosition = (n.pos + new Vector2(0f, n.radius + ((youFaceRing.gameObject.activeSelf ? 30f : 40f) + bob) * NodeScale)) * U;
        }

        // ------------------------------------------------------------------ layout, culling, motion (called every frame while the map is open)

        private void UpdateLevelMap()
        {
            if (mapData == null) return;
            RectTransform vp = (RectTransform)scroll.viewport;
            float vw = vp.rect.width, vh = vp.rect.height;
            if (Mathf.Abs(vw - lastViewWidth) > 0.5f) ApplyMapScale(vw);

            // switch on only the worlds within a screen of the visible area; load / unload their background art
            float unit = U * layerScale;
            float lo = (-content.anchoredPosition.y - vh) / unit, hi = (-content.anchoredPosition.y + 2f * vh) / unit;
            for (int i = 0; i < worldBg.Length; i++)
            {
                MapWorld mw = mapData.worlds[i];
                bool near = mw.bandBottom + mw.bandHeight >= lo && mw.bandBottom <= hi;
                if (worldGroup[i].gameObject.activeSelf != near)
                {
                    worldGroup[i].gameObject.SetActive(near);
                    if (wildGroup != null) { wildGroup[i].gameObject.SetActive(near); skyGroup[i].gameObject.SetActive(near); }
                }
                if (near && worldBg[i].sprite == null)
                {
                    worldBg[i].sprite = Resources.Load<Sprite>("MapWorlds/" + System.IO.Path.GetFileNameWithoutExtension(mw.image));
                    worldBg[i].enabled = worldBg[i].sprite != null;
                }
                else if (!near && worldBg[i].sprite != null)
                {
                    Sprite s = worldBg[i].sprite;
                    worldBg[i].sprite = null;
                    worldBg[i].enabled = false;
                    if (s.texture != null) Resources.UnloadAsset(s.texture);
                }
            }

            // current level: slow gold glow pulse and a bobbing YOU tag (about 1.8 s)
            float k = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / MapAnimPeriod * 2f * Mathf.PI);
            LevelNode cur = current >= 1 && current <= TotalLevels ? mapNodes[current] : null;
            if (cur != null && cur.halo.gameObject.activeSelf)
            {
                cur.halo.rectTransform.localScale = Vector3.one * (0.94f + 0.12f * k);
                Color hc = cur.halo.color; hc.a = 0.55f + 0.45f * k; cur.halo.color = hc;
            }
            PlaceYouPin(5f * k);

            UpdateWildlife(Mathf.Min(Time.unscaledDeltaTime, 0.05f));

            // a small shake on a locked level
            for (int i = 1; i <= TotalLevels; i++)
            {
                LevelNode n = mapNodes[i];
                if (n == null || n.shakeUntil <= 0f) continue;
                float left = n.shakeUntil - Time.unscaledTime;
                if (left <= 0f) { n.shakeUntil = 0f; n.root.anchoredPosition = n.pos * U; continue; }
                n.root.anchoredPosition = (n.pos + new Vector2(Mathf.Sin(left * 60f) * 4f * (left / 0.35f), 0f)) * U;
            }
        }

        private void ApplyMapScale(float viewWidth)
        {
            lastViewWidth = viewWidth;
            layerScale = viewWidth / (mapData.designWidth * U);
            mapLayer.localScale = new Vector3(layerScale, layerScale, 1f);
            content.sizeDelta = new Vector2(0f, mapData.mapHeight * U * layerScale);
        }

        /// <summary>Scrolls (a short smooth glide) so the current level sits about 40% up the visible map.</summary>
        private IEnumerator FocusCurrentLevel()
        {
            yield return null;
            yield return null;
            RectTransform vp = (RectTransform)scroll.viewport;
            ApplyMapScale(vp.rect.width);
            float vh = vp.rect.height, ch = content.sizeDelta.y, range = Mathf.Max(1f, ch - vh);
            LevelNode n = mapNodes[Mathf.Clamp(current, 1, TotalLevels)];
            float y = n != null ? n.pos.y * U * layerScale : 0f;
            float target = Mathf.Clamp(y - vh * 0.4f, 0f, range);
            float start = Mathf.Clamp(target - vh * 0.25f, 0f, range);
            scroll.StopMovement();
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.45f;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                scroll.verticalNormalizedPosition = Mathf.Lerp(start, target, e) / range;
                yield return null;
            }
            scroll.verticalNormalizedPosition = target / range;
            focusRoutine = null;
        }

        /// <summary>Test hook: screen position (pixels, origin top-left) of a level's medallion, and whether it is on screen.</summary>
        public bool LevelNodeScreenPoint(int level, out Vector2 p)
        {
            p = Vector2.zero;
            if (!IsOpen || level < 1 || level > TotalLevels || mapNodes[level] == null || !mapNodes[level].root.gameObject.activeInHierarchy) return false;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, mapNodes[level].root.position);
            p = new Vector2(sp.x, Screen.height - sp.y);
            Rect vr = ((RectTransform)scroll.viewport).rect;
            Vector3 lp = ((RectTransform)scroll.viewport).InverseTransformPoint(mapNodes[level].root.position);
            return vr.Contains(new Vector2(lp.x, lp.y));
        }

        /// <summary>Test hook: [x, y, onScreen, badgeText] of every town sign (pixels, origin top-left).</summary>
        public string SignPoints()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("[");
            Rect vr = ((RectTransform)scroll.viewport).rect;
            for (int i = 0; i < signPlank.Length; i++)
            {
                RectTransform r = signPlank[i];
                bool on = r != null && r.gameObject.activeInHierarchy;
                Vector2 p = Vector2.zero;
                if (on)
                {
                    Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, r.position);
                    p = new Vector2(sp.x, Screen.height - sp.y);
                    Vector3 lp = ((RectTransform)scroll.viewport).InverseTransformPoint(r.position);
                    on = vr.Contains(new Vector2(lp.x, lp.y));
                }
                sb.Append((i > 0 ? "," : "") + "[" + Mathf.RoundToInt(p.x) + "," + Mathf.RoundToInt(p.y) + "," + (on ? 1 : 0) + ",\"" + (signBadgeText[i] != null ? signBadgeText[i].text : "") + "\"]");
            }
            return sb.Append("]").ToString();
        }

        /// <summary>Test hook: how many worlds are switched on and how many background images are loaded.</summary>
        public string MapCullInfo()
        {
            int on = 0, loaded = 0;
            for (int i = 0; i < worldGroup.Length; i++) { if (worldGroup[i].gameObject.activeSelf) on++; if (worldBg[i].sprite != null) loaded++; }
            return on + "/" + loaded;
        }

        // ------------------------------------------------------------------ procedural sprites

        private static Texture2D MapTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        /// <summary>Anti-aliased disc; optional radial gradient lit from (40%, 32% from the top), like the design's CSS.</summary>
        private static Sprite DiscSprite(Color inner, Color outer)
        {
            const int S = 128;
            Texture2D t = MapTex(S, S);
            Color32[] px = new Color32[S * S];
            float c = S * 0.5f, R = c - 1f;
            float lx = S * 0.40f, ly = S * (1f - 0.32f);
            float far = Mathf.Sqrt((S - lx) * (S - lx) + ly * ly) * 0.75f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float a = Mathf.Clamp01(R - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    float g = Mathf.Clamp01(Mathf.Sqrt((x + 0.5f - lx) * (x + 0.5f - lx) + (y + 0.5f - ly) * (y + 0.5f - ly)) / far);
                    Color col = Color.Lerp(inner, outer, g);
                    px[y * S + x] = new Color(col.r, col.g, col.b, a);
                }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite FlatDisc() { if (flatDisc == null) flatDisc = DiscSprite(Color.white, Color.white); return flatDisc; }
        private static Sprite WoodDone() { if (woodDone == null) woodDone = DiscSprite(Hex("#E9A85A"), Hex("#B8732E")); return woodDone; }
        private static Sprite WoodCurrent() { if (woodCurrent == null) woodCurrent = DiscSprite(Hex("#F2B35E"), Hex("#C77A2E")); return woodCurrent; }
        private static Sprite WoodLocked() { if (woodLocked == null) woodLocked = DiscSprite(Hex("#DCD0BF"), Hex("#B5A48D")); return woodLocked; }

        /// <summary>Soft round glow: full strength to 40% of the radius, fading out by 70%.</summary>
        private static Sprite GlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int S = 128;
            Texture2D t = MapTex(S, S);
            Color32[] px = new Color32[S * S];
            float c = S * 0.5f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.7f, d));
                    px[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels32(px);
            t.Apply();
            glowSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return glowSprite;
        }

        /// <summary>Rounded rectangle with a vertical gradient (9-sliced).</summary>
        private static Sprite RoundGradient(Color top, Color bottom, int radius)
        {
            int S = radius * 2 + 8;
            Texture2D t = MapTex(S, S);
            Color32[] px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, S - radius), cy = Mathf.Clamp(y + 0.5f, radius, S - radius);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    Color col = Color.Lerp(bottom, top, (y + 0.5f) / S);
                    // a light top edge, like the design's inset highlight
                    if (y >= S - 3 && a > 0f) col = Color.Lerp(col, Color.white, 0.25f);
                    px[y * S + x] = new Color(col.r, col.g, col.b, a);
                }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite PlankSprite() { if (plankSprite == null) plankSprite = RoundGradient(Hex("#B8793A"), Hex("#8E5525"), 24); return plankSprite; }
        private static Sprite ChestSprite() { if (chestSprite == null) chestSprite = RoundGradient(Hex("#C4843F"), Hex("#93561F"), 18); return chestSprite; }
        private static Sprite PillSprite() { if (pillSprite == null) pillSprite = RoundGradient(Color.white, Color.white, 30); return pillSprite; }

        /// <summary>Small downward-pointing triangle (the YOU tag's arrow).</summary>
        private static Sprite ArrowSprite()
        {
            if (arrowSprite != null) return arrowSprite;
            const int W = 48, H = 28;
            Texture2D t = MapTex(W, H);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float half = (y + 0.5f) / H * (W * 0.5f);       // widest at the top
                    float a = Mathf.Clamp01(half - Mathf.Abs(x + 0.5f - W * 0.5f) + 0.5f);
                    px[y * W + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels32(px);
            t.Apply();
            arrowSprite = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            return arrowSprite;
        }
    }
}
