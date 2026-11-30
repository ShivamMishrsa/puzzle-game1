using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>THE FINAL BOSS - Leviathan: every mechanic at once on the full Brass Submarine. A 12x12 tray, rear bolts, polarity coils, a key-lock, a ratchet and two repulsors with hardly a move to spare. If you finish this, you have finished the game.</summary>
    public sealed class Level150 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(150, "Leviathan", 12, 12, 52, 3, LevelTier.ChapterBoss, "The final boss! Rear bolts, coils, a key and ratchets - the hint is your friend!");
            d.tip = "Try sending out Yellow first, then Red, then Yellow. The Blue block carries the key for the padlocked Purple gate. Brass screws pin the Hull (Red + Blue): unscrew them with turrets of those colours first. At the start only Cyan and Yellow turrets have a target - everything else is hidden or pinned.";
            d.reward = "FINAL BOSS DEFEATED! Chapter 15 Complete: Brass Submarine Dismantled! You cracked all 150 levels of Color Gate Blast - the Leviathan trophy is yours.";
            d.turnstiles.Add(Turnstile(6, 4, Right));
            d.polarities.Add(Polarity(5, 5, true));
            d.polarities.Add(Polarity(2, 4, false));
            d.polarities.Add(Polarity(9, 9, true));
            d.repulsors.Add(Repulsor(8, 6));
            d.repulsors.Add(Repulsor(3, 8));
            d.placements.Add(Scrap(1, 2, 3, 2));
            d.placements.Add(Scrap(1, 1, 9, 5));
            d.placements.Add(Rect(G, 2, 2, 6, 5));
            d.placements.Add(Rect(C, 2, 2, 0, 5));
            d.placements.Add(Rect(O, 2, 2, 8, 3));
            d.placements.Add(Rect(O, 2, 2, 4, 3));
            d.placements.Add(Rect(P, 2, 2, 10, 3));
            d.placements.Add(Rect(Y, 2, 2, 7, 7));
            d.placements.Add(Rect(C, 2, 2, 3, 6));
            d.placements.Add(Rect(R, 2, 2, 10, 1));
            d.placements.Add(Rect(B, 2, 2, 5, 10));
            d.placements.Add(Rect(Y, 1, 2, 5, 1));
            d.placements.Add(Rect(R, 2, 1, 7, 11));
            d.placements.Add(Key(Rect(B, 1, 1, 3, 9), 0));
            d.placements.Add(Rect(Y, 1, 1, 11, 5));
            d.placements.Add(Rect(B, 1, 1, 5, 8));
            d.placements.Add(Rect(P, 1, 1, 11, 8));
            d.placements.Add(Rect(G, 1, 1, 7, 2));
            d.gates.Add(Gate(Up, 0, 2, R));
            d.gates.Add(Gate(Down, 0, 2, R));
            d.gates.Add(Gate(Left, 0, 2, B));
            d.gates.Add(Gate(Right, 0, 2, B));
            d.gates.Add(Gate(Down, 2, 2, Y));
            d.gates.Add(Gate(Up, 2, 2, Y));
            d.gates.Add(Gate(Right, 2, 2, G));
            d.gates.Add(Gate(Left, 2, 2, G));
            d.gates.Add(Padlock(Gate(Up, 4, 2, P), 0));
            d.gates.Add(Gate(Down, 4, 2, P));
            d.gates.Add(Gate(Left, 4, 2, O));
            d.gates.Add(Gate(Down, 6, 2, C));
            d.parts.Add(Screws(Part(PartType.Hull, 0, O, 3, 0), R, B));
            d.parts.Add(Part(PartType.Hull, 1, C, 3, 0));
            d.parts.Add(Part(PartType.Periscope, 0, Y, 3, 0));
            d.parts.Add(Part(PartType.Porthole, 0, G, 3, 1));
            d.parts.Add(Part(PartType.Porthole, 1, P, 3, 1));
            d.parts.Add(Part(PartType.Propeller, 0, R, 3, 1));
            d.parts.Add(Part(PartType.Ballast, 0, B, 3, 2));
            d.parts.Add(Part(PartType.Ballast, 1, O, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 0, C, 3, 3));
            d.parts.Add(Part(PartType.Tnt, 1, Y, 2, 3));
            ResolveHidden(d, false);
            d.solution = new int[] { 201656066, 67371011, 67241988, 263173, 67111433, 67242502, 134874122, 67110155, 134218507, 83886859, 134611464, 134217737, 134808077, 396046, 83886089, 67372802, 134611726, 17498894, 67699722, 134938636, 17498124, 67108867, 201328131, 83887619, 67633677, 67174669, 151060493, 67110916, 134217732, 262148, 151257092, 395782, 218237713, 67241730, 218237442, 67242502, 134349830, 83887110, 134742543, 67174671, 134676999, 151060495, 134743312, 17433095, 134480136, 67108872, 151257093, 201328136, 83887624, 83887376, 67109898, 150994954 };
            d.showRotateHint = true;
            return d;
        }
    }
}
