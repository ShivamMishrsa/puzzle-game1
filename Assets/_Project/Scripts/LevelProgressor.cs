using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>
    /// Rule enforcer and progression.
    /// Win  = every part of the monument is dismantled AND the tray is cleared.
    /// Lose = out of moves before the monument is dismantled, OR the conveyor is at capacity with no valid move left
    ///        (or nothing left to shoot with).
    /// Also owns level loading, camera framing, the workshop bench, combo streaks and the rewarded-ad rescue actions.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed partial class LevelProgressor : MonoBehaviour
    {
        private const string LevelPref = "cgb_level";
        private const string SeenPref = "cgb_seen_mech";
        private const string HowToPref = "cgb_howto_seen";

        [Header("Scene references (filled by Tools > Color Gate Blast > Setup Phase 1)")]
        public GridManager grid;
        public ConveyorTrackManager track;
        public MonumentManager monument;
        public UIManager ui;
        public HintSystem hint;
        public FXManager fx;
        public SoundSynth sound;
        public AdManager ads;
        public Camera cam;
        [Tooltip("Optional: levels to play. Empty = all LevelData assets in Resources/Levels.")]
        public LevelData[] levels;

        [Header("Workshop style (applied identically to every level)")]
        public float cameraFov = 38f;
        public float cameraPitch = 58f;
        private int urlLevel = -1;
        private WorkshopCameraRig rig;
        private WorkshopEnvironmentBuilder environment;
        private WorkshopLightingSetup lighting;
        private Vector3 trayCenter, monumentAnchor;

        private enum LoseKind { OutOfMoves, TrackJam, NoMoves, NoAmmo, TimeUp }
        private float timeLeft;
        private float clockTotal;
        private bool skipMenu;
        private bool clockRunning;

        private LevelDefinition def;
        private int levelIndex;
        private GameState state = GameState.Preparing;
        private int movesLeft, movesUsed;
        private bool adBusy;
        private LoseKind loseKind;
        private float checkTimer;
        private int streak;
        private float lastExitTime = -10f;
        private int sameColorStreak;
        private BlockColor lastExitColor = BlockColor.Gray;
        private int overdriveSurges;

        public string LastLoseReason { get; private set; }
        /// <summary>Test hook: the autoplay bot runs at 6x speed with slow solver frames, so it switches the countdown off.</summary>
        public bool ClockDisabled;
        /// <summary>Test hook: the autoplay bot never waits for the briefing cards.</summary>
        public bool BriefingsOff;
        private enum CardKind { None, Level, Review, Guide }
        private CardKind cardKind = CardKind.None;
        private bool briefingOpen { get { return cardKind == CardKind.Level || cardKind == CardKind.Review; } }
        public GameState State { get { return state; } }
        public LevelDefinition Level { get { return def; } }
        public int MovesLeft { get { return movesLeft; } }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Physics.gravity = new Vector3(0f, -12f, 0f);
            if (cam == null) cam = Camera.main;
        }

        /// <summary>
        /// WebGL only: the page URL can override the framing and the start level, e.g.
        /// index.html?pitch=55&amp;dist=27&amp;tx=0&amp;ty=0.8&amp;tz=1.5&amp;mz=4.5&amp;level=21
        /// (handy for tuning the camera without rebuilding).
        /// </summary>
        private string urlOpen = "";
        private bool urlGo;

        private void ApplyUrlOverrides()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string url = Application.absoluteURL;
            int q = url.IndexOf('?');
            if (q < 0) return;
            string[] pairs = url.Substring(q + 1).Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                string[] kv = pairs[i].Split('=');
                if (kv.Length != 2) continue;
                if (kv[0] == "open") { urlOpen = kv[1]; continue; }   // from the landing page: map / howto / settings
                if (kv[0] == "go") { urlGo = kv[1] == "1"; continue; } // from the landing page's Play button: straight into the saved level
                float v;
                if (!float.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) continue;
                switch (kv[0])
                {
                    case "pitch": cameraPitch = v; break;
                    case "fov": cameraFov = v; break;
                    case "level": urlLevel = (int)v; break;
                }
            }
