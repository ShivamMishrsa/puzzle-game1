using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Pressure Valve (Brass Submarine): EXTREME++. Three ice-sealed 4-colour prisms, three mystery crates, two clockwork carriage rows and three polarity coils - one wrong thaw ruins the route.</summary>
    public sealed class Level142 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(142, "Pressure Valve", 12, 12, 49, 3, LevelTier.Normal, "Extreme++! Ice, crates, prisms and two carriages - the order is everything.");
            d.tip = "Try sending out Orange first, then Cyan, then Yellow. At the start only Orange, Cyan and Yellow turrets have a target - everything else is hidden or pinned. A prism cycles Cyan > Purple > Red > Orange on every exit - leave it until its colour fits a gate you can reach.";
            d.carriages.Add(Carriage(3, 1));
            d.polarities.Add(Polarity(5, 5, true));
            d.polarities.Add(Polarity(9, 8, false));
            d.placements.Add(Scrap(1, 1, 2, 7));
            d.placements.Add(Scrap(1, 1, 9, 4));
            d.placements.Add(Rect(Y, 2, 2, 4, 3));
            d.placements.Add(Rect(B, 2, 2, 1, 3));
            d.placements.Add(Rect(P, 2, 2, 7, 6));
            d.placements.Add(Rect(O, 2, 2, 0, 0));
            d.placements.Add(Rect(C, 2, 2, 4, 7));
            d.placements.Add(Rect(G, 2, 2, 10, 8));
            d.placements.Add(Rect(R, 2, 2, 7, 0));
            d.placements.Add(Rect(O, 1, 2, 0, 3));
            d.placements.Add(Rect(C, 2, 1, 5, 5));
            d.placements.Add(Rect(Y, 2, 1, 7, 8));
            d.placements.Add(Rect(O, 1, 1, 2, 8));
            d.placements.Add(Rect(C, 1, 1, 3, 5));
            d.placements.Add(Rect(P, 1, 1, 1, 8));
            d.placements.Add(Rect(R, 1, 1, 11, 0));
            d.placements.Add(Crate(Rect(B, 1, 1, 2, 1)));
            d.placements.Add(Prism(Ice(Rect(C, 1, 1, 3, 3), 2), C, P, R, O));
            d.placements.Add(Rect(G, 1, 1, 7, 10));
            d.placements.Add(Prism(Ice(Rect(O, 1, 1, 11, 2), 2), O, C, P, R));
            d.placements.Add(Rect(Y, 1, 1, 9, 8));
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
            d.parts.Add(Part(PartType.Hull, 0, O, 3, 0));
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
            d.solution = new int[] { 262153, 151257097, 201851660, 394506, 201655565, 67437324, 151322636, 83887629, 590854, 134742539, 17498635, 134742804, 17498900, 201851918, 460548, 67307282, 201917958, 201721354, 17499150, 134677508, 17433604, 134218760, 83887626, 83887622, 218303250, 263170, 134545922, 525320, 134742024, 17432584, 65541, 134217999, 67109392, 83886351, 150994960, 201393669, 263685, 67109123, 201329155, 150994947, 134349843, 197651, 17499155, 67242503, 134349831, 218237447, 83886594, 17499409, 151257093 };
            return d;
        }
    }
}
