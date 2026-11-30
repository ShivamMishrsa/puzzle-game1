using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Kraken Cadenza (Brass Submarine): EXTREME++. Three prisms, welded pairs, three polarity coils, a key-lock and two ratchets on a 12x12 tray.</summary>
    public sealed class Level149 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(149, "Kraken Cadenza", 12, 12, 55, 3, LevelTier.Normal, "Prisms, welded pairs, coils, a lock and ratchets.");
            d.tip = "Try sending out Red first, then Blue, then Red. The Blue block carries the key for the padlocked Purple gate. At the start only Cyan, Orange and Yellow turrets have a target - everything else is hidden or pinned. Welded pairs: Yellow+Green - both halves need room to move.";
            d.turnstiles.Add(Turnstile(5, 4, Right));
            d.turnstiles.Add(Turnstile(7, 8, Down));
            d.polarities.Add(Polarity(3, 5, true));
            d.polarities.Add(Polarity(8, 5, false));
            d.polarities.Add(Polarity(5, 9, true));
            d.placements.Add(Scrap(1, 2, 3, 2));
            d.placements.Add(Scrap(1, 1, 8, 8));
            d.placements.Add(Rect(R, 2, 2, 10, 3));
            d.placements.Add(Rect(R, 2, 2, 9, 7));
            d.placements.Add(Rect(P, 2, 2, 1, 10));
            d.placements.Add(Rect(G, 2, 2, 3, 5));
            d.placements.Add(Rect(Y, 2, 2, 1, 6));
            d.placements.Add(Rect(O, 2, 2, 6, 4));
            d.placements.Add(Rect(C, 2, 2, 1, 2));
            d.placements.Add(Rect(B, 2, 2, 10, 10));
            d.placements.Add(Rect(O, 2, 1, 8, 11));
            d.placements.Add(Rect(C, 1, 2, 4, 10));
            d.placements.Add(Rect(C, 1, 1, 3, 9));
            d.placements.Add(Link(Rect(Y, 1, 1, 5, 9), 1));
            d.placements.Add(Prism(Rect(P, 1, 1, 5, 10), P, R, O, C));
            d.placements.Add(Prism(Rect(C, 1, 1, 9, 10), C, P, R, O));
            d.placements.Add(Prism(Rect(O, 1, 1, 0, 6), O, C, P, R));
            d.placements.Add(Key(Rect(B, 1, 1, 3, 11), 0));
            d.placements.Add(Link(Rect(G, 1, 1, 5, 7), 1));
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
            d.parts.Add(Part(PartType.Hull, 0, C, 3, 0));
            d.parts.Add(Part(PartType.Hull, 1, O, 3, 0));
            d.parts.Add(Part(PartType.Periscope, 0, Y, 3, 0));
            d.parts.Add(Part(PartType.Porthole, 0, G, 3, 1));
            d.parts.Add(Part(PartType.Porthole, 1, R, 3, 1));
            d.parts.Add(Part(PartType.Propeller, 0, P, 3, 1));
            d.parts.Add(Part(PartType.Ballast, 0, B, 3, 2));
            d.parts.Add(Part(PartType.Ballast, 1, C, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 0, R, 3, 3));
            d.parts.Add(Part(PartType.Tnt, 1, O, 2, 3));
            ResolveHidden(d, false);
            d.solution = new int[] { 330242, 329223, 262408, 134940170, 201918221, 67438349, 201918220, 134874895, 67111426, 134217730, 67504387, 83886082, 67111171, 134217731, 83886083, 67111433, 150994953, 17498128, 67698948, 134938641, 67174417, 151060497, 393989, 134546183, 67371783, 201786373, 201721861, 67241989, 201720326, 67634187, 201852427, 83887627, 722190, 201917188, 17433094, 134546957, 83887884, 393480, 151257095, 218237445, 201721352, 134938894, 17433604, 134546701, 83887624, 83887887, 67438090, 17498382, 134546445, 394253, 134611469, 151322634, 17498637, 67306002, 151191570 };
            return d;
        }
    }
}
