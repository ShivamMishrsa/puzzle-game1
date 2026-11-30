using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Exposed Reactor (Brass Submarine): EXTREME++. The hull plates and periscope are already gone - the portholes, propeller, ballast tanks and twin dynamite stand exposed behind chained coupled screws, ratchets and three polarity coils.</summary>
    public sealed class Level146 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(146, "Exposed Reactor", 12, 12, 66, 3, LevelTier.Normal, "No hull - but triple-chained bolts, ratchets and coils.");
            d.tip = "Try sending out Purple first, then Orange, then Red. Brass screws pin the Porthole (Red + Blue + Yellow) and the Porthole (Green + Purple): unscrew them with turrets of those colours first. At the start only Yellow turrets have a target - everything else is hidden or pinned.";
            d.turnstiles.Add(Turnstile(2, 6, Up));
            d.turnstiles.Add(Turnstile(6, 3, Right));
            d.turnstiles.Add(Turnstile(9, 5, Left));
            d.polarities.Add(Polarity(3, 3, true));
            d.polarities.Add(Polarity(8, 8, false));
            d.polarities.Add(Polarity(4, 9, true));
            d.placements.Add(Scrap(1, 1, 5, 5));
            d.placements.Add(Scrap(1, 2, 1, 9));
            d.placements.Add(Scrap(2, 1, 9, 2));
            d.placements.Add(Rect(G, 2, 2, 8, 3));
            d.placements.Add(Rect(Y, 2, 2, 10, 6));
            d.placements.Add(Rect(P, 2, 2, 5, 2));
            d.placements.Add(Rect(O, 2, 2, 0, 3));
            d.placements.Add(Rect(C, 2, 2, 4, 9));
            d.placements.Add(Rect(Y, 2, 2, 2, 8));
            d.placements.Add(Rect(R, 2, 2, 3, 6));
            d.placements.Add(Rect(R, 2, 2, 10, 8));
            d.placements.Add(Rect(B, 2, 2, 9, 10));
            d.placements.Add(Rect(P, 2, 1, 8, 5));
            d.placements.Add(Rect(O, 1, 2, 8, 8));
            d.placements.Add(Rect(B, 2, 1, 5, 11));
            d.placements.Add(Rect(G, 1, 2, 6, 7));
            d.placements.Add(Rect(C, 2, 1, 1, 7));
            d.placements.Add(Rect(C, 1, 1, 1, 6));
            d.placements.Add(Rect(O, 1, 1, 5, 6));
            d.placements.Add(Rect(B, 1, 1, 6, 9));
            d.placements.Add(Rect(G, 1, 1, 2, 11));
            d.placements.Add(Rect(P, 1, 1, 6, 0));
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
            d.parts.Add(Screws(Part(PartType.Porthole, 0, C, 4, 0), R, B, Y));
            d.parts.Add(Screws(Part(PartType.Porthole, 1, O, 4, 0), G, P));
            d.parts.Add(Part(PartType.Propeller, 0, Y, 4, 0));
            d.parts.Add(Part(PartType.Ballast, 0, R, 4, 1));
            d.parts.Add(Part(PartType.Ballast, 1, G, 3, 1));
            d.parts.Add(Part(PartType.Tnt, 0, P, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 1, B, 3, 2));
            ResolveHidden(d, false);
            d.solution = new int[] { 134416131, 67176195, 262150, 67371785, 134874891, 395276, 134939406, 134677519, 134676496, 134611986, 67437586, 134611980, 201918227, 134938644, 134219029, 83887381, 151257094, 134414345, 151322642, 83886089, 67371281, 201590545, 67239952, 67305492, 151191572, 67110659, 134218755, 83887889, 67176211, 218172179, 67439108, 67570186, 134547204, 67176196, 134349317, 132099, 67109381, 201327621, 83887109, 67110660, 134218244, 83886596, 67110925, 134218765, 67110667, 201918215, 263181, 151257101, 150994955, 67110663, 134219271, 83887623, 202049294, 17433096, 67176206, 151060494, 134677263, 17499148, 67108880, 151126019, 67306255, 201328144, 134676490, 83886090, 151126031, 83887632 };
            return d;
        }
    }
}
