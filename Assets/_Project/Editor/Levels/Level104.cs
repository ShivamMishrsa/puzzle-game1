using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Portal Pass (Clock Tower): a portal pair, a clockwork-piercing gate and a shutter gate. One polarity coil decides which block gets pulled through the wormhole.</summary>
    public sealed class Level104 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(104, "Portal Pass", 10, 10, 25, 4, LevelTier.Normal, "Portal in, pierce the gate, mind the shutter - and the coil!");
            d.tip = "Try sending out Cyan first, then Orange, then Purple. At the start only Cyan, Orange and Red turrets have a target - everything else is hidden or pinned. Shutter gates (Yellow) start closed and flip on every exit. Coils start PULL and flip on every exit.";
            d.polarities.Add(Polarity(4, 5, true));
            d.portals.Add(Pad(0, 1, 8, 8, 1));
            d.placements.Add(Scrap(1, 1, 5, 3));
            d.placements.Add(Scrap(1, 2, 2, 4));
            d.placements.Add(Scrap(2, 1, 6, 7));
            d.placements.Add(Rect(P, 2, 2, 5, 1));
            d.placements.Add(Rect(G, 2, 2, 0, 6));
            d.placements.Add(Rect(O, 2, 2, 0, 8));
            d.placements.Add(Rect(C, 2, 2, 7, 2));
            d.placements.Add(Rect(C, 2, 2, 4, 5));
            d.placements.Add(Rect(B, 2, 2, 1, 0));
            d.placements.Add(Rect(Y, 2, 2, 2, 8));
            d.placements.Add(Rect(R, 2, 2, 0, 2));
            d.placements.Add(Rect(R, 2, 1, 7, 4));
            d.placements.Add(Rect(O, 1, 2, 1, 4));
            d.placements.Add(Rect(Y, 1, 1, 3, 7));
            d.placements.Add(Rect(O, 1, 1, 6, 4));
            d.placements.Add(Rect(G, 1, 1, 2, 3));
            d.placements.Add(Rect(R, 1, 1, 2, 6));
            d.gates.Add(Gate(Up, 0, 2, R));
            d.gates.Add(Gate(Down, 0, 2, R));
            d.gates.Add(Gate(Left, 0, 2, B));
            d.gates.Add(Gate(Right, 0, 2, B));
            d.gates.Add(Gate(Down, 2, 2, Y));
            d.gates.Add(Shutter(Up, 2, 2, Y, false));
            d.gates.Add(Gate(Right, 2, 2, G));
            d.gates.Add(Gate(Left, 2, 2, G));
            d.gates.Add(Gate(Up, 4, 2, P));
            d.gates.Add(Gate(Down, 4, 2, P));
            d.gates.Add(Piercing(Gate(Left, 4, 2, O)));
            d.gates.Add(Gate(Down, 6, 2, C));
            d.parts.Add(Part(PartType.Hood, 0, C, 4, 0));
            d.parts.Add(Part(PartType.Hood, 1, O, 3, 0));
            d.parts.Add(Part(PartType.ClockDoor, 0, R, 4, 0));
            d.parts.Add(Part(PartType.Dial, 0, Y, 4, 1));
            d.parts.Add(Part(PartType.Pendulum, 0, G, 4, 1));
            d.parts.Add(Part(PartType.Weight, 0, P, 3, 2));
            d.parts.Add(Part(PartType.Weight, 1, B, 3, 2));
            d.parts.Add(Part(PartType.Chime, 0, C, 3, 2));
            d.parts.Add(Part(PartType.Chime, 1, O, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 0, R, 2, 3));
            ResolveHidden(d, false);
            d.solution = new int[] { 134284291, 134350342, 83887622, 201655559, 67241739, 184811532, 201590798, 83887107, 150994952, 83886090, 67239940, 67371013, 134611216, 151126020, 184811525, 17302025, 134348811, 83887623, 83886091, 83886861, 151191567, 83886352, 67633422, 67436814, 184877070 };
            return d;
        }
    }
}