#endif
        }

        private void Start()
        {
            // the save loads (and converts any older progress) before anything can change a level's stars
            SaveGame.Data.ToString();
            ApplyUrlOverrides();
            if (cam == null) cam = Camera.main;
            rig = GetComponent<WorkshopCameraRig>(); if (rig == null) rig = gameObject.AddComponent<WorkshopCameraRig>();
            environment = GetComponent<WorkshopEnvironmentBuilder>(); if (environment == null) environment = gameObject.AddComponent<WorkshopEnvironmentBuilder>();
            lighting = GetComponent<WorkshopLightingSetup>(); if (lighting == null) lighting = gameObject.AddComponent<WorkshopLightingSetup>();
            rig.Fov = cameraFov;
            rig.Pitch = cameraPitch;
            rig.Init(cam);
            if (fx != null) fx.SetCamera(cam);
            grid.SetCamera(cam);
            monument.SetCamera(cam);

            grid.CanExit = delegate (BlockColor c) { return track.CanAccept(c); };
            grid.BlockExited += OnBlockExited;
            grid.MoveCommitted += OnMoveCommitted;
            grid.DragStarted += StartClock;
            grid.Message += ui.ShowToast;
            track.SlotsChanged += RefreshTrackUi;
            track.TurretIdle += OnTurretIdle;
            monument.PartDestroyed += delegate (int p) { ui.SetTargets(monument.AliveCount); };
            ui.RestartClicked += delegate { StartLevel(levelIndex, true); }; // the How to Play screen opens on every start, retries included
            ui.NextClicked += OnNextClicked;
            ui.MapClicked += OpenMap;
            ui.Map.LevelChosen += OnMapLevelChosen;
            ui.Map.Toast += ui.ShowToast;
            ui.HintClicked += OnHintClicked;
            ui.HelpClicked += OnHelpClicked;
            ui.Briefing.Closed += OnBriefingClosed;
            ui.Briefing.BackToMapClicked += LeaveLevelCardToMap;
            ui.Map.TownStoryRequested += delegate (int w) { if (ui.Story != null && !ui.Story.IsOpen) ui.Story.Play(StoryData.TownStory(w), null); };
            ui.Map.HeroChangeRequested += delegate { if (ui.Heroes != null) ui.Heroes.Show(); };
            ui.Map.GuideRequested += OpenGuide;
            ui.Map.BagRequested += delegate { if (ui.Bag != null) ui.Bag.Show(); };
            ui.ExtraSlotClicked += OnExtraSlotClicked;
            ui.ReviveClicked += OnReviveClicked;
            ui.PliersClicked += OnPliersClicked;
            grid.PliersUsed += delegate { ui.SetPliersArmed(false); ui.ShowToast("Snip!"); OnPowerSnipped(); };
            ui.PowerClicked += OnPowerClicked;
            ui.Map.QuestsRequested += delegate { if (ui.Quests != null) ui.Quests.Show(); };
            ui.Map.ChestsRequested += delegate { if (ui.Quests != null) ui.Quests.Show(2); };
            ui.Map.ShopRequested += delegate { if (ui.Shop != null) ui.Shop.Show(); };
            ui.Map.TownRequested += delegate (int w) { if (ui.Town != null) ui.Town.Show(w); };
            ui.Shop.AdRequested += delegate (System.Action<bool> done) { if (ads == null || adBusy) { done(false); return; } adBusy = true; ads.ShowRewarded(RewardPlacement.ShopCoins, delegate (bool ok) { adBusy = false; done(ok); }); };
            SaveGame.Changed += delegate { if (ui != null) RefreshBoosters(); };
            ui.Map.HeroesRequested += delegate { if (ui.Heroes != null) ui.Heroes.Show(); };
            hint.Init(grid, track, monument);
            hint.Message += ui.ShowToast;

            if (levels == null || levels.Length == 0) levels = Resources.LoadAll<LevelData>("Levels");
            Array.Sort(levels, delegate (LevelData a, LevelData b) { return a.LevelNumber.CompareTo(b.LevelNumber); });
            if (levels.Length == 0)
            {
                Debug.LogError("No levels found. Run Tools > Color Gate Blast > Generate Levels 1-10.");
                ui.ShowToast("No levels! Tools > Color Gate Blast > Generate Levels 1-10");
                return;
            }

            WebBridge.SaveProgress(PlayerPrefs.GetInt(LevelPref, 1), levels[levels.Length - 1].LevelNumber);
            int wanted = urlLevel > 0 ? urlLevel : PlayerPrefs.GetInt(LevelPref, 1);
            int start = 0;
            for (int i = 0; i < levels.Length; i++) if (levels[i].LevelNumber <= wanted) start = i;
            skipMenu = urlLevel > 0 || urlGo;
#if UNITY_EDITOR
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cgbBot") >= 0) skipMenu = true;
#endif
            StartLevel(start, skipMenu); // behind the splash / map no briefing yet: it opens when the player picks a level
            if (!skipMenu)
            {
                // splash + story map first; the level underneath is already built
                state = GameState.Preparing;
                grid.InputEnabled = false;
                ui.Map.SetBuiltLevels(levels != null ? levels.Length : 0);
                Action afterSplash = delegate
                {
                    OpenMap();
                    if (urlOpen == "howto") OpenGuide();
                    else if (urlOpen == "settings") ui.Map.OpenSettings();
                };
#if UNITY_WEBGL && !UNITY_EDITOR
                afterSplash(); // the web page's own workshop loading screen has just been shown: straight to the map
#else
                ui.Map.ShowSplash(2.6f, afterSplash); // apps: the in-game splash is the loading screen
#endif
            }
        }

        /// <summary>Shows the story map (all 150 levels, stars, padlocks); nothing underneath runs while it is open.</summary>
        public void OpenMap()
        {
            if (levels == null || levels.Length == 0) return;
            state = GameState.Preparing;
            grid.InputEnabled = false;
            clockRunning = false;
            hint.ClearHint();
            ui.HidePanels();
            ui.Map.ShowMap(PlayerPrefs.GetInt(LevelPref, 1), levels[levels.Length - 1].LevelNumber, def != null ? def.levelID : 1);
            if (ui.Story != null && ui.Story.IsOpen) ui.Story.BringToFront(); // a story already showing stays on top
            if (StoryOn && !ui.Story.IsOpen)
            {
                if (!StoryData.HasHero) FirstRunStory(OpenMap);
                else if (pendingSavedWorld > 0) PlaySavedThen(OpenMap);
                else if (pendingMidWorld > 0) PlayMidThen(OpenMap);
            }
        }

        private void OnMapLevelChosen(int number)
        {
            ui.Map.Hide();
            for (int i = 0; i < levels.Length; i++) if (levels[i].LevelNumber == number) { StartLevel(i); return; }
        }

        // ------------------------------------------------------------------ camera + bench

        /// <summary>
        /// One layout for every level: a single rounded conveyor loop encloses the monument turntable (top) and the riveted tray (bottom).
        /// The camera rig frames that loop; the workshop props and lighting are rebuilt around it.
        /// </summary>
        private void LayoutWorkshop(float cs)
        {
            float trayHalfW = def.GridWidth * cs * 0.5f, trayHalfH = def.GridHeight * cs * 0.5f;
            float gap = cs * 0.85f + 0.3f;
            float monRadius = MonumentManager.MonumentScale * 1.8f + 0.15f; // turntable radius + margin
            float loopHalfX = Mathf.Max(trayHalfW + gap, monRadius + 0.9f);
            float zBottom = -(trayHalfH + gap);
            trayCenter = new Vector3(0f, 0f, 0f);
            monumentAnchor = new Vector3(0f, 0f, trayHalfH + gap + monRadius + 0.5f);
            float zTop = monumentAnchor.z + monRadius + 0.6f;
            Vector3 loopCenter = new Vector3(0f, 0f, (zTop + zBottom) * 0.5f);
            loopHalf = new Vector2(loopHalfX, (zTop - zBottom) * 0.5f);
            loopMid = loopCenter;
        }

        /// <summary>Frames the finished monument + loop and rebuilds the props / lighting around them.</summary>
        private void FrameWorkshop()
        {
            // the tall monument leans back on screen: make the loop's far edge clear its silhouette so nothing overlaps the belt
            Vector3 top = monument.SilhouetteTop();
            float zBottom = loopMid.z - loopHalf.y;
            float zTop = loopMid.z + loopHalf.y;
            for (int it = 0; it < 8; it++)
            {
                loopMid = new Vector3(0f, 0f, (zTop + zBottom) * 0.5f);
                loopHalf = new Vector2(loopHalf.x, (zTop - zBottom) * 0.5f);
                rig.Frame(loopMid, loopHalf.x, loopHalf.y, top);
                float beltV = cam.WorldToViewportPoint(new Vector3(0f, 0.2f, zTop)).y;
                float silV = cam.WorldToViewportPoint(top).y;
                if (silV <= beltV - 0.04f) break;   // the belt's far edge is visibly above the monument's silhouette
                zTop += 0.45f;
            }
            environment.Build(rig, loopMid, loopHalf.x, loopHalf.y, def.levelID);
            lighting.Apply(cam, rig.Distance);
        }

        private Vector2 loopHalf;
        private Vector3 loopMid;

        // ------------------------------------------------------------------ level flow

        /// <summary>QA hook (browser: unityInstance.SendMessage("LevelProgressor", "QaGoto", "21")): jump straight to a level number.</summary>
        public void QaGoto(string levelNumber)
        {
            int n;
            if (levels == null || !int.TryParse(levelNumber, out n)) return;
            for (int i = 0; i < levels.Length; i++) if (levels[i].LevelNumber == n) { if (ui.Map != null) ui.Map.Hide(); StartLevel(i); return; }
        }

        private float nextIdleToast;

        private void OnTurretIdle(BlockColor c)
        {
            if (state != GameState.Playing || Time.time < nextIdleToast || ui == null) return;
            nextIdleToast = Time.time + 9f;
            if (monument != null && monument.FindDeflectedPlate((int)c) >= 0)
                ui.ShowToast("The " + c + " turret is waiting: its part is pinned by brass screws. Unscrew them first (rotate the monument to find them)!");
            else
                ui.ShowToast("The " + c + " turret is waiting: its part is hidden behind others. Break the outer parts first!");
        }

        /// <summary>QA hook: ask for a hint without the rewarded ad (unityInstance.SendMessage("LevelProgressor", "QaHint", "")).</summary>
        public void QaHint(string unused)
        {
            if (hint != null && state == GameState.Playing) hint.RequestHint();
        }

        private static string CellsJson(Int2[] cells)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("[");
            for (int k = 0; k < cells.Length; k++) sb.Append((k > 0 ? "," : "") + "[" + cells[k].x + "," + cells[k].y + "]");
            return sb.Append(']').ToString();
        }

        /// <summary>QA hook: stops the countdown clock (slow automated browser tests).</summary>
        public void QaNoClock(string unused) { ClockDisabled = true; }
        /// <summary>QA only (screenshots): slow motion, e.g. "0.1" so slow headless captures can see shots in flight.</summary>
        /// <summary>QA only: "1" red laser, "2" missile, fired from the right side of the conveyor.</summary>
        public void QaDemoShot(string s) { if (monument != null) monument.DemoShot(Vector3.zero, s == "1" ? MonumentManager.ShotLaser : MonumentManager.ShotMissile); }
        public void QaTimeScale(string s) { float v; if (float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) Time.timeScale = Mathf.Clamp(v, 0.02f, 1f); }

        /// <summary>QA hook: prints the whole board state (cells' screen positions, blocks, turrets, monument) as one JSON line for the real-input test driver.</summary>
        public void QaDump(string unused)
        {
            if (grid == null || grid.Board == null || cam == null) return;
            BoardModel b = grid.Board;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            Vector2 bp = Vector2.zero;
            bool bo = ui != null && ui.Briefing != null && ui.Briefing.PrimaryButtonPoint(out bp);
            Vector2 np = Vector2.zero;
            bool hasNext = bo && ui.Briefing.NextButtonPoint(out np);
            sb.Append("QADUMP {\"story\":\"" + (ui.Story != null ? ui.Story.State : "none") + "\",\"map\":" + (ui.Map != null && ui.Map.IsOpen ? "true" : "false") + ",\"briefing\":" + (bo ? "true" : "false") + ",\"bx\":" + Mathf.RoundToInt(bp.x) + ",\"by\":" + Mathf.RoundToInt(bp.y)
                + ",\"nx\":" + (hasNext ? Mathf.RoundToInt(np.x) : 0) + ",\"ny\":" + (hasNext ? Mathf.RoundToInt(np.y) : 0)
                + ",\"page\":" + (bo ? ui.Briefing.PageIndex : -1) + ",\"pages\":" + (bo ? ui.Briefing.PageCount : 0) + ",\"level\":" + def.levelID + ",\"state\":\"" + state + "\",\"movesLeft\":" + movesLeft + ",\"w\":" + def.GridWidth + ",\"h\":" + def.GridHeight + ",\"sh\":" + Screen.height + ",\"cells\":[");
            for (int y = 0; y < def.GridHeight; y++)
                for (int x = 0; x < def.GridWidth; x++)
                {
                    Vector3 sp = cam.WorldToScreenPoint(grid.CellWorld(x, y));
                    sb.Append((x + y > 0 ? "," : "") + "[" + Mathf.RoundToInt(sp.x) + "," + Mathf.RoundToInt(Screen.height - sp.y) + "]");
                }
            sb.Append("],\"blocks\":[");
            bool first = true;
            for (int i = 0; i < b.BlockCount; i++)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"i\":" + i + ",\"c\":\"" + b.ColorOf(i) + "\",\"ex\":" + (b.Exited[i] ? "true" : "false") + ",\"x\":" + b.Pos[i].x + ",\"y\":" + b.Pos[i].y + ",\"t\":" + b.Blocks[i].Tiles + ",\"linked\":" + (b.Linked[i] ? "true" : "false") + ",\"ice\":" + b.Ice[i] + ",\"cl\":" + CellsJson(b.Blocks[i].cells) + "}");
            }
            int hp = 0;
            for (int i = 0; i < monument.Model.Hp.Length; i++) hp += monument.Model.Hp[i];
            sb.Append("],\"turrets\":" + track.DebugTurrets() + ",\"monHp\":" + hp + ",\"alive\":" + monument.AliveCount + ",\"settled\":" + (track.IsSettled() ? "true" : "false") + ",\"inflight\":" + monument.InFlight + ",\"stamp\":\"" + (b.CheckStamps() ?? "") + "\"}");
            Debug.Log(sb.ToString());
        }

        public void StartLevel(int index) { StartLevel(index, true); }

        /// <summary>Builds and starts a level. <paramref name="briefing"/>: show the briefing cards first (not on a restart).</summary>
        public void StartLevel(int index, bool briefing)
        {
            if (levels == null || levels.Length == 0) return;
            StopAllCoroutines();
            hint.ClearHint();
            cardKind = CardKind.None;
            ui.Briefing.Hide();
            levelIndex = Mathf.Clamp(index, 0, levels.Length - 1);
            def = levels[levelIndex].definition;

            state = GameState.Preparing;
            adBusy = false;
            streak = 0;
            sameColorStreak = 0;
            lastExitColor = BlockColor.Gray;
            overdriveSurges = 0;
            ui.HidePanels();
            ui.SetPliersArmed(false);

            float cs = Mathf.Min(1.25f, 7.0f / def.GridWidth, 7.0f / def.GridHeight);
            LayoutWorkshop(cs);
            monument.Build(def, monumentAnchor);
            FrameWorkshop();
            track.Build(def, monument, loopMid, loopHalf.x, loopHalf.y);
            grid.Build(def, trayCenter, cs);

            movesLeft = def.moveLimit;
            movesUsed = 0;
            timeLeft = def.timeLimit;
            clockRunning = false;
            clockTotal = def.timeLimit;
            ui.SetTime(def.timeLimit > 0 ? def.timeLimit : -1f, clockTotal);
            ui.SetLevel(def.levelID, def.title, def.tier);
            ui.SetMoves(movesLeft);
            ui.SetTargets(monument.AliveCount);
            RefreshTrackUi();
            ui.SetHintAvailable(true);
            ui.SetRotateHint(def.showRotateHint);
            SetupPower();
            pliersFromBooster = false;
            RefreshBoosters();

            grid.InputEnabled = true;
            state = GameState.Playing;
            checkTimer = 0f;
            if (briefing && !BriefingsOff) OpenLevelBriefing();
            else
            {
                // restarts and "briefings off": a one-line reminder (the first sentence of the longer tip when the level has one)
                string line = def.hint;
                if (!string.IsNullOrEmpty(def.tip)) { int dot = def.tip.IndexOf(". "); line = dot > 0 ? def.tip.Substring(0, dot + 1) : def.tip; }
                if (!string.IsNullOrEmpty(line)) ui.ShowToast(line);
            }
        }

        // ------------------------------------------------------------------ briefing cards

        private bool justFailed;
        private string winExtra = "";
        private Economy.Reward lastReward;

        // ------------------------------------------------------------------ the story

        /// <summary>The story runs for players; automated tests (?level=N, the bot) skip it.</summary>
        private bool StoryOn { get { return !BriefingsOff && urlLevel <= 0 && !qaStoryOff && ui != null && ui.Story != null; } }
        private bool qaStoryOff;
        private int pendingSavedWorld;

        /// <summary>QA hook: no story screens (map and gameplay tests).</summary>
        public void QaStoryOff(string unused) { qaStoryOff = true; if (ui != null && ui.Story != null && ui.Story.IsOpen) ui.Story.QaClose(); }

        /// <summary>QA hook: logs "QASTORY {json}" (state, buttons, hero cards).</summary>
        public void QaStoryInfo(string unused) { if (ui != null && ui.Story != null) Debug.Log("QASTORY " + ui.Story.QaInfo()); }

        /// <summary>
        /// First time: "Choose your hero", the intro, then the current town's arrival. A player who already has progress
        /// starts in their current town; the towns before it count as saved (no replays of their scenes).
        /// </summary>
        private void FirstRunStory(Action then)
        {
            ui.Story.ShowHeroPicker(false, delegate
            {
                int reached = Mathf.Clamp(PlayerPrefs.GetInt(LevelPref, 1), 1, MapScreen.TotalLevels);
                int town = StoryData.WorldOf(reached);
                for (int w = 1; w < town; w++)
                {
                    StoryData.MarkSeen(StoryData.ArriveKey(w));
                    StoryData.MarkSeen(StoryData.BossKey(w));
                    if (StoryData.TownSaved(w)) StoryData.MarkSeen(StoryData.SavedKey(w));
                }
                List<StoryPanel> l = StoryData.Intro();
                l.AddRange(StoryData.Arrival(town));
                StoryData.MarkSeen(StoryData.IntroKey);
                StoryData.MarkSeen(StoryData.ArriveKey(town));
                ui.Story.Play(l, then);
            });
        }

        /// <summary>Before a level's How to Play card: the scenes the player has not seen yet.</summary>
        private void OpenLevelBriefing()
        {
            if (!StoryOn) { OpenLevelBriefingNow(); return; }
            grid.InputEnabled = false;
            if (!StoryData.HasHero) { FirstRunStory(OpenLevelBriefing); return; }
            int town = StoryData.WorldOf(def.levelID);
            List<StoryPanel> l = new List<StoryPanel>();
            if (!StoryData.Seen(StoryData.ArriveKey(town))) { l.AddRange(StoryData.Arrival(town)); StoryData.MarkSeen(StoryData.ArriveKey(town)); }
            if (def.tier == LevelTier.ChapterBoss && !StoryData.Seen(StoryData.BossKey(town))) { l.AddRange(StoryData.Boss(town)); StoryData.MarkSeen(StoryData.BossKey(town)); }
            if (l.Count == 0) { OpenLevelBriefingNow(); return; }
            ui.Story.Play(l, OpenLevelBriefingNow);
        }

        /// <summary>After the boss of a town is beaten: "Town saved!" (and the finale after the last town), then go on.</summary>
        private void PlaySavedThen(Action then)
        {
            int town = pendingSavedWorld;
            pendingSavedWorld = 0;
            List<StoryPanel> l = StoryData.Saved(town);
            StoryData.MarkSeen(StoryData.SavedKey(town));
            if (town >= 15 && !StoryData.Seen(StoryData.FinaleKey)) { l.AddRange(StoryData.Finale()); StoryData.MarkSeen(StoryData.FinaleKey); }
            StoryFace folk = l.Count > 0 ? l[0].face : StoryFace.Elder;
            ui.Story.Celebrate(town, folk, delegate { ui.Story.Play(l, then); });
        }

        private int pendingMidWorld;

        /// <summary>After the 5th bomb of a town: the halfway scene.</summary>
        private void PlayMidThen(Action then)
        {
            int town = pendingMidWorld;
            pendingMidWorld = 0;
            StoryData.MarkSeen(StoryData.MidKey(town));
            ui.Story.Play(StoryData.Halfway(town), then);
        }

        private IEnumerator CelebrateSoon()
        {
            yield return new WaitForSecondsRealtime(3.2f);
            if (pendingSavedWorld > 0 && state == GameState.Won && ui.Story != null && !ui.Story.IsOpen) PlaySavedThen(null);
        }

        private void OpenLevelBriefingNow()
        {
            int present = MechanicGuide.Detect(def);
            int seen = PlayerPrefs.GetInt(SeenPref, 0);
            bool howTo = PlayerPrefs.GetInt(HowToPref, 0) == 0;
            PlayerPrefs.SetInt(SeenPref, seen | present);
            PlayerPrefs.SetInt(HowToPref, 1);
            PlayerPrefs.Save();
            cardKind = CardKind.Level;
            grid.InputEnabled = false;
            ui.Briefing.ShowLevel(def, present & ~seen, present, howTo, Progress.FirstMovesUnlocked(def.levelID), justFailed);
            justFailed = false;
        }

        /// <summary>The "?" button: reread this level's briefing; the board and the clock pause while it is open.</summary>
        private void OnHelpClicked()
        {
            if (state != GameState.Playing || cardKind != CardKind.None || adBusy || grid.IsDragging) return;
            cardKind = CardKind.Review;
            grid.InputEnabled = false;
            ui.Briefing.ShowReview(def, MechanicGuide.Detect(def), Progress.FirstMovesUnlocked(def.levelID));
        }

        private void OpenGuide()
        {
            if (cardKind != CardKind.None) return;
            cardKind = CardKind.Guide;
            ui.Briefing.ShowGuide();
        }

        private void OnBriefingClosed()
        {
            CardKind was = cardKind;
            cardKind = CardKind.None;
            if (was != CardKind.Guide && state == GameState.Playing) grid.InputEnabled = true;
        }

        /// <summary>QA hook: press START / RESUME on the open briefing card.</summary>
        public void QaCloseBriefing(string unused) { if (ui != null && ui.Briefing != null) ui.Briefing.Close(); }

        private void OnBlockExited(int blockIndex, Vector3 center, GateDirection dir, bool piercing)
        {
            BlockInfo info = grid.Board.Blocks[blockIndex];
            Int2 d = Dirs.Of(dir);
            Vector3 gateWorld = center + new Vector3(d.x, 0f, d.y) * (grid.CellSize * 3f);
            BlockColor exitColor = grid.LastExitColor;
            int bonus = grid.LastExitBonus;
            track.SpawnTurret(exitColor, info.Tiles + bonus, center, gateWorld, piercing);
            if (bonus > 0) ui.ShowToast("PRESSURIZED!  +" + bonus + " ammo");

            // consecutive gate exits walk up the pentatonic scale C D E G A
            streak = (Time.time - lastExitTime < 3.2f) ? streak + 1 : 0;
            lastExitTime = Time.time;
            if (sound != null) sound.PlayCombo(streak);

            // Color-Chain Overdrive (levels 21+): three same-colour exits in a row
            sameColorStreak = (exitColor == lastExitColor) ? sameColorStreak + 1 : 1;
            lastExitColor = exitColor;
            if (def.levelID >= 21 && sameColorStreak >= 3)
            {
                sameColorStreak = 0;
                overdriveSurges++;
                track.TriggerOverdrive(3f);
                if (sound != null) sound.Play(Sfx.Overdrive);
                ui.ShowToast("OVERDRIVE SURGE!");
                if (fx != null) { fx.Shake(0.12f, 0.3f); fx.Haptic(); }
            }
            RefreshTrackUi();
        }

        /// <summary>The countdown starts with the first touch on the board.</summary>
        private void StartClock() { if (state == GameState.Playing && def != null && def.timeLimit > 0) clockRunning = true; }

        private void OnMoveCommitted()
        {
            StartClock();
            if (state != GameState.Playing) return;
            movesUsed++;
            movesLeft = Mathf.Max(0, movesLeft - 1);
            ui.SetMoves(movesLeft);
        }

        private void RefreshTrackUi()
        {
            ui.SetTrack(track.UsedSlots, track.MaxSlots, track.Unlimited);
            ui.SetExtraSlotVisible(state == GameState.Playing && track.IsFull);
        }

        // ------------------------------------------------------------------ rules

        /// <summary>
        /// Android Back button (Esc on a keyboard), one step at a time:
        /// an open overlay on the map closes; a How to Play / help card closes (a level's card goes back to the map);
        /// inside a level it goes back to the map; on the map itself it asks before quitting (apps only, not the web).
        /// </summary>
        private void HandleBack()
        {
            if (ui == null || ui.Map == null || levels == null || levels.Length == 0) return;
            if (ui.Map.SplashShowing) return;
            if (ui.Story != null && ui.Story.IsOpen) { ui.Story.Skip(); return; }
            if (ui.Shop != null && ui.Shop.IsOpen) { ui.Shop.Hide(); return; }
            if (ui.Town != null && ui.Town.IsOpen) { ui.Town.Hide(); return; }
            if (ui.Quests != null && ui.Quests.IsOpen) { ui.Quests.Hide(); return; }
            if (ui.Heroes != null && ui.Heroes.IsOpen) { ui.Heroes.Hide(); return; }
            if (ui.Bag != null && ui.Bag.IsOpen) { ui.Bag.Hide(); return; }
            if (ui.Map.IsOpen && ui.Map.CloseTopOverlay()) return;
            if (ui.Briefing != null && ui.Briefing.IsOpen)
            {
                if (cardKind == CardKind.Level) LeaveLevelCardToMap();
                else ui.Briefing.Close();
                return;
            }
            if (ui.Map.IsOpen)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                ui.Map.AskQuit();
#endif
                return;
            }
            OpenMap();
        }

        /// <summary>A level's How to Play card: "&lt; MAP" (or the phone's Back button) leaves the level for the map.</summary>
        private void LeaveLevelCardToMap()
        {
            ui.Briefing.Hide();
            cardKind = CardKind.None;
            OpenMap();
        }

        /// <summary>QA hook: presses the "&lt; MAP" button on the open card.</summary>
        public void QaCardMap(string unused) { if (ui != null && ui.Briefing != null) ui.Briefing.QaPressMap(); }

        /// <summary>QA hook (map tests): pretend the player has reached level n (stars 3,2,3,1,... on the levels before it) and open the map.</summary>
        public void QaMapProgress(string n)
        {
            int lv = Mathf.Clamp(int.Parse(n), 1, MapScreen.TotalLevels + 1);
            int[] pattern = { 3, 2, 3, 1, 3, 2, 3, 3, 2, 1 };
            for (int i = 1; i < lv; i++) MapScreen.SetStars(i, pattern[(i - 1) % 10]);
            PlayerPrefs.SetInt(LevelPref, lv);
            PlayerPrefs.Save();
            OpenMap();
        }

        /// <summary>QA hook (map tests): logs "QAMAP {json}" with on-screen points of some levels and the culling state.</summary>
        public void QaMapInfo(string levels)
        {
            if (ui == null || ui.Map == null) return;
            System.Text.StringBuilder sb = new System.Text.StringBuilder("QAMAP {\"open\":" + (ui.Map.IsOpen ? "true" : "false") + ",\"cull\":\"" + ui.Map.MapCullInfo() + "\",\"sw\":" + Screen.width + ",\"sh\":" + Screen.height + ",\"nodes\":{");
            string[] ls = levels.Split(',');
            for (int i = 0; i < ls.Length; i++)
            {
                int lv; if (!int.TryParse(ls[i], out lv)) continue;
                Vector2 p; bool vis = ui.Map.LevelNodeScreenPoint(lv, out p);
                sb.Append((i > 0 ? "," : "") + "\"" + lv + "\":[" + Mathf.RoundToInt(p.x) + "," + Mathf.RoundToInt(p.y) + "," + (vis ? 1 : 0) + "]");
            }
            Vector2 sp; bool voice;
            bool sh = ui.Map.SheruScreenPoint(0, out sp, out voice);
            sb.Append("},\"village\":\"" + ui.Map.VillageInfo() + "\",\"signs\":" + ui.Map.SignPoints() + ",\"sheru\":[" + Mathf.RoundToInt(sp.x) + "," + Mathf.RoundToInt(sp.y) + "," + (sh ? 1 : 0) + "],\"voice\":" + (voice ? "true" : "false") + ",\"taps\":" + ui.Map.SheruTaps + ",\"clip\":\"" + ui.Map.voiceInfo + "\"}");
            Debug.Log(sb.ToString());
        }

        /// <summary>QA hook: as if the first Sheru on the map was tapped.</summary>
        public void QaTapSheru(string unused) { if (ui != null && ui.Map != null) ui.Map.QaTapSheru(0); }

        /// <summary>QA hook: acts as if the Back button was pressed.</summary>
        public void QaBack(string unused) { HandleBack(); }
        /// <summary>QA hook (story tests): wins the level being played, as if it had been solved.</summary>
        public void QaWin(string unused) { if (state == GameState.Playing && cardKind == CardKind.None) { movesUsed = Mathf.Max(1, def.parMoves); Win(); } }
        /// <summary>QA hook: the win panel's NEXT button.</summary>
        public void QaNext(string unused) { if (state == GameState.Won) OnNextClicked(); }
        /// <summary>QA hook: Settings > CHANGE HERO.</summary>
        public void QaChangeHero(string unused) { if (ui != null && ui.Story != null && !ui.Story.IsOpen) ui.Story.ShowHeroPicker(true, OpenMap); }
        /// <summary>QA hook: shows the quit card (the web build never asks, so screenshots need this).</summary>
        public void QaAskQuit(string unused) { if (ui != null && ui.Map != null && ui.Map.IsOpen) ui.Map.AskQuit(); }
        /// <summary>QA hook: logs "QASAVE {json}" (the save) and whether the bag is open.</summary>
        public void QaSave(string unused) { Debug.Log("QASAVE {\"bag\":" + (ui != null && ui.Bag != null ? ui.Bag.QaInfo() : "null") + ",\"heroes\":" + Heroes.QaInfo() + ",\"power\":" + QaPowerInfo() + ",\"store\":" + QaStoreInfo() + ",\"quests\":" + Quests.QaInfo() + ",\"questScreen\":" + (ui != null && ui.Quests != null ? ui.Quests.QaInfo() : "null") + ",\"heroScreen\":" + (ui != null && ui.Heroes != null ? ui.Heroes.QaInfo() : "null") + ",\"level\":" + SaveGame.PlayerLevel + ",\"save\":" + SaveGame.Json() + "}"); }
        /// <summary>QA hook: opens the bag (as the map's Bag button does).</summary>
        public void QaBag(string unused) { if (ui != null && ui.Bag != null) ui.Bag.Show(); }
        /// <summary>QA hook: open the Heroes screen.</summary>
        public void QaHeroes(string unused) { if (ui != null && ui.Heroes != null) ui.Heroes.Show(); }
        /// <summary>QA hook: open the Quests screen ("" = its own pick, or a tab number).</summary>
        public void QaQuests(string t) { int n; if (ui != null && ui.Quests != null) ui.Quests.Show(int.TryParse(t, out n) ? n : -1); }
        /// <summary>QA hook: "cmd,arg" on the Quests screen (tab,N / town,N / claim,id / open,bronze / skip).</summary>
        public void QaQuest(string arg) { string[] a = (arg ?? "").Split(','); if (ui != null && ui.Quests != null) ui.Quests.QaDo(a[0], a.Length > 1 ? a[1] : ""); }

        private void Update()
        {
            if (InputHelper.BackPressed) HandleBack();
            if (state != GameState.Playing || grid.Board == null) return;

            bool boardCleared = grid.RemainingBlocks == 0;
            bool monumentDone = monument.AliveCount == 0;
            if (boardCleared && monumentDone)
            {
                Win();
                return;
            }
            if (clockRunning && !adBusy && !briefingOpen && !ClockDisabled && timeLeft > 0f)
            {
                timeLeft -= Time.deltaTime;
                ui.SetTime(Mathf.Max(0f, timeLeft), clockTotal);
                if (timeLeft <= 0f)
                {
                    clockRunning = false;
                    grid.InputEnabled = false;
                    Lose(LoseKind.TimeUp);
                    return;
                }
            }
            if (grid.IsDragging) return;

            checkTimer += Time.deltaTime;
            if (checkTimer < 0.3f) return;
            checkTimer = 0f;

            // Judge defeat only once the conveyor can no longer change anything by itself.
            if (monument.InFlight > 0 || !track.IsSettled()) return;

            if (boardCleared)
            {
                Lose(LoseKind.NoAmmo);
            }
            else if (movesLeft <= 0)
            {
                Lose(LoseKind.OutOfMoves);
            }
            else if (!HasAnyMove())
            {
                Lose(track.IsFull ? LoseKind.TrackJam : LoseKind.NoMoves);
            }
        }

        private bool HasAnyMove()
        {
            bool[] allowed = new bool[ColorCount.Total];
            for (int c = 0; c < allowed.Length; c++) allowed[c] = track.CanAccept((BlockColor)c);
            List<Move> moves = new List<Move>();
            grid.Board.GenerateMoves(moves, allowed);
            return moves.Count > 0;
        }

        private void Win()
        {
            state = GameState.Won;
            grid.InputEnabled = false;
            hint.ClearHint();
            ui.SetExtraSlotVisible(false);

            int par = def.parMoves;
            int stars = movesUsed <= par ? 3 : (movesUsed <= par + (def.moveLimit - par) / 2 ? 2 : 1);

            int questsBefore = Quests.ReadyCount;
            MapScreen.SetStars(def.levelID, stars);
            lastReward = Economy.PayWin(def.levelID, stars);   // coins, a key, the town's treasure, experience
            Quests.OnWin(def.levelID, stars, movesLeft, powerUsesLeft < powerUsesTotal);
            winExtra = "";
            if (def.levelID == Progress.DailyLevel() && Progress.CompleteDaily())
            {
                Economy.PayDaily(lastReward);
                winExtra += "\nDAILY CHALLENGE DONE!  +" + Economy.DailyCoins + " coins +" + Economy.DailyGems + " gems  -  streak " + Progress.Streak + (Progress.Streak == 1 ? " day" : " days");
            }
            if (Quests.ReadyCount > questsBefore) winExtra += "\nQUEST COMPLETE! Claim your reward in Quests on the map.";
            List<string> ach = Progress.NewlyUnlocked();
            if (ach.Count > 0) winExtra += "\nACHIEVEMENT" + (ach.Count > 1 ? "S" : "") + ": " + string.Join(", ", ach.ToArray());
            int town = StoryData.WorldOf(def.levelID);
            if (def.tier == LevelTier.ChapterBoss)
            {
                if (StoryOn && !StoryData.Seen(StoryData.SavedKey(town))) pendingSavedWorld = town;
            }
            else if (def.levelID % 10 == 5 && StoryOn && !StoryData.Seen(StoryData.MidKey(town))) pendingMidWorld = town;
            int next = def.levelID + 1;
            if (next > PlayerPrefs.GetInt(LevelPref, 1))
            {
                PlayerPrefs.SetInt(LevelPref, next);
                PlayerPrefs.Save();
                WebBridge.SaveProgress(next, levels[levels.Length - 1].LevelNumber);
            }
            if (def.tier == LevelTier.ChapterBoss)
            {
                // chapter trophy goes on the workshop shelf (persisted; shown in the win panel)
                PlayerPrefs.SetInt("cgb_trophy_" + ((def.levelID - 1) / 10 + 1), 1);
                PlayerPrefs.Save();
            }
            if (sound != null) sound.Play(Sfx.Win);
            if (fx != null)
            {
                fx.Shake(0.15f, 0.4f);
                for (int i = 0; i < 5; i++)
                    fx.GoldSparks(new Vector3(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(1f, 4f), UnityEngine.Random.Range(-4f, 6f)), 18);
            }
            StartCoroutine(ShowWinLater(stars));
        }

        private IEnumerator ShowWinLater(int stars)
        {
            yield return new WaitForSeconds(1.4f);
            string reward = def.reward;
            if (def.tier == LevelTier.ChapterBoss)
            {
                int trophies = 0;
                for (int c = 1; c <= 15; c++) if (PlayerPrefs.GetInt("cgb_trophy_" + c, 0) == 1) trophies++;
                reward += "\nTrophy shelf: " + trophies + " chapter trophies";
            }
            reward = (reward ?? "") + winExtra;
            ui.ShowWin(stars, movesUsed, def.parMoves, levelIndex + 1 < levels.Length, reward.TrimStart('\n'), def.levelID, def.tier == LevelTier.ChapterBoss, lastReward);
            // a town saved: after a moment on the win screen, the big celebration starts by itself
            if (pendingSavedWorld > 0 && StoryOn) StartCoroutine(CelebrateSoon());
        }

        private void Lose(LoseKind kind)
        {
            if (TryShield(kind)) return;   // Luna's Moon Shield
            state = GameState.Lost;
            loseKind = kind;
            Progress.RecordFail(def.levelID); // a failed try unlocks the "first moves" pictures for this level
            justFailed = true;
            LastLoseReason = kind.ToString() + " (movesLeft=" + movesLeft + ", timeLeft=" + timeLeft.ToString("F1") + ", blocksLeft=" + grid.RemainingBlocks + ", partsAlive=" + monument.AliveCount + ", slots=" + track.UsedSlots + "/" + track.MaxSlots + ")";
            grid.InputEnabled = false;
            hint.ClearHint();
            ui.SetExtraSlotVisible(false);
            if (sound != null) sound.Play(Sfx.Fail);

            switch (kind)
            {
                case LoseKind.OutOfMoves:
                    ui.ShowLose("OUT OF MOVES", "You ran out of moves before dismantling the " + MonumentName() + ".", "+5 MOVES / REVIVE");
                    break;
                case LoseKind.TrackJam:
                    ui.ShowLose("TRACK FULL", "The conveyor is at capacity (" + track.UsedSlots + "/" + track.MaxSlots + ") and no block can leave.", "+1 TRACK SLOT");
                    break;
                case LoseKind.TimeUp:
                    ui.ShowLose("TIME'S UP", "The clock ran out before the " + MonumentName() + " was dismantled.", "+20 SECONDS");
                    break;
                case LoseKind.NoMoves:
                    ui.ShowLose("NO MOVES LEFT", "Every remaining block is stuck.", "");
                    break;
                default:
                    ui.ShowLose("OUT OF AMMO", "The tray is clear but the " + MonumentName() + " still has parts left.", "");
                    break;
            }
        }

        private string MonumentName()
        {
            switch (def.monument)
            {
                case MonumentKind.CassettePlayer: return "Cassette Player";
                case MonumentKind.RotaryPhone: return "Rotary Phone";
                case MonumentKind.PocketWatch: return "Pocket Watch";
                case MonumentKind.EspressoMachine: return "Espresso Machine";
                case MonumentKind.TlrCamera: return "Twin-Lens Camera";
                case MonumentKind.Typewriter: return "Typewriter";
                default: return "Alarm Clock";
            }
        }

        // ------------------------------------------------------------------ buttons (rewarded ads, interstitials)

        private void OnNextClicked()
        {
            if (pendingSavedWorld > 0 && StoryOn) { PlaySavedThen(OnNextClicked); return; }
            if (pendingMidWorld > 0 && StoryOn) { PlayMidThen(OnNextClicked); return; }
            int next = Mathf.Min(levelIndex + 1, levels.Length - 1);
            int completed = def.levelID;
            bool shown = ads != null && ads.TryShowInterstitial(completed, delegate { StartLevel(next); });
            if (!shown) StartLevel(next);
        }

        private void OnHintClicked()
        {
            if (state != GameState.Playing || adBusy || ads == null) return;
            hint.MovesLeft = movesLeft;
            if (UseOwned(Shop.BoosterHint, "Hint Gear")) { hint.RequestHint(); return; }
            adBusy = true;
            ads.ShowRewarded(RewardPlacement.Hint, delegate (bool earned)
            {
                adBusy = false;
                if (earned && state == GameState.Playing) hint.RequestHint();
            });
        }

        /// <summary>Pliers booster: a rewarded ad arms it, then the next tapped tray piece is snipped off. Tapping again cancels.</summary>
        private void OnPliersClicked()
        {
            if (state != GameState.Playing || adBusy || ads == null) return;
            if (grid.PliersArmed)
            {
                grid.PliersArmed = false;
                ui.SetPliersArmed(false);
                pliersFromPower = false;
                if (pliersFromBooster) { pliersFromBooster = false; SaveGame.Add(Shop.BoosterPliers, 1); RefreshBoosters(); }   // put back, not used
                return;
            }
            if (UseOwned(Shop.BoosterPliers, "Pliers"))
            {
                grid.PliersArmed = true;
                ui.SetPliersArmed(true);
                pliersFromPower = false;
                pliersFromBooster = true;
                ui.ShowToast("Tap any piece to snip it off");
                return;
            }
            adBusy = true;
            ads.ShowRewarded(RewardPlacement.Pliers, delegate (bool earned)
            {
                adBusy = false;
                if (!earned || state != GameState.Playing) return;
                grid.PliersArmed = true;
                ui.SetPliersArmed(true);
                pliersFromPower = false;
                pliersFromBooster = false;
                ui.ShowToast("Tap any piece to snip it off");
            });
        }

        private void OnExtraSlotClicked()
        {
            if (state != GameState.Playing || adBusy || ads == null) return;
            if (UseOwned(Shop.BoosterSlot, "Extra Slot")) { track.AddSlot(); RefreshTrackUi(); return; }
            adBusy = true;
            ads.ShowRewarded(RewardPlacement.ExtraTrackSlot, delegate (bool earned)
            {
                adBusy = false;
                if (!earned || state != GameState.Playing) return;
                track.AddSlot(); // permanently +1 maxTrackSlots for the current level
                ui.ShowToast("+1 track slot!");
                RefreshTrackUi();
            });
        }

        private void OnReviveClicked()
        {
            if (state != GameState.Lost || adBusy || ads == null) return;
            if (UseOwned(Shop.BoosterRevive, "Revive Kit")) { DoRevive(); return; }
            adBusy = true;
            ads.ShowRewarded(RewardPlacement.Revive, delegate (bool earned)
            {
                adBusy = false;
                if (!earned || state != GameState.Lost) return;
                DoRevive();
            });
        }

        private void DoRevive()
        {
            {
                if (loseKind == LoseKind.OutOfMoves)
                {
                    movesLeft += 5;
                    ui.SetMoves(movesLeft);
                }
                else if (loseKind == LoseKind.TrackJam)
                {
                    track.AddSlot();
                }
                else if (loseKind == LoseKind.TimeUp)
                {
                    timeLeft = 20f;
                    clockRunning = true;
                    clockTotal = 20f;
                    ui.SetTime(timeLeft, clockTotal);
                }
                ui.HidePanels();
                state = GameState.Playing;
                grid.InputEnabled = true;
                checkTimer = 0f;
                RefreshTrackUi();
            }
        }
    }
}
