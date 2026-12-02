using System;
using System.Collections.Generic;
using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>
    /// Player progress kept in PlayerPrefs (local to this device / browser): failed attempts per level (they unlock the
    /// "first moves" pictures), the daily challenge with its streak, bonus coins and achievements.
    /// </summary>
    public static class Progress
    {
        private const string FailPref = "cgb_fail_";
        private const string DailyDonePref = "cgb_daily_done";     // yyyymmdd of the last finished daily challenge
        private const string StreakPref = "cgb_daily_streak";
        private const string DailyCountPref = "cgb_daily_count";
        private const string BonusCoinsPref = "cgb_bonus_coins";
        private const string AchPref = "cgb_ach_";
        public const int DailyReward = 100;

        // ------------------------------------------------------------------ failed attempts

        public static void RecordFail(int level) { PlayerPrefs.SetInt(FailPref + level, Fails(level) + 1); PlayerPrefs.Save(); }
        public static int Fails(int level) { return PlayerPrefs.GetInt(FailPref + level, 0); }
        public static bool FirstMovesUnlocked(int level) { return Fails(level) > 0; }

        // ------------------------------------------------------------------ daily challenge

        private static int DayNumber(DateTime d) { return d.Year * 10000 + d.Month * 100 + d.Day; }
        public static int Today { get { return DayNumber(DateTime.Now); } }
        private static int Yesterday { get { return DayNumber(DateTime.Now.AddDays(-1)); } }

        /// <summary>Today's challenge: one of the levels the player has already beaten (picked by the date), or level 1.</summary>
        public static int DailyLevel()
        {
            // the pick is remembered for the whole day (beating a new level must not change today's challenge)
            int stored = PlayerPrefs.GetInt("cgb_daily_pick", 0);
            if (stored / 1000 == Today) return stored % 1000;
            int pick = PickDaily();
            PlayerPrefs.SetInt("cgb_daily_pick", Today * 1000 + pick);
            PlayerPrefs.Save();
            return pick;
        }

        private static int PickDaily()
        {
            List<int> beaten = new List<int>();
            for (int i = 1; i <= 150; i++) if (MapScreen.GetStars(i) > 0) beaten.Add(i);
            if (beaten.Count == 0) return 1;
            DateTime n = DateTime.Now;
            int seed = n.Year * 372 + n.Month * 31 + n.Day;
            unchecked { seed = seed * 1103515245 + 12345; }
            return beaten[(int)((uint)seed % (uint)beaten.Count)];
        }

        public static bool DailyDoneToday { get { return PlayerPrefs.GetInt(DailyDonePref, 0) == Today; } }

        /// <summary>Days in a row with a finished daily challenge (0 once a day was missed).</summary>
        public static int Streak
        {
            get
            {
                int last = PlayerPrefs.GetInt(DailyDonePref, 0);
                return last == Today || last == Yesterday ? PlayerPrefs.GetInt(StreakPref, 0) : 0;
            }
        }

        public static int DailyCount { get { return PlayerPrefs.GetInt(DailyCountPref, 0); } }
        public static int BonusCoins { get { return PlayerPrefs.GetInt(BonusCoinsPref, 0); } }

        /// <summary>Marks today's challenge as finished. Returns false if it was already done today.</summary>
        public static bool CompleteDaily()
        {
            if (DailyDoneToday) return false;
            int streak = PlayerPrefs.GetInt(DailyDonePref, 0) == Yesterday ? PlayerPrefs.GetInt(StreakPref, 0) + 1 : 1;
            PlayerPrefs.SetInt(StreakPref, streak);
            PlayerPrefs.SetInt(DailyDonePref, Today);
            PlayerPrefs.SetInt(DailyCountPref, DailyCount + 1);
            PlayerPrefs.SetInt(BonusCoinsPref, BonusCoins + DailyReward);
            PlayerPrefs.Save();
            return true;
        }

        // ------------------------------------------------------------------ achievements

        public sealed class Achievement
        {
            public string name, desc;
            public Func<int> value;
            public int goal;
        }

        private static int Won() { int n = 0; for (int i = 1; i <= 150; i++) if (MapScreen.GetStars(i) > 0) n++; return n; }
        private static int StarsTotal() { int n = 0; for (int i = 1; i <= 150; i++) n += MapScreen.GetStars(i); return n; }
        private static int ThreeStars() { int n = 0; for (int i = 1; i <= 150; i++) if (MapScreen.GetStars(i) >= 3) n++; return n; }
        private static int Bosses() { int n = 0; for (int c = 1; c <= 15; c++) if (MapScreen.GetStars(c * 10) > 0) n++; return n; }
        private static int BestStreak() { return Math.Max(PlayerPrefs.GetInt("cgb_best_streak", 0), Streak); }

        public static readonly Achievement[] All =
        {
            A("First Steps", "Win your first level", Won, 1),
            A("Warming Up", "Win 10 levels", Won, 10),
            A("Halfway There", "Win 75 levels", Won, 75),
            A("Grand Master", "Win all 150 levels", Won, 150),
            A("Star Collector", "Collect 50 stars", StarsTotal, 50),
            A("Star Hoarder", "Collect 250 stars", StarsTotal, 250),
            A("Perfectionist", "3 stars on 25 levels", ThreeStars, 25),
            A("Flawless", "3 stars on every level", ThreeStars, 150),
            A("Boss Breaker", "Beat 5 chapter bosses", Bosses, 5),
            A("Leviathan Slayer", "Beat all 15 chapter bosses", Bosses, 15),
            A("Daily Habit", "Finish 3 daily challenges in a row", BestStreak, 3),
            A("Devoted", "Finish 7 daily challenges in a row", BestStreak, 7),
        };

        private static Achievement A(string name, string desc, Func<int> value, int goal)
        {
            Achievement a = new Achievement();
            a.name = name; a.desc = desc; a.value = value; a.goal = goal;
            return a;
        }

        public static bool IsUnlocked(int i) { return All[i].value() >= All[i].goal; }

        /// <summary>Names of achievements reached since the last call (remembered, so each is announced once).</summary>
        public static List<string> NewlyUnlocked()
        {
            PlayerPrefs.SetInt("cgb_best_streak", BestStreak());
            List<string> l = new List<string>();
            for (int i = 0; i < All.Length; i++)
            {
                if (PlayerPrefs.GetInt(AchPref + i, 0) == 1 || !IsUnlocked(i)) continue;
                PlayerPrefs.SetInt(AchPref + i, 1);
                l.Add(All[i].name);
            }
            PlayerPrefs.Save();
            return l;
        }
    }
}
