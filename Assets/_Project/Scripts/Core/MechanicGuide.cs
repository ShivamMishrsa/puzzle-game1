using System.Collections.Generic;

// Engine-free (C# 5): the "how to play" texts and the detector that says which mechanics a level uses.
// Used by the in-game briefing cards (Visuals/BriefingScreen.cs) and by the standalone verifier.

namespace ColorGateBlast
{
    public static class MechanicGuide
    {
        public sealed class Info
        {
            public int id;
            public string tag;      // short badge text
            public string name;
            public string what;     // what it is
            public string how;      // what the player does about it
            public uint color;      // 0xRRGGBB badge colour
        }

        // mechanic ids (bit positions of the "seen" / "present" masks; keep below 31)
        public const int Scrap = 0, Big = 1, Arrow = 2, Tnt = 3, Layers = 4, Screw = 5, Chain = 6, Ice = 7, Crate = 8, Prism = 9, Key = 10,
            Shutter = 11, Pierce = 12, Steam = 13, Weld = 14, Peel = 15, Portal = 16, Magnet = 17, Carriage = 18, Ratchet = 19, Repulsor = 20,
            Coil = 21, Mega = 22, Overdrive = 23, Count = 24;

        private static readonly List<Info> all = new List<Info>();
        private static readonly List<Info> howTo = new List<Info>();

        private static void Add(int id, string tag, string name, string what, string how, uint color)
        {
            Info i = new Info();
            i.id = id; i.tag = tag; i.name = name; i.what = what; i.how = how; i.color = color;
            while (all.Count <= id) all.Add(null);
            all[id] = i;
        }

