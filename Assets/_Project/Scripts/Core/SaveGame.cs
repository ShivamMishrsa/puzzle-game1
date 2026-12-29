using System;
using System.Collections.Generic;
using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>One pile of something the player owns: coins, gems, keys, town treasures (see <see cref="Economy"/>).</summary>
    [Serializable]
    public sealed class ItemStack
    {
        public string id;
        public int n;
        public ItemStack() { }
        public ItemStack(string id, int n) { this.id = id; this.n = n; }
    }

    /// <summary>Everything in the player's save that the adventure adds: what they own, their experience, and which
    /// level rewards have been paid out. Stored as one JSON record (see <see cref="SaveGame"/>).</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = SaveGame.Version;
        public List<ItemStack> items = new List<ItemStack>();
        public int xp;
        public int[] paidStars = new int[0];   // per level number: the stars whose reward has been paid (0 = never won)
        public int saves;
        public string migratedFrom = "";
        public int[] heroLv = new int[0];      // per hero (StoryData.Heroes order): power level, 0 = not unlocked yet
        public List<ItemStack> stats = new List<ItemStack>();   // counters for quests ("win", "power"...; "d_" ones are today's)
        public List<string> claimed = new List<string>();      // quest rewards already taken (daily ones carry the day)
        public int statDay;                                    // the day the "d_" counters belong to
        public int chestRolls;                                 // chests opened so far (seeds what the next one holds)
    }

    /// <summary>
    /// The player's save: one versioned JSON record in PlayerPrefs (a single key, so it is written in one go on Android
    /// and in the browser), with the previous copy kept as a backup in case a write is ever cut short. On first load the
    /// older progress is converted: the coins shown before carry over and every level already won pays out its new
    /// rewards (keys, treasures, experience) once. Level stars, the current level, settings and the story stay where they
    /// were; this record holds the inventory and the reward bookkeeping.
    /// </summary>
    public static class SaveGame
    {
        public const int Version = 1;
        private const string Key = "cgb_save";
        private const string BackupKey = "cgb_save_bak";
        private const int Levels = 150;

        private static SaveData data;
        private static Dictionary<string, ItemStack> index;

        /// <summary>Raised after every change (the map's counters and the bag listen to it).</summary>
        public static event Action Changed;

        public static SaveData Data { get { if (data == null) Load(); return data; } }

        // ------------------------------------------------------------------ items

        public static int Count(string id)
        {
            if (data == null) Load();
            ItemStack s;
            return index.TryGetValue(id, out s) ? s.n : 0;
        }

        public static void Add(string id, int n, bool save = true)
        {
            if (n == 0 || string.IsNullOrEmpty(id)) return;
            if (data == null) Load();
            ItemStack s;
            if (!index.TryGetValue(id, out s)) { s = new ItemStack(id, 0); data.items.Add(s); index[id] = s; }
            s.n = Mathf.Max(0, s.n + n);
            if (save) Save();
        }

        /// <summary>Takes n of an item if the player has them; returns false (and changes nothing) if not.</summary>
        public static bool Spend(string id, int n)
        {
            if (n <= 0) return true;
            if (Count(id) < n) return false;
            Add(id, -n);
            return true;
        }

        public static int Coins { get { return Count(Economy.Coin); } }
        public static int Gems { get { return Count(Economy.Gem); } }

        // ------------------------------------------------------------------ experience

        public static int Xp { get { return Data.xp; } }
        public static void AddXp(int n, bool save = true) { Data.xp = Mathf.Max(0, Data.xp + n); if (save) Save(); }

        /// <summary>Explorer level: level L needs 50 * L * (L - 1) experience in all (100 for level 2, 300 for 3, 600 for 4...).</summary>
        public static int PlayerLevel { get { return LevelForXp(Xp); } }
        public static int LevelForXp(int xp) { int l = 1; while (XpForLevel(l + 1) <= xp && l < 99) l++; return l; }
        public static int XpForLevel(int level) { return 50 * level * (level - 1); }

        // ------------------------------------------------------------------ level rewards

        /// <summary>Stars of this level whose reward has already been paid (0 = the level was never won).</summary>
        public static int PaidStars(int level)
        {
            int[] p = Data.paidStars;
            return level >= 0 && level < p.Length ? p[level] : 0;
        }

        public static void SetPaidStars(int level, int stars, bool save = true)
        {
            EnsureArrays();
            if (level < 0 || level >= data.paidStars.Length) return;
            data.paidStars[level] = Mathf.Max(data.paidStars[level], stars);
            if (save) Save();
        }

        // ------------------------------------------------------------------ heroes

        /// <summary>A hero's power level (0 = not unlocked).</summary>
        public static int HeroLevel(int hero)
        {
            int[] h = Data.heroLv;
            return hero >= 0 && hero < h.Length ? h[hero] : 0;
        }

        public static void SetHeroLevel(int hero, int level, bool save = true)
        {
            EnsureArrays();
            if (hero < 0 || hero >= data.heroLv.Length) return;
            data.heroLv[hero] = Mathf.Max(0, level);
            if (save) Save();
        }

        // ------------------------------------------------------------------ quest counters

        /// <summary>A counter ("win", "power", "chest"...). Names starting with "d_" count today only.</summary>
        public static int Stat(string id)
        {
            NewDay();
            foreach (ItemStack s in Data.stats) if (s.id == id) return s.n;
            return 0;
        }

        public static void AddStat(string id, int n, bool save = true)
        {
            NewDay();
            ItemStack f = null;
            foreach (ItemStack s in data.stats) if (s.id == id) { f = s; break; }
            if (f == null) { f = new ItemStack(id, 0); data.stats.Add(f); }
            f.n += n;
            if (save) Save();
        }

        /// <summary>Counts an event for all time and for today ("win" and "d_win").</summary>
        public static void Count2(string id, int n = 1, bool save = true) { AddStat(id, n, false); AddStat("d_" + id, n, save); }

        public static bool Claimed(string questId) { return Data.claimed.Contains(questId); }
        public static void SetClaimed(string questId, bool save = true) { if (!Data.claimed.Contains(questId)) Data.claimed.Add(questId); if (save) Save(); }

        /// <summary>A new day: today's counters start again and yesterday's daily claims are forgotten.</summary>
        private static void NewDay()
        {
            SaveData d = Data;
            int today = Progress.Today;
            if (d.statDay == today) return;
            d.statDay = today;
            d.stats.RemoveAll(delegate (ItemStack s) { return s.id.StartsWith("d_"); });
            d.claimed.RemoveAll(delegate (string q) { return q.StartsWith("day:"); });
        }

        // ------------------------------------------------------------------ load / save

        public static void Save()
        {
            if (data == null) return;
            data.saves++;
            string json = JsonUtility.ToJson(data);
            string prev = PlayerPrefs.GetString(Key, "");
            if (prev.Length > 0) PlayerPrefs.SetString(BackupKey, prev);
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
            if (Changed != null) Changed();
        }

        private static void Load()
        {
            data = Parse(PlayerPrefs.GetString(Key, ""));
            if (data == null) data = Parse(PlayerPrefs.GetString(BackupKey, ""));   // the last good copy
            bool fresh = data == null;
            if (fresh) data = new SaveData();
            EnsureArrays();
            Reindex();
            if (fresh)
            {
                Migrate();
                Save();
            }
        }

        private static SaveData Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                SaveData d = JsonUtility.FromJson<SaveData>(json);
                if (d == null || d.items == null) return null;
                return d;
            }
            catch (Exception) { return null; }
        }

        private static void EnsureArrays()
        {
            if (data.items == null) data.items = new List<ItemStack>();
            if (data.stats == null) data.stats = new List<ItemStack>();
            if (data.claimed == null) data.claimed = new List<string>();
            if (data.paidStars == null || data.paidStars.Length < Levels + 1)
            {
                int[] p = new int[Levels + 1];
                if (data.paidStars != null) Array.Copy(data.paidStars, p, Mathf.Min(data.paidStars.Length, p.Length));
                data.paidStars = p;
            }
            int heroes = StoryData.Heroes.Length;
            if (data.heroLv == null || data.heroLv.Length < heroes)
            {
                int[] h = new int[heroes];
                if (data.heroLv != null) Array.Copy(data.heroLv, h, data.heroLv.Length);
                data.heroLv = h;
            }
        }

        private static void Reindex()
        {
            index = new Dictionary<string, ItemStack>();
            for (int i = data.items.Count - 1; i >= 0; i--)
            {
                ItemStack s = data.items[i];
                if (s == null || string.IsNullOrEmpty(s.id)) { data.items.RemoveAt(i); continue; }
                ItemStack have;
                if (index.TryGetValue(s.id, out have)) { have.n += s.n; data.items.RemoveAt(i); }   // merge duplicates
                else index[s.id] = s;
            }
        }

        /// <summary>
        /// The first time: the coins the old map showed (10 per star, 50 per chapter boss, the daily bonuses) become the
        /// player's real coins, and every level already won pays its new keys, treasures and experience once.
        /// </summary>
        private static void Migrate()
        {
            int stars = 0, bosses = 0, won = 0;
            for (int l = 1; l <= Levels; l++)
            {
                int st = MapScreen.GetStars(l);
                if (st <= 0) continue;
                won++;
                stars += st;
                if (l % 10 == 0) bosses++;
                Economy.Reward r = Economy.FirstWin(l, st);
                foreach (ItemStack s in r.items) if (s.id != Economy.Coin) Add(s.id, s.n, false);
                AddXp(r.xp, false);
                data.paidStars[l] = st;
            }
            Add(Economy.Coin, stars * 10 + bosses * 50 + Progress.BonusCoins, false);
            data.migratedFrom = won > 0 ? "progress: " + won + " levels won" : "new player";
        }

        /// <summary>QA hook: the save as JSON.</summary>
        public static string Json() { return JsonUtility.ToJson(Data); }
    }
}
