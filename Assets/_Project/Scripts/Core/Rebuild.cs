using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>
    /// Rebuilding the towns. The Baron's Grey Bombs left every town's best-loved places in ruins; each town has five
    /// landmarks (its bakery, well, barn, clock tower...) that the player rebuilds one after another with the town's own
    /// treasure plus coins. Each landmark pays experience (the last one gems too), and a fully rebuilt town pays 5 extra
    /// coins on every puzzle won there. What is built is kept in the save (claimed ids "build:town:landmark").
    /// </summary>
    public static class Rebuild
    {
        public const int PerTown = 5;

        private static readonly int[] TreasureCost = { 5, 8, 12, 15, 20 };
        private static readonly int[] CoinCost = { 50, 100, 150, 200, 300 };
        private static readonly int[] XpReward = { 30, 50, 70, 90, 150 };
        public const int RebuiltBonusCoins = 5;

        // "Name|icon" for the five landmarks of each town (icons are Resources/Items/lm_<icon>)
        private static readonly string[][] Landmarks =
        {
            new[] { "Bakery|shop", "Village Well|well", "Red Barn|barn", "Market Stall|stall", "Bell Clock Tower|clocktower" },
            new[] { "Fish Market|stall", "Net Shed|house", "Boat Bridge|bridge", "Pier Fountain|fountain", "Lighthouse|lighthouse" },
            new[] { "Goat Barn|barn", "Hill Lodge|house", "Rope Bridge|bridge", "Windmill|windmill", "Switchboard Tower|clocktower" },
            new[] { "Ice Lodge|house", "Skate Shop|shop", "Winter Bridge|bridge", "Frozen Fountain|fountain", "Watch Tower|clocktower" },
            new[] { "Water Well|well", "Bean Barn|barn", "Cafe Stall|stall", "Roastery|shop", "Estate House|house" },
            new[] { "Pumpkin Stall|stall", "Harvest Barn|barn", "Canyon Bridge|bridge", "Photo Studio|shop", "Old Windmill|windmill" },
            new[] { "Newsstand|stall", "Post Office|shop", "Apartment Block|house", "Town Fountain|fountain", "City Hall|clocktower" },
            new[] { "Music Shop|shop", "Snack Stall|stall", "Glen Bridge|bridge", "Dancing Fountain|fountain", "Big Wheel Mill|windmill" },
            new[] { "Moon Well|well", "Lens Shop|shop", "Stargazer Lodge|house", "Comet Bridge|bridge", "Star Tower|clocktower" },
            new[] { "Armory|barn", "Drawbridge|bridge", "Royal Fountain|fountain", "Gatehouse|house", "Great Clock|clocktower" },
            new[] { "Oasis Well|well", "Spice Shop|shop", "Lantern Bazaar|stall", "Caravan Inn|house", "Desert Tower|clocktower" },
            new[] { "Prize Stall|stall", "Toy Shop|shop", "Fun House|house", "Wishing Fountain|fountain", "Carousel Mill|windmill" },
            new[] { "Candle Shop|shop", "Choir House|house", "Stone Bridge|bridge", "Garden Fountain|fountain", "Chapel Tower|clocktower" },
            new[] { "Ticket Booth|stall", "Water Tower|well", "Engine Shed|barn", "Rail Bridge|bridge", "Station Clock|clocktower" },
            new[] { "Ship Shop|shop", "Sailor Inn|house", "Dock Bridge|bridge", "Harbour Fountain|fountain", "Harbour Light|lighthouse" },
        };

        private static string Part(int world, int k, int i)
        {
            string[] t = Landmarks[Mathf.Clamp(world - 1, 0, Landmarks.Length - 1)];
            return t[Mathf.Clamp(k, 0, PerTown - 1)].Split('|')[i];
        }

        public static string Name(int world, int k) { return Part(world, k, 0); }
        public static string IconId(int world, int k) { return "lm_" + Part(world, k, 1); }

        public static int Treasures(int k) { return TreasureCost[Mathf.Clamp(k, 0, PerTown - 1)]; }
        public static int Coins(int k) { return CoinCost[Mathf.Clamp(k, 0, PerTown - 1)]; }

        public static Economy.Reward RewardOf(int k)
        {
            Economy.Reward r = new Economy.Reward { title = "REBUILT" };
            if (k == PerTown - 1) r.Add(Economy.Gem, 5);
            r.xp = XpReward[Mathf.Clamp(k, 0, PerTown - 1)];
            return r;
        }

        private static string Id(int world, int k) { return "build:" + world + ":" + k; }

        public static bool Built(int world, int k) { return SaveGame.Claimed(Id(world, k)); }

        public static int BuiltCount(int world) { int n = 0; for (int k = 0; k < PerTown; k++) if (Built(world, k)) n++; return n; }

        public static bool Done(int world) { return BuiltCount(world) >= PerTown; }

        /// <summary>The landmark to build next (they go in order), or -1 when the town is rebuilt.</summary>
        public static int Next(int world) { for (int k = 0; k < PerTown; k++) if (!Built(world, k)) return k; return -1; }

        public static bool Affordable(int world, int k)
        {
            return SaveGame.Count(Economy.Treasure(world)) >= Treasures(k) && SaveGame.Coins >= Coins(k);
        }

        public static bool CanBuild(int world, int k) { return Quests.Reached(world) && k == Next(world) && Affordable(world, k); }

        /// <summary>Spends the treasure and coins, marks it built and pays its reward. Null if it can't be built yet.</summary>
        public static Economy.Reward Build(int world, int k)
        {
            if (!CanBuild(world, k)) return null;
            SaveGame.Add(Economy.Treasure(world), -Treasures(k), false);
            SaveGame.Add(Economy.Coin, -Coins(k), false);
            Economy.Reward r = RewardOf(k);
            Economy.Pay(r, false);
            SaveGame.SetClaimed(Id(world, k), false);
            SaveGame.Save();
            return r;
        }

        /// <summary>Landmarks that can be built right now, in all towns (the map's badge).</summary>
        public static int ReadyCount
        {
            get { int n = 0; for (int w = 1; w <= 15; w++) { int k = Next(w); if (k >= 0 && CanBuild(w, k)) n++; } return n; }
        }

        public static string QaInfo()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("{\"ready\":" + ReadyCount + ",\"built\":[");
            for (int w = 1; w <= 15; w++) { if (w > 1) sb.Append(','); sb.Append(BuiltCount(w)); }
            sb.Append("]}");
            return sb.ToString();
        }
    }
}
