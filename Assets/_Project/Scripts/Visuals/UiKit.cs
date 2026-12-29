using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>Small helpers shared by the code-built menu screens (shop, rebuild): rects, images, text, buttons, sprites.</summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.13f, 0.16f, 0.27f);
        public static readonly Color Soft = new Color(0.4f, 0.45f, 0.58f);
        public static readonly Color Tile = new Color(0.95f, 0.91f, 0.82f);
        public static readonly Color Green = new Color(0.3f, 0.72f, 0.36f);
        public static readonly Color Grey = new Color(0.68f, 0.7f, 0.74f);
        public static readonly Color Orange = new Color(0.96f, 0.62f, 0.16f);

        public static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; }

        public static RectTransform NewRect(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        public static Image Img(RectTransform parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 anchor, Vector2 pos)
        {
            RectTransform r = NewRect(parent, name, anchor, pos, size);
            Image im = r.gameObject.AddComponent<Image>();
            im.sprite = sprite; im.color = color; im.raycastTarget = false;
            im.preserveAspect = name == "Icon";
            return im;
        }

        public static Image Panel(RectTransform parent, string name, Color color, Vector2 size, Vector2 anchor, Vector2 pos)
        {
            Image im = Img(parent, name, Round(), color, size, anchor, pos);
            im.type = Image.Type.Sliced;
            return im;
        }

        public static Text Txt(RectTransform parent, Font font, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, Color color, bool wrap = false)
        {
            RectTransform r = NewRect(parent, "Text", anchor, pos, box);
            Text t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.alignment = align; t.color = color;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (wrap) t.fontStyle = FontStyle.Normal;
            t.raycastTarget = false;
            return t;
        }

        public static Button Btn(RectTransform parent, Font font, string label, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, out Text text)
        {
            Image im = Panel(parent, label + "Button", color, box, anchor, pos);
            im.raycastTarget = true;
            Button b = im.gameObject.AddComponent<Button>();
            b.targetGraphic = im;
            Text t = Txt(im.rectTransform, font, size, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, box, Color.white);
            t.text = label;
            t.lineSpacing = 0.9f;
            Shadow sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.25f);
            sh.effectDistance = new Vector2(0f, -3f);
            text = t;
            return b;
        }

        /// <summary>A full-screen dimmed panel with the standard cream card and a coloured title ribbon.</summary>
        public static RectTransform Card(RectTransform root, Font font, string name, string title, Color ribbon, out RectTransform panel)
        {
            panel = NewRect(root, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(panel);
            Image dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.06f, 0.15f, 0.86f);
            dim.raycastTarget = true;
            Image c = Panel(panel, "Card", new Color(1f, 0.99f, 0.96f), new Vector2(980f, 1660f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f));
            RectTransform card = c.rectTransform;
            Image band = Panel(card, "Ribbon", ribbon, new Vector2(700f, 116f), new Vector2(0.5f, 1f), new Vector2(0f, -10f));
            Text t = Txt(band.rectTransform, font, 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(680f, 110f), Color.white);
            t.text = title;
            Shadow ts = t.gameObject.AddComponent<Shadow>(); ts.effectColor = new Color(0f, 0f, 0f, 0.35f); ts.effectDistance = new Vector2(0f, -4f);
            return card;
        }

        /// <summary>A coin or gem counter chip.</summary>
        public static Text Wallet(RectTransform parent, Font font, string item, Vector2 pos, float width)
        {
            Image w = Panel(parent, "Wallet_" + item, Tile, new Vector2(width, 72f), new Vector2(0.5f, 1f), pos);
            Img(w.rectTransform, "Icon", Economy.Icon(item), Color.white, new Vector2(56f, 56f), new Vector2(0f, 0.5f), new Vector2(44f, 0f));
            return Txt(w.rectTransform, font, 36, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(width * 0.5f + 40f, 2f), new Vector2(width - 90f, 60f),
                item == Economy.Gem ? new Color(0.3f, 0.2f, 0.6f) : new Color(0.55f, 0.35f, 0.05f));
        }

        public static void Toast(string msg)
        {
            UIManager ui = Object.FindFirstObjectByType<UIManager>();
            if (ui != null) ui.ShowToast(msg);
        }

        public static void Sound(Sfx s, float pitch = 1f, float vol = 0.7f) { if (SoundSynth.Instance != null) SoundSynth.Instance.Play(s, pitch, vol); }

        private static Sprite round;

        public static Sprite Round()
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
    }
}
