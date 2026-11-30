using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Depth Charge (Brass Submarine): EXTREME++. Three polarity coils, two repulsors and three ratchets bend every route while coupled screws chain the hull and the propeller on a 12x12 tray.</summary>
    public sealed class Level141 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(141, "Depth Charge", 12, 12, 57, 3, LevelTier.Normal, "Extreme++! Coils, repulsors, ratchets and chained bolts - use the hint.");
            d.tip = "Try sending out Yellow first, then Orange, then Blue. Brass screws pin the Hull (Red + Blue + Yellow) and the Propeller (Purple + Cyan): unscrew them with turrets of those colours first. At the start only Cyan and Yellow turrets have a target - everything else is hidden or pinned.";
            d.turnstiles.Add(Turnstile(2, 6, Up));
            d.turnstiles.Add(Turnstile(9, 8, Left));
            d.turnstiles.Add(Turnstile(4, 2, Right));
            d.polarities.Add(Polarity(3, 4, true));
            d.polarities.Add(Polarity(7, 6, false));
            d.polarities.Add(Polarity(5, 9, true));
            d.repulsors.Add(Repulsor(5, 5));
            d.repulsors.Add(Repulsor(9, 3));
            d.placements.Add(Scrap(1, 1, 1, 1));
            d.placements.Add(Scrap(1, 1, 10, 10));
            d.placements.Add(Scrap(1, 2, 10, 3));
            d.placements.Add(Rect(P, 2, 2, 7, 0));
            d.placements.Add(Rect(G, 2, 2, 0, 3));
            d.placements.Add(Rect(Y, 2, 2, 7, 2));
            d.placements.Add(Rect(O, 2, 2, 2, 10));
            d.placements.Add(Rect(C, 2, 2, 3, 8));
            d.placements.Add(Rect(C, 2, 2, 5, 1));
            d.placements.Add(Rect(O, 2, 2, 0, 5));
            d.placements.Add(Rect(B, 2, 2, 1, 8));
            d.placements.Add(Rect(R, 2, 2, 3, 2));
            d.placements.Add(Rect(Y, 2, 2, 2, 6));
            d.placements.Add(Rect(P, 2, 1, 8, 4));
            d.placements.Add(Rect(R, 2, 1, 1, 2));
            d.placements.Add(Rect(B, 1, 2, 5, 5));
            d.placements.Add(Rect(B, 1, 1, 10, 11));
            d.placements.Add(Rect(Y, 1, 1, 4, 10));
            d.placements.Add(Rect(C, 1, 1, 8, 7));
            d.placements.Add(Rect(G, 1, 1, 5, 7));
            d.placements.Add(Rect(R, 1, 1, 11, 1));
            d.placements.Add(Rect(O, 1, 1, 5, 3));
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
            d.parts.Add(Screws(Part(PartType.Hull, 0, O, 4, 0), R, B, Y));
            d.parts.Add(Part(PartType.Hull, 1, C, 3, 0));
            d.parts.Add(Part(PartType.Periscope, 0, Y, 3, 0));
            d.parts.Add(Part(PartType.Porthole, 0, G, 3, 1));
            d.parts.Add(Part(PartType.Porthole, 1, P, 3, 1));
            d.parts.Add(Screws(Part(PartType.Propeller, 0, R, 4, 1), P, C));
            d.parts.Add(Part(PartType.Ballast, 0, B, 4, 2));
            d.parts.Add(Part(PartType.Ballast, 1, O, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 0, C, 3, 3));
            d.parts.Add(Part(PartType.Tnt, 1, Y, 3, 3));
            ResolveHidden(d, false);
            d.solution = new int[] { 134873094, 134742026, 134348814, 134940688, 134873873, 17498897, 67504146, 330516, 67109643, 201523716, 67371017, 151257097, 67437068, 134480909, 198405, 67504144, 67242256, 218172176, 590599, 201917703, 17433100, 201982726, 67437318, 151257094, 723732, 134938900, 17498388, 201328643, 201393672, 83887624, 134218251, 134218755, 83887107, 134676755, 67305747, 151191571, 262158, 151126020, 134415125, 327694, 151257109, 655883, 134873099, 17432587, 67110405, 134218245, 17433093, 83887890, 83887623, 201852426, 67110666, 218106378, 17498126, 134546447, 17499149, 67109647, 218106639 };
            return d;
        }
    }
}
