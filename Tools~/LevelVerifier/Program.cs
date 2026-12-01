using System;
using System.Collections.Generic;
using System.Diagnostics;
using ColorGateBlast;
using ColorGateBlast.EditorTools;

class Program
{
    static string C(BlockColor c) { return c == BlockColor.Red ? "R" : c == BlockColor.Blue ? "B" : c == BlockColor.Yellow ? "Y" : c == BlockColor.Green ? "G" : c == BlockColor.Purple ? "P" : c == BlockColor.Orange ? "O" : c == BlockColor.Cyan ? "C" : "X"; }

    static string Fmt(Placement p)
    {
        string s;
        if (p.locked) s = "Scrap(" + p.width + ", " + p.height + ", " + p.x + ", " + p.y + ")";
        else if (p.shape == BlockShape.L) s = "Ell(" + C(p.color) + ", " + p.rotation + ", " + p.x + ", " + p.y + ")";
        else s = "Rect(" + C(p.color) + ", " + p.width + ", " + p.height + ", " + p.x + ", " + p.y + ")";
        if (p.arrow == MoveAxis.Horizontal) s = "Arrow(" + s + ", Horizontal)";
        if (p.arrow == MoveAxis.Vertical) s = "Arrow(" + s + ", Vertical)";
        if (p.iceLayer > 0) s = "Ice(" + s + ", " + p.iceLayer + ")";
        if (p.hasInner && p.innerHasKey) s = "PeeledKey(" + s + ", " + C(p.innerColor) + ", " + p.lockId + ")";
        else if (p.hasInner) s = "Peeled(" + s + ", " + C(p.innerColor) + ")";
        if (p.hasBrassKey) s = "Key(" + s + ", " + p.lockId + ")";
        if (p.cycle != null && p.cycle.Length > 1)
        {
            string cs = "";
            foreach (BlockColor c in p.cycle) cs += ", " + C(c);
            s = "Prism(" + s + cs + ")";
        }
        if (p.linkGroup != 0) s = "Link(" + s + ", " + p.linkGroup + ")";
        if (p.crate) s = "Crate(" + s + ")";
        return s;
    }

    static LevelDefinition WithPlacements(LevelDefinition t, List<Placement> placed)
    {
        LevelDefinition d = new LevelDefinition();
        d.levelID = t.levelID; d.gridSize = t.gridSize; d.moveLimit = t.moveLimit; d.maxTrackSlots = t.maxTrackSlots;
        d.targetHpScale = t.targetHpScale; d.monument = t.monument; d.placements = placed; d.gates = t.gates; d.parts = t.parts; d.portals = t.portals; d.magnets = t.magnets; d.carriages = t.carriages; d.turnstiles = t.turnstiles; d.repulsors = t.repulsors; d.polarities = t.polarities; d.megaPierces = t.megaPierces; d.timeLimit = t.timeLimit; d.targetHpScale = t.targetHpScale;
        return d;
    }

    static void Verify(int from, int to)
    {
        LevelSolver.HeuristicWeight = double.Parse(Environment.GetEnvironmentVariable("W") ?? "0");
        int bad = 0;
        foreach (LevelDefinition d in LevelLibrary.Range(from, to))
        {
            string err = d.Validate();
            if (err != null) { Console.WriteLine("L" + d.levelID + " INVALID: " + err); bad++; continue; }
            Stopwatch sw = Stopwatch.StartNew();
            LevelSolver.SolveResult free = LevelSolver.Solve(d, 30000, 300000);
            LevelSolver.SolveResult within = LevelSolver.SolveWithin(d, 30000, 300000, d.moveLimit);
            if (!within.solved) within = LevelSolver.SolveWithin(d, 200000, 1500000, d.moveLimit);
            int movable = 0;
            foreach (Placement p in d.placements) if (!p.locked && p.color != BlockColor.Gray) movable++;
            string status = within.solved ? "OK" : "FAIL";
            if (!within.solved) bad++;
            Console.WriteLine("L" + d.levelID + " " + status + " " + d.title + " | blocks=" + movable + " limit=" + d.moveLimit + " slots=" + d.maxTrackSlots
                + " | par(free)=" + (free.solved ? free.moves + (free.exact ? "e" : "h") : "none") + " par(within)=" + (within.solved ? within.moves + (within.exact ? "e" : "h") : "none")
                + " | ammo R/B/Y=" + d.TotalAmmo(BlockColor.Red) + "/" + d.TotalAmmo(BlockColor.Blue) + "/" + d.TotalAmmo(BlockColor.Yellow)
                + " hp=" + d.TotalHp(BlockColor.Red) + "/" + d.TotalHp(BlockColor.Blue) + "/" + d.TotalHp(BlockColor.Yellow)
                + " | " + sw.ElapsedMilliseconds + "ms");
        }
        Console.WriteLine(bad == 0 ? "ALL OK" : ("PROBLEMS: " + bad));
    }


    // Debug: switch off mechanics in a template to find which one makes it unwinnable (env STRIP=ice,peel,shutter,scrap,parts).
    static LevelDefinition Strip(LevelDefinition t)
    {
        string strip = Environment.GetEnvironmentVariable("STRIP") ?? "";
        if (strip.Length == 0) return t;
        List<Placement> ps = new List<Placement>();
        foreach (Placement p0 in t.placements)
        {
            Placement p = p0;
            if (strip.Contains("scrap") && p.locked) continue;
            if (strip.Contains("ice")) p.iceLayer = 0;
            if (strip.Contains("peel")) p.hasInner = false;
            ps.Add(p);
        }
        t.placements = ps;
        if (strip.Contains("shutter"))
            for (int i = 0; i < t.gates.Count; i++) { GateSpec g = t.gates[i]; g.isShutterGate = false; t.gates[i] = g; }
        return t;
    }