        static MechanicGuide()
        {
            // ---- the basics (shown once before Level 1 and in the Guide) ----
            howTo.Add(MakeInfo(100, "SLIDE", "DRAG A BLOCK", "Every block belongs to a gate of the SAME colour on the edge of the tray.",
                "Drag a block toward its gate. It slides until something stops it, and it leaves the tray when the way to the gate is clear.", 0x3F7BE0));
            howTo.Add(MakeInfo(101, "SHOOT", "EXITS FIRE TURRETS", "Every block that leaves spawns a turret on the conveyor belt.",
                "The turret shoots the part of the monument that has its colour. A bigger block gives its turret more ammo (one shot per tile).", 0xE0553F));
            howTo.Add(MakeInfo(102, "SLOTS", "TRACK SLOTS + MERGE", "Turrets wait on the belt in a limited number of slots.",
                "If every slot is full, no more blocks can leave - so do not waste slots. Two turrets of the same colour merge into a stronger laser Mega-Turret.", 0x8A5BD6));
            howTo.Add(MakeInfo(103, "WIN", "WIN OR LOSE", "Destroy every part of the monument before you run out of moves or time.",
                "The clock starts at your first drag. Fewer moves = more stars. HINT shows the next move and PLIERS snips one piece (both use a rewarded ad). Use the ? button to reread a level's briefing.", 0x2FA866));

            // ---- mechanics ----
            Add(Scrap, "SCRAP", "SCRAP IRON", "Gray blocks are scrap iron.", "They never move. Slide the other blocks around them.", 0x7A7F8C);
            Add(Big, "BIG", "BIG BLOCKS", "Wide, tall and L-shaped blocks are made of several tiles.", "The whole block needs a clear path to its gate. A turret from a bigger block has more ammo (one shot per tile).", 0x3F7BE0);
            Add(Arrow, "ARROW", "ARROW BLOCKS", "A block with an arrow on it.", "It can only slide along its arrow (sideways or up and down), never across it.", 0xE09A2F);
            Add(Tnt, "TNT", "TNT", "A sparking TNT box sits inside the monument.", "A shot of its colour sets it off and wrecks the nearby parts. Plan the blast so it clears what you need.", 0xD6402F);
            Add(Layers, "LAYERS", "ARMOUR LAYERS", "The monument is built in layers: outer parts shield the ones behind them.", "Shots at a hidden part do nothing, so break the outer shell first. A turret with nothing it can hit waits (its badge dims) until the way is open.", 0x6B7FA8);
            Add(Screw, "SCREW", "BRASS SCREWS", "A plate is pinned down by a slotted brass screw.", "Shots at the plate bounce off. Send a turret of the SCREW's colour to unscrew it first. Drag on the monument to spin it 360 degrees and find screws on the back.", 0xC29A3A);
            Add(Chain, "CHAIN", "CHAINED SCREWS", "Some plates hold two or three coupled screws.", "Every screw needs a turret of its own colour before the plate can be hurt.", 0xC29A3A);
            Add(Ice, "ICE", "ICE", "A frosted block is frozen solid.", "It cannot be dragged. Every time a block next to it leaves the tray, one layer of ice melts (ice has one or two layers).", 0x59C2E6);
            Add(Crate, "CRATE", "MYSTERY CRATE", "A crated block cannot leave through a gate yet.", "The crate bursts open when a block touching it (up, down, left or right) leaves the tray. You can still slide it around meanwhile.", 0xA9743A);
            Add(Prism, "PRISM", "PRISM BLOCK", "A colour-shifting block.", "It switches to its next colour every time ANY block leaves the tray. Leave it until its colour matches the gate you can reach.", 0xD65BB5);
            Add(Key, "KEY", "KEY AND PADLOCK", "Some gates are chained shut with a brass padlock.", "Send the block that carries the brass key out through its own gate. That opens the padlock with the same lock number.", 0xE0B93A);
            Add(Shutter, "SHUTTER", "SHUTTER GATES", "A mechanical gate with a lamp: green = open, amber = closed.", "Every block that leaves anywhere flips ALL shutter gates. Time your exits so the gate is open when you arrive.", 0x4FA39A);
            Add(Pierce, "PIERCE", "PIERCING GATE", "A clockwork gate with a drill.", "Turrets that come out of it pierce the outer shell AND the layer behind it.", 0xC8553F);
            Add(Steam, "STEAM", "STEAM GATE", "A pressure gate that breathes.", "Every few of your moves it flips to Pressurized. A block that leaves while it is pressurized gives its turret bonus ammo.", 0x9AA6B8);
            Add(Weld, "WELD", "WELDED PAIR", "Two blocks welded together.", "They slide as ONE rigid unit, so both need free room. One half may leave through its gate while the other steps forward; after that the second half moves on its own.", 0x8E8E96);
            Add(Peel, "PEEL", "PEELED BLOCK", "A block with a different-coloured core.", "When it leaves, a small 1x1 block of the inner colour drops into the spot where it started.", 0xB563C9);
            Add(Portal, "PORTAL", "PORTAL PADS", "Teleporter pads come in pairs (cyan and violet).", "A 1x1 block that slides onto a pad warps to its partner pad (if that one is free). Bigger blocks just roll over the pads.", 0x39B8D6);
            Add(Magnet, "MAGNET", "MAGNET PAD", "An electromagnet pad on the floor.", "A block that comes to rest beside it (on the side opposite the pull) is pulled one tile onto the pad for free.", 0xC4443F);
            Add(Carriage, "CARRIAGE", "CARRIAGE ROW", "A clockwork typewriter carriage runs along one row.", "After every exit, blocks lying completely inside that row slide one tile, and bounce back at the edge.", 0x8F6A3F);
            Add(Ratchet, "RATCHET", "RATCHET TILE", "A one-way turnstile on the floor.", "A block can only slide ONTO this tile while moving in the direction of its arrow.", 0xA8A24A);
            Add(Repulsor, "REPEL", "REPULSOR COIL", "An electromagnetic repulsor.", "A block that comes to rest on it, or right beside it, is pushed one tile away.", 0xE0644F);
            Add(Coil, "COIL", "POLARITY COIL", "A magnetic coil with two states: PULL and PUSH.", "While PULL it drags blocks beside it in; while PUSH it shoves them away. It flips on every gate exit.", 0x4F6FE0);
            Add(Mega, "MEGA", "MEGA PIERCE", "Merged Mega-Turrets are stronger from here on.", "A merged Mega-Turret punches through the layer behind its target too.", 0xE0A12F);
            Add(Overdrive, "SURGE", "OVERDRIVE", "A chain bonus.", "Send three blocks of the SAME colour out in a row to trigger an overdrive surge on the conveyor.", 0xE0802F);
        }

        private static Info MakeInfo(int id, string tag, string name, string what, string how, uint color)
        {
            Info i = new Info();
            i.id = id; i.tag = tag; i.name = name; i.what = what; i.how = how; i.color = color;
            return i;
        }

        /// <summary>Id of the always-shown "basics" tile on the level briefing (drag a block into its colour gate).</summary>
        public const int Basics = 99;

        /// <summary>One very short line per mechanic for the picture tiles on the level briefing.</summary>
        public static string Short(int id)
        {
            switch (id)
            {
                case Basics: return "Drag each block into the gate of its colour";
                case Scrap: return "Never moves - go around it";
                case Big: return "The whole block needs a clear path";
                case Arrow: return "Slides only along its arrow";
                case Tnt: return "Hit it: the blast wrecks nearby parts";
                case Layers: return "Break the outer parts first";
                case Screw: return "Unscrew it with the screw's colour first";
                case Chain: return "Each screw needs its own colour";
                case Ice: return "Frozen until a neighbour leaves";
                case Crate: return "Can't exit until a neighbour leaves";
                case Prism: return "Changes colour after every exit";
                case Key: return "Key block out = padlock opens";
                case Shutter: return "Opens / closes after every exit";
                case Pierce: return "Its shots hit two layers deep";
                case Steam: return "Exit while pressurized: bonus ammo";
                case Weld: return "Two blocks move as one";
                case Peel: return "Leaves a small core block behind";
                case Portal: return "1x1 blocks jump to the twin pad";
                case Magnet: return "Pulls a resting block one tile in";
                case Carriage: return "Row shifts one tile after each exit";
                case Ratchet: return "Enter only in the arrow's direction";
                case Repulsor: return "Pushes a resting block away";
                case Coil: return "Pulls or pushes - flips every exit";
                case Mega: return "Merged turrets pierce a layer";
                case Overdrive: return "3 same colours in a row = surge";
                default: return "";
            }
        }

