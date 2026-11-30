using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Exposed Mechanism (Music Box): the glass dome and collar are already gone - the comb, dancer, discs and twin dynamite stand in plain view, with coupled screws, ratchets and three polarity coils - on three slots.</summary>
    public sealed class Level117 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(117, "Exposed Mechanism", 11, 11, 40, 3, LevelTier.Normal, "No dome - shoot the comb and dancer, mind the coupled bolts!");
            d.tip = "Try sending out Yellow first, then Red, then Cyan. Brass screws pin the Comb (Red + Blue) and the Dancer (Green + Purple): unscrew them with turrets of those colours first. At the start only Blue turrets have a target - everything else is hidden or pinned.";
            d.turnstiles.Add(Turnstile(2, 6, Up));
            d.turnstiles.Add(Turnstile(6, 3, Right));
            d.polarities.Add(Polarity(3, 3, true));
            d.polarities.Add(Polarity(7, 7, false));
            d.polarities.Add(Polarity(4, 8, true));
            d.placements.Add(Scrap(1, 1, 5, 5));
            d.placements.Add(Scrap(1, 2, 1, 8));
            d.placements.Add(Scrap(2, 1, 8, 2));
            d.placements.Add(Rect(G, 2, 2, 7, 3));
            d.placements.Add(Rect(Y, 2, 2, 2, 0));
            d.placements.Add(Rect(P, 2, 2, 6, 5));
            d.placements.Add(Rect(C, 2, 2, 6, 1));
            d.placements.Add(Rect(O, 2, 2, 0, 5));
            d.placements.Add(Rect(B, 2, 2, 6, 9));
            d.placements.Add(Rect(R, 2, 2, 1, 2));
            d.placements.Add(Rect(P, 2, 1, 0, 0));
            d.placements.Add(Rect(R, 2, 1, 8, 0));
            d.placements.Add(Rect(O, 1, 2, 10, 1));
            d.placements.Add(Rect(Y, 2, 1, 6, 7));
            d.placements.Add(Rect(B, 1, 2, 9, 5));
            d.placements.Add(Rect(C, 2, 1, 4, 2));
            d.placements.Add(Rect(G, 1, 2, 9, 7));
            d.placements.Add(Rect(R, 1, 1, 1, 1));
            d.gates.Add(Gate(Up, 0, 2, R));
            d.gates.Add(Gate(Down, 0, 2, R));
            d.gates.Add(Gate(Left, 0, 2, B));
            d.gates.Add(Gate(Right, 0, 2, B));
            d.gates.Add(Gate(Down, 2, 2, Y));
            d.gates.Add(Gate(Up, 2, 2, Y));
            d.gates.Add(Gate(Right, 2, 2, G));
            d.gates.Add(Gate(Left, 2, 2, G));
            d.gates.Add(Gate(Up, 4, 2, P));
            d.gates.Add(Gate(Down, 4, 2, P));
            d.gates.Add(Gate(Left, 4, 2, O));
            d.gates.Add(Gate(Down, 6, 2, C));
            d.parts.Add(Screws(Part(PartType.Comb, 0, C, 3, 0), R, B));
            d.parts.Add(Screws(Part(PartType.Dancer, 0, O, 3, 0), G, P));
            d.parts.Add(Part(PartType.Drum, 0, Y, 3, 1));
            d.parts.Add(Part(PartType.Drum, 1, R, 3, 1));
            d.parts.Add(Part(PartType.Tnt, 0, G, 2, 2));
            d.parts.Add(Part(PartType.Tnt, 1, P, 2, 2));
            d.parts.Add(Part(PartType.Crank, 0, B, 2, 0));
            ResolveHidden(d, false);
            d.solution = new int[] { 67371015, 134808328, 134348809, 395788, 134677005, 460293, 460547, 67503365, 134547214, 83886596, 201327626, 83886353, 83887622, 201459215, 83887631, 67110670, 132106, 150994958, 134217739, 151257095, 83887114, 592396, 201787920, 67242512, 218237456, 83886091, 83886089, 201852168, 17433101, 134742792, 17368069, 67568136, 67109640, 134743043, 150994952, 67306243, 151126019, 134808588, 67372044, 151257100 };
            return d;
        }
    }
}
