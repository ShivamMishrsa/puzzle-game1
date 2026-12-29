using System;
using System.Collections.Generic;
using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>
    /// Side quests, daily missions and chests.
    /// Town quests: in every town the townsperson who asked for help (Mayor Gus, Captain Coral...) gives four quests:
    /// defuse 5 bombs there, get 3 stars on 3 of its levels, use the hero's power 3 times there, and bring them 15 of the
    /// town's treasure (handed over when the reward is claimed).
    /// Daily missions: three a day picked by the date (win 3 puzzles, use the power twice...), plus a bonus for all three.
    /// Chests: a bronze, silver or gold key opens a chest of the same metal; what is inside is rolled from the save's chest
    /// counter, so it can't be re-rolled by reopening the game.
    /// </summary>
    public static class Quests
    {
        public sealed class Quest
        {
            public string id, title, desc;
            public int world;              // 0 = a daily mission
            public int goal;
            public Func<int> progress;
            public Economy.Reward reward;
            public string deliver;         // an item handed over on claiming (goal of them)
            public int Progress { get { return Mathf.Min(goal, progress()); } }
            public bool Done { get { return progress() >= goal; } }
            public bool Claimed { get { return SaveGame.Claimed(id); } }
            public bool Ready { get { return Done && !Claimed; } }
        }

        // ------------------------------------------------------------------ events (called by the game)

        /// <summary>A puzzle was won.</summary>
        public static void OnWin(int level, int stars, int movesLeft, bool powerUsed)
        {
            SaveGame.Count2("win", 1, false);
            if (stars >= 3) SaveGame.Count2("three", 1, false);
            if (!powerUsed) SaveGame.Count2("nopower", 1, false);
            if (movesLeft >= 3) SaveGame.Count2("spare", 1, false);
            SaveGame.Save();
        }

        /// <summary>The hero's power was used in a level.</summary>
        public static void OnPower(int level)
        {
            SaveGame.AddStat("power_w" + StoryData.WorldOf(level), 1, false);
            SaveGame.Count2("power", 1, true);
        }

        // ------------------------------------------------------------------ town quests

        /// <summary>Has the player reached this town yet (its first level is open)?</summary>
        public static bool Reached(int world) { return world <= 1 || MapScreen.GetStars((world - 1) * 10) > 0 || MapScreen.UnlockAll; }

        private static int Won(int world) { int n = 0; for (int l = world * 10 - 9; l <= world * 10; l++) if (MapScreen.GetStars(l) > 0) n++; return n; }
        private static int ThreeStars(int world) { int n = 0; for (int l = world * 10 - 9; l <= world * 10; l++) if (MapScreen.GetStars(l) >= 3) n++; return n; }

        private static Economy.Reward R(int coins, int xp, string id = null, int n = 0, string id2 = null, int n2 = 0)
        {
            Economy.Reward r = new Economy.Reward();
            r.Add(Economy.Coin, coins);
            if (id != null) r.Add(id, n);
            if (id2 != null) r.Add(id2, n2);
            r.xp = xp;
            return r;
        }

        private static readonly Dictionary<int, List<Quest>> townCache = new Dictionary<int, List<Quest>>();

        public static List<Quest> Town(int world)
        {
            List<Quest> l;
            if (townCache.TryGetValue(world, out l)) return l;
            l = new List<Quest>();
            int w = world;
            string town = StoryData.TownName(w), who = StoryData.TownSpeaker(w);
            string tr = Economy.Treasure(w);
            Economy.ItemDef td = Economy.Get(tr);
            l.Add(new Quest { id = "w" + w + "_bombs", world = w, goal = 5, title = "Defuse 5 bombs",
                desc = who + ": \"Please defuse five of the Baron's Grey Bombs here in " + town + "!\"",
                progress = delegate { return Won(w); }, reward = R(100, 30, Economy.KeyBronze, 1) });
            l.Add(new Quest { id = "w" + w + "_stars", world = w, goal = 3, title = "Shine bright",
                desc = who + ": \"Show me a perfect job - get 3 stars on 3 of our puzzles.\"",
                progress = delegate { return ThreeStars(w); }, reward = R(80, 40, Economy.KeySilver, 1) });
            l.Add(new Quest { id = "w" + w + "_hero", world = w, goal = 3, title = "Hero at work",
                desc = who + ": \"I'd love to see your powers! Use them 3 times in " + town + ".\"",
                progress = delegate { return SaveGame.Stat("power_w" + w); }, reward = R(60, 30, Economy.KeyBronze, 2) });
            l.Add(new Quest { id = "w" + w + "_deliver", world = w, goal = 15, title = "Treasure hunt", deliver = tr,
                desc = who + ": \"Could you bring me 15 " + (td != null ? td.name : "treasures") + "? I'll make it worth your while.\"",
                progress = delegate { return SaveGame.Count(tr); }, reward = R(150, 50, Economy.Gem, 2) });
            townCache[world] = l;
            return l;
        }

        // ------------------------------------------------------------------ daily missions

        private static List<Quest> pool;

        private static List<Quest> Pool()
        {
            if (pool != null) return pool;
            pool = new List<Quest>();
            pool.Add(new Quest { id = "day:win", goal = 3, title = "Win 3 puzzles", desc = "Any puzzles count - new ones or replays.", progress = delegate { return SaveGame.Stat("d_win"); }, reward = R(60, 20, Economy.KeyBronze, 1) });
            pool.Add(new Quest { id = "day:power", goal = 2, title = "Power up", desc = "Use your hero's power 2 times.", progress = delegate { return SaveGame.Stat("d_power"); }, reward = R(50, 20) });
            pool.Add(new Quest { id = "day:three", goal = 1, title = "Perfect puzzle", desc = "Win a puzzle with 3 stars.", progress = delegate { return SaveGame.Stat("d_three"); }, reward = R(30, 20, Economy.Gem, 1) });
            pool.Add(new Quest { id = "day:nopower", goal = 1, title = "No help needed", desc = "Win a puzzle without using your hero's power.", progress = delegate { return SaveGame.Stat("d_nopower"); }, reward = R(40, 20, Economy.KeyBronze, 1) });
            pool.Add(new Quest { id = "day:chest", goal = 1, title = "Treasure time", desc = "Open a chest with a key.", progress = delegate { return SaveGame.Stat("d_chest"); }, reward = R(50, 15) });
            pool.Add(new Quest { id = "day:spare", goal = 1, title = "Moves to spare", desc = "Win a puzzle with 3 or more moves left.", progress = delegate { return SaveGame.Stat("d_spare"); }, reward = R(60, 20) });
            return pool;
        }

        /// <summary>Today's three missions (the same all day, different tomorrow).</summary>
        public static List<Quest> Daily()
        {
            List<Quest> p = Pool();
            int day = global::ColorGateBlast.Progress.Today;
            System.Random rng = new System.Random(day * 7919 + 13);
            List<int> idx = new List<int>();
            for (int i = 0; i < p.Count; i++) idx.Add(i);
            List<Quest> r = new List<Quest>();
            for (int k = 0; k < 3; k++) { int j = rng.Next(idx.Count); r.Add(p[idx[j]]); idx.RemoveAt(j); }
            return r;
        }

        private static Quest bonus;

        /// <summary>Claim all three of today's missions for a silver key and a gem.</summary>
        public static Quest DailyBonus
        {
            get
            {
                if (bonus == null)
                    bonus = new Quest
                    {
                        id = "day:all", goal = 3, title = "Daily star", desc = "Claim all three of today's missions.",
                        progress = delegate { int n = 0; foreach (Quest q in Daily()) if (q.Claimed) n++; return n; },
                        reward = R(0, 30, Economy.KeySilver, 1, Economy.Gem, 1)
                    };
                return bonus;
            }
        }

        // ------------------------------------------------------------------ claiming

        public static bool Claim(Quest q)
        {
            if (q == null || !q.Ready) return false;
            if (q.deliver != null && !SaveGame.Spend(q.deliver, q.goal)) return false;
            Economy.Pay(q.reward, false);
            SaveGame.SetClaimed(q.id, false);
            SaveGame.Save();
            return true;
        }

        public static Quest Find(string id)
        {
            foreach (Quest q in Daily()) if (q.id == id) return q;
            if (id == DailyBonus.id) return DailyBonus;
            for (int w = 1; w <= 15; w++) foreach (Quest q in Town(w)) if (q.id == id) return q;
            return null;
        }

        /// <summary>Rewards waiting to be claimed (the badge on the map's Quests button).</summary>
        public static int ReadyCount
        {
            get
            {
                int n = 0;
                foreach (Quest q in Daily()) if (q.Ready) n++;
                if (DailyBonus.Ready) n++;
                for (int w = 1; w <= 15; w++) if (Reached(w)) foreach (Quest q in Town(w)) if (q.Ready) n++;
                return n;
            }
        }

        public static int TownReady(int world) { int n = 0; foreach (Quest q in Town(world)) if (q.Ready) n++; return n; }

        // ------------------------------------------------------------------ chests

        public enum Chest { Bronze, Silver, Gold }

        public static string KeyFor(Chest c) { return c == Chest.Bronze ? Economy.KeyBronze : c == Chest.Silver ? Economy.KeySilver : Economy.KeyGold; }
        public static string ChestIcon(Chest c, bool open) { return "chest_" + c.ToString().ToLower() + (open ? "_open" : ""); }
        public static string ChestName(Chest c) { return c == Chest.Gold ? "Gold Vault" : c + " Chest"; }

        public static string ChestHint(Chest c)
        {
            switch (c)
            {
                case Chest.Bronze: return "40-80 coins, town treasures, sometimes a gem";
                case Chest.Silver: return "120-200 coins, 1-2 gems, lots of treasures";
                default: return "350-450 coins, 4-6 gems, treasures and 2 bronze keys";
            }
        }

        /// <summary>Uses a key, rolls the chest and pays it. Returns null without a key.</summary>
        public static Economy.Reward Open(Chest c)
        {
            if (!SaveGame.Spend(KeyFor(c), 1)) return null;
            SaveData d = SaveGame.Data;
            System.Random rng = new System.Random(d.chestRolls * 7919 + (int)c * 131 + 17);
            d.chestRolls++;
            List<int> towns = new List<int>();
            for (int w = 1; w <= 15; w++) if (Reached(w)) towns.Add(w);
            if (towns.Count == 0) towns.Add(1);
            Economy.Reward r = new Economy.Reward { title = ChestName(c).ToUpper() };
            int t1 = towns[rng.Next(towns.Count)], t2 = towns[rng.Next(towns.Count)];
            switch (c)
            {
                case Chest.Bronze:
                    r.Add(Economy.Coin, 40 + 10 * rng.Next(5));
                    r.Add(Economy.Treasure(t1), 2 + rng.Next(3));
                    if (rng.Next(100) < 15) r.Add(Economy.Gem, 1);
                    r.xp = 15;
                    break;
                case Chest.Silver:
                    r.Add(Economy.Coin, 120 + 10 * rng.Next(9));
                    r.Add(Economy.Gem, 1 + rng.Next(2));
                    r.Add(Economy.Treasure(t1), 4 + rng.Next(3));
                    r.Add(Economy.Treasure(t2), 2);
                    r.xp = 40;
                    break;
                default:
                    r.Add(Economy.Coin, 350 + 10 * rng.Next(11));
                    r.Add(Economy.Gem, 4 + rng.Next(3));
                    r.Add(Economy.Treasure(t1), 8);
                    r.Add(Economy.KeyBronze, 2);
                    r.xp = 100;
                    break;
            }
            Economy.Pay(r, false);
            SaveGame.Count2("chest", 1, false);
            SaveGame.Save();
            return r;
        }

        /// <summary>QA: today's missions and the counts.</summary>
        public static string QaInfo()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("{\"ready\":" + ReadyCount + ",\"daily\":[");
            List<Quest> d = Daily();
            for (int i = 0; i < d.Count; i++) sb.Append((i > 0 ? "," : "") + "\"" + d[i].id + " " + d[i].Progress + "/" + d[i].goal + (d[i].Claimed ? " claimed" : "") + "\"");
            sb.Append("],\"bonus\":\"" + DailyBonus.Progress + "/3" + (DailyBonus.Claimed ? " claimed" : "") + "\",\"town1\":[");
            List<Quest> t = Town(1);
            for (int i = 0; i < t.Count; i++) sb.Append((i > 0 ? "," : "") + "\"" + t[i].id + " " + t[i].Progress + "/" + t[i].goal + (t[i].Claimed ? " claimed" : "") + "\"");
            sb.Append("]}");
            return sb.ToString();
        }
    }
}
