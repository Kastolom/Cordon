using UnityEngine;

namespace Cordon.Core
{
    public enum WeatherState
    {
        Clear = 0,
        Overcast = 1,
        Snowstorm = 2,
        Snowfall = 3,
        BlowingSnow = 4,
        Fog = 5,
        Thaw = 6,
    }

    /// <summary>
    /// Time and weather driver for the cabin prototype.
    /// The day runs on a short prototype length, the outside temperature follows
    /// a daily curve, and a small weather machine rolls seven sky states:
    /// clear, overcast, snowfall, blowing snow, snowstorm, fog and thaw.
    /// </summary>
    public class TimeAndWeatherSystem : MonoBehaviour
    {
        public static TimeAndWeatherSystem Instance { get; private set; }

        [Header("Time")]
        [Range(0f, 24f)] public float currentHour = 9f;
        public float dayLengthSeconds = 600f;
        public bool timeRunning = true;

        [Header("Temperature curve")]
        [Tooltip("Warmest point of the day.")]
        public float dayPeakTemperature = -12f;
        [Tooltip("Coldest point, twelve hours after the peak.")]
        public float nightLowTemperature = -22f;
        [Tooltip("Hour of the warmest point.")]
        public float peakHour = 15f;

        [Header("Weather")]
        public WeatherState weather = WeatherState.Clear;
        public float windSpeed = 1f;
        [Range(0f, 1f)] public float snowfallIntensity;
        [Tooltip("Shortest time a weather state lasts, in seconds.")]
        public float minWeatherSeconds = 50f;
        [Tooltip("Longest time a weather state lasts, in seconds.")]
        public float maxWeatherSeconds = 110f;
        [Tooltip("Seconds to blend from one weather state to the next.")]
        public float weatherBlendSeconds = 20f;

        [Header("State")]
        public float ambientTemperature = -12f;

        private float weatherOffset;
        private float targetWind;
        private float targetSnow;
        private float targetOffset;
        private float targetFogDensity;
        private float targetSunFactor;
        private float targetTrackDecay;
        private float targetGustiness;
        private float targetAmbientScale;
        private float targetWindDirection;
        private Color targetSkyTint;
        private Color targetFogTint;

        private float fogDensity = 0.016f;
        private float sunFactor = 1f;
        private float trackDecay = 0.4f;
        private float gustiness = 0.1f;
        private float ambientScale = 1f;
        private float windGust;
        private float windDirection;
        private Color skyTint = new Color(0.50f, 0.60f, 0.78f);
        private Color fogTint = new Color(0.24f, 0.29f, 0.36f);

        private float stateSecondsLeft;

        public float CurrentHour => currentHour;
        public float AmbientTemperature => ambientTemperature;
        public float WindSpeed => windSpeed;
        public float SnowfallIntensity => snowfallIntensity;
        public float FogDensity => fogDensity;
        public float SunFactor => sunFactor;
        public float TrackDecay => trackDecay;
        public float WindDirection => windDirection;
        public float WindGust => windGust;
        public float AmbientScale => ambientScale;
        public Color SkyTint => skyTint;
        public Color FogColor => fogTint;
        public WeatherState State => weather;
        public string WeatherLabel => Label(weather);
        public bool IsDay => currentHour >= 9f && currentHour <= 15f;

        /// <summary>Blend of snow and wind: how hard the weather bites the body.</summary>
        public float Harshness => Mathf.Clamp01(snowfallIntensity + windSpeed / 14f);

        /// <summary>Seconds until the weather changes, for debug HUDs.</summary>
        public float WeatherSecondsLeft => Mathf.Max(0f, stateSecondsLeft);

        /// <summary>
        /// Per-state numbers. Wind in m/s, snow 0..1, temperature offset in °C,
        /// fog density for the exponential-squared fog, the fraction of sunlight
        /// that reaches the ground, how much faster the snow erases tracks, how
        /// gusty the wind is (0..1), the ambient light scale, plus the sky and
        /// fog colours. Indexed by <see cref="WeatherState"/>; append states at the end.
        /// </summary>
        private readonly struct WeatherProfile
        {
            public readonly float wind;
            public readonly float snow;
            public readonly float temperatureOffset;
            public readonly float fogDensity;
            public readonly float sunFactor;
            public readonly float trackDecay;
            public readonly float gustiness;
            public readonly float ambientScale;
            public readonly Color skyTint;
            public readonly Color fogTint;

            public WeatherProfile(
                float wind, float snow, float temperatureOffset,
                float fogDensity, float sunFactor, float trackDecay,
                float gustiness, float ambientScale, Color skyTint, Color fogTint)
            {
                this.wind = wind;
                this.snow = snow;
                this.temperatureOffset = temperatureOffset;
                this.fogDensity = fogDensity;
                this.sunFactor = sunFactor;
                this.trackDecay = trackDecay;
                this.gustiness = gustiness;
                this.ambientScale = ambientScale;
                this.skyTint = skyTint;
                this.fogTint = fogTint;
            }
        }

