using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Abyss Crucible (Brass Submarine): EXTREME++. Coils, ratchets, coupled screws, ice, crates and a key-lock in one 12x12 maze, with two repulsors thrown in.</summary>
    public sealed class Level148 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(148, "Abyss Crucible", 12, 12, 49, 3, LevelTier.Normal, "Everything at once - you will want the hint!");
            d.tip = "Try sending out Yellow first, then Orange, then Red. The Yellow block carries the key for the padlocked Green gate. Brass screws pin the Hull (Red + Blue): unscrew them with turrets of those colours first. At the start only Cyan and Yellow turrets have a target - everything else is hidden or pinned.";
            d.turnstiles.Add(Turnstile(2, 4, Right));
            d.polarities.Add(Polarity(3, 7, true));
            d.polarities.Add(Polarity(8, 3, false));
            d.repulsors.Add(Repulsor(6, 6));
            d.repulsors.Add(Repulsor(4, 3));
            d.placements.Add(Scrap(1, 1, 5, 5));
            d.placements.Add(Rect(Y, 2, 2, 7, 8));
            d.placements.Add(Rect(O, 2, 2, 8, 4));
            d.placements.Add(Rect(O, 2, 2, 3, 4));
            d.placements.Add(Rect(P, 2, 2, 6, 4));
            d.placements.Add(Rect(G, 2, 2, 5, 9));
            d.placements.Add(Rect(C, 2, 2, 10, 0));
            d.placements.Add(Rect(C, 2, 2, 3, 9));
            d.placements.Add(Rect(B, 2, 2, 6, 2));
            d.placements.Add(Rect(R, 2, 2, 1, 9));
            d.placements.Add(Ice(Rect(R, 2, 1, 8, 0), 1));
            d.placements.Add(Rect(Y, 2, 1, 1, 0));
            d.placements.Add(Key(Rect(Y, 1, 1, 7, 10), 0));
            d.placements.Add(Crate(Rect(B, 1, 1, 0, 3)));
            d.placements.Add(Rect(B, 1, 1, 3, 3));
            d.placements.Add(Rect(P, 1, 1, 11, 5));
            d.placements.Add(Rect(G, 1, 1, 11, 11));
            d.gates.Add(Gate(Up, 0, 2, R));
            d.gates.Add(Gate(Down, 0, 2, R));
            d.gates.Add(Gate(Left, 0, 2, B));
            d.gates.Add(Gate(Right, 0, 2, B));
            d.gates.Add(Gate(Down, 2, 2, Y));
            d.gates.Add(Gate(Up, 2, 2, Y));
            d.gates.Add(Padlock(Gate(Right, 2, 2, G), 0));
            d.gates.Add(Gate(Left, 2, 2, G));
            d.gates.Add(Gate(Up, 4, 2, P));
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
            d.solution = new int[] { 395266, 134610946, 67371010, 328451, 134610947, 394756, 67110408, 134807561, 201327115, 83886603, 67174413, 67175182, 396047, 151257090, 67371011, 151257091, 17432585, 67372548, 67503365, 67240709, 134612495, 67308304, 67633927, 134873868, 17498892, 591617, 134808065, 201786887, 67108877, 151060494, 151126021, 67437057, 134415364, 218303248, 134218760, 83887623, 17499407, 134218248, 83887108, 17433089, 131085, 201458701, 150994952, 201394189, 151060493, 134217738, 134219270, 17498122, 83887622 };
            return d;
        }
    }
}
