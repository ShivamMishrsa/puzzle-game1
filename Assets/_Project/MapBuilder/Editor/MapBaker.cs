using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ColorGateBlast.MapBuilder
{
    /// <summary>
    /// Tools > Level Map > Bake worlds. Builds the level map as a lit 3D diorama in a temporary editor scene (ground with
    /// gentle relief and painted grass / dirt / gravel, a worn trail, low-poly trees, pines, bushes, rocks, logs, lakes with
    /// shorelines, bridges and villages), photographs each world from a fixed tilted orthographic camera with soft sun
    /// shadows, and writes world_XX.png at exactly the size and position the game's map uses. The layout (every tree, lake,
    /// village and the trail) comes from Tools~/levelmap/out/props.json, so the level buttons, signs, Sheru, villagers and
    /// animals the game draws on top still line up. Editor only: nothing here is part of the game build.
    /// Command line: -executeMethod ColorGateBlast.MapBuilder.MapBaker.BakeCLI -worlds 1,2,3
    /// </summary>
    public static partial class MapBaker
    {
        // ------------------------------------------------------------------ data
        [Serializable] private class Config
        {
            public string propsFile, levelMapFile, texturesFolder, outputFolder;
            public float pixelsPerUnit = 3, supersample = 2, cameraTilt = 65, groundTexelsPerUnit = 4, margin = 170;
            public float sunElevation = 40, sunAzimuth = 145, sunIntensity = 1.3f, shadowStrength = 0.8f, ambientIntensity = 1f;
            public string sunColor, ambientSky, ambientEquator, ambientGround, trailColor, trailEdgeColor;
            public float contrast = 1.05f, saturation = 1.05f, trailHalfWidth = 9.5f, grassTile = 46, pathTile = 26, groundRelief = 2.5f;
        }
        [Serializable] private class Stop { public float y; public string c; }
        [Serializable] private class Pt { public float x, y; }
        [Serializable] private class Prop
        {
            public string k, light, shade, wall, roof, theme, c1, c2, b, f, style;
            public float x, y, s, w, h, rx, ry, snowline, y1, y2, op;
            public bool snow, ice, dead, rail, flip;
            public int z, i0;
            public string[] c;
            public float[] pts;       // roads and streams: x, y pairs (svg)
        }
        [Serializable] private class PropsFile { public float H, W; public Stop[] ground; public Pt[] trail; public Prop[] props; }
        [Serializable] private class LMWorld { public int index; public string theme; public float bandBottom, bandHeight; }
        [Serializable] private class LMFile { public float designWidth, mapHeight; public LMWorld[] worlds; }

        private static Config cfg;
        private static PropsFile pf;
        private static LMFile lm;
        private static float sinT, cosT;
        private static List<Vector2> trail;          // dense centre line, design units, y UP
        private static Dictionary<int, List<int>> trailBins;
        private static string root;

        // ------------------------------------------------------------------ entry points

        [MenuItem("Tools/Level Map/Bake worlds")]
        public static void BakeAllMenu() { Bake(null); }

        [MenuItem("Tools/Level Map/Bake world 1 (forest)")]
        public static void BakeWorld1Menu() { Bake(new List<int> { 1 }); }

        public static void BakeCLI()
        {
            List<int> worlds = null;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-worlds")
                {
                    worlds = new List<int>();
                    foreach (string s in args[i + 1].Split(',')) { int w; if (int.TryParse(s, out w)) worlds.Add(w); }
                }
            try { Bake(worlds); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("[MapBaker] " + e); EditorApplication.Exit(1); }
        }

        private static void Bake(List<int> worlds)
        {
            root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string cfgPath = Path.Combine(root, "Assets/_Project/MapBuilder/map_bake_config.json");
            cfg = JsonUtility.FromJson<Config>(File.ReadAllText(cfgPath));
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-mapRoot") root = args[i + 1];   // read inputs / write outputs in another checkout
            pf = JsonUtility.FromJson<PropsFile>(File.ReadAllText(Path.Combine(root, cfg.propsFile)));
            villageAreas.Clear();
            foreach (Prop p in pf.props)
                if (p.k == "village" || p.k == "yard")
                {
                    if (p.w <= 0f) { p.w = 160f; p.h = 300f; }
                    villageAreas.Add(p);
                }
            BuildLanes();
            lm = JsonUtility.FromJson<LMFile>(File.ReadAllText(Path.Combine(root, cfg.levelMapFile)));
            sinT = Mathf.Sin(cfg.cameraTilt * Mathf.Deg2Rad);
            cosT = Mathf.Cos(cfg.cameraTilt * Mathf.Deg2Rad);
            BuildTrail();
            LoadTextures();
            string outDir = Path.Combine(root, cfg.outputFolder);
            Directory.CreateDirectory(outDir);
            if (worlds == null) { worlds = new List<int>(); for (int i = 1; i <= lm.worlds.Length; i++) worlds.Add(i); }

            // the game's own URP asset (its setup creates it if this checkout has none), with strong soft shadows for the bake
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset)) ColorGateBlast.EditorTools.EditorSetupColorGateBlast.SetupPhase1Silent();
            UniversalRenderPipelineAsset urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) throw new Exception("No URP pipeline asset");
            SerializedObject so = new SerializedObject(urp);
            string saved = EditorJsonUtility.ToJson(urp);
            Set(so, "m_MainLightShadowsSupported", true);
            Set(so, "m_SoftShadowsSupported", true);
            Set(so, "m_ShadowDistance", 2400f);
            Set(so, "m_ShadowCascadeCount", 1);
            Set(so, "m_MainLightShadowmapResolution", 8192);
            Set(so, "m_MSAA", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
            try
            {
                foreach (int w in worlds)
                {
                    float t0 = Time.realtimeSinceStartup;
                    BakeWorld(w, Path.Combine(outDir, "world_" + w.ToString("00") + ".png"));
                    Debug.Log("[MapBaker] world " + w + " baked in " + (Time.realtimeSinceStartup - t0).ToString("F1") + " s");
                }
            }
            finally
            {
                EditorJsonUtility.FromJsonOverwrite(saved, urp);   // the game's settings, exactly as they were
                EditorUtility.SetDirty(urp);
                AssetDatabase.SaveAssets();
            }
        }

        private static void Set(SerializedObject so, string name, object v)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) return;
            if (v is bool) p.boolValue = (bool)v;
            else if (v is float) p.floatValue = (float)v;
            else if (v is int) { if (p.propertyType == SerializedPropertyType.Enum) p.intValue = (int)v; else p.intValue = (int)v; }
        }

        // ------------------------------------------------------------------ helpers

        private static Color Hex(string h, Color fallback) { Color c; return !string.IsNullOrEmpty(h) && ColorUtility.TryParseHtmlString(h, out c) ? c : fallback; }
        private static Color Hex(string h) { return Hex(h, Color.magenta); }
        private static float UpY(float svgY) { return pf.H - svgY; }
        private static Vector3 W3(float x, float yUp, float height) { return new Vector3(x, height, yUp / sinT); }
        private static float Hash(float a, float b) { float h = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }
        private static float Noise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            float ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }
        private static float Fbm(float x, float y) { return Noise(x, y) * 0.55f + Noise(x * 2.1f + 5, y * 2.1f + 3) * 0.3f + Noise(x * 4.3f + 9, y * 4.3f + 1) * 0.15f; }

        // ------------------------------------------------------------------ trail

        private static void BuildTrail()
        {
            List<Vector2> P = new List<Vector2>();
            foreach (Pt p in pf.trail) P.Add(new Vector2(p.x, UpY(p.y)));
            trail = new List<Vector2>();
            for (int k = 0; k < P.Count - 1; k++)
            {
                Vector2 p0 = P[Mathf.Max(0, k - 1)], p1 = P[k], p2 = P[k + 1], p3 = P[Mathf.Min(P.Count - 1, k + 2)];
                Vector2 c1 = p1 + (p2 - p0) / 6f, c2 = p2 - (p3 - p1) / 6f;
                for (int s = 0; s < 16; s++)
                {
                    float t = s / 16f, u = 1 - t;
                    trail.Add(u * u * u * p1 + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * p2);
                }
            }
            trail.Add(P[P.Count - 1]);
            trailBins = new Dictionary<int, List<int>>();
            for (int i = 0; i < trail.Count - 1; i++)
            {
                int b0 = Mathf.FloorToInt(Mathf.Min(trail[i].y, trail[i + 1].y) / 16f) - 1, b1 = Mathf.FloorToInt(Mathf.Max(trail[i].y, trail[i + 1].y) / 16f) + 1;
                for (int b = b0; b <= b1; b++) { List<int> l; if (!trailBins.TryGetValue(b, out l)) trailBins[b] = l = new List<int>(); l.Add(i); }
            }
        }

        /// <summary>Distance (design units) from a point to the trail centre line, and the signed offset across it.</summary>
        private static float TrailDist(float x, float y, out float across)
        {
            across = 0f;
            float best = 1e9f;
            List<int> l;
            if (!trailBins.TryGetValue(Mathf.FloorToInt(y / 16f), out l)) return best;
            Vector2 p = new Vector2(x, y);
            foreach (int i in l)
            {
                Vector2 a = trail[i], b = trail[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                Vector2 q = a + ab * t;
                float d = (p - q).magnitude;
                if (d < best) { best = d; across = (ab.x * (p.y - a.y) - ab.y * (p.x - a.x)) >= 0 ? d : -d; }
            }
            return best;
        }

        // ------------------------------------------------------------------ textures

        private class Tex { public int w, h; public Color32[] px; public float mean; }
        private static readonly Dictionary<string, Tex> tex = new Dictionary<string, Tex>();

        private static void LoadTextures()
        {
            tex.Clear();
            string dir = Path.Combine(root, cfg.texturesFolder);
            foreach (string f in Directory.GetFiles(dir, "*.jpg"))
            {
                Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.LoadImage(File.ReadAllBytes(f));
                Tex x = new Tex { w = t.width, h = t.height, px = t.GetPixels32() };
                double sum = 0;
                for (int i = 0; i < x.px.Length; i += 7) sum += (x.px[i].r * 0.3 + x.px[i].g * 0.59 + x.px[i].b * 0.11) / 255.0;
                x.mean = (float)(sum / (x.px.Length / 7.0));
                tex[Path.GetFileNameWithoutExtension(f)] = x;
                UnityEngine.Object.DestroyImmediate(t);
            }
        }

        private static Color Sample(string name, float u, float v)
        {
            Tex t = tex[name];
            int x = ((int)(u * t.w) % t.w + t.w) % t.w, y = ((int)(v * t.h) % t.h + t.h) % t.h;
            Color32 c = t.px[y * t.w + x];
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f);
        }

        private static float Lum(Color c) { return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }

        // ------------------------------------------------------------------ one world

        private class WorldCtx
        {
            public int index; public string theme; public float y0, y1, bandBottom, bandHeight;
            public List<Prop> props = new List<Prop>();
            public List<Prop> lakes = new List<Prop>();
            public List<Prop> villages = new List<Prop>();
            public List<Prop> yards = new List<Prop>();
            public List<Prop> feats = new List<Prop>();
            public List<Vector3> ao = new List<Vector3>();   // x, y, radius: darker ground at the foot of things
        }

        private static void BakeWorld(int w, string outPath)
        {
            LMWorld lw = lm.worlds[w - 1];
            WorldCtx ctx = new WorldCtx { index = w, theme = lw.theme, bandBottom = lw.bandBottom, bandHeight = lw.bandHeight };
            ctx.y0 = lw.bandBottom - cfg.margin; ctx.y1 = lw.bandBottom + lw.bandHeight + cfg.margin;
            meadows.Clear();
            foreach (Prop p in pf.props) if (p.k == "meadow") meadows.Add(p);
            foreach (Prop p in pf.props)
            {
                float yUp = UpY(p.y);
                if (p.k == "meadow") { if (UpY(p.y2) < ctx.y1 && UpY(p.y1) > ctx.y0) ctx.props.Add(p); continue; }
                float reach = p.k == "peak" ? 420f : 60f;
                if (yUp < ctx.y0 - reach || yUp > ctx.y1 + 60) continue;
                if (p.k == "lake") ctx.lakes.Add(p);
                else if (p.k == "village") ctx.villages.Add(p);
                else if (p.k == "yard") ctx.yards.Add(p);
                else if (p.k == "feat") ctx.feats.Add(p);
                ctx.props.Add(p);
            }

            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject rootGo = new GameObject("MapDiorama");
            Meshes meshes = new Meshes();

            BuildProps(ctx, meshes);
            Texture2D ground = BuildGroundTexture(ctx);
            BuildGround(ctx, rootGo.transform, ground);
            meshes.Emit(rootGo.transform);
            BuildWater(ctx, rootGo.transform);
            BuildCreekWater(ctx, rootGo.transform);
            SetupLighting();

            // camera
            GameObject camGo = new GameObject("BakeCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = lw.bandHeight * 0.5f;
            cam.aspect = lm.designWidth / lw.bandHeight;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 1f; cam.farClipPlane = 1400f;
            camGo.transform.rotation = Quaternion.Euler(cfg.cameraTilt, 0f, 0f);
            Vector3 centre = W3(lm.designWidth * 0.5f, lw.bandBottom + lw.bandHeight * 0.5f, 0f);
            camGo.transform.position = centre - camGo.transform.forward * 600f;
            UniversalAdditionalCameraData acd = camGo.AddComponent<UniversalAdditionalCameraData>();
            acd.renderShadows = true;
            acd.antialiasing = AntialiasingMode.None;

            int pw = Mathf.RoundToInt(lm.designWidth * cfg.pixelsPerUnit), ph = Mathf.RoundToInt(lw.bandHeight * cfg.pixelsPerUnit);
            int ss = Mathf.Max(1, Mathf.RoundToInt(cfg.supersample));
            RenderTexture rt = new RenderTexture(pw * ss, ph * ss, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 1;
            rt.Create();
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D big = new Texture2D(pw * ss, ph * ss, TextureFormat.RGBA32, false, false);
            big.ReadPixels(new Rect(0, 0, pw * ss, ph * ss), 0, 0);
            big.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            rt.Release();

            // downsample (anti-aliasing) and a gentle grade that is the same for every world, so the seams stay invisible
            Color32[] src = big.GetPixels32();
            Color32[] dst = new Color32[pw * ph];
            int bw = pw * ss;
            for (int y = 0; y < ph; y++)
                for (int x = 0; x < pw; x++)
                {
                    float r = 0, g = 0, b = 0;
                    for (int j = 0; j < ss; j++)
                        for (int i = 0; i < ss; i++)
                        {
                            Color32 c = src[(y * ss + j) * bw + x * ss + i];
                            r += c.r; g += c.g; b += c.b;
                        }
                    float n = ss * ss * 255f;
                    Color col = new Color(r / n, g / n, b / n);
                    float l = Lum(col);
                    col = Color.Lerp(new Color(l, l, l), col, cfg.saturation);
                    col = new Color((col.r - 0.5f) * cfg.contrast + 0.5f, (col.g - 0.5f) * cfg.contrast + 0.5f, (col.b - 0.5f) * cfg.contrast + 0.5f);
                    dst[y * pw + x] = new Color32((byte)(Mathf.Clamp01(col.r) * 255f), (byte)(Mathf.Clamp01(col.g) * 255f), (byte)(Mathf.Clamp01(col.b) * 255f), 255);
                }
            Texture2D outTex = new Texture2D(pw, ph, TextureFormat.RGBA32, false, false);
            outTex.SetPixels32(dst);
            outTex.Apply();
            File.WriteAllBytes(outPath, outTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(big);
            UnityEngine.Object.DestroyImmediate(outTex);
            UnityEngine.Object.DestroyImmediate(ground);
        }

        // ------------------------------------------------------------------ lighting

        private static void SetupLighting()
        {
            GameObject sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Hex(cfg.sunColor, Color.white);
            sun.intensity = cfg.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = cfg.shadowStrength;
            sun.shadowBias = 0.02f; sun.shadowNormalBias = 0.3f;
            sunGo.transform.rotation = Quaternion.Euler(cfg.sunElevation, cfg.sunAzimuth, 0f);
            UniversalAdditionalLightData ald = sunGo.AddComponent<UniversalAdditionalLightData>();
            ald.softShadowQuality = SoftShadowQuality.High;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex(cfg.ambientSky) * cfg.ambientIntensity;
            RenderSettings.ambientEquatorColor = Hex(cfg.ambientEquator) * cfg.ambientIntensity;
            RenderSettings.ambientGroundColor = Hex(cfg.ambientGround) * cfg.ambientIntensity;
            RenderSettings.fog = false; // distance fog would change along each picture and show at the seams
            RenderSettings.sun = sun;
        }

        // ------------------------------------------------------------------ ground

        private static Color GroundStop(float yUp)
        {
            float svgY = pf.H - yUp;
            Stop[] s = pf.ground;
            if (svgY <= s[0].y) return Hex(s[0].c);
            for (int i = 0; i < s.Length - 1; i++)
                if (svgY >= s[i].y && svgY <= s[i + 1].y)
                    return Color.Lerp(Hex(s[i].c), Hex(s[i + 1].c), Mathf.InverseLerp(s[i].y, s[i + 1].y, svgY));
            return Hex(s[s.Length - 1].c);
        }

        private static List<Prop> meadows = new List<Prop>();

        /// <summary>The flat map's meadow bands (mountain worlds): a gradient laid over the ground between two heights.</summary>
        private static Color WithMeadows(Color c, float yUp)
        {
            float svgY = pf.H - yUp;
            foreach (Prop m in meadows)
            {
                if (svgY < m.y1 || svgY > m.y2) continue;
                float t = Mathf.InverseLerp(m.y1, m.y2, svgY);
                Color mc = Color.Lerp(Hex(m.c1), Hex(m.c2), t);
                float a = Mathf.Lerp(1f, m.op, t) * Mathf.SmoothStep(0f, 1f, (svgY - m.y1) / 110f);   // a soft upper edge
                c = Color.Lerp(c, mc, a);
            }
            return c;
        }

        private static Color ThemeGround(string theme, float x, float y, Color baseC, float patch)
        {
            string grassTex = theme == "autumn" || theme == "canyon" ? "Ground037" : theme == "snow" ? "Gravel022" : "Grass004";
            float detailAmt = theme == "snow" ? 0.12f : theme == "canyon" ? 0.22f : 0.38f;
            Color g = Sample(grassTex, x / cfg.grassTile, y / cfg.grassTile);
            Color g2 = Sample("Grass001", x / (cfg.grassTile * 1.7f) + 0.3f, y / (cfg.grassTile * 1.7f));
            float detail = Lum(g) / tex[grassTex].mean * 0.6f + Lum(g2) / tex["Grass001"].mean * 0.4f;
            float themeK = theme == "snow" ? 0.84f : theme == "canyon" ? 0.9f : 1f;
            Color c = baseC * themeK * ((1f - detailAmt) + detailAmt * detail) * (0.92f + 0.16f * patch);
            return Color.Lerp(c, new Color(g.r, g.g, g.b) * 1.15f, theme == "forest" || theme == "lakes" ? 0.18f : 0.06f);
        }

        /// <summary>The world theme at a height, and (within 70 units of a join) the neighbour's theme with its blend weight.</summary>
        private static void ThemeBlend(float yUp, out string a, out string b, out float wB)
        {
            a = ThemeAt(yUp); b = a; wB = 0f;
            for (int i = 0; i < lm.worlds.Length - 1; i++)
            {
                float join = lm.worlds[i].bandBottom + lm.worlds[i].bandHeight;
                float d = yUp - join;
                if (Mathf.Abs(d) < 70f)
                {
                    a = lm.worlds[i].theme; b = lm.worlds[i + 1].theme;
                    wB = a == b ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-70f, 70f, d));
                    return;
                }
            }
        }

        private static string ThemeAt(float yUp)
        {
            foreach (LMWorld w in lm.worlds) if (yUp >= w.bandBottom && yUp < w.bandBottom + w.bandHeight) return w.theme;
            return yUp < 0 ? lm.worlds[0].theme : lm.worlds[lm.worlds.Length - 1].theme;
        }

        private static Texture2D BuildGroundTexture(WorldCtx ctx)
        {
            float tpu = cfg.groundTexelsPerUnit;
            int tw = Mathf.RoundToInt(lm.designWidth * tpu), th = Mathf.RoundToInt((ctx.y1 - ctx.y0) * tpu);
            Color32[] px = new Color32[tw * th];
            Color trailC = Hex(cfg.trailColor), edgeC = Hex(cfg.trailEdgeColor);
            List<Lane> ctxLanes = new List<Lane>();
            foreach (Lane l in lanes) if (LaneInWorld(l, ctx)) ctxLanes.Add(l);
            float hw = cfg.trailHalfWidth;
            for (int j = 0; j < th; j++)
            {
                float y = ctx.y0 + (j + 0.5f) / tpu;
                Color baseC = WithMeadows(GroundStop(y), y);
                // two worlds' ground blends over 140 units at their join (as the flat map's gradient did), so no seam shows
                string themeA, themeB; float blendB;
                ThemeBlend(y, out themeA, out themeB, out blendB);
                for (int i = 0; i < tw; i++)
                {
                    float x = (i + 0.5f) / tpu;
                    // grass: the flat map's colour, with real grass detail and big soft patches
                    float patch = Fbm(x / 70f, y / 70f);
                    Color c = ThemeGround(themeA, x, y, baseC, patch);
                    if (blendB > 0f) c = Color.Lerp(c, ThemeGround(themeB, x, y, baseC, patch), blendB);
                    c.a = 1f;

                    // villages: a trodden dirt square and the vegetable garden
                    foreach (Prop v in ctx.villages)
                    {
                        float vx = v.x, vb = UpY(v.y);
                        float dx = (x - (vx + 80)) / 82f, dy = (y - (vb + 150)) / 128f;
                        float k = Mathf.Sqrt(dx * dx + dy * dy);
                        if (k < 1.08f)
                        {
                            Color dirt = StyleDirt(v.style, v.theme);
                            Color gd = Sample("Gravel022", x / cfg.pathTile, y / cfg.pathTile);
                            dirt *= 0.75f + 0.25f * Lum(gd) / tex["Gravel022"].mean;
                            if (Paved(v.style) && (Mathf.Repeat(x - vx, 7f) < 0.5f || Mathf.Repeat(y - vb + (Mathf.Repeat(Mathf.Floor((x - vx) / 7f), 2f) * 2.5f), 5f) < 0.5f)) dirt *= 0.86f;
                            c = Color.Lerp(c, dirt, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.08f, 0.9f, k)));
                        }
                        float gu = x - vx, gv = y - vb;
                        if ((string.IsNullOrEmpty(v.style) || v.style == "farm") && gu > 98 && gu < 150 && gv > 30 && gv < 62)
                        {
                            Color soil = Hex("#6E4A2A") * (0.8f + 0.25f * Lum(Sample("Ground048", x / 20f, y / 20f)) / tex["Ground048"].mean);
                            if (Mathf.Repeat(gv - 31f, 8f) < 3f) soil *= 0.75f;   // furrows
                            c = soil;
                        }
                    }

                    // cottage yards: a smaller trodden patch in front of each extra house
                    foreach (Prop yd in ctx.yards)
                    {
                        float dx = (x - (yd.x + yd.w * 0.5f)) / (yd.w * 0.53f), dy = (y - (UpY(yd.y) + yd.h * 0.3f)) / (yd.h * 0.42f);
                        float k = Mathf.Sqrt(dx * dx + dy * dy);
                        if (k < 1.08f)
                        {
                            Color dirt = StyleDirt(yd.style, yd.theme);
                            Color gd = Sample("Gravel022", x / cfg.pathTile, y / cfg.pathTile);
                            dirt *= 0.75f + 0.25f * Lum(gd) / tex["Gravel022"].mean;
                            c = Color.Lerp(c, dirt, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.08f, 0.85f, k)));
                        }
                    }

                    // the squares' features: ice, beans drying, lawns, flower beds, picnic blankets, a pool
                    foreach (Prop f in ctx.feats)
                    {
                        if (Mathf.Abs(x - f.x) > f.w * 0.6f + 14f || Mathf.Abs(y - UpY(f.y)) > f.h * 0.6f + 14f) continue;
                        FeatureGround(f, x, y, ref c);
                    }

                    // lakes: a lighter wet shore around the water
                    foreach (Prop l in ctx.lakes)
                    {
                        float dx = (x - l.x) / l.rx, dy = (y - UpY(l.y)) / l.ry;
                        float k = Mathf.Sqrt(dx * dx + dy * dy);
                        if (k < 1.22f)
                        {
                            Color shore = l.ice ? Hex("#E8EEF3") : Hex("#B7A77E");
                            c = Color.Lerp(c, shore, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.22f, 1.02f, k)));
                            if (k < 1f) c = l.ice ? Hex("#C9DCE6") : Hex("#3D6F78");
                        }
                    }

                    // village roads and gate tracks: packed earth with two wheel ruts and worn grassy edges
                    foreach (Lane l in ctxLanes)
                    {
                        if (l.k == "creek") continue;
                        float ld = LaneDist(l, x, y, l.hw + 4f);
                        if (l.dead) ld = Mathf.Min(ld, (new Vector2(x, y) - l.p[l.p.Count - 1]).magnitude * (l.hw / (l.hw + 3.5f)));   // a turning place
                        if (ld > l.hw + 3f) continue;
                        Color gr = Sample("Gravel022", x / cfg.pathTile + 0.37f, y / cfg.pathTile);
                        Color earth = (l.k == "spur" ? Hex("#AE8858") : Hex("#A27B4F"));
                        string lth = ThemeAt(y);
                        if (lth == "snow") earth = Hex("#B0A189");
                        else if (lth == "canyon") earth = Hex("#A06E44");
                        earth *= 0.82f + 0.24f * Lum(gr) / tex["Gravel022"].mean;
                        if (l.k == "road" && !l.rail && Mathf.Abs(ld - 2.8f) < 0.9f) earth *= 0.84f;
                        if (l.rail)
                        {
                            earth = Hex("#8E877C") * (0.8f + 0.3f * Noise(x * 1.7f, y * 1.7f));
                            if (ld < l.hw - 1.4f && Mathf.Repeat(x, 4.6f) < 1.7f) earth = Hex("#5A3A1E") * (0.9f + 0.2f * Noise(x, y));
                        }
                        float en = (Fbm(x / 4f + 7f, y / 4f) - 0.5f) * 2f;
                        float e = Mathf.InverseLerp(l.hw + 2.5f + en, l.hw - 1f + en, ld);
                        c = Color.Lerp(c, Color.Lerp(c, earth, 0.55f), Mathf.Clamp01(e * 2f));
                        if (ld < l.hw - 1f + en) c = earth;
                    }

                    // the trail: packed dirt and gravel, worn edges and two faint wheel ruts
                    float across;
                    float d = TrailDist(x, y, out across);
                    if (d < hw + 3.5f)
                    {
                        Color gr = Sample("Gravel022", x / cfg.pathTile, y / cfg.pathTile);
                        Color dirt = Color.Lerp(trailC, new Color(gr.r, gr.g, gr.b) * 1.3f, 0.35f) * (0.82f + 0.24f * Lum(gr) / tex["Gravel022"].mean);
                        float rut = Mathf.Min(Mathf.Abs(across - 4.2f), Mathf.Abs(across + 4.2f));
                        if (rut < 1.1f) dirt *= 0.86f;
                        float edgeNoise = (Fbm(x / 5f, y / 5f) - 0.5f) * 2.4f;
                        float e = Mathf.InverseLerp(hw + 2.5f + edgeNoise, hw - 1.5f + edgeNoise, d);
                        Color worn = Color.Lerp(c, edgeC, 0.55f);
                        c = d > hw - 1.5f + edgeNoise ? Color.Lerp(c, worn, e) : dirt;
                        if (d <= hw - 1.5f + edgeNoise && d > hw - 3.5f + edgeNoise) c = Color.Lerp(dirt, worn, 0.35f);
                    }

                    // streams: a wet sandy bank and the dark water bed (the water itself is a mesh above it)
                    foreach (Lane l in ctxLanes)
                    {
                        if (l.k != "creek") continue;
                        float ld = LaneDist(l, x, y, l.hw + 5f);
                        if (ld > l.hw + 4f) continue;
                        Color shore = l.ice ? Hex("#E8EEF3") : Hex("#B7A77E");
                        c = Color.Lerp(c, shore, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(l.hw + 4f, l.hw + 0.5f, ld)));
                        if (ld < l.hw) c = l.ice ? Hex("#C9DCE6") : Hex("#3D6F78");
                    }

                    px[j * tw + i] = new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), 255);
                }
            }
            // baked ambient occlusion: soft darkening at the foot of trees, rocks and houses
            foreach (Vector3 a in ctx.ao)
            {
                int ci = Mathf.RoundToInt(a.x * tpu), cj = Mathf.RoundToInt((a.y - ctx.y0) * tpu), r = Mathf.CeilToInt(a.z * tpu);
                for (int j = cj - r; j <= cj + r; j++)
                {
                    if (j < 0 || j >= th) continue;
                    for (int i = ci - r; i <= ci + r; i++)
                    {
                        if (i < 0 || i >= tw) continue;
                        float dd = Mathf.Sqrt((i - ci) * (i - ci) + (j - cj) * (j - cj)) / r;
                        if (dd >= 1f) continue;
                        float f = 1f - 0.32f * (1f - dd * dd);
                        Color32 p = px[j * tw + i];
                        px[j * tw + i] = new Color32((byte)(p.r * f), (byte)(p.g * f), (byte)(p.b * f), 255);
                    }
                }
            }
            Texture2D t = new Texture2D(tw, th, TextureFormat.RGBA32, true, false);
            t.SetPixels32(px);
            t.Apply(true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 8;
            return t;
        }

        private static float GroundHeight(float x, float y, WorldCtx ctx)
        {
            float across;
            float d = TrailDist(x, y, out across);
            float h = (Fbm(x / 55f, y / 55f) - 0.5f) * 2f * cfg.groundRelief;
            h *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(cfg.trailHalfWidth + 2f, cfg.trailHalfWidth + 26f, d)); // no bumps on the path
            foreach (Prop l in ctx.lakes)
            {
                float dx = (x - l.x) / l.rx, dy = (y - UpY(l.y)) / l.ry;
                float k = Mathf.Sqrt(dx * dx + dy * dy);
                if (k < 1.25f) h = Mathf.Lerp(-2.5f, h, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.0f, 1.25f, k)));
            }
            foreach (Lane l in lanes)
            {
                float ld = LaneDist(l, x, y, l.hw + 12f);
                if (ld > l.hw + 12f) continue;
                if (l.k == "creek") h = Mathf.Lerp(-2.5f, h, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(l.hw + 1f, l.hw + 6f, ld)));
                else h *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(l.hw + 1f, l.hw + 10f, ld));
            }
            return h;
        }

        private static void BuildGround(WorldCtx ctx, Transform parent, Texture2D groundTex)
        {
            int cols = Mathf.RoundToInt(lm.designWidth / 4f) + 1;
            int rows = Mathf.RoundToInt((ctx.y1 - ctx.y0) / 4f) + 1;
            Vector3[] v = new Vector3[cols * rows];
            Vector2[] uv = new Vector2[cols * rows];
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    float x = lm.designWidth * i / (cols - 1f), y = Mathf.Lerp(ctx.y0, ctx.y1, j / (rows - 1f));
                    v[j * cols + i] = W3(x, y, GroundHeight(x, y, ctx));
                    uv[j * cols + i] = new Vector2(x / lm.designWidth, (y - ctx.y0) / (ctx.y1 - ctx.y0));
                }
            int[] tri = new int[(cols - 1) * (rows - 1) * 6];
            int n = 0;
            for (int j = 0; j < rows - 1; j++)
                for (int i = 0; i < cols - 1; i++)
                {
                    int a = j * cols + i, b = a + 1, c = a + cols, d = c + 1;
                    tri[n++] = a; tri[n++] = c; tri[n++] = b; tri[n++] = b; tri[n++] = c; tri[n++] = d;
                }
            Mesh m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.vertices = v; m.uv = uv; m.triangles = tri;
            m.RecalculateNormals(); m.RecalculateBounds();
            GameObject go = new GameObject("Ground");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = Lit(Color.white, 0.12f);
            mat.SetTexture("_BaseMap", groundTex);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        private static void BuildWater(WorldCtx ctx, Transform parent)
        {
            foreach (Prop l in ctx.lakes)
            {
                List<Vector3> v = new List<Vector3>();
                List<int> t = new List<int>();
                float cy = UpY(l.y);
                v.Add(W3(l.x, cy, 0.5f));
                const int seg = 64;
                for (int s = 0; s < seg; s++)
                {
                    float a = s * Mathf.PI * 2f / seg;
                    v.Add(W3(l.x + Mathf.Cos(a) * l.rx * 0.985f, cy + Mathf.Sin(a) * l.ry * 0.985f, 0.5f));
                    t.Add(0); t.Add(1 + (s + 1) % seg); t.Add(1 + s);
                }
                Mesh m = new Mesh();
                m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
                GameObject go = new GameObject("Water");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = l.ice ? Lit(Hex("#D7E8F0"), 0.75f) : Lit(Hex("#4E93AE"), 0.93f);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                // a light foam ring at the shoreline
                List<Vector3> fv = new List<Vector3>();
                List<int> ft = new List<int>();
                for (int s = 0; s <= seg; s++)
                {
                    float a = s * Mathf.PI * 2f / seg;
                    float wob = 1f + 0.012f * Mathf.Sin(a * 7f);
                    fv.Add(W3(l.x + Mathf.Cos(a) * l.rx * 0.95f * wob, cy + Mathf.Sin(a) * l.ry * 0.95f * wob, 0.55f));
                    fv.Add(W3(l.x + Mathf.Cos(a) * l.rx * 0.995f, cy + Mathf.Sin(a) * l.ry * 0.995f, 0.55f));
                    if (s < seg) { int b = s * 2; ft.Add(b); ft.Add(b + 2); ft.Add(b + 1); ft.Add(b + 1); ft.Add(b + 2); ft.Add(b + 3); }
                }
                Mesh fm = new Mesh();
                fm.SetVertices(fv); fm.SetTriangles(ft, 0); fm.RecalculateNormals();
                GameObject fgo = new GameObject("Foam");
                fgo.transform.SetParent(parent, false);
                fgo.AddComponent<MeshFilter>().sharedMesh = fm;
                MeshRenderer fr = fgo.AddComponent<MeshRenderer>();
                fr.sharedMaterial = Lit(l.ice ? Hex("#FFFFFF") : Hex("#D9EEF2"), 0.4f);
                fr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------------ materials

        private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        private static Shader litShader;

        private static Material Lit(Color c, float smooth)
        {
            if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
            Material m = new Material(litShader);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_EnvironmentReflections", smooth > 0.5f ? 1f : 0f);
            m.SetFloat("_SpecularHighlights", smooth > 0.5f ? 1f : 0f);   // matte ground, wood and leaves: no shine
            if (smooth <= 0.5f) { m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); }
            return m;
        }

        // ------------------------------------------------------------------ flat-shaded mesh building

        /// <summary>Collects flat-shaded triangles per colour and emits one combined mesh per colour.</summary>
        private class Meshes
        {
            private class Acc { public List<Vector3> v = new List<Vector3>(); public List<Vector3> n = new List<Vector3>(); public float smooth; }
            private readonly Dictionary<Color32, Acc> acc = new Dictionary<Color32, Acc>();

            public void Tri(Color c, Vector3 a, Vector3 b, Vector3 d, float smooth = 0.12f)
            {
                Color32 k = c;
                Acc x;
                if (!acc.TryGetValue(k, out x)) acc[k] = x = new Acc { smooth = smooth };
                Vector3 nn = Vector3.Cross(b - a, d - a).normalized;
                x.v.Add(a); x.v.Add(b); x.v.Add(d);
                x.n.Add(nn); x.n.Add(nn); x.n.Add(nn);
            }

            public void Tri2(Color c, Vector3 a, Vector3 b, Vector3 d, float smooth = 0.12f) { Tri(c, a, b, d, smooth); Tri(c, a, d, b, smooth); }

            public void Emit(Transform parent)
            {
                foreach (KeyValuePair<Color32, Acc> kv in acc)
                {
                    Mesh m = new Mesh { indexFormat = IndexFormat.UInt32 };
                    m.SetVertices(kv.Value.v);
                    m.SetNormals(kv.Value.n);
                    int[] t = new int[kv.Value.v.Count];
                    for (int i = 0; i < t.Length; i++) t[i] = i;
                    m.SetTriangles(t, 0);
                    m.RecalculateBounds();
                    GameObject go = new GameObject("Props_" + ColorUtility.ToHtmlStringRGB(kv.Key));
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    MeshRenderer mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = Lit(kv.Key, kv.Value.smooth);
                    mr.shadowCastingMode = ShadowCastingMode.On;
                }
            }
        }

        private static Vector3[] icoV;
        private static int[] icoT;

        /// <summary>A unit icosphere (one subdivision).</summary>
        private static void Ico()
        {
            if (icoV != null) return;
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            List<Vector3> v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            List<int> f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            Dictionary<long, int> mid = new Dictionary<long, int>();
            Func<int, int, int> M = (a, b) =>
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                int r;
                if (mid.TryGetValue(key, out r)) return r;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                mid[key] = v.Count - 1;
                return v.Count - 1;
            };
            List<int> f2 = new List<int>();
            for (int i = 0; i < f.Count; i += 3)
            {
                int a = M(f[i], f[i + 1]), b = M(f[i + 1], f[i + 2]), c = M(f[i + 2], f[i]);
                f2.AddRange(new[] { f[i], a, c, f[i + 1], b, a, f[i + 2], c, b, a, b, c });
            }
            icoV = v.ToArray(); icoT = f2.ToArray();
        }

        /// <summary>A lumpy low-poly blob (tree crown, bush, rock).</summary>
        private static void Blob(Meshes m, Color c, Vector3 centre, Vector3 radius, float seed, float lump, float smooth = 0.12f, float shadeTop = 1.08f)
        {
            Ico();
            Vector3[] p = new Vector3[icoV.Length];
            for (int i = 0; i < icoV.Length; i++)
            {
                Vector3 d = icoV[i];
                float k = 1f + (Hash(d.x * 3.1f + seed, d.y * 2.7f + d.z * 1.9f) - 0.5f) * 2f * lump;
                p[i] = centre + Vector3.Scale(d * k, radius);
            }
            for (int i = 0; i < icoT.Length; i += 3)
            {
                Vector3 a = p[icoT[i]], b = p[icoT[i + 1]], d = p[icoT[i + 2]];
                float up = ((a + b + d) / 3f - centre).y / Mathf.Max(0.01f, radius.y);
                Color cc = up > 0.35f ? c * shadeTop : c;   // sunlit tops a touch lighter
                cc.a = 1f;
                m.Tri(Quantize(cc), a, d, b, smooth);
            }
        }

        /// <summary>Colours are rounded so props share a few dozen materials.</summary>
        private static Color Quantize(Color c) { return new Color(Mathf.Round(c.r * 40f) / 40f, Mathf.Round(c.g * 40f) / 40f, Mathf.Round(c.b * 40f) / 40f, 1f); }

        private static void Cone(Meshes m, Color c, Vector3 b, float r, float h, int seg, float rot, bool cap = true)
        {
            Vector3 top = b + Vector3.up * h;
            for (int s = 0; s < seg; s++)
            {
                float a0 = rot + s * Mathf.PI * 2f / seg, a1 = rot + (s + 1) * Mathf.PI * 2f / seg;
                Vector3 p0 = b + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), p1 = b + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                m.Tri(Quantize(c), p0, top, p1);
                if (cap) m.Tri(Quantize(c * 0.7f), p1, b, p0);
            }
        }

        private static void Cyl(Meshes m, Color c, Vector3 b, Vector3 axis, float r0, float r1, int seg)
        {
            Vector3 up = axis.normalized, side = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized, fwd = Vector3.Cross(up, side);
            Vector3 top = b + axis;
            for (int s = 0; s < seg; s++)
            {
                float a0 = s * Mathf.PI * 2f / seg, a1 = (s + 1) * Mathf.PI * 2f / seg;
                Vector3 d0 = side * Mathf.Cos(a0) + fwd * Mathf.Sin(a0), d1 = side * Mathf.Cos(a1) + fwd * Mathf.Sin(a1);
                Vector3 p0 = b + d0 * r0, p1 = b + d1 * r0, q0 = top + d0 * r1, q1 = top + d1 * r1;
                m.Tri(Quantize(c), p0, q0, p1); m.Tri(Quantize(c), p1, q0, q1);
                m.Tri2(Quantize(c * 1.1f), q0, top, q1);
                m.Tri2(Quantize(c * 0.8f), p1, b, p0);
            }
        }

        private static void Box(Meshes m, Color c, Vector3 centre, Vector3 size, float rotY, float smooth = 0.12f)
        {
            Quaternion q = Quaternion.Euler(0, rotY, 0);
            Vector3 h = size * 0.5f;
            Vector3[] p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = centre + q * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            int[][] faces = { new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 }, new[] { 2, 6, 7, 3 }, new[] { 0, 1, 5, 4 } };
            float[] shade = { 0.92f, 0.85f, 0.88f, 0.95f, 1.08f, 0.7f };
            for (int f = 0; f < 6; f++)
            {
                int[] k = faces[f];
                Color cc = Quantize(c * shade[f]);
                m.Tri(cc, p[k[0]], p[k[1]], p[k[2]], smooth);
                m.Tri(cc, p[k[0]], p[k[2]], p[k[3]], smooth);
            }
        }

        // ------------------------------------------------------------------ village roads and streams

        /// <summary>A road, a gate track or a stream: a polyline in design units (y up) with a half width.</summary>
        private class Lane { public string k; public List<Vector2> p = new List<Vector2>(); public float hw, x0, x1, y0, y1; public bool ice, dead, rail; }
        private static readonly List<Lane> lanes = new List<Lane>();

        private static void BuildLanes()
        {
            lanes.Clear();
            foreach (Prop pr in pf.props)
            {
                if ((pr.k != "road" && pr.k != "creek" && pr.k != "spur") || pr.pts == null || pr.pts.Length < 4) continue;
                Lane l = new Lane { k = pr.k, hw = pr.w, ice = pr.ice, dead = pr.dead, rail = pr.rail, x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f };
                for (int i = 0; i + 1 < pr.pts.Length; i += 2)
                {
                    Vector2 q = new Vector2(pr.pts[i], UpY(pr.pts[i + 1]));
                    l.p.Add(q);
                    l.x0 = Mathf.Min(l.x0, q.x); l.x1 = Mathf.Max(l.x1, q.x); l.y0 = Mathf.Min(l.y0, q.y); l.y1 = Mathf.Max(l.y1, q.y);
                }
                lanes.Add(l);
            }
        }

        /// <summary>Distance from a point to the lane's centre line (1e9 when far outside its box).</summary>
        private static float LaneDist(Lane l, float x, float y, float reach)
        {
            if (x < l.x0 - reach || x > l.x1 + reach || y < l.y0 - reach || y > l.y1 + reach) return 1e9f;
            float best = 1e9f;
            Vector2 p = new Vector2(x, y);
            for (int i = 0; i < l.p.Count - 1; i++)
            {
                Vector2 a = l.p[i], b = l.p[i + 1];
                if (Mathf.Max(a.x, b.x) < x - reach || Mathf.Min(a.x, b.x) > x + reach) continue;
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            return best;
        }

        /// <summary>How far outside the nearest road / stream edge a point is (negative inside one).</summary>
        private static float LaneEdge(float x, float y, bool creeksOnly = false)
        {
            float best = 1e9f;
            foreach (Lane l in lanes)
            {
                if (creeksOnly && l.k != "creek") continue;
                float d = LaneDist(l, x, y, l.hw + 40f);
                if (d < 1e8f) best = Mathf.Min(best, d - l.hw);
            }
            return best;
        }

        private static bool LaneInWorld(Lane l, WorldCtx ctx) { return l.y1 + 20f > ctx.y0 && l.y0 - 20f < ctx.y1; }

        /// <summary>A box standing on the map: centre and direction in design units (y up), heights above the ground.</summary>
        private static void MapBox(Meshes m, Color c, Vector2 centre, Vector2 dir, float len, float wid, float h0, float h1)
        {
            Vector2 d = dir.normalized * (len * 0.5f), n = new Vector2(-dir.y, dir.x).normalized * (wid * 0.5f);
            Vector2[] q = { centre - d - n, centre + d - n, centre + d + n, centre - d + n };
            Vector3[] lo = new Vector3[4], hi = new Vector3[4];
            for (int i = 0; i < 4; i++) { lo[i] = W3(q[i].x, q[i].y, h0); hi[i] = W3(q[i].x, q[i].y, h1); }
            Color top = Quantize(c * 1.06f);
            m.Tri2(top, hi[0], hi[1], hi[2]); m.Tri2(top, hi[0], hi[2], hi[3]);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Color side = Quantize(c * (i % 2 == 0 ? 0.86f : 0.74f));
                m.Tri2(side, lo[i], lo[j], hi[j]); m.Tri2(side, lo[i], hi[j], hi[i]);
            }
        }

        /// <summary>A wooden bridge carrying a path of half width hw over a stream: planks across, a rail and posts each side.</summary>
        private static void PlankBridge(Meshes m, List<Vector2> path, float hw, Lane creek)
        {
            float span = creek.hw + 4.5f;
            int count = 0;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector2 p = path[i];
                float d = LaneDist(creek, p.x, p.y, span + 2f);
                if (d > span) continue;
                Vector2 t = (path[i + 1] - p).normalized;
                Vector2 nrm = new Vector2(-t.y, t.x);
                float arch = 1.2f * (1f - (d / span) * (d / span));
                float top = 1.4f + arch;
                rng = new System.Random(PosSeed(p.x, p.y, "plank"));
                MapBox(m, Hex("#B27A42") * R(0.86f, 1.08f), p, nrm, hw * 2f + 4f, 1.7f, top - 0.9f, top);
                if (count % 3 == 0)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector2 q = p + nrm * side * (hw + 1.6f);
                        MapBox(m, Hex("#6A4222"), q, t, 1.4f, 1.4f, -1.5f, top + 4.2f);
                    }
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 q = p + nrm * side * (hw + 1.6f);
                    MapBox(m, Hex("#7A4E2A"), q, t, (path[i + 1] - p).magnitude + 0.4f, 1.1f, top + 3f, top + 4.1f);
                }
                count++;
            }
        }

        private static List<Vector2> Densify(List<Vector2> pts, float step)
        {
            List<Vector2> o = new List<Vector2>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((pts[i + 1] - pts[i]).magnitude / step));
                for (int k = 0; k < n; k++) o.Add(Vector2.Lerp(pts[i], pts[i + 1], k / (float)n));
            }
            o.Add(pts[pts.Count - 1]);
            return o;
        }

        /// <summary>Bridges where the trail and the village tracks cross a stream, and reeds and stones along its banks.</summary>
        private static void LaneProps(WorldCtx ctx, Meshes m)
        {
            foreach (Lane c in lanes)
            {
                if (c.k != "creek" || !LaneInWorld(c, ctx)) continue;
                List<Vector2> near = new List<Vector2>();
                foreach (Vector2 tp in trail) if (tp.y > c.y0 - 40f && tp.y < c.y1 + 40f) near.Add(tp);
                if (near.Count > 1) PlankBridge(m, Densify(near, 1.6f), cfg.trailHalfWidth, c);
                foreach (Lane r in lanes)
                    if ((r.k == "road" || r.k == "spur") && LaneInWorld(r, ctx)) PlankBridge(m, Densify(r.p, 1.6f), r.hw, c);
                if (c.ice) continue;
                List<Vector2> d = Densify(c.p, 5f);
                for (int i = 1; i < d.Count - 1; i++)
                {
                    rng = new System.Random(PosSeed(d[i].x, d[i].y, "bank"));
                    if (rng.NextDouble() > 0.3) continue;
                    Vector2 t = (d[i + 1] - d[i - 1]).normalized, nrm = new Vector2(-t.y, t.x) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                    Vector2 q = d[i] + nrm * (c.hw + R(0.5f, 2.5f));
                    float across;
                    if (q.x < 6 || q.x > lm.designWidth - 6 || TrailDist(q.x, q.y, out across) < cfg.trailHalfWidth + 10f) continue;
                    bool nearTrack = false;
                    foreach (Lane r in lanes) if (r.k != "creek" && LaneDist(r, q.x, q.y, 20f) < r.hw + 12f) nearTrack = true;
                    if (nearTrack) continue;
                    if (rng.NextDouble() < 0.6) Reeds(m, q.x, q.y);
                    else Rock(ctx, m, q.x, q.y, R(2.5f, 4.5f));
                }
            }
        }

        private static void Rails(WorldCtx ctx, Meshes m)
        {
            foreach (Lane l in lanes)
            {
                if (!l.rail || !LaneInWorld(l, ctx)) continue;
                List<Vector2> d = Densify(l.p, 3f);
                for (int i = 0; i < d.Count - 1; i++)
                {
                    Vector2 t = (d[i + 1] - d[i]), n = new Vector2(-t.y, t.x).normalized;
                    foreach (float s in new[] { -2.4f, 2.4f })
                    {
                        Vector2 c = (d[i] + d[i + 1]) * 0.5f + n * s;
                        float g = Gh(ctx, c.x, c.y);
                        MapBox(m, Hex("#B8BEC4"), c, t, t.magnitude + 0.1f, 0.7f, g + 0.3f, g + 1.1f);
                    }
                }
            }
        }

        private static void BuildCreekWater(WorldCtx ctx, Transform parent)
        {
            foreach (Lane c in lanes)
            {
                if (c.k != "creek" || !LaneInWorld(c, ctx)) continue;
                List<Vector2> d = Densify(c.p, 3f);
                foreach (bool foam in new[] { false, true })
                {
                    List<Vector3> v = new List<Vector3>();
                    List<int> t = new List<int>();
                    for (int i = 0; i < d.Count; i++)
                    {
                        Vector2 tg = (d[Mathf.Min(d.Count - 1, i + 1)] - d[Mathf.Max(0, i - 1)]).normalized, n = new Vector2(-tg.y, tg.x);
                        if (!foam)
                        {
                            Vector2 a = d[i] + n * c.hw * 0.97f, b = d[i] - n * c.hw * 0.97f;
                            v.Add(W3(a.x, a.y, 0.5f)); v.Add(W3(b.x, b.y, 0.5f));
                        }
                        else
                        {
                            // a light rim along both banks
                            foreach (float s in new[] { 1f, -1f })
                            {
                                Vector2 a = d[i] + n * s * c.hw * 0.86f, b = d[i] + n * s * c.hw;
                                v.Add(W3(a.x, a.y, 0.55f)); v.Add(W3(b.x, b.y, 0.55f));
                            }
                        }
                    }
                    int stride = foam ? 4 : 2;
                    for (int i = 0; i < d.Count - 1; i++)
                        for (int k = 0; k < stride; k += 2)
                        {
                            int a = i * stride + k, b = a + 1, a2 = a + stride, b2 = b + stride;
                            t.Add(a); t.Add(a2); t.Add(b); t.Add(b); t.Add(a2); t.Add(b2);
                            t.Add(a); t.Add(b); t.Add(a2); t.Add(b); t.Add(b2); t.Add(a2);
                        }
                    Mesh mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(v); mesh.SetTriangles(t, 0);
                    Vector3[] nn = new Vector3[v.Count];
                    for (int i = 0; i < nn.Length; i++) nn[i] = Vector3.up;
                    mesh.normals = nn;
                    GameObject go = new GameObject(foam ? "CreekFoam" : "Creek");
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MeshRenderer mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = foam ? Lit(c.ice ? Hex("#FFFFFF") : Hex("#D9EEF2"), 0.4f) : (c.ice ? Lit(Hex("#D7E8F0"), 0.75f) : Lit(Hex("#4E93AE"), 0.93f));
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        // ------------------------------------------------------------------ props

        private static System.Random rng;
        private static List<Prop> curVillages = new List<Prop>();
        private static readonly List<Prop> villageAreas = new List<Prop>();   // every village square and cottage yard (map-wide)

        /// <summary>Inside a village square or a cottage yard (x, y up from the map bottom)?</summary>
        private static bool InVillage(float x, float y, float pad)
        {
            foreach (Prop v in villageAreas)
                if (x > v.x - pad && x < v.x + v.w + pad && y > UpY(v.y) - pad && y < UpY(v.y) + v.h + pad) return true;
            return false;
        }

        /// <summary>Does the rectangle overlap a village square or a cottage yard?</summary>
        private static bool BoxHitsVillage(float x1, float x2, float y1, float y2)
        {
            foreach (Prop v in villageAreas)
                if (x2 > v.x && x1 < v.x + v.w && y2 > UpY(v.y) && y1 < UpY(v.y) + v.h) return true;
            return false;
        }
        private static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        private static void BuildProps(WorldCtx ctx, Meshes m)
        {
            rng = new System.Random(4000 + ctx.index);
            curVillages = ctx.villages;
            foreach (Prop p in ctx.props)
            {
                float yUp = UpY(p.y);
                rng = new System.Random(PosSeed(p.x, yUp, p.k));   // the same object comes out the same in neighbouring worlds
                switch (p.k)
                {
                    case "tree": Tree(ctx, m, p.x, yUp - p.s * 0.5f, p.s, p.c); break;
                    case "pine": Pine(ctx, m, p.x, yUp - p.s * 0.5f, p.s, p.snow); break;
                    case "bush": Bush(ctx, m, p.x, yUp - p.s * 0.2f, p.s, p.c); break;
                    case "rock": Rock(ctx, m, p.x, yUp, p.s); break;
                    case "grass": Tuft(ctx, m, p.x, yUp); break;
                    case "reeds": Reeds(m, p.x, yUp); break;
                    case "house": Building(ctx, m, p); break;
                    case "feat": Feature(ctx, m, p); break;
                    case "village": Village(ctx, m, p); break;
                    case "bridge": Bridge(m, p); break;
                    case "peak": Peak(ctx, m, p); break;
                    case "cactus": Cactus(ctx, m, p.x, yUp, p.s); break;
                    case "mesa": Mesa(ctx, m, p); break;
                }
            }
            Pebbles(ctx, m);
            Scatter(ctx, m);
            LaneProps(ctx, m);
            Rails(ctx, m);
        }

        /// <summary>Open ground? Checked against the whole map (not just this picture), so every render agrees.</summary>
        private static bool Free(float x, float y, float trailGap, float pad, List<Prop> extra)
        {
            float across;
            if (x < 12 || x > lm.designWidth - 12) return false;
            if (TrailDist(x, y, out across) < trailGap) return false;
            if (InVillage(x, y, pad)) return false;
            if (LaneEdge(x, y) < pad + 4f || LaneEdge(x, y + 24f) < pad + 2f) return false;
            foreach (Prop l in pf.props) { if (l.k != "lake") continue; float dx = (x - l.x) / (l.rx + pad), dy = (y - UpY(l.y)) / (l.ry + pad); if (dx * dx + dy * dy < 1f) return false; }
            foreach (Prop p in extra) { float dx = x - p.x, dy = y - UpY(p.y); if (dx * dx + dy * dy < (pad + 20) * (pad + 20)) return false; }
            foreach (Prop p in pf.props)
                if (p.k == "tree" || p.k == "pine" || p.k == "mesa" || p.k == "house")
                {
                    float dx = x - p.x, dy = y - UpY(p.y);
                    if (dx * dx + dy * dy < (pad + 20) * (pad + 20)) return false;
                }
            return true;
        }

        /// <summary>Theme details the flat map did not have room for (placed only in open ground, never near the trail).</summary>
        private static void Scatter(WorldCtx ctx, Meshes m)
        {
            for (int wi = 0; wi < lm.worlds.Length; wi++)
            {
                LMWorld w = lm.worlds[wi];
                if (w.theme != "canyon" || w.bandBottom > ctx.y1 + 60 || w.bandBottom + w.bandHeight < ctx.y0 - 60) continue;
                ScatterWorld(ctx, m, wi + 1, w.bandBottom, w.bandHeight);
            }
        }

        private static void ScatterWorld(WorldCtx ctx, Meshes m, int index, float bandBottom, float bandHeight)
        {
            System.Random r = new System.Random(900 + index);
            List<Prop> added = new List<Prop>();
            Func<float, float, float> RR = (a, b) => a + (float)r.NextDouble() * (b - a);
            int mesas = 0;
            for (int k = 0; k < 400 && mesas < 4; k++)
            {
                float x = RR(40, lm.designWidth - 40), y = RR(bandBottom + 60, bandBottom + bandHeight - 60);
                if (!Free(x, y, 95f, 60f, added)) continue;
                Prop p = new Prop { k = "mesa", x = x, y = pf.H - y, w = RR(70, 100), h = RR(40, 55) };
                added.Add(p);
                Mesa(ctx, m, p);
                mesas++;
            }
            for (int k = 0; k < 60; k++)
            {
                float x = RR(10, lm.designWidth - 10), y = RR(bandBottom, bandBottom + bandHeight);
                if (!Free(x, y, 22f, 4f, added)) continue;
                rng = new System.Random(PosSeed(x, y, "scatter"));
                if (k % 3 == 0) Rock(ctx, m, x, y, RR(4, 8));
                else
                {
                    Vector3 b = W3(x, y, Gh(ctx, x, y));
                    for (int t = 0; t < 4; t++) { float a = t * 1.6f + RR(0, 0.5f); Cone(m, Hex("#B9A25A") * RR(0.9f, 1.1f), b + new Vector3(Mathf.Cos(a) * 1.3f, 0, Mathf.Sin(a) * 1.3f), 1f, RR(4, 7), 3, a, false); }
                }
            }
        }

        private static int PosSeed(float x, float y, string k)
        {
            unchecked { int h = (int)(x * 73.0f) * 73856093 ^ (int)(y * 19.0f) * 19349663 ^ (k != null ? k.GetHashCode() : 0); return h & 0x7fffffff; }
        }

        private static float Gh(WorldCtx ctx, float x, float y) { return GroundHeight(x, y, ctx); }

        private static void Tree(WorldCtx ctx, Meshes m, float x, float y, float s, string[] c)
        {
            float sc = s / 50f * R(0.85f, 1.15f);
            float g = Gh(ctx, x, y);
            Vector3 b = W3(x, y, g);
            Color trunk = Hex("#6B4423");
            float th = 15f * sc;
            Cyl(m, trunk, b - Vector3.up, Vector3.up * (th + 1f), 2.2f * sc, 1.5f * sc, 6);
            Color dark = Hex(c != null && c.Length > 0 ? c[0] : "#3E7A36"), mid = Hex(c != null && c.Length > 1 ? c[1] : "#5C9C46"), lite = Hex(c != null && c.Length > 2 ? c[2] : "#8CC765");
            float cr = 16.5f * sc;
            Vector3 top = b + Vector3.up * (th + cr * 0.6f);
            float seed = x * 0.37f + y * 0.11f;
            Blob(m, dark, top + new Vector3(-cr * 0.45f, -cr * 0.15f, R(-2, 2)), new Vector3(cr * 0.8f, cr * 0.7f, cr * 0.8f), seed, 0.16f);
            Blob(m, dark, top + new Vector3(cr * 0.5f, -cr * 0.2f, R(-2, 2)), new Vector3(cr * 0.75f, cr * 0.65f, cr * 0.75f), seed + 1, 0.16f);
            Blob(m, mid, top + new Vector3(0, cr * 0.25f, -cr * 0.2f), new Vector3(cr * 0.85f, cr * 0.75f, cr * 0.85f), seed + 2, 0.15f);
            Blob(m, lite, top + new Vector3(-cr * 0.2f, cr * 0.65f, -cr * 0.35f), new Vector3(cr * 0.45f, cr * 0.38f, cr * 0.45f), seed + 3, 0.12f, 0.12f, 1.05f);
            ctx.ao.Add(new Vector3(x, y, cr * 1.25f));
        }

        private static void Pine(WorldCtx ctx, Meshes m, float x, float y, float s, bool snow)
        {
            float sc = s / 50f * R(0.85f, 1.18f);
            Vector3 b = W3(x, y, Gh(ctx, x, y));
            Cyl(m, Hex("#5E3B1E"), b - Vector3.up, Vector3.up * (8f * sc), 1.8f * sc, 1.4f * sc, 5);
            Color lt = snow ? Hex("#5C8C70") : Hex("#3F7D4A"), dk = snow ? Hex("#3B6550") : Hex("#2B5C36");
            float rot = R(0, 6.28f);
            for (int k = 0; k < 5; k++)
            {
                float f = k / 4f;
                float r = (13.5f - 9f * f) * sc, h = (17f - 5f * f) * sc;
                Vector3 bb = b + Vector3.up * ((6f + k * 9.5f) * sc);
                Cone(m, k % 2 == 0 ? dk : lt, bb, r, h, 7, rot + k * 0.4f);
                if (snow) Cone(m, Hex("#F4F8FB"), bb + Vector3.up * h * 0.55f, r * 0.45f, h * 0.45f, 7, rot + k * 0.4f, false);
            }
            ctx.ao.Add(new Vector3(x, y, 11f * sc));
        }

        private static void Bush(WorldCtx ctx, Meshes m, float x, float y, float s, string[] c)
        {
            float sc = s / 20f;
            Vector3 b = W3(x, y, Gh(ctx, x, y));
            Color dark = Hex(c != null && c.Length > 0 ? c[0] : "#3E7A36"), mid = Hex(c != null && c.Length > 1 ? c[1] : "#5C9C46");
            Blob(m, dark, b + new Vector3(-5 * sc, 4 * sc, 0), new Vector3(7, 5.5f, 7) * sc, x, 0.15f);
            Blob(m, dark, b + new Vector3(5 * sc, 4 * sc, 1), new Vector3(6.5f, 5, 6.5f) * sc, x + 1, 0.15f);
            Blob(m, mid, b + new Vector3(0, 6.5f * sc, -1), new Vector3(7.5f, 6, 7.5f) * sc, x + 2, 0.14f);
            ctx.ao.Add(new Vector3(x, y, 11f * sc));
        }

        private static void Rock(WorldCtx ctx, Meshes m, float x, float y, float s)
        {
            Vector3 b = W3(x, y, Gh(ctx, x, y));
            Color c = Hex("#9AA0A6") * R(0.85f, 1.05f);
            Blob(m, c, b + Vector3.up * s * 0.25f, new Vector3(s, s * 0.6f, s * 0.8f), x * 3 + y, 0.28f, 0.2f);
            ctx.ao.Add(new Vector3(x, y, s * 1.4f));
        }

        private static void Tuft(WorldCtx ctx, Meshes m, float x, float y)
        {
            Vector3 b = W3(x, y, Gh(ctx, x, y));
            Color c = ThemeAt(y) == "autumn" ? Hex("#8A9A3E") : Hex("#4E8A3C");
            for (int k = 0; k < 5; k++)
            {
                float a = k * 1.25f + R(0, 0.6f);
                Vector3 bb = b + new Vector3(Mathf.Cos(a) * 1.4f, 0, Mathf.Sin(a) * 1.4f);
                Cone(m, c * R(0.9f, 1.15f), bb, 1.1f, R(5f, 8f), 3, a, false);
            }
            // now and then: a fern, a mushroom or a fallen log
            float r = (float)rng.NextDouble();
            if (r < 0.18f) { Vector3 mb = b + new Vector3(4, 0, 2); Cyl(m, Hex("#F1E7D6"), mb, Vector3.up * 2.4f, 0.6f, 0.5f, 5); Blob(m, Hex("#D64A35"), mb + Vector3.up * 2.6f, new Vector3(2.2f, 1.1f, 2.2f), x, 0.05f, 0.35f); }
            else if (r < 0.28f) { Vector3 lb = b + new Vector3(-6, 1.2f, 0); Cyl(m, Hex("#7A5232"), lb, new Vector3(13f, 0.4f, 3f), 1.6f, 1.5f, 7); }
        }

        private static void Reeds(Meshes m, float x, float y)
        {
            Vector3 b = W3(x, y, 0.3f);
            for (int k = -1; k <= 1; k++)
            {
                Vector3 bb = b + new Vector3(k * 2.2f, 0, R(-1, 1));
                Cone(m, Hex("#5E8C4A"), bb, 0.9f, R(10, 14), 3, k, false);
                Cyl(m, Hex("#7A5232"), bb + Vector3.up * R(8, 10), Vector3.up * 3f, 0.8f, 0.8f, 5);
            }
        }

        private static void Pebbles(WorldCtx ctx, Meshes m)
        {
            // small stones along both edges of the trail
            for (int i = 0; i < trail.Count; i += 3)
            {
                Vector2 p = trail[i];
                if (p.y < ctx.y0 || p.y > ctx.y1) continue;
                rng = new System.Random(PosSeed(i, 0, "pebble"));
                if (rng.NextDouble() > 0.35) continue;
                Vector2 t = (trail[Mathf.Min(trail.Count - 1, i + 1)] - trail[Mathf.Max(0, i - 1)]).normalized;
                Vector2 n = new Vector2(-t.y, t.x) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                Vector2 q = p + n * (cfg.trailHalfWidth + R(0.5f, 3.5f));
                bool inWater = false;
                foreach (Prop l in ctx.lakes) { float dx = (q.x - l.x) / l.rx, dy = (q.y - UpY(l.y)) / l.ry; if (dx * dx + dy * dy < 1.1f) inWater = true; }
                if (LaneEdge(q.x, q.y, true) < 1.5f) inWater = true;
                if (inWater) continue;
                float s = R(0.9f, 2.2f);
                Blob(m, Hex("#A9A49A") * R(0.8f, 1.05f), W3(q.x, q.y, Gh(ctx, q.x, q.y) + s * 0.2f), new Vector3(s, s * 0.6f, s * 0.8f), q.x + q.y, 0.25f, 0.2f);
            }
        }

        private static void House(WorldCtx ctx, Meshes m, Prop p)
        {
            float x = p.x, yb = UpY(p.y), w = p.w, h = p.h;
            float depth = w * 0.72f, wallH = h * 0.78f, rh = h * 0.62f;
            float g = Gh(ctx, x, yb);
            Color wall = Hex(p.wall), roof = Hex(p.roof);
            // the house body sits behind its front line (up the screen)
            Vector3 c = W3(x, yb + depth * sinT * 0.5f, g) + Vector3.up * wallH * 0.5f;
            Vector3 cz = new Vector3(c.x, c.y, (yb) / sinT + depth * 0.5f);
            c = new Vector3(c.x, g + wallH * 0.5f, cz.z);
            Box(m, wall, c, new Vector3(w, wallH, depth), 0f);
            // gable roof along x
            float zf = c.z - depth * 0.5f - 2.5f, zb = c.z + depth * 0.5f + 2.5f, yE = g + wallH, xl = x - w * 0.5f - 3f, xr = x + w * 0.5f + 3f;
            Vector3 ridgeF = new Vector3(x, yE + rh, c.z - depth * 0.5f - 2.5f), ridgeB = new Vector3(x, yE + rh, c.z + depth * 0.5f + 2.5f);
            Color rl = Quantize(roof * 1.05f), rd = Quantize(roof * 0.82f);
            m.Tri2(rl, new Vector3(xl, yE, zf), ridgeF, ridgeB); m.Tri2(rl, new Vector3(xl, yE, zf), ridgeB, new Vector3(xl, yE, zb));
            m.Tri2(rd, new Vector3(xr, yE, zf), new Vector3(xr, yE, zb), ridgeB); m.Tri2(rd, new Vector3(xr, yE, zf), ridgeB, ridgeF);
            Color gable = Quantize(wall * 0.95f);
            m.Tri2(gable, new Vector3(x - w * 0.5f, yE, c.z - depth * 0.5f), new Vector3(x, yE + rh * 0.92f, c.z - depth * 0.5f), new Vector3(x + w * 0.5f, yE, c.z - depth * 0.5f));
            m.Tri2(gable, new Vector3(x + w * 0.5f, yE, c.z + depth * 0.5f), new Vector3(x, yE + rh * 0.92f, c.z + depth * 0.5f), new Vector3(x - w * 0.5f, yE, c.z + depth * 0.5f));
            if (p.snow) { Box(m, Hex("#F7FAFC"), new Vector3(x - w * 0.18f, yE + rh * 0.72f, c.z), new Vector3(w * 0.3f, 1.2f, depth + 5f), 0f); Box(m, Hex("#F7FAFC"), new Vector3(x + w * 0.18f, yE + rh * 0.72f, c.z), new Vector3(w * 0.3f, 1.2f, depth + 5f), 0f); }
            // chimney, door, windows on the front (facing the camera)
            Box(m, Hex("#8A5A44"), new Vector3(x + w * 0.24f, yE + rh * 0.75f, c.z + depth * 0.15f), new Vector3(5.5f, rh * 0.9f, 5.5f), 0f);
            float zFront = c.z - depth * 0.5f - 0.3f;
            Box(m, Hex("#6B4423"), new Vector3(x, g + 6f, zFront), new Vector3(8f, 12f, 0.8f), 0f);
            foreach (float wx in new[] { x - w * 0.32f, x + w * 0.3f })
            {
                Box(m, Hex("#7A4A2A"), new Vector3(wx, g + wallH * 0.62f, zFront), new Vector3(9f, 8f, 0.6f), 0f);
                Box(m, Hex("#FFE59A"), new Vector3(wx, g + wallH * 0.62f, zFront - 0.25f), new Vector3(7f, 6f, 0.6f), 0f, 0.6f);
            }
            for (int k = 0; k < 3; k++) Blob(m, Hex(new[] { "#F5A3B0", "#F9D98A", "#C7B2EF" }[k]), new Vector3(x - w * 0.5f + 3 + k * 4.2f, g + 1.2f, zFront - 1.6f), Vector3.one * 1.6f, k + x, 0.1f);
            ctx.ao.Add(new Vector3(x, yb + 4f, w * 0.8f));
        }

        private static void Village(WorldCtx ctx, Meshes m, Prop v)
        {
            if (!string.IsNullOrEmpty(v.style) && v.style != "farm")
            {
                if (StyleFence(v.style)) Fence(ctx, m, v.x, UpY(v.y));
                return;
            }
            float x0 = v.x, vb = UpY(v.y);
            Func<float, float, Vector3> L = (u, w) => W3(x0 + u, vb + w, Gh(ctx, x0 + u, vb + w));
            // well
            Vector3 wb = L(70, 66);
            Cyl(m, Hex("#9AA2AA"), wb, Vector3.up * 7f, 8f, 8f, 12);
            Cyl(m, Hex("#4E6B78"), wb + Vector3.up * 6.6f, Vector3.up * 0.5f, 6.4f, 6.4f, 12);
            Box(m, Hex("#6B4423"), wb + new Vector3(-7.5f, 12f, 0), new Vector3(1.8f, 12f, 1.8f), 0f);
            Box(m, Hex("#6B4423"), wb + new Vector3(7.5f, 12f, 0), new Vector3(1.8f, 12f, 1.8f), 0f);
            Box(m, Hex("#B5652B"), wb + new Vector3(0, 19f, 0), new Vector3(20f, 2f, 13f), 0f);
            // woodpile and chopping stump
            Vector3 lb = L(14, 80);
            for (int r = 0; r < 3; r++) for (int k = 0; k < 3 - r; k++) Cyl(m, Hex("#9C6A3A"), lb + new Vector3(-7 + k * 4.4f + r * 2.2f, 2f + r * 3.6f, -6f), new Vector3(0, 0, 12f), 2f, 2f, 7);
            Cyl(m, Hex("#8B5A2B"), L(36, 80), Vector3.up * 5f, 5.5f, 5f, 9);
            // garden plants
            for (int r = 0; r < 4; r++)
                for (int k = 0; k < 6; k++)
                {
                    Vector3 pb = L(104 + k * 8, 33 + r * 8);
                    bool tomato = (r + k) % 3 == 0;
                    Blob(m, Hex(tomato ? "#4E8A3C" : "#5EA243"), pb + Vector3.up * 2f, new Vector3(2.6f, 2.2f, 2.6f), k + r * 7 + x0, 0.18f);
                    if (tomato) Blob(m, Hex("#E5603A"), pb + new Vector3(1.4f, 3f, -1.4f), Vector3.one * 1.1f, k, 0.05f, 0.4f);
                }
            // fence along the front, with a gap for the gate
            for (float u = 6; u < 158; u += 12)
            {
                if (u > 70 && u < 92) continue;
                Box(m, Hex("#8B5A2B"), L(u, 18) + Vector3.up * 4f, new Vector3(1.8f, 8f, 1.8f), 0f);
            }
            // the animal pen: posts all round, two rails, a water trough and a hay rack inside
            for (float u = 100; u <= 157; u += 9) { Box(m, Hex("#8B5A2B"), L(u, 162) + Vector3.up * 3.5f, new Vector3(1.6f, 7f, 1.6f), 0f); Box(m, Hex("#8B5A2B"), L(u, 208) + Vector3.up * 3.5f, new Vector3(1.6f, 7f, 1.6f), 0f); }
            for (float w = 162; w <= 209; w += 9) { Box(m, Hex("#8B5A2B"), L(100, w) + Vector3.up * 3.5f, new Vector3(1.6f, 7f, 1.6f), 0f); Box(m, Hex("#8B5A2B"), L(156, w) + Vector3.up * 3.5f, new Vector3(1.6f, 7f, 1.6f), 0f); }
            foreach (float hgt in new[] { 2.6f, 5.6f })
            {
                Vector3 a0 = L(100, 162), a1 = L(156, 162), b0 = L(100, 208), b1 = L(156, 208);
                Box(m, Hex("#A0703C"), (a0 + a1) * 0.5f + Vector3.up * hgt, new Vector3(a1.x - a0.x, 0.8f, 0.8f), 0f);
                Box(m, Hex("#A0703C"), (b0 + b1) * 0.5f + Vector3.up * hgt, new Vector3(b1.x - b0.x, 0.8f, 0.8f), 0f);
                Box(m, Hex("#A0703C"), (a0 + b0) * 0.5f + Vector3.up * hgt, new Vector3(0.8f, 0.8f, b0.z - a0.z), 0f);
                Box(m, Hex("#A0703C"), (a1 + b1) * 0.5f + Vector3.up * hgt, new Vector3(0.8f, 0.8f, b1.z - a1.z), 0f);
            }
            Box(m, Hex("#8B5A2B"), L(138, 168) + Vector3.up * 1.6f, new Vector3(16f, 3.2f, 5f), 0f);
            Box(m, Hex("#5A9BC4"), L(138, 168) + Vector3.up * 3.3f, new Vector3(14f, 0.4f, 3.6f), 0f, 0.8f);
            Box(m, Hex("#D9B85A"), L(106, 202) + Vector3.up * 2f, new Vector3(8f, 4f, 6f), 0f);
            // haystacks beside the upper houses
            foreach (Vector2 hs in new[] { new Vector2(20, 192), new Vector2(40, 200) })
            {
                Vector3 hb = L(hs.x, hs.y);
                Blob(m, Hex("#E2C25A"), hb + Vector3.up * 5f, new Vector3(9f, 8f, 7f), hs.x, 0.12f);
                Cone(m, Hex("#D4B04A"), hb + Vector3.up * 10f, 5f, 5f, 8, hs.y, false);
            }
            foreach (float[] seg in new[] { new[] { 4f, 70f }, new[] { 92f, 158f } })
                foreach (float hgt in new[] { 3f, 6.2f })
                {
                    Vector3 a = L(seg[0], 18), b = L(seg[1], 18);
                    Box(m, Hex("#A0703C"), (a + b) * 0.5f + Vector3.up * hgt, new Vector3(b.x - a.x, 0.9f, 0.9f), 0f);
                }
        }

        /// <summary>
        /// Height a tall thing may reach at ground point (x, y) without covering the trail on screen (the camera looks up the
        /// map, so a height h shows h * cos(tilt) further up): keeps every level button and the path in the open.
        /// </summary>
        private static float MaxHeightClearOfTrail(float x, float y, float want, float corridor)
        {
            float allowed = want;
            for (float t = 0f; t <= want; t += 6f)
            {
                float across;
                float sy = y + t * cosT;
                bool hit = TrailDist(x, sy, out across) < corridor;
                if (InVillage(x, sy, 10f)) hit = true;
                if (LaneEdge(x, sy) < 3f) hit = true;
                if (hit) { allowed = Mathf.Max(0f, t - 6f); break; }
            }
            return allowed;
        }

        /// <summary>A low-poly rocky mountain with a snow cap, squashed down wherever it would hide the trail.</summary>
        private static void Peak(WorldCtx ctx, Meshes m, Prop p)
        {
            float bx = p.x, by = UpY(p.y), w = p.w, H = p.h * 0.62f / cosT;
            // a peak that would have to be flattened to keep the trail or a village visible is left out (a mountain pass)
            if (BoxHitsVillage(bx - w * 0.5f - 15f, bx + w * 0.5f + 15f, by - w * 0.32f - 15f, by + w * 0.32f + 15f)) return;
            if (BoxHitsVillage(bx - w * 0.5f - 15f, bx + w * 0.5f + 15f, by - H * cosT - 15f, by + w * 0.32f)) return;
            if (MaxHeightClearOfTrail(bx, by, H, 30f) < H * 0.75f) return;
            const int seg = 10, rings = 6;
            float seed = bx * 0.13f + by * 0.071f;
            Vector3[,] v = new Vector3[rings + 1, seg];
            for (int r = 0; r <= rings; r++)
                for (int k = 0; k < seg; k++)
                {
                    float f = r / (float)rings;                                // 0 = foot, 1 = summit
                    float a = k * Mathf.PI * 2f / seg + seed;
                    float rad = (1f - f) * (1f - f * 0.15f);
                    float jitter = 1f + (Hash(k + seed, r * 1.7f) - 0.5f) * 0.35f * (1f - f * 0.5f);
                    float gx = bx + Mathf.Cos(a) * w * 0.5f * rad * jitter, gy = by + Mathf.Sin(a) * w * 0.32f * rad * jitter;
                    float h = H * (1f - Mathf.Pow(1f - f, 1.6f)) * (0.85f + 0.3f * Hash(k * 3.1f + seed, r));
                    h = Mathf.Min(h, MaxHeightClearOfTrail(gx, gy, h, 34f));
                    v[r, k] = W3(gx, gy, h + Gh(ctx, gx, gy) * (1f - f));
                }
            Color light = Hex(p.light, Hex("#B4C0CD")), shade = Hex(p.shade, Hex("#97A4B3")), snow = Hex("#F5F8FB");
            float snowFrom = 1f - Mathf.Clamp01(p.snowline > 0 ? p.snowline : 0.3f);
            for (int r = 0; r < rings; r++)
                for (int k = 0; k < seg; k++)
                {
                    int k2 = (k + 1) % seg;
                    Vector3 a = v[r, k], b = v[r, k2], c = v[r + 1, k], d = v[r + 1, k2];
                    float hf = ((a.y + b.y + c.y + d.y) * 0.25f) / Mathf.Max(1f, H);
                    bool cap = hf > snowFrom + (Hash(k + seed, r) - 0.5f) * 0.12f;
                    Color col = cap ? snow : ((k + r) % 3 == 0 ? shade : light);
                    m.Tri(Quantize(col), a, c, b);
                    m.Tri(Quantize(col), b, c, d);
                }
            ctx.ao.Add(new Vector3(bx, by, w * 0.45f));
        }

        private static void Cactus(WorldCtx ctx, Meshes m, float x, float y, float s)
        {
            Vector3 b = W3(x, y, Gh(ctx, x, y));
            Color g = Hex("#5E9E58"), dg = Hex("#4C8848");
            float h = Mathf.Min(s * 1.1f, MaxHeightClearOfTrail(x, y, s * 1.1f, 26f));
            Cyl(m, g, b, Vector3.up * h, s * 0.13f, s * 0.11f, 8);
            Cyl(m, dg, b + new Vector3(-s * 0.12f, h * 0.45f, 0), new Vector3(-s * 0.25f, 0, 0), s * 0.07f, s * 0.07f, 6);
            Cyl(m, dg, b + new Vector3(-s * 0.37f, h * 0.45f, 0), Vector3.up * h * 0.32f, s * 0.07f, s * 0.06f, 6);
            Cyl(m, dg, b + new Vector3(s * 0.12f, h * 0.6f, 0), new Vector3(s * 0.22f, 0, 0), s * 0.07f, s * 0.07f, 6);
            Cyl(m, dg, b + new Vector3(s * 0.34f, h * 0.6f, 0), Vector3.up * h * 0.28f, s * 0.07f, s * 0.06f, 6);
            ctx.ao.Add(new Vector3(x, y, s * 0.45f));
        }

        /// <summary>A layered sandstone mesa: stacked slabs, each a little narrower, in two sand colours.</summary>
        private static void Mesa(WorldCtx ctx, Meshes m, Prop p)
        {
            float x = p.x, y = UpY(p.y), w = p.w, H = Mathf.Min(p.h / cosT * 0.7f, MaxHeightClearOfTrail(x, y, p.h / cosT * 0.7f, 30f));
            int layers = 4;
            float g = Gh(ctx, x, y);
            for (int i = 0; i < layers; i++)
            {
                float f = i / (float)layers, lh = H / layers;
                float ww = w * (1f - f * 0.22f), dd = w * 0.55f * (1f - f * 0.22f);
                Vector3 c = W3(x, y + dd * 0.5f * sinT * 0.2f, g) + Vector3.up * (lh * (i + 0.5f));
                Box(m, i % 2 == 0 ? Hex("#D48A52") : Hex("#C0743F"), c, new Vector3(ww, lh, dd / sinT), 0f);
            }
            ctx.ao.Add(new Vector3(x, y, w * 0.6f));
        }

        private static void Bridge(Meshes m, Prop br)
        {
            // planks across the trail where it crosses the big lake
            int count = 0;
            for (int i = 0; i < trail.Count - 1; i++)
            {
                Vector2 p = trail[i];
                float dx = (p.x - br.x) / 170f, dy = (p.y - UpY(br.y)) / 52f;
                if (dx * dx + dy * dy > 1.25f) continue;
                count++;
                Vector2 t = (trail[i + 1] - p).normalized;
                float ang = Mathf.Atan2(t.x, t.y / sinT) * Mathf.Rad2Deg;
                Box(m, Hex("#B27A42") * R(0.85f, 1.1f), W3(p.x, p.y, 1.8f), new Vector3(26f, 1.4f, 4.6f / sinT), ang + 90f);
                // the side rails and their posts
                Vector2 nrm = new Vector2(-t.y, t.x);
                foreach (float side in new[] { -13f, 13f })
                {
                    Vector2 q = p + nrm * side;
                    Box(m, Hex("#7A4E2A"), W3(q.x, q.y, 6f), new Vector3(1.6f, 1.6f, 7f / sinT), ang);
                    if (count % 3 == 0) Box(m, Hex("#6A4222"), W3(q.x, q.y, 3.8f), new Vector3(1.8f, 5f, 1.8f), ang);
                }
            }
        }
    }
}