        private static readonly WeatherProfile[] Profiles =
        {
            // Clear: hard cold sun, deep blue sky, calm air.
            new WeatherProfile(1.0f, 0.00f, 1.0f, 0.016f, 1.00f, 0.4f, 0.10f, 1.00f,
                new Color(0.50f, 0.60f, 0.78f), new Color(0.24f, 0.29f, 0.36f)),
            // Overcast: flat grey light, a few thin flakes.
            new WeatherProfile(3.5f, 0.08f, 0.0f, 0.022f, 0.55f, 0.8f, 0.30f, 1.05f,
                new Color(0.55f, 0.58f, 0.63f), new Color(0.32f, 0.36f, 0.42f)),
            // Snowstorm: white wall, sun gone, gusts up to 11 m/s.
            new WeatherProfile(11.0f, 0.90f, -4.0f, 0.075f, 0.10f, 4.5f, 1.00f, 0.95f,
                new Color(0.60f, 0.63f, 0.68f), new Color(0.62f, 0.66f, 0.72f)),
            // Snowfall: thick slow flakes, soft light.
            new WeatherProfile(4.5f, 0.55f, -1.5f, 0.030f, 0.30f, 1.8f, 0.35f, 1.00f,
                new Color(0.52f, 0.57f, 0.65f), new Color(0.38f, 0.43f, 0.50f)),
            // Blowing snow: low streaming drift, sky still visible.
            new WeatherProfile(8.5f, 0.20f, -3.0f, 0.042f, 0.20f, 3.0f, 0.80f, 0.95f,
                new Color(0.56f, 0.60f, 0.66f), new Color(0.48f, 0.52f, 0.58f)),
            // Fog: still air, swallow-thick haze.
            new WeatherProfile(0.5f, 0.00f, 0.5f, 0.090f, 0.08f, 0.9f, 0.05f, 0.90f,
                new Color(0.62f, 0.65f, 0.68f), new Color(0.58f, 0.62f, 0.68f)),
            // Thaw: wet snow and sleet, warmer light.
            new WeatherProfile(3.0f, 0.15f, 3.0f, 0.024f, 0.60f, 1.2f, 0.35f, 1.00f,
                new Color(0.58f, 0.56f, 0.53f), new Color(0.36f, 0.35f, 0.34f)),
        };

        /// <summary>
        /// Chance of each next state, indexed [from, to] in <see cref="WeatherState"/>
        /// order. The diagonal is zero: the weather never repeats itself twice in a row.
        /// </summary>
        private static readonly float[,] TransitionWeights =
        {
            //              Clear  Overcast Storm  Snowfall Blowing Fog   Thaw
            /* Clear */    { 0f,    0.45f,   0.03f, 0.20f,   0.05f,  0.17f, 0.10f },
            /* Overcast */ { 0.35f, 0f,      0.05f, 0.28f,   0.09f,  0.16f, 0.07f },
            /* Snowstorm */{ 0.05f, 0.33f,   0f,    0.30f,   0.30f,  0.02f, 0f },
            /* Snowfall */ { 0.15f, 0.30f,   0.12f, 0f,      0.22f,  0.16f, 0.05f },
            /* Blowing */  { 0.08f, 0.27f,   0.30f, 0.28f,   0f,     0.05f, 0.02f },
            /* Fog */      { 0.30f, 0.38f,   0.01f, 0.15f,   0.02f,  0f,    0.14f },
            /* Thaw */     { 0.30f, 0.38f,   0.01f, 0.12f,   0.02f,  0.17f, 0f },
        };

        private void Awake()
        {
            Instance = this;
            ApplyWeather(WeatherState.Clear, instant: true);
            stateSecondsLeft = Random.Range(minWeatherSeconds, maxWeatherSeconds);
            ambientTemperature = TemperatureAt(currentHour) + weatherOffset;

            // The weather grade is built in code so the scene needs no extra asset.
            var atmosphere = new GameObject("WeatherAtmosphere")
                .AddComponent<WeatherAtmosphere>();
            atmosphere.transform.SetParent(transform, false);
            atmosphere.weather = this;
        }

        private void Update()
        {
            // The gust wave must keep rolling even while the clock is paused.
            UpdateGust();

            if (!timeRunning)
                return;

            Simulate(Time.deltaTime);
        }

