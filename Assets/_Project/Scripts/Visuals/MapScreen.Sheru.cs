using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ColorGateBlast
{
    /// <summary>
    /// Sheru, the game's lion mascot, standing in forest / canyon clearings on the level map (the "mascots" list in
    /// map_extras.json: four places). He sways, flicks a fan of notes, throws money nonstop and money rains around him.
    /// Everything is a fixed pool of UI Images moved by code (no physics); it sits in the wildlife layer, so it is drawn
    /// behind the level buttons, stars and world signs, and only animates while his world is near the screen.
    /// </summary>
    public sealed partial class MapScreen
    {
        [Serializable] private class ExHand { public float x, yFromTop; }
        [Serializable] private class ExMascot { public string name, image; public int world; public float left, bottom, width, height; public ExHand hand; }

        private sealed class Flyer
        {
            public RectTransform rt; public Image img;
            public float born, life, a, b, c, d, e;   // per-item random values
            public Vector2 from;
        }

        private sealed class SheruRig
        {
            public int world;
            public ExMascot m;
            public RectTransform body, fan;
            public Vector2 bodyBase;                 // design units: bottom-centre of the picture
            public Vector2 handLocal;                // hand, relative to bodyBase, unrotated
            public Flyer[] thrown, rain;
            public float clock, tapT = -1f;
            public System.Random rng;
        }

        private readonly List<SheruRig> sherus = new List<SheruRig>();
        private const int ThrownCount = 30, RainCount = 16;
        private const float ThrowLife = 2.4f, ThrowGap = 0.08f, SwayPeriod = 2.4f, FlickPeriod = 0.6f;

        private static readonly Color MoneyShade = new Color(0.97f, 0.97f, 0.95f, 1f);

        /// <summary>Rectangles (design units) the signposts must keep clear of: where Sheru stands.</summary>
        private bool SignHitsMascot(float x0, float pw, float top, float ph)
        {
            if (extrasData == null || extrasData.mascots == null) return false;
            float bottom = top - ph - 24f;
            foreach (ExMascot m in extrasData.mascots)
            {
                float mx0 = m.left - 10f, mx1 = m.left + m.width + 40f, my0 = m.bottom - 40f, my1 = m.bottom + m.height + 60f;
                if (x0 < mx1 && x0 + pw > mx0 && bottom < my1 && top > my0) return true;
            }
            return false;
        }

        private void BuildSherus()
        {
            if (extrasData == null || extrasData.mascots == null) return;
            if (extrasData.mascots.Length > 0) PrepareSheruVoice();
            int n = 0;
            foreach (ExMascot m in extrasData.mascots) BuildSheru(m, n++);
        }

        private Image MoneyImg(RectTransform parent, bool coin, string name)
        {
            Sprite s = Critter(coin ? "coin" : "banknote");
            Vector2 size = coin ? new Vector2(12f, 12f) : new Vector2(22f, 12f);
            Image im = Img(parent, name, s, MoneyShade, size * U, Vector2.zero, Vector2.zero);
            return im;
        }

        private void BuildSheru(ExMascot m, int seed)
        {
            int w = Mathf.Clamp(m.world - 1, 0, wildGroup.Length - 1);
            SheruRig r = new SheruRig();
            r.world = w; r.m = m;
            r.rng = new System.Random(4242 + seed * 101);
            RectTransform g = NewRect(wildGroup[w], "Sheru" + (seed + 1));
            Stretch(g);
            float top = m.bottom + m.height;
            r.bodyBase = new Vector2(m.left + m.width * 0.5f, m.bottom);

            // 1. soft brown shadow at his feet
            Image shadow = Img(g, "Shadow", GlowSprite(), new Color(0.32f, 0.2f, 0.1f, 0.35f), new Vector2(190f, 48f) * U, Vector2.zero, new Vector2(r.bodyBase.x, m.bottom - 4f) * U);
            shadow.raycastTarget = false;

            // 2. money rain (behind him)
            r.rain = new Flyer[RainCount];
            for (int i = 0; i < RainCount; i++)
            {
                Flyer f = new Flyer();
                f.img = MoneyImg(g, i % 5 == 4, "Rain" + i);
                f.rt = f.img.rectTransform;
                NewRain(r, f, (float)r.rng.NextDouble() * -4.6f); // random start times
                r.rain[i] = f;
            }

            // 3. Sheru with a soft drop shadow and the cash fan in his hand (children, so they sway with him)
            r.body = NewRect(g, "Body");
            r.body.anchorMin = r.body.anchorMax = Vector2.zero;
            r.body.pivot = new Vector2(0.5f, 0f);
            r.body.sizeDelta = new Vector2(m.width, m.height) * U;
            r.body.anchoredPosition = r.bodyBase * U;
            Image drop = Img(r.body, "DropShadow", Critter("sheru"), new Color(0f, 0f, 0f, 0.22f), new Vector2(m.width, m.height) * U, new Vector2(0.5f, 0.5f), new Vector2(3f, -3f) * U);
            Image pic = Img(r.body, "Picture", Critter("sheru"), Color.white, new Vector2(m.width, m.height) * U, new Vector2(0.5f, 0.5f), Vector2.zero);
            drop.raycastTarget = false;
            // tap Sheru: he says his line (dragging across him still scrolls the map)
            pic.raycastTarget = true;
            Button tap = pic.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            SheruRig rig = r;
            tap.onClick.AddListener(delegate { OnSheruTapped(rig); });
            r.handLocal = new Vector2(m.hand.x - m.width * 0.5f, m.height - m.hand.yFromTop);
            r.fan = NewRect(r.body, "CashFan");
            r.fan.anchorMin = r.fan.anchorMax = new Vector2(0.5f, 0f);
            r.fan.sizeDelta = Vector2.zero;
            r.fan.anchoredPosition = r.handLocal * U;
            float[] fanAngles = { -38f, -20f, -4f, 12f };   // as in the design (clockwise); Unity turns the other way
            for (int i = 0; i < fanAngles.Length; i++)
            {
                Image note = MoneyImg(r.fan, false, "FanNote" + i);
                note.rectTransform.pivot = Vector2.zero;    // fanned from the bottom-left corner
                note.rectTransform.anchoredPosition = Vector2.zero;
                note.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -fanAngles[i]);
            }

            // 4. three bushes in front of his lower body (they hide the cut-off bottom of the picture)
            Vector3[] bush = { new Vector3(18f, 162f, 0.9f), new Vector3(66f, 170f, 1f), new Vector3(120f, 162f, 0.85f) };
            for (int i = 0; i < bush.Length; i++)
            {
                Image b = Img(g, "Bush" + i, Critter("bush"), CritterShade, new Vector2(60f, 48f) * bush[i].z * U, Vector2.zero, new Vector2(m.left + bush[i].x, top - bush[i].y) * U);
                b.raycastTarget = false;
            }

            // 5. a pile of notes and coins on the ground in front of the bushes (does not move)
            for (int i = 0; i < 18; i++)
            {
                Image p = MoneyImg(g, i >= 11, "Pile" + i);
                float px = m.left + 8f + (float)r.rng.NextDouble() * (m.width - 4f);
                float py = m.bottom - 30f + (float)r.rng.NextDouble() * 14f;
                p.rectTransform.anchoredPosition = new Vector2(px, py) * U;
                p.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Lerp(-30f, 40f, (float)r.rng.NextDouble()));
            }

            // 6. money thrown from his hand
            r.thrown = new Flyer[ThrownCount];
            for (int i = 0; i < ThrownCount; i++)
            {
                Flyer f = new Flyer();
                f.img = MoneyImg(g, i % 4 == 3, "Thrown" + i);
                f.rt = f.img.rectTransform;
                f.born = -i * ThrowGap;                    // 0.08 s apart, so the stream never stops
                NewThrow(r, f);
                SetAlpha(f.img, 0f);
                r.thrown[i] = f;
            }
            sherus.Add(r);
        }

        private AudioSource sheruVoice;
        public string voiceInfo = "none";

        /// <summary>Test hook: screen point (pixels, origin top-left) of the middle of Sheru number i, and whether his voice is playing.</summary>
        public bool SheruScreenPoint(int i, out Vector2 p, out bool voice)
        {
            p = Vector2.zero; voice = sheruVoice != null && sheruVoice.isPlaying;
            if (sheruVoice != null && sheruVoice.clip != null) voiceInfo = sheruVoice.clip.loadState + "/" + sheruVoice.clip.length.ToString("F1") + "s/vol" + sheruVoice.volume.ToString("F1");
            if (i < 0 || i >= sherus.Count || !sherus[i].body.gameObject.activeInHierarchy) return false;
            SheruRig r = sherus[i];
            Vector3 w = r.body.TransformPoint(new Vector3(0f, r.m.height * U * 0.45f, 0f));
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, w);
            p = new Vector2(sp.x, Screen.height - sp.y);
            return true;
        }

        /// <summary>Plays Sheru's voice (Resources/MapCritters/sheru_voice) at the player's sound-effects volume, with a little bounce.</summary>
        public int SheruTaps { get; private set; }

        /// <summary>Test hook: as if Sheru number i was tapped.</summary>
        public void QaTapSheru(int i) { if (i >= 0 && i < sherus.Count) OnSheruTapped(sherus[i]); }

        private void OnSheruTapped(SheruRig r)
        {
            SheruTaps++;
            r.tapT = 0f;
            PrepareSheruVoice();
            if (sheruVoice.clip == null) return;
            sheruVoice.volume = SoundSynth.Instance != null ? SoundSynth.Instance.SfxLevel : 1f;
            if (sheruVoice.volume <= 0f) return;      // sound effects switched off
            sheruVoice.Stop();                        // a new tap starts the line again
            sheruVoice.Play();
            // a browser only switches sound on at the player's first touch: if this tap was it, the first Play can be
            // lost while the sound starts up, so keep trying for a moment
            voiceRetryUntil = Time.unscaledTime + 3f;
        }

        private float voiceRetryUntil, voiceRetryNext;

        /// <summary>Creates the voice player and loads the clip ahead of the first tap.</summary>
        private void PrepareSheruVoice()
        {
            if (sheruVoice != null) return;
            sheruVoice = gameObject.AddComponent<AudioSource>();
            sheruVoice.playOnAwake = false;
            sheruVoice.spatialBlend = 0f;
            sheruVoice.clip = Resources.Load<AudioClip>("MapCritters/sheru_voice");
            if (sheruVoice.clip != null) sheruVoice.clip.LoadAudioData();
        }

        private void RetrySheruVoice()
        {
            if (voiceRetryUntil <= 0f || sheruVoice == null) return;
            if (sheruVoice.isPlaying || Time.unscaledTime > voiceRetryUntil) { voiceRetryUntil = 0f; return; }
            if (Time.unscaledTime < voiceRetryNext) return;
            voiceRetryNext = Time.unscaledTime + 0.25f;
            sheruVoice.Stop();                        // a fresh start (Play alone does not restart a lost first play)
            sheruVoice.Play();
        }

        private float R01(SheruRig r) { return (float)r.rng.NextDouble(); }

        private void NewThrow(SheruRig r, Flyer f)
        {
            f.life = ThrowLife;
            f.a = Mathf.Lerp(-40f, 190f, R01(r));                       // sideways
            f.b = Mathf.Lerp(50f, 140f, R01(r));                        // rise (reached at 40% of its life)
            f.c = Mathf.Lerp(60f, 150f, R01(r));                        // end below the hand
            f.d = Mathf.Lerp(180f, 540f, R01(r)) * (R01(r) < 0.5f ? -1f : 1f); // spin
            f.from = HandNow(r);
        }

        private void NewRain(SheruRig r, Flyer f, float bornOffset)
        {
            f.life = Mathf.Lerp(3.2f, 4.6f, R01(r));
            f.born = r.clock + bornOffset;
            f.a = r.bodyBase.x + Mathf.Lerp(-105f, 105f, R01(r));      // across a 210-unit strip
            f.b = Mathf.Lerp(10f, 26f, R01(r));                         // sideways drift
            f.c = R01(r) * 6.28f;
        }

        /// <summary>Where his raised hand is right now (it moves with the sway).</summary>
        private Vector2 HandNow(SheruRig r)
        {
            float ang = r.body.localEulerAngles.z * Mathf.Deg2Rad;
            Vector2 h = r.handLocal;
            Vector2 rot = new Vector2(h.x * Mathf.Cos(ang) - h.y * Mathf.Sin(ang), h.x * Mathf.Sin(ang) + h.y * Mathf.Cos(ang));
            return r.body.anchoredPosition / U + rot + new Vector2(6f, 4f); // just off the fingertips
        }

        private static float Keys(float p, float[] k)
        {
            // smooth (ease-in-out) steps between evenly spaced key values over one loop
            float seg = p * (k.Length - 1);
            int i = Mathf.Min((int)seg, k.Length - 2);
            return Mathf.Lerp(k[i], k[i + 1], Mathf.SmoothStep(0f, 1f, seg - i));
        }

        private static readonly float[] FlickKeys = { -25f, -40f, 25f, 10f, -25f };

        private void UpdateSherus(float dt)
        {
            RetrySheruVoice();
            for (int s = 0; s < sherus.Count; s++)
            {
                SheruRig r = sherus[s];
                if (!wildGroup[r.world].gameObject.activeSelf) continue; // scrolled away: no updates
                r.clock += dt;

                // sway -2.5 -> 0 -> +2.5 -> 0 around his bottom-centre, bobbing up 3 units at the 0 points (2.4 s, ease-in-out)
                float p = (r.clock % SwayPeriod) / SwayPeriod;
                float angle = -2.5f * Mathf.Cos(p * 2f * Mathf.PI);
                float bob = 3f * Mathf.Abs(Mathf.Sin(p * 2f * Mathf.PI));
                r.body.localRotation = Quaternion.Euler(0f, 0f, -angle);
                r.body.anchoredPosition = (r.bodyBase + new Vector2(0f, bob)) * U;
                // tapped: a quick bounce
                float pop = 1f;
                if (r.tapT >= 0f)
                {
                    r.tapT += dt / 0.35f;
                    pop = 1f + 0.08f * Mathf.Sin(Mathf.Clamp01(r.tapT) * Mathf.PI);
                    if (r.tapT >= 1f) r.tapT = -1f;
                }
                r.body.localScale = new Vector3(pop, pop, 1f);

                // flick the cash fan every 0.6 s
                float fp = (r.clock % FlickPeriod) / FlickPeriod;
                r.fan.localRotation = Quaternion.Euler(0f, 0f, -Keys(fp, FlickKeys));

                // thrown money: up and out from the hand, spinning, then falling and fading
                for (int i = 0; i < r.thrown.Length; i++)
                {
                    Flyer f = r.thrown[i];
                    float age = r.clock - f.born;
                    if (age < 0f) { SetAlpha(f.img, 0f); continue; }
                    if (age >= f.life) { f.born += f.life; age -= f.life; NewThrow(r, f); }
                    float u = age / f.life;
                    float y = u < 0.4f ? f.b * (1f - (1f - u / 0.4f) * (1f - u / 0.4f)) : f.b - (f.b + f.c) * ((u - 0.4f) / 0.6f) * ((u - 0.4f) / 0.6f);
                    f.rt.anchoredPosition = (f.from + new Vector2(f.a * u, y)) * U;
                    f.rt.localScale = Vector3.one * (0.6f + 0.4f * Mathf.Clamp01(u / 0.2f));
                    f.rt.localRotation = Quaternion.Euler(0f, 0f, f.d * u);
                    float alpha = Mathf.Clamp01(u / 0.1f) * (u > 0.8f ? (1f - u) / 0.2f : 1f);
                    SetAlpha(f.img, alpha);
                }

                // money rain: falls 300 units, drifting sideways and back, spinning, fading in and out
                float headTop = r.m.bottom + r.m.height;
                for (int i = 0; i < r.rain.Length; i++)
                {
                    Flyer f = r.rain[i];
                    float age = r.clock - f.born;
                    if (age < 0f) { SetAlpha(f.img, 0f); continue; }
                    if (age >= f.life) { NewRain(r, f, 0f); age = 0f; }
                    float u = age / f.life;
                    f.rt.anchoredPosition = new Vector2(f.a + f.b * Mathf.Sin(u * 2f * Mathf.PI + f.c) * 0.5f, headTop + 120f - 300f * u) * U;
                    f.rt.localRotation = Quaternion.Euler(0f, 0f, -340f * u);
                    SetAlpha(f.img, Mathf.Clamp01(u / 0.12f) * Mathf.Clamp01((1f - u) / 0.15f));
                }
            }
        }
    }
}