    static void Search(int id, double seconds, int minPar, int maxPar)
    {
        LevelDefinition t = Strip(LevelLibrary.Build(id));
        List<Placement> fixedP = new List<Placement>(), movable = new List<Placement>();
        foreach (Placement p in t.placements) { if (!p.Unplaced) fixedP.Add(p); else movable.Add(p); }
        movable.Sort(delegate (Placement a, Placement b) { return b.Cells().Length.CompareTo(a.Cells().Length); });
        LevelSolver.HeuristicWeight = double.Parse(Environment.GetEnvironmentVariable("W") ?? "0");
        Random rng = new Random(id * 31 + 7 + int.Parse(Environment.GetEnvironmentVariable("SEED") ?? "0")); double bias = double.Parse(Environment.GetEnvironmentVariable("BIAS") ?? "0");
        int w = t.GridWidth, h = t.GridHeight;
        Stopwatch sw = Stopwatch.StartNew();
        int bestPar = -1; List<Placement> best = null; int tried = 0, solvedN = 0;
        while (sw.Elapsed.TotalSeconds < seconds)
        {
            tried++;
            bool[] occ = new bool[w * h];
            foreach (Placement p in fixedP) foreach (Int2 c in p.Cells()) occ[(p.y + c.y) * w + p.x + c.x] = true;
            List<Placement> placed = new List<Placement>(fixedP);
            bool ok = true;
            foreach (Placement m0 in movable)
            {
                Placement m = m0; Int2[] cells = m.Cells();
                int ex = 0, ey = 0; foreach (Int2 c in cells) { if (c.x > ex) ex = c.x; if (c.y > ey) ey = c.y; }
                bool done = false;
                for (int k = 0; k < 80 && !done; k++)
                {
                    int ox = rng.Next(0, w - ex), oy = rng.Next(0, h - ey);
                    if (rng.NextDouble() < bias)
                    {
                        List<GateSpec> mine = t.gates.FindAll(delegate (GateSpec g) { return g.color == m.color; });
                        if (mine.Count > 0)
                        {
                            GateSpec g = mine[rng.Next(0, mine.Count)];
                            int span = (g.direction == GateDirection.Up || g.direction == GateDirection.Down) ? (w - ex) : (h - ey);
                            int lo = Math.Max(0, g.start - (((g.direction == GateDirection.Up || g.direction == GateDirection.Down) ? ex : ey) + 1 - g.length));
                            int hi = Math.Min(span - 1, g.start + g.length - 1);
                            int lane = hi >= lo ? rng.Next(lo, hi + 1) : rng.Next(0, span);
                            int near = rng.Next(0, 3); // 0..2 cells away from the edge
                            if (g.direction == GateDirection.Up) { ox = lane; oy = h - 1 - ey - near; }
                            else if (g.direction == GateDirection.Down) { ox = lane; oy = near; }
                            else if (g.direction == GateDirection.Left) { oy = lane; ox = near; }
                            else { oy = lane; ox = w - 1 - ex - near; }
                            if (ox < 0 || oy < 0 || ox > w - 1 - ex || oy > h - 1 - ey) continue;
                        }
                    }
                    bool free = true;
                    foreach (Int2 c in cells) if (occ[(oy + c.y) * w + ox + c.x]) { free = false; break; }
                    if (!free) continue;
                    if (m.linkGroup != 0)
                    {
                        Placement mate = placed.Find(delegate (Placement q) { return q.linkGroup == m.linkGroup; });
                        if (mate.linkGroup != 0 && Math.Abs(mate.x - ox) + Math.Abs(mate.y - oy) > 2) continue;
                    }
                    foreach (Int2 c in cells) occ[(oy + c.y) * w + ox + c.x] = true;
                    m.x = ox; m.y = oy; placed.Add(m); done = true;
                }
                if (!done) { ok = false; break; }
            }
            if (!ok) continue;
            LevelDefinition d = WithPlacements(t, placed);
            if (d.Validate() != null) continue;
            LevelSolver.SolveResult r = LevelSolver.SolveWithin(d, int.Parse(Environment.GetEnvironmentVariable("CAPB") ?? "20000"), int.Parse(Environment.GetEnvironmentVariable("CAPH") ?? "120000"), int.Parse(Environment.GetEnvironmentVariable("LIMIT") ?? t.moveLimit.ToString()));
            if (!r.solved) continue;
            solvedN++;
            if (maxPar > 0 && r.moves > maxPar) continue;
            if (r.moves > bestPar) { bestPar = r.moves; best = placed; Console.WriteLine("  trial " + tried + " par=" + r.moves + (r.exact ? " exact" : " heur")); }
            if (minPar > 0 && bestPar >= minPar) break;
        }
        Console.WriteLine("tried=" + tried + " solved=" + solvedN + " bestPar=" + bestPar + " limit=" + t.moveLimit);
        if (best != null) foreach (Placement p in best) Console.WriteLine("d.placements.Add(" + Fmt(p) + ");");
    }

    // Human-readable walkthrough: finds the shortest known solution and prints every move as "colour block at (col,row) -> direction".
    static void Steps(int id)
    {
        int bfs = int.Parse(Environment.GetEnvironmentVariable("OPTB") ?? "200000"), heu = int.Parse(Environment.GetEnvironmentVariable("OPTH") ?? "1500000");
        LevelDefinition d = LevelLibrary.Build(id);
        LevelSolver.SolveResult best = (d.solution != null && d.solution.Length > 0) ? LevelSolver.Replay(d, d.solution) : null;
        if (best == null || !best.solved) best = LevelSolver.SolveWithin(d, bfs, heu, d.moveLimit);
        if (!best.solved) { Console.WriteLine("L" + id + " no solution found"); return; }
        while (best.moves > 1)
        {
            LevelSolver.SolveResult r = LevelSolver.SolveWithin(d, bfs, heu, best.moves - 1);
            if (!r.solved) break;
            best = r;
        }
        Console.WriteLine("L" + id + " '" + d.title + "' grid " + d.GridWidth + "x" + d.GridHeight + ", move limit " + d.moveLimit + ", solution length " + best.moves);
        PuzzleState st = new PuzzleState(d);
        int n = 0;
        foreach (Move m in best.path)
        {
            n++;
            int color = (int)st.Board.ColorOf(m.block);
            Int2 pos = st.Board.Pos[m.block];
            int tiles = st.Board.Blocks[m.block].Tiles;
            string size = tiles + "-tile";
            string line = n + ". " + (BlockColor)color + " block (" + size + ", bottom-left cell at column " + (pos.x + 1) + ", row " + (pos.y + 1) + " counting from the left/bottom)";
            if (m.exit) line += " -> slide " + m.dir + " and OUT through its " + (BlockColor)color + " gate";
            else line += " -> slide " + m.dir + " until it stops at column " + (m.to.x + 1) + ", row " + (m.to.y + 1);
            Console.WriteLine(line);
            st.Apply(m);
        }
        Console.WriteLine("Total moves: " + best.moves + " (limit " + d.moveLimit + ")");
    }

    // Debug: replay the first N moves of a stored/env path, then list every legal move of one block and the step probes in all four directions.
    static void ProbeCmd(int id, int n, int blk)
    {
        LevelDefinition d = LevelLibrary.Build(id);
        string env = Environment.GetEnvironmentVariable("PATH_INTS");
        int[] sol = d.solution;
        if (!string.IsNullOrEmpty(env)) { string[] parts = env.Split(','); sol = new int[parts.Length]; for (int i = 0; i < parts.Length; i++) sol[i] = int.Parse(parts[i]); }
        PuzzleState st = new PuzzleState(d);
        for (int i = 0; i < n && i < sol.Length; i++) st.Apply(LevelSolver.Unpack(sol[i]));
        BoardModel b = st.Board;
        Console.WriteLine("block " + blk + " color=" + b.ColorOf(blk) + " pos=" + b.Pos[blk] + " linked=" + b.Linked[blk] + " exited=" + b.Exited[blk] + " ice=" + b.Ice[blk] + " tiles=" + b.Blocks[blk].Tiles);
        for (int dd = 0; dd < 4; dd++)
        {
            GateDirection gd = Dirs.All[dd]; Int2 v = Dirs.Of(gd);
            StepResult r = b.Probe(blk, b.Pos[blk], v);
            Console.WriteLine("  probe " + gd + " -> " + r + (r == StepResult.Moved ? " land " + b.Land(blk, b.Pos[blk], v) : ""));
        }
        List<Move> ms = new List<Move>(); st.GenerateMoves(ms);
        foreach (Move m in ms) if (m.block == blk) Console.WriteLine("  legal move: " + m.dir + " to " + m.to + (m.exit ? " EXIT" : ""));
    }

