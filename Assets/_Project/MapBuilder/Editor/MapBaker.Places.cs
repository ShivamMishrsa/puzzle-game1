using System;
using System.Collections.Generic;
using UnityEngine;

namespace ColorGateBlast.MapBuilder
{
    /// <summary>
    /// The fifteen different places on the level map: the building types (thatched huts, stone houses, igloos, log
    /// cabins, adobe and domed houses, a big barn, city blocks and shops, festival tents, chalets, brick houses, a
    /// warehouse) and every landmark and feature that stands in a village square (a windmill, a skating rink, a coffee
    /// patio, a fountain, a stage, an observatory, a clock tower, a Ferris wheel, a chapel, a station, a lighthouse...).
    /// Positions come from props.json ("house" with b = building type, "feat" with f = feature name).
    /// </summary>
    public static partial class MapBaker
    {
        // ------------------------------------------------------------------ helpers

        /// <summary>World point on the ground at map point (x, y up), raised by h.</summary>
        private static Vector3 G(WorldCtx ctx, float x, float y, float h = 0f) { return W3(x, y, Gh(ctx, x, y) + h); }

        /// <summary>A box standing on the ground: centre (x, y up), width along x, depth up the map, height.</summary>
        private static void GBox(WorldCtx ctx, Meshes m, Color c, float x, float y, float w, float d, float h0, float h1)
        {
            float g = Gh(ctx, x, y);
            MapBox(m, c, new Vector2(x, y), Vector2.right, w, d, g + h0, g + h1);
        }

        private static Color Tint(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }

        /// <summary>A dome of stacked rings (base centre b, radius r, height h), its rings a touch lighter towards the top.</summary>
        private static void Dome(Meshes m, Color c, Vector3 b, float r, float h, int rings = 6, float lighten = 0.06f)
        {
            for (int k = 0; k < rings; k++)
            {
                float a0 = k * Mathf.PI * 0.5f / rings, a1 = (k + 1) * Mathf.PI * 0.5f / rings;
                float r0 = r * Mathf.Cos(a0), r1 = Mathf.Max(0.05f, r * Mathf.Cos(a1)), y0 = h * Mathf.Sin(a0), y1 = h * Mathf.Sin(a1);
                Cyl(m, Tint(c, 1f + lighten * k / rings), b + Vector3.up * y0, Vector3.up * (y1 - y0), r0, r1, 18);
            }
        }

        /// <summary>The ground colour of a village square (and its yards) for its style.</summary>
        private static Color StyleDirt(string style, string theme)
        {
            switch (style)
            {
                case "fishing": return Hex("#E0CC9A");
                case "mountain": case "observatory": return Hex("#B9AE98");
                case "coffee": return Hex("#C99466");
                case "city": return Hex("#BDB7AC");
                case "festival": return Hex("#C9C08A");
                case "desert": return Hex("#E8CB92");
                case "chapel": return Hex("#D8CFBC");
                case "railway": return Hex("#A59A8C");
                case "harbour": return Hex("#AEB2B5");
            }
            return theme == "snow" ? Hex("#D9DFE6") : theme == "canyon" ? Hex("#DDB683") : Hex("#C8A877");
        }

        /// <summary>Paved styles get a stone tile pattern on the square.</summary>
        private static bool Paved(string style) { return style == "city" || style == "harbour" || style == "castle"; }

        // ------------------------------------------------------------------ buildings

        private static void Building(WorldCtx ctx, Meshes m, Prop p)
        {
            switch (p.b)
            {
                case "hut": Hut(ctx, m, p); return;
                case "igloo": Igloo(ctx, m, p); return;
                case "adobe": Adobe(ctx, m, p, false); return;
                case "dome": Adobe(ctx, m, p, true); return;
                case "block": Block(ctx, m, p, false); return;
                case "shop": Block(ctx, m, p, true); return;
                case "tent": Tent(ctx, m, p); return;
                case "barn": Barn(ctx, m, p); return;
                case "warehouse": Warehouse(ctx, m, p); return;
            }
            House(ctx, m, p);   // cottage, stone, brick, cabin, chalet: the gabled house with its own trim
            float x = p.x, yb = UpY(p.y), w = p.w, h = p.h;
            float wallH = h * 0.78f, g = Gh(ctx, x, yb), zf = yb / sinT - 0.6f;
            Color wall = Hex(p.wall);
            switch (p.b)
            {
                case "stone":   // a few stones standing out of the wall, and a stone step
                    for (int k = 0; k < 9; k++)
                    {
                        float sx = x - w * 0.42f + (k % 3) * w * 0.4f + (k / 3 % 2) * w * 0.12f, sy = g + 2.5f + (k / 3) * wallH * 0.3f;
                        Box(m, Tint(wall, 0.82f + (k % 2) * 0.08f), new Vector3(sx, sy, zf), new Vector3(w * 0.16f, 2.4f, 0.8f), 0f);
                    }
                    GBox(ctx, m, Hex("#8E8A80"), x, yb - 1.5f, 12f, 3f, 0f, 1.2f);
                    break;
                case "brick":   // courses of brick and a white sill
                    for (int r = 1; r < 6; r++) Box(m, Tint(wall, 0.84f), new Vector3(x, g + r * wallH / 6f, zf), new Vector3(w, 0.5f, 0.6f), 0f);
                    Box(m, Hex("#E9E4DA"), new Vector3(x, g + wallH * 0.98f, zf - 0.2f), new Vector3(w + 1f, 1.2f, 1f), 0f);
                    break;
                case "cabin":   // round logs across the front
                    for (int r = 0; r < 6; r++) Cyl(m, Tint(wall, r % 2 == 0 ? 0.92f : 1.06f), new Vector3(x - w * 0.5f - 1.5f, g + 1.6f + r * wallH / 6f, zf - 0.6f), new Vector3(w + 3f, 0, 0), 1.3f, 1.3f, 6);
                    break;
                case "chalet":  // a carved balcony and timber beams
                    Box(m, Hex("#7A4A24"), new Vector3(x, g + wallH * 0.62f, zf - 2.4f), new Vector3(w * 0.9f, 1f, 4.6f), 0f);
                    for (int k = 0; k < 6; k++) Box(m, Hex("#8B5A2B"), new Vector3(x - w * 0.42f + k * w * 0.168f, g + wallH * 0.62f + 2.4f, zf - 4.4f), new Vector3(0.9f, 4f, 0.9f), 0f);
                    Box(m, Hex("#8B5A2B"), new Vector3(x, g + wallH * 0.62f + 4.6f, zf - 4.4f), new Vector3(w * 0.9f, 0.9f, 0.9f), 0f);
                    foreach (float bx in new[] { -0.5f, 0.5f }) Box(m, Hex("#6B4423"), new Vector3(x + bx * w, g + wallH * 0.5f, zf - 0.3f), new Vector3(1.6f, wallH, 1.2f), 0f);
                    break;
            }
        }

        /// <summary>A round hut with a thatched cone roof (the fishing village).</summary>
        private static void Hut(WorldCtx ctx, Meshes m, Prop p)
        {
            float x = p.x, yb = UpY(p.y), r = p.w * 0.42f, wallH = p.h * 0.72f;
            Vector3 b = G(ctx, x, yb + r * 0.6f);
            Cyl(m, Hex(p.wall), b, Vector3.up * wallH, r, r, 12);
            for (int k = 0; k < 3; k++) Cyl(m, Tint(Hex(p.wall), 0.86f), b + Vector3.up * (2f + k * wallH * 0.3f), Vector3.up * 0.8f, r + 0.2f, r + 0.2f, 12);
            Cone(m, Hex(p.roof), b + Vector3.up * (wallH - 1f), r * 1.35f, p.h * 0.9f, 12, 0.3f);
            Cone(m, Tint(Hex(p.roof), 0.86f), b + Vector3.up * (wallH - 1.5f), r * 1.38f, 2f, 12, 0.6f);
            Vector3 front = b + new Vector3(0, 0, -r - 0.2f);
            Box(m, Hex("#5A3A1E"), front + Vector3.up * 5.5f, new Vector3(7f, 11f, 0.8f), 0f);
            Box(m, Hex("#FFE59A"), front + new Vector3(r * 0.55f, wallH * 0.6f, 0.4f), new Vector3(4.5f, 4f, 0.6f), 0f, 0.6f);
            ctx.ao.Add(new Vector3(x, yb + r * 0.6f, r * 1.5f));
        }

        /// <summary>An igloo of snow blocks with its entrance tunnel.</summary>
        private static void Igloo(WorldCtx ctx, Meshes m, Prop p)
        {
            float x = p.x, yb = UpY(p.y), r = p.w * 0.46f;
            Vector3 b = G(ctx, x, yb + r * 0.7f);
            Dome(m, Hex("#D6E4EE"), b, r, r * 0.82f, 7, 0.1f);
            for (int k = 1; k < 4; k++)
            {
                float hy = k * r * 0.82f / 4f, rr = r * Mathf.Sqrt(1f - (hy / (r * 0.82f)) * (hy / (r * 0.82f)));
                Cyl(m, Hex("#A9BED0"), b + Vector3.up * hy, Vector3.up * 0.45f, rr + 0.12f, rr * 0.98f + 0.12f, 16);
            }
            Vector3 t = b + new Vector3(0, 0, -r * 0.9f);
            Cyl(m, Hex("#EEF3F7"), t + new Vector3(0, 3.4f, 4f), new Vector3(0, 0, -9f), 4.4f, 4.4f, 10);
            Box(m, Hex("#4A5A68"), t + new Vector3(0, 3f, -5.2f), new Vector3(4.4f, 5.6f, 0.5f), 0f);
            ctx.ao.Add(new Vector3(x, yb + r * 0.7f, r * 1.4f));
        }

