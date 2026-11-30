using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Welded Fleet (Brass Submarine): EXTREME++. Four welded pairs, three polarity coils, two repulsors and two ratchets pushing and pulling at once on the way to shutter gates.</summary>
    public sealed class Level147 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(147, "Welded Fleet", 12, 12, 57, 3, LevelTier.Normal, "Welded halves, coils and repulsors all at once.");
            d.tip = "Try sending out Cyan first, then Purple, then Cyan. At the start only Orange, Cyan and Purple turrets have a target - everything else is hidden or pinned. Welded pairs: Purple+Yellow, Cyan+Orange, Green+Red - both halves need room to move. Only 3 track slots: do not park more turrets than that.";
            d.turnstiles.Add(Turnstile(2, 4, Right));
            d.polarities.Add(Polarity(3, 5, true));
            d.polarities.Add(Polarity(7, 4, false));
            d.polarities.Add(Polarity(5, 2, true));
            d.repulsors.Add(Repulsor(5, 7));
            d.repulsors.Add(Repulsor(9, 3));
            d.placements.Add(Scrap(1, 2, 2, 2));
            d.placements.Add(Scrap(2, 1, 9, 9));
            d.placements.Add(Rect(P, 2, 2, 0, 7));
            d.placements.Add(Rect(O, 2, 2, 1, 5));
            d.placements.Add(Rect(B, 2, 2, 9, 10));
            d.placements.Add(Rect(R, 2, 2, 4, 2));
            d.placements.Add(Rect(Y, 2, 2, 9, 3));
            d.placements.Add(Rect(G, 2, 2, 1, 10));
            d.placements.Add(Rect(C, 2, 2, 0, 3));
            d.placements.Add(Rect(Y, 2, 1, 8, 8));
            d.placements.Add(Rect(C, 2, 1, 2, 1));
            d.placements.Add(Rect(P, 1, 2, 11, 6));
            d.placements.Add(Rect(C, 1, 1, 3, 6));
            d.placements.Add(Rect(Y, 1, 1, 7, 1));
            d.placements.Add(Link(Rect(P, 1, 1, 6, 0), 2));
            d.placements.Add(Link(Rect(Y, 1, 1, 5, 1), 2));
            d.placements.Add(Link(Rect(C, 1, 1, 5, 10), 1));
            d.placements.Add(Link(Rect(G, 1, 1, 1, 2), 3));
            d.placements.Add(Link(Rect(O, 1, 1, 6, 11), 1));
            d.placements.Add(Rect(B, 1, 1, 3, 9));
            d.placements.Add(Link(Rect(R, 1, 1, 0, 2), 3));
            d.gates.Add(Gate(Up, 0, 2, R));
            d.gates.Add(Gate(Down, 0, 2, R));
            d.gates.Add(Gate(Left, 0, 2, B));
            d.gates.Add(Gate(Right, 0, 2, B));
            d.gates.Add(Gate(Down, 2, 2, Y));
            d.gates.Add(Gate(Up, 2, 2, Y));
            d.gates.Add(Gate(Right, 2, 2, G));
            d.gates.Add(Gate(Left, 2, 2, G));
            d.gates.Add(Gate(Up, 4, 2, P));
            d.gates.Add(Shutter(Down, 4, 2, P, false));
            d.gates.Add(Shutter(Left, 4, 2, O, true));
            d.gates.Add(Gate(Down, 6, 2, C));
            d.parts.Add(Part(PartType.Hull, 0, O, 3, 0));
            d.parts.Add(Part(PartType.Hull, 1, C, 3, 0));
            d.parts.Add(Part(PartType.Periscope, 0, P, 3, 0));
            d.parts.Add(Part(PartType.Porthole, 0, G, 3, 1));
            d.parts.Add(Part(PartType.Porthole, 1, Y, 3, 1));
            d.parts.Add(Part(PartType.Propeller, 0, R, 3, 1));
            d.parts.Add(Part(PartType.Ballast, 0, B, 3, 2));
            d.parts.Add(Part(PartType.Ballast, 1, Y, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 0, C, 3, 3));
            d.parts.Add(Part(PartType.Tnt, 1, P, 2, 3));
            ResolveHidden(d, false);
            d.solution = new int[] { 134545411, 134874884, 394245, 264454, 134873095, 134742537, 132622, 134415119, 459781, 201721356, 83887628, 134546182, 525317, 134612235, 83887371, 201852677, 67372304, 201656338, 67109386, 201328138, 83887626, 134283789, 83887118, 83886605, 83886863, 201917459, 67175443, 17498633, 151060499, 201786626, 67306754, 17433094, 458755, 327688, 201655816, 67371011, 134742021, 67569412, 201787652, 67176708, 150994948, 151257091, 17433602, 201982727, 17432581, 67306247, 218237447, 83887888, 83887624, 329746, 151322642, 262417, 201589524, 218303249, 330516, 134545684, 17498388 };
            return d;
        }
    }
}
