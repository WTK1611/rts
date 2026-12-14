using System;
using JaegerUndSammler.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JaegerUndSammler
{
    /// <summary>
    /// Game time as on the server (240 s per day, 4 days per season):
    /// sun and moon, trilight ambient, fog, post-processing and season palette.
    /// </summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        [Tooltip("Game time in seconds since the start of the world.")]
        public double gameTime = 20;
        [Tooltip("1 = original speed (one day = 4 minutes).")]
        public float timeScale = 1f;
        public bool paused;

        public Light Sun { get; private set; }
        public Light Moon { get; private set; }
        public Volume Volume { get; private set; }

        public Season Season => GameClock.SeasonAt(gameTime);
        public DayPhase Phase => GameClock.PhaseAt(gameTime);
        public bool IsNight => Phase == DayPhase.Night;
        /// <summary>0 = dark night, 1 = full day (for fire lights, animal behaviour).</summary>
        public float Daylight { get; private set; } = 1f;
        public Color FogColor { get; private set; }
        public event Action<bool> NightChanged;

        Bloom bloom;
        ColorAdjustments color;
        Vignette vignette;
        bool wasNight;

        static readonly Color SunDay = new Color(1f, 0.95f, 0.85f), SunLow = new Color(1f, 0.6f, 0.34f);
        static readonly Color MoonCol = new Color(0.55f, 0.68f, 1f);
        static readonly Color BgDay = new Color(0.63f, 0.77f, 0.87f), BgLow = new Color(0.96f, 0.72f, 0.56f), BgNight = new Color(0.05f, 0.07f, 0.15f);
        static readonly Color SkyDay = new Color(0.58f, 0.68f, 0.84f), SkyLow = new Color(0.62f, 0.52f, 0.6f), SkyNight = new Color(0.12f, 0.16f, 0.32f);
        static readonly Color EqDay = new Color(0.52f, 0.54f, 0.52f), EqLow = new Color(0.6f, 0.45f, 0.38f), EqNight = new Color(0.08f, 0.1f, 0.18f);
        static readonly Color GrDay = new Color(0.34f, 0.3f, 0.25f), GrLow = new Color(0.26f, 0.2f, 0.18f), GrNight = new Color(0.04f, 0.04f, 0.07f);

        public void Setup(Light sun)
        {
            Sun = sun != null ? sun : CreateLight("Sonne", LightShadows.Soft);
            Sun.type = LightType.Directional;
            Sun.shadows = LightShadows.Soft;
            Sun.shadowStrength = 0.82f;
            Sun.shadowBias = 0.04f;
            Sun.shadowNormalBias = 0.3f;
            RenderSettings.sun = Sun;
            Moon = CreateLight("Mond", LightShadows.Soft);
            Moon.shadowStrength = 0.6f;
            Moon.color = MoonCol;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.skybox = null;

            var vgo = new GameObject("Post-Processing");
            vgo.transform.SetParent(transform, false);
            Volume = vgo.AddComponent<Volume>();
            Volume.isGlobal = true;
            Volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Jäger-und-Sammler Look";
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.5f);
            bloom.scatter.Override(0.65f);
            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);
            color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(12f);
            color.contrast.Override(10f);
            color.postExposure.Override(0.15f);
            Volume.sharedProfile = profile;
            Apply();
        }

        Light CreateLight(string name, LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.shadows = shadows;
            return l;
        }

        void Update()
        {
            if (!paused) gameTime += Time.deltaTime * timeScale;
            Apply();
        }

        public void JumpToSeason(Season s)
        {
            double tod = GameClock.TimeOfDay(gameTime);
            gameTime = GameClock.SeasonStart(s, GameClock.YearAt(gameTime)) + tod;
        }

        /// <summary>Hour-like value 0..24 (6 = sunrise, 18 = sunset) for the UI.</summary>
        public float ClockHours
        {
            get
            {
                double arc = GameClock.SunArc(gameTime);
                return arc >= 0 ? (float)(6 + arc * 12) : (float)((18 + -arc * 12) % 24);
            }
        }

        public void SetClockHours(float h)
        {
            var p = GameClock.PhaseLengthsFor(Season);
            double dayStart = Math.Floor(gameTime / GameClock.DayLengthSec) * GameClock.DayLengthSec;
            h = Mathf.Repeat(h, 24f);
            double off;
            if (h >= 6 && h < 18) off = (h - 6) / 12.0 * p.sunsetAt;
            else off = p.sunsetAt + ((h >= 18 ? h - 18 : h + 6) / 12.0) * p.night;
            gameTime = dayStart + off;
        }

        void Apply()
        {
            if (Sun == null) return;
            var season = Season;
            double arc = GameClock.SunArc(gameTime);
            float maxElev = season == Season.Summer ? 62f : season == Season.Winter ? 34f : 50f;

            float sunT = arc >= 0 ? (float)arc : 0f;
            float sunSin = arc >= 0 ? Mathf.Sin(sunT * Mathf.PI) : 0f;
            float moonT = arc < 0 ? (float)-arc : 0f;
            float moonSin = arc < 0 ? Mathf.Sin(moonT * Mathf.PI) : 0f;

            float sunElev = Mathf.Max(6f, maxElev * sunSin);
            Sun.transform.rotation = Quaternion.Euler(sunElev, Mathf.Lerp(-20f, 190f, sunT), 0);
            Moon.transform.rotation = Quaternion.Euler(Mathf.Max(10f, 48f * moonSin), Mathf.Lerp(-30f, 170f, moonT), 0);

            float day = Mathf.Clamp01(sunSin * 3.2f);          // 0 at horizon, 1 from approx. 18 degrees
            float low = 1f - Mathf.Clamp01(sunSin * 2.2f);     // golden hour
            float night = arc < 0 ? Mathf.Clamp01(moonSin * 6f + 0.35f) : 0f;
            Daylight = arc >= 0 ? Mathf.Clamp01(sunSin * 5f + 0.15f) : 0f;

            bool fullMoon = GameClock.IsFullMoonNight(gameTime);
            Sun.color = Color.Lerp(SunDay, SunLow, low);
            Sun.intensity = arc >= 0 ? Mathf.Lerp(0.0f, 1.45f, Mathf.Clamp01(sunSin * 4f)) : 0f;
            Sun.enabled = Sun.intensity > 0.01f;
            Moon.intensity = night * (fullMoon ? 0.5f : 0.32f);
            Moon.enabled = Moon.intensity > 0.01f;

            Color bg, sky, eq, gr;
            if (arc >= 0)
            {
                bg = Color.Lerp(BgLow, BgDay, day); sky = Color.Lerp(SkyLow, SkyDay, day);
                eq = Color.Lerp(EqLow, EqDay, day); gr = Color.Lerp(GrLow, GrDay, day);
                // Dusk: towards night near the horizon
                float dusk = 1f - Mathf.Clamp01(sunSin * 8f);
                bg = Color.Lerp(bg, BgNight, dusk * 0.6f); sky = Color.Lerp(sky, SkyNight, dusk * 0.6f);
                eq = Color.Lerp(eq, EqNight, dusk * 0.6f); gr = Color.Lerp(gr, GrNight, dusk * 0.6f);
            }
            else
            {
                bg = Color.Lerp(BgLow, BgNight, 0.6f + 0.4f * Mathf.Clamp01(moonSin * 6f));
                sky = SkyNight; eq = EqNight; gr = GrNight;
                if (fullMoon) { sky *= 1.3f; eq *= 1.3f; }
            }
            if (season == Season.Winter) { sky = Color.Lerp(sky, new Color(0.75f, 0.82f, 0.95f) * sky.maxColorComponent, 0.3f); bg = Color.Lerp(bg, new Color(0.82f, 0.86f, 0.92f) * bg.maxColorComponent, 0.35f); }

            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = eq;
            RenderSettings.ambientGroundColor = gr;
            RenderSettings.fogColor = bg;
            FogColor = bg;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = bg; }

            if (bloom != null)
            {
                bloom.intensity.value = Mathf.Lerp(1.3f, season == Season.Winter ? 0.25f : 0.45f, Daylight);
                color.saturation.value = Mathf.Lerp(-12f, 14f, Mathf.Max(Daylight, 0.2f));
                color.colorFilter.Override(Color.Lerp(new Color(0.78f, 0.85f, 1f), Color.white, Daylight));
                vignette.intensity.value = Mathf.Lerp(0.34f, 0.22f, Daylight);
            }

            // Season palette: on the last day of a season the next one fades in.
            int dayOfSeason = GameClock.DayOfSeasonAt(gameTime);
            float tod = (float)(GameClock.TimeOfDay(gameTime) / GameClock.DayLengthSec);
            var next = (Season)(((int)season + 1) % 4);
            float blend = dayOfSeason == GameClock.SeasonLenDays ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((tod - 0.55f) / 0.4f)) : 0f;
            VoxelMaterials.SetSeason(season, next, blend);

            bool isNight = arc < 0;
            if (isNight != wasNight) { wasNight = isNight; NightChanged?.Invoke(isNight); }
        }
    }
}
