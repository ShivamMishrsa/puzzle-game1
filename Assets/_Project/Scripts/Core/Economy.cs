using System.Collections.Generic;
using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>
    /// Everything the player can earn and own, and what each puzzle pays:
    /// coins (spent in the shop), gems (rare), bronze / silver / gold keys (they will open chests and gates), and a
    /// treasure from every town (golden wheat from the farm, pearl shells from the cove, windmill cogs from the ridge...),
    /// plus explorer experience. Icons are Resources/Items/&lt;id&gt;.png.
    /// </summary>
    public static class Economy
    {
        public enum Kind { Currency, Key, Treasure, Booster }

        public sealed class ItemDef
        {
            public string id, name, desc;
            public Kind kind;
            public int world;     // the town a treasure comes from (1..15), 0 for the others
            public ItemDef(string id, string name, Kind kind, int world, string desc) { this.id = id; this.name = name; this.kind = kind; this.world = world; this.desc = desc; }
        }

        public const string Coin = "coin", Gem = "gem", KeyBronze = "key_bronze", KeySilver = "key_silver", KeyGold = "key_gold";

        public static readonly ItemDef[] Items =
        {
            new ItemDef(Coin, "Coins", Kind.Currency, 0, "Earned from every puzzle. Spend them in the shop."),
            new ItemDef(Gem, "Gems", Kind.Currency, 0, "Rare! Won from town bosses and daily challenges."),
            new ItemDef(KeyBronze, "Bronze Key", Kind.Key, 0, "Won from every puzzle. Opens bronze chests and gates."),
            new ItemDef(KeySilver, "Silver Key", Kind.Key, 0, "Won halfway through each town. Opens silver chests and gates."),
            new ItemDef(KeyGold, "Gold Key", Kind.Key, 0, "Won from each town's master bomb. Opens the gold vaults."),
            T(1, "wheat", "Golden Wheat", "Grown on the farms of Alarm Clock Alley."),
            T(2, "pearl", "Pearl Shell", "Found by the fishermen of Cassette Cove."),
            T(3, "cog", "Windmill Cog", "From the great windmill of Rotary Ridge."),
            T(4, "frost", "Frost Crystal", "Formed on the frozen rink of Pocket Watch Pond."),
            T(5, "beans", "Coffee Beans", "Picked and dried at Espresso Estate."),
            T(6, "pumpkin", "Harvest Pumpkin", "The pride of Camera Canyon's harvest."),
            T(7, "typekey", "Typewriter Key", "Clacked loose in the offices of Typewriter Town."),
            T(8, "record", "Music Record", "Played on the giant gramophone of Gramophone Glen."),
            T(9, "lens", "Star Lens", "Polished by the astronomers of Orrery Observatory."),
            T(10, "spring", "Clock Spring", "Wound in the great clock of Tourbillon Tower."),
            T(11, "lantern", "Desert Lantern", "Lit in the markets of Clocktower Court."),
            T(12, "robot", "Tin Robot", "A clockwork toy from Automaton Arcade."),
            T(13, "pipe", "Organ Pipe", "From the chapel organ of Organ Loft."),
            T(14, "ticket", "Golden Ticket", "A ride on the steam train of Locomotive Yard."),
            T(15, "compass", "Brass Compass", "Guides the ships home to Submarine Dock."),
            new ItemDef("booster_hint", "Hint Gear", Kind.Booster, 0, "Shows the best move in a puzzle, no ad needed."),
            new ItemDef("booster_pliers", "Pliers", Kind.Booster, 0, "Snips one piece off the tray, no ad needed."),
            new ItemDef("booster_slot", "Extra Slot", Kind.Booster, 0, "+1 conveyor slot when it's full, no ad needed."),
            new ItemDef("booster_revive", "Revive Kit", Kind.Booster, 0, "A second chance when you lose, no ad needed."),
        };

        private static ItemDef T(int world, string id, string name, string desc) { return new ItemDef("t_" + id, name, Kind.Treasure, world, desc); }

        private static Dictionary<string, ItemDef> byId;

        public static ItemDef Get(string id)
        {
            if (byId == null) { byId = new Dictionary<string, ItemDef>(); foreach (ItemDef d in Items) byId[d.id] = d; }
            ItemDef r;
            return byId.TryGetValue(id, out r) ? r : null;
        }

        /// <summary>The treasure of a town (1..15).</summary>
        public static string Treasure(int world)
        {
            foreach (ItemDef d in Items) if (d.kind == Kind.Treasure && d.world == world) return d.id;
            return Items[5].id;
        }

        public static Sprite Icon(string id) { return Resources.Load<Sprite>("Items/" + id); }

        // ------------------------------------------------------------------ rewards

        /// <summary>What a puzzle (or a daily challenge) pays.</summary>
        public sealed class Reward
        {
            public readonly List<ItemStack> items = new List<ItemStack>();
            public int xp;
            public string title = "";
            public void Add(string id, int n) { if (n <= 0) return; foreach (ItemStack s in items) if (s.id == id) { s.n += n; return; } items.Add(new ItemStack(id, n)); }
            public int Of(string id) { foreach (ItemStack s in items) if (s.id == id) return s.n; return 0; }
        }

        private static bool IsBoss(int level) { return level % 10 == 0; }
        private static int Town(int level) { return Mathf.Clamp((level - 1) / 10 + 1, 1, 15); }

        /// <summary>
        /// The first win of a level: 20 coins + 10 a star, a bronze key (a silver one on each town's 5th level), the town's
        /// treasure (2 + stars), and 10 + 10 a star experience. The town's master bomb (every 10th level) pays 100 coins
        /// more, a gold key, 5 gems, 4 extra treasures and 50 extra experience.
        /// </summary>
        public static Reward FirstWin(int level, int stars)
        {
            Reward r = new Reward { title = "FIRST WIN" };
            bool boss = IsBoss(level);
            r.Add(Coin, 20 + 10 * stars + (boss ? 100 : 0));
            if (boss) { r.Add(KeyGold, 1); r.Add(Gem, 5); }
            else r.Add(level % 10 == 5 ? KeySilver : KeyBronze, 1);
            r.Add(Treasure(Town(level)), 2 + stars + (boss ? 4 : 0));
            r.xp = 10 + 10 * stars + (boss ? 50 : 0);
            return r;
        }

        /// <summary>A replay that beats the best stars: 10 coins, 1 treasure and 10 experience for each new star.</summary>
        public static Reward MoreStars(int level, int stars, int before)
        {
            int k = Mathf.Max(0, stars - before);
            Reward r = new Reward { title = "NEW BEST" };
            r.Add(Coin, 10 * k);
            r.Add(Treasure(Town(level)), k);
            r.xp = 10 * k;
            return r;
        }

        /// <summary>Any other replay: a little something (5 coins, 1 treasure, 5 experience).</summary>
        public static Reward Replay(int level)
        {
            Reward r = new Reward { title = "REPLAY" };
            r.Add(Coin, 5);
            r.Add(Treasure(Town(level)), 1);
            r.xp = 5;
            return r;
        }

        public const int DailyCoins = 100, DailyGems = 2;

        /// <summary>Pays a won level into the save and returns what was paid (for the win screen).</summary>
        public static Reward PayWin(int level, int stars)
        {
            int before = SaveGame.PaidStars(level);
            Reward r = before <= 0 ? FirstWin(level, stars) : stars > before ? MoreStars(level, stars, before) : Replay(level);
            if (Rebuild.Done(Town(level))) r.Add(Coin, Rebuild.RebuiltBonusCoins);   // a rebuilt town pays a little extra
            Pay(r, false);
            SaveGame.SetPaidStars(level, stars, false);
            SaveGame.Save();
            return r;
        }

        /// <summary>The daily challenge's bonus, added to a level's reward.</summary>
        public static void PayDaily(Reward into)
        {
            Reward d = new Reward();
            d.Add(Coin, DailyCoins);
            d.Add(Gem, DailyGems);
            Pay(d, true);
            if (into != null) { foreach (ItemStack s in d.items) into.Add(s.id, s.n); }
        }

        /// <summary>Pays any reward (a quest, a chest) into the save.</summary>
        public static void Pay(Reward r, bool save)
        {
            foreach (ItemStack s in r.items) SaveGame.Add(s.id, s.n, false);
            SaveGame.AddXp(r.xp, false);
            if (save) SaveGame.Save();
        }
    }
}