        public static string ShortName(int id) { return id == Basics ? "GATES" : (Get(id) != null ? Get(id).name : ""); }

        public static Info Get(int id) { return id >= 0 && id < all.Count ? all[id] : null; }
        public static IList<Info> HowTo { get { return howTo; } }

        /// <summary>Bit mask of the mechanics this level uses.</summary>
        public static int Detect(LevelDefinition d)
        {
            int m = 0;
            if (d == null) return 0;
            for (int i = 0; i < d.placements.Count; i++)
            {
                Placement p = d.placements[i];
                if (p.color == BlockColor.Gray || p.locked) m |= 1 << Scrap;
                else if (p.shape == BlockShape.L || p.width > 1 || p.height > 1) m |= 1 << Big;
                if (p.arrow != MoveAxis.Free) m |= 1 << Arrow;
                if (p.iceLayer > 0) m |= 1 << Ice;
                if (p.crate) m |= 1 << Crate;
                if (p.cycle != null && p.cycle.Length > 1) m |= 1 << Prism;
                if (p.hasBrassKey || p.innerHasKey) m |= 1 << Key;
                if (p.linkGroup != 0) m |= 1 << Weld;
                if (p.hasInner) m |= 1 << Peel;
            }
            for (int i = 0; i < d.gates.Count; i++)
            {
                GateSpec g = d.gates[i];
                if (g.isShutterGate) m |= 1 << Shutter;
                if (g.isPadlocked) m |= 1 << Key;
                if (g.isPiercingGate) m |= 1 << Pierce;
                if (g.steamInterval > 0) m |= 1 << Steam;
            }
            for (int i = 0; i < d.parts.Count; i++)
            {
                PartSpec s = d.parts[i];
                if (s.type == PartType.Tnt) m |= 1 << Tnt;
                if (s.layer > 0 || s.hiddenByMask != 0) m |= 1 << Layers;
                if (s.hasScrew) { m |= 1 << Screw; if (s.ScrewTotal > 1) m |= 1 << Chain; }
            }
            if (d.portals.Count > 0) m |= 1 << Portal;
            if (d.magnets.Count > 0) m |= 1 << Magnet;
            if (d.carriages.Count > 0) m |= 1 << Carriage;
            if (d.turnstiles.Count > 0) m |= 1 << Ratchet;
            if (d.repulsors.Count > 0) m |= 1 << Repulsor;
            if (d.polarities.Count > 0) m |= 1 << Coil;
            if (d.megaPierces) m |= 1 << Mega;
            if (d.levelID >= 21) m |= 1 << Overdrive;
            return m;
        }

        public static string MonumentName(MonumentKind k)
        {
            switch (k)
            {
                case MonumentKind.AlarmClock: return "alarm clock";
                case MonumentKind.CassettePlayer: return "cassette player";
                case MonumentKind.RotaryPhone: return "rotary phone";
                case MonumentKind.PocketWatch: return "pocket watch";
                case MonumentKind.EspressoMachine: return "espresso machine";
                case MonumentKind.TlrCamera: return "twin-lens camera";
                case MonumentKind.Typewriter: return "typewriter";
                case MonumentKind.Gramophone: return "gramophone";
                case MonumentKind.Orrery: return "orrery";
                case MonumentKind.Tourbillon: return "tourbillon watch";
                case MonumentKind.GrandfatherClock: return "grandfather clock";
                case MonumentKind.MusicBox: return "music box";
                case MonumentKind.PipeOrgan: return "pipe organ";
                case MonumentKind.Locomotive: return "steam locomotive";
                case MonumentKind.Submarine: return "brass submarine";
                default: return "monument";
            }
        }

        /// <summary>One sentence that says what to do on this level.</summary>
        public static string GoalText(LevelDefinition d)
        {
            return "Slide every block out through the gate of its own colour. The turrets they spawn take apart the " + MonumentName(d.monument)
                + " (" + d.parts.Count + " parts). Finish before you run out of moves or time.";
        }

        /// <summary>Names of the mechanics in <paramref name="mask"/>, comma separated.</summary>
        public static string Names(int mask)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < Count; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                Info n = Get(i);
                if (n == null) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(n.name.Substring(0, 1)).Append(n.name.Substring(1).ToLower());
            }
            return sb.ToString();
        }
    }
}
