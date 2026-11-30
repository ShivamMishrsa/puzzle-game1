using ColorGateBlast;

namespace ColorGateBlast.EditorTools
{
    /// <summary>Twin Locks (Brass Submarine): EXTREME++. Two key-lock gates with padlocks, coupled screws on three plates, two repulsors and two polarity coils - the keys must be freed in exactly the right order.</summary>
    public sealed class Level143 : LevelBase
    {
        public static LevelDefinition Build()
        {
            LevelDefinition d = Make(143, "Twin Locks", 12, 12, 52, 3, LevelTier.Normal, "Extreme++! Two padlocks, keys, coupled bolts, repulsors and coils.");
            d.tip = "Try sending out Red first, then Orange, then Blue. The Green block carries the key for the padlocked Yellow gate; the Blue block carries the key for the padlocked Purple gate. Brass screws pin the Hull (Red + Blue) and the Porthole (Purple + Orange): unscrew them with turrets of those colours first.";
            d.polarities.Add(Polarity(5, 5, true));
            d.polarities.Add(Polarity(2, 9, false));
            d.repulsors.Add(Repulsor(8, 3));
            d.placements.Add(Scrap(1, 2, 3, 2));
            d.placements.Add(Scrap(2, 1, 8, 6));
            d.placements.Add(Scrap(1, 1, 6, 9));
            d.placements.Add(Rect(G, 2, 2, 1, 9));
            d.placements.Add(Rect(Y, 2, 2, 9, 3));
            d.placements.Add(Rect(P, 2, 2, 8, 9));
            d.placements.Add(Rect(O, 2, 2, 6, 3));
            d.placements.Add(Rect(O, 2, 2, 7, 7));
            d.placements.Add(Rect(C, 2, 2, 10, 1));
            d.placements.Add(Rect(C, 2, 2, 1, 1));
            d.placements.Add(Rect(R, 2, 2, 1, 4));
            d.placements.Add(Rect(B, 2, 2, 3, 9));
            d.placements.Add(Rect(P, 2, 1, 3, 8));
            d.placements.Add(Rect(R, 2, 1, 4, 1));
            d.placements.Add(Rect(Y, 1, 2, 8, 1));
            d.placements.Add(Rect(O, 1, 1, 6, 10));
            d.placements.Add(Key(Rect(B, 1, 1, 10, 11), 0));
            d.placements.Add(Key(Rect(G, 1, 1, 7, 0), 1));
            d.placements.Add(Rect(B, 1, 1, 3, 6));
            d.placements.Add(Rect(Y, 1, 1, 11, 6));
            d.gates.Add(Gate(Up, 0, 2, R));
            d.gates.Add(Gate(Down, 0, 2, R));
            d.gates.Add(Gate(Left, 0, 2, B));
            d.gates.Add(Gate(Right, 0, 2, B));
            d.gates.Add(Gate(Down, 2, 2, Y));
            d.gates.Add(Padlock(Gate(Up, 2, 2, Y), 1));
            d.gates.Add(Gate(Right, 2, 2, G));
            d.gates.Add(Gate(Left, 2, 2, G));
            d.gates.Add(Padlock(Gate(Up, 4, 2, P), 0));
            d.gates.Add(Gate(Down, 4, 2, P));
            d.gates.Add(Gate(Left, 4, 2, O));
            d.gates.Add(Gate(Down, 6, 2, C));
            d.parts.Add(Screws(Part(PartType.Hull, 0, O, 3, 0), R, B));
            d.parts.Add(Part(PartType.Hull, 1, C, 3, 0));
            d.parts.Add(Part(PartType.Periscope, 0, Y, 3, 0));
            d.parts.Add(Screws(Part(PartType.Porthole, 0, G, 3, 1), P, O));
            d.parts.Add(Part(PartType.Porthole, 1, P, 3, 1));
            d.parts.Add(Part(PartType.Propeller, 0, R, 3, 1));
            d.parts.Add(Part(PartType.Ballast, 0, B, 3, 2));
            d.parts.Add(Part(PartType.Ballast, 1, O, 3, 2));
            d.parts.Add(Part(PartType.Tnt, 0, C, 3, 3));
            d.parts.Add(Part(PartType.Tnt, 1, Y, 2, 3));
            ResolveHidden(d, false);
            d.solution = new int[] { 264452, 657413, 263686, 134678023, 67109129, 134479882, 201917451, 201851916, 198670, 134284808, 201983759, 134611474, 461587, 134480646, 67372551, 134677267, 201327113, 83886090, 151257094, 151257095, 67438351, 151322639, 134480654, 134481924, 67176976, 218172176, 263688, 132881, 218237713, 17498899, 17433358, 83887624, 134480644, 328717, 201328137, 83887625, 134807555, 67239939, 151126019, 134808075, 134874117, 17433605, 17499148, 134611218, 67174674, 151060498, 134807563, 17433092, 67108875, 150994955, 134545421, 17498125 };
            return d;
        }
    }
}
