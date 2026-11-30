using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>MINI-BOSS Sonar Lock: EXTREME++. Coupled screws on the hull and a porthole, two padlocked gates, three polarity coils, a repulsor and a ratchet on a 12x12 tray - tight on moves.</summary>
    public sealed class Level145 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(145, "Sonar Lock", 12, 12, 47, 3, LevelTier.MiniBoss, "12x12! Coupled bolts, padlocks and coils - the hint is essential.");
            d.tip = "Try sending out Yellow first, then Blue, then Orange. The Green block carries the key for the padlocked Yellow gate; the Blue block carries the key for the padlocked Purple gate. Brass screws pin the Hull (Red + Blue): unscrew them with turrets of those colours first.";
            d.polarities.Add(Polarity(5, 5, true));
            d.polarities.Add(Polarity(2, 9, false));
            d.repulsors.Add(Repulsor(7, 7));
            d.placements.Add(Scrap(1, 2, 3, 2));
            d.placements.Add(Scrap(2, 1, 8, 6));
            d.placements.Add(Rect(Y, 2, 2, 3, 8));
            d.placements.Add(Rect(O, 2, 2, 7, 0));
            d.placements.Add(Rect(G, 2, 2, 2, 0));
            d.placements.Add(Rect(P, 2, 2, 10, 1));
            d.placements.Add(Rect(B, 2, 2, 5, 7));
            d.placements.Add(Rect(C, 2, 2, 10, 5));
            d.placements.Add(Rect(C, 2, 2, 8, 3));
            d.placements.Add(Rect(O, 2, 2, 8, 9));
            d.placements.Add(Rect(R, 2, 2, 5, 3));
            d.placements.Add(Rect(R, 2, 1, 8, 2));
            d.placements.Add(Rect(Y, 1, 2, 1, 1));
            d.placements.Add(Key(Rect(B, 1, 1, 6, 11), 0));
            d.placements.Add(Key(Rect(G, 1, 1, 8, 7), 1));
            d.placements.Add(Rect(Y, 1, 1, 5, 5));
            d.placements.Add(Rect(P, 1, 1, 10, 7));
            d.placements.Add(Rect(B, 1, 1, 3, 5));
            d.gates.Add(Gate(Up, 0, 2, R));
            d.gates.Add(Gate(Down, 0, 2, R));
            d.gates.Add(Gate(Left, 0, 2, B));
            d.gates.Add(Gate(Right, 0, 2, B));
            d.gates.Add(Gate(Down, 2, 2, Y));
            d.gates.Add(Padlock(Gate(Up, 2, 2, Y), 1));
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
            d.solution = new int[] { 134742530, 201327620, 67373575, 134809097, 201392652, 83886604, 134678286, 67307278, 134545937, 134546447, 328970, 132100, 67174929, 151060497, 134217987, 262403, 67176459, 134283275, 151257091, 17498123, 134807817, 67371017, 151257097, 134545935, 83886607, 134545418, 67111429, 134218757, 17432586, 67176967, 134284807, 83887623, 83887109, 67503366, 67175949, 151060493, 67503110, 134678032, 17499408, 264200, 218303246, 218237444, 17433090, 134481416, 67109894, 150994950, 83887624 };
            d.showRotateHint = true;
            return d;
        }
    }
}
