using System.Collections.Generic;
using UnityEngine;

namespace ColorGateBlast
{
    /// <summary>Who is drawn in a story panel.</summary>
    public enum StoryFace { None, Hero, Villain, Elder, Shopkeeper, Kid }

    /// <summary>One page of a story scene: a picture of the town (or not), a character, a title and a few lines.</summary>
    public sealed class StoryPanel
    {
        public string title, speaker, text, button;
        public int world;          // 1..15: that town's map art behind the picture; 0 = none
        public StoryFace face;
        public bool grey;          // the town is still under the Baron's grey spell
        public bool bombs;         // ticking Grey Bombs in the picture
        public bool party;         // confetti: a town is saved
    }

    /// <summary>
    /// The story of Color Gate Blast: the player picks a hero, and Baron Tick-Tock, a clockmaker who hates colour, has hidden
    /// 10 ticking Grey Bombs in each of the 15 towns. Every level won defuses one bomb; the 10th level (the chapter boss) is
    /// the town's master bomb, and beating it saves the town. All text is here; which scenes were seen is kept in PlayerPrefs.
    /// </summary>
    public static class StoryData
    {
        // ------------------------------------------------------------------ heroes

        public sealed class Hero
        {
            public string name, tagline, sprite, catchphrase;
            public Color colour;
            public Hero(string n, string t, string s, Color c, string cp) { name = n; tagline = t; sprite = s; colour = c; catchphrase = cp; }
        }

        public static readonly Hero[] Heroes =
        {
            new Hero("Aria", "The inventor. Builds gadgets out of anything.", "hero_aria", new Color(1f, 0.62f, 0.3f), "Time to tinker!"),
            new Hero("Kabir", "The racer. Fastest hands in the Gearlands.", "hero_kabir", new Color(0.95f, 0.4f, 0.38f), "Let's race the clock!"),
            new Hero("Zoya", "The detective. No clue escapes her.", "hero_zoya", new Color(0.62f, 0.45f, 0.9f), "Another case to crack!"),
            new Hero("Bolt", "The robot. Never tired, never scared.", "hero_bolt", new Color(0.4f, 0.7f, 0.98f), "Beep boop - bombs detected!"),
            new Hero("Ravi", "The mechanic. Can fix - or unfix - any machine.", "hero_ravi", new Color(0.32f, 0.75f, 0.55f), "Nothing I can't take apart!"),
            new Hero("Luna", "The astronaut. Sees every puzzle from above.", "hero_luna", new Color(0.95f, 0.78f, 0.3f), "Mission control, I'm going in!"),
        };

        private const string HeroPref = "cgb_hero";
        public static bool HasHero { get { return PlayerPrefs.GetInt(HeroPref, -1) >= 0; } }
        public static int HeroIndex { get { return Mathf.Clamp(PlayerPrefs.GetInt(HeroPref, 0), 0, Heroes.Length - 1); } }
        public static Hero CurrentHero { get { return Heroes[HeroIndex]; } }
        public static void SetHero(int i) { PlayerPrefs.SetInt(HeroPref, Mathf.Clamp(i, 0, Heroes.Length - 1)); PlayerPrefs.Save(); }

