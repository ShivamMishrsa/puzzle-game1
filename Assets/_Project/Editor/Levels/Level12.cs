using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Double Thaw & Merge: two iced red bars thaw one after the other and exit back-to-back into a Red Mega-Turret.</summary>
    public sealed class Level12 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(12, "Double Thaw & Merge", 7, 7, 18, 5, LevelTier.Normal, "Thaw both red bars in turn, then send them out back-to-back to merge into a laser!");
            d.tip = "Thaw both red bars in turn, then send them out back-to-back to merge into a laser! Try sending out Blue first, then Red, then Yellow. Frozen: Red, Red. A neighbour leaving frees them.";
            d.placements.Add(Rect(Y, 1, 2, 5, 0));
            d.placements.Add(Rect(R, 1, 2, 3, 1));
            d.placements.Add(Rect(B, 2, 1, 4, 4));
            d.placements.Add(Rect(B, 2, 1, 5, 2));
            d.placements.Add(Ice(Rect(R, 1, 2, 3, 4), 1));
            d.placements.Add(Rect(R, 2, 1, 3, 6));
            d.placements.Add(Ice(Rect(R, 1, 2, 0, 5), 1));
            d.placements.Add(Rect(Y, 1, 1, 2, 1));
            d.placements.Add(Rect(Y, 1, 1, 5, 5));
            d.placements.Add(Rect(B, 1, 1, 1, 6));
            d.gates.Add(Gate(Left, 3, 1, Y));
            d.gates.Add(Gate(Down, 0, 3, Y));
            d.gates.Add(Gate(Up, 2, 2, R));
            d.gates.Add(Gate(Right, 0, 3, B));
            d.gates.Add(Gate(Up, 4, 2, B));
            d.parts.Add(Part(PartType.Door, 0, R, 4, 0));
            d.parts.Add(Part(PartType.Casing, 0, B, 3, 0));
            d.parts.Add(Part(PartType.Casing, 1, Y, 2, 0));
            ResolveHidden(d, false);
            d.solution = new int[] { 218236163, 134611461, 17170949, 17105668, 17105665, 83886599, 134218240, 83886592, 134545672, 83886344, 67240201, 17171458, 201654790, 17105414, 218236425 };
            return d;
        }
    }
}
