using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// The shop (the map's Shop tab): the daily gift and free coins for a short video, then boosters, keys and gems,
    /// each with what the player owns and a price button (coins or gems). Built from code; see <see cref="Shop"/>.
    /// </summary>
    public sealed class ShopScreen : MonoBehaviour
    {
        public bool IsOpen { get { return panel != null && panel.gameObject.activeSelf; } }

        /// <summary>Asks the game to show a rewarded ad; the callback says whether it was watched to the end.</summary>
        public event Action<Action<bool>> AdRequested;

        private sealed class Tile
        {
            public Shop.Offer offer;
            public Text have, price;
            public Image btn;
        }

        private Font font;
        private RectTransform panel, card;
        private Text coinText, gemText, giftBtnText, adBtnText, adDesc, infoText;
        private Image giftBtn, adBtn;
        private readonly List<Tile> tiles = new List<Tile>();
        private static readonly Color Purple = new Color(0.55f, 0.36f, 0.85f);

        public void Build(RectTransform root, Font f)
        {
            font = f;
            card = UiKit.Card(root, font, "ShopPanel", "SHOP", Purple, out panel);
            coinText = UiKit.Wallet(card, font, Economy.Coin, new Vector2(-170f, -172f), 300f);
            gemText = UiKit.Wallet(card, font, Economy.Gem, new Vector2(150f, -172f), 240f);

            // free things
            giftBtn = FreeBox(new Vector2(-225f, -300f), "gift", "DAILY GIFT", Shop.GiftCoins + " coins + a bronze key", out giftBtnText, out _).GetComponent<Image>();
            giftBtn.GetComponent<Button>().onClick.AddListener(OnGift);
            adBtn = FreeBox(new Vector2(225f, -300f), Economy.Coin, "FREE COINS", "Watch a video: +" + Shop.AdCoins, out adBtnText, out adDesc).GetComponent<Image>();
            adBtn.GetComponent<Button>().onClick.AddListener(OnAd);

            Section("BOOSTERS  -  used instead of watching an ad", -418f);
            for (int i = 0; i < Shop.Boosters.Length; i++) MakeTile(Shop.Boosters[i], new Vector2((i - 1.5f) * 228f, -580f), new Vector2(214f, 280f));
            Section("KEYS  -  open chests in Quests", -758f);
            for (int i = 0; i < Shop.Keys.Length; i++) MakeTile(Shop.Keys[i], new Vector2((i - 1) * 300f, -910f), new Vector2(284f, 260f));
            Section("GEMS", -1078f);
            for (int i = 0; i < Shop.Gems.Length; i++) MakeTile(Shop.Gems[i], new Vector2((i - 0.5f) * 450f, -1230f), new Vector2(434f, 260f));

            infoText = UiKit.Txt(card, font, 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -1400f), new Vector2(880f, 60f), UiKit.Soft, true);
            infoText.text = "Everything here is bought with coins and gems you win in the game.";
            Text cl;
            UiKit.Btn(card, font, "CLOSE", 44, UiKit.Orange, new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(420f, 100f), out cl).onClick.AddListener(Hide);

            SaveGame.Changed += delegate { if (IsOpen) Refresh(); };
            panel.gameObject.SetActive(false);
        }

        private RectTransform FreeBox(Vector2 pos, string icon, string title, string desc, out Text btnText, out Text descText)
        {
            Image bg = UiKit.Panel(card, "Free", new Color(0.93f, 0.97f, 0.88f), new Vector2(440f, 160f), new Vector2(0.5f, 1f), pos);
            RectTransform r = bg.rectTransform;
            UiKit.Img(r, "Icon", Economy.Icon(icon), Color.white, new Vector2(88f, 88f), new Vector2(0f, 0.5f), new Vector2(60f, 4f));
            UiKit.Txt(r, font, 30, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(255f, -32f), new Vector2(290f, 40f), UiKit.Ink).text = title;
            descText = UiKit.Txt(r, font, 22, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(255f, -66f), new Vector2(290f, 30f), UiKit.Soft);
            descText.fontStyle = FontStyle.Normal;
            descText.text = desc;
            Button b = UiKit.Btn(r, font, "FREE!", 28, UiKit.Green, new Vector2(0f, 0f), new Vector2(255f, 40f), new Vector2(270f, 56f), out btnText);
            return b.GetComponent<RectTransform>();
        }

        private void Section(string label, float y)
        {
            Text t = UiKit.Txt(card, font, 28, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-10f, y), new Vector2(880f, 40f), Purple);
            t.text = label;
            UiKit.Img(card, "Rule", null, new Color(0.55f, 0.36f, 0.85f, 0.25f), new Vector2(900f, 3f), new Vector2(0.5f, 1f), new Vector2(0f, y - 24f));
        }

        private void MakeTile(Shop.Offer o, Vector2 pos, Vector2 size)
        {
            Tile t = new Tile { offer = o };
            Image bg = UiKit.Panel(card, "Offer_" + o.id, UiKit.Tile, size, new Vector2(0.5f, 1f), pos);
            RectTransform r = bg.rectTransform;
            bool wide = size.x > 400f;
            UiKit.Img(r, "Icon", Economy.Icon(o.item), Color.white, new Vector2(92f, 92f), wide ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 1f), wide ? new Vector2(80f, 20f) : new Vector2(0f, -62f));
            if (o.amount > 1) UiKit.Txt(r, font, 30, TextAnchor.MiddleCenter, wide ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 1f), wide ? new Vector2(118f, -12f) : new Vector2(36f, -96f), new Vector2(70f, 36f), new Color(0.3f, 0.2f, 0.6f)).text = "x" + o.amount;
            Vector2 a = wide ? new Vector2(0f, 1f) : new Vector2(0.5f, 1f);
            float tx = wide ? 290f : 0f;
            UiKit.Txt(r, font, 28, wide ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, a, new Vector2(tx, wide ? -40f : -132f), new Vector2(wide ? 260f : size.x - 10f, 36f), UiKit.Ink).text = o.name;
            if (wide)
            {
                Text d = UiKit.Txt(r, font, 19, TextAnchor.UpperLeft, a, new Vector2(tx, -88f), new Vector2(260f, 52f), UiKit.Soft, true);
                d.text = o.desc;
            }
            // small tiles have no room for the description: the toast on buying says what it does
            t.have = UiKit.Txt(r, font, 22, wide ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, wide ? new Vector2(0f, 0f) : new Vector2(0.5f, 1f), wide ? new Vector2(80f + 20f, 34f) : new Vector2(0f, -170f), new Vector2(200f, 30f), UiKit.Soft);
            Text label;
            Button b = UiKit.Btn(r, font, "", 30, UiKit.Green, wide ? new Vector2(1f, 0f) : new Vector2(0.5f, 0f), wide ? new Vector2(-110f, 50f) : new Vector2(0f, 44f), new Vector2(wide ? 190f : 180f, 62f), out label);
            UiKit.Img(b.GetComponent<RectTransform>(), "Icon", Economy.Icon(o.priceItem), Color.white, new Vector2(40f, 40f), new Vector2(0f, 0.5f), new Vector2(34f, 0f));
            label.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            t.price = label;
            t.btn = b.GetComponent<Image>();
            Tile me = t;
            b.onClick.AddListener(delegate { OnBuy(me); });
            tiles.Add(t);
        }

        // ------------------------------------------------------------------ show / refresh

        public void Show()
        {
            Refresh();
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
        }

        public void Hide() { panel.gameObject.SetActive(false); }

        private void Refresh()
        {
            coinText.text = SaveGame.Coins.ToString("N0");
            gemText.text = SaveGame.Gems.ToString("N0");
            bool gift = Shop.GiftReady;
            giftBtnText.text = gift ? "FREE!" : "TOMORROW";
            giftBtn.color = gift ? UiKit.Green : UiKit.Grey;
            int ads = Shop.AdsLeft;
            adBtnText.text = ads > 0 ? "WATCH (" + ads + " left)" : "TOMORROW";
            adBtn.color = ads > 0 ? new Color(1f, 0.5f, 0.2f) : UiKit.Grey;
            foreach (Tile t in tiles)
            {
                t.price.text = t.offer.price.ToString("N0");
                t.btn.color = Shop.CanAfford(t.offer) ? UiKit.Green : UiKit.Grey;
                t.have.text = "You have " + SaveGame.Count(t.offer.item).ToString("N0");
            }
        }

        // ------------------------------------------------------------------ actions

        private void OnBuy(Tile t)
        {
            if (Shop.Buy(t.offer))
            {
                UiKit.Toast("Bought " + (t.offer.amount > 1 ? t.offer.amount + " " : "") + t.offer.name + "! " + t.offer.desc);
                UiKit.Sound(Sfx.Ding, 1.1f, 0.7f);
            }
            else
            {
                Economy.ItemDef p = Economy.Get(t.offer.priceItem);
                UiKit.Toast("Not enough " + (p != null ? p.name.ToLower() : "") + " yet. Win puzzles and open chests to earn more!");
                UiKit.Sound(Sfx.ErrorBuzz, 1f, 0.5f);
            }
            Refresh();
        }

        private void OnGift()
        {
            if (Shop.TakeGift() != null) { UiKit.Toast("Daily gift: +" + Shop.GiftCoins + " coins and a bronze key!"); UiKit.Sound(Sfx.Win, 1.2f, 0.6f); }
            else UiKit.Toast("You've opened today's gift. Come back tomorrow!");
            Refresh();
        }

        private void OnAd()
        {
            if (Shop.AdsLeft <= 0) { UiKit.Toast("No more free videos today. Come back tomorrow!"); return; }
            if (AdRequested == null) return;
            AdRequested(delegate (bool ok)
            {
                if (ok) { Shop.PayAd(); UiKit.Toast("+" + Shop.AdCoins + " coins!"); UiKit.Sound(Sfx.Ding, 1.2f, 0.7f); }
                Refresh();
            });
        }

        // ------------------------------------------------------------------ QA

        public string QaInfo() { return "{\"open\":" + (IsOpen ? "true" : "false") + "}"; }
        public void QaBuy(string id) { foreach (Tile t in tiles) if (t.offer.id == id) { OnBuy(t); return; } }
        public void QaGift() { OnGift(); }
        public void QaAd() { OnAd(); }
    }
}