        public static string FaceSprite(StoryFace f)
        {
            switch (f)
            {
                case StoryFace.Hero: return CurrentHero.sprite;
                case StoryFace.Villain: return "villain";
                case StoryFace.Elder: return "folk_elder";
                case StoryFace.Shopkeeper: return "folk_shop";
                case StoryFace.Kid: return "folk_kid";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ seen scenes

        public static bool Seen(string key) { return PlayerPrefs.GetInt("cgb_story_" + key, 0) == 1; }
        public static void MarkSeen(string key) { PlayerPrefs.SetInt("cgb_story_" + key, 1); PlayerPrefs.Save(); }

        public static string IntroKey { get { return "intro"; } }
        public static string ArriveKey(int world) { return "arrive_" + world; }
        public static string BossKey(int world) { return "boss_" + world; }
        public static string MidKey(int world) { return "mid_" + world; }
        public static string SavedKey(int world) { return "saved_" + world; }
        public static string FinaleKey { get { return "finale"; } }

        /// <summary>The town (1..15) a level belongs to.</summary>
        public static int WorldOf(int level) { return Mathf.Clamp((level - 1) / 10 + 1, 1, 15); }

        /// <summary>Bombs defused in a town: its levels that have been won.</summary>
        public static int BombsDefused(int world)
        {
            int n = 0;
            for (int i = (world - 1) * 10 + 1; i <= world * 10; i++) if (MapScreen.GetStars(i) > 0) n++;
            return n;
        }

        public static bool TownSaved(int world) { return MapScreen.GetStars(world * 10) > 0; }

        // ------------------------------------------------------------------ the towns

        private sealed class Town
        {
            public string name, speaker, problem, mission, boss, saved;
            public StoryFace face;
        }

        private static Town T(string name, StoryFace face, string speaker, string problem, string mission, string boss, string saved)
        {
            Town t = new Town();
            t.name = name; t.face = face; t.speaker = speaker; t.problem = problem; t.mission = mission; t.boss = boss; t.saved = saved;
            return t;
        }

        private static readonly Town[] Towns =
        {
            T("Alarm Clock Alley", StoryFace.Elder, "Mayor Gus",
              "Every alarm clock in the Alley is ringing backwards! The Baron has stuffed a Grey Bomb inside each one.",
              "10 bombs are ticking here. Take the clocks apart, one by one, before the sun comes up.",
              "The Baron's master bomb hides in the giant Bell Clock. It's the 10th bomb - and the loudest!",
              "Ding-ding! The clocks ring the right way round again. Alarm Clock Alley is saved!"),
            T("Cassette Cove", StoryFace.Shopkeeper, "Captain Coral",
              "The music in the Cove has stopped. The Baron taped a Grey Bomb inside every cassette player by the lake.",
              "The fish won't jump without music! Defuse all 10 bombs and press PLAY on the Cove.",
              "The master bomb is spinning inside the great Boombox on the pier. Stop the tape!",
              "The tapes are rolling and the ducks are dancing. Cassette Cove is saved!"),
            T("Rotary Ridge", StoryFace.Kid, "Little Dot",
              "Up on the Ridge, every phone rings with the same message: tick... tick... tick...",
              "The Baron wired 10 Grey Bombs into the old rotary phones. Dial them out, one at a time.",
              "His master bomb is in the Ridge's giant switchboard phone. Don't let it hang up on us!",
              "Ring ring! The goats are on the line and the Ridge is bright again. Rotary Ridge is saved!"),
            T("Pocket Watch Pond", StoryFace.Elder, "Grandpa Frost",
              "The Pond froze solid overnight. The Baron says he has 'stopped time' with his bombs.",
              "10 Grey Bombs are ticking inside the pocket watches on the ice. Crack them open!",
              "The master bomb is wound into the Pond's ancient Pocket Watch. Careful - the ice is thin.",
              "Tick-tock, the ice is melting and the hares are hopping. Pocket Watch Pond is saved!"),
            T("Espresso Estate", StoryFace.Shopkeeper, "Barista Bea",
              "The coffee machines are hissing grey steam. Nobody on the Estate has smiled for a week!",
              "The Baron brewed a Grey Bomb into every espresso machine. 10 bombs - one strong cup at a time.",
              "The master bomb is in the Grand Espresso Machine, and it's about to boil over!",
              "Fresh coffee for everyone! Espresso Estate is saved - and wide awake."),
            T("Camera Canyon", StoryFace.Kid, "Snapshot Sam",
              "Every photo taken in the Canyon comes out grey. The Baron hid his bombs inside the cameras!",
              "10 Grey Bombs are clicking away. Take the cameras apart before the last picture is snapped.",
              "The master bomb is in the Canyon's giant twin-lens camera. Say cheese - then defuse it!",
              "Snap! The autumn leaves are red and gold again. Camera Canyon is saved!"),
            T("Typewriter Town", StoryFace.Elder, "Editor Ink",
              "The Baron typed his threat on every typewriter in town: GREY... GREY... GREY...",
              "10 Grey Bombs are hidden under the keys. Pull the typewriters apart, letter by letter.",
              "The master bomb ticks inside the Town Hall's giant typewriter. Every key is a trap!",
              "The townsfolk are writing again - in full colour! Typewriter Town is saved!"),
            T("Gramophone Glen", StoryFace.Shopkeeper, "Madame Melody",
              "The gramophones of the Glen are all playing the Baron's song: one long, grey note.",
              "10 Grey Bombs are spinning on the records. Lift the needles and take them apart!",
              "The master bomb is in the Glen's great horn gramophone. Turn that tune off!",
              "The Glen is dancing again! Gramophone Glen is saved!"),
            T("Orrery Observatory", StoryFace.Kid, "Stargazer Pip",
              "The stars over the Observatory have gone grey. The Baron jammed his bombs into the orreries!",
              "10 Grey Bombs are orbiting up here. Stop the planets, then take the bombs apart.",
              "The master bomb is in the giant brass orrery under the dome. Mind the spinning planets!",
              "The stars are shining again. Orrery Observatory is saved!"),
            T("Tourbillon Tower", StoryFace.Elder, "Master Watchmaker Otto",
              "This tower is the Baron's favourite place: watches inside watches inside watches.",
              "10 Grey Bombs are hidden in the finest watches in the world. Steady hands, hero!",
              "The master bomb spins in the Tower's great tourbillon. One wrong move and it all turns grey.",
              "The Tower glitters in the snow! Tourbillon Tower is saved!"),
            T("Clocktower Court", StoryFace.Shopkeeper, "Judge Hazel",
              "The grandfather clocks of the Court are striking thirteen. That's the Baron's warning!",
              "10 Grey Bombs are ticking in the tall clocks. Open every case and take them apart.",
              "The master bomb is in the oldest grandfather clock of all. Listen to it ticking...",
              "Bong! The clocks strike the right hour again. Clocktower Court is saved!"),
            T("Automaton Arcade", StoryFace.Kid, "Tinker Toby",
              "The Arcade's music boxes are playing the Baron's tune, and the little dancers have turned grey.",
              "10 Grey Bombs are wound up tight. Unwind every music box!",
              "The master bomb is in the Arcade's grand music box. Its tiny dancer won't stop spinning!",
              "The dancers twirl in colour again! Automaton Arcade is saved!"),
            T("Organ Loft", StoryFace.Elder, "Organist Ambrose",
              "One grey chord is booming across the lakes. The Baron is playing the Organ Loft himself!",
              "10 Grey Bombs are stuffed into the pipes. Pull the organs apart before the final note.",
              "The master bomb is in the Loft's mighty pipe organ. Cover your ears!",
              "The music is bright again! Organ Loft is saved!"),
            T("Locomotive Yard", StoryFace.Shopkeeper, "Engineer Ruby",
              "The Baron's Grey Express is about to leave the Yard - with a bomb on every engine!",
              "10 Grey Bombs ride the locomotives. Take the engines apart before they reach the station.",
              "The master bomb is in the boiler of the biggest steam engine. Full steam ahead, hero!",
              "Toot toot! The trains are colourful again. Locomotive Yard is saved!"),
            T("Submarine Dock", StoryFace.Kid, "Diver Nemo",
              "This is it: the Baron's secret base under Submarine Dock. His last 10 bombs are here.",
              "Every submarine is packed with Grey Bombs. Dive in and take them apart, one by one!",
              "The Baron himself guards the last master bomb in his giant submarine. Final bomb, hero!",
              "The last bomb is defused and the Baron's submarine sinks out of sight. Submarine Dock is saved!"),
        };

        private sealed class Extra
        {
            public string taunt, halfFolk, halfBaron, flee;
            public Extra(string t, string hf, string hb, string fl) { taunt = t; halfFolk = hf; halfBaron = hb; flee = fl; }
        }

        private static readonly Extra[] Extras =
        {
            new Extra("Ha! Ten bombs, ten clocks, and only you? I'll have this Alley grey by breakfast!",
                      "Five clocks are ringing the right way again! The bakers are baking, the birds are singing!",
                      "Lucky guesses, hero. The other five are tricky little ticking things...",
                      "Curses! Keep your noisy Alley. My bombs are already humming in Cassette Cove!"),
            new Extra("Hear that? Nothing. Grey, perfect silence. Isn't it beautiful?",
                      "Half the players are playing again! The fish are jumping for joy!",
                      "Music? Bah! My last five tapes will play the loudest silence you've ever heard.",
                      "Drat! But up on Rotary Ridge every phone is mine. Hello? Hello? Hee hee!"),
            new Extra("Ring ring! It's the Baron calling. Your time is running out... hee hee hee!",
                      "Five phones are ringing with good news! The goats are calling their friends!",
                      "Stop answering my calls! The other five phones are wired straight to my bombs!",
                      "You hung up on me?! Fine. Pocket Watch Pond is frozen solid - good luck, hero!"),
            new Extra("I stopped time on this Pond. Can you start it again? I doubt it!",
                      "The ice is starting to crack and five watches are ticking happily!",
                      "Melting my ice? How rude! The deepest watches will never let go of their bombs!",
                      "Grr! Too warm here anyway. My coffee bombs at Espresso Estate are almost ready!"),
            new Extra("One shot of grey, no sugar. That's how I like my Estate!",
                      "Five machines are brewing colourful coffee! Someone even laughed!",
                      "Laughing? On MY Estate? The last five machines are brewing pure grey!",
                      "You spilled my plans! No matter - Camera Canyon is full of my grey cameras!"),
            new Extra("Say cheese! Oh wait - there's no colour left to photograph!",
                      "Five cameras are snapping in colour! Look at those red leaves!",
                      "Pretty pictures won't save you. My last five cameras are pointed right at you!",
                      "Out of film! But I've typed your ending in Typewriter Town. It says: GREY!"),
            new Extra("I've already typed the end of your story, hero. It ends in GREY.",
                      "Half the typewriters are clacking again! The newspaper is in colour!",
                      "Erasers! Who gave you erasers? The last five keys are booby-trapped!",
                      "Delete! Delete! Fine. My grey record is spinning in Gramophone Glen..."),
            new Extra("Dance all you like. My grey record never stops spinning!",
                      "Five gramophones are playing real music! Everyone's dancing!",
                      "Stop dancing! The last five records are scratched with grey!",
                      "My song! You ruined my song! I'll grey out the stars at the Observatory instead!"),
            new Extra("Even the stars obey my clocks now. Look up - nothing but grey!",
                      "Five planets are spinning in colour! The stars are twinkling again!",
                      "So you can count to five. The last five orreries are full of grey moons!",
                      "Starlight? Disgusting! My finest bombs are hidden in Tourbillon Tower!"),
            new Extra("Watches inside watches inside bombs! You'll never find them all!",
                      "Five watches are free! Master Otto is crying happy tears!",
                      "Steady hands won't help you with my last five. They are my masterpieces!",
                      "My masterpieces... Never mind! Clocktower Court strikes thirteen soon!"),
            new Extra("Thirteen o'clock, hero. The hour when colour disappears forever!",
                      "Five clocks are striking the right hour! The judge says: well done!",
                      "Order in my court! The last five clocks will strike thirteen any second!",
                      "Overruled?! Then I'll wind up the music boxes of Automaton Arcade!"),
            new Extra("My little dancers are wound up tight. One more turn and - pop - grey!",
                      "Five music boxes are playing! The little dancers are twirling in colour!",
                      "Twirling? TWIRLING?! The last five boxes will grey the whole Arcade!",
                      "You unwound my dancers! Listen... can you hear my organ in the Loft?"),
            new Extra("Listen to my masterpiece! One grey chord, forever and ever!",
                      "Five pipes are singing in colour! The ducks are humming along!",
                      "Out of tune, out of time! My last five pipes will play the final grey note!",
                      "My chord! My beautiful chord! All aboard my Grey Express - it's leaving the Yard!"),
            new Extra("All aboard the Grey Express! Next stop: nowhere colourful!",
                      "Five engines are puffing colourful smoke! Toot toot!",
                      "You can't stop a runaway train, hero! The last five are at full steam!",
                      "Derailed! Fine - come and find me at Submarine Dock. If you dare!"),
            new Extra("Welcome to my secret base, hero. You've come so far... just to lose!",
                      "Five submarines are bubbling up in colour! The Baron is panicking!",
                      "I am NOT panicking! The last five bombs are my best. My very best!",
                      ""),
        };

        private static string Catch() { return CurrentHero.catchphrase; }

        public static string TownName(int world) { return Towns[Mathf.Clamp(world - 1, 0, Towns.Length - 1)].name; }
        /// <summary>The townsperson who asks for help in a town (they give its side quests).</summary>
        public static string TownSpeaker(int world) { return Towns[Mathf.Clamp(world - 1, 0, Towns.Length - 1)].speaker; }
        public static StoryFace TownFace(int world) { return Towns[Mathf.Clamp(world - 1, 0, Towns.Length - 1)].face; }

        private static string Fill(string s) { return s.Replace("{hero}", CurrentHero.name); }

        private static StoryPanel P(string title, string speaker, string text, int world, StoryFace face, bool grey, bool bombs, bool party, string button)
        {
            StoryPanel p = new StoryPanel();
            p.title = Fill(title).ToUpper(); p.speaker = Fill(speaker); p.text = Fill(text); p.world = world; p.face = face;
            p.grey = grey; p.bombs = bombs; p.party = party; p.button = button;
            return p;
        }

        // ------------------------------------------------------------------ scenes

        public static List<StoryPanel> Intro()
        {
            return new List<StoryPanel>
            {
                P("THE GEARLANDS", "", "Fifteen towns of whirring gears and bright colour - every gate, every block, every machine a different shade.", 1, StoryFace.Elder, false, false, false, "NEXT"),
                P("BARON TICK-TOCK", "Baron Tick-Tock", "\"Colour is NOISE! Grey is perfect order!\" The clockmaker who hates colour has a terrible plan...", 13, StoryFace.Villain, true, false, false, "NEXT"),
                P("THE GREY BOMBS", "", "He has hidden 10 ticking Grey Bombs in every town - 150 in all. When they go off, the town turns grey forever.", 4, StoryFace.Villain, true, true, false, "NEXT"),
                P("{hero}, IT'S UP TO YOU", CurrentHero.name, Catch() + " Slide the blocks into their gates, fire the turrets and take the machines apart - every machine I break defuses a bomb!", 1, StoryFace.Hero, false, true, false, "LET'S GO!"),
            };
        }

        public static List<StoryPanel> Arrival(int world)
        {
            Town t = Towns[Mathf.Clamp(world - 1, 0, Towns.Length - 1)];
            string title = "TOWN " + world + ": " + t.name.ToUpper();
            Extra e = Extras[Mathf.Clamp(world - 1, 0, Extras.Length - 1)];
            return new List<StoryPanel>
            {
                P(title, t.speaker, t.problem, world, t.face, true, false, false, "NEXT"),
                P(title, "Baron Tick-Tock", e.taunt, world, StoryFace.Villain, true, true, false, "NEXT"),
                P(title, CurrentHero.name, Catch() + " " + t.mission, world, StoryFace.Hero, true, true, false, "DEFUSE THE BOMBS!"),
            };
        }

        /// <summary>After the 5th bomb of a town: the townsperson cheers, the Baron gets nervous.</summary>
        public static List<StoryPanel> Halfway(int world)
        {
            Town t = Towns[Mathf.Clamp(world - 1, 0, Towns.Length - 1)];
            Extra e = Extras[Mathf.Clamp(world - 1, 0, Extras.Length - 1)];
            return new List<StoryPanel>
            {
                P("HALFWAY THERE! 5 / 10", t.speaker, e.halfFolk, world, t.face, false, false, true, "NEXT"),
                P("HALFWAY THERE! 5 / 10", "Baron Tick-Tock", e.halfBaron, world, StoryFace.Villain, true, true, false, "KEEP GOING!"),
            };
        }

        public static List<StoryPanel> Boss(int world)
        {
            Town t = Towns[Mathf.Clamp(world - 1, 0, Towns.Length - 1)];
            return new List<StoryPanel>
            {
                P("THE MASTER BOMB", "Baron Tick-Tock", t.boss, world, StoryFace.Villain, true, true, false, "NEXT"),
                P("THE MASTER BOMB", CurrentHero.name, Catch() + " One master bomb, coming apart!", world, StoryFace.Hero, true, true, false, "I'M READY!"),
            };
        }

        public static List<StoryPanel> Saved(int world)
        {
            Town t = Towns[Mathf.Clamp(world - 1, 0, Towns.Length - 1)];
            Extra e = Extras[Mathf.Clamp(world - 1, 0, Extras.Length - 1)];
            List<StoryPanel> l = new List<StoryPanel>
            {
                P("TOWN SAVED!", t.speaker, t.saved + " Thank you, {hero}!", world, t.face, false, false, true, "NEXT"),
            };
            if (world < 15)
            {
                l.Add(P("THE BARON ESCAPES!", "Baron Tick-Tock", e.flee, world + 1, StoryFace.Villain, true, true, false, "NEXT"));
                l.Add(P("NEXT STOP: " + TownName(world + 1), CurrentHero.name, "You can run, Baron, but you can't hide! " + Catch(), world + 1, StoryFace.Hero, true, false, false, "ON TO TOWN " + (world + 1) + "!"));
            }
            return l;
        }

        public static List<StoryPanel> Finale()
        {
            return new List<StoryPanel>
            {
                P("THE BARON'S LAST TICK", "Baron Tick-Tock", "\"NO! My beautiful grey!\" Baron Tick-Tock shakes his fist as his very last clock stops ticking.", 15, StoryFace.Villain, false, false, false, "NEXT"),
                P("A STRANGE FEELING", "Baron Tick-Tock", "But the clock on his hat starts ticking again - in red, gold and blue. \"Wait... why do I feel so... warm?\"", 15, StoryFace.Villain, false, false, true, "NEXT"),
                P("THE BARON SMILES", "Baron Tick-Tock", "\"For years nobody came to my grey little shop. Maybe... colour isn't noise after all. Maybe it's music.\"", 1, StoryFace.Villain, false, false, true, "NEXT"),
                P("ALL 15 TOWNS SAVED", "Mayor Gus", "150 bombs defused! And guess who now fixes the clocks of Alarm Clock Alley - in every colour of the rainbow?", 1, StoryFace.Elder, false, false, true, "NEXT"),
                P("THE END... FOR NOW", "{hero}", Catch() + " The Gearlands cheer for {hero}, the greatest gate-blaster of all time! Replay any level to earn more stars.", 7, StoryFace.Hero, false, false, true, "THE END"),
            };
        }

        /// <summary>Replaying a town's story from the map: the arrival, plus the ending if it was saved.</summary>
        public static List<StoryPanel> TownStory(int world)
        {
            List<StoryPanel> l = Arrival(world);
            if (TownSaved(world)) l.Add(Saved(world)[0]);
            l[l.Count - 1].button = "CLOSE";
            return l;
        }
    }
}