    // Prints the position of every block after every move of the stored solution (for comparing the live game against the model).
    static void Trace(int id)
    {
        LevelDefinition d = LevelLibrary.Build(id);
        string over = Environment.GetEnvironmentVariable("TRACESOL");
        if (!string.IsNullOrEmpty(over)) { string[] pp = over.Split(','); d.solution = new int[pp.Length]; for (int q = 0; q < pp.Length; q++) d.solution[q] = int.Parse(pp[q]); }
        PuzzleState st = new PuzzleState(d);
        for (int n = 0; n <= d.solution.Length; n++)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("T " + n + " ");
            for (int i = 0; i < st.Board.BlockCount; i++) sb.Append(i + ":" + (st.Board.Exited[i] ? "X" : st.Board.Pos[i].x + "," + st.Board.Pos[i].y) + ";");
            Console.WriteLine(sb.ToString());
            if (n < d.solution.Length)
            {
                Move mv = LevelSolver.Unpack(d.solution[n]);
                // the cells the model's slide visits (a 'w' marks a portal warp), for emulating the gesture with a real pointer
                System.Text.StringBuilder pw = new System.Text.StringBuilder("W " + (n + 1) + " " + mv.block + " ");
                Int2 cur = st.Board.Pos[mv.block]; Int2 dv = Dirs.Of(mv.dir);
                for (int g = 0; g < 60; g++)
                {
                    if (!mv.exit && cur.x == mv.to.x && cur.y == mv.to.y) break;
                    StepResult pr = st.Board.Probe(mv.block, cur, dv);
                    if (pr != StepResult.Moved) break;
                    Int2 land = st.Board.Land(mv.block, cur, dv);
                    if (land.x != cur.x + dv.x || land.y != cur.y + dv.y) pw.Append((cur.x + dv.x) + "," + (cur.y + dv.y) + ";w;");
                    pw.Append(land.x + "," + land.y + ";");
                    cur = land;
                }
                Console.WriteLine(pw.ToString());
                string wtxt = pw.ToString();
                int wi = wtxt.IndexOf(";w;");
                if (wi >= 0)
                {
                    // how the gesture continues after the warp: stop on the exit pad / stop part-way (mid) / slide on to the end (full) / leave through a gate (exit)
                    int after = wtxt.Substring(wi + 3).Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Length - 1;
                    int extra = 0; Int2 c2 = cur;
                    if (!mv.exit) for (int g2 = 0; g2 < 64; g2++)
                    {
                        StepResult pr2 = st.Board.Probe(mv.block, c2, dv);
                        if (pr2 == StepResult.Blocked) break;
                        if (pr2 == StepResult.Exit) { extra = 99; break; }
                        c2 = st.Board.Land(mv.block, c2, dv); extra++;
                    }
                    string kind = mv.exit ? "exit" : (after == 0 ? "stop" : (extra == 0 ? "full" : "mid"));
                    Console.WriteLine("K " + (n + 1) + " " + kind + " " + after);
                }
                st.Apply(mv);
            }
        }
    }

    // Hill-climb the layout of an already-placed level: relocate / swap blocks and keep any change that does not shorten the solver's solution (harder = longer).
    static void Climb(int id, double seconds)
    {
        LevelDefinition t = LevelLibrary.Build(id);
        int w = t.GridWidth, h = t.GridHeight;
        int capb = int.Parse(Environment.GetEnvironmentVariable("CAPB") ?? "40000"), caph = int.Parse(Environment.GetEnvironmentVariable("CAPH") ?? "400000"), limit = int.Parse(Environment.GetEnvironmentVariable("LIMIT") ?? "140");
        Random rng = new Random(id * 17 + int.Parse(Environment.GetEnvironmentVariable("SEED") ?? "0"));
        List<Placement> cur = new List<Placement>(t.placements);
        List<int> mov = new List<int>();
        for (int i = 0; i < cur.Count; i++) if (!cur[i].locked && !cur[i].Unplaced && cur[i].color != BlockColor.Gray) mov.Add(i);
        LevelSolver.SolveResult r0 = LevelSolver.SolveWithin(WithPlacements(t, cur), capb, caph, limit);
        if (!r0.solved) { Console.WriteLine("L" + id + " CLIMB start layout not solvable at these caps"); return; }
        int curPar = r0.moves, bestPar = r0.moves;
        List<Placement> best = new List<Placement>(cur);
        Console.WriteLine("  start par=" + curPar);
        Stopwatch sw = Stopwatch.StartNew();
        int tries = 0, acc = 0;
        while (sw.Elapsed.TotalSeconds < seconds)
        {
            tries++;
            List<Placement> cand = new List<Placement>(cur);
            int a = mov[rng.Next(0, mov.Count)];
            if (rng.NextDouble() < 0.65)
            {
                bool[] occ = new bool[w * h];
                for (int i = 0; i < cand.Count; i++) { if (i == a) continue; foreach (Int2 c in cand[i].Cells()) occ[(cand[i].y + c.y) * w + cand[i].x + c.x] = true; }
                Placement m = cand[a]; Int2[] cells = m.Cells();
                int ex = 0, ey = 0; foreach (Int2 c in cells) { if (c.x > ex) ex = c.x; if (c.y > ey) ey = c.y; }
                bool done = false;
                for (int k = 0; k < 40 && !done; k++)
                {
                    int ox = rng.Next(0, w - ex), oy = rng.Next(0, h - ey);
                    bool free = true;
                    foreach (Int2 c in cells) if (occ[(oy + c.y) * w + ox + c.x]) { free = false; break; }
                    if (!free) continue;
                    if (m.linkGroup != 0)
                    {
                        bool badLink = false;
                        for (int i = 0; i < cand.Count; i++) if (i != a && cand[i].linkGroup == m.linkGroup && Math.Abs(cand[i].x - ox) + Math.Abs(cand[i].y - oy) > 2) badLink = true;
                        if (badLink) continue;
                    }
                    m.x = ox; m.y = oy; cand[a] = m; done = true;
                }
                if (!done) continue;
            }
            else
            {
                int b = mov[rng.Next(0, mov.Count)];
                if (a == b) continue;
                Placement pa = cand[a], pb = cand[b];
                if (pa.Cells().Length != pb.Cells().Length || pa.linkGroup != 0 || pb.linkGroup != 0) continue;
                int ax = pa.x, ay = pa.y; pa.x = pb.x; pa.y = pb.y; pb.x = ax; pb.y = ay;
                bool fit = true;
                foreach (Int2 c in pa.Cells()) if (pa.x + c.x >= w || pa.y + c.y >= h) fit = false;
                foreach (Int2 c in pb.Cells()) if (pb.x + c.x >= w || pb.y + c.y >= h) fit = false;
                if (!fit) continue;
                cand[a] = pa; cand[b] = pb;
            }
            LevelDefinition d = WithPlacements(t, cand);
            if (d.Validate() != null) continue;
            LevelSolver.SolveResult r = LevelSolver.SolveWithin(d, capb, caph, limit);
            if (!r.solved) continue;
            if (r.moves >= curPar)
            {
                cur = cand; acc++;
                if (r.moves > curPar) Console.WriteLine("  t=" + (int)sw.Elapsed.TotalSeconds + "s try " + tries + " par " + curPar + " -> " + r.moves);
                curPar = r.moves;
                if (curPar > bestPar) { bestPar = curPar; best = new List<Placement>(cur); }
            }
        }
        Console.WriteLine("tried=" + tries + " accepted=" + acc + " bestPar=" + bestPar + " (start " + r0.moves + ")");
        foreach (Placement p in best) Console.WriteLine("d.placements.Add(" + Fmt(p) + ");");
    }

    // Debug: can ANY exit order (ignoring board geometry) dismantle the monument with the available ammo?
    static bool Dfs(PuzzleState st, int depth, ref int nodes, List<int> order)
    {
        if (st.IsWon) return true;
        if (nodes++ > 3000000) return false;
        for (int i = 0; i < st.Board.BlockCount; i++)
        {
            if (st.Board.Exited[i] || st.Board.Dormant[i] || st.Board.Blocks[i].IsObstacle) continue;
            int col = (int)st.Board.ColorOf(i);
            if (!st.CanExit(col)) continue;
            PuzzleState n = st.Clone();
            Move m = new Move(); m.block = i; m.exit = true;
            n.Apply(m);
            order.Add(i);
            if (Dfs(n, depth + 1, ref nodes, order)) return true;
            order.RemoveAt(order.Count - 1);
        }
        return false;
    }

    static void Mon(int id)
    {
        LevelDefinition d = LevelLibrary.Build(id);
        // give unplaced blocks dummy positions (geometry is ignored here)
        for (int i = 0; i < d.placements.Count; i++) { Placement p = d.placements[i]; if (p.Unplaced) { p.x = 0; p.y = 0; d.placements[i] = p; } }
        PuzzleState st = new PuzzleState(d);
        int nodes = 0; List<int> order = new List<int>();
        bool ok = Dfs(st, 0, ref nodes, order);
        Console.WriteLine("L" + id + " monument-only: " + (ok ? "WINNABLE order=" + string.Join(",", order.ConvertAll(delegate (int x) { return x.ToString(); }).ToArray()) : "NOT WINNABLE") + " nodes=" + nodes);
        Console.WriteLine("ammo R/B/Y=" + d.TotalAmmo(BlockColor.Red) + "/" + d.TotalAmmo(BlockColor.Blue) + "/" + d.TotalAmmo(BlockColor.Yellow) + " hp=" + d.TotalHp(BlockColor.Red) + "/" + d.TotalHp(BlockColor.Blue) + "/" + d.TotalHp(BlockColor.Yellow));
    }

    // Debug: print a layout and, for each block, whether it can ever reach an exit in isolation (other movable blocks removed).
    static void Dbg(int id, int seed)
    {
        LevelDefinition t = LevelLibrary.Build(id);
        Random rng = new Random(seed);
        int w = t.GridWidth, h = t.GridHeight;
        bool[] occ = new bool[w * h];
        List<Placement> placed = new List<Placement>();
        foreach (Placement p in t.placements) if (!p.Unplaced) { placed.Add(p); foreach (Int2 c in p.Cells()) occ[(p.y + c.y) * w + p.x + c.x] = true; }
        foreach (Placement m0 in t.placements)
        {
            if (!m0.Unplaced) continue;
            Placement m = m0; Int2[] cells = m.Cells(); int ex = 0, ey = 0; foreach (Int2 c in cells) { if (c.x > ex) ex = c.x; if (c.y > ey) ey = c.y; }
            for (int k = 0; k < 200; k++)
            {
                int ox = rng.Next(0, w - ex), oy = rng.Next(0, h - ey); bool free = true;
                foreach (Int2 c in cells) if (occ[(oy + c.y) * w + ox + c.x]) { free = false; break; }
                if (!free) continue;
                foreach (Int2 c in cells) occ[(oy + c.y) * w + ox + c.x] = true; m.x = ox; m.y = oy; placed.Add(m); break;
            }
        }
        LevelDefinition d = WithPlacements(t, placed);
        Console.WriteLine("validate: " + d.Validate());
        char[,] g = new char[w, h];
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) g[x, y] = '.';
        for (int i = 0; i < placed.Count; i++) foreach (Int2 c in placed[i].Cells()) g[placed[i].x + c.x, placed[i].y + c.y] = placed[i].locked ? '#' : (char)('a' + i);
        for (int y = h - 1; y >= 0; y--) { string row = ""; for (int x = 0; x < w; x++) row += g[x, y]; Console.WriteLine(row); }
        BoardModel b = new BoardModel(d);
        for (int i = 0; i < b.BlockCount; i++)
        {
            if (b.Blocks[i].IsObstacle) continue;
            List<Move> mv = new List<Move>(); b.GenerateMoves(mv, null);
            int slides = 0, exits = 0; foreach (Move m in mv) if (m.block == i) { if (m.exit) exits++; else slides++; }
            Console.WriteLine("block " + (char)('a' + i) + " " + b.Blocks[i].color + " tiles=" + b.Blocks[i].Tiles + " ice=" + b.Ice[i] + " dormant=" + b.Dormant[i] + " slides=" + slides + " exits=" + exits);
        }
        LevelSolver.SolveResult r = LevelSolver.SolveWithin(d, 30000, int.Parse(Environment.GetEnvironmentVariable("CAPH") ?? "300000"), 80);
        Console.WriteLine("solve(<=80): " + r.solved + " moves=" + r.moves + " visited=" + r.visited);
    }

    // ---- mechanics self test (welded pairs, steam gates, prism blocks, magnet pads) ----
    static int selfFail = 0;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "PASS " : "FAIL ") + what); if (!ok) selfFail++; }

    static LevelDefinition Tiny(int w, int h)
    {
        LevelDefinition d = new LevelDefinition();
        d.gridSize = new Int2(w, h); d.moveLimit = 20; d.maxTrackSlots = 5;
        PartSpec p = new PartSpec(); p.type = PartType.Casing; p.color = BlockColor.Red; p.hp = 3; d.parts.Add(p);
        return d;
    }
    static Placement Blk(BlockColor c, int x, int y) { Placement p = new Placement(); p.color = c; p.shape = BlockShape.Rect; p.width = 1; p.height = 1; p.x = x; p.y = y; return p; }
    static GateSpec Gt(GateDirection dir, int start, int len, BlockColor c) { GateSpec g = new GateSpec(); g.direction = dir; g.start = start; g.length = len; g.color = c; return g; }

    static void SelfTest()
    {
        // welded pair: red (1,1) + blue (2,1); red gate Left at row 1
        LevelDefinition e = Tiny(4, 4);
        Placement ra = Blk(BlockColor.Red, 1, 1); ra.linkGroup = 1; Placement rb = Blk(BlockColor.Blue, 2, 1); rb.linkGroup = 1;
        e.placements.Add(ra); e.placements.Add(rb);
        e.gates.Add(Gt(GateDirection.Left, 1, 1, BlockColor.Red));
        BoardModel me = new BoardModel(e);
        Check(me.Linked[0] && me.Linked[1], "pair starts linked");
        Check(me.Probe(0, new Int2(-1, 0)) == StepResult.Moved, "pair: both halves can step left");
        Check(me.Probe(1, new Int2(0, 1)) == StepResult.Moved, "pair: both halves can step up");
        me.Commit(0, new Int2(0, 1));
        Check(me.Pos[0].x == 0 && me.Pos[1].x == 1, "pair: partner slid along (red x=0, blue x=1)");
        Check(me.Probe(0, new Int2(-1, 0)) == StepResult.Exit, "pair: red exits left, blue steps into the vacated cell");
        Check(me.Probe(1, new Int2(-1, 0)) == StepResult.Blocked, "pair: dragging the blue half toward the red gate does nothing (blue has no gate)");
        ExitEffects fx = new ExitEffects();
        me.ExitBlock(0, fx, GateDirection.Left, me.Pos[0], me.Pos[0]);
        Check(!me.Linked[1] && me.Pos[1].x == 0 && fx.linkBroken == 1, "pair: link broken, blue stepped to (0,1)");
        Check(me.Probe(1, new Int2(0, 1)) == StepResult.Moved, "pair: freed blue moves on its own");
        // a blocked partner blocks the pair
        LevelDefinition f = Tiny(4, 4);
        Placement fa = Blk(BlockColor.Red, 1, 1); fa.linkGroup = 1; Placement fb = Blk(BlockColor.Blue, 2, 1); fb.linkGroup = 1;
        f.placements.Add(fa); f.placements.Add(fb); f.placements.Add(Blk(BlockColor.Yellow, 2, 2));
        BoardModel mf = new BoardModel(f);
        Check(mf.Probe(0, new Int2(0, 1)) == StepResult.Blocked, "pair: a blocker above the partner blocks the whole pair");

        // steam gate: interval 2 -> moves 0,1 normal; 2,3 pressurized
        LevelDefinition sd = Tiny(4, 3);
        sd.placements.Add(Blk(BlockColor.Red, 1, 0));
        GateSpec sg = Gt(GateDirection.Down, 1, 1, BlockColor.Red); sg.steamInterval = 2; sd.gates.Add(sg);
        BoardModel sb = new BoardModel(sd);
        Check(!sb.SteamPressurized(sg), "steam: normal at move 0");
        sb.CountMove(); sb.CountMove();
        Check(sb.SteamPressurized(sg), "steam: pressurized after 2 moves");
        ExitEffects sfx = new ExitEffects();
        sb.ExitBlock(0, sfx, GateDirection.Down, sb.Pos[0], sb.Pos[0]);
        Check(sfx.bonusAmmo == 2, "steam: exit while pressurized gives +2 ammo");
        PuzzleState ps = new PuzzleState(sd);
        ps.Board.CountMove(); ps.Board.CountMove();
        Move mv = new Move(); mv.block = 0; mv.exit = true; mv.dir = GateDirection.Down; mv.to = ps.Board.Pos[0];
        ps.Apply(mv);
        Check(ps.Monument.Hp[0] == 3 - 3 || ps.Monument.AliveCount == 0, "steam: 1 tile + 2 bonus ammo destroys a 3-HP part (alive=" + ps.Monument.AliveCount + ")");

        // prism: cycles Blue -> Red; after one exit it matches the red gate
        LevelDefinition pd = Tiny(4, 4);
        Placement prism = Blk(BlockColor.Blue, 1, 1); prism.cycle = new BlockColor[] { BlockColor.Blue, BlockColor.Red };
        pd.placements.Add(prism);
        pd.placements.Add(Blk(BlockColor.Yellow, 3, 3));
        pd.gates.Add(Gt(GateDirection.Down, 1, 1, BlockColor.Red));
        pd.gates.Add(Gt(GateDirection.Up, 3, 1, BlockColor.Yellow));
        BoardModel pb = new BoardModel(pd);
        Check(pb.ColorOf(0) == BlockColor.Blue, "prism: starts blue");
        Check(pb.Probe(0, new Int2(0, -1)) == StepResult.Moved, "prism: blue cannot use the red gate yet (moves to (1,0))");
        pb.Commit(0, new Int2(1, 0));
        Check(pb.Probe(0, new Int2(0, -1)) == StepResult.Blocked, "prism: blue at the red gate is blocked");
        pb.ExitBlock(1, null, GateDirection.Up, pb.Pos[1], pb.Pos[1]);
        Check(pb.ColorOf(0) == BlockColor.Red, "prism: turns red after another block exits");
        Check(pb.Probe(0, new Int2(0, -1)) == StepResult.Exit, "prism: now exits through the red gate");

        // magnets: pad at (2,1) pulling Right: a block resting at (1,1) is pulled onto (2,1)
        LevelDefinition md = Tiny(4, 3);
        md.placements.Add(Blk(BlockColor.Red, 0, 1));
        md.magnets.Add(new MagnetSpec { cell = new Int2(2, 1), pull = GateDirection.Right });
        BoardModel mb = new BoardModel(md);
        mb.Commit(0, new Int2(1, 1));
        int pulls = mb.PullAll(0);
        Check(pulls == 1 && mb.Pos[0].x == 2, "magnet: block resting at (1,1) pulled to (2,1) (pulls=" + pulls + ", x=" + mb.Pos[0].x + ")");
        Check(mb.PullAll(0) == 0, "magnet: block on the pad is not pulled further");

        // crates: closed crate cannot exit; opens when a neighbour leaves
        LevelDefinition cd = Tiny(5, 4);
        Placement crate = Blk(BlockColor.Red, 1, 1); crate.crate = true;
        cd.placements.Add(crate);
        cd.placements.Add(Blk(BlockColor.Blue, 2, 1));
        cd.gates.Add(Gt(GateDirection.Down, 1, 1, BlockColor.Red));
        cd.gates.Add(Gt(GateDirection.Down, 2, 1, BlockColor.Blue));
        BoardModel cb = new BoardModel(cd);
        Check(cb.Crated[0], "crate: starts closed");
        cb.Commit(0, new Int2(1, 0));
        Check(cb.Probe(0, new Int2(0, -1)) == StepResult.Blocked, "crate: closed crate cannot leave through its gate");
        cb.Commit(0, new Int2(1, 1));
        ExitEffects cfx = new ExitEffects();
        cb.ExitBlock(1, cfx, GateDirection.Down, cb.Pos[1], cb.Pos[1]);
        Check(!cb.Crated[0] && cfx.revealed.Count == 1, "crate: opens when the adjacent block leaves");
        cb.Commit(0, new Int2(1, 0));
        Check(cb.Probe(0, new Int2(0, -1)) == StepResult.Exit, "crate: opened block can use its gate");

        // carriages: row 0 slides right after every exit, bounces at the wall
        LevelDefinition rd = Tiny(4, 3);
        rd.placements.Add(Blk(BlockColor.Red, 0, 0));
        rd.placements.Add(Blk(BlockColor.Blue, 3, 2));
        rd.gates.Add(Gt(GateDirection.Up, 3, 1, BlockColor.Blue));
        rd.carriages.Add(new CarriageSpec { row = 0, dir = 1 });
        BoardModel cab = new BoardModel(rd);
        ExitEffects rfx = new ExitEffects();
        cab.ExitBlock(1, rfx, GateDirection.Up, cab.Pos[1], cab.Pos[1]);
        Check(cab.Pos[0].x == 1 && rfx.shifted.Count == 1, "carriage: red slid from x=0 to x=1");
        cab.ApplyCarriages(null); cab.ApplyCarriages(null);
        Check(cab.Pos[0].x == 3, "carriage: red reached the right wall");
        cab.ApplyCarriages(null);
        Check(cab.Pos[0].x == 2 && cab.CarriageDir[0] == -1, "carriage: bounced back (x=" + cab.Pos[0].x + ")");

        // turnstiles: a tile at (2,1) that only accepts blocks sliding Right
        LevelDefinition td = Tiny(5, 3);
        td.placements.Add(Blk(BlockColor.Red, 0, 1));
        td.placements.Add(Blk(BlockColor.Blue, 4, 0));
        td.turnstiles.Add(new TurnstileSpec { cell = new Int2(2, 1), dir = GateDirection.Right });
        BoardModel tb = new BoardModel(td);
        Check(tb.Probe(0, new Int2(1, 0)) == StepResult.Moved, "turnstile: red may step toward the tile from the left");
        tb.Commit(0, new Int2(1, 1));
        Check(tb.Probe(0, new Int2(1, 0)) == StepResult.Moved, "turnstile: red may slide ONTO the tile moving Right");
        tb.Commit(0, new Int2(2, 1));
        Check(tb.Probe(0, new Int2(1, 0)) == StepResult.Moved, "turnstile: red may keep sliding Right across it");
        tb.Commit(0, new Int2(3, 1));
        Check(tb.Probe(0, new Int2(-1, 0)) == StepResult.Blocked, "turnstile: red cannot slide back Left onto the tile");
        Check(tb.TurnstileBlocks(0, tb.Pos[0], new Int2(-1, 0)), "turnstile: ratchet click reported for the wrong direction");
        tb.Commit(0, new Int2(3, 2));
        tb.Commit(0, new Int2(2, 2));
        Check(tb.Probe(0, new Int2(0, -1)) == StepResult.Blocked, "turnstile: red cannot drop onto the tile from above");

        // repulsors: coil at (2,1): a block coming to rest next to it is shoved one tile away
        LevelDefinition rpd = Tiny(6, 4);
        rpd.placements.Add(Blk(BlockColor.Red, 0, 1));
        rpd.repulsors.Add(new RepulsorSpec { cell = new Int2(3, 1) });
        BoardModel rpb = new BoardModel(rpd);
        rpb.Commit(0, new Int2(2, 1));
        bool pushed = rpb.RepelAfterSlide(0, new Int2(1, 0));
        Check(pushed && rpb.Pos[0].x == 1, "repulsor: block resting beside the coil is pushed one tile away (x=" + rpb.Pos[0].x + ")");
        rpb.Commit(0, new Int2(3, 1));
        pushed = rpb.RepelAfterSlide(0, new Int2(1, 0));
        Check(pushed && rpb.Pos[0].x == 4, "repulsor: block resting ON the coil continues one tile in its move direction");
        rpb.Commit(0, new Int2(5, 1));
        Check(!rpb.RepelAfterSlide(0, new Int2(1, 0)), "repulsor: far away block is not touched");

        // polarity coils: coil at (3,1) starts PULL, flips to PUSH after an exit
        LevelDefinition pld = Tiny(7, 4);
        pld.placements.Add(Blk(BlockColor.Red, 1, 1));
        pld.placements.Add(Blk(BlockColor.Blue, 6, 3));
        pld.gates.Add(Gt(GateDirection.Up, 6, 1, BlockColor.Blue));
        pld.polarities.Add(new PolaritySpec { cell = new Int2(3, 1), startsPull = true });
        BoardModel plb = new BoardModel(pld);
        plb.Commit(0, new Int2(2, 1));
        bool moved = plb.PolarityAfterSlide(0, new Int2(1, 0));
        Check(moved && plb.Pos[0].x == 3 - 0 + 0 && plb.Pos[0].x == 3, "polarity PULL: block beside the coil is pulled onto it (x=" + plb.Pos[0].x + ")");
        plb.ExitBlock(1, null, GateDirection.Up, plb.Pos[1], plb.Pos[1]);
        Check(plb.PolarityPushing(0), "polarity: coil flipped to PUSH after an exit");
        plb.Commit(0, new Int2(2, 1));
        moved = plb.PolarityAfterSlide(0, new Int2(1, 0));
        Check(moved && plb.Pos[0].x == 1, "polarity PUSH: block beside the coil is shoved away (x=" + plb.Pos[0].x + ")");

        // coupled screws: plate pinned by two screws (Blue, Green); Red shots only hit the plate once both are gone
        LevelDefinition scd = Tiny(4, 3);
        PartSpec sp = new PartSpec(); sp.type = PartType.Casing; sp.color = BlockColor.Red; sp.hp = 2; sp.hasScrew = true; sp.screwCount = 2; sp.screwColor = BlockColor.Blue; sp.screw2 = BlockColor.Green;
        scd.parts.Clear(); scd.parts.Add(sp);
        MonumentModel mm = new MonumentModel(scd);
        Check(mm.FindTarget((int)BlockColor.Red) < 0, "coupled screws: a pinned Red plate cannot be targeted");
        int bt = mm.FindTarget((int)BlockColor.Blue);
        Check(bt >= MonumentModel.ScrewBase && MonumentModel.ScrewIndexOf(bt) == 0, "coupled screws: Blue turret unscrews screw 0");
        mm.HitTarget(bt, null, null, null);
        Check(mm.Screw[0] && mm.FindTarget((int)BlockColor.Red) < 0, "coupled screws: plate still pinned by the second screw");
        int gt = mm.FindTarget((int)BlockColor.Green);
        Check(MonumentModel.ScrewIndexOf(gt) == 1, "coupled screws: Green turret unscrews screw 1");
        mm.HitTarget(gt, null, null, null);
        Check(!mm.Screw[0] && mm.FindTarget((int)BlockColor.Red) == 0, "coupled screws: both gone - the plate is open to Red shots");

        Console.WriteLine(selfFail == 0 ? "SELFTEST ALL PASS" : ("SELFTEST FAILURES: " + selfFail));
    }

    // Tighten a level's move count: keep asking the solver for a shorter solution until it cannot find one.
    static void Opt(int from, int to)
    {
        int bfs = int.Parse(Environment.GetEnvironmentVariable("OPTB") ?? "200000"), heu = int.Parse(Environment.GetEnvironmentVariable("OPTH") ?? "1500000");
        foreach (LevelDefinition d in LevelLibrary.Range(from, to))
        {
            Stopwatch sw = Stopwatch.StartNew();
            LevelSolver.SolveResult best = LevelSolver.SolveWithin(d, bfs, heu, d.moveLimit);
            if (!best.solved) { Console.WriteLine("L" + d.levelID + " OPT FAIL"); continue; }
            while (best.moves > 1)
            {
                LevelSolver.SolveResult r = LevelSolver.SolveWithin(d, bfs, heu, best.moves - 1);
                if (!r.solved) break;
                best = r;
            }
            Console.WriteLine("L" + d.levelID + " OPT " + best.moves + (best.exact ? "e" : "h") + " (limit was " + d.moveLimit + ") " + sw.ElapsedMilliseconds + "ms");
            if (best.path != null) { List<string> ps = new List<string>(); foreach (Move pm in best.path) ps.Add(LevelSolver.Pack(pm).ToString()); Console.WriteLine("L" + d.levelID + " PATH " + string.Join(",", ps.ToArray())); }
        }
    }

    // Finds alternative winning routes inside the (extended) move limit: from the stored solution, diverge at some step with a
    // different legal move and let the solver finish within the remaining budget. Prints each alternative as a packed PATH.
    static void Ways(int from, int to, int want)
    {
        int bfs = int.Parse(Environment.GetEnvironmentVariable("WAYB") ?? "20000"), heu = int.Parse(Environment.GetEnvironmentVariable("WAYH") ?? "150000");
        int maxTries = int.Parse(Environment.GetEnvironmentVariable("WAYT") ?? "120");
        foreach (LevelDefinition d in LevelLibrary.Range(from, to))
        {
            Stopwatch sw = Stopwatch.StartNew();
            int[] sol = d.solution;
            if (sol == null || sol.Length == 0) { Console.WriteLine("L" + d.levelID + " WAYS NOSOL"); continue; }
            PuzzleState st = new PuzzleState(d);
            List<int[]> alts = new List<int[]>(); List<string> info = new List<string>();
            int tries = 0;
            // phase A (cheap, exact): play a later stored move earlier - a different order of the same moves that still wins within the limit
            if (Environment.GetEnvironmentVariable("WAYNOHOIST") == null)
            {
                PuzzleState walk = new PuzzleState(d);
                for (int i = 0; i < sol.Length - 1 && alts.Count < want; i++)
                {
                    for (int j = i + 1; j < sol.Length && alts.Count < want; j++)
                    {
                        List<int> order = new List<int>(); order.Add(sol[j]);
                        for (int k = i; k < sol.Length; k++) if (k != j) order.Add(sol[k]);
                        PuzzleState t = walk.Clone(); bool ok = true;
                        for (int k = 0; k < order.Count && ok; k++)
                        {
                            Move want0 = LevelSolver.Unpack(order[k]);
                            List<Move> lg = new List<Move>(); t.GenerateMoves(lg);
                            bool legalHere = false;
                            foreach (Move lm in lg) if (lm.block == want0.block && lm.exit == want0.exit && lm.dir == want0.dir && lm.to.x == want0.to.x && lm.to.y == want0.to.y) { legalHere = true; break; }
                            if (!legalHere) { ok = false; break; }
                            t.Apply(want0);
                            if (t.IsWon) { if (k != order.Count - 1) ok = false; break; }
                        }
                        if (!ok || !t.IsWon) continue;
                        List<int> full = new List<int>();
                        for (int k = 0; k < i; k++) full.Add(sol[k]);
                        full.AddRange(order);
                        LevelSolver.SolveResult rep = LevelSolver.Replay(d, full.ToArray());
                        if (!rep.solved || rep.moves > d.moveLimit) continue;
                        int[] arr = full.GetRange(0, rep.moves).ToArray();
                        bool dup = false;
                        foreach (int[] a in alts) { bool eq = a.Length == arr.Length; for (int k = 0; eq && k < a.Length; k++) if (a[k] != arr[k]) eq = false; if (eq) dup = true; }
                        if (dup) continue;
                        alts.Add(arr); info.Add("reorder: move " + (j + 1) + " played at step " + (i + 1) + " (block " + LevelSolver.Unpack(sol[j]).block + " earlier), " + arr.Length + " moves");
                        break; // one alternative per starting step keeps them different from each other
                    }
                    walk.Apply(LevelSolver.Unpack(sol[i]));
                }
            }
            for (int pass = 0; pass < 2 && alts.Count < want; pass++)
            {
                st = new PuzzleState(d);
                for (int i = 0; i < sol.Length && alts.Count < want && tries < maxTries; i++)
                {
                    Move stored = LevelSolver.Unpack(sol[i]);
                    List<Move> legal = new List<Move>(); st.GenerateMoves(legal);
                    foreach (Move m in legal)
                    {
                        if (alts.Count >= want || tries >= maxTries) break;
                        bool same = m.block == stored.block && m.exit == stored.exit && m.dir == stored.dir && m.to.x == stored.to.x && m.to.y == stored.to.y;
                        if (same) continue;
                        if (pass == 0 && m.block == stored.block) continue; // first look for a different block being moved, then any different move
                        int budget = d.moveLimit - (i + 1);
                        PuzzleState ns = st.Clone(); ns.Apply(m);
                        List<int> full = new List<int>();
                        for (int k = 0; k < i; k++) full.Add(sol[k]);
                        full.Add(LevelSolver.Pack(m));
                        if (!ns.IsWon)
                        {
                            tries++;
                            LevelSolver.SolveResult r = LevelSolver.Solve(ns, bfs, heu, budget);
                            if (!r.solved || r.path == null) continue;
                            foreach (Move pm in r.path) full.Add(LevelSolver.Pack(pm));
                        }
                        if (full.Count > d.moveLimit) continue;
                        // independent check: replay the whole route from the start
                        LevelSolver.SolveResult rep = LevelSolver.Replay(d, full.ToArray());
                        if (!rep.solved || rep.moves > d.moveLimit) continue;
                        int[] arr = full.GetRange(0, rep.moves).ToArray();
                        bool dup = false;
                        foreach (int[] a in alts) if (a.Length == arr.Length) { bool eq = true; for (int k = 0; k < a.Length; k++) if (a[k] != arr[k]) { eq = false; break; } if (eq) dup = true; }
                        if (dup) continue;
                        alts.Add(arr); info.Add("diverges at step " + (i + 1) + " (block " + stored.block + " -> block " + m.block + "), " + arr.Length + " moves");
                    }
                    st.Apply(stored);
                }
            }
            Console.WriteLine("L" + d.levelID + " WAYS " + (1 + alts.Count) + (1 + alts.Count >= 1 + want ? " OK" : " FEWER") + " (stored " + sol.Length + " moves, limit " + d.moveLimit + ", tries " + tries + ") " + sw.ElapsedMilliseconds + "ms");
            for (int a = 0; a < alts.Count; a++)
            {
                List<int> ma = new List<int>(alts[a]), mb = new List<int>(sol); ma.Sort(); mb.Sort();
                bool sameSet = ma.Count == mb.Count; for (int k = 0; sameSet && k < ma.Count; k++) if (ma[k] != mb[k]) sameSet = false;
                Console.WriteLine("L" + d.levelID + " ALT" + (a + 1) + " " + (sameSet ? "[same moves, new order] " : "[DIFFERENT moves] ") + info[a]);
                List<string> ps = new List<string>(); foreach (int v in alts[a]) ps.Add(v.ToString());
                Console.WriteLine("L" + d.levelID + " ALTPATH" + (a + 1) + " " + string.Join(",", ps.ToArray()));
            }
        }
    }

    // Which mechanics each level uses and where each one first appears (feeds the in-game briefing cards).
    static void Mechs()
    {
        int seen = 0;
        for (int id = 1; id <= 150; id++)
        {
            LevelDefinition d = LevelLibrary.Build(id);
            int m = MechanicGuide.Detect(d);
            int fresh = m & ~seen; seen |= m;
            Console.WriteLine("L" + id + " mechanics=[" + MechanicGuide.Names(m) + "] NEW=[" + MechanicGuide.Names(fresh) + "] par=" + d.parMoves + " limit=" + d.moveLimit + " hint=\"" + d.hint + "\"");
        }
        for (int i = 0; i < MechanicGuide.Count; i++) if ((seen & (1 << i)) == 0) Console.WriteLine("NEVER USED: " + MechanicGuide.Get(i).name);
    }

    static string Nice(string camel)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < camel.Length; i++) { char c = camel[i]; if (i > 0 && char.IsUpper(c)) sb.Append(' '); sb.Append(i > 0 ? char.ToLower(c) : c); }
        return sb.ToString();
    }

    static string Join(List<string> l)
    {
        if (l.Count == 0) return "";
        if (l.Count == 1) return l[0];
        return string.Join(", ", l.GetRange(0, l.Count - 1).ToArray()) + " and " + l[l.Count - 1];
    }

    // Writes a specific, spoiler-light tip for a level from its own data and stored solution.
    static string BuildTip(LevelDefinition d)
    {
        List<string> facts = new List<string>();
        // 1. which colours the stored route sends out first
        List<string> exits = new List<string>();
        if (d.solution != null)
        {
            PuzzleState st = new PuzzleState(d);
            foreach (int packed in d.solution)
            {
                Move m = LevelSolver.Unpack(packed);
                if (m.exit) { string c = st.Board.ColorOf(m.block).ToString(); if (exits.Count == 0 || exits[exits.Count - 1] != c) exits.Add(c); }
                st.Apply(m);
                if (exits.Count >= 3) break;
            }
        }
        string opening = exits.Count >= 2 ? "Try sending out " + exits[0] + " first, then " + exits[1] + (exits.Count > 2 ? ", then " + exits[2] : "") + "." : "";

        // 2. padlocked gates and the blocks that carry their keys
        List<string> keys = new List<string>();
        foreach (GateSpec g in d.gates)
        {
            if (!g.isPadlocked) continue;
            foreach (Placement p in d.placements)
            {
                if (p.hasBrassKey && p.lockId == g.lockId) keys.Add("the " + p.color + " block carries the key for the padlocked " + g.color + " gate");
                else if (p.innerHasKey && p.lockId == g.lockId) keys.Add("the key hides in the core of the " + p.color + " peeled block (it opens the padlocked " + g.color + " gate)");
            }
        }
        List<string> uniqKeys = new List<string>(); foreach (string kk in keys) if (!uniqKeys.Contains(kk)) uniqKeys.Add(kk);
        if (uniqKeys.Count > 0) { string k = uniqKeys[0]; for (int i = 1; i < uniqKeys.Count && i < 2; i++) k += "; " + uniqKeys[i]; facts.Add(char.ToUpper(k[0]) + k.Substring(1) + "."); }

        // 3. screws
        List<string> screws = new List<string>();
        foreach (PartSpec p in d.parts)
        {
            if (!p.hasScrew) continue;
            List<string> cols = new List<string>();
            for (int i = 0; i < p.ScrewTotal; i++) cols.Add(p.ScrewColorAt(i).ToString());
            screws.Add("the " + Nice(p.type.ToString()) + " (" + string.Join(" + ", cols.ToArray()) + ")");
        }
        if (screws.Count > 0) facts.Add("Brass screws pin " + Join(screws.GetRange(0, Math.Min(2, screws.Count))) + (screws.Count > 2 ? " (and more)" : "") + ": unscrew them with turrets of those colours first.");

        // 4. colours that can be shot at the very start
        List<string> open = new List<string>(); HashSet<string> allCols = new HashSet<string>();
        foreach (PartSpec p in d.parts) { allCols.Add(p.color.ToString()); if (p.hiddenByMask == 0 && !p.hasScrew && !open.Contains(p.color.ToString())) open.Add(p.color.ToString()); }
        if (open.Count > 0 && open.Count < allCols.Count) facts.Add("At the start only " + Join(open) + " turrets have a target - everything else is hidden or pinned.");

        // 5. prisms, welds, shutters, steam, ice, crates
        foreach (Placement p in d.placements)
            if (p.cycle != null && p.cycle.Length > 1)
            {
                List<string> cyc = new List<string>(); foreach (BlockColor c in p.cycle) cyc.Add(c.ToString());
                facts.Add("A prism cycles " + string.Join(" > ", cyc.ToArray()) + " on every exit - leave it until its colour fits a gate you can reach.");
                break;
            }
        Dictionary<int, List<string>> welds = new Dictionary<int, List<string>>();
        foreach (Placement p in d.placements) if (p.linkGroup != 0) { if (!welds.ContainsKey(p.linkGroup)) welds[p.linkGroup] = new List<string>(); welds[p.linkGroup].Add(p.color.ToString()); }
        if (welds.Count > 0) { List<string> w = new List<string>(); foreach (var kv in welds) w.Add(string.Join("+", kv.Value.ToArray())); facts.Add("Welded pairs: " + string.Join(", ", w.ToArray()) + " - both halves need room to move."); }
        List<string> shut = new List<string>(); bool shutOpen = false;
        foreach (GateSpec g in d.gates) if (g.isShutterGate) { shut.Add(g.color.ToString()); shutOpen = g.startsOpen; }
        if (shut.Count > 0) facts.Add("Shutter gates (" + string.Join(", ", shut.ToArray()) + ") start " + (shutOpen ? "open" : "closed") + " and flip on every exit.");
        foreach (GateSpec g in d.gates) if (g.steamInterval > 0) { facts.Add("The steam gate flips every " + g.steamInterval + " moves."); break; }
        List<string> ice = new List<string>(), crate = new List<string>();
        foreach (Placement p in d.placements) { if (p.iceLayer > 0) ice.Add(p.color.ToString()); if (p.crate) crate.Add(p.color.ToString()); }
        if (ice.Count > 0 || crate.Count > 0) facts.Add((ice.Count > 0 ? "Frozen: " + string.Join(", ", ice.ToArray()) + ". " : "") + (crate.Count > 0 ? "Crated: " + string.Join(", ", crate.ToArray()) + ". " : "") + "A neighbour leaving frees them.");

        // 6. slots and coils
        if (d.maxTrackSlots > 0 && d.maxTrackSlots <= 3) facts.Add("Only " + d.maxTrackSlots + " track slots: do not park more turrets than that.");
        if (d.polarities.Count > 0) { List<string> pc = new List<string>(); foreach (PolaritySpec p in d.polarities) pc.Add(p.startsPull ? "PULL" : "PUSH"); facts.Add("Coils start " + string.Join(", ", pc.ToArray()) + " and flip on every exit."); }

        // assemble: opening first, then the most specific facts, within a card-sized length
        string tip = opening;
        foreach (string fct in facts)
        {
            if ((tip + " " + fct).Length > 300) continue;
            tip = tip.Length == 0 ? fct : tip + " " + fct;
        }
        return tip.Trim();
    }

    static void Tips(int from, int to)
    {
        foreach (LevelDefinition d in LevelLibrary.Range(from, to)) Console.WriteLine("L" + d.levelID + " TIP " + BuildTip(d));
    }

    // For every move of a route that passes through a portal: how far it goes after the warp (0 = stops on the exit pad, full = slides on
    // until blocked / leaves through a gate, mid = stops somewhere in between).
    static void WarpStats(int id)
    {
        LevelDefinition d = LevelLibrary.Build(id);
        string over = Environment.GetEnvironmentVariable("TRACESOL");
        if (!string.IsNullOrEmpty(over)) { string[] pp = over.Split(','); d.solution = new int[pp.Length]; for (int q = 0; q < pp.Length; q++) d.solution[q] = int.Parse(pp[q]); }
        PuzzleState st = new PuzzleState(d);
        for (int n = 0; n < d.solution.Length; n++)
        {
            Move mv = LevelSolver.Unpack(d.solution[n]);
            Int2 cur = st.Board.Pos[mv.block]; Int2 dv = Dirs.Of(mv.dir);
            int afterWarp = -1; bool warped = false; int guard = 0;
            for (; guard < 64; guard++)
            {
                if (!mv.exit && cur.x == mv.to.x && cur.y == mv.to.y) break;
                StepResult pr = st.Board.Probe(mv.block, cur, dv);
                if (pr != StepResult.Moved) break;
                Int2 land = st.Board.Land(mv.block, cur, dv);
                if (land.x != cur.x + dv.x || land.y != cur.y + dv.y) { warped = true; afterWarp = 0; }
                else if (warped) afterWarp++;
                cur = land;
            }
            if (warped)
            {
                // can it go further than where the move stops?
                int extra = 0; Int2 c2 = mv.exit ? cur : mv.to;
                if (!mv.exit) for (int g = 0; g < 64; g++)
                {
                    StepResult pr = st.Board.Probe(mv.block, c2, dv);
                    if (pr == StepResult.Blocked) break;
                    if (pr == StepResult.Exit) { extra = 99; break; }
                    c2 = st.Board.Land(mv.block, c2, dv); extra++;
                }
                string kind = mv.exit ? "exit" : (afterWarp == 0 ? (extra == 0 ? "stop-on-pad(blocked-beyond)" : "stop-on-pad") : (extra == 0 ? "slide-to-end" : "mid"));
                Console.WriteLine("L" + id + " step " + (n + 1) + " warp " + kind + " after=" + afterWarp + " extra=" + extra);
            }
            st.Apply(mv);
        }
    }

    // Checks a route given in TRACESOL (or the stored one): every move must be one the solver offers, and the last must win.
    static void CheckRoute(int id)
    {
        LevelDefinition d = LevelLibrary.Build(id);
        string over = Environment.GetEnvironmentVariable("TRACESOL");
        if (!string.IsNullOrEmpty(over)) { string[] pp = over.Split(','); d.solution = new int[pp.Length]; for (int q = 0; q < pp.Length; q++) d.solution[q] = int.Parse(pp[q]); }
        PuzzleState chk = new PuzzleState(d);
        for (int si = 0; si < d.solution.Length; si++)
        {
            Move want = LevelSolver.Unpack(d.solution[si]);
            List<Move> legal = new List<Move>(); chk.GenerateMoves(legal);
            bool ok = false;
            foreach (Move lm in legal) if (lm.block == want.block && lm.exit == want.exit && lm.dir == want.dir && lm.to.x == want.to.x && lm.to.y == want.to.y) { ok = true; break; }
            if (!ok) { Console.WriteLine("L" + id + " ROUTE ILLEGAL at step " + (si + 1)); return; }
            chk.Apply(want);
        }
        Console.WriteLine("L" + id + " ROUTE " + (chk.IsWon ? "OK " + d.solution.Length + " moves (limit " + d.moveLimit + ")" : "NOT-WON"));
    }

    static void Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "tips") { Tips(int.Parse(args[1]), int.Parse(args[2])); return; }
        if (args.Length >= 2 && args[0] == "checkroute") { CheckRoute(int.Parse(args[1])); return; }
        if (args.Length >= 2 && args[0] == "warpstats") { WarpStats(int.Parse(args[1])); return; }
        if (args.Length >= 1 && args[0] == "mechs") { Mechs(); return; }
        if (args.Length >= 3 && args[0] == "ways") { Ways(int.Parse(args[1]), int.Parse(args[2]), args.Length > 3 ? int.Parse(args[3]) : 2); return; }
        if (args.Length >= 3 && args[0] == "opt") { Opt(int.Parse(args[1]), int.Parse(args[2])); return; }
        if (args.Length >= 4 && args[0] == "probe") { ProbeCmd(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3])); return; }
        if (args.Length >= 2 && args[0] == "trace") { Trace(int.Parse(args[1])); return; }
        if (args.Length >= 2 && args[0] == "steps") { Steps(int.Parse(args[1])); return; }
        if (args.Length >= 3 && args[0] == "climb") { Climb(int.Parse(args[1]), double.Parse(args[2])); return; }
        if (args.Length >= 1 && args[0] == "selftest") { SelfTest(); return; }
        if (args.Length >= 3 && args[0] == "replay")
        {
            foreach (LevelDefinition d in LevelLibrary.Range(int.Parse(args[1]), int.Parse(args[2])))
            {
                LevelSolver.SolveResult r = LevelSolver.Replay(d, d.solution);
                string stamp = "";
                if (d.solution != null)
                {
                    PuzzleState chk = new PuzzleState(d);
                    string bad0 = chk.Board.CheckStamps();
                    if (bad0 != null) stamp = " STAMP-PROBLEM at start: " + bad0;
                    for (int si = 0; si < d.solution.Length && stamp == ""; si++)
                    {
                        Move want = LevelSolver.Unpack(d.solution[si]);
                        List<Move> legal = new List<Move>(); chk.GenerateMoves(legal);
                        bool isLegal = false;
                        foreach (Move lm in legal) if (lm.block == want.block && lm.exit == want.exit && lm.dir == want.dir && lm.to.x == want.to.x && lm.to.y == want.to.y) { isLegal = true; break; }
                        if (!isLegal) { stamp = " ILLEGAL-MOVE at step " + (si + 1) + " (block " + want.block + " dir " + want.dir + " to " + want.to + (want.exit ? " exit" : "") + ")"; break; }
                        chk.Apply(want);
                        string bad = chk.Board.CheckStamps();
                        if (bad != null) stamp = " STAMP-PROBLEM after move " + (si + 1) + ": " + bad;
                    }
                }
                Console.WriteLine("L" + d.levelID + " REPLAY " + (r.solved ? "WON in " + r.moves + " (limit " + d.moveLimit + (r.moves <= d.moveLimit ? ")" : ") TOO LONG") : "FAIL (no solution stored or not winning)") + stamp);
            }
            return;
        }
        if (args.Length >= 3 && args[0] == "dbg") { Dbg(int.Parse(args[1]), int.Parse(args[2])); return; }
        if (args.Length >= 2 && args[0] == "mon") { Mon(int.Parse(args[1])); return; }
        if (args.Length >= 3 && args[0] == "search") { Search(int.Parse(args[1]), double.Parse(args[2]), args.Length > 3 ? int.Parse(args[3]) : 0, args.Length > 4 ? int.Parse(args[4]) : 0); return; }
        int from = args.Length > 1 ? int.Parse(args[0]) : 1;
        int to = args.Length > 1 ? int.Parse(args[1]) : 99;
        Verify(from, to);
    }
}


