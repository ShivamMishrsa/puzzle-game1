using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Welded Torpedo (Brass Submarine): EXTREME++. Three welded pairs, a clockwork-piercing gate and two shutter gates, with two polarity coils and a repulsor choosing who gets pulled through.</summary>
    public sealed class Level144 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(144, "Welded Torpedo", 12, 12, 62, 3, LevelTier.Normal, "Extreme++! Welded pairs, a piercing gate and shutters - plan who leaves first.");
            d.tip = "Try sending out Purple first, then Cyan, then Purple. At the start only Cyan, Orange and Red turrets have a target - everything else is hidden or pinned. Welded pairs: Cyan+Orange, Red+Purple, Yellow+Green - both halves need room to move. Only 3 track slots: do not park more turrets than that.";
            d.polarities.Add(Polarity(5, 6, true));
            d.polarities.Add(Polarity(3, 3, false));
            d.repulsors.Add(Repulsor(4, 4));
            d.placements.Add(Scrap(1, 1, 5, 3));
            d.placements.Add(Scrap(1, 2, 3, 5));
            d.placements.Add(Scrap(2, 1, 7, 7));
            d.placements.Add(Rect(G, 2, 2, 6, 10));
            d.placements.Add(Rect(Y, 2, 2, 7, 4));
            d.placements.Add(Rect(C, 2, 2, 7, 8));
            d.placements.Add(Rect(C, 2, 2, 2, 2));
            d.placements.Add(Rect(O, 2, 2, 4, 10));
            d.placements.Add(Rect(P, 2, 2, 0, 3));
            d.placements.Add(Rect(R, 2, 2, 1, 6));
            d.placements.Add(Rect(B, 2, 2, 9, 9));
            d.placements.Add(Rect(O, 2, 1, 4, 0));
            d.placements.Add(Rect(B, 1, 2, 5, 8));
            d.placements.Add(Rect(R, 2, 1, 9, 5));
            d.placements.Add(Link(Rect(C, 1, 1, 11, 4), 1));
            d.placements.Add(Link(Rect(O, 1, 1, 10, 3), 1));
            d.placements.Add(Rect(O, 1, 1, 9, 7));
            d.placements.Add(Rect(P, 1, 1, 11, 2));
            d.placements.Add(Link(Rect(R, 1, 1, 1, 8), 3));
            d.placements.Add(Rect(R, 1, 1, 4, 8));
            d.placements.Add(Link(Rect(P, 1, 1, 0, 9), 3));
            d.placements.Add(Link(Rect(Y, 1, 1, 7, 3), 2));
            d.placements.Add(Link(Rect(G, 1, 1, 7, 2), 2));
            d.gates.Add(Gate(Up, 0, 2, R));
            d.gates.Add(Gate(Down, 0, 2, R));
            d.gates.Add(Gate(Left, 0, 2, B));
            d.gates.Add(Gate(Right, 0, 2, B));
            d.gates.Add(Gate(Down, 2, 2, Y));
            d.gates.Add(Shutter(Up, 2, 2, Y, false));
            d.gates.Add(Shutter(Right, 2, 2, G, true));
            d.gates.Add(Gate(Left, 2, 2, G));
            d.gates.Add(Gate(Up, 4, 2, P));
            d.gates.Add(Gate(Down, 4, 2, P));
            d.gates.Add(Piercing(Gate(Left, 4, 2, O)));
            d.gates.Add(Gate(Down, 6, 2, C));
            d.parts.Add(Part(PartType.Hull, 0, C, 4, 0));
            d.parts.Add(Part(PartType.Hull, 1, O, 3, 0));
            d.parts.Add(Part(PartType.Periscope, 0, R, 3, 0));
            d.parts.Add(Part(PartType.Porthole, 0, Y, 3, 1));
            d.parts.Add(Part(PartType.Porthole, 1, G, 3, 1));
            d.parts.Add(Part(PartType.Propeller, 0, P, 4, 1));
            d.parts.Add(Part(PartType.Ballast, 0, B, 4, 2));
            d.parts.Add(Part(PartType.Ballast, 1, C, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 0, R, 3, 3));
            d.parts.Add(Part(PartType.Tnt, 1, O, 3, 3));
            ResolveHidden(d, false);
            d.solution = new int[] { 67174918, 134873351, 67174408, 67305737, 201328139, 67372300, 134743301, 67373325, 329476, 263957, 134350097, 83887377, 132619, 201328134, 83887622, 201393160, 83887112, 83886089, 83886354, 67371271, 134873347, 184811527, 67240195, 151126019, 134742291, 17498387, 201327636, 17499156, 134742277, 67109125, 201328133, 83887621, 134807818, 67109130, 150994954, 201656836, 526852, 134742532, 17433092, 134349579, 262923, 184811531, 67110412, 67438864, 134546704, 150994956, 184811536, 67241749, 134349589, 134479885, 592654, 134808078, 67502606, 184877071, 83886093, 458766, 201786894, 262933, 17498645, 83887630, 67306006, 151191574 };
            return d;
        }
    }
}