        /// <summary>A flat-roofed adobe house with beam ends and a parapet, or the same under a painted dome.</summary>
        private static void Adobe(WorldCtx ctx, Meshes m, Prop p, bool dome)
        {
            float x = p.x, yb = UpY(p.y), w = p.w, h = p.h * 0.95f, depth = w * 0.7f;
            float g = Gh(ctx, x, yb), zc = yb / sinT + depth * 0.5f, zf = yb / sinT;
            Color wall = Hex(p.wall);
            Box(m, wall, new Vector3(x, g + h * 0.5f, zc), new Vector3(w, h, depth), 0f);
            Box(m, Tint(wall, 0.9f), new Vector3(x, g + h + 1f, zc), new Vector3(w + 1.4f, 2f, depth + 1.4f), 0f);
            for (int k = 0; k < 4; k++) Cyl(m, Hex("#7A4A24"), new Vector3(x - w * 0.36f + k * w * 0.24f, g + h - 2.6f, zf + 0.5f), new Vector3(0, 0, -3f), 0.8f, 0.8f, 6);
            Box(m, Hex("#6B4423"), new Vector3(x, g + 6f, zf - 0.3f), new Vector3(7f, 12f, 0.8f), 0f);
            Cyl(m, Tint(wall, 0.9f), new Vector3(x - 3.5f, g + 12f, zf - 0.3f), new Vector3(7f, 0, 0), 1.2f, 1.2f, 8);
            foreach (float wx in new[] { x - w * 0.32f, x + w * 0.3f }) Box(m, Hex("#4A3426"), new Vector3(wx, g + h * 0.62f, zf - 0.3f), new Vector3(5.5f, 5.5f, 0.6f), 0f);
            if (dome)
            {
                Cyl(m, Tint(wall, 0.85f), new Vector3(x, g + h + 1.5f, zc), Vector3.up * 3f, w * 0.33f, w * 0.33f, 14);
                Dome(m, Hex(p.roof), new Vector3(x, g + h + 4.4f, zc), w * 0.32f, w * 0.3f);
                Cyl(m, Hex("#F2B91E"), new Vector3(x, g + h + 4.4f + w * 0.3f, zc), Vector3.up * 3f, 0.5f, 0.2f, 5);
            }
            else { Box(m, Hex("#B5652B"), new Vector3(x + w * 0.2f, g + h + 3f, zc + depth * 0.2f), new Vector3(w * 0.3f, 2.4f, depth * 0.4f), 0f); }   // a rooftop shelter
            for (int k = 0; k < 3; k++) Blob(m, Hex(new[] { "#E5603A", "#F2B91E", "#5EA243" }[k]), new Vector3(x - w * 0.5f + 3 + k * 4.2f, g + 1.4f, zf - 1.6f), Vector3.one * 1.7f, k + x, 0.1f);
            ctx.ao.Add(new Vector3(x, yb + 4f, w * 0.8f));
        }

        /// <summary>A city block: three or four storeys under a flat roof, a grid of windows, a door and a rooftop tank; a
        /// shop has a striped awning over a shop window on the ground floor.</summary>
        private static void Block(WorldCtx ctx, Meshes m, Prop p, bool shop)
        {
            float x = p.x, yb = UpY(p.y), w = p.w, depth = w * 0.7f;
            int floors = shop ? 2 : 3 + (int)(Mathf.Abs(x * 7f + yb) % 2f);
            float fh = 11f, h = floors * fh;
            h = Mathf.Min(h, Mathf.Max(fh * 2f, MaxHeightClearOfTrail(x, yb + depth * sinT, h, 26f)));
            floors = Mathf.Max(2, Mathf.RoundToInt(h / fh)); h = floors * fh;
            float g = Gh(ctx, x, yb), zc = yb / sinT + depth * 0.5f, zf = yb / sinT - 0.3f;
            Color wall = Hex(p.wall);
            Box(m, wall, new Vector3(x, g + h * 0.5f, zc), new Vector3(w, h, depth), 0f);
            Box(m, Tint(wall, 0.8f), new Vector3(x, g + h + 0.8f, zc), new Vector3(w + 1.2f, 1.6f, depth + 1.2f), 0f);
            for (int f = 0; f < floors; f++) Box(m, Tint(wall, 0.88f), new Vector3(x, g + f * fh + 0.4f, zf), new Vector3(w + 0.4f, 0.8f, 0.8f), 0f);
            int cols = Mathf.Max(2, Mathf.RoundToInt(w / 11f));
            for (int f = shop ? 1 : 0; f < floors; f++)
                for (int k = 0; k < cols; k++)
                {
                    float wx = x - w * 0.5f + (k + 0.5f) * w / cols;
                    if (f == 0 && k == cols / 2) continue;   // the door
                    Box(m, Hex("#5A6B78"), new Vector3(wx, g + f * fh + 6f, zf), new Vector3(5.6f, 6.4f, 0.7f), 0f);
                    Box(m, (k + f) % 3 == 0 ? Hex("#FFE59A") : Hex("#BFD8E6"), new Vector3(wx, g + f * fh + 6f, zf - 0.3f), new Vector3(4.4f, 5.2f, 0.6f), 0f, 0.7f);
                }
            Box(m, Hex("#4A3426"), new Vector3(x, g + 5f, zf - 0.2f), new Vector3(6f, 10f, 0.8f), 0f);
            if (shop)
            {
                Box(m, Hex("#BFD8E6"), new Vector3(x - w * 0.27f, g + 4.6f, zf - 0.3f), new Vector3(w * 0.36f, 6.4f, 0.6f), 0f, 0.7f);
                Box(m, Hex("#BFD8E6"), new Vector3(x + w * 0.27f, g + 4.6f, zf - 0.3f), new Vector3(w * 0.36f, 6.4f, 0.6f), 0f, 0.7f);
                string[] stripe = { p.roof, "#F7F1E7" };
                int n = Mathf.Max(4, Mathf.RoundToInt(w / 4f));
                for (int k = 0; k < n; k++)
                    Box(m, Hex(stripe[k % 2]), new Vector3(x - w * 0.5f + (k + 0.5f) * w / n, g + fh - 1.4f, zf - 2.4f), new Vector3(w / n, 0.8f, 5f), 0f);
                Box(m, Hex("#F2B91E"), new Vector3(x, g + fh + 2.6f, zf - 0.4f), new Vector3(w * 0.5f, 3f, 0.6f), 0f);
            }
            else
            {
                Cyl(m, Hex("#8A7A6A"), new Vector3(x + w * 0.25f, g + h + 1.6f, zc + depth * 0.15f), Vector3.up * 6f, 3f, 3f, 8);
                Cone(m, Hex("#6A5A4A"), new Vector3(x + w * 0.25f, g + h + 7.6f, zc + depth * 0.15f), 3.4f, 2.4f, 8, 0f);
                Box(m, Hex("#9AA2AA"), new Vector3(x - w * 0.22f, g + h + 2.4f, zc), new Vector3(6f, 3f, 5f), 0f);
            }
            ctx.ao.Add(new Vector3(x, yb + 4f, w * 0.85f));
        }

        /// <summary>A striped festival tent with a pennant on top.</summary>
        private static void Tent(WorldCtx ctx, Meshes m, Prop p)
        {
            float x = p.x, yb = UpY(p.y), r = p.w * 0.5f, h = p.h * 1.1f;
            Vector3 b = G(ctx, x, yb + r * 0.6f);
            Color a = Hex(p.roof), c = Hex("#F7F1E7");
            const int seg = 12;
            Vector3 top = b + Vector3.up * h;
            for (int s = 0; s < seg; s++)
            {
                float a0 = s * Mathf.PI * 2f / seg, a1 = (s + 1) * Mathf.PI * 2f / seg;
                Vector3 p0 = b + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), p1 = b + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                m.Tri(Quantize(s % 2 == 0 ? a : c), p0, top, p1);
            }
            Cyl(m, Hex("#6B4423"), top - Vector3.up * 0.5f, Vector3.up * 5f, 0.4f, 0.4f, 5);
            m.Tri2(Quantize(Hex("#F2B91E")), top + Vector3.up * 4.5f, top + new Vector3(4f, 3.4f, 0), top + Vector3.up * 2.4f);
            Box(m, Hex("#4A3426"), b + new Vector3(0, 3.5f, -r * 0.93f), new Vector3(5f, 7f, 0.6f), 0f);
            ctx.ao.Add(new Vector3(x, yb + r * 0.6f, r * 1.4f));
        }

        /// <summary>The big red barn with white trim and a crossed door.</summary>
        private static void Barn(WorldCtx ctx, Meshes m, Prop p)
        {
            Prop q = new Prop { k = p.k, x = p.x, y = p.y, w = p.w, h = p.h, wall = "#B8402E", roof = "#5A5F66", snow = p.snow };
            House(ctx, m, q);
            float x = p.x, yb = UpY(p.y), w = p.w, h = p.h, g = Gh(ctx, x, yb), zf = yb / sinT - 0.8f, wallH = h * 0.78f;
            Box(m, Hex("#F7F1E7"), new Vector3(x, g + 7.5f, zf), new Vector3(14f, 15f, 0.8f), 0f);
            Box(m, Hex("#B8402E"), new Vector3(x, g + 7.5f, zf - 0.2f), new Vector3(11.6f, 12.6f, 0.8f), 0f);
            foreach (float s in new[] { 1f, -1f }) Box(m, Hex("#F7F1E7"), new Vector3(x, g + 7.5f, zf - 0.6f), new Vector3(1.2f, 16f, 0.6f), s * 40f);
            foreach (float s in new[] { -0.5f, 0.5f }) Box(m, Hex("#F7F1E7"), new Vector3(x + s * w, g + wallH * 0.5f, zf), new Vector3(1.4f, wallH, 1f), 0f);
            Box(m, Hex("#F7F1E7"), new Vector3(x, g + wallH, zf), new Vector3(w + 1f, 1.2f, 1f), 0f);
            Box(m, Hex("#E2C25A"), new Vector3(x, g + wallH + h * 0.25f, zf - 0.4f), new Vector3(6f, 5f, 0.6f), 0f);   // hay in the loft door
        }

