using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// Life on the level map: water that moves (ripples drifting across every lake, glints, fish that swim and jump with a
    /// splash, ducks paddling), animals on the ground (deer, rabbits, foxes, goats, squirrels, hedgehogs, lizards,
    /// butterflies) and birds / eagles in the sky. Placement comes from Resources/MapWorlds/map_extras.json (spots that are
    /// clear of the trail, trees, water and signs); the art is Resources/MapCritters. Only the worlds near the screen animate.
    /// </summary>
    public sealed partial class MapScreen
    {
        [Serializable] private class ExLake { public float x, y, rx, ry; public bool ice, bridge; public int world; }
        [Serializable] private class ExSpot { public string kind; public float x, y, range; public int world; public bool flip; }
        [Serializable] private class ExFlyer { public string kind; public int world; public float y; public int seed; }
        [Serializable] private class ExWeather { public int world; public string kind; }
        [Serializable] private class Extras { public ExLake[] lakes; public ExSpot[] spots; public ExFlyer[] flyers; public ExMascot[] mascots; public ExVillage[] villages; public ExWeather[] weather; }
        private Extras extrasData;

        /// <summary>Loads map_extras.json once (lakes, animal spots, flyers, Sheru's places).</summary>
        private void LoadExtras()
        {
            if (extrasData != null) return;
            TextAsset ex = Resources.Load<TextAsset>("MapWorlds/map_extras");
            if (ex != null) extrasData = JsonUtility.FromJson<Extras>(ex.text);
        }
        [Serializable] private class CritterSize { public string name; public float w, h; }
        [Serializable] private class CritterSizes { public CritterSize[] items; }

        private enum Kind { Deer, Rabbit, Fox, Goat, Hedgehog, Squirrel, Lizard, Butterfly, Bird, Eagle, Fish, Duck, Ripple, Sparkle }

        private sealed class Actor
        {
            public Kind kind;
            public RectTransform rt;
            public Image img;
            public Sprite[] frames;
            public int world;
            public System.Random rng;
            public Vector2 home, pos;      // design units, y up
            public float range, dir = 1f, t, timer, phase, speed, size;
            public int state;
            public float alpha = 1f;
            // water
            public ExLake lake;
            public Vector2 centre, radii;  // swimming ellipse
            public float angle;
            public Image ring;             // splash ring (fish)
            public float ringT = -1f;
            public Vector2 ringPos;
        }

        /// <summary>The painted worlds are shown a little darker and softer, so the level buttons and animals stand out.</summary>
        private static readonly Color MapShade = new Color(0.97f, 0.97f, 0.96f, 1f);
        private static readonly Color CritterShade = new Color(0.94f, 0.95f, 0.93f, 1f);
        /// <summary>Animals are drawn a little larger than their real scale next to the trees, so they are easy to spot on a phone.</summary>
        private const float CritterScale = 1.35f;

        private RectTransform wildLayer, skyLayer;
        private RectTransform[] wildGroup, skyGroup;
        private readonly List<Actor> actors = new List<Actor>();
        private readonly Dictionary<string, Sprite> critterSprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Vector2> critterSize = new Dictionary<string, Vector2>();
        private static Sprite rippleSprite, sparkleSprite, ringSprite;

        // ------------------------------------------------------------------ build

        /// <summary>Creates the wildlife layers (under the level buttons) and the sky layer (over them).</summary>
        private void BuildWildlifeLayers()
        {
            int nw = mapData.worlds.Length;
            wildLayer = Stretch(NewRect(mapLayer, "Wildlife"));
            wildLayer.SetSiblingIndex(bgLayer.GetSiblingIndex() + 1);
            skyLayer = Stretch(NewRect(mapLayer, "Sky"));
            skyLayer.SetSiblingIndex(nodeLayer.GetSiblingIndex() + 1);
            // their own canvases: the animals moving every frame do not rebuild the level buttons
            wildLayer.gameObject.AddComponent<Canvas>();
            wildLayer.gameObject.AddComponent<GraphicRaycaster>(); // Sheru can be tapped (nothing else in this layer takes taps)
            skyLayer.gameObject.AddComponent<Canvas>();
            wildGroup = new RectTransform[nw];
            skyGroup = new RectTransform[nw];
            for (int i = 0; i < nw; i++)
            {
                wildGroup[i] = Stretch(NewRect(wildLayer, "World" + (i + 1) + "Wildlife"));
                skyGroup[i] = Stretch(NewRect(skyLayer, "World" + (i + 1) + "Sky"));
            }
        }

        private void BuildWildlife()
        {
            TextAsset sizes = Resources.Load<TextAsset>("MapCritters/critters");
            LoadExtras();
            if (sizes == null || extrasData == null) return;
            foreach (CritterSize c in JsonUtility.FromJson<CritterSizes>(sizes.text).items) critterSize[c.name] = new Vector2(c.w, c.h);
            Extras e = extrasData;
            int n = 0;
            foreach (ExLake l in e.lakes) BuildLake(l, n++);
            foreach (ExSpot s in e.spots) BuildAnimal(s, n++);
            foreach (ExFlyer f in e.flyers) BuildFlyer(f);
            BuildVillages(); // the villagers and their chimney smoke
            BuildSherus(); // after the animals, so Sheru stands in front of them
            BuildWeather(); // over everything in each world: snow, rain, mist, falling leaves...
        }

        private Sprite Critter(string name)
        {
            Sprite s;
            if (!critterSprites.TryGetValue(name, out s)) { s = Resources.Load<Sprite>("MapCritters/" + name); critterSprites[name] = s; }
            return s;
        }

        private Actor NewActor(Kind kind, int world, RectTransform parent, string[] frameNames, Vector2 pivot, int seed)
        {
            Actor a = new Actor();
            a.kind = kind;
            a.world = Mathf.Clamp(world - 1, 0, wildGroup.Length - 1);
            a.rng = new System.Random(seed * 7919 + 17);
            a.frames = new Sprite[frameNames.Length];
            for (int i = 0; i < frameNames.Length; i++) a.frames[i] = Critter(frameNames[i]);
            Vector2 sz = (critterSize.ContainsKey(frameNames[0]) ? critterSize[frameNames[0]] : new Vector2(10f, 10f)) * CritterScale;
            a.img = Img(parent, kind.ToString(), a.frames[0], CritterShade, sz * U, Vector2.zero, Vector2.zero);
            a.rt = a.img.rectTransform;
            a.rt.pivot = pivot;
            a.phase = (float)a.rng.NextDouble() * 10f;
            a.timer = 0.5f + (float)a.rng.NextDouble() * 3f;
            actors.Add(a);
            return a;
        }

        private float Rand(Actor a, float lo, float hi) { return lo + (float)a.rng.NextDouble() * (hi - lo); }

        private void BuildAnimal(ExSpot s, int seed)
        {
            Kind k; string[] f; Vector2 pivot = new Vector2(0.5f, 0.08f);
            switch (s.kind)
            {
                case "deer": k = Kind.Deer; f = new[] { "deer", "deer_graze" }; break;
                case "rabbit": k = Kind.Rabbit; f = new[] { "rabbit", "rabbit_hop" }; break;
                case "rabbit_white": k = Kind.Rabbit; f = new[] { "rabbit_white", "rabbit_white_hop" }; break;
                case "fox": k = Kind.Fox; f = new[] { "fox_a", "fox_b" }; break;
                case "fox_white": k = Kind.Fox; f = new[] { "fox_white_a", "fox_white_b" }; break;
                case "goat": k = Kind.Goat; f = new[] { "goat" }; break;
                case "hedgehog": k = Kind.Hedgehog; f = new[] { "hedgehog" }; break;
                case "squirrel": k = Kind.Squirrel; f = new[] { "squirrel" }; break;
                case "lizard": k = Kind.Lizard; f = new[] { "lizard" }; pivot = new Vector2(0.5f, 0.15f); break;
                case "butterfly":
                    k = Kind.Butterfly;
                    string[] colours = { "butterfly_yellow", "butterfly_purple", "butterfly_blue" };
                    f = new[] { colours[seed % 3] }; pivot = new Vector2(0.5f, 0.5f); break;
                default: return;
            }
            Actor a = NewActor(k, s.world, wildGroup[Mathf.Clamp(s.world - 1, 0, wildGroup.Length - 1)], f, pivot, seed);
            a.home = a.pos = new Vector2(s.x, s.y);
            a.range = s.range;
            a.dir = s.flip ? -1f : 1f;
            a.speed = k == Kind.Fox ? 9f : k == Kind.Goat ? 5f : k == Kind.Hedgehog ? 3f : 0f;
        }

        private void BuildFlyer(ExFlyer f)
        {
            int count = f.kind == "eagle" ? 1 : 1 + (f.seed % 3); // songbirds fly alone or in twos and threes
            for (int i = 0; i < count; i++)
            {
                Actor a = f.kind == "eagle"
                    ? NewActor(Kind.Eagle, f.world, skyGroup[Mathf.Clamp(f.world - 1, 0, skyGroup.Length - 1)], new[] { "eagle" }, new Vector2(0.5f, 0.5f), f.seed * 13 + i)
                    : NewActor(Kind.Bird, f.world, skyGroup[Mathf.Clamp(f.world - 1, 0, skyGroup.Length - 1)], new[] { "bird_up", "bird_down" }, new Vector2(0.5f, 0.5f), f.seed * 13 + i);
                a.home = new Vector2(mapData.designWidth * 0.5f, f.y);
                a.state = 0;                       // 0 = waiting off screen, 1 = flying
                a.timer = Rand(a, 0.5f, 6f) + i * 0.15f;
                a.size = i;                        // place in the flock
                a.pos = new Vector2(-40f, f.y);
                if (a.kind == Kind.Eagle) { a.state = 1; a.angle = Rand(a, 0f, 6.28f); a.speed = Rand(a, 0.18f, 0.28f); }
            }
        }

        private void BuildLake(ExLake l, int seed)
        {
            int w = Mathf.Clamp(l.world - 1, 0, wildGroup.Length - 1);
            RectTransform g = wildGroup[w];
            float side = 1f;
            // ripples drifting across the water: the water flows
            int ripples = l.ice ? 0 : (l.rx > 100f ? 8 : 4);
            for (int i = 0; i < ripples; i++)
            {
                Actor r = NewActor(Kind.Ripple, l.world, g, new[] { "fish_orange" }, new Vector2(0.5f, 0.5f), seed * 31 + i);
                r.img.sprite = RippleSprite();
                r.img.color = new Color(1f, 1f, 1f, 0f);
                r.rt.sizeDelta = new Vector2(Rand(r, 10f, 16f), 3f) * U;
                r.lake = l;
                r.t = Rand(r, 0f, 1f);
                r.speed = Rand(r, 0.12f, 0.22f);       // lake widths per second / 10
                r.phase = Rand(r, -0.55f, 0.55f);      // height on the lake
            }
            // glints on the water (brighter on ice)
            int sparkles = l.ice ? 4 : 3;
            for (int i = 0; i < sparkles; i++)
            {
                Actor s = NewActor(Kind.Sparkle, l.world, g, new[] { "fish_orange" }, new Vector2(0.5f, 0.5f), seed * 37 + i);
                s.img.sprite = SparkleSprite();
                float ang = Rand(s, 0f, 6.28f), rad = Rand(s, 0.15f, 0.7f);
                s.home = new Vector2(l.x + Mathf.Cos(ang) * l.rx * rad, l.y + Mathf.Sin(ang) * l.ry * rad);
                if (l.bridge && Mathf.Abs(s.home.x - l.x) < 26f) s.home.x += 40f * (s.home.x < l.x ? -1f : 1f);
                s.rt.sizeDelta = Vector2.one * 7f * U;
                s.rt.anchoredPosition = s.home * U;
                s.speed = Rand(s, 0.6f, 1.1f);
            }
            if (l.ice) return;
            // fish (two kinds) swimming under the surface, now and then jumping out with a splash
            int fish = l.bridge ? 4 : 2;
            for (int i = 0; i < fish; i++)
            {
                Actor f = NewActor(Kind.Fish, l.world, g, new[] { i % 2 == 0 ? "fish_orange" : "fish_blue" }, new Vector2(0.5f, 0.5f), seed * 41 + i);
                f.lake = l;
                side = l.bridge ? (i % 2 == 0 ? -1f : 1f) : 0f;
                f.centre = new Vector2(l.x + side * l.rx * 0.55f, l.y);
                f.radii = l.bridge ? new Vector2(l.rx * 0.28f, l.ry * 0.45f) : new Vector2(l.rx * 0.5f, l.ry * 0.45f);
                f.angle = Rand(f, 0f, 6.28f);
                f.speed = Rand(f, 0.35f, 0.6f) * (f.rng.NextDouble() < 0.5 ? -1f : 1f);
                f.timer = Rand(f, 3f, 10f);
                f.ring = Img(g, "Splash", RingSprite(), new Color(1f, 1f, 1f, 0f), new Vector2(14f, 5f) * U, Vector2.zero, Vector2.zero);
            }
            // ducks paddling on the bigger lakes
            if (l.rx >= 58f)
            {
                int ducks = l.bridge ? 2 : 1;
                for (int i = 0; i < ducks; i++)
                {
                    Actor d = NewActor(Kind.Duck, l.world, g, new[] { "duck" }, new Vector2(0.5f, 0.3f), seed * 43 + i);
                    side = l.bridge ? (i % 2 == 0 ? 1f : -1f) : 0f;
                    d.lake = l;
                    d.centre = new Vector2(l.x + side * l.rx * 0.55f, l.y);
                    d.radii = l.bridge ? new Vector2(l.rx * 0.25f, l.ry * 0.3f) : new Vector2(l.rx * 0.45f, l.ry * 0.3f);
                    d.angle = Rand(d, 0f, 6.28f);
                    d.speed = Rand(d, 0.1f, 0.16f) * (i % 2 == 0 ? 1f : -1f);
                }
            }
        }

        // ------------------------------------------------------------------ every frame (map open)

        private void UpdateWildlife(float dt)
        {
            if (wildGroup == null) return;
            float now = Time.unscaledTime;
            UpdateSherus(dt);
            UpdateVillages(dt);
            UpdateWeather(dt);
            for (int i = 0; i < actors.Count; i++)
            {
                Actor a = actors[i];
                if (!wildGroup[a.world].gameObject.activeSelf) continue; // worlds far from the screen are switched off
                switch (a.kind)
                {
                    case Kind.Ripple: Ripple(a, dt); break;
                    case Kind.Sparkle: Sparkle(a, now); break;
                    case Kind.Fish: Fish(a, dt); break;
                    case Kind.Duck: Duck(a, dt, now); break;
                    case Kind.Bird: Bird(a, dt, now); break;
                    case Kind.Eagle: Eagle(a, dt, now); break;
                    case Kind.Butterfly: Butterfly(a, now); break;
                    default: Walker(a, dt, now); break;
                }
            }
        }

        private void Place(Actor a, Vector2 p, float facing)
        {
            a.rt.anchoredPosition = p * U;
            Vector3 s = a.rt.localScale;
            s.x = Mathf.Abs(s.x == 0f ? 1f : s.x) * (facing < 0f ? -1f : 1f);
            a.rt.localScale = s;
        }

        private static void SetAlpha(Image im, float alpha) { Color c = im.color; c.a = alpha; im.color = c; }

        private void Ripple(Actor a, float dt)
        {
            ExLake l = a.lake;
            a.t += dt * a.speed * 10f / Mathf.Max(30f, l.rx * 2f) * 3f;
            if (a.t > 1f) { a.t -= 1f; a.phase = Rand(a, -0.55f, 0.55f); }
            float y = a.phase * l.ry;
            float half = l.rx * Mathf.Sqrt(Mathf.Max(0f, 1f - a.phase * a.phase)) * 0.82f;
            float x = -half + 2f * half * a.t;
            float alpha = 0.55f * Mathf.Sin(Mathf.PI * a.t);
            if (l.bridge) alpha *= Mathf.SmoothStep(0f, 1f, (Mathf.Abs(x) - 18f) / 14f); // not over the wooden bridge
            a.rt.anchoredPosition = new Vector2(l.x + x, l.y + y + Mathf.Sin(a.t * 12f) * 0.6f) * U;
            SetAlpha(a.img, Mathf.Max(0f, alpha));
        }

        private void Sparkle(Actor a, float now)
        {
            float k = Mathf.Max(0f, Mathf.Sin(now * a.speed * 2.2f + a.phase));
            k = k * k * k;
            SetAlpha(a.img, 0.9f * k);
            a.rt.localScale = Vector3.one * (0.4f + 0.8f * k);
            a.rt.localRotation = Quaternion.Euler(0f, 0f, now * 40f + a.phase * 30f);
        }

        private void Fish(Actor a, float dt)
        {
            // splash ring
            if (a.ringT >= 0f)
            {
                a.ringT += dt / 0.7f;
                float k = Mathf.Clamp01(a.ringT);
                a.ring.rectTransform.anchoredPosition = a.ringPos * U;
                a.ring.rectTransform.localScale = Vector3.one * (0.4f + 1.1f * k);
                SetAlpha(a.ring, 0.8f * (1f - k));
                if (a.ringT >= 1f) a.ringT = -1f;
            }
            if (a.state == 1)
            {
                // jumping: a leap out of the water and back, tilting nose up then down
                a.t += dt / 0.9f;
                float u = Mathf.Clamp01(a.t);
                Vector2 p = a.pos + new Vector2(a.dir * 12f * u, 13f * Mathf.Sin(Mathf.PI * u));
                Place(a, p, a.dir);
                a.rt.localRotation = Quaternion.Euler(0f, 0f, a.dir * Mathf.Lerp(45f, -45f, u));
                SetAlpha(a.img, 1f);
                if (u >= 1f)
                {
                    a.state = 0; a.timer = Rand(a, 5f, 12f);
                    a.ringPos = p; a.ringT = 0f;
                    // carry on swimming from where it landed
                    Vector2 rel = p - a.centre;
                    a.angle = Mathf.Atan2(rel.y / Mathf.Max(1f, a.radii.y), rel.x / Mathf.Max(1f, a.radii.x));
                }
                return;
            }
            a.angle += a.speed * dt;
            Vector2 pos = a.centre + new Vector2(Mathf.Cos(a.angle) * a.radii.x, Mathf.Sin(a.angle) * a.radii.y);
            float vx = -Mathf.Sin(a.angle) * a.speed;
            a.dir = vx >= 0f ? 1f : -1f;
            Place(a, pos, a.dir);
            a.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 9f + a.phase) * 7f);
            SetAlpha(a.img, 0.6f); // under the surface
            a.timer -= dt;
            if (a.timer <= 0f)
            {
                // jump only where the landing stays on the water
                Vector2 land = pos + new Vector2(a.dir * 12f, 0f);
                ExLake l = a.lake;
                float k = ((land.x - l.x) / l.rx) * ((land.x - l.x) / l.rx) + ((land.y - l.y) / l.ry) * ((land.y - l.y) / l.ry);
                bool overBridge = l.bridge && Mathf.Abs(land.x - l.x) < 26f;
                if (k < 0.55f && !overBridge) { a.state = 1; a.t = 0f; a.pos = pos; a.ringPos = pos; a.ringT = 0f; }
                else a.timer = 1f;
            }
        }

        private void Duck(Actor a, float dt, float now)
        {
            a.angle += a.speed * dt;
            Vector2 pos = a.centre + new Vector2(Mathf.Cos(a.angle) * a.radii.x, Mathf.Sin(a.angle) * a.radii.y);
            float vx = -Mathf.Sin(a.angle) * a.speed;
            Place(a, pos + new Vector2(0f, Mathf.Sin(now * 2.4f + a.phase) * 0.5f), vx >= 0f ? 1f : -1f);
            a.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.7f + a.phase) * 3f);
        }

        private void Bird(Actor a, float dt, float now)
        {
            float w = mapData.designWidth;
            if (a.state == 0)
            {
                a.img.enabled = false;
                a.timer -= dt;
                if (a.timer > 0f) return;
                a.state = 1; a.img.enabled = true;
                a.dir = a.rng.NextDouble() < 0.5 ? 1f : -1f;
                a.speed = Rand(a, 38f, 52f);
                a.pos = new Vector2(a.dir > 0f ? -30f - a.size * 14f : w + 30f + a.size * 14f, a.home.y + Rand(a, -60f, 60f) + a.size * 9f);
                return;
            }
            a.pos.x += a.dir * a.speed * dt;
            float bob = Mathf.Sin(now * 3f + a.phase) * 4f;
            Place(a, a.pos + new Vector2(0f, bob), a.dir);
            a.img.sprite = a.frames[(int)((now + a.phase) / 0.11f) % 2];
            if ((a.dir > 0f && a.pos.x > w + 40f) || (a.dir < 0f && a.pos.x < -40f)) { a.state = 0; a.timer = Rand(a, 3f, 9f); }
        }

        private void Eagle(Actor a, float dt, float now)
        {
            // soaring in wide slow circles high above the world
            a.angle += a.speed * dt;
            Vector2 c = new Vector2(a.home.x + Mathf.Sin(a.phase) * 60f, a.home.y);
            Vector2 p = c + new Vector2(Mathf.Cos(a.angle) * 120f, Mathf.Sin(a.angle) * 30f);
            float vx = -Mathf.Sin(a.angle);
            Place(a, p, vx >= 0f ? 1f : -1f);
            a.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(a.angle) * 8f + Mathf.Sin(now * 1.3f) * 3f);
        }

        private void Butterfly(Actor a, float now)
        {
            float r = Mathf.Max(6f, a.range);
            Vector2 p = a.home + new Vector2(Mathf.Sin(now * 0.55f + a.phase) * r * 0.8f + Mathf.Sin(now * 1.7f + a.phase) * 3f,
                                             8f + Mathf.Sin(now * 0.9f + a.phase * 2f) * 5f);
            a.rt.anchoredPosition = p * U;
            a.rt.localScale = new Vector3(0.25f + 0.75f * Mathf.Abs(Mathf.Sin(now * 13f + a.phase)), 1f, 1f);
            a.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(now * 0.55f + a.phase) * 25f);
        }

        /// <summary>Ground animals: deer graze, rabbits hop, foxes / goats / hedgehogs wander back and forth, squirrels and lizards dart.</summary>
        private void Walker(Actor a, float dt, float now)
        {
            a.timer -= dt;
            float lo = a.home.x - a.range, hi = a.home.x + a.range;
            switch (a.kind)
            {
                case Kind.Deer:
                    if (a.timer <= 0f)
                    {
                        a.state = 1 - a.state;
                        a.timer = a.state == 1 ? Rand(a, 2.5f, 5f) : Rand(a, 3f, 6f);
                        if (a.state == 0 && a.rng.NextDouble() < 0.3) a.dir = -a.dir;
                    }
                    a.img.sprite = a.frames[a.state];
                    Place(a, a.pos, a.dir);
                    a.rt.localScale = new Vector3(a.rt.localScale.x, 1f + 0.012f * Mathf.Sin(now * 2.2f + a.phase), 1f);
                    break;

                case Kind.Rabbit:
                    if (a.state == 0)
                    {
                        a.img.sprite = a.frames[0];
                        Place(a, a.pos, a.dir);
                        if (a.timer <= 0f) { a.state = 1 + a.rng.Next(3); a.t = 0f; if (a.rng.NextDouble() < 0.4) a.dir = -a.dir; }
                    }
                    else
                    {
                        a.t += dt / 0.36f;
                        float u = Mathf.Clamp01(a.t);
                        float step = Mathf.Min(7f, Mathf.Max(0f, a.range));
                        if ((a.dir > 0f && a.pos.x + step > hi) || (a.dir < 0f && a.pos.x - step < lo)) a.dir = -a.dir;
                        Vector2 p = a.pos + new Vector2(a.dir * step * u, 4.5f * Mathf.Sin(Mathf.PI * u));
                        a.img.sprite = a.frames[u < 0.85f ? 1 : 0];
                        Place(a, p, a.dir);
                        if (u >= 1f)
                        {
                            a.pos.x += a.dir * step; a.t = 0f; a.state--;
                            if (a.state == 0) a.timer = Rand(a, 1.5f, 4.5f);
                        }
                    }
                    break;

                case Kind.Squirrel:
                case Kind.Lizard:
                    if (a.state == 0)
                    {
                        Place(a, a.pos, a.dir);
                        if (a.timer <= 0f) { a.state = 1; a.t = 0f; if (a.rng.NextDouble() < 0.5) a.dir = -a.dir; }
                    }
                    else
                    {
                        a.t += dt / (a.kind == Kind.Lizard ? 0.22f : 0.3f);
                        float u = Mathf.Clamp01(a.t);
                        float step = Mathf.Min(a.kind == Kind.Lizard ? 9f : 7f, Mathf.Max(0f, a.range));
                        if ((a.dir > 0f && a.pos.x + step > hi) || (a.dir < 0f && a.pos.x - step < lo)) a.dir = -a.dir;
                        Vector2 p = a.pos + new Vector2(a.dir * step * Mathf.SmoothStep(0f, 1f, u), a.kind == Kind.Squirrel ? 2f * Mathf.Sin(Mathf.PI * u * 2f) : 0f);
                        Place(a, p, a.dir);
                        if (u >= 1f) { a.pos.x += a.dir * step; a.state = 0; a.timer = Rand(a, 1.2f, 3.5f); }
                    }
                    break;

                default: // fox, goat, hedgehog
                    if (a.range < 3f || a.speed <= 0f) { Place(a, a.pos, a.dir); if (a.timer <= 0f) { a.dir = -a.dir; a.timer = Rand(a, 3f, 7f); } break; }
                    if (a.state == 0)
                    {
                        a.img.sprite = a.frames[0];
                        Place(a, a.pos, a.dir);
                        if (a.timer <= 0f) a.state = 1;
                    }
                    else
                    {
                        a.pos.x += a.dir * a.speed * dt;
                        bool end = (a.dir > 0f && a.pos.x >= hi) || (a.dir < 0f && a.pos.x <= lo);
                        if (a.frames.Length > 1) a.img.sprite = a.frames[(int)((now + a.phase) / 0.16f) % 2];
                        float bob = a.frames.Length > 1 ? 0f : Mathf.Abs(Mathf.Sin(now * 9f + a.phase)) * 0.7f;
                        Place(a, a.pos + new Vector2(0f, bob), a.dir);
                        if (end || a.timer <= -Rand(a, 2f, 5f))
                        {
                            a.pos.x = Mathf.Clamp(a.pos.x, lo, hi);
                            a.state = 0; a.timer = Rand(a, 1.5f, 3.5f);
                            if (end || a.rng.NextDouble() < 0.5) a.dir = -a.dir;
                        }
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ small water sprites

        private static Sprite RippleSprite()
        {
            if (rippleSprite != null) return rippleSprite;
            const int W = 64, H = 16;
            Texture2D t = MapTex(W, H);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = (x + 0.5f) / W;
                    float cy = H * 0.5f + Mathf.Sin(fx * Mathf.PI * 2f) * 3.2f;   // one gentle wave
                    float d = Mathf.Abs(y + 0.5f - cy);
                    float a = Mathf.Clamp01(1.6f - d) * Mathf.Sin(fx * Mathf.PI);
                    px[y * W + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels32(px);
            t.Apply();
            rippleSprite = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            return rippleSprite;
        }

        private static Sprite SparkleSprite()
        {
            if (sparkleSprite != null) return sparkleSprite;
            const int S = 32;
            Texture2D t = MapTex(S, S);
            Color32[] px = new Color32[S * S];
            float c = S * 0.5f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - c), dy = Mathf.Abs(y + 0.5f - c);
                    float star = Mathf.Clamp01(1.2f - Mathf.Min(dx * (1f + dy * 0.9f), dy * (1f + dx * 0.9f)) / 1.4f);
                    float glow = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / c) * 0.35f;
                    px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Max(star * Mathf.Clamp01(1f - Mathf.Max(dx, dy) / c), glow));
                }
            t.SetPixels32(px);
            t.Apply();
            sparkleSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return sparkleSprite;
        }

        private static Sprite RingSprite()
        {
            if (ringSprite != null) return ringSprite;
            const int W = 96, H = 34;
            Texture2D t = MapTex(W, H);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float nx = (x + 0.5f - W * 0.5f) / (W * 0.5f - 2f), ny = (y + 0.5f - H * 0.5f) / (H * 0.5f - 2f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.85f) / 0.12f);
                    px[y * W + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels32(px);
            t.Apply();
            ringSprite = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            return ringSprite;
        }
    }
}
