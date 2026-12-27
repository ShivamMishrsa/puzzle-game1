using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// The weather of every world on the level map ("weather" in map_extras.json): sunny with cloud shadows drifting over,
    /// morning mist on the lakes, a windy ridge, falling snow and a blizzard, rain over the city, autumn leaves tumbling
    /// down, heat and dust in the canyons, balloons and confetti over the festival, and twinkling stars over the
    /// observatory. Particles live in the world's sky group (over the level buttons, never catching a tap); a soft tint
    /// for rain, heat, blizzard and starlight lies over the world's ground under the buttons. Only the worlds near the
    /// screen animate.
    /// </summary>
    public sealed partial class MapScreen
    {
        private enum Fx { Flake, Drop, Leaf, Dust, Mist, Cloud, Balloon, Confetti, Star, Shooting }

        private sealed class Particle
        {
            public Fx fx;
            public int world;
            public RectTransform rt;
            public Image img;
            public Vector2 pos, vel;
            public float phase, spin, size, alpha, life, age;
        }

        private readonly List<Particle> weather = new List<Particle>();
        private float[] bandLo, bandHi;

        private void BuildWeather()
        {
            if (extrasData == null || extrasData.weather == null || skyGroup == null) return;
            int nw = mapData.worlds.Length;
            bandLo = new float[nw]; bandHi = new float[nw];
            for (int i = 0; i < nw; i++) { bandLo[i] = mapData.worlds[i].bandBottom; bandHi[i] = mapData.worlds[i].bandBottom + mapData.worlds[i].bandHeight; }
            System.Random r = new System.Random(4242);
            foreach (ExWeather wx in extrasData.weather)
            {
                int w = Mathf.Clamp(wx.world - 1, 0, nw - 1);
                switch (wx.kind)
                {
                    case "snow": Spawn(r, w, Fx.Flake, 70); break;
                    case "blizzard": Tint(w, new Color(0.92f, 0.95f, 1f, 0.12f)); Spawn(r, w, Fx.Flake, 130); break;
                    case "rain": Tint(w, new Color(0.16f, 0.22f, 0.34f, 0.2f)); Spawn(r, w, Fx.Drop, 140); Spawn(r, w, Fx.Cloud, 3); break;
                    case "leaves": Spawn(r, w, Fx.Leaf, 30); Spawn(r, w, Fx.Cloud, 2); break;
                    case "heat": Tint(w, new Color(1f, 0.78f, 0.45f, 0.08f)); Spawn(r, w, Fx.Dust, 36); break;
                    case "dust": Tint(w, new Color(0.95f, 0.75f, 0.5f, 0.10f)); Spawn(r, w, Fx.Dust, 60); break;
                    case "mist": Spawn(r, w, Fx.Mist, 9); break;
                    case "windy": Spawn(r, w, Fx.Cloud, 6); Spawn(r, w, Fx.Leaf, 10); break;
                    case "festive": Spawn(r, w, Fx.Balloon, 14); Spawn(r, w, Fx.Confetti, 50); break;
                    case "stars": Tint(w, new Color(0.18f, 0.2f, 0.45f, 0.16f)); Spawn(r, w, Fx.Star, 40); Spawn(r, w, Fx.Shooting, 1); break;
                    default: Spawn(r, w, Fx.Cloud, 4); break;   // sunny: a few cloud shadows sailing over
                }
            }
        }

        /// <summary>A soft colour over the whole world (under the level buttons, over the ground and its villagers).</summary>
        private void Tint(int w, Color c)
        {
            MapWorld mw = mapData.worlds[w];
            float width = mapData.designWidth * U;
            // a little taller than the world, fading out softly at both ends, so no line shows where the next world begins
            const float over = 90f;
            Image im = Img(wildGroup[w], "WeatherTint", SoftBandSprite(), c, new Vector2(width, (mw.bandHeight + over * 2f) * U), Vector2.zero, new Vector2(width * 0.5f, (mw.bandBottom + mw.bandHeight * 0.5f) * U));
            im.raycastTarget = false;
        }

        private static Sprite softBand;

        /// <summary>Full strength in the middle, fading to nothing over the top and bottom 18%.</summary>
        private static Sprite SoftBandSprite()
        {
            if (softBand != null) return softBand;
            const int H = 128;
            Texture2D t = MapTex(4, H);
            Color32[] px = new Color32[4 * H];
            for (int y = 0; y < H; y++)
            {
                float v = (y + 0.5f) / H, a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(v, 1f - v) / 0.18f));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color(1f, 1f, 1f, a);
            }
            t.SetPixels32(px);
            t.Apply();
            softBand = Sprite.Create(t, new Rect(0, 0, 4, H), new Vector2(0.5f, 0.5f), 100f);
            return softBand;
        }

        /// <summary>Weather thins out over the last stretch of its world, so it never stops at a line.</summary>
        private float EdgeFade(Particle p)
        {
            float lo = bandLo[p.world], hi = bandHi[p.world];
            return Mathf.Clamp01(Mathf.Min(p.pos.y - lo, hi - p.pos.y) / 90f);
        }

        private void Spawn(System.Random r, int w, Fx fx, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Particle p = new Particle { fx = fx, world = w };
                float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
                p.pos = new Vector2(R(0f, mapData.designWidth), R(bandLo[w], bandHi[w]));
                p.phase = R(0f, 10f);
                Sprite sp; Color c = Color.white; Vector2 size;
                switch (fx)
                {
                    case Fx.Flake: sp = Critter("flake"); size = Vector2.one * R(2.4f, 5.2f); p.vel = new Vector2(R(-3f, 3f), -R(9f, 17f)); p.alpha = R(0.7f, 1f); break;
                    case Fx.Drop: sp = Critter("drop"); size = new Vector2(2.2f, R(11f, 16f)); p.vel = new Vector2(-34f, -R(150f, 190f)); p.alpha = R(0.6f, 0.9f); c = new Color(0.55f, 0.65f, 0.82f, 1f); break;
                    case Fx.Leaf: sp = Critter("leaf_" + "abc"[r.Next(3)]); size = new Vector2(6f, 4.5f) * R(0.8f, 1.2f); p.vel = new Vector2(R(-6f, 6f), -R(10f, 17f)); p.spin = R(-160f, 160f); p.alpha = 1f; break;
                    case Fx.Dust: sp = Critter("dust"); size = Vector2.one * R(2.4f, 5f); p.vel = new Vector2(R(8f, 16f), R(-2f, 2f)); p.alpha = R(0.35f, 0.7f); break;
                    case Fx.Mist: sp = GlowSprite(); size = new Vector2(R(220f, 300f), R(80f, 120f)); p.vel = new Vector2(R(3f, 7f) * (r.NextDouble() < 0.5 ? -1f : 1f), 0f); p.alpha = R(0.28f, 0.4f); break;
                    case Fx.Cloud: sp = GlowSprite(); size = new Vector2(R(200f, 280f), R(110f, 150f)); p.vel = new Vector2(R(7f, 14f), R(-1f, 1f)); p.alpha = R(0.10f, 0.15f); c = new Color(0.1f, 0.12f, 0.2f, 1f); break;
                    case Fx.Balloon: sp = Critter("balloon_" + "abcd"[r.Next(4)]); size = new Vector2(8f, 14f) * R(0.9f, 1.2f); p.vel = new Vector2(R(-2f, 2f), R(9f, 15f)); p.alpha = 1f; break;
                    case Fx.Confetti: sp = Critter("confetti_" + r.Next(5)); size = new Vector2(2.6f, 1.7f); p.vel = new Vector2(R(-4f, 4f), -R(7f, 12f)); p.spin = R(-300f, 300f); p.alpha = 1f; break;
                    case Fx.Star: sp = SparkleSprite(); size = Vector2.one * R(5f, 10f); p.alpha = 1f; c = new Color(1f, 0.97f, 0.8f, 1f); break;
                    default: sp = GlowSprite(); size = new Vector2(46f, 3f); p.alpha = 0f; c = new Color(1f, 1f, 0.92f, 1f); p.life = R(3f, 8f); break;   // shooting star
                }
                p.size = 1f;
                c.a = p.alpha;
                p.img = Img(skyGroup[w], "Weather" + fx, sp, c, size * U, Vector2.zero, p.pos * U);
                p.img.raycastTarget = false;
                p.rt = p.img.rectTransform;
                weather.Add(p);
            }
        }

        private void UpdateWeather(float dt)
        {
            if (weather.Count == 0) return;
            float now = Time.unscaledTime, W = mapData.designWidth;
            for (int i = 0; i < weather.Count; i++)
            {
                Particle p = weather[i];
                if (!skyGroup[p.world].gameObject.activeSelf) continue;
                float lo = bandLo[p.world], hi = bandHi[p.world];
                switch (p.fx)
                {
                    case Fx.Flake:
                        p.pos += new Vector2(p.vel.x + Mathf.Sin(now * 1.3f + p.phase) * 6f, p.vel.y) * dt;
                        break;
                    case Fx.Drop:
                    case Fx.Dust:
                    case Fx.Mist:
                    case Fx.Cloud:
                    case Fx.Confetti:
                        p.pos += new Vector2(p.vel.x + (p.fx == Fx.Confetti ? Mathf.Sin(now * 2f + p.phase) * 5f : 0f), p.vel.y + (p.fx == Fx.Dust ? Mathf.Sin(now + p.phase) * 3f : 0f)) * dt;
                        if (p.fx == Fx.Dust) p.img.color = new Color(1f, 1f, 1f, p.alpha * (0.6f + 0.4f * Mathf.Sin(now * 2.1f + p.phase)));
                        break;
                    case Fx.Leaf:
                        p.pos += new Vector2(p.vel.x + Mathf.Sin(now * 1.1f + p.phase) * 14f, p.vel.y) * dt;
                        break;
                    case Fx.Balloon:
                        p.pos += new Vector2(Mathf.Sin(now * 0.9f + p.phase) * 4f, p.vel.y) * dt;
                        break;
                    case Fx.Star:
                    {
                        float tw = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(now * 1.7f + p.phase * 2.3f)), 3f);
                        p.img.color = new Color(1f, 0.97f, 0.8f, 0.15f + 0.85f * tw);
                        p.rt.localScale = Vector3.one * (0.5f + 0.7f * tw);
                        break;
                    }
                    case Fx.Shooting:
                    {
                        // now and then a shooting star streaks across the sky
                        p.age += dt;
                        if (p.age > p.life)
                        {
                            float k = p.age - p.life;
                            if (k == p.age - p.life && k < dt * 1.5f) { p.pos = new Vector2(Random.Range(60f, W - 20f), Random.Range(lo + (hi - lo) * 0.4f, hi - 20f)); }
                            p.pos += new Vector2(-150f, -60f) * dt;
                            float a = k < 0.15f ? k / 0.15f : Mathf.Clamp01(1f - (k - 0.15f) / 0.6f);
                            p.img.color = new Color(1f, 1f, 0.92f, a);
                            p.rt.localEulerAngles = new Vector3(0f, 0f, 21.8f);
                            if (k > 0.8f) { p.age = 0f; p.life = Random.Range(4f, 9f); p.img.color = new Color(1f, 1f, 0.92f, 0f); }
                        }
                        p.rt.anchoredPosition = p.pos * U;
                        continue;
                    }
                }
                if (p.spin != 0f) p.rt.localEulerAngles = new Vector3(0f, 0f, now * p.spin + p.phase * 40f);
                // wrap round inside the world (with a margin, so nothing pops in on screen)
                float mx = p.fx == Fx.Mist || p.fx == Fx.Cloud ? 160f : 12f;
                if (p.pos.x > W + mx) p.pos.x -= W + mx * 2f;
                if (p.pos.x < -mx) p.pos.x += W + mx * 2f;
                if (p.pos.y < lo) p.pos.y += hi - lo;
                if (p.pos.y > hi) p.pos.y -= hi - lo;
                p.rt.anchoredPosition = p.pos * U;
                if (p.fx != Fx.Star && p.fx != Fx.Dust)
                {
                    Color c = p.img.color;
                    c.a = p.alpha * EdgeFade(p);
                    p.img.color = c;
                }
                else { Color c = p.img.color; c.a *= EdgeFade(p); p.img.color = c; }
            }
        }
    }
}