        /// <summary>A long harbour warehouse: low walls, a shallow roof and two big doors.</summary>
        private static void Warehouse(WorldCtx ctx, Meshes m, Prop p)
        {
            float x = p.x, yb = UpY(p.y), w = p.w * 1.2f, h = p.h * 0.8f, depth = p.w * 0.62f;
            float g = Gh(ctx, x, yb), zc = yb / sinT + depth * 0.5f, zf = yb / sinT - 0.3f;
            Box(m, Hex("#9AA2AA"), new Vector3(x, g + h * 0.5f, zc), new Vector3(w, h, depth), 0f);
            Box(m, Hex(p.roof), new Vector3(x, g + h + 1.4f, zc), new Vector3(w + 2f, 2.8f, depth + 2f), 0f);
            foreach (float dx in new[] { -0.24f, 0.24f }) { Box(m, Hex("#C0503A"), new Vector3(x + dx * w, g + h * 0.4f, zf), new Vector3(w * 0.3f, h * 0.8f, 0.8f), 0f); }
            for (int k = 0; k < 6; k++) Box(m, Hex("#7E868E"), new Vector3(x - w * 0.5f + (k + 0.5f) * w / 6f, g + h - 2f, zf - 0.2f), new Vector3(0.6f, 3f, 0.6f), 0f);
            ctx.ao.Add(new Vector3(x, yb + 4f, w * 0.7f));
        }

        // ------------------------------------------------------------------ the farm square (the original village)

        private static void FarmWell(WorldCtx ctx, Meshes m, float x, float y)
        {
            Vector3 wb = G(ctx, x, y);
            Cyl(m, Hex("#9AA2AA"), wb, Vector3.up * 7f, 8f, 8f, 12);
            Cyl(m, Hex("#4E6B78"), wb + Vector3.up * 6.6f, Vector3.up * 0.5f, 6.4f, 6.4f, 12);
            Box(m, Hex("#6B4423"), wb + new Vector3(-7.5f, 12f, 0), new Vector3(1.8f, 12f, 1.8f), 0f);
            Box(m, Hex("#6B4423"), wb + new Vector3(7.5f, 12f, 0), new Vector3(1.8f, 12f, 1.8f), 0f);
            Box(m, Hex("#B5652B"), wb + new Vector3(0, 19f, 0), new Vector3(20f, 2f, 13f), 0f);
        }

        private static void Woodpile(WorldCtx ctx, Meshes m, float x, float y)
        {
            Vector3 lb = G(ctx, x, y);
            for (int r = 0; r < 3; r++) for (int k = 0; k < 3 - r; k++) Cyl(m, Hex("#9C6A3A"), lb + new Vector3(-7 + k * 4.4f + r * 2.2f, 2f + r * 3.6f, -6f), new Vector3(0, 0, 12f), 2f, 2f, 7);
        }

        private static void Haystack(WorldCtx ctx, Meshes m, float x, float y)
        {
            Vector3 hb = G(ctx, x, y);
            Blob(m, Hex("#E2C25A"), hb + Vector3.up * 5f, new Vector3(9f, 8f, 7f), x, 0.12f);
            Cone(m, Hex("#D4B04A"), hb + Vector3.up * 10f, 5f, 5f, 8, y, false);
        }