        /// <summary>
        /// Advance the clock, the weather timer and the blend by a given amount
        /// of real seconds. Sleeping calls this in steps instead of jumping.
        /// </summary>
        public void Simulate(float seconds)
        {
            if (seconds <= 0f || dayLengthSeconds <= 0f)
                return;

            currentHour += 24f / dayLengthSeconds * seconds;
            while (currentHour >= 24f)
                currentHour -= 24f;

            stateSecondsLeft -= seconds;
            if (stateSecondsLeft <= 0f)
            {
                var next = NextWeather(weather);
                ApplyWeather(next, instant: false);
                stateSecondsLeft = Random.Range(minWeatherSeconds, maxWeatherSeconds);
            }

            float blend = weatherBlendSeconds > 0f
                ? Mathf.Clamp01(seconds / weatherBlendSeconds)
                : 1f;

            weatherOffset = Mathf.Lerp(weatherOffset, targetOffset, blend);
            skyTint = Color.Lerp(skyTint, targetSkyTint, blend);
            fogTint = Color.Lerp(fogTint, targetFogTint, blend);

            ambientTemperature = TemperatureAt(currentHour) + weatherOffset;
            windSpeed = Mathf.MoveTowards(windSpeed, targetWind, 2f * seconds);
            snowfallIntensity = Mathf.MoveTowards(
                snowfallIntensity, targetSnow, 0.5f * seconds);
            fogDensity = Mathf.MoveTowards(
                fogDensity, targetFogDensity, 0.004f * seconds);
            sunFactor = Mathf.MoveTowards(
                sunFactor, targetSunFactor, 0.10f * seconds);
            trackDecay = Mathf.MoveTowards(
                trackDecay, targetTrackDecay, 0.20f * seconds);
            gustiness = Mathf.MoveTowards(
                gustiness, targetGustiness, 0.25f * seconds);
            ambientScale = Mathf.MoveTowards(
                ambientScale, targetAmbientScale, 0.05f * seconds);
            windDirection = Mathf.MoveTowardsAngle(
                windDirection, targetWindDirection, 15f * seconds);
        }

        /// <summary>Put the clock and the weather into a saved state.</summary>
        public void Restore(float hour, WeatherState state, float secondsLeft)
        {
            currentHour = Mathf.Repeat(hour, 24f);
            ApplyWeather(state, instant: true);
            stateSecondsLeft = Mathf.Clamp(
                secondsLeft, 0f, Mathf.Max(minWeatherSeconds, maxWeatherSeconds));
            ambientTemperature = TemperatureAt(currentHour) + weatherOffset;
        }

        /// <summary>Temperature of the daily curve, without the weather offset.</summary>
        public float TemperatureAt(float hour)
        {
            float mid = (dayPeakTemperature + nightLowTemperature) * 0.5f;
            float amp = (dayPeakTemperature - nightLowTemperature) * 0.5f;
            return mid + amp * Mathf.Cos((hour - peakHour) * Mathf.PI * 2f / 24f);
        }

        public void AdvanceHours(float hours)
        {
            currentHour += hours;
            while (currentHour >= 24f)
                currentHour -= 24f;
            while (currentHour < 0f)
                currentHour += 24f;
            ambientTemperature = TemperatureAt(currentHour) + weatherOffset;
        }

        private void ApplyWeather(WeatherState next, bool instant)
        {
            // A hand-edited or future save may carry a state this build does not know.
            if ((int)next < 0 || (int)next >= Profiles.Length)
                next = WeatherState.Overcast;

            weather = next;
            var profile = Profiles[(int)next];
            targetWind = profile.wind;
            targetSnow = profile.snow;
            targetOffset = profile.temperatureOffset;
            targetFogDensity = profile.fogDensity;
            targetSunFactor = profile.sunFactor;
            targetTrackDecay = profile.trackDecay;
            targetGustiness = profile.gustiness;
            targetAmbientScale = profile.ambientScale;
            targetSkyTint = profile.skyTint;
            targetFogTint = profile.fogTint;

            // A fresh direction every state: the snow and spray drift with it.
            targetWindDirection = Random.value * 360f;

            if (instant)
            {
                windSpeed = targetWind;
                snowfallIntensity = targetSnow;
                weatherOffset = targetOffset;
                fogDensity = targetFogDensity;
                sunFactor = targetSunFactor;
                trackDecay = targetTrackDecay;
                gustiness = targetGustiness;
                ambientScale = targetAmbientScale;
                skyTint = targetSkyTint;
                fogTint = targetFogTint;
                windDirection = targetWindDirection;
            }
        }

        private void UpdateGust()
        {
            // Two Perlin octaves: slow pressure waves with shorter rattle on top.
            float wave = Mathf.PerlinNoise(Time.time * 0.50f, 3.1f) * 0.65f +
                         Mathf.PerlinNoise(Time.time * 1.60f, 8.4f) * 0.35f;
            windGust = Mathf.Clamp01(wave * gustiness * 1.9f);
        }

        private static WeatherState NextWeather(WeatherState current)
        {
            int row = (int)current;
            float total = 0f;
            for (int i = 0; i < TransitionWeights.GetLength(1); i++)
                total += TransitionWeights[row, i];

            float roll = Random.value * total;
            for (int i = 0; i < TransitionWeights.GetLength(1); i++)
            {
                roll -= TransitionWeights[row, i];
                if (roll <= 0f)
                    return (WeatherState)i;
            }

            // Floating point fallback: pick the first allowed state.
            for (int i = 0; i < TransitionWeights.GetLength(1); i++)
            {
                if (TransitionWeights[row, i] > 0f)
                    return (WeatherState)i;
            }

            return WeatherState.Overcast;
        }

        public static string Label(WeatherState state)
        {
            switch (state)
            {
                case WeatherState.Overcast: return "облачно";
                case WeatherState.Snowstorm: return "метель";
                case WeatherState.Snowfall: return "снегопад";
                case WeatherState.BlowingSnow: return "позёмка";
                case WeatherState.Fog: return "туман";
                case WeatherState.Thaw: return "оттепель";
                default: return "ясно";
            }
        }
    }
}
