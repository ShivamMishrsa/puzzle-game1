using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>
    /// Hero powers. Each of the six heroes (see <see cref="StoryData.Heroes"/>) brings one power into every puzzle:
    /// Aria adds moves, Kabir adds seconds to the clock, Zoya shows the best next move, Bolt adds a conveyor slot,
    /// Ravi snips a piece off the tray and Luna's shield saves the player once when they would lose.
    /// A power has a level (1..5, kept in the save): higher levels make it stronger and let it be used more often in one
    /// puzzle. The hero picked at the start is free; the others are unlocked with coins, and levels cost coins and gems.
    /// </summary>
    public static class Heroes
    {
        public enum Power { Moves, Time, Clue, Slot, Snip, Shield }

        public const int MaxLevel = 5;

        private static readonly Power[] Powers = { Power.Moves, Power.Time, Power.Clue, Power.Slot, Power.Snip, Power.Shield };
        private static readonly string[] PowerNames = { "Spare Gears", "Turbo Clock", "Sharp Eye", "Extra Arm", "Quick Snip", "Moon Shield" };

        public static int Count { get { return StoryData.Heroes.Length; } }
        public static Power PowerOf(int hero) { return Powers[Mathf.Clamp(hero, 0, Powers.Length - 1)]; }
        public static string PowerName(int hero) { return PowerNames[Mathf.Clamp(hero, 0, PowerNames.Length - 1)]; }

        // ------------------------------------------------------------------ owning and levels

        /// <summary>The hero chosen in the story is always owned (level 1 at least).</summary>
        public static void Sync()
        {
            if (!StoryData.HasHero) return;
            int h = StoryData.HeroIndex;
            if (SaveGame.HeroLevel(h) <= 0) SaveGame.SetHeroLevel(h, 1);
        }

        public static int Level(int hero) { Sync(); return SaveGame.HeroLevel(hero); }
        public static bool Owned(int hero) { return Level(hero) > 0; }

        public static int OwnedCount
        {
            get { int n = 0; for (int i = 0; i < Count; i++) if (Owned(i)) n++; return n; }
        }

        /// <summary>The active hero, or -1 before one is picked.</summary>
        public static int Current { get { return StoryData.HasHero ? StoryData.HeroIndex : -1; } }

        /// <summary>Coins to unlock the next hero: 300 for the second, then 600, 900, 1200, 1500.</summary>
        public static int UnlockCost { get { return 300 * Mathf.Max(1, OwnedCount); } }

        private static readonly int[] UpCoins = { 150, 300, 500, 800 };
        private static readonly int[] UpGems = { 0, 0, 3, 6 };

        /// <summary>Cost to raise a power from <paramref name="level"/> to level + 1.</summary>
        public static int UpgradeCoins(int level) { return level >= 1 && level < MaxLevel ? UpCoins[level - 1] : 0; }
        public static int UpgradeGems(int level) { return level >= 1 && level < MaxLevel ? UpGems[level - 1] : 0; }

        public static bool CanUnlock(int hero) { return !Owned(hero) && SaveGame.Coins >= UnlockCost; }

        public static bool CanUpgrade(int hero)
        {
            int l = Level(hero);
            return l >= 1 && l < MaxLevel && SaveGame.Coins >= UpgradeCoins(l) && SaveGame.Gems >= UpgradeGems(l);
        }

        public static bool Unlock(int hero)
        {
            if (!CanUnlock(hero)) return false;
            int cost = UnlockCost;
            SaveGame.Add(Economy.Coin, -cost, false);
            SaveGame.SetHeroLevel(hero, 1);
            return true;
        }

        public static bool Upgrade(int hero)
        {
            if (!CanUpgrade(hero)) return false;
            int l = Level(hero);
            SaveGame.Add(Economy.Coin, -UpgradeCoins(l), false);
            SaveGame.Add(Economy.Gem, -UpgradeGems(l), false);
            SaveGame.SetHeroLevel(hero, l + 1);
            return true;
        }

        public static bool Select(int hero)
        {
            if (!Owned(hero)) return false;
            StoryData.SetHero(hero);
            SaveGame.Save();   // the map, the bag and the puzzle refresh their hero
            return true;
        }

        // ------------------------------------------------------------------ what a power does

        /// <summary>Times the power can be used in one puzzle: 1 at levels 1-2, 2 at levels 3-4, 3 at level 5.</summary>
        public static int Uses(int hero, int level)
        {
            if (level <= 0) return 0;
            if (PowerOf(hero) == Power.Shield) return level >= 5 ? 2 : 1;
            return level >= 5 ? 3 : level >= 3 ? 2 : 1;
        }

        private static readonly int[] MoveAmount = { 2, 3, 3, 4, 5 };
        private static readonly int[] TimeAmount = { 10, 15, 15, 20, 25 };
        private static readonly int[] ShieldMoves = { 3, 3, 4, 5, 5 };
        private static readonly int[] ShieldTime = { 10, 15, 15, 20, 20 };

        private static int At(int[] table, int level) { return table[Mathf.Clamp(level, 1, table.Length) - 1]; }

        /// <summary>Moves Aria adds (or Luna's shield gives back on running out of moves).</summary>
        public static int Moves(int hero, int level) { return PowerOf(hero) == Power.Shield ? At(ShieldMoves, level) : At(MoveAmount, level); }
        /// <summary>Seconds Kabir adds (or Luna's shield gives back when the clock runs out).</summary>
        public static int Seconds(int hero, int level) { return PowerOf(hero) == Power.Shield ? At(ShieldTime, level) : At(TimeAmount, level); }

        /// <summary>One line on what the power does at a level, e.g. "+3 moves, 2 times a puzzle".</summary>
        public static string Describe(int hero, int level)
        {
            level = Mathf.Clamp(level, 1, MaxLevel);
            int u = Uses(hero, level);
            string times = u == 1 ? "once a puzzle" : u + " times a puzzle";
            switch (PowerOf(hero))
            {
                case Power.Moves: return "+" + Moves(hero, level) + " moves, " + times;
                case Power.Time: return "+" + Seconds(hero, level) + " seconds on the clock, " + times;
                case Power.Clue: return "Shows the best next move, " + times;
                case Power.Slot: return "+1 conveyor slot, " + times;
                case Power.Snip: return "Snips any piece off the tray, " + times;
                default:
                    return "Saves you " + (u == 1 ? "once" : u + " times") + " a puzzle when you would lose: +" + Moves(hero, level) + " moves, +" + Seconds(hero, level) + " seconds or +1 slot";
            }
        }

        /// <summary>The short label on the puzzle's power button.</summary>
        public static string ButtonLabel(int hero, int level)
        {
            switch (PowerOf(hero))
            {
                case Power.Moves: return "+" + Moves(hero, level) + " MOVES";
                case Power.Time: return "+" + Seconds(hero, level) + " SEC";
                case Power.Clue: return "CLUE";
                case Power.Slot: return "+1 SLOT";
                case Power.Snip: return "SNIP";
                default: return "SHIELD";
            }
        }

        /// <summary>QA: every hero's level as JSON.</summary>
        public static string QaInfo()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("{\"current\":" + Current + ",\"levels\":[");
            for (int i = 0; i < Count; i++) { if (i > 0) sb.Append(','); sb.Append(Level(i)); }
            sb.Append("],\"unlockCost\":" + UnlockCost + "}");
            return sb.ToString();
        }
    }
}