        private static void GardenPlants(WorldCtx ctx, Meshes m, float x0, float y0, int cols, int rows)
        {
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < cols; k++)
                {
                    Vector3 pb = G(ctx, x0 + k * 8, y0 + r * 8);
                    bool tomato = (r + k) % 3 == 0;
                    Blob(m, Hex(tomato ? "#4E8A3C" : "#5EA243"), pb + Vector3.up * 2f, new Vector3(2.6f, 2.2f, 2.6f), k + r * 7 + x0, 0.18f);
                    if (tomato) Blob(m, Hex("#E5603A"), pb + new Vector3(1.4f, 3f, -1.4f), Vector3.one * 1.1f, k, 0.05f, 0.4f);
                }
        }

        /// <summary>A fenced pen: posts all round, two rails, a water trough and a hay rack (x0, y0 = lower left corner).</summary>
        private static void Pen(WorldCtx ctx, Meshes m, float x0, float y0, float w, float d)
        {
            Func<float, float, Vector3> L = (u, v) => G(ctx, x0 + u, y0 + v);
            for (float u = 0; u <= w + 0.1f; u += w / 6f) { Box(m, Hex("#8B5A2B"), L(u, 0) + Vector3.up * 3.5f, new Vector3(1.6f, 7f, 1.6f), 0f); Box(m, Hex("#8B5A2B"), L(u, d) + Vector3.up * 3.5f, new Vector3(1.6f, 7f, 1.6f), 0f); }
            for (float v = 0; v <= d + 0.1f; v += d / 5f) { Box(m, Hex("#8B5A2B"), L(0, v) + Vector3.up * 3.5f, new Vector3(1.6f, 7f, 1.6f), 0f); Box(m, Hex("#8B5A2B"), L(w, v) + Vector3.up * 3.5f, new Vector3(1.6f, 7f, 1.6f), 0f); }
            foreach (float hgt in new[] { 2.6f, 5.6f })
            {
                Vector3 a0 = L(0, 0), a1 = L(w, 0), b0 = L(0, d), b1 = L(w, d);
                Box(m, Hex("#A0703C"), (a0 + a1) * 0.5f + Vector3.up * hgt, new Vector3(a1.x - a0.x, 0.8f, 0.8f), 0f);
                Box(m, Hex("#A0703C"), (b0 + b1) * 0.5f + Vector3.up * hgt, new Vector3(b1.x - b0.x, 0.8f, 0.8f), 0f);
                Box(m, Hex("#A0703C"), (a0 + b0) * 0.5f + Vector3.up * hgt, new Vector3(0.8f, 0.8f, b0.z - a0.z), 0f);
                Box(m, Hex("#A0703C"), (a1 + b1) * 0.5f + Vector3.up * hgt, new Vector3(0.8f, 0.8f, b1.z - a1.z), 0f);
            }
            Box(m, Hex("#8B5A2B"), L(w * 0.68f, 6) + Vector3.up * 1.6f, new Vector3(16f, 3.2f, 5f), 0f);
            Box(m, Hex("#5A9BC4"), L(w * 0.68f, 6) + Vector3.up * 3.3f, new Vector3(14f, 0.4f, 3.6f), 0f, 0.8f);
            Box(m, Hex("#D9B85A"), L(6, d - 6) + Vector3.up * 2f, new Vector3(8f, 4f, 6f), 0f);
        }

        private static void Fence(WorldCtx ctx, Meshes m, float x0, float vb)
        {
            Func<float, float, Vector3> L = (u, w) => G(ctx, x0 + u, vb + w);
            for (float u = 6; u < 158; u += 12)
            {
                if (u > 70 && u < 92) continue;
                Box(m, Hex("#8B5A2B"), L(u, 18) + Vector3.up * 4f, new Vector3(1.8f, 8f, 1.8f), 0f);
            }
            foreach (float[] seg in new[] { new[] { 4f, 70f }, new[] { 92f, 158f } })
                foreach (float hgt in new[] { 3f, 6.2f })
                {
                    Vector3 a = L(seg[0], 18), b = L(seg[1], 18);
                    Box(m, Hex("#A0703C"), (a + b) * 0.5f + Vector3.up * hgt, new Vector3(b.x - a.x, 0.9f, 0.9f), 0f);
                }
        }

        /// <summary>Does this style keep the farm's rail fence along the front of its square?</summary>
        private static bool StyleFence(string style)
        {
            return style == null || style == "" || style == "farm" || style == "mountain" || style == "harvest" || style == "coffee" || style == "observatory" || style == "chapel" || style == "fishing";
        }

        // ------------------------------------------------------------------ features of the squares

        private static void Feature(WorldCtx ctx, Meshes m, Prop f)
        {
            float x = f.x, y = UpY(f.y), w = f.w, d = f.h;
            rng = new System.Random(PosSeed(x, y, f.f));
            switch (f.f)
            {
                case "well": FarmWell(ctx, m, x, y); break;
                case "woodpile": Woodpile(ctx, m, x, y); break;
                case "haystack": Haystack(ctx, m, x, y); break;
                case "garden": GardenPlants(ctx, m, x - w * 0.5f + 4f, y - d * 0.5f + 3f, Mathf.RoundToInt(w / 8f), Mathf.RoundToInt(d / 8f)); break;
                case "pen": Pen(ctx, m, x - w * 0.5f, y - d * 0.5f, w, d); break;

                case "nets":   // two poles with a fishing net hung out to dry
                {
                    float s = w > 0 ? w : 28f;
                    foreach (float dx in new[] { -s * 0.5f, s * 0.5f }) Cyl(m, Hex("#7A4A24"), G(ctx, x + dx, y), Vector3.up * 16f, 0.9f, 0.8f, 6);
                    for (int k = 0; k <= 5; k++) Box(m, Hex("#5E7A6A"), G(ctx, x, y, 4f + k * 2.2f), new Vector3(s, 0.35f, 0.35f), 0f);
                    for (int k = 0; k <= 8; k++) Box(m, Hex("#5E7A6A"), G(ctx, x - s * 0.5f + k * s / 8f, y, 9.5f), new Vector3(0.35f, 11f, 0.35f), 0f);
                    Blob(m, Hex("#F2B91E"), G(ctx, x + s * 0.2f, y, 6f), Vector3.one * 1.3f, x, 0.05f);   // a float
                    break;
                }
                case "fishrack":   // a drying rack hung with silver fish
                {
                    float s = w > 0 ? w : 44f;
                    foreach (float dx in new[] { -s * 0.5f, 0f, s * 0.5f }) Cyl(m, Hex("#7A4A24"), G(ctx, x + dx, y), Vector3.up * 11f, 0.8f, 0.8f, 6);
                    Box(m, Hex("#8B5A2B"), G(ctx, x, y, 11f), new Vector3(s, 0.9f, 0.9f), 0f);
                    for (int k = 0; k < 12; k++) Box(m, Hex(k % 3 == 0 ? "#C8CDD2" : "#9AA8B2"), G(ctx, x - s * 0.46f + k * s * 0.084f, y, 8.4f), new Vector3(1.6f, 4.4f, 0.8f), 0f, 0.6f);
                    break;
                }
                case "boat": Boat(ctx, m, x, y, w > 0 ? w : 28f, f.flip); break;
                case "barrels":
                    for (int k = 0; k < 3; k++) Cyl(m, Hex("#8B5A2B"), G(ctx, x + (k - 1) * 6f, y + (k % 2) * 3f), Vector3.up * 7f, 2.6f, 2.6f, 10);
                    break;

                case "windmill":
                {
                    const float H = 40f;   // fixed: the sails the game draws turn on the axle at this height
                    Vector3 b = G(ctx, x, y);
                    Cyl(m, Hex("#E8E2D6"), b, Vector3.up * H, 12f, 7.5f, 12);
                    for (int k = 1; k < 4; k++) Cyl(m, Hex("#D2CABA"), b + Vector3.up * (k * H / 4f), Vector3.up * 0.7f, 9.6f - k * 0.75f, 9.6f - k * 0.75f, 10);
                    Cone(m, Hex("#8E3A2A"), b + Vector3.up * (H - 0.5f), 8f, 9f, 10, 0f);
                    Box(m, Hex("#6B4423"), b + new Vector3(0, 5f, -9.4f), new Vector3(5f, 10f, 0.8f), 0f);
                    Box(m, Hex("#FFE59A"), b + new Vector3(0, H * 0.6f, -7.6f), new Vector3(3.4f, 3.4f, 0.6f), 0f, 0.6f);
                    Cyl(m, Hex("#5A3A1E"), b + new Vector3(0, H - 2f, -6f), new Vector3(0, 0, -4f), 1.4f, 1.4f, 8);   // the axle (the sails turn in the game)
                    ctx.ao.Add(new Vector3(x, y, 14f));
                    break;
                }
                case "terraces":   // stepped fields with stone walls, each with a row of crops
                    for (int k = 0; k < 4; k++)
                    {
                        float ty = y - d * 0.5f + k * d / 4f + d / 8f;
                        GBox(ctx, m, Hex("#8E8A80"), x, ty - d / 8f + 0.6f, w, 1.4f, 0f, 1.2f + k * 1.1f);
                        GBox(ctx, m, Hex(k % 2 == 0 ? "#7FA24E" : "#93B25A"), x, ty, w - 2f, d / 4f - 1.4f, 0f, 0.8f + k * 1.1f);
                        for (int c = 0; c < 6; c++) Blob(m, Hex(k % 2 == 0 ? "#5E8A34" : "#D9B04A"), G(ctx, x - w * 0.42f + c * w * 0.168f, ty, 2.2f + k * 1.1f), new Vector3(2.4f, 1.8f, 2f), c + k * 7 + x, 0.2f);
                    }
                    break;
                case "rink":   // the frozen pond is painted on the ground; snow heaped along its rim
                    for (int k = 0; k < 16; k++)
                    {
                        float a = k * Mathf.PI * 2f / 16f;
                        Blob(m, Hex("#F4F8FB"), G(ctx, x + Mathf.Cos(a) * w * 0.53f, y + Mathf.Sin(a) * d * 0.55f, 1f), new Vector3(3.6f, 2f, 3f), k + x, 0.25f, 0.3f);
                    }
                    break;
                case "snowman":
                {
                    Vector3 b = G(ctx, x, y);
                    Blob(m, Hex("#F7FAFC"), b + Vector3.up * 4f, Vector3.one * 4.6f, x, 0.05f, 0.3f);
                    Blob(m, Hex("#F7FAFC"), b + Vector3.up * 10f, Vector3.one * 3.4f, x + 1, 0.05f, 0.3f);
                    Blob(m, Hex("#F7FAFC"), b + Vector3.up * 14.6f, Vector3.one * 2.5f, x + 2, 0.05f, 0.3f);
                    Cyl(m, Hex("#2B2B2E"), b + Vector3.up * 16.6f, Vector3.up * 3.4f, 1.8f, 1.8f, 8);
                    Cyl(m, Hex("#2B2B2E"), b + Vector3.up * 16.6f, Vector3.up * 0.4f, 3f, 3f, 8);
                    Cyl(m, Hex("#E5803A"), b + new Vector3(0, 14.6f, -2.2f), new Vector3(0, -0.4f, -2.6f), 0.6f, 0.1f, 6);
                    Box(m, Hex("#E5432F"), b + new Vector3(0, 12.2f, 0), new Vector3(6f, 1.2f, 5f), 0f);
                    break;
                }
                case "sled":
                    GBox(ctx, m, Hex("#C0503A"), x, y, 12f, 5f, 1.4f, 2.8f);
                    foreach (float dy in new[] { -2.4f, 2.4f }) GBox(ctx, m, Hex("#6B4423"), x, y + dy, 13f, 0.8f, 0f, 1.4f);
                    break;
                case "firepit":
                {
                    for (int k = 0; k < 9; k++) { float a = k * Mathf.PI * 2f / 9f; Blob(m, Hex("#8E8A80"), G(ctx, x + Mathf.Cos(a) * 5f, y + Mathf.Sin(a) * 3.6f, 1f), new Vector3(1.8f, 1.3f, 1.6f), k + x, 0.2f); }
                    Vector3 b = G(ctx, x, y);
                    Cyl(m, Hex("#6B4423"), b + new Vector3(-3.6f, 1.2f, -1f), new Vector3(7.2f, 1.6f, 2f), 0.9f, 0.9f, 6);
                    Cyl(m, Hex("#7A4A24"), b + new Vector3(3.4f, 1.2f, -1.4f), new Vector3(-6.8f, 1.6f, 2.6f), 0.9f, 0.9f, 6);
                    Blob(m, Hex("#E5603A"), b + Vector3.up * 1.6f, new Vector3(2.6f, 1f, 2f), x, 0.2f, 0.4f);
                    break;
                }
                case "coffee":   // rows of glossy coffee bushes with red cherries
                    for (int r = 0; r < 4; r++)
                        for (int k = 0; k < 6; k++)
                        {
                            Vector3 pb = G(ctx, x - w * 0.42f + k * w * 0.168f, y - d * 0.4f + r * d * 0.27f);
                            Blob(m, Hex(k % 2 == 0 ? "#2E6B34" : "#3A7A3E"), pb + Vector3.up * 3.6f, new Vector3(3.6f, 3.6f, 3.2f), k + r * 7 + x, 0.18f, 0.35f);
                            for (int c = 0; c < 3; c++) Blob(m, Hex("#D8342A"), pb + new Vector3(-1.6f + c * 1.6f, 3f + (c % 2) * 1.6f, -2.6f), Vector3.one * 0.7f, c, 0.05f, 0.5f);
                        }
                    break;
                case "patio":   // the beans are painted on the ground; a low border and two rakes
                    foreach (float s in new[] { -1f, 1f }) { GBox(ctx, m, Hex("#A8743F"), x, y + s * d * 0.5f, w, 1f, 0f, 1f); GBox(ctx, m, Hex("#A8743F"), x + s * w * 0.5f, y, 1f, d, 0f, 1f); }
                    break;
                case "cafe":   // a round table under a striped umbrella, two chairs
                {
                    Vector3 b = G(ctx, x, y);
                    Cyl(m, Hex("#9AA2AA"), b, Vector3.up * 5f, 0.5f, 0.5f, 6);
                    Cyl(m, Hex("#F7F1E7"), b + Vector3.up * 5f, Vector3.up * 0.6f, 4f, 4f, 10);
                    Cyl(m, Hex("#7A4A24"), b, Vector3.up * 14f, 0.35f, 0.35f, 5);
                    const int seg = 10;
                    Vector3 top = b + Vector3.up * 16.5f;
                    for (int s = 0; s < seg; s++)
                    {
                        float a0 = s * Mathf.PI * 2f / seg, a1 = (s + 1) * Mathf.PI * 2f / seg;
                        m.Tri(Quantize(Hex(s % 2 == 0 ? "#2FA39A" : "#F7F1E7")), b + new Vector3(Mathf.Cos(a0) * 9f, 13.5f, Mathf.Sin(a0) * 9f), top, b + new Vector3(Mathf.Cos(a1) * 9f, 13.5f, Mathf.Sin(a1) * 9f));
                    }
                    foreach (float dx in new[] { -6f, 6f }) { GBox(ctx, m, Hex("#B5652B"), x + dx, y, 3f, 3f, 2.4f, 3.2f); GBox(ctx, m, Hex("#B5652B"), x + dx * 1.15f, y, 0.8f, 3f, 2.4f, 7f); }
                    break;
                }
                case "sacks":
                    for (int k = 0; k < 5; k++) Blob(m, Hex(k % 2 == 0 ? "#D9C48E" : "#C9B07A"), G(ctx, x + (k % 3 - 1) * 5f, y + (k / 3) * 3f, 2.4f + (k / 3) * 3f), new Vector3(3f, 2.4f, 2.4f), k + x, 0.12f);
                    break;
                case "pumpkins":
                    for (int k = 0; k < 14; k++)
                    {
                        float px = x - w * 0.42f + (k % 5) * w * 0.21f + (k / 5 % 2) * 4f, py = y - d * 0.36f + (k / 5) * d * 0.33f;
                        Blob(m, Hex("#5E8A34"), G(ctx, px - 2.6f, py + 1f, 1f), new Vector3(2.6f, 1f, 2f), k + x, 0.3f);
                        Blob(m, Hex(k % 4 == 0 ? "#F2A42E" : "#E5803A"), G(ctx, px, py, 2.2f), new Vector3(2.8f, 2.2f, 2.6f), k + x, 0.08f, 0.3f);
                        Cyl(m, Hex("#5E8A34"), G(ctx, px, py, 4f), Vector3.up * 1.2f, 0.4f, 0.3f, 5);
                    }
                    break;
                case "scarecrow":
                {
                    Vector3 b = G(ctx, x, y);
                    Cyl(m, Hex("#7A4A24"), b, Vector3.up * 17f, 0.6f, 0.6f, 5);
                    Box(m, Hex("#7A4A24"), b + Vector3.up * 12f, new Vector3(14f, 0.9f, 0.9f), 0f);
                    Box(m, Hex("#3E6FA8"), b + Vector3.up * 10.5f, new Vector3(6f, 6f, 2.4f), 0f);
                    Box(m, Hex("#D9B04A"), b + new Vector3(-6.2f, 11.6f, 0), new Vector3(2f, 1.4f, 1.4f), 0f); Box(m, Hex("#D9B04A"), b + new Vector3(6.2f, 11.6f, 0), new Vector3(2f, 1.4f, 1.4f), 0f);
                    Blob(m, Hex("#E8D2A0"), b + Vector3.up * 15.6f, Vector3.one * 2.2f, x, 0.05f);
                    Cyl(m, Hex("#C9A24A"), b + Vector3.up * 17f, Vector3.up * 0.4f, 3.6f, 3.6f, 8); Cone(m, Hex("#B8902E"), b + Vector3.up * 17.3f, 2f, 2.4f, 8, 0f);
                    break;
                }
                case "orchard":
                    for (int k = 0; k < 4; k++)
                    {
                        float tx = x - w * 0.3f + (k % 2) * w * 0.6f, ty = y - d * 0.25f + (k / 2) * d * 0.5f;
                        Vector3 b = G(ctx, tx, ty);
                        Cyl(m, Hex("#6B4423"), b, Vector3.up * 8f, 1.4f, 1f, 6);
                        Blob(m, Hex(k % 2 == 0 ? "#4E8A3C" : "#5C9C46"), b + Vector3.up * 12f, new Vector3(8f, 6.4f, 7f), k + x, 0.15f);
                        for (int c = 0; c < 6; c++) Blob(m, Hex("#D8342A"), b + new Vector3(Mathf.Cos(c * 1.1f) * 6f, 10f + (c % 3) * 2.4f, -4f + Mathf.Sin(c * 1.1f) * 2f), Vector3.one * 1f, c, 0.05f, 0.5f);
                        ctx.ao.Add(new Vector3(tx, ty, 9f));
                    }
                    for (int k = 0; k < 3; k++) GBox(ctx, m, Hex("#A0703C"), x - 10f + k * 9f, y - d * 0.45f, 6f, 4f, 0f, 3.6f);   // crates of apples
                    break;
                case "leafpile":
                    for (int k = 0; k < 6; k++) Blob(m, Hex(new[] { "#D8662A", "#E5A23A", "#B8401E" }[k % 3]), G(ctx, x + (k % 3 - 1) * 3.4f, y + (k / 3) * 2f, 1.6f + (k / 3) * 1.4f), new Vector3(3.6f, 2f, 3f), k + x, 0.3f);
                    break;

                case "fountain":
                {
                    Vector3 b = G(ctx, x, y);
                    Cyl(m, Hex("#C8C2B6"), b, Vector3.up * 3.6f, 11f, 11f, 16);
                    Cyl(m, Hex("#5FA8C8"), b + Vector3.up * 3.2f, Vector3.up * 0.5f, 9.6f, 9.6f, 16);
                    Cyl(m, Hex("#D2CCC0"), b, Vector3.up * 8f, 1.8f, 1.4f, 8);
                    Cyl(m, Hex("#D2CCC0"), b + Vector3.up * 8f, Vector3.up * 1.4f, 4.6f, 4.6f, 12);
                    Cyl(m, Hex("#7FC0DA"), b + Vector3.up * 9.2f, Vector3.up * 0.3f, 3.8f, 3.8f, 12);
                    break;
                }
                case "park":   // the lawn is painted; benches and two round trees
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 b = G(ctx, x - w * 0.3f + k * w * 0.6f, y + d * 0.2f);
                        Cyl(m, Hex("#6B4423"), b, Vector3.up * 7f, 1.2f, 1f, 6);
                        Blob(m, Hex("#4E8A3C"), b + Vector3.up * 10f, new Vector3(6f, 5.4f, 5.6f), k + x, 0.12f);
                        ctx.ao.Add(new Vector3(x - w * 0.3f + k * w * 0.6f, y + d * 0.2f, 7f));
                    }
                    Bench(ctx, m, x - 12f, y - d * 0.25f); Bench(ctx, m, x + 12f, y - d * 0.25f);
                    break;
                case "bench": Bench(ctx, m, x, y); break;
                case "market":   // a row of market stalls under striped canopies, piled with produce
                {
                    string[][] cols = { new[] { "#E5432F", "#F7F1E7" }, new[] { "#2FA39A", "#F7F1E7" }, new[] { "#F2B91E", "#C0503A" } };
                    string[] produce = { "#E5432F", "#F2B91E", "#5EA243", "#E5803A", "#8E5BBF" };
                    int n = w > 50 ? 3 : 2;
                    for (int s = 0; s < n; s++)
                    {
                        float sx = x - w * 0.5f + (s + 0.5f) * w / n, sy = y + (s % 2 == 0 ? 0f : d * 0.28f) - d * 0.15f;
                        float g = Gh(ctx, sx, sy);
                        foreach (float dx in new[] { -7f, 7f }) MapBox(m, Hex("#7A4A24"), new Vector2(sx + dx, sy), Vector2.right, 0.9f, 0.9f, g, g + 11f);
                        for (int k = 0; k < 6; k++) MapBox(m, Hex(cols[s % 3][k % 2]), new Vector2(sx - 7.5f + (k + 0.5f) * 2.5f, sy), Vector2.right, 2.5f, 8f, g + 11f, g + 11.8f);
                        MapBox(m, Hex("#A0703C"), new Vector2(sx, sy - 1f), Vector2.right, 14f, 4f, g, g + 4.4f);
                        for (int k = 0; k < 5; k++) Blob(m, Hex(produce[(k + s) % produce.Length]), W3(sx - 5.6f + k * 2.8f, sy - 1f, g + 5f), Vector3.one * 1.3f, k + s, 0.1f, 0.3f);
                    }
                    break;
                }
                case "foodstall":
                {
                    float g = Gh(ctx, x, y);
                    foreach (float dx in new[] { -7f, 7f }) MapBox(m, Hex("#7A4A24"), new Vector2(x + dx, y), Vector2.right, 0.9f, 0.9f, g, g + 11f);
                    for (int k = 0; k < 6; k++) MapBox(m, Hex(k % 2 == 0 ? "#E96A8E" : "#FFF3D6"), new Vector2(x - 7.5f + (k + 0.5f) * 2.5f, y), Vector2.right, 2.5f, 8f, g + 11f, g + 11.8f);
                    MapBox(m, Hex("#B5652B"), new Vector2(x, y - 1f), Vector2.right, 14f, 4f, g, g + 4.4f);
                    Cyl(m, Hex("#9AA2AA"), W3(x - 3f, y - 1f, g + 4.4f), Vector3.up * 2.6f, 2f, 2.2f, 10);
                    Blob(m, Hex("#F2B91E"), W3(x + 3.4f, y - 1f, g + 5.4f), new Vector3(2.4f, 1.2f, 1.6f), x, 0.2f);
                    break;
                }
                case "lamp":
                {
                    Vector3 b = G(ctx, x, y);
                    Cyl(m, Hex("#3A3F46"), b, Vector3.up * 13f, 0.5f, 0.4f, 6);
                    Box(m, Hex("#3A3F46"), b + Vector3.up * 13.4f, new Vector3(2.6f, 0.6f, 2.6f), 0f);
                    Box(m, Hex("#FFE59A"), b + Vector3.up * 12.2f, new Vector3(1.8f, 2f, 1.8f), 0f, 0.6f);
                    break;
                }
                case "stage":   // a wooden stage with a backdrop, two speakers and a strip of lights
                {
                    float g = Gh(ctx, x, y);
                    MapBox(m, Hex("#9C6A3A"), new Vector2(x, y), Vector2.right, w, d, g, g + 4f);
                    MapBox(m, Hex("#8E5BBF"), new Vector2(x, y + d * 0.5f - 1f), Vector2.right, w, 1.4f, g + 4f, g + 22f);
                    MapBox(m, Hex("#F2B91E"), new Vector2(x, y + d * 0.5f - 1.8f), Vector2.right, w * 0.6f, 0.4f, g + 15f, g + 19f);
                    foreach (float dx in new[] { -w * 0.42f, w * 0.42f }) MapBox(m, Hex("#2B2B2E"), new Vector2(x + dx, y), Vector2.right, 5f, 4f, g + 4f, g + 13f);
                    for (int k = 0; k < 7; k++) Blob(m, Hex(new[] { "#E5432F", "#F2B91E", "#3E86D0", "#5EA243" }[k % 4]), W3(x - w * 0.42f + k * w * 0.14f, y + d * 0.5f - 2f, g + 22.6f), Vector3.one * 1.1f, k, 0.05f, 0.6f);
                    break;
                }
                case "picnic":   // checked blankets are painted; a basket on each
                    GBox(ctx, m, Hex("#B5823E"), x - w * 0.22f, y, 4f, 3f, 0.3f, 3f);
                    GBox(ctx, m, Hex("#B5823E"), x + w * 0.24f, y + 4f, 4f, 3f, 0.3f, 3f);
                    break;
                case "gramophone":   // a giant brass gramophone: the glen's landmark
                {
                    Vector3 b = G(ctx, x, y);
                    Box(m, Hex("#7A4A24"), b + Vector3.up * 3f, new Vector3(10f, 6f, 8f), 0f);
                    Cyl(m, Hex("#2B2B2E"), b + Vector3.up * 6f, Vector3.up * 0.5f, 4f, 4f, 12);
                    Cyl(m, Hex("#C9A24A"), b + new Vector3(2.4f, 6.4f, 0), new Vector3(2f, 4f, 0), 0.6f, 0.6f, 6);
                    Cyl(m, Hex("#D9B04A"), b + new Vector3(4.4f, 10.4f, 0), new Vector3(3f, 8f, -1f), 0.8f, 6.6f, 14);
                    break;
                }
                case "bunting":   // flags strung across the square on two poles
                {
                    float s = w > 0 ? w : 120f;
                    float g0 = Gh(ctx, x - s * 0.5f, y), g1 = Gh(ctx, x + s * 0.5f, y);
                    Cyl(m, Hex("#7A4A24"), W3(x - s * 0.5f, y, g0), Vector3.up * 20f, 0.7f, 0.6f, 6);
                    Cyl(m, Hex("#7A4A24"), W3(x + s * 0.5f, y, g1), Vector3.up * 20f, 0.7f, 0.6f, 6);
                    string[] fc = { "#E5432F", "#F2B91E", "#3E86D0", "#5EA243", "#E96A8E" };
                    int n = Mathf.RoundToInt(s / 6f);
                    for (int k = 0; k <= n; k++)
                    {
                        float t = k / (float)n, sag = 4f * t * (1f - t) * 4f;
                        Vector3 p = W3(x - s * 0.5f + t * s, y, Mathf.Lerp(g0, g1, t) + 19.5f - sag);
                        if (k < n) Box(m, Hex("#F7F1E7"), p + new Vector3(s / n * 0.5f, 0, 0), new Vector3(s / n, 0.25f, 0.25f), 0f);
                        m.Tri2(Quantize(Hex(fc[k % fc.Length])), p + new Vector3(-1.6f, 0, 0), p + new Vector3(1.6f, 0, 0), p + new Vector3(0, -3.6f, 0));
                    }
                    break;
                }
                case "observatory":
                {
                    const float H = 14f;
                    Vector3 b = G(ctx, x, y);
                    Cyl(m, Hex("#B9B2A6"), b, Vector3.up * H, 20f, 19f, 18);
                    Cyl(m, Hex("#9E988C"), b + Vector3.up * (H - 1f), Vector3.up * 1.2f, 20f, 20f, 18);
                    Dome(m, Hex("#C9D3DD"), b + Vector3.up * H, 18f, 17f, 8, 0.12f);
                    Box(m, Hex("#3A4A5A"), b + new Vector3(0, H + 8f, -9f), new Vector3(4f, 14f, 8f), -10f);
                    Cyl(m, Hex("#C9A24A"), b + new Vector3(0, H + 9f, -6f), new Vector3(1f, 6f, -7f), 1.6f, 1.6f, 8);
                    Box(m, Hex("#6B4423"), b + new Vector3(0, 5f, -16.4f), new Vector3(6f, 10f, 0.8f), 0f);
                    ctx.ao.Add(new Vector3(x, y, 22f));
                    break;
                }
                case "telescope":
                {
                    Vector3 b = G(ctx, x, y);
                    for (int k = 0; k < 3; k++) { float a = k * 2.1f; Cyl(m, Hex("#6B4423"), b + new Vector3(Mathf.Cos(a) * 3f, 0, Mathf.Sin(a) * 3f), new Vector3(-Mathf.Cos(a) * 3f, 8f, -Mathf.Sin(a) * 3f), 0.35f, 0.35f, 5); }
                    Cyl(m, Hex("#C9A24A"), b + new Vector3(-3.4f, 7.2f, 0), new Vector3(8f, 4.4f, 0), 1.2f, 1.5f, 8);
                    break;
                }
                case "orrery":   // a brass model of the planets on a pedestal
                {
                    Vector3 b = G(ctx, x, y);
                    Cyl(m, Hex("#C8C2B6"), b, Vector3.up * 5f, 3.6f, 3f, 10);
                    Cyl(m, Hex("#9A7A3A"), b + Vector3.up * 5f, Vector3.up * 4f, 0.5f, 0.5f, 6);
                    Blob(m, Hex("#F2B91E"), b + Vector3.up * 10f, Vector3.one * 2.6f, x, 0.0f, 0.6f);
                    Cyl(m, Hex("#C9A24A"), b + Vector3.up * 10f, Vector3.up * 0.3f, 7f, 7f, 18);
                    Blob(m, Hex("#3E86D0"), b + new Vector3(7f, 10.2f, 0), Vector3.one * 1.2f, 1, 0.0f, 0.6f);
                    Blob(m, Hex("#E5603A"), b + new Vector3(-4.6f, 10.2f, -5f), Vector3.one * 0.9f, 2, 0.0f, 0.6f);
                    break;
                }
                case "stones":   // a ring of standing stones
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI * 2f / 8f;
                        float sx = x + Mathf.Cos(a) * w * 0.42f, sy = y + Mathf.Sin(a) * d * 0.42f;
                        GBox(ctx, m, Hex("#A9A398") * R(0.9f, 1.05f), sx, sy, 4f, 3f, 0f, R(8f, 12f));
                        ctx.ao.Add(new Vector3(sx, sy, 4f));
                    }
                    break;
                case "tower": ClockTower(ctx, m, x, y, "#B9B2A6", "#8E3A2A", true); break;
                case "clocktower": ClockTower(ctx, m, x, y, "#E2C08A", "#3E86D0", false); break;
                case "snowfort":   // low walls of snow blocks where the kids play
                    for (int k = 0; k < 10; k++)
                    {
                        float t = k / 10f;
                        GBox(ctx, m, Hex("#F4F8FB"), x - w * 0.5f + t * w + w * 0.05f, y - d * 0.5f, w * 0.09f, 3f, 0f, 5f + (k % 2) * 1.6f);
                        if (k % 2 == 0) GBox(ctx, m, Hex("#EAF0F4"), x - w * 0.5f + 2f, y - d * 0.5f + t * d, 3f, d * 0.09f, 0f, 5f);
                    }
                    break;
                case "oasis":   // the water is painted; palms and reeds round it
                    Palm(ctx, m, x - w * 0.46f, y + d * 0.3f); Palm(ctx, m, x + w * 0.44f, y + d * 0.34f); Palm(ctx, m, x + w * 0.3f, y - d * 0.42f);
                    for (int k = 0; k < 4; k++) Reeds(m, x - w * 0.2f + k * 9f, y - d * 0.4f);
                    break;
                case "palm": Palm(ctx, m, x, y); break;
                case "ferris":   // the stand and the hub: the wheel itself turns in the game
                {
                    float g = Gh(ctx, x, y), hub = 34f;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector3 top = W3(x, y, g + hub);
                        Vector3 f1 = W3(x - 14f, y + side * 3f, g), f2 = W3(x + 14f, y + side * 3f, g);
                        Cyl(m, Hex("#8E9AA6"), f1, top - f1, 1f, 0.8f, 6);
                        Cyl(m, Hex("#8E9AA6"), f2, top - f2, 1f, 0.8f, 6);
                    }
                    Cyl(m, Hex("#5A6470"), W3(x, y - 4f, g + hub), new Vector3(0, 0, 8f / sinT), 1.6f, 1.6f, 8);
                    GBox(ctx, m, Hex("#C0503A"), x + 16f, y - 4f, 8f, 5f, 0f, 7f);   // the ticket booth
                    GBox(ctx, m, Hex("#F2B91E"), x + 16f, y - 4f, 9f, 6f, 7f, 8.2f);
                    break;
                }
                case "carousel":
                {
                    Vector3 b = G(ctx, x, y);
                    float r = (w > 0 ? w : 40f) * 0.42f;
                    Cyl(m, Hex("#C0503A"), b, Vector3.up * 2.2f, r, r, 16);
                    Cyl(m, Hex("#E9C46A"), b, Vector3.up * 16f, 1.4f, 1.4f, 8);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI * 2f / 8f;
                        Vector3 q = b + new Vector3(Mathf.Cos(a) * r * 0.75f, 0, Mathf.Sin(a) * r * 0.75f);
                        Cyl(m, Hex("#E9C46A"), q + Vector3.up * 2f, Vector3.up * 12f, 0.3f, 0.3f, 5);
                        Blob(m, Hex(k % 2 == 0 ? "#F7F1E7" : "#8E5BBF"), q + Vector3.up * 6f, new Vector3(2.6f, 1.8f, 1.4f), k, 0.1f);
                    }
                    const int seg = 16;
                    Vector3 top = b + Vector3.up * 22f;
                    for (int s = 0; s < seg; s++)
                    {
                        float a0 = s * Mathf.PI * 2f / seg, a1 = (s + 1) * Mathf.PI * 2f / seg;
                        m.Tri(Quantize(Hex(s % 2 == 0 ? "#E5432F" : "#FFF3D6")), b + new Vector3(Mathf.Cos(a0) * r * 1.05f, 15f, Mathf.Sin(a0) * r * 1.05f), top, b + new Vector3(Mathf.Cos(a1) * r * 1.05f, 15f, Mathf.Sin(a1) * r * 1.05f));
                    }
                    Cyl(m, Hex("#F2B91E"), b + Vector3.up * 14.4f, Vector3.up * 1f, r * 1.06f, r * 1.06f, 16);
                    break;
                }
                case "chapel": Chapel(ctx, m, x, y); break;
                case "flowers":   // the beds are painted; flowers in every colour
                    for (int k = 0; k < 30; k++)
                    {
                        float fx = x - w * 0.44f + (k % 10) * w * 0.098f, fy = y - d * 0.32f + (k / 10) * d * 0.32f;
                        Blob(m, Hex("#4E8A3C"), G(ctx, fx, fy, 1.2f), new Vector3(1.8f, 1.2f, 1.6f), k + x, 0.2f);
                        Blob(m, Hex(new[] { "#F5A3B0", "#F9D98A", "#C7B2EF", "#E5432F", "#FFFFFF" }[k % 5]), G(ctx, fx + 0.4f, fy - 0.6f, 2.4f), Vector3.one * 1.1f, k, 0.1f, 0.3f);
                    }
                    break;
                case "hedges":   // a little hedge garden
                    for (int k = 0; k < 4; k++)
                    {
                        GBox(ctx, m, Hex("#3E7A36"), x, y - d * 0.5f + k * d / 3f, w - k % 2 * 14f, 3f, 0f, 4.6f);
                        if (k < 3) GBox(ctx, m, Hex("#4E8A3C"), x + (k % 2 == 0 ? -w * 0.46f : w * 0.46f), y - d * 0.5f + (k + 0.5f) * d / 3f, 3f, d / 3f, 0f, 4.6f);
                    }
                    break;
                case "watertower":
                {
                    float H = Mathf.Min(26f, Mathf.Max(16f, MaxHeightClearOfTrail(x, y, 36f, 26f) - 10f));
                    Vector3 b = G(ctx, x, y);
                    foreach (Vector2 o in new[] { new Vector2(-6, -5), new Vector2(6, -5), new Vector2(-6, 5), new Vector2(6, 5) }) Cyl(m, Hex("#5A3A1E"), b + new Vector3(o.x, 0, o.y), Vector3.up * H, 0.9f, 0.9f, 6);
                    Cyl(m, Hex("#8B5A2B"), b + Vector3.up * H, Vector3.up * 11f, 9f, 9f, 14);
                    for (int k = 1; k < 4; k++) Cyl(m, Hex("#4A4A4A"), b + Vector3.up * (H + k * 2.8f), Vector3.up * 0.5f, 9.2f, 9.2f, 14);
                    Cone(m, Hex("#5A5F66"), b + Vector3.up * (H + 11f), 10f, 5f, 14, 0f);
                    Cyl(m, Hex("#3A3F46"), b + new Vector3(0, H + 2f, -9f), new Vector3(0, -6f, -5f), 0.9f, 0.9f, 6);
                    ctx.ao.Add(new Vector3(x, y, 12f));
                    break;
                }
                case "crates":
                    for (int k = 0; k < 5; k++) GBox(ctx, m, Hex(k % 2 == 0 ? "#B5823E" : "#A0703C"), x + (k % 3 - 1) * 6.4f, y + (k / 3) * 2f, 6f, 5f, (k / 3) * 6f, (k / 3) * 6f + 6f);
                    break;
                case "coal":
                    Blob(m, Hex("#2E2E30"), G(ctx, x, y, 1.6f), new Vector3(9f, 4f, 6f), x, 0.25f, 0.3f);
                    Cyl(m, Hex("#7A4A24"), G(ctx, x + 6f, y, 0.5f), new Vector3(3f, 9f, 0), 0.35f, 0.35f, 5);
                    break;
                case "wagon":   // a goods wagon on a short siding
                {
                    float s = w > 0 ? w : 44f, g = Gh(ctx, x, y);
                    for (int k = 0; k < 12; k++) MapBox(m, Hex("#5A3A1E"), new Vector2(x - s * 0.5f + (k + 0.5f) * s / 12f, y), Vector2.right, 1.6f, 9f, g, g + 0.6f);
                    foreach (float dy in new[] { -2.6f, 2.6f }) MapBox(m, Hex("#9AA2AA"), new Vector2(x, y + dy), Vector2.right, s, 0.8f, g + 0.6f, g + 1.4f);
                    MapBox(m, Hex("#8E3A2A"), new Vector2(x - 4f, y), Vector2.right, s * 0.6f, 7f, g + 3f, g + 12f);
                    MapBox(m, Hex("#6E2A1E"), new Vector2(x - 4f, y), Vector2.right, s * 0.62f, 7.6f, g + 12f, g + 13f);
                    foreach (float dx in new[] { -s * 0.22f, s * 0.14f }) Cyl(m, Hex("#2B2B2E"), W3(x - 4f + dx, y - 3.8f, g + 2.6f), new Vector3(0, 0, -0.8f), 2.4f, 2.4f, 10);
                    break;
                }
                case "station":   // a platform beside the line with a roof on posts, a bench and a clock
                {
                    float g = Gh(ctx, x, y);
                    MapBox(m, Hex("#B9B4AA"), new Vector2(x, y), Vector2.right, w, d, g, g + 2.4f);
                    for (int k = 0; k < 4; k++) MapBox(m, Hex("#5A3A1E"), new Vector2(x - w * 0.4f + k * w * 0.267f, y + d * 0.2f), Vector2.right, 1f, 1f, g + 2.4f, g + 15f);
                    MapBox(m, Hex("#8E3A2A"), new Vector2(x, y + d * 0.1f), Vector2.right, w + 4f, d * 0.9f, g + 15f, g + 16.4f);
                    MapBox(m, Hex("#F2B91E"), new Vector2(x, y + d * 0.25f), Vector2.right, w * 0.4f, 0.6f, g + 11f, g + 14f);
                    Cyl(m, Hex("#F7F1E7"), W3(x + w * 0.3f, y + d * 0.2f, g + 12f), new Vector3(0, 0, -0.6f), 2f, 2f, 12);
                    Bench(ctx, m, x - w * 0.2f, y + d * 0.25f);
                    break;
                }
                case "lighthouse":
                {
                    const float H = 52f;   // fixed: the game's turning beam shines from the lamp room at this height
                    Vector3 b = G(ctx, x, y);
                    int bands = 5;
                    for (int k = 0; k < bands; k++)
                    {
                        float r0 = 9f - k * 1.1f, r1 = 9f - (k + 1) * 1.1f;
                        Cyl(m, Hex(k % 2 == 0 ? "#F7F3EA" : "#D8342A"), b + Vector3.up * (k * H / bands), Vector3.up * (H / bands), r0, r1, 14);
                    }
                    Cyl(m, Hex("#3A3F46"), b + Vector3.up * H, Vector3.up * 1f, 7f, 7f, 14);
                    Cyl(m, Hex("#FFE59A"), b + Vector3.up * (H + 1f), Vector3.up * 6f, 3.6f, 3.6f, 10);
                    Cone(m, Hex("#D8342A"), b + Vector3.up * (H + 7f), 4.6f, 4.4f, 10, 0f);
                    Box(m, Hex("#4A3426"), b + new Vector3(0, 5f, -8.8f), new Vector3(5f, 10f, 0.8f), 0f);
                    ctx.ao.Add(new Vector3(x, y, 14f));
                    break;
                }
                case "crane":   // a dockside crane: a lattice tower, an arm and a hook
                {
                    Vector3 b = G(ctx, x, y);
                    Box(m, Hex("#F2B91E"), b + Vector3.up * 1.5f, new Vector3(12f, 3f, 10f), 0f);
                    foreach (Vector2 o in new[] { new Vector2(-3, -3), new Vector2(3, -3), new Vector2(-3, 3), new Vector2(3, 3) }) Cyl(m, Hex("#E2A23A"), b + new Vector3(o.x, 3f, o.y), Vector3.up * 26f, 0.6f, 0.6f, 5);
                    for (int k = 1; k < 6; k++) Box(m, Hex("#E2A23A"), b + Vector3.up * (3f + k * 4.6f), new Vector3(6.6f, 0.5f, 6.6f), 0f);
                    Box(m, Hex("#F2B91E"), b + new Vector3(-8f, 30f, 0), new Vector3(30f, 2.2f, 2.2f), 0f);
                    Box(m, Hex("#5A5F66"), b + new Vector3(8f, 28.4f, 0), new Vector3(6f, 5f, 5f), 0f);
                    Cyl(m, Hex("#3A3F46"), b + new Vector3(-20f, 29f, 0), Vector3.down * 14f, 0.2f, 0.2f, 4);
                    Box(m, Hex("#8B5A2B"), b + new Vector3(-20f, 13f, 0), new Vector3(6f, 4f, 5f), 0f);
                    break;
                }
                case "anchor":
                {
                    Vector3 b = G(ctx, x, y);
                    Box(m, Hex("#3A3F46"), b + Vector3.up * 6f, new Vector3(1.4f, 11f, 1.4f), 0f);
                    Box(m, Hex("#3A3F46"), b + Vector3.up * 10f, new Vector3(7f, 1.2f, 1.2f), 0f);
                    Box(m, Hex("#3A3F46"), b + new Vector3(-3f, 1.6f, 0), new Vector3(5f, 1.2f, 1.2f), 30f);
                    Box(m, Hex("#3A3F46"), b + new Vector3(3f, 1.6f, 0), new Vector3(5f, 1.2f, 1.2f), -30f);
                    Cyl(m, Hex("#8B6A42"), b + Vector3.up * 0.6f, Vector3.up * 1f, 5f, 5f, 12);   // coiled rope
                    break;
                }
            }
        }

        private static void Bench(WorldCtx ctx, Meshes m, float x, float y)
        {
            GBox(ctx, m, Hex("#9C6A3A"), x, y, 10f, 3f, 2.6f, 3.4f);
            GBox(ctx, m, Hex("#9C6A3A"), x, y + 1.4f, 10f, 0.8f, 3.4f, 7f);
            foreach (float dx in new[] { -4f, 4f }) GBox(ctx, m, Hex("#3A3F46"), x + dx, y, 0.8f, 3f, 0f, 2.6f);
        }

        private static void Boat(WorldCtx ctx, Meshes m, float x, float y, float len, bool flip)
        {
            float g = Gh(ctx, x, y), s = flip ? -1f : 1f;
            Color hull = Hex(flip ? "#3E86D0" : "#C0503A");
            for (int k = 0; k < 7; k++)
            {
                float t = (k + 0.5f) / 7f, wid = len * 0.34f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 1f, t));
                MapBox(m, k % 2 == 0 ? hull : Tint(hull, 0.92f), new Vector2(x + s * (t - 0.5f) * len, y), Vector2.right, len / 7f + 0.2f, wid, g, g + 4.2f);
                MapBox(m, Hex("#8B5A2B"), new Vector2(x + s * (t - 0.5f) * len, y), Vector2.right, len / 7f + 0.2f, wid * 0.7f, g + 0.2f, g + 4.4f);
            }
            MapBox(m, Hex("#F7F1E7"), new Vector2(x, y), Vector2.right, len * 0.8f, 0.6f, g + 4.2f, g + 4.8f);
            MapBox(m, Hex("#C9A27A"), new Vector2(x + s * len * 0.1f, y), new Vector2(0.3f, 1f), len * 0.8f, 0.8f, g + 4.8f, g + 5.4f);   // an oar
        }

        private static void Palm(WorldCtx ctx, Meshes m, float x, float y)
        {
            Vector3 b = G(ctx, x, y);
            float H = Mathf.Min(24f, Mathf.Max(12f, MaxHeightClearOfTrail(x, y, 26f, 24f)));
            Vector3 p = b;
            for (int k = 0; k < 5; k++) { Vector3 q = p + new Vector3(0.9f, H / 5f, 0); Cyl(m, Hex(k % 2 == 0 ? "#8B6A42" : "#7A5A36"), p, q - p, 1.4f - k * 0.12f, 1.3f - k * 0.12f, 6); p = q; }
            for (int k = 0; k < 7; k++)
            {
                float a = k * Mathf.PI * 2f / 7f;
                Vector3 tip = p + new Vector3(Mathf.Cos(a) * 9f, -3.6f, Mathf.Sin(a) * 6f);
                Vector3 side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 1.8f;
                m.Tri2(Quantize(Hex(k % 2 == 0 ? "#3E8A3A" : "#4E9A44")), p + Vector3.up * 0.6f, tip + side, tip - side);
                m.Tri2(Quantize(Hex("#2E6B34")), p + Vector3.up * 0.6f, (p + tip) * 0.5f + side * 1.3f + Vector3.up * 1f, tip);
            }
            Blob(m, Hex("#6B4423"), p, Vector3.one * 1.4f, x, 0.1f);
            ctx.ao.Add(new Vector3(x, y, 8f));
        }

        /// <summary>A tall clock tower: a stone shaft with a clock face on the front and a pointed (castle) or domed
        /// (desert) top; kept low enough never to cover the trail.</summary>
        private static void ClockTower(WorldCtx ctx, Meshes m, float x, float y, string stone, string roof, bool castle)
        {
            float H = Mathf.Min(castle ? 72f : 62f, Mathf.Max(56f, MaxHeightClearOfTrail(x, y, 80f, 26f) - 12f));
            float s = castle ? 24f : 19f, g = Gh(ctx, x, y);
            float zc = y / sinT + s * 0.5f, zf = y / sinT - 0.4f;
            Box(m, Hex(stone), new Vector3(x, g + H * 0.5f, zc), new Vector3(s, H, s), 0f);
            for (int k = 1; k < 4; k++) Box(m, Tint(Hex(stone), 0.88f), new Vector3(x, g + k * H / 4f, zc), new Vector3(s + 0.6f, 0.8f, s + 0.6f), 0f);
            Cyl(m, Hex("#F7F1E7"), new Vector3(x, g + H * 0.78f, zf), new Vector3(0, 0, -0.6f), s * 0.34f, s * 0.34f, 16);
            Box(m, Hex("#2B2B2E"), new Vector3(x, g + H * 0.78f + 1.6f, zf - 0.8f), new Vector3(0.7f, 3.4f, 0.4f), 0f);
            Box(m, Hex("#2B2B2E"), new Vector3(x + 1.2f, g + H * 0.78f, zf - 0.8f), new Vector3(2.6f, 0.7f, 0.4f), 0f);
            Box(m, Hex("#4A3426"), new Vector3(x, g + 6f, zf), new Vector3(6f, 12f, 0.8f), 0f);
            if (castle)
            {
                for (int k = 0; k < 4; k++)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Box(m, Hex(stone), new Vector3(x - s * 0.4f + k * s * 0.267f, g + H + 1.6f, zc + side * s * 0.45f), new Vector3(2.6f, 3.2f, 1.6f), 0f);
                        Box(m, Hex(stone), new Vector3(x + side * s * 0.45f, g + H + 1.6f, zc - s * 0.4f + k * s * 0.267f), new Vector3(1.6f, 3.2f, 2.6f), 0f);
                    }
                Cone(m, Hex(roof), new Vector3(x, g + H + 1f, zc), s * 0.55f, 16f, 4, Mathf.PI * 0.25f);
                Cyl(m, Hex("#6B4423"), new Vector3(x, g + H + 16f, zc), Vector3.up * 5f, 0.3f, 0.3f, 4);
                m.Tri2(Quantize(Hex("#F2B91E")), new Vector3(x, g + H + 21f, zc), new Vector3(x + 4f, g + H + 19.6f, zc), new Vector3(x, g + H + 18.4f, zc));
                // the town wall either side
                foreach (float side in new[] { -1f, 1f }) Box(m, Tint(Hex(stone), 0.92f), new Vector3(x + side * (s * 0.5f + 7f), g + 6f, zc), new Vector3(14f, 12f, 5f), 0f);
            }
            else
            {
                Box(m, Tint(Hex(stone), 1.05f), new Vector3(x, g + H + 1f, zc), new Vector3(s + 2f, 2f, s + 2f), 0f);
                Dome(m, Hex(roof), new Vector3(x, g + H + 2f, zc), s * 0.48f, s * 0.6f);
                Cyl(m, Hex("#F2B91E"), new Vector3(x, g + H + 2f + s * 0.55f, zc), Vector3.up * 3f, 0.4f, 0.2f, 5);
            }
            ctx.ao.Add(new Vector3(x, y + s * sinT * 0.5f, s * 1.1f));
        }

        /// <summary>A white chapel with a blue roof, a round window and a steeple with a bell.</summary>
        private static void Chapel(WorldCtx ctx, Meshes m, float x, float y)
        {
            Prop q = new Prop { k = "house", x = x - 4f, y = pf.H - y, w = 34f, h = 30f, wall = "#F7F3EA", roof = "#3E6FA8" };
            House(ctx, m, q);
            float g = Gh(ctx, x, y), zf = y / sinT - 0.8f;
            float H = Mathf.Min(48f, Mathf.Max(30f, MaxHeightClearOfTrail(x + 16f, y, 56f, 26f) - 6f));
            float tx = x + 16f, zc = y / sinT + 5f;
            Box(m, Hex("#EFE8DA"), new Vector3(tx, g + H * 0.5f, zc), new Vector3(10f, H, 10f), 0f);
            Box(m, Hex("#4A5A68"), new Vector3(tx, g + H - 7f, zc - 5.2f), new Vector3(5f, 6f, 0.6f), 0f);
            Blob(m, Hex("#C9A24A"), new Vector3(tx, g + H - 7.6f, zc - 4.4f), new Vector3(1.8f, 2.2f, 1.6f), x, 0.0f, 0.6f);
            Cone(m, Hex("#3E6FA8"), new Vector3(tx, g + H, zc), 7.4f, 14f, 4, Mathf.PI * 0.25f);
            Cyl(m, Hex("#F2B91E"), new Vector3(tx, g + H + 14f, zc), Vector3.up * 3f, 0.4f, 0.2f, 4);
            Cyl(m, Hex("#C7B2EF"), new Vector3(x - 4f, g + 19f, zf - 0.2f), new Vector3(0, 0, -0.6f), 3.4f, 3.4f, 14);
            Cyl(m, Hex("#F5A3B0"), new Vector3(x - 4f, g + 19f, zf - 0.6f), new Vector3(0, 0, -0.4f), 1.4f, 1.4f, 10);
            ctx.ao.Add(new Vector3(tx, y + 4f, 10f));
        }

        // ------------------------------------------------------------------ painted ground of the features

        /// <summary>Ground colour under a feature (ice, coffee beans, lawn, flower beds, a pool...): returns false where it paints nothing.</summary>
        private static bool FeatureGround(Prop f, float x, float y, ref Color c)
        {
            float fy = UpY(f.y), dx = x - f.x, dy = y - fy;
            float hw = f.w * 0.5f, hd = f.h * 0.5f;
            switch (f.f)
            {
                case "rink":
                {
                    float k = Mathf.Sqrt((dx / (hw * 1.02f)) * (dx / (hw * 1.02f)) + (dy / (hd * 1.02f)) * (dy / (hd * 1.02f)));
                    if (k > 1f) return false;
                    c = Color.Lerp(Hex("#BFDCEA"), Hex("#E4F1F7"), Fbm(x / 6f, y / 3f)) * (Mathf.Repeat(dx * 0.6f + dy * 1.3f, 9f) < 0.5f ? 0.94f : 1f);
                    return true;
                }
                case "oasis":
                {
                    float k = Mathf.Sqrt((dx / (hw * 0.8f)) * (dx / (hw * 0.8f)) + (dy / (hd * 0.7f)) * (dy / (hd * 0.7f)));
                    if (k > 1.18f) return false;
                    c = k < 1f ? Color.Lerp(Hex("#3D8FA8"), Hex("#5FB0C4"), Fbm(x / 8f, y / 8f)) : Hex("#8FA45A");
                    return true;
                }
                case "garden": case "coffee": case "pumpkins": case "terraces":
                {
                    if (Mathf.Abs(dx) > hw || Mathf.Abs(dy) > hd) return false;
                    c = Hex(f.f == "coffee" ? "#6E4A2A" : "#7A5230") * (0.85f + 0.2f * Fbm(x / 3f, y / 3f));
                    if (f.f != "terraces" && Mathf.Repeat(dy + hd, 8f) < 2.6f) c *= 0.78f;
                    return true;
                }
                case "patio":
                {
                    if (Mathf.Abs(dx) > hw || Mathf.Abs(dy) > hd) return false;
                    c = Hex("#7A4A2A") * (0.8f + 0.35f * Noise(x * 1.4f, y * 1.4f));
                    if (Mathf.Repeat(dx + hw, 7f) < 0.8f) c = Hex("#9A6A42");
                    return true;
                }
                case "park":
                {
                    if (Mathf.Abs(dx) > hw || Mathf.Abs(dy) > hd) return false;
                    c = Hex("#7FB25A") * (0.9f + 0.15f * Fbm(x / 4f, y / 4f));
                    if (Mathf.Abs(dy + hd * 0.25f) < 2.4f) c = Hex("#D8CFBC");   // a gravel path past the benches
                    return true;
                }
                case "flowers": case "hedges":
                {
                    if (Mathf.Abs(dx) > hw || Mathf.Abs(dy) > hd) return false;
                    c = f.f == "flowers" ? Hex("#6E4A2A") * (0.85f + 0.2f * Fbm(x / 3f, y / 3f)) : Hex("#8FBF6A");
                    if (f.f == "flowers" && Mathf.Repeat(dy + hd, d3(f.h)) < 2.4f) c = Hex("#D8CFBC");
                    return true;
                }
                case "picnic":
                {
                    foreach (float o in new[] { -1f, 1f })
                    {
                        float bx = dx - o * hw * 0.42f, by = dy - (o > 0 ? 4f : 0f);
                        if (Mathf.Abs(bx) < 11f && Mathf.Abs(by) < 8f)
                        {
                            bool chk = ((int)Mathf.Floor((bx + 11f) / 3.6f) + (int)Mathf.Floor((by + 8f) / 3.2f)) % 2 == 0;
                            c = o < 0 ? (chk ? Hex("#E5432F") : Hex("#F7F1E7")) : (chk ? Hex("#3E86D0") : Hex("#F7F1E7"));
                            return true;
                        }
                    }
                    return false;
                }
                case "stage": case "market": case "stones": case "snowfort": case "orchard":
                    return false;
            }
            return false;
        }

        private static float d3(float h) { return Mathf.Max(6f, h / 3f); }
    }
}
