using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Frozen Carriage (Tourbillon): ice, mystery crates, 4-colour prism blocks and a clockwork carriage row all at once - plus the rose-gold bezel, sapphire crystal and chronograph pushers.</summary>
    public sealed class Level94 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(94, "Frozen Carriage", 9, 9, 30, 4, LevelTier.Normal, "Ice, crates, shifting prisms and a carriage - thaw them in order!");
            d.tip = "Try sending out Yellow first, then Cyan, then Orange. At the start only Orange, Cyan, Yellow and Green turrets have a target - everything else is hidden or pinned. A prism cycles Cyan > Purple > Red > Orange on every exit - leave it until its colour fits a gate you can reach.";
            d.carriages.Add(Carriage(3, 1));
            d.placements.Add(Scrap(1, 1, 2, 5));
            d.placements.Add(Scrap(1, 1, 6, 3));
            d.placements.Add(Scrap(1, 1, 5, 6));
            d.placements.Add(Rect(O, 2, 2, 5, 1));
            d.placements.Add(Rect(G, 2, 2, 1, 2));
            d.placements.Add(Rect(C, 2, 2, 3, 4));
            d.placements.Add(Rect(P, 1, 2, 5, 7));
            d.placements.Add(Rect(B, 1, 2, 3, 1));
            d.placements.Add(Rect(Y, 2, 1, 2, 8));
            d.placements.Add(Rect(R, 2, 1, 1, 7));
            d.placements.Add(Rect(P, 1, 1, 2, 6));
            d.placements.Add(Rect(C, 1, 1, 7, 4));
            d.placements.Add(Rect(O, 1, 1, 0, 5));
            d.placements.Add(Crate(Rect(B, 1, 1, 1, 1)));
            d.placements.Add(Prism(Ice(Rect(C, 1, 1, 1, 0), 2), C, P, R, O));
            d.placements.Add(Crate(Rect(Y, 1, 1, 3, 6)));
            d.placements.Add(Prism(Ice(Rect(O, 1, 1, 0, 1), 2), O, C, P, R));
            d.placements.Add(Rect(R, 1, 1, 2, 1));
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
            d.parts.Add(Part(PartType.Bezel, 0, O, 3, 0));
            d.parts.Add(Part(PartType.Bezel, 1, C, 3, 0));
            d.parts.Add(Part(PartType.Crystal, 0, Y, 3, 0));
            d.parts.Add(Part(PartType.Pusher, 0, G, 2, 0));
            d.parts.Add(Part(PartType.Bridge, 0, P, 3, 1));
            d.parts.Add(Part(PartType.Bridge, 1, R, 3, 1));
            d.parts.Add(Part(PartType.TourbillonCage, 0, B, 3, 1));
            d.parts.Add(Part(PartType.MainBarrel, 0, O, 3, 2));
            d.parts.Add(Part(PartType.Rotor, 0, C, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 0, G, 2, 3));
            ResolveHidden(d, false);
            d.solution = new int[] { 67109639, 17302024, 134676489, 83887883, 151322636, 17237254, 201590533, 67176197, 67240719, 151126020, 201720842, 17302287, 134284291, 134284805, 17302538, 83887621, 132099, 134348803, 262147, 151257091, 218105863, 17301513, 131601, 218171405, 134349073, 67174673, 17301777, 201393680, 83887632, 17301774 };
            return d;
        }
    }
}
