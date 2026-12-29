using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>
    /// The hero's power inside a puzzle (see <see cref="Heroes"/>): the medallion above the boosters shows the hero, the
    /// power and the uses left; a tap fires it. Luna's Moon Shield is passive: it steps in by itself when the player
    /// would lose by running out of moves, time or conveyor slots.
    /// </summary>
    public sealed partial class LevelProgressor
    {
        private const string PowerTipPref = "cgb_power_tip";
        private int powerHero = -1, powerLevel, powerUsesLeft, powerUsesTotal;
        private bool pliersFromPower;

        private void SetupPower()
        {
            Heroes.Sync();
            powerHero = Heroes.Current;
            powerLevel = powerHero >= 0 ? Mathf.Max(1, Heroes.Level(powerHero)) : 0;
            powerUsesTotal = powerHero >= 0 ? Heroes.Uses(powerHero, powerLevel) : 0;
            powerUsesLeft = powerUsesTotal;
            pliersFromPower = false;
            RefreshPower();
            if (powerHero >= 0 && PlayerPrefs.GetInt(PowerTipPref, 0) == 0 && ui.Map != null && !ui.Map.IsOpen)
            {
                PlayerPrefs.SetInt(PowerTipPref, 1);
                PlayerPrefs.Save();
                ui.ShowToast("New! Tap " + StoryData.Heroes[powerHero].name + " (bottom right) to use " + Heroes.PowerName(powerHero) + ".");
            }
        }

        private void RefreshPower()
        {
            ui.SetPower(powerHero, powerHero >= 0 ? Heroes.ButtonLabel(powerHero, powerLevel) : "", powerUsesLeft, powerUsesTotal);
        }

        private void PowerFired(string message)
        {
            powerUsesLeft = Mathf.Max(0, powerUsesLeft - 1);
            RefreshPower();
            ui.PulsePower();
            ui.ShowToast(message);
            Quests.OnPower(def.levelID);
            if (sound != null) sound.Play(Sfx.Overdrive, 1.1f, 0.8f);
        }

        private void OnPowerClicked()
        {
            if (state != GameState.Playing || adBusy || powerHero < 0) return;
            string who = StoryData.Heroes[powerHero].name;
            Heroes.Power p = Heroes.PowerOf(powerHero);
            if (p == Heroes.Power.Shield)
            {
                ui.ShowToast(powerUsesLeft > 0 ? who + "'s Moon Shield is ready: it saves you if you are about to lose." : "The Moon Shield is used up for this puzzle.");
                return;
            }
            if (p == Heroes.Power.Snip && grid.PliersArmed)
            {
                // a second tap puts the snip away again (nothing used)
                grid.PliersArmed = false;
                ui.SetPliersArmed(false);
                pliersFromPower = false;
                ui.ShowToast("Snip put away.");
                return;
            }
            if (powerUsesLeft <= 0)
            {
                ui.ShowToast(who + "'s " + Heroes.PowerName(powerHero) + " is used up for this puzzle.");
                return;
            }
            switch (p)
            {
                case Heroes.Power.Moves:
                {
                    int n = Heroes.Moves(powerHero, powerLevel);
                    movesLeft += n;
                    ui.SetMoves(movesLeft);
                    PowerFired(who + ": Spare Gears! +" + n + " moves");
                    break;
                }
                case Heroes.Power.Time:
                {
                    if (def.timeLimit <= 0) { ui.ShowToast("This puzzle has no clock to beat."); return; }
                    int n = Heroes.Seconds(powerHero, powerLevel);
                    timeLeft += n;
                    clockTotal = Mathf.Max(clockTotal, timeLeft);
                    ui.SetTime(timeLeft, clockTotal);
                    PowerFired(who + ": Turbo Clock! +" + n + " seconds");
                    break;
                }
                case Heroes.Power.Clue:
                    hint.MovesLeft = movesLeft;
                    hint.RequestHint();
                    PowerFired(who + ": Sharp Eye! Follow the glowing move.");
                    break;
                case Heroes.Power.Slot:
                    if (def.UnlimitedTrack) { ui.ShowToast("The conveyor has room for everything here."); return; }
                    track.AddSlot();
                    RefreshTrackUi();
                    PowerFired(who + ": Extra Arm! +1 conveyor slot");
                    break;
                case Heroes.Power.Snip:
                    grid.PliersArmed = true;
                    ui.SetPliersArmed(true);
                    pliersFromPower = true;
                    ui.ShowToast(who + ": Quick Snip! Tap any piece to snip it off.");
                    break;   // used up once a piece is actually snipped
            }
        }

        /// <summary>A piece was snipped: if the hero's snip did it, one use is spent.</summary>
        private void OnPowerSnipped()
        {
            if (!pliersFromPower) return;
            pliersFromPower = false;
            powerUsesLeft = Mathf.Max(0, powerUsesLeft - 1);
            RefreshPower();
            ui.PulsePower();
            Quests.OnPower(def.levelID);
        }

        /// <summary>Luna's Moon Shield: instead of losing to moves, time or a full conveyor, the puzzle goes on.</summary>
        private bool TryShield(LoseKind kind)
        {
            if (powerHero < 0 || Heroes.PowerOf(powerHero) != Heroes.Power.Shield || powerUsesLeft <= 0) return false;
            string gain;
            switch (kind)
            {
                case LoseKind.OutOfMoves:
                {
                    int n = Heroes.Moves(powerHero, powerLevel);
                    movesLeft += n;
                    ui.SetMoves(movesLeft);
                    gain = "+" + n + " moves";
                    break;
                }
                case LoseKind.TimeUp:
                {
                    int n = Heroes.Seconds(powerHero, powerLevel);
                    timeLeft = n;
                    clockTotal = n;
                    clockRunning = true;
                    ui.SetTime(timeLeft, clockTotal);
                    gain = "+" + n + " seconds";
                    break;
                }
                case LoseKind.TrackJam:
                    track.AddSlot();
                    RefreshTrackUi();
                    gain = "+1 conveyor slot";
                    break;
                default:
                    return false;
            }
            state = GameState.Playing;
            grid.InputEnabled = true;
            checkTimer = 0f;
            PowerFired(StoryData.Heroes[powerHero].name + "'s Moon Shield saved you! " + gain);
            if (fx != null) fx.Shake(0.08f, 0.25f);
            return true;
        }

        private string QaPowerInfo()
        {
            return "{\"hero\":" + powerHero + ",\"lv\":" + powerLevel + ",\"left\":" + powerUsesLeft + ",\"total\":" + powerUsesTotal
                + ",\"moves\":" + movesLeft + ",\"time\":" + timeLeft.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)
                + ",\"slots\":" + (track != null ? track.MaxSlots : 0) + ",\"armed\":" + (grid != null && grid.PliersArmed ? "true" : "false")
                + ",\"state\":\"" + state + "\",\"visible\":" + (ui.PowerVisible ? "true" : "false") + "}";
        }

        /// <summary>QA hook: tap the power medallion.</summary>
        public void QaPower(string unused) { OnPowerClicked(); }

        /// <summary>QA hook: "hero,level" sets a hero's power level (0 locks it); "pick,N" makes hero N the active one.</summary>
        public void QaHeroSet(string arg)
        {
            string[] a = (arg ?? "").Split(',');
            int x, y;
            if (a.Length != 2 || !int.TryParse(a[1], out y)) return;
            if (a[0] == "pick") { if (SaveGame.HeroLevel(y) <= 0) SaveGame.SetHeroLevel(y, 1); Heroes.Select(y); return; }
            if (a[0] == "coins") { SaveGame.Add(Economy.Coin, y); return; }
            if (a[0] == "gems") { SaveGame.Add(Economy.Gem, y); return; }
            if (Economy.Get(a[0]) != null) { SaveGame.Add(a[0], y); return; }   // any item id, e.g. "t_wheat,20"
            if (int.TryParse(a[0], out x)) SaveGame.SetHeroLevel(x, y);
        }

        /// <summary>QA hook: "hero,action" or "hero,up" taps a tile on the Heroes screen and then that button.</summary>
        public void QaHeroTap(string arg)
        {
            string[] a = (arg ?? "").Split(',');
            int h;
            if (a.Length == 2 && int.TryParse(a[0], out h) && ui.Heroes != null) ui.Heroes.QaTap(h, a[1]);
        }

        /// <summary>QA hook: force a loss of a kind ("moves", "time", "track") to test the Moon Shield.</summary>
        public void QaLose(string kind)
        {
            if (state != GameState.Playing) return;
            if (kind == "moves") { movesLeft = 0; ui.SetMoves(0); Lose(LoseKind.OutOfMoves); }
            else if (kind == "time") { timeLeft = 0f; clockRunning = false; Lose(LoseKind.TimeUp); }
            else if (kind == "track") Lose(LoseKind.TrackJam);
        }
    }
}
