using System.Collections.Generic;

namespace ColorGateBlast
{
    /// <summary>
    /// The shop: everything costs coins or gems earned in play (there is no real-money shop).
    /// Boosters bought here are used in puzzles instead of watching an ad (hint, pliers, +1 conveyor slot, revive kit);
    /// keys open chests; gems can be bought with coins. Once a day there is a free gift, and up to three times a day a
    /// short (test) video ad gives coins.
    /// </summary>
    public static class Shop
    {
        public sealed class Offer
        {
            public string id, item, name, desc, priceItem;
            public int amount, price;
        }

        public const string BoosterHint = "booster_hint", BoosterPliers = "booster_pliers", BoosterSlot = "booster_slot", BoosterRevive = "booster_revive";

        public static readonly Offer[] Boosters =
        {
            O("hint", BoosterHint, 1, Economy.Coin, 60, "Hint Gear", "Shows the best move. Used instead of an ad."),
            O("pliers", BoosterPliers, 1, Economy.Coin, 90, "Pliers", "Snips one piece off the tray."),
            O("slot", BoosterSlot, 1, Economy.Coin, 120, "Extra Slot", "+1 conveyor slot when it's full."),
            O("revive", BoosterRevive, 1, Economy.Gem, 2, "Revive Kit", "A second chance when you lose."),
        };

        public static readonly Offer[] Keys =
        {
            O("kb", Economy.KeyBronze, 1, Economy.Coin, 80, "Bronze Key", "Opens a bronze chest."),
            O("ks", Economy.KeySilver, 1, Economy.Coin, 250, "Silver Key", "Opens a silver chest."),
            O("kg", Economy.KeyGold, 1, Economy.Gem, 8, "Gold Key", "Opens a gold vault."),
        };

        public static readonly Offer[] Gems =
        {
            O("g1", Economy.Gem, 1, Economy.Coin, 300, "1 Gem", "Rare and shiny."),
            O("g5", Economy.Gem, 5, Economy.Coin, 1300, "5 Gems", "A handful - save 200 coins."),
        };

        private static Offer O(string id, string item, int amount, string priceItem, int price, string name, string desc)
        {
            return new Offer { id = id, item = item, amount = amount, priceItem = priceItem, price = price, name = name, desc = desc };
        }

        public static Offer Find(string id)
        {
            foreach (Offer[] list in new[] { Boosters, Keys, Gems }) foreach (Offer o in list) if (o.id == id) return o;
            return null;
        }

        public static bool CanAfford(Offer o) { return SaveGame.Count(o.priceItem) >= o.price; }

        public static bool Buy(Offer o)
        {
            if (o == null || !CanAfford(o)) return false;
            SaveGame.Add(o.priceItem, -o.price, false);
            SaveGame.Add(o.item, o.amount, false);
            SaveGame.Count2("buy", 1, false);
            SaveGame.Save();
            return true;
        }

        // ------------------------------------------------------------------ free coins

        public const int GiftCoins = 30, AdCoins = 50, AdsPerDay = 3;
        private const string GiftId = "day:gift";

        public static bool GiftReady { get { return !SaveGame.Claimed(GiftId); } }

        /// <summary>Today's free gift: 30 coins and a bronze key.</summary>
        public static Economy.Reward TakeGift()
        {
            if (!GiftReady) return null;
            Economy.Reward r = new Economy.Reward { title = "DAILY GIFT" };
            r.Add(Economy.Coin, GiftCoins);
            r.Add(Economy.KeyBronze, 1);
            Economy.Pay(r, false);
            SaveGame.SetClaimed(GiftId, false);
            SaveGame.Save();
            return r;
        }

        public static int AdsLeft { get { return System.Math.Max(0, AdsPerDay - SaveGame.Stat("d_adcoins")); } }

        /// <summary>After a rewarded ad was watched to the end.</summary>
        public static void PayAd()
        {
            if (AdsLeft <= 0) return;
            SaveGame.AddStat("d_adcoins", 1, false);
            SaveGame.Add(Economy.Coin, AdCoins, false);
            SaveGame.Save();
        }

        /// <summary>Something new to see in the shop (the map's badge): the gift.</summary>
        public static bool HasNews { get { return GiftReady; } }
    }
}
