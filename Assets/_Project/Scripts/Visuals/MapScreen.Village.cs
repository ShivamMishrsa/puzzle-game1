using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// A village in every world of the level map (the cottages, well, garden and fence are painted into the world art; see
    /// "villages" in map_extras.json). Here the villagers come alive: one strolls across the square, one carries a basket,
    /// a farmer hoes the garden, a woodcutter chops logs, a girl waves from her door, a kid jumps by the well, chickens
    /// peck about, and smoke curls from every chimney. On the road below the village a bullock cart, a car and a cyclist
    /// come and go, and by the stream a woman beats the washing on a stone while a man fishes. Only the villages near the
    /// screen animate.
    /// </summary>
    public sealed partial class MapScreen
    {
        [Serializable] private class ExPoint { public float x, y; }
        [Serializable] private class ExVActor { public string kind; public float x, y, range; public bool flip; public float[] path; }
        [Serializable] private class ExVillage { public int world; public float x0, vb, width, height; public ExPoint[] chimneys; public ExVActor[] actors; }

        private sealed class Villager
        {
            public string kind;
            public int world;
            public RectTransform rt;
            public Image img;
            public Sprite[] frames;
            public Vector2 home, pos;
            public float range, dir = 1f, timer, phase, t;
            public int state;
            public System.Random rng;
            public Vector2[] path;     // a walking route (design units), followed in a loop
            public int target;
            public int fwd = 1;        // vehicles: which way along the road
            public Image[] birds;      // a flock
        }

        private sealed class Puff
        {
            public int world;
            public RectTransform rt;
            public Image img;
            public Vector2 from;
            public float age, life, drift;
        }

        private readonly List<Villager> villagers = new List<Villager>();
        private readonly List<Puff> puffs = new List<Puff>();
        private const float VillagerScale = 1.25f;
        private static readonly Color SmokeColour = new Color(0.93f, 0.93f, 0.95f, 0.75f);

        /// <summary>The villages (design units): signposts keep clear of them.</summary>
        private bool SignHitsVillage(float x0, float pw, float top, float ph)
        {
            if (extrasData == null || extrasData.villages == null) return false;
            float bottom = top - ph - 24f;
            foreach (ExVillage v in extrasData.villages)
                if (x0 < v.x0 + v.width + 6f && x0 + pw > v.x0 - 6f && bottom < v.vb + v.height && top > v.vb - 10f) return true;
            return false;
        }

        /// <summary>Where a town's village sits in its world picture: the height of its centre, 0 = bottom of the world, 1 = top.</summary>
        public bool VillageHeight01(int world, out float v)
        {
            v = 0.5f;
            if (extrasData == null || extrasData.villages == null || mapData == null || mapData.worlds == null) return false;
            MapWorld mw = null;
            foreach (MapWorld w in mapData.worlds) if (w.index == world) mw = w;
            if (mw == null || mw.bandHeight <= 0f) return false;
            foreach (ExVillage x in extrasData.villages)
                if (x.world == world) { v = Mathf.Clamp01((x.vb + x.height * 0.5f - mw.bandBottom) / mw.bandHeight); return true; }
            return false;
        }

        private void BuildVillages()
        {
            if (extrasData == null || extrasData.villages == null) return;
            int seed = 0;
            foreach (ExVillage v in extrasData.villages)
            {
                int w = Mathf.Clamp(v.world - 1, 0, wildGroup.Length - 1);
                // chimney smoke (behind the villagers)
                if (v.chimneys != null)
                    foreach (ExPoint c in v.chimneys)
                        for (int k = 0; k < 5; k++)
                        {
                            Puff p = new Puff();
                            p.world = w;
                            p.from = new Vector2(c.x, c.y);
                            p.life = 3.2f;
                            p.age = k * p.life / 5f;            // a steady stream
                            p.drift = 0.6f + 0.25f * k;
                            p.img = Img(wildGroup[w], "Smoke", GlowSprite(), SmokeColour, Vector2.one * 14f * U, Vector2.zero, Vector2.zero);
                            p.rt = p.img.rectTransform;
                            puffs.Add(p);
                        }
                if (v.actors == null) continue;
                foreach (ExVActor a in v.actors) BuildVillager(w, a, seed++);
            }
        }

        private void BuildVillager(int world, ExVActor a, int seed)
        {
            string[] f;
            switch (a.kind)
            {
                case "walker1": f = new[] { "walker1_a", "walker1_b" }; break;
                case "walker2": f = new[] { "walker2_a", "walker2_b" }; break;
                case "farmer": f = new[] { "farmer_a", "farmer_b" }; break;
                case "wood": f = new[] { "wood_a", "wood_b" }; break;
                case "waver": f = new[] { "waver_a", "waver_b", "waver_c" }; break;
                case "kid": f = new[] { "kid_a", "kid_b" }; break;
                case "chicken": f = new[] { "chicken_a", "chicken_b" }; break;
                case "walker3": f = new[] { "walker3_a", "walker3_b" }; break;
                case "walker4": f = new[] { "walker4_a", "walker4_b" }; break;
                case "carrier": f = new[] { "carrier_a", "carrier_b" }; break;
                case "water": f = new[] { "water_a", "water_b" }; break;
                case "dog": f = new[] { "dog_a", "dog_b" }; break;
                case "cow": f = new[] { "cow_a", "cow_b" }; break;
                case "sheep": f = new[] { "sheep_a", "sheep_b" }; break;
                case "strong": f = new[] { "strong_a", "strong_b" }; break;
                case "laddoo1": f = new[] { "laddoo1_a", "laddoo1_b" }; break;
                case "laddoo2": f = new[] { "laddoo2_a", "laddoo2_b" }; break;
                case "stall": f = new[] { "stall" }; break;
                case "monkey": f = new[] { "monkey_a", "monkey_b" }; break;
                case "chaser": f = new[] { "kid_a", "kid_b" }; break;
                case "car": f = new[] { "car_a", "car_b" }; break;
                case "car2": f = new[] { "car2_a", "car2_b" }; break;
                case "cart": f = new[] { "cart_a", "cart_b" }; break;
                case "cycle": f = new[] { "cycle_a", "cycle_b" }; break;
                case "fisher": f = new[] { "fisher_a", "fisher_b" }; break;
                case "washer": f = new[] { "washer_a", "washer_b" }; break;
                case "suit": case "umbrella": case "fishman": case "porter": case "sailor": case "camel": case "robot": case "skater":
                case "picker": case "sitter": case "netmender": case "drummer": case "guitar": case "singer": case "dancer": case "gazer":
                case "astro": case "guard": case "balloonman": case "pigeon": case "cat": case "flame": case "sub":
                case "bus": case "sleigh": case "camelcart": case "train":
                    f = new[] { a.kind + "_a", a.kind + "_b" }; break;
                case "goat": f = new[] { "goat", "goat" }; break;
                case "blades": case "ferris": case "beam": f = new[] { a.kind }; break;
                case "flock": case "gulls": case "crows": BuildFlock(world, a, seed); return;
                case "jet": BuildJet(world, a, seed); return;
                case "notes": BuildNotes(world, a, seed); return;
                case "ballgame": BuildBallGame(world, a, seed); return;
                default: return;
            }
            Villager v = new Villager();
            v.kind = a.kind;
            v.world = world;
            v.rng = new System.Random(9100 + seed * 37);
            v.frames = new Sprite[f.Length];
            for (int i = 0; i < f.Length; i++) v.frames[i] = Critter(f[i]);
            Vector2 sz = critterSize.ContainsKey(f[0]) ? critterSize[f[0]] : new Vector2(14f, 24f);
            float scale = a.kind == "kid" || a.kind == "chaser" ? VillagerScale * 0.78f : a.kind == "train" ? 0.8f : a.kind == "blades" || a.kind == "ferris" ? 1f : a.kind == "beam" ? 1.2f : VillagerScale;
            // the windmill's sails, the Ferris wheel and the lighthouse beam stand above everything else in their world
            RectTransform layer = a.kind == "beam" ? skyGroup[world] : wildGroup[world];
            v.img = Img(layer, "Villager_" + a.kind, v.frames[0], a.kind == "beam" ? new Color(1f, 1f, 1f, 0.75f) : CritterShade, sz * scale * U, Vector2.zero, Vector2.zero);
            v.rt = v.img.rectTransform;
            Vector2 pivot = new Vector2(0.5f, 0.04f);       // feet on the ground
            if (a.kind == "fisher") pivot.y = 0.355f;          // the angler sits on the bank, his line hangs below
            if (a.kind == "blades" || a.kind == "ferris") pivot = new Vector2(0.5f, 0.5f);
            if (a.kind == "beam") pivot = new Vector2(0f, 0.5f);
            if (a.kind == "sub") pivot = new Vector2(0.5f, 0.3f);
            v.rt.pivot = pivot;
            v.home = v.pos = new Vector2(a.x, a.y);
            v.range = a.range;
            v.dir = a.flip ? -1f : 1f;
            v.phase = (float)v.rng.NextDouble() * 10f;
            v.timer = 0.5f + (float)v.rng.NextDouble() * 2.5f;
            if (a.path != null && a.path.Length >= 4)
            {
                v.path = new Vector2[a.path.Length / 2];
                for (int i = 0; i < v.path.Length; i++) v.path[i] = new Vector2(a.path[i * 2], a.path[i * 2 + 1]);
                v.target = 1 % v.path.Length;
                v.pos = v.path[0];
            }
            if (IsVehicle(a.kind))
            {
                // waits out of sight at the end of the road, then drives across (they set off at different times)
                v.state = 0;
                v.timer = a.kind == "cart" ? VRand(v, 0f, 5f) : a.kind == "cycle" ? VRand(v, 2f, 9f) : VRand(v, 5f, 14f);
                v.img.enabled = false;
                if (v.path.Length > 3 && (a.kind == "cart" || a.kind == "camelcart" || a.kind == "sleigh" || a.kind == "train" || (a.kind == "cycle" && v.rng.NextDouble() < 0.5)))
                {
                    // the cart (and now and then the cyclist) is already on its way when the map opens
                    int k = 2 + v.rng.Next(v.path.Length - 3);
                    v.pos = Vector2.Lerp(v.path[k - 1], v.path[k], (float)v.rng.NextDouble());
                    v.target = k;
                    v.state = 1;
                    v.img.enabled = true;
                }
                PlaceVillager(v, v.pos);
            }
            villagers.Add(v);
        }

        /// <summary>Five little birds circling over the village, each at its own height and speed.</summary>
        private void BuildFlock(int world, ExVActor a, int seed)
        {
            Villager v = new Villager();
            v.kind = "flock"; v.world = world;
            v.rng = new System.Random(7300 + seed * 11);
            v.home = new Vector2(a.x, a.y);
            v.range = a.range;
            bool gulls = a.kind == "gulls";
            v.frames = gulls ? new[] { Critter("gull_up"), Critter("gull_down") } : new[] { Critter("bird_up"), Critter("bird_down") };
            Color tint = a.kind == "crows" ? new Color(0.25f, 0.22f, 0.24f, 1f) : CritterShade;
            v.birds = new Image[gulls ? 6 : 5];
            for (int i = 0; i < v.birds.Length; i++)
                v.birds[i] = Img(skyGroup[world], "VillageBird", v.frames[0], tint, (gulls ? new Vector2(16f, 8f) : new Vector2(14f, 10f)) * 1.1f * U, Vector2.zero, Vector2.zero);
            v.phase = (float)v.rng.NextDouble() * 6.28f;
            v.img = v.birds[0];
            v.rt = v.img.rectTransform;
            villagers.Add(v);
        }

        /// <summary>The city fountain: drops of water leaping up from the top bowl and falling back.</summary>
        private void BuildJet(int world, ExVActor a, int seed)
        {
            Villager v = new Villager();
            v.kind = "jet"; v.world = world;
            v.rng = new System.Random(7900 + seed * 7);
            v.home = new Vector2(a.x, a.y);
            v.birds = new Image[10];
            for (int i = 0; i < v.birds.Length; i++)
                v.birds[i] = Img(wildGroup[world], "FountainDrop", GlowSprite(), new Color(0.85f, 0.95f, 1f, 0.9f), Vector2.one * 3.2f * U, Vector2.zero, Vector2.zero);
            v.img = v.birds[0]; v.rt = v.img.rectTransform;
            villagers.Add(v);
        }

        /// <summary>Music notes floating up from the festival stage, the chapel organ or the gramophone.</summary>
        private void BuildNotes(int world, ExVActor a, int seed)
        {
            Villager v = new Villager();
            v.kind = "notes"; v.world = world;
            v.rng = new System.Random(8100 + seed * 5);
            v.home = new Vector2(a.x, a.y);
            v.frames = new[] { Critter("note_a"), Critter("note_b") };
            v.birds = new Image[4];
            for (int i = 0; i < v.birds.Length; i++)
            {
                Sprite sp = v.frames[i % 2];
                Vector2 sz = critterSize.ContainsKey(i % 2 == 0 ? "note_a" : "note_b") ? critterSize[i % 2 == 0 ? "note_a" : "note_b"] : new Vector2(6f, 8f);
                v.birds[i] = Img(skyGroup[world], "Note", sp, Color.white, sz * 1.3f * U, Vector2.zero, Vector2.zero);
            }
            v.phase = (float)v.rng.NextDouble() * 4f;
            v.img = v.birds[0]; v.rt = v.img.rectTransform;
            villagers.Add(v);
        }

        /// <summary>Twins playing catch: two kids facing each other and a ball flying back and forth between them.</summary>
        private void BuildBallGame(int world, ExVActor a, int seed)
        {
            Villager v = new Villager();
            v.kind = "ballgame"; v.world = world;
            v.rng = new System.Random(7700 + seed * 13);
            v.home = new Vector2(a.x, a.y);
            v.range = a.range;
            v.frames = new[] { Critter("twin_a"), Critter("twin_b"), Critter("ball") };
            Vector2 kid = (critterSize.ContainsKey("twin_a") ? critterSize["twin_a"] : new Vector2(14f, 24f)) * VillagerScale * 0.78f;
            Vector2 ball = (critterSize.ContainsKey("ball") ? critterSize["ball"] : new Vector2(4f, 4f)) * VillagerScale;
            v.birds = new Image[3];
            for (int i = 0; i < 2; i++)
            {
                v.birds[i] = Img(wildGroup[world], "Villager_twin", v.frames[0], CritterShade, kid * U, Vector2.zero, Vector2.zero);
                v.birds[i].rectTransform.pivot = new Vector2(0.5f, 0.04f);
                v.birds[i].rectTransform.anchoredPosition = (v.home + new Vector2(i == 0 ? -v.range : v.range, 0f)) * U;
                v.birds[i].rectTransform.localScale = new Vector3(i == 0 ? 1f : -1f, 1f, 1f);   // facing each other
            }
            v.birds[2] = Img(wildGroup[world], "Villager_ball", v.frames[2], CritterShade, ball * U, Vector2.zero, Vector2.zero);
            v.phase = (float)v.rng.NextDouble() * 3f;
            v.img = v.birds[0];
            v.rt = v.img.rectTransform;
            villagers.Add(v);
        }

        /// <summary>Walks along the route; returns true while moving.</summary>
        private bool Roam(Villager v, float speed, float dt, float now, float frameTime)
        {
            if (v.state == 0)
            {
                v.img.sprite = v.frames[0];
                PlaceVillager(v, v.pos);
                if (v.timer <= 0f) { v.state = 1; v.timer = 0f; }
                return false;
            }
            Vector2 to = v.path[v.target], d = to - v.pos;
            float step = speed * dt;
            if (d.magnitude <= step)
            {
                v.pos = to;
                v.target = (v.target + 1) % v.path.Length;
                if (v.rng.NextDouble() < 0.45) { v.state = 0; v.timer = VRand(v, 1f, 3.5f); }   // stops for a chat now and then
            }
            else v.pos += d.normalized * step;
            if (Mathf.Abs(d.x) > 0.2f) v.dir = d.x > 0f ? 1f : -1f;
            v.img.sprite = v.frames[(int)((now + v.phase) / frameTime) % 2];
            PlaceVillager(v, v.pos + new Vector2(0f, Mathf.Abs(Mathf.Sin((now + v.phase) * Mathf.PI / frameTime)) * 0.6f));
            return true;
        }

        private float VRand(Villager v, float lo, float hi) { return lo + (float)v.rng.NextDouble() * (hi - lo); }

        private static bool IsVehicle(string k) { return k == "car" || k == "car2" || k == "cart" || k == "cycle" || k == "bus" || k == "sleigh" || k == "camelcart" || k == "train"; }

        /// <summary>
        /// A cart, car or bicycle on the village road: drives from one end to the other, waits out of sight, and comes back
        /// the other way. On a road that stops short (range 1) it waits at the end, turns round and drives back.
        /// </summary>
        private void Drive(Villager v, float dt, float now)
        {
            float speed = v.kind == "cart" ? 7f : v.kind == "camelcart" ? 6f : v.kind == "sleigh" ? 12f : v.kind == "cycle" ? 13f : v.kind == "train" ? 24f : v.kind == "bus" ? 22f : 30f;
            float ft = v.kind == "cart" || v.kind == "camelcart" ? 0.28f : v.kind == "sleigh" ? 0.22f : v.kind == "cycle" ? 0.16f : 0.08f;
            if (v.state == 0)
            {
                // out of sight (or turning round at a dead end)
                if (v.timer > 0f) return;
                v.state = 1;
                v.img.enabled = true;
            }
            Vector2 to = v.path[v.target], d = to - v.pos;
            float step = speed * dt;
            if (d.magnitude <= step)
            {
                v.pos = to;
                int next = v.target + v.fwd;
                if (next < 0 || next >= v.path.Length)
                {
                    bool deadEnd = v.range > 0f && next >= v.path.Length;
                    v.fwd = -v.fwd;
                    v.target = Mathf.Clamp(v.target + v.fwd, 0, v.path.Length - 1);
                    v.state = 0;
                    v.timer = deadEnd ? VRand(v, 1.5f, 3f) : v.kind == "cart" || v.kind == "camelcart" ? VRand(v, 3f, 8f) : v.kind == "train" ? VRand(v, 4f, 9f) : VRand(v, 6f, 16f);
                    if (!deadEnd) v.img.enabled = false;
                    v.img.sprite = v.frames[0];
                    PlaceVillager(v, v.pos + new Vector2(0f, v.fwd > 0 ? -1.5f : 1.5f));
                    return;
                }
                v.target = next;
            }
            else v.pos += d.normalized * step;
            if (Mathf.Abs(d.x) > 0.2f) v.dir = d.x > 0f ? 1f : -1f;
            v.img.sprite = v.frames[(int)((now + v.phase) / ft) % 2];
            // keep to one side of the road each way; a little bump now and then on the ruts
            float bump = v.kind == "cart" ? Mathf.Abs(Mathf.Sin((now + v.phase) * 3.1f)) * 0.5f : v.kind == "car" || v.kind == "car2" ? Mathf.Abs(Mathf.Sin((now + v.phase) * 9f)) * 0.2f : 0f;
            PlaceVillager(v, v.pos + new Vector2(0f, (v.fwd > 0 ? -1.5f : 1.5f) + bump));
            if (v.kind == "train") TrainSmoke(v, dt);
        }

        /// <summary>Puffs of steam from the engine's chimney, drifting back over the carriages.</summary>
        private void TrainSmoke(Villager v, float dt)
        {
            if (v.birds == null)
            {
                v.birds = new Image[6];
                for (int i = 0; i < v.birds.Length; i++) v.birds[i] = Img(wildGroup[v.world], "Steam", GlowSprite(), SmokeColour, Vector2.one * 12f * U, Vector2.zero, Vector2.zero);
            }
            Vector2 size = v.rt.sizeDelta / U;
            Vector2 chimney = v.pos + new Vector2(((71.5f / 80f) - 0.5f) * size.x * v.dir, size.y * 0.95f);
            v.t += dt;
            for (int i = 0; i < v.birds.Length; i++)
            {
                float u = Mathf.Repeat(v.t / 1.6f + i / (float)v.birds.Length, 1f);
                Vector2 p = chimney + new Vector2(-v.dir * u * 26f, u * 16f + Mathf.Sin(u * 6f + i) * 1.5f);
                v.birds[i].rectTransform.anchoredPosition = p * U;
                v.birds[i].rectTransform.localScale = Vector3.one * (0.5f + 1.4f * u);
                Color c = SmokeColour; c.a = SmokeColour.a * Mathf.Clamp01(u / 0.1f) * (1f - u) * (v.img.enabled ? 1f : 0f);
                v.birds[i].color = c;
            }
        }

        private void PlaceVillager(Villager v, Vector2 p)
        {
            v.rt.anchoredPosition = p * U;
            v.rt.localScale = new Vector3(v.dir < 0f ? -1f : 1f, 1f, 1f);
        }

        private void UpdateVillages(float dt)
        {
            if (wildGroup == null) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < puffs.Count; i++)
            {
                Puff p = puffs[i];
                if (!wildGroup[p.world].gameObject.activeSelf) continue;
                p.age += dt;
                if (p.age > p.life) p.age -= p.life;
                float u = p.age / p.life;
                p.rt.anchoredPosition = (p.from + new Vector2(Mathf.Sin(u * 5f + p.drift) * 3f + u * 9f, 2f + u * 34f)) * U;
                p.rt.localScale = Vector3.one * (0.5f + 1.6f * u);
                Color c = SmokeColour; c.a = SmokeColour.a * Mathf.Clamp01(u / 0.15f) * (1f - u);
                p.img.color = c;
            }
            for (int i = 0; i < villagers.Count; i++)
            {
                Villager v = villagers[i];
                if (!wildGroup[v.world].gameObject.activeSelf) continue;
                v.timer -= dt;
                if (v.path != null && IsVehicle(v.kind)) { Drive(v, dt, now); continue; }
                if (v.path != null)
                {
                    float speed = v.kind == "dog" ? 22f : v.kind == "monkey" ? 15f : v.kind == "chaser" ? 13f : v.kind == "walker3" ? 4f : v.kind == "carrier" ? 5f
                        : v.kind == "suit" ? 9f : v.kind == "skater" ? 11f : v.kind == "camel" ? 4f : v.kind == "robot" ? 4.5f : 6.5f;
                    float ft = v.kind == "dog" ? 0.12f : v.kind == "monkey" ? 0.16f : v.kind == "chaser" ? 0.15f : v.kind == "walker3" ? 0.3f
                        : v.kind == "suit" ? 0.17f : v.kind == "skater" ? 0.55f : v.kind == "camel" ? 0.34f : v.kind == "robot" ? 0.3f : 0.22f;
                    if (v.kind == "monkey" || v.kind == "chaser" || v.kind == "skater") v.state = 1;   // never stops: one runs, the other chases; skaters glide round
                    bool moving = Roam(v, speed, dt, now, ft);
                    if (moving && v.kind == "monkey")   // bounding hops
                        PlaceVillager(v, v.pos + new Vector2(0f, Mathf.Abs(Mathf.Sin((now + v.phase) * Mathf.PI / 0.32f)) * 4f));
                    continue;
                }
                switch (v.kind)
                {
                    case "stall":
                        PlaceVillager(v, v.pos);
                        break;

                    case "blades":
                        // the windmill's sails turn steadily in the mountain wind
                        v.rt.localEulerAngles = new Vector3(0f, 0f, -(now + v.phase) * 40f);
                        v.rt.anchoredPosition = v.pos * U;
                        break;

                    case "ferris":
                        v.rt.localEulerAngles = new Vector3(0f, 0f, -(now + v.phase) * 12f);
                        v.rt.anchoredPosition = v.pos * U;
                        break;

                    case "beam":
                    {
                        // the lighthouse beam sweeps round: long to the sides, short as it swings towards or away from us
                        float a = (now + v.phase) * 1.4f;
                        float sx = Mathf.Cos(a);
                        v.rt.anchoredPosition = v.pos * U;
                        v.rt.localScale = new Vector3(Mathf.Sign(sx) * Mathf.Max(0.08f, Mathf.Abs(sx)), 0.7f + 0.3f * Mathf.Abs(sx), 1f);
                        v.rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(a) * 8f);
                        v.img.color = new Color(1f, 1f, 1f, 0.35f + 0.45f * Mathf.Abs(sx));
                        break;
                    }

                    case "flame":
                        v.img.sprite = v.frames[(int)((now + v.phase) / 0.11f) % 2];
                        v.rt.anchoredPosition = v.pos * U;
                        v.rt.localScale = new Vector3(1f, 0.85f + 0.25f * Mathf.Abs(Mathf.Sin((now + v.phase) * 7.3f)), 1f);
                        break;

                    case "sub":
                    {
                        // the submarine bobs at the surface, then dives for a while and comes up again
                        float cyc = (now + v.phase) % 14f;
                        bool under = cyc > 8f && cyc < 12f;
                        float dive = cyc < 8f ? 0f : cyc < 9f ? cyc - 8f : cyc < 11f ? 1f : cyc < 12f ? 12f - cyc : 0f;
                        v.img.sprite = v.frames[dive > 0.5f ? 1 : 0];
                        v.img.color = new Color(CritterShade.r, CritterShade.g, CritterShade.b, 1f - 0.75f * dive);
                        PlaceVillager(v, v.pos + new Vector2(Mathf.Sin((now + v.phase) * 0.3f) * 8f, Mathf.Sin((now + v.phase) * 2f) * 0.4f - dive * 2f));
                        if (under) { }
                        break;
                    }

                    case "jet":
                        for (int b = 0; b < v.birds.Length; b++)
                        {
                            float u = Mathf.Repeat(now * 0.9f + b / (float)v.birds.Length, 1f);
                            float ang = b * 2.4f;
                            Vector2 p = v.home + new Vector2(Mathf.Cos(ang) * u * 6f, Mathf.Sin(u * Mathf.PI) * 9f - u * 1.5f);
                            v.birds[b].rectTransform.anchoredPosition = p * U;
                            v.birds[b].color = new Color(0.85f, 0.95f, 1f, 0.9f * (1f - u * 0.6f));
                        }
                        break;

                    case "notes":
                        for (int b = 0; b < v.birds.Length; b++)
                        {
                            float u = Mathf.Repeat((now + v.phase) / 3.2f + b / (float)v.birds.Length, 1f);
                            Vector2 p = v.home + new Vector2(Mathf.Sin(u * 7f + b * 2f) * 6f + (b - 1.5f) * 3f, u * 30f);
                            v.birds[b].rectTransform.anchoredPosition = p * U;
                            v.birds[b].rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(u * 9f + b) * 15f);
                            v.birds[b].color = new Color(1f, 1f, 1f, Mathf.Clamp01(u / 0.15f) * (1f - u));
                        }
                        break;

                    case "drummer":
                        v.img.sprite = v.frames[(int)((now + v.phase) / 0.2f) % 2];
                        PlaceVillager(v, v.pos);
                        break;

                    case "guitar":
                    case "balloonman":
                        v.img.sprite = v.frames[(int)((now + v.phase) / (v.kind == "guitar" ? 0.3f : 0.7f)) % 2];
                        PlaceVillager(v, v.pos);
                        break;

                    case "dancer":
                    {
                        float beat = (now + v.phase) / 0.4f;
                        v.img.sprite = v.frames[(int)beat % 2];
                        v.dir = ((int)(beat / 4f)) % 2 == 0 ? 1f : -1f;
                        PlaceVillager(v, v.pos + new Vector2(Mathf.Sin(beat * 0.8f) * v.range, Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * 2.2f));
                        break;
                    }

                    case "picker":
                    case "netmender":
                    case "singer":
                    case "gazer":
                    case "astro":
                    case "guard":
                    case "sitter":
                    {
                        // work (or sing, or point at the sky...) for a while, then pause
                        float per = v.kind == "picker" ? 0.45f : v.kind == "netmender" ? 0.5f : v.kind == "singer" ? 0.6f : 0.9f;
                        bool still = v.kind == "gazer" || v.kind == "astro" || v.kind == "guard" || v.kind == "sitter";
                        if (v.state == 0)
                        {
                            v.img.sprite = still ? v.frames[1] : v.frames[(int)((now + v.phase) / per) % 2];
                            if (v.timer <= 0f) { v.state = 1; v.timer = still ? VRand(v, 3f, 6f) : VRand(v, 1.2f, 2.4f); }
                        }
                        else
                        {
                            v.img.sprite = v.frames[0];
                            if (v.timer <= 0f) { v.state = 0; v.timer = still ? VRand(v, 1f, 2.2f) : VRand(v, 3f, 6f); }
                        }
                        PlaceVillager(v, v.pos);
                        break;
                    }

                    case "goat":
                        // nibbles, then picks its way a few steps along the slope
                        if (v.state == 0) { PlaceVillager(v, v.pos); if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 1.2f, 2.5f); if (v.rng.NextDouble() < 0.5) v.dir = -v.dir; } }
                        else
                        {
                            v.pos.x = Mathf.Clamp(v.pos.x + v.dir * 3.4f * dt, v.home.x - v.range, v.home.x + v.range);
                            PlaceVillager(v, v.pos + new Vector2(0f, Mathf.Abs(Mathf.Sin((now + v.phase) * 7f)) * 0.5f));
                            if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 2f, 5f); }
                        }
                        break;

                    case "cat":
                        // sits and washes, then strolls off a little way
                        if (v.state == 0) { v.img.sprite = v.frames[0]; PlaceVillager(v, v.pos); if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 1f, 2f); if (v.rng.NextDouble() < 0.5) v.dir = -v.dir; } }
                        else
                        {
                            v.img.sprite = v.frames[1];
                            v.pos.x = Mathf.Clamp(v.pos.x + v.dir * 6f * dt, v.home.x - v.range, v.home.x + v.range);
                            PlaceVillager(v, v.pos);
                            if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 3f, 7f); }
                        }
                        break;

                    case "fisher":
                        // sits quietly; now and then a fish nibbles and the rod twitches
                        if (v.state == 0) { v.img.sprite = v.frames[0]; if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 0.8f, 1.6f); } }
                        else { v.img.sprite = v.frames[(int)((now + v.phase) / 0.18f) % 2]; if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 3f, 7f); } }
                        PlaceVillager(v, v.pos);
                        break;

                    case "washer":
                    {
                        // beats the washing on the stone: a lift, a slap... and a rest to wring it out
                        if (v.state == 0)
                        {
                            float cyc = (now + v.phase) % 0.9f;
                            v.img.sprite = v.frames[cyc < 0.6f ? 0 : 1];
                            if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 1.2f, 2.5f); }
                        }
                        else { v.img.sprite = v.frames[1]; if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 4f, 7f); } }
                        PlaceVillager(v, v.pos);
                        break;
                    }

                    case "strong":
                    {
                        // squats: down, up, flex... then a breather
                        float cyc = (now + v.phase) % 6f;
                        bool down = cyc < 4.4f && ((cyc % 1.1f) < 0.55f);
                        v.img.sprite = v.frames[down ? 1 : 0];
                        PlaceVillager(v, v.pos);
                        break;
                    }

                    case "laddoo1":
                    case "laddoo2":
                        // rolling laddoos between the palms, with a pause now and then to set one on the tray
                        if (v.state == 0) { v.img.sprite = v.frames[(int)((now + v.phase) / 0.25f) % 2]; if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 0.6f, 1.2f); } }
                        else { v.img.sprite = v.frames[0]; if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 2.5f, 4.5f); } }
                        PlaceVillager(v, v.pos);
                        break;

                    case "ballgame":
                    {
                        // the ball arcs from one twin to the other and back
                        const float flight = 1.1f;
                        float t = (now + v.phase) / flight;
                        int leg = (int)t % 2;
                        float u = t - Mathf.Floor(t);
                        Vector2 handL = v.home + new Vector2(-v.range + 2f, 16f), handR = v.home + new Vector2(v.range - 2f, 16f);
                        Vector2 from = leg == 0 ? handL : handR, to = leg == 0 ? handR : handL;
                        v.birds[2].rectTransform.anchoredPosition = (Vector2.Lerp(from, to, u) + new Vector2(0f, Mathf.Sin(u * Mathf.PI) * 14f)) * U;
                        // the thrower's arm comes down after the throw; the catcher reaches up as it arrives
                        v.birds[0].sprite = v.frames[(leg == 0 ? u < 0.25f : u > 0.7f) ? 0 : 1];
                        v.birds[1].sprite = v.frames[(leg == 1 ? u < 0.25f : u > 0.7f) ? 0 : 1];
                        break;
                    }

                    case "flock":
                    case "gulls":
                    case "crows":
                        for (int b = 0; b < v.birds.Length; b++)
                        {
                            float a = now * (0.55f + b * 0.04f) + v.phase + b * 1.25f;
                            Vector2 p = v.home + new Vector2(Mathf.Cos(a) * v.range * (0.7f + 0.08f * b), Mathf.Sin(a) * v.range * 0.45f + Mathf.Sin(now * 1.3f + b) * 4f + b * 3f);
                            v.birds[b].rectTransform.anchoredPosition = p * U;
                            v.birds[b].rectTransform.localScale = new Vector3(-Mathf.Sin(a) >= 0f ? 1f : -1f, 1f, 1f);
                            v.birds[b].sprite = v.frames[(int)((now + b * 0.07f) / 0.12f) % 2];
                        }
                        break;

                    case "water":
                        // pulls the bucket up hand over hand, then lowers it again
                        if (v.state == 0) { v.img.sprite = v.frames[(int)((now + v.phase) / 0.4f) % 2]; if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 1.5f, 3f); } }
                        else { v.img.sprite = v.frames[0]; if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 3f, 5f); } }
                        PlaceVillager(v, v.pos);
                        break;

                    case "cow":
                    case "sheep":
                        // grazes, lifts its head, and takes a few slow steps around the pen
                        if (v.state == 0)
                        {
                            v.img.sprite = v.frames[1];
                            PlaceVillager(v, v.pos);
                            if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 1.5f, 3f); if (v.rng.NextDouble() < 0.5) v.dir = -v.dir; }
                        }
                        else
                        {
                            v.img.sprite = v.frames[0];
                            v.pos.x = Mathf.Clamp(v.pos.x + v.dir * (v.kind == "cow" ? 2.4f : 3.2f) * dt, v.home.x - v.range, v.home.x + v.range);
                            PlaceVillager(v, v.pos + new Vector2(0f, Mathf.Abs(Mathf.Sin((now + v.phase) * 6f)) * 0.3f));
                            if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 3f, 7f); }
                        }
                        break;

                    case "walker1":
                    case "walker2":
                        if (v.state == 0)
                        {
                            // a little chat: standing still
                            v.img.sprite = v.frames[0];
                            PlaceVillager(v, v.pos);
                            if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 3f, 6f); }
                        }
                        else
                        {
                            float speed = v.kind == "walker1" ? 7f : 5.5f;
                            v.pos.x += v.dir * speed * dt;
                            if (v.pos.x > v.home.x + v.range) { v.pos.x = v.home.x + v.range; v.dir = -1f; }
                            if (v.pos.x < v.home.x - v.range) { v.pos.x = v.home.x - v.range; v.dir = 1f; }
                            v.img.sprite = v.frames[(int)((now + v.phase) / 0.2f) % 2];
                            PlaceVillager(v, v.pos + new Vector2(0f, Mathf.Abs(Mathf.Sin((now + v.phase) * 15.7f)) * 0.6f));
                            if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 1.2f, 3f); }
                        }
                        break;

                    case "farmer":
                        // hoeing: up, down, up, down... and a rest now and then
                        if (v.state == 0) { v.img.sprite = v.frames[(int)((now + v.phase) / 0.45f) % 2]; if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 1.5f, 2.5f); } }
                        else { v.img.sprite = v.frames[0]; if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 4f, 7f); } }
                        PlaceVillager(v, v.pos);
                        break;

                    case "wood":
                    {
                        // chop: a slow lift, a quick swing down, a little bounce of the log
                        float cyc = (now + v.phase) % 1.1f;
                        v.img.sprite = v.frames[cyc < 0.85f ? 0 : 1];
                        PlaceVillager(v, v.pos + new Vector2(0f, cyc > 0.85f && cyc < 0.95f ? -0.6f : 0f));
                        break;
                    }

                    case "waver":
                        // waves for a while, then stands by the door
                        if (v.state == 1) { v.img.sprite = v.frames[1 + (int)((now + v.phase) / 0.28f) % 2]; if (v.timer <= 0f) { v.state = 0; v.timer = VRand(v, 3f, 6f); } }
                        else { v.img.sprite = v.frames[0]; if (v.timer <= 0f) { v.state = 1; v.timer = VRand(v, 1.8f, 3f); } }
                        PlaceVillager(v, v.pos);
                        break;

                    case "kid":
                    {
                        // jumps for joy, and runs a few steps back and forth
                        float jump = Mathf.Abs(Mathf.Sin((now + v.phase) * 4.4f));
                        v.img.sprite = v.frames[jump > 0.35f ? 1 : 0];
                        v.pos.x = v.home.x + Mathf.Sin((now + v.phase) * 0.7f) * v.range;
                        v.dir = Mathf.Cos((now + v.phase) * 0.7f) >= 0f ? 1f : -1f;
                        PlaceVillager(v, v.pos + new Vector2(0f, jump * 5f));
                        break;
                    }

                    case "chicken":
                    case "pigeon":
                        // peck, peck... then a few quick steps
                        if (v.state == 0)
                        {
                            v.img.sprite = v.frames[((int)((now + v.phase) / 0.22f) % 3 == 0) ? 1 : 0];
                            PlaceVillager(v, v.pos);
                            if (v.timer <= 0f) { v.state = 1; v.t = 0f; if (v.rng.NextDouble() < 0.5) v.dir = -v.dir; }
                        }
                        else
                        {
                            v.t += dt / 0.5f;
                            v.pos.x = Mathf.Clamp(v.pos.x + v.dir * 10f * dt, v.home.x - v.range, v.home.x + v.range);
                            v.img.sprite = v.frames[0];
                            PlaceVillager(v, v.pos + new Vector2(0f, Mathf.Abs(Mathf.Sin(v.t * 9.4f)) * 0.8f));
                            if (v.t >= 1f) { v.state = 0; v.timer = VRand(v, 1f, 3f); }
                        }
                        break;
                }
            }
        }

        /// <summary>Test hook: how many villagers and smoke puffs are moving right now.</summary>
        public string VillageInfo()
        {
            int on = 0, driving = 0, vehicles = 0;
            foreach (Villager v in villagers)
            {
                if (wildGroup[v.world].gameObject.activeSelf) on++;
                if (IsVehicle(v.kind)) { vehicles++; if (v.img.enabled) driving++; }
            }
            return villagers.Count + " villagers (" + on + " near the screen), " + puffs.Count + " smoke puffs, " + driving + "/" + vehicles + " vehicles on the road";
        }
    }
}
